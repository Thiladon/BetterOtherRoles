using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Chameleon options, taken from BetterOtherRoles 1.7.1 (ids 1090 to 1094).
/// </summary>
public sealed class ChameleonOptions : AbstractOptionGroup<ChameleonModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Chameleon");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 8;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<ChameleonOptions>.Instance.Chance);

    /// <summary>
    ///     Gets how long the Chameleon stays still before it starts fading, in seconds.
    /// </summary>
    public ModdedNumberOption HoldDuration { get; } =
        new("BetterOtherRoles.Option.Chameleon.HoldDuration", 3f, 1f, 10f, 0.5f, MiraNumberSuffixes.Seconds, "0.0");

    /// <summary>
    ///     Gets how long the fading lasts, in seconds.
    /// </summary>
    public ModdedNumberOption FadeDuration { get; } =
        new("BetterOtherRoles.Option.Chameleon.FadeDuration", 1f, 0.25f, 10f, 0.25f, MiraNumberSuffixes.Seconds, "0.00");

    /// <summary>
    ///     Gets the lowest visibility, in percent (BetterOtherRoles "0%" to "50%").
    /// </summary>
    public ModdedNumberOption MinVisibility { get; } =
        new("BetterOtherRoles.Option.Chameleon.MinVisibility", 0f, 0f, 50f, 10f, MiraNumberSuffixes.Percent, "0");
}
