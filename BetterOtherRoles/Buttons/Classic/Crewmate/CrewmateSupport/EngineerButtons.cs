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
///     Vent button of the Engineer (BetterOtherRoles 1.7.1): moves between the vents, with no cooldown nor time limit.
/// </summary>
public sealed class EngineerVentButton : BorVentButton
{
    protected override BorVentMode Mode => BorVentMode.Full;

    public override float Cooldown => 0f;

    public override float InitialCooldown => 0f;

    public override Color TextOutlineColor => BorColors.Engineer;

    public override bool Enabled(RoleBehaviour? role) => role is BorEngineerRole;
}

/// <summary>
///     Repair button of the Engineer (BetterOtherRoles 1.7.1 engineerRepairButton): during a sabotage, fixes it from
///     anywhere, <see cref="EngineerOptions.NumberOfFixes"/> times per game (<see cref="BorEngineer.Fix"/>).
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

    public override int MaxUses => (int)OptionGroupSingleton<EngineerOptions>.Instance.NumberOfFixes.Value;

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

    protected override void OnClick()
    {
        Info($"[Engineer] Repair button clicked, uses left {UsesLeft}/{MaxUses}");
        BorSounds.Play("engineerRepair");
        BorEngineer.Fix();
    }
}
