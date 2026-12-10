using System.Text;
using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Trapper (BetterOtherRoles 1.7.1 Trapper and Trap, <see cref="TrapperRole"/>):
///     <list type="bullet">
///         <item>a trap, seen by its Trapper and the dead, works 5 s after being placed; a player stepping in it is held
///         for <see cref="TrapperOptions.TrapDuration"/>, sees it, and the Trapper gets a blue arrow to it and the
///         player on its map (grey if anonymous);</item>
///         <item>once a trap caught <see cref="TrapperOptions.TriggersToReveal"/> players, the next meeting gives the
///         trap logs in the chat (role, good or evil, or name of each, in a random order) to the living Trapper and the
///         dead who see the other info, and the trap goes;</item>
///         <item>one charge per trap, <see cref="TrapperOptions.InitialCharges"/> at the start, one more every few tasks,
///         up to <see cref="TrapperOptions.MaxCharges"/> at once (a charge earned at the max is lost).</item>
///     </list>
/// </summary>
[HarmonyPatch]
public static class BorTrapper
{
    private const float ArmDelay = 5f;

    private static readonly Random Rng = new();
    private static readonly List<Trap> Traps = [];

    // Trapped players, with their trap (BOR trapPlayerIdMap / playersOnMap).
    private static readonly Dictionary<byte, Trap> Trapped = [];

    // Map icons of the trapped players (children of the map, destroyed with it).
    private static readonly Dictionary<byte, SpriteRenderer> Icons = [];

    private static int _nextId;
    private static int _rechargeAt;

    private static TrapperOptions Options => OptionGroupSingleton<TrapperOptions>.Instance;

    /// <summary>
    ///     Gets the trap charges of the local Trapper.
    /// </summary>
    public static int Charges { get; private set; }

