using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Vent button of the Spy, with <see cref="SpyOptions.CanEnterVents"/>: into a vent, without moving to another one
///     (BetterOtherRoles 1.7.1); no cooldown, no time limit.
/// </summary>
public sealed class SpyVentButton : BorVentButton
{
    protected override BorVentMode Mode => BorVentMode.Hide;

    public override float Cooldown => 0f;

    public override Color TextOutlineColor => BorColors.Spy;

    public override bool Enabled(RoleBehaviour? role) => role is SpyRole && OptionGroupSingleton<SpyOptions>.Instance.CanEnterVents.Value;
}
