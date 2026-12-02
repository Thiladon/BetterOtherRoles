using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Camouflager options, taken from BetterOtherRoles 1.7.1 (ids 31 and 32). The spawn chance is handled by MiraAPI
///     (<see cref="CamouflagerRole.Configuration"/>).
/// </summary>
public sealed class CamouflagerOptions : AbstractRoleOptionGroup<CamouflagerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Camouflager", "Camouflager");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Camouflager.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Camouflager.StartCooldown");

    /// <summary>
    ///     Gets how long the camouflage lasts.
    /// </summary>
    public ModdedNumberOption Duration { get; } =
        new("BetterOtherRoles.Option.Camouflager.Duration", 10f, 1f, 20f, 0.5f, MiraNumberSuffixes.Seconds, "0.0");
}
