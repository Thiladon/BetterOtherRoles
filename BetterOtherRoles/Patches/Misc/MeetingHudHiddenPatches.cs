using HarmonyLib;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     The interface stays hidden during a meeting: a player who dies in a meeting (Guesser, Sticky Bomber...) gets his
///     ghost role, whose initialization shows the interface again (RoleBehaviour.Initialize → HudManager.SetHudActive):
///     the task list appeared on the left of the meeting.
/// </summary>
[HarmonyPatch]
public static class MeetingHudHiddenPatches
{
    private static bool _hiding;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.SetHudActive), typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool))]
    [HarmonyPostfix]
    public static void SetHudActivePostfix(HudManager __instance, PlayerControl localPlayer, RoleBehaviour role, bool isActive)
    {
        if (_hiding || !isActive || !MeetingHud.Instance || !localPlayer || !localPlayer.AmOwner) return;

        Info($"[MeetingHud] Interface shown during a meeting (role {(role ? role.NiceName : "none")}): hidden again");
        _hiding = true;
        try
        {
            __instance.SetHudActive(localPlayer, role, false);
        }
        finally
        {
            _hiding = false;
        }
    }
}
