using BetterOtherRoles.Assets;
using BetterOtherRoles.Buttons.Impostor;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Bomber (BetterOtherRoles 1.7.1 Bomber and Bomb, <see cref="BomberRole"/>): the bombs planted, on every client.
///     A bomb is seen by its Bomber (and the impostors, <see cref="BomberOptions.ImpostorsSeeBomb"/>) only until it is
///     active (<see cref="BomberOptions.ActiveAfter"/>); then everyone sees it and hears its fuse around it
///     (<see cref="BomberOptions.HearRange"/>) while it counts down (<see cref="BomberOptions.DestructionTime"/>). A player
///     within a unit of an active bomb can defuse it. When it explodes, the host kills the players in the radius
///     (<see cref="BomberOptions.DestructionRange"/>), even when the Bomber died or left; the shielded ones survive with
///     the shield animation; the screen shakes for those who hear it. A meeting removes the bombs.
/// </summary>
[HarmonyPatch]
public static class BorBomber
{
    // Distance to defuse a bomb (BetterOtherRoles 1.7.1 Bomb.update).
    private const float DefuseDistance = 1f;

    // Turn of the disc of the bomb, in degrees per second (BetterOtherRoles 1.7.1: 1 degree per frame).
    private const float SpinSpeed = 60f;

    // Pixels per unit of the disc sprite once resized to the hearing range (BetterOtherRoles 1.7.1: 110 / range).
    private const float DiscReference = 110f;

    // Bombs by Bomber player id (one each).
    private static readonly Dictionary<byte, Bomb> Bombs = [];

    private static Sprite? _bombSprite;
    private static Sprite? _discSprite;

    private sealed class Bomb
    {
        public byte BomberId;
        public Vector2 Position;
        public GameObject Root = null!;
        public GameObject Disc = null!;
        public SpriteRenderer DiscRenderer = null!;
        public float Elapsed;
        public bool Active;
        public float ActiveAfter;
        public float DestructionTime;
        public float Range;
        public float Hear;
        public AudioSource? Fuse;
    }

    /// <summary>
    ///     Gets whether a Bomber has a bomb planted (not yet exploded nor defused).
    /// </summary>
    /// <param name="bomber">The Bomber.</param>
    /// <returns>Whether its bomb is there.</returns>
    public static bool IsPlanted(PlayerControl? bomber) => bomber && Bombs.ContainsKey(bomber!.PlayerId);

