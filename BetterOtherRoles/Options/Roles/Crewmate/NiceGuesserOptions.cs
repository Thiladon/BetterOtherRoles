using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Nice Guesser options, taken from BetterOtherRoles 1.7.1 Guesser (ids 312, 313 and 315, shared there with the Evil
///     Guesser). The spawn chance is handled by MiraAPI (<see cref="NiceGuesserRole.Configuration"/>).
/// </summary>
public sealed class NiceGuesserOptions : AbstractRoleOptionGroup<NiceGuesserRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.NiceGuesser", "Nice Guesser");

    /// <summary>
    ///     Gets the number of guesses in the game.
    /// </summary>
    public ModdedNumberOption NumberOfShots { get; } =
        new("BetterOtherRoles.Option.NiceGuesser.NumberOfShots", 2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether several guesses can be made in the same meeting.
    /// </summary>
    public ModdedToggleOption MultipleShotsPerMeeting { get; } = new("BetterOtherRoles.Option.NiceGuesser.MultipleShotsPerMeeting", false);

    /// <summary>
    ///     Gets whether a right guess kills a shielded player.
    /// </summary>
    public ModdedToggleOption KillsThroughShield { get; } = new("BetterOtherRoles.Option.NiceGuesser.KillsThroughShield", true);

    /// <summary>
    ///     Gets whether the Snitch leaves the guess list once a Snitch has done all its tasks (BetterOtherRoles 1.7.1 id 318).
    /// </summary>
    public ModdedToggleOption CantGuessSnitchTasksDone { get; } = new("BetterOtherRoles.Option.NiceGuesser.CantGuessSnitchTasksDone", true);
}
