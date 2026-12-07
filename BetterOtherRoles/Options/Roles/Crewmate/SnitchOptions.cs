using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Snitch options, taken from BetterOtherRoles 1.7.1 (ids 219, 211, 212). The spawn chance is handled by MiraAPI
///     (<see cref="SnitchRole.Configuration"/>).
/// </summary>
public sealed class SnitchOptions : AbstractRoleOptionGroup<SnitchRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch", "Snitch");

    /// <summary>
    ///     Gets the tasks left at which the Snitch is revealed to its targets.
    /// </summary>
    public ModdedNumberOption LeftTasksForReveal { get; } =
        new("BetterOtherRoles.Option.Snitch.LeftTasksForReveal", 5f, 0f, 25f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets how the Snitch learns about its targets.
    /// </summary>
    public ModdedEnumOption<SnitchMode> Mode { get; } =
        new("BetterOtherRoles.Option.Snitch.Mode", SnitchMode.Chat,
            ["BetterOtherRoles.Option.Snitch.ModeChat", "BetterOtherRoles.Option.Snitch.ModeMap", "BetterOtherRoles.Option.Snitch.ModeChatAndMap"]);

    /// <summary>
    ///     Gets who the targets of the Snitch are.
    /// </summary>
    public ModdedEnumOption<SnitchTargets> Targets { get; } =
        new("BetterOtherRoles.Option.Snitch.Targets", SnitchTargets.EvilPlayers,
            ["BetterOtherRoles.Option.Snitch.TargetsEvil", "BetterOtherRoles.Option.Snitch.TargetsKillers"]);

    /// <summary>
    ///     Gets whether the living Snitch who did all its tasks sees an arrow to each living target (Town of Us).
    /// </summary>
    public ModdedToggleOption Arrows { get; } = new("BetterOtherRoles.Option.Snitch.Arrows", false);

    /// <summary>
    ///     Gets whether the living Snitch who did all its tasks sees the names of its targets in red, in game and in
    ///     meetings (Town of Us).
    /// </summary>
    public ModdedToggleOption RedNames { get; } = new("BetterOtherRoles.Option.Snitch.RedNames", false);
}

/// <summary>
///     How the Snitch learns about its targets.
/// </summary>
public enum SnitchMode
{
    Chat,
    Map,
    ChatAndMap,
}

/// <summary>
///     Who the targets of the Snitch are.
/// </summary>
public enum SnitchTargets
{
    /// <summary>The impostors and the neutrals.</summary>
    EvilPlayers,

    /// <summary>The impostors and the neutrals who kill.</summary>
    Killers,
}
