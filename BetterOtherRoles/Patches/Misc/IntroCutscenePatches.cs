using HarmonyLib;
using MiraAPI.Hud;

namespace BetterOtherRoles.Patches.Misc;

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
public static class IntroCutscenePatches
{
    /// <summary>
    ///     MiraAPI sets the initial cooldown when the button is created and lets it run during the intro,
    ///     so it is almost over when the game starts. Restart it for BetterOtherRoles buttons.
    /// </summary>
    [HarmonyPostfix]
    public static void OnDestroyPostfix()
    {
        ActionButtonCooldownPatches.Clear();

        var borAssembly = typeof(BetterOtherRolesPlugin).Assembly;
        foreach (var button in CustomButtonManager.Buttons)
        {
            if (button.GetType().Assembly == borAssembly) ResetUses(button);
        }

        if (AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay) return;

        foreach (var button in CustomButtonManager.Buttons)
        {
            if (button.GetType().Assembly == borAssembly)
                Info($"[Buttons] Intro over: {button.Name} timer reset to {button.InitialCooldown}");
            if (button.GetType().Assembly == borAssembly)
                button.SetTimer(button.InitialCooldown);
        }
    }

    /// <summary>
    ///     MiraAPI sets the uses when the button is created, in the lobby: an option changed afterwards (Cleaner, Deputy)
    ///     was not taken. Start the game with the uses of the options.
    /// </summary>
    private static void ResetUses(CustomActionButton button)
    {
        if (button.LimitedUses)
        {
            Info($"[Buttons] Intro over: {button.Name} uses set to {button.MaxUses} (were {button.UsesLeft})");
            button.SetUses(button.MaxUses);
            return;
        }

        button.UsesLeft = button.MaxUses;
        if (button.Button) button.Button!.SetInfiniteUses();
    }
}
