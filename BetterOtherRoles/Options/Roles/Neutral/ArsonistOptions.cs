using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Neutral;

/// <summary>
///     Arsonist options, taken from BetterOtherRoles 1.7.1 (ids 291, 292 and 5015). The spawn chance is handled by
///     MiraAPI (<see cref="ArsonistRole.Configuration"/>).
/// </summary>
public sealed class ArsonistOptions : AbstractRoleOptionGroup<ArsonistRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Arsonist", "Arsonist");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Arsonist.Cooldown", 12.5f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Arsonist.StartCooldown");

    /// <summary>
    ///     Gets the time the Arsonist stays close to its target to douse it.
    /// </summary>
    public ModdedNumberOption DouseDuration { get; } =
        new("BetterOtherRoles.Option.Arsonist.DouseDuration", 3f, 1f, 10f, 1f, MiraNumberSuffixes.Seconds);
}
