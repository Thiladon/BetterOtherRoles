using System.Collections;
using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Medic (BetterOtherRoles 1.7.1, <see cref="MedicRole"/>), on every client:
///     <list type="bullet">
///         <item>each Medic shields one player per game, at once or after the next meeting
///         (<see cref="MedicOptions.ShieldActivation"/>); the shield ends when the Medic or the shielded player dies;</item>
///         <item>a kill on the shielded player fails (kills of the game and of the mod, not those that ignore the
///         defenses): the attacker hears the fail sound, the kill stays ready; the shielded player, the Medic and the dead
///         who see the other info may see a red flash (options);</item>
///         <item>the shield is a blue outline and the name in brackets in meetings, seen by whom the option says
///         (<see cref="MedicOptions.ShowShielded"/>), hidden during a camouflage and the mushroom mix-up;</item>
///         <item>the Medic's report of a murdered body tells how long ago the player was killed.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorMedic
{
    /// <summary>
    ///     Gets the color of the shield (BOR shieldedColor).
    /// </summary>
    public static Color ShieldColor { get; } = new Color32(0, 221, 255, 255);

    private const float FlashTime = 0.5f;

    // Medic id -> shielded player id.
    private static readonly Dictionary<byte, byte> Shields = [];

    // Medic id -> player shielded after the next meeting.
    private static readonly Dictionary<byte, byte> Future = [];

    // Medics who used their shield.
    private static readonly HashSet<byte> Used = [];

    // Medics whose shield was set before a meeting that is over: seen by the others ("Instantly, Visible After Meeting").
    private static readonly HashSet<byte> MeetingAfterShield = [];

    // Players outlined here, to take the outline away when the shield goes.
    private static readonly HashSet<byte> Outlined = [];

    private static MedicOptions Options => OptionGroupSingleton<MedicOptions>.Instance;

    /// <summary>
    ///     Gets whether a Medic used their shield.
    /// </summary>
    /// <param name="medic">The Medic.</param>
    /// <returns>Whether they did.</returns>
    public static bool HasUsedShield(PlayerControl medic) => Used.Contains(medic.PlayerId);

    /// <summary>
    ///     Gets whether a player is shielded by a living Medic.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsShielded(PlayerControl? player) => player && GetMedic(player!) != null;

    /// <summary>
    ///     Gets the name of a player in meetings with the brackets of the shield, when the local player sees it.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="name">The name as written.</param>
    /// <returns>The name, in brackets or not.</returns>
    public static string WrapName(PlayerControl? player, string name)
    {
        if (!player) return name;

        var medic = GetMedic(player!);
        if (medic == null || !SeesShield(medic)) return name;

        var color = ColorUtility.ToHtmlStringRGBA(BorColors.Medic);
        return $"<color=#{color}>[</color>{name}<color=#{color}>]</color>";
    }

    /// <summary>
    ///     Shields a player, at once or after the next meeting.
    /// </summary>
    /// <param name="medic">The Medic.</param>
    /// <param name="targetId">The id of the player.</param>
    /// <param name="afterMeeting">Whether the shield starts after the next meeting.</param>
    [MethodRpc((uint)BorRpc.MedicShield, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcShield(PlayerControl medic, byte targetId, bool afterMeeting)
    {
        Info($"[Medic] Shield RPC from {(medic && medic.Data != null ? medic.Data.PlayerName : "?")} on {targetId}, after the meeting {afterMeeting}");
        if (!medic || medic.Data == null || medic.Data.Role is not MedicRole) return;

        Used.Add(medic.PlayerId);
        MeetingAfterShield.Remove(medic.PlayerId);
        if (afterMeeting)
            Future[medic.PlayerId] = targetId;
        else
            Shields[medic.PlayerId] = targetId;
    }

    /// <summary>
    ///     A kill on a shielded player failed: the shield animation for the attacker, the flash for whom the options say.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="targetId">The id of the shielded player.</param>
    [MethodRpc((uint)BorRpc.MedicShieldAttempt, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcAttempt(PlayerControl attacker, byte targetId)
    {
        var target = GameData.Instance ? GameData.Instance.GetPlayerById(targetId) : null;
        var medic = target && target!.Object ? GetMedic(target.Object) : null;
        var local = PlayerControl.LocalPlayer;
        Info($"[Medic] Kill attempt on {targetId} by {(attacker && attacker.Data != null ? attacker.Data.PlayerName : "?")}, medic {(medic ? medic!.Data.PlayerName : "none")}");
        if (medic == null || !local) return;

        // The attacker sees the shield animation of the game (as the first death shield), not in meetings (the Guesser).
        if (attacker && attacker.AmOwner && !MeetingHud.Instance) BorShieldEffects.PlayFailedKill(target!.Object);

        var shieldedSees = local.PlayerId == targetId && Options.ShowAttemptToShielded.Value &&
                           (MeetingAfterShield.Contains(medic.PlayerId) || Options.ShieldActivation.Value != MedicShieldActivation.VisibleAfterMeeting);
        var medicSees = local == medic && Options.ShowAttemptToMedic.Value;
        if (shieldedSees || medicSees || BorGhostInfo.SeesTasks)
            Coroutines.Start(CoFlash());
    }

    /// <summary>
    ///     Shows how long ago the body was killed, to the Medic and to the dead who see the other info.
    /// </summary>
    /// <param name="medic">The Medic who reported.</param>
    /// <param name="seconds">The seconds since the murder.</param>
    [MethodRpc((uint)BorRpc.MedicReport, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcReport(PlayerControl medic, int seconds)
    {
        Info($"[Medic] Report RPC from {(medic && medic.Data != null ? medic.Data.PlayerName : "?")}: {seconds} s");
        if (!medic || !HudManager.InstanceExists) return;
        if (!medic.AmOwner && !BorGhostInfo.SeesTasks) return;

        var text = MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.Report", "Body Report: Killed {0}s ago!").Replace("{0}", seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        HudManager.Instance.Chat.AddChat(medic, text, false);
    }

    // A kill on a shielded player fails. The event is also raised on the attacker's client: the attacker hears the fail
    // sound there and tells everyone (flash).
    [RegisterEvent]
    public static void BeforeMurderHandler(BeforeMurderEvent @event)
    {
        if (@event.IgnoreDefense || @event.Source == @event.Target || !IsShielded(@event.Target)) return;

        @event.Cancel();
        Info($"[Medic] Kill of {@event.Target.Data?.PlayerName} by {(@event.Source ? @event.Source.Data?.PlayerName : "?")} stopped by the shield (attacker is me: {@event.Source && @event.Source.AmOwner})");
        if (!@event.Source || !@event.Source.AmOwner) return;

        BorSounds.Play("fail");
        RpcAttempt(@event.Source, @event.Target.PlayerId);
    }

    // The shields that start after the meeting; the shields set before it are now seen by the others.
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) return;

        foreach (var (medicId, targetId) in Future.ToList())
        {
            var medic = FindPlayer(medicId);
            Info($"[Medic] Meeting over: shield of {medicId} on {targetId} starts (medic alive {medic && !medic!.Data.IsDead})");
            if (medic && !medic!.Data.IsDead) Shields[medicId] = targetId;
        }

        Future.Clear();
        MeetingAfterShield.UnionWith(Used);
    }

    // The shield ends with the death of the Medic or of the shielded player.
    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        var id = @event.Player.PlayerId;
        foreach (var (medicId, targetId) in Shields.ToList())
        {
            if (medicId != id && targetId != id) continue;

            Info($"[Medic] Shield of {medicId} on {targetId} over: {@event.Player.Data.PlayerName} died");
            Shields.Remove(medicId);
        }

        Future.Remove(id);
    }

    // The report of a murdered body by the local Medic.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    [HarmonyPostfix]
    public static void ReportPostfix(PlayerControl __instance, NetworkedPlayerInfo? target)
    {
        if (!__instance.AmOwner || target == null || __instance.Data == null || __instance.Data.Role is not MedicRole) return;

        var death = BorDeathTimes.Get(target.PlayerId);
        Info($"[Medic] Report of {target.PlayerName}: murdered {death != null}");
        if (death != null) RpcReport(__instance, Mathf.RoundToInt(death.Value.Seconds));
    }

    // The outline of the shielded players, for the local player.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Shields.Count == 0 && Outlined.Count == 0) return;

        var hidden = BorCamouflager.IsActive || BorCamouflager.MushroomMixupActive();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || !player.cosmetics) continue;

            var medic = hidden ? null : GetShownMedic(player);
            if (medic != null && SeesShield(medic) && !IsButtonTarget(player))
            {
                Outlined.Add(player.PlayerId);
                player.cosmetics.SetOutline(true, new Il2CppSystem.Nullable<Color>(ShieldColor));
            }
            else if (Outlined.Remove(player.PlayerId) && !IsButtonTarget(player))
            {
                player.cosmetics.SetOutline(false, new Il2CppSystem.Nullable<Color>(Color.clear));
            }
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Shields.Clear();
        Future.Clear();
        Used.Clear();
        MeetingAfterShield.Clear();
        Outlined.Clear();
    }

    /// <summary>
    ///     Gets the living Medic who shields a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The Medic, or null.</returns>
    public static PlayerControl? GetMedic(PlayerControl player)
    {
        foreach (var (medicId, targetId) in Shields)
        {
            if (targetId != player.PlayerId || player.Data == null || player.Data.IsDead) continue;

            var medic = FindPlayer(medicId);
            if (medic && medic!.Data != null && !medic.Data.IsDead && !medic.Data.Disconnected && medic.Data.Role is MedicRole) return medic;
        }

        return null;
    }

    // The Medic of the shield drawn on a player: the shielded player, unless it is a morphed Morphling, or a Morphling
    // who looks like the shielded player (BOR).
    private static PlayerControl? GetShownMedic(PlayerControl player)
    {
        var morph = BorMorphling.GetMorphOutfit(player);
        if (morph == null) return GetMedic(player);

        foreach (var shielded in PlayerControl.AllPlayerControls)
        {
            if (shielded && shielded.Data != null && shielded.Data.DefaultOutfit.ColorId == morph.ColorId) return GetMedic(shielded);
        }

        return null;
    }

    // BOR shieldVisible: who sees the shield, and the shields set before a meeting seen by the others after it.
    private static bool SeesShield(PlayerControl medic)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local) return false;

        var isMedic = local == medic;
        var shielded = Shields.TryGetValue(medic.PlayerId, out var id) && local.PlayerId == id;
        var sees = Options.ShowShielded.Value switch
        {
            MedicShowShielded.Everyone => true,
            MedicShowShielded.ShieldedAndMedic => isMedic || shielded,
            _ => isMedic,
        };
        sees = sees || BorGhostInfo.SeesTasks;
        return sees && (MeetingAfterShield.Contains(medic.PlayerId) || Options.ShieldActivation.Value != MedicShieldActivation.VisibleAfterMeeting ||
                        isMedic || BorGhostInfo.SeesTasks);
    }

    // A target of a button of the local player keeps the outline of the button.
    private static bool IsButtonTarget(PlayerControl player)
    {
        return CustomButtonManager.Buttons.Any(x => x is CustomActionButton<PlayerControl> button && button.Target == player);
    }

    private static PlayerControl? FindPlayer(byte id)
    {
        var data = GameData.Instance ? GameData.Instance.GetPlayerById(id) : null;
        return data ? data!.Object : null;
    }

    // BOR showFlash: a red flash, half a second, with its message above the middle of the screen (a copy of the text of
    // the kill button timer, half its size, 2 units up).
    private static IEnumerator CoFlash()
    {
        var hud = HudManager.Instance;
        var screen = hud ? hud.FullScreen : null;
        if (!screen) yield break;

        var message = CreateFlashMessage(hud);
        var wasActive = screen!.gameObject.activeSelf;
        screen.gameObject.SetActive(true);
        screen.enabled = true;
        var color = Palette.ImpostorRed;
        for (var time = 0f; time < FlashTime; time += Time.deltaTime)
        {
            if (!screen) break;

            var progress = time / FlashTime;
            color.a = Mathf.Clamp01((progress < 0.5f ? progress : 1f - progress) * 2f * 0.75f);
            screen.color = color;
            yield return null;
        }

        if (message) Object.Destroy(message!.gameObject);
        if (!screen) yield break;

        screen.color = Color.clear;
        screen.gameObject.SetActive(wasActive);
    }

    private static TMPro.TextMeshPro? CreateFlashMessage(HudManager hud)
    {
        var timer = hud.KillButton ? hud.KillButton.cooldownTimerText : null;
        if (!timer) return null;

        var message = Object.Instantiate(timer, hud.transform);
        message!.text = MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.AttemptFlash", "Failed Murder Attempt on Shielded Player");
        message.enableWordWrapping = false;
        message.transform.localScale = Vector3.one * 0.5f;
        message.transform.localPosition += new Vector3(0f, 2f, -69f);
        message.gameObject.SetActive(true);
        return message;
    }
}
