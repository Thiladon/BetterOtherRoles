using System.Reflection;
using BetterOtherRoles.Patches.Roles;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Mira;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.Events.Vanilla.Meeting.Voting;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Events.Vanilla.Usables;
using MiraAPI.Roles;

namespace BetterOtherRoles.Modules.Debug;

/// <summary>
///     Development Debug Log, for the tests in real lobbies (kept on the development branch, removed on main, with the
///     [Tag] logs marked "Development Debug Log"): the settings at the
///     start of each game (vanilla and BetterOtherRoles), the roles given and changed, the clicks on the mod buttons, the
///     kills, deaths and ejections, and the end of the game.
/// </summary>
public static class BorDebugLogs
{
    private static readonly PropertyInfo PluginManagerInstanceProperty = AccessTools.Property(typeof(MiraPluginManager), "Instance");
    private static readonly PropertyInfo RegisteredPluginsProperty = AccessTools.Property(typeof(MiraPluginManager), "RegisteredPlugins");

    [RegisterEvent]
    public static void IntroBeginHandler(IntroBeginEvent @event)
    {
        Info("[Options] ===== settings of the game =====");
        foreach (var (title, value) in Patches.Misc.RoleGuidePatches.SearchText.GetVanillaSettings())
        {
            Info($"[Options] Among Us > {title} = {value}");
        }

        var plugins = (MiraPluginInfo[])RegisteredPluginsProperty.GetValue(PluginManagerInstanceProperty.GetValue(null))!;
        foreach (var plugin in plugins.Where(x => x.MiraPlugin is BetterOtherRolesPlugin))
        {
            foreach (var role in plugin.Roles.Values.OfType<ICustomRole>().DistinctBy(x => x.GetType()))
            {
                Info($"[Options] Role {role.GetType().Name}: count {role.GetCount()}, chance {role.GetChance()}");
            }

            foreach (var group in plugin.OptionGroups)
            {
                foreach (var option in group.Children)
                {
                    Info($"[Options] {group.GroupName} > {option.Title} = {SafeValue(option)}");
                }
            }
        }
    }

    [RegisterEvent]
    public static void SetRoleHandler(SetRoleEvent @event)
    {
        if (@event.Player)
            Info($"[Roles] {@event.Player.Data.PlayerName} -> {@event.Role}");
    }

    [RegisterEvent]
    public static void ButtonClickHandler(MiraButtonClickEvent @event)
    {
        var button = @event.Button;
        var target = button.GetType().GetProperty("Target")?.GetValue(button);
        var targetName = target switch
        {
            PlayerControl player when player => player.Data.PlayerName,
            DeadBody body when body => $"body of {body.ParentId}",
            _ => "none",
        };
        Info($"[Button] {PlayerControl.LocalPlayer.Data.PlayerName} clicks {button.GetType().Name} (target {targetName}, timer {button.Timer:0.0})");
    }

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (!@event.Source || !@event.Target) return;

