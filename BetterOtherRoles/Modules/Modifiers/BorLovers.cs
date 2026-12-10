using System.Collections;
using System.Text.RegularExpressions;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.GameOver;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Patches.Roles;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using Reactor.Utilities;
using UnityEngine;
using Random = System.Random;

namespace BetterOtherRoles.Modules.Modifiers;

/// <summary>
///     The Lovers (BetterOtherRoles 1.7.1 Lovers, <see cref="LoversModifier"/>):
///     - given first (<see cref="AssignPair"/>): the first one an impostor with <see cref="LoversOptions.ImpostorLoverChance"/>,
///       else a crewmate or a neutral; the second one a crewmate or a neutral, never two neutrals; the neutrals only with
///       <see cref="LoversOptions.NeutralsCanBeLovers"/>;
///     - a heart after both names, for the Lovers; with <see cref="LoversOptions.BothDie"/>, one dies with the other
///       (murdered: the host kills it; voted out: exiled too);
///     - both alive among the last three: they win, alone if one is a killer (an impostor), else with the crew. A living
///       impostor Lover with its living Lover stops the impostors' win by numbers, and the tasks of a Lover with a killer
///       do not count for the crew;
///     - <see cref="LoversOptions.CanKillEachOther"/> and <see cref="LoversOptions.KillerCanKillTeammates"/> (impostor
///       Lover and other impostors).
/// </summary>
[HarmonyPatch]
public static class BorLovers
{
    private static readonly Random Rnd = new();
    private static readonly Regex Heart = new(@" <color=#E839B9FF>♥</color>", RegexOptions.Compiled);

    // Win of the Lovers sent by the host.
    private static bool _ended;

    private static LoversOptions Options => OptionGroupSingleton<LoversOptions>.Instance;

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix() => _ended = false;

    /// <summary>
    ///     Gets the Lovers of the game (none, or two).
    /// </summary>
    /// <returns>The Lovers.</returns>
    public static List<PlayerControl> GetLovers() =>
        PlayerControl.AllPlayerControls.ToArray().Where(x => x && x.HasModifier<LoversModifier>()).ToList();

    /// <summary>
    ///     Gets the other Lover of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Its Lover, or null when it is not a Lover.</returns>
    public static PlayerControl? OtherLover(PlayerControl player)
    {
        if (!player.HasModifier<LoversModifier>()) return null;

        return GetLovers().FirstOrDefault(x => x.PlayerId != player.PlayerId);
    }

    // Both Lovers in the game (BetterOtherRoles existing), both alive (existingAndAlive), one of them a killer
    // (existingWithKiller: an impostor, with its role while alive).
    private static bool Existing(out List<PlayerControl> lovers)
    {
        lovers = GetLovers();
        return lovers.Count == 2 && lovers.All(x => x.Data != null && !x.Data.Disconnected);
    }

    private static bool ExistingAndAlive() => Existing(out var lovers) && lovers.All(x => !x.Data.IsDead);

    private static bool ExistingWithKiller() => Existing(out var lovers) && lovers.Any(IsKiller);

    private static bool IsKiller(PlayerControl player)
    {
        var role = AliveRolePatches.GetRole(player);
        return role && role!.IsImpostor;
    }

