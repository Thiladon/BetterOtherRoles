using BetterOtherRoles.Assets;
using BetterOtherRoles.LocalSettings;
using MiraAPI.LocalSettings;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Neutral;
using BetterOtherRoles.Roles.Neutral;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using Rewired;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Neutral;

/// <summary>
///     Douse button of the Arsonist (BetterOtherRoles 1.7.1 arsonistButton): one press, then the Arsonist stays close to
///     its target for the douse duration (canceled when the target moves away; with the local setting
///     <see cref="BorLocalSettingsTab.HoldToDouse"/>, the button is held down the whole time), then the target is doused
///     (<see cref="BorArsonist"/>). Once every living player is doused, the button becomes "Ignite": the Arsonist wins.
/// </summary>
public sealed class ArsonistDouseButton : BorTargetButton<PlayerControl>
{
    // Player being doused while the effect runs.
    private PlayerControl? _douseTarget;

    // The sprite shown ("Ignite" once everyone is doused).
    private bool _ignite;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.ArsonistDouse", "Douse");

    public override float Cooldown => OptionGroupSingleton<ArsonistOptions>.Instance.Cooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<ArsonistOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<ArsonistOptions>.Instance.DouseDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.ArsonistDouse;

    public override Color TextOutlineColor => BorColors.Arsonist;

    public override LoadableAsset<Sprite> Sprite => BorAssets.ArsonistDouseButton;

    // Same distance as the impostors' kill distance.
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is ArsonistRole;

    private static bool EveryoneDoused => BorArsonist.LeftToDouse(PlayerControl.LocalPlayer) == 0;

    // The closest player not doused yet; while dousing, only the player being doused (BOR arsonistSetTarget).
    public override PlayerControl? GetTarget()
    {
        if (EffectActive) return _douseTarget && IsClose(_douseTarget!) ? _douseTarget : null;

        return PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, predicate: x => !BorArsonist.IsDoused(x) && !Modules.Spectators.BorSpectators.IsSpectator(x.Data));
    }

    // The button held down: its key (or the controller button), or the left mouse button over it.
    private bool IsHeld()
    {
        if (Keybind?.RewiredInputAction is { } action && ReInput.isReady && ReInput.players.GetPlayer(0).GetButton(action.id)) return true;
        if (!Input.GetMouseButton(0) || !Button || !Camera.main) return false;

        var collider = Button!.GetComponent<Collider2D>();
        return collider && collider.OverlapPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition));
    }

    private bool IsClose(PlayerControl player) =>
        !player.Data.IsDead && !player.Data.Disconnected &&
        Vector2.Distance(PlayerControl.LocalPlayer.GetTruePosition(), player.GetTruePosition()) <= Distance;

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Arsonist));
    }

    public override bool CanUse()
    {
        // Lit while dousing, under the shadow of the time left (BOR).
        if (EffectActive) return true;

        if (!EveryoneDoused) return base.CanUse();

        // Ignite: anywhere, no target.
        if (Target) ResetTarget();
        return PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead;
    }

    public override void ClickHandler()
    {
        Info($"[Arsonist] Douse button clicked: dousing {EffectActive}, everyone doused {EveryoneDoused}, timer {Timer:0.##}, target {(Target ? Target!.Data.PlayerName : "none")}");
        if (EffectActive) return;

        if (EveryoneDoused)
        {
            if (Timer > 0 || !CanUse()) return;

            Info("[Arsonist] Ignite sent");
            BorArsonist.RpcIgnite(PlayerControl.LocalPlayer);
            return;
        }

        base.ClickHandler();
    }

    protected override void OnClick()
    {
        Info($"[Arsonist] Dousing starts on {(Target ? Target!.Data.PlayerName : "none")} for {EffectDuration} s (hold to douse: {LocalSettingsTabSingleton<BorLocalSettingsTab>.Instance.HoldToDouse.Value})");
        _douseTarget = Target;
        BorSounds.Play("arsonistDouse");
    }

    public override void OnEffectEnd()
    {
        var target = _douseTarget;
        _douseTarget = null;
        Info($"[Arsonist] Dousing over: target {(target ? target!.Data.PlayerName : "none")}, still close {(target && IsClose(target!))}");
        if (!target || !IsClose(target!)) return;

        BorArsonist.RpcDouse(PlayerControl.LocalPlayer, target!.PlayerId);
        if (EveryoneDoused) Timer = 0f;
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // Held down (local setting): the game buttons click when the mouse is released, this one when pressed, and the
        // douse lasts while it is held. Otherwise one click, as BOR.
        var hold = LocalSettingsTabSingleton<BorLocalSettingsTab>.Instance.HoldToDouse.Value;
        var passive = Button ? Button!.GetComponent<PassiveButton>() : null;
        if (passive && passive!.OnDown != hold)
        {
            passive.OnDown = hold;
            passive.OnUp = !hold;
        }

        // The target moved away (BOR), or the button let go while held down: canceled, no cooldown.
        if (EffectActive && ((hold && !IsHeld()) || !_douseTarget || !IsClose(_douseTarget!)))
        {
            Info($"[Arsonist] Dousing canceled ({(hold && !IsHeld() ? "button let go" : "target gone or too far")}), no cooldown");
            _douseTarget = null;
            EffectActive = false;
            Timer = 0f;
        }

        // While dousing, MiraAPI fills the button from the bottom up (SetFillUp): the shadow goes down from the top
        // instead, as a cooldown.
        if (EffectActive && Button && EffectDuration > 0f)
            Button!.SetCooldownFill(Mathf.Clamp01(Timer / EffectDuration));

        var ignite = EveryoneDoused;
        if (ignite == _ignite || !Button) return;

        Info($"[Arsonist] Button shows {(ignite ? "Ignite" : "Douse")}");
        _ignite = ignite;
        OverrideSprite((ignite ? BorAssets.ArsonistIgniteButton : BorAssets.ArsonistDouseButton).LoadAsset());
        OverrideName(ignite ? MiraLocaleManager.Get("BetterOtherRoles.Role.ArsonistIgnite", "Ignite") : Name);
    }
}
