using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Mini options, taken from BetterOtherRoles 1.7.1 (ids 1061 to 1063): one Mini per game.
/// </summary>
public sealed class MiniOptions : AbstractOptionGroup<MiniModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Mini");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 9;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption Quantity { get; } = BorModifierOptionUtils.Quantity(1f);

    /// <summary>
    ///     Gets how long the Mini takes to grow up, in seconds.
    /// </summary>
    public ModdedNumberOption GrowingUpDuration { get; } =
        new("BetterOtherRoles.Option.Mini.GrowingUpDuration", 400f, 100f, 1500f, 100f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets whether the Mini keeps growing during the meetings.
    /// </summary>
    public ModdedToggleOption GrowsUpInMeeting { get; } = new("BetterOtherRoles.Option.Mini.GrowsUpInMeeting", true);
}
