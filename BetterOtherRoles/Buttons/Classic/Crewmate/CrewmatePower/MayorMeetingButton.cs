using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Mobile emergency button of the Mayor (BetterOtherRoles 1.7.1 mayorMeetingButton): calls an emergency meeting from
///     anywhere, <see cref="MayorOptions.RemoteMeetings"/> times per game, not during a sabotage.
/// </summary>
public sealed class MayorMeetingButton : BorTargetButton<PlayerControl>
{
    // Sabotages during which no meeting may be called (BetterOtherRoles 1.7.1).
    private static readonly TaskTypes[] Sabotages =
    [
        TaskTypes.FixLights, TaskTypes.RestoreOxy, TaskTypes.ResetReactor, TaskTypes.ResetSeismic, TaskTypes.FixComms,
        TaskTypes.StopCharles,
    ];

    private static MayorOptions Options => OptionGroupSingleton<MayorOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.MayorMeeting", "Emergency");

    // No cooldown (BetterOtherRoles 1.7.1): only the uses.
    public override float Cooldown => 0f;

    public override float InitialCooldown => 0f;

    public override int MaxUses => (int)Options.RemoteMeetings.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    // Role ability key, as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    public override BaseKeybind Keybind => BorKeybinds.MayorMeeting;

    public override Color TextOutlineColor => BorColors.Mayor;

    public override LoadableAsset<Sprite> Sprite => BorAssets.MayorMeetingButton;

    public override bool Enabled(RoleBehaviour? role) => role is MayorRole && Options.MeetingButton.Value;

    // No target: the button works on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse()
    {
        var local = PlayerControl.LocalPlayer;
        return base.CanUse() && local.CanMove && !local.Data.IsDead && !SabotageActive(local);
    }

    protected override void OnClick()
    {
        var local = PlayerControl.LocalPlayer;
        Info($"[Mayor] Meeting button clicked, uses left {UsesLeft}/{MaxUses}");

        // Stop moving, then an emergency meeting as from the button (the host checks it and starts it).
        local.NetTransform.Halt();
        local.CmdReportDeadBody(null);
    }

    private static bool SabotageActive(PlayerControl player)
    {
        foreach (var task in player.myTasks)
        {
            if (task && Sabotages.Contains(task.TaskType)) return true;
        }

        return false;
    }
}
