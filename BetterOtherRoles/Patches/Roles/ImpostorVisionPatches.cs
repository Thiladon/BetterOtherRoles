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
    public static bool Prefix(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (!player || player.IsDead || !player.Role || player.Role.IsImpostor ||
            player.Role is not IHasImpostorVision { HasImpostorVision: true })
            return true;

        __result = __instance.MaxLightRadius * GameOptionsManager.Instance.CurrentGameOptions.GetFloat(AmongUs.GameOptions.FloatOptionNames.ImpostorLightMod);
        return false;
    }
}
