using System.Globalization;
using BetterOtherRoles.Buttons.Crewmate;
using BetterOtherRoles.Modules.Guesser;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.Hud;
using Reactor.Networking.Attributes;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     What a role has already used goes with the role when the Shifter swaps roles (as in BetterOtherRoles, where the
///     state belongs to the role): a Medic who shielded someone gives a Medic who cannot shield any more (the shield
///     stays), a Security Guard gives its screws and charges...
///     <list type="bullet">
///         <item>state kept for every player (Medic shields, guesses, Mayor double vote): the two players swap it, on
///         every client (<see cref="SwapOwners"/>);</item>
///         <item>state known only by the client of the player (charges, uses of a button): that client sends it to the
///         new owner of the role (<see cref="SendLocalState"/>, <see cref="RpcRoleState"/>).</item>
///     </list>
/// </summary>
public static class BorShiftState
{
    /// <summary>
    ///     Swaps the state kept for every player between the Shifter and the chosen player, on every client, before the
    ///     roles change.
    /// </summary>
    /// <param name="first">The Shifter.</param>
    /// <param name="second">The chosen player.</param>
    public static void SwapOwners(byte first, byte second)
    {
        BorMedic.SwapOwners(first, second);
        BorGuesser.SwapOwners(first, second);
        BorMayor.SwapOwners(first, second);
        Info($"[ShiftState] Shared role state swapped between players {first} and {second}"); // Development Debug Log
    }

    /// <summary>
    ///     Gets the state of the role of the local player that only its client knows, to send once the role is given
    ///     away; null when the role has none.
    /// </summary>
    /// <returns>The state, or null.</returns>
    public static string? SaveLocalState()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || !local.Data.Role) return null;

        // A dead player has a ghost role: its role while alive.
        var role = AliveRolePatches.GetRole(local);
        if (!role) return null;

        int[]? values = role switch
        {
            BorEngineerRole => [CustomButtonSingleton<EngineerRepairButton>.Instance.UsesLeft],
            MayorRole => [CustomButtonSingleton<MayorMeetingButton>.Instance.UsesLeft],
            DeputyRole => [CustomButtonSingleton<DeputyHandcuffButton>.Instance.UsesLeft],
            SecurityGuardRole => BorSecurityGuard.SaveShiftState(local),
            SwapperRole => BorSwapper.SaveShiftState(local),
            TrapperRole => BorTrapper.SaveShiftState(local),
            BorTrackerRole => BorTracker.SaveShiftState(),
            _ => null,
        };
        if (values == null) return null;

        var state = $"{(ushort)role!.Role}:{string.Join(",", values.Select(x => x.ToString(CultureInfo.InvariantCulture)))}";
        Info($"[ShiftState] Local state of {role.GetType().Name} saved: {state}"); // Development Debug Log
        return state;
    }

    /// <summary>
    ///     Sends the state saved before the shift to the new owner of the role.
    /// </summary>
    /// <param name="state">The state from <see cref="SaveLocalState"/>.</param>
    /// <param name="newOwner">The player who has the role now.</param>
    public static void SendLocalState(string? state, PlayerControl newOwner)
    {
        if (state == null || !newOwner || newOwner.Data == null || newOwner.Data.IsDead) return;

        RpcRoleState(PlayerControl.LocalPlayer, newOwner.PlayerId, state);
    }

    /// <summary>
    ///     Sent by the former owner of a role: the new owner takes its state.
    /// </summary>
    /// <param name="sender">The former owner.</param>
    /// <param name="newOwnerId">The new owner.</param>
    /// <param name="state">The state: role type, then the values.</param>
    [MethodRpc((uint)BorRpc.ShifterRoleState)]
    public static void RpcRoleState(PlayerControl sender, byte newOwnerId, string state)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.PlayerId != newOwnerId || local.Data == null || !local.Data.Role) return;

        var parts = state.Split(':');
        if (parts.Length != 2 || !ushort.TryParse(parts[0], out var roleType) || roleType != (ushort)local.Data.Role.Role)
        {
            Warning($"[ShiftState] State {state} from {sender.Data.PlayerName} does not fit the role {local.Data.Role.Role}");
            return;
        }

        var values = parts[1].Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        Info($"[ShiftState] State of {local.Data.Role.GetType().Name} received from {sender.Data.PlayerName}: {parts[1]}"); // Development Debug Log
        switch (local.Data.Role)
        {
            case BorEngineerRole:
                var repair = CustomButtonSingleton<EngineerRepairButton>.Instance;
                repair.SetUses(values[0]);
                repair.SkipPastTasks(local);
                break;
            case MayorRole:
                CustomButtonSingleton<MayorMeetingButton>.Instance.SetUses(values[0]);
                break;
            case DeputyRole:
                CustomButtonSingleton<DeputyHandcuffButton>.Instance.SetUses(values[0]);
                break;
            case SecurityGuardRole:
                BorSecurityGuard.LoadShiftState(local, values);
                break;
            case SwapperRole:
                BorSwapper.LoadShiftState(local, values);
                break;
            case TrapperRole:
                BorTrapper.LoadShiftState(local, values);
                break;
            case BorTrackerRole:
                BorTracker.LoadShiftState(values);
                break;
        }
    }

    /// <summary>
    ///     Gets how many tasks a player has done.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The tasks done.</returns>
    public static int TasksDone(PlayerControl player) =>
        player.Data?.Tasks == null ? 0 : player.Data.Tasks.ToArray().Count(x => x.Complete);

    /// <summary>
    ///     Swaps the values of two keys of a dictionary.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="first">The first key.</param>
    /// <param name="second">The second key.</param>
    public static void SwapKeys<T>(Dictionary<byte, T> dictionary, byte first, byte second)
    {
        var hasFirst = dictionary.Remove(first, out var firstValue);
        var hasSecond = dictionary.Remove(second, out var secondValue);
        if (hasFirst) dictionary[second] = firstValue!;
        if (hasSecond) dictionary[first] = secondValue!;
    }

    /// <summary>
    ///     Swaps two players in a set.
    /// </summary>
    /// <param name="set">The set.</param>
    /// <param name="first">The first player.</param>
    /// <param name="second">The second player.</param>
    public static void SwapKeys(HashSet<byte> set, byte first, byte second)
    {
        var hasFirst = set.Remove(first);
        var hasSecond = set.Remove(second);
        if (hasFirst) set.Add(second);
        if (hasSecond) set.Add(first);
    }
}
