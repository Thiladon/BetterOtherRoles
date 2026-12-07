using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.GameOver;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     The Mini (BetterOtherRoles 1.7.1 Mini, <see cref="MiniModifier"/>), on every client with its own clock:
///     - it grows from half to full size in <see cref="MiniOptions.GrowingUpDuration"/> seconds, paused during the meetings
///       without <see cref="MiniOptions.GrowsUpInMeeting"/>; its age (0 to 18) is written after its name until then;
///     - a Morphling that looks like it takes its size and age; under the camouflage or the mushroom mix-up, everyone has
///       the normal size and no age is shown;
///     - young, it cannot be killed (no feedback, the kill stays ready), nor by the Bomber's explosion (shield animation),
///       a young impostor Mini is not guilty for the Sheriff, and it is never the bounty;
///     - an impostor Mini has twice the kill cooldowns while young, 2/3 once grown up (kill and kill buttons of the mod);
///     - a young crew Mini voted out makes everyone lose (<see cref="BorMiniLoseGameOver"/>).
/// </summary>
[HarmonyPatch]
public static class BorMini
{
    // Player size of the game and collider of BetterOtherRoles (PlayerControlPatch.updatePlayerSize).
    private const float NormalScale = 0.7f;
    private const float ColliderRadius = 0.2233912f;
    private const float ColliderOffset = 0.3636057f;

    private static readonly Regex AgeSuffix = new(@" <color=#FAD934FF>\(\d+\)</color>", RegexOptions.Compiled);

    // When the growth started (moved forward by the meetings without growth), and the meeting in progress.
    private static DateTime _growthStart = DateTime.UtcNow;
    private static DateTime _meetingStart = DateTime.UtcNow;
    private static int _ageOnMeetingStart;

    // Players whose size was changed, to put it back.
    private static readonly HashSet<byte> Resized = [];

    // Mini loss sent by the host.
    private static byte? _votedOut;
    private static bool _ended;

    private static MiniOptions Options => OptionGroupSingleton<MiniOptions>.Instance;

