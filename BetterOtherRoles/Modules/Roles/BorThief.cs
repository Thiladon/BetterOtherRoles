using System.Reflection;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Roles.Other;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.Roles;
using UnityEngine;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Thief (BetterOtherRoles 1.7.1 Thief, RPCProcedure.thiefStealsRole): its kill of a killer (an impostor, or the
///     Sheriff with <see cref="ThiefOptions.CanKillSheriff"/>) steals the role of the victim, on every client, just before
///     the victim dies: the Thief gets the role (a Sheriff with a Deputy: the Deputy follows the new Sheriff), the victim
///     becomes Fallen (<see cref="FallenRole"/>) unless <see cref="ThiefOptions.VictimKeepsTeam"/>, so that the death of
///     a killer does not end the game for another team. A former Thief has a "$" after its name, seen by itself and the
///     dead.
/// </summary>
[HarmonyPatch]
public static class BorThief
{
    private const string Mark = "$";

    // Players who were a Thief and stole a role, and the players robbed, this game.
    private static readonly HashSet<byte> FormerThieves = [];
    private static readonly HashSet<byte> Robbed = [];

    /// <summary>
    ///     Gets whether the Thief may steal the role of a player (else it dies when it shoots it): the impostors, and
    ///     the Sheriff if allowed (BetterOtherRoles 1.7.1 Thief.isFailedThiefKill; the Jackal and Sidekick are not ported).
    /// </summary>
    /// <param name="target">The player.</param>
    /// <returns>Whether its role may be stolen.</returns>
    public static bool CanSteal(PlayerControl? target)
    {
        if (!target || target!.Data == null || target.Data.IsDead || !target.Data.Role) return false;

        var role = target.Data.Role;
        return role.IsImpostor || (role is SheriffRole && OptionGroupSingleton<ThiefOptions>.Instance.CanKillSheriff);
    }

    /// <summary>
    ///     Gets whether a player was robbed by the Thief this game (cause of death in the summary).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it was robbed.</returns>
    public static bool WasRobbed(PlayerControl? player) => player && Robbed.Contains(player!.PlayerId);

    /// <summary>
    ///     Gets the mark shown after the name of a former Thief: "$" in the color of the Thief, for itself and the dead
    ///     who see the other info (<see cref="BorGhostInfo.SeesTasks"/>); empty otherwise.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The mark, with its space.</returns>
    public static string GetMark(PlayerControl? player)
    {
        if (!player || !FormerThieves.Contains(player!.PlayerId) || (!player.AmOwner && !BorGhostInfo.SeesTasks)) return string.Empty;

        return $" <color=#{ColorUtility.ToHtmlStringRGBA(BorColors.Thief)}>{Mark}</color>";
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Thief] Game start: {FormerThieves.Count} former Thieves and {Robbed.Count} robbed players cleared");
        FormerThieves.Clear();
        Robbed.Clear();
    }

    /// <summary>
    ///     Kills of MiraAPI (CustomMurder, the Thief's button): a successful kill of a killer by the Thief steals its role
    ///     before it dies. In its own class: HarmonyX does not allow TargetMethods with other annotated patches in the
    ///     same class.
    /// </summary>
    [HarmonyPatch]
    public static class MurderPatch
    {
        public static IEnumerable<MethodBase> TargetMethods() =>
            typeof(CustomMurderRpc).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(x => x.Name == nameof(CustomMurderRpc.CustomMurder));

        public static void Prefix(PlayerControl source, PlayerControl target, MurderResultFlags resultFlags)
        {
            if ((resultFlags & MurderResultFlags.Succeeded) == 0 || (resultFlags & MurderResultFlags.FailedProtected) != 0) return;
            if (!source || source == target || source.Data == null || source.Data.IsDead || source.Data.Role is not ThiefRole) return;

            Info($"[Thief] {source.Data.PlayerName} kills {(target && target.Data != null ? target.Data.PlayerName : "?")}: can steal {CanSteal(target)} (flags {resultFlags})");
            if (CanSteal(target))
                Steal(source, target);
        }

        // The Thief and its victim change roles, on every client.
        private static void Steal(PlayerControl thief, PlayerControl victim)
        {
            var stolen = victim.Data.Role.Role;
            FormerThieves.Add(thief.PlayerId);
            Robbed.Add(victim.PlayerId);

            // A Yo-Yo robbed loses its mark (BetterOtherRoles 1.7.1).
            BorYoyo.Reset(victim.PlayerId);
            thief.ChangeRole((ushort)stolen);
            if (!OptionGroupSingleton<ThiefOptions>.Instance.VictimKeepsTeam)
                victim.ChangeRole(RoleId.Get<FallenRole>());

            // A Thief who stole the Sheriff: its tasks count now (TaskCountPatches).
            if (GameData.Instance)
                GameData.Instance.RecomputeTaskCounts();

            Info($"[Thief] {thief.Data.PlayerName} stole {stolen} from {victim.Data.PlayerName} (victim keeps its team: {OptionGroupSingleton<ThiefOptions>.Instance.VictimKeepsTeam})");
        }
    }
}
