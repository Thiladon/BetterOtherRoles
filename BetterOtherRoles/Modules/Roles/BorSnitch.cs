using System.Collections;
using System.Text;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Patches.Misc;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using Reactor.Utilities;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Snitch (BetterOtherRoles 1.7.1 Snitch, <see cref="SnitchRole"/>):
///     <list type="bullet">
///         <item>once a Snitch has <see cref="SnitchOptions.LeftTasksForReveal"/> tasks left or fewer, its targets (evil
///         players or killers, <see cref="SnitchOptions.Targets"/>) see "Snitch is alive: done/total" above the buttons,
///         "Snitch is dead!" until the next vote once it died (snitchUpdate);</item>
///         <item>once all its tasks are done, the living Snitch sees its living targets on its map, in grey (map mode,
///         MapBehaviourPatch), and gets at each meeting the role of each living target and the room where it was when
///         the meeting started (chat mode; the dead who see the other info get it too).</item>
///         <item>Town of Us: then, with <see cref="SnitchOptions.Arrows"/>, a red arrow to each living target out of the
///         meetings; with <see cref="SnitchOptions.RedNames"/>, the names of its targets in red.</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorSnitch
{
    // Neutral roles that do not kill (BOR Helpers.isKiller).
    private static readonly HashSet<string> NonKillingNeutrals = ["Jester", "Arsonist", "Vulture", "Lawyer", "Pursuer"];

    // Room of each player when the meeting started (BOR ShareRoom), 0 for none.
    private static readonly Dictionary<byte, byte> Rooms = [];

    // Snitches revealed to their targets; and the dead ones whose text goes at the next vote.
    private static readonly HashSet<byte> Revealed = [];
    private static readonly HashSet<byte> DeadSeen = [];

    // Map icons of the targets, by player id (children of the map, destroyed with it).
    private static readonly Dictionary<byte, SpriteRenderer> Icons = [];

    // Arrows of the local Snitch to its living targets, by player id (Arrows, Town of Us).
    private static readonly Dictionary<byte, BorArrow> Arrows = [];

    private static TextMeshPro? _text;

    // Whether the local Snitch had done all its tasks at the last update (name colors refreshed when it changes).
    private static bool _localDone;

    private static SnitchOptions Options => OptionGroupSingleton<SnitchOptions>.Instance;

    /// <summary>
    ///     Tells everyone the room of a player when the meeting starts.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="roomId">The room (SystemTypes), 0 for none.</param>
    [MethodRpc((uint)BorRpc.SnitchShareRoom, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcShareRoom(PlayerControl player, byte roomId)
    {
        if (player) Rooms[player.PlayerId] = roomId;
    }

    // Each client tells its room when a meeting starts, if there is a Snitch.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !PlayerControl.AllPlayerControls.ToArray().Any(x => x && x.Data != null && x.Data.Role is SnitchRole)) return;

        var tracker = HudManager.Instance ? HudManager.Instance.roomTracker : null;
        var room = tracker && tracker!.LastRoom ? (byte)tracker.LastRoom.RoomId : byte.MinValue;
        RpcShareRoom(local, room);
    }

    // The chat message of the Snitch, a little after the start of the meeting (the rooms are in).
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix()
    {
        if (Options.Mode.Value is SnitchMode.Map or SnitchMode.None) return;

        Coroutines.Start(CoChat());
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete))]
    [HarmonyPostfix]
    public static void VotingCompletePostfix()
    {
        Rooms.Clear();
        Revealed.ExceptWith(DeadSeen);
        DeadSeen.Clear();
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix(HudManager __instance)
    {
        UpdateLocalSnitch();

        PlayerControl? shown = null;
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null) continue;

            var id = player.PlayerId;
            if (!player.Data.IsDead && player.Data.Role is SnitchRole && IsRevealed(player))
                Revealed.Add(id);
            if (!Revealed.Contains(id)) continue;

            if (player.Data.IsDead && !MeetingHud.Instance) DeadSeen.Add(id);
            shown ??= player;
        }

        var local = PlayerControl.LocalPlayer;
        if (!shown || !local || local.Data == null || !IsTarget(local) || LobbyBehaviour.Instance)
        {
            if (_text) Object.Destroy(_text!.gameObject);
            _text = null;
            return;
        }

        if (!_text)
        {
            _text = Object.Instantiate(__instance.KillButton.cooldownTimerText, __instance.transform);
            _text.name = "BorSnitchText";
            _text.enableWordWrapping = false;
            _text.transform.localScale = Vector3.one * 0.75f;
            _text.transform.localPosition += new Vector3(0f, 1.8f, -69f);
            _text.gameObject.SetActive(true);
        }

        TasksLeft(shown!.Data, out var done, out var all);
        _text!.text = shown.Data.IsDead
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.Dead", "Snitch is dead!")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.Alive", "Snitch is alive: {0}/{1}").Replace("{0}", done.ToString(BetterOtherRolesPlugin.Culture)).Replace("{1}", all.ToString(BetterOtherRolesPlugin.Culture));
    }

    // The targets on the map of the living Snitch who did all its tasks (map mode).
    [HarmonyPatch(typeof(MapBehaviour), "FixedUpdate")]
    [HarmonyPostfix]
    public static void MapFixedUpdatePostfix(MapBehaviour __instance)
    {
        var shown = new HashSet<byte>();
        var local = PlayerControl.LocalPlayer;
        var sees = Options.Mode.Value is SnitchMode.Map or SnitchMode.ChatAndMap && local && local.Data != null && !local.Data.IsDead && local.Data.Role is SnitchRole &&
                   TasksLeft(local.Data, out _, out _) == 0 && !MeetingHud.Instance && ShipStatus.Instance && __instance.HerePoint;
        if (sees)
        {
            var mapScale = ShipStatus.Instance!.MapScale;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (!player || player.AmOwner || player.Data == null || player.Data.IsDead || player.Data.Disconnected || !IsTarget(player)) continue;

                var icon = Icon(__instance, player.PlayerId);
                var position = player.transform.position / mapScale;
                icon.transform.localPosition = new Vector3(position.x, position.y, -0.995f);
                PlayerMaterial.SetColors(6, icon);
                icon.gameObject.SetActive(true);
                shown.Add(player.PlayerId);
            }
        }

        foreach (var (id, icon) in Icons)
        {
            if (icon && !shown.Contains(id)) icon.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Rooms.Clear();
        Revealed.Clear();
        DeadSeen.Clear();
        Icons.Clear();
        ClearArrows();
        _localDone = false;
        if (_text) Object.Destroy(_text!.gameObject);
        _text = null;
    }

    /// <summary>
    ///     Gets whether the local player is a living Snitch who did all its tasks and sees this player's name in red
    ///     (<see cref="SnitchOptions.RedNames"/>, Town of Us; <see cref="NameColorPatches"/>).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it does.</returns>
    public static bool SeesInRed(PlayerControl player)
    {
        return Options.RedNames.Value && LocalSnitchDone() && !player.AmOwner && IsTarget(player);
    }

    // The living local Snitch who did all its tasks.
    private static bool LocalSnitchDone()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && !local.Data.IsDead && local.Data.Role is SnitchRole && TasksLeft(local.Data, out _, out var total) == 0 && total > 0;
    }

    // Name colors refreshed once the local Snitch did all its tasks (or is no longer a living Snitch); arrows to the
    // living targets out of the meetings.
    private static void UpdateLocalSnitch()
    {
        var done = LocalSnitchDone();
        if (done != _localDone)
        {
            Info($"[Snitch] Local Snitch {(done ? "did all its tasks" : "no longer sees its targets")}: red names {Options.RedNames.Value}, arrows {Options.Arrows.Value}");
            _localDone = done;
            if (Options.RedNames.Value) NameColorPatches.Refresh();
        }

        if (!done || !Options.Arrows.Value || MeetingHud.Instance || ExileController.Instance)
        {
            ClearArrows();
            return;
        }

        var seen = new HashSet<byte>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.AmOwner || player.Data == null || player.Data.IsDead || player.Data.Disconnected || !IsTarget(player)) continue;

            if (!Arrows.TryGetValue(player.PlayerId, out var arrow))
            {
                Info($"[Snitch] Arrow to {player.Data.PlayerName}");
                arrow = new BorArrow(Palette.ImpostorRed);
                Arrows[player.PlayerId] = arrow;
            }

            arrow.Update(player.transform.position);
            seen.Add(player.PlayerId);
        }

        foreach (var id in Arrows.Keys.Where(x => !seen.Contains(x)).ToList())
        {
            Arrows[id].Destroy();
            Arrows.Remove(id);
        }
    }

    private static void ClearArrows()
    {
        foreach (var arrow in Arrows.Values)
        {
            arrow.Destroy();
        }

        Arrows.Clear();
    }

    private static IEnumerator CoChat()
    {
        yield return new WaitForSeconds(0.4f);

        var local = PlayerControl.LocalPlayer;
        if (!MeetingHud.Instance || !HudManager.Instance || !local) yield break;

        foreach (var snitch in PlayerControl.AllPlayerControls)
        {
            if (!snitch || snitch.Data == null || snitch.Data.IsDead || snitch.Data.Role is not SnitchRole) continue;
            if (TasksLeft(snitch.Data, out _, out _) != 0 || (!snitch.AmOwner && !BorGhostInfo.SeesTasks)) continue;

            var text = new StringBuilder(MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.ChatTitle", "Bad alive roles in game:")).Append("\n\n");
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (!player || player.Data == null || player.Data.IsDead || !IsTarget(player) || !Rooms.TryGetValue(player.PlayerId, out var room)) continue;

                var role = player.Data.Role;
                var roleName = role is ICustomRole custom ? custom.RoleName : TranslationController.Instance.GetString(role.StringName);
                var roomName = room == byte.MinValue
                    ? MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.OpenFields", "open fields")
                    : TranslationController.Instance.GetString((SystemTypes)room);
                var line = MiraLocaleManager.Get("BetterOtherRoles.Role.Snitch.ChatLine", "- {0}, was last seen {1}")
                    .Replace("{0}", $"{NameColorPatches.GetRoleColor(role).ToTextColor()}{roleName}</color>").Replace("{1}", roomName);
                text.Append(line).Append('\n');
            }

            Info($"[Snitch] Meeting info of {snitch.Data.PlayerName}: {text}");
            HudManager.Instance.Chat.AddChat(snitch, text.ToString(), false);
        }
    }

    // BOR Helpers.isEvil / isKiller, from the role of the player: the role while alive, the dead targets see the text too.
    private static bool IsTarget(PlayerControl player)
    {
        var role = Patches.Roles.AliveRolePatches.GetRole(player);
        if (!role) return false;
        if (role!.IsImpostor) return true;
        if (role is not ICustomRole { Team: ModdedRoleTeams.Custom }) return false;

        return Options.Targets.Value == SnitchTargets.EvilPlayers || role is not IBorRole bor || !NonKillingNeutrals.Contains(bor.IdPart);
    }

    /// <summary>
    ///     Gets whether a Snitch of the game, alive or dead, has done all its tasks (BOR guesserCantGuessSnitchIfTaksDone).
    /// </summary>
    /// <returns>Whether one has.</returns>
    public static bool AnySnitchTasksDone()
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.Data == null || Patches.Roles.AliveRolePatches.GetRole(player) is not SnitchRole) continue;
            if (TasksLeft(player.Data, out _, out var total) == 0 && total > 0) return true;
        }

        return false;
    }

    /// <summary>
    ///     Gets whether a Snitch is revealed to its targets: <see cref="SnitchOptions.LeftTasksForReveal"/> tasks left or
    ///     fewer (at 0: once all its tasks are done), when its targets see "Snitch is alive".
    /// </summary>
    /// <param name="player">The Snitch.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsRevealed(PlayerControl? player) =>
        player && player!.Data != null && TasksLeft(player.Data, out _, out var total) <= Options.LeftTasksForRevealCount && total > 0;

    /// <summary>
    ///     Gets whether a player did all its tasks (the Snitch then sees its targets).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it did.</returns>
    public static bool AllTasksDone(PlayerControl? player) =>
        player && player!.Data != null && TasksLeft(player.Data, out _, out var total) == 0 && total > 0;

    private static int TasksLeft(NetworkedPlayerInfo data, out int done, out int total)
    {
        total = data.Tasks?.Count ?? 0;
        done = data.Tasks?.ToArray().Count(x => x.Complete) ?? 0;
        return total - done;
    }

    // Copy of the player icon of the map (same parent, layer and material), without collider.
    private static SpriteRenderer Icon(MapBehaviour map, byte playerId)
    {
        if (Icons.TryGetValue(playerId, out var icon) && icon) return icon;

        var herePoint = map.HerePoint;
        icon = Object.Instantiate(herePoint, herePoint.transform.parent);
        icon.name = $"BorSnitchMap{playerId}";
        foreach (var collider in icon.GetComponentsInChildren<Collider2D>(true))
        {
            Object.Destroy(collider);
        }

        Icons[playerId] = icon;
        return icon;
    }
}
