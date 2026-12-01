using BetterOtherRoles.Roles;
using HarmonyLib;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     Vision of the impostors for the roles that have it (<see cref="IHasImpostorVision"/>, BetterOtherRoles 1.7.1
///     Helpers.hasImpVision): not dimmed by the lights sabotage, with the impostors' vision setting. The Airship calls
///     the same method of its base.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
public static class ImpostorVisionPatches
{
    // TEMPORARY (debug logs)
    private static readonly Dictionary<byte, bool> LastDecision = [];

    // TEMPORARY (debug logs)
    private static void LogDecision(NetworkedPlayerInfo player, bool impostorVision, float radius)
    {
        if (!player || (LastDecision.TryGetValue(player.PlayerId, out var last) && last == impostorVision)) return;
        LastDecision[player.PlayerId] = impostorVision;
        Info($"[Vision] {player.PlayerName} ({(player.Role ? player.Role.NiceName : "no role")}, dead: {player.IsDead}): impostor vision {impostorVision}{(impostorVision ? $", radius {radius}" : "")}");
    }

    public static bool Prefix(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        LogDecision(player, player && !player.IsDead && player.Role && !player.Role.IsImpostor && player.Role is IHasImpostorVision { HasImpostorVision: true }, __instance.MaxLightRadius * GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.ImpostorLightMod)); // TEMPORARY (debug logs)
        if (!player || player.IsDead || !player.Role || player.Role.IsImpostor ||
            player.Role is not IHasImpostorVision { HasImpostorVision: true })
            return true;

        __result = __instance.MaxLightRadius * GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.ImpostorLightMod);
        return false;
    }
}
