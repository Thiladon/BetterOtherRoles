using System.Globalization;
using BetterOtherRoles.Assets;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BetterOtherRoles.Modules.Roles;

/// <summary>
///     Detective (BetterOtherRoles 1.7.1, <see cref="BorDetectiveRole"/>): the local Detective sees a footprint of every
///     other living player out of a vent, every <see cref="DetectiveOptions.FootprintInterval"/> (FootprintHolder), grey
///     when anonymous, during a camouflage or the mushroom mix-up, in the color of the target of a morphed Morphling. Its
///     own report of a murdered body gives the killer's name, then its color type, then nothing, as the body gets older
///     (BodyReportPatch); the dead who see the tasks see it too (ghost info). The report of the Medic is here too: the
///     time since the murder (BetterOtherRoles, MedicOptions.ShowKillTime) and the information of the Detective (Town of
///     Us, MedicOptions.ShowReports), on one line when both are on.
/// </summary>
[HarmonyPatch]
public static class BorDetective
{
    private static readonly List<Footprint> Footprints = [];

    private static float _timer;

    // Development Debug Log
    private static bool _footprintsLogged;

    private static DetectiveOptions Options => OptionGroupSingleton<DetectiveOptions>.Instance;

    /// <summary>
    ///     Shows what the Detective learned from a body report, to itself and to the dead who see the tasks.
    /// </summary>
    /// <param name="detective">The Detective (or Medic) who reported.</param>
    /// <param name="kind">0: name of the killer, 1: color type of the killer, 2: body too old, 3: no information on the
    /// killer (the time only).</param>
    /// <param name="killerId">The id of the killer.</param>
    /// <param name="seconds">The seconds since the murder (Medic, BetterOtherRoles), or -1 without them.</param>
    [MethodRpc((uint)BorRpc.DetectiveReport, LocalHandling = RpcLocalHandling.Before)]
    public static void RpcReport(PlayerControl detective, byte kind, byte killerId, int seconds)
    {
        Info($"[Detective] Report RPC from {(detective && detective.Data != null ? detective.Data.PlayerName : "?")}: kind {kind}, killer {killerId}, seconds {seconds}"); // Development Debug Log
        if (!detective || !HudManager.InstanceExists) return;
        if (!detective.AmOwner && !BorGhostInfo.SeesTasks) return;

        var killer = GameData.Instance ? GameData.Instance.GetPlayerById(killerId) : null;
        var text = ReportText(kind, killer, seconds);
        if (string.IsNullOrEmpty(text)) return;

        HudManager.Instance.Chat.AddChat(detective, text, false);
    }

    // The line of the report: the information on the killer, the time since the murder, or both on one line.
    private static string ReportText(byte kind, NetworkedPlayerInfo? killer, int seconds)
    {
        if (kind == 3)
        {
            return seconds < 0 ? string.Empty : MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.Report", "Body Report: Killed {0}s ago!")
                .Replace("{0}", seconds.ToString(CultureInfo.InvariantCulture));
        }

        if (seconds < 0)
        {
            return kind switch
            {
                0 when killer => MiraLocaleManager.Get("BetterOtherRoles.Role.Detective.ReportName", "Body Report: The killer appears to be {0}!").Replace("{0}", killer!.PlayerName),
                1 when killer => MiraLocaleManager.Get(BorColorType.IsLighter(killer!) ? "BetterOtherRoles.Role.Detective.ReportLighter" : "BetterOtherRoles.Role.Detective.ReportDarker", "Body Report: The killer appears to be a lighter color!"),
                _ => MiraLocaleManager.Get("BetterOtherRoles.Role.Detective.ReportTooOld", "Body Report: The corpse is too old to gain information from!"),
            };
        }

        var clause = kind switch
        {
            0 when killer => MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.ClauseName", "the killer appears to be {0}!").Replace("{0}", killer!.PlayerName),
            1 when killer => MiraLocaleManager.Get(BorColorType.IsLighter(killer!) ? "BetterOtherRoles.Role.Medic.ClauseLighter" : "BetterOtherRoles.Role.Medic.ClauseDarker", "the killer appears to be a lighter color!"),
            _ => MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.ClauseTooOld", "too old to gain information on the killer!"),
        };
        return MiraLocaleManager.Get("BetterOtherRoles.Role.Medic.ReportTimeAnd", "Body Report: Killed {0}s ago, {1}")
            .Replace("{0}", seconds.ToString(CultureInfo.InvariantCulture)).Replace("{1}", clause);
    }

