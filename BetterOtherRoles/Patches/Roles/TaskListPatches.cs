using BetterOtherRoles.Roles;
using HarmonyLib;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     The task list of a role without one (<see cref="IBorRole.HasTaskList"/>: the neutral roles, with fake tasks) is
///     hidden, also once dead (its role while alive). The points of the fake tasks stay on the map.
/// </summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class TaskListPatches
{
    private static bool _hidden;

    /// <summary>
    ///     Gets whether the task list of the local player is hidden (the tab of the role takes its place:
    ///     <see cref="Misc.GhostRoleTabPatches"/>).
    /// </summary>
    public static bool IsHidden => _hidden;

    [HarmonyPostfix]
    public static void UpdatePostfix(HudManager __instance)
    {
        var local = PlayerControl.LocalPlayer;
        var panel = __instance.TaskPanel;
        if (!panel || !local || local.Data == null) return;

        // Hidden again each frame: the game shows it again with the HUD (HudManager.SetHudActive, after the intro, a
        // meeting or a task). Shown again only when hidden here (the game may hide it itself).
        var hide = AliveRolePatches.GetRole(local) is IBorRole { HasTaskList: false };
        if (hide != _hidden) // TEMPORARY (debug logs)
            Info($"[TaskList] Task list of {local.Data.PlayerName} {(hide ? "hidden" : "shown again")} (dead: {local.Data.IsDead})");
        if (hide)
        {
            if (panel.gameObject.activeSelf)
                panel.gameObject.SetActive(false);
        }
        else if (_hidden)
            panel.gameObject.SetActive(true);

        _hidden = hide;
    }
}
