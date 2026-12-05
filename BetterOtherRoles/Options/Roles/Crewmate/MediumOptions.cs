using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Medium options, taken from BetterOtherRoles 1.7.1 (ids 361 to 364), with a start cooldown (the start cooldowns of
///     the mod). The spawn chance is handled by MiraAPI (<see cref="MediumRole.Configuration"/>).
/// </summary>
public sealed class MediumOptions : AbstractRoleOptionGroup<MediumRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Medium", "Medium");

    /// <summary>
    ///     Gets the cooldown of the questioning.
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Medium.Cooldown", 30f);

    /// <summary>
    ///     Gets the cooldown of the questioning when the game starts.
    /// </summary>
    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Medium.StartCooldown");

    /// <summary>
    ///     Gets how long a questioning takes.
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.Medium.Duration", 3f, 0f, 15f, 1f, MiraNumberSuffixes.Seconds, "0");

    /// <summary>
    ///     Gets whether each soul can be questioned only once.
    /// </summary>
    public ModdedToggleOption OneTimeUse { get; } = new("BetterOtherRoles.Option.Medium.OneTimeUse", false);

    /// <summary>
    ///     Gets the chance that the answer tells how many players of a kind are alive.
    /// </summary>
    public ModdedNumberOption ChanceAdditionalInfo { get; } =
        new("BetterOtherRoles.Option.Medium.ChanceAdditionalInfo", 0f, 0f, 100f, 10f, MiraNumberSuffixes.Percent, "0");
}
