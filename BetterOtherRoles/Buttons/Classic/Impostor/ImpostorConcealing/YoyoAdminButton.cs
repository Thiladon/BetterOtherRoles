using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Admin table of the Yo-Yo (BetterOtherRoles 1.7.1 yoyoAdminTableButton): opens the admin map of the game; the
///     cooldown starts when the map is closed. Has no target.
/// </summary>
public sealed class YoyoAdminButton : BorTargetButton<PlayerControl>
{
    private LoadableAsset<Sprite>? _sprite;
    private byte _spriteMap = byte.MaxValue;
    private bool _mapWasOpen;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.YoyoAdmin", "Admin");

    public override float Cooldown => OptionGroupSingleton<YoyoOptions>.Instance.AdminCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<YoyoOptions>.Instance.AdminStartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.YoyoAdmin;

    public override Color TextOutlineColor => BorColors.Yoyo;

    // Admin button of the map, as the game shows it (BetterOtherRoles 1.7.1 Hacker.getAdminSprite).
    public override LoadableAsset<Sprite> Sprite
    {
        get
        {
            var map = BorMapUtils.CurrentMapId;
            if (_sprite != null && _spriteMap == map) return _sprite;

            var name = map switch
            {
                1 => ImageNames.MIRAAdminButton,
                2 => ImageNames.PolusAdminButton,
                4 => ImageNames.AirshipAdminButton,
                _ => ImageNames.AdminMapButton,
            };
            var settings = HudManager.Instance.UseButton.fastUseSettings[name];
            _spriteMap = map;
            _sprite = new LoadableAssetWrapper<Sprite>(BorSpriteUtils.ToStandalone(settings.Image));
            return _sprite;
        }
    }

    public override bool Enabled(RoleBehaviour? role) =>
        role is YoyoRole && OptionGroupSingleton<YoyoOptions>.Instance.HasAdminTable;

    public override PlayerControl? GetTarget() => null;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return local && local.Data != null && !local.Data.IsDead && !MeetingHud.Instance && !MapOpen();
    }

    public override bool CanClick() => Timer <= 0f && CanUse();

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The button was made in the lobby, maybe before the options or for another map: the admin button of this map.
        if (_spriteMap != BorMapUtils.CurrentMapId)
        {
            Info($"[Yoyo] Admin button sprite for map {BorMapUtils.CurrentMapId} (was {_spriteMap})"); // Development Debug Log
            OverrideSprite(Sprite.LoadAsset());
        }

        // The cooldown starts when the map is closed.
        var open = MapOpen();
        if (open)
            Timer = Cooldown;

        if (open != _mapWasOpen)
            Info($"[Yoyo] Admin map {(open ? "opened" : "closed")}");

        _mapWasOpen = open;
    }

    protected override void OnClick()
    {
        Info("[Yoyo] Admin table opened");
        HudManager.Instance.InitMap();
        MapBehaviour.Instance.ShowCountOverlay(allowedToMove: true, showLivePlayerPosition: true, includeDeadBodies: true);
    }

    private static bool MapOpen() => MapBehaviour.Instance && MapBehaviour.Instance.IsOpen;
}
