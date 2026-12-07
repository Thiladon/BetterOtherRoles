using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Ninja (BetterOtherRoles 1.7.1 Ninja, <see cref="NinjaRole"/>): the player it marked (local), its invisibility
///     (hidden through <see cref="PlayerControl.Visible"/>, still seen faintly by the impostors and the dead), the traces
///     it leaves at both ends of a jump, and the arrow towards its mark. Everything is dropped at a meeting, at the death
///     of the Ninja and when it is no longer a Ninja (the Thief steals the role).
/// </summary>
[HarmonyPatch]
public static class BorNinja
{
    // Alpha of the Ninja for the ones who still see it (BetterOtherRoles 1.7.1: 0.1 on a black shadow; 0.2 here, with
    // its colors and cosmetics).
    private const float FaintAlpha = 0.2f;

    // Traces on the ground, on every client.
    private static readonly List<Trace> Traces = [];

    // Invisible Ninjas, with the time the invisibility ends (Time.time), by player id.
    private static readonly Dictionary<byte, float> Invisible = [];

    /// <summary>
    ///     Gets whether a player is an invisible Ninja (the Chameleon leaves its alpha alone).
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>Whether it is invisible.</returns>
    public static bool IsInvisible(byte playerId) => Invisible.ContainsKey(playerId);

    private static BorArrow? _arrow;

    /// <summary>
    ///     Gets or sets the player marked by the local Ninja (nobody else knows it).
    /// </summary>
    public static PlayerControl? Marked { get; set; }

    /// <summary>
    ///     Sends to everyone a trace of the Ninja on the ground.
    /// </summary>
    /// <param name="ninja">The Ninja.</param>
    /// <param name="position">The place of the trace.</param>
    [MethodRpc((uint)BorRpc.NinjaTrace, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcTrace(PlayerControl ninja, Vector2 position)
    {
        Info($"[Ninja] Trace RPC at {position} from {(ninja && ninja.Data != null ? ninja.Data.PlayerName : "?")}");
        if (!ninja || ninja.Data == null || ninja.Data.Role is not NinjaRole) return;

        var options = OptionGroupSingleton<NinjaOptions>.Instance;
        Color color = Palette.PlayerColors[6];
        if (BorColorType.IsLighter(ninja.Data)) color = Color.white;
        Traces.Add(new Trace(position, options.TraceTime.Value, options.TraceColorTime.Value, color));
    }

    /// <summary>
    ///     Sends to everyone that the Ninja becomes invisible, or visible again.
    /// </summary>
    /// <param name="ninja">The Ninja.</param>
    /// <param name="invisible">Whether it becomes invisible.</param>
    [MethodRpc((uint)BorRpc.NinjaInvisible, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcInvisible(PlayerControl ninja, bool invisible)
    {
        Info($"[Ninja] Invisible RPC: {invisible} for {(ninja && ninja.Data != null ? ninja.Data.PlayerName : "?")}");
        if (!ninja || ninja.Data == null) return;

        if (!invisible)
        {
            Restore(ninja, ninja.PlayerId);
            return;
        }

        var duration = OptionGroupSingleton<NinjaOptions>.Instance.InvisibleDuration.Value;
        if (ninja.Data.Role is not NinjaRole || duration <= 0f) return;

        Invisible[ninja.PlayerId] = Time.time + duration;
        Info($"[Ninja] {ninja.Data.PlayerName} invisible for {duration} s");
        Hide(ninja);
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Ninja] Game start: {Traces.Count} traces, {Invisible.Count} invisible Ninjas and the mark cleared");
        Reset();
        foreach (var trace in Traces)
        {
            trace.Destroy();
        }

        Traces.Clear();
    }

    // A meeting starts, on every client: nobody is invisible nor marked.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        Info($"[Ninja] Meeting starts: {Invisible.Count} invisible Ninjas and the mark cleared");
        Reset();
    }

    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (@event.Player && Invisible.ContainsKey(@event.Player.PlayerId))
            Restore(@event.Player, @event.Player.PlayerId);
    }

    // The Ninja hidden from the ones who cannot see it (the impostors and the dead see it faintly).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Visible), MethodType.Setter)]
    [HarmonyPrefix]
    public static void VisiblePrefix(PlayerControl __instance, ref bool value)
    {
        if (value && Invisible.ContainsKey(__instance.PlayerId) && !CanSeeInvisible()) value = false;
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        UpdateTraces();
        UpdateInvisible();
        UpdateMark();
    }

    // Marked player and arrow of the local Ninja only.
    private static void UpdateMark()
    {
        var local = PlayerControl.LocalPlayer;
        var isNinja = local && local.Data != null && !local.Data.IsDead && local.Data.Role is NinjaRole && ShipStatus.Instance && !MeetingHud.Instance;
        if (!isNinja)
        {
            if (Marked) Info("[Ninja] Mark cleared (not a living Ninja)");
            Marked = null;
            DestroyArrow();
            return;
        }

        // A marked player who left or died: the mark is cancelled, the Ninja can mark someone else.
        if (Marked && (Marked!.Data == null || Marked.Data.Disconnected || Marked.Data.IsDead))
        {
            Info("[Ninja] Mark cleared (marked player gone or dead)");
            Marked = null;
        }

        if (!Marked || !OptionGroupSingleton<NinjaOptions>.Instance.KnowsTargetLocation)
        {
            DestroyArrow();
            return;
        }

        _arrow ??= new BorArrow(Color.black);
        _arrow.Update(Marked!.transform.position);
    }

    private static void DestroyArrow()
    {
        _arrow?.Destroy();
        _arrow = null;
    }

    // The invisibility ends on time (checked by the Ninja), or when the player is no longer a living Ninja (every client).
    private static void UpdateInvisible()
    {
        if (Invisible.Count == 0) return;

        foreach (var pair in Invisible.ToList())
        {
            var player = FindPlayer(pair.Key);
            if (!player || player!.Data == null || player.Data.IsDead || player.Data.Role is not NinjaRole)
            {
                Info($"[Ninja] Invisibility of {pair.Key} ended (not a living Ninja)");
                Restore(player, pair.Key);
                continue;
            }

            if (player.AmOwner && Time.time >= pair.Value)
            {
                Info("[Ninja] Invisibility time over, visible again");
                RpcInvisible(player, false);
                continue;
            }

            // Every frame: the game draws the hat, the visor and the pet again at full alpha.
            if (CanSeeInvisible())
                SetAlpha(player, FaintAlpha);
        }
    }

    private static void UpdateTraces()
    {
        for (var i = Traces.Count - 1; i >= 0; i--)
        {
            if (Traces[i].Update(Time.deltaTime)) continue;

            Traces[i].Destroy();
            Traces.RemoveAt(i);
        }
    }

    private static PlayerControl? FindPlayer(byte id) =>
        PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => x && x.PlayerId == id);

