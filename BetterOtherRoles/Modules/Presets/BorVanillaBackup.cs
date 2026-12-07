using AmongUs.Data;
using BepInEx.Configuration;
using HarmonyLib;

namespace BetterOtherRoles.Modules.Presets;

/// <summary>
///     Backup of the vanilla game settings of the host (normal mode) in the config of the mod: each time the game saves
///     them, their bytes are copied to the config; when the game loads them and finds none, or cannot read them (the two
///     cases where it starts again from its default values), the copy is put back first. The settings of the game file
///     could come back to their default values (07/12), the presets already hold them (<see cref="BorPresets"/>).
/// </summary>
[HarmonyPatch]
public static class BorVanillaBackup
{
    private static ConfigEntry<string>? _backup;

    /// <summary>
    ///     Binds the backup.
    /// </summary>
    /// <param name="config">The config of the mod.</param>
    public static void Initialize(ConfigFile config) =>
        _backup = config.Bind("Backup", "VanillaHostOptions", string.Empty, "Copy of the vanilla game settings of the host (normal mode), put back if the game loses them.");

    // Before the game loads its host settings: the copy, when they are missing or cannot be read.
    [HarmonyPatch(typeof(GameOptionsManager), nameof(GameOptionsManager.LoadOrCreateNormalGameHostOptions))]
    [HarmonyPrefix]
    public static void LoadPrefix(GameOptionsManager __instance)
    {
        var multiplayer = DataManager.Settings?.Multiplayer;
        if (multiplayer == null || string.IsNullOrEmpty(_backup?.Value)) return;

        var raw = multiplayer.RawNormalHostOptions;
        if (raw is { Length: > 0 } && CanRead(__instance, raw)) return;

        try
        {
            multiplayer.RawNormalHostOptions = Convert.FromBase64String(_backup.Value);
            Warning("[VanillaBackup] The vanilla host settings were missing or unreadable: the backup of the mod was put back");
        }
        catch (FormatException e)
        {
            Warning($"[VanillaBackup] Backup not read: {e.Message}");
        }
    }

    // Each time the game saves its host settings: the copy.
    [HarmonyPatch(typeof(GameOptionsManager), nameof(GameOptionsManager.SaveNormalHostOptions))]
    [HarmonyPostfix]
    public static void SavePostfix()
    {
        var raw = DataManager.Settings?.Multiplayer?.RawNormalHostOptions;
        if (_backup == null || raw is not { Length: > 0 }) return;

        var value = Convert.ToBase64String(raw);
        if (_backup.Value != value)
            _backup.Value = value;
    }

    private static bool CanRead(GameOptionsManager manager, byte[] raw)
    {
        try
        {
            return manager.gameOptionsFactory.FromBytes(raw) != null;
        }
        catch (Exception e)
        {
            Info($"[VanillaBackup] Host settings not readable: {e.Message}");
            return false;
        }
    }
}
