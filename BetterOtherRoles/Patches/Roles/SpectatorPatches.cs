using AmongUs.GameOptions;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Roles.Other;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Roles;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     Spectators in the game (TOU-Mira 1.7.9 RoleManagerPatches.SetSpectatorsAndModifiers, IntroScenePatches,
///     <see cref="BorSpectators"/>): left out of the role assignment (<see cref="RoleAssignmentPatches"/>), then given
///     the Spectator role; no tasks; out of the team shown in the intro; dead at the end of the intro, as crewmate
///     ghosts (unseen by the living, seen by the dead); never among the winners.
/// </summary>
[HarmonyPatch]
public static class SpectatorPatches
{
    // After the roles are given (by the mod or by MiraAPI): the spectators get theirs.
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    public static void SelectRolesPostfix()
    {
        if (!AmongUsClient.Instance.AmHost || BorSpectators.Count == 0) return;

        // Not an override: the intro waits for every player to have a role assigned (PlayerControl.CoSetRole).
        var role = (RoleTypes)RoleId.Get<SpectatorRole>();
        foreach (var player in GameData.Instance.AllPlayers.ToArray().Where(x => x != null && x.Object && BorSpectators.IsSpectator(x)))
            player.Object.RpcSetRole(role);
    }

    // No tasks: they would count for the crew.
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
    [HarmonyPostfix]
    public static void BeginPostfix()
    {
        if (!AmongUsClient.Instance.AmHost || BorSpectators.Count == 0) return;

        foreach (var player in GameData.Instance.AllPlayers.ToArray().Where(BorSpectators.IsSpectator))
            player.RpcSetTasks(new Il2CppStructArray<byte>(0));
    }

    // Out of the team shown in the intro; a spectator sees only itself.
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginCrewmate))]
    [HarmonyPrefix]
    public static void BeginCrewmatePrefix(ref Il2CppSystem.Collections.Generic.List<PlayerControl> teamToDisplay)
    {
        if (BorSpectators.Count == 0) return;

        if (BorSpectators.IsSpectator(PlayerControl.LocalPlayer.Data))
        {
            teamToDisplay = new Il2CppSystem.Collections.Generic.List<PlayerControl>();
            teamToDisplay.Add(PlayerControl.LocalPlayer);
            return;
        }

        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x && BorSpectators.IsSpectator(x.Data)))
            teamToDisplay.Remove(player);
    }

    // A spectator is shown as a ghost in the intro (team, then role), without its pet.
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CreatePlayer))]
    [HarmonyPostfix]
    public static void CreatePlayerPostfix(NetworkedPlayerInfo pData, PoolablePlayer __result)
    {
        if (!__result || !BorSpectators.IsSpectator(pData)) return;

        __result.SetBodyAsGhost();
        __result.Cosmetics.SetGhost();
        __result.Cosmetics.SetPetVisible(false);
    }

    // No tasks tab for a spectator (its role tab only).
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix(HudManager __instance)
    {
        if (BorSpectators.Count == 0 || !ShipStatus.Instance || !__instance.TaskPanel || !PlayerControl.LocalPlayer) return;

        if (__instance.TaskPanel.gameObject.activeSelf && BorSpectators.IsSpectator(PlayerControl.LocalPlayer.Data))
            __instance.TaskPanel.gameObject.SetActive(false);
    }

    // Dead at the end of the intro, on every client: the ghost role of the Spectator (crewmate ghost) given as for any
    // death.
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
    [HarmonyPostfix]
    public static void IntroOnDestroyPostfix()
    {
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x && x.Data != null && !x.Data.IsDead && BorSpectators.IsSpectator(x.Data)))
            player.Die(DeathReason.Exile, true);
    }

    // Not in the meetings: the vote area of a spectator is hidden, the ones after it move up (after the order of the game
    // and the shuffle of BOR, which moves the living only).
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.SortButtons))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    public static void SortButtonsPostfix(MeetingHud __instance)
    {
        if (BorSpectators.Count == 0) return;

        // Order shown: rows from the top, then from the left.
        var areas = __instance.playerStates.Where(x => x)
            .OrderByDescending(x => Math.Round(x.transform.localPosition.y, 2))
            .ThenBy(x => x.transform.localPosition.x)
            .ToList();
        var places = areas.Select(x => x.transform.localPosition).ToList();
        var shown = areas.Where(x => !BorSpectators.IsSpectator(x.PlayerId)).ToList();
        for (var i = 0; i < shown.Count; i++)
            shown[i].transform.localPosition = places[i];

        foreach (var area in areas.Where(x => BorSpectators.IsSpectator(x.PlayerId)))
            area.gameObject.SetActive(false);
    }

    // Kept hidden (the game can show the vote areas again during the meeting).
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    public static void MeetingUpdatePostfix(MeetingHud __instance)
    {
        if (BorSpectators.Count == 0) return;

        foreach (var area in __instance.playerStates)
        {
            if (area && area.gameObject.activeSelf && BorSpectators.IsSpectator(area.PlayerId))
                area.gameObject.SetActive(false);
        }
    }

    // A spectator, now a crewmate ghost, does not win with the crew.
    [HarmonyPatch(typeof(CrewmateGhostRole), nameof(CrewmateGhostRole.DidWin))]
    [HarmonyPostfix]
    public static void GhostDidWinPostfix(CrewmateGhostRole __instance, ref bool __result)
    {
        if (__result && __instance.Player && BorSpectators.IsSpectator(__instance.Player.Data))
            __result = false;
    }
}
