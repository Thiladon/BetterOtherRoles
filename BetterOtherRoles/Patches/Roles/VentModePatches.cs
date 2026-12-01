using BetterOtherRoles.Roles;
using HarmonyLib;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     Vents set to "hide" (<see cref="IBorVentRole"/>): in a vent, the role stays in it, no arrows to the other vents
///     (TOU-Mira 1.7.9 JesterNoVentMovePatch).
/// </summary>
[HarmonyPatch(typeof(Vent), nameof(Vent.SetButtons))]
public static class VentModePatches
{
    [HarmonyPrefix]
    public static bool SetButtonsPrefix(bool enabled)
    {
        var local = PlayerControl.LocalPlayer;
        if (enabled) // TEMPORARY (debug logs)
            Info($"[VentMode] Vent arrows asked for {(local && local.Data != null ? local.Data.PlayerName : "?")}, mode: {(local && local.Data != null && local.Data.Role is IBorVentRole ventRole ? ventRole.VentMode.ToString() : "not a BOR vent role")} (hidden if Hide)");
        return !enabled || !local || local.Data == null || local.Data.Role is not IBorVentRole role || role.VentMode != BorVentMode.Hide;
    }
}
