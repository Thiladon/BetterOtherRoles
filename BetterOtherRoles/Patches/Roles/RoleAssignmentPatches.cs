using System.Reflection;
using AmongUs.GameOptions;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options;
using HarmonyLib;
using MiraAPI.GameModes;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraSelectRolesPatch = MiraAPI.Patches.Roles.SelectRolesPatch;

namespace BetterOtherRoles.Patches.Roles;

/// <summary>
///     Role assignment at the game start, based on TOU-Mira 1.7.9 (RoleManagerPatches):
///     impostor choice, then a min/max for each faction (<see cref="RoleAssignmentOptions"/>) or the role list slots
///     (<see cref="BorRoleListSelector"/>), adjusted for the roles and factions guaranteed by an admin
///     (<see cref="BorRoleGuarantees"/>), which also gives the roles to the players.
///     The "vanilla roles only" mode leaves the assignment to MiraAPI, without the mod roles.
/// </summary>
[HarmonyPatch]
public static class RoleAssignmentPatches
{
    /// <summary>
    ///     Impostors of the last game (client ids), for <see cref="RoleAssignmentOptions.ReduceImpostorStreak"/>.
    /// </summary>
    private static List<int> _lastImpostors = [];

    /// <summary>
    ///     Gets whether MiraAPI is giving the roles in the "vanilla roles only" mode: the mod roles count as 0 meanwhile
    ///     (only meanwhile, MiraAPI's role menu reads the same values).
    /// </summary>
    public static bool IsSelectingVanillaRolesOnly { get; private set; }

    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool SelectRolesPrefix()
    {
        Modules.Modifiers.BorModifierSelector.Begin();
        var options = OptionGroupSingleton<RoleAssignmentOptions>.Instance;
        if (!AmongUsClient.Instance.AmHost || TutorialManager.InstanceExists || GameManager.Instance.IsHideAndSeek() ||
            !CustomGameModeManager.IsClassic() || RoleAssignmentOptions.IsVanillaRolesOnly)
        {
            IsSelectingVanillaRolesOnly = AmongUsClient.Instance.AmHost && RoleAssignmentOptions.IsVanillaRolesOnly;
            Info($"[Assign] MiraAPI assigns the roles (host {AmongUsClient.Instance.AmHost}, vanilla roles only {RoleAssignmentOptions.IsVanillaRolesOnly})");
            MiraSelectRolesPatch.ApiHandlesRoleSelect = true;
            if (AmongUsClient.Instance.AmHost) HideSpectators();

            // No guarantee with MiraAPI's assignment: told to their admins.
            if (AmongUsClient.Instance.AmHost) BorRoleGuarantees.TakeForGame([]);
            RoleAssignmentLog.Begin();
            return true;
        }

        MiraSelectRolesPatch.ApiHandlesRoleSelect = false;
        RoleAssignmentLog.Begin();

        // Without the spectators: they get the Spectator role afterwards (SpectatorPatches).
        var players = GameData.Instance.AllPlayers.ToArray()
            .Where(x => x != null && !x.Disconnected && x.Object != null && !Modules.Spectators.BorSpectators.IsSpectator(x))
            .ToList();
        BorRoleSelector.Shuffle(players);

        // Roles and factions guaranteed by an admin (/set).
        var guarantees = BorRoleGuarantees.TakeForGame(players);
        var impostorCount = GameOptionsManager.Instance.CurrentGameOptions.GetAdjustedNumImpostors(players.Count);
        impostorCount = BorRoleGuarantees.AdjustImpostorCount(impostorCount, players.Count, guarantees);
        var infected = ChooseImpostors(players, impostorCount, options, guarantees);

        var impostors = infected.Select(x => x.Object).ToList();
        var crewmates = players.Where(x => !infected.Contains(x)).Select(x => x.Object).ToList();
        Info($"[Assign] {players.Count} players (shuffled: {string.Join(", ", players.Select(x => x.PlayerName))}), " +
             $"{guarantees.Count} guarantees, {impostorCount} impostors: {string.Join(", ", infected.Select(x => x.PlayerName))}");

        if (RoleAssignmentOptions.IsRoleList)
        {
            var (listImpostorRoles, listCrewmateRoles) = BorRoleListSelector.SelectRoles(impostors.Count, crewmates.Count);
            Info($"[Assign] role list: impostor roles {Names(listImpostorRoles)}, other roles {Names(listCrewmateRoles)}");
            BorRoleGuarantees.AdjustRoles(listImpostorRoles, listCrewmateRoles, impostors.Count, crewmates.Count, guarantees);
            Info($"[Assign] after the guarantees: impostor roles {Names(listImpostorRoles)}, other roles {Names(listCrewmateRoles)}");
            BorRoleGuarantees.Assign(impostors, listImpostorRoles, RoleTypes.Impostor, guarantees);
            BorRoleGuarantees.Assign(crewmates, listCrewmateRoles, RoleTypes.Crewmate, guarantees);
            return false;
        }

        // Crewmates must always outnumber the neutrals (TOU-Mira), without going below the min.
        var neutralCount = BorRoleSelector.RollCount(options.MinNeutralRoles.Value, options.MaxNeutralRoles.Value, crewmates.Count);
        var minNeutrals = Math.Min((int)options.MinNeutralRoles.Value, (int)options.MaxNeutralRoles.Value);
        while (neutralCount > minNeutrals && neutralCount >= Math.Ceiling(crewmates.Count / 2d))
        {
            neutralCount--;
        }

        // Fill Crewmate Roles (BetterOtherRoles 1.7.1): every non-impostor player without a neutral role gets a crewmate role.
        var crewmateCount = RoleAssignmentOptions.IsFillingCrewmates
            ? crewmates.Count - neutralCount
            : BorRoleSelector.RollCount(options.MinCrewmateRoles.Value, options.MaxCrewmateRoles.Value, crewmates.Count);
        if (RoleAssignmentOptions.IsFillingCrewmates)
            Info($"[Assign] fill crewmate roles: {crewmates.Count} non-impostors - {neutralCount} neutral roles = {crewmateCount} crewmate roles"); // Development Debug Log

        // The three factions drawn together, a random one at each step (BetterOtherRoles 1.7.1).
        var roles = BorRoleSelector.SelectRoles(
            new Dictionary<BorFaction, int>
            {
                [BorFaction.Impostor] = BorRoleSelector.RollCount(options.MinImpostorRoles.Value, options.MaxImpostorRoles.Value, impostors.Count),
                [BorFaction.Neutral] = neutralCount,
                [BorFaction.Crewmate] = crewmateCount,
            },
            impostors.Count,
            crewmates.Count,
            RoleAssignmentOptions.IsFillingCrewmates);
        var impostorRoles = roles[BorFaction.Impostor];
        List<ushort> otherRoles = [.. roles[BorFaction.Neutral], .. roles[BorFaction.Crewmate]];
        Info($"[Assign] min/max: {neutralCount} neutral roles at most; drawn: impostor {Names(impostorRoles)}, " +
             $"neutral {Names(roles[BorFaction.Neutral])}, crewmate {Names(roles[BorFaction.Crewmate])}");

        BorRoleGuarantees.AdjustRoles(impostorRoles, otherRoles, impostors.Count, crewmates.Count, guarantees);
        Info($"[Assign] after the guarantees: impostor roles {Names(impostorRoles)}, other roles {Names(otherRoles)}");
        BorRoleGuarantees.Assign(impostors, impostorRoles, RoleTypes.Impostor, guarantees);
        BorRoleGuarantees.Assign(crewmates, otherRoles, RoleTypes.Crewmate, guarantees);

        return false;
    }

    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
    [HarmonyPostfix]
    public static void SelectRolesPostfix()
    {
        // The modifiers, as in BetterOtherRoles: after the roles, without the spectators (MiraAPI's assignment is off).
        if (AmongUsClient.Instance.AmHost && !TutorialManager.InstanceExists && !GameManager.Instance.IsHideAndSeek() && CustomGameModeManager.IsClassic())
        {
            var players = PlayerControl.AllPlayerControls.ToArray()
                .Where(x => x && x.Data != null && !x.Data.Disconnected && !Modules.Spectators.BorSpectators.IsSpectator(x.Data))
                .ToList();
            Modules.Modifiers.BorModifierSelector.Assign(players);
        }

        foreach (var player in HiddenSpectators.Where(x => x))
            player.IsDead = false;
        HiddenSpectators.Clear();
        IsSelectingVanillaRolesOnly = false;
        RoleAssignmentLog.End();
    }

