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
///     Lights out button of the Trickster (BetterOtherRoles 1.7.1 lightsOutButton): once the boxes are vents, turns the
///     lights off for the crew during <see cref="TricksterOptions.LightsOutDuration"/> (<see cref="BorTrickster"/>).
/// </summary>
public sealed class TricksterLightsOutButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.TricksterLightsOut", "Lights Out");

    public override float Cooldown => OptionGroupSingleton<TricksterOptions>.Instance.LightsOutCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<TricksterOptions>.Instance.LightsOutStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<TricksterOptions>.Instance.LightsOutDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.TricksterLightsOut;

    public override Color TextOutlineColor => BorColors.Trickster;

    public override LoadableAsset<Sprite> Sprite => BorAssets.TricksterLightsOutButton;

    public override bool Enabled(RoleBehaviour? role) => role is TricksterRole && BorTrickster.LimitReached && BorTrickster.Converted;

    // No target: the player itself.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse() => base.CanUse() && PlayerControl.LocalPlayer.CanMove;

    protected override void OnClick()
    {
        Info($"[Trickster] Lights out clicked, duration {EffectDuration} s");
        BorTrickster.RpcLightsOut(PlayerControl.LocalPlayer);
        BorSounds.Play("lighterLight");
    }
}
