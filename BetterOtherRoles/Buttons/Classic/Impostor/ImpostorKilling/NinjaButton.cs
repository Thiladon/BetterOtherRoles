using BetterOtherRoles.Assets;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Kills;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Modifiers;
using MiraAPI.Networking;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Mark / assassinate button of the Ninja (BetterOtherRoles 1.7.1 ninjaButton, <see cref="BorNinja"/>): marks the
///     closest player (5 seconds before it can be used again), then goes to it and kills it, leaving a trace at both ends
///     and becoming invisible for a short time.
/// </summary>
public sealed class NinjaButton : BorTargetButton<PlayerControl>, IBorKillButton
{
    // Time before the assassination, after a mark (BetterOtherRoles 1.7.1).
    private const float MarkDelay = 5f;

    private bool _showsKill;
    private bool _markedNow;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.NinjaMark", "Mark");

    public override float Cooldown =>
        OptionGroupSingleton<NinjaOptions>.Instance.Cooldown.Value * Modules.Modifiers.BorMini.CooldownMultiplier(PlayerControl.LocalPlayer);

    public override float InitialCooldown => OptionGroupSingleton<NinjaOptions>.Instance.StartCooldown.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.NinjaMark;

    public override Color TextOutlineColor => BorColors.Ninja;

    public override LoadableAsset<Sprite> Sprite => BorAssets.NinjaMarkButton;

    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is NinjaRole;

    // The marked player once there is one, else the closest player to mark.
    public override PlayerControl? GetTarget()
    {
        var local = PlayerControl.LocalPlayer;
        if (BorNinja.Marked && BorNinja.Marked!.Data != null && !BorNinja.Marked.Data.Disconnected) return BorNinja.Marked;

        // Not a player protected by the shield of the first death: they cannot be marked. Crewmates only, never the Spy,
        // unless the impostors can kill anyone with a Spy in the game (BOR ninjaSetTarget).
        return local.GetClosestPlayer(BorSpy.IncludeImpostorTargets, Distance, predicate: x =>
            BorVentKills.CanTarget(local, x) && !BorSpectators.IsSpectator(x.Data) && !x.HasModifier<FirstKillShieldModifier>() &&
            BorSpy.IsImpostorTarget(x));
    }

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Ninja));
    }

    public override bool CanUse()
    {
        if (!base.CanUse() || !PlayerControl.LocalPlayer.CanMove || PlayerControl.LocalPlayer.Data.IsDead) return false;

        var marked = BorNinja.Marked;
        // Not while the marked player rides a ladder or a platform.
        return !marked || (!marked!.inMovingPlat && !marked.onLadder);
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The delay after a mark, once MiraAPI has set its cooldown.
        if (_markedNow)
        {
            _markedNow = false;
            SetTimer(MarkDelay);
        }

        // Mark or assassinate, as the state changes (also when the mark is cleared by a meeting).
        var marked = (bool)BorNinja.Marked;
        if (marked == _showsKill) return;

        Info($"[Ninja] Button shows {(marked ? "Assassinate" : "Mark")}");
        _showsKill = marked;
        OverrideSprite((marked ? BorAssets.NinjaAssassinateButton : BorAssets.NinjaMarkButton).LoadAsset());
        OverrideName(marked
            ? MiraLocaleManager.Get("BetterOtherRoles.Role.NinjaAssassinate", "Assassinate")
            : MiraLocaleManager.Get("BetterOtherRoles.Role.NinjaMark", "Mark"));
    }

    protected override void OnClick()
    {
        if (!Target) return;

        var local = PlayerControl.LocalPlayer;
        var target = Target!;
        if (!BorNinja.Marked)
        {
            Info($"[Ninja] Marks {target.Data.PlayerName}");
            BorNinja.Marked = target;
            _markedNow = true;
            BorSounds.Play("ninjaMark");
            return;
        }

        Info($"[Ninja] Assassinates {target.Data.PlayerName}: invisible {OptionGroupSingleton<NinjaOptions>.Instance.InvisibleDuration.Value} s");
        BorNinja.Marked = null;
        ResetTarget();
        BorNinja.RpcTrace(local, local.transform.position);
        BorNinja.RpcInvisible(local, true);
        local.RpcCustomMurder(target, MeetingCheck.OutsideMeeting);
        BorNinja.RpcTrace(local, target.transform.position);
    }
}
