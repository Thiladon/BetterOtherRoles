using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Undertaker (BetterOtherRoles 1.7.1): an impostor who drags the bodies to hide them (<see cref="BorUndertaker"/>,
///     <see cref="Buttons.Impostor.UndertakerDragButton"/>). It cannot kill while dragging a body.
/// </summary>
public sealed class UndertakerRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Undertaker";

    public Color RoleColor => BorColors.Undertaker;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };

    // No kill target while dragging a body (BetterOtherRoles 1.7.1 impostorSetTarget): the kill button is greyed.
    public override PlayerControl FindClosestTarget() => BorUndertaker.IsDragging(Player) ? null! : base.FindClosestTarget();
}
