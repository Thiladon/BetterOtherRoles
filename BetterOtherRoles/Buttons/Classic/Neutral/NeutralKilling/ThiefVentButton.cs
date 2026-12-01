using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Vent button of the Thief (BetterOtherRoles 1.7.1: Thief Can Use Vents), with <see cref="ThiefOptions.VentMode"/>.
/// </summary>
public sealed class ThiefVentButton : BorVentButton
{
    protected override BorVentMode Mode => OptionGroupSingleton<ThiefOptions>.Instance.VentMode.Value;

    public override float Cooldown => OptionGroupSingleton<ThiefOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<ThiefOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<ThiefOptions>.Instance.VentDuration.Value;

    public override Color TextOutlineColor => BorColors.Thief;

    public override bool Enabled(RoleBehaviour? role) => role is ThiefRole && OptionGroupSingleton<ThiefOptions>.Instance.CanVent;
}
