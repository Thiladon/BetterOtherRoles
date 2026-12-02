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
///     Clean button of the Cleaner (BetterOtherRoles 1.7.1 cleanerCleanButton): cleans the closest body not reported yet,
///     in the report distance and with nothing in between (<see cref="BorCleaner"/>). It shares the kill timer: a clean
///     sets both to <see cref="CleanerOptions.Cooldown"/>, and the button follows the kill timer
///     (<see cref="BorCleaner.SetKillTimerPostfix"/>).
/// </summary>
public sealed class CleanerCleanButton : BorTargetButton<DeadBody>
{
    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.CleanerClean", "Clean");

    public override float Cooldown => OptionGroupSingleton<CleanerOptions>.Instance.Cooldown.Value;

    // Set from the kill timer as soon as it runs (BorCleaner): the kill start cooldown.
    public override float InitialCooldown => Cooldown;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.CleanerClean;

    public override Color TextOutlineColor => BorColors.Cleaner;

    public override LoadableAsset<Sprite> Sprite => BorAssets.CleanerCleanButton;

    // The report distance of the game.
    public override float Distance => PlayerControl.LocalPlayer.MaxReportDistance;

    // Counts down with the kill timer of the impostors (paused as it is).
    protected override bool FollowsKillTimer => true;

    public override bool Enabled(RoleBehaviour? role) => role is CleanerRole;

    // The closest body not reported (nor cleaned), with nothing in between (BetterOtherRoles 1.7.1).
    public override DeadBody? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        var position = local.GetTruePosition();
        DeadBody? closest = null;
        var closestDistance = float.MaxValue;
        foreach (var collider in Physics2D.OverlapCircleAll(position, Distance, Constants.PlayersOnlyMask))
        {
            if (!collider || !collider.CompareTag("DeadBody")) continue;

            var body = collider.GetComponent<DeadBody>();
            if (!body || body.Reported) continue;
            if (BorUndertaker.IsDraggedByAnyone(body)) continue;

            var distance = Vector2.Distance(position, body.TruePosition);
            if (distance > Distance || distance >= closestDistance) continue;
            if (PhysicsHelpers.AnythingBetween(position, body.TruePosition, Constants.ShipAndObjectsMask, false)) continue;

            closest = body;
            closestDistance = distance;
        }

        return closest;
    }

    public override void SetOutline(bool active)
    {
        if (!Target) return;

        foreach (var renderer in Target!.bodyRenderers)
        {
            if (!renderer) continue;

            renderer.material.SetFloat(OutlineId, active ? 1f : 0f);
            renderer.material.SetColor(OutlineColorId, BorColors.Cleaner);
        }
    }

    public override bool CanUse() => base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead;

    protected override void OnClick()
    {
        Info($"[Cleaner] Clean button clicked: target body {(Target ? Target!.ParentId.ToString(BetterOtherRolesPlugin.Culture) : "none")}");
        if (!Target) return;

        BorCleaner.RpcClean(PlayerControl.LocalPlayer, Target!.ParentId);

        // One cooldown for the clean and the kill (BetterOtherRoles 1.7.1); the game keeps the kill timer under the
        // kill cooldown, and the button follows it.
        var local = PlayerControl.LocalPlayer;
        local.killTimer = Cooldown;
        Info($"[Cleaner] Kill timer and clean cooldown set to {Cooldown}");
        BorSounds.Play("cleanerClean");
        ResetTarget();
    }
}
