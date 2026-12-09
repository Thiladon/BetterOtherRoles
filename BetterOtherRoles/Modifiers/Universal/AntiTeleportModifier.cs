using BetterOtherRoles.Modules.Roles;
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

        // Only from a place it could move from (not on a ladder, a zipline or a moving platform), as BetterOtherRoles:
        // also while held by the portable cameras of the Security Guard or going through the portals.
        var cameras = BorSecurityGuard.Minigame && Minigame.Instance == BorSecurityGuard.Minigame;
        var portal = BorPortals.Teleporting && !local.moveable;
        var free = local.moveable || local.inVent || cameras || portal;
        Info($"[AntiTeleport] Meeting: physics {(local.MyPhysics && local.MyPhysics.enabled)}, moveable {local.moveable}, vent {local.inVent}, cameras {cameras}, portal {portal}, ladder {local.onLadder}, moving platform {local.inMovingPlat}"); // Development Debug Log
        if (!local.MyPhysics || !local.MyPhysics.enabled || !free || local.onLadder || local.inMovingPlat)
        {
            Info($"[AntiTeleport] Place not kept, still {_position}"); // Development Debug Log
            return;
        }

        _position = local.transform.position;
        Info($"[AntiTeleport] Place kept: {_position}"); // Development Debug Log
    }

    // The place where the local player takes a zipline (The Fungle), as BetterOtherRoles: a meeting during the ride
    // brings it back there (BOR keeps it for any player on the zipline, here only for the local one).
    [HarmonyPatch(typeof(ZiplineBehaviour), nameof(ZiplineBehaviour.Use), typeof(PlayerControl), typeof(bool))]
    [HarmonyPrefix]
    public static void ZiplinePrefix(PlayerControl player)
    {
        if (!player || !player.AmOwner || !player.HasModifier<AntiTeleportModifier>()) return;

        _position = player.transform.position;
        Info($"[AntiTeleport] Place kept before the zipline: {_position}"); // Development Debug Log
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

        Info($"[AntiTeleport] Back to {_position}"); // Development Debug Log
        local.NetTransform.RpcSnapTo(_position);
    }
}
