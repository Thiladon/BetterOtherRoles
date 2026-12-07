using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Bloody options, taken from BetterOtherRoles 1.7.1 (ids 1000 to 1002).
/// </summary>
public sealed class BloodyOptions : AbstractOptionGroup<BloodyModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Bloody");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 5;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<BloodyOptions>.Instance.Chance);

    /// <summary>
    ///     Gets how long the killer of the Bloody leaves a trail of blood, in seconds.
    /// </summary>
    public ModdedNumberOption TrailDuration { get; } =
        new("BetterOtherRoles.Option.Bloody.TrailDuration", 10f, 3f, 60f, 1f, MiraNumberSuffixes.Seconds, "0");
}
