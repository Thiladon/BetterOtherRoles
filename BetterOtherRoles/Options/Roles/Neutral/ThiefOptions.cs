using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Neutral;

/// <summary>
///     Thief options, taken from BetterOtherRoles 1.7.1 (ids 401 to 404 and 5008), with a start cooldown and the vents of
///     the Jester (none, hiding only or moving too: <see cref="JesterOptions"/>). The option "Thief Can Guess To Steal A
///     Role" (id 405) comes with the Guesser. The spawn chance is handled by MiraAPI (<see cref="ThiefRole.Configuration"/>).
/// </summary>
public sealed class ThiefOptions : AbstractRoleOptionGroup<ThiefRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Thief", "Thief");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Thief.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Thief.StartCooldown");

    [ModdedToggleOption("BetterOtherRoles.Option.Thief.CanKillSheriff")]
    public bool CanKillSheriff { get; set; } = true;

    [ModdedToggleOption("BetterOtherRoles.Option.Thief.ImpostorVision")]
    public bool ImpostorVision { get; set; } = true;

    /// <summary>
    ///     Gets whether the player robbed keeps its team (it dies with its role, and may win with its team), instead of
    ///     becoming Fallen (a crewmate who never wins).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Thief.VictimKeepsTeam")]
    public bool VictimKeepsTeam { get; set; } = false;

    /// <summary>
    ///     Gets what the Thief can do with the vents (BetterOtherRoles 1.7.1: all the vents).
    /// </summary>
    public ModdedEnumOption<BorVentMode> VentMode { get; } =
        new("BetterOtherRoles.Option.Thief.VentMode", BorVentMode.Full,
            ["BetterOtherRoles.Option.Jester.VentModeNone", "BetterOtherRoles.Option.Jester.VentModeHide", "BetterOtherRoles.Option.Jester.VentModeFull"]);

    /// <summary>
    ///     Gets a value indicating whether the Thief can go into the vents.
    /// </summary>
    [MiraIgnore]
    public bool CanVent => VentMode.Value != BorVentMode.None;

    public ModdedNumberOption VentCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Thief.VentCooldown", 0f, () => OptionGroupSingleton<ThiefOptions>.Instance.CanVent);

    public ModdedNumberOption VentStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Thief.VentStartCooldown", () => OptionGroupSingleton<ThiefOptions>.Instance.CanVent);

    /// <summary>
    ///     Gets the longest time in the vents (0: no limit), then the Thief goes out.
    /// </summary>
    public ModdedNumberOption VentDuration { get; } =
        new("BetterOtherRoles.Option.Thief.VentDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0", zeroInfinity: true)
        {
            Visible = () => OptionGroupSingleton<ThiefOptions>.Instance.CanVent,
        };

    /// <summary>
    ///     Gets whether the impostors see the vents outlined while the Thief is in one (as for the Engineer).
    /// </summary>
    public ModdedToggleOption HighlightForImpostors { get; } = new("BetterOtherRoles.Option.Engineer.HighlightForImpostors", false)
    {
        Visible = () => OptionGroupSingleton<ThiefOptions>.Instance.CanVent,
    };
}