    // The report of a murdered body by the local Detective, or by the local Medic with MedicOptions.ShowReports (Town of
    // Us), with its own durations.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    [HarmonyPostfix]
    public static void ReportPostfix(PlayerControl __instance, NetworkedPlayerInfo? target)
    {
        if (!__instance.AmOwner || target == null || __instance.Data == null) return;

        float nameDuration;
        float colorDuration;
        var withInfo = true;
        var withTime = false;
        var medic = OptionGroupSingleton<MedicOptions>.Instance;
        if (__instance.Data.Role is BorDetectiveRole)
        {
            nameDuration = Options.ReportNameDuration.Value;
            colorDuration = Options.ReportColorDuration.Value;
        }
        else if (__instance.Data.Role is MedicRole && (medic.ShowKillTime.Value || medic.ShowReports.Value))
        {
            nameDuration = medic.ReportNameDuration.Value;
            colorDuration = medic.ReportColorDuration.Value;
            withInfo = medic.ShowReports.Value;
            withTime = medic.ShowKillTime.Value;
        }
        else
        {
            return;
        }

        var death = BorDeathTimes.Get(target.PlayerId);
        Info($"[Detective] Report of {target.PlayerName} by a {__instance.Data.Role.GetType().Name}: murdered {death != null}, {(death != null ? death.Value.Seconds.ToString("0.#", CultureInfo.InvariantCulture) : "-")} s ago (info {withInfo}: name {nameDuration} s, color {colorDuration} s; time {withTime})"); // Development Debug Log
        if (death == null) return;

        var (killer, seconds) = death.Value;
        byte kind = 2;
        if (!withInfo)
            kind = 3;
        else if (seconds < nameDuration)
            kind = 0;
        else if (seconds < colorDuration)
            kind = 1;

        // BetterOtherRoles: Math.Round of the seconds.
        RpcReport(__instance, kind, killer.PlayerId, withTime ? (int)Math.Round(seconds) : -1);
    }

    // The footprints, for the local living Detective.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        var delta = Time.deltaTime;
        for (var i = Footprints.Count - 1; i >= 0; i--)
        {
            if (Footprints[i].Update(delta)) continue;

            Footprints[i].Destroy();
            Footprints.RemoveAt(i);
        }

        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || local.Data.Role is not BorDetectiveRole) return;
        if (!ShipStatus.Instance || MeetingHud.Instance || ExileController.Instance) return;

        _timer -= delta;
        if (_timer > 0f) return;

        _timer = Options.FootprintInterval.Value;
        if (!_footprintsLogged) // Development Debug Log
        {
            _footprintsLogged = true;
            Info($"[Detective] Footprints every {Options.FootprintInterval.Value} s for {Options.FootprintDuration.Value} s, anonymous {Options.AnonymousFootprints.Value}, camouflage {BorCamouflager.IsActive}");
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player != local && player.Data != null && !player.Data.IsDead && !player.inVent)
                Footprints.Add(new Footprint(player, Options.FootprintDuration.Value));
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "CoStartGame")]
    [HarmonyPrefix]
    public static void CoStartGamePrefix()
    {
        foreach (var footprint in Footprints)
        {
            footprint.Destroy();
        }

        Footprints.Clear();
        _timer = 0f;
        _footprintsLogged = false; // Development Debug Log
    }

    // A footprint on the ground, fading out over its lifetime.
    private sealed class Footprint
    {
        private readonly GameObject _object;
        private readonly SpriteRenderer _renderer;
        private readonly PlayerControl _owner;
        private readonly NetworkedPlayerInfo _data;
        private readonly float _duration;
        private float _lifetime;

        public Footprint(PlayerControl owner, float duration)
        {
            _owner = owner;
            _data = owner.Data;
            _duration = duration;
            _lifetime = duration;
            _object = new GameObject("Footprint") { layer = 8 };
            var position = owner.transform.position;
            _object.transform.SetPositionAndRotation(new Vector3(position.x, position.y, (position.y / 1000f) + 0.001f), Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            _renderer = _object.AddComponent<SpriteRenderer>();
            _renderer.sprite = BorAssets.Footprint.LoadAsset();
            BorSpriteUtils.KeepLoaded(_renderer.sprite);
            _renderer.color = Color.clear;
        }

        // Returns false once the footprint is over.
        public bool Update(float delta)
        {
            _lifetime -= delta;
            if (_lifetime <= 0f || !_renderer || _data == null) return false;

            var color = GetColor(_owner, _data);
            color.a = Mathf.Clamp01(_lifetime / _duration);
            _renderer.color = color;
            return true;
        }

        // The color of a footprint, read again each update as BOR does.
        private static Color GetColor(PlayerControl player, NetworkedPlayerInfo data)
        {
            if (Options.AnonymousFootprints.Value || BorCamouflager.IsActive || BorCamouflager.MushroomMixupActive())
                return Palette.PlayerColors[6];

            var morph = player ? BorMorphling.GetMorphOutfit(player) : null;
            return Palette.PlayerColors[morph?.ColorId ?? data.DefaultOutfit.ColorId];
        }

        public void Destroy()
        {
            if (_object) Object.Destroy(_object);
        }
    }
}
