using BetterOtherRoles.Options;
using HarmonyLib;
using Hazel;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Spectators;

/// <summary>
///     Spectators of the lobby (TOU-Mira 1.7.9 SpectatorRole.TrackedSpectators): players who chose /spec in the lobby
///     (<see cref="Commands.Lobby.SpecCommand"/>), by player id. They get no role in the game: the Spectator role, dead
///     from the start (<see cref="BetterOtherRoles.Roles.Other.SpectatorRole"/>). Each player sends its own choice to everyone,
///     and again whenever a player arrives in the lobby: the choice stays for the next games of the lobby ("Play again"
///     joins it again). The host sends an empty list when it turns spectators off
///     (<see cref="LobbyOptions.AllowSpectators"/>). A player who leaves the lobby is no longer one.
/// </summary>
[HarmonyPatch]
public static class BorSpectators
{
    private static readonly HashSet<byte> Ids = [];

    // Choice of the local player, kept for the games of this lobby: "Play again" joins the lobby again (the list is
    // cleared and the player ids can change), the choice is sent again then.
    private static bool _wanted;

    // Lobby of the choice (game code): a choice made in another lobby is forgotten.
    private static int _lobbyId;

    /// <summary>
    ///     Gets a value indicating whether the host allows spectators.
    /// </summary>
    public static bool Allowed => OptionGroupSingleton<LobbyOptions>.Instance.AllowSpectators.Value;

    /// <summary>
    ///     Gets the number of spectators.
    /// </summary>
    public static int Count => Ids.Count;

    /// <summary>
    ///     Gets a value indicating whether a player is a spectator.
    /// </summary>
    /// <param name="playerId">The player id.</param>
    /// <returns>Whether the player is a spectator.</returns>
    public static bool IsSpectator(byte playerId) => Ids.Contains(playerId);

    /// <summary>
    ///     Gets a value indicating whether a player is a spectator.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether the player is a spectator.</returns>
    public static bool IsSpectator(NetworkedPlayerInfo? player) => player != null && Ids.Contains(player.PlayerId);

    /// <summary>
    ///     Sends the choice of the local player to everyone.
    /// </summary>
    /// <param name="spectator">Whether to be a spectator.</param>
    public static void SetLocal(bool spectator)
    {
        Info($"[Spectator] Local choice sent: spectator {spectator}");
        _wanted = spectator;
        _sentPlayers = PlayerControl.AllPlayerControls.Count;

        // On the local player. Not Send(LocalPlayer, value): a PlayerControl converts to bool (Unity), so the call goes to
        // Send(data, immediately) and the value sent is always true.
        Rpc<ToggleRpc>.Instance.Send(spectator);
    }

    /// <summary>
    ///     Clears the list, for everyone (host, when it turns spectators off).
    /// </summary>
    public static void ClearAll()
    {
        Info($"[Spectator] All spectators cleared ({Ids.Count} before)");
        Ids.Clear();
        _wanted = false;
        if (AmongUsClient.Instance && AmongUsClient.Instance.AmHost && PlayerControl.LocalPlayer)
            Rpc<ListRpc>.Instance.Send(PlayerControl.LocalPlayer, []);
    }

    // Lobby joined (or joined again after a game): the list is rebuilt from the choices sent again; the local choice is
    // forgotten in another lobby.
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    public static void OnGameJoinedPostfix(AmongUsClient __instance)
    {
        Info($"[Spectator] Lobby joined ({__instance.GameId}, previous {_lobbyId}): list cleared, local choice {(__instance.GameId != _lobbyId ? "forgotten" : $"kept ({_wanted})")}");
        Ids.Clear();
        _sentPlayers = 0;
        if (__instance.GameId != _lobbyId)
            _wanted = false;
        _lobbyId = __instance.GameId;
    }

    // Players in the lobby when the choice was last sent, and when (at most once a second).
    private static int _sentPlayers;

    private static float _sentTime;

