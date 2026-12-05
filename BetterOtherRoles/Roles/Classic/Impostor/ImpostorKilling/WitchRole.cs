using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Witch (BetterOtherRoles 1.7.1): an impostor who casts a spell on a player (<see cref="BorWitch"/>,
///     <see cref="Buttons.Impostor.WitchSpellButton"/>); the spelled players die after the next meeting.
/// </summary>
public sealed class WitchRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Witch";

    public Color RoleColor => BorColors.Witch;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
