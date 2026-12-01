using BetterOtherRoles.Modules.GameOver;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Neutral;
using HarmonyLib;
using MiraAPI.GameEnd;
using Reactor.Networking.Attributes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Arsonist (BetterOtherRoles 1.7.1, <see cref="ArsonistRole"/>): the players it doused, sent to everyone (BOR sends
///     them to the dead: ShareGhostInfo), and its win once every living player is doused and it ignites them
///     (CheckAndEndGameForArsonistWin): checked by the host, it wins alone. The doused players have the flame of BOR
///     ("♨") after their name, seen by the Arsonist and the dead (TOU-Mira 1.7.9 marks its doused players). The Arsonist
///     sees the other living players at the bottom left of its screen, faded until doused (IntroPatch, playerIcons).
/// </summary>
[HarmonyPatch]
public static class BorArsonist
{
    // Mark of a doused player (BetterOtherRoles 1.7.1 RoleInfo).
    private const string Flame = "♨";

    // Icons of the players: size, gap between two, and alpha until doused (BOR: 0.2, 0.35 and 0.25).
    private const float IconScale = 0.2f;
    private const float IconGap = 0.35f;
    private const float FadedAlpha = 0.25f;

    // Doused players in this game, by player id (on every client).
    private static readonly HashSet<byte> Doused = [];

    // Icons of the players for the local Arsonist, by player id.
    private static readonly Dictionary<byte, PoolablePlayer> Icons = [];

    private static Vector3 _bottomLeft;

    /// <summary>
    ///     Gets whether a player was doused in this game.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it was.</returns>
    public static bool IsDoused(PlayerControl? player) => player && Doused.Contains(player!.PlayerId);

    /// <summary>
    ///     Gets the number of living players the Arsonist has yet to douse (not the spectators).
    /// </summary>
    /// <param name="arsonist">The Arsonist.</param>
    /// <returns>The number of players.</returns>
    public static int LeftToDouse(PlayerControl arsonist) =>
        PlayerControl.AllPlayerControls.ToArray().Count(x => IsTarget(x, arsonist) && !Doused.Contains(x.PlayerId));

    /// <summary>
    ///     Gets the mark shown before the name of a player: the flame once doused, for the Arsonist and the dead who see
    ///     the other info (<see cref="BorGhostInfo.SeesTasks"/>); empty otherwise.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The mark, with its space.</returns>
    public static string GetMark(PlayerControl? player)
    {
        if (!IsDoused(player) || !SeesDoused()) return string.Empty;

        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Arsonist)}>{Flame}</color> ";
    }

    // The local player is the Arsonist (alive), or dead and sees the other info.
    private static bool SeesDoused()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null) return false;

        return (!local.Data.IsDead && local.Data.Role is ArsonistRole) || BorGhostInfo.SeesTasks;
    }

    // A living player other than the Arsonist, connected, not a spectator.
    private static bool IsTarget(PlayerControl? player, PlayerControl arsonist) =>
        player && player!.Data != null && player != arsonist && !player.Data.IsDead && !player.Data.Disconnected &&
        !BorSpectators.IsSpectator(player.Data);

    /// <summary>
    ///     Sends to everyone that the Arsonist doused a player.
    /// </summary>
    /// <param name="arsonist">The Arsonist.</param>
    /// <param name="targetId">The doused player.</param>
    [MethodRpc((uint)BorRpc.ArsonistDouse)]
    public static void RpcDouse(PlayerControl arsonist, byte targetId)
    {
        Info($"[Arsonist] Douse RPC received from {(arsonist ? arsonist.Data.PlayerName : "?")} on player {targetId} (is Arsonist: {arsonist && AliveRolePatches.GetRole(arsonist) is ArsonistRole})");
        if (!arsonist || AliveRolePatches.GetRole(arsonist) is not ArsonistRole) return;

        Doused.Add(targetId);
        Info($"[Arsonist] {arsonist.Data.PlayerName} doused player {targetId}, {LeftToDouse(arsonist)} left");
    }

    /// <summary>
    ///     Sends to everyone that the Arsonist ignites everyone: the host checks it, then the Arsonist wins alone.
    /// </summary>
    /// <param name="arsonist">The Arsonist.</param>
    [MethodRpc((uint)BorRpc.ArsonistIgnite)]
    public static void RpcIgnite(PlayerControl arsonist)
    {
        Info($"[Arsonist] Ignite RPC received from {(arsonist && arsonist.Data != null ? arsonist.Data.PlayerName : "?")} (host: {AmongUsClient.Instance.AmHost}, dead: {arsonist && arsonist.Data != null && arsonist.Data.IsDead}, is Arsonist: {arsonist && arsonist.Data != null && arsonist.Data.Role is ArsonistRole}, left to douse: {(arsonist ? LeftToDouse(arsonist) : -1)})");
        // Sent again on each click: a game over blocked by the Debug Mode can be sent again once the ends are allowed.
        if (!AmongUsClient.Instance.AmHost || !arsonist || arsonist.Data == null || arsonist.Data.IsDead) return;
        if (arsonist.Data.Role is not ArsonistRole || LeftToDouse(arsonist) > 0) return;

        Info($"[Arsonist] {arsonist.Data.PlayerName} ignites: win sent");
        CustomGameOver.Trigger<BorNeutralGameOver>([arsonist.Data]);
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Arsonist] Game start: {Doused.Count} doused and {Icons.Count} icons cleared");
        Doused.Clear();
        Icons.Clear();
    }

    // End of the intro: the icons of the other players for the Arsonist (BOR: IntroCutsceneOnDestroyPatch).
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
    [HarmonyPrefix]
    public static void IntroDestroyPrefix(IntroCutscene __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.Role is not ArsonistRole || !HudManager.InstanceExists || !Camera.main) return;

        var size = CameraSafeArea.GetSafeOrthographicSize(Camera.main);
        _bottomLeft = new Vector3((1.75f - (size * Camera.main.aspect * 1.70f)) / 2, (0.15f - (size * 1.7f)) / 2, -61f) + new Vector3(-0.25f, -0.25f, 0f);

        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => IsTarget(x, local)))
        {
            var icon = Object.Instantiate(__instance.PlayerPrefab, HudManager.Instance.transform);
            icon.UpdateFromPlayerOutfit(player.Data.DefaultOutfit, PlayerMaterial.MaskType.None, false, false, null, false);
            icon.SetName(player.Data.PlayerName);
            icon.SetFlipX(true);
            icon.transform.localScale = Vector3.one * IconScale;
            Icons[player.PlayerId] = icon;
        }

        Info($"[Arsonist] End of the intro: {Icons.Count} player icons created for the local Arsonist");
    }

    // The icons of the living players in a row, faded until doused; hidden once the Arsonist is dead.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Icons.Count == 0) return;

        var local = PlayerControl.LocalPlayer;
        var shown = local && local.Data != null && !local.Data.IsDead && local.Data.Role is ArsonistRole;
        var index = 0;
        foreach (var (playerId, icon) in Icons.OrderBy(x => x.Key))
        {
            if (!icon) continue;

            var player = GameData.Instance ? GameData.Instance.GetPlayerById(playerId)?.Object : null;
            var active = shown && IsTarget(player, local!);
            icon.gameObject.SetActive(active);
            if (!active) continue;

            icon.transform.localPosition = _bottomLeft + (Vector3.right * index++ * IconGap);
            SetFaded(icon, !Doused.Contains(playerId));
        }
    }

    // BOR setSemiTransparent: every sprite and the name.
    private static void SetFaded(PoolablePlayer icon, bool faded)
    {
        var alpha = faded ? FadedAlpha : 1f;
        foreach (var sprite in icon.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!Mathf.Approximately(sprite.color.a, alpha))
                sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, alpha);
        }

        var name = icon.cosmetics.nameText;
        if (!Mathf.Approximately(name.color.a, alpha))
            name.color = new Color(name.color.r, name.color.g, name.color.b, alpha);
    }
}
