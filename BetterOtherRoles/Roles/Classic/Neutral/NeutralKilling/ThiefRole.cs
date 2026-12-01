using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Neutral;

/// <summary>
///     Thief (BetterOtherRoles 1.7.1): a neutral who kills a killer (an impostor, or the Sheriff if allowed) to steal its
///     role, and dies when it shoots anyone else (<see cref="BorThief"/>, <see cref="Buttons.Neutral.ThiefKillButton"/>).
///     It never wins as a Thief: only with the team of the role it stole. Real tasks, shown and usable, but not counted
///     for the crew while it is a Thief; may use the vents (<see cref="Buttons.Neutral.ThiefVentButton"/>).
/// </summary>
public sealed class ThiefRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IHasImpostorVision, IBorVentRole
{
    public string IdPart => "Thief";

    public Color RoleColor => BorColors.Thief;

    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public BorRoleAlignment Alignment => BorRoleAlignment.NeutralKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
        GetsVentData = true,
    };

    // Its tasks are real ones (BetterOtherRoles 1.7.1), counted once it stole the Sheriff.
    public bool HasTaskList => true;

    public bool HasImpostorVision => OptionGroupSingleton<ThiefOptions>.Instance.ImpostorVision;

    public BorVentMode VentMode => OptionGroupSingleton<ThiefOptions>.Instance.VentMode.Value;

    // Never wins as a Thief (BetterOtherRoles 1.7.1 EndGamePatch: not a winner).
    public override bool DidWin(GameOverReason gameOverReason) => false;
}
