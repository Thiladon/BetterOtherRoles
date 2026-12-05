using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Medic shield button (BetterOtherRoles 1.7.1): shields the closest player, once per game, at once or after the next
///     meeting (<see cref="BorMedic"/>). No cooldown.
/// </summary>
public sealed class MedicShieldButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.MedicShield", "Shield");

    public override float Cooldown => 0f;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.MedicShield;

    public override Color TextOutlineColor => BorColors.Medic;

    public override LoadableAsset<Sprite> Sprite => BorAssets.MedicShieldButton;

    // The usual distance of the buttons of BOR (setTarget: kill distance).
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is MedicRole;

    public override PlayerControl? GetTarget()
    {
        return BorMedic.HasUsedShield(PlayerControl.LocalPlayer) ? null : PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance);
    }

    public override bool CanUse() => base.CanUse() && !BorMedic.HasUsedShield(PlayerControl.LocalPlayer);

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorMedic.ShieldColor));
    }

    protected override void OnClick()
    {
        var afterMeeting = OptionGroupSingleton<MedicOptions>.Instance.ShieldActivation.Value == MedicShieldActivation.AfterMeeting;
        Info($"[Medic] Shield button clicked: target {(Target ? Target!.Data.PlayerName : "none")}, after the meeting {afterMeeting}");
        if (Target == null) return;

        BorMedic.RpcShield(PlayerControl.LocalPlayer, Target.PlayerId, afterMeeting);
        BorSounds.Play("medicShield");
        ResetTarget();
    }
}
