using AmongUs.GameOptions;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Lighter (BetterOtherRoles 1.7.1 Lighter, <see cref="LighterRole"/>): its vision goes from
///     <see cref="LighterOptions.VisionLightsOff"/> to <see cref="LighterOptions.VisionLightsOn"/> as the lights do
///     (ShipStatusPatch), above every other change (Trickster lights out included, as BOR); the living Lighter has a
///     flashlight of <see cref="LighterOptions.FlashlightWidth"/> (IsFlashlightEnabledPatch, AdjustLight).
/// </summary>
[HarmonyPatch]
public static class BorLighter
{
    private static LighterOptions Options => OptionGroupSingleton<LighterOptions>.Instance;

    // Last, after the other vision changes: the Lighter's vision wins (BOR checks it first).
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void LightRadiusPostfix(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (!player || player.IsDead || player.Role is not LighterRole) return;

        var lights = 1f;
        if (__instance.Systems.TryGetValue(SystemTypes.Electrical, out var system))
        {
            var switches = system.TryCast<SwitchSystem>();
            if (switches != null)
                lights = switches.Value / 255f;
        }

        var crewMod = GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.CrewLightMod);
        var neutral = Mathf.Lerp(__instance.MinLightRadius, __instance.MaxLightRadius, lights) * crewMod;
        var unlerped = Mathf.InverseLerp(__instance.MinLightRadius, __instance.MaxLightRadius, neutral);
        __result = Mathf.Lerp(__instance.MaxLightRadius * Options.VisionLightsOff.Value, __instance.MaxLightRadius * Options.VisionLightsOn.Value, unlerped);
        LogVision(player, lights, __result); // Development Debug Log
    }

    // Development Debug Log
    private static float _lastRadius = -1f;

    // Development Debug Log
    private static void LogVision(NetworkedPlayerInfo player, float lights, float radius)
    {
        if (Mathf.Abs(_lastRadius - radius) < 0.05f) return;

        _lastRadius = radius;
        Info($"[Lighter] {player.PlayerName}: lights {lights:0.00}, vision {radius:0.00} (on x{Options.VisionLightsOn.Value}, off x{Options.VisionLightsOff.Value})");
    }

    // A flashlight for the local living Lighter (not in Hide and Seek, the game's own).
    [HarmonyPatch(typeof(PlayerControl), "IsFlashlightEnabled")]
    [HarmonyPrefix]
    public static bool IsFlashlightEnabledPrefix(ref bool __result)
    {
        if (GameOptionsManager.Instance.CurrentGameOptions.GameMode == GameModes.HideNSeek) return true;

        __result = HasFlashlight();
        return false;
    }

    // The flashlight of the Lighter with its width (option), instead of the size of the game.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.AdjustLighting))]
    [HarmonyPrefix]
    public static bool AdjustLightingPrefix(PlayerControl __instance)
    {
        if (!__instance.AmOwner || GameOptionsManager.Instance.CurrentGameOptions.GameMode == GameModes.HideNSeek || !HasFlashlight()) return true;

        Info($"[Lighter] Flashlight on, width {Options.FlashlightWidth.Value}"); // Development Debug Log
        __instance.SetFlashlightInputMethod();
        __instance.lightSource.SetupLightingForGameplay(true, Options.FlashlightWidth.Value, __instance.TargetFlashlight.transform);
        return false;
    }

    private static bool HasFlashlight()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && !local.Data.IsDead && local.Data.Role is LighterRole && !LobbyBehaviour.Instance;
    }
}
