using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Bounty Hunter options, taken from BetterOtherRoles 1.7.1 (ids 321 to 325). The spawn chance is handled by MiraAPI
///     (<see cref="BountyHunterRole.Configuration"/>).
/// </summary>
public sealed class BountyHunterOptions : AbstractRoleOptionGroup<BountyHunterRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.BountyHunter", "Bounty Hunter");

    /// <summary>
    ///     Gets the time after which the bounty changes.
    /// </summary>
    public ModdedNumberOption BountyDuration { get; } =
        new("BetterOtherRoles.Option.BountyHunter.BountyDuration", 60f, 10f, 180f, 10f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets the kill cooldown after killing the bounty.
    /// </summary>
    public ModdedNumberOption ReducedCooldown { get; } =
        new("BetterOtherRoles.Option.BountyHunter.ReducedCooldown", 2.5f, 0f, 30f, 2.5f, MiraNumberSuffixes.Seconds, "0.0");

    /// <summary>
    ///     Gets the time added to the kill cooldown after killing someone else than the bounty.
    /// </summary>
    public ModdedNumberOption PunishmentTime { get; } =
        new("BetterOtherRoles.Option.BountyHunter.PunishmentTime", 20f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0");

    [ModdedToggleOption("BetterOtherRoles.Option.BountyHunter.ShowArrow")]
    public bool ShowArrow { get; set; } = true;

    /// <summary>
    ///     Gets the time between two updates of the arrow towards the bounty.
    /// </summary>
    public ModdedNumberOption ArrowUpdateInterval { get; } =
        new("BetterOtherRoles.Option.BountyHunter.ArrowUpdateInterval", 15f, 2.5f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")
        {
            Visible = () => OptionGroupSingleton<BountyHunterOptions>.Instance.ShowArrow,
        };
}
