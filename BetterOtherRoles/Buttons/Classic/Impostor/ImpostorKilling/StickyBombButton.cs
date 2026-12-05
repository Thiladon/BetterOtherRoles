using BetterOtherRoles.Assets;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Bomb button of the Sticky Bomber (BetterOtherRoles 1.7.1 stickyBomberButton, <see cref="BorStickyBomber"/>): sticks a
///     bomb on the closest player (not an impostor). The button is an effect for the time of the bomb, then the cooldown.
/// </summary>
public sealed class StickyBombButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.StickyBomberAction", "Stick Bomb");

    public override float Cooldown => OptionGroupSingleton<StickyBomberOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<StickyBomberOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<StickyBomberOptions>.Instance.Duration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.StickyBomb;

    public override Color TextOutlineColor => BorColors.StickyBomber;

    public override LoadableAsset<Sprite> Sprite => BorAssets.StickyBombButton;

    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is StickyBomberRole;

    public override PlayerControl? GetTarget() => BorStickyBomber.FindTarget(false);

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.StickyBomber));
    }

    // A player with the shield of the first kill or of a Medic gets no bomb, unless the option allows it.
    public override bool CanUse()
    {
        if (!base.CanUse() || PlayerControl.LocalPlayer.Data.IsDead || BorStickyBomber.HasBomb(PlayerControl.LocalPlayer)) return false;

        return !Target || OptionGroupSingleton<StickyBomberOptions>.Instance.CanGiveBombToShielded ||
               (!Target!.HasModifier<FirstKillShieldModifier>() && !BorMedic.IsShielded(Target));
    }

    protected override void OnClick()
    {
        Info($"[StickyBomber] Bomb button clicked: target {(Target ? Target!.Data.PlayerName : "none")}");
        if (!Target) return;

        BorStickyBomber.RpcGiveBomb(PlayerControl.LocalPlayer, Target!.PlayerId);
        BorSounds.Play("trapperTrap");
        ResetTarget();
    }
}
