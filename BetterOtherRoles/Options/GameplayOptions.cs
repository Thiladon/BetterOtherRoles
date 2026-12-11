using BetterOtherRoles.Modules.Cooldowns;
using BetterOtherRoles.Patches.Options;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options;

/// <summary>
///     Game options: how the game plays, whatever the roles.
/// </summary>
public sealed class GameplayOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.Gameplay", "Gameplay");

    public override uint GroupPriority => 3;

    /// <summary>
    ///     Gets the cooldown of the impostors' kill when the game starts (10 s in the game), then the kill cooldown of
    ///     the game. Shown in the vanilla game settings tab, under the kill cooldown, not here
    ///     (<see cref="KillCooldownPatches"/>).
    /// </summary>
    public ModdedNumberOption KillStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Setting.KillStartCooldown", () => false, KillCooldownPatches.Refresh);

    /// <summary>
    ///     Gets whether the cooldowns of each faction stop in minigames and at the admin table (BetterOtherRoles 1.7.1).
    ///     Off: they keep running (vanilla, TOU-Mira 1.7.9 TickCooldownsInMinigame). Always paused in a vent, whatever
    ///     these options (<see cref="BorCooldowns"/>).
    /// </summary>
    public ModdedToggleOption PauseCooldownsCrewmates { get; } = new("BetterOtherRoles.Option.Gameplay.PauseCooldownsCrewmates", true);

    public ModdedToggleOption PauseCooldownsImpostors { get; } = new("BetterOtherRoles.Option.Gameplay.PauseCooldownsImpostors", true);

    public ModdedToggleOption PauseCooldownsNeutrals { get; } = new("BetterOtherRoles.Option.Gameplay.PauseCooldownsNeutrals", true);

    /// <summary>
    ///     Gets whether the impostors see the role of the other impostors above their names
    ///     (<see cref="Patches.Misc.RoleNamePatches"/>); without it, they only see them in red.
    /// </summary>
    public ModdedToggleOption ImpostorsKnowRoles { get; } = new("BetterOtherRoles.Option.Gameplay.ImpostorsKnowRoles", false);

    /// <summary>
    ///     Gets the background of the kill animation (TOU-Mira 1.7.9 KillAnimationBackgroundColor,
    ///     <see cref="Patches.Misc.KillBackgroundPatches"/>): red as in the game, the faction of the killer, or its role.
    /// </summary>
    public ModdedEnumOption<KillBackground> KillBackgroundColor { get; } =
        new("BetterOtherRoles.Option.Gameplay.KillBackgroundColor", KillBackground.Red,
            ["BetterOtherRoles.Option.Gameplay.KillBackgroundColorRed", "BetterOtherRoles.Option.Gameplay.KillBackgroundColorFaction",
                "BetterOtherRoles.Option.Gameplay.KillBackgroundColorRole"]);

    /// <summary>
    ///     Gets how the players whose body is cleaned show on the vitals (TOU-Mira 1.7.9 CleanedBodiesAppearance,
    ///     <see cref="Modules.Bodies.BorCleanedBodies"/>): missing, dead or disconnected.
    /// </summary>
    public ModdedEnumOption<CleanedBody> CleanedBodies { get; } =
        new("BetterOtherRoles.Option.Gameplay.CleanedBodies", CleanedBody.Missing,
            ["BetterOtherRoles.Option.Gameplay.CleanedBodiesMissing", "BetterOtherRoles.Option.Gameplay.CleanedBodiesDead",
                "BetterOtherRoles.Option.Gameplay.CleanedBodiesDisconnected"]);

    /// <summary>
    ///     Gets who sees the pets in game (TOU-Mira 1.7.9 ShowPetsMode, <see cref="Patches.Misc.PetVisibilityPatches"/>):
    ///     everyone, each player their own, or everyone until the player dies.
    /// </summary>
    public ModdedEnumOption<PetVisibility> PetVisibility { get; } =
        new("BetterOtherRoles.Option.Gameplay.PetVisibility", Options.PetVisibility.RemovedOnDeath,
            ["BetterOtherRoles.Option.Gameplay.PetVisibilityEveryone", "BetterOtherRoles.Option.Gameplay.PetVisibilityOwnOnly",
                "BetterOtherRoles.Option.Gameplay.PetVisibilityRemovedOnDeath"]);

    /// <summary>
    ///     Gets when the names of the other players are hidden out of sight (TOU-Mira 1.7.9 HideNamesOutOfSight,
    ///     <see cref="Patches.Misc.HiddenNamesPatches"/>): never, out of sight unless in the same room, or out of sight.
    /// </summary>
    public ModdedEnumOption<NameSight> HideNamesOutOfSight { get; } =
        new("BetterOtherRoles.Option.Gameplay.HideNamesOutOfSight", NameSight.Basic,
            ["BetterOtherRoles.Option.Gameplay.HideNamesOutOfSightBasic", "BetterOtherRoles.Option.Gameplay.HideNamesOutOfSightRoomBased",
                "BetterOtherRoles.Option.Gameplay.HideNamesOutOfSightHarsh"]);

    /// <summary>
    ///     Gets when the lid of a vent only moves for the players who see it (TOU-Mira 1.7.9 HideVentAnimationNotInVision,
    ///     <see cref="Patches.Misc.VentAnimationPatches"/>): in sight, in sight from the same room, or never hidden.
    /// </summary>
    public ModdedEnumOption<VentSight> HideVentAnimations { get; } =
        new("BetterOtherRoles.Option.Gameplay.HideVentAnimations", VentSight.InSight,
            ["BetterOtherRoles.Option.Gameplay.HideVentAnimationsInSight", "BetterOtherRoles.Option.Gameplay.HideVentAnimationsSameRoom",
                "BetterOtherRoles.Option.Gameplay.HideVentAnimationsNever"]);

    /// <summary>
    ///     Gets whether an impostor always sees the vent animations of the other impostors, even out of sight
    ///     (<see cref="Patches.Misc.VentAnimationPatches"/>).
    /// </summary>
    public ModdedToggleOption ImpostorsSeeHiddenVentAnimations { get; } =
        new("BetterOtherRoles.Option.Gameplay.ImpostorsSeeHiddenVentAnimations", true)
        {
            Visible = () => OptionGroupSingleton<GameplayOptions>.Instance.HideVentAnimations.Value != VentSight.Never,
        };

    /// <summary>
    ///     Gets who may kill a player hidden in a vent, standing over that vent (<see cref="Modules.Kills.BorVentKills"/>):
    ///     nobody (as in the game), the impostors, or every killer.
    /// </summary>
    public ModdedEnumOption<VentKill> VentKills { get; } =
        new("BetterOtherRoles.Option.Gameplay.VentKills", VentKill.Impostors,
            ["BetterOtherRoles.Option.Gameplay.VentKillsOff", "BetterOtherRoles.Option.Gameplay.VentKillsImpostors",
                "BetterOtherRoles.Option.Gameplay.VentKillsAllKillers"]);

    /// <summary>
    ///     Gets whether the impostors see only the network of the vent the Engineer (or a Jester, Vulture, Thief with the
    ///     option) is in highlighted, instead of every vent (BetterOtherRoles 1.7.1).
    /// </summary>
    public ModdedToggleOption VentHighlightNetworkOnly { get; } = new("BetterOtherRoles.Option.Gameplay.VentHighlightNetworkOnly", false);

    /// <summary>
    ///     Gets the color of the highlighted vents: the color of the role in the vent (BetterOtherRoles 1.7.1), of its
    ///     faction, or one color for all (the Engineer blue).
    /// </summary>
    public ModdedEnumOption<VentHighlightColor> VentHighlightColor { get; } =
        new("BetterOtherRoles.Option.Gameplay.VentHighlightColor", Options.VentHighlightColor.Role,
            ["BetterOtherRoles.Option.Gameplay.VentHighlightColorRole", "BetterOtherRoles.Option.Gameplay.VentHighlightColorFaction",
                "BetterOtherRoles.Option.Gameplay.VentHighlightColorCommon"]);

    /// <summary>
    ///     Gets whether the living players are shown in a random order in meetings, the same for everyone
    ///     (BetterOtherRoles 1.7.1 RandomizePlayersInMeeting, <see cref="Modules.Meeting.BorMeetingShuffle"/>).
    /// </summary>
    public ModdedToggleOption ShuffleMeetingOrder { get; } = new("BetterOtherRoles.Option.Gameplay.ShuffleMeetingOrder", false);

    /// <summary>
    ///     Gets the time added to the meeting each time a player dies in it, once the opening animation is over
    ///     (TOU-Mira 1.7.9 AddedMeetingDeathTimer, <see cref="Modules.Meeting.BorMeetingDeaths"/>): 0 adds nothing.
    /// </summary>
    public ModdedNumberOption AddedMeetingDeathTime { get; } =
        new("BetterOtherRoles.Option.Gameplay.AddedMeetingDeathTime", 5f, 0f, 15f, 1f, MiraNumberSuffixes.Seconds);
}

/// <summary>
///     Who may kill a player hidden in a vent.
/// </summary>
public enum VentKill
{
    Off,
    Impostors,
    AllKillers,
}

/// <summary>
///     The color of the vents highlighted for the impostors.
/// </summary>
public enum VentHighlightColor
{
    Role,
    Faction,
    Common,
}

/// <summary>
///     Who sees the lid of a vent move when another player goes in or out.
/// </summary>
public enum VentSight
{
    InSight,
    SameRoom,
    Never,
}

/// <summary>
///     When the names of the other players are hidden out of sight.
/// </summary>
public enum NameSight
{
    Basic,
    RoomBased,
    Harsh,
}

/// <summary>
///     Who sees the pets in game.
/// </summary>
public enum PetVisibility
{
    Everyone,
    OwnOnly,
    RemovedOnDeath,
}

/// <summary>
///     How a player whose body is cleaned shows on the vitals.
/// </summary>
public enum CleanedBody
{
    Missing,
    Dead,
    Disconnected,
}

/// <summary>
///     Background of the kill animation.
/// </summary>
public enum KillBackground
{
    Red,
    Faction,
    Role,
}