    // In the lobby, a spectator sends its choice again while it is not in its own list (joined again after a game), and
    // when more players are there (they come back in any order), so that everyone knows it.
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Update))]
    [HarmonyPostfix]
    public static void LobbyUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!_wanted || !local || !local.Data || !Allowed || Time.time - _sentTime < 1f) return;

        // A player who left: one who comes back is a new arrival.
        var players = PlayerControl.AllPlayerControls.Count;
        if (players < _sentPlayers) _sentPlayers = players;
        if (Ids.Contains(local.PlayerId) && players <= _sentPlayers) return;

        Info($"[Spectator] Choice sent again ({players} players, in own list: {Ids.Contains(local.PlayerId)})");
        _sentPlayers = players;
        _sentTime = Time.time;
        Rpc<ToggleRpc>.Instance.Send(true);
    }

    // A player who leaves is no longer a spectator.
    [HarmonyPatch(typeof(GameData), nameof(GameData.HandleDisconnect), typeof(PlayerControl), typeof(DisconnectReasons))]
    [HarmonyPrefix]
    public static void HandleDisconnectPrefix(PlayerControl player)
    {
        if (player && Ids.Contains(player.PlayerId)) // TEMPORARY (debug logs)
            Info($"[Spectator] Spectator {player.PlayerId} disconnected: removed from the list");
        if (player)
            Ids.Remove(player.PlayerId);
    }

    /// <summary>
    ///     The choice of a player (sent by the player itself): refused while the host does not allow spectators.
    /// </summary>
    [RegisterCustomRpc((uint)BorRpc.SpectatorToggle)]
    public sealed class ToggleRpc(BetterOtherRolesPlugin plugin, uint id) : PlayerCustomRpc<BetterOtherRolesPlugin, bool>(plugin, id)
    {
        public override RpcLocalHandling LocalHandling => RpcLocalHandling.Before;

        public override void Write(MessageWriter writer, bool data) => writer.Write(data);

        public override bool Read(MessageReader reader) => reader.ReadBoolean();

        public override void Handle(PlayerControl innerNetObject, bool data)
        {
            if (!innerNetObject) return;

            var shieldedBefore = Shield.BorFirstKillShield.NextShielded;
            if (data && Allowed)
                Ids.Add(innerNetObject.PlayerId);
            else
                Ids.Remove(innerNetObject.PlayerId);
            Info($"[Spectator] {innerNetObject.Data.PlayerName} {(data ? "wants to be" : "stops being")} a spectator (allowed {Allowed}): {Ids.Count} spectators");

            // The player shielded next may change (host).
            Shield.BorFirstKillShield.SpectatorChanged(innerNetObject, shieldedBefore);
        }
    }

    /// <summary>
    ///     The whole list, from the host.
    /// </summary>
    [RegisterCustomRpc((uint)BorRpc.SpectatorList)]
    public sealed class ListRpc(BetterOtherRolesPlugin plugin, uint id) : PlayerCustomRpc<BetterOtherRolesPlugin, byte[]>(plugin, id)
    {
        public override RpcLocalHandling LocalHandling => RpcLocalHandling.None;

        public override void Write(MessageWriter writer, byte[]? data) => writer.WriteBytesAndSize(data ?? []);

        public override byte[] Read(MessageReader reader) => reader.ReadBytesAndSize();

        public override void Handle(PlayerControl innerNetObject, byte[]? data)
        {
            Info($"[Spectator] List RPC received from {(innerNetObject ? innerNetObject.PlayerId.ToString(BetterOtherRolesPlugin.Culture) : "?")} ({data?.Length ?? 0} ids, from the host: {innerNetObject && innerNetObject.OwnerId == AmongUsClient.Instance.HostId})");
            if (!innerNetObject || innerNetObject.OwnerId != AmongUsClient.Instance.HostId) return;

            Ids.Clear();
            foreach (var playerId in data ?? [])
                Ids.Add(playerId);
            if (PlayerControl.LocalPlayer && !Ids.Contains(PlayerControl.LocalPlayer.PlayerId))
                _wanted = false;

            Info($"[Spectator] list from the host: {string.Join(", ", Ids)}");
        }
    }
}
