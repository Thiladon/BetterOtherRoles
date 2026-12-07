using BetterOtherRoles.Assets;
using BetterOtherRoles.Buttons.Impostor;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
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
///     on every client. A bomb has a carrier that may give it away once it knows about it (a delay by carrier). It explodes
///     when its time is over (the host decides, so it explodes even when its Sticky Bomber died or left, as in BOR), or
///     when anyone calls a meeting (BetterOtherRoles 1.7.1 HandleStickyBomberExplodeOnBodyReport), and kills its carrier as
///     a murder of the Sticky Bomber. A shielded carrier survives with the shield animation. It is gone when its carrier
///     dies otherwise (BetterOtherRoles 1.7.1 CoCreateBomb). The carrier is marked for its Sticky Bomber, the impostors
///     (<see cref="StickyBomberOptions.ImpostorsSeeCarrier"/>) and the dead (<see cref="GetMark"/>).
/// </summary>
[HarmonyPatch]
public static class BorStickyBomber
{
    private const byte NoPlayer = byte.MaxValue;

    private const string Mark = "●";

    // Range in which the explosion is heard and shakes the screen: the default of the Bomber (60 / 10).
    private const float HearRange = 6f;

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
    ///     Gets the mark shown before the name of the carrier of a bomb: for its Sticky Bomber, the living impostors with
    ///     the option, and the dead who see the other info (<see cref="BorGhostInfo.SeesTasks"/>); empty otherwise.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The mark, with its space.</returns>
    public static string GetMark(PlayerControl? player)
    {
        if (!player || Bombs.Count == 0 || MeetingHud.Instance) return string.Empty;

        var bomb = GetCarried(player!, out var bomberId);
        if (bomb == null || !SeesCarrier(bomberId)) return string.Empty;

        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.StickyBomber)}>{Mark}</color> ";
    }

    // The local player is the Sticky Bomber of the bomb (alive), a living impostor with the option, or dead and sees
    // the other info.
    private static bool SeesCarrier(byte bomberId)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null) return false;
        if (BorGhostInfo.SeesTasks) return true;
        if (local.Data.IsDead || !local.Data.Role || !local.Data.Role.IsImpostor) return false;

        return local.PlayerId == bomberId || Options.ImpostorsSeeCarrier;
    }

    /// <summary>
    ///     Sends to everyone that a bomb is stuck on a player by its Sticky Bomber, given to another player by its carrier,
    ///     or gone (<see cref="byte.MaxValue"/>).
    /// </summary>
    /// <param name="sender">The player who sends it: the Sticky Bomber for a new bomb, the carrier to give it.</param>
    /// <param name="bomberId">The Sticky Bomber of the bomb.</param>
    /// <param name="stuckId">The player who carries the bomb now.</param>
    [MethodRpc((uint)BorRpc.StickyBomberGiveBomb, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcGiveBomb(PlayerControl sender, byte bomberId, byte stuckId)
    {
        Info($"[StickyBomber] GiveBomb RPC received from {(sender && sender.Data ? sender.Data.PlayerName : "?")}: bomber {bomberId}, carrier {stuckId}");
        if (!sender || !sender.Data) return;

        if (stuckId == NoPlayer)
        {
            RemoveBomb(bomberId, -1f);
            return;
        }

        if (!GetPlayer(stuckId))
        {
            Warning($"[StickyBomber] Bomb refused: carrier {stuckId} not found");
            return;
        }

        var first = !Bombs.TryGetValue(bomberId, out var bomb);
        if (first)
        {
            // A new bomb: only from its living Sticky Bomber.
            var role = AliveRolePatches.GetRole(sender);
            if (sender.PlayerId != bomberId || sender.Data.IsDead || role is not StickyBomberRole)
            {
                Warning($"[StickyBomber] Bomb refused: sender {sender.PlayerId}, bomber {bomberId}, dead {sender.Data.IsDead}, role {(role ? role!.Role.ToString() : "none")}");
                return;
            }

            bomb = new Bomb { TimeLeft = Options.Duration.Value };
            Bombs[bomberId] = bomb;

            // Trigger both cooldown: no kill while the bomb is on its way.
            if (sender.AmOwner && TriggerBoth)
                sender.killTimer = Options.Duration.Value + 1f;
        }
        else if (sender.PlayerId != bomb!.Stuck)
        {
            // Given away: only by its carrier.
            Warning($"[StickyBomber] Bomb refused: sender {sender.PlayerId} is not the carrier {bomb.Stuck}");
            return;
        }

        bomb!.GivenBy = sender.PlayerId;
        bomb.Stuck = stuckId;
        bomb.DelayLeft = first ? Options.FirstDelay.Value : Options.OtherDelay.Value;
        Info($"[StickyBomber] Bomb of {bomberId} on {stuckId}: {(first ? "new" : "given")} by {sender.PlayerId}, time left {bomb.TimeLeft:0.#} s, delay before the carrier may give it {bomb.DelayLeft:0.#} s, trigger both {TriggerBoth}");
    }

    /// <summary>
    ///     Makes a bomb explode on its carrier, from the host (when the time is over or a meeting starts): kills the carrier through the shields, unless it is
    ///     shielded (the Medic gets the flash), then tells everyone.
    /// </summary>
    /// <param name="bomberId">The Sticky Bomber of the bomb.</param>
    /// <param name="meetingCheck">At a meeting, <see cref="MeetingCheck.Ignore"/>: the meeting is being opened.</param>
    public static void Explode(byte bomberId, MeetingCheck meetingCheck = MeetingCheck.OutsideMeeting)
    {
        if (!Bombs.TryGetValue(bomberId, out var bomb)) return;

        var stuck = GetPlayer(bomb.Stuck);
        var alive = stuck && stuck!.Data && !stuck.Data.IsDead && !stuck.Data.Disconnected;
        var shielded = alive && IsShielded(stuck!);
        var killer = GetKiller(bomberId, stuck);
        Info($"[StickyBomber] Bomb of {bomberId} explodes on {bomb.Stuck} (alive {alive}, shielded {shielded}, killer {(killer ? killer!.Data.PlayerName : "none")}, host {AmongUsClient.Instance.AmHost}, meeting check {meetingCheck}, meeting open {(bool)MeetingHud.Instance})");
        if (alive && killer)
        {
            if (shielded)
            {
                if (BorMedic.IsShielded(stuck)) BorMedic.RpcAttempt(killer!, stuck!.PlayerId);
            }
            else
            {
                // The host confirms the kill itself: from RpcAdvancedCustomMurder handled on the host, MiraAPI's
                // confirmation was done on the host only, not sent (no body for the others, 07/12).
                Info($"[StickyBomber] Kill confirmed by the host for everyone: {killer!.Data.PlayerName} kills {stuck!.Data.PlayerName} (meeting check {meetingCheck} not needed)");
                PlayerControl.LocalPlayer.RpcConfirmAdvancedCustomMurder(killer!, stuck!, isIndirect: false, ignoreDefense: true, MurderResultFlags.Succeeded,
                    resetKillTimer: false, createDeadBody: true, teleportMurderer: false, showKillAnim: false, playKillSound: false);
            }
        }

        RpcExplode(PlayerControl.LocalPlayer, bomberId, shielded);
    }

    /// <summary>
    ///     Sends to everyone that a bomb exploded: the sound and the shaking screen around its carrier, the shield animation
    ///     for the Sticky Bomber when it survived, then the bomb is gone.
    /// </summary>
    /// <param name="sender">The player whose client made it explode.</param>
    /// <param name="bomberId">The Sticky Bomber of the bomb.</param>
    /// <param name="shielded">Whether the carrier survived with a shield.</param>
    [MethodRpc((uint)BorRpc.StickyBomberExplode, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcExplode(PlayerControl sender, byte bomberId, bool shielded)
    {
        Info($"[StickyBomber] Explode RPC received from {(sender && sender.Data ? sender.Data.PlayerName : "?")}: bomb of {bomberId}, shielded {shielded}, bomb there {Bombs.ContainsKey(bomberId)}");
        if (!Bombs.TryGetValue(bomberId, out var bomb)) return;

        var stuck = GetPlayer(bomb.Stuck);
        if (stuck)
        {
            // The shield animation is for the Sticky Bomber only; as the attacker of the Medic's flash RPC, it gets it
            // from there.
            var killer = GetKiller(bomberId, stuck);
            var local = PlayerControl.LocalPlayer;
            var localIsBomber = local && local.PlayerId == bomberId;
            Info($"[StickyBomber] Shield animation on the explosion: shielded {shielded}, local is the Sticky Bomber {localIsBomber}");
            if (shielded && localIsBomber && !(BorMedic.IsShielded(stuck) && killer && killer!.AmOwner))
                BorShieldEffects.PlayFailedKill(stuck!);

            Vector2 position = stuck!.transform.position;
            var volume = VolumeAt(position);
            Info($"[StickyBomber] Explosion at {position}: volume {volume:0.##}, shakes {volume > 0f}");
            if (volume > 0f)
            {
                BorSounds.PlaySource("bombExplosion", false, volume);
                if (HudManager.InstanceExists && HudManager.Instance.PlayerCam)
                    HudManager.Instance.PlayerCam.ShakeScreen(0.4f, 1.5f);
            }
        }

        RemoveBomb(bomberId, -1f);
    }

    /// <summary>
    ///     Gets the closest player the Sticky Bomber or a carrier may give a bomb to, in the kill distance.
    /// </summary>
    /// <param name="includeImpostors">Whether impostors may get it (a carrier gives it to anyone). The Sticky Bomber
    /// follows the kill rules of the Spy instead (BOR StickyBomberSetTarget): impostors too with a Spy and the option,
    /// never the Spy otherwise.</param>
    /// <param name="excluded">The players who may not get it (<see cref="LocalExcludedTargets"/>), or null.</param>
    /// <returns>The player, or null.</returns>
    public static PlayerControl? FindTarget(bool includeImpostors, ICollection<byte>? excluded = null)
    {
        var local = PlayerControl.LocalPlayer;
        var distance = GameManager.Instance.LogicOptions.GetKillDistance();
        return local.GetClosestPlayer(includeImpostors || BorSpy.IncludeImpostorTargets, distance, predicate: x =>
            (excluded == null || !excluded.Contains(x.PlayerId)) && !BorSpectators.IsSpectator(x.Data) && Kills.BorVentKills.CanTarget(local, x) &&
            (includeImpostors || BorSpy.IsImpostorTarget(x)));
    }

    /// <summary>
    ///     Gets the players the local carrier may not give its bomb to: its Sticky Bomber, unless
    ///     <see cref="StickyBomberOptions.CanReceiveBomb"/>, and the one who gave it with
    ///     <see cref="StickyBomberOptions.NoGiveBack"/>.
    /// </summary>
    /// <returns>The player ids.</returns>
    public static HashSet<byte> LocalExcludedTargets()
    {
        var excluded = new HashSet<byte>();
        var local = PlayerControl.LocalPlayer;
        if (!local) return excluded;

        var bomb = GetCarried(local, out var bomberId);
        if (bomb == null) return excluded;

        if (!Options.CanReceiveBomb) excluded.Add(bomberId);
        if (Options.NoGiveBack && bomb.GivenBy != NoPlayer) excluded.Add(bomb.GivenBy);

        return excluded;
    }

    /// <summary>
    ///     Gets whether a shield stops a bomb given to this player: shielded (first kill, Medic), and
    ///     <see cref="StickyBomberOptions.CanGiveBombToShielded"/> off.
    /// </summary>
    /// <param name="target">The player the bomb is given to.</param>
    /// <returns>Whether the bomb would be stopped.</returns>
    public static bool StopsByShield(PlayerControl target) => !Options.CanGiveBombToShielded && IsShielded(target);

    /// <summary>
    ///     Stops a bomb given to a shielded player (first kill, Medic), unless
    ///     <see cref="StickyBomberOptions.CanGiveBombToShielded"/>: no bomb, the shield animation for the one who gave it
    ///     only, the flash of the Medic.
    /// </summary>
    /// <param name="target">The player the bomb is given to.</param>
    /// <returns>Whether the shield stopped it.</returns>
    public static bool TryStopByShield(PlayerControl target)
    {
        if (!StopsByShield(target)) return false;

        var medic = BorMedic.IsShielded(target);
        Info($"[StickyBomber] Bomb for {target.Data.PlayerName} stopped by a shield (Medic {medic}): animation for the local player only");

        // The Medic's flash RPC plays the animation for the one who gave it.
        if (medic)
            BorMedic.RpcAttempt(PlayerControl.LocalPlayer, target.PlayerId);
        else
            BorShieldEffects.PlayFailedKill(target);

        return true;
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
        if (Bombs.Count == 0) return;

        Info($"[StickyBomber] Meeting starts: {Bombs.Count} bombs cleared");
        foreach (var id in Bombs.Keys.ToList())
        {
            RemoveBomb(id, -1f);
        }
    }

    // A meeting is called (a report, the emergency button, the Mayor, the Debug menu), on the host when it opens the
    // meeting room: every bomb explodes first (BetterOtherRoles 1.7.1 HandleStickyBomberExplodeOnBodyReport). Before
    // the MeetingHud is made, which sends the states of the players (dead or alive) to everyone.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.OpenMeetingRoom))]
    [HarmonyPrefix]
    public static void OpenMeetingRoomPrefix()
    {
        if (Bombs.Count == 0 || !AmongUsClient.Instance.AmHost || MeetingHud.Instance) return;

        Info($"[StickyBomber] Meeting called: {Bombs.Count} bombs explode");
        foreach (var id in Bombs.Keys.ToList())
        {
            Explode(id, MeetingCheck.Ignore);
        }
    }

    // The bombs count down, on every client; the host makes them explode.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        UpdateLabel();
        if (Bombs.Count == 0) return;

        var meeting = MeetingHud.Instance || ExileController.Instance;
        foreach (var (id, bomb) in Bombs.ToList())
        {
            var stuck = GetPlayer(bomb.Stuck);
            if (!stuck || !stuck!.Data || stuck.Data.Disconnected)
            {
                Info($"[StickyBomber] Bomb of {id} gone: carrier {bomb.Stuck} left the game");
                RemoveBomb(id, -1f);
                continue;
            }

            if (meeting) continue;

            if (stuck.Data.IsDead)
            {
                // Killed otherwise: the bomb is gone, the button of its Sticky Bomber is soon ready (BOR CoCreateBomb).
                Info($"[StickyBomber] Carrier {bomb.Stuck} died: bomb of {id} gone");
                RemoveBomb(id, 0.5f);
                var bomber = GetPlayer(id);
                if (bomber && bomber!.AmOwner && TriggerBoth)
                    bomber.killTimer = 0.5f;

                continue;
            }

            bomb.DelayLeft = Mathf.Max(0f, bomb.DelayLeft - Time.deltaTime);
            bomb.TimeLeft = Mathf.Max(0f, bomb.TimeLeft - Time.deltaTime);
            if (AmongUsClient.Instance.AmHost && bomb.TimeLeft <= 0f && !IsInTransport(stuck))
                Explode(id);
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

    // A carrier survives the explosion with the shield of the first kill or of a Medic.
    private static bool IsShielded(PlayerControl player) => player.HasModifier<FirstKillShieldModifier>() || BorMedic.IsShielded(player);

    // The killer of the carrier: its Sticky Bomber (even dead), or the carrier itself when the Sticky Bomber left.
    private static PlayerControl? GetKiller(byte bomberId, PlayerControl? stuck)
    {
        var bomber = GetPlayer(bomberId);
        return bomber && bomber!.Data && !bomber.Data.Disconnected ? bomber : stuck;
    }

    // The bomb is gone, on this client; the Sticky Bomber's button gets its cooldown (timer, or the full cooldown by default).
    private static void RemoveBomb(byte bomberId, float timer)
    {
        if (!Bombs.Remove(bomberId)) return;

        var local = PlayerControl.LocalPlayer;
        if (!local || local.PlayerId != bomberId) return;

        Info($"[StickyBomber] Bomb of {bomberId} removed, button timer {timer}");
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

    // Volume of the explosion for the local player: full on it, none at the hearing range (as the Bomber).
    private static float VolumeAt(Vector2 position)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local) return 0f;

        var distance = Vector2.Distance(position, local.GetTruePosition());
        return distance < HearRange ? 1f - (distance / HearRange) : 0f;
    }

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

        public byte GivenBy { get; set; } = NoPlayer;

        public float TimeLeft { get; set; }

        public float DelayLeft { get; set; }
    }
}
