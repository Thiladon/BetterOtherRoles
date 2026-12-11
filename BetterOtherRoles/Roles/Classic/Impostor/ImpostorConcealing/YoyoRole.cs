using BetterOtherRoles.Modules.Roles;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Impostor;

/// <summary>
///     Yo-Yo (BetterOtherRoles 1.7.1 Yoyo): an impostor who marks a location, blinks to it and is brought back after a
///     time (<see cref="BorYoyo"/>, <see cref="Buttons.Impostor.YoyoButton"/>), with an admin table
///     (<see cref="Buttons.Impostor.YoyoAdminButton"/>).
/// </summary>
public sealed class YoyoRole(IntPtr cppPtr) : ImpostorRole(cppPtr), IBorRole
{
    public string IdPart => "Yoyo";

    public Color RoleColor => BorColors.Yoyo;

    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public BorRoleAlignment Alignment => BorRoleAlignment.ImpostorConcealing;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 15,
        DefaultRoleCount = 1,
        DefaultChance = 0,
    };
}
