using BetterOtherRoles.Modules.Bodies;
using BetterOtherRoles.Modules.GameOver;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Utilities;
using Reactor.Networking.Attributes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Vulture (BetterOtherRoles 1.7.1, <see cref="VultureRole"/>): the bodies it ate, sent to everyone (RPC cleanBody),
///     and its win once it ate enough of them (CheckAndEndGameForVultureWin): checked by the host, it wins alone. An
///     eaten body is cleaned as by the Cleaner (<see cref="BorCleanedBodies"/>). The living Vulture sees an arrow
///     towards each body on the map (vultureUpdate), with <see cref="VultureOptions.ShowArrows"/>.
/// </summary>
[HarmonyPatch]
public static class BorVulture
{
    // Bodies eaten in this game, by Vulture player id (on every client).
    private static readonly Dictionary<byte, int> EatenBodies = [];

    // Arrows of the local Vulture, by body (player id).
    private static readonly Dictionary<byte, BorArrow> Arrows = [];

    /// <summary>
    ///     Gets the number of bodies to eat to win.
    /// </summary>
    public static int BodiesToWin => Mathf.RoundToInt(OptionGroupSingleton<VultureOptions>.Instance.BodiesToWin.Value);

    /// <summary>
    ///     Gets the number of bodies a Vulture ate in this game.
    /// </summary>
    /// <param name="vulture">The Vulture.</param>
    /// <returns>The number of bodies.</returns>
    public static int Eaten(PlayerControl? vulture) => vulture && EatenBodies.TryGetValue(vulture!.PlayerId, out var count) ? count : 0;

    /// <summary>
    ///     Gets the number of bodies a Vulture has yet to eat.
    /// </summary>
    /// <param name="vulture">The Vulture.</param>
    /// <returns>The number of bodies.</returns>
    public static int LeftToEat(PlayerControl? vulture) => Math.Max(0, BodiesToWin - Eaten(vulture));

    /// <summary>
    ///     Sends to everyone that the Vulture ate a body: it is cleaned at once (the host ends the game once the Vulture
    ///     ate enough of them, <see cref="CheckEndCriteriaPrefix"/>).
    /// </summary>
    /// <param name="vulture">The Vulture.</param>
    /// <param name="bodyId">The player of the body.</param>
    [MethodRpc((uint)BorRpc.VultureEat)]
    public static void RpcEat(PlayerControl vulture, byte bodyId)
    {
        Info($"[Vulture] Eat RPC received from {(vulture && vulture.Data != null ? vulture.Data.PlayerName : "?")} for body {bodyId} (is Vulture: {vulture && vulture.Data != null && AliveRolePatches.GetRole(vulture) is VultureRole})");
        if (!vulture || vulture.Data == null || AliveRolePatches.GetRole(vulture) is not VultureRole) return;

        var body = Helpers.GetBodyById(bodyId);
        if (!body || body!.Reported) // TEMPORARY (debug logs)
            Warning($"[Vulture] Eat refused: body {bodyId} {(body ? "already reported" : "not found")}");
        if (!body || body!.Reported) return;

        BorCleanedBodies.Clean(body, fade: false);
        EatenBodies[vulture.PlayerId] = Eaten(vulture) + 1;
        Info($"[Vulture] {vulture.Data.PlayerName} ate the body of {bodyId}: {Eaten(vulture)}/{BodiesToWin}");
    }

    // Host: a living Vulture that ate enough bodies wins alone, once (with the Debug Mode, once the game ends are
    // allowed: the game over would be blocked). The game checks the end at each frame.
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    public static void CheckEndCriteriaPrefix()
    {
        if (_ended || EatenBodies.Count == 0 || !AmongUsClient.Instance.AmHost || !GameData.Instance) return;
        LogTestModeBlock(); // TEMPORARY (debug logs)
        if (Options.BorDevOptions.IsTestModeActive && !Patches.Misc.TestModePatches.GameEndsAllowed) return;

        foreach (var (vultureId, eaten) in EatenBodies)
        {
            var vulture = GameData.Instance.GetPlayerById(vultureId);
            if (!vulture || vulture.IsDead || vulture.Disconnected || eaten < BodiesToWin) continue;
            if (!vulture.Object || vulture.Role is not VultureRole) continue;

            _ended = true;
            Info($"[Vulture] {vulture.PlayerName} ate {eaten} bodies: win sent");
            CustomGameOver.Trigger<BorNeutralGameOver>([vulture]);
            return;
        }
    }

    // Host: the game over was sent.
    private static bool _ended;

    // TEMPORARY (debug logs)
    private static bool _testModeBlockLogged;

    // TEMPORARY (debug logs): once per state change, whether a Vulture win is blocked by the test mode.
    private static void LogTestModeBlock()
    {
        var blocked = Options.BorDevOptions.IsTestModeActive && !Patches.Misc.TestModePatches.GameEndsAllowed && EatenBodies.Values.Any(x => x >= BodiesToWin);
        if (blocked == _testModeBlockLogged) return;
        _testModeBlockLogged = blocked;
        Info($"[Vulture] Vulture win {(blocked ? "blocked by the test mode (game ends not allowed)" : "no longer blocked")}");
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Vulture] Game start: eaten bodies of {EatenBodies.Count} Vultures and {Arrows.Count} arrows cleared, {BodiesToWin} bodies to win");
        EatenBodies.Clear();
        ClearArrows();
        _ended = false;
    }

    // The arrows of the living Vulture, one per body left on the map (blue, as in BetterOtherRoles 1.7.1).
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        var shown = local && local.Data != null && !local.Data.IsDead && local.Data.Role is VultureRole && ShipStatus.Instance &&
                    !MeetingHud.Instance && OptionGroupSingleton<VultureOptions>.Instance.ShowArrows;
        if (!shown)
        {
            ClearArrows();
            return;
        }

        var bodies = Object.FindObjectsOfType<DeadBody>().Where(x => x && !x.Reported).ToList();
        foreach (var bodyId in Arrows.Keys.Where(id => !bodies.Exists(x => x.ParentId == id)).ToList())
        {
            Arrows[bodyId].Destroy();
            Arrows.Remove(bodyId);
        }

        foreach (var body in bodies)
        {
            if (!Arrows.TryGetValue(body.ParentId, out var arrow))
            {
                arrow = new BorArrow(Color.blue);
                Arrows[body.ParentId] = arrow;
            }

            arrow.Update(body.transform.position);
        }
    }

    private static void ClearArrows()
    {
        if (Arrows.Count == 0) return;

        foreach (var arrow in Arrows.Values)
        {
            arrow.Destroy();
        }

        Arrows.Clear();
    }
}
