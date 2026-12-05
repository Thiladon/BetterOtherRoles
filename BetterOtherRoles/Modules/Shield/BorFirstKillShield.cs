using System.Collections;
using BetterOtherRoles.Buttons;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Options;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Modules.Shield;

/// <summary>
///     Shield of the first player murdered in the previous game (BetterOtherRoles 1.7.1 FirstKillShield, with parts of
///     TOU-Mira 1.7.9 FirstShieldEvents; <see cref="ShieldOptions.FirstKillShield"/>):
///     <list type="bullet">
///         <item>the host remembers the first players murdered (murders only, as BOR), in order;</item>
///         <item>when the game starts, the first one still here gets the shield (<see cref="FirstKillShieldModifier"/>),
///         or the player chosen with /shield;</item>
///         <item>the shield ends after its duration, at the first meeting, or the first of both;</item>
///         <item>a kill on the shielded player is cancelled; the attacker may see a flash and get a short kill cooldown.</item>
///     </list>
///     To do with the Bounty Hunter (not ported yet): never give the shielded player as a bounty (BOR).
/// </summary>
[HarmonyPatch]
public static class BorFirstKillShield
{
    // Players kept (TOU: the first four), in case the first ones left the lobby.
    private const int MaxRemembered = 4;

    // Flash of the attacker (TOU-Mira 1.7.9: NeutralWiki color, half transparent).
    private static readonly Color FlashColor = new(0.65f, 0.65f, 0.65f, 0.5f);
    private const float FlashTime = 0.5f;

    // Names of the first players murdered in the game (host), for the next one.
    private static readonly List<string> Murdered = [];

    // Player chosen with /shield, for the next game (host).
    private static string? _chosen;

    // Time left of the shield (host), 0 without timer.
    private static float _timeLeft;

    private static ShieldOptions Options => OptionGroupSingleton<ShieldOptions>.Instance;

    /// <summary>
    ///     Gets the color of the outline: the rainbow of BOR.
    /// </summary>
    public static Color OutlineColor => Color.HSVToRGB(Mathf.PingPong(Time.time * 0.3f, 1f), 1f, 1f);

    /// <summary>
    ///     Gets the name of the player shielded at the start of the next game, if known now (host): the player chosen with
    ///     /shield, otherwise the first player murdered still in the lobby; a spectator is skipped (it watches the game),
    ///     the next one gets the shield.
    /// </summary>
    public static string? NextShielded => Candidates().FirstOrDefault(x => x) is { } player ? player.Data.PlayerName : null;

    // Players who can get the shield, in order: the one chosen with /shield, then the first players murdered; here and
    // not spectators.
    private static IEnumerable<PlayerControl> Candidates()
    {
        List<string> names = _chosen != null ? [_chosen, .. Murdered] : [.. Murdered];
        return names.Select(name => PlayerControl.AllPlayerControls.ToArray()
            .FirstOrDefault(x => x && x.Data != null && !x.Data.Disconnected && x.Data.PlayerName == name && !Spectators.BorSpectators.IsSpectator(x.Data)))!;
    }

    /// <summary>
    ///     A player became a spectator or stopped being one (host): when the player shielded at the start of the next game
    ///     changes, everyone is told who it is now.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="before">The player shielded next before the change.</param>
    public static void SpectatorChanged(PlayerControl player, string? before)
    {
        if (!AmongUsClient.Instance.AmHost || !Options.FirstKillShield.Value || !PlayerControl.LocalPlayer) return;

        var after = NextShielded;
        Info($"[Shield] {player.Data.PlayerName} spectator changed: next shielded {before ?? "nobody"} -> {after ?? "nobody"}");
        if (after == before) return;

        PlayerControl.LocalPlayer.RpcShieldMoved(player.Data.PlayerName, after ?? string.Empty, Spectators.BorSpectators.IsSpectator(player.Data));
    }

