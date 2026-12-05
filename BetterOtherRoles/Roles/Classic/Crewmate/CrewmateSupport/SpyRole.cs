using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Spy (BetterOtherRoles 1.7.1): a crewmate the impostors take for one of them (<see cref="BorSpy"/>).
/// </summary>
public sealed class SpyRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IHasImpostorVision, IBorVentRole, ISpawnConditionRole
{
    public string IdPart => "Spy";

    public Color RoleColor => BorColors.Spy;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateSupport;

    // Into a vent without moving to another one (BOR UsablesPatch: the Spy cannot move in the vents).
    public BorVentMode VentMode => OptionGroupSingleton<SpyOptions>.Instance.CanEnterVents.Value ? BorVentMode.Hide : BorVentMode.None;

    public bool HasImpostorVision => OptionGroupSingleton<SpyOptions>.Instance.HasImpostorVision.Value;

    // Only with more than one impostor, the role is otherwise useless (BetterOtherRoles 1.7.1 RoleAssignmentPatch).
    public bool CanSpawn(int impostorCount) => impostorCount > 1;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
        GetsVentData = true,
    };
}
