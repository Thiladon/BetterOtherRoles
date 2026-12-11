using BetterOtherRoles.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers.Universal;

/// <summary>
///     Lovers options, taken from BetterOtherRoles 1.7.1 (ids 1040 to 1043): one couple per game. Three options added
///     (TOU-Mira 1.7.9 ideas): the Lovers may kill each other, a killer Lover may kill its own team, and the neutral roles
///     may be Lovers; by default as BetterOtherRoles.
/// </summary>
public sealed class LoversOptions : AbstractOptionGroup<LoversModifier>, IBorModifierOptions
{
    public override string GroupName => BorModifierOptionUtils.GroupName("Lovers");

    public override Color GroupColor => BorModifierOptionUtils.GroupColor;

    public override uint GroupPriority => 11;

    public ModdedNumberOption Chance { get; } = BorModifierOptionUtils.Chance();

    public ModdedNumberOption Quantity { get; } = BorModifierOptionUtils.Quantity(2f, 2f);

    /// <summary>
    ///     Gets the chance that one Lover is an impostor, in percent.
    /// </summary>
    public ModdedNumberOption ImpostorLoverChance { get; } =
        new("BetterOtherRoles.Option.Lovers.ImpostorLoverChance", 0f, 0f, 100f, 10f, MiraNumberSuffixes.Percent, "0");

    /// <summary>
    ///     Gets whether a Lover dies with the other one.
    /// </summary>
    public ModdedToggleOption BothDie { get; } = new("BetterOtherRoles.Option.Lovers.BothDie", true);

    /// <summary>
    ///     Gets whether the Lovers have their own chat.
    /// </summary>
    public ModdedToggleOption EnableChat { get; } = new("BetterOtherRoles.Option.Lovers.EnableChat", true);

    /// <summary>
    ///     Gets whether a Lover may kill the other one (BetterOtherRoles: yes).
    /// </summary>
    public ModdedToggleOption CanKillEachOther { get; } = new("BetterOtherRoles.Option.Lovers.CanKillEachOther", true);

    /// <summary>
    ///     Gets whether an impostor Lover may kill the other impostors (BetterOtherRoles: no).
    /// </summary>
    public ModdedToggleOption KillerCanKillTeammates { get; } = new("BetterOtherRoles.Option.Lovers.KillerCanKillTeammates", false);

    /// <summary>
    ///     Gets whether the neutral roles may be Lovers (BetterOtherRoles: yes).
    /// </summary>
    public ModdedToggleOption NeutralsCanBeLovers { get; } = new("BetterOtherRoles.Option.Lovers.NeutralsCanBeLovers", true);
}
