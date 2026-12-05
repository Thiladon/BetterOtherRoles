using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Portalmaker options, taken from BetterOtherRoles 1.7.1 (ids 391 to 395), with a start cooldown for the portal
///     placing (as every button here). The spawn chance is handled by MiraAPI (<see cref="PortalmakerRole.Configuration"/>).
/// </summary>
public sealed class PortalmakerOptions : AbstractRoleOptionGroup<PortalmakerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Portalmaker", "Portalmaker");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Portalmaker.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Portalmaker.StartCooldown");

    /// <summary>
    ///     Gets the cooldown of the portals, for every player.
    /// </summary>
    public ModdedNumberOption UsePortalCooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Portalmaker.UsePortalCooldown", 30f);

    /// <summary>
    ///     Gets whether the log shows the color type of the players (light or dark) instead of their names.
    /// </summary>
    public ModdedToggleOption LogOnlyColorType { get; } = new("BetterOtherRoles.Option.Portalmaker.LogOnlyColorType", true);

    /// <summary>
    ///     Gets whether the log shows how long before the meeting each player went through.
    /// </summary>
    public ModdedToggleOption LogShowsTime { get; } = new("BetterOtherRoles.Option.Portalmaker.LogShowsTime", true);

    /// <summary>
    ///     Gets whether the Portalmaker may go to a portal from anywhere.
    /// </summary>
    public ModdedToggleOption CanPortalFromAnywhere { get; } = new("BetterOtherRoles.Option.Portalmaker.CanPortalFromAnywhere", true);
}
