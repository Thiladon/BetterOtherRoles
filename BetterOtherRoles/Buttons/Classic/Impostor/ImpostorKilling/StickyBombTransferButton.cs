using BetterOtherRoles.Assets;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Button of the carrier of a bomb to give it to the closest player (BetterOtherRoles 1.7.1 stickyBomberTransferButton,
///     <see cref="BorStickyBomber"/>): shown to the carrier, whatever its role, once it knows about the bomb. Giving it to
///     the Sticky Bomber makes it explode on the carrier at once, unless <see cref="StickyBomberOptions.CanReceiveBomb"/>.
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

    // Any player, impostors too (BetterOtherRoles 1.7.1 setTarget(false, true)).
    public override PlayerControl? GetTarget() => BorStickyBomber.FindTarget(true);

    public override void SetOutline(bool active)
    {
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.StickyBomber));
    }

    public override bool CanUse()
    {
        if (!base.CanUse() || !BorStickyBomber.LocalMayGive(out _)) return false;

        return !Target || OptionGroupSingleton<StickyBomberOptions>.Instance.CanGiveBombToShielded ||
               (!Target!.HasModifier<FirstKillShieldModifier>() && !BorMedic.IsShielded(Target));
    }

    protected override void OnClick()
    {
        Info($"[StickyBomber] Give button clicked: target {(Target ? Target!.Data.PlayerName : "none")}");
        if (!Target || !BorStickyBomber.LocalMayGive(out var bomberId)) return;

        var bomber = GameData.Instance.GetPlayerById(bomberId).Object;
        if (!bomber) return;

        var options = OptionGroupSingleton<StickyBomberOptions>.Instance;
        if (Target == bomber && !options.CanReceiveBomb)
        {
            // Given back to the Sticky Bomber: it explodes at once, on the carrier.
            Info("[StickyBomber] Given back to the Sticky Bomber: explodes on the carrier");
            bomber.RpcCustomMurder(PlayerControl.LocalPlayer, MeetingCheck.OutsideMeeting, resetKillTimer: false, createDeadBody: true, teleportMurderer: false, showKillAnim: false);
            BorStickyBomber.RpcGiveBomb(bomber, byte.MaxValue);
        }
        else
        {
            BorStickyBomber.RpcGiveBomb(bomber, Target!.PlayerId);
            BorSounds.Play("trapperTrap");
        }

        ResetTarget();
    }
}
