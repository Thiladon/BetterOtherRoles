using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Question button of the Medium (BetterOtherRoles 1.7.1 mediumButton): questions the closest soul for
///     <see cref="MediumOptions.Duration"/>; moving away from it stops the questioning, its cooldown ready again.
/// </summary>
public sealed class MediumQuestionButton : BorTargetButton<PlayerControl>
{
    private byte? _asked;

    private static MediumOptions Options => OptionGroupSingleton<MediumOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.MediumQuestion", "Question");

    public override float Cooldown => Options.Cooldown.Value;

    public override float InitialCooldown => Options.StartCooldown.Value;

    public override float EffectDuration => Options.Duration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.MediumQuestion;

    public override Color TextOutlineColor => BorColors.Medium;

    public override LoadableAsset<Sprite> Sprite => BorAssets.MediumQuestionButton;

    public override bool Enabled(RoleBehaviour? role) => role is MediumRole;

    // No player target: the soul is found on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse() =>
        base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead && BorMedium.GetTarget() != null;

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // Away from the soul: the questioning stops (BOR).
        if (!EffectActive || _asked == null || BorMedium.GetTarget() == _asked) return;

        Info($"[Medium] Questioning of {_asked} stopped: moved away");
        _asked = null;
        EffectActive = false;
        Timer = 0f;
    }

    protected override void OnClick()
    {
        _asked = BorMedium.GetTarget();
        Info($"[Medium] Question button clicked: soul {_asked}, duration {EffectDuration}");
        if (_asked == null) return;

        BorSounds.Play("mediumAsk");
        if (EffectDuration <= 0f) Answer();
    }

    public override void OnEffectEnd() => Answer();

    private void Answer()
    {
        if (_asked != null) BorMedium.Question(_asked.Value);
        _asked = null;
    }
}