    /// <summary>
    ///     Gives the Lovers, before the other modifiers (host, <see cref="BorModifierSelector.PairModifier"/>).
    /// </summary>
    /// <param name="players">The players without a modifier yet: the Lovers are taken out.</param>
    /// <param name="getRole">Gets the role given to a player.</param>
    /// <returns>The number of modifiers used: 1 for the couple, as BetterOtherRoles.</returns>
    public static int AssignPair(List<PlayerControl> players, Func<PlayerControl, RoleBehaviour?> getRole)
    {
        var chance = Mathf.RoundToInt(Options.Chance.Value);
        if (chance <= 0 || Options.Quantity.Value < 2f || Rnd.Next(1, 101) > chance) return 0;

        var evil = Rnd.Next(1, 101) <= Mathf.RoundToInt(Options.ImpostorLoverChance.Value);
        var impostors = players.Where(x => getRole(x) is { IsImpostor: true }).ToList();
        var others = players.Where(x =>
        {
            var role = getRole(x);
            return role && !role!.IsImpostor && (Options.NeutralsCanBeLovers.Value || !BorModifierSelector.IsNeutral(role));
        }).ToList();

        var firstChoices = evil ? impostors : others;
        if (firstChoices.Count == 0)
        {
            Info($"[Lovers] No first Lover (impostor {evil})");
            return 0;
        }

        var first = firstChoices[Rnd.Next(firstChoices.Count)];
        others.Remove(first);

        // Never two neutrals: a neutral goes with a crewmate or an impostor.
        if (BorModifierSelector.IsNeutral(getRole(first))) others.RemoveAll(x => BorModifierSelector.IsNeutral(getRole(x)));
        Info($"[Lovers] First Lover {first.Data.PlayerName} (neutral {BorModifierSelector.IsNeutral(getRole(first))}): {others.Count} possible second Lover(s)"); // Development Debug Log
        if (others.Count == 0)
        {
            Info("[Lovers] No second Lover");
            return 0;
        }

        var second = others[Rnd.Next(others.Count)];
        players.Remove(first);
        players.Remove(second);
        if (BorModifierSelector.HasBorModifier(first) || BorModifierSelector.HasBorModifier(second))
        {
            Warning($"[Lovers] {first.Data.PlayerName} or {second.Data.PlayerName} already has a modifier: no Lovers"); // Development Debug Log
            return 0;
        }

        Info($"[Lovers] Lovers -> {first.Data.PlayerName} and {second.Data.PlayerName} (impostor Lover {evil})");
        first.RpcAddModifier<LoversModifier>();
        second.RpcAddModifier<LoversModifier>();
        return 1;
    }

