using AmongUs.GameOptions;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Bounty Hunter (BetterOtherRoles 1.7.1, <see cref="BountyHunterRole"/>), on the client of the living Bounty Hunter
///     (bountyHunterUpdate):
///     <list type="bullet">
///         <item>a random bounty among the living players who are not impostors, spectators or shielded (first kill
///         shield), a new one after <see cref="BountyHunterOptions.BountyDuration"/>, after each meeting and once the
///         bounty is killed;</item>
///         <item>the bounty at the bottom left of the screen, with the time before a new one under it (hidden in
///         meetings), and a red arrow towards it, moved every <see cref="BountyHunterOptions.ArrowUpdateInterval"/>;</item>
///         <item>killing the bounty sets the kill cooldown to <see cref="BountyHunterOptions.ReducedCooldown"/>, killing
///         anyone else to the kill cooldown plus <see cref="BountyHunterOptions.PunishmentTime"/>.</item>
///     </list>
///     The bounty is sent to everyone: the dead who see the other info see "(bounty)" before its role (ShareGhostInfo).
///     A player who becomes a Bounty Hunter (Thief) gets a new bounty; the old one's icon, text and arrow go away.
/// </summary>
[HarmonyPatch]
public static class BorBountyHunter
{
    // Icon and text at the bottom left (BOR IntroPatch: 40 % of the size, the text 0.35 lower).
    private const float IconScale = 0.4f;
    private const float TextScale = 0.4f;
    private static readonly Vector3 TextOffset = new(0f, -0.35f, -62f);

    // Bounty of each Bounty Hunter, by player id (on every client, for the dead).
    private static readonly Dictionary<byte, byte> Bounties = [];

    // Round started (end of the intro) in this game.
    private static bool _roundStarted;

    // The local player is a living Bounty Hunter and its bounty system runs.
    private static bool _hunting;

    // Last state of the display during a meeting or an exile, for the logs.
    private static bool _hiddenByMeeting;

    private static PlayerControl? _bounty;
    private static float _bountyTimer;
    private static float _arrowTimer;
    private static Vector3 _arrowTarget;
    private static BorArrow? _arrow;
    private static PoolablePlayer? _icon;
    private static TextMeshPro? _text;

    // TEMPORARY (debug logs)
    private static bool _noTargetLogged;

    private static BountyHunterOptions Options => OptionGroupSingleton<BountyHunterOptions>.Instance;

