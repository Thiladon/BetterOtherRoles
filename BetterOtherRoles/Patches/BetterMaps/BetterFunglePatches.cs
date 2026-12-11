using BetterOtherRoles.Options.Maps;
using HarmonyLib;
using MiraAPI.GameOptions;

namespace BetterOtherRoles.Patches.BetterMaps;

/// <summary>
///     Better Fungle, with <see cref="BetterFungleOptions"/>: the fish task made shorter (the binoculars are in
///     <see cref="Modules.Maps.BorBinoculars"/>).
/// </summary>
[HarmonyPatch]
public static class BetterFunglePatches
{
    private static BetterFungleOptions Options => OptionGroupSingleton<BetterFungleOptions>.Instance;

    // Catch Fish: the fish swim faster to the bait (and away from it). A new minigame each time: its time is set once.
    [HarmonyPatch(typeof(CatchFishMinigame), nameof(CatchFishMinigame.Begin))]
    [HarmonyPrefix]
    public static void CatchFishBeginPrefix(CatchFishMinigame __instance)
    {
        if (!BetterFungleOptions.IsOn()) return;

        __instance.totalSwimTime /= Options.FishSwimSpeed.Value;
    }

    // Cook Fish: the time of each side, read when a side starts cooking.
    [HarmonyPatch(typeof(CookFishMinigame), nameof(CookFishMinigame.Begin))]
    [HarmonyPrefix]
    public static void CookFishBeginPrefix(CookFishMinigame __instance)
    {
        if (!BetterFungleOptions.IsOn()) return;

        __instance.cookingTimeSeconds = Options.FishCookingTime.Value;
    }
}
