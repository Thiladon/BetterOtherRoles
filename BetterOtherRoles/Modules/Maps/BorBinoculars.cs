using BetterOtherRoles.Options.Maps;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Maps;

/// <summary>
///     Binoculars of The Fungle (<see cref="BetterFungleOptions"/>):
///     <list type="bullet">
///         <item>the place looked at is lit on the ground for everyone, in the shape of the binoculars; its user sends
///         where the binoculars look while they move;</item>
///         <item>one player at a time: the host sends away a second player who opened them at the same time;</item>
///         <item>a player who leaves them waits <see cref="BetterFungleOptions.BinocularsCooldown"/> before using them
///         again.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorBinoculars
{
    // Sent at most this often while the binoculars move, and only when they moved more than MoveStep.
    private const float SendInterval = 0.1f;
    private const float MoveStep = 0.02f;

    // In front of the decor of the map and its objects (z of y / 1000: The Fungle spreads over a few dozen units),
    // behind the shadows: the light goes over the plants and the players in it.
    private const float ZoneZ = -0.05f;

    // How fast a zone slides to the last position received (higher: closer, less smooth).
    private const float SlideSpeed = 12f;

    // Light of the zone; its opacity is BinocularsZoneBrightness.
    private static readonly Color ZoneColor = new(1f, 0.97f, 0.75f, 1f);

    private static Color ZoneColorNow => ZoneColor with { a = Options.BinocularsZoneBrightness.Value / 100f };

    // Players looking through the binoculars, in the order they opened them, and their zones.
    private static readonly List<byte> Users = [];
    private static readonly Dictionary<byte, GameObject> Zones = [];
    private static readonly Dictionary<byte, Vector3> Targets = [];
    private static Sprite? _sprite;
    private static float _viewSize;
    private static float _nextUse;
    private static float _sendTimer;
    private static Vector2 _lastSent;
    private static float _openedAt;
    private static bool _zoneSent;

    private static BetterFungleOptions Options => OptionGroupSingleton<BetterFungleOptions>.Instance;

    private static bool AmUser => PlayerControl.LocalPlayer && Users.Contains(PlayerControl.LocalPlayer.PlayerId);

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    [HarmonyPostfix]
    public static void ShipStartPostfix()
    {
        Clear();
        _nextUse = 0f;
        _viewSize = 0f;
    }

    // One player at a time, and the wait after leaving them.
    [HarmonyPatch(typeof(SystemConsole), nameof(SystemConsole.Use))]
    [HarmonyPrefix]
    public static bool SystemConsoleUsePrefix(SystemConsole __instance)
    {
        if (!BetterFungleOptions.IsOn() || !IsBinoculars(__instance)) return true;

        var user = Options.BinocularsOneUser.Value ? OtherUser() : null;
        var wait = Mathf.CeilToInt(_nextUse - Time.time);
        Info($"[Binoculars] Use: other user {(user ? user!.Data.PlayerName : "none")}, wait {wait} s"); // Development Debug Log
        if (user)
        {
            Notify(string.Format(BetterOtherRolesPlugin.Culture,
                MiraLocaleManager.Get("BetterOtherRoles.BetterFungle.BinocularsUsed", "{0} is using the binoculars."), user!.Data.PlayerName));
            return false;
        }

        if (wait <= 0) return true;

        Notify(string.Format(BetterOtherRolesPlugin.Culture,
            MiraLocaleManager.Get("BetterOtherRoles.BetterFungle.BinocularsWait", "Binoculars available in {0} s."), wait));
        return false;
    }

    // In front of the binoculars, the Use button shows the wait left, as for the ladders of The Fungle.
    [HarmonyPatch(typeof(UseButton), nameof(UseButton.FixedUpdate))]
    [HarmonyPostfix]
    public static void UseButtonFixedUpdatePostfix(UseButton __instance)
    {
        var console = __instance.currentTarget != null ? __instance.currentTarget.TryCast<SystemConsole>() : null;
        if (!console || !BetterFungleOptions.IsOn() || !IsBinoculars(console!)) return;

        var cooldown = Options.BinocularsCooldown.Value;
        if (cooldown > 0f) __instance.SetCoolDown(Mathf.Max(0f, _nextUse - Time.time), cooldown);
    }

    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.Begin))]
    [HarmonyPostfix]
    public static void BeginPostfix(FungleSurveillanceMinigame __instance)
    {
        if (!BetterFungleOptions.IsOn()) return;

        LogViewport(__instance); // Development Debug Log
        _openedAt = Time.time;
        _zoneSent = false;
        RpcStart(PlayerControl.LocalPlayer);
    }

    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.FixedUpdate))]
    [HarmonyPostfix]
    public static void FixedUpdatePostfix(FungleSurveillanceMinigame __instance)
    {
        if (!AmUser) return;

        // Time on the binoculars over: they close.
        var duration = Options.BinocularsDuration.Value;
        if (duration > 0f && Time.time - _openedAt >= duration && __instance.amClosing == Minigame.CloseState.None)
        {
            Info($"[Binoculars] {duration} s on the binoculars: closed"); // Development Debug Log
            __instance.Close();
            return;
        }

        // The view is only placed once the binoculars are open: the zone shows from then on.
        if (!Options.BinocularsZone.Value || __instance.amOpening) return;

        _sendTimer -= Time.fixedDeltaTime;
        var position = ViewOf(__instance);
        if (_zoneSent && (_sendTimer > 0f || Vector2.Distance(position, _lastSent) < MoveStep)) return;

        if (!_zoneSent) Info($"[Binoculars] Open: zone shown at {position}"); // Development Debug Log
        _zoneSent = true;

        _sendTimer = SendInterval;
        _lastSent = position;
        RpcMove(PlayerControl.LocalPlayer, position);
    }

    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.Close))]
    [HarmonyPostfix]
    public static void ClosePostfix()
    {
        if (!AmUser) return;

        _nextUse = Time.time + Options.BinocularsCooldown.Value;
        Info($"[Binoculars] Closed, next use in {Options.BinocularsCooldown.Value} s"); // Development Debug Log
        RpcStop(PlayerControl.LocalPlayer);
    }

    // A user who died, left or went to a meeting without closing them: it no longer uses them.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Users.Count == 0) return;

        foreach (var id in Users.ToList())
        {
            var data = GameData.Instance ? GameData.Instance.GetPlayerById(id) : null;
            if (data != null && data.Object && !data.IsDead && !data.Disconnected && !MeetingHud.Instance) continue;

            Info($"[Binoculars] {id} no longer uses them (dead, gone or meeting)"); // Development Debug Log
            Remove(id);
        }
    }

    [MethodRpc((uint)BorRpc.BinocularsStart, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcStart(PlayerControl player)
    {
        if (!player) return;

        Info($"[Binoculars] {player.Data.PlayerName} takes the binoculars"); // Development Debug Log
        if (!Users.Contains(player.PlayerId)) Users.Add(player.PlayerId);

        // Two players opened them at the same time: the host sends away the last one.
        if (!AmongUsClient.Instance.AmHost || !Options.BinocularsOneUser.Value || Users[0] == player.PlayerId) return;

        Info($"[Binoculars] Already used by {Users[0]}: {player.Data.PlayerName} sent away"); // Development Debug Log
        RpcKick(PlayerControl.LocalPlayer, player.PlayerId);
    }

    [MethodRpc((uint)BorRpc.BinocularsMove, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcMove(PlayerControl player, Vector2 position)
    {
        if (player && Users.Contains(player.PlayerId)) Show(player.PlayerId, position);
    }

    [MethodRpc((uint)BorRpc.BinocularsStop, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcStop(PlayerControl player)
    {
        if (!player) return;

        Info($"[Binoculars] {player.Data.PlayerName} left the binoculars"); // Development Debug Log
        Remove(player.PlayerId);
    }

    [MethodRpc((uint)BorRpc.BinocularsKick, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcKick(PlayerControl host, byte playerId)
    {
        Remove(playerId);
        if (!PlayerControl.LocalPlayer || playerId != PlayerControl.LocalPlayer.PlayerId) return;

        Info("[Binoculars] Sent away by the host: already used"); // Development Debug Log
        var minigame = Minigame.Instance ? Minigame.Instance.TryCast<FungleSurveillanceMinigame>() : null;
        if (minigame) minigame!.Close();
    }

    private static bool IsBinoculars(SystemConsole console) => console.MinigamePrefab && console.MinigamePrefab.TryCast<FungleSurveillanceMinigame>();

    // The first other player looking through the binoculars.
    private static PlayerControl? OtherUser()
    {
        foreach (var id in Users)
        {
            if (id == PlayerControl.LocalPlayer.PlayerId) continue;

            var data = GameData.Instance.GetPlayerById(id);
            if (data != null && data.Object) return data.Object;
        }

        return null;
    }

    // Where the binoculars look (center of their camera).
    private static Vector2 ViewOf(FungleSurveillanceMinigame minigame) => minigame.securityCamera.transform.position;

    // Height (and width: square render texture) of what the binoculars see, from the prefab of the binoculars.
    private static float ViewSize()
    {
        if (_viewSize > 0f) return _viewSize;

        var console = Object.FindObjectsOfType<SystemConsole>().FirstOrDefault(IsBinoculars);
        var minigame = console ? console!.MinigamePrefab.TryCast<FungleSurveillanceMinigame>() : null;
        _viewSize = minigame ? minigame!.cameraOrthographicSize * 2f : 6f;
        Info($"[Binoculars] View size {_viewSize} (console found {(bool)console})"); // Development Debug Log
        return _viewSize;
    }

    private static void Show(byte playerId, Vector2 position)
    {
        if (!Options.BinocularsZone.Value) return;

        var target = new Vector3(position.x, position.y, ZoneZ);
        Targets[playerId] = target;

        if (!Zones.TryGetValue(playerId, out var zone) || !zone)
        {
            zone = new GameObject($"BorBinocularsZone{playerId}") { layer = ShipStatus.Instance.gameObject.layer };
            var renderer = zone.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite();
            renderer.color = ZoneColorNow;
            var size = ViewSize();
            zone.transform.localScale = new Vector3(size / renderer.sprite.bounds.size.x, size / renderer.sprite.bounds.size.y, 1f);
            zone.transform.position = target;
            Zones[playerId] = zone;
        }

        // The user does not see its own zone: it would tint its whole view through the binoculars.
        zone.SetActive(playerId != PlayerControl.LocalPlayer.PlayerId);
    }

    // The positions arrive a few times a second: the zones slide to them.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void SlideZonesPostfix()
    {
        if (Zones.Count == 0) return;

        var step = 1f - Mathf.Exp(-SlideSpeed * Time.deltaTime);
        var color = ZoneColorNow;
        foreach (var (id, zone) in Zones)
        {
            if (!zone) continue;

            if (Targets.TryGetValue(id, out var target)) zone.transform.position = Vector3.Lerp(zone.transform.position, target, step);
            var renderer = zone.GetComponent<SpriteRenderer>();
            if (renderer && renderer.color != color) renderer.color = color;
        }
    }

    private static void Remove(byte playerId)
    {
        Users.Remove(playerId);
        Targets.Remove(playerId);
        if (Zones.Remove(playerId, out var zone) && zone) Object.Destroy(zone);
    }

    private static void Clear()
    {
        foreach (var zone in Zones.Values)
        {
            if (zone) Object.Destroy(zone);
        }

        Zones.Clear();
        Users.Clear();
        Targets.Clear();
    }

    private static void Notify(string text) => Helpers.CreateAndShowNotification($"<b>{text}</b>", Color.white, new Vector3(0f, 1f, -20f));

    // The view through the binoculars: the holes of their mask over the square seen by their camera; two round lenses
    // side by side if the mask cannot be read.
    private static Sprite Sprite()
    {
        if (_sprite) return _sprite!;

        try
        {
            _sprite = MaskSprite();
        }
        catch (Exception e)
        {
            Warning($"[Binoculars] Mask of the binoculars not read: {e.Message}");
        }

        if (_sprite) return _sprite!;

        _sprite = LensesSprite();
        return _sprite;
    }

    // Size in pixels of the zone made from the mask.
    private const int MaskZonePixels = 256;

    private static Sprite? MaskSprite()
    {
        var console = Object.FindObjectsOfType<SystemConsole>().FirstOrDefault(IsBinoculars);
        var prefab = console ? console!.MinigamePrefab.TryCast<FungleSurveillanceMinigame>() : null;
        if (!prefab) return null;

        var root = prefab!.transform;
        var mask = prefab.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(x => x.name == "BinocularMask");
        var viewport = prefab.viewport;
        var filter = viewport ? viewport.GetComponent<MeshFilter>() : null;
        if (!mask || !mask!.sprite || !filter || !filter!.sharedMesh) return null;

        // The viewport square, in the space of the minigame.
        var meshBounds = filter.sharedMesh.bounds;
        Vector2 min = root.InverseTransformPoint(viewport.transform.TransformPoint(meshBounds.min));
        Vector2 max = root.InverseTransformPoint(viewport.transform.TransformPoint(meshBounds.max));
        var pixels = ReadPixels(mask.sprite, out var width, out var height);
        var spriteBounds = mask.sprite.bounds;
        Info($"[Binoculars] Mask {width}x{height}, sprite bounds {spriteBounds}, viewport from {min} to {max}"); // Development Debug Log

        var colors = new Color[MaskZonePixels * MaskZonePixels];
        for (var y = 0; y < MaskZonePixels; y++)
        {
            for (var x = 0; x < MaskZonePixels; x++)
            {
                var point = new Vector3(Mathf.Lerp(min.x, max.x, (x + 0.5f) / MaskZonePixels), Mathf.Lerp(min.y, max.y, (y + 0.5f) / MaskZonePixels), 0f);
                Vector2 local = mask.transform.InverseTransformPoint(root.TransformPoint(point));
                var u = (local.x - spriteBounds.min.x) / spriteBounds.size.x;
                var v = (local.y - spriteBounds.min.y) / spriteBounds.size.y;
                var alpha = 0f;
                if (u is >= 0f and < 1f && v is >= 0f and < 1f)
                    alpha = 1f - pixels[((int)(v * height) * width) + (int)(u * width)].a;

                colors[(y * MaskZonePixels) + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        Info($"[Binoculars] Zone from the mask: {colors.Count(c => c.a > 0.5f) * 100 / colors.Length} % visible"); // Development Debug Log
        var texture = new Texture2D(MaskZonePixels, MaskZonePixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(colors);
        texture.Apply();
        var sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, MaskZonePixels, MaskZonePixels), new Vector2(0.5f, 0.5f), 100f);
        BorSpriteUtils.KeepLoaded(sprite);
        return sprite;
    }

    // Pixels of a sprite of the game (its texture cannot be read): copied through a render texture.
    private static Color[] ReadPixels(Sprite sprite, out int width, out int height)
    {
        var rect = sprite.textureRect;
        width = (int)rect.width;
        height = (int)rect.height;
        var source = sprite.texture;
        var render = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        try
        {
            Graphics.Blit(source, render);
            RenderTexture.active = render;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(rect.x, rect.y, width, height), 0, 0);
            copy.Apply();
            var pixels = copy.GetPixels();
            Object.Destroy(copy);
            return pixels;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(render);
        }
    }

    private static Sprite LensesSprite()
    {

        const int width = 256;
        const int height = 160;
        const float radius = height / 2f;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var left = new Vector2(radius, radius);
        var right = new Vector2(width - radius, radius);
        var pixels = new Color[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f);
                var inside = radius - Mathf.Min(Vector2.Distance(point, left), Vector2.Distance(point, right));
                pixels[(y * width) + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(inside / 6f));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        var sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        BorSpriteUtils.KeepLoaded(sprite);
        return sprite;
    }

    // Development Debug Log: the view of the binoculars, to fit the zone to it.
    private static void LogViewport(FungleSurveillanceMinigame minigame)
    {
        var cam = minigame.securityCamera.cam;
        var viewport = minigame.viewport;
        Info($"[Binoculars] Camera size {cam.orthographicSize}, aspect {cam.aspect}, at {cam.transform.position}; viewport {(viewport ? viewport.bounds.size : Vector3.zero)}, shader {(viewport && viewport.material ? viewport.material.shader.name : "?")}");
        foreach (var renderer in minigame.GetComponentsInChildren<SpriteRenderer>(true))
            Info($"[Binoculars] Sprite {renderer.name}: {(renderer.sprite ? renderer.sprite.name : "none")}, size {renderer.bounds.size}");
    }
}