    private static float KillCooldown => GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown);

    /// <summary>
    ///     Gets how far the Mini has grown, from 0 to 1.
    /// </summary>
    public static float GrowingProgress =>
        Mathf.Clamp01((float)(DateTime.UtcNow - _growthStart).TotalMilliseconds / (Options.GrowingUpDuration.Value * 1000f));

    /// <summary>
    ///     Gets whether a player is the Mini, not grown up yet.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it is young.</returns>
    public static bool IsYoung(PlayerControl? player) => player && player!.HasModifier<MiniModifier>() && GrowingProgress < 1f;

    /// <summary>
    ///     Gets the cooldown multiplier of a player: 2 for the young Mini, 0.66 once grown up, else 1.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The multiplier.</returns>
    public static float CooldownMultiplier(PlayerControl? player)
    {
        if (!player || !player!.HasModifier<MiniModifier>()) return 1f;

        return GrowingProgress < 1f ? 2f : 0.66f;
    }

    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            _growthStart = DateTime.UtcNow;
            Info("[Mini] Growth started");
            return;
        }

        // BetterOtherRoles moves the start forward by the meeting (and 10 s for the ejection): here, up to its end.
        if (!Options.GrowsUpInMeeting.Value) _growthStart += DateTime.UtcNow - _meetingStart;
    }

    [RegisterEvent]
    public static void StartMeetingHandler(StartMeetingEvent @event)
    {
        _meetingStart = DateTime.UtcNow;
        _ageOnMeetingStart = Mathf.FloorToInt(GrowingProgress * 18f);
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        _votedOut = null;
        _ended = false;
        Resized.Clear();
    }

    // Young Mini: the kill fails without a word (BetterOtherRoles SuppressKill).
    [RegisterEvent]
    public static void BeforeMurderHandler(BeforeMurderEvent @event)
    {
        if (@event.IgnoreDefense || @event.Source == @event.Target || !IsYoung(@event.Target)) return;

        @event.Cancel();
        Info($"[Mini] Kill of the young Mini {@event.Target.Data?.PlayerName} by {(@event.Source ? @event.Source.Data?.PlayerName : "?")} stopped");
    }

    /// <summary>
    ///     Size, collider and age of the players, each frame (BetterOtherRoles updatePlayerSize / miniUpdate).
    /// </summary>
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (!ShipStatus.Instance || !AmongUsClient.Instance || !AmongUsClient.Instance.IsGameStarted) return;

        var disguised = BorCamouflager.IsActive || BorCamouflager.MushroomMixupActive();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null) continue;

            // The look decides: the Mini morphed into another player is not small, a Morphling looking like it is.
            var looksLike = BorMorphling.GetMorphTarget(player) ?? player;
            var looksMini = !disguised && looksLike.HasModifier<MiniModifier>();
            SetSize(player, looksMini);
            SetMeetingAge(player, GetMark(player));
        }
    }

    /// <summary>
    ///     Gets the age written after the name of a player who looks like the young Mini (empty otherwise), for the name
    ///     composed each frame (<see cref="Patches.Misc.RoleNamePatches"/>) and the meeting.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The age, or an empty text.</returns>
    public static string GetMark(PlayerControl player)
    {
        if (BorCamouflager.IsActive || BorCamouflager.MushroomMixupActive()) return string.Empty;

        var looksLike = BorMorphling.GetMorphTarget(player) ?? player;
        if (!looksLike.HasModifier<MiniModifier>()) return string.Empty;

        // Without growth in meetings, the meeting shows the age it had when it started.
        if (!Options.GrowsUpInMeeting.Value && MeetingHud.Instance && _ageOnMeetingStart is > 0 and < 18)
            return $" <color=#FAD934FF>({_ageOnMeetingStart})</color>";

        return GrowingProgress < 1f ? $" <color=#FAD934FF>({Mathf.FloorToInt(GrowingProgress * 18f)})</color>" : string.Empty;
    }

    private static void SetSize(PlayerControl player, bool looksMini)
    {
        if (!looksMini && !Resized.Contains(player.PlayerId)) return;

        var scale = looksMini ? GrowingProgress * 0.35f + 0.35f : NormalScale;
        player.transform.localScale = new Vector3(scale, scale, 1f);
        var collider = player.Collider.TryCast<CircleCollider2D>();
        if (collider)
        {
            // Smaller player, larger collider: the same size in the world (BetterOtherRoles).
            collider!.radius = ColliderRadius * NormalScale / scale;
            collider.offset = ColliderOffset * Vector2.down;
        }

        if (looksMini) Resized.Add(player.PlayerId);
        else Resized.Remove(player.PlayerId);
    }

    // The name of the meeting is not written again each frame: the previous age is taken away first.
    private static void SetMeetingAge(PlayerControl player, string suffix)
    {
        if (!MeetingHud.Instance || MeetingHud.Instance.playerStates == null) return;

        foreach (var area in MeetingHud.Instance.playerStates)
        {
            if (area && (byte)area.PlayerId == player.PlayerId && area.NameText)
                area.NameText.text = AgeSuffix.Replace(area.NameText.text, string.Empty) + suffix;
        }
    }

    // The collider moves with the size when the game walks the player somewhere (BetterOtherRoles WalkPlayerTo).
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.WalkPlayerTo))]
    [HarmonyPrefix]
    public static void WalkPlayerToPrefix(PlayerPhysics __instance)
    {
        var player = __instance.myPlayer;
        if (!player || !Resized.Contains(player.PlayerId)) return;

        player.Collider.offset = (GrowingProgress + 1f) * 0.5f * ColliderOffset * Vector2.down;
    }

    /// <summary>
    ///     Kill timer of the local impostor Mini: the resets of the game (kill, meeting) times the multiplier, and its
    ///     maximum too (BetterOtherRoles PlayerControlSetCoolDownPatch). After the start cooldown
    ///     (<see cref="Patches.Options.KillCooldownPatches"/>), before the Bounty Hunter, whose punishment it adds.
    /// </summary>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.Low + 1)]
    public static bool SetKillTimerPrefix(PlayerControl __instance, float time, bool __runOriginal)
    {
        if (!__runOriginal) return false;
        if (!__instance.AmOwner || __instance.Data == null || !__instance.Data.Role.CanUseKillButton || !__instance.HasModifier<MiniModifier>()) return true;
        if (GameManager.Instance && GameManager.Instance.IsHideAndSeek()) return true;
        if (KillCooldown <= 0f) return true;

        var multiplier = CooldownMultiplier(__instance);
        var max = KillCooldown * multiplier;
        if (__instance.Data.Role is BountyHunterRole)
            max += OptionGroupSingleton<Options.Roles.Impostor.BountyHunterOptions>.Instance.PunishmentTime.Value;

        // A reset of the game (kill, meeting) to the kill cooldown: the cooldown of the Mini instead.
        if (time > __instance.killTimer + 1f && Mathf.Approximately(time, KillCooldown))
        {
            Info($"[Mini] Kill timer reset: {time} -> {KillCooldown * multiplier} (x{multiplier})");
            time = KillCooldown * multiplier;
        }

        __instance.killTimer = Mathf.Clamp(time, 0f, max);
        HudManager.Instance.KillButton.SetCoolDown(__instance.killTimer, max);
        return false;
    }

    // At the start of the ejection, on every client: a young crew Mini (role while alive) voted out.
    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        var exiled = @event.ExileController?.initData?.networkedPlayer?.Object;
        if (!IsYoung(exiled)) return;

        var role = AliveRolePatches.GetRole(exiled!);
        if (!role || role!.IsImpostor || BorModifierSelector.IsNeutral(role)) return;

        _votedOut = exiled!.PlayerId;
        Info($"[Mini] The young Mini {exiled.Data.PlayerName} was voted out: everyone loses");
    }

    // Host: once the ejection is over, everyone loses, before any other end (as the Jester's win, BorJester).
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool CheckEndCriteriaPrefix()
    {
        if (_votedOut == null || !AmongUsClient.Instance.AmHost || !GameData.Instance) return true;
        if (_ended || ExileController.Instance) return false;

        var mini = GameData.Instance.GetPlayerById(_votedOut.Value);
        if (!mini) return true;

        _ended = true;
        Info($"[Mini] Mini loss sent: {mini!.PlayerName}");
        CustomGameOver.Trigger<BorMiniLoseGameOver>([mini]);
        return false;
    }

    // The ejection does not give the control back: the game ends (as for the Jester).
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.IsGameOverDueToDeath))]
    [HarmonyPostfix]
    public static void IsGameOverDueToDeathPostfix(ref bool __result)
    {
        if (_votedOut != null && (!BetterOtherRoles.Options.BorDevOptions.IsTestModeActive || Patches.Misc.TestModePatches.GameEndsAllowed))
            __result = true;
    }
}
