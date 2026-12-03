using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Sample / morph button of the Morphling (BetterOtherRoles 1.7.1 morphlingButton, <see cref="BorMorphling"/>):
///     a first click samples the closest player (1 second of effect, then the cooldown, as BOR), a second one morphs into
///     it for <see cref="MorphlingOptions.Duration"/>, then the cooldown and the button samples again. A meeting
///     loses the sample.
/// </summary>
public sealed class MorphlingMorphButton : BorTargetButton<PlayerControl>
{
    // Time of the effect of a sample (BetterOtherRoles 1.7.1 EffectDuration = 1f).
    private const float SampleEffect = 1f;

    private bool _morphing;

    // The effect running is the one of a sample (1 second), not of a morph.
    private bool _sampling;

    // Shown state: 0 sample, 1 morph, 2 unmorph.
    private int _shown;

    // The sampled player shown in the button, and whose it is (byte.MaxValue: none).
    private PoolablePlayer? _display;
    private byte _displayedId = byte.MaxValue;
    private bool? _displayFaded;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.MorphlingSample", "Sample");

    public override float Cooldown => OptionGroupSingleton<MorphlingOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<MorphlingOptions>.Instance.StartCooldown.Value;

    // The 1 second of the sample does not shake, only the morph.
    protected override bool ShakesAtEffectEnd => !_sampling;

    public override float EffectDuration => _sampling ? SampleEffect : OptionGroupSingleton<MorphlingOptions>.Instance.Duration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.MorphlingMorph;

    public override Color TextOutlineColor => BorColors.Morphling;

    public override LoadableAsset<Sprite> Sprite => BorAssets.MorphlingSampleButton;

    // Same distance as the impostors' kill distance.
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is MorphlingRole;

