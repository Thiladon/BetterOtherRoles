using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Bait (BetterOtherRoles 1.7.1): its killer reports its body by itself, after a delay drawn between
///     <see cref="BaitOptions.ReportDelayMin"/> and <see cref="BaitOptions.ReportDelayMax"/> (whole seconds), and sees an
///     orange flash with <see cref="BaitOptions.KillFlash"/>. Hidden from its own player until death with
///     <see cref="ModifierOptions.HiddenUntilDeath"/>.
///     The killer's client reports with CmdReportDeadBody: the report patches (Vampire, Undertaker, Sticky Bomber...) run
///     as for a normal report, which BetterOtherRoles calls by hand.
/// </summary>
[HarmonyPatch]
public sealed class BaitModifier : BorGameModifier
{
    // Bait id → time left before the local killer reports it.
    private static readonly Dictionary<byte, float> PendingReports = [];

    public override string IdPart => "Bait";

    public override IBorModifierOptions Options => OptionGroupSingleton<BaitOptions>.Instance;

    public override bool HideOnUi => ModifierOptions.IsHidden(Player) || base.HideOnUi;

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        var killer = @event.Source;
        var target = @event.Target;
        if (!killer || !target || !killer.AmOwner || killer == target || !target.HasModifier<BaitModifier>()) return;

        var options = OptionGroupSingleton<BaitOptions>.Instance;
        var max = Mathf.RoundToInt(options.ReportDelayMax.Value);
        var min = Mathf.Min(Mathf.RoundToInt(options.ReportDelayMin.Value), max);
        var delay = (float)Random.RandomRangeInt(min, max + 1);
        PendingReports[target.PlayerId] = delay;
        Info($"[Bait] The Bait {target.Data.PlayerName} was killed by me: report in {delay} s");

        if (options.KillFlash.Value) BorFlash.Show(new Color(204f / 255f, 102f / 255f, 0f));
    }

    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) PendingReports.Clear();
    }

    // BetterOtherRoles forgets the pending reports at the meeting.
    [RegisterEvent]
    public static void StartMeetingHandler(StartMeetingEvent @event) => PendingReports.Clear();

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    [HarmonyPostfix]
    public static void FixedUpdatePostfix(PlayerControl __instance)
    {
        if (PendingReports.Count == 0 || !__instance.AmOwner) return;

        foreach (var (baitId, timeLeft) in PendingReports.ToArray())
        {
            if (timeLeft > 0f)
            {
                PendingReports[baitId] = timeLeft - Time.fixedDeltaTime;
                continue;
            }

            PendingReports.Remove(baitId);
            var bait = GameData.Instance ? GameData.Instance.GetPlayerById(baitId) : null;
            if (!bait || MeetingHud.Instance) continue;

            Info($"[Bait] Report of the Bait {bait!.PlayerName}");
            __instance.CmdReportDeadBody(bait);
        }
    }
}
