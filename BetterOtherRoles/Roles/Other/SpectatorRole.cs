using AmongUs.GameOptions;
using BetterOtherRoles.Modules.Spectators;
using Il2CppInterop.Runtime.Attributes;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Roles.Other;

/// <summary>
///     Role of a spectator (TOU-Mira 1.7.9 SpectatorRole, <see cref="BorSpectators"/>): given after the role assignment,
///     never drawn (no chance, no setting, out of the role lists). Shown in the intro, then the spectator dies at the end
///     of it (<see cref="Patches.Roles.SpectatorPatches"/>) and becomes a crewmate ghost, seen by the other spectators only
///     (<see cref="BorSpectatorCamera"/>), through the walls, with the haunt menu, like any dead player. No tasks, no win.
/// </summary>
public sealed class SpectatorRole(IntPtr cppPtr) : RoleBehaviour(cppPtr), ICustomRole
{
    /// <summary>
    ///     Gets the color of the role.
    /// </summary>
    public static Color Color => new Color32(160, 160, 160, 255);

    /// <inheritdoc/>
    public string IdPrefix => "BetterOtherRoles.Role";

    /// <inheritdoc/>
    public string IdPart => "Spectator";

    /// <inheritdoc/>
    public Color RoleColor => Color;

    /// <inheritdoc/>
    public ModdedRoleTeams Team => ModdedRoleTeams.Custom;

    /// <inheritdoc/>
    [HideFromIl2Cpp]
    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 0,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        CanModifyChance = false,
        HideSettings = true,
        ShowInFreeplay = false,
        TasksCountForProgress = false,
        CanGetKilled = false,
        CanUseVent = false,
        CanUseSabotage = false,
        GhostRole = RoleTypes.CrewmateGhost,
    };

    /// <inheritdoc/>
    /// <remarks>
    ///     Team part of the intro: "Spectator" in the color of the role, without text under it (MiraAPI shows "NEUTRAL" and
    ///     "You are Neutral. You do not have a team." for a role of its own team). Keys translated by MiraAPI.
    /// </remarks>
    [HideFromIl2Cpp]
    public TeamIntroConfiguration? IntroConfiguration => new TeamIntroConfiguration(Color, "BetterOtherRoles.Role.Spectator", string.Empty);

    /// <inheritdoc/>
    /// <remarks>Alive during the intro: the crewmate ghost role replaces this one at the death.</remarks>
    public override bool IsDead => false;

    /// <inheritdoc/>
    public override bool CanUse(IUsable console) => false;

    /// <inheritdoc/>
    public override bool DidWin(GameOverReason gameOverReason) => false;
}
