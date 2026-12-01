using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Other;

/// <summary>
///     Fallen (BetterOtherRoles 1.7.1): the role of a player robbed by the Thief (<see cref="Modules.Roles.BorThief"/>),
///     given just before its death, unless the option "the victim keeps its team" is on. A crewmate without tasks to
///     count, who never wins. Never drawn, without settings.
/// </summary>
public sealed class FallenRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Fallen";

    public Color RoleColor => BorColors.Thief;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        HideSettings = true,
        MaxRoleCount = 0,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        CanModifyChance = false,
        ShowInFreeplay = false,
        TasksCountForProgress = false,
    };

    // Not a winner (BetterOtherRoles 1.7.1 EndGamePatch); as a ghost: NeutralGhostWinPatches.
    public override bool DidWin(GameOverReason gameOverReason) => false;
}
