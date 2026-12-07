using BetterOtherRoles.Roles.Crewmate;
using BetterOtherRoles.Roles.Impostor;
using BetterOtherRoles.Roles.Neutral;
using BetterOtherRoles.Roles.Other;
using MiraAPI.Keybinds;
using Rewired;

namespace BetterOtherRoles.Keybinds;

/// <summary>
///     BetterOtherRoles keybinds, registered by MiraAPI in Rewired (menu Remap Controls, keyboard and controller).
///     Killing actions have no keybind of their own: they use the vanilla Kill key (see <see cref="BorKeybindRules"/>).
///     Defaults follow BetterOtherRoles 1.7.1: abilities on the role ability key (F / Right trigger),
///     then G / East for a second ability.
///     Rewired saves the player's mappings by action id, given in this order: always add new keybinds at the end.
/// </summary>
[RegisterCustomKeybinds]
public static class BorKeybinds
{
    /// <summary>
    ///     Gets the Deputy handcuff keybind (also used by a promoted Sheriff who keeps the handcuffs).
    /// </summary>
    public static MiraKeybind DeputyHandcuff { get; } = new BorKeybind(
        "bor_deputy_handcuff",
        "BetterOtherRoles.Role.DeputyHandcuff",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(DeputyRole),
        typeof(SheriffRole));

    /// <summary>
    ///     Gets the keybind opening (or closing) the Debug menu, shown in Remap Controls to the admins only.
    /// </summary>
    public static MiraKeybind DebugMenu { get; } = new BorKeybind(
        "bor_debug_menu",
        "BetterOtherRoles.Debug.Menu.Keybind",
        KeyboardKeyCode.F8);

    /// <summary>
    ///     Gets the keybind zooming out, once dead (<see cref="Modules.Display.BorZoom"/>).
    /// </summary>
    public static MiraKeybind ZoomOut { get; } = new BorKeybind(
        "bor_zoom_out",
        "BetterOtherRoles.Zoom.Out",
        KeyboardKeyCode.KeypadMinus);

    /// <summary>
    ///     Gets the keybind zooming back in.
    /// </summary>
    public static MiraKeybind ZoomIn { get; } = new BorKeybind(
        "bor_zoom_in",
        "BetterOtherRoles.Zoom.In",
        KeyboardKeyCode.KeypadPlus);

    /// <summary>
    ///     Gets the keybind of a spectator putting the camera on the previous player (<see cref="Modules.Spectators.BorSpectatorCamera"/>).
    /// </summary>
    public static MiraKeybind SpectatorPrevious { get; } = new BorKeybind(
        "bor_spectator_previous",
        "BetterOtherRoles.Spectator.Camera.Previous",
        KeyboardKeyCode.J,
        typeof(SpectatorRole));

    /// <summary>
    ///     Gets the keybind of a spectator putting the camera on the next player.
    /// </summary>
    public static MiraKeybind SpectatorNext { get; } = new BorKeybind(
        "bor_spectator_next",
        "BetterOtherRoles.Spectator.Camera.Next",
        KeyboardKeyCode.L,
        typeof(SpectatorRole));

    /// <summary>
    ///     Gets the keybind of a spectator putting the camera back on itself.
    /// </summary>
    public static MiraKeybind SpectatorSelf { get; } = new BorKeybind(
        "bor_spectator_self",
        "BetterOtherRoles.Spectator.Camera.Self",
        KeyboardKeyCode.K,
        typeof(SpectatorRole));

    /// <summary>
    ///     Gets the keybind of a spectator hiding (or showing) the interface.
    /// </summary>
    public static MiraKeybind SpectatorHud { get; } = new BorKeybind(
        "bor_spectator_hud",
        "BetterOtherRoles.Spectator.Camera.Hud",
        KeyboardKeyCode.I,
        typeof(SpectatorRole));

    /// <summary>
    ///     Gets the keybind of a spectator switching the camera between fixed on its target and the smooth one of the game.
    /// </summary>
    public static MiraKeybind SpectatorFixedCamera { get; } = new BorKeybind(
        "bor_spectator_fixed_camera",
        "BetterOtherRoles.Spectator.Camera.Fixed",
        KeyboardKeyCode.F1,
        typeof(SpectatorRole));

    /// <summary>
    ///     Gets the Arsonist douse (then ignite) keybind, on the role ability key as in BetterOtherRoles 1.7.1
    ///     (ActionQuaternary).
    /// </summary>
    public static MiraKeybind ArsonistDouse { get; } = new BorKeybind(
        "bor_arsonist_douse",
        "BetterOtherRoles.Role.ArsonistDouse",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(ArsonistRole));

