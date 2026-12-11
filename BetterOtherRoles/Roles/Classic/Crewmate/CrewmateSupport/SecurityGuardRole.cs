using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Security Guard (BetterOtherRoles 1.7.1): a crewmate who seals vents and places cameras with its screws, then
///     watches the cameras from anywhere (<see cref="BorSecurityGuard"/>).
/// </summary>
public sealed class SecurityGuardRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "SecurityGuard";

    public Color RoleColor => BorColors.SecurityGuard;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
