using System.Text;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Modules.Spectators;
using MiraAPI.Roles;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Roles.Neutral;

/// <summary>
///     Arsonist (BetterOtherRoles 1.7.1): a neutral who douses the players one by one, then ignites them once every
///     living player is doused, and wins alone (<see cref="BorArsonist"/>, <see cref="Buttons.Neutral.ArsonistDouseButton"/>).
///     Fake tasks (not counted for the crew, and the task consoles cannot be used), no kill. With the name of its player,
///     the players left to douse ("(2 left)"), seen by the Arsonist and the dead; on its role tab, every player, in its
///     color once doused (TOU-Mira 1.7.9 SetTabText).
/// </summary>
public sealed class ArsonistRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole, IBorProgress
{
    public string IdPart => "Arsonist";

    public Color RoleColor => BorColors.Arsonist;

    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    public BorRoleAlignment Alignment => BorRoleAlignment.NeutralKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };

    // Sabotages only: the task consoles are for the crew (BetterOtherRoles 1.7.1 ConsoleCanUsePatch, fake tasks).
    public override bool CanUse(IUsable console)
    {
        if (!GameManager.Instance.LogicUsables.CanUse(console, Player)) return false;

        var task = console.TryCast<Console>();
        return task == null || task.AllowImpostor;
    }

    // Only its own win (every living player ignited, BorArsonist), given by the host to everyone.
    public override bool DidWin(GameOverReason gameOverReason) => Modules.GameOver.BorNeutralGameOver.IsWinner(Player, gameOverReason);

    public bool TryGetProgress(PlayerControl player, bool inMeeting, out string progress)
    {
        progress = string.Empty;
        if (!player.AmOwner && !BorGhostInfo.SeesTasks) return false;

        var left = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Role.Arsonist.Left", "({0} left)"), BorArsonist.LeftToDouse(player));
        progress = $"{RoleColor.ToTextColor()}{left}</color>";
        return true;
    }

    /// <summary>
    ///     Gets the role tab: the role, then every other player, in the color of the Arsonist once doused.
    /// </summary>
    /// <returns>The text of the tab.</returns>
    public StringBuilder SetTabText()
    {
        var text = CustomRoleUtils.CreateForRole(this);
        text.Append(BetterOtherRolesPlugin.Culture, $"\n<b>{MiraLocaleManager.Get("BetterOtherRoles.Role.Arsonist.TabPlayers", "Players:")}</b>");
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x && x.Data != null && x != Player && !x.Data.Disconnected && !BorSpectators.IsSpectator(x.Data)))
        {
            var color = BorArsonist.IsDoused(player) ? RoleColor : Color.white;
            text.Append(BetterOtherRolesPlugin.Culture, $"\n{color.ToTextColor()}{player.Data.PlayerName}</color>");
        }

        return text;
    }
}
