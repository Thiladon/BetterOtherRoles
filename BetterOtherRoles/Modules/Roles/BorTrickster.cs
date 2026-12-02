using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Trickster (BetterOtherRoles 1.7.1 Trickster and JackInTheBox, <see cref="TricksterRole"/>): boxes (3 by default) are
///     placed, seen only by the Trickster and the dead. After the next meeting they become vents linked in a ring, that
///     only the Trickster can use. Then it can turn the lights off for a while (the lights of the crew only).
///     The state is the same on every client.
/// </summary>
[HarmonyPatch]
public static class BorTrickster
{
    private const string VentPrefix = "JackInTheBoxVent_";
    private const int FrameCount = 18;
    private const float AnimationTime = 0.6f;

    // Usable distance of a box vent, short to avoid getting stuck near objects (BetterOtherRoles 1.7.1).
    private const float BoxUsableDistance = 0.4f;

    private sealed class Box
    {
        public GameObject Object = null!;
        public Vent Vent = null!;
        public SpriteRenderer Renderer = null!;
    }

    private static readonly List<Box> Boxes = [];
    private static readonly Sprite?[] Frames = new Sprite?[FrameCount];
    private static readonly List<(Box Box, float Start)> Animations = [];
    private static bool _converted;
    private static float _lightsOutDuration;

    /// <summary>
    ///     Gets the time left of the lights out, 0 when they are on.
    /// </summary>
    public static float LightsOutTimer { get; private set; }

    /// <summary>
    ///     Gets whether all the boxes are placed.
    /// </summary>
    public static bool LimitReached => Boxes.Count >= BoxLimit;

    // Number of boxes in the game (lobby option, 3 in BetterOtherRoles 1.7.1).
    private static int BoxLimit => (int)OptionGroupSingleton<TricksterOptions>.Instance.BoxCount.Value;

    /// <summary>
    ///     Gets whether the boxes are vents (after the meeting that follows the last box).
    /// </summary>
    public static bool Converted => _converted;

