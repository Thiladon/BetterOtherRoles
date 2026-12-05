using BetterOtherRoles.Assets;
using BetterOtherRoles.Keybinds;
using BetterOtherRoles.Modules.Roles;
using BetterOtherRoles.Options.Roles.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Keybinds;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Buttons.Crewmate;

/// <summary>
///     Tracker button (BetterOtherRoles 1.7.1 trackerTrackPlayerButton): tracks the closest player (<see cref="BorTracker"/>),
///     once per game, or once per round. No cooldown.
/// </summary>
public sealed class TrackerTrackButton : BorTargetButton<PlayerControl>
{
    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.TrackerTrack", "Track");

    public override float Cooldown => 0f;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.TrackerTrack;

    public override Color TextOutlineColor => BorColors.Tracker;

    public override LoadableAsset<Sprite> Sprite => BorAssets.TrackerTrackButton;

    public override float Distance => GameManager.Instance.LogicOptions.GetKillDistance();

    public override bool Enabled(RoleBehaviour? role) => role is BorTrackerRole;

    public override PlayerControl? GetTarget() => BorTracker.Used ? null : PlayerControl.LocalPlayer.GetClosestPlayer(true, Distance);

    public override bool CanUse() => base.CanUse() && !BorTracker.Used;

    public override void SetOutline(bool active)
    {
        // The previous target may be gone (left the game) when MiraAPI removes its outline.
        if (Target && Target!.cosmetics)
            Target.cosmetics.SetOutline(active, new Il2CppSystem.Nullable<Color>(BorColors.Tracker));
    }

    protected override void OnClick()
    {
        Info($"[Tracker] Track button clicked: target {(Target ? Target!.Data.PlayerName : "none")}");
        if (Target == null) return;

        BorTracker.Track(Target);
        BorSounds.Play("trackerTrackPlayer");
        ResetTarget();
    }
}

/// <summary>
///     Corpses tracking button of the Tracker (BetterOtherRoles 1.7.1 trackerTrackCorpsesButton): an arrow to each player
///     murdered this round, for <see cref="TrackerOptions.CorpsesDuration"/>.
/// </summary>
public sealed class TrackerCorpsesButton : BorTargetButton<PlayerControl>
{
    private static TrackerOptions Options => OptionGroupSingleton<TrackerOptions>.Instance;

    public override string Name => MiraLocaleManager.Get("BetterOtherRoles.Role.TrackerCorpses", "Track Corpses");

    public override float Cooldown => Options.CorpsesCooldown.Value;

    public override float InitialCooldown => Options.CorpsesStartCooldown.Value;

    public override float EffectDuration => Options.CorpsesDuration.Value;

    public override ButtonLocation Location => ButtonLocation.BottomRight;

    public override BaseKeybind Keybind => BorKeybinds.TrackerCorpses;

    public override Color TextOutlineColor => BorColors.Tracker;

    public override LoadableAsset<Sprite> Sprite => BorAssets.TrackerCorpsesButton;

    public override bool Enabled(RoleBehaviour? role) => role is BorTrackerRole && Options.CanTrackCorpses.Value;

    // No target: the button works on its own.
    public override PlayerControl? GetTarget() => PlayerControl.LocalPlayer;

    public override void SetOutline(bool active)
    {
    }

    public override bool CanUse() => base.CanUse() && PlayerControl.LocalPlayer.CanMove && !PlayerControl.LocalPlayer.Data.IsDead;

    protected override void OnClick()
    {
        BorTracker.TrackCorpses(EffectDuration);
        BorSounds.Play("trackerTrackCorpses");
    }
}
