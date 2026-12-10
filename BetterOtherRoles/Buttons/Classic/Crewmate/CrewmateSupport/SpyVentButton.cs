using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Vent button of the Spy, with <see cref="SpyOptions.VentMode"/> (as the Jester): hide in a vent (BetterOtherRoles
///     1.7.1) or move between them, with a cooldown and a time limit.
/// </summary>
public sealed class SpyVentButton : BorVentButton
{
    protected override BorVentMode Mode => OptionGroupSingleton<SpyOptions>.Instance.VentMode.Value;

    public override float Cooldown => OptionGroupSingleton<SpyOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<SpyOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<SpyOptions>.Instance.VentDuration.Value;

    public override Color TextOutlineColor => BorColors.Spy;

    public override bool Enabled(RoleBehaviour? role) => role is SpyRole && OptionGroupSingleton<SpyOptions>.Instance.CanVent;
}
