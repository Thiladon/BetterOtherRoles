using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Bait options, taken from BetterOtherRoles 1.7.1 (ids 1030 to 1034).
/// </summary>
public sealed class BaitOptions : AbstractOptionGroup<BaitModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Bait");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 6;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption? Quantity { get; } =
        BorModifierOptionUtils.Quantity(() => OptionGroupSingleton<BaitOptions>.Instance.Chance);

    /// <summary>
    ///     Gets the shortest delay before the killer reports the Bait, in seconds.
    /// </summary>
    public ModdedNumberOption ReportDelayMin { get; } =
        new("BetterOtherRoles.Option.Bait.ReportDelayMin", 0f, 0f, 10f, 1f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets the longest delay before the killer reports the Bait, in seconds.
    /// </summary>
    public ModdedNumberOption ReportDelayMax { get; } =
        new("BetterOtherRoles.Option.Bait.ReportDelayMax", 0f, 0f, 10f, 1f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets whether the killer of the Bait sees an orange flash.
    /// </summary>
    public ModdedToggleOption KillFlash { get; } = new("BetterOtherRoles.Option.Bait.KillFlash", true);
}
