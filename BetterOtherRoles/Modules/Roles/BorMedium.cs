using System.Globalization;
using AmongUs.GameOptions;
using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Bodies;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Patches.Roles;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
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
///     Medium (BetterOtherRoles 1.7.1 Medium, <see cref="MediumRole"/>): after each meeting, the Medium sees a soul where
///     each player was murdered in the round before; it questions the closest one (a few seconds, close to it), and the
///     soul tells one thing in the chat: its role, the color type or the role of its killer, or how long before the
///     meeting it died; a special line for some deaths (the Sheriff's misfire, the Thief's failed theft, an impostor
///     killed by an impostor, a cleaned body); sometimes how many players of a kind are alive. The dead who see the
///     other info read it too.
/// </summary>
[HarmonyPatch]
public static class BorMedium
{
    private static readonly Random Rng = new();

    // Murders of the round, souls from the next one (BOR futureDeadBodies / deadBodies).
    private static readonly List<Death> FutureDeaths = [];
    private static readonly List<Soul> Souls = [];

    private static DateTime _meetingStart = DateTime.UtcNow;

    private static MediumOptions Options => OptionGroupSingleton<MediumOptions>.Instance;

    /// <summary>
    ///     Gets the closest soul the local Medium can question, or null.
    /// </summary>
    /// <returns>The id of its player, or null.</returns>
    public static byte? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        var vent = ShipStatus.Instance && ShipStatus.Instance.AllVents.Count > 0 ? ShipStatus.Instance.AllVents[0] : null;
        if (!local || !vent) return null;

        var position = local.GetTruePosition();
        Soul? target = null;
        var closest = float.MaxValue;
        foreach (var soul in Souls)
        {
            var distance = Vector2.Distance(soul.Death.Position, position);
            if (distance > vent!.UsableDistance || distance >= closest) continue;

            closest = distance;
            target = soul;
        }

