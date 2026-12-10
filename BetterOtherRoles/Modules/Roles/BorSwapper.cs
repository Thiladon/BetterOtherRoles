using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Spectators;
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
///     Swapper (BetterOtherRoles 1.7.1 Swapper, <see cref="SwapperRole"/>):
///     <list type="bullet">
///         <item>in a meeting, the living Swapper ticks two players (red, then yellow) and confirms under the meeting
///         ("Confirm Swap", "Swaps: n" on its left): the votes of both are swapped (host, MeetingCalculateVotesPatch) and
///         their lines change places at the results (MeetingHudPopulateVotesPatch);</item>
///         <item>one charge per swap, one more every <see cref="SwapperOptions.RechargeTasks"/> tasks done, up to
///         <see cref="SwapperOptions.MaxCharges"/> at once (a charge earned at the max is lost);</item>
///         <item>a swapped player dying in the meeting cancels the swap (the charge is given back);</item>
///         <item>it cannot fix the lights and the comms, nor call a meeting unless allowed.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorSwapper
{
    private const string CheckName = "BorSwapperCheck";

    // Swap of this meeting, on every client.
    private static byte _swapperId = byte.MaxValue;
    private static byte _swap1 = byte.MaxValue;
    private static byte _swap2 = byte.MaxValue;

    // The local Swapper.
    private static int _charges;
    private static int _rechargeAt;

    /// <summary>
    ///     Gets the swaps left of the local Swapper.
    /// </summary>
    public static int Charges => _charges;
    private static readonly Dictionary<byte, SpriteRenderer> Checks = [];
    private static readonly List<byte> Selected = [];
    private static bool _confirmed;
    private static GameObject? _panel;
    private static TextMeshPro? _label;
    private static TextMeshPro? _count;

    private static SwapperOptions Options => OptionGroupSingleton<SwapperOptions>.Instance;

    /// <summary>
    ///     Swaps the votes of two players in this meeting.
    /// </summary>
    /// <param name="swapper">The Swapper.</param>
    /// <param name="id1">The first player.</param>
    /// <param name="id2">The second player.</param>
    [MethodRpc((uint)BorRpc.SwapperSwap, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSwap(PlayerControl swapper, byte id1, byte id2)
    {
        Info($"[Swapper] Swap RPC from {(swapper && swapper.Data != null ? swapper.Data.PlayerName : "?")}: {id1} <-> {id2}");
        if (!swapper || !MeetingHud.Instance) return;

        _swapperId = swapper.PlayerId;
        _swap1 = id1;
        _swap2 = id2;
    }

    /// <summary>
    ///     A death in the meeting, once on every client (<see cref="Meeting.BorMeetingDeaths"/>): the swap of a dead player
    ///     is cancelled, its charge given back; the selection of the local Swapper too.
    /// </summary>
    /// <param name="target">The dead player.</param>
    public static void OnMeetingDeath(PlayerControl target)
    {
        var meeting = MeetingHud.Instance;
        if (!meeting || !target) return;

        var id = target.PlayerId;
        var swapped = id == _swap1 || id == _swap2;
        var local = PlayerControl.LocalPlayer;
        var mine = local && local.PlayerId == _swapperId;
        if (swapped)
        {
            Info($"[Swapper] {target.Data.PlayerName} died in the meeting: swap {_swap1} <-> {_swap2} cancelled");
            _swap1 = _swap2 = _swapperId = byte.MaxValue;
        }

        if (target.AmOwner && target.Data.Role is SwapperRole)
        {
            RemoveUi(meeting);
            return;
        }

        if (Checks.Remove(id, out var renderer) && renderer)
            Object.Destroy(renderer.gameObject);
        if (!swapped && !Selected.Contains(id)) return;

        if (swapped && mine && _confirmed) _charges++;
        Selected.Clear();
        _confirmed = false;
        foreach (var check in Checks.Values)
        {
            if (check) check.color = _charges > 0 ? Color.red : Color.gray;
        }

        UpdateTexts(Color.red);
    }

    // Host, end of the vote: the votes for the two swapped players change places (skips stay).
    [RegisterEvent]
    public static void ProcessVotesHandler(ProcessVotesEvent @event)
    {
        if (!IsSwapOn()) return;

        for (var i = 0; i < @event.Votes.Count; i++)
        {
            var vote = @event.Votes[i];
            if (vote.Suspect == _swap1)
                @event.Votes[i] = new CustomVote(vote.Voter, _swap2);
            else if (vote.Suspect == _swap2)
                @event.Votes[i] = new CustomVote(vote.Voter, _swap1);
        }

        var exiled = VotingUtils.GetExiled(@event.Votes, out var tie);
        Info($"[Swapper] Votes of {_swap1} and {_swap2} swapped: exiled {(exiled ? exiled!.PlayerName : "nobody")}, tie {tie}");
    }

    // The results: the lines of the two swapped players change places.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.PopulateResults))]
    [HarmonyPrefix]
    public static void PopulateResultsPrefix(MeetingHud __instance)
    {
        if (!IsSwapOn()) return;

        var area1 = __instance.playerStates.FirstOrDefault(x => x && (byte)x.PlayerId == _swap1);
        var area2 = __instance.playerStates.FirstOrDefault(x => x && (byte)x.PlayerId == _swap2);
        Info($"[Swapper] Results: lines of {_swap1} and {_swap2} swapped (found {(bool)area1}, {(bool)area2})");
        if (!area1 || !area2) return;

        __instance.StartCoroutine(Effects.Slide3D(area1!.transform, area1.transform.localPosition, area2!.transform.localPosition, 1.5f));
        __instance.StartCoroutine(Effects.Slide3D(area2.transform, area2.transform.localPosition, area1.transform.localPosition, 1.5f));
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete))]
    [HarmonyPostfix]
    public static void VotingCompletePostfix()
    {
        _swap1 = _swap2 = _swapperId = byte.MaxValue;
    }

    // Each meeting: the checks and the confirm button of the local living Swapper.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix(MeetingHud __instance)
    {
        _swap1 = _swap2 = _swapperId = byte.MaxValue;
        Checks.Clear();
        Selected.Clear();
        _confirmed = false;
        _panel = null;
        _label = null;
        _count = null;
        var local = PlayerControl.LocalPlayer;
        if (!IsAliveSwapper(local)) return;

        Info($"[Swapper] Meeting: {_charges} swap(s) left");
        foreach (var area in __instance.playerStates)
        {
            if (!area || area.AmDead || BorSpectators.IsSpectator((byte)area.PlayerId)) continue;
            if ((byte)area.PlayerId == local.PlayerId && Options.CanOnlySwapOthers.Value) continue;

            AddCheck(area);
        }

        CreatePanel(__instance);
    }

    // The confirm button shows once the meeting is on screen, until the results.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    public static void MeetingUpdatePostfix(MeetingHud __instance)
    {
        if (!_panel) return;

        var shown = __instance.state is MeetingHud.MeetingStates.Discussion or MeetingHud.MeetingStates.NotVoted or MeetingHud.MeetingStates.Voted;
        if (_panel!.activeSelf != shown)
            _panel.SetActive(shown);
    }

    // A charge more every few tasks done (BOR swapperUpdate).
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!IsAliveSwapper(local) || local.Data.Tasks == null) return;

        var done = local.Data.Tasks.ToArray().Count(x => x.Complete);
        while (done >= _rechargeAt)
        {
            _rechargeAt += Mathf.Max(1, (int)Options.RechargeTasks.Value);
            if (_charges >= (int)Options.MaxCharges.Value)
            {
                Info($"[Swapper] {done} tasks done: swap lost, already {_charges} (max {Options.MaxCharges.Value}), next at {_rechargeAt}"); // Development Debug Log
                continue;
            }

            _charges++;
            Info($"[Swapper] {done} tasks done: one more swap ({_charges}), next at {_rechargeAt}"); // Development Debug Log
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        _swap1 = _swap2 = _swapperId = byte.MaxValue;
        _charges = Options.InitialChargeCount;
        _rechargeAt = Mathf.Max(1, (int)Options.RechargeTasks.Value);
        Checks.Clear();
        Selected.Clear();
        _confirmed = false;
    }

    /// <summary>
    ///     State of the local Swapper given to the new one by a shift (<see cref="Modifiers.BorShiftState"/>): charges,
    ///     tasks left before the next charge.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <returns>The state.</returns>
    public static int[] SaveShiftState(PlayerControl local) => [_charges, _rechargeAt - Modifiers.BorShiftState.TasksDone(local)];

    /// <summary>
    ///     Takes the state of the former Swapper after a shift; the next charge counts on the tasks of the new one.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <param name="values">The state from <see cref="SaveShiftState"/>.</param>
    public static void LoadShiftState(PlayerControl local, int[] values)
    {
        _charges = values[0];
        _rechargeAt = Modifiers.BorShiftState.TasksDone(local) + Mathf.Max(1, values[1]);
        Info($"[Swapper] State after the shift: {_charges} charge(s), next at {_rechargeAt}"); // Development Debug Log
    }

    // The emergency button refused to a Swapper who may not call meetings, with the text of BetterOtherRoles 1.7.1.
    [HarmonyPatch(typeof(EmergencyMinigame), nameof(EmergencyMinigame.Update))]
    [HarmonyPostfix]
    public static void EmergencyUpdatePostfix(EmergencyMinigame __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.Role is not SwapperRole || Options.CanCallEmergency.Value) return;

        __instance.StatusText.text = MiraLocaleManager.Get("BetterOtherRoles.Role.Swapper.NoEmergency", "The Swapper can't start an emergency meeting");
        __instance.NumberText.text = string.Empty;
        __instance.ClosedLid.gameObject.SetActive(true);
        __instance.OpenLid.gameObject.SetActive(false);
        __instance.ButtonActive = false;
    }

    // The Swapper cannot use the consoles that fix the lights and the comms (BOR ConsoleCanUsePatch).
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    [HarmonyPrefix]
    public static bool ConsoleCanUsePrefix(Console __instance, ref float __result, ref bool canUse, ref bool couldUse)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.Role is not SwapperRole) return true;
        if (!__instance.TaskTypes.Any(x => x is TaskTypes.FixLights or TaskTypes.FixComms)) return true;

        canUse = couldUse = false;
        __result = float.MaxValue;
        return false;
    }

    [HarmonyPatch(typeof(SwitchMinigame), nameof(SwitchMinigame.Begin))]
    [HarmonyPostfix]
    public static void LightsBeginPostfix(SwitchMinigame __instance)
    {
        if (IsLocalSwapper()) __instance.Close();
    }

    [HarmonyPatch(typeof(TuneRadioMinigame), nameof(TuneRadioMinigame.Begin))]
    [HarmonyPostfix]
    public static void CommsBeginPostfix(TuneRadioMinigame __instance)
    {
        if (IsLocalSwapper() && (!ShipStatus.Instance || ShipStatus.Instance.Type != ShipStatus.MapType.Fungle)) __instance.Close();
    }

    private static void AddCheck(PlayerVoteArea area)
    {
        var template = area.Buttons ? area.Buttons.transform.Find("CancelButton") : null;
        if (!template) return;

        var check = Object.Instantiate(template!.gameObject, area.transform);
        check.name = CheckName;
        check.transform.localPosition = new Vector3(-0.95f, 0.03f, -1.3f);
        check.SetActive(true);
        var renderer = check.GetComponent<SpriteRenderer>();
        if (!renderer) return;

        renderer.sprite = BorAssets.SwapperCheck.LoadAsset();
        renderer.color = _charges > 0 ? Color.red : Color.gray;
        var id = (byte)area.PlayerId;
        Checks[id] = renderer;

        var passive = check.GetComponent<PassiveButton>();
        if (!passive) return;

        // A new event: RemoveAllListeners keeps the action saved in the prefab (the action of the copied button).
        passive.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        passive.OnClick.AddListener((Action)(() => Select(id)));
    }

    // BOR swapperOnClick: two players at most, a click on a ticked player unticks it.
    private static void Select(byte id)
    {
        var meeting = MeetingHud.Instance;
        if (!meeting || meeting.state >= MeetingHud.MeetingStates.Results || _charges <= 0 || _confirmed) return;
        if (!Checks.TryGetValue(id, out var renderer) || !renderer) return;

        if (Selected.Remove(id))
            renderer.color = Color.red;
        else if (Selected.Count < 2)
        {
            Selected.Add(id);
            renderer.color = Color.yellow;
        }

        Info($"[Swapper] Selection: [{string.Join(", ", Selected)}]");
        UpdateTexts(Selected.Count == 2 ? Color.yellow : Color.red);
    }

    // BOR swapperConfirm.
    private static void Confirm(MeetingHud meeting)
    {
        var local = PlayerControl.LocalPlayer;
        if (!meeting || meeting.state >= MeetingHud.MeetingStates.Results || !IsAliveSwapper(local)) return;
        if (Selected.Count != 2 || _charges <= 0 || _confirmed) return;

        _confirmed = true;
        _charges--;
        foreach (var (id, renderer) in Checks)
        {
            if (renderer) renderer.color = Selected.Contains(id) ? Color.green : Color.gray;
        }

        RpcSwap(local, Selected[0], Selected[1]);
        UpdateTexts(Color.green);
    }

    private static void CreatePanel(MeetingHud meeting)
    {
        var area = meeting.playerStates.Count > 0 ? meeting.playerStates[0] : null;
        var phone = Utilities.BorMeetingUtils.FindPhone(meeting);
        var baseTemplate = area ? area!.transform.Find("votePlayerBase") : null;
        if (!phone || !baseTemplate)
        {
            Warning($"[Swapper] Confirm button not made: phone {(bool)phone}, nameplate {(bool)baseTemplate}");
            return;
        }

        var parent = new GameObject("BorSwapperConfirm").transform;
        parent.SetParent(phone, false);
        var button = Object.Instantiate(baseTemplate!, parent);
        var mask = area!.transform.Find("MaskArea");
        if (mask)
            Object.Instantiate(mask, parent);

        var plate = ShipStatus.Instance ? ShipStatus.Instance.CosmeticsCache.GetNameplate("nameplate_NoPlate") : null;
        var plateRenderer = button.GetComponent<SpriteRenderer>();
        if (plate && plate!.Image && plateRenderer)
            plateRenderer.sprite = plate.Image;

        parent.localPosition = new Vector3(0f, -2.225f, -5f);
        parent.localScale = new Vector3(0.55f, 0.55f, 1f);

        _count = Object.Instantiate(area.NameText, parent);
        _count.name = "BorSwapperCount";
        _count.enableWordWrapping = false;
        _count.transform.localScale = Vector3.one * 1.7f;
        _count.transform.localPosition = new Vector3(-2.5f, 0f, 0f);

        _label = Object.Instantiate(area.NameText, button);
        _label.name = "BorSwapperLabel";
        _label.alignment = TextAlignmentOptions.Center;
        _label.transform.localPosition = new Vector3(0f, 0f, _label.transform.localPosition.z);
        _label.transform.localScale *= 1.7f;
        UpdateTexts(Color.red);

        var passive = button.GetComponent<PassiveButton>();
        if (passive)
        {
            // A new event: RemoveAllListeners keeps the action saved in the prefab (selecting the copied player).
            passive.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            passive.OnClick.AddListener((Action)(() => Confirm(meeting)));
        }

        _panel = parent.gameObject;
        _panel.SetActive(false);
    }

    private static void UpdateTexts(Color color)
    {
        if (_count)
            _count!.text = MiraLocaleManager.Get("BetterOtherRoles.Role.Swapper.Swaps", "Swaps: {0}").Replace("{0}", _charges.ToString(BetterOtherRolesPlugin.Culture));
        if (!_label) return;

        var text = _confirmed
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.Swapper.Swapping", "Swapping!")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.Swapper.Confirm", "Confirm Swap");
        _label!.text = $"{color.ToTextColor()}{text}</color>";
    }

    private static void RemoveUi(MeetingHud meeting)
    {
        foreach (var area in meeting.playerStates)
        {
            var check = area ? area.transform.Find(CheckName) : null;
            if (check) Object.Destroy(check!.gameObject);
        }

        Checks.Clear();
        Selected.Clear();
        if (_panel) Object.Destroy(_panel);
        _panel = null;
    }

    private static bool IsSwapOn()
    {
        if (_swap1 == byte.MaxValue || _swap2 == byte.MaxValue || !GameData.Instance) return false;

        var swapper = GameData.Instance.GetPlayerById(_swapperId);
        return swapper && !swapper!.IsDead && !swapper.Disconnected && swapper.Role is SwapperRole;
    }

    private static bool IsLocalSwapper()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && local.Data.Role is SwapperRole;
    }

    private static bool IsAliveSwapper(PlayerControl? player) =>
        player && player!.Data != null && !player.Data.IsDead && player.Data.Role is SwapperRole;
}
