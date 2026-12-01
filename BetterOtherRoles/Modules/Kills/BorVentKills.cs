using System.Reflection;
using BetterOtherRoles.Options;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Networking;

namespace BetterOtherRoles.Modules.Kills;

/// <summary>
///     Kill of a player hidden in a vent, by a killer standing over that vent, with <see cref="GameplayOptions.VentKills"/>
///     (nobody, the impostors or every killer). The player in a vent is placed on it, so the kill distance does the rest:
///     over another vent of the same network, the killer is too far. The game (and MiraAPI's check of the host) leaves
///     out the players in a vent; the victim is taken out of the vent when killed, its body on the vent.
/// </summary>
[HarmonyPatch]
public static class BorVentKills
{
    // Host: the target of the kill being checked, taken out of its vent for the check of MiraAPI.
    private static PlayerControl? _checkedTarget;

    // TEMPORARY (debug logs): last vent target decision, by killer id (target id and result).
    private static readonly Dictionary<byte, (byte Target, bool Valid)> LastVentTargets = [];

    // TEMPORARY (debug logs): logs a vent target decision only when it changes.
    private static void LogVentTarget(PlayerControl killer, NetworkedPlayerInfo target, bool valid)
    {
        if (!killer || (LastVentTargets.TryGetValue(killer.PlayerId, out var last) && last == (target.PlayerId, valid))) return;
        LastVentTargets[killer.PlayerId] = (target.PlayerId, valid);
        Info($"[VentKill] {killer.Data.PlayerName} may target {target.PlayerName} in a vent: {valid} (vent kills {OptionGroupSingleton<GameplayOptions>.Instance.VentKills.Value})");
    }

    /// <summary>
    ///     Gets whether a killer may kill a player hidden in a vent.
    /// </summary>
    /// <param name="killer">The killer.</param>
    /// <returns>Whether it may.</returns>
    public static bool MayKillInVent(PlayerControl? killer)
    {
        if (!killer || killer!.Data == null || !killer.Data.Role) return false;

        return OptionGroupSingleton<GameplayOptions>.Instance.VentKills.Value switch
        {
            VentKill.Impostors => killer.Data.Role.IsImpostor,
            VentKill.AllKillers => true,
            _ => false,
        };
    }

    /// <summary>
    ///     Gets whether a killer may target a player: always out of a vent, in a vent with the option.
    /// </summary>
    /// <param name="killer">The killer.</param>
    /// <param name="target">The player.</param>
    /// <returns>Whether it may.</returns>
    public static bool CanTarget(PlayerControl killer, PlayerControl? target) => !target || !target!.inVent || MayKillInVent(killer);

    // Targets of the impostors: the game leaves out the players in a vent (hidden too).
    [HarmonyPatch(typeof(ImpostorRole), "IsValidTarget")]
    [HarmonyPostfix]
    public static void ImpostorIsValidTargetPostfix(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        if (__result || !target || target.Disconnected || target.IsDead || !target.Role || !target.Object) return;

        var player = target.Object;
        if (!player.inVent || player.inMovingPlat || target.PlayerId == __instance.Player.PlayerId || !MayKillInVent(__instance.Player)) return;

        __result = target.Role.CanBeKilled;
        LogVentTarget(__instance.Player, target, __result); // TEMPORARY (debug logs)
    }

    // Host: MiraAPI refuses a target in a vent (CheckMurder): out of it while checked.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CheckMurder))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static void CheckMurderPrefix(PlayerControl __instance, PlayerControl target)
    {
        if (!AmongUsClient.Instance.AmHost || !target || !target.inVent || !MayKillInVent(__instance)) return;

        Info($"[VentKill] host check: {__instance.Data.PlayerName} kills {target.Data.PlayerName} in a vent");
        _checkedTarget = target;
        target.inVent = false;
    }

    // Refused: the target stays in its vent.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CheckMurder))]
    [HarmonyPostfix]
    public static void CheckMurderPostfix()
    {
        if (_checkedTarget && _checkedTarget!.Data != null && !_checkedTarget.Data.IsDead) // TEMPORARY (debug logs)
            Info($"[VentKill] after the host check: {_checkedTarget.Data.PlayerName} not dead, put back in its vent");
        if (_checkedTarget && _checkedTarget!.Data != null && !_checkedTarget.Data.IsDead)
            _checkedTarget.inVent = true;

        _checkedTarget = null;
    }

    /// <summary>
    ///     Kills of the game and of MiraAPI (CustomMurder): the victim is taken out of its vent when the kill succeeds.
    ///     In its own class: HarmonyX does not allow TargetMethods with other annotated patches in the same class.
    /// </summary>
    [HarmonyPatch]
    public static class MurderPatch
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer));

            foreach (var method in typeof(CustomMurderRpc).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(x => x.Name == nameof(CustomMurderRpc.CustomMurder)))
                yield return method;
        }

        public static void Prefix(PlayerControl target, MurderResultFlags resultFlags)
        {
            if ((resultFlags & MurderResultFlags.Succeeded) == 0 || (resultFlags & MurderResultFlags.FailedProtected) != 0) return;

            TakeOutOfVent(target);
        }

        // The victim out of its vent, on every client, before the game kills it: seen again, its body on the vent.
        private static void TakeOutOfVent(PlayerControl target)
        {
            if (!target || (!target.inVent && target != _checkedTarget)) return;

            Info($"[VentKill] {target.Data.PlayerName} killed in a vent, owner {target.AmOwner}, vent {(Vent.currentVent ? Vent.currentVent.Id : -1)}");

            if (target.AmOwner && Vent.currentVent)
                VentilationSystem.Update(VentilationSystem.Operation.Exit, Vent.currentVent.Id);

            target.MyPhysics.ResetMoveState();
            if (target.AmOwner)
                target.MyPhysics.ExitAllVents();
        }
    }
}
