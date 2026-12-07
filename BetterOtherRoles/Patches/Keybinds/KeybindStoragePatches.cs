using AmongUs.Data.Settings;
using HarmonyLib;

namespace BetterOtherRoles.Patches.Keybinds;

/// <summary>
///     Keys of the mod kept apart from those of the other installs of the game. The mod saves its keys (Rewired maps) in
///     its own settings file (settings.bor.amogus, <see cref="Misc.SaveFilePatches"/>), but the game still moves the keys
///     of older versions out of the registry (PlayerPrefs), shared by every install: it reads a key from there when its
///     settings lack it, and deletes from there every key it saved. BetterOtherRoles 1.7.0 (an older game) keeps its keys
///     in the registry under the same names (RewiredSaveData5), so each save of the mod deleted them and it went back to
///     its default keys; and their action ids are other actions here. The mod no longer touches the registry.
/// </summary>
[HarmonyPatch(typeof(InputSettingsData))]
public static class KeybindStoragePatches
{
    // The game deletes from the registry the keys it saved: not any more.
    [HarmonyPatch("OnSaveComplete")]
    [HarmonyPrefix]
    public static bool OnSaveCompletePrefix()
    {
        Info("[Keybinds] Settings saved: registry keys left as they are"); // TEMPORARY (debug logs)
        return false;
    }

    // Only the keys of the mod's own settings, never those of the registry.
    [HarmonyPatch(nameof(InputSettingsData.HasInputDataValue))]
    [HarmonyPrefix]
    public static bool HasInputDataValuePrefix(InputSettingsData __instance, string key, ref bool __result)
    {
        __result = __instance.inputData.ContainsKey(key);
        return false;
    }

    [HarmonyPatch(nameof(InputSettingsData.GetInputDataValue))]
    [HarmonyPrefix]
    public static bool GetInputDataValuePrefix(InputSettingsData __instance, string key, ref string? __result)
    {
        __result = __instance.inputData.ContainsKey(key) ? __instance.inputData[key] : null;
        if (__result == null)
            Info($"[Keybinds] Key {key} not in the mod settings: registry ignored"); // TEMPORARY (debug logs)
        return false;
    }
}
