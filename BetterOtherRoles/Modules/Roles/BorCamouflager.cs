using BetterOtherRoles.Roles.Impostor;
using HarmonyLib;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Camouflager (BetterOtherRoles 1.7.1 Camouflager, <see cref="CamouflagerRole"/>): for a while every player gets
///     the same look (grey, no name, hat, visor, skin nor pet), on every client; then everyone gets their look back.
///     The look is a mushroom mix-up outfit, so the shield outline is hidden too (<see cref="Shield.BorFirstKillShield"/>).
///     Other parts that show who a player is (names, ...) check <see cref="IsActive"/>. The Morphling (another
///     branch) would have to apply its look again when the camouflage ends (BetterOtherRoles 1.7.1
///     morphlingAndCamouflagerUpdate) and skip its own look while <see cref="IsActive"/>.
/// </summary>
[HarmonyPatch]
public static class BorCamouflager
{
    // Grey, as BetterOtherRoles 1.7.1 (color 6) with the empty cosmetics of the game.
    private const int CamouflageColor = 6;

    private static float _timer;
    private static bool _applied;

    /// <summary>
    ///     Gets whether every player is camouflaged now.
    /// </summary>
    public static bool IsActive => _timer > 0f;

    /// <summary>
    ///     Starts the camouflage on every client.
    /// </summary>
    /// <param name="camouflager">The Camouflager.</param>
    /// <param name="duration">How long it lasts.</param>
    [MethodRpc((uint)BorRpc.CamouflagerCamouflage, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcCamouflage(PlayerControl camouflager, float duration)
    {
        Info($"[Camouflager] RPC received from {(camouflager && camouflager.Data != null ? camouflager.Data.PlayerName : "?")}, duration {duration}, camouflager role {(camouflager && camouflager.Data != null && camouflager.Data.Role is CamouflagerRole)}");
        if (!camouflager || camouflager.Data == null || camouflager.Data.Role is not CamouflagerRole) return;

        _timer = duration;
        _applied = true;
        Apply();
    }

    // Every player gets the same outfit, but a player already mixed up by the Fungle sabotage.
    private static void Apply()
    {
        if (MushroomMixupActive())
        {
            Info("[Camouflager] Mushroom mix-up active: the looks are not changed");
            return;
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null) continue;

            var outfit = new NetworkedPlayerInfo.PlayerOutfit
            {
                ColorId = CamouflageColor,
                HatId = "hat_NoHat",
                VisorId = "visor_EmptyVisor",
                SkinId = "skin_None",
                PetId = "pet_EmptyPet",
                PlayerName = string.Empty,
            };
            player.RawSetOutfit(outfit, PlayerOutfitType.MushroomMixup);
            player.cosmetics.nameText.text = string.Empty;
        }

        Info($"[Camouflager] {PlayerControl.AllPlayerControls.Count} players camouflaged");
    }

    // The looks back, for the players still camouflaged. A flag of its own: the countdown is already at 0 when it ends.
    private static void Reset()
    {
        var wasActive = _applied;
        _applied = false;
        _timer = 0f;
        if (!wasActive) return;

        Info("[Camouflager] Camouflage over, looks restored");
        if (MushroomMixupActive()) return;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null || player.CurrentOutfitType != PlayerOutfitType.MushroomMixup) continue;

            // A Morphling still morphed takes the look of its target again.
            var morph = BorMorphling.GetMorphOutfit(player);
            if (morph != null)
            {
                Info($"[Camouflager] {player.Data.PlayerName} still morphed: look of its target again");
                player.RawSetOutfit(morph, PlayerOutfitType.Shapeshifted);
                continue;
            }

            player.RawSetOutfit(player.Data.DefaultOutfit, PlayerOutfitType.Default);
        }
    }

    /// <summary>
    ///     Gets whether the mushroom mix-up sabotage of The Fungle is on.
    /// </summary>
    /// <returns>Whether it is.</returns>
    public static bool MushroomMixupActive()
    {
        var fungle = ShipStatus.Instance ? ShipStatus.Instance.TryCast<FungleShipStatus>() : null;
        return fungle && fungle!.IsMushroomMixupActive();
    }

    // The countdown, on every client.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (_timer <= 0f) return;

        _timer -= Time.deltaTime;
        if (_timer <= 0f) Reset();
    }

    // A meeting ends the camouflage.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix() => Reset();

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info("[Camouflager] Reset for a new game");
        _timer = 0f;
        _applied = false;
    }
}
