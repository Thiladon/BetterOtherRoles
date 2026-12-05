using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Spy options, taken from BetterOtherRoles 1.7.1 (ids 241 to 244). The spawn chance is handled by MiraAPI
///     (<see cref="SpyRole.Configuration"/>).
/// </summary>
public sealed class SpyOptions : AbstractRoleOptionGroup<SpyRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Spy", "Spy");

    /// <summary>
    ///     Gets whether the Sheriff kills the Spy (instead of dying).
    /// </summary>
    public ModdedToggleOption CanDieToSheriff { get; } = new("BetterOtherRoles.Option.Spy.CanDieToSheriff", false);

    /// <summary>
    ///     Gets whether the impostors can kill anyone, the other impostors included, while there is a Spy; otherwise
    ///     they cannot kill the Spy.
    /// </summary>
    public ModdedToggleOption ImpostorsCanKillAnyone { get; } = new("BetterOtherRoles.Option.Spy.ImpostorsCanKillAnyone", true);

    /// <summary>
    ///     Gets whether the Spy can hide in the vents.
    /// </summary>
    public ModdedToggleOption CanEnterVents { get; } = new("BetterOtherRoles.Option.Spy.CanEnterVents", false);

    /// <summary>
    ///     Gets whether the Spy sees as far as the impostors.
    /// </summary>
    public ModdedToggleOption HasImpostorVision { get; } = new("BetterOtherRoles.Option.Spy.HasImpostorVision", false);
}
