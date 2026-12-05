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
///     Plant button of the Bomber (BetterOtherRoles 1.7.1 bomberButton): puts a bomb where the Bomber stands. The
///     button counts down while the bomb is there (active after, then explosion), then the cooldown starts; a defused
///     bomb restarts it at once (<see cref="BorBomber"/>). No other bomb while one is there.
/// </summary>
public sealed class BomberPlantButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.BomberPlant", "Plant");

    public override float Cooldown => OptionGroupSingleton<BomberOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<BomberOptions>.Instance.StartCooldown.Value;

    // The bomb: time before it is active, then its countdown (BetterOtherRoles 1.7.1 EffectDuration).
    public override float EffectDuration =>
        OptionGroupSingleton<BomberOptions>.Instance.ActiveAfter.Value + OptionGroupSingleton<BomberOptions>.Instance.DestructionTime.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.BomberPlant;

    public override Color TextOutlineColor => BorColors.Bomber;

    public override LoadableAsset<Sprite> Sprite => BorAssets.BomberPlantButton;

    public override bool Enabled(RoleBehaviour? role) => role is BomberRole;

    // No target: the button works on the Bomber itself.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
        // Nothing to outline.
    }

    public override bool CanUse() =>
        base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead && !BorBomber.IsPlanted(PlayerControl.LocalPlayer);

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Bomber] Plant button clicked at {local.transform.position}");
        BorSounds.Play("trapperTrap");
        BorBomber.RpcPlant(local, local.transform.position);
    }
}
