using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using UnityEngine;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Anti Teleport (BetterOtherRoles 1.7.1 AntiTeleport): the local player's place is kept when a meeting starts (if it
///     could move), and it goes back there after the meeting: after the ejection, and after the choice of the spawn room
///     (SpawnInMinigame).
/// </summary>
[HarmonyPatch]
public sealed class AntiTeleportModifier : BorGameModifier
{
    // Place of the local player when the meeting started (zero: none).
    private static Vector3 _position;

    public override string IdPart => "AntiTeleport";

    public override IBorModifierOptions Options => OptionGroupSingleton<AntiTeleportOptions>.Instance;

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.HasModifier<AntiTeleportModifier>()) return;

        // Only from a place it could move from (not on a ladder, a zipline or a moving platform).
        if (!local.MyPhysics || !local.MyPhysics.enabled || (!local.moveable && !local.inVent) || local.onLadder || local.inMovingPlat) return;

        _position = local.transform.position;
        Info($"[AntiTeleport] Place kept: {_position}");
    }

    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro)
        {
            _position = Vector3.zero;
            return;
        }

        GoBack();
    }

    // After the choice of the spawn room (Airship, BorSpawnChoice).
    [HarmonyPatch(typeof(SpawnInMinigame), nameof(SpawnInMinigame.Close))]
    [HarmonyPostfix]
    public static void SpawnClosePostfix() => GoBack();

    private static void GoBack()
    {
        var local = PlayerControl.LocalPlayer;
        if (_position == Vector3.zero || !local || local.Data == null || local.Data.IsDead || !local.HasModifier<AntiTeleportModifier>()) return;

        Info($"[AntiTeleport] Back to {_position}");
        local.NetTransform.RpcSnapTo(_position);
    }
}
