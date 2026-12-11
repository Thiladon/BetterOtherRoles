using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Ninja (BetterOtherRoles 1.7.1): an impostor who marks a player, then goes to it and kills it, invisible for a
///     short time (<see cref="BorNinja"/>, <see cref="Buttons.Impostor.NinjaButton"/>).
/// </summary>
public sealed class NinjaRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Ninja";

    public Color RoleColor => BorColors.Ninja;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
