using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Spy options, taken from BetterOtherRoles 1.7.1 (ids 241 to 244). The spawn chance is handled by MiraAPI
///     (<see cref="SpyRole.Configuration"/>).
/// </summary>
public sealed class SpyOptions : AbstractRoleOptionGroup<SpyRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Spy", "Spy");

    /// <summary>
    ///     Gets whether the Sheriff kills the Spy (instead of dying).
    /// </summary>
    public ModdedToggleOption CanDieToSheriff { get; } = new("BetterOtherRoles.Option.Spy.CanDieToSheriff", false);

    /// <summary>
    ///     Gets whether the impostors can kill anyone, the other impostors included, while there is a Spy; otherwise
    ///     they cannot kill the Spy.
    /// </summary>
    public ModdedToggleOption ImpostorsCanKillAnyone { get; } = new("BetterOtherRoles.Option.Spy.ImpostorsCanKillAnyone", true);

    /// <summary>
    ///     Gets what the Spy can do with the vents (as the Jester): nothing (BetterOtherRoles 1.7.1 default), hide in one
    ///     (BetterOtherRoles Spy Can Enter Vents), or use them fully. No outline for the impostors: they would spot the Spy.
    /// </summary>
    public ModdedEnumOption<BorVentMode> VentMode { get; } =
        new("BetterOtherRoles.Option.Spy.VentMode", BorVentMode.None,
            ["BetterOtherRoles.Option.Jester.VentModeNone", "BetterOtherRoles.Option.Jester.VentModeHide", "BetterOtherRoles.Option.Jester.VentModeFull"]);

    /// <summary>
    ///     Gets a value indicating whether the Spy can go into the vents.
    /// </summary>
    [MiraIgnore]
    public bool CanVent => VentMode.Value != BorVentMode.None;

    public ModdedNumberOption VentCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Spy.VentCooldown", 0f, () => OptionGroupSingleton<SpyOptions>.Instance.CanVent);

    public ModdedNumberOption VentStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Spy.VentStartCooldown", () => OptionGroupSingleton<SpyOptions>.Instance.CanVent);

    /// <summary>
    ///     Gets the longest time in the vents (0: no limit, as in BetterOtherRoles), then the Spy goes out.
    /// </summary>
    public ModdedNumberOption VentDuration { get; } =
        new("BetterOtherRoles.Option.Spy.VentDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0", zeroInfinity: true)
        {
            Visible = () => OptionGroupSingleton<SpyOptions>.Instance.CanVent,
        };

    /// <summary>
    ///     Gets whether the Spy sees as far as the impostors.
    /// </summary>
    public ModdedToggleOption HasImpostorVision { get; } = new("BetterOtherRoles.Option.Spy.HasImpostorVision", false);
}
