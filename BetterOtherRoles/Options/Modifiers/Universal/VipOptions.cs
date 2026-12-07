using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     VIP options, taken from BetterOtherRoles 1.7.1 (ids 1070 to 1072).
/// </summary>
public sealed class VipOptions : AbstractOptionGroup<VipModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Vip");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 4;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<VipOptions>.Instance.Chance);

    /// <summary>
    ///     Gets whether the flash at the VIP's death has the color of its team (white, red, blue), else yellow.
    /// </summary>
    public ModdedToggleOption ShowTeamColor { get; } = new("BetterOtherRoles.Option.Vip.ShowTeamColor", true);
}
