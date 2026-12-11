using BetterOtherRoles.Modules.Guesser;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Evil Guesser (BetterOtherRoles 1.7.1 Guesser, impostor side): in a meeting, it guesses the role of a player from
///     a target button on the player's line (<see cref="BorGuesser"/>). Right, the player dies; wrong, the Evil Guesser
///     dies.
/// </summary>
public sealed class EvilGuesserRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "EvilGuesser";

    public Color RoleColor => BorColors.EvilGuesser;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
