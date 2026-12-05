using BetterOtherRoles.Modules.Guesser;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Nice Guesser (BetterOtherRoles 1.7.1 Guesser, crew side): in a meeting, it guesses the role of a player from a
///     target button on the player's line (<see cref="BorGuesser"/>). Right, the player dies; wrong, the Nice Guesser
///     dies. A role of its own, apart from the Evil Guesser.
/// </summary>
public sealed class NiceGuesserRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "NiceGuesser";

    public Color RoleColor => BorColors.Guesser;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