    /// <summary>
    ///     Places a trap where the Trapper stands.
    /// </summary>
    /// <param name="trapper">The Trapper.</param>
    /// <param name="position">Where.</param>
    [MethodRpc((uint)BorRpc.TrapperSetTrap, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSetTrap(PlayerControl trapper, Vector2 position)
    {
        Info($"[Trapper] Trap RPC at {position} from {(trapper && trapper.Data != null ? trapper.Data.PlayerName : "?")}");
        if (!trapper) return;

        if (trapper.AmOwner) Charges--;
        var trap = new Trap(++_nextId, trapper.PlayerId, position, (int)Options.TriggersToReveal.Value);
        Traps.Add(trap);
        Coroutines.Start(CoArm(trap));
    }

    /// <summary>
    ///     A player stepped in a trap.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="trapId">The trap.</param>
    [MethodRpc((uint)BorRpc.TrapperTriggerTrap, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcTriggerTrap(PlayerControl player, int trapId)
    {
        var trap = Traps.Find(x => x.Id == trapId);
        Info($"[Trapper] {(player && player.Data != null ? player.Data.PlayerName : "?")} trapped by trap {trapId} (found {trap != null})");
        if (!player || trap == null) return;

        var local = PlayerControl.LocalPlayer;
        var localIsOwner = local && local.PlayerId == trap.OwnerId;
        Trapped[player.PlayerId] = trap;
        trap.UsedCount++;
        if (player.AmOwner || localIsOwner)
        {
            trap.Show(true);
            BorSounds.Play("trapperTrap");
        }

        player.moveable = false;
        player.NetTransform.Halt();
        if (localIsOwner) trap.ShowArrow(true);
        trap.TrappedPlayers.Add(player.PlayerId);
        if (trap.UsedCount >= trap.NeededCount) trap.Revealed = true;
        Coroutines.Start(CoRelease(player, trap));
        trap.Triggerable = true;
    }

    // The trap logs of the full traps, then they go (BOR MeetingPatch, Trap.clearRevealedTraps).
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix()
    {
        Trapped.Clear();
        var revealed = Traps.Where(x => x.Revealed).ToList();
        if (revealed.Count == 0 || !HudManager.InstanceExists) return;

        foreach (var group in revealed.GroupBy(x => x.OwnerId))
        {
            var data = GameData.Instance.GetPlayerById(group.Key);
            var trapper = data ? data!.Object : null;
            if (!trapper || data!.IsDead || (!trapper!.AmOwner && !BorGhostInfo.SeesTasks)) continue;

            HudManager.Instance.Chat.AddChat(trapper, MiraLocaleManager.Get("BetterOtherRoles.Role.Trapper.Logs", "Trap Logs:"), false);
            foreach (var trap in group)
            {
                var text = new StringBuilder(MiraLocaleManager.Get("BetterOtherRoles.Role.Trapper.TrapTitle", "Trap {0}:").Replace("{0}", trap.Id.ToString(BetterOtherRolesPlugin.Culture))).Append('\n');
                foreach (var id in trap.TrappedPlayers.OrderBy(_ => Rng.Next()))
                {
                    text.Append(Describe(id)).Append('\n');
                }

                HudManager.Instance.Chat.AddChat(trapper, text.ToString(), false);
            }
        }

        foreach (var trap in revealed)
        {
            trap.Destroy();
            Traps.Remove(trap);
        }
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || Traps.Count == 0 || MeetingHud.Instance) return;

        foreach (var trap in Traps)
        {
            trap.UpdateArrow();
            if (local.Data.IsDead && local.PlayerId != trap.OwnerId) trap.Show(true);
        }

        UpdateRecharge(local);
        if (local.Data.IsDead || local.inVent || !local.CanMove || Trapped.ContainsKey(local.PlayerId)) return;

        var vent = ShipStatus.Instance && ShipStatus.Instance.AllVents.Count > 0 ? ShipStatus.Instance.AllVents[0] : null;
        if (!vent) return;

        var reach = vent!.UsableDistance / 2f;
        var position = local.GetTruePosition();
        Trap? target = null;
        var closest = float.MaxValue;
        foreach (var trap in Traps)
        {
            if (trap.Revealed || !trap.Triggerable || trap.OwnerId == local.PlayerId || trap.TrappedPlayers.Contains(local.PlayerId)) continue;

            var distance = Vector2.Distance(trap.Position, position);
            if (distance > reach || distance >= closest) continue;

            closest = distance;
            target = trap;
        }

        if (target != null) RpcTriggerTrap(local, target.Id);
    }

    // The trapped players on the map of their Trapper, at the trap (BOR MapBehaviourPatch).
    [HarmonyPatch(typeof(MapBehaviour), "FixedUpdate")]
    [HarmonyPostfix]
    public static void MapFixedUpdatePostfix(MapBehaviour __instance)
    {
        var shown = new HashSet<byte>();
        var local = PlayerControl.LocalPlayer;
        if (local && ShipStatus.Instance && __instance.HerePoint && !MeetingHud.Instance)
        {
            foreach (var (id, trap) in Trapped)
            {
                if (trap.OwnerId != local.PlayerId) continue;

                var data = GameData.Instance.GetPlayerById(id);
                if (!data) continue;

                var icon = Icon(__instance, id);
                var position = (Vector3)trap.Position / ShipStatus.Instance.MapScale;
                icon.transform.localPosition = new Vector3(position.x, position.y, -0.995f);
                PlayerMaterial.SetColors(Options.AnonymousMap.Value ? 6 : data!.DefaultOutfit.ColorId, icon);
                icon.gameObject.SetActive(true);
                shown.Add(id);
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
        foreach (var trap in Traps)
        {
            trap.Destroy();
        }

        Traps.Clear();
        Trapped.Clear();
        Icons.Clear();
        _nextId = 0;
        Charges = Options.InitialChargeCount;
        _rechargeAt = Mathf.Max(1, (int)Options.RechargeTasks.Value);
    }

    /// <summary>
    ///     State of the local Trapper given to the new one by a shift (<see cref="Modifiers.BorShiftState"/>): charges,
    ///     tasks left before the next charge. The traps already set stay.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <returns>The state.</returns>
    public static int[] SaveShiftState(PlayerControl local) => [Charges, _rechargeAt - Modifiers.BorShiftState.TasksDone(local)];

    /// <summary>
    ///     Takes the state of the former Trapper after a shift; the next charge counts on the tasks of the new one.
    /// </summary>
    /// <param name="local">The local player.</param>
    /// <param name="values">The state from <see cref="SaveShiftState"/>.</param>
    public static void LoadShiftState(PlayerControl local, int[] values)
    {
        Charges = values[0];
        _rechargeAt = Modifiers.BorShiftState.TasksDone(local) + Mathf.Max(1, values[1]);
        Info($"[Trapper] State after the shift: {Charges} charge(s), next at {_rechargeAt}"); // Development Debug Log
    }

    // A charge more every few tasks done, up to the most (BOR trapperUpdate).
    private static void UpdateRecharge(PlayerControl local)
    {
        if (local.Data.IsDead || local.Data.Role is not TrapperRole || local.Data.Tasks == null) return;

        var done = local.Data.Tasks.ToArray().Count(x => x.Complete);
        while (done >= _rechargeAt)
        {
            _rechargeAt += Mathf.Max(1, (int)Options.RechargeTasks.Value);
            if (Charges >= (int)Options.MaxCharges.Value)
            {
                Info($"[Trapper] {done} tasks done: charge lost, already {Charges} (max {Options.MaxCharges.Value}), next at {_rechargeAt}"); // Development Debug Log
                continue;
            }

            Charges++;
            Info($"[Trapper] {done} tasks done: {Charges} charge(s), next at {_rechargeAt}"); // Development Debug Log
        }
    }

    // A line of the trap logs: the role, good or evil, or the name.
    private static string Describe(byte id)
    {
        var data = GameData.Instance.GetPlayerById(id);
        if (!data || !data!.Object) return "?";

        var role = AliveRolePatches.GetRole(data.Object) ?? data.Role;
        switch (Options.InfoType.Value)
        {
            case TrapperInfo.Role:
                var name = role is ICustomRole custom ? custom.RoleName : TranslationController.Instance.GetString(role.StringName);
                return $"{Patches.Misc.NameColorPatches.GetRoleColor(role).ToTextColor()}{name}</color>";
            case TrapperInfo.GoodEvil:
                return role.IsImpostor || role is ICustomRole { Team: ModdedRoleTeams.Custom }
                    ? MiraLocaleManager.Get("BetterOtherRoles.Role.Trapper.Evil", "Evil Role")
                    : MiraLocaleManager.Get("BetterOtherRoles.Role.Trapper.Good", "Good Role");
            default:
                return data.PlayerName;
        }
    }

    private static System.Collections.IEnumerator CoArm(Trap trap)
    {
        yield return new WaitForSeconds(ArmDelay);

        trap.Triggerable = true;
        trap.SetAlpha(1f);
    }

    private static System.Collections.IEnumerator CoRelease(PlayerControl player, Trap trap)
    {
        yield return new WaitForSeconds(Options.TrapDuration.Value);

        if (player) player.moveable = true;
        if (player) Trapped.Remove(player.PlayerId);
        trap.ShowArrow(false);
    }

    private static SpriteRenderer Icon(MapBehaviour map, byte playerId)
    {
        if (Icons.TryGetValue(playerId, out var icon) && icon) return icon;

        var herePoint = map.HerePoint;
        icon = Object.Instantiate(herePoint, herePoint.transform.parent);
        icon.name = $"BorTrapperMap{playerId}";
        foreach (var collider in icon.GetComponentsInChildren<Collider2D>(true))
        {
            Object.Destroy(collider);
        }

        Icons[playerId] = icon;
        return icon;
    }

    // A trap on the ground (BOR Trap): seen by its Trapper (half transparent until it works) and the dead.
    private sealed class Trap
    {
        private readonly GameObject _object;
        private readonly SpriteRenderer _renderer;
        private BorArrow? _arrow;

        public Trap(int id, byte ownerId, Vector2 position, int neededCount)
        {
            Id = id;
            OwnerId = ownerId;
            Position = position;
            NeededCount = neededCount;
            _object = new GameObject("BorTrap") { layer = 11 };
            _object.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.001f);
            _renderer = _object.AddComponent<SpriteRenderer>();
            _renderer.sprite = BorAssets.TrapperTrap.LoadAsset();
            BorSpriteUtils.KeepLoaded(_renderer.sprite);
            SetAlpha(0.5f);
            Show(PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.PlayerId == ownerId);
        }

        public int Id { get; }

        public byte OwnerId { get; }

        public Vector2 Position { get; }

        public int NeededCount { get; }

        public int UsedCount { get; set; }

        public bool Revealed { get; set; }

        public bool Triggerable { get; set; }

        public List<byte> TrappedPlayers { get; } = [];

        public void Show(bool shown)
        {
            if (_object && _object.activeSelf != shown) _object.SetActive(shown);
        }

        public void SetAlpha(float alpha)
        {
            if (_renderer) _renderer.color = new Color(1f, 1f, 1f, alpha);
        }

        public void ShowArrow(bool shown)
        {
            if (!shown)
            {
                _arrow?.Destroy();
                _arrow = null;
                return;
            }

            _arrow ??= new BorArrow(Color.blue);
        }

        public void UpdateArrow() => _arrow?.Update(_object ? _object.transform.position : (Vector3)Position);

        public void Destroy()
        {
            _arrow?.Destroy();
            _arrow = null;
            if (_object) Object.Destroy(_object);
        }
    }
}