    /// <summary>
    ///     Sends to everyone that the Trickster places a box.
    /// </summary>
    /// <param name="trickster">The Trickster.</param>
    /// <param name="position">The position of the box.</param>
    [MethodRpc((uint)BorRpc.TricksterPlaceBox, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcPlaceBox(PlayerControl trickster, Vector2 position)
    {
        Info($"[Trickster] Place box RPC received from {(trickster && trickster.Data != null ? trickster.Data.PlayerName : "?")} at {position} (boxes {Boxes.Count}, converted {_converted})");
        if (!trickster || trickster.Data == null || trickster.Data.Role is not TricksterRole || LimitReached || _converted || !ShipStatus.Instance)
        {
            Warning("[Trickster] Box refused (not a Trickster, limit reached, already vents or no map)");
            return;
        }

        CreateBox(trickster, position);
    }

    /// <summary>
    ///     Sends to everyone that the Trickster turns the lights off.
    /// </summary>
    /// <param name="trickster">The Trickster.</param>
    [MethodRpc((uint)BorRpc.TricksterLightsOut, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcLightsOut(PlayerControl trickster)
    {
        Info($"[Trickster] Lights out RPC received from {(trickster && trickster.Data != null ? trickster.Data.PlayerName : "?")}");
        if (!trickster || trickster.Data == null || trickster.Data.Role is not TricksterRole) return;

        _lightsOutDuration = OptionGroupSingleton<TricksterOptions>.Instance.LightsOutDuration.Value;
        LightsOutTimer = _lightsOutDuration;
        Info($"[Trickster] Lights out for {_lightsOutDuration} s");
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix() => Reset("game start");

    // The map is gone, with its boxes.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.OnDestroy))]
    [HarmonyPostfix]
    public static void ShipDestroyPostfix() => Reset("map destroyed");

    private static void Reset(string reason)
    {
        Info($"[Trickster] Reset ({reason}): {Boxes.Count} box(es), lights out {LightsOutTimer:0.##}");
        Boxes.Clear();
        Animations.Clear();
        _converted = false;
        LightsOutTimer = 0f;
    }

    // The boxes become vents once a meeting is over, when all of them are placed (BetterOtherRoles 1.7.1 ExileController).
    [RegisterEvent]
    public static void EndMeetingHandler(EndMeetingEvent @event)
    {
        Info($"[Trickster] Meeting over: boxes {Boxes.Count}, converted {_converted}");
        if (!LimitReached || _converted) return;

        foreach (var box in Boxes)
        {
            box.Object.SetActive(true);
            box.Vent.gameObject.SetActive(true);
            box.Renderer.color = new Color(1f, 1f, 1f, 1f);
        }

        // Ring of the 3 boxes, as in BetterOtherRoles 1.7.1.
        for (var i = 0; i < Boxes.Count - 1; i++)
        {
            Boxes[i].Vent.Right = Boxes[i + 1].Vent;
            Boxes[i + 1].Vent.Left = Boxes[i].Vent;
        }

        Boxes[0].Vent.Left = Boxes[^1].Vent;
        Boxes[^1].Vent.Right = Boxes[0].Vent;
        _converted = true;
        Info($"[Trickster] Boxes are vents now: {string.Join(", ", Boxes.Select(x => x.Vent.name))}");
    }

    // Counts down the lights out, shows the boxes to who may see them and plays the animations, on every client.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (LightsOutTimer > 0f)
            LightsOutTimer = Mathf.Max(0f, LightsOutTimer - Time.deltaTime);

        if (Boxes.Count == 0) return;

        var local = PlayerControl.LocalPlayer;
        if (!_converted && local && local.Data != null)
        {
            var visible = local.Data.Role is TricksterRole || local.Data.IsDead;
            foreach (var box in Boxes)
            {
                if (box.Object && box.Object.activeSelf != visible)
                    box.Object.SetActive(visible);
            }
        }

        for (var i = Animations.Count - 1; i >= 0; i--)
        {
            var (box, start) = Animations[i];
            var progress = Mathf.Clamp01((Time.time - start) / AnimationTime);
            if (box.Renderer)
                box.Renderer.sprite = Frame(progress >= 1f ? 0 : (int)(progress * FrameCount));

            if (progress >= 1f || !box.Renderer)
                Animations.RemoveAt(i);
        }
    }

    // A player goes into or out of a box: the box plays its animation (BetterOtherRoles 1.7.1 startAnimation).
    [HarmonyPatch(typeof(Vent), "EnterVent")]
    [HarmonyPatch(typeof(Vent), "ExitVent")]
    [HarmonyPrefix]
    public static void VentMovePrefix(Vent __instance)
    {
        if (!IsBoxVent(__instance)) return;

        var box = Boxes.Find(x => x.Vent == __instance);
        if (box == null) return;

        Animations.RemoveAll(x => x.Box == box);
        Animations.Add((box, Time.time));
        BorSounds.Play("tricksterUseBoxVent");
    }

    // Only the Trickster uses the boxes, at a short distance, even with a wall in between (BetterOtherRoles 1.7.1).
    [HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
    [HarmonyPostfix]
    public static void CanUsePostfix(Vent __instance, NetworkedPlayerInfo pc, ref float __result, ref bool canUse, ref bool couldUse)
    {
        if (!IsBoxVent(__instance)) return;

        if (!pc || pc.Role is not TricksterRole || !_converted)
        {
            canUse = false;
            couldUse = false;
            __result = float.MaxValue;
            return;
        }

        if (!couldUse || !pc.Object) return;

        var distance = Vector2.Distance(pc.Object.Collider.bounds.center, __instance.transform.position);
        canUse = distance <= BoxUsableDistance;
        __result = distance;
    }

    // Light of the crew while the lights are out: dark, with a short fade at both ends (BetterOtherRoles 1.7.1).
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    [HarmonyPrefix]
    public static bool LightRadiusPrefix(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (LightsOutTimer <= 0f || !player || player.IsDead || !player.Role || player.Role.IsImpostor || player.Role is IHasImpostorVision { HasImpostorVision: true })
            return true;

        var lerp = 1f;
        if (_lightsOutDuration - LightsOutTimer < 0.5f)
            lerp = Mathf.Clamp01((_lightsOutDuration - LightsOutTimer) * 2f);
        else if (LightsOutTimer < 0.5f)
            lerp = Mathf.Clamp01(LightsOutTimer * 2f);

        var crewMod = GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.CrewLightMod);
        __result = Mathf.Lerp(__instance.MinLightRadius, __instance.MaxLightRadius, 1f - lerp) * crewMod;
        return false;
    }

    /// <summary>
    ///     Gets whether a vent is a box of the Trickster.
    /// </summary>
    /// <param name="vent">The vent.</param>
    /// <returns>Whether it is a box.</returns>
    public static bool IsBoxVent(Vent? vent) => vent && vent!.name.StartsWith(VentPrefix, StringComparison.Ordinal);

    private static Sprite Frame(int index)
    {
        index = Mathf.Clamp(index, 0, FrameCount - 1);
        var sprite = Frames[index];
        if (sprite) return sprite!;

        sprite = BorAssets.TricksterBoxFrame(index).LoadAsset();
        BorSpriteUtils.KeepLoaded(sprite);
        Frames[index] = sprite;
        return sprite;
    }

    private static void CreateBox(PlayerControl trickster, Vector2 point)
    {
        var ship = ShipStatus.Instance;
        var reference = ship.AllVents.FirstOrDefault(x => x && !IsBoxVent(x));
        if (!reference)
        {
            Warning("[Trickster] No vent of the map to copy, box refused");
            return;
        }

        var position = new Vector3(point.x, point.y, (point.y / 1000f) + 0.001f);
        position += (Vector3)trickster.Collider.offset;

        var markerObject = new GameObject("JackInTheBox") { layer = 11 };
        markerObject.transform.position = position;
        var markerRenderer = markerObject.AddComponent<SpriteRenderer>();
        markerRenderer.sprite = Frame(0);
        markerRenderer.color = new Color(1f, 1f, 1f, 0.5f);

        // Vent copy, with no links nor animation, hidden until the boxes become vents.
        var vent = Object.Instantiate(reference!);
        vent.transform.position = position;
        vent.Left = null;
        vent.Right = null;
        vent.Center = null;
        vent.EnterVentAnim = null;
        vent.ExitVentAnim = null;
        vent.Offset = new Vector3(0f, 0.25f, 0f);
        var anim = vent.GetComponent<PowerTools.SpriteAnim>();
        if (anim) anim.Stop();

        vent.Id = ship.AllVents.Max(x => x.Id) + 1;
        var ventRenderer = vent.GetComponent<SpriteRenderer>();
        if (ship.Type == ShipStatus.MapType.Fungle)
        {
            var child = vent.transform.GetChild(3);
            ventRenderer = child.GetComponent<SpriteRenderer>();
            var childAnim = child.GetComponent<PowerTools.SpriteAnim>();
            if (childAnim) childAnim.Stop();
        }

        // The box is drawn by the marker instead.
        ventRenderer.sprite = null;
        vent.myRend = ventRenderer;
        var all = ship.AllVents.ToList();
        all.Add(vent);
        ship.AllVents = new Il2CppReferenceArray<Vent>(all.ToArray());
        vent.gameObject.SetActive(false);
        vent.name = VentPrefix + vent.Id;

        var local = PlayerControl.LocalPlayer;
        markerObject.SetActive(local && local.Data != null && (local.Data.Role is TricksterRole || local.Data.IsDead));
        Boxes.Add(new Box { Object = markerObject, Vent = vent, Renderer = markerRenderer });
        Info($"[Trickster] Box {Boxes.Count}/{BoxLimit} placed: {vent.name} at {position}, visible here {markerObject.activeSelf}");
    }
}
