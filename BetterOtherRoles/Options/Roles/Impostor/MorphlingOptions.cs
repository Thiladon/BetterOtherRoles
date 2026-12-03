using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Morphling options, taken from BetterOtherRoles 1.7.1 (ids 21 and 22). The spawn chance is handled by MiraAPI
///     (<see cref="MorphlingRole.Configuration"/>).
/// </summary>
public sealed class MorphlingOptions : AbstractRoleOptionGroup<MorphlingRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Morphling", "Morphling");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Morphling.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Morphling.StartCooldown");

    /// <summary>
    ///     Gets how long the Morphling looks like its sample, in seconds.
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.Morphling.Duration", 10f, 1f, 20f, 0.5f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets whether the sample stays after a meeting (TOU-Mira 1.7.9; BetterOtherRoles 1.7.1 loses it).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Morphling.KeepSample")]
    public bool KeepSample { get; set; } = false;

    /// <summary>
    ///     Gets whether a click during the morph ends it (TOU-Mira 1.7.9 Unmorph).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Morphling.CanUnmorph")]
    public bool CanUnmorph { get; set; } = false;
}
