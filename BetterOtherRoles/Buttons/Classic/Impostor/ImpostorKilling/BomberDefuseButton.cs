using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Defuse button of the Bomber's bomb (BetterOtherRoles 1.7.1 defuseButton): for any living player within a unit of
///     an active bomb. The player stays close for the defuse duration, then the bomb is defused for everyone
///     (<see cref="BorBomber"/>); moving away cancels it.
/// </summary>
public sealed class BomberDefuseButton : BorTargetButton<PlayerControl>
{
    private bool _cancelled;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.BomberDefuse", "Defuse");

    public override float Cooldown => 0f;

    public override float InitialCooldown => 0f;

    public override float EffectDuration => OptionGroupSingleton<BomberOptions>.Instance.DefuseDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // BetterOtherRoles 1.7.1 ActionDefuseBomb.
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.BomberDefuse;

    public override Color TextOutlineColor => BorColors.Bomber;

    public override LoadableAsset<Sprite> Sprite => BorAssets.BomberDefuseButton;

    // Shown for any living player next to an active bomb (or while defusing). Not a role button: MiraAPI hides a button
    // that is not enabled but never shows it again; the game's buttons are hidden with the report button (meeting,
    // cutscene, minigame).
    public override bool Enabled(RoleBehaviour? role)
    {
        var local = PlayerControl.LocalPlayer;
        if (!role || !local || local.Data == null || local.Data.IsDead || BorSpectators.IsSpectator(local.Data)) return false;

        var enabled = EffectActive || BorBomber.DefusableBomb() != null;
        if (!enabled || !Button || !HudManager.InstanceExists) return enabled;

        // Last in the grid of the right buttons: it takes a new place (above, as in BetterOtherRoles 1.7.1) instead of
        // the place of a button created after it (the Bomber's plant button).
        var transform = Button!.transform;
        if (transform.GetSiblingIndex() != transform.parent.childCount - 1)
        {
            Info($"[Bomber] Defuse button moved last among the right buttons (was {transform.GetSiblingIndex()} of {transform.parent.childCount})");
            transform.SetAsLastSibling();
        }

        Button.ToggleVisible(HudManager.Instance.ReportButton.isActiveAndEnabled);
        return enabled;
    }

    // No target: the button works on the player itself.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
        // Nothing to outline.
    }

    public override bool CanUse() => base.CanUse() && BorBomber.DefusableBomb() != null;

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // Moved away from the bomb (or it is gone) while defusing: canceled.
        if (!EffectActive || BorBomber.DefusableBomb() != null) return;

        Info("[Bomber] Defuse canceled: no bomb in reach");
        _cancelled = true;
        ResetCooldownAndOrEffect();
        _cancelled = false;
    }

    protected override void OnClick()
    {
        Info($"[Bomber] Defuse started on the bomb of {BorBomber.DefusableBomb()}");
    }

    public override void OnEffectEnd()
    {
        if (_cancelled) return;

        var bomber = BorBomber.DefusableBomb();
        Info($"[Bomber] Defuse time over: bomb of {(bomber.HasValue ? bomber.Value.ToString(BetterOtherRolesPlugin.Culture) : "none")}");
        if (!bomber.HasValue) return;

        BorBomber.RpcDefuse(PlayerControl.LocalPlayer, bomber.Value);
    }
}
