using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Neutral;

/// <summary>
///     Vulture options, taken from BetterOtherRoles 1.7.1 (ids 341 to 344), with a start cooldown and the vents of the
///     Jester (none, hiding only or moving too: <see cref="JesterOptions"/>). The spawn chance is handled by MiraAPI
///     (<see cref="VultureRole.Configuration"/>).
/// </summary>
public sealed class VultureOptions : AbstractRoleOptionGroup<VultureRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Vulture", "Vulture");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Vulture.Cooldown", 15f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Vulture.StartCooldown");

    /// <summary>
    ///     Gets the number of bodies the Vulture eats to win.
    /// </summary>
    public ModdedNumberOption BodiesToWin { get; } =
        new("BetterOtherRoles.Option.Vulture.BodiesToWin", 4f, 1f, 10f, 1f, MiraNumberSuffixes.None, "0");

    [ModdedToggleOption("BetterOtherRoles.Option.Vulture.ShowArrows")]
    public bool ShowArrows { get; set; } = true;

    /// <summary>
    ///     Gets what the Vulture can do with the vents (BetterOtherRoles 1.7.1: all the vents).
    /// </summary>
    public ModdedEnumOption<BorVentMode> VentMode { get; } =
        new("BetterOtherRoles.Option.Vulture.VentMode", BorVentMode.Full,
            ["BetterOtherRoles.Option.Jester.VentModeNone", "BetterOtherRoles.Option.Jester.VentModeHide", "BetterOtherRoles.Option.Jester.VentModeFull"]);

    /// <summary>
    ///     Gets a value indicating whether the Vulture can go into the vents.
    /// </summary>
    [MiraIgnore]
    public bool CanVent => VentMode.Value != BorVentMode.None;

    public ModdedNumberOption VentCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Vulture.VentCooldown", 0f, () => OptionGroupSingleton<VultureOptions>.Instance.CanVent);

    public ModdedNumberOption VentStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Vulture.VentStartCooldown", () => OptionGroupSingleton<VultureOptions>.Instance.CanVent);

    /// <summary>
    ///     Gets the longest time in the vents (0: no limit), then the Vulture goes out.
    /// </summary>
    public ModdedNumberOption VentDuration { get; } =
        new("BetterOtherRoles.Option.Vulture.VentDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0", zeroInfinity: true)
        {
            Visible = () => OptionGroupSingleton<VultureOptions>.Instance.CanVent,
        };

    /// <summary>
    ///     Gets whether the impostors see the vents outlined while the Vulture is in one (as for the Engineer).
    /// </summary>
    public ModdedToggleOption HighlightForImpostors { get; } = new("BetterOtherRoles.Option.Engineer.HighlightForImpostors", false)
    {
        Visible = () => OptionGroupSingleton<VultureOptions>.Instance.CanVent,
    };
}
