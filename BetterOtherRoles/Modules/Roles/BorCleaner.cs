using BetterOtherRoles.Buttons.Impostor;
using BetterOtherRoles.Modules.Bodies;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Cleaner (BetterOtherRoles 1.7.1 Cleaner, <see cref="CleanerRole"/>): the bodies it cleans, sent to everyone (RPC
///     cleanBody) and cleaned by <see cref="BorCleanedBodies"/>. A body dragged by an Undertaker cannot be cleaned
///     (<see cref="BorUndertaker"/>). Its clean button follows the kill timer
///     (BetterOtherRoles 1.7.1 Cleaner Button Sync, <see cref="SetKillTimerPostfix"/>).
/// </summary>
[HarmonyPatch]
public static class BorCleaner
{
    /// <summary>
    ///     Sends to everyone that the Cleaner cleans a body.
    /// </summary>
    /// <param name="cleaner">The Cleaner.</param>
    /// <param name="bodyId">The player of the body.</param>
    [MethodRpc((uint)BorRpc.CleanerClean)]
    public static void RpcClean(PlayerControl cleaner, byte bodyId)
    {
        Info($"[Cleaner] Clean RPC received from {(cleaner && cleaner.Data != null ? cleaner.Data.PlayerName : "?")} for body {bodyId} (alive Cleaner: {IsAliveCleaner(cleaner)})");
        if (!IsAliveCleaner(cleaner)) return;

        var body = Helpers.GetBodyById(bodyId);
        if (!body || body!.Reported)
            Warning($"[Cleaner] Clean refused: body {bodyId} {(body ? "already reported or cleaned" : "not found")}");
        if (!body || body!.Reported) return;

        if (BorUndertaker.IsDraggedByAnyone(body))
            Warning($"[Cleaner] Clean refused: body {bodyId} is dragged by an Undertaker");
        if (BorUndertaker.IsDraggedByAnyone(body)) return;

        Info($"[Cleaner] {cleaner.Data!.PlayerName} cleans the body of {bodyId}");
        // Gone at once (BetterOtherRoles 1.7.1), or already faded out during the time to clean.
        BorCleanedBodies.Clean(body, false);
        Summary.BorGameHistory.RecordClean(cleaner, bodyId);
    }

    /// <summary>
    ///     Sends to everyone that the Cleaner starts a clean that takes some time: the body fades out over it.
    /// </summary>
    /// <param name="cleaner">The Cleaner.</param>
    /// <param name="bodyId">The player of the body.</param>
    /// <param name="duration">The time to clean.</param>
    [MethodRpc((uint)BorRpc.CleanerFadeStart)]
    public static void RpcStartFade(PlayerControl cleaner, byte bodyId, float duration)
    {
        Info($"[Cleaner] Fade start RPC received for body {bodyId}, {duration} s (alive Cleaner: {IsAliveCleaner(cleaner)})");
        if (!IsAliveCleaner(cleaner)) return;

        var body = Helpers.GetBodyById(bodyId);
        if (body) BorCleanedBodies.StartFade(body!, duration);
    }

    /// <summary>
    ///     Sends to everyone that the clean is canceled: the body shows fully again.
    /// </summary>
    /// <param name="cleaner">The Cleaner.</param>
    /// <param name="bodyId">The player of the body.</param>
    [MethodRpc((uint)BorRpc.CleanerFadeCancel)]
    public static void RpcCancelFade(PlayerControl cleaner, byte bodyId)
    {
        Info($"[Cleaner] Fade cancel RPC received for body {bodyId}");
        var body = Helpers.GetBodyById(bodyId);
        if (body) BorCleanedBodies.CancelFade(body!);
    }

    /// <summary>
    ///     The clean button of the local Cleaner follows the kill timer (BetterOtherRoles 1.7.1 Cleaner Button Sync): one
    ///     cooldown for the kill and the clean.
    /// </summary>
    /// <param name="__instance">The player whose kill timer is set.</param>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
    [HarmonyPostfix]
    public static void SetKillTimerPostfix(PlayerControl __instance)
    {
        if (!__instance.AmOwner || __instance.Data == null || __instance.Data.Role is not CleanerRole) return;

        var button = CustomButtonSingleton<CleanerCleanButton>.Instance;
        // While cleaning, the button shows the time left of the clean (option): the kill timer runs under it.
        if (button.EffectActive) return;

        // Logged on a jump only (reset or clean), not at each tick.
        if (Mathf.Abs(button.Timer - __instance.killTimer) > 1f)
            Info($"[Cleaner] Clean button follows the kill timer: {button.Timer:0.##} -> {__instance.killTimer:0.##}");
        button.SetTimer(__instance.killTimer);
    }

    // Last state of the kill button of the local Cleaner, for the logs.
    private static bool? _killHidden;

    /// <summary>
    ///     Without <see cref="CleanerOptions.CanKillWithTeammate"/>, the kill button of the local living Cleaner is hidden
    ///     while another impostor is alive (TOU-Mira 1.7.9 JanitorKill). Not during a meeting, nor when the game hides
    ///     the buttons (the use button is then hidden too).
    /// </summary>
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix(HudManager __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (!IsAliveCleaner(local) || MeetingHud.Instance || !__instance.KillButton ||
            (!__instance.UseButton.isActiveAndEnabled && !__instance.PetButton.isActiveAndEnabled))
        {
            _killHidden = null;
            return;
        }

        var hidden = !OptionGroupSingleton<CleanerOptions>.Instance.CanKillWithTeammate.Value && OtherImpostorAlive(local);
        if (hidden != _killHidden)
            Info($"[Cleaner] Kill button {(hidden ? "hidden: another impostor is alive" : "shown")}");
        _killHidden = hidden;
        __instance.KillButton.ToggleVisible(!hidden);
    }

    private static bool OtherImpostorAlive(PlayerControl local)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player != local && player.Data != null && !player.Data.IsDead && !player.Data.Disconnected &&
                player.Data.Role && player.Data.Role.IsImpostor)
                return true;
        }

        return false;
    }

    private static bool IsAliveCleaner(PlayerControl? player) =>
        player && player!.Data != null && !player.Data.IsDead && player.Data.Role is CleanerRole;
}
