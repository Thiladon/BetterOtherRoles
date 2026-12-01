using System.Globalization;
using BetterOtherRoles.Keybinds;
using HarmonyLib;
using Hazel;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Spectators;

/// <summary>
///     Camera keys of a spectator in the game (TOU-Mira 1.7.9 SpectatorRole.Update and SpectatorCamPatch, keys of
///     <see cref="BorKeybinds"/>, changed in Remap Controls): previous / next player followed by the camera (J / L, the
///     spectators left out), back on itself (K), interface hidden or shown (I), camera fixed on its target or smooth as in
///     the game (F1). Only for a spectator, on the ship, out of meetings, chat closed. Back to normal at each game.
///     A spectator is seen by the other spectators only. J, L and I also hide its ghost, for everyone
///     (<see cref="HiddenRpc"/>); K shows it again.
///     The mode of the camera is written under the ping (<see cref="Patches.Misc.PingTrackerPatches"/>).
/// </summary>
[HarmonyPatch]
public static class BorSpectatorCamera
{
    private const string SmoothColor = "#808080";
    private const string FixedColor = "#FCBA03";

    // Camera fixed on its target (no smooth move).
    private static bool _fixed;

    // Spectators whose ghost is hidden, for everyone (by player id): kept hidden when the game shows it again.
    private static readonly HashSet<byte> Hidden = [];

    /// <summary>
    ///     Gets the line of the mode of the camera ("Camera: smooth / fixed"), for a spectator in game; null otherwise.
    /// </summary>
    public static string? ModeText
    {
        get
        {
            var local = PlayerControl.LocalPlayer;
            if (!local || !BorSpectators.IsSpectator(local.Data) || !ShipStatus.Instance) return null;

            var mode = _fixed
                ? $"<color={FixedColor}>{MiraLocaleManager.Get("BetterOtherRoles.Spectator.Camera.ModeFixed", "fixed")}</color>"
                : $"<color={SmoothColor}>{MiraLocaleManager.Get("BetterOtherRoles.Spectator.Camera.ModeSmooth", "smooth")}</color>";
            return string.Format(CultureInfo.InvariantCulture, MiraLocaleManager.Get("BetterOtherRoles.Spectator.Camera.Mode", "Camera: {0}"), mode);
        }
    }

    // Interface hidden: kept hidden when the game shows it again (after a meeting...).
    private static bool _hudHidden;

    // The interface hidden by this module (SetHudActive called again from its own patch).
    private static bool _hiding;

    /// <summary>
    ///     Registers the actions of the keys (when Rewired starts).
    /// </summary>
    public static void RegisterKeys()
    {
        BorKeybinds.SpectatorPrevious.OnActivate(() => Follow(-1));
        BorKeybinds.SpectatorNext.OnActivate(() => Follow(1));
        BorKeybinds.SpectatorSelf.OnActivate(FollowSelf);
        BorKeybinds.SpectatorHud.OnActivate(ToggleHud);
        BorKeybinds.SpectatorFixedCamera.OnActivate(ToggleFixed);
    }

