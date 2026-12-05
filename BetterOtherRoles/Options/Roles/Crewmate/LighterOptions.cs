using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Lighter options, taken from BetterOtherRoles 1.7.1 (ids 111 to 113). The spawn chance is handled by MiraAPI
///     (<see cref="LighterRole.Configuration"/>).
/// </summary>
public sealed class LighterOptions : AbstractRoleOptionGroup<LighterRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Lighter", "Lighter");

    /// <summary>
    ///     Gets the vision of the Lighter when the lights are on, times the largest light radius of the map.
    /// </summary>
    public ModdedNumberOption VisionLightsOn { get; } =
        new("BetterOtherRoles.Option.Lighter.VisionLightsOn", 1.5f, 0.25f, 5f, 0.25f, MiraNumberSuffixes.Multiplier, "0.00");

    /// <summary>
    ///     Gets the vision of the Lighter when the lights are off, times the largest light radius of the map.
    /// </summary>
    public ModdedNumberOption VisionLightsOff { get; } =
        new("BetterOtherRoles.Option.Lighter.VisionLightsOff", 0.5f, 0.25f, 5f, 0.25f, MiraNumberSuffixes.Multiplier, "0.00");

    /// <summary>
    ///     Gets the width of the flashlight of the Lighter.
    /// </summary>
    public ModdedNumberOption FlashlightWidth { get; } =
        new("BetterOtherRoles.Option.Lighter.FlashlightWidth", 0.3f, 0.1f, 1f, 0.1f, MiraNumberSuffixes.Multiplier, "0.0");
}
