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
    private bool _showsMorph;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.MorphlingSample", "Sample");

    public override float Cooldown => OptionGroupSingleton<MorphlingOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<MorphlingOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => _morphing ? OptionGroupSingleton<MorphlingOptions>.Instance.Duration.Value : SampleEffect;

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
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || !local.CanMove || EffectActive || Timer > 0f) return false;

        return BorMorphling.Sampled || Target;
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The morph is over (time, meeting, death): the sample button again.
        if (_morphing && !BorMorphling.IsMorphed(playerControl))
        {
            Info("[Morphling] Morph over, the button samples again");
            _morphing = false;
        }

        var showsMorph = _morphing || BorMorphling.Sampled;
        if (showsMorph == _showsMorph) return;

        Info($"[Morphling] Button shows {(showsMorph ? "Morph" : "Sample")}");
        _showsMorph = showsMorph;
        OverrideSprite((showsMorph ? BorAssets.MorphlingMorphButton : BorAssets.MorphlingSampleButton).LoadAsset());
        OverrideName(MiraLocaleManager.Get(showsMorph ? "BetterOtherRoles.Role.MorphlingMorph" : "BetterOtherRoles.Role.MorphlingSample", showsMorph ? "Morph" : "Sample"));
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Morphling] Button clicked: sample {(BorMorphling.Sampled ? BorMorphling.Sampled!.Data.PlayerName : "none")}, target {(Target ? Target!.Data.PlayerName : "none")}");
        var sampled = BorMorphling.Sampled;
        if (sampled)
        {
            BorMorphling.Sampled = null;
            _morphing = true;
            BorSounds.Play("morphlingMorph");
            BorMorphling.RpcMorph(local, sampled!.PlayerId, OptionGroupSingleton<MorphlingOptions>.Instance.Duration.Value);
            return;
        }

        _morphing = false;
        BorMorphling.Sampled = Target;
        BorSounds.Play("morphlingSample");
        Info($"[Morphling] Sampled {Target!.Data.PlayerName}");
    }

    public override void OnEffectEnd()
    {
        Info($"[Morphling] Effect over (morphing {_morphing}, sample {(BorMorphling.Sampled ? "kept" : "none")})");
        if (!_morphing) return;

        // The morph is over: play the sound as BOR does when nothing is sampled.
        BorSounds.Play("morphlingMorph");
    }
}
