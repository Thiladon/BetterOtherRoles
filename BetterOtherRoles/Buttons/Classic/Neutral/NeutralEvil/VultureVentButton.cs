using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Vent button of the Vulture (BetterOtherRoles 1.7.1: Vulture Can Use Vents), with <see cref="VultureOptions.VentMode"/>.
/// </summary>
public sealed class VultureVentButton : BorVentButton
{
    protected override BorVentMode Mode => OptionGroupSingleton<VultureOptions>.Instance.VentMode.Value;

    public override float Cooldown => OptionGroupSingleton<VultureOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<VultureOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<VultureOptions>.Instance.VentDuration.Value;

    public override Color TextOutlineColor => BorColors.Vulture;

    public override bool Enabled(RoleBehaviour? role) => role is VultureRole && OptionGroupSingleton<VultureOptions>.Instance.CanVent;
}