        return target?.Death.VictimId;
    }

    /// <summary>
    ///     Questions a soul: the answer in the chat, for the Medium and the dead who see the other info.
    /// </summary>
    /// <param name="victimId">The player of the soul.</param>
    public static void Question(byte victimId)
    {
        var soul = Souls.Find(x => x.Death.VictimId == victimId);
        var local = PlayerControl.LocalPlayer;
        if (soul == null || !local) return;

        var text = GetInfo(soul.Death);
        Info($"[Medium] Soul of {victimId} questioned: {text}");
        RpcSoulInfo(local, text);
        if (!Options.OneTimeUse.Value) return;

        Souls.Remove(soul);
        Coroutines.Start(CoFade(soul.Renderer));
    }

    /// <summary>
    ///     The answer of a soul, for the Medium and the dead who see the other info (ghost info).
    /// </summary>
    /// <param name="medium">The Medium.</param>
    /// <param name="text">The answer.</param>
    [MethodRpc((uint)BorRpc.MediumSoulInfo, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcSoulInfo(PlayerControl medium, string text)
    {
        if (!medium || !HudManager.InstanceExists) return;
        if (!medium.AmOwner && !BorGhostInfo.SeesTasks) return;

        HudManager.Instance.Chat.AddChat(medium, text, false);
    }

    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (!@event.Target || !@event.Source) return;

        FutureDeaths.Add(new Death(@event.Target.PlayerId, @event.Source.PlayerId, DateTime.UtcNow, @event.Target.transform.position));
    }

    // The time of the meeting (BOR meetingStartTime); the cleaned bodies of the round.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static void StartMeetingPrefix()
    {
        _meetingStart = DateTime.UtcNow;
        foreach (var death in FutureDeaths)
        {
            death.Cleaned = BorCleanedBodies.TryGet(death.VictimId, out _);
        }
    }

    // After a meeting: the souls of the round before, for the local Medium (BOR ExileControllerPatch).
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (@event.TriggeredByIntro) return;

        ClearSouls();
        var local = PlayerControl.LocalPlayer;
        if (local && local.Data != null && local.Data.Role is MediumRole)
        {
            foreach (var death in FutureDeaths)
            {
                Souls.Add(new Soul(death, CreateSoul(death.Position)));
            }

            Info($"[Medium] Meeting over: {Souls.Count} soul(s)");
        }

        FutureDeaths.Clear();
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        ClearSouls();
        FutureDeaths.Clear();
    }

    // BOR Medium.getInfo.
    private static string GetInfo(Death death)
    {
        var victim = FindPlayer(death.VictimId);
        var killer = FindPlayer(death.KillerId);
        var victimRole = victim ? AliveRolePatches.GetRole(victim!) : null;
        var killerRole = killer ? AliveRolePatches.GetRole(killer!) : null;
        var victimName = victim ? victim!.Data.PlayerName : "?";

        var specials = new List<string>();
        if (death.VictimId == death.KillerId)
        {
            if (victimRole is SheriffRole) specials.Add(Get("SheriffSuicide", "Yikes, that Sheriff shot backfired."));
            if (victimRole is ThiefRole) specials.Add(Get("ThiefSuicide", "I tried to steal the gun from their pocket, but they were just happy to see me."));
        }
        else if (victimRole && killerRole && victimRole!.IsImpostor && killerRole!.IsImpostor)
        {
            specials.Add(Get("ImpostorTeamkill", "I guess they confused me for the Spy, is there even one?"));
        }

        if (death.Cleaned) specials.Add(Get("BodyCleaned", "Is my dead body some kind of art now or... aaand it's gone."));

        string message;
        if (specials.Count > 0)
            message = specials[Rng.Next(specials.Count)];
        else
            message = Rng.Next(4) switch
            {
                0 when victimRole && victimRole!.Role is RoleTypes.Impostor or RoleTypes.Crewmate => Get("PlainRole", "I was a {0} without another role.").Replace("{0}", RoleName(victimRole)),
                0 => Get("Role", "If my role hasn't been saved, there's no {0} in the game anymore.").Replace("{0}", RoleName(victimRole)),
                1 => Get(killer && BorColorType.IsLighter(killer!.Data) ? "KillerLighter" : "KillerDarker", "I'm not sure, but I guess a lighter color killed me."),
                2 => Get("Time", "If I counted correctly, I died {0}s before the next meeting started.")
                    .Replace("{0}", Math.Round((_meetingStart - death.Time).TotalSeconds).ToString(CultureInfo.InvariantCulture)),
                _ => Get("KillerRole", "It seems like my killer is the {0}.").Replace("{0}", RoleName(killerRole)),
            };

        if (Rng.NextDouble() < Options.ChanceAdditionalInfo.Value / 100f)
            message += "\n" + GetAdditionalInfo();

        return Get("Soul", "{0}'s Soul:").Replace("{0}", victimName) + "\n" + message;
    }

    // How many living players are killers, can use the vents, or are neutral without killing.
    private static string GetAdditionalInfo()
    {
        var alive = PlayerControl.AllPlayerControls.ToArray().Where(x => x && x.Data != null && !x.Data.IsDead && !x.Data.Disconnected && x.Data.Role).Select(x => x.Data.Role).ToList();
        var kind = Rng.Next(3);
        var count = kind switch
        {
            0 => alive.Count(x => x.IsImpostor || x is SheriffRole or ThiefRole),
            1 => alive.Count(x => x.IsImpostor || x.Role == RoleTypes.Engineer || x is IBorVentRole { VentMode: not BorVentMode.None }),
            _ => alive.Count(x => x is ICustomRole { Team: ModdedRoleTeams.Custom } && x is not ThiefRole),
        };
        var key = kind switch
        {
            0 => "Killers",
            1 => "VentUsers",
            _ => "PassiveNeutrals",
        };
        return Get("Alive" + key + (count == 1 ? "One" : "Many"), "When you asked, {0} were still alive").Replace("{0}", count.ToString(CultureInfo.InvariantCulture));
    }

    private static string RoleName(RoleBehaviour? role)
    {
        if (!role) return "?";

        return role is ICustomRole custom ? custom.RoleName : TranslationController.Instance.GetString(role!.StringName);
    }

    private static string Get(string key, string fallback) => MiraLocaleManager.Get("BetterOtherRoles.Role.Medium." + key, fallback);

    private static SpriteRenderer CreateSoul(Vector3 position)
    {
        var soul = new GameObject("BorMediumSoul") { layer = 5 };
        soul.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) - 1f);
        var renderer = soul.AddComponent<SpriteRenderer>();
        renderer.sprite = BorAssets.MediumSoul.LoadAsset();
        BorSpriteUtils.KeepLoaded(renderer.sprite);
        return renderer;
    }

    private static System.Collections.IEnumerator CoFade(SpriteRenderer renderer)
    {
        for (var time = 0f; time < 5f; time += Time.deltaTime)
        {
            if (!renderer) yield break;

            var color = renderer.color;
            color.a = Mathf.Clamp01(1f - (time / 5f));
            renderer.color = color;
            yield return null;
        }

        if (renderer) Object.Destroy(renderer.gameObject);
    }

    private static void ClearSouls()
    {
        foreach (var soul in Souls)
        {
            if (soul.Renderer) Object.Destroy(soul.Renderer.gameObject);
        }

        Souls.Clear();
    }

    private static PlayerControl? FindPlayer(byte id)
    {
        var data = GameData.Instance ? GameData.Instance.GetPlayerById(id) : null;
        return data ? data!.Object : null;
    }

    private sealed class Death(byte victimId, byte killerId, DateTime time, Vector3 position)
    {
        public byte VictimId { get; } = victimId;

        public byte KillerId { get; } = killerId;

        public DateTime Time { get; } = time;

        public Vector3 Position { get; } = position;

        public bool Cleaned { get; set; }
    }

    private sealed record Soul(Death Death, SpriteRenderer Renderer);
}
