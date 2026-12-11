using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Undertaker (BetterOtherRoles 1.7.1): an impostor who drags the bodies to hide them (<see cref="BorUndertaker"/>,
///     <see cref="Buttons.Impostor.UndertakerDragButton"/>). It cannot kill while dragging a body
///     (<see cref="BorUndertaker.FindClosestTargetPostfix"/>).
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
}