    /// <summary>
    ///     Gets the Bomber of the active bomb the local player can defuse (within a unit), or null.
    /// </summary>
    /// <returns>The player id of the Bomber, or null.</returns>
    public static byte? DefusableBomb()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || BorSpectators.IsSpectator(local.Data)) return null;
        if (MeetingHud.Instance) return null;

        byte? found = null;
        var best = DefuseDistance;
        foreach (var bomb in Bombs.Values)
        {
            if (!bomb.Active) continue;

            var distance = Vector2.Distance(local.GetTruePosition(), bomb.Position);
            if (distance > best) continue;

            best = distance;
            found = bomb.BomberId;
        }

        return found;
    }

    /// <summary>
    ///     Sends to everyone that a Bomber plants a bomb.
    /// </summary>
    /// <param name="bomber">The Bomber.</param>
    /// <param name="position">Where the bomb is put.</param>
    [MethodRpc((uint)BorRpc.BomberPlant, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcPlant(PlayerControl bomber, Vector2 position)
    {
        var isBomber = bomber && bomber.Data != null && bomber.Data.Role is BomberRole;
        Info($"[Bomber] Plant RPC received from {(bomber && bomber.Data != null ? bomber.Data.PlayerName : "?")} at {position} (is Bomber: {isBomber}, dead: {bomber && bomber.Data != null && bomber.Data.IsDead})");
        if (!isBomber || bomber.Data!.IsDead) return;

        if (Bombs.TryGetValue(bomber.PlayerId, out var old))
        {
            Info("[Bomber] A bomb of this Bomber was still there: removed");
            Remove(old);
        }

        var options = OptionGroupSingleton<BomberOptions>.Instance;
        var bomb = new Bomb
        {
            BomberId = bomber.PlayerId,
            Position = position,
            ActiveAfter = options.ActiveAfter.Value,
            DestructionTime = options.DestructionTime.Value,
            Range = options.DestructionRange.Value / 10f,
            Hear = options.HearRange.Value / 10f,
        };
        Create(bomb, SeesAtPlant(bomber));
        Bombs[bomber.PlayerId] = bomb;
        Info($"[Bomber] Bomb planted by {bomber.Data.PlayerName}: active after {bomb.ActiveAfter}, explodes {bomb.DestructionTime} later, range {bomb.Range}, hearing {bomb.Hear}");
    }

    /// <summary>
    ///     Sends to everyone that a player defused the bomb of a Bomber.
    /// </summary>
    /// <param name="defuser">The player who defuses it.</param>
    /// <param name="bomberId">The Bomber of the bomb.</param>
    [MethodRpc((uint)BorRpc.BomberDefuse, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcDefuse(PlayerControl defuser, byte bomberId)
    {
        Info($"[Bomber] Defuse RPC received from {(defuser && defuser.Data != null ? defuser.Data.PlayerName : "?")} for the bomb of {bomberId} (bomb there: {Bombs.ContainsKey(bomberId)})");
        if (!Bombs.TryGetValue(bomberId, out var bomb)) return;

        PlayAt("bombDefused", bomb.Position, bomb.Hear);

        // BetterOtherRoles 1.7.1: the Bomber can plant again after the cooldown (Remove).
        Remove(bomb);
    }

    // Start of a game, on every client.
    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        Info($"[Bomber] Game start: {Bombs.Count} bombs removed");
        ClearAll();
    }

    // A meeting starts, on every client: the bombs are gone (BetterOtherRoles 1.7.1).
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        Info($"[Bomber] Meeting starts: {Bombs.Count} bombs removed");
        ClearAll();
    }

    // Time of the bombs: they become active, turn, then explode.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (Bombs.Count == 0) return;

        if (MeetingHud.Instance || !ShipStatus.Instance)
        {
            Info("[Bomber] Meeting or no ship: bombs removed");
            ClearAll();
            return;
        }

        foreach (var bomb in Bombs.Values.ToList())
        {
            Tick(bomb);
        }
    }

    private static void Tick(Bomb bomb)
    {
        bomb.Elapsed += Time.deltaTime;
        if (!bomb.Root)
        {
            Remove(bomb);
            return;
        }

        if (!bomb.Active)
        {
            if (bomb.Elapsed < bomb.ActiveAfter) return;

            bomb.Active = true;
            bomb.Root.SetActive(true);
            bomb.Disc.SetActive(true);
            bomb.Fuse = BorSounds.PlaySource("bombFuseBurning", true, 0f);
            Info($"[Bomber] Bomb of {bomb.BomberId} is active");
        }

        var progress = Mathf.Clamp01((bomb.Elapsed - bomb.ActiveAfter) / bomb.DestructionTime);
        bomb.DiscRenderer.color = (progress * Color.red) + ((1f - progress) * Color.white);
        bomb.Disc.transform.Rotate(Vector3.forward * SpinSpeed * Time.deltaTime);

        if (bomb.Fuse)
            bomb.Fuse!.volume = VolumeAt(bomb.Position, bomb.Hear);

        if (progress >= 1f)
            Explode(bomb);
    }

    // The local player sees the bomb as soon as it is planted: its Bomber, and the other impostors with the option.
    private static bool SeesAtPlant(PlayerControl bomber)
    {
        if (bomber.AmOwner) return true;

        var local = PlayerControl.LocalPlayer;
        return OptionGroupSingleton<BomberOptions>.Instance.ImpostorsSeeBomb.Value && local && local.Data != null && local.Data.Role && local.Data.Role.IsImpostor;
    }

    // On every client: the sound (BOR), the screen shakes around it, the shields show; the host kills.
    private static void Explode(Bomb bomb)
    {
        Info($"[Bomber] Bomb of {bomb.BomberId} explodes at {bomb.Position}");
        var bomber = GameData.Instance ? GameData.Instance.GetPlayerById(bomb.BomberId)?.Object : null;
        var inRange = PlayersInRange(bomb);
        foreach (var player in inRange.Where(x => IsShielded(x, inRange)))
        {
            // The attacker of the Medic's flash RPC (the Bomber, or the player when it left) gets the animation from it.
            var attacker = bomber ? bomber! : player;
            if (BorMedic.IsShielded(player) && attacker.AmOwner) continue;

            BorShieldEffects.PlayFailedKill(player);
        }

        if (AmongUsClient.Instance.AmHost)
            KillAround(bomber, inRange);

        PlayAt("bombExplosion", bomb.Position, bomb.Hear);
        Shake(bomb);
        Remove(bomb);
    }

    // The living players in the radius, with the positions of this client.
    private static List<PlayerControl> PlayersInRange(Bomb bomb)
    {
        var players = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls.ToArray())
        {
            if (!player || player.Data == null || player.Data.IsDead || player.Data.Disconnected) continue;
            if (BorSpectators.IsSpectator(player.Data)) continue;

            var distance = Vector2.Distance(player.transform.position, bomb.Position);
            Info($"[Bomber] {player.Data.PlayerName} is {distance:0.##} from the bomb (range {bomb.Range})");
            if (distance < bomb.Range) players.Add(player);
        }

        return players;
    }

    // Whether a player in the radius survives the explosion: the first death shield, or the shield of a Medic who is
    // not in the radius too (a Medic dying in the explosion takes its shield with it).
    private static bool IsShielded(PlayerControl player, List<PlayerControl> inRange)
    {
        if (player.HasModifier<FirstKillShieldModifier>() || Modifiers.BorMini.IsYoung(player)) return true;

        // By id: two Il2Cpp wrappers of the same player are not equal.
        var medic = BorMedic.GetMedic(player);
        return medic != null && inRange.All(x => x.PlayerId != medic.PlayerId);
    }

    // The host kills, with the positions it sees, so the bomb kills even when its Bomber died or left (BOR: each client
    // checked itself); the Bomber dies too in the radius. No kill animation. The killer is the Bomber, or each victim
    // when it left the game. The victims are chosen first, then all killed at once, through the shields: a shielded
    // player survives (the Medic gets the flash), unless their Medic is in the radius too.
    private static void KillAround(PlayerControl? bomber, List<PlayerControl> players)
    {
        var victims = new List<PlayerControl>();
        foreach (var player in players)
        {
            if (!IsShielded(player, players))
            {
                victims.Add(player);
                continue;
            }

            Info($"[Bomber] {player.Data.PlayerName} is shielded: not killed by the bomb (Medic {BorMedic.IsShielded(player)})");
            if (BorMedic.IsShielded(player)) BorMedic.RpcAttempt(bomber ? bomber! : player, player.PlayerId);
        }

        // Outside meetings only (the check of RpcAdvancedCustomMurder, not done by the confirmation).
        if (MeetingHud.Instance || ExileController.Instance)
        {
            Info($"[Bomber] Meeting or ejection open: {victims.Count} victims not killed");
            return;
        }

        foreach (var player in victims)
        {
            var killer = bomber ? bomber! : player;
            Info($"[Bomber] {player.Data.PlayerName} is killed by the bomb (killer {killer.Data.PlayerName}, Medic shield {BorMedic.IsShielded(player)})");

            // The host confirms the kill itself: from RpcAdvancedCustomMurder handled on the host, MiraAPI's
            // confirmation was done on the host only, not sent (no body for the others, 07/12).
            PlayerControl.LocalPlayer.RpcConfirmAdvancedCustomMurder(killer, player, isIndirect: false, ignoreDefense: true, MurderResultFlags.Succeeded,
                resetKillTimer: false, createDeadBody: true, teleportMurderer: false, showKillAnim: false, playKillSound: false);
        }
    }

    // The screen shakes for the players who hear the explosion (TOU-Mira 1.7.9, with the game setting).
    private static void Shake(Bomb bomb)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !HudManager.InstanceExists || !HudManager.Instance.PlayerCam) return;

        var distance = Vector2.Distance(local.GetTruePosition(), bomb.Position);
        Info($"[Bomber] Local player {distance:0.##} from the explosion (hearing {bomb.Hear}): shakes {distance < bomb.Hear}");
        if (distance < bomb.Hear)
            HudManager.Instance.PlayerCam.ShakeScreen(0.4f, 1.5f);
    }

    private static void Create(Bomb bomb, bool seenByBomber)
    {
        if (!_bombSprite)
        {
            _bombSprite = BorAssets.Bomb.LoadAsset();
            BorSpriteUtils.KeepLoaded(_bombSprite);
        }

        if (!_discSprite)
        {
            _discSprite = BorAssets.BombBackground.LoadAsset();
            BorSpriteUtils.KeepLoaded(_discSprite);
        }

        // Just behind the players (BetterOtherRoles 1.7.1).
        var position = new Vector3(bomb.Position.x, bomb.Position.y, (bomb.Position.y / 1000f) + 0.001f);
        bomb.Root = new GameObject("Bomb") { layer = 11 };
        bomb.Root.transform.position = position;
        bomb.Root.AddComponent<SpriteRenderer>().sprite = _bombSprite;

        bomb.Disc = new GameObject("Background") { layer = 11 };
        bomb.Disc.transform.SetParent(bomb.Root.transform);
        bomb.Disc.transform.position = position;
        bomb.Disc.transform.localScale = Vector3.one * (bomb.Hear * 100f / DiscReference);
        bomb.DiscRenderer = bomb.Disc.AddComponent<SpriteRenderer>();
        bomb.DiscRenderer.sprite = _discSprite;
        bomb.DiscRenderer.color = Color.white;

        // Hidden until active, except for the Bomber.
        bomb.Root.SetActive(seenByBomber);
        bomb.Disc.SetActive(false);
    }

    private static void Remove(Bomb bomb)
    {
        Bombs.Remove(bomb.BomberId);
        if (bomb.Fuse)
            BorSounds.Stop("bombFuseBurning");

        bomb.Fuse = null;
        if (bomb.Root)
            Object.Destroy(bomb.Root);

        EndCountdown(bomb.BomberId);
    }

    // The plant button of the local Bomber counts down to the explosion: once the bomb is gone (exploded, defused,
    // meeting), its cooldown starts.
    private static void EndCountdown(byte bomberId)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.PlayerId != bomberId) return;

        var button = CustomButtonSingleton<BomberPlantButton>.Instance;
        if (button == null || !button.EffectActive) return;

        Info($"[Bomber] Bomb of the local Bomber gone: countdown over at {button.Timer:0.##}, cooldown {button.Cooldown} starts");
        button.ResetCooldownAndOrEffect();
    }

    private static void ClearAll()
    {
        foreach (var bomb in Bombs.Values.ToList())
        {
            Remove(bomb);
        }

        Bombs.Clear();
    }

    // Volume of a sound heard around a place: full on it, none at the range (BetterOtherRoles 1.7.1 playAtPosition).
    private static float VolumeAt(Vector2 position, float range)
    {
        var local = PlayerControl.LocalPlayer;
        if (!local) return 0f;

        var distance = Vector2.Distance(position, local.GetTruePosition());
        return distance < range ? 1f - (distance / range) : 0f;
    }

    private static void PlayAt(string name, Vector2 position, float range)
    {
        var volume = VolumeAt(position, range);
        if (volume <= 0f) return;

        BorSounds.PlaySource(name, false, volume);
    }
}
