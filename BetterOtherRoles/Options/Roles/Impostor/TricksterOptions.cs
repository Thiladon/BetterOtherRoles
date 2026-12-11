using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Trickster options, taken from BetterOtherRoles 1.7.1 (ids 251 to 253). The spawn chance is handled by MiraAPI
///     (<see cref="TricksterRole.Configuration"/>).
/// </summary>
public sealed class TricksterOptions : AbstractRoleOptionGroup<TricksterRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Trickster", "Trickster");

    /// <summary>
    ///     Gets the number of boxes in the game (TOU-Mira 1.7.9 Miner vents per game; BetterOtherRoles 1.7.1: 3). At least
    ///     2, the boxes being a ring of vents.
    /// </summary>
    public ModdedNumberOption BoxCount { get; } =
        new("BetterOtherRoles.Option.Trickster.BoxCount", 3f, 2f, 10f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the cooldown before placing another box.
    /// </summary>
    public ModdedNumberOption BoxCooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Trickster.BoxCooldown", 10f);

    public ModdedNumberOption BoxStartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Trickster.BoxStartCooldown");

    /// <summary>
    ///     Gets the cooldown of the lights out.
    /// </summary>
    public ModdedNumberOption LightsOutCooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Trickster.LightsOutCooldown", 30f);

    public ModdedNumberOption LightsOutStartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Trickster.LightsOutStartCooldown");

    /// <summary>
    ///     Gets how long the lights stay out.
    /// </summary>
    public ModdedNumberOption LightsOutDuration { get; } =
        new("BetterOtherRoles.Option.Trickster.LightsOutDuration", 15f, 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds);
}
