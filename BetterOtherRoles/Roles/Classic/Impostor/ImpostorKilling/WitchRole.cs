using System.Text;
using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Witch (BetterOtherRoles 1.7.1): an impostor who casts a spell on a player (<see cref="BorWitch"/>,
///     <see cref="Buttons.Impostor.WitchSpellButton"/>); the spelled players die after the next meeting. On its role
///     tab, the players spelled in this round (TOU-Mira 1.7.9 Spellslinger SetTabText).
/// </summary>
public sealed class WitchRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Witch";

    public Color RoleColor => BorColors.Witch;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorKilling;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };

    /// <summary>
    ///     Gets the role tab: the role, then the players spelled in this round, or "None".
    /// </summary>
    /// <returns>The text of the tab.</returns>
    public StringBuilder SetTabText()
    {
        var text = CustomRoleUtils.CreateForRole(this);
        text.Append(BetterOtherRolesPlugin.Culture, $"\n<b>{MiraLocaleManager.Get("BetterOtherRoles.Role.Witch.TabSpelled", "Spelled this round:")}</b>");
        var spelled = BorWitch.GetSpelledBy(Player).ToList();
        if (spelled.Count == 0)
            text.Append(BetterOtherRolesPlugin.Culture, $"\n{MiraLocaleManager.Get("BetterOtherRoles.Role.Witch.TabNone", "None")}");

        foreach (var player in spelled)
        {
            text.Append(BetterOtherRolesPlugin.Culture, $"\n{RoleColor.ToTextColor()}{player.Data.PlayerName}</color>");
        }

        return text;
    }
}