    /// <summary>
    ///     Gets the Vulture eat keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind VultureEat { get; } = new BorKeybind(
        "bor_vulture_eat",
        "BetterOtherRoles.Role.VultureEat",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(VultureRole));

    /// <summary>
    ///     Gets the Undertaker drag / drop keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind UndertakerDrag { get; } = new BorKeybind(
        "bor_undertaker_drag",
        "BetterOtherRoles.Role.UndertakerDrag",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(UndertakerRole));

    /// <summary>
    ///     Gets the Ninja mark / assassinate keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind NinjaMark { get; } = new BorKeybind(
        "bor_ninja_mark",
        "BetterOtherRoles.Role.NinjaMark",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(NinjaRole));

    /// <summary>
    ///     Gets the Yo-Yo mark / blink keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind Yoyo { get; } = new BorKeybind(
        "bor_yoyo_action",
        "BetterOtherRoles.Role.YoyoAction",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(YoyoRole));

    /// <summary>
    ///     Gets the Yo-Yo admin table keybind (second ability: G / East; BetterOtherRoles 1.7.1 used N).
    /// </summary>
    public static MiraKeybind YoyoAdmin { get; } = new BorKeybind(
        "bor_yoyo_admin",
        "BetterOtherRoles.Role.YoyoAdmin",
        KeyboardKeyCode.G,
        ControllerButton.East,
        typeof(YoyoRole));

    /// <summary>
    ///     Gets the Trickster place box keybind (BetterOtherRoles 1.7.1 ActionQuaternary).
    /// </summary>
    public static MiraKeybind TricksterBox { get; } = new BorKeybind(
        "bor_trickster_box",
        "BetterOtherRoles.Role.TricksterBox",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(TricksterRole));

    /// <summary>
    ///     Gets the Trickster lights out keybind, on the second ability key.
    /// </summary>
    public static MiraKeybind TricksterLightsOut { get; } = new BorKeybind(
        "bor_trickster_lights_out",
        "BetterOtherRoles.Role.TricksterLightsOut",
        KeyboardKeyCode.G,
        ControllerButton.East,
        typeof(TricksterRole));

    /// <summary>
    ///     Gets the keybind placing a garlic, for every player (BetterOtherRoles 1.7.1 ActionPlaceGarlic, G there: X here,
    ///     G being the second ability key of the roles, which a universal action cannot share; X is at the same place on
    ///     QWERTY and AZERTY).
    /// </summary>
    public static MiraKeybind PlaceGarlic { get; } = new BorKeybind(
        "bor_place_garlic",
        "BetterOtherRoles.Role.GarlicAction",
        KeyboardKeyCode.X);

    /// <summary>
    ///     Gets the Camouflager camouflage keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind CamouflagerCamo { get; } = new BorKeybind(
        "bor_camouflager_camo",
        "BetterOtherRoles.Role.CamouflagerAction",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(CamouflagerRole));

    /// <summary>
    ///     Gets the Morphling sample / morph keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind MorphlingMorph { get; } = new BorKeybind(
        "bor_morphling_morph",
        "BetterOtherRoles.Role.MorphlingMorph",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(MorphlingRole));

    /// <summary>
    ///     Gets the Cleaner clean keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind CleanerClean { get; } = new BorKeybind(
        "bor_cleaner_clean",
        "BetterOtherRoles.Role.CleanerClean",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(CleanerRole));

    /// <summary>
    ///     Gets the Witch spell keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind WitchSpell { get; } = new BorKeybind(
        "bor_witch_spell",
        "BetterOtherRoles.Role.WitchAction",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(WitchRole));

    /// <summary>
    ///     Gets the Bomber plant keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind BomberPlant { get; } = new BorKeybind(
        "bor_bomber_plant",
        "BetterOtherRoles.Role.BomberPlant",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(BomberRole));

    /// <summary>
    ///     Gets the defuse keybind: any player can defuse a bomb (BetterOtherRoles 1.7.1 ActionDefuseBomb, G there: C here,
    ///     G / East being the second ability key of the roles, which a universal action cannot share), so no role.
    /// </summary>
    public static MiraKeybind BomberDefuse { get; } = new BorKeybind(
        "bor_bomber_defuse",
        "BetterOtherRoles.Role.BomberDefuse",
        KeyboardKeyCode.C);

    /// <summary>
    ///     Gets the Sticky Bomber bomb keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind StickyBomb { get; } = new BorKeybind(
        "bor_sticky_bomb",
        "BetterOtherRoles.Role.StickyBomberAction",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(StickyBomberRole));

    /// <summary>
    ///     Gets the keybind to give the bomb to another player, second ability key (G / East).
    /// </summary>
    public static MiraKeybind StickyBombTransfer { get; } = new BorKeybind(
        "bor_sticky_bomb_transfer",
        "BetterOtherRoles.Role.StickyBomberTransfer",
        KeyboardKeyCode.G,
        ControllerButton.East,
        typeof(StickyBomberRole));

    /// <summary>
    ///     Gets the Mayor mobile emergency button keybind, on the role ability key as in BetterOtherRoles 1.7.1
    ///     (ActionQuaternary).
    /// </summary>
    public static MiraKeybind MayorMeeting { get; } = new BorKeybind(
        "bor_mayor_meeting",
        "BetterOtherRoles.Role.MayorMeeting",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(MayorRole));

    /// <summary>
    ///     Gets the Portalmaker place portal keybind, on the role ability key as in BetterOtherRoles 1.7.1
    ///     (ActionQuaternary).
    /// </summary>
    public static MiraKeybind PortalmakerPlace { get; } = new BorKeybind(
        "bor_portalmaker_place",
        "BetterOtherRoles.Role.PortalmakerPlace",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(PortalmakerRole));

    /// <summary>
    ///     Gets the keybind using a portal, for every player (BetterOtherRoles 1.7.1 ActionUsePortal, P).
    /// </summary>
    public static MiraKeybind UsePortal { get; } = new BorKeybind(
        "bor_use_portal",
        "BetterOtherRoles.Role.PortalUse",
        KeyboardKeyCode.P);

    /// <summary>
    ///     Gets the Engineer repair keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind EngineerRepair { get; } = new BorKeybind(
        "bor_engineer_repair",
        "BetterOtherRoles.Role.EngineerRepair",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(BorEngineerRole));

    /// <summary>
    ///     Gets the Medic shield keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind MedicShield { get; } = new BorKeybind(
        "bor_medic_shield",
        "BetterOtherRoles.Role.MedicShield",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(MedicRole));

    /// <summary>
    ///     Gets the Tracker track keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind TrackerTrack { get; } = new BorKeybind(
        "bor_tracker_track",
        "BetterOtherRoles.Role.TrackerTrack",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(BorTrackerRole));

    /// <summary>
    ///     Gets the Tracker corpses tracking keybind, on the second ability key.
    /// </summary>
    public static MiraKeybind TrackerCorpses { get; } = new BorKeybind(
        "bor_tracker_corpses",
        "BetterOtherRoles.Role.TrackerCorpses",
        KeyboardKeyCode.G,
        ControllerButton.East,
        typeof(BorTrackerRole));

    /// <summary>
    ///     Gets the Security Guard screw keybind (seal a vent, place a camera), on the role ability key as in
    ///     BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind SecurityGuardScrew { get; } = new BorKeybind(
        "bor_security_guard_screw",
        "BetterOtherRoles.Role.SecurityGuardCamera",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(SecurityGuardRole));

    /// <summary>
    ///     Gets the Security Guard cameras keybind, on the second ability key.
    /// </summary>
    public static MiraKeybind SecurityGuardCams { get; } = new BorKeybind(
        "bor_security_guard_cams",
        "BetterOtherRoles.Role.SecurityGuardCams",
        KeyboardKeyCode.G,
        ControllerButton.East,
        typeof(SecurityGuardRole));

    /// <summary>
    ///     Gets the Medium question keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind MediumQuestion { get; } = new BorKeybind(
        "bor_medium_question",
        "BetterOtherRoles.Role.MediumQuestion",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(MediumRole));

    /// <summary>
    ///     Gets the Trapper trap keybind, on the role ability key as in BetterOtherRoles 1.7.1 (ActionQuaternary).
    /// </summary>
    public static MiraKeybind TrapperPlace { get; } = new BorKeybind(
        "bor_trapper_place",
        "BetterOtherRoles.Role.TrapperPlace",
        KeyboardKeyCode.F,
        ControllerButton.RightTrigger,
        typeof(TrapperRole));

    /// <summary>
    ///     Gets the Shifter shift keybind, on the modifier ability key of BetterOtherRoles 1.7.1 (ActionModifier, M). A
    ///     modifier comes with any role: its key is shared with nothing.
    /// </summary>
    public static MiraKeybind ShifterShift { get; } = new BorKeybind(
        "bor_shifter_shift",
        "BetterOtherRoles.Modifier.ShifterShift",
        KeyboardKeyCode.M);
}
