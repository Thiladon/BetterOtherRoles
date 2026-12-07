using BetterOtherRoles.Modifiers.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Crewmate;

/// <summary>
///     Sunglasses options, taken from BetterOtherRoles 1.7.1 (ids 1050 to 1052).
/// </summary>
public sealed class SunglassesOptions : AbstractOptionGroup<SunglassesModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Sunglasses");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 2;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<SunglassesOptions>.Instance.Chance);

    /// <summary>
    ///     Gets how much the vision is reduced, in percent (BetterOtherRoles "-10%" to "-50%").
    /// </summary>
    public ModdedNumberOption VisionReduction { get; } =
        new("BetterOtherRoles.Option.Sunglasses.VisionReduction", 10f, 10f, 50f, 10f, MiraNumberSuffixes.Percent, "0");
}
