using BetterOtherRoles.Modifiers.Universal;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using MiraAPI.Voting;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     Tie Breaker (BetterOtherRoles 1.7.1 MeetingPatch, <see cref="TiebreakerModifier"/>): on the host, at the end of the
///     vote, after the double vote of the Mayor and the swap of the Swapper, when several players (or a player and the
///     skip) have the most votes, the living Tie Breaker's vote decides among them. Everyone then reads
///     "(Tie Breaker)" after the ejection text.
/// </summary>
[HarmonyPatch]
public static class BorTiebreaker
{
    private const byte SkipVote = 253;

    // Whether the last vote was decided by the Tie Breaker (ejection text).
    private static bool _tiebreak;

    /// <summary>
    ///     Tells everyone that the Tie Breaker decided the vote.
    /// </summary>
    /// <param name="host">The host.</param>
    [MethodRpc((uint)BorRpc.TiebreakerTiebreak, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcTiebreak(PlayerControl host)
    {
        Info("[Tiebreaker] Tiebreak RPC received");
        _tiebreak = true;
    }

    // After the Mayor and the Swapper (priority 0): their votes count.
    [RegisterEvent(100)]
    public static void ProcessVotesHandler(ProcessVotesEvent @event)
    {
        _tiebreak = false;
        var tiebreaker = PlayerControl.AllPlayerControls.ToArray()
            .FirstOrDefault(x => x && x.Data != null && !x.Data.IsDead && !x.Data.Disconnected && x.HasModifier<TiebreakerModifier>());
        if (!tiebreaker) return;

        var vote = @event.Votes.FirstOrDefault(x => x.Voter == tiebreaker!.PlayerId);
        if (vote.Voter != tiebreaker!.PlayerId || vote.Suspect == SkipVote) return;

        var counts = VotingUtils.CalculateNumVotes(@event.Votes);
        if (counts.Count == 0) return;

        var max = counts.Values.Max();
        var potential = counts.Where(x => Math.Abs(x.Value - max) < 0.01f && x.Key != SkipVote).Select(x => x.Key).ToList();
        var skipIsTie = counts.TryGetValue(SkipVote, out var skips) && Math.Abs(skips - max) < 0.01f;
        Info($"[Tiebreaker] {tiebreaker.Data.PlayerName} voted {vote.Suspect}; most votes ({max}): [{string.Join(", ", potential)}], skip tied {skipIsTie}");
        if (!potential.Contains(vote.Suspect) || (potential.Count < 2 && !skipIsTie)) return;

        var exiled = GameData.Instance.GetPlayerById(vote.Suspect);
        if (!exiled || exiled!.IsDead || exiled.Disconnected) return;

        Info($"[Tiebreaker] Tie broken: {exiled.PlayerName} exiled");
        @event.ExiledPlayer = exiled;
        RpcTiebreak(PlayerControl.LocalPlayer);
    }

    // "(Tie Breaker)" after the ejection text (BetterOtherRoles ExileControllerPatch).
    [HarmonyPatch(typeof(ExileController), "Begin")]
    [HarmonyPostfix]
    public static void BeginPostfix(ExileController __instance)
    {
        if (!_tiebreak) return;

        _tiebreak = false;
        __instance.completeString += $" ({MiraLocaleManager.Get("BetterOtherRoles.Modifier.Tiebreaker", "Tie Breaker")})";
        Info($"[Tiebreaker] Ejection text: {__instance.completeString}");
    }
}
