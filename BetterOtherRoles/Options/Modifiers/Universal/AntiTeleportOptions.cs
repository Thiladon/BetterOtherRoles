using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Anti Teleport options, taken from BetterOtherRoles 1.7.1 (ids 1010 and 1011).
/// </summary>
public sealed class AntiTeleportOptions : AbstractOptionGroup<AntiTeleportModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("AntiTeleport");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 3;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<AntiTeleportOptions>.Instance.Chance);
}