    /// <summary>
    ///     Records the roles given during the assignment, for the admin logs (<see cref="RoleAssignmentLog"/>).
    /// </summary>
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
    [HarmonyPostfix]
    public static void RpcSetRolePostfix(PlayerControl __instance, RoleTypes __0)
    {
        Info($"[Assign] RpcSetRole: {(__instance.Data ? __instance.Data.PlayerName : "?")} ({__instance.PlayerId}) -> {(BorRoleSelector.GetModRole((ushort)__0) is { } modRole ? modRole.GetType().Name : __0.ToString())}");
        RoleAssignmentLog.Record(__instance, __0);
        Modules.Modifiers.BorModifierSelector.RecordRole(__instance, __0);
    }

    // Development Debug Log: role ids as names.
    private static string Names(IEnumerable<ushort> roles) =>
        "[" + string.Join(", ", roles.Select(x => BorRoleSelector.GetModRole(x) is { } role ? role.GetType().Name : ((RoleTypes)x).ToString())) + "]";

    // Spectators marked dead while MiraAPI gives the roles (it leaves the dead out), restored after it.
    private static readonly List<NetworkedPlayerInfo> HiddenSpectators = [];

    /// <summary>
    ///     Spectators left out of the assignment by MiraAPI (vanilla roles only...): marked dead meanwhile, on the host only
    ///     (a field, not sent), so they take no impostor place nor role; they get the Spectator role afterwards.
    /// </summary>
    private static void HideSpectators()
    {
        foreach (var player in GameData.Instance.AllPlayers.ToArray().Where(x => x && !x.IsDead && Modules.Spectators.BorSpectators.IsSpectator(x)))
        {
            Info($"[Assign] Spectator {player.PlayerName} marked dead while MiraAPI gives the roles");
            player.IsDead = true;
            HiddenSpectators.Add(player);
        }
    }

