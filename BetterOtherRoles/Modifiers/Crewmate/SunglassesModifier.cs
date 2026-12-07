using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Crewmate;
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

    // After the Lighter (Priority.Last): BetterOtherRoles reduces the vision at the very end.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    [HarmonyPostfix]
    [HarmonyPriority(HarmonyLib.Priority.Last - 1)]
    public static void LightRadiusPostfix(NetworkedPlayerInfo player, ref float __result)
    {
        if (!player || player.IsDead || !player.Object || !player.Object.HasModifier<SunglassesModifier>()) return;

        __result *= 1f - OptionGroupSingleton<SunglassesOptions>.Instance.VisionReduction.Value / 100f;
    }
}
