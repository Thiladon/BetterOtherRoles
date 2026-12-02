using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Button of the Yo-Yo (BetterOtherRoles 1.7.1 yoyoButton, <see cref="BorYoyo"/>): marks the place where it stands,
///     then (button "Blink") jumps to the mark; after <see cref="YoyoOptions.BlinkDuration"/> it is brought back to the
///     place it left. Has no target.
/// </summary>
public sealed class YoyoButton : BorTargetButton<PlayerControl>
{
    // Time before the blink is possible after a mark (BetterOtherRoles 1.7.1).
    private const float BlinkDelay = 10f;

    // Time to wait again when the Yo-Yo is on a ladder or a moving platform at the end (BetterOtherRoles 1.7.1).
    private const float TransportDelay = 0.5f;

    private bool _inEffect;
    private int _state = -1;
    private int _meetings;
    private int _games;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.YoyoMark", "Mark Location");

    public override float Cooldown => OptionGroupSingleton<YoyoOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<YoyoOptions>.Instance.StartCooldown.Value;

    // Only the time away from the mark is an effect.
    public override float EffectDuration => _inEffect ? OptionGroupSingleton<YoyoOptions>.Instance.BlinkDuration.Value : 0f;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.Yoyo;

    public override Color TextOutlineColor => BorColors.Yoyo;

    public override LoadableAsset<Sprite> Sprite => BorAssets.YoyoMarkButton;

    public override bool Enabled(RoleBehaviour? role) => role is YoyoRole;

    public override PlayerControl? GetTarget() => null;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.moveable && local.Data != null && !local.Data.IsDead && !EffectActive;
    }

    public override bool CanClick() => (EffectActive ? IsEffectCancellable() : Timer <= 0f) && CanUse();

    public override void ClickHandler()
    {
        var local = PlayerControl.LocalPlayer;
        var marking = local && !_inEffect && !BorYoyo.HasMark(local);
        base.ClickHandler();
        if (!marking || !BorYoyo.HasMark(local)) return;

        // The blink comes a little later.
        Timer = BlinkDelay;
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        if (_games != BorYoyo.GamesStarted)
        {
            _games = BorYoyo.GamesStarted;
            _meetings = BorYoyo.MeetingsEnded;
            _inEffect = false;
            Info("[Yoyo] Button: new game, state reset");
        }

        if (_meetings != BorYoyo.MeetingsEnded)
        {
            _meetings = BorYoyo.MeetingsEnded;
            _inEffect = false;
            EffectActive = false;
            Timer = BorYoyo.HasMark(playerControl) ? BlinkDelay : Cooldown;
            Info($"[Yoyo] Button: meeting ended, mark kept {BorYoyo.HasMark(playerControl)}, timer {Timer}");
        }

        var state = BorYoyo.HasMark(playerControl) ? 1 : 0;
        if (_inEffect)
            state = 2;

        if (state == _state) return;

        _state = state;
        Info($"[Yoyo] Button shows state {state} (0 mark, 1 blink, 2 returning)");
        OverrideSprite((state == 1 ? BorAssets.YoyoBlinkButton : BorAssets.YoyoMarkButton).LoadAsset());
        OverrideName(state switch
        {
            1 => MiraLocaleManager.Get("BetterOtherRoles.Role.YoyoBlink", "Blink"),
            2 => MiraLocaleManager.Get("BetterOtherRoles.Role.YoyoReturning", "Returning..."),
            _ => MiraLocaleManager.Get("BetterOtherRoles.Role.YoyoMark", "Mark Location"),
        });
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        var position = (Vector2)local.transform.position;
        Info($"[Yoyo] Button clicked at {position}: has mark {BorYoyo.HasMark(local)}");
        if (!BorYoyo.HasMark(local))
        {
            BorYoyo.RpcMark(local, position);
            BorSounds.Play("tricksterPlaceBox");
            return;
        }

        // Jump to the mark, then the effect runs until the jump back.
        _inEffect = true;
        BorYoyo.RpcBlink(local, position, 1);
        BorSounds.Play("morphlingMorph");
    }

    // Jump back, brought to the place it left (BetterOtherRoles 1.7.1).
    public override void OnEffectEnd()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead)
        {
            Info("[Yoyo] Effect end: dead, no jump back");
            _inEffect = false;
            return;
        }

        if (local.inMovingPlat || local.onLadder)
        {
            Info("[Yoyo] Effect end: on a ladder or a platform, waits");
            EffectActive = true;
            Timer = TransportDelay;
            return;
        }

        if (local.inVent)
            HudManager.Instance.ImpostorVentButton.DoClick();

        var position = (Vector2)local.transform.position;
        Info($"[Yoyo] Jump back from {position}");
        BorYoyo.RpcBlink(local, position, 0);
        _inEffect = false;
        BorSounds.Play("morphlingMorph");
        if (Minigame.Instance)
            Minigame.Instance.Close();
    }
}
