using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Trapper (BetterOtherRoles 1.7.1): a crewmate who places traps that hold the players who step in them, and learns
///     who they were once a trap is full (<see cref="BorTrapper"/>).
/// </summary>
public sealed class TrapperRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Trapper";

    public Color RoleColor => BorColors.Trapper;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
