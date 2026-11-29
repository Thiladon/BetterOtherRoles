using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Utilities;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Vent button of the Jester (TOU-Mira 1.7.9 JesterVentButton), with <see cref="JesterOptions.VentMode"/>: goes into
///     the closest vent and stays in it ("hide": no move to another vent, <see cref="Modules.Roles.BorJester"/>) or moves
///     between vents ("full"), until a click or the end of <see cref="JesterOptions.VentDuration"/> (0: no limit); then
///     the cooldown.
/// </summary>
public sealed class JesterVentButton : BorTargetButton<Vent>
{
    private LoadableAsset<Sprite>? _sprite;

    public override string Name => TranslationController.Instance.GetString(StringNames.VentLabel);

    public override float Cooldown => OptionGroupSingleton<JesterOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<JesterOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<JesterOptions>.Instance.VentDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Same key as the impostors' vent button.
    public override BaseKeybind Keybind => VanillaKeybinding<VentButton>.Instance;

    public override Color TextOutlineColor => BorColors.Jester;

    // Vanilla vent button sprite.
    public override LoadableAsset<Sprite> Sprite =>
        _sprite ??= new LoadableAssetWrapper<Sprite>(BorSpriteUtils.ToStandalone(HudManager.Instance.ImpostorVentButton.graphic.sprite));

    public override bool Enabled(RoleBehaviour? role)
    {
        return role is JesterRole && OptionGroupSingleton<JesterOptions>.Instance.CanVent;
    }

    // The vent the game finds for the impostors' button (the role gets the vent data).
    public override Vent? GetTarget()
    {
        return HudManager.Instance.ImpostorVentButton.currentTarget;
    }

    public override void SetOutline(bool active)
    {
        if (Target)
            Target!.SetOutline(active, true);
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || local.Data == null || local.Data.IsDead || MeetingHud.Instance || HudManager.Instance.Chat.IsOpenOrOpening) return false;

        var target = GetTarget();
        Target = target && IsTargetValid(target) ? target : null;
        return local.inVent || (Timer <= 0 && Target != null);
    }

    public override void ClickHandler()
    {
        if (!CanUse()) return;

        var local = PlayerControl.LocalPlayer;
        if (local.inVent)
        {
            // Out before the end of the time in the vent: the cooldown.
            ExitVent();
            EffectActive = false;
            Timer = Cooldown;
            return;
        }

        if (Target == null) return;

        local.MyPhysics.RpcEnterVent(Target.Id);
        Target.SetButtons(OptionGroupSingleton<JesterOptions>.Instance.VentMode.Value == (int)JesterVentMode.Full);
        if (EffectDuration > 0)
        {
            EffectActive = true;
            Timer = EffectDuration;
        }
        else
        {
            Timer = 0f;
        }
    }

    protected override void OnClick()
    {
        // Handled by ClickHandler.
    }

    public override void OnEffectEnd()
    {
        ExitVent();
    }

    private static void ExitVent()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.inVent || !Vent.currentVent) return;

        local.MyPhysics.RpcExitVent(Vent.currentVent.Id);
    }
}
