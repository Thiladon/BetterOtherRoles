using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Tracker (BetterOtherRoles 1.7.1 Tracker, <see cref="BorTrackerRole"/>), for the local living Tracker:
///     <list type="bullet">
///         <item>the tracked player (one per game, or one per round with
///         <see cref="TrackerOptions.ResetTargetAfterMeeting"/>) is shown every <see cref="TrackerOptions.UpdateInterval"/>
///         by a blue arrow and / or a proximity detector (the danger meter of Hide and Seek, right of the screen); once
///         dead, its body;</item>
///         <item>the corpses tracking shows an arrow to each player murdered this round, for its duration.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorTracker
{
    // Players murdered this round: where they died (BOR deadBodyPositions), on every client.
    private static readonly List<Vector3> BodyPositions = [];

    private static readonly List<BorArrow> CorpseArrows = [];

    private static PlayerControl? _tracked;

    // Whether the tracked player was dead at the last update (sound once at its death).
    private static bool _trackedDead;
    private static bool _used;
    private static float _timer;
    private static float _corpsesTimer;
    private static Vector3 _lastPosition;
    private static bool _onMap;
    private static BorArrow? _arrow;
    private static GameObject? _meterParent;
    private static DangerMeter? _meter;

    private static TrackerOptions Options => OptionGroupSingleton<TrackerOptions>.Instance;

    /// <summary>
    ///     Gets whether the local Tracker chose its player.
    /// </summary>
    public static bool Used => _used;

    /// <summary>
    ///     Tracks a player (local).
    /// </summary>
    /// <param name="target">The player.</param>
    public static void Track(PlayerControl target)
    {
        Info($"[Tracker] Tracking {target.Data.PlayerName}");
        _tracked = target;
        _used = true;
        _timer = 0f;
    }

    /// <summary>
    ///     State of the local Tracker given to the new one by a shift (<see cref="Modifiers.BorShiftState"/>): whether it
    ///     chose its player, and who (255: nobody).
    /// </summary>
    /// <returns>The state.</returns>
    public static int[] SaveShiftState() => [_used ? 1 : 0, _tracked ? _tracked!.PlayerId : byte.MaxValue];

    /// <summary>
    ///     Takes the state of the former Tracker after a shift: the same player stays tracked.
    /// </summary>
    /// <param name="values">The state from <see cref="SaveShiftState"/>.</param>
    public static void LoadShiftState(int[] values)
    {
        ResetTracked();
        _used = values[0] == 1;
        var tracked = values[1] == byte.MaxValue || !GameData.Instance ? null : GameData.Instance.GetPlayerById((byte)values[1]);
        _tracked = tracked ? tracked!.Object : null;
        Info($"[Tracker] State after the shift: used {_used}, tracking {(_tracked ? _tracked!.Data.PlayerName : "nobody")}"); // Development Debug Log
    }

    /// <summary>
    ///     Starts the corpses tracking (local).
    /// </summary>
    /// <param name="duration">Its duration.</param>
    public static void TrackCorpses(float duration)
    {
        Info($"[Tracker] Corpses tracking for {duration} s: {BodyPositions.Count} body(ies)");
        _corpsesTimer = duration;
    }

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (@event.Target) BodyPositions.Add(@event.Target.transform.position);
    }

    // After a meeting: the bodies of the new round only; a new player to track, if chosen.
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        BodyPositions.Clear();
        if (@event.TriggeredByIntro || !Options.ResetTargetAfterMeeting.Value) return;

        Info("[Tracker] Meeting over: tracking reset");
        ResetTracked();
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        var alive = local && local.Data != null && !local.Data.IsDead && local.Data.Role is BorTrackerRole && !LobbyBehaviour.Instance;
        var meeting = MeetingHud.Instance || ExileController.Instance;
        UpdateTargetDeath(alive);
        UpdateTracked(alive, meeting);
        UpdateCorpses(alive && !meeting);
    }

    // The meter of the Tracker at half alpha, not the one of Hide and Seek (BOR DangerMeterPatch).
    [HarmonyPatch(typeof(DangerMeter), nameof(DangerMeter.SetFirstNBarColors))]
    [HarmonyPrefix]
    public static void SetFirstNBarColorsPrefix(DangerMeter __instance, ref Color color)
    {
        if (_meter && __instance == _meter) color = new Color(color.r, color.g, color.b, 0.5f);
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        BodyPositions.Clear();
        ResetTracked();
        _corpsesTimer = 0f;
        ClearCorpseArrows();
        if (_meterParent) Object.Destroy(_meterParent);
        _meterParent = null;
        _meter = null;
    }

    private static void UpdateTracked(bool alive, bool meeting)
    {
        var method = Options.TrackingMethod.Value;
        var shown = alive && !meeting && _tracked;
        if (!shown)
        {
            if (_arrow != null) _arrow.Destroy();
            _arrow = null;
            if (_meterParent) _meterParent!.SetActive(false);
            return;
        }

        _timer -= Time.deltaTime;
        if (_timer <= 0f)
        {
            _timer = Options.UpdateInterval.Value;
            _onMap = !_tracked!.Data.IsDead;
            _lastPosition = _tracked.transform.position;
            if (!_onMap)
            {
                var body = Object.FindObjectsOfType<DeadBody>().FirstOrDefault(x => x.ParentId == _tracked.PlayerId);
                if (body)
                {
                    _onMap = true;
                    _lastPosition = body!.transform.position;
                }
            }

            if (method is TrackerMethod.Proximity or TrackerMethod.Both) UpdateProximity();
        }

        if (method is TrackerMethod.Arrow or TrackerMethod.Both && _onMap)
        {
            _arrow ??= new BorArrow(Color.blue);
            _arrow.Update(_lastPosition);
        }
        else if (_arrow != null)
        {
            _arrow.Destroy();
            _arrow = null;
        }

        if (_meterParent) _meterParent!.SetActive(method is TrackerMethod.Proximity or TrackerMethod.Both);
    }

    // BOR Arrow.UpdateProximity: the danger meter of Hide and Seek, filled as the tracked player gets closer.
    private static void UpdateProximity()
    {
        if (!_meterParent)
        {
            var template = HudManager.Instance && HudManager.Instance.DangerMeter ? HudManager.Instance.DangerMeter.transform.parent : null;
            if (!template) return;

            _meterParent = Object.Instantiate(template!.gameObject, HudManager.Instance.transform);
            _meterParent.name = "BorTrackerMeter";
            _meterParent.transform.localPosition = new Vector3(3.7f, -1.6f, 0f);
            _meter = _meterParent.transform.GetChild(0).GetComponent<DangerMeter>();
            var background = _meterParent.transform.GetChild(0).GetChild(0).GetComponent<SpriteRenderer>();
            if (background) background.color = new Color(background.color.r, background.color.g, background.color.b, 0.5f);
        }

        if (!_meter) return;

        _meterParent!.SetActive(true);
        _meter!.gameObject.SetActive(true);
        var speed = GameOptionsManager.Instance.currentNormalGameOptions.PlayerSpeedMod;
        var distance = (_lastPosition - PlayerControl.LocalPlayer.transform.position).sqrMagnitude;
        if (distance >= 55f * speed) distance = float.MaxValue;
        var level1 = Mathf.Clamp01((55f - distance) / (55f - (15f * speed)));
        var level2 = Mathf.Clamp01((15f - distance) / (15f * speed));
        _meter.SetDangerValue(level1, level2);
    }

    private static void UpdateCorpses(bool shown)
    {
        _corpsesTimer -= Time.deltaTime;
        if (!shown || _corpsesTimer <= 0f)
        {
            ClearCorpseArrows();
            return;
        }

        if (CorpseArrows.Count != BodyPositions.Count)
        {
            ClearCorpseArrows();
            CorpseArrows.AddRange(BodyPositions.Select(_ => new BorArrow(BorColors.Tracker)));
        }

        for (var i = 0; i < BodyPositions.Count; i++)
        {
            CorpseArrows[i].Update(BodyPositions[i]);
        }
    }

    private static void ClearCorpseArrows()
    {
        foreach (var arrow in CorpseArrows)
        {
            arrow.Destroy();
        }

        CorpseArrows.Clear();
    }

    // A sound when the tracked player dies, whatever the death (SoundOnTargetDeath, Town of Us Sonar).
    private static void UpdateTargetDeath(bool alive)
    {
        var dead = _tracked && _tracked!.Data != null && _tracked.Data.IsDead;
        if (dead && !_trackedDead && alive && Options.SoundOnTargetDeath.Value)
        {
            Info($"[Tracker] Tracked player {_tracked!.Data!.PlayerName} died: sound");
            BorSounds.Play("trackerTargetDeath");
        }

        _trackedDead = dead;
    }

    private static void ResetTracked()
    {
        _tracked = null;
        _trackedDead = false;
        _used = false;
        _timer = 0f;
        _onMap = false;
        if (_arrow != null) _arrow.Destroy();
        _arrow = null;
    }
}