    /// <summary>
    ///     Impostor choice of TOU-Mira: shuffled players, the last game impostors being skipped with the streak chance.
    ///     The players guaranteed impostor first; the ones guaranteed not to be are left out (<see cref="BorRoleGuarantees"/>).
    /// </summary>
    private static List<NetworkedPlayerInfo> ChooseImpostors(
        List<NetworkedPlayerInfo> allPlayers,
        int impostorCount,
        RoleAssignmentOptions options,
        Dictionary<byte, BorGuarantee> guarantees)
    {
        var infected = allPlayers.Where(x => BorRoleGuarantees.IsImpostor(guarantees, x.PlayerId) == true).ToList();
        var players = allPlayers.Where(x => BorRoleGuarantees.IsImpostor(guarantees, x.PlayerId) == null).ToList();

        if (options.ReduceImpostorStreak.Value && _lastImpostors.Count > 0)
        {
            var skipChance = options.ImpostorStreakChance.Value / 100d;
            while (infected.Count < impostorCount)
            {
                var candidates = players.Where(x => !infected.Contains(x)).ToList();
                if (candidates.Count == 0) break;

                // Only last game impostors left: no more skipping.
                if (candidates.All(x => _lastImpostors.Contains(x.ClientId)))
                {
                    infected.AddRange(candidates.Take(impostorCount - infected.Count));
                    break;
                }

                var player = candidates[BorRoleSelector.NextInt(candidates.Count)];
                if (_lastImpostors.Contains(player.ClientId) && BorRoleSelector.NextDouble() < skipChance)
                {
                    Info($"[Assign] {player.PlayerName} skipped (impostor last game)");
                    continue;
                }

                infected.Add(player);
            }
        }
        else
        {
            infected.AddRange(players.Take(impostorCount - infected.Count));
        }

        _lastImpostors = [.. infected.Select(x => x.ClientId)];
        Info($"[Assign] Impostors chosen: {string.Join(", ", infected.Select(x => x.PlayerName))} (asked {impostorCount}, streak reduction {options.ReduceImpostorStreak.Value})");
        return infected;
    }

