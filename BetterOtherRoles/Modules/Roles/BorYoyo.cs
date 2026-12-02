using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Yo-Yo (BetterOtherRoles 1.7.1 Yoyo, <see cref="YoyoRole"/>): the marked place of each Yo-Yo and the silhouettes
///     (BetterOtherRoles 1.7.1 Silhouette), on every client. The mark is a silhouette seen by the Yo-Yo and the dead; a
///     blink leaves a silhouette at the place it left, seen by everyone for a time (<see cref="YoyoOptions.BlinkDuration"/>).
/// </summary>
[HarmonyPatch]
public static class BorYoyo
{
    // Opacity for the Yo-Yo and the dead when the option is 0 (BetterOtherRoles 1.7.1).
    private const float MinSeenAlpha = 0.1f;

    // Time of the silhouette left at the place of the jump back (BetterOtherRoles 1.7.1).
    private const float ReturnSilhouetteTime = 5f;

    // Time of the fade at the end of a silhouette.
    private const float FadeTime = 0.5f;

    // Marked place, by Yo-Yo player id.
    private static readonly Dictionary<byte, Vector2> Marks = [];

    private static readonly List<Silhouette> Silhouettes = [];

    /// <summary>
    ///     Gets how many meetings ended this game (the buttons look at it to reset themselves).
    /// </summary>
    public static int MeetingsEnded { get; private set; }

    /// <summary>
    ///     Gets how many games started (the buttons look at it to reset themselves).
    /// </summary>
    public static int GamesStarted { get; private set; }

    /// <summary>
    ///     Gets whether a Yo-Yo has a marked place.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it has one.</returns>
    public static bool HasMark(PlayerControl? player) => player && Marks.ContainsKey(player!.PlayerId);

    /// <summary>
    ///     Forgets the mark and the silhouettes of a player (it lost the role), on this client.
    /// </summary>
    /// <param name="playerId">The player id.</param>
    public static void Reset(byte playerId)
    {
        var had = Marks.Remove(playerId);
        if (!had && !Silhouettes.Exists(x => x.Owner == playerId)) return;

        Info($"[Yoyo] Reset of player {playerId}: mark and silhouettes cleared");
        RemoveSilhouettes(x => x.Owner == playerId);
    }

