using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Vampire (BetterOtherRoles 1.7.1): an impostor who bites instead of killing (<see cref="BorVampire"/>,
///     <see cref="Buttons.Impostor.VampireBiteButton"/>): the bitten player dies after a delay, or at the start of a
///     meeting. It has no normal kill button. Every player may place one garlic per game
///     (<see cref="Buttons.Impostor.GarlicButton"/>) near which the Vampire cannot bite.
/// </summary>
public sealed class VampireRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Vampire";

    public Color RoleColor => BorColors.Vampire;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,

        // The bite button replaces the kill button.
        UseVanillaKillButton = false,
    };
}
