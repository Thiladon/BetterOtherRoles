using BetterOtherRoles.Modules.Kills;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Utilities;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Networking;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Thief kill button (BetterOtherRoles 1.7.1 thiefKillButton): kills a killer and steals its role
///     (<see cref="BorThief"/>), otherwise the Thief dies and its target lives.
/// </summary>
public sealed class ThiefKillButton : BorTargetButton<PlayerControl>, IBorKillButton
{
    private LoadableAsset<Sprite>? _sprite;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.ThiefKill", "Kill");

    public override float Cooldown =>
        OptionGroupSingleton<ThiefOptions>.Instance.Cooldown.Value * Modules.Modifiers.BorMini.CooldownMultiplier(PlayerControl.LocalPlayer);

    // When the game starts. MiraAPI then uses Cooldown after each click and after meetings.
    public override float InitialCooldown => OptionGroupSingleton<ThiefOptions>.Instance.StartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Same key as the impostors' kill button (Rewired action Kill), as in BetterOtherRoles 1.7.1 (ActionSecondary).
    public override BaseKeybind Keybind => VanillaKeybinding<KillButton>.Instance;

    protected override bool FollowsKillTimer => true;

    public override Color TextOutlineColor => BorColors.Thief;

    // Vanilla kill button sprite, as in BetterOtherRoles 1.7.1.
    public override LoadableAsset<Sprite> Sprite =>
        _sprite ??= new LoadableAssetWrapper<Sprite>(BorSpriteUtils.ToStandalone(HudManager.Instance.KillButton.graphic.sprite));

    // Same distance as the impostors' kill distance.
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is ThiefRole;

    public override PlayerControl? GetTarget()
    {
        // A player in a vent with the option only.
        return PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, predicate: x => BorVentKills.CanTarget(PlayerControl.LocalPlayer, x));
    }

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Thief));
    }

    protected override void OnClick()
    {
        if (Target == null) return;

        // The role is stolen during the kill, on every client (BorThief.MurderPatch). A shielded target stops the kill
        // before the Thief's own check, as in BetterOtherRoles 1.7.1 (checkMuderAttempt): no suicide, no steal, the
        // Medic's shield fails the kill (BorMedic.BeforeMurderHandler).
        var shielded = BorMedic.IsShielded(Target);
        var victim = shielded || BorThief.CanSteal(Target) ? Target : PlayerControl.LocalPlayer;
        Info($"[Thief] shoots {Target.Data.PlayerName} ({Target.Data.Role.Role}): {(victim == Target ? "steal" : "suicide")}, shielded {shielded} (can kill Sheriff {OptionGroupSingleton<ThiefOptions>.Instance.CanKillSheriff}, in vent {Target.inVent})");
        PlayerControl.LocalPlayer.RpcCustomMurder(victim, MeetingCheck.OutsideMeeting);
        ResetTarget();
    }
}
