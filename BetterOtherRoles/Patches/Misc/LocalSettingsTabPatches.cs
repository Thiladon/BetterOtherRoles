using System.Reflection;
using HarmonyLib;
using MiraAPI.LocalSettings;
using UnityEngine;

namespace BetterOtherRoles.Patches.Misc;

/// <summary>
///     Scroll limit of the local settings tabs. MiraAPI 0.6.1 sets it each time a tab opens
///     (LocalSettingsTab.RefreshScrollBounds) with the largest of (Settings + Buttons) * 0.5 - 5 and of the layout
///     height: a tab with category labels and rows of two options can scroll far below its last element.
///     The limit is computed again from the lowest element of the tab, so it stops just under it.
/// </summary>
[HarmonyPatch]
public static class LocalSettingsTabPatches
{
    // Y of the first element in MiraAPI's layout, visible height of the tab and margin below the last element
    // (positions are element centers: half an element plus some space).
    private const float ContentTop = 1.85f;
    private const float VisibleHeight = 5f;
    private const float BottomMargin = 1f;

    private static readonly FieldInfo ScrollerField = AccessTools.Field(typeof(LocalSettingsTab), "scroller");

    public static MethodBase TargetMethod() => AccessTools.Method(typeof(LocalSettingsTab), "RefreshScrollBounds");

    public static void Postfix(LocalSettingsTab __instance)
    {
        var scroller = ScrollerField.GetValue(__instance) as Scroller;
        if (!scroller || !scroller!.Inner || scroller.Inner.childCount == 0) return;

        var lowestY = float.MaxValue;
        for (var i = 0; i < scroller.Inner.childCount; i++)
            lowestY = Mathf.Min(lowestY, scroller.Inner.GetChild(i).localPosition.y);

        var contentHeight = ContentTop - lowestY + BottomMargin;
        Info($"[LocalSettings] Tab {__instance.TabName}: {scroller.Inner.childCount} elements, lowest y {lowestY:0.##}, scroll max {Mathf.Max(0f, contentHeight - VisibleHeight):0.##}");
        scroller.SetBounds(new FloatRange(0, Mathf.Max(0f, contentHeight - VisibleHeight)), new FloatRange(0, 0));
        scroller.ScrollToTop();
    }
}
