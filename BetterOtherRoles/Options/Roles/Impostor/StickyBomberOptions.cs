using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Sticky Bomber options, taken from BetterOtherRoles 1.7.1 (ids 5021 to 5031). The spawn chance is handled by
///     MiraAPI (<see cref="StickyBomberRole.Configuration"/>).
/// </summary>
public sealed class StickyBomberOptions : AbstractRoleOptionGroup<StickyBomberRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.StickyBomber", "Sticky Bomber");

    /// <summary>
    ///     Gets the cooldown of the bomb button, counted once the bomb is gone.
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.StickyBomber.Cooldown", 15f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.StickyBomber.StartCooldown");

    /// <summary>
    ///     Gets the time before the first carrier knows it has the bomb and may give it.
    /// </summary>
    public ModdedNumberOption FirstDelay { get; } =
        new("BetterOtherRoles.Option.StickyBomber.FirstDelay", 5f, 0f, 20f, 1f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets the same time for each carrier after the first one.
    /// </summary>
    public ModdedNumberOption OtherDelay { get; } =
        new("BetterOtherRoles.Option.StickyBomber.OtherDelay", 5f, 0f, 20f, 1f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets the time before the bomb explodes.
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.StickyBomber.Duration", 30f, 5f, 60f, 2.5f, MiraNumberSuffixes.Seconds);

    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.ShowTimer")]
    public bool ShowTimer { get; set; } = true;

    /// <summary>
    ///     Gets whether the other living impostors see who carries the bomb, as its Sticky Bomber (idea of the TOU-Mira
    ///     1.7.9 Bomber, AllImpsSeeBomb).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.ImpostorsSeeCarrier")]
    public bool ImpostorsSeeCarrier { get; set; } = true;

    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.CanReceiveBomb")]
    public bool CanReceiveBomb { get; set; } = false;

    /// <summary>
    ///     Gets whether a carrier may not give the bomb back to the one who just gave it (not in BetterOtherRoles 1.7.1).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.NoGiveBack")]
    public bool NoGiveBack { get; set; } = false;

    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.CanGiveBombToShielded")]
    public bool CanGiveBombToShielded { get; set; } = false;

    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.HasKillButton")]
    public bool HasKillButton { get; set; } = false;

    /// <summary>
    ///     Gets whether the kill timer and the bomb cooldown go together (only with the kill button).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.StickyBomber.TriggerBothCooldowns")]
    public bool TriggerBothCooldowns { get; set; } = false;
}
