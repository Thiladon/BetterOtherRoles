using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Security Guard options, taken from BetterOtherRoles 1.7.1 (ids 281 to 288), with a start cooldown (the start
///     cooldowns of the mod). The spawn chance is handled by MiraAPI (<see cref="SecurityGuardRole.Configuration"/>).
/// </summary>
public sealed class SecurityGuardOptions : AbstractRoleOptionGroup<SecurityGuardRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuard", "Security Guard");

    /// <summary>
    ///     Gets the cooldown of the screw button (seal a vent, place a camera).
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.SecurityGuard.Cooldown", 30f);

    /// <summary>
    ///     Gets the cooldown of the screw button when the game starts.
    /// </summary>
    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.SecurityGuard.StartCooldown");

    /// <summary>
    ///     Gets the screws of the game.
    /// </summary>
    public ModdedNumberOption TotalScrews { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.TotalScrews", 7f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the screws a camera costs.
    /// </summary>
    public ModdedNumberOption CamPrice { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.CamPrice", 2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the screws a sealed vent costs.
    /// </summary>
    public ModdedNumberOption VentPrice { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.VentPrice", 1f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets how long the cameras (door log on MIRA HQ) can be watched per charge.
    /// </summary>
    public ModdedNumberOption CamDuration { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.CamDuration", 10f, 2.5f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0");

    /// <summary>
    ///     Gets the most charges of the cameras (half of them at the start).
    /// </summary>
    public ModdedNumberOption CamMaxCharges { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.CamMaxCharges", 5f, 1f, 30f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the tasks to do for one more charge.
    /// </summary>
    public ModdedNumberOption CamRechargeTasks { get; } =
        new("BetterOtherRoles.Option.SecurityGuard.CamRechargeTasks", 3f, 1f, 10f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether the Security Guard cannot move while watching.
    /// </summary>
    public ModdedToggleOption CantMoveDuringCam { get; } = new("BetterOtherRoles.Option.SecurityGuard.CantMoveDuringCam", true);
}
