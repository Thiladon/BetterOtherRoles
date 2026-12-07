using HarmonyLib;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     Tasks counted for the crew (progress bar, task win): the game asks the current role, the ghost role of a dead
///     player. A dead neutral, a dead Thief or a player robbed by the Thief (Fallen) is a crewmate ghost: its tasks would
///     be counted. Here, as the game does, but with the role while alive (<see cref="AliveRolePatches"/>), as
///     BetterOtherRoles 1.7.1 TasksHandler, which leaves them out.
/// </summary>
[HarmonyPatch(typeof(GameData), nameof(GameData.RecomputeTaskCounts))]
public static class TaskCountPatches
{
    // TEMPORARY (debug logs)
    private static (int Total, int Completed) _lastCounts = (-1, -1);

    public static bool Prefix(GameData __instance)
    {
        if (!GameManager.Instance) return true;

        var ghostsDoTasks = GameManager.Instance.LogicOptions.GetGhostsDoTasks();
        var total = 0;
        var completed = 0;
        for (var i = 0; i < __instance.AllPlayers.Count; i++)
        {
            var info = __instance.AllPlayers[i];
            if (info.Disconnected || info.Tasks == null || !info.Object || (!ghostsDoTasks && info.IsDead) || !info.Role) continue;

            var role = AliveRolePatches.GetRole(info.Object);
            if (!role || !role!.TasksCountTowardProgress) continue;

            // A Lover whose Lover is a killer, both alive (BetterOtherRoles).
            if (Modules.Modifiers.BorLovers.TasksLeftOut(info.Object)) continue;

            for (var j = 0; j < info.Tasks.Count; j++)
            {
                total++;
                if (info.Tasks[j].Complete)
                    completed++;
            }
        }

        __instance.TotalTasks = total;
        __instance.CompletedTasks = completed;
        if (_lastCounts != (total, completed)) // TEMPORARY (debug logs)
            Info($"[TaskCount] Tasks recomputed: {completed}/{total} (ghosts do tasks: {ghostsDoTasks})");
        _lastCounts = (total, completed); // TEMPORARY (debug logs)
        return false;
    }
}
