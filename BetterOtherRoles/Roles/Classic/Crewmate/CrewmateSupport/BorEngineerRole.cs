using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Engineer (BetterOtherRoles 1.7.1): a crewmate who uses the vents freely (<see cref="Buttons.Crewmate.EngineerVentButton"/>)
///     and fixes sabotages from anywhere a few times per game (<see cref="BorEngineer"/>,
///     <see cref="Buttons.Crewmate.EngineerRepairButton"/>). Not the Engineer of the game (EngineerRole, off here): hence
///     the name of the class.
/// </summary>
public sealed class BorEngineerRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IBorVentRole
{
    public string IdPart => "Engineer";

    public Color RoleColor => BorColors.Engineer;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateSupport;

    // Moves between the vents (BetterOtherRoles 1.7.1).
    public BorVentMode VentMode => OptionGroupSingleton<EngineerOptions>.Instance.VentMode.Value;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
        GetsVentData = true,
    };
}
