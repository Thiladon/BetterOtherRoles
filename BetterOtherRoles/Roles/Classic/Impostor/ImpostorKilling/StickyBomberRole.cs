using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Sticky Bomber (BetterOtherRoles 1.7.1): an impostor who sticks a bomb on a player (<see cref="BorStickyBomber"/>,
///     <see cref="Buttons.Impostor.StickyBombButton"/>). The carrier may give it to another player
///     (<see cref="Buttons.Impostor.StickyBombTransferButton"/>); it explodes after a time and kills its carrier, or at
///     once when a meeting is called. Without the "Has Kill Button" option, it cannot kill otherwise.
/// </summary>
public sealed class StickyBomberRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "StickyBomber";

    public Color RoleColor => BorColors.StickyBomber;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
