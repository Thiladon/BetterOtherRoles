using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Neutral;

/// <summary>
///     Jester options, taken from BetterOtherRoles 1.7.1 (ids 61 and 62), with the vents of TOU-Mira 1.7.9
///     (JesterOptions: CanVent, VentCooldown, VentDuration), hiding only or moving too. The spawn chance is handled by MiraAPI
///     (<see cref="JesterRole.Configuration"/>).
/// </summary>
public sealed class JesterOptions : AbstractRoleOptionGroup<JesterRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Jester", "Jester");

    [ModdedToggleOption("BetterOtherRoles.Option.Jester.CanCallEmergency")]
    public bool CanCallEmergency { get; set; } = true;

    [ModdedToggleOption("BetterOtherRoles.Option.Jester.ImpostorVision")]
    public bool ImpostorVision { get; set; } = false;

    /// <summary>
    ///     Gets what the Jester can do with the vents: nothing (BetterOtherRoles 1.7.1), hide in one without moving to
    ///     another one (TOU-Mira), or use them fully (moves between vents).
    /// </summary>
    public ModdedEnumOption<BorVentMode> VentMode { get; } =
        new("BetterOtherRoles.Option.Jester.VentMode", BorVentMode.None,
            ["BetterOtherRoles.Option.Jester.VentModeNone", "BetterOtherRoles.Option.Jester.VentModeHide", "BetterOtherRoles.Option.Jester.VentModeFull"]);

    /// <summary>
    ///     Gets a value indicating whether the Jester can go into the vents.
    /// </summary>
    [MiraIgnore]
    public bool CanVent => VentMode.Value != BorVentMode.None;

    public ModdedNumberOption VentCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Jester.VentCooldown", 15f, () => OptionGroupSingleton<JesterOptions>.Instance.CanVent);

    public ModdedNumberOption VentStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Jester.VentStartCooldown", () => OptionGroupSingleton<JesterOptions>.Instance.CanVent);

    /// <summary>
    ///     Gets the longest time in the vents (0: no limit), then the Jester goes out.
    /// </summary>
    public ModdedNumberOption VentDuration { get; } =
        new("BetterOtherRoles.Option.Jester.VentDuration", 45f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0", zeroInfinity: true)
        {
            Visible = () => OptionGroupSingleton<JesterOptions>.Instance.CanVent,
        };

    /// <summary>
    ///     Gets whether the impostors see the vents outlined while the Jester is in one (as for the Engineer).
    /// </summary>
    public ModdedToggleOption HighlightForImpostors { get; } = new("BetterOtherRoles.Option.Engineer.HighlightForImpostors", false)
    {
        Visible = () => OptionGroupSingleton<JesterOptions>.Instance.CanVent,
    };
}
