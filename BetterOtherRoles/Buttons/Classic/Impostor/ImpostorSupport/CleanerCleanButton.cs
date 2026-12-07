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
///     in range and with nothing in between (<see cref="BorCleaner"/>). It shares the kill timer: a clean sets both to
///     <see cref="CleanerOptions.Cooldown"/>, and the button follows the kill timer
///     (<see cref="BorCleaner.SetKillTimerPostfix"/>). Ideas of the Janitor of TOU-Mira 1.7.9, BetterOtherRoles 1.7.1 by
///     default: limited uses, and a clean that takes some time, canceled (no cooldown, use given back) when the body
///     leaves the range or the Cleaner moves (each by its option), dies, or a meeting starts.
/// </summary>
public sealed class CleanerCleanButton : BorTargetButton<DeadBody>
{
    private static readonly int OutlineId = Shader.PropertyToID("_Outline");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    // Largest move allowed while the Cleaner must stay still (the true position shifts a little at rest).
    private const float StillTolerance = 0.05f;

    // Body being cleaned while the effect runs, and where the Cleaner stood when it started.
    private DeadBody? _cleaningBody;
    private Vector2 _startPosition;

    private static CleanerOptions Options => OptionGroupSingleton<CleanerOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.CleanerClean", "Clean");

    public override float Cooldown => Options.Cooldown.Value * Modules.Modifiers.BorMini.CooldownMultiplier(PlayerControl.LocalPlayer);

    // Set from the kill timer as soon as it runs (BorCleaner): the kill start cooldown.
    public override float InitialCooldown => Cooldown;

    // 0: an instant clean (BetterOtherRoles 1.7.1).
    public override float EffectDuration => Options.Duration.Value;

    // 0: no limit (BetterOtherRoles 1.7.1).
    public override int MaxUses => (int)Options.Uses.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.CleanerClean;

    public override Color TextOutlineColor => BorColors.Cleaner;

    public override LoadableAsset<Sprite> Sprite => BorAssets.CleanerCleanButton;

    // The report distance of the game (BetterOtherRoles 1.7.1), or a kill distance (option).
    public override float Distance => Options.Distance(PlayerControl.LocalPlayer);

    // Counts down with the kill timer of the impostors (paused as it is).
    protected override bool FollowsKillTimer => true;

    public override bool Enabled(RoleBehaviour? role) => role is CleanerRole;

    // The closest body not reported (nor cleaned), with nothing in between (BetterOtherRoles 1.7.1); while cleaning,
    // only the body being cleaned.
    public override DeadBody? GetTarget()
    {
        if (EffectActive) return _cleaningBody;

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

    public override bool CanUse()
    {
        // Lit while cleaning, under the shadow of the time left (as the Arsonist).
        if (EffectActive) return true;

        return base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead;
    }

    public override void ClickHandler()
    {
        if (EffectActive) return;

        base.ClickHandler();
    }

    protected override void OnClick()
    {
        Info($"[Cleaner] Clean button clicked: target body {(Target ? Target!.ParentId.ToString(BetterOtherRolesPlugin.Culture) : "none")}, duration {EffectDuration} s, range {Options.Range.Value} ({Distance}), uses {(LimitedUses ? $"{UsesLeft}/{MaxUses} left" : "no limit")}");
        if (!Target) return;

        // Instant (BetterOtherRoles 1.7.1).
        if (!HasEffect)
        {
            Clean(Target!);
            return;
        }

        _cleaningBody = Target;
        _startPosition = PlayerControl.LocalPlayer.GetTruePosition();
        Info($"[Cleaner] Cleaning starts on body {_cleaningBody!.ParentId} (stay in range {Options.MustStayInRange.Value}, stay still {Options.MustStayStill.Value})");
        // The body fades out for everyone over the time to clean.
        BorCleaner.RpcStartFade(PlayerControl.LocalPlayer, _cleaningBody!.ParentId, EffectDuration);
        OverrideName(MiraLocaleManager.Get("BetterOtherRoles.Role.CleanerCleaning", "Cleaning..."));
    }

    public override void OnEffectEnd()
    {
        var body = _cleaningBody;
        _cleaningBody = null;
        OverrideName(Name);
        Info($"[Cleaner] Cleaning over: body {(body ? body!.ParentId.ToString(BetterOtherRolesPlugin.Culture) : "gone")}");
        if (body) Clean(body!);
    }

    // Cleans the body: one cooldown for the clean and the kill (BetterOtherRoles 1.7.1); the game keeps the kill timer
    // under the kill cooldown, and the button follows it.
    private void Clean(DeadBody body)
    {
        BorCleaner.RpcClean(PlayerControl.LocalPlayer, body.ParentId);

        PlayerControl.LocalPlayer.killTimer = Cooldown;
        Timer = Cooldown;
        Info($"[Cleaner] Kill timer and clean cooldown set to {Cooldown}");
        BorSounds.Play("cleanerClean");
        ResetTarget();
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        if (!EffectActive) return;

        var reason = CancelReason(playerControl);
        if (reason == null) return;

        Info($"[Cleaner] Cleaning canceled ({reason}): no cooldown{(LimitedUses ? ", use given back" : string.Empty)}");
        // The body shows fully again, for everyone.
        if (_cleaningBody) BorCleaner.RpcCancelFade(playerControl, _cleaningBody!.ParentId);
        _cleaningBody = null;
        EffectActive = false;
        Timer = 0f;
        OverrideName(Name);
        if (!LimitedUses) return;

        UsesLeft++;
        Button?.SetUsesRemaining(UsesLeft);
    }

    // Why the clean stops before its end, null while it goes on.
    private string? CancelReason(PlayerControl local)
    {
        if (local.Data == null || local.Data.IsDead) return "Cleaner dead";
        if (MeetingHud.Instance) return "meeting";

        var body = _cleaningBody;
        if (!body || body!.Reported) return "body reported or gone";
        if (BorUndertaker.IsDraggedByAnyone(body)) return "body dragged";

        var position = local.GetTruePosition();
        if (Options.MustStayInRange.Value && Vector2.Distance(position, body.TruePosition) > Distance) return "body out of range";
        if (Options.MustStayStill.Value && Vector2.Distance(position, _startPosition) > StillTolerance) return "Cleaner moved";

        return null;
    }
}
