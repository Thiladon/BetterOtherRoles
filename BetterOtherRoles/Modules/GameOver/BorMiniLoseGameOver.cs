using MiraAPI.GameEnd;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Modules.GameOver;

/// <summary>
///     Loss of everyone when the young Mini of the crew is voted out (BetterOtherRoles 1.7.1 EndGamePatch "MiniLose"): no
///     role wins this reason (their DidWin only know their own wins), the Mini is shown alone, not as the local player, and
///     "Mini died" is written under the title, in yellow. Sent by <see cref="Modifiers.BorMini"/>.
/// </summary>
public sealed class BorMiniLoseGameOver : CustomGameOver
{
    // The Mini, kept for the end screen (the game data is gone there).
    private static CachedPlayerData? _mini;

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var mini = winners.FirstOrDefault(x => x);
        _mini = mini ? new CachedPlayerData(mini) : null;
        Info($"[Mini] Mini loss received: {(mini ? mini!.PlayerName : "Mini not found")}");
        return true;
    }

    public override bool BeforeEndGameSetup(EndGameManager endGameManager)
    {
        EndGameResult.CachedWinners.Clear();
        if (_mini == null) return true;

        // As BetterOtherRoles: the Mini is shown, but everyone sees a defeat.
        _mini.IsYou = false;
        EndGameResult.CachedWinners.Add(_mini);
        return true;
    }

    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        var text = MiraLocaleManager.Get("BetterOtherRoles.Summary.MiniDied", "Mini died");
        endGameManager.WinText.text += $"\n<size=55%><color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Mini)}>{text}</color></size>";
        endGameManager.BackgroundBar.material.SetColor("_Color", BorColors.Mini);
    }
}
