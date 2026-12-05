using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Mayor (BetterOtherRoles 1.7.1): a crewmate whose vote counts twice (<see cref="BorMayor"/>), who may see the
///     colors of the anonymous votes once enough tasks are done, call meetings from anywhere
///     (<see cref="Buttons.Crewmate.MayorMeetingButton"/>) and, as an option, switch its double vote off in a meeting.
/// </summary>
public sealed class MayorRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Mayor";

    public Color RoleColor => BorColors.Mayor;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmatePower;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
