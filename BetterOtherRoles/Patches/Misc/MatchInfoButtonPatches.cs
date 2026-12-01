using HarmonyLib;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     MiraAPI shows the vanilla Match Info (role guide) button on every FixedUpdate, even in the lobby and during the
///     intro. Hide it:
///     - in the lobby: the guide is only of use in a game (freeplay kept);
///     - until the intro is over, like the rest of the HUD, and during the end of a meeting (exile animation).
///     The buttons under it (Debug, Zoom) go with it, MiraAPI shows them again once the animation is over.
/// </summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class MatchInfoButtonPatches
{
    // TEMPORARY (debug logs)
    private static string? _lastReason;

    [HarmonyPostfix]
    public static void UpdatePostfix(HudManager __instance)
    {
        if (!__instance.MatchInfoButton || !__instance.MatchInfoButton.gameObject.activeSelf) return;

        if (_lastReason != GetReason())
            Info($"[MatchInfo] Guide button {GetReason()}");
        _lastReason = GetReason(); // TEMPORARY (debug logs)
        if (InLobby() || (AmongUsClient.Instance.IsGameStarted && (!IntroStatePatches.IntroEnded || ExileController.Instance)))
            __instance.MatchInfoButton.gameObject.SetActive(false);
    }

    // TEMPORARY (debug logs)
    private static string GetReason()
    {
        if (InLobby()) return "hidden (lobby)";
        if (AmongUsClient.Instance.IsGameStarted && !IntroStatePatches.IntroEnded) return "hidden (intro)";
        if (AmongUsClient.Instance.IsGameStarted && ExileController.Instance) return "hidden (exile)";

        return "shown";
    }

    private static bool InLobby() => !AmongUsClient.Instance.IsGameStarted && !TutorialManager.InstanceExists;
}
