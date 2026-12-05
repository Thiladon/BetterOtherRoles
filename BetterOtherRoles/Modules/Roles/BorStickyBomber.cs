using BetterOtherRoles.Buttons.Impostor;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Networking;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Sticky Bomber (BetterOtherRoles 1.7.1 StickyBomber, <see cref="StickyBomberRole"/>): the bombs stuck on the players,
///     on every client. A bomb has a carrier that may give it away once it knows about it (a delay by carrier). It explodes when its time is over (the Sticky Bomber decides, on its client), or when anyone
///     calls a meeting (BetterOtherRoles 1.7.1 HandleStickyBomberExplodeOnBodyReport), and kills its carrier as a murder of
///     the Sticky Bomber. It is gone with the death of its Sticky Bomber, or when its carrier dies (BetterOtherRoles 1.7.1
///     CoCreateBomb).
/// </summary>
[HarmonyPatch]
public static class BorStickyBomber
{
    private const byte NoPlayer = byte.MaxValue;

    // Bombs by Sticky Bomber player id (on every client).
    private static readonly Dictionary<byte, Bomb> Bombs = [];

    // Message of the carrier, on the screen.
    private static TextMeshPro? _label;

    private static StickyBomberOptions Options => OptionGroupSingleton<StickyBomberOptions>.Instance;

    /// <summary>
    ///     Gets whether the kill timer and the bomb button cooldown go together (BetterOtherRoles 1.7.1 Trigger Both Cooldown,
    ///     a child of Has Kill Button).
    /// </summary>
    public static bool TriggerBoth => Options.HasKillButton && Options.TriggerBothCooldowns;

    /// <summary>
    ///     Gets whether a Sticky Bomber has a bomb stuck on someone.
    /// </summary>
    /// <param name="bomber">The Sticky Bomber.</param>
    /// <returns>Whether it has one.</returns>
    public static bool HasBomb(PlayerControl? bomber) => bomber && Bombs.ContainsKey(bomber!.PlayerId);

    /// <summary>
    ///     Gets whether the local player has a bomb it may give away (alive, and it knows about it).
    /// </summary>
    /// <param name="bomberId">The Sticky Bomber of the bomb.</param>
    /// <returns>Whether it may.</returns>
    public static bool LocalMayGive(out byte bomberId)
    {
        bomberId = NoPlayer;
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.Data || local.Data.IsDead) return false;