    /// <summary>
    ///     Gets the heart written after the name of a Lover, seen by the Lovers only (empty otherwise), for the name
    ///     composed each frame (<see cref="Patches.Misc.RoleNamePatches"/>) and the meeting.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The heart, or an empty text.</returns>
    public static string GetMark(PlayerControl player)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.HasModifier<LoversModifier>() || !player.HasModifier<LoversModifier>()) return string.Empty;

        return " <color=#E839B9FF>♥</color>";
    }

    // The heart in the meeting: the name of the meeting is not written again each frame.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    [HarmonyPostfix]
    public static void MeetingUpdatePostfix(MeetingHud __instance)
    {
        if (__instance.playerStates == null || !GameData.Instance) return;

        foreach (var area in __instance.playerStates)
        {
            if (!area || !area.NameText) continue;

            var player = GameData.Instance.GetPlayerById((byte)area.PlayerId)?.Object;
            if (!player) continue;

            var mark = GetMark(player!);
            var text = Heart.Replace(area.NameText.text, string.Empty) + mark;
            if (area.NameText.text != text) area.NameText.text = text;
        }
    }

    /// <summary>
    ///     Gets whether a Lover won (<see cref="LoversModifier.DidWin"/>): its own win; the crew's win with both Lovers
    ///     alive and none of them a killer; else the win of its role (null).
    /// </summary>
    /// <param name="player">The Lover.</param>
    /// <param name="reason">The reason of the end.</param>
    /// <returns>Whether it won, or null for the win of its role.</returns>
    public static bool? DidWin(PlayerControl? player, GameOverReason reason)
    {
        if (!player || player!.Data == null) return null;
        if (reason == CustomGameOver.GameOverReason<BorLoversGameOver>()) return BorLoversGameOver.IsWinner(player.Data, reason);
        if (GameManager.Instance && GameManager.Instance.DidHumansWin(reason) && ExistingAndAlive() && !ExistingWithKiller()) return true;

        return null;
    }

    // Every client, before the winners are read: whether a crew win is the Lovers' too (line of the end screen).
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static void OnGameEndPrefix()
    {
        BorLoversGameOver.WithCrew = ExistingAndAlive() && !ExistingWithKiller();
        if (BorLoversGameOver.WithCrew) Info("[Lovers] Both Lovers alive, no killer: a crew win is theirs too");
    }

    /// <summary>
    ///     Murdered Lover: the host kills the other one where it stands (BetterOtherRoles: suicide). In a meeting, no
    ///     body, as the other deaths of the meeting.
    /// </summary>
    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (@event.Target && @event.Target.HasModifier<LoversModifier>()) Coroutines.Start(CoLogBodies()); // Development Debug Log
        if (@event.Target && @event.Source == @event.Target && @event.Target.HasModifier<LoversModifier>()) PlaceBody(@event.Target);
        else if (@event.Source && !@event.Target.HasModifier<LoversModifier>()) KillPositions.Remove(@event.Source.PlayerId);
        if (!AmongUsClient.Instance.AmHost || !Options.BothDie.Value) return;

        var other = @event.Target ? OtherLover(@event.Target) : null;
        if (!other || other!.Data == null || other.Data.IsDead || other.Data.Disconnected) return;

        // At the next frame: not sent from inside the murder of the first Lover.
        Coroutines.Start(CoKillOther(@event.Target, other));
    }

    // Where each Lover stood when it killed (its client moves it on its victim at once, the others at the end of the
    // kill animation).
    private static readonly Dictionary<byte, Vector3> KillPositions = [];

    // The Lover who killed the other one dies where it stood when it killed, on every client.
    private static void PlaceBody(PlayerControl lover)
    {
        if (!KillPositions.Remove(lover.PlayerId, out var killPosition)) return;

        var body = UnityEngine.Object.FindObjectsOfType<DeadBody>().FirstOrDefault(x => x && x.ParentId == lover.PlayerId);
        if (!body)
        {
            Info($"[Lovers] Body of {lover.Data.PlayerName} not found to place it"); // Development Debug Log
            return;
        }

        var position = body!.transform.position + killPosition - lover.transform.position;
        position.z = position.y / 1000f;
        Info($"[Lovers] Body of {lover.Data.PlayerName} moved from {body.transform.position} to {position}"); // Development Debug Log
        body.transform.position = position;
    }

    private static IEnumerator CoKillOther(PlayerControl lover, PlayerControl other)
    {
        yield return null;
        if (!other || other.Data == null || other.Data.IsDead || other.Data.Disconnected) yield break;

        var meeting = MeetingHud.Instance || ExileController.Instance;
        Info($"[Lovers] {(lover ? lover.Data.PlayerName : "?")} murdered: {other.Data.PlayerName} dies too (in a meeting {meeting})");
        PlayerControl.LocalPlayer.RpcConfirmAdvancedCustomMurder(other, other, isIndirect: false, ignoreDefense: true, MurderResultFlags.Succeeded,
            resetKillTimer: false, createDeadBody: !meeting, teleportMurderer: false, showKillAnim: false, playKillSound: false);
    }

    // Development Debug Log: the bodies of the Lovers seen by this client, a second after the death of a Lover.
    private static IEnumerator CoLogBodies()
    {
        yield return new WaitForSeconds(1f);
        foreach (var lover in GetLovers())
        {
            var body = UnityEngine.Object.FindObjectsOfType<DeadBody>().FirstOrDefault(x => x && x.ParentId == lover.PlayerId);
            Info($"[Lovers] Body of {lover.Data.PlayerName} (dead {lover.Data.IsDead}): {(body ? $"found, enabled {body!.enabled}, active {body.gameObject.activeInHierarchy}, at {body.transform.position}" : "none")}");
        }
    }

    // Voted out (or exiled) Lover: the other one is exiled too, on every client (BetterOtherRoles).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
    [HarmonyPostfix]
    public static void ExiledPostfix(PlayerControl __instance)
    {
        if (!Options.BothDie.Value) return;

        var other = OtherLover(__instance);
        if (!other || other!.Data == null || other.Data.IsDead || other.Data.Disconnected) return;

        Info($"[Lovers] {__instance.Data.PlayerName} exiled: {other.Data.PlayerName} is exiled too");
        other.Exiled();
    }

    // Kills between the Lovers stopped without CanKillEachOther (every kill of the game and of the mod).
    [RegisterEvent]
    public static void BeforeMurderHandler(BeforeMurderEvent @event)
    {
        if (@event.Source && @event.Target && @event.Source != @event.Target && @event.Source.HasModifier<LoversModifier>())
        {
            KillPositions[@event.Source.PlayerId] = @event.Source.transform.position;
            Info($"[Lovers] {@event.Source.Data?.PlayerName} kills from {@event.Source.transform.position}"); // Development Debug Log
        }

        if (Options.CanKillEachOther.Value || !@event.Source || !@event.Target || @event.Source == @event.Target) return;
        if (!@event.Source.HasModifier<LoversModifier>() || !@event.Target.HasModifier<LoversModifier>()) return;

        @event.Cancel();
        Info($"[Lovers] Kill of {@event.Target.Data?.PlayerName} by its Lover stopped");
    }

    /// <summary>
    ///     Kill button of an impostor Lover: not on its Lover without <see cref="LoversOptions.CanKillEachOther"/>, and on
    ///     the other impostors with <see cref="LoversOptions.KillerCanKillTeammates"/>. After the kills in vents
    ///     (<see cref="Kills.BorVentKills"/>).
    /// </summary>
    [HarmonyPatch(typeof(ImpostorRole), "IsValidTarget")]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    public static void IsValidTargetPostfix(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        var source = __instance.Player;
        if (!source || !target || !target.Object || !source.HasModifier<LoversModifier>()) return;

        if (!Options.CanKillEachOther.Value && target.Object.HasModifier<LoversModifier>())
        {
            __result = false;
            return;
        }

        if (__result || !Options.KillerCanKillTeammates.Value || !target.Role || !target.Role.IsImpostor) return;

        // The checks of the game but the team (RoleBehaviour.IsValidTarget).
        var player = target.Object;
        __result = !target.Disconnected && !target.IsDead && target.PlayerId != source.PlayerId && !player.inVent && !player.inMovingPlat && player.Visible;
    }

    /// <summary>
    ///     Gets whether the tasks of a player do not count for the crew: a Lover whose Lover is a killer, both alive
    ///     (BetterOtherRoles CheckAndEndGameForTaskWin).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether its tasks are left out.</returns>
    public static bool TasksLeftOut(PlayerControl player) =>
        player.HasModifier<LoversModifier>() && ExistingAndAlive() && ExistingWithKiller();

    /// <summary>
    ///     Host: the win of the Lovers (both alive among the last three) before the ends by numbers; and no impostors'
    ///     win by numbers while an impostor Lover and its Lover are alive: then only the sabotages and the tasks may end
    ///     the game (BetterOtherRoles: the checks before the impostors' win).
    /// </summary>
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.High)]
    public static bool CheckEndCriteriaPrefix(LogicGameFlowNormal __instance)
    {
        if (!AmongUsClient.Instance.AmHost || !GameData.Instance || TutorialManager.InstanceExists || !ExistingAndAlive()) return true;
        if (GameManager.Instance && GameManager.Instance.IsHideAndSeek()) return true;

        // Game ends blocked in the Debug menu: the win would be blocked and never sent again once the ends are allowed
        // (both Lovers alive, then no other end: black screen). Checked again once they are allowed.
        if (BetterOtherRoles.Options.BorDevOptions.IsTestModeActive && !BetterOtherRoles.Patches.Misc.TestModePatches.GameEndsAllowed)
        {
            if (_ended) Info("[Lovers] Game ends blocked in the Debug menu: win checked again once allowed"); // Development Debug Log
            _ended = false;
            return true;
        }

        if (_ended) return false;

        var lovers = GetLovers();
        var alive = GameData.Instance.AllPlayers.ToArray().Where(x => x && !x.IsDead && !x.Disconnected).ToList();
        if (alive.Count <= 3)
        {
            _ended = true;
            if (lovers.Any(IsKiller))
            {
                Info($"[Lovers] Both Lovers among the last {alive.Count}: Lovers win");
                CustomGameOver.Trigger<BorLoversGameOver>(lovers.Select(x => x.Data));
            }
            else
            {
                Info($"[Lovers] Both Lovers among the last {alive.Count}, no killer: Lovers and crew win");
                GameManager.Instance!.RpcEndGame(GameOverReason.CrewmatesByVote, false);
            }

            return false;
        }

        var impostors = alive.Count(x => x.Role && x.Role.IsImpostor);
        if (!lovers.Any(IsKiller) || alive.Count - impostors > impostors) return true;

        // The sabotages and the tasks only (LogicGameFlowNormal.CheckEndCriteria without the ends by numbers).
        foreach (var system in ShipStatus.Instance.Systems.Values)
        {
            var critical = system.TryCast<ICriticalSabotage>();
            var lifeSupport = system.TryCast<LifeSuppSystemType>();
            if ((critical == null || critical.Countdown >= 0f) && (lifeSupport == null || lifeSupport.Countdown >= 0f)) continue;

            Info("[Lovers] Impostors' win by numbers stopped, sabotage won");
            GameManager.Instance!.RpcEndGame(GameOverReason.ImpostorsBySabotage, false);
            critical?.ClearSabotage();
            if (lifeSupport != null) lifeSupport.Countdown = 10000f;
            return false;
        }

        GameManager.Instance!.CheckEndGameViaTasks();
        return false;
    }
}
