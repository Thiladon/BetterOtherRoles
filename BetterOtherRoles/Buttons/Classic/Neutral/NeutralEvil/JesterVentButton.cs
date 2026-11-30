using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Vent button of the Jester (TOU-Mira 1.7.9 JesterVentButton), with <see cref="JesterOptions.VentMode"/>.
/// </summary>
public sealed class JesterVentButton : BorVentButton
{
    protected override BorVentMode Mode => OptionGroupSingleton<JesterOptions>.Instance.VentMode.Value;

    public override float Cooldown => OptionGroupSingleton<JesterOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<JesterOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<JesterOptions>.Instance.VentDuration.Value;

    public override Color TextOutlineColor => BorColors.Jester;

    public override bool Enabled(RoleBehaviour? role) => role is JesterRole && OptionGroupSingleton<JesterOptions>.Instance.CanVent;
}
