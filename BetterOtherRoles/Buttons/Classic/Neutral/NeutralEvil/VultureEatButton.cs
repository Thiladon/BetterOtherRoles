using BetterOtherRoles.Assets;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Eat button of the Vulture (BetterOtherRoles 1.7.1 vultureEatButton): eats the closest body not reported yet, in
///     the report distance and with nothing in between (<see cref="BorVulture"/>).
/// </summary>
public sealed class VultureEatButton : BorTargetButton<DeadBody>
{
    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.VultureEat", "Eat");

    public override float Cooldown => OptionGroupSingleton<VultureOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<VultureOptions>.Instance.StartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.VultureEat;

    public override Color TextOutlineColor => BorColors.Vulture;

    public override LoadableAsset<Sprite> Sprite => BorAssets.VultureEatButton;

    // The report distance of the game.
    public override float Distance => PlayerControl.LocalPlayer.MaxReportDistance;

    public override bool Enabled(RoleBehaviour? role) => role is VultureRole;

    // The closest body not reported (nor eaten), with nothing in between (BetterOtherRoles 1.7.1).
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
            renderer.material.SetColor(OutlineColorId, BorColors.Vulture);
        }
    }

    public override bool CanUse() => base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead;

    protected override void OnClick()
    {
        Info($"[Vulture] Eat button clicked: target body {(Target ? Target!.ParentId.ToString(BetterOtherRolesPlugin.Culture) : "none")}");
        if (!Target) return;

        BorVulture.RpcEat(PlayerControl.LocalPlayer, Target!.ParentId);
        BorSounds.Play("vultureEat");
        ResetTarget();
    }
}
