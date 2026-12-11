using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Vampire options, taken from BetterOtherRoles 1.7.1 (ids 41 to 43 and 5012). The spawn chance is handled by
///     MiraAPI (<see cref="VampireRole.Configuration"/>); the garlics are placed when the chance is above 0.
/// </summary>
public sealed class VampireOptions : AbstractRoleOptionGroup<VampireRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Vampire", "Vampire");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Vampire.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Vampire.StartCooldown");

    /// <summary>
    ///     Gets the time between the bite and the death of the player.
    /// </summary>
    public ModdedNumberOption KillDelay { get; } =
        new("BetterOtherRoles.Option.Vampire.KillDelay", 10f, 1f, 20f, 1f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets whether the Vampire may kill (instead of biting) a player near a garlic.
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Vampire.CanKillNearGarlics")]
    public bool CanKillNearGarlics { get; set; } = true;
}
