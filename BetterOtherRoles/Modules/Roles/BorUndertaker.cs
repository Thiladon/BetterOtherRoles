using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Undertaker (BetterOtherRoles 1.7.1 Undertaker, <see cref="UndertakerRole"/>): the bodies being dragged, on every
///     client. The body slides (TOU-Mira 1.7.9 DragModifier) towards its place of BetterOtherRoles 1.7.1 (UndertakerUpdate):
///     behind the Undertaker while it walks, the same place while it stands still, stopped before a wall (it never goes
///     through one). In a vent (<see cref="UndertakerOptions.VentWithBody"/>), the
///     body is on the vent of the Undertaker. The body is dropped at the start of a meeting, at the death of the
///     Undertaker, or when it is gone (eaten, cleaned). The speed of the Undertaker changes while dragging
///     (<see cref="UndertakerOptions.SpeedModifier"/>); it cannot kill (<see cref="FindClosestTargetPostfix"/>)
///     nor, without the option, go into a vent.
/// </summary>
[HarmonyPatch]
public static class BorUndertaker
{
    // How fast the body slides towards its place (TOU-Mira 1.7.9 DragModifier.Update: 5, the body was too far behind
    // while walking).
    private const float SlideSpeed = 10f;

    // Space kept between the body and a wall.
    private const float WallMargin = 0.2f;

    // Small shifts of BetterOtherRoles 1.7.1 by direction (DirectionOffset): turned off for now (1 to put them back).
    private const float DirectionOffsetScale = 0f;

    // Distance of the body behind the Undertaker (BetterOtherRoles 1.7.1 UndertakerUpdate).
    private const float BehindDistance = 2f / 3f;

    // Components of a diagonal direction (BetterOtherRoles 1.7.1 Direction).
    private const float Diagonal = 0.70710677f;

    // Bodies being dragged, by Undertaker player id.
    private static readonly Dictionary<byte, DeadBody> Dragged = [];

    // Place each body slides towards, by Undertaker player id.
    private static readonly Dictionary<byte, Vector3> Places = [];

    /// <summary>
    ///     Gets whether a player is dragging a body.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it drags one.</returns>
    public static bool IsDragging(PlayerControl? player) => player && Dragged.ContainsKey(player!.PlayerId);

    /// <summary>
    ///     Gets whether a body is dragged by an Undertaker.
    /// </summary>
    /// <param name="body">The body.</param>
    /// <returns>Whether it is dragged.</returns>
    public static bool IsDraggedByAnyone(DeadBody body) => Dragged.Values.Any(x => x == body);

    /// <summary>
    ///     Gets the body a player drags.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The body, or null.</returns>
    public static DeadBody? GetDragged(PlayerControl? player) =>
        player && Dragged.TryGetValue(player!.PlayerId, out var body) && body ? body : null;

    /// <summary>
    ///     Sends to everyone that the Undertaker starts dragging a body.
    /// </summary>
    /// <param name="undertaker">The Undertaker.</param>
    /// <param name="bodyId">The player of the body.</param>
    [MethodRpc((uint)BorRpc.UndertakerDrag, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcDrag(PlayerControl undertaker, byte bodyId)
    {
        Info($"[Undertaker] Drag RPC received from {(undertaker && undertaker.Data != null ? undertaker.Data.PlayerName : "?")} for body {bodyId} (alive Undertaker: {undertaker && undertaker.Data != null && !undertaker.Data.IsDead && undertaker.Data.Role is UndertakerRole})");
        if (!undertaker || undertaker.Data == null || undertaker.Data.IsDead || undertaker.Data.Role is not UndertakerRole) return;

        var body = Helpers.GetBodyById(bodyId);
        if (!body || IsDraggedByAnyone(body!)) // TEMPORARY (debug logs)
            Warning($"[Undertaker] Drag refused: body {bodyId} {(body ? "already dragged" : "not found")}");
        if (!body || IsDraggedByAnyone(body!)) return;

        Info($"[Undertaker] Speed modifier while dragging: {OptionGroupSingleton<UndertakerOptions>.Instance.SpeedModifier.Value} %, vent with body: {OptionGroupSingleton<UndertakerOptions>.Instance.VentWithBody}");
        Dragged[undertaker.PlayerId] = body!;

        // No place yet: the body stays where it is until the Undertaker moves.
        Places.Remove(undertaker.PlayerId);
        Info($"[Undertaker] {undertaker.Data.PlayerName} drags the body of {bodyId}");
    }

    /// <summary>
    ///     Sends to everyone that the Undertaker drops its body, where it is for the Undertaker.
    /// </summary>
    /// <param name="undertaker">The Undertaker.</param>
    /// <param name="position">The place of the body.</param>
    [MethodRpc((uint)BorRpc.UndertakerDrop, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcDrop(PlayerControl undertaker, Vector2 position)
    {
        Info($"[Undertaker] Drop RPC received from {(undertaker ? undertaker.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")} at {position} (dragging: {undertaker && Dragged.ContainsKey(undertaker.PlayerId)})");
        if (!undertaker || !Dragged.TryGetValue(undertaker.PlayerId, out var body)) return;

        Dragged.Remove(undertaker.PlayerId);
        Info($"[Undertaker] {undertaker.Data.PlayerName} drops at {position}");
        if (body)
            body.transform.position = new Vector3(position.x, position.y, position.y / 1000f);
    }

    // Drops a body where it is, on this client only (every client does it: meeting, death).
    private static void DropHere(byte undertakerId)
    {
        if (!Dragged.Remove(undertakerId, out var body) || !body) return;

        Info($"[Undertaker] body dropped here (meeting or death of {undertakerId})");

        var position = body.transform.position;
        body.transform.position = new Vector3(position.x, position.y, position.y / 1000f);
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Dragged.Clear();
        Places.Clear();
    }

    // A meeting starts, on every client: every body is dropped (BetterOtherRoles 1.7.1: on a report).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        Info($"[Undertaker] Meeting starts: {Dragged.Count} dragged bodies dropped");
        foreach (var id in Dragged.Keys.ToList())
        {
            DropHere(id);
        }
    }

    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (@event.Player)
            DropHere(@event.Player.PlayerId);
    }

    // The bodies follow their Undertaker, on every client.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Dragged.Count == 0) return;

        foreach (var (id, body) in Dragged.ToList())
        {
            var info = GameData.Instance ? GameData.Instance.GetPlayerById(id) : null;
            var undertaker = info ? info!.Object : null;
            if (!undertaker || undertaker!.Data.IsDead || undertaker.Data.Disconnected || !body || !body.myCollider.enabled || !body.gameObject.activeSelf)
            {
                Info($"[Undertaker] Drag of Undertaker {id} stopped (Undertaker gone or dead, or body gone/cleaned)");
                Dragged.Remove(id);
                continue;
            }

            Follow(undertaker, body);
        }
    }

