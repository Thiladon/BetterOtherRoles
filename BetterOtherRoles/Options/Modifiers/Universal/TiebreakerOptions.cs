using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Tie Breaker options, taken from BetterOtherRoles 1.7.1 (id 1020): one player only.
/// </summary>
public sealed class TiebreakerOptions : AbstractOptionGroup<TiebreakerModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Tiebreaker");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 1;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption Quantity { get; } = BorModifierOptionUtils.Quantity(1f);
}
