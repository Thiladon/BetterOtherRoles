using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Garlic button (BetterOtherRoles 1.7.1 garlicButton): every living player, whatever its role, may place one
///     garlic per game where it stands, when the Vampire can spawn (<see cref="BorVampire.GarlicsActive"/>). The
///     Vampire cannot bite near it.
/// </summary>
public sealed class GarlicButton : CustomActionButton
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.Garlic", "Garlic");

    public override float Cooldown => 0f;

    public override float InitialCooldown => 0f;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.PlaceGarlic;

    public override Color TextOutlineColor => Color.white;

    public override LoadableAsset<Sprite> Sprite => BorAssets.GarlicButton;

    public override bool Enabled(RoleBehaviour? role)
    {
        var local = PlayerControl.LocalPlayer;
        return BorVampire.GarlicsActive && !BorVampire.LocalPlacedGarlic && local && local.Data != null && !local.Data.IsDead;
    }

    protected override void OnClick()
    {
        var position = (Vector2)PlayerControl.LocalPlayer.transform.position;
        Info($"[Vampire] Garlic button clicked at {position}");
        BorVampire.RpcPlaceGarlic(PlayerControl.LocalPlayer, position);
        BorSounds.Play("garlic");
    }
}
