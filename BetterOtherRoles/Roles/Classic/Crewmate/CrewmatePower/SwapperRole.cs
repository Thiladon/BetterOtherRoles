using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Swapper (BetterOtherRoles 1.7.1): a crewmate who swaps the votes of two players in a meeting, with charges
///     earned back by doing tasks (<see cref="BorSwapper"/>).
/// </summary>
public sealed class SwapperRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Swapper";

    public Color RoleColor => BorColors.Swapper;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmatePower;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
