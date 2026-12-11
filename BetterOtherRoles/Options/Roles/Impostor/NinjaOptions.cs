using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Ninja options, taken from BetterOtherRoles 1.7.1 (ids 380 to 385 and 5013). The spawn chance is handled by MiraAPI
///     (<see cref="NinjaRole.Configuration"/>).
/// </summary>
public sealed class NinjaOptions : AbstractRoleOptionGroup<NinjaRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Ninja", "Ninja");

    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Ninja.Cooldown", 30f);

    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Ninja.StartCooldown");

    [ModdedToggleOption("BetterOtherRoles.Option.Ninja.KnowsTargetLocation")]
    public bool KnowsTargetLocation { get; set; } = true;

    public ModdedNumberOption TraceTime { get; } =
        new("BetterOtherRoles.Option.Ninja.TraceTime", 5f, 1f, 20f, 0.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption TraceColorTime { get; } =
        new("BetterOtherRoles.Option.Ninja.TraceColorTime", 2f, 0f, 20f, 0.5f, MiraNumberSuffixes.Seconds);

    public ModdedNumberOption InvisibleDuration { get; } =
        new("BetterOtherRoles.Option.Ninja.InvisibleDuration", 3f, 0f, 20f, 1f, MiraNumberSuffixes.Seconds);
}
