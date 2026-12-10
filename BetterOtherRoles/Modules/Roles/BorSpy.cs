using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Patches.Roles;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Spy (BetterOtherRoles 1.7.1 Spy, <see cref="SpyRole"/>): the impostors see it in red (names: see
///     <see cref="Patches.Misc.NameColorPatches"/>) and in their team at the intro; once a Spy is in the game (even dead), the kill button
///     of the impostors targets anyone, the other impostors included (<see cref="SpyOptions.ImpostorsCanKillAnyone"/>),
///     or never the Spy. The Sheriff may kill it (<see cref="SpyOptions.CanDieToSheriff"/>).
/// </summary>
[HarmonyPatch]
public static class BorSpy
{
    private static SpyOptions Options => OptionGroupSingleton<SpyOptions>.Instance;

    // Whether a Spy has been seen in this game: it stays true once the Spy is dead or gone.
    private static bool _spySeen;

    /// <summary>
    ///     Gets whether a Spy is or was in the game, alive, dead or gone (the rules of the impostors stay the same after
    ///     its death, choice of the user).
    /// </summary>
    public static bool AnySpy
    {
        get
        {
            if (_spySeen) return true;

            _spySeen = PlayerControl.AllPlayerControls.ToArray().Any(x => x && x.Data != null && AliveRolePatches.GetRole(x) is SpyRole);
            if (_spySeen) Info("[Spy] A Spy is in the game: its rules stay until the end"); // Development Debug Log
            return _spySeen;
        }
    }

    // A new game: the Spy is looked for again.
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) _spySeen = false;
    }

    // The kill target of the impostors (BOR impostorSetTarget): the other impostors too, or never the Spy.
    [HarmonyPatch(typeof(ImpostorRole), "IsValidTarget")]
    [HarmonyPostfix]
    public static void IsValidTargetPostfix(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        if (target == null || !target.Role || !AnySpy) return;

        if (!Options.ImpostorsCanKillAnyone.Value)
        {
            if (target.Role is SpyRole && __result)
            {
                __result = false;
                LogTarget(target, "the Spy refused"); // Development Debug Log
            }

            return;
        }

        if (__result || !target.Role.IsImpostor || target.IsDead || target.Disconnected || !target.Object || !__instance.Player) return;
        if (target.PlayerId == __instance.Player.PlayerId || target.Object.inVent || target.Object.inMovingPlat || !target.Object.Visible) return;

        __result = true;
        LogTarget(target, "impostor allowed"); // Development Debug Log
    }

    // Development Debug Log: last target logged, to log once per change.
    private static string _lastLoggedTarget = string.Empty;

    // Development Debug Log: logs a kill target changed by the Spy rules, once per change.
    private static void LogTarget(NetworkedPlayerInfo target, string reason)
    {
        var text = $"{target.PlayerName}: {reason}";
        if (text == _lastLoggedTarget) return;

        _lastLoggedTarget = text;
        Info($"[Spy] Kill target {text}");
    }

    // The Spy in the team of the impostors at the intro, for the impostors (BOR IntroPatch): a new list, as BOR does (adding
    // to the list given showed the impostor alone), the local player first (in the center), then the impostors and the
    // Spy in a random order.
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
    [HarmonyPrefix]
    public static void BeginImpostorPrefix(ref Il2CppSystem.Collections.Generic.List<PlayerControl> yourTeam)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || !local.Data.Role || !local.Data.Role.IsImpostor) return;

        var players = PlayerControl.AllPlayerControls.ToArray().Where(x => x && x != local && x.Data != null).ToList();
        if (!players.Any(x => x.Data.Role is SpyRole)) return;

        var team = new Il2CppSystem.Collections.Generic.List<PlayerControl>();
        team.Add(local);
        foreach (var player in players.OrderBy(_ => Guid.NewGuid()))
        {
            if (player.Data.Role is SpyRole || (player.Data.Role && player.Data.Role.IsImpostor)) team.Add(player);
        }

        yourTeam = team;
        Info($"[Spy] Impostor team of the intro: {string.Join(", ", team.ToArray().Select(x => x.Data.PlayerName))}"); // Development Debug Log
    }

    // Development Debug Log: the team really shown at the intro.
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
    [HarmonyPostfix]
    public static void BeginImpostorPostfix(Il2CppSystem.Collections.Generic.List<PlayerControl> yourTeam) =>
        Info($"[Spy] Intro shown with {yourTeam.Count} player(s)");

    /// <summary>
    ///     Gets whether the abilities of the impostors that follow the kill rules (Vampire, Ninja, Sticky Bomber) may target
    ///     the impostors too: with a Spy in the game (even dead) and <see cref="SpyOptions.ImpostorsCanKillAnyone"/> (BOR vampireSetTarget,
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
