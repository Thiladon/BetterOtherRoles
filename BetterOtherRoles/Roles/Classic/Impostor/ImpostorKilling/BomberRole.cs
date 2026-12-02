using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Bomber (BetterOtherRoles 1.7.1): an impostor who plants a bomb that explodes after a delay and kills every player
///     around it; any player close to an active bomb can defuse it (<see cref="BorBomber"/>,
///     <see cref="Buttons.Impostor.BomberPlantButton"/>, <see cref="Buttons.Impostor.BomberDefuseButton"/>).
/// </summary>
public sealed class BomberRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Bomber";

    public Color RoleColor => BorColors.Bomber;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
