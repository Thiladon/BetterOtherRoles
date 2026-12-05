using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Detective (BetterOtherRoles 1.7.1): a crewmate who sees the footprints of the other players and learns something
///     about the killer when reporting a body (<see cref="BorDetective"/>). Not the Detective of the game (DetectiveRole,
///     off here): hence the name of the class.
/// </summary>
public sealed class BorDetectiveRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Detective";

    public Color RoleColor => BorColors.Detective;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
