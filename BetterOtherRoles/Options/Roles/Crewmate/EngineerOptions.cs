using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Engineer options, taken from BetterOtherRoles 1.7.1 (ids 91 and 92; 93, for the Jackal, is not ported). The spawn
///     chance is handled by MiraAPI (<see cref="BorEngineerRole.Configuration"/>).
/// </summary>
public sealed class EngineerOptions : AbstractRoleOptionGroup<BorEngineerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Engineer", "Engineer");

    /// <summary>
    ///     Gets how many sabotages the Engineer may fix from anywhere in a game.
    /// </summary>
    public ModdedNumberOption NumberOfFixes { get; } =
        new("BetterOtherRoles.Option.Engineer.NumberOfFixes", 1f, 1f, 3f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets how many tasks give the Engineer one more fix (Town of Us Fix Per Tasks); 0: never, as in
    ///     BetterOtherRoles.
    /// </summary>
    public ModdedNumberOption FixPerTasks { get; } =
        new("BetterOtherRoles.Option.Engineer.FixPerTasks", 0f, 0f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether the impostors see the vents outlined while the Engineer is in one.
    /// </summary>
    public ModdedToggleOption HighlightForImpostors { get; } = new("BetterOtherRoles.Option.Engineer.HighlightForImpostors", true);
}
