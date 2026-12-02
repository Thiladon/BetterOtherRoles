using BetterOtherRoles.Keybinds;
using HarmonyLib;
using Rewired;
using Rewired.UI.ControlMapper;

namespace BetterOtherRoles.Patches.Keybinds;

/// <summary>
///     Remap Controls (Rewired ControlMapper): role keybind names in the mod language, key names in the keyboard layout
///     (<see cref="RemapKeyNamesBehaviour"/>), and no conflict window
///     when the key or button is only used by actions that can't be on screen together (<see cref="BorKeybindRules"/>).
/// </summary>
[HarmonyPatch(typeof(ControlMapper))]
public static class ControlMapperPatches
{
    [HarmonyPrefix]
    [HarmonyPatch("Open", typeof(bool))]
    public static void OpenPrefix(ControlMapper __instance)
    {
        Info("[Keybinds] Remap Controls opened");
        BorKeybindRules.RefreshNames();
        BorKeybindRules.RefreshAdminKeybinds();
        if (__instance.GetComponent<RemapKeyNamesBehaviour>() == null)
            __instance.gameObject.AddComponent<RemapKeyNamesBehaviour>();
    }

    [HarmonyPostfix]
    [HarmonyPatch("HasElementAssignmentConflicts")]
    public static void HasElementAssignmentConflictsPostfix(Player player, ControlMapper.InputMapping mapping, ElementAssignment assignment, ref bool __result)
    {
        if (!__result || player == null || mapping?.map == null) return;

        var actionId = mapping.fieldInfo.actionId;
        var others = FindActionsOnSameInput(player, mapping, assignment, actionId);
        Info($"[Keybinds] Conflict check for action {actionId} ({mapping.controllerType}, key {assignment.keyboardKey}): other actions [{string.Join(", ", others)}], conflict kept {!(others.Count > 0 && others.All(other => !BorKeybindRules.Conflicts(actionId, other)))}");

        // Only when every action found allows the sharing: otherwise (or if Rewired found the conflict elsewhere),
        // its conflict window stays.
        if (others.Count > 0 && others.All(other => !BorKeybindRules.Conflicts(actionId, other)))
            __result = false;
    }

    /// <summary>
    ///     The conflict window of Rewired (HasElementAssignmentConflicts is inlined in the game, its postfix above never
    ///     runs): when every action already on the key or button allows the sharing, the key is added without the window,
    ///     the other actions keeping it.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch("ShowElementAssignmentConflictWindow")]
    public static bool ShowElementAssignmentConflictWindowPrefix(ControlMapper __instance, ElementAssignment assignment)
    {
        var mapping = __instance.pendingInputMapping;
        var player = __instance.currentPlayer;
        if (player == null || mapping?.map == null) return true;

        var actionId = mapping.fieldInfo.actionId;
        var others = FindActionsOnSameInput(player, mapping, assignment, actionId);
        var shared = others.Count > 0 && others.All(other => !BorKeybindRules.Conflicts(actionId, other));
        Info($"[Keybinds] Conflict window for action {actionId} ({mapping.controllerType}, key {assignment.keyboardKey}): other actions [{string.Join(", ", others)}], shared {shared}");
        if (!shared) return true;

        mapping.map.ReplaceOrCreateElementMap(assignment);
        __instance.CloseTopWindow();
        return false;
    }

    /// <summary>
    ///     "Replace" in the conflict window: Rewired would take the key or button from every action on it. When some of
    ///     them may share it (<see cref="BorKeybindRules"/>), only the conflicting ones lose it. The swap is left to Rewired.
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch("OnElementAssignmentConflictReplaceConfirmed")]
    public static bool ReplaceConfirmedPrefix(ControlMapper __instance, int windowId, ControlMapper.InputMapping mapping, ElementAssignment assignment, bool allowSwap)
    {
        var player = __instance.currentPlayer;
        if (allowSwap || player == null || mapping?.map == null) return true;

        var actionId = mapping.fieldInfo.actionId;
        var onInput = FindElementMapsOnSameInput(player, mapping, assignment, actionId);
        var conflicting = onInput.Where(x => BorKeybindRules.Conflicts(actionId, x.ElementMap.actionId)).ToList();
        Info($"[Keybinds] Replace for action {actionId}: {onInput.Count} other bindings on the input, {conflicting.Count} removed " +
             $"(actions [{string.Join(", ", conflicting.Select(x => x.ElementMap.actionId))}])");
        if (conflicting.Count == onInput.Count) return true;

        foreach (var (map, elementMap) in conflicting)
        {
            map.DeleteElementMap(elementMap.id);
        }

        mapping.map.ReplaceOrCreateElementMap(assignment);
        __instance.CloseWindow(windowId);
        return false;
    }

    private static List<int> FindActionsOnSameInput(Player player, ControlMapper.InputMapping mapping, ElementAssignment assignment, int actionId)
    {
        return FindElementMapsOnSameInput(player, mapping, assignment, actionId).Select(x => x.ElementMap.actionId).Distinct().ToList();
    }

    // The bindings of other actions on the same key or button, in the same category.
    private static List<(ControllerMap Map, ActionElementMap ElementMap)> FindElementMapsOnSameInput(Player player, ControlMapper.InputMapping mapping,
        ElementAssignment assignment, int actionId)
    {
        var found = new List<(ControllerMap, ActionElementMap)>();
        var maps = new Il2CppSystem.Collections.Generic.List<ControllerMap>(
            player.controllers.maps.GetMaps(mapping.controllerType, mapping.controllerId)
                .Cast<Il2CppSystem.Collections.Generic.IEnumerable<ControllerMap>>()).ToArray();
        foreach (var map in maps)
        {
            if (map.categoryId != mapping.map.categoryId) continue;

            foreach (var elementMap in map.GetElementMaps())
            {
                if (elementMap.id == assignment.elementMapId || elementMap.actionId == actionId) continue;

                var sameInput = mapping.controllerType == ControllerType.Keyboard
                    ? elementMap.keyCode == assignment.keyboardKey && elementMap.modifierKeyFlags == assignment.modifierKeyFlags
                    : elementMap.elementIdentifierId == assignment.elementIdentifierId;
                if (sameInput)
                    found.Add((map, elementMap));
            }
        }

        return found;
    }
}
