using BetterOtherRoles.Modules.Summary;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.Roles;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Modules.GameOver;

/// <summary>
///     Win of a neutral role (TOU-Mira 1.7.9 NeutralGameOver, BetterOtherRoles 1.7.1 EndGamePatch "Jester Wins"): the
///     winners are given by the role that won (<see cref="Roles.BorJester"/>). On the end game screen, "Victory" or
///     "Defeat" as in the game, the bar in the color of the role, and the line of the winning role under the title
///     (<see cref="Patches.Misc.EndGameSummaryPatches"/>); the same line in the summary.
/// </summary>
public sealed class BorNeutralGameOver : CustomGameOver
{
    // Winners of the last neutral game over, by player id: MiraAPI asks each role DidWin (EndGameDidWinPatch), the
    // winners sent by the host are only given to VerifyCondition, on every client.
    private static HashSet<byte> _winners = [];

    /// <summary>
    ///     Gets whether a player won a neutral game over (for the DidWin of the neutral roles, alive or dead).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="reason">The reason of the end of the game.</param>
    /// <returns>Whether the player is one of its winners.</returns>
    public static bool IsWinner(PlayerControl? player, GameOverReason reason) =>
        player && reason == GameOverReason<BorNeutralGameOver>() && _winners.Contains(player!.PlayerId);

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        _winners = [.. winners.Where(x => x).Select(x => x.PlayerId)];
        Info($"[GameOver] Neutral game over received: winners {string.Join(", ", winners.Where(x => x).Select(x => x.PlayerName))}");
        return true;
    }

    /// <summary>
    ///     Gets a value indicating whether the last game was won by a neutral role.
    /// </summary>
    public static bool IsLastWin => EndGameResult.CachedGameOverReason == GameOverReason<BorNeutralGameOver>();

    /// <summary>
    ///     Gets the line of the winning role, "Jester Wins" in its color (from the history: kept until the next game), or
    ///     null when the last game was not won by a neutral role.
    /// </summary>
    /// <param name="color">The color of the text, or null for the color of the role.</param>
    /// <returns>The line.</returns>
    public static string? GetWinLine(string? color = null)
    {
        if (!IsLastWin) return null;

        var winners = EndGameResult.CachedWinners.ToArray().Select(x => x.PlayerName).ToHashSet();
        var role = BorGameHistory.Players.Where(x => winners.Contains(x.PlayerName)).Select(x => x.Roles.LastOrDefault()).FirstOrDefault(x => x != null);
        if (role == null) return null;

        var text = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Summary.NeutralWins", "{0} Wins"), role.Name);
        return $"<color={color ?? "#" + ColorUtility.ToHtmlStringRGBA(role.Color)}>{text}</color>";
    }

    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        var winners = EndGameResult.CachedWinners.ToArray().Select(x => x.PlayerName).ToHashSet();
        var role = BorGameHistory.Players.Where(x => winners.Contains(x.PlayerName)).Select(x => x.Roles.LastOrDefault()).FirstOrDefault(x => x != null);
        Info($"[GameOver] Neutral end screen: winning role {(role != null ? role.Name : "not found in the history")}");
        if (role != null)
            endGameManager.BackgroundBar.material.SetColor("_Color", role.Color);
    }
}

/// <summary>
///     A neutral role that died (now a crewmate ghost) does not win with the crew: its win is its own (the Jester voted
///     out wins as a ghost). Nor does a player robbed by the Thief (Fallen), who never wins.
/// </summary>
[HarmonyPatch(typeof(CrewmateGhostRole), nameof(CrewmateGhostRole.DidWin))]
public static class NeutralGhostWinPatches
{
    public static void Postfix(CrewmateGhostRole __instance, GameOverReason gameOverReason, ref bool __result)
    {
        if (!__instance.Player) return;

        var role = AliveRolePatches.GetRole(__instance.Player);
        var before = __result; // TEMPORARY (debug logs)
        if (role is BetterOtherRoles.Roles.Other.FallenRole)
            __result = false;
        else if (role is ICustomRole { Team: ModdedRoleTeams.Custom } and IBorRole)
            __result = BorNeutralGameOver.IsWinner(__instance.Player, gameOverReason);
        Info($"[NeutralWin] Ghost {__instance.Player.Data.PlayerName} (alive role {(role ? role!.NiceName : "none")}): DidWin {before} -> {__result} ({gameOverReason})");
    }
}
