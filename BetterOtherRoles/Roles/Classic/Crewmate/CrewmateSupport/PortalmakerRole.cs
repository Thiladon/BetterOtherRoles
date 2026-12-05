using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Portalmaker (BetterOtherRoles 1.7.1): a crewmate who places two portals (<see cref="BorPortals"/>,
///     <see cref="Buttons.Crewmate.PortalmakerPlaceButton"/>); after the next meeting every player may go through them,
///     and the Portalmaker gets a log of who did at each meeting.
/// </summary>
public sealed class PortalmakerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Portalmaker";

    public Color RoleColor => BorColors.Portalmaker;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