    // Whether the local player sees the invisible Ninjas (faintly): an impostor or a dead player.
    private static bool CanSeeInvisible()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && (local.Data.Role.IsImpostor || local.Data.IsDead);
    }

    private static void Hide(PlayerControl ninja)
    {
        ninja.Visible = true;
        SetAlpha(ninja, CanSeeInvisible() ? FaintAlpha : 1f);
    }

    private static void Restore(PlayerControl? ninja, byte id)
    {
        if (!Invisible.Remove(id)) return;

        Info($"[Ninja] {id} visible again");
        if (!ninja) return;

        SetAlpha(ninja!, 1f);
        if (!ninja!.inVent && !MeetingHud.Instance) ninja.Visible = true;
    }

    // The body and all the cosmetics (hat, visor, skin, pet) at the same alpha, as the game does for the Phantom.
    private static void SetAlpha(PlayerControl player, float alpha)
    {
        var cosmetics = player.cosmetics;
        if (!cosmetics) return;

        var sprite = cosmetics.currentBodySprite;
        if (sprite == null || !sprite.BodySprite) return;

        cosmetics.SetPhantomRoleAlpha(alpha);

        // The game leaves the skin of the classic body as it is.
        if (cosmetics.skin && cosmetics.skin.layer)
            cosmetics.skin.layer.color = new Color(cosmetics.skin.layer.color.r, cosmetics.skin.layer.color.g, cosmetics.skin.layer.color.b, alpha);
    }

    private static void Reset()
    {
        foreach (var id in Invisible.Keys.ToList())
        {
            Restore(FindPlayer(id), id);
        }

        Invisible.Clear();
        Marked = null;
        DestroyArrow();
    }

    // A trace on the ground (BetterOtherRoles 1.7.1 NinjaTrace): the color of the Ninja fades to green, then it fades out.
    private sealed class Trace
    {
        private readonly GameObject _object;
        private readonly SpriteRenderer _renderer;
        private readonly float _duration;
        private readonly float _colorTime;
        private readonly Color _color;
        private float _elapsed;

        public Trace(Vector2 position, float duration, float colorTime, Color color)
        {
            _duration = duration;
            _colorTime = colorTime;
            _color = color;
            _object = new GameObject("NinjaTrace");
            _object.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.01f);
            _renderer = _object.AddComponent<SpriteRenderer>();
            _renderer.sprite = BorAssets.NinjaTrace.LoadAsset();
            BorSpriteUtils.KeepLoaded(_renderer.sprite);
            _renderer.color = color;
        }

        // Returns false once the trace is over.
        public bool Update(float delta)
        {
            _elapsed += delta;
            if (_elapsed >= _duration || !_renderer) return false;

            var progress = _colorTime <= 0f ? 1f : Mathf.Clamp01(_elapsed / _colorTime);
            var color = (progress * Color.green) + ((1f - progress) * _color);
            var fadeOut = Mathf.Min(1f, 0.5f * _duration);
            var alpha = Mathf.Clamp01((_duration - _elapsed) / fadeOut);
            _renderer.color = new Color(color.r, color.g, color.b, alpha);
            return true;
        }

        public void Destroy()
        {
            if (_object) Object.Destroy(_object);
        }
    }
}
