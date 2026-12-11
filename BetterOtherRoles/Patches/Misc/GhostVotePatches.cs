using BetterOtherRoles.Modules.Roles;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     With anonymous votes, the vote icons in the color of the voters, as BetterOtherRoles 1.7.1
///     (MeetingHudBloopAVoteIconPatch), for a dead player who sees the votes (<see cref="BorGhostInfo.SeesVotes"/>) and
///     for the Mayor who has done enough tasks (<see cref="BorMayor.SeesVoteColors"/>).
///     MiraAPI shows the results itself (its PopulateResults prefix skips the game's), so the icons are colored after it:
///     its icons of a line follow the order of the votes for that line.
/// </summary>
[HarmonyPatch]
public static class GhostVotePatches
{
    // Skipped vote (MeetingHud.VoterState.SkippedVote).
    private const byte Skipped = 253;

    // Postfix: runs even though the MiraAPI prefix skipped the original.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.PopulateResults))]
    [HarmonyPostfix]
    public static void PopulateResultsPostfix(MeetingHud __instance, Il2CppStructArray<MeetingHud.VoterState> states)
    {
        if (!GameManager.Instance.LogicOptions.GetAnonymousVotes()) return;

        if (!BorGhostInfo.SeesVotes && !BorMayor.SeesVoteColors()) return;

        var votes = states.ToArray();
        foreach (var area in __instance.playerStates)
        {
            if (area)
                Color(area.transform, votes, (byte)area.PlayerId);
        }

        if (__instance.SkippedVoting)
            Color(__instance.SkippedVoting.transform, votes, Skipped);
    }

    // The last icons of a line, one per vote for it, in the order of the votes.
    private static void Color(Transform parent, MeetingHud.VoterState[] votes, byte suspect)
    {
        var spreader = parent.GetComponent<VoteSpreader>();
        if (!spreader) return;

        var voters = votes.Where(x => x.VotedForId == suspect).ToList();
        var icons = spreader.Votes;
        var first = icons.Count - voters.Count;
        if (first < 0) return;

        for (var i = 0; i < voters.Count; i++)
        {
            var voter = GameData.Instance.GetPlayerById(voters[i].VoterId);
            var icon = icons[first + i];
            if (voter && icon)
                PlayerMaterial.SetColors(voter!.DefaultOutfit.ColorId, icon);
        }
    }
}
