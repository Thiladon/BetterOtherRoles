using System.Reflection;
using AmongUs.GameOptions;
using BetterOtherRoles.Modifiers;
using BetterOtherRoles.Options.Modifiers;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Roles;
using Random = System.Random;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     Gives the modifiers at the game start, on the host, after the roles (BetterOtherRoles 1.7.1
///     RoleAssignmentPatch.assignModifiers):
///     <list type="bullet">
///         <item>between <see cref="ModifierOptions.MinModifiers"/> and <see cref="ModifierOptions.MaxModifiers"/>
///         modifiers, one per player at most (a player who already has one is left out, <see cref="HasBorModifier"/>);</item>
///         <item>the Lovers first (<see cref="PairModifier"/>);</item>
///         <item>then the modifiers at 100 %, as many as their quantity; then the others drawn at random, each weighed by
///         its chance and its quantity;</item>
///         <item>the modifiers for the crewmates only (<see cref="BorGameModifier.CrewmatesOnly"/>) go first, to players who
///         are neither impostors nor neutrals.</item>
///     </list>
///     The roles are read from the assignment (<see cref="RecordRole"/>): the roles of the game may not be set yet.
/// </summary>
public static class BorModifierSelector
{
    private static readonly Random Rnd = new();

    // Roles given by the assignment of this game, by player id.
    private static readonly Dictionary<byte, RoleTypes> AssignedRoles = [];

    /// <summary>
    ///     Gives a pair of players a modifier before the others (the Lovers): set by the modifier.
    ///     Gets the players left and the modifiers that can still be given; gives the number of modifiers used.
    /// </summary>
    public static Func<List<PlayerControl>, Func<PlayerControl, RoleBehaviour?>, int>? PairModifier { get; set; }

    /// <summary>
    ///     Forgets the roles of the previous assignment.
    /// </summary>
    public static void Begin() => AssignedRoles.Clear();

    /// <summary>
    ///     Records a role given by the assignment.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="role">The role.</param>
    public static void RecordRole(PlayerControl player, RoleTypes role)
    {
        if (player) AssignedRoles[player.PlayerId] = role;
    }

    /// <summary>
    ///     Gets the role given to a player by the assignment, else its current role.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The role (the prefab of the role manager for an assigned role).</returns>
    public static RoleBehaviour? GetRole(PlayerControl player)
    {
        if (AssignedRoles.TryGetValue(player.PlayerId, out var type) && RoleManager.Instance)
            return RoleManager.Instance.GetRole(type);

        return player.Data ? player.Data.Role : null;
    }

    /// <summary>
    ///     Gets whether a role is a neutral role (a mod role of no team).
    /// </summary>
    /// <param name="role">The role.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsNeutral(RoleBehaviour? role) => role is ICustomRole { Team: ModdedRoleTeams.Custom };

    /// <summary>
    ///     Gives the modifiers (host).
    /// </summary>
    /// <param name="players">The players of the game, without the spectators.</param>
    public static void Assign(List<PlayerControl> players)
    {
        var options = OptionGroupSingleton<ModifierOptions>.Instance;
        var min = (int)options.MinModifiers.Value;
        var max = (int)options.MaxModifiers.Value;
        if (min > max) min = max;
        var count = Math.Min(players.Count, Rnd.Next(min, max + 1));
        Info($"[Modifiers] Assignment: {count} modifier(s) (min {min}, max {max}, {players.Count} player(s))");
        if (count == 0) return;

        // Safeguard: one modifier of the mod per player (the first kill shield is not one of them).
        players = players.Where(x =>
        {
            if (!HasBorModifier(x)) return true;

            Warning($"[Modifiers] {x.Data.PlayerName} already has a modifier: left out of the assignment"); // Development Debug Log
            return false;
        }).ToList();
        if (PairModifier != null)
            count -= PairModifier(players, GetRole);
        if (count <= 0) return;

        var ensured = new List<BorGameModifier>();
        var weighted = new List<BorGameModifier>();
        foreach (var modifier in GetModifiers())
        {
            var chance = modifier.GetChance();
            var quantity = modifier.GetQuantity();
            if (chance >= 100)
                ensured.AddRange(Enumerable.Repeat(modifier, quantity));
            else if (chance > 0)
                weighted.AddRange(Enumerable.Repeat(modifier, chance / 10 * quantity));
        }

        Info($"[Modifiers] Ensured: [{string.Join(", ", ensured.Select(x => x.IdPart))}], drawn among {weighted.Count} ticket(s)");
        Give(ensured, players, count);
        count -= ensured.Count;
        if (count <= 0) return;

        // Drawn by tickets: each draw takes back as many tickets as the chance of the modifier.
        var drawn = new List<BorGameModifier>();
        var left = Math.Min(count, weighted.Count);
        while (left > 0 && weighted.Count > 0)
        {
            var modifier = weighted[Rnd.Next(weighted.Count)];
            drawn.Add(modifier);
            for (var i = modifier.GetChance() / 10; i > 0; i--)
                weighted.Remove(weighted.First(x => x.GetType() == modifier.GetType()));
            left--;
        }

        Info($"[Modifiers] Drawn: [{string.Join(", ", drawn.Select(x => x.IdPart))}]");
        Give(drawn, players, count);
    }

    /// <summary>
    ///     Gets whether a player already has a modifier of the mod (the first kill shield is not one of them).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it has.</returns>
    public static bool HasBorModifier(PlayerControl player) => player.GetModifiers<BorGameModifier>().Any();

    // One instance of each modifier of the mod given by the selector (not the pair ones).
    private static IEnumerable<BorGameModifier> GetModifiers()
    {
        return Assembly.GetExecutingAssembly().GetTypes()
            .Where(x => !x.IsAbstract && x.IsSubclassOf(typeof(BorGameModifier)))
            .Select(x => (BorGameModifier)Activator.CreateInstance(x)!)
            .Where(x => !x.GivenByPair);
    }

    // BetterOtherRoles assignModifiersToPlayers: at most "count" modifiers, the crewmate ones to crewmates first.
    private static void Give(List<BorGameModifier> modifiers, List<PlayerControl> players, int count)
    {
        modifiers = modifiers.OrderBy(_ => Rnd.Next()).ToList();
        while (count < modifiers.Count)
            modifiers.RemoveAt(Rnd.Next(modifiers.Count));

        foreach (var modifier in modifiers.Where(x => x.CrewmatesOnly).Concat(modifiers.Where(x => !x.CrewmatesOnly)).ToList())
        {
            var valid = players.Where(x =>
            {
                var role = GetRole(x);
                if (!role) return false;
                if (modifier.CrewmatesOnly && (role!.IsImpostor || IsNeutral(role))) return false;

                return modifier.IsValidRole(role!);
            }).ToList();
            if (valid.Count == 0)
            {
                Info($"[Modifiers] No player left for {modifier.IdPart}");
                continue;
            }

            var player = valid[Rnd.Next(valid.Count)];
            players.Remove(player);
            if (HasBorModifier(player))
            {
                Warning($"[Modifiers] {player.Data.PlayerName} already has a modifier: {modifier.IdPart} not given"); // Development Debug Log
                continue;
            }

            Info($"[Modifiers] {modifier.IdPart} -> {player.Data.PlayerName}");
            player.RpcAddModifier(modifier.GetType());
        }
    }
}
