using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Trickster (BetterOtherRoles 1.7.1): an impostor who places jack-in-the-boxes, which become a vent network only it
///     uses after the next meeting, then turns the lights off (<see cref="BorTrickster"/>).
/// </summary>
public sealed class TricksterRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Trickster";

    public Color RoleColor => BorColors.Trickster;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorConcealing;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
