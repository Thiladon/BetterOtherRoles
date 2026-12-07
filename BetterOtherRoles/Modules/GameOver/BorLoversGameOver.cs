using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Modules.GameOver;

/// <summary>
///     Win of the Lovers when they are both alive among the last three (BetterOtherRoles 1.7.1 EndGamePatch "LoversWin"):
///     alone when one of them is a killer ("Lovers Win"), else with the crew ("Lovers And Crewmates Win"). The winners
///     are given by the host (<see cref="Modifiers.BorLovers"/>) and replace the ones of the roles. The same line is shown
///     when the crew wins with both Lovers alive and no killer among them.
/// </summary>
[HarmonyPatch]
public sealed class BorLoversGameOver : CustomGameOver
{
    // Winners sent by the host, by player id.
    private static HashSet<byte> _winners = [];

    /// <summary>
    ///     Gets whether a player won a Lovers game over.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="reason">The reason of the end of the game.</param>
    /// <returns>Whether it is one of its winners.</returns>
    public static bool IsWinner(NetworkedPlayerInfo? player, GameOverReason reason) =>
        player && reason == GameOverReason<BorLoversGameOver>() && _winners.Contains(player!.PlayerId);

    /// <summary>
    ///     Gets or sets whether both Lovers were alive at the end, none of them a killer: a crew win is theirs too (set on
    ///     every client at the end of the game, <see cref="Modifiers.BorLovers"/>).
    /// </summary>
    public static bool WithCrew { get; set; }

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        _winners = [.. winners.Where(x => x).Select(x => x.PlayerId)];
        Info($"[Lovers] Lovers game over received: winners {string.Join(", ", winners.Where(x => x).Select(x => x.PlayerName))}");
        return true;
    }

    /// <summary>
    ///     Gets the line of the win of the Lovers, in their color, or null when they did not win the last game.
    /// </summary>
    /// <returns>The line.</returns>
    public static string? GetWinLine()
    {
        var reason = EndGameResult.CachedGameOverReason;
        var crewWin = reason is global::GameOverReason.CrewmatesByVote or global::GameOverReason.CrewmatesByTask or global::GameOverReason.ImpostorDisconnect;
        var loversWin = reason == GameOverReason<BorLoversGameOver>();
        if (!loversWin && !(crewWin && WithCrew)) return null;

        var text = !loversWin
            ? MiraLocaleManager.Get("BetterOtherRoles.Summary.LoversAndCrewWin", "Lovers And Crewmates Win")
            : MiraLocaleManager.Get("BetterOtherRoles.Summary.LoversWin", "Lovers Win");
        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Lover)}>{text}</color>";
    }

    public override void AfterEndGameSetup(EndGameManager endGameManager) =>
        endGameManager.BackgroundBar.material.SetColor("_Color", BorColors.Lover);

    // The line under the title, as the win of a neutral role (EndGameSummaryPatches), also for a crew win with the Lovers.
    [HarmonyPatch(typeof(EndGameManager), "SetEverythingUp")]
    [HarmonyPostfix]
    public static void SetEverythingUpPostfix(EndGameManager __instance)
    {
        var line = GetWinLine();
        if (line == null) return;

        __instance.WinText.text += $"\n<size=55%>{line}</size>";
        __instance.BackgroundBar.material.SetColor("_Color", BorColors.Lover);
    }
}
