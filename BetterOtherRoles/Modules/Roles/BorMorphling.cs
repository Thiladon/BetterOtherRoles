using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Morphling (BetterOtherRoles 1.7.1 Morphling, <see cref="MorphlingRole"/>): the players being morphed, on every
///     client. The Morphling takes the outfit of the game (name, color, hat, visor, skin, pet) of its target, as a
///     Shapeshifter does, for the duration sent with the RPC; the outfit is back at the end of the time, at the start of
///     a meeting and at the death of the Morphling. The sample is kept on the local client only and is lost at a meeting.
///     The name written by the mod is the one of the target (<see cref="GetName"/>).
///     Camouflager (not ported yet): while it is active, no morph outfit should be put on (BOR morphlingMorph), and the
///     morphed outfit should be put back when it ends (BOR morphlingAndCamouflagerUpdate).
/// </summary>
[HarmonyPatch]
public static class BorMorphling
{
    // Morphed players, by Morphling player id: the player it looks like and the time left.
    private static readonly Dictionary<byte, Morph> Morphs = [];

    /// <summary>
    ///     Gets or sets the player sampled by the local Morphling.
    /// </summary>
    public static PlayerControl? Sampled { get; set; }

    /// <summary>
    ///     Gets whether a player is morphed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it looks like another player.</returns>
    public static bool IsMorphed(PlayerControl? player) => player && Morphs.ContainsKey(player!.PlayerId);

    /// <summary>
    ///     Gets the player a morphed player looks like (the Mini's size and age go with its look).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The player it looks like, or null when it is not morphed.</returns>
    public static PlayerControl? GetMorphTarget(PlayerControl player) =>
        Morphs.TryGetValue(player.PlayerId, out var morph) && morph.Target ? morph.Target : null;

    /// <summary>
    ///     Gets the name of a player as it is seen: the one of its target while morphed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The name.</returns>
    public static string GetName(PlayerControl player)
    {
        if (Morphs.TryGetValue(player.PlayerId, out var morph) && morph.Target && morph.Target.Data != null)
            return morph.Target.Data.PlayerName;

        return player.Data.PlayerName;
    }

    /// <summary>
    ///     Sends to everyone that the Morphling looks like a player for a time.
    /// </summary>
    /// <param name="morphling">The Morphling.</param>
    /// <param name="targetId">The player to look like.</param>
    /// <param name="duration">The time in seconds.</param>
    [MethodRpc((uint)BorRpc.MorphlingMorph, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcMorph(PlayerControl morphling, byte targetId, float duration)
    {
        Info($"[Morphling] Morph RPC received from {(morphling && morphling.Data != null ? morphling.Data.PlayerName : "?")} for player {targetId}, {duration} s (alive Morphling: {morphling && morphling.Data != null && !morphling.Data.IsDead && morphling.Data.Role is MorphlingRole})");
        if (!morphling || morphling.Data == null || morphling.Data.IsDead || morphling.Data.Role is not MorphlingRole) return;

        var targetData = GameData.Instance.GetPlayerById(targetId);
        var target = targetData ? targetData.Object : null;
        if (!target || target!.Data == null)
        {
            Warning($"[Morphling] Morph refused: player {targetId} not found");
            return;
        }

        if (morphling.CurrentOutfitType == PlayerOutfitType.MushroomMixup)
        {
            Info("[Morphling] Morph refused: mushroom mixup active");
            return;
        }

        Morphs[morphling.PlayerId] = new Morph(target, duration);

        // Under the camouflage, the Morphling stays camouflaged; it takes the look when the camouflage ends
        // (BetterOtherRoles 1.7.1 morphlingAndCamouflagerUpdate).
        if (BorCamouflager.IsActive)
        {
            Info($"[Morphling] {morphling.Data.PlayerName} morphed into {target.Data.PlayerName} under the camouflage: look kept for its end");
            return;
        }

        morphling.RawSetOutfit(target.Data.Outfits[PlayerOutfitType.Default], PlayerOutfitType.Shapeshifted);
        Info($"[Morphling] {morphling.Data.PlayerName} looks like {target.Data.PlayerName} (color {target.Data.DefaultOutfit.ColorId})");
    }

    /// <summary>
    ///     Gets the look of a morphed player (the one of its target), or null when it is not morphed.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The outfit of its target, or null.</returns>
    public static NetworkedPlayerInfo.PlayerOutfit? GetMorphOutfit(PlayerControl player)
    {
        if (!Morphs.TryGetValue(player.PlayerId, out var morph) || !morph.Target || morph.Target.Data == null) return null;

        return morph.Target.Data.Outfits[PlayerOutfitType.Default];
    }

    // Puts the own outfit back, on this client only (every client does it).
    private static void Reset(byte morphlingId, string reason)
    {
        if (!Morphs.Remove(morphlingId)) return;

        var data = GameData.Instance ? GameData.Instance.GetPlayerById(morphlingId) : null;
        var morphling = data ? data!.Object : null;
        Info($"[Morphling] Morph of {morphlingId} reset ({reason}, player found {(bool)morphling}, outfit type {(morphling ? morphling!.CurrentOutfitType.ToString() : "?")})");
        if (!morphling || morphling!.Data == null || morphling.CurrentOutfitType != PlayerOutfitType.Shapeshifted) return;

        morphling.RawSetOutfit(morphling.Data.Outfits[PlayerOutfitType.Default], PlayerOutfitType.Default);
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Morphs.Clear();
        Sampled = null;
    }

    /// <summary>
    ///     Sends to everyone that the Morphling ends its morph before its time (option <see cref="MorphlingOptions.CanUnmorph"/>).
    /// </summary>
    /// <param name="morphling">The Morphling.</param>
    [MethodRpc((uint)BorRpc.MorphlingUnmorph, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcUnmorph(PlayerControl morphling)
    {
        if (morphling)
            Reset(morphling.PlayerId, "unmorph");
    }

    // A meeting starts, on every client: every morph ends, and the sample is lost unless the option keeps it
    // (BetterOtherRoles 1.7.1 loses it).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        var keep = OptionGroupSingleton<MorphlingOptions>.Instance.KeepSample;
        Info($"[Morphling] Meeting starts: {Morphs.Count} morphs ended, sample {(Sampled ? Sampled!.Data.PlayerName : "none")} {(keep ? "kept" : "lost")}");
        foreach (var id in Morphs.Keys.ToList())
            Reset(id, "meeting");

        if (!keep)
            Sampled = null;
    }

    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (!@event.Player) return;

        Reset(@event.Player.PlayerId, "death");
        if (@event.Player.AmOwner)
            Sampled = null;
    }

    // The time runs on every client.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Morphs.Count == 0) return;

        foreach (var id in Morphs.Keys.ToList())
        {
            var morph = Morphs[id];
            morph.TimeLeft -= Time.deltaTime;
            if (morph.TimeLeft <= 0f)
                Reset(id, "time over");
        }
    }

    private sealed class Morph(PlayerControl target, float timeLeft)
    {
        public PlayerControl Target { get; } = target;

        public float TimeLeft { get; set; } = timeLeft;
    }
}
