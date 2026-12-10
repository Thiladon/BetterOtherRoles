using BetterOtherRoles.Modifiers.Crewmate;
using BetterOtherRoles.Options.Modifiers.Crewmate;
using MiraAPI.GameOptions;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Modifiers;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     The Shifter (BetterOtherRoles 1.7.1 Shifter, <see cref="ShifterModifier"/>): it chooses a player once
///     (<see cref="Buttons.Modifiers.ShifterShiftButton"/>); at the next ejection, the host sends the shift (as
///     BetterOtherRoles, for the order with the other changes of the ejection). The Shifter loses the modifier, then:
///     - the player is an impostor or a neutral: the living Shifter dies, without a body (exiled);
///     - else the Shifter and the player swap their roles (a plain crewmate gives its plain crewmate role).
/// </summary>
[HarmonyPatch]
public static class BorShifter
{
    // Shifter id → chosen player id.
    private static readonly Dictionary<byte, byte> FutureShifts = [];

    /// <summary>
    ///     Gets whether a player has already chosen who it shifts with.
    /// </summary>
    /// <param name="player">The Shifter.</param>
    /// <returns>Whether it has chosen.</returns>
    public static bool HasChosen(PlayerControl player) => FutureShifts.ContainsKey(player.PlayerId);

    /// <summary>
    ///     Gets the mark after the role of the local Shifter who chose: an arrow and the name of the chosen player, in the
    ///     color of the Shifter (empty otherwise).
    /// </summary>
    /// <param name="player">The player whose name is shown.</param>
    /// <returns>The mark, or an empty text.</returns>
    public static string GetChoiceMark(PlayerControl player)
    {
        if (!player.AmOwner || !FutureShifts.TryGetValue(player.PlayerId, out var targetId) || !GameData.Instance) return string.Empty;

        var target = GameData.Instance.GetPlayerById(targetId);
        if (!target) return string.Empty;

        return $"<color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Shifter)}> ← {target!.PlayerName}</color>";
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix() => FutureShifts.Clear();

    /// <summary>
    ///     Sends to everyone who the Shifter will shift with at the next ejection.
    /// </summary>
    /// <param name="shifter">The Shifter.</param>
    /// <param name="targetId">The chosen player.</param>
    [MethodRpc((uint)BorRpc.ShifterFutureShift, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcFutureShift(PlayerControl shifter, byte targetId)
    {
        if (!shifter || !shifter.HasModifier<ShifterModifier>()) return;

        FutureShifts[shifter.PlayerId] = targetId;
        Info($"[Shifter] {shifter.Data.PlayerName} will shift with player {targetId}");
    }

    // Host, at the start of the ejection: each chosen shift is sent.
    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        if (!AmongUsClient.Instance.AmHost || FutureShifts.Count == 0) return;

        foreach (var (shifterId, targetId) in FutureShifts.ToArray())
        {
            RpcShift(PlayerControl.LocalPlayer, shifterId, targetId);
        }
    }

    /// <summary>
    ///     Sent by the host: the shift happens, on every client.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="shifterId">The Shifter.</param>
    /// <param name="targetId">The chosen player.</param>
    [MethodRpc((uint)BorRpc.ShifterShift, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcShift(PlayerControl host, byte shifterId, byte targetId)
    {
        FutureShifts.Remove(shifterId);
        var shifter = GameData.Instance ? GameData.Instance.GetPlayerById(shifterId)?.Object : null;
        var target = GameData.Instance ? GameData.Instance.GetPlayerById(targetId)?.Object : null;
        if (!shifter || !target || shifter!.Data == null || target!.Data == null)
        {
            Warning($"[Shifter] Shift {shifterId} -> {targetId}: player not found");
            return;
        }

        if (shifter.HasModifier<ShifterModifier>()) shifter.RemoveModifier<ShifterModifier>();

        // Its role while alive: the chosen player may have died since.
        var targetRole = AliveRolePatches.GetRole(target);
        if (!targetRole || shifter.Data.IsDead)
        {
            Info($"[Shifter] Shift of {shifter.Data.PlayerName} with {target.Data.PlayerName} cancelled (Shifter dead {shifter.Data.IsDead})");
            return;
        }

        // An impostor or a neutral: the Shifter dies (BetterOtherRoles exiles it), unless the options let it take that role.
        var options = OptionGroupSingleton<ShifterOptions>.Instance;
        var refused = (targetRole!.IsImpostor && !options.CanShiftImpostor.Value) ||
                      (BorModifierSelector.IsNeutral(targetRole) && !options.CanShiftNeutral.Value);
        Info($"[Shifter] Target role {targetRole.GetType().Name}: impostor {targetRole.IsImpostor}, neutral {BorModifierSelector.IsNeutral(targetRole)}, refused {refused}"); // Development Debug Log
        if (refused)
        {
            Info($"[Shifter] {shifter.Data.PlayerName} shifted with {target.Data.PlayerName} ({targetRole.NiceName}): the Shifter dies");
            shifter.Exiled();
            return;
        }

        var shifterRole = shifter.Data.Role.Role;
        var newRole = targetRole.Role;
        Info($"[Shifter] {shifter.Data.PlayerName} ({shifterRole}) and {target.Data.PlayerName} ({newRole}) swap their roles");
        if (shifterRole == newRole) return;

        // What each role has used goes with it (BorShiftState): the state kept for everyone is swapped here, the state
        // only known by the client of the player is sent to the new owner once the roles changed.
        var local = PlayerControl.LocalPlayer;
        var localState = local == shifter || local == target ? BorShiftState.SaveLocalState() : null;
        BorShiftState.SwapOwners(shifter.PlayerId, target.PlayerId);

        shifter.ChangeRole((ushort)newRole);
        if (!target.Data.IsDead) target.ChangeRole((ushort)shifterRole);

        if (local == shifter) BorShiftState.SendLocalState(localState, target);
        else if (local == target) BorShiftState.SendLocalState(localState, shifter);

        // A Sheriff, a Swapper...: their tasks may count differently now.
        if (GameData.Instance) GameData.Instance.RecomputeTaskCounts();
    }
}
