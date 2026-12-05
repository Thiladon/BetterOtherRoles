using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Evil Guesser options, taken from BetterOtherRoles 1.7.1 Guesser (ids 312, 313 and 315). The spawn chance is
///     handled by MiraAPI (<see cref="EvilGuesserRole.Configuration"/>).
/// </summary>
public sealed class EvilGuesserOptions : AbstractRoleOptionGroup<EvilGuesserRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.EvilGuesser", "Evil Guesser");

    /// <summary>
    ///     Gets the number of guesses in the game.
    /// </summary>
    public ModdedNumberOption NumberOfShots { get; } =
        new("BetterOtherRoles.Option.EvilGuesser.NumberOfShots", 2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether several guesses can be made in the same meeting.
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.EvilGuesser.MultipleShotsPerMeeting")]
    public bool MultipleShotsPerMeeting { get; set; } = false;

    /// <summary>
    ///     Gets whether a right guess kills a shielded player.
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.EvilGuesser.KillsThroughShield")]
    public bool KillsThroughShield { get; set; } = true;

    /// <summary>
    ///     Gets whether the Spy is in the guess list (BetterOtherRoles 1.7.1 id 316).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.EvilGuesser.CanGuessSpy")]
    public bool CanGuessSpy { get; set; } = true;

    /// <summary>
    ///     Gets whether the Snitch leaves the guess list once a Snitch has done all its tasks (BetterOtherRoles 1.7.1 id 318).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.EvilGuesser.CantGuessSnitchTasksDone")]
    public bool CantGuessSnitchTasksDone { get; set; } = true;
}
