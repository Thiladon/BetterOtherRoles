using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Morphling (BetterOtherRoles 1.7.1): an impostor who samples a player, then looks like it for a while
///     (<see cref="BorMorphling"/>, <see cref="Buttons.Impostor.MorphlingMorphButton"/>).
/// </summary>
public sealed class MorphlingRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Morphling";

    public Color RoleColor => BorColors.Morphling;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorConcealing;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
