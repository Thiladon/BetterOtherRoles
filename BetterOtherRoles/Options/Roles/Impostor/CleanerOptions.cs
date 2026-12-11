using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Cleaner options, taken from BetterOtherRoles 1.7.1 (id 261), with ideas of the Janitor of TOU-Mira 1.7.9 (uses,
///     time to clean, kill with a teammate alive) whose defaults keep BetterOtherRoles 1.7.1. No start cooldown of its
///     own: the clean button shares the kill timer, which starts from the kill start cooldown
///     (<see cref="GameplayOptions.KillStartCooldown"/>). The spawn chance is handled by MiraAPI
///     (<see cref="CleanerRole.Configuration"/>).
/// </summary>
public sealed class CleanerOptions : AbstractRoleOptionGroup<CleanerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Cleaner", "Cleaner");

    /// <summary>
    ///     Gets the cooldown after a clean, of the clean button and of the kill (the kill cooldown of the game keeps
    ///     the kill timer under it).
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Cleaner.Cooldown", 30f);

    /// <summary>
    ///     Gets how many bodies the Cleaner may clean in a game, 0 for no limit (TOU-Mira 1.7.9 MaxClean).
    /// </summary>
    public ModdedNumberOption Uses { get; } =
        new("BetterOtherRoles.Option.Cleaner.Uses", 0f, 0f, 15f, 1f, "∞", "#", MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets how far a body may be cleaned: the report distance of the game (BetterOtherRoles 1.7.1), or one of the
    ///     kill distances.
    /// </summary>
    public ModdedEnumOption<CleanRange> Range { get; } =
        new("BetterOtherRoles.Option.Cleaner.Range", CleanRange.Report,
            ["BetterOtherRoles.Option.Cleaner.RangeReport", "BetterOtherRoles.Option.Cleaner.RangeLong",
                "BetterOtherRoles.Option.Cleaner.RangeMedium", "BetterOtherRoles.Option.Cleaner.RangeShort"]);

    /// <summary>
    ///     Gets how long a clean takes, 0 for an instant one (BetterOtherRoles 1.7.1; TOU-Mira 1.7.9 CleanDelay).
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.Cleaner.Duration", 0f, 0f, 10f, 0.5f, MiraNumberSuffixes.Seconds, "0.0");

    /// <summary>
    ///     Gets whether the body must stay in range while it is cleaned (TOU-Mira 1.7.9 always does).
    /// </summary>
    public ModdedToggleOption MustStayInRange { get; } = new("BetterOtherRoles.Option.Cleaner.MustStayInRange", true)
    {
        Visible = () => OptionGroupSingleton<CleanerOptions>.Instance.Duration.Value > 0f,
    };

    /// <summary>
    ///     Gets whether the Cleaner may not move while it cleans.
    /// </summary>
    public ModdedToggleOption MustStayStill { get; } = new("BetterOtherRoles.Option.Cleaner.MustStayStill", false)
    {
        Visible = () => OptionGroupSingleton<CleanerOptions>.Instance.Duration.Value > 0f,
    };

    /// <summary>
    ///     Gets whether the Cleaner may kill while another impostor is alive (TOU-Mira 1.7.9 JanitorKill).
    /// </summary>
    public ModdedToggleOption CanKillWithTeammate { get; } = new("BetterOtherRoles.Option.Cleaner.CanKillWithTeammate", true);

    /// <summary>
    ///     Gets the distance at which a body may be cleaned.
    /// </summary>
    /// <param name="local">The local player (the report distance is its own).</param>
    /// <returns>The distance.</returns>
    public float Distance(PlayerControl local) => Range.Value switch
    {
        CleanRange.LongKill => 2.5f,
        CleanRange.MediumKill => 1.8f,
        CleanRange.ShortKill => 1f,
        _ => local.MaxReportDistance,
    };
}

/// <summary>
///     How far the Cleaner may clean a body: the report distance (5), or the long, medium or short kill distance.
/// </summary>
public enum CleanRange
{
    Report,
    LongKill,
    MediumKill,
    ShortKill,
}
