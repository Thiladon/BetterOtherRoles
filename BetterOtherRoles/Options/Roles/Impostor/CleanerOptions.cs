using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Cleaner options, taken from BetterOtherRoles 1.7.1 (id 261). No start cooldown of its own: the clean button shares
///     the kill timer, which starts from the kill start cooldown (<see cref="GameplayOptions.KillStartCooldown"/>). The
///     spawn chance is handled by MiraAPI (<see cref="CleanerRole.Configuration"/>).
/// </summary>
public sealed class CleanerOptions : AbstractRoleOptionGroup<CleanerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Cleaner", "Cleaner");

    /// <summary>
    ///     Gets the cooldown after a clean, of the clean button and of the kill (the kill cooldown of the game keeps
    ///     the kill timer under it).
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Cleaner.Cooldown", 30f);
}
