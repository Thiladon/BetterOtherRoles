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
///     Drag / drop button of the Undertaker (BetterOtherRoles 1.7.1 undertakerDragButton, <see cref="BorUndertaker"/>):
///     drags the closest body not reported (at 2/3 of a unit, red outline), then drops it (green outline) when it is in
///     the report distance with nothing in between. After a drop, the cooldown of <see cref="UndertakerOptions.DragCooldown"/>
///     (TOU-Mira 1.7.9); none to drop.
/// </summary>
public sealed class UndertakerDragButton : BorTargetButton<DeadBody>
{
    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    // Distance to take a body (BetterOtherRoles 1.7.1 setDeadTarget(2f / 3f), which adds 0.1).
    private const float DragDistance = (2f / 3f) + 0.1f;

    private bool _showsDrop;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.UndertakerDrag", "Drag");

    // None once a body is taken: it may be dropped at once (MiraAPI sets the cooldown after each click).
    public override float Cooldown => IsDragging ? 0f : OptionGroupSingleton<UndertakerOptions>.Instance.DragCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<UndertakerOptions>.Instance.DragStartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.UndertakerDrag;

    public override Color TextOutlineColor => BorColors.Undertaker;

    public override LoadableAsset<Sprite> Sprite => BorAssets.UndertakerDragButton;

    public override float Distance => DragDistance;

    private static bool IsDragging => BorUndertaker.IsDragging(PlayerControl.LocalPlayer);

    public override bool Enabled(RoleBehaviour? role) => role is UndertakerRole;

    // The body dragged, else the closest body not reported nor dragged, with nothing in between.
    public override DeadBody? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        var dragged = BorUndertaker.GetDragged(local);
        if (dragged) return dragged;

        var position = local.GetTruePosition();
        DeadBody? closest = null;
        var closestDistance = float.MaxValue;
        foreach (var collider in Physics2D.OverlapCircleAll(position, Distance, Constants.PlayersOnlyMask))
        {
            if (!collider || !collider.CompareTag("DeadBody")) continue;

            var body = collider.GetComponent<DeadBody>();
            if (!body || body.Reported || BorUndertaker.IsDraggedByAnyone(body)) continue;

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

        var color = IsDragging ? Color.green : BorColors.Undertaker;
        foreach (var renderer in Target!.bodyRenderers)
        {
            if (!renderer) continue;

            renderer.material.SetFloat(OutlineId, active ? 1f : 0f);
            renderer.material.SetColor(OutlineColorId, color);
        }
    }

    public override bool CanUse()
    {
        if (!base.CanUse() || !PlayerControl.LocalPlayer.CanMove || PlayerControl.LocalPlayer.Data.IsDead) return false;

        return !IsDragging || CanDrop(Target!);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // Drag or drop, as the state changes (also when the body is dropped by a meeting or gone).
        var dragging = IsDragging;
        if (dragging == _showsDrop) return;

        Info($"[Undertaker] Button shows {(dragging ? "Drop" : "Drag")}");
        _showsDrop = dragging;
        OverrideSprite((dragging ? BorAssets.UndertakerDropButton : BorAssets.UndertakerDragButton).LoadAsset());
        OverrideName(dragging
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.UndertakerDrop", "Drop")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.UndertakerDrag", "Drag"));
    }

    protected override void OnClick()
    {
        Info($"[Undertaker] Drag button clicked: target body {(Target ? Target!.ParentId.ToString(BetterOtherRolesPlugin.Culture) : "none")}, dragging {IsDragging}");
        if (!Target) return;

        var local = PlayerControl.LocalPlayer;
        var body = Target!;
        ResetTarget();
        if (BorUndertaker.IsDragging(local))
        {
            BorUndertaker.RpcDrop(local, body.transform.position);
        }
        else
        {
            BorUndertaker.RpcDrag(local, body.ParentId);
        }
    }

    // The body in the report distance, with nothing in between (BetterOtherRoles 1.7.1 UndertakerCanDropTarget).
    private static bool CanDrop(DeadBody body)
    {
        var local = PlayerControl.LocalPlayer;
        var position = local.GetTruePosition();
        return body && body.myCollider.enabled && Vector2.Distance(position, body.TruePosition) <= local.MaxReportDistance &&
               !PhysicsHelpers.AnythingBetween(position, body.TruePosition, Constants.ShipAndObjectsMask, false);
    }
}
