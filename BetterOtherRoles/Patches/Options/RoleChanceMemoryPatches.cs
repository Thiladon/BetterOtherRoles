using HarmonyLib;
using MiraAPI.Patches.Options;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Patches.Options;

/// <summary>
///     Count and chance of a mod role in the role settings. MiraAPI (OptionsPatches.HandleRoleCount / HandleRoleChance,
///     as the game) links them: a count of 0 sets the chance to 0, a count back from 0 sets it to 50 %, a chance of 0
///     sets the count to 0 and a chance back from 0 sets it to 1. Here they are apart:
///     - the count only changes the count: the chance stays in the config at 0, shown as it is, and is given back when
///       the count goes up again (0 % stays 0 %), also after a restart and in the presets;
///     - the chance only changes the chance, and its buttons are disabled while the count is 0.
///     The steps and the loops of MiraAPI are kept (5 % with Shift, 100 % then 0 %, 0 then the most).
/// </summary>
[HarmonyPatch]
public static class RoleChanceMemoryPatches
{
    [HarmonyPatch(typeof(OptionsPatches), "HandleRoleCount")]
    [HarmonyPrefix]
    public static bool HandleRoleCountPrefix(RoleOptionSetting instance, int direction, ref bool __result)
    {
        if (instance.Role is not ICustomRole customRole) return true;

        __result = false;
        var count = instance.roleMaxCount + direction;
        if (count > instance.Role.MaxCount)
            count = 0;
        else if (count < 0)
            count = instance.Role.MaxCount;

        if (instance.roleMaxCount == 0 && count > 0)
            instance.roleChance = customRole.GetChance() ?? 0;

        Info($"[RoleChance] {customRole.RoleName}: count {instance.roleMaxCount} -> {count}, chance {instance.roleChance} % (kept in the config: {customRole.GetChance()?.ToString(BetterOtherRolesPlugin.Culture) ?? "none"})");
        instance.roleMaxCount = count;
        instance.OnValueChanged.Invoke(instance);
        return false;
    }

    [HarmonyPatch(typeof(OptionsPatches), "HandleRoleChance")]
    [HarmonyPrefix]
    public static bool HandleRoleChancePrefix(RoleOptionSetting instance, int direction, ref bool __result)
    {
        if (instance.Role is not ICustomRole) return true;

        __result = false;
        if (instance.roleMaxCount == 0) // TEMPORARY (debug logs)
            Info($"[RoleChance] {((ICustomRole)instance.Role).RoleName}: chance change refused, count is 0");
        if (instance.roleMaxCount == 0) return false;

        var chance = instance.roleChance + ((Input.GetKey(KeyCode.LeftShift) ? 5 : 10) * direction);
        if (chance > 100)
            chance = 0;
        else if (chance < 0)
            chance = 100;

        Info($"[RoleChance] {((ICustomRole)instance.Role).RoleName}: chance {instance.roleChance} -> {chance} %");
        instance.roleChance = chance;
        instance.OnValueChanged.Invoke(instance);
        return false;
    }

    // With a count of 0, the chance kept in the config is shown but may not be changed.
    [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.AdjustChanceButtonsActiveState))]
    [HarmonyPostfix]
    public static void AdjustChanceButtonsPostfix(RoleOptionSetting __instance)
    {
        if (__instance.roleMaxCount != 0 || __instance.Role is not ICustomRole) return;

        __instance.ChanceMinusBtn.SetInteractable(false);
        __instance.ChancePlusBtn.SetInteractable(false);
    }

    // At the opening of the role settings: MiraAPI makes the chance buttons of each new line interactable.
    [HarmonyPatch(typeof(RoleSettingMenuPatches), "CreateQuotaOption")]
    [HarmonyPostfix]
    public static void CreateQuotaOptionPostfix(RoleOptionSetting? __result)
    {
        if (__result)
            AdjustChanceButtonsPostfix(__result!);
    }
}
