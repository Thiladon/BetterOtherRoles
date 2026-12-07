using AmongUs.GameOptions;
using BetterOtherRoles.Assets;
using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Modules.Shield;
using BetterOtherRoles.Modules.Spectators;
using BetterOtherRoles.Options.Roles.Impostor;
using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Modifiers;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Impostor;

/// <summary>
///     Spell button of the Witch (BetterOtherRoles 1.7.1 witchSpellButton): one press, then the Witch stays close to its
///     target for the spell duration (canceled when the target moves away, no cooldown), then the target is spelled
///     (<see cref="BorWitch"/>). On a shielded player (first death, Medic), the casting is done but the spell does not work.
///     Each spell adds <see cref="WitchOptions.AdditionalCooldown"/> to the cooldown, and restarts the kill cooldown with
///     <see cref="WitchOptions.TriggerBothCooldowns"/>.
/// </summary>
public sealed class WitchSpellButton : BorTargetButton<PlayerControl>
{
    // Player being spelled while the effect runs.
    private PlayerControl? _castTarget;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.WitchAction", "Spell");

    public override float Cooldown =>
        (OptionGroupSingleton<WitchOptions>.Instance.Cooldown.Value + BorWitch.CooldownAddition) *
        Modules.Modifiers.BorMini.CooldownMultiplier(PlayerControl.LocalPlayer);

    public override float InitialCooldown => OptionGroupSingleton<WitchOptions>.Instance.StartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<WitchOptions>.Instance.Duration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => Keybinds.BorKeybinds.WitchSpell;

    public override Color TextOutlineColor => BorColors.Witch;

    public override LoadableAsset<Sprite> Sprite => BorAssets.WitchSpellButton;

    // Same distance as the impostors' kill distance.
    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is WitchRole;

    // The closest player: not an impostor unless allowed or while a Spy is in the game (then the impostors and the Spy
    // too, so the Spy cannot be told apart); while casting, only the player being spelled (BOR witchSetTarget).
    public override PlayerControl? GetTarget()
    {
        if (EffectActive) return _castTarget && IsClose(_castTarget!) ? _castTarget : null;

        var anyone = OptionGroupSingleton<WitchOptions>.Instance.CanSpellAnyone || BorSpy.AnySpy;
        return PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance, predicate: x =>
            !BorSpectators.IsSpectator(x.Data) && (anyone || !x.Data.Role.IsImpostor));
    }

    private bool IsClose(PlayerControl player) =>
        !player.Data.IsDead && !player.Data.Disconnected &&
        Vector2.Distance(PlayerControl.LocalPlayer.GetTruePosition(), player.GetTruePosition()) <= Distance;

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Witch));
    }

    public override bool CanUse() => EffectActive || (base.CanUse() && PlayerControl.LocalPlayer.CanMove);

    private static bool IsShielded(PlayerControl player) => player.HasModifier<FirstKillShieldModifier>() || BorMedic.IsShielded(player);

    /// <summary>
    ///     Starts the cooldown again, when the Witch kills (BOR Witch Button Sync).
    /// </summary>
    public void RestartCooldown()
    {
        if (EffectActive) return;

        SetTimer(Cooldown);
    }

    protected override void OnClick()
    {
        Info($"[Witch] Spell button clicked: target {(Target ? Target!.Data.PlayerName : "none")}, duration {EffectDuration} s, cooldown {Cooldown}");
        if (!Target) return;

        _castTarget = Target;
        BorSounds.Play("witchSpell");

        // No duration: the spell is cast at once (MiraAPI has no effect to end).
        if (!HasEffect) OnEffectEnd();
    }

    public override void OnEffectEnd()
    {
        var target = _castTarget;
        _castTarget = null;
        var close = target && IsClose(target!);
        Info($"[Witch] Casting over: target {(target ? target!.Data.PlayerName : "none")}, still close {close}");
        // Gone or too far: no spell, no cooldown.
        if (!target || !close)
        {
            Timer = 0f;
            return;
        }

        // Shielded (first death, Medic): the casting is done, but the spell does not work; no cooldown, and the Witch
        // sees the shield as with a kill.
        var victim = target!;
        if (IsShielded(victim))
        {
            Info($"[Witch] Spell on {victim.Data.PlayerName} stopped by a shield: no spell, no cooldown (Medic {BorMedic.IsShielded(victim)})");
            Timer = 0f;
            BorSounds.Play("fail");
            if (BorMedic.IsShielded(victim))
                BorMedic.RpcAttempt(PlayerControl.LocalPlayer, victim.PlayerId);
            else
                BorFirstKillShield.PlayStopped(victim);
            return;
        }

        Info($"[Witch] Spell on {victim.Data.PlayerName}: cast");
        BorWitch.RpcSpell(PlayerControl.LocalPlayer, victim.PlayerId);

        var options = OptionGroupSingleton<WitchOptions>.Instance;
        BorWitch.CooldownAddition += options.AdditionalCooldown.Value;
        Timer = Cooldown;
        Info($"[Witch] Cooldown now {Cooldown} (addition {BorWitch.CooldownAddition}), kill cooldown too: {options.TriggerBothCooldowns}");
        if (options.TriggerBothCooldowns)
            PlayerControl.LocalPlayer.SetKillTimer(GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown));
    }

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        // The target moved away (BOR): canceled, no cooldown.
        if (!EffectActive || (_castTarget && IsClose(_castTarget!))) return;

        Info("[Witch] Casting canceled: target gone or too far, no cooldown");
        _castTarget = null;
        EffectActive = false;
        Timer = 0f;
    }
}