    /// <summary>
    ///     Tells everyone who is shielded at the start of the next game: chosen with /shield, or after a player became a
    ///     spectator (or stopped).
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="spectator">The player who became a spectator, or stopped being one (empty with /shield).</param>
    /// <param name="next">The player shielded next, empty for nobody.</param>
    /// <param name="spectating">Whether the player became a spectator.</param>
    [MethodRpc((uint)BorRpc.ShieldMoved)]
    public static void RpcShieldMoved(this PlayerControl host, string spectator, string next, bool spectating)
    {
        Info($"[Shield] ShieldMoved RPC from {(host ? host.Data?.PlayerName : "?")}: spectator \"{spectator}\", next \"{next}\", spectating {spectating}");
        if (!host || host.OwnerId != AmongUsClient.Instance.HostId) return;

        string message;
        if (!spectating)
            message = MiraLocaleManager.Get("BetterOtherRoles.Command.Shield.Set", "{0} will be shielded at the start of the next game.").Replace("{0}", next);
        else if (next.Length == 0)
            message = MiraLocaleManager.Get("BetterOtherRoles.Shield.MovedNobody", "{0} is a spectator: nobody will be shielded at the start of the next game.").Replace("{0}", spectator);
        else
            message = MiraLocaleManager.Get("BetterOtherRoles.Shield.Moved", "{0} is a spectator: {1} will be shielded at the start of the next game.").Replace("{0}", spectator).Replace("{1}", next);

        BorChat.AddSystemMessage(message);
    }

    /// <summary>
    ///     Chooses the player shielded at the start of the next game (/shield).
    /// </summary>
    /// <param name="name">The name of the player.</param>
    public static void Choose(string name)
    {
        Info($"[Shield] Chosen for the next game: {_chosen ?? "nobody"} -> {name}");
        _chosen = name;
    }

    /// <summary>
    ///     Rainbow outline of the shielded player, hidden when nobody can tell who it is (mushroom mix-up).
    /// </summary>
    /// <param name="player">The shielded player.</param>
    public static void ShowOutline(PlayerControl player)
    {
        var hidden = player.CurrentOutfitType == PlayerOutfitType.MushroomMixup;
        player.cosmetics.SetOutline(!hidden, new Il2CppSystem.Nullable<Color>(OutlineColor));
    }

    /// <summary>
    ///     First players murdered (host): names, as the players get new ids in the next game.
    /// </summary>
    [RegisterEvent]
    public static void AfterMurderHandler(AfterMurderEvent @event)
    {
        if (!AmongUsClient.Instance.AmHost || !@event.Target || @event.Target.Data == null) return;

        var name = @event.Target.Data.PlayerName;
        if (Murdered.Count >= MaxRemembered || Murdered.Contains(name)) return;

        Murdered.Add(name);
        Info($"[Shield] Murder remembered for the next shield: {string.Join(", ", Murdered)}");
    }

    /// <summary>
    ///     Start of the game: the host gives the shield. After a meeting: the shield ends if it ends at the first meeting.
    /// </summary>
    [RegisterEvent]
    public static void RoundStartHandler(RoundStartEvent @event)
    {
        if (!@event.TriggeredByIntro || !AmongUsClient.Instance.AmHost) return;

        // The players murdered in the game that just ended (a spectator skipped), then a new list for this one.
        var found = Candidates().FirstOrDefault(x => x);
        Info($"[Shield] Game start: option {Options.FirstKillShield.Value}, chosen {_chosen ?? "nobody"}, murdered [{string.Join(", ", Murdered)}], shielded {(found ? found!.Data.PlayerName : "nobody")}, expiry {Options.FirstKillShieldExpiry.Value}, duration {Options.FirstKillShieldDuration.Value}");
        Murdered.Clear();
        _chosen = null;
        _timeLeft = 0f;
        if (!Options.FirstKillShield.Value || !found) return;

        var player = found!;
        player.RpcAddModifier<FirstKillShieldModifier>();
        if (Options.FirstKillShieldExpiry.Value != ShieldExpiry.FirstMeeting)
            _timeLeft = Options.FirstKillShieldDuration.Value;
    }

    [RegisterEvent]
    public static void StartMeetingHandler(StartMeetingEvent @event)
    {
        if (!AmongUsClient.Instance.AmHost || Options.FirstKillShieldExpiry.Value == ShieldExpiry.Duration) return;

        Info("[Shield] Meeting: shield removed (ends at the first meeting)");
        RemoveShield();
    }