    /// <summary>
    ///     Number of impostors as BetterOtherRoles 1.7.1: the game setting between 1 and 3, without the vanilla limits.
    ///     Kept below the crewmates count, or the game would end at once (always 1 with less than 5 players).
    ///     In the role list mode, the count comes from the slots.
    /// </summary>
    [HarmonyPatch(typeof(IGameOptionsExtensions), nameof(IGameOptionsExtensions.GetAdjustedNumImpostors))]
    [HarmonyPostfix]
    public static void GetAdjustedNumImpostorsPostfix(IGameOptions __0, int __1, ref int __result)
    {
        if (GameManager.Instance && GameManager.Instance.IsHideAndSeek()) return;

        if (RoleAssignmentOptions.IsRoleList)
        {
            __result = BorRoleListSelector.GetImpostorCount(__1);
            return;
        }

        var max = Math.Max(1, Math.Min(3, (__1 - 1) / 2));
        __result = Math.Clamp(__0.NumImpostors, 1, max);
    }
}

/// <summary>
///     Vanilla roles (Scientist, Engineer, Guardian Angel...) are disabled, as in BetterOtherRoles 1.7.1:
///     their count and chance are 0 in classic games, except in the "vanilla roles only" mode.
///     In that mode, the mod roles are 0 while MiraAPI gives the roles.
/// </summary>
[HarmonyPatch]
public static class VanillaRolesPatch
{
    private const string CollectionPrefix = "RoleOptionsCollectionV";

    /// <summary>
    ///     Gets whether the vanilla roles are disabled (classic games outside the "vanilla roles only" mode).
    /// </summary>
    public static bool AreVanillaRolesDisabled =>
        !(GameManager.Instance && GameManager.Instance.IsHideAndSeek()) && !RoleAssignmentOptions.IsVanillaRolesOnly;

    /// <summary>
    ///     GetNumPerGame and GetChancePerGame of the latest RoleOptionsCollectionV* class, as MiraAPI does (RoleOptionsCollectionPatch).
    /// </summary>
    public static IEnumerable<MethodBase> TargetMethods()
    {
        var collectionType = AccessTools.GetTypesFromAssembly(typeof(RoleManager).Assembly)
            .Where(x => x.Name.StartsWith(CollectionPrefix, StringComparison.Ordinal))
            .OrderByDescending(x => int.TryParse(x.Name[CollectionPrefix.Length..], out var version) ? version : -1)
            .First();

        yield return AccessTools.Method(collectionType, "GetNumPerGame");
        yield return AccessTools.Method(collectionType, "GetChancePerGame");
    }

    public static void Postfix(RoleTypes role, ref int __result)
    {
        var isModRole = CustomRoleManager.GetCustomRoleBehaviour(role, out _);
        if (isModRole ? RoleAssignmentPatches.IsSelectingVanillaRolesOnly : AreVanillaRolesDisabled)
            __result = 0;
    }
}
