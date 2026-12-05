using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Witch (BetterOtherRoles 1.7.1, <see cref="WitchRole"/>): the players she spelled, on every client, until the end of
///     the next meeting. Her spells show on the meeting for everyone (<see cref="MeetingStartPostfix"/>, the star of
///     BOR), and the dead who see the other info see the star before the name (<see cref="GetMark"/>). Once the ejection
///     is over, the host kills the spelled players (ExileControllerPatch): none when the Witch was voted out and
///     <see cref="WitchOptions.VoteSavesTargets"/> is on; the killer is her. A Witch killed otherwise (not voted out)
///     loses her spells (<see cref="WitchKilledHandler"/>).
/// </summary>
[HarmonyPatch]
public static class BorWitch
{
    private const string Star = "☆";

    // Spelled players (key) and the Witch who spelled them (value), in this game.
    private static readonly Dictionary<byte, byte> Spelled = [];

    // Player voted out in the meeting being played, none otherwise.
    private static byte _exiledId = byte.MaxValue;

    /// <summary>
    ///     Gets or sets the time added to the spell cooldown by the spells of the local Witch (BOR currentCooldownAddition).
    /// </summary>
    public static float CooldownAddition { get; set; }

    /// <summary>
    ///     Gets whether a player is spelled.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsSpelled(PlayerControl? player) => player && Spelled.ContainsKey(player!.PlayerId);

    /// <summary>
    ///     Gets the players spelled by a Witch in this round, for its role tab (TOU-Mira 1.7.9 Spellslinger tab).
    /// </summary>
    /// <param name="witch">The Witch.</param>
    /// <returns>The players, in the order of their id.</returns>
    public static IEnumerable<PlayerControl> GetSpelledBy(PlayerControl witch) =>
        Spelled.Where(x => x.Value == witch.PlayerId).OrderBy(x => x.Key)
            .Select(x => GameData.Instance ? GameData.Instance.GetPlayerById(x.Key)?.Object : null)
            .Where(x => x)!;

