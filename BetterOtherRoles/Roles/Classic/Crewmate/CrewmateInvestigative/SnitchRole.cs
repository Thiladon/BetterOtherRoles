using System.Text;
using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Roles.Crewmate;

/// <summary>
///     Snitch (BetterOtherRoles 1.7.1): a crewmate who finds the evil players once all its tasks are done, and who is
///     revealed to them when only a few are left (<see cref="BorSnitch"/>). On its role tab: that the impostors know of it
///     (once revealed to them, <see cref="BorSnitch.IsRevealed"/>), then that they are revealed once its tasks are done.
/// </summary>
public sealed class SnitchRole(IntPtr cppPtr) : CrewmateRole(cppPtr), IBorRole
{
    public string IdPart => "Snitch";

    public Color RoleColor => BorColors.Snitch;

    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public BorRoleAlignment Alignment => BorRoleAlignment.CrewmateInvestigative;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };

    /// <summary>
    ///     Gets the role tab: the role, whether the impostors know of the Snitch, and whether they are revealed to it.
    /// </summary>
    /// <returns>The text of the tab.</returns>
    public StringBuilder SetTabText()
    {
        var text = CustomRoleUtils.CreateForRole(this);
        if (BorSnitch.IsRevealed(Player))
            AppendLine(text, MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.TabKnown", "The impostors know of your existence."));
        if (BorSnitch.AllTasksDone(Player))
            AppendLine(text, MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.TabRevealed", "The impostors are revealed to you! Seek their location to catch them!"));

        return text;
    }

    private void AppendLine(StringBuilder text, string line) => text.Append(BetterOtherRolesPlugin.Culture, $"\n{RoleColor.ToTextColor()}{line}</color>");
}
