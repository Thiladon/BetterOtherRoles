using BetterOtherRoles.Options;
using MiraAPI.Events;
using MiraAPI.GameOptions;
using HarmonyLib;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Utilities;
using MiraAPI.Voting;

namespace BetterOtherRoles.Modules.Meeting;

/// <summary>
///     A player killed during a meeting (TOU-Mira 1.7.9 HandleMeetingMurder; MiraAPI only handles a player who leaves):
///     their line shows them dead and their own vote goes away (the votes of the dead are not counted), the votes cast
///     against them are given back to their voters, as MiraAPI does when a player leaves. The victim closes their
///     minigame and can no longer vote (the game shows the meeting of the dead). Time is added to the meeting
///     (<see cref="GameplayOptions.AddedMeetingDeathTime"/>).
/// </summary>
[HarmonyPatch]
public static class BorMeetingDeaths
{
    // Players already handled in this meeting (the murder and the death both come).
    private static readonly HashSet<byte> Handled = [];

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix()
    {
        Handled.Clear();
    }

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        Handle(@event.Target, "murder");
    }

    // MiraAPI 0.6.1 drops the confirmation of the murder when the victim is already dead on the client (the victim sent
    // its ghost role first, seen when the victim is the host): there is no murder event then, only the death.
    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (@event.DeathReason != DeathReason.Exile)
            Handle(@event.Player, "death");
    }

    private static void Handle(PlayerControl target, string from)
    {
        var meeting = MeetingHud.Instance;
        if (!meeting || !target || meeting.playerStates == null) return;
        if (!Handled.Add(target.PlayerId)) return;

        var area = meeting.playerStates.FirstOrDefault(x => x && (byte)x.PlayerId == target.PlayerId);
        if (!area) return;

        Info($"[Meeting] {target.Data.PlayerName} killed during the meeting (from the {from}): had voted {area!.DidVote}, area set dead, state {meeting.state}, victim is me {target.AmOwner}");
        Guesser.BorGuesser.OnMeetingDeath(target);
        Roles.BorSwapper.OnMeetingDeath(target);
        if (area!.DidVote)
            area.UnsetVote();
        area.SetDead(true);

        // A player who had selected the dead player (confirm and cancel buttons shown on their line) loses the selection.
        if (area.Buttons && area.Buttons.activeSelf)
        {
            Info($"[Meeting] Selection of {target.Data.PlayerName} cancelled: dead");
            area.ClearButtons();
        }

        // Time added on every client (each one counts the time of the meeting): the meeting timer goes back.
        var added = OptionGroupSingleton<GameplayOptions>.Instance.AddedMeetingDeathTime.Value;
        if (added > 0f && meeting.state is > MeetingHud.MeetingStates.Animating and < MeetingHud.MeetingStates.Results)
            Info($"[Meeting] {added} s added to the meeting (timer {meeting.discussionTimer:0.#} -> {meeting.discussionTimer - added:0.#})");
        if (added > 0f && meeting.state is > MeetingHud.MeetingStates.Animating and < MeetingHud.MeetingStates.Results)
            meeting.discussionTimer -= added;

        if (target.AmOwner)
        {
            foreach (var state in meeting.playerStates)
            {
                if (state)
                    state.ClearButtons();
            }

            if (Minigame.Instance)
                Minigame.Instance.Close();
        }

        if (!AmongUsClient.Instance.AmHost) return;

        // Votes given back as MiraAPI does for a player who leaves (MeetingHudPatches.HandleDisconnect).
        foreach (var voter in Helpers.GetAlivePlayers())
        {
            var data = voter.GetVoteData();
            if (!data.VotedFor(target.PlayerId)) continue;

            var count = data.Votes.RemoveAll(x => x.Suspect == target.PlayerId);
            Info($"[Meeting] Host: {count} vote(s) of {voter.Data.PlayerName} against {target.Data.PlayerName} given back");
            data.IncreaseRemainingVotes(count);
            VotingUtils.RpcRemoveVote(PlayerControl.LocalPlayer, voter.PlayerId, target.PlayerId);
        }

        meeting.SetDirtyBit(1U);
        meeting.CheckForEndVoting();
    }
}
