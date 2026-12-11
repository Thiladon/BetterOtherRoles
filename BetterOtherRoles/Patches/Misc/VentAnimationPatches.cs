using BetterOtherRoles.Options;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     Vent animations hidden (TOU-Mira 1.7.9 HideVentAnimationNotInVision, <see cref="GameplayOptions.HideVentAnimations"/>),
///     every map: when another player goes in or out of a vent, its lid only moves for a living player who sees a part of
///     the vent (in Same room, only from the room of the vent), or sees it on a cam watched now (<see cref="BorSight"/>).
///     TOU checks the player against the walls, from its feet only. The player who vents and the dead always see it, as the other
///     impostors do for an impostor if <see cref="GameplayOptions.ImpostorsSeeHiddenVentAnimations"/> is on;
///     nothing changes in the lobby, without shadows or in Hide and Seek.
/// </summary>
[HarmonyPatch(typeof(Vent))]
public static class VentAnimationPatches
{
    [HarmonyPatch(nameof(Vent.EnterVent))]
    [HarmonyPrefix]
    public static bool EnterVentPrefix(Vent __instance, PlayerControl pc)
    {
        return !__instance.EnterVentAnim || IsShown(__instance, pc);
    }

    // A coroutine: skipped, the player reappears without waiting for the lid.
    [HarmonyPatch(nameof(Vent.ExitVent))]
    [HarmonyPrefix]
    public static bool ExitVentPrefix(Vent __instance, PlayerControl pc)
    {
        return !__instance.ExitVentAnim || IsShown(__instance, pc);
    }

    private static VentSight Mode() => OptionGroupSingleton<GameplayOptions>.Instance.HideVentAnimations.Value;

    private static bool IsShown(Vent vent, PlayerControl pc)
    {
        var mode = Mode();
        if (mode == VentSight.Never || !pc || pc.AmOwner) return true;

        var local = PlayerControl.LocalPlayer;
        var hud = HudManager.InstanceExists ? HudManager.Instance : null;
        if (!ShipStatus.Instance || LobbyBehaviour.Instance || !local || local.Data == null || local.Data.IsDead ||
            !hud || !hud!.ShadowQuad || !hud.ShadowQuad.gameObject.activeInHierarchy ||
            (GameManager.Instance && GameManager.Instance.IsHideAndSeek()))
            return true;
        if (OptionGroupSingleton<GameplayOptions>.Instance.ImpostorsSeeHiddenVentAnimations.Value && pc.Data &&
            pc.Data.Role && pc.Data.Role.IsImpostor && local.Data.Role && local.Data.Role.IsImpostor)
        {
            return true;
        }

        var bounds = vent.myRend ? vent.myRend.bounds : new Bounds(vent.transform.position, Vector3.one * 0.5f);
        var room = mode != VentSight.SameRoom || BorSight.InSameRoom(local.GetTruePosition(), vent.transform.position);
        // The shadows of The Fungle (stencil test GreaterEqual, _Mask 7) do not cover its vents, though they are drawn
        // behind them like on the other maps: a vent barely in the light (a corner at its fading edge) is seen whole
        // there, so its center must be well in the light. The shadows cannot be set like on The Skeld (Equal, _Mask 3):
        // it takes away all the fog of the map.
        var fungle = ShipStatus.Instance.Type == ShipStatus.MapType.Fungle;
        var sight = room && (fungle ? BorSight.InSight(bounds.center, FungleVentReach) : BorSight.InSight(bounds));
        if (sight && fungle && InSporeCloud(bounds.center)) sight = false;
        return sight || BorSight.OnWatchedCams(bounds);
    }

    // Share of the light where the center of a vent of The Fungle must be.
    private const float FungleVentReach = 0.85f;

    // Share of the sprite of a spore cloud (around its center) that really hides: the sprite has empty edges.
    private const float SporeCloudReach = 0.8f;

    /// <summary>
    ///     The spore cloud of a mushroom of The Fungle hides the players in it, but the vents are drawn above it: the
    ///     animation of a vent in an active cloud is hidden from everyone, even from a player in this cloud.
    /// </summary>
    private static bool InSporeCloud(Vector2 vent)
    {
        foreach (var mushroom in UnityEngine.Object.FindObjectsOfType<Mushroom>())
        {
            var spores = mushroom.spores;
            if (!spores || !spores.enabled) continue;

            var cloud = spores.bounds;
            var center = (Vector2)cloud.center;
            var radius = Mathf.Min(cloud.extents.x, cloud.extents.y) * SporeCloudReach;
            if (Vector2.Distance(vent, center) <= radius) return true;
        }
        return false;
    }
}
