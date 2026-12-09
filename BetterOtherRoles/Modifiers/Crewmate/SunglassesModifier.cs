using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Crewmate;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;

namespace BetterOtherRoles.Modifiers.Crewmate;

/// <summary>
///     Sunglasses (BetterOtherRoles 1.7.1): crewmates only, their vision is reduced by
///     <see cref="SunglassesOptions.VisionReduction"/>, after every other vision change (ShipStatusPatch).
/// </summary>
[HarmonyPatch]
public sealed class SunglassesModifier : BorGameModifier
{
    public override string IdPart => "Sunglasses";

    public override IBorModifierOptions Options => OptionGroupSingleton<SunglassesOptions>.Instance;

    public override bool CrewmatesOnly => true;

    // Never on the Lighter: its vision is its role.
    public override bool IsValidRole(RoleBehaviour role) => role is not LighterRole;

    // After the Lighter (Priority.Last): BetterOtherRoles reduces the vision at the very end.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    [HarmonyPostfix]
    [HarmonyPriority(HarmonyLib.Priority.Last - 1)]
    public static void LightRadiusPostfix(NetworkedPlayerInfo player, ref float __result)
    {
        if (!player || player.IsDead || !player.Object || !player.Object.HasModifier<SunglassesModifier>()) return;

        // With the vision of the impostors (Spy option), BetterOtherRoles returns before the Sunglasses: no reduction.
        // Nor for a player who became the Lighter afterwards (Shifter, /set): never given to it.
        if (player.Role is IHasImpostorVision { HasImpostorVision: true } or LighterRole)
        {
            LogVision(player, __result, __result);
            return;
        }

        var before = __result;
        __result *= 1f - OptionGroupSingleton<SunglassesOptions>.Instance.VisionReduction.Value / 100f;
        LogVision(player, before, __result);
    }

    // Development Debug Log
    private static readonly Dictionary<byte, float> LastRadius = [];

    // Development Debug Log
    private static void LogVision(NetworkedPlayerInfo player, float before, float after)
    {
        if (LastRadius.TryGetValue(player.PlayerId, out var last) && Mathf.Abs(last - after) < 0.01f) return;

        LastRadius[player.PlayerId] = after;
        Info($"[Sunglasses] {player.PlayerName} ({(player.Role ? player.Role.NiceName : "no role")}): vision {before:0.00} -> {after:0.00} (-{OptionGroupSingleton<SunglassesOptions>.Instance.VisionReduction.Value}%{(before == after ? ", impostor vision or Lighter: not reduced" : "")})");
    }
}
