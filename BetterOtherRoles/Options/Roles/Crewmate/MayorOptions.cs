using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Mayor options, taken from BetterOtherRoles 1.7.1 (ids 81 to 85). The spawn chance is handled by MiraAPI
///     (<see cref="MayorRole.Configuration"/>).
/// </summary>
public sealed class MayorOptions : AbstractRoleOptionGroup<MayorRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Mayor", "Mayor");

    /// <summary>
    ///     Gets whether the Mayor sees the colors of the anonymous votes, once enough tasks are done.
    /// </summary>
    public ModdedToggleOption CanSeeVoteColors { get; } = new("BetterOtherRoles.Option.Mayor.CanSeeVoteColors", false);

    /// <summary>
    ///     Gets the tasks the Mayor must have completed to see the vote colors.
    /// </summary>
    public ModdedNumberOption TasksNeededToSeeVoteColors { get; } =
        new("BetterOtherRoles.Option.Mayor.TasksNeededToSeeVoteColors", 5f, 0f, 20f, 1f, MiraNumberSuffixes.None, "0")
        {
            Visible = () => OptionGroupSingleton<MayorOptions>.Instance.CanSeeVoteColors.Value,
        };

    /// <summary>
    ///     Gets whether the Mayor has a button calling an emergency meeting from anywhere.
    /// </summary>
    public ModdedToggleOption MeetingButton { get; } = new("BetterOtherRoles.Option.Mayor.MeetingButton", true);

    /// <summary>
    ///     Gets how many meetings the Mayor may call from anywhere in a game.
    /// </summary>
    public ModdedNumberOption RemoteMeetings { get; } =
        new("BetterOtherRoles.Option.Mayor.RemoteMeetings", 1f, 1f, 5f, 1f, MiraNumberSuffixes.None, "0")
        {
            Visible = () => OptionGroupSingleton<MayorOptions>.Instance.MeetingButton.Value,
        };

    /// <summary>
    ///     Gets whether the Mayor may choose to vote once: no, until it votes, or until the end of the vote.
    /// </summary>
    public ModdedEnumOption<MayorSingleVote> ChooseSingleVote { get; } =
        new("BetterOtherRoles.Option.Mayor.ChooseSingleVote", MayorSingleVote.Off,
            ["BetterOtherRoles.Option.Mayor.SingleVoteOff", "BetterOtherRoles.Option.Mayor.SingleVoteBeforeVoting",
                "BetterOtherRoles.Option.Mayor.SingleVoteUntilMeetingEnds"]);
}

/// <summary>
///     When the Mayor may switch its double vote off (BetterOtherRoles 1.7.1 Mayor Can Choose Single Vote).
/// </summary>
public enum MayorSingleVote
{
    Off,
    BeforeVoting,
    UntilMeetingEnds,
}
