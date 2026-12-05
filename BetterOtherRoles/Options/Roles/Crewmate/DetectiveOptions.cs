using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Detective options, taken from BetterOtherRoles 1.7.1 (ids 121 to 125). The spawn chance is handled by MiraAPI
///     (<see cref="BorDetectiveRole.Configuration"/>).
/// </summary>
public sealed class DetectiveOptions : AbstractRoleOptionGroup<BorDetectiveRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Detective", "Detective");

    /// <summary>
    ///     Gets whether every footprint is grey.
    /// </summary>
    public ModdedToggleOption AnonymousFootprints { get; } = new("BetterOtherRoles.Option.Detective.AnonymousFootprints", false);

    /// <summary>
    ///     Gets the time between two footprints of a player.
    /// </summary>
    public ModdedNumberOption FootprintInterval { get; } =
        new("BetterOtherRoles.Option.Detective.FootprintInterval", 0.5f, 0.25f, 10f, 0.25f, MiraNumberSuffixes.Seconds, "0.00");

    /// <summary>
    ///     Gets how long a footprint stays.
    /// </summary>
    public ModdedNumberOption FootprintDuration { get; } =
        new("BetterOtherRoles.Option.Detective.FootprintDuration", 5f, 0.25f, 10f, 0.25f, MiraNumberSuffixes.Seconds, "0.00");

    /// <summary>
    ///     Gets how long after the death the report gives the name of the killer.
    /// </summary>
    public ModdedNumberOption ReportNameDuration { get; } =
        new("BetterOtherRoles.Option.Detective.ReportNameDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0");

    /// <summary>
    ///     Gets how long after the death the report gives the color type (lighter or darker) of the killer.
    /// </summary>
    public ModdedNumberOption ReportColorDuration { get; } =
        new("BetterOtherRoles.Option.Detective.ReportColorDuration", 20f, 0f, 120f, 2.5f, MiraNumberSuffixes.Seconds, "0.0");
}
