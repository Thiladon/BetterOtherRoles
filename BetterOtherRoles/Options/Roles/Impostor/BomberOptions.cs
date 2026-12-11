using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Bomber options, taken from BetterOtherRoles 1.7.1 (ids 461 to 466). Distances are in BetterOtherRoles tenths of a
///     unit (50 = 5 units). The spawn chance is handled by MiraAPI (<see cref="BomberRole.Configuration"/>).
/// </summary>
public sealed class BomberOptions : AbstractRoleOptionGroup<BomberRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Bomber", "Bomber");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Bomber.Cooldown", 15f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Bomber.StartCooldown");

    /// <summary>
    ///     Gets the time an active bomb takes to explode.
    /// </summary>
    public ModdedNumberOption DestructionTime { get; } =
        new("BetterOtherRoles.Option.Bomber.DestructionTime", 20f, 2.5f, 120f, 2.5f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets the radius of the explosion, in tenths of a unit.
    /// </summary>
    public ModdedNumberOption DestructionRange { get; } =
        new("BetterOtherRoles.Option.Bomber.DestructionRange", 50f, 5f, 150f, 5f, MiraNumberSuffixes.None);

    /// <summary>
    ///     Gets the distance the bomb is heard from, in tenths of a unit.
    /// </summary>
    public ModdedNumberOption HearRange { get; } =
        new("BetterOtherRoles.Option.Bomber.HearRange", 60f, 5f, 150f, 5f, MiraNumberSuffixes.None);

    public ModdedNumberOption DefuseDuration { get; } =
        new("BetterOtherRoles.Option.Bomber.DefuseDuration", 3f, 0.5f, 30f, 0.5f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets the time after the planting when the bomb is seen by everyone and starts its countdown.
    /// </summary>
    public ModdedNumberOption ActiveAfter { get; } =
        new("BetterOtherRoles.Option.Bomber.ActiveAfter", 3f, 0.5f, 15f, 0.5f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets whether the other impostors see the bomb as soon as it is planted, as its Bomber (TOU-Mira 1.7.9
    ///     AllImpsSeeBomb); otherwise they see it once it is active, as everyone.
    /// </summary>
    public ModdedToggleOption ImpostorsSeeBomb { get; } = new("BetterOtherRoles.Option.Bomber.ImpostorsSeeBomb", true);
}
