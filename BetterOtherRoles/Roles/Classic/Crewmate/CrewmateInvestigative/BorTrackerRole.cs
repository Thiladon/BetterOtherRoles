using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Tracker (BetterOtherRoles 1.7.1): a crewmate who tracks one player with an arrow and / or a proximity detector,
///     and the bodies of the round for a while (<see cref="BorTracker"/>). Not the Tracker of the game (TrackerRole, off
///     here): hence the name of the class.
/// </summary>
public sealed class BorTrackerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Tracker";

    public Color RoleColor => BorColors.Tracker;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
