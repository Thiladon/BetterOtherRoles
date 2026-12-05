using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Witch options, taken from BetterOtherRoles 1.7.1 (ids 371 to 376 and 5014). The spawn chance is handled by
///     MiraAPI (<see cref="WitchRole.Configuration"/>).
/// </summary>
public sealed class WitchOptions : AbstractRoleOptionGroup<WitchRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Witch", "Witch");

    /// <summary>
    ///     Gets the spell cooldown (BetterOtherRoles 1.7.1: 30 s).
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Witch.Cooldown", 30f);

    /// <summary>
    ///     Gets the first spell cooldown (BetterOtherRoles 1.7.1: 15 s).
    /// </summary>
    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Witch.StartCooldown");

    /// <summary>
    ///     Gets the time added to the cooldown after each spell (BetterOtherRoles 1.7.1: 10 s).
    /// </summary>
    public ModdedNumberOption AdditionalCooldown { get; } =
        new("BetterOtherRoles.Option.Witch.AdditionalCooldown", 10f, 0f, 60f, 5f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets whether the Witch can spell the impostors too (BetterOtherRoles 1.7.1: no).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Witch.CanSpellAnyone")]
    public bool CanSpellAnyone { get; set; } = false;

    /// <summary>
    ///     Gets the time the Witch stays close to its target to cast the spell (BetterOtherRoles 1.7.1: 1 s).
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.Witch.Duration", 1f, 0f, 10f, 1f, MiraNumberSuffixes.Seconds);

    /// <summary>
    ///     Gets whether a spell also restarts the kill cooldown (BetterOtherRoles 1.7.1: yes).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Witch.TriggerBothCooldowns")]
    public bool TriggerBothCooldowns { get; set; } = true;

    /// <summary>
    ///     Gets whether voting out the Witch saves all the spelled players (BetterOtherRoles 1.7.1: yes).
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Witch.VoteSavesTargets")]
    public bool VoteSavesTargets { get; set; } = true;
}
