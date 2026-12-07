using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Button of the carrier of a bomb to give it to the closest player (BetterOtherRoles 1.7.1 stickyBomberTransferButton,
///     <see cref="BorStickyBomber"/>): shown to the carrier, whatever its role, once it knows about the bomb. It cannot be
///     given back to the Sticky Bomber, unless <see cref="StickyBomberOptions.CanReceiveBomb"/>.
/// </summary>
public sealed class StickyBombTransferButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.StickyBomberTransfer", "Give Bomb");

    // BetterOtherRoles 1.7.1: one second.
    public override float Cooldown => 1f;

    public override float InitialCooldown => 0f;

    public override ButtonLocation Location => ButtonLocation.BottomLeft;

    public override BaseKeybind Keybind => Keybinds.BorKeybinds.StickyBombTransfer;

    public override Color TextOutlineColor => BorColors.StickyBomber;

    public override LoadableAsset<Sprite> Sprite => BorAssets.StickyBombTransferButton;

    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    // Not a role button: it is for the carrier of a bomb. MiraAPI hides a button that is not enabled; the game's buttons
    // are hidden with the report button (meeting, cutscene, minigame).
    public override bool Enabled(RoleBehaviour? role)
    {
        var enabled = BorStickyBomber.LocalMayGive(out _);
        if (enabled && Button && HudManager.InstanceExists)
            Button!.ToggleVisible(HudManager.Instance.ReportButton.isActiveAndEnabled);

        return enabled;
    }

    // Any player, impostors too (BetterOtherRoles 1.7.1 setTarget(false, true)), but not its Sticky Bomber nor the one
    // who gave it, as the options say.
    public override PlayerControl? GetTarget() => BorStickyBomber.FindTarget(true, BorStickyBomber.LocalExcludedTargets());

    public override void SetOutline(bool active)
    {
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.StickyBomber));
    }

    // A shielded player can be aimed at: the shield stops the bomb on click (BorStickyBomber.TryStopByShield).
    public override bool CanUse() => base.CanUse() && BorStickyBomber.LocalMayGive(out _);

    // Stopped by a shield: the button stays ready (it was, to be clicked).
    public override void ClickHandler()
    {
        var stopped = CanClick() && Target && BorStickyBomber.StopsByShield(Target!);
        base.ClickHandler();
        if (stopped) Timer = 0f;
    }

    protected override void OnClick()
    {
        Info($"[StickyBomber] Give button clicked: target {(Target ? Target!.Data.PlayerName : "none")}");
        if (!Target || !BorStickyBomber.LocalMayGive(out var bomberId) || BorStickyBomber.TryStopByShield(Target!)) return;

        BorStickyBomber.RpcGiveBomb(PlayerControl.LocalPlayer, bomberId, Target!.PlayerId);
        BorSounds.Play("trapperTrap");
        ResetTarget();
    }
}
