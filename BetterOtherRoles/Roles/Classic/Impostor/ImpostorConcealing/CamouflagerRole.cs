using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Camouflager (BetterOtherRoles 1.7.1): an impostor who camouflages every player for a while: same grey look, no
///     name, cosmetics nor pet (<see cref="BorCamouflager"/>, <see cref="Buttons.Impostor.CamouflagerCamoButton"/>).
/// </summary>
public sealed class CamouflagerRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Camouflager";

    public Color RoleColor => BorColors.Camouflager;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    // Not a TOU-Mira 1.7.9 role: the closest alignment (as the Venerer's camouflage).
    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorConcealing;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