    private static void Follow(PlayerControl undertaker, DeadBody body)
    {
        var id = undertaker.PlayerId;
        var position = undertaker.transform.position;

        // In a vent: on the vent of the Undertaker (TOU-Mira 1.7.9), and kept there once out until it moves.
        if (undertaker.inVent)
        {
            var onVent = new Vector3(position.x, position.y, position.y / 1000f);
            body.transform.position = onVent;
            Places[id] = onVent;
            return;
        }

        // Walking: the place of BetterOtherRoles 1.7.1, behind the Undertaker, stopped before a wall. Standing still: the
        // last place is kept.
        var from = undertaker.GetTruePosition();
        var direction = undertaker.MyPhysics.body.velocity.normalized;
        if (direction != Vector2.zero)
        {
            var place = position - (Vector3)(direction * BehindDistance) + (Vector3)body.myCollider.offset + (DirectionOffset(direction) * DirectionOffsetScale);

            Places[id] = StopBeforeWall(from, place, position.z + 0.005f);
        }

        // Slides towards its place (TOU-Mira 1.7.9 DragModifier.Update), without going through a wall.
        if (!Places.TryGetValue(id, out var target)) return;

        var next = Vector3.Lerp(body.transform.position, target, SlideSpeed * Time.deltaTime);
        body.transform.position = StopBeforeWall(from, next, next.z);
    }

    // The place, or the last point before the first wall between the Undertaker and it.
    private static Vector3 StopBeforeWall(Vector2 from, Vector3 place, float z)
    {
        var delta = (Vector2)place - from;
        var distance = delta.magnitude;
        if (distance <= 0f) return new Vector3(place.x, place.y, z);

        var direction = delta / distance;
        foreach (var hit in Physics2D.RaycastAll(from, direction, distance, Constants.ShipAndObjectsMask))
        {
            if (!hit.collider || hit.collider.isTrigger) continue;

            var stop = hit.point - (direction * WallMargin);
            return new Vector3(stop.x, stop.y, z);
        }

        return new Vector3(place.x, place.y, z);
    }

    // Small shifts of the place behind the Undertaker, by direction (BetterOtherRoles 1.7.1 UndertakerUpdate).
    private static Vector3 DirectionOffset(Vector2 direction)
    {
        if (direction == Vector2.right) return new Vector3(0.3f, 0f, 0f);
        if (direction == Vector2.up) return new Vector3(0.15f, 0.2f, 0f);
        if (direction == Vector2.down) return new Vector3(0.15f, -0.2f, 0f);
        if (direction == new Vector2(-Diagonal, Diagonal)) return new Vector3(0f, 0.1f, 0f);
        if (direction == new Vector2(Diagonal, Diagonal)) return new Vector3(0.3f, 0.1f, 0f);
        if (direction == new Vector2(Diagonal, -Diagonal)) return new Vector3(0.3f, -0.2f, 0f);
        if (direction == new Vector2(-Diagonal, -Diagonal)) return new Vector3(0f, -0.2f, 0f);

        return Vector3.zero;
    }

    /// <summary>
    ///     No kill target while dragging a body (BetterOtherRoles 1.7.1 impostorSetTarget): the kill button is greyed.
    ///     A patch and not an override in <see cref="UndertakerRole"/>: in a class injected by Il2CppInterop, base.X() of a
    ///     game virtual method calls the override again (endless loop, the game crashes).
    /// </summary>
    [HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.FindClosestTarget))]
    [HarmonyPostfix]
    public static void FindClosestTargetPostfix(ImpostorRole __instance, ref PlayerControl? __result)
    {
        if (__result && IsDragging(__instance.Player))
            __result = null;
    }

    // Speed while dragging (BetterOtherRoles 1.7.1 UpdateUndertakerPhysics), on the side of the Undertaker.
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.FixedUpdate))]
    [HarmonyPostfix]
    public static void PhysicsFixedUpdatePostfix(PlayerPhysics __instance)
    {
        if (!__instance.myPlayer || !__instance.myPlayer.AmOwner || !IsDragging(__instance.myPlayer)) return;

        __instance.body.velocity *= 1f + (OptionGroupSingleton<UndertakerOptions>.Instance.SpeedModifier.Value / 100f);
    }

    // No vent while dragging a body, unless the option allows it (BetterOtherRoles 1.7.1 Disable vent while dragging).
    [HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
    [HarmonyPostfix]
    public static void VentCanUsePostfix(NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!pc || !pc.Object || pc.Object.inVent || !IsDragging(pc.Object) || OptionGroupSingleton<UndertakerOptions>.Instance.VentWithBody) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;
    }
}