    /// <summary>
    ///     Sends to everyone that a Yo-Yo marks a place.
    /// </summary>
    /// <param name="yoyo">The Yo-Yo.</param>
    /// <param name="position">The place.</param>
    [MethodRpc((uint)BorRpc.YoyoMark, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcMark(PlayerControl yoyo, Vector2 position)
    {
        Info($"[Yoyo] Mark RPC received from {(yoyo ? yoyo.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")} at {position}");
        if (!yoyo || yoyo.Data == null || yoyo.Data.Role is not YoyoRole) return;

        Marks[yoyo.PlayerId] = position;
        Silhouettes.Add(new Silhouette(position, -1f, false, yoyo.PlayerId));
    }

    /// <summary>
    ///     Sends to everyone that a Yo-Yo blinks to its mark.
    /// </summary>
    /// <param name="yoyo">The Yo-Yo.</param>
    /// <param name="from">The place it leaves.</param>
    /// <param name="first">1 for the jump to the mark, 0 for the jump back (a byte: Reactor sends a bool wrongly).</param>
    [MethodRpc((uint)BorRpc.YoyoBlink, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcBlink(PlayerControl yoyo, Vector2 from, byte first)
    {
        Info($"[Yoyo] Blink RPC received from {(yoyo ? yoyo.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")} from {from}, first jump {first}");
        if (!yoyo || yoyo.Data == null || yoyo.Data.Role is not YoyoRole || !Marks.TryGetValue(yoyo.PlayerId, out var mark))
        {
            Warning("[Yoyo] Blink refused: not a Yo-Yo or no mark");
            return;
        }

        yoyo.NetTransform.SnapTo(mark);

        // The silhouette of the mark ends.
        foreach (var silhouette in Silhouettes)
        {
            if (silhouette.Owner == yoyo.PlayerId && silhouette.Permanent && (Vector2)silhouette.Object.transform.position == mark)
                silhouette.Permanent = false;
        }

        if (first == 1)
        {
            Marks[yoyo.PlayerId] = from;
            Silhouettes.Add(new Silhouette(from, OptionGroupSingleton<YoyoOptions>.Instance.BlinkDuration.Value, true, yoyo.PlayerId));
        }
        else
        {
            Silhouettes.Add(new Silhouette(from, ReturnSilhouetteTime, true, yoyo.PlayerId));
            Marks.Remove(yoyo.PlayerId);
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info("[Yoyo] Game start: marks and silhouettes cleared");
        Marks.Clear();
        RemoveSilhouettes(_ => true);
        GamesStarted++;
    }

    [RegisterEvent]
    public static void EndMeetingHandler(EndMeetingEvent @event)
    {
        MeetingsEnded++;
        var stays = OptionGroupSingleton<YoyoOptions>.Instance.MarkStaysOverMeeting;
        Info($"[Yoyo] Meeting ended: mark stays {stays}, {Marks.Count} mark(s), {Silhouettes.Count} silhouette(s)");
        if (stays) return;

        Marks.Clear();
        RemoveSilhouettes(_ => true);
    }

    // Silhouettes fade and end, on every client.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Silhouettes.Count == 0) return;

        var local = PlayerControl.LocalPlayer;
        var seeAll = local && local.Data != null && (local.Data.IsDead || BorSpectators.IsSpectator(local.Data));
        foreach (var silhouette in Silhouettes.ToList())
        {
            if (!silhouette.Object)
            {
                Silhouettes.Remove(silhouette);
                continue;
            }

            silhouette.TimeRemaining -= Time.deltaTime;
            if (silhouette.TimeRemaining < 0f && !silhouette.Permanent)
            {
                UnityEngine.Object.Destroy(silhouette.Object);
                Silhouettes.Remove(silhouette);
                continue;
            }

            var visible = silhouette.ForEveryone || (local && local.PlayerId == silhouette.Owner) || seeAll;
            silhouette.Object.SetActive(visible);
            if (!visible) continue;

            var alpha = Visibility(silhouette.Owner, seeAll);
            if (silhouette.TimeRemaining > 0f && silhouette.TimeRemaining < FadeTime)
                alpha *= silhouette.TimeRemaining / FadeTime;

            silhouette.Renderer.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    // Opacity of the silhouettes (BetterOtherRoles 1.7.1 Yoyo.SilhouetteVisibility): the Yo-Yo and the dead see at least 10 %.
    private static float Visibility(byte owner, bool seeAll)
    {
        var value = OptionGroupSingleton<YoyoOptions>.Instance.SilhouetteVisibility.Value / 100f;
        var local = PlayerControl.LocalPlayer;
        if (value <= 0f && (seeAll || (local && local.PlayerId == owner))) return MinSeenAlpha;

        return value;
    }

    private static void RemoveSilhouettes(Predicate<Silhouette> match)
    {
        foreach (var silhouette in Silhouettes.Where(x => match(x)).ToList())
        {
            if (silhouette.Object)
                UnityEngine.Object.Destroy(silhouette.Object);

            Silhouettes.Remove(silhouette);
        }
    }

    private sealed class Silhouette
    {
        public Silhouette(Vector2 position, float duration, bool forEveryone, byte owner)
        {
            Permanent = duration <= 0f;
            TimeRemaining = duration;
            ForEveryone = forEveryone;
            Owner = owner;
            Object = new GameObject("Silhouette");
            Object.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.01f);
            Renderer = Object.AddComponent<SpriteRenderer>();
            Renderer.sprite = BorAssets.YoyoSilhouette.LoadAsset();
            Info($"[Yoyo] Silhouette of {owner} at {position}, duration {duration}, for everyone {forEveryone}");
        }

        public GameObject Object { get; }

        public SpriteRenderer Renderer { get; }

        public float TimeRemaining { get; set; }

        public bool Permanent { get; set; }

        public bool ForEveryone { get; }

        public byte Owner { get; }
    }
}
