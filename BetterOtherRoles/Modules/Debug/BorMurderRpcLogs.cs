using HarmonyLib;
using Reactor.Networking.Rpc;

namespace BetterOtherRoles.Modules.Debug;

/// <summary>
///     TEMPORARY (debug logs): the murder RPCs of MiraAPI received or handled on this client, with the state of the
///     target, to see why a kill decided by the host is not done on the other clients (Sticky Bomber, 07/12).
/// </summary>
[HarmonyPatch(typeof(MethodRpc), nameof(MethodRpc.UnsafeHandle))]
public static class BorMurderRpcLogs
{
    public static void Prefix(MethodRpc __instance, object? data)
    {
        var name = __instance.Method.Name;
        if (!name.Contains("Murder", StringComparison.Ordinal)) return;

        var args = data as object[];
        var target = args?.OfType<PlayerControl>().Skip(name.Contains("Confirm", StringComparison.Ordinal) ? 1 : 0).FirstOrDefault();
        var info = target && target!.Data ? $"{target.Data.PlayerName} (dead {target.Data.IsDead}, role {target.Data.RoleType})" : "?";
        Info($"[MurderRpc] {name} handled, host {AmongUsClient.Instance.AmHost}, target {info}, args {(args == null ? "none" : string.Join(", ", args.Select(x => x is PlayerControl p && p ? p.Data.PlayerName : x?.ToString())))}");
    }
}
