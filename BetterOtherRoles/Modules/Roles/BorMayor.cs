using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.GameOptions;
using MiraAPI.Translation;
using MiraAPI.Voting;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Mayor (BetterOtherRoles 1.7.1 Mayor, <see cref="MayorRole"/>):
///     <list type="bullet">
///         <item>its vote counts twice: the host adds a second vote, shown as a second icon (MeetingCalculateVotesPatch);</item>
///         <item>with <see cref="MayorOptions.CanSeeVoteColors"/>, it sees the colors of the anonymous votes once enough
///         tasks are done (MeetingHudBloopAVoteIconPatch);</item>
///         <item>with <see cref="MayorOptions.ChooseSingleVote"/>, a "Double Vote" button under the meeting switches the
///         double vote on and off, until it votes or until the end of the vote (mayorToggleVoteTwice); the choice stays
///         for the next meetings. Unlike BOR, the double vote is off at the start of the game (choice of the user):
///         the Mayor switches it on.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorMayor
{
    // Mayors who switched their double vote on, in this game (with ChooseSingleVote; without it, every Mayor votes twice).
    private static readonly HashSet<byte> DoubleVote = [];

    // Double vote button of the local Mayor, in this meeting.
    private static GameObject? _toggle;
    private static TextMeshPro? _label;

    private static MayorOptions Options => OptionGroupSingleton<MayorOptions>.Instance;

    /// <summary>
    ///     The Shifter and the chosen player swap their roles: the double vote choice goes with the role.
    /// </summary>
    /// <param name="first">The Shifter.</param>
    /// <param name="second">The chosen player.</param>
    public static void SwapOwners(byte first, byte second) => Modifiers.BorShiftState.SwapKeys(DoubleVote, first, second);

    /// <summary>
    ///     Gets whether the vote of a Mayor counts twice.
    /// </summary>
    /// <param name="mayorId">The Mayor.</param>
    /// <returns>Whether it does.</returns>
    public static bool VotesTwice(byte mayorId) => Options.ChooseSingleVote.Value == MayorSingleVote.Off || DoubleVote.Contains(mayorId);

    /// <summary>
    ///     Sends to everyone whether the vote of the Mayor counts twice.
    /// </summary>
    /// <param name="mayor">The Mayor.</param>
    /// <param name="voteTwice">Whether its vote counts twice.</param>
    [MethodRpc((uint)BorRpc.MayorSetVoteTwice, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSetVoteTwice(PlayerControl mayor, bool voteTwice)
    {
        Info($"[Mayor] Vote twice RPC received from {(mayor && mayor.Data != null ? mayor.Data.PlayerName : "?")}: {voteTwice}");
        if (!mayor) return;

        if (voteTwice)
            DoubleVote.Add(mayor.PlayerId);
        else
            DoubleVote.Remove(mayor.PlayerId);
    }

    // Start of a game, on every client: the double vote of every Mayor is off again.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Mayor] Game start: {DoubleVote.Count} double votes cleared");
        DoubleVote.Clear();
    }

    // Host, end of the vote: a second vote for each living Mayor who votes twice, skips included (BOR).
    [RegisterEvent]
    public static void ProcessVotesHandler(ProcessVotesEvent @event)
    {
        var extra = new List<CustomVote>();
        foreach (var vote in @event.Votes)
        {
            var voter = GameData.Instance.GetPlayerById(vote.Voter);
            if (!voter || voter!.IsDead || voter.Disconnected || voter.Role is not MayorRole || !VotesTwice(vote.Voter)) continue;

            extra.Add(new CustomVote(vote.Voter, vote.Suspect));
        }

        if (extra.Count == 0) return;

        // The second icon right after the first one.
        foreach (var vote in extra)
        {
            var index = @event.Votes.FindIndex(x => x.Voter == vote.Voter && x.Suspect == vote.Suspect);
            @event.Votes.Insert(index + 1, vote);
        }

        // MiraAPI takes the votes again (and the exiled player from them) once they changed.
        var exiled = VotingUtils.GetExiled(@event.Votes, out var tie);
        Info($"[Mayor] {extra.Count} Mayor vote(s) counted twice: exiled {(exiled ? exiled!.PlayerName : "nobody")}, tie {tie}");
    }

    /// <summary>
    ///     Gets whether the local player is the Mayor who sees the colors of the anonymous votes (option, tasks done);
    ///     the icons are colored by GhostVotePatches.
    /// </summary>
    /// <returns>Whether it is.</returns>
    public static bool SeesVoteColors()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.Role is not MayorRole || !Options.CanSeeVoteColors.Value) return false;

        var done = local.Data.Tasks?.ToArray().Count(x => x.Complete) ?? 0;
        return done >= (int)Options.TasksNeededToSeeVoteColors.Value;
    }

    // Each meeting: the double vote button of the local living Mayor.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix(MeetingHud __instance)
    {
        _toggle = null;
        _label = null;
        var local = PlayerControl.LocalPlayer;
        if (!IsAliveMayor(local) || Options.ChooseSingleVote.Value == MayorSingleVote.Off) return;

        CreateToggle(__instance);
    }

    // The button shows once the meeting is on screen (BOR: after its 7.27 s animation), until the results.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    public static void MeetingUpdatePostfix(MeetingHud __instance)
    {
        if (!_toggle) return;

        var shown = __instance.state is MeetingHud.MeetingStates.Discussion or MeetingHud.MeetingStates.NotVoted or MeetingHud.MeetingStates.Voted;
        if (_toggle!.activeSelf != shown)
            _toggle.SetActive(shown);
    }

    // A nameplate under the meeting (BOR meetingExtraButton), with "Double Vote: On / Off".
    private static void CreateToggle(MeetingHud meeting)
    {
        var area = meeting.playerStates.Count > 0 ? meeting.playerStates[0] : null;
        var phone = Utilities.BorMeetingUtils.FindPhone(meeting);
        var baseTemplate = area ? area!.transform.Find("votePlayerBase") : null;
        if (!phone || !baseTemplate)
        {
            Warning($"[Mayor] Double vote button not made: phone {(bool)phone}, nameplate {(bool)baseTemplate}");
            return;
        }

        var parent = new GameObject("BorMayorDoubleVote").transform;
        parent.SetParent(phone, false);
        var button = Object.Instantiate(baseTemplate!, parent);
        var mask = area!.transform.Find("MaskArea");
        if (mask)
            Object.Instantiate(mask, parent);

        var plate = ShipStatus.Instance ? ShipStatus.Instance.CosmeticsCache.GetNameplate("nameplate_NoPlate") : null;
        var renderer = button.GetComponent<SpriteRenderer>();
        if (plate && plate!.Image && renderer)
            renderer.sprite = plate.Image;

        parent.localPosition = new Vector3(0f, -2.225f, -5f);
        parent.localScale = new Vector3(0.55f, 0.55f, 1f);

        _label = Object.Instantiate(area.NameText, button);
        _label.name = "BorMayorDoubleVoteLabel";
        _label.alignment = TextAlignmentOptions.Center;
        _label.transform.localPosition = new Vector3(0f, 0f, _label.transform.localPosition.z);
        var scale = _label.transform.localScale.x;
        _label.transform.localScale = new Vector3(scale * 1.5f, scale * 1.7f, scale * 1.7f);
        UpdateLabel();

        var passive = button.GetComponent<PassiveButton>();
        if (passive)
        {
            // A new event: RemoveAllListeners keeps the action saved in the prefab (selecting the copied player).
            passive.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            passive.OnClick.AddListener((Action)(() => Toggle(meeting)));
        }

        _toggle = parent.gameObject;
        _toggle.SetActive(false);
        Info($"[Mayor] Double vote button made (mode {Options.ChooseSingleVote.Value}, votes twice {VotesTwice(PlayerControl.LocalPlayer.PlayerId)})");
    }

    private static void Toggle(MeetingHud meeting)
    {
        var local = PlayerControl.LocalPlayer;
        if (!meeting || meeting.state >= MeetingHud.MeetingStates.Results || !IsAliveMayor(local)) return;

        // Before voting only: no change once the Mayor voted.
        if (Options.ChooseSingleVote.Value == MayorSingleVote.BeforeVoting)
        {
            var own = meeting.playerStates.FirstOrDefault(x => x && (byte)x.PlayerId == local.PlayerId);
            if (own && own!.DidVote)
            {
                Info("[Mayor] Double vote not changed: the Mayor already voted");
                BorSounds.Play("fail");
                return;
            }
        }

        RpcSetVoteTwice(local, !VotesTwice(local.PlayerId));
        UpdateLabel();
    }

    private static void UpdateLabel()
    {
        if (!_label) return;

        var on = VotesTwice(PlayerControl.LocalPlayer.PlayerId);
        var state = on
            ? $"{Color.green.ToTextColor()}{MiraLocaleManager.Get("BetterOtherRoles.Role.MayorDoubleVoteOn", "On")}</color>"
            : $"{Color.red.ToTextColor()}{MiraLocaleManager.Get("BetterOtherRoles.Role.MayorDoubleVoteOff", "Off")}</color>";
        var text = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Role.MayorDoubleVote", "Double Vote: {0}"), state);
        _label!.text = $"{BorColors.Mayor.ToTextColor()}{text}</color>";
    }

    private static bool IsAliveMayor(PlayerControl? player) =>
        player && player!.Data != null && !player.Data.IsDead && player.Data.Role is MayorRole;
}