        Info($"[Kill] {@event.Source.Data.PlayerName} ({RoleName(@event.Source)}) killed {@event.Target.Data.PlayerName} ({RoleName(@event.Target)})");
    }

    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (@event.Player)
            Info($"[Death] {@event.Player.Data.PlayerName} ({RoleName(@event.Player)}): {@event.DeathReason}");
    }

    [RegisterEvent]
    public static void EjectionHandler(EjectionEvent @event)
    {
        var exiled = @event.ExileController?.initData?.networkedPlayer;
        Info($"[Eject] {(exiled ? $"{exiled!.PlayerName} ({RoleName(exiled.Object)})" : "nobody")}");
    }

    [RegisterEvent]
    public static void GameEndHandler(GameEndEvent @event)
    {
        var winners = string.Join(", ", EndGameResult.CachedWinners.ToArray().Select(x => x.PlayerName));
        Info($"[GameEnd] {EndGameResult.CachedGameOverReason}, winners: {winners}");
        LogCalls("end of the game");
    }

    // ===== Trace of every patch of BetterOtherRoles =====

    // Calls of each patch method, by "Class.Method".
    private static readonly Dictionary<string, int> Calls = [];

    /// <summary>
    ///     Adds a postfix to every patch method of BetterOtherRoles (prefixes, postfixes, finalizers): its first call is
    ///     logged, then only counted; the counts are logged at each meeting and at the end of the game. Shows which
    ///     changes of the game run (Better maps, names, vents, doors...), without a line at each frame.
    /// </summary>
    /// <param name="harmony">The Harmony instance of BetterOtherRoles.</param>
    public static void InstallTrace(Harmony harmony)
    {
        var count = new HarmonyMethod(AccessTools.Method(typeof(BorDebugLogs), nameof(CountCall)));
        var patchMethods = harmony.GetPatchedMethods()
            .Select(Harmony.GetPatchInfo)
            .Where(x => x != null)
            .SelectMany(x => x!.Prefixes.Concat(x.Postfixes).Concat(x.Finalizers))
            .Where(x => x.owner == harmony.Id && x.PatchMethod.DeclaringType?.DeclaringType != typeof(BorDebugLogs))
            .Select(x => x.PatchMethod)
            .Distinct()
            .ToList();

        var traced = 0;
        foreach (var method in patchMethods)
        {
            try
            {
                harmony.Patch(method, postfix: count);
                traced++;
            }
            catch (Exception e)
            {
                Warning($"[Trace] not traced: {method.DeclaringType?.Name}.{method.Name}: {e.Message}");
            }
        }

        Info($"[Trace] {traced} of {patchMethods.Count} patch methods traced");
    }

    public static void CountCall(MethodBase __originalMethod)
    {
        var key = $"{__originalMethod.DeclaringType?.FullName?.Replace("BetterOtherRoles.", string.Empty)}.{__originalMethod.Name}";
        if (Calls.TryGetValue(key, out var calls))
        {
            Calls[key] = calls + 1;
            return;
        }

        Calls[key] = 1;
        Info($"[Trace] first call: {key}");
    }

    private static void LogCalls(string when)
    {
        Info($"[Trace] ===== calls of the patches ({when}) =====");
        foreach (var (key, calls) in Calls.OrderBy(x => x.Key))
        {
            Info($"[Trace] {key}: {calls}");
        }
    }

    // ===== Lobby =====

    [RegisterEvent]
    public static void PlayerJoinHandler(PlayerJoinEvent @event) =>
        Info($"[Lobby] {@event.ClientData?.PlayerName} joined (client {@event.ClientData?.Id}, host {AmongUsClient.Instance.HostId})");

    [RegisterEvent]
    public static void PlayerLeaveHandler(PlayerLeaveEvent @event) =>
        Info($"[Lobby] {@event.ClientData?.PlayerName} left: {@event.Reason}");

    // ===== Meetings =====

    [RegisterEvent]
    public static void ReportBodyHandler(ReportBodyEvent @event) =>
        Info($"[Meeting] {(@event.Reporter ? @event.Reporter.Data.PlayerName : "?")} reports {(@event.Target ? "the body of " + @event.Target!.PlayerName : "an emergency")}");

    [RegisterEvent]
    public static void StartMeetingHandler(StartMeetingEvent @event)
    {
        Info($"[Meeting] start, round {Summary.BorGameHistory.CurrentRound}");
        LogCalls("meeting");
    }

    [RegisterEvent]
    public static void HandleVoteHandler(HandleVoteEvent @event) =>
        Info($"[Vote] {(@event.Player ? @event.Player.Data.PlayerName : "?")} -> {(@event.TargetPlayerInfo ? @event.TargetPlayerInfo.PlayerName : $"skip ({@event.TargetId})")}");

    [RegisterEvent]
    public static void EndMeetingHandler(EndMeetingEvent @event) => Info("[Meeting] end");

    // ===== Map: vents, systems (sabotages, doors...), tasks (alive and ghosts) =====

    [RegisterEvent]
    public static void EnterVentHandler(EnterVentEvent @event) =>
        Info($"[Vent] {(@event.Player ? @event.Player.Data.PlayerName : "?")} enters vent {(@event.Vent ? @event.Vent!.Id : -1)}");

    [RegisterEvent]
    public static void ExitVentHandler(ExitVentEvent @event) =>
        Info($"[Vent] {(@event.Player ? @event.Player.Data.PlayerName : "?")} exits vent {(@event.Vent ? @event.Vent!.Id : -1)}");

    [RegisterEvent]
    public static void UpdateSystemHandler(MiraAPI.Events.Vanilla.Map.UpdateSystemEvent @event) =>
        Info($"[System] {@event.SystemType} by {(@event.Player ? @event.Player.Data.PlayerName : "?")}, amount {@event.Amount}");

    [RegisterEvent]
    public static void CloseDoorsHandler(MiraAPI.Events.Vanilla.Map.CloseDoorsEvent @event) => Info($"[Doors] {@event.Room} closed");

    [RegisterEvent]
    public static void CompleteTaskHandler(CompleteTaskEvent @event)
    {
        if (!@event.Player || !@event.Task) return;

        var data = GameData.Instance;
        Info($"[Task] {@event.Player.Data.PlayerName} ({RoleName(@event.Player)}, {(@event.Player.Data.IsDead ? "ghost" : "alive")}) completed {@event.Task.TaskType}; " +
             $"crew {(data ? $"{data!.CompletedTasks}/{data.TotalTasks}" : "?")}");
    }

    // ===== Harmony patches on the game: lobby settings, chat, ghosts =====

    [HarmonyPatch]
    public static class GamePatches
    {
        // Settings changed by the host (vanilla and MiraAPI options use the same rows).
        [HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Increase))]
        [HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Decrease))]
        [HarmonyPostfix]
        public static void NumberPostfix(NumberOption __instance) =>
            Info($"[Setting] {__instance.TitleText?.text} = {__instance.ValueText?.text}");

        [HarmonyPatch(typeof(StringOption), nameof(StringOption.Increase))]
        [HarmonyPatch(typeof(StringOption), nameof(StringOption.Decrease))]
        [HarmonyPostfix]
        public static void StringPostfix(StringOption __instance) =>
            Info($"[Setting] {__instance.TitleText?.text} = {__instance.ValueText?.text}");

        [HarmonyPatch(typeof(ToggleOption), nameof(ToggleOption.Toggle))]
        [HarmonyPostfix]
        public static void TogglePostfix(ToggleOption __instance) =>
            Info($"[Setting] {__instance.TitleText?.text} = {(__instance.CheckMark ? __instance.CheckMark.enabled.ToString() : "?")}");

        [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.IncreaseCount))]
        [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.DecreaseCount))]
        [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.IncreaseChance))]
        [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.DecreaseChance))]
        [HarmonyPostfix]
        public static void RolePostfix(RoleOptionSetting __instance) =>
            Info($"[Setting] role {__instance.titleText?.text}: count {__instance.roleMaxCount}, chance {__instance.roleChance}");

        // Chat and commands typed by the local player (before the commands of BetterOtherRoles).
        [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First + 10)]
        public static void SendChatPrefix(ChatController __instance) => Info($"[Chat] typed: {__instance.freeChatField.Text}");

        [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
        [HarmonyPostfix]
        public static void AddChatPostfix(PlayerControl sourcePlayer, string chatText) =>
            Info($"[Chat] {(sourcePlayer ? sourcePlayer.Data.PlayerName : "?")}: {chatText}");

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
        [HarmonyPostfix]
        public static void BeginGamePostfix() => Info("[Lobby] the host starts the game");

        // Ghosts: haunt target.
        [HarmonyPatch(typeof(HauntMenuMinigame), "SetHauntTarget")]
        [HarmonyPostfix]
        public static void SetHauntTargetPostfix(PlayerControl target) =>
            Info($"[Ghost] haunts {(target ? target.Data.PlayerName : "nobody")}");

        // Presets of BetterOtherRoles.
        [HarmonyPatch(typeof(Presets.BorPresets), nameof(Presets.BorPresets.SetActive))]
        [HarmonyPatch(typeof(Presets.BorPresets), nameof(Presets.BorPresets.Save))]
        [HarmonyPatch(typeof(Presets.BorPresets), nameof(Presets.BorPresets.Delete))]
        [HarmonyPostfix]
        public static void PresetPostfix(MethodBase __originalMethod, string name) => Info($"[Preset] {__originalMethod.Name} {name}");

        [HarmonyPatch(typeof(Presets.BorPresets), nameof(Presets.BorPresets.Import))]
        [HarmonyPostfix]
        public static void PresetImportPostfix(string name) => Info($"[Preset] Import {name}");

        [HarmonyPatch(typeof(Lobby.BorKick), nameof(Lobby.BorKick.Kick))]
        [HarmonyPostfix]
        public static void KickPostfix(PlayerControl player, string reasonKey) =>
            Info($"[Lobby] kick {(player ? player.Data.PlayerName : "?")}: {reasonKey}");
    }

    // The role while alive.
    private static string RoleName(PlayerControl? player)
    {
        var role = player ? AliveRolePatches.GetRole(player!) : null;
        return role ? role!.Role.ToString() : "?";
    }

    private static string SafeValue(MiraAPI.GameOptions.IModdedOption option)
    {
        try
        {
            return option.GetDisplayValue();
        }
        catch (Exception)
        {
            return "?";
        }
    }
}