    /// <summary>
    ///     Gets the mark shown before the name of a spelled player, for the dead who see the other info
    ///     (<see cref="BorGhostInfo.SeesTasks"/>) and for the living Witch on her own targets (TOU-Mira 1.7.9 Spellslinger);
    ///     empty otherwise. Not in a meeting: the spell shows there as an image.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The mark, with its space.</returns>
    public static string GetMark(PlayerControl? player)
    {
        if (!IsSpelled(player) || MeetingHud.Instance) return string.Empty;
        if (!BorGhostInfo.SeesTasks && !IsOwnTarget(player!)) return string.Empty;

        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Witch)}>{Star}</color> ";
    }

    // A player spelled by the local living Witch.
    private static bool IsOwnTarget(PlayerControl player)
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && !local.Data.IsDead && local.Data.Role is WitchRole &&
               Spelled.TryGetValue(player.PlayerId, out var witchId) && witchId == local.PlayerId;
    }

    /// <summary>
    ///     Sends to everyone that the Witch spelled a player.
    /// </summary>
    /// <param name="witch">The Witch.</param>
    /// <param name="targetId">The spelled player.</param>
    [MethodRpc((uint)BorRpc.WitchSpell, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSpell(PlayerControl witch, byte targetId)
    {
        Info($"[Witch] Spell RPC received from {(witch && witch.Data != null ? witch.Data.PlayerName : "?")} on player {targetId} (is Witch: {witch && AliveRolePatches.GetRole(witch) is WitchRole})");
        if (!witch || AliveRolePatches.GetRole(witch) is not WitchRole) return;

        Spelled[targetId] = witch.PlayerId;
        Info($"[Witch] Player {targetId} spelled by Witch {witch!.PlayerId}: {Spelled.Count} spelled");
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Witch] Game start: {Spelled.Count} spelled players cleared, cooldown addition {CooldownAddition} reset");
        Spelled.Clear();
        CooldownAddition = 0f;
        _exiledId = byte.MaxValue;
    }

    // Start of the ejection, on every client: who is voted out.
    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        var exiled = @event.ExileController?.initData?.networkedPlayer;
        _exiledId = exiled != null ? exiled.PlayerId : byte.MaxValue;
        Info($"[Witch] Ejection: voted out {(exiled != null ? exiled.PlayerName : "nobody")}, {Spelled.Count} spelled");
    }

    // After a meeting (BOR ExileControllerPatch): the host kills the spelled players; everyone forgets the spells.
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) return;

        var spelled = Spelled.ToList();
        var exiledId = _exiledId;
        Spelled.Clear();
        _exiledId = byte.MaxValue;
        Info($"[Witch] Meeting over: {spelled.Count} spelled, voted out {exiledId}, host {AmongUsClient.Instance.AmHost}");
        if (!AmongUsClient.Instance.AmHost || spelled.Count == 0) return;

        var saves = OptionGroupSingleton<WitchOptions>.Instance.VoteSavesTargets;
        foreach (var (targetId, witchId) in spelled)
        {
            if (saves && witchId == exiledId)
            {
                Info($"[Witch] Player {targetId} saved: the Witch {witchId} was voted out");
                continue;
            }

            Kill(targetId, witchId);
        }
    }

    private static void Kill(byte targetId, byte witchId)
    {
        var target = GameData.Instance.GetPlayerById(targetId)?.Object;
        var witch = GameData.Instance.GetPlayerById(witchId)?.Object;
        if (!target || !witch || target!.Data.IsDead || target.Data.Disconnected)
        {
            Info($"[Witch] Spell on {targetId} by {witchId} skipped: target or Witch gone, or target already dead");
            return;
        }

        Info($"[Witch] Spell of {witch!.Data.PlayerName} kills {target.Data.PlayerName} (no body: the player is exiled)");
        witch!.RpcCustomMurder(target!, MeetingCheck.Ignore, resetKillTimer: false, createDeadBody: false, teleportMurderer: false, showKillAnim: false, playKillSound: false);
    }

    // The spell of BOR on the meeting line of the spelled players, for everyone.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix(MeetingHud __instance)
    {
        if (Spelled.Count == 0 || __instance.playerStates == null) return;

        var sprite = BorAssets.WitchSpelled.LoadAsset();
        BorSpriteUtils.KeepLoaded(sprite);
        foreach (var area in __instance.playerStates)
        {
            if (!area || !Spelled.ContainsKey((byte)area.PlayerId)) continue;

            var overlay = new GameObject("WitchSpell").AddComponent<SpriteRenderer>();
            overlay.transform.SetParent(area.transform);
            overlay.gameObject.layer = area.Megaphone.gameObject.layer;
            overlay.transform.localPosition = new Vector3(-0.5f, -0.03f, -1f);
            overlay.sprite = sprite;
            Info($"[Witch] Spell shown on the line of player {area.PlayerId}");
        }
    }

    // A Witch killed (not voted out), on every client: her spells are gone.
    [RegisterEvent]
    public static void WitchKilledHandler(AfterMurderEvent @event)
    {
        var witch = @event.Target;
        if (!witch || AliveRolePatches.GetRole(witch) is not WitchRole) return;

        var removed = Spelled.Where(x => x.Value == witch.PlayerId).Select(x => x.Key).ToList();
        foreach (var targetId in removed)
        {
            Spelled.Remove(targetId);
        }

        Info($"[Witch] Witch {witch.Data.PlayerName} killed: {removed.Count} spells removed, {Spelled.Count} left");
    }

    // The Witch kills (BOR Witch Button Sync): the spell cooldown starts again too.
    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (MeetingHud.Instance || ExileController.Instance) return;
        if (!@event.Source || !@event.Source.AmOwner || @event.Source == @event.Target || AliveRolePatches.GetRole(@event.Source) is not WitchRole) return;
        if (!OptionGroupSingleton<WitchOptions>.Instance.TriggerBothCooldowns) return;

        Info("[Witch] Kill by the local Witch: spell cooldown starts again");
        foreach (var button in MiraAPI.Hud.CustomButtonManager.Buttons)
        {
            if (button is Buttons.Impostor.WitchSpellButton spell)
                spell.RestartCooldown();
        }
    }
}
