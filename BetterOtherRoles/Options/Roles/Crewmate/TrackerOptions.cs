using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Tracker options, taken from BetterOtherRoles 1.7.1 (ids 201 to 206), with a start cooldown for the corpses
///     tracking (the start cooldowns of the mod). The spawn chance is handled by MiraAPI
///     (<see cref="BorTrackerRole.Configuration"/>).
/// </summary>
public sealed class TrackerOptions : AbstractRoleOptionGroup<BorTrackerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Tracker", "Tracker");

    /// <summary>
    ///     Gets the time between two updates of the place of the tracked player.
    /// </summary>
    public ModdedNumberOption UpdateInterval { get; } =
        new("BetterOtherRoles.Option.Tracker.UpdateInterval", 5f, 1f, 30f, 1f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets whether the Tracker chooses a new player after each meeting.
    /// </summary>
    public ModdedToggleOption ResetTargetAfterMeeting { get; } = new("BetterOtherRoles.Option.Tracker.ResetTargetAfterMeeting", false);

    /// <summary>
    ///     Gets whether the Tracker hears a sound when the tracked player dies (Town of Us Sonar).
    /// </summary>
    public ModdedToggleOption SoundOnTargetDeath { get; } = new("BetterOtherRoles.Option.Tracker.SoundOnTargetDeath", false);

    /// <summary>
    ///     Gets whether the Tracker can track the bodies of the round.
    /// </summary>
    public ModdedToggleOption CanTrackCorpses { get; } = new("BetterOtherRoles.Option.Tracker.CanTrackCorpses", true);

    /// <summary>
    ///     Gets the cooldown of the corpses tracking.
    /// </summary>
    public ModdedNumberOption CorpsesCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Tracker.CorpsesCooldown", 30f, () => OptionGroupSingleton<TrackerOptions>.Instance.CanTrackCorpses.Value);

    /// <summary>
    ///     Gets the cooldown of the corpses tracking when the game starts.
    /// </summary>
    public ModdedNumberOption CorpsesStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Tracker.CorpsesStartCooldown", () => OptionGroupSingleton<TrackerOptions>.Instance.CanTrackCorpses.Value);

    /// <summary>
    ///     Gets how long the bodies are tracked.
    /// </summary>
    public ModdedNumberOption CorpsesDuration { get; } =
        new("BetterOtherRoles.Option.Tracker.CorpsesDuration", 5f, 2.5f, 30f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")
        {
            Visible = () => OptionGroupSingleton<TrackerOptions>.Instance.CanTrackCorpses.Value,
        };

    /// <summary>
    ///     Gets how the Tracker learns where the tracked player is.
    /// </summary>
    public ModdedEnumOption<TrackerMethod> TrackingMethod { get; } =
        new("BetterOtherRoles.Option.Tracker.TrackingMethod", TrackerMethod.Arrow,
            ["BetterOtherRoles.Option.Tracker.MethodArrow", "BetterOtherRoles.Option.Tracker.MethodProximity",
                "BetterOtherRoles.Option.Tracker.MethodBoth"]);
}

/// <summary>
///     How the Tracker learns where the tracked player is.
/// </summary>
public enum TrackerMethod
{
    Arrow,
    Proximity,
    Both,
}
