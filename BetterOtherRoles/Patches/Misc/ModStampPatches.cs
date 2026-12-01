using HarmonyLib;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     The vanilla "MOD" stamp, shown by the game as soon as a mod asks for it (here Reactor): hidden everywhere.
/// </summary>
[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
public static class ModStampPatches
{
    // TEMPORARY (debug logs)
    private static bool _logged;

    [HarmonyPostfix]
    public static void LateUpdatePostfix(ModManager __instance)
    {
        if (!_logged && __instance.ModStamp && __instance.ModStamp.gameObject.activeSelf)
            Info("[ModStamp] MOD stamp shown by the game: hidden (logged once)");
        _logged = _logged || (__instance.ModStamp && __instance.ModStamp.gameObject.activeSelf); // TEMPORARY (debug logs)
        if (__instance.ModStamp && __instance.ModStamp.gameObject.activeSelf)
            __instance.ModStamp.gameObject.SetActive(false);
    }
}
