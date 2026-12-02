using BetterOtherRoles.Buttons.Impostor;
using BetterOtherRoles.Modules.Bodies;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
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
        BorCleanedBodies.Clean(body);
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
        // Logged on a jump only (reset or clean), not at each tick.
        if (Mathf.Abs(button.Timer - __instance.killTimer) > 1f)
            Info($"[Cleaner] Clean button follows the kill timer: {button.Timer:0.##} -> {__instance.killTimer:0.##}");
        button.SetTimer(__instance.killTimer);
    }

    private static bool IsAliveCleaner(PlayerControl? player) =>
        player && player!.Data != null && !player.Data.IsDead && player.Data.Role is CleanerRole;
}
