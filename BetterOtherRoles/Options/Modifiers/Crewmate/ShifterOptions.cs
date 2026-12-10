using BetterOtherRoles.Modifiers.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Crewmate;

/// <summary>
///     Shifter options, taken from BetterOtherRoles 1.7.1 (id 1100): one Shifter per game.
/// </summary>
public sealed class ShifterOptions : AbstractOptionGroup<ShifterModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Shifter");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 10;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption Quantity { get; } = BorModifierOptionUtils.Quantity(1f);

    /// <summary>
    ///     Gets whether the Shifter takes the role of a neutral it chose (the neutral gets its role) instead of dying.
    /// </summary>
    public ModdedToggleOption CanShiftNeutral { get; } = new("BetterOtherRoles.Option.Shifter.CanShiftNeutral", false);

    /// <summary>
    ///     Gets whether the Shifter takes the role of an impostor it chose (the impostor gets its role) instead of dying.
    /// </summary>
    public ModdedToggleOption CanShiftImpostor { get; } = new("BetterOtherRoles.Option.Shifter.CanShiftImpostor", false);
}
