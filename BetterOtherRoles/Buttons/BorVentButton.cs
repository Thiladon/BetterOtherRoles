using BetterOtherRoles.Roles;
using BetterOtherRoles.Utilities;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons;

/// <summary>
///     Vent button of a role that is not an impostor (TOU-Mira 1.7.9 JesterVentButton), with the vent mode of the role
///     (<see cref="IBorVentRole"/>): goes into the closest vent and stays in it ("hide": no move to another vent,
///     <see cref="Patches.Roles.VentModePatches"/>) or moves between vents ("full"), until a click or the end of
///     <see cref="CustomActionButton.EffectDuration"/> (0: no limit); then the cooldown.
/// </summary>
[MiraIgnore]
public abstract class BorVentButton : BorTargetButton<Vent>
{
    private LoadableAsset<Sprite>? _sprite;

    /// <summary>
    ///     Gets what the role can do with the vents.
    /// </summary>
    protected abstract BorVentMode Mode { get; }

    public override string Name => TranslationController.Instance.GetString(StringNames.VentLabel);

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Same key as the impostors' vent button.
    public override BaseKeybind Keybind => VanillaKeybinding<VentButton>.Instance;

    // Vanilla vent button sprite.
    public override LoadableAsset<Sprite> Sprite =>
        _sprite ??= new LoadableAssetWrapper<Sprite>(BorSpriteUtils.ToStandalone(HudManager.Instance.ImpostorVentButton.graphic.sprite));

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
        Info($"[VentMode] {GetType().Name} clicked: can use {CanUse()}, in vent {(PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.inVent)}, target vent {(Target ? Target!.Id : -1)}, mode {Mode}, timer {Timer:0.##}");
        if (!CanUse()) return;

        var local = PlayerControl.LocalPlayer;
        if (local.inVent)
        {
            Info($"[VentMode] {GetType().Name}: leaves the vent early, cooldown {Cooldown}");
            // Out before the end of the time in the vent: the cooldown.
            ExitVent();
            EffectActive = false;
            Timer = Cooldown;
            return;
        }

        if (Target == null) return;

        Info($"[VentMode] {GetType().Name}: enters vent {Target.Id}, mode {Mode} (arrows {Mode == BorVentMode.Full}), time in vent {EffectDuration} (0: no limit)");
        local.MyPhysics.RpcEnterVent(Target.Id);
        Target.SetButtons(Mode == BorVentMode.Full);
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
        Info($"[VentMode] {GetType().Name}: time in the vent over, out of the vent");
        ExitVent();
    }

    // The arrows to the other vents are taken away first, as the game does when leaving a vent with its button.
    private static void ExitVent()
    {
        var local = PlayerControl.LocalPlayer;
        if (!local || !local.inVent || !Vent.currentVent) return;

        Vent.currentVent.SetButtons(false);
        local.MyPhysics.RpcExitVent(Vent.currentVent.Id);
    }
}