    private static float KillCooldown => GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown);

    /// <summary>
    ///     Gets the mark shown before the role of a player: "(bounty)" when a living Bounty Hunter has it as bounty, for
    ///     the dead who see the other info (<see cref="BorGhostInfo.SeesTasks"/>); empty otherwise.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The mark, with its space.</returns>
    public static string GetMark(PlayerControl? player)
    {
        if (!player || Bounties.Count == 0 || !BorGhostInfo.SeesTasks || !IsBountyOfLivingHunter(player!.PlayerId)) return string.Empty;

        var mark = MiraLocaleManager.Get("BetterOtherRoles.Role.BountyHunter.Mark", "(bounty)");
        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.BountyHunter)}>{mark}</color> ";
    }

    private static bool IsBountyOfLivingHunter(byte playerId)
    {
        foreach (var (hunterId, bountyId) in Bounties)
        {
            if (bountyId != playerId) continue;

            var hunter = GameData.Instance ? GameData.Instance.GetPlayerById(hunterId) : null;
            if (hunter && !hunter!.IsDead && !hunter.Disconnected && hunter.Role is BountyHunterRole) return true;
        }

        return false;
    }

    /// <summary>
    ///     Sends to everyone the new bounty of a Bounty Hunter (<see cref="byte.MaxValue"/>: none).
    /// </summary>
    /// <param name="hunter">The Bounty Hunter.</param>
    /// <param name="bountyId">The bounty.</param>
    [MethodRpc((uint)BorRpc.BountyHunterBounty)]
    public static void RpcSetBounty(PlayerControl hunter, byte bountyId)
    {
        Info($"[BountyHunter] Bounty RPC received from {(hunter && hunter.Data != null ? hunter.Data.PlayerName : "?")}: player {bountyId} (is Bounty Hunter: {hunter && hunter.Data != null && hunter.Data.Role is BountyHunterRole})");
        if (!hunter || hunter.Data == null || hunter.Data.Role is not BountyHunterRole) return;

        if (bountyId == byte.MaxValue)
            Bounties.Remove(hunter.PlayerId);
        else
            Bounties[hunter.PlayerId] = bountyId;
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[BountyHunter] Game start: {Bounties.Count} bounties cleared, hunting {_hunting}");
        Bounties.Clear();
        Stop("game start");
        _roundStarted = false;
    }

    /// <summary>
    ///     End of the intro and end of each meeting: a new bounty (BOR IntroPatch and ExileControllerPatch).
    /// </summary>
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        _roundStarted = true;
        if (!_hunting) return;

        Info($"[BountyHunter] Round start (intro: {@event.TriggeredByIntro}): new bounty forced");
        _bountyTimer = 0f;
    }

    /// <summary>
    ///     Kill by the local Bounty Hunter: the bounty lowers its kill cooldown and gives a new bounty, anyone else raises
    ///     it (BOR MurderPlayerPatch).
    /// </summary>
    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        var source = @event.Source;
        if (!source || !source.AmOwner || source.Data == null || source.Data.Role is not BountyHunterRole || !@event.Target) return;

        if (_bounty && @event.Target.PlayerId == _bounty!.PlayerId)
        {
            Info($"[BountyHunter] Bounty {@event.Target.Data?.PlayerName} killed: kill cooldown {Options.ReducedCooldown.Value}, new bounty forced");
            source.SetKillTimer(Options.ReducedCooldown.Value);
            _bountyTimer = 0f;
            return;
        }

        var cooldown = KillCooldown + Options.PunishmentTime.Value;
        Info($"[BountyHunter] {@event.Target.Data?.PlayerName} killed instead of the bounty {(_bounty ? _bounty!.Data.PlayerName : "none")}: kill cooldown {cooldown}");
        source.SetKillTimer(cooldown);
    }

    /// <summary>
    ///     Kill timer of the local Bounty Hunter: up to the kill cooldown plus the punishment (BOR
    ///     PlayerControlSetCoolDownPatch). After <see cref="Patches.Options.KillCooldownPatches.SetKillTimerPrefix"/>,
    ///     which handles the start cooldown and the instant kill cooldown.
    /// </summary>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.Low)]
    public static bool SetKillTimerPrefix(PlayerControl __instance, float time, bool __runOriginal)
    {
        if (!__runOriginal) return false;
        if (!__instance.AmOwner || __instance.Data == null || __instance.Data.Role is not BountyHunterRole) return true;
        if (GameManager.Instance && GameManager.Instance.IsHideAndSeek()) return true;
        if (KillCooldown <= 0f) return true;

        var max = KillCooldown + Options.PunishmentTime.Value;
        __instance.killTimer = Mathf.Clamp(time, 0f, max);
        HudManager.Instance.KillButton.SetCoolDown(__instance.killTimer, max);
        return false;
    }

    // The bounty system of the local living Bounty Hunter (BOR bountyHunterUpdate).
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        var active = _roundStarted && ShipStatus.Instance && local && local.Data != null && !local.Data.IsDead &&
                     local.Data.Role is BountyHunterRole;
        if (!active)
        {
            if (_hunting) Stop(local && local.Data != null && local.Data.IsDead ? "Bounty Hunter dead" : "no longer a Bounty Hunter");
            return;
        }

        if (!_hunting) Start();

        _bountyTimer -= Time.deltaTime;
        _arrowTimer -= Time.deltaTime;

        if (!_bounty || _bountyTimer <= 0f || _bounty!.HasModifier<FirstKillShieldModifier>())
            PickBounty(local!);

        // Hidden during the meeting and the exile animation that follows it.
        var meeting = MeetingHud.Instance || ExileController.Instance;
        if (meeting != _hiddenByMeeting)
        {
            _hiddenByMeeting = meeting;
            Info($"[BountyHunter] Bounty display {(meeting ? "hidden (meeting or exile)" : "shown again")}");
        }

        if (_icon) _icon!.gameObject.SetActive(_bounty && !meeting);
        if (_text)
        {
            var seconds = Mathf.CeilToInt(Mathf.Clamp(_bountyTimer, 0f, Options.BountyDuration.Value)).ToString(BetterOtherRolesPlugin.Culture);
            if (_text!.text != seconds)
                _text.text = seconds;
            _text.gameObject.SetActive(!meeting);
        }

        UpdateArrow();
    }

    // The arrow towards the bounty, moved at each interval.
    private static void UpdateArrow()
    {
        if (!Options.ShowArrow || !_bounty) return;

        _arrow ??= new BorArrow(Color.red);
        if (_arrowTimer <= 0f)
        {
            _arrowTarget = _bounty!.transform.position;
            _arrowTimer = Options.ArrowUpdateInterval.Value;
        }

        _arrow.Update(_arrowTarget);
    }

    // The local player became a living Bounty Hunter: the text of the countdown, a bounty right away.
    private static void Start()
    {
        _hunting = true;
        _bounty = null;
        _bountyTimer = 0f;
        _arrowTimer = 0f;
        _noTargetLogged = false;
        if (HudManager.InstanceExists && Camera.main)
        {
            var hud = HudManager.Instance;
            _text = Object.Instantiate(hud.KillButton.cooldownTimerText, hud.transform);
            _text.name = "BorBountyTimer";
            _text.alignment = TextAlignmentOptions.Center;
            _text.transform.localPosition = BottomLeft() + TextOffset;
            _text.transform.localScale = Vector3.one * TextScale;
            _text.gameObject.SetActive(true);
        }

        Info($"[BountyHunter] Bounty system started for {PlayerControl.LocalPlayer.Data.PlayerName} (duration {Options.BountyDuration.Value}, reduced cooldown {Options.ReducedCooldown.Value}, punishment {Options.PunishmentTime.Value}, arrow {Options.ShowArrow} every {Options.ArrowUpdateInterval.Value})");
    }

    // The local player is no longer a living Bounty Hunter (dead, role stolen, end of the game): icon, text and arrow
    // removed.
    private static void Stop(string reason)
    {
        if (_hunting)
            Info($"[BountyHunter] Bounty system stopped: {reason}");
        _hunting = false;
        _bounty = null;
        _arrow?.Destroy();
        _arrow = null;
        if (_icon) Object.Destroy(_icon!.gameObject);
        _icon = null;
        if (_text) Object.Destroy(_text!.gameObject);
        _text = null;
    }

    // A new random bounty (BOR: the same one may come again), sent to everyone, and its icon.
    private static void PickBounty(PlayerControl hunter)
    {
        var previous = _bounty;
        _bountyTimer = Options.BountyDuration.Value;
        _arrowTimer = 0f;

        var targets = PlayerControl.AllPlayerControls.ToArray().Where(IsTarget).ToList();
        _bounty = targets.Count > 0 ? targets[UnityEngine.Random.Range(0, targets.Count)] : null;
        if (!_bounty)
        {
            if (!_noTargetLogged)
                Warning("[BountyHunter] No player can be the bounty: none for now");
            _noTargetLogged = true;
            if (_icon) Object.Destroy(_icon!.gameObject);
            _icon = null;
            if (previous) RpcSetBounty(hunter, byte.MaxValue);
            return;
        }

        _noTargetLogged = false;
        Info($"[BountyHunter] New bounty: {_bounty!.Data.PlayerName} (previous {(previous ? previous!.Data.PlayerName : "none")}, {targets.Count} possible)");
        RpcSetBounty(hunter, _bounty!.PlayerId);
        ShowIcon(_bounty);
    }

    // A living player, connected, not an impostor, the Spy, a spectator, shielded or the young Mini (BOR: also not a
    // Jackal or Sidekick who was an impostor, the lover of the Bounty Hunter, not ported).
    private static bool IsTarget(PlayerControl player) =>
        player && player.Data != null && !player.Data.IsDead && !player.Data.Disconnected && player.Data.Role &&
        !player.Data.Role.IsImpostor && !BorSpy.IsSpy(player) && !BorSpectators.IsSpectator(player.Data) &&
        !player.HasModifier<FirstKillShieldModifier>() && !Modifiers.BorMini.IsYoung(player);

    // The icon of the bounty at the bottom left (BOR IntroPatch: the outfit at the start of the game, flipped, its name).
    private static void ShowIcon(PlayerControl bounty)
    {
        if (_icon) Object.Destroy(_icon!.gameObject);
        _icon = null;
        if (!HudManager.InstanceExists || !Camera.main) return;

        var hud = HudManager.Instance;
        var icon = Object.Instantiate(hud.IntroPrefab.PlayerPrefab, hud.transform);
        icon.name = "BorBountyIcon";
        icon.UpdateFromPlayerOutfit(bounty.Data.DefaultOutfit, PlayerMaterial.MaskType.None, false, false, null, false);
        icon.SetName(bounty.Data.PlayerName);
        icon.SetFlipX(true);
        icon.transform.localPosition = BottomLeft();
        icon.transform.localScale = Vector3.one * IconScale;
        _icon = icon;
    }

    // Bottom left of the screen, in the HUD (BOR IntroCutsceneOnDestroyPatch.bottomLeft).
    private static Vector3 BottomLeft()
    {
        var size = CameraSafeArea.GetSafeOrthographicSize(Camera.main);
        return new Vector3((1.75f - (size * Camera.main.aspect * 1.70f)) / 2, (0.15f - (size * 1.7f)) / 2, -61f);
    }
}