    // Whether the keys work now: a spectator on the ship, out of meetings and of the intro, chat closed.
    private static bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !BorSpectators.IsSpectator(local.Data) || !ShipStatus.Instance || !HudManager.InstanceExists) return false;

        var hud = HudManager.Instance;
        return !MeetingHud.Instance && !ExileController.Instance && !hud.IsIntroDisplayed && !hud.Chat.IsOpenOrOpening;
    }

    // The camera on the previous (-1) or next (1) player, by id, the spectators left out; from itself, the first or the last.
    private static void Follow(int step)
    {
        if (!CanUse()) return;

        var players = PlayerControl.AllPlayerControls.ToArray()
            .Where(x => x && x.Data != null && !x.Data.Disconnected && !BorSpectators.IsSpectator(x.Data))
            .OrderBy(x => x.PlayerId)
            .ToList();
        HideSelf();
        if (players.Count == 0) return;

        var camera = HudManager.Instance.PlayerCam;
        var current = camera.Target ? players.FindIndex(x => x.Pointer == camera.Target.Pointer) : -1;
        int next;
        if (current < 0)
            next = step > 0 ? 0 : players.Count - 1;
        else
            next = (current + step + players.Count) % players.Count;

        Info($"[SpectatorCam] Follow {step}: {(current < 0 ? "self" : players[current].Data.PlayerName)} -> {players[next].Data.PlayerName} ({players.Count} players)");
        camera.SetTarget(players[next]);
    }

    // The camera back on the spectator, its ghost shown again.
    private static void FollowSelf()
    {
        if (!CanUse()) return;

        var local = PlayerControl.LocalPlayer;
        Info($"[SpectatorCam] Back on self, ghost hidden {Hidden.Contains(local.PlayerId)} (shown again if hidden)");
        HudManager.Instance.PlayerCam.SetTarget(local);
        // On the local player. Not Send(LocalPlayer, value): a PlayerControl converts to bool (Unity), so the call goes
        // to Send(data, immediately) and the value sent is always true.
        if (Hidden.Contains(local.PlayerId)) Rpc<HiddenRpc>.Instance.Send(false);
    }

    // The ghost of the spectator hidden, when it is not already.
    private static void HideSelf()
    {
        if (!Hidden.Contains(PlayerControl.LocalPlayer.PlayerId))
            Info("[SpectatorCam] Own ghost hidden for everyone (RPC sent)");
        if (!Hidden.Contains(PlayerControl.LocalPlayer.PlayerId)) Rpc<HiddenRpc>.Instance.Send(true);
    }

    private static void ToggleHud()
    {
        if (!CanUse()) return;

        HideSelf();
        _hudHidden = !_hudHidden;
        Info($"[SpectatorCam] Interface hidden: {_hudHidden}");
        HudManager.Instance.SetHudActive(!_hudHidden);
    }

    private static void ToggleFixed()
    {
        if (CanUse())
            Info($"[SpectatorCam] Fixed camera: {!_fixed}");
        if (CanUse()) _fixed = !_fixed;
    }

    // Each game starts with the normal camera and interface.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    [HarmonyPostfix]
    public static void ShipStartPostfix()
    {
        Info($"[SpectatorCam] Ship start: camera reset (fixed {_fixed}, interface hidden {_hudHidden}, {Hidden.Count} hidden ghosts cleared)");
        _fixed = false;
        _hudHidden = false;
        Hidden.Clear();
    }

    // Whether the ghost of a spectator is seen here: by the spectators only, unless it is hidden.
    private static bool SeenHere(PlayerControl spectator)
    {
        var local = PlayerControl.LocalPlayer;
        return local && BorSpectators.IsSpectator(local.Data) && !Hidden.Contains(spectator.PlayerId);
    }

    // A spectator is seen by the other spectators only (the living and the dead do not see it), and by no one while it
    // is hidden: kept so when the game shows it (death, meeting, change of outfit...).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Visible), MethodType.Setter)]
    [HarmonyPrefix]
    public static void VisiblePrefix(PlayerControl __instance, ref bool value)
    {
        // In game only: everyone is seen in the lobby (BorSpectatorLobbyName).
        if (value && !LobbyBehaviour.Instance && BorSpectators.IsSpectator(__instance.Data) && !SeenHere(__instance)) value = false;
    }

    /// <summary>
    ///     The ghost of a spectator hidden (true) or shown (false), for everyone (sent by the spectator itself). Shown
    ///     again to the spectators only.
    /// </summary>
    [RegisterCustomRpc((uint)BorRpc.SpectatorHidden)]
    public sealed class HiddenRpc(BetterOtherRolesPlugin plugin, uint id) : PlayerCustomRpc<BetterOtherRolesPlugin, bool>(plugin, id)
    {
        public override RpcLocalHandling LocalHandling => RpcLocalHandling.Before;

        public override void Write(MessageWriter writer, bool data) => writer.Write(data);

        public override bool Read(MessageReader reader) => reader.ReadBoolean();

        public override void Handle(PlayerControl innerNetObject, bool data)
        {
            Info($"[SpectatorCam] RPC HiddenRpc from {(innerNetObject ? innerNetObject.Data.PlayerName : "null")}: hidden {data}, spectator {innerNetObject && BorSpectators.IsSpectator(innerNetObject.Data)}");
            if (!innerNetObject || !BorSpectators.IsSpectator(innerNetObject.Data)) return;

            if (data)
                Hidden.Add(innerNetObject.PlayerId);
            else
                Hidden.Remove(innerNetObject.PlayerId);

            innerNetObject.Visible = SeenHere(innerNetObject);
            Info($"[SpectatorCam] Ghost of {innerNetObject.Data.PlayerName} seen here: {SeenHere(innerNetObject)}");
        }
    }

    // Fixed camera: already on its target before the game moves it (shake kept).
    [HarmonyPatch(typeof(FollowerCamera), nameof(FollowerCamera.Update))]
    [HarmonyPrefix]
    public static void CameraUpdatePrefix(FollowerCamera __instance)
    {
        if (!_fixed || !__instance.Target || __instance.Locked || !BorSpectators.IsSpectator(PlayerControl.LocalPlayer ? PlayerControl.LocalPlayer.Data : null)) return;

        __instance.centerPosition = (Vector2)__instance.Target.transform.position + __instance.Offset;
    }

    // The interface hidden by the spectator stays hidden when the game shows it again.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.SetHudActive), typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool))]
    [HarmonyPostfix]
    public static void SetHudActivePostfix(HudManager __instance, PlayerControl localPlayer, RoleBehaviour role, bool isActive)
    {
        if (_hiding || !isActive || !_hudHidden || !localPlayer || !BorSpectators.IsSpectator(localPlayer.Data)) return;

        Info("[SpectatorCam] Game showed the interface again: kept hidden");
        _hiding = true;
        try
        {
            __instance.SetHudActive(localPlayer, role, false);
        }
        finally
        {
            _hiding = false;
        }
    }
}
