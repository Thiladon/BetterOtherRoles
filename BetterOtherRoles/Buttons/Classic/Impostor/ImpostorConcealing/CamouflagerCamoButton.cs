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
///     Camouflage button of the Camouflager (BetterOtherRoles 1.7.1 camouflagerButton, <see cref="BorCamouflager"/>):
///     every player is camouflaged for <see cref="CamouflagerOptions.Duration"/>, then the cooldown.
/// </summary>
public sealed class CamouflagerCamoButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.CamouflagerAction", "Camouflage");

    public override float Cooldown => OptionGroupSingleton<CamouflagerOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<CamouflagerOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<CamouflagerOptions>.Instance.Duration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.CamouflagerCamo;

    public override Color TextOutlineColor => BorColors.Camouflager;

    public override LoadableAsset<Sprite> Sprite => BorAssets.CamouflagerCamoButton;

    public override bool Enabled(RoleBehaviour? role) => role is CamouflagerRole;

    // No target: the button works on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        return base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead && !BorCamouflager.IsActive;
    }

    protected override void OnClick()
    {
        Info($"[Camouflager] Camouflage button clicked, duration {EffectDuration}");
        BorSounds.Play("morphlingMorph");
        BorCamouflager.RpcCamouflage(PlayerControl.LocalPlayer, EffectDuration);
    }

    public override void OnEffectEnd()
    {
        Info("[Camouflager] Effect over");
        BorSounds.Play("morphlingMorph");
    }
}
