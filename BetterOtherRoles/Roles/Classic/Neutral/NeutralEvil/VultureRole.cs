using System.Text;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Roles.Neutral;

/// <summary>
///     Vulture (BetterOtherRoles 1.7.1): a neutral who eats the bodies, and wins alone once it ate enough of them
///     (<see cref="BorVulture"/>, <see cref="Buttons.Neutral.VultureEatButton"/>). Fake tasks (not counted for the crew,
///     and the task consoles cannot be used), no kill; may use the vents (<see cref="Buttons.Neutral.VultureVentButton"/>).
///     With the name of its player, the bodies left to eat ("(2 left)"), seen by the Vulture and the dead; on its role
///     tab, the bodies eaten.
/// </summary>
public sealed class VultureRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IBorProgress, IBorVentRole
{
    public string IdPart => "Vulture";

    public Color RoleColor => BorColors.Vulture;

    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public BorRoleAlignment Alignment => BorRoleAlignment.NeutralEvil;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
        GetsVentData = true,
    };

    public BorVentMode VentMode => OptionGroupSingleton<VultureOptions>.Instance.VentMode.Value;

    // Sabotages only: the task consoles are for the crew (BetterOtherRoles 1.7.1 ConsoleCanUsePatch, fake tasks).
    public override bool CanUse(IUsable console)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(console, Player)) return false;

        var task = console.TryCast<Console>();
        return task == null || task.AllowImpostor;
    }

    // Only its own win (enough bodies eaten, BorVulture), given by the host to everyone.
    public override bool DidWin(GameOverReason gameOverReason) => Modules.GameOver.BorNeutralGameOver.IsWinner(Player, gameOverReason);

    public bool TryGetProgress(PlayerControl player, bool inMeeting, out string progress)
    {
        progress = string.Empty;
        if (!player.AmOwner && !BorGhostInfo.SeesTasks) return false;

        var left = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Role.Vulture.Left", "({0} left)"), BorVulture.LeftToEat(player));
        progress = $"{RoleColor.ToTextColor()}{left}</color>";
        return true;
    }

    /// <summary>
    ///     Gets the role tab: the role, then the bodies eaten out of the ones to eat.
    /// </summary>
    /// <returns>The text of the tab.</returns>
    public StringBuilder SetTabText()
    {
        var text = CustomRoleUtils.CreateForRole(this);
        var eaten = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Role.Vulture.TabEaten", "Bodies eaten: {0}/{1}"),
            BorVulture.Eaten(Player), BorVulture.BodiesToWin);
        text.Append(BetterOtherRolesPlugin.Culture, $"\n{RoleColor.ToTextColor()}{eaten}</color>");
        return text;
    }
}
