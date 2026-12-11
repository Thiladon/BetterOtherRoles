using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Crewmate;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;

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
        if (player.Role is IHasImpostorVision { HasImpostorVision: true } or LighterRole) return;

        __result *= 1f - OptionGroupSingleton<SunglassesOptions>.Instance.VisionReduction.Value / 100f;
    }
}
