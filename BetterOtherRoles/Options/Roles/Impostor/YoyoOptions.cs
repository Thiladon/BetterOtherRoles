using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Yo-Yo options, taken from BetterOtherRoles 1.7.1 (ids 470 to 476). The spawn chance is handled by MiraAPI
///     (<see cref="YoyoRole.Configuration"/>).
/// </summary>
public sealed class YoyoOptions : AbstractRoleOptionGroup<YoyoRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Yoyo", "Yo-Yo");

    /// <summary>
    ///     Gets the cooldown of the mark.
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Yoyo.Cooldown", 20f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Yoyo.StartCooldown");

    /// <summary>
    ///     Gets the time away from the marked place before being brought back.
    /// </summary>
    public ModdedNumberOption BlinkDuration { get; } =
        new("BetterOtherRoles.Option.Yoyo.BlinkDuration", 20f, 2.5f, 120f, 2.5f, MiraNumberSuffixes.Seconds);

    [ModdedToggleOption("BetterOtherRoles.Option.Yoyo.MarkStaysOverMeeting")]
    public bool MarkStaysOverMeeting { get; set; } = true;

    [ModdedToggleOption("BetterOtherRoles.Option.Yoyo.HasAdminTable")]
    public bool HasAdminTable { get; set; } = true;

    public ModdedNumberOption AdminCooldown { get; } = BorCooldownOptions.Cooldown(
        "BetterOtherRoles.Option.Yoyo.AdminCooldown",
        20f,
        () => OptionGroupSingleton<YoyoOptions>.Instance.HasAdminTable);

    public ModdedNumberOption AdminStartCooldown { get; } = BorCooldownOptions.StartCooldown(
        "BetterOtherRoles.Option.Yoyo.AdminStartCooldown",
        () => OptionGroupSingleton<YoyoOptions>.Instance.HasAdminTable);

    /// <summary>
    ///     Gets the visibility of the silhouettes for the others, in percent (0: only the Yo-Yo and the dead see them).
    /// </summary>
    public ModdedNumberOption SilhouetteVisibility { get; } =
        new("BetterOtherRoles.Option.Yoyo.SilhouetteVisibility", 0f, 0f, 50f, 10f, MiraNumberSuffixes.Percent);
}
