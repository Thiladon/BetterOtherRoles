using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Neutral;

/// <summary>
///     Jester (BetterOtherRoles 1.7.1): a neutral who wins alone when voted out (<see cref="BorJester"/>). Fake tasks
///     (not counted for the crew, and the task consoles cannot be used), no kill; may not call emergency meetings, may
///     have the impostors' vision, and may hide in vents (TOU-Mira 1.7.9:
///     <see cref="Buttons.Neutral.JesterVentButton"/>).
/// </summary>
public sealed class JesterRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IHasImpostorVision, IBorVentRole
{
    public BorVentMode VentMode => OptionGroupSingleton<JesterOptions>.Instance.VentMode.Value;

    public string IdPart => "Jester";

    public Color RoleColor => BorColors.Jester;

    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public BorRoleAlignment Alignment => BorRoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
        GetsVentData = true,
    };

    public bool HasImpostorVision => OptionGroupSingleton<JesterOptions>.Instance.ImpostorVision;

    // Sabotages only: the task consoles are for the crew (BetterOtherRoles 1.7.1 ConsoleCanUsePatch, fake tasks).
    public override bool CanUse(IUsable console)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(console, Player)) return false;

        var task = console.TryCast<Console>();
        return task == null || task.AllowImpostor;
    }

    // Only its own win (voted out, BorJester), given by the host to everyone.
    public override bool DidWin(GameOverReason gameOverReason) => Modules.GameOver.BorNeutralGameOver.IsWinner(Player, gameOverReason);
}
