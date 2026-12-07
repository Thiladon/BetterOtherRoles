using HarmonyLib;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

[HarmonyPatch(typeof(MeetingHud))]
public static class MeetingHudPatches
{
    /// <summary>
    ///     Time added to the results of the vote (the game: 5 s online), so the vote icons can be read.
    /// </summary>
    public const float ExtraResultsTime = 1f;

    private static int _proceededMeetingId;
    private static MeetingHud.MeetingStates _lastState;
    private static float _resultsShownAt;

    /// <summary>
    ///     Online, the results of the vote last <see cref="ExtraResultsTime"/> longer: the game counts 5 s from the start
    ///     of the results, which is moved later (on every client, so the countdown is the same for all).
    /// </summary>
    [HarmonyPatch(nameof(MeetingHud.VotingComplete))]
    [HarmonyPostfix]
    public static void VotingCompletePostfix(MeetingHud __instance)
    {
        _resultsShownAt = Time.time;
        if (AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame) return;

        __instance.resultsStartedAt += ExtraResultsTime;
        Info($"[Meeting] Results: {ExtraResultsTime} s added (5 s in the game)");
    }

    /// <summary>
    ///     In local games, the vanilla meeting shows a "Proceed" button after the votes and waits for a click.
    ///     Dev builds hide it and click it automatically, <see cref="ExtraResultsTime"/> after the results show, so tests
    ///     with several instances are not slowed down.
    /// </summary>
    [HarmonyPatch(nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    public static void UpdatePostfix(MeetingHud __instance)
    {
        if (!BetterOtherRolesPlugin.IsDevBuild || AmongUsClient.Instance.NetworkMode != NetworkModes.LocalGame) return;

        if (__instance.state != _lastState)
        {
            _lastState = __instance.state;
            Info($"[Dev] Meeting state: {__instance.state}, Proceed button active: {__instance.ProceedButton.gameObject.activeInHierarchy}");
        }

        if (__instance.state is not (MeetingHud.MeetingStates.Results or MeetingHud.MeetingStates.Proceeding) ||
            !__instance.ProceedButton.gameObject.activeInHierarchy ||
            _proceededMeetingId == __instance.GetInstanceID() ||
            Time.time - _resultsShownAt < ExtraResultsTime)
            return;

        _proceededMeetingId = __instance.GetInstanceID();
        Info($"[Dev] Auto Proceed (state: {__instance.state}), {Time.time - _resultsShownAt:0.0} s after the results");
        __instance.ProceedButton.OnClick.Invoke();
        __instance.ProceedButton.gameObject.SetActive(false);
    }
}
