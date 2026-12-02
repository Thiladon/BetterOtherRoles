using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Bounty Hunter (BetterOtherRoles 1.7.1): an impostor with a bounty, shown at the bottom left of its screen with the
///     time before a new one and an arrow towards it. Killing the bounty lowers its kill cooldown, killing anyone else
///     raises it (<see cref="BorBountyHunter"/>).
/// </summary>
public sealed class BountyHunterRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "BountyHunter";

    public Color RoleColor => BorColors.BountyHunter;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
