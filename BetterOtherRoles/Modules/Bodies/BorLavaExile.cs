using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Bodies;

/// <summary>
///     Polus: a copy of the player voted out, standing in the lava, on every client. The ejection runs on each client,
///     so no RPC. Taken at the start of the ejection, while the player still has the cosmetics of the living body.
/// </summary>
[HarmonyPatch]
public static class BorLavaExile
{
    // Polus lava vent (VentLocation.PolusLava). It sits on the snow above the pool.
    private const int LavaVentId = 7;

    // shortcut: offset from the vent, not a point noted in game.
    // The vent logged at (30.91, -11.86); the pool is down and to the right (vitals, beside it, are at 26.7, -15.9).
    private static readonly Vector3 IntoTheLake = new(3.3f, -4.6f, 0f);

    // Smaller than the living players: the pool is far from the camera.
    private const float Depth = 0.8f;

    // Share of the figure kept above the lava, measured from the feet.
    private const float Above = 0.58f;

    // A small lean, so the figure reads as lying in the pool.
    private const float Lean = -18f;

    // The whole copy takes the light of the lava.
    private static readonly Color Warm = new(1f, 0.86f, 0.74f, 1f);

    // Bands drawn over the body right above the lava, tinted, so the lava seems to light it from below.
    private static readonly (float Height, Color Tint)[] Glows =
    [
        (0.18f, new Color(1f, 0.55f, 0.25f, 0.35f)),
        (0.07f, new Color(1f, 0.45f, 0.1f, 0.55f)),
    ];

    // Above the highest wave: (0.035 + 0.018) * 1.3.
    private const float WaveHeight = 0.07f;
    private const float StripWidth = 0.03f;
    private const float CutEvery = 0.04f;

    private sealed class Piece
    {
        public SpriteRenderer Renderer = null!;
        public Sprite Source = null!;
        public Sprite? Cut;
        public float Band = float.PositiveInfinity;
    }

    private static readonly List<Piece> Pieces = [];
    private static GameObject? _copy;
    private static Transform? _body;
    private static Vector3 _place;
    private static float _line;
    private static float _nextCut;

