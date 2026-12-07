using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Kills;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Utilities;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Networking;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Bite button of the Vampire (BetterOtherRoles 1.7.1 vampireKillButton, <see cref="BorVampire"/>): the player
///     bitten dies when the delay is over (the effect of the button), or at the start of a meeting. Near a garlic the
///     button kills at once (with <see cref="VampireOptions.CanKillNearGarlics"/>), else it is greyed.
/// </summary>
public sealed class VampireBiteButton : BorTargetButton<PlayerControl>, IBorKillButton
{
    private Sprite? _killSprite;
    private bool _nearGarlic;
    private bool _instantKill;
    private bool _showsKill;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.VampireBite", "Bite");

    public override float Cooldown =>
        OptionGroupSingleton<VampireOptions>.Instance.Cooldown.Value * Modules.Modifiers.BorMini.CooldownMultiplier(PlayerControl.LocalPlayer);

    // When the game starts. MiraAPI then uses Cooldown after each click and after meetings.
    public override float InitialCooldown => OptionGroupSingleton<VampireOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<VampireOptions>.Instance.KillDelay.Value;

    // No delay for a kill near a garlic.
    public override bool HasEffect => !_instantKill && EffectDuration > 0f;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Same key as the impostors' kill button (Rewired action Kill), as in BetterOtherRoles 1.7.1 (ActionSecondary).
    public override BaseKeybind Keybind => VanillaKeybinding<KillButton>.Instance;

    protected override bool FollowsKillTimer => true;

    public override Color TextOutlineColor => BorColors.Vampire;

    public override LoadableAsset<Sprite> Sprite => BorAssets.VampireBiteButton;

    // Same distance as the impostors' kill distance.
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is VampireRole;

    public override PlayerControl? GetTarget()
    {
        // Never an impostor nor the Spy, unless the impostors can kill anyone with a Spy in the game (BOR
        // vampireSetTarget); a player in a vent with the option only.
        return PlayerControl.LocalPlayer.GetClosestPlayer(BorSpy.IncludeImpostorTargets, Distance, predicate: x =>
            BorVentKills.CanTarget(PlayerControl.LocalPlayer, x) && BorSpy.IsImpostorTarget(x));
    }

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Vampire));
    }

    public override bool CanUse()
    {
        var usable = base.CanUse();
        _nearGarlic = Target && BorVampire.IsNearGarlic(Target);
        return usable && (!_nearGarlic || OptionGroupSingleton<VampireOptions>.Instance.CanKillNearGarlics);
    }

    // The button shows the kill of the game near a garlic, the bite elsewhere (BetterOtherRoles 1.7.1).
    protected override void FixedUpdate(PlayerControl playerControl)
    {
        var showsKill = _nearGarlic && OptionGroupSingleton<VampireOptions>.Instance.CanKillNearGarlics;
        if (showsKill == _showsKill) return;

        Info($"[Vampire] Button shows {(showsKill ? "Kill" : "Bite")}");
        _showsKill = showsKill;
        if (!_killSprite)
            _killSprite = BorSpriteUtils.ToStandalone(HudManager.Instance.KillButton.graphic.sprite);

        OverrideSprite(showsKill ? _killSprite! : BorAssets.VampireBiteButton.LoadAsset());
        OverrideName(showsKill
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.VampireKill", "Kill")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.VampireBite", "Bite"));
    }

    protected override void OnClick()
    {
        if (!Target) return;

        var local = PlayerControl.LocalPlayer;
        var target = Target!;
        _nearGarlic = BorVampire.IsNearGarlic(target);
        _instantKill = _nearGarlic;
        Info($"[Vampire] Click on {target.Data.PlayerName}: near garlic {_nearGarlic}, {(_instantKill ? "kill" : "bite")}, delay {EffectDuration}, in vent {target.inVent}");
        if (_instantKill)
        {
            local.RpcCustomMurder(target, MeetingCheck.OutsideMeeting);
        }
        else
        {
            BorVampire.RpcSetBitten(local, target.PlayerId);
            BorSounds.Play("vampireBite");
        }

        ResetTarget();
    }

    public override void OnEffectEnd()
    {
        BorVampire.FinishBite(PlayerControl.LocalPlayer);
    }
}
