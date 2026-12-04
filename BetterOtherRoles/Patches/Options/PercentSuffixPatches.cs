using System.Collections;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Patches.Options;

/// <summary>
///     A number option in percent shows "%" (MiraAPI 0.6.1 shows seconds for it in the role settings, e.g. the silhouette
///     visibility of the Yo-Yo). Runs after the prefix of MiraAPI on <see cref="FloatGameSetting.GetValueString"/>; the
///     option is found by its title among the options of MiraAPI.
/// </summary>
[HarmonyPatch]
public static class PercentSuffixPatches
{
    private static readonly FieldInfo? OptionsField = AccessTools.Field(typeof(ModdedOptionsManager), "ModdedOptions");

    // Titles of the options in percent, found once.
    private static HashSet<StringNames>? _percentTitles;

    [HarmonyPatch(typeof(FloatGameSetting), nameof(FloatGameSetting.GetValueString))]
    [HarmonyPostfix]
    public static void Postfix(FloatGameSetting __instance, float value, ref string __result)
    {
        _percentTitles ??= FindPercentTitles();
        if (!_percentTitles.Contains(__instance.Title) || __result.EndsWith('%')) return;

        var text = value.ToString(string.IsNullOrEmpty(__instance.FormatString) ? "0" : __instance.FormatString, NumberFormatInfo.InvariantInfo) + "%";
        Info($"[Options] Percent option {__instance.Title}: \"{__result}\" shown as \"{text}\" (suffix of the setting {__instance.SuffixType})");
        __result = text;
    }

    /// <summary>
    ///     Same for a number option with whole values only: MiraAPI 0.6.1 gives it an <see cref="IntGameSetting"/>, which
    ///     MiraAPI does not patch, so the game shows its unknown suffix (Percent) as seconds (e.g. "Chance to Not Stay
    ///     Impostor").
    /// </summary>
    [HarmonyPatch(typeof(IntGameSetting), nameof(IntGameSetting.GetValueString))]
    [HarmonyPostfix]
    public static void IntPostfix(IntGameSetting __instance, float value, ref string __result)
    {
        if ((int)__instance.SuffixType != (int)MiraNumberSuffixes.Percent || __result.EndsWith('%') || __result == "∞") return;

        var text = value.ToString(string.IsNullOrEmpty(__instance.FormatString) ? "0" : __instance.FormatString, NumberFormatInfo.InvariantInfo) + "%";
        Info($"[Options] Percent option (whole values) {__instance.Title}: \"{__result}\" shown as \"{text}\"");
        __result = text;
    }

    private static HashSet<StringNames> FindPercentTitles()
    {
        var titles = new HashSet<StringNames>();
        if (OptionsField?.GetValue(null) is IDictionary options)
        {
            foreach (var option in options.Values)
            {
                if (option is ModdedNumberOption { SuffixType: MiraNumberSuffixes.Percent } number)
                    titles.Add(number.StringName);
            }
        }

        Info($"[Options] {titles.Count} number options in percent found");
        return titles;
    }
}