    /// <summary>
    ///     Duration of the shield (host), meetings included (BOR).
    /// </summary>
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix()
    {
        if (_timeLeft <= 0f || !AmongUsClient.Instance || !AmongUsClient.Instance.AmHost) return;

        _timeLeft -= Time.deltaTime;
        if (_timeLeft > 0f) return;

        Info("[Shield] Shield duration over: shield removed");
        RemoveShield();
    }

    /// <summary>
    ///     Kills on the shielded player cancelled: kill of the game, and kills of the mod (RpcCustomMurder). The event is
    ///     also raised on the attacker's client: the attacker gets the effects there.
    /// </summary>
    [RegisterEvent]
    public static void BeforeMurderHandler(BeforeMurderEvent @event)
    {
        if (@event.IgnoreDefense || @event.Source == @event.Target || !@event.Target || !@event.Target.HasModifier<FirstKillShieldModifier>()) return;

        @event.Cancel();
        Info($"[Shield] Kill of {@event.Target.Data?.PlayerName} by {(@event.Source ? @event.Source.Data?.PlayerName : "?")} stopped by the shield (attacker is me: {@event.Source.AmOwner})");
        if (@event.Source.AmOwner) Stopped(@event.Target);
    }

    /// <summary>
    ///     Shows the local attacker that the shield stopped it: the shield animation of the game and / or a flash, as
    ///     chosen in <see cref="ShieldOptions.FirstKillShieldFeedback"/>.
    /// </summary>
    /// <param name="target">The shielded player.</param>
    public static void PlayStopped(PlayerControl target)
    {
        var feedback = Options.FirstKillShieldFeedback.Value;
        if (feedback is ShieldFeedback.Animation or ShieldFeedback.FlashAndAnimation) BorShieldEffects.PlayFailedKill(target);
        if (feedback is ShieldFeedback.Flash or ShieldFeedback.FlashAndAnimation) Coroutines.Start(CoFlash());
    }

    // Attacker: the feedback; short kill cooldown, if chosen; otherwise the kill stays ready (BOR).
    private static void Stopped(PlayerControl target)
    {
        PlayStopped(target);

        // Kill buttons of the mod (the Sheriff): their cooldown starts again on the click.
        var cooldown = Options.FirstKillShieldCooldown.Value ? Options.FirstKillShieldCooldownValue.Value : 0f;
        Info($"[Shield] Attacker feedback {Options.FirstKillShieldFeedback.Value}, kill cooldown {cooldown} (short cooldown option {Options.FirstKillShieldCooldown.Value})");
        var role = PlayerControl.LocalPlayer.Data.Role;
        foreach (var button in CustomButtonManager.Buttons.Where(x => x is IBorKillButton && x.Enabled(role)))
        {
            button.SetTimer(cooldown);
        }

        if (Options.FirstKillShieldCooldown.Value) PlayerControl.LocalPlayer.SetKillTimer(cooldown);
    }

    private static void RemoveShield()
    {
        _timeLeft = 0f;
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.HasModifier<FirstKillShieldModifier>()) Info($"[Shield] Shield of {player.Data?.PlayerName} removed");
            if (player && player.HasModifier<FirstKillShieldModifier>()) player.RpcRemoveModifier<FirstKillShieldModifier>();
        }
    }

    private static IEnumerator CoFlash()
    {
        var screen = HudManager.Instance ? HudManager.Instance.FullScreen : null;
        if (!screen) yield break;

        var wasActive = screen!.gameObject.activeSelf;
        screen.gameObject.SetActive(true);
        for (var time = 0f; time < FlashTime; time += Time.deltaTime)
        {
            if (!screen) yield break;

            screen.color = new Color(FlashColor.r, FlashColor.g, FlashColor.b, FlashColor.a * (1f - (time / FlashTime)));
            yield return null;
        }

        if (!screen) yield break;

        screen.color = Color.clear;
        screen.gameObject.SetActive(wasActive);
    }
}