        var bomb = GetCarried(local, out bomberId);
        return bomb != null && bomb.DelayLeft <= 0f;
    }

    /// <summary>
    ///     Sends to everyone that a bomb is stuck on a player (or given to another one), or that the bomb of the Sticky
    ///     Bomber is gone (<see cref="byte.MaxValue"/>).
    /// </summary>
    /// <param name="bomber">The Sticky Bomber.</param>
    /// <param name="stuckId">The player who carries the bomb now.</param>
    [MethodRpc((uint)BorRpc.StickyBomberGiveBomb, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcGiveBomb(PlayerControl bomber, byte stuckId)
    {
        Info($"[StickyBomber] GiveBomb RPC received: bomber {(bomber ? bomber.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")}, carrier {stuckId}");
        if (!bomber || !bomber.Data) return;

        if (stuckId == NoPlayer)
        {
            RemoveBomb(bomber, -1f);
            return;
        }

        var role = AliveRolePatches.GetRole(bomber);
        if (bomber.Data.IsDead || role is not StickyBomberRole)
        {
            Warning($"[StickyBomber] Bomb refused: bomber dead {bomber.Data.IsDead}, role {(role ? role!.Role.ToString() : "none")}");
            return;
        }

        if (!GetPlayer(stuckId))
        {
            Warning($"[StickyBomber] Bomb refused: carrier {stuckId} not found");
            return;
        }

        var first = !Bombs.TryGetValue(bomber.PlayerId, out var bomb);
        if (first)
        {
            bomb = new Bomb { TimeLeft = Options.Duration.Value };
            Bombs[bomber.PlayerId] = bomb;

            // Trigger both cooldown: no kill while the bomb is on its way.
            if (bomber.AmOwner && TriggerBoth)
                bomber.killTimer = Options.Duration.Value + 1f;
        }

        bomb!.Stuck = stuckId;
        bomb.DelayLeft = first ? Options.FirstDelay.Value : Options.OtherDelay.Value;
        Info($"[StickyBomber] Bomb of {bomber.Data.PlayerName} on {stuckId}: {(first ? "new" : "given")}, time left {bomb.TimeLeft:0.#} s, delay before the carrier may give it {bomb.DelayLeft:0.#} s, trigger both {TriggerBoth}");
    }

    /// <summary>
    ///     Gets the closest player the Sticky Bomber or a carrier may give a bomb to, in the kill distance.
    /// </summary>
    /// <param name="includeImpostors">Whether impostors may get it (a carrier gives it to anyone). The Sticky Bomber
    /// follows the kill rules of the Spy instead (BOR StickyBomberSetTarget): impostors too with a Spy and the option,
    /// never the Spy otherwise.</param>
    /// <returns>The player, or null.</returns>
    public static PlayerControl? FindTarget(bool includeImpostors)
    {
        var local = PlayerControl.LocalPlayer;
        var distance = GameManager.Instance.LogicOptions.GetKillDistance();
        return local.GetClosestPlayer(includeImpostors || BorSpy.IncludeImpostorTargets, distance, predicate: x =>
            !Spectators.BorSpectators.IsSpectator(x.Data) && Kills.BorVentKills.CanTarget(local, x) && (includeImpostors || BorSpy.IsImpostorTarget(x)));
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info("[StickyBomber] Game starts: bombs cleared");
        Bombs.Clear();
        _label = null;
    }

    // A meeting starts, on every client: no bomb goes on (BetterOtherRoles 1.7.1: they exploded on the report).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        if (Bombs.Count > 0)
            Info($"[StickyBomber] Meeting starts: {Bombs.Count} bombs cleared");

        Bombs.Clear();
    }

    // A meeting is called (a report or the emergency button), on the client of the one who calls it: every bomb explodes
    // first (BetterOtherRoles 1.7.1 HandleStickyBomberExplodeOnBodyReport).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    [HarmonyPrefix]
    public static void ReportPrefix()
    {
        if (Bombs.Count == 0) return;

        Info($"[StickyBomber] Meeting called: {Bombs.Count} bombs explode");
        foreach (var (id, bomb) in Bombs.ToList())
        {
            var bomber = GetPlayer(id);
            if (!bomber)
            {
                Bombs.Remove(id);
                continue;
            }

            Explode(bomber!, bomb);
        }
    }

    // The bombs count down, on every client; the Sticky Bomber makes them explode and sees them gone.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        UpdateLabel();
        if (Bombs.Count == 0) return;

        var meeting = MeetingHud.Instance || ExileController.Instance;
        foreach (var (id, bomb) in Bombs.ToList())
        {
            var bomber = GetPlayer(id);
            var stuck = GetPlayer(bomb.Stuck);
            if (!bomber || !bomber!.Data || bomber.Data.IsDead || bomber.Data.Disconnected)
            {
                Info($"[StickyBomber] Bomb of {id} gone: its Sticky Bomber is dead or gone");
                Bombs.Remove(id);
                continue;
            }

            if (!stuck || !stuck!.Data || stuck.Data.Disconnected)
            {
                Info($"[StickyBomber] Bomb of {id} gone: carrier {bomb.Stuck} left the game");
                RemoveBomb(bomber, -1f);
                continue;
            }

            if (meeting) continue;

            bomb.DelayLeft = Mathf.Max(0f, bomb.DelayLeft - Time.deltaTime);
            bomb.TimeLeft = Mathf.Max(0f, bomb.TimeLeft - Time.deltaTime);
            if (!bomber.AmOwner) continue;

            if (stuck.Data.IsDead)
            {
                Info($"[StickyBomber] Carrier {bomb.Stuck} died: bomb gone");
                RpcGiveBomb(bomber, NoPlayer);
                SetBombTimer(0.5f);
                if (TriggerBoth)
                    bomber.killTimer = 0.5f;

                continue;
            }

            if (bomb.TimeLeft <= 0f && !IsInTransport(stuck))
                Explode(bomber, bomb);
        }
    }

    // The Sticky Bomber without the kill button (BetterOtherRoles 1.7.1 UpdatePatch): the button is hidden, and there is no
    // kill target (nor outline).
    [HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.FindClosestTarget))]
    [HarmonyPostfix]
    public static void FindClosestTargetPostfix(ImpostorRole __instance, ref PlayerControl? __result)
    {
        if (__result && __instance.TryCast<StickyBomberRole>() != null && !Options.HasKillButton)
            __result = null;
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HideKillButtonPostfix(HudManager __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.Data || !local.Data.Role || local.Data.Role is not StickyBomberRole || Options.HasKillButton) return;

        if (__instance.KillButton && __instance.KillButton.isActiveAndEnabled)
            __instance.KillButton.ToggleVisible(false);
    }

    // Trigger both cooldown: after a kill of the Sticky Bomber, the bomb button starts its cooldown too.
    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        var source = @event.Source;
        if (!TriggerBoth || !source || !source.AmOwner || source == @event.Target || !source.Data || source.Data.Role is not StickyBomberRole) return;

        var button = CustomButtonManager.Buttons.OfType<StickyBombButton>().FirstOrDefault();
        if (button == null || button.EffectActive) return;

        Info("[StickyBomber] Kill done: bomb button cooldown starts too");
        button.Timer = button.Cooldown;
    }

    // The bomb explodes: its carrier is murdered by the Sticky Bomber, then it is gone.
    private static void Explode(PlayerControl bomber, Bomb bomb)
    {
        var stuck = GetPlayer(bomb.Stuck);
        Info($"[StickyBomber] Bomb of {bomber.PlayerId} explodes on {bomb.Stuck} (carrier alive: {stuck && stuck!.Data && !stuck.Data.IsDead})");
        if (stuck && stuck!.Data && !stuck.Data.IsDead)
            bomber.RpcCustomMurder(stuck, MeetingCheck.OutsideMeeting, resetKillTimer: false, createDeadBody: true, teleportMurderer: false, showKillAnim: false);

        RpcGiveBomb(bomber, NoPlayer);
    }

    // The bomb is gone, on this client; the Sticky Bomber's button gets its cooldown (timer, or the full cooldown by default).
    private static void RemoveBomb(PlayerControl bomber, float timer)
    {
        if (!Bombs.Remove(bomber.PlayerId) || !bomber.AmOwner) return;

        Info($"[StickyBomber] Bomb of {bomber.PlayerId} removed, button timer {timer}");
        SetBombTimer(timer);
    }

    // Ends the effect of the bomb button and starts its cooldown (a negative timer: the full cooldown).
    private static void SetBombTimer(float timer)
    {
        var button = CustomButtonManager.Buttons.OfType<StickyBombButton>().FirstOrDefault();
        if (button == null) return;

        button.EffectActive = false;
        button.Timer = timer < 0f ? button.Cooldown : timer;
    }

    // The bomb waits for the end of a ladder, a zipline or a platform (BetterOtherRoles 1.7.1 DelayStickyBomberKill).
    private static bool IsInTransport(PlayerControl player) =>
        player.onLadder || player.inMovingPlat || player.MyPhysics.Animations.IsPlayingAnyLadderAnimation();

    private static Bomb? GetCarried(PlayerControl player, out byte bomberId)
    {
        bomberId = NoPlayer;
        foreach (var (id, bomb) in Bombs)
        {
            if (bomb.Stuck != player.PlayerId) continue;

            bomberId = id;
            return bomb;
        }

        return null;
    }

    private static PlayerControl? GetPlayer(byte id)
    {
        var info = GameData.Instance ? GameData.Instance.GetPlayerById(id) : null;
        return info ? info!.Object : null;
    }

    // The message of the carrier (BetterOtherRoles 1.7.1 StickyBombPanel), once it knows about the bomb.
    private static void UpdateLabel()
    {
        var show = LocalMayGive(out var bomberId) && !MeetingHud.Instance && Bombs.ContainsKey(bomberId);
        if (!show)
        {
            if (_label)
                _label!.gameObject.SetActive(false);

            return;
        }

        if (!_label)
        {
            _label = Object.Instantiate(HudManager.Instance.roomTracker.text, HudManager.Instance.transform);
            _label.name = "BorStickyBombLabel";
            var aspect = _label.GetComponent<AspectPosition>();
            if (aspect)
                Object.Destroy(aspect);

            _label.transform.localPosition = new Vector3(0f, 2.2f, -20f);
            _label.alignment = TextAlignmentOptions.Center;
            _label.fontSize = 3f;
            _label.fontStyle = FontStyles.Bold;
            _label.enableWordWrapping = false;
            _label.color = Palette.ImpostorRed;
        }

        _label!.gameObject.SetActive(true);
        _label.text = Options.ShowTimer
            ? string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.StickyBomber.CarryingTimer", "You have a sticky bomb, it will explode in {0} seconds."), Mathf.RoundToInt(Bombs[bomberId].TimeLeft))
            : MiraLocaleManager.Get("BetterOtherRoles.StickyBomber.Carrying", "You have a sticky bomb.");
    }

    private sealed class Bomb
    {
        public byte Stuck { get; set; }

        public float TimeLeft { get; set; }

        public float DelayLeft { get; set; }
    }
}
