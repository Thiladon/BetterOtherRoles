using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Invert options, taken from BetterOtherRoles 1.7.1 (ids 1080 to 1082).
/// </summary>
public sealed class InvertOptions : AbstractOptionGroup<InvertModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Invert");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 7;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<InvertOptions>.Instance.Chance);

    /// <summary>
    ///     Gets how many meetings the controls stay inverted.
    /// </summary>
    public ModdedNumberOption Meetings { get; } =
        new("BetterOtherRoles.Option.Invert.Meetings", 3f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");
}
