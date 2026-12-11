using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Cleaner (BetterOtherRoles 1.7.1): an impostor who makes the dead bodies disappear (<see cref="BorCleaner"/>,
///     <see cref="Buttons.Impostor.CleanerCleanButton"/>). Its clean button and its kill share one cooldown. Never in the
///     same game as the Vulture (BetterOtherRoles 1.7.1 blocked role pairing).
/// </summary>
public sealed class CleanerRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole, IExclusiveRole
{
    public string IdPart => "Cleaner";

    public Color RoleColor => BorColors.Cleaner;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorSupport;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };

    public IEnumerable<Type> ExclusiveWith => [typeof(VultureRole)];
}