    /// <summary>
    ///     Start of the ejection: replace the copy with the player just voted out.
    /// </summary>
    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        var exiled = @event.ExileController?.initData?.networkedPlayer?.Object;
        if (exiled) Place(exiled);
    }

    private static void Place(PlayerControl player)
    {
        var ship = ShipStatus.Instance;
        if (!ship || ship.Type != ShipStatus.MapType.Pb || !player.cosmetics) return;

        var vent = ship.AllVents.FirstOrDefault(v => v && v.Id == LavaVentId);
        if (!vent) return;

        Clear();

        // The root sways on the waves and holds the lava line. The body bobs through that line.
        // A SpriteMask showed up as a square and never cut the player shader, so the sprites are cut by hand.
        _copy = new GameObject("BorLavaExile");
        _copy.transform.SetParent(ship.transform, false);
        _body = new GameObject("Body").transform;
        _body.SetParent(_copy.transform, false);

        var origin = player.transform.position;
        foreach (var source in player.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!source || !source.enabled || !source.sprite || IsName(player, source.transform)) continue;
            if (source.name.Contains("shadow", StringComparison.OrdinalIgnoreCase)) continue;
            Stamp(origin, source, _body);
        }

        Tilt(_body);
        _line = Line(_body);
        AddGlows();

        var place = (Vector2)vent.transform.position + (Vector2)IntoTheLake;
        _place = new Vector3(place.x, place.y, Z(place));
        _copy.transform.localScale = new Vector3(Depth, Depth, 1f);
        _nextCut = 0f;
        Hold();
    }

    // Same sorting as the player, so the shadows of the vision cover it as they cover the players. Only the depth
    // changes: right in front of the pool, still behind the shadows.
    private static float Z(Vector2 place)
    {
        var z = place.y / 1000f;
        var pool = float.MaxValue;
        foreach (var renderer in _copy!.transform.parent.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer || !renderer.enabled || renderer.transform.IsChildOf(_copy.transform)) continue;
            var b = renderer.bounds;
            if (place.x < b.min.x || place.x > b.max.x || place.y < b.min.y || place.y > b.max.y) continue;
            pool = Mathf.Min(pool, renderer.transform.position.z);
        }

        var shadow = HudManager.Instance?.ShadowQuad;
        if (pool != float.MaxValue && pool - 0.001f < z) z = pool - 0.001f;
        return Mathf.Max(z, shadow ? shadow!.transform.position.z + 0.001f : float.MinValue);
    }

    /// <summary>
    ///     Keeps the copy in the lake. In practice, dev build only, F9 drops the local player in it. No meeting.
    /// </summary>
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (BetterOtherRolesPlugin.IsDevBuild && TutorialManager.InstanceExists && Input.GetKeyDown(KeyCode.F9) && PlayerControl.LocalPlayer)
            Place(PlayerControl.LocalPlayer);

        if (!_copy) return;

        Hold();
    }

    private static void Hold()
    {
        var time = Time.time;
        _copy!.transform.position = _place + new Vector3(Mathf.Sin(time * 1.1f) * 0.14f, 0f, 0f);
        _body!.localPosition = new Vector3(0f, Mathf.Sin(time * 1.7f) * 0.07f, 0f);
        _body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.3f) * 3f);

        if (time < _nextCut) return;
        _nextCut = time + CutEvery;
        foreach (var piece in Pieces)
            Cut(piece, time);
    }

    // World pose, so a parent scale is not applied a second time. That was the tiny body.
    private static void Stamp(Vector3 origin, SpriteRenderer source, Transform parent)
    {
        var go = new GameObject(source.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = source.transform.position - origin;
        go.transform.localRotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;

        var rend = go.AddComponent<SpriteRenderer>();
        rend.sprite = source.sprite;
        rend.flipX = source.flipX;
        rend.flipY = source.flipY;
        rend.color = source.color * Warm;
        rend.material = new Material(source.material);
        rend.sortingLayerID = source.sortingLayerID;
        rend.sortingOrder = source.sortingOrder;
        Pieces.Add(new Piece { Renderer = rend, Source = source.sprite });
    }

    // Same sprite on a child, tinted, cut to a thin band over the lava.
    private static void AddGlows()
    {
        foreach (var piece in Pieces.ToArray())
        {
            var slot = 0;
            foreach (var (height, tint) in Glows)
            {
                // Same sorting as the piece, a hair closer to the camera so it is drawn right on it.
                var go = new GameObject("Glow");
                go.transform.SetParent(piece.Renderer.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, -0.0001f * ++slot);
                var rend = go.AddComponent<SpriteRenderer>();
                rend.sprite = piece.Source;
                rend.flipX = piece.Renderer.flipX;
                rend.flipY = piece.Renderer.flipY;
                rend.color = piece.Renderer.color * tint;
                rend.material = new Material(piece.Renderer.material);
                rend.sortingLayerID = piece.Renderer.sortingLayerID;
                rend.sortingOrder = piece.Renderer.sortingOrder;
                Pieces.Add(new Piece { Renderer = rend, Source = piece.Source, Band = height });
            }
        }
    }

    private static void Tilt(Transform body)
    {
        if (Pieces.Count == 0) return;

        var center = Vector3.zero;
        foreach (var piece in Pieces)
            center += body.InverseTransformPoint(piece.Renderer.bounds.center);
        center /= Pieces.Count;

        var turn = Quaternion.Euler(0f, 0f, Lean);
        foreach (var piece in Pieces)
        {
            var t = piece.Renderer.transform;
            t.localPosition = center + (turn * (t.localPosition - center));
            t.localRotation = turn * t.localRotation;
        }
    }

    // Height of the lava in the copy, from the feet of the figure at rest.
    private static float Line(Transform body)
    {
        var bottom = float.MaxValue;
        var top = float.MinValue;
        foreach (var piece in Pieces)
        {
            foreach (var vertex in piece.Source.vertices)
            {
                var y = ToCopy(body, piece.Renderer, vertex).y;
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
        }

        return bottom == float.MaxValue ? 0f : bottom + ((top - bottom) * Above);
    }

    // Lava line in the root: fixed height, a wave that scrolls and breathes.
    private static float Surface(float x, float time)
    {
        var swell = 1f + (Mathf.Sin(time * 0.9f) * 0.3f);
        return _line + (((Mathf.Sin((x * 9f) - (time * 2.2f)) * 0.035f) + (Mathf.Sin((x * 21f) + (time * 3.1f) + 1.3f) * 0.018f)) * swell);
    }

    // Keeps what is above the lava, and for a glow only the band right above it.
    private static void Cut(Piece piece, float time)
    {
        var renderer = piece.Renderer;
        var root = _copy!.transform;
        var verts = piece.Source.vertices;
        var tris = piece.Source.triangles;
        var band = piece.Band;
        var floor = _line - WaveHeight;
        var crest = _line + WaveHeight;

        var meshVerts = new List<Vector3>();
        var meshTris = new List<int>();
        var tri = new List<Vector2>(3);
        var anyCut = false;

        for (var t = 0; t < tris.Length; t += 3)
        {
            tri.Clear();
            for (var k = 0; k < 3; k++)
                tri.Add(ToCopy(root, renderer, verts[tris[t + k]]));

            var low = tri.Min(p => p.y);
            var high = tri.Max(p => p.y);

            if (high <= floor || low >= crest + band)
            {
                anyCut = true;
                continue;
            }

            if (low >= crest && high <= floor + band)
            {
                Add(root, renderer, tri, meshVerts, meshTris);
                continue;
            }

            anyCut = true;

            // Thin vertical strips, so the edge follows the wave and not a straight chord.
            var left = tri.Min(p => p.x);
            var right = tri.Max(p => p.x);
            for (var x0 = left; x0 < right; x0 += StripWidth)
            {
                var x1 = Mathf.Min(right, x0 + StripWidth);
                var strip = Keep(tri, p => p.x - x0);
                strip = Keep(strip, p => x1 - p.x);
                strip = Keep(strip, p => p.y - Surface(p.x, time));
                if (!float.IsPositiveInfinity(band))
                    strip = Keep(strip, p => Surface(p.x, time) + band - p.y);
                if (strip.Count >= 3) Add(root, renderer, strip, meshVerts, meshTris);
            }
        }

        if (!anyCut)
        {
            renderer.sprite = piece.Source;
            renderer.enabled = true;
            return;
        }

        renderer.enabled = Apply(piece, meshVerts, meshTris);
    }

    // One sprite per piece, reshaped on each cut. The player's own sprite is never touched.
    // OverrideGeometry wants pixels from the bottom-left corner of the texture rect, not units around the pivot.
    private static bool Apply(Piece piece, List<Vector3> verts, List<int> tris)
    {
        if (verts.Count < 3 || verts.Count > ushort.MaxValue) return false;

        var sprite = piece.Source;
        var rect = sprite.textureRect;
        var offset = sprite.textureRectOffset;
        var pixels = sprite.pixelsPerUnit;
        var geometry = new Vector2[verts.Count];
        for (var i = 0; i < verts.Count; i++)
        {
            var point = (new Vector2(verts[i].x, verts[i].y) * pixels) + sprite.pivot - offset;
            geometry[i] = new Vector2(Mathf.Clamp(point.x, 0f, rect.width), Mathf.Clamp(point.y, 0f, rect.height));
        }

        var indices = new ushort[tris.Count];
        for (var i = 0; i < tris.Count; i++)
            indices[i] = (ushort)tris[i];

        piece.Cut ??= Sprite.Create(
            sprite.texture,
            rect,
            new Vector2((sprite.pivot.x - offset.x) / rect.width, (sprite.pivot.y - offset.y) / rect.height),
            pixels,
            0,
            SpriteMeshType.Tight,
            sprite.border);
        piece.Cut.OverrideGeometry(geometry, indices);
        piece.Renderer.sprite = piece.Cut;
        return true;
    }

    private static Vector2 ToCopy(Transform copy, SpriteRenderer renderer, Vector2 vertex)
    {
        if (renderer.flipX) vertex.x = -vertex.x;
        if (renderer.flipY) vertex.y = -vertex.y;
        return copy.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
    }

    // Back in the sprite's own space: the renderer keeps its flip, so the flip is undone here.
    private static Vector3 ToRenderer(Transform copy, SpriteRenderer renderer, Vector2 point)
    {
        var local = renderer.transform.InverseTransformPoint(copy.TransformPoint(point));
        if (renderer.flipX) local.x = -local.x;
        if (renderer.flipY) local.y = -local.y;
        return local;
    }

    private static void Add(Transform copy, SpriteRenderer renderer, List<Vector2> polygon, List<Vector3> verts, List<int> tris)
    {
        var start = verts.Count;
        foreach (var point in polygon)
            verts.Add(ToRenderer(copy, renderer, point));

        for (var i = 1; i < polygon.Count - 1; i++)
        {
            tris.Add(start);
            tris.Add(start + i);
            tris.Add(start + i + 1);
        }
    }

    // The part of a convex polygon where side(p) >= 0.
    private static List<Vector2> Keep(List<Vector2> polygon, Func<Vector2, float> side)
    {
        var kept = new List<Vector2>(polygon.Count + 2);
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var sa = side(a);
            var sb = side(b);
            if (sa >= 0f) kept.Add(a);
            if ((sa >= 0f) != (sb >= 0f))
                kept.Add(Vector2.Lerp(a, b, sa / (sa - sb)));
        }

        return kept;
    }

    private static bool IsName(PlayerControl player, Transform part)
    {
        var name = player.cosmetics.nameTextContainer ? player.cosmetics.nameTextContainer.transform : player.cosmetics.nameText?.transform;
        return name && part.IsChildOf(name);
    }

    private static void Clear()
    {
        foreach (var piece in Pieces)
        {
            if (piece.Renderer) Object.Destroy(piece.Renderer.material);
            if (piece.Cut) Object.Destroy(piece.Cut);
        }

        if (_copy) Object.Destroy(_copy);
        Pieces.Clear();
        _copy = null;
        _body = null;
    }

    /// <summary>
    ///     A new game: the map of the last one, and the copy parented to it, are gone.
    /// </summary>
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix() => Clear();
}
