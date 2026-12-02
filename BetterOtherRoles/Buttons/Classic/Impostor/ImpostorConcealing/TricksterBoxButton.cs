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
///     Place box button of the Trickster (BetterOtherRoles 1.7.1 placeJackInTheBoxButton): puts a box where the
///     Trickster stands, until all of them are placed (lobby option, 3 by default) (<see cref="BorTrickster"/>).
/// </summary>
public sealed class TricksterBoxButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.TricksterBox", "Place Box");

    public override float Cooldown => OptionGroupSingleton<TricksterOptions>.Instance.BoxCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<TricksterOptions>.Instance.BoxStartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.TricksterBox;

    public override Color TextOutlineColor => BorColors.Trickster;

    public override LoadableAsset<Sprite> Sprite => BorAssets.TricksterBoxButton;

    public override bool Enabled(RoleBehaviour? role) => role is TricksterRole && !BorTrickster.LimitReached;

    // No target: the player itself.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse() => base.CanUse() && PlayerControl.LocalPlayer.CanMove && !BorTrickster.LimitReached;

    protected override void OnClick()
    {
        var position = (Vector2)PlayerControl.LocalPlayer.transform.position;
        Info($"[Trickster] Place box clicked at {position}");
        BorTrickster.RpcPlaceBox(PlayerControl.LocalPlayer, position);
        BorSounds.Play("tricksterPlaceBox");
    }
}