    public override PlayerControl? GetTarget()
    {
        return PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, predicate: x => !Modules.Spectators.BorSpectators.IsSpectator(x.Data));
    }

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Morphling));
    }

    public override bool CanUse()
    {
        // Sampling: MiraAPI's CanUse looks for the target and outlines it. Morph and unmorph need no target.
        var sampling = !BorMorphling.Sampled && !_morphing;
        var hasTarget = false;
        if (sampling)
            hasTarget = base.CanUse();
        else if (Target)
            ResetTarget();

        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || !local.CanMove) return false;
        if (EffectActive) return IsEffectCancellable();
        if (Timer > 0f) return false;

        return !sampling || hasTarget;
    }

    // MiraAPI asks for a target to click: not for the morph and the unmorph.
    public override bool CanClick() => (EffectActive ? IsEffectCancellable() : Timer <= 0f) && CanUse();

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The morph is over (time, meeting, death): the sample button again.
        if (_morphing && !BorMorphling.IsMorphed(playerControl))
        {
            Info("[Morphling] Morph over, the button samples again");
            _morphing = false;
        }

        UpdateSampleDisplay();

        var shown = GetShown();
        if (shown == _shown) return;

        _shown = shown;
        var (key, english) = shown switch
        {
            1 => ("BetterOtherRoles.Role.MorphlingMorph", "Morph"),
            2 => ("BetterOtherRoles.Role.MorphlingUnmorph", "Unmorph"),
            _ => ("BetterOtherRoles.Role.MorphlingSample", "Sample"),
        };
        Info($"[Morphling] Button shows {english}");
        OverrideSprite((shown == 0 ? BorAssets.MorphlingSampleButton : BorAssets.MorphlingMorphButton).LoadAsset());
        OverrideName(MiraLocaleManager.Get(key, english));
    }

    // The sampled player in the button (BOR setButtonTargetDisplay): own colours, skin and hat, no name. During the morph
    // with the unmorph button, the Morphling's own look, the one the unmorph gives back.
    private void UpdateSampleDisplay()
    {
        var shownPlayer = BorMorphling.Sampled;
        if (!shownPlayer && _morphing && CanUnmorph)
            shownPlayer = PlayerControl.LocalPlayer;
        var data = shownPlayer ? shownPlayer!.Data : null;
        var wanted = data != null ? data.PlayerId : byte.MaxValue;
        if (wanted == _displayedId && (_display || wanted == byte.MaxValue))
        {
            FadeSampleDisplay();
            return;
        }

        if (_display)
            UnityEngine.Object.Destroy(_display!.gameObject);
        _display = null;
        _displayedId = wanted;
        if (data == null || !Button || !HudManager.InstanceExists) return;

        Info($"[Morphling] Sample shown in the button: {data.PlayerName}");
        Button!.cooldownTimerText.transform.localPosition = new Vector3(0f, 0f, -1f); // Before the player
        _display = UnityEngine.Object.Instantiate(HudManager.Instance.IntroPrefab.PlayerPrefab, Button.transform);
        _display.UpdateFromPlayerOutfit(data.DefaultOutfit, PlayerMaterial.MaskType.None, false, false, null, false);
        _display.cosmetics.nameText.text = string.Empty;
        _display.transform.localPosition = new Vector3(0f, 0.22f, -0.01f);
        _display.transform.localScale = Vector3.one * 0.33f;
        _display.gameObject.SetActive(true);
        _displayFaded = null;
        FadeSampleDisplay();
    }

    // Greyed as the button when it cannot be used (ActionButton.SetDisabled: Palette.DisabledClear).
    private void FadeSampleDisplay()
    {
        if (!_display || !Button) return;

        var faded = !Button!.CanInteract();
        if (faded == _displayFaded) return;

        _displayFaded = faded;
        var alpha = faded ? Palette.DisabledClear.a : 1f;
        foreach (var sprite in _display!.GetComponentsInChildren<SpriteRenderer>(true))
            sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, alpha);
    }

    // Sample (nothing sampled), morph (a sample, or morphing without unmorph), unmorph (morphing, option on).
    private int GetShown()
    {
        if (_morphing && CanUnmorph) return 2;
        if (_morphing || BorMorphling.Sampled) return 1;

        return 0;
    }

    private static bool CanUnmorph => OptionGroupSingleton<MorphlingOptions>.Instance.CanUnmorph;

    // A click during the morph ends it (option, TOU-Mira 1.7.9 Unmorph): MiraAPI then ends the effect and starts the
    // cooldown (OnEffectEnd).
    public override bool IsEffectCancellable() => _morphing && CanUnmorph && BorMorphling.IsMorphed(PlayerControl.LocalPlayer);

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Morphling] Button clicked: sample {(BorMorphling.Sampled ? BorMorphling.Sampled!.Data.PlayerName : "none")}, target {(Target ? Target!.Data.PlayerName : "none")}");
        var sampled = BorMorphling.Sampled;
        if (sampled)
        {
            BorMorphling.Sampled = null;
            _morphing = true;
            _sampling = false;
            BorSounds.Play("morphlingMorph");
            BorMorphling.RpcMorph(local, sampled!.PlayerId, OptionGroupSingleton<MorphlingOptions>.Instance.Duration.Value);
            return;
        }

        _morphing = false;
        _sampling = true;
        BorMorphling.Sampled = Target;
        BorSounds.Play("morphlingSample");
        Info($"[Morphling] Sampled {Target!.Data.PlayerName}");

        // Notification of the sample (TOU-Mira 1.7.9).
        var text = string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Morphling.Sampled", "You sampled {0}"), Target!.Data.PlayerName);
        Helpers.CreateAndShowNotification($"<b>{text}</b>", Color.white, new Vector3(0f, 1f, -20f));
    }

    public override void OnEffectEnd()
    {
        Info($"[Morphling] Effect over (sampling {_sampling}, morphing {_morphing}, sample {(BorMorphling.Sampled ? "kept" : "none")})");

        // End of the sample: no cooldown, the morph can follow at once (BOR sets the cooldown only after the morph).
        // The end of a morph keeps the cooldown, even when the morph itself ended a moment before (_morphing false).
        if (_sampling)
        {
            _sampling = false;
            SetTimer(0f);
            return;
        }

        // Ended by a click (unmorph) before its time: everyone puts the look back.
        if (_morphing && BorMorphling.IsMorphed(PlayerControl.LocalPlayer))
        {
            Info("[Morphling] Unmorph before the end");
            BorMorphling.RpcUnmorph(PlayerControl.LocalPlayer);
        }

        // The morph is over: play the sound as BOR does when nothing is sampled.
        BorSounds.Play("morphlingMorph");
    }
}
