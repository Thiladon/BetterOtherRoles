using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using HarmonyLib;
using MiraAPI.GameOptions;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Spy (BetterOtherRoles 1.7.1 Spy, <see cref="SpyRole"/>): the impostors see it in red (names: see
///     <see cref="Patches.Misc.NameColorPatches"/>) and in their team at the intro; while a Spy is alive, the kill button
///     of the impostors targets anyone, the other impostors included (<see cref="SpyOptions.ImpostorsCanKillAnyone"/>),
///     or never the Spy. The Sheriff may kill it (<see cref="SpyOptions.CanDieToSheriff"/>).
/// </summary>
[HarmonyPatch]
public static class BorSpy
{
    private static SpyOptions Options => OptionGroupSingleton<SpyOptions>.Instance;

    /// <summary>
    ///     Gets whether a living Spy is in the game.
    /// </summary>
    public static bool AnySpy => PlayerControl.AllPlayerControls.ToArray().Any(x => x && x.Data != null && !x.Data.IsDead && !x.Data.Disconnected && x.Data.Role is SpyRole);

    // The kill target of the impostors (BOR impostorSetTarget): the other impostors too, or never the Spy.
    [HarmonyPatch(typeof(ImpostorRole), "IsValidTarget")]
    [HarmonyPostfix]
    public static void IsValidTargetPostfix(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        if (target == null || !target.Role || !AnySpy) return;

        if (!Options.ImpostorsCanKillAnyone.Value)
        {
            if (target.Role is SpyRole) __result = false;
            return;
        }

        if (__result || !target.Role.IsImpostor || target.IsDead || target.Disconnected || !target.Object || !__instance.Player) return;
        if (target.PlayerId == __instance.Player.PlayerId || target.Object.inVent || target.Object.inMovingPlat || !target.Object.Visible) return;

        __result = true;
    }

    // The Spy in the team of the impostors at the intro, for the impostors (BOR IntroPatch).
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
    [HarmonyPrefix]
    public static void BeginImpostorPrefix(ref Il2CppSystem.Collections.Generic.List<PlayerControl> yourTeam)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || !local.Data.Role || !local.Data.Role.IsImpostor) return;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null || player.Data.Role is not SpyRole || yourTeam.Contains(player)) continue;

            Info($"[Spy] {player.Data.PlayerName} added to the impostor team of the intro");
            yourTeam.Add(player);
        }
    }

    /// <summary>
    ///     Gets whether the abilities of the impostors that follow the kill rules (Vampire, Ninja, Sticky Bomber) may target
    ///     the impostors too: with a Spy alive and <see cref="SpyOptions.ImpostorsCanKillAnyone"/> (BOR vampireSetTarget,
    ///     ninjaSetTarget, StickyBomberSetTarget).
    /// </summary>
    public static bool IncludeImpostorTargets => Options.ImpostorsCanKillAnyone.Value && AnySpy;

    /// <summary>
    ///     Gets whether an ability of the impostors that follows the kill rules may target this player: never the Spy, unless
    ///     the impostors can kill anyone.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it may.</returns>
    public static bool IsImpostorTarget(PlayerControl player) =>
        Options.ImpostorsCanKillAnyone.Value || player.Data == null || player.Data.Role is not SpyRole;

    /// <summary>
    ///     Gets whether a player is the Spy.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsSpy(PlayerControl player) => player.Data != null && player.Data.Role is SpyRole;

    /// <summary>
    ///     Gets whether the Sheriff kills this player as the Spy.
    /// </summary>
    /// <param name="role">The role of the target.</param>
    /// <returns>Whether it does.</returns>
    public static bool DiesToSheriff(RoleBehaviour role) => role is SpyRole && Options.CanDieToSheriff.Value;

    /// <summary>
    ///     Gets whether the local impostor sees this role in red (the Spy).
    /// </summary>
    /// <param name="localRole">The role of the local player.</param>
    /// <param name="role">The role of the player.</param>
    /// <returns>Whether it does.</returns>
    public static bool LooksImpostor(RoleBehaviour localRole, RoleBehaviour role) => localRole.IsImpostor && role is SpyRole;
}
