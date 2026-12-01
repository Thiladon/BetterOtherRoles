using BetterOtherRoles.Modules.GameOver;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Neutral;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Translation;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Jester (BetterOtherRoles 1.7.1, <see cref="JesterRole"/>): voted out, it wins alone and the game ends after the
///     ejection (ExileControllerPatch, EndGamePatch.CheckAndEndGameForJesterWin), before any other end; the ejection does
///     not say how many impostors are left. It may not call an emergency meeting (EmergencyMinigameUpdatePatch). Its
///     vents: <see cref="Patches.Roles.VentModePatches"/>.
/// </summary>
[HarmonyPatch]
public static class BorJester
{
    // Jesters voted out in this game, by player id (on every client).
    private static readonly HashSet<byte> VotedOut = [];

    // Their names, for the end game screen (the players are gone there).
    private static readonly HashSet<string> VotedOutNames = [];

    // Host: the game over was sent.
    private static bool _ended;

    // TEMPORARY (debug logs)
    private static IntPtr _lastRefusedMinigame;

    // TEMPORARY (debug logs)
    private static bool? _lastGameOverDueToDeath;

    /// <summary>
    ///     Gets whether a player was voted out as the Jester.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it was.</returns>
    public static bool WasVotedOut(PlayerControl? player) => player && VotedOut.Contains(player!.PlayerId);

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Jester] Game start: {VotedOut.Count} voted out Jesters cleared");
        VotedOut.Clear();
        VotedOutNames.Clear();
        _ended = false;
    }

    // At the start of the ejection, on every client (its role while alive: it dies during the ejection).
    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        var exiled = @event.ExileController?.initData?.networkedPlayer?.Object;
        Info($"[Jester] Ejection: {(exiled ? exiled!.Data.PlayerName : "nobody")}, Jester: {exiled && AliveRolePatches.GetRole(exiled!) is JesterRole}");
        if (!exiled || AliveRolePatches.GetRole(exiled!) is not JesterRole) return;

        VotedOut.Add(exiled!.PlayerId);
        VotedOutNames.Add(exiled.Data.PlayerName);
        Info($"[Jester] {exiled.Data.PlayerName} voted out");
    }

    // Host: once the ejection is over, the Jester wins before any other end of the game. The game checks the end at
    // each frame, also during the ejection: no other end meanwhile (the impostors could win by the vote first).
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool CheckEndCriteriaPrefix()
    {
        if (VotedOut.Count == 0 || !AmongUsClient.Instance.AmHost || !GameData.Instance) return true;
        if (_ended || ExileController.Instance) return false;

        var winners = VotedOut.Select(x => GameData.Instance.GetPlayerById(x)).Where(x => x).ToList();
        if (winners.Count == 0) // TEMPORARY (debug logs)
            Warning("[Jester] Voted out Jesters not found in the game data: no Jester win");
        if (winners.Count == 0) return true;

        _ended = true;
        Info($"[Jester] win sent: {string.Join(", ", winners.Select(x => x.PlayerName))}");
        CustomGameOver.Trigger<BorNeutralGameOver>(winners);
        return false;
    }

    // The game ends once the ejection of the Jester is over: as for a game lost by deaths, the ejection does not give
    // the control back (no window of the spawn room, ExileController.WrapUp, BorSpawnChoice), unless the test mode
    // blocks the end (TestModePatches: the screen would stay black).
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.IsGameOverDueToDeath))]
    [HarmonyPostfix]
    public static void IsGameOverDueToDeathPostfix(ref bool __result)
    {
        if (VotedOut.Count > 0 && (!Options.BorDevOptions.IsTestModeActive || Patches.Misc.TestModePatches.GameEndsAllowed))
            __result = true;
        if (VotedOut.Count > 0 && _lastGameOverDueToDeath != __result) // TEMPORARY (debug logs)
            Info($"[Jester] Game over due to death after the Jester ejection: {__result} (test mode {Options.BorDevOptions.IsTestModeActive}, ends allowed {Patches.Misc.TestModePatches.GameEndsAllowed})");
        _lastGameOverDueToDeath = VotedOut.Count > 0 ? __result : null; // TEMPORARY (debug logs)
    }

    // End game screen: the Jester who won is shown alive (voted out, it won).
    [HarmonyPatch(typeof(EndGameManager), "SetEverythingUp")]
    [HarmonyPrefix]
    public static void SetEverythingUpPrefix()
    {
        if (VotedOutNames.Count == 0 || !BorNeutralGameOver.IsLastWin) return;

        foreach (var winner in EndGameResult.CachedWinners.ToArray())
        {
            if (VotedOutNames.Contains(winner.PlayerName)) // TEMPORARY (debug logs)
                Info($"[Jester] End screen: {winner.PlayerName} shown alive");
            if (VotedOutNames.Contains(winner.PlayerName))
                winner.IsDead = false;
        }
    }

    // The emergency button refused to a Jester who may not call meetings, with the text of BetterOtherRoles 1.7.1.
    [HarmonyPatch(typeof(EmergencyMinigame), nameof(EmergencyMinigame.Update))]
    [HarmonyPostfix]
    public static void EmergencyUpdatePostfix(EmergencyMinigame __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.Role is not JesterRole || OptionGroupSingleton<JesterOptions>.Instance.CanCallEmergency) return;

        if (_lastRefusedMinigame != __instance.Pointer) // TEMPORARY (debug logs)
            Info("[Jester] Emergency button refused to the Jester");
        _lastRefusedMinigame = __instance.Pointer; // TEMPORARY (debug logs)
        __instance.StatusText.text = MiraLocaleManager.Get("BetterOtherRoles.Role.Jester.NoEmergency", "The Jester can't start an emergency meeting");
        __instance.NumberText.text = string.Empty;
        __instance.ClosedLid.gameObject.SetActive(true);
        __instance.OpenLid.gameObject.SetActive(false);
        __instance.ButtonActive = false;
    }

    // The ejection of the Jester does not say how many impostors are left.
    [HarmonyPatch(typeof(TranslationController), nameof(TranslationController.GetString), typeof(StringNames), typeof(Il2CppReferenceArray<Il2CppSystem.Object>))]
    [HarmonyPostfix]
    public static void GetStringPostfix(StringNames id, ref string __result)
    {
        if (id is not (StringNames.ImpostorsRemainP or StringNames.ImpostorsRemainS) || !ExileController.Instance) return;

        var exiled = ExileController.Instance.initData?.networkedPlayer;
        if (exiled && exiled!.Object && AliveRolePatches.GetRole(exiled.Object) is JesterRole)
            __result = string.Empty;
    }
}
