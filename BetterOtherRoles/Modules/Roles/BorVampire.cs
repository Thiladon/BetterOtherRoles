using BetterOtherRoles.Assets;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Networking;
using MiraAPI.Roles;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Vampire (BetterOtherRoles 1.7.1 Vampire, <see cref="VampireRole"/>): the players it bit, on every client, and the
///     garlics placed on the map. A bitten player dies after the delay of the bite, or at the start of the next meeting
///     (the player who reports sends the kill, as in BetterOtherRoles 1.7.1). A garlic stops the bite within
///     <see cref="GarlicRadius"/>.
/// </summary>
[HarmonyPatch]
public static class BorVampire
{
    /// <summary>
    ///     Distance from a garlic within which a player counts as near it (BetterOtherRoles 1.7.1).
    /// </summary>
    public const float GarlicRadius = 1.91f;

    // Turn of the disc behind a garlic, in degrees per second (BetterOtherRoles 1.7.1: 6 per fixed update).
    private const float TurnSpeed = 6f;

    // Player bitten, by Vampire player id.
    private static readonly Dictionary<byte, byte> Bitten = [];

    private static readonly List<GameObject> Garlics = [];
    private static readonly List<Transform> Backgrounds = [];

    private static Sprite? _garlicSprite;
    private static Sprite? _backgroundSprite;

    /// <summary>
    ///     Gets a value indicating whether garlics may be placed this game (the Vampire has a chance to spawn).
    /// </summary>
    public static bool GarlicsActive { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the local player already placed its garlic this game.
    /// </summary>
    public static bool LocalPlacedGarlic { get; private set; }

    /// <summary>
    ///     Gets whether a player is within reach of a garlic.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it is near a garlic.</returns>
    public static bool IsNearGarlic(PlayerControl? player)
    {
        if (!player) return false;

        Vector2 position = player!.transform.position;
        foreach (var garlic in Garlics)
        {
            if (garlic && Vector2.Distance(garlic.transform.position, position) <= GarlicRadius) return true;
        }

        return false;
    }

    /// <summary>
    ///     Sends to everyone the player a Vampire bit.
    /// </summary>
    /// <param name="vampire">The Vampire.</param>
    /// <param name="targetId">The player bitten, or 255 for none.</param>
    [MethodRpc((uint)BorRpc.VampireBite, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSetBitten(PlayerControl vampire, byte targetId)
    {
        Info($"[Vampire] Bite RPC received: vampire {(vampire ? vampire.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")}, target {targetId}");
        if (!vampire) return;

        if (targetId == byte.MaxValue)
            Bitten.Remove(vampire.PlayerId);
        else
            Bitten[vampire.PlayerId] = targetId;
    }

    /// <summary>
    ///     Sends to everyone a garlic placed on the map.
    /// </summary>
    /// <param name="placer">The player who placed it.</param>
    /// <param name="position">Where it is.</param>
    [MethodRpc((uint)BorRpc.VampireGarlic, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcPlaceGarlic(PlayerControl placer, Vector2 position)
    {
        Info($"[Vampire] Garlic RPC received from {(placer ? placer.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")} at {position}");
        CreateGarlic(position);
        if (placer && placer.AmOwner)
            LocalPlacedGarlic = true;
    }

    /// <summary>
    ///     Called when the bite delay of the local Vampire is over: the bitten player dies, if it is still alive.
    /// </summary>
    /// <param name="vampire">The local Vampire.</param>
    public static void FinishBite(PlayerControl vampire)
    {
        Info($"[Vampire] Bite delay over for {vampire.PlayerId}: bitten {(Bitten.TryGetValue(vampire.PlayerId, out var id) ? id.ToString(BetterOtherRolesPlugin.Culture) : "none")}");
        Kill(vampire);
    }

    // The bitten player of a Vampire dies, then the bite is over (whether the kill works or not).
    private static void Kill(PlayerControl vampire)
    {
        if (!Bitten.TryGetValue(vampire.PlayerId, out var targetId)) return;

        RpcSetBitten(vampire, byte.MaxValue);
        var target = FindPlayer(targetId);
        var alive = vampire.Data != null && !vampire.Data.IsDead && target && target!.Data != null && !target.Data.IsDead;
        Info($"[Vampire] Bite of {vampire.PlayerId} on {targetId}: kill {(alive ? "sent" : "refused (dead player)")}");
        if (alive)
            vampire.RpcCustomMurder(target!, MeetingCheck.OutsideMeeting, true, false, true, false, false, true);
    }

    private static PlayerControl? FindPlayer(byte id)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.PlayerId == id) return player;
        }

        return null;
    }

    // A meeting is called by this client: the players bitten die first (BetterOtherRoles 1.7.1 handleVampireBiteOnBodyReport).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    [HarmonyPrefix]
    public static void CmdReportDeadBodyPrefix(PlayerControl __instance)
    {
        if (!__instance.AmOwner || Bitten.Count == 0) return;

        foreach (var id in Bitten.Keys.ToList())
        {
            var vampire = FindPlayer(id);
            Info($"[Vampire] Meeting called: bite of {id} ends (vampire found {(bool)vampire})");
            if (vampire)
                Kill(vampire!);
            else
                Bitten.Remove(id);
        }
    }

    // A meeting starts, on every client: no bite goes over it.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        Info($"[Vampire] Meeting starts: {Bitten.Count} bite(s) cleared");
        Bitten.Clear();
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Bitten.Clear();
        foreach (var garlic in Garlics)
        {
            if (garlic)
                Object.Destroy(garlic);
        }

        Garlics.Clear();
        Backgrounds.Clear();
        LocalPlacedGarlic = false;
        var role = CustomRoleManager.CustomMiraRoles.FirstOrDefault(x => x is VampireRole);
        GarlicsActive = role != null && role.GetCount() is > 0 && role.GetChance() is > 0;
        Info($"[Vampire] Game start: garlics active {GarlicsActive}, bites and garlics cleared");
    }

    // The disc behind each garlic turns.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        foreach (var background in Backgrounds)
        {
            if (background)
                background.Rotate(Vector3.forward * (TurnSpeed * Time.deltaTime));
        }
    }

    private static void CreateGarlic(Vector2 position)
    {
        if (!_garlicSprite)
        {
            _garlicSprite = BorAssets.Garlic.LoadAsset();
            BorSpriteUtils.KeepLoaded(_garlicSprite);
        }

        if (!_backgroundSprite)
        {
            _backgroundSprite = BorAssets.GarlicBackground.LoadAsset();
            BorSpriteUtils.KeepLoaded(_backgroundSprite);
        }

        var garlic = new GameObject("Garlic") { layer = 11 };
        var background = new GameObject("Background") { layer = 11 };
        background.transform.SetParent(garlic.transform);

        // Just behind the players, the disc in front of them.
        garlic.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.001f);
        background.transform.localPosition = new Vector3(0f, 0f, -1f);
        garlic.AddComponent<SpriteRenderer>().sprite = _garlicSprite;
        background.AddComponent<SpriteRenderer>().sprite = _backgroundSprite;
        garlic.SetActive(true);
        Garlics.Add(garlic);
        Backgrounds.Add(background.transform);
        Info($"[Vampire] Garlic created at {position}: {Garlics.Count} on the map");
    }
}
