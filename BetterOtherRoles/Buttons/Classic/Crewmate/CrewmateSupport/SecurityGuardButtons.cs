using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Utilities;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Screw button of the Security Guard (BetterOtherRoles 1.7.1 securityGuardButton): seals the closest vent, or places
///     a camera where it stands; the screws left in the name. Shown while the screws pay for one of them.
/// </summary>
public sealed class SecurityGuardScrewButton : BorTargetButton<PlayerControl>
{
    private bool? _ventShown;

    private static SecurityGuardOptions Options => OptionGroupSingleton<SecurityGuardOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuardCamera", "Place Camera");

    public override float Cooldown => Options.Cooldown.Value;

    public override float InitialCooldown => Options.StartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.SecurityGuardScrew;

    public override Color TextOutlineColor => BorColors.SecurityGuard;

    public override LoadableAsset<Sprite> Sprite => BorAssets.SecurityGuardCameraButton;

    public override bool Enabled(RoleBehaviour? role) =>
        role is SecurityGuardRole && BorSecurityGuard.Screws >= Mathf.Min((int)Options.VentPrice.Value, (int)Options.CamPrice.Value);

    // No target: the vent is found on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        if (!base.CanUse() || !local.CanMove || local.Data.IsDead) return false;

        var vent = BorSecurityGuard.GetVentTarget();
        UpdateLook(vent != null || !BorSecurityGuard.CanPlaceCameras);
        return vent != null
            ? BorSecurityGuard.Screws >= (int)Options.VentPrice.Value
            : BorSecurityGuard.CanPlaceCameras && BorSecurityGuard.Screws >= (int)Options.CamPrice.Value;
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        var vent = BorSecurityGuard.GetVentTarget();
        Info($"[SecurityGuard] Screw button clicked: vent {(vent ? vent!.Id : -1)}, screws {BorSecurityGuard.Screws}");
        if (vent != null)
            BorSecurityGuard.RpcSealVent(local, vent.Id);
        else if (BorSecurityGuard.CanPlaceCameras)
            BorSecurityGuard.RpcPlaceCamera(local, local.transform.position);
        else
            return;

        BorSounds.Play("securityGuardPlaceCam");
    }

    // The seal or camera look, with the screws left.
    private void UpdateLook(bool vent)
    {
        var name = vent
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuardSeal", "Seal Vent")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuardCamera", "Place Camera");
        OverrideName($"{name} ({BorSecurityGuard.Screws}/{(int)Options.TotalScrews.Value})");
        if (_ventShown == vent) return;

        _ventShown = vent;
        OverrideSprite((vent ? BorAssets.SecurityGuardSealButton : BorAssets.SecurityGuardCameraButton).LoadAsset());
    }
}

/// <summary>
///     Cameras button of the Security Guard once its screws are spent (BetterOtherRoles 1.7.1 securityGuardCamButton): the
///     cameras (the door log on MIRA HQ) from anywhere, for <see cref="SecurityGuardOptions.CamDuration"/>, one charge each.
/// </summary>
public sealed class SecurityGuardCamButton : BorTargetButton<PlayerControl>
{
    private LoadableAsset<Sprite>? _sprite;
    private byte _spriteMap = byte.MaxValue;

    private static SecurityGuardOptions Options => OptionGroupSingleton<SecurityGuardOptions>.Instance;

    private static bool IsMira => BorMapUtils.CurrentMapId == 1;

    public override string Name => IsMira
        ? MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuardDoorLog", "Door Log")
        : MiraLocaleManager.Get("BetterOtherRoles.Role.SecurityGuardCams", "Security");

    public override float Cooldown => Options.Cooldown.Value;

    public override float EffectDuration => Options.CamDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.SecurityGuardCams;

    public override Color TextOutlineColor => BorColors.SecurityGuard;

    // Cameras or door log button of the game (BOR getCamSprite / getLogSprite).
    public override LoadableAsset<Sprite> Sprite
    {
        get
        {
            var map = BorMapUtils.CurrentMapId;
            if (_sprite != null && _spriteMap == map) return _sprite;

            var settings = HudManager.Instance.UseButton.fastUseSettings[map == 1 ? ImageNames.DoorLogsButton : ImageNames.CamsButton];
            _spriteMap = map;
            _sprite = new LoadableAssetWrapper<Sprite>(BorSpriteUtils.ToStandalone(settings.Image));
            return _sprite;
        }
    }

    public override bool Enabled(RoleBehaviour? role) =>
        role is SecurityGuardRole && BorSecurityGuard.Screws < Mathf.Min((int)Options.VentPrice.Value, (int)Options.CamPrice.Value);

    // No target: the button works on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The button was made in the lobby, maybe before the options or for another map: cameras or door log of this map.
        if (_spriteMap == BorMapUtils.CurrentMapId) return;

        Info($"[SecurityGuard] Cameras button sprite for map {BorMapUtils.CurrentMapId} (was {_spriteMap})"); // Development Debug Log
        OverrideSprite(Sprite.LoadAsset());
    }

    public override bool CanUse()
    {
        OverrideName($"{Name} ({BorSecurityGuard.Charges}/{(int)Options.CamMaxCharges.Value})");
        return base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead && BorSecurityGuard.Charges > 0;
    }

    protected override void OnClick()
    {
        var opened = BorSecurityGuard.OpenCameras();
        Info($"[SecurityGuard] Cameras button clicked: opened {opened}, {BorSecurityGuard.Charges} charge(s) left");
    }

    public override void OnEffectEnd()
    {
        Info("[SecurityGuard] Cameras time over");
        BorSecurityGuard.CloseCameras();
    }
}
