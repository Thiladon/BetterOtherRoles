using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Vent button of the Engineer, with <see cref="EngineerOptions.VentMode"/> (as the Jester): moves between the vents by
///     default, with no cooldown nor time limit (BetterOtherRoles 1.7.1).
/// </summary>
public sealed class EngineerVentButton : BorVentButton
{
    protected override BorVentMode Mode => OptionGroupSingleton<EngineerOptions>.Instance.VentMode.Value;

    public override float Cooldown => OptionGroupSingleton<EngineerOptions>.Instance.VentCooldown.Value;

    public override float InitialCooldown => OptionGroupSingleton<EngineerOptions>.Instance.VentStartCooldown.Value;

    public override float EffectDuration => OptionGroupSingleton<EngineerOptions>.Instance.VentDuration.Value;

    public override Color TextOutlineColor => BorColors.Engineer;

    public override bool Enabled(RoleBehaviour? role) => role is BorEngineerRole && OptionGroupSingleton<EngineerOptions>.Instance.CanVent;
}

/// <summary>
///     Repair button of the Engineer (BetterOtherRoles 1.7.1 engineerRepairButton): during a sabotage, fixes it from
///     anywhere (<see cref="BorEngineer.Fix"/>), with <see cref="EngineerOptions.StartFixes"/> fixes at the start and one
///     fix more every <see cref="EngineerOptions.FixPerTasks"/> tasks done (Town of Us), <see cref="EngineerOptions.MaxFixes"/>
///     at most at once.
/// </summary>
public sealed class EngineerRepairButton : BorTargetButton<PlayerControl>
{
    // Sabotages the button fixes (BetterOtherRoles 1.7.1).
    private static readonly TaskTypes[] Sabotages =
    [
        TaskTypes.FixLights, TaskTypes.RestoreOxy, TaskTypes.ResetReactor, TaskTypes.ResetSeismic, TaskTypes.FixComms,
        TaskTypes.StopCharles,
    ];

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.EngineerRepair", "Repair");

    public override float Cooldown => 0f;

    public override float InitialCooldown => 0f;

    // 0 start fixes is no fix, not infinite uses.
    public EngineerRepairButton() => ZeroIsInfinite = false;

    // The start fixes.
    public override int MaxUses => OptionGroupSingleton<EngineerOptions>.Instance.StartFixCount;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => BorKeybinds.EngineerRepair;

    public override Color TextOutlineColor => BorColors.Engineer;

    public override LoadableAsset<Sprite> Sprite => BorAssets.EngineerRepairButton;

    public override bool Enabled(RoleBehaviour? role) => role is BorEngineerRole;

    // No target: the button works on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return base.CanUse() && local.CanMove && !local.Data.IsDead && local.myTasks.ToArray().Any(x => x && Sabotages.Contains(x.TaskType));
    }

    // Steps of FixPerTasks tasks already counted this game (Town of Us).
    private int _steps;

    protected override void FixedUpdate(PlayerControl playerControl)
    {
        base.FixedUpdate(playerControl);
        Recharge(playerControl);
    }

    /// <summary>
    ///     After a shift: the tasks the new Engineer did before give no fix (<see cref="Modules.Modifiers.BorShiftState"/>).
    /// </summary>
    /// <param name="player">The new Engineer.</param>
    public void SkipPastTasks(PlayerControl player)
    {
        var step = (int)OptionGroupSingleton<EngineerOptions>.Instance.FixPerTasks.Value;
        _steps = step <= 0 ? 0 : Modules.Modifiers.BorShiftState.TasksDone(player) / step;
        Info($"[Engineer] State after the shift: {UsesLeft} fix(es), {_steps} task steps already counted"); // Development Debug Log
    }

    // One fix more every FixPerTasks tasks done (0: never), never above MaxFixes at once: a fix earned at the max is lost.
    private void Recharge(PlayerControl player)
    {
        var options = OptionGroupSingleton<EngineerOptions>.Instance;
        var step = (int)options.FixPerTasks.Value;
        if (step <= 0 || !player || player.Data == null || player.Data.IsDead || player.Data.Tasks == null) return;

        var done = player.Data.Tasks.ToArray().Count(x => x.Complete);
        var steps = done / step;

        // Fewer tasks done than before: a new game.
        if (steps < _steps) _steps = steps;
        while (_steps < steps)
        {
            _steps++;
            var max = (int)options.MaxFixes.Value;
            if (UsesLeft >= max)
            {
                Info($"[Engineer] {done} tasks done: fix lost, already {UsesLeft} (max {max})"); // Development Debug Log
                continue;
            }

            IncreaseUses();
            Info($"[Engineer] {done} tasks done: one more fix ({UsesLeft} left, max {max})"); // Development Debug Log
        }
    }

    protected override void OnClick()
    {
        Info($"[Engineer] Repair button clicked, uses left {UsesLeft}/{MaxUses}");
        BorSounds.Play("engineerRepair");
        BorEngineer.Fix();
    }
}
