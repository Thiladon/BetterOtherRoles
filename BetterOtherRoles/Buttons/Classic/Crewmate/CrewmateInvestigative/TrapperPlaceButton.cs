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
///     Trap button of the Trapper (BetterOtherRoles 1.7.1 trapperButton): a trap where it stands, one charge each; the
///     charges in the name.
/// </summary>
public sealed class TrapperPlaceButton : BorTargetButton<PlayerControl>
{
    private static TrapperOptions Options => OptionGroupSingleton<TrapperOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.TrapperPlace", "Place Trap");

    public override float Cooldown => Options.Cooldown.Value;

    public override float InitialCooldown => Options.StartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.TrapperPlace;

    public override Color TextOutlineColor => BorColors.Trapper;

    public override LoadableAsset<Sprite> Sprite => BorAssets.TrapperPlaceButton;

    public override bool Enabled(RoleBehaviour? role) => role is TrapperRole;

    // No target: the trap goes where the Trapper stands.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        OverrideName($"{Name} ({BorTrapper.Charges}/{(int)Options.MaxCharges.Value})");
        return base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead && BorTrapper.Charges > 0;
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Trapper] Trap button clicked at {(Vector2)local.transform.position}, {BorTrapper.Charges} charge(s)");
        BorTrapper.RpcSetTrap(local, local.transform.position);
        BorSounds.Play("trapperTrap");
    }
}
