using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace BetterOtherRoles.Assets;

/// <summary>
///     Sprites embedded in the DLL (Resources folder), taken from BetterOtherRoles 1.7.1 (role buttons) or made for this
///     mod (Debug button, menu buttons and icons).
/// </summary>
public static class BorAssets
{
    private const string ButtonsPath = "BetterOtherRoles.Resources.Buttons.";
    private const string SabotagePath = "BetterOtherRoles.Resources.Sabotage.";
    private const string MenusPath = "BetterOtherRoles.Resources.Menus.";
    private const string MeetingDeathPath = "BetterOtherRoles.Resources.MeetingDeath.";

    // BetterOtherRoles 1.7.1 loads the button sprites with 115 pixels per unit.
    private const float ButtonPixelsPerUnit = 115f;
    private const float MenuPixelsPerUnit = 100f;

    /// <summary>
    ///     Sprite embedded in the mod DLL (MiraAPI 0.6.1 wants the assembly, not looked up again for each sprite).
    /// </summary>
    internal static LoadableResourceAsset Resource(string path, float pixelsPerUnit = 100f) =>
        new(path, typeof(BetterOtherRolesPlugin).Assembly, pixelsPerUnit);

    // Vent on the map, white to be tinted with the color of its network (BetterOtherRoles 1.7.1, 150 pixels per unit).
    public static LoadableAsset<Sprite> MapVent { get; } = Resource("BetterOtherRoles.Resources.Map.Vent.png", 150f);

    public static LoadableAsset<Sprite> DeputyHandcuffButton { get; } =
        Resource(ButtonsPath + "DeputyHandcuffButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> MedicShieldButton { get; } =
        Resource(ButtonsPath + "MedicShieldButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> ShifterShiftButton { get; } =
        Resource(ButtonsPath + "ShiftButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> ArsonistDouseButton { get; } =
        Resource(ButtonsPath + "ArsonistDouseButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> ArsonistIgniteButton { get; } =
        Resource(ButtonsPath + "ArsonistIgniteButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> VultureEatButton { get; } =
        Resource(ButtonsPath + "VultureEatButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> UndertakerDragButton { get; } =
        Resource(ButtonsPath + "DragButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> UndertakerDropButton { get; } =
        Resource(ButtonsPath + "DropButton.png", ButtonPixelsPerUnit);

    // Target on the meeting lines of a guesser (BetterOtherRoles 1.7.1, 150 pixels per unit).
    public static LoadableAsset<Sprite> GuesserTarget { get; } = Resource(ButtonsPath + "TargetIcon.png", 150f);

    // Check of the Swapper on the lines of the meeting (BetterOtherRoles 1.7.1 SwapperCheck.png).
    public static LoadableAsset<Sprite> SwapperCheck { get; } = Resource(ButtonsPath + "SwapperCheck.png", 150f);

    // Death animations on a line of the meeting (TOU-Mira 1.7.9), sheets of 296 x 172 frames.
    public static LoadableAsset<Sprite> MeetingDeathFrontPlayer { get; } = Resource(MeetingDeathPath + "MeetingDeathFrontPlayer.png");

    public static LoadableAsset<Sprite> MeetingDeathFrontBlood { get; } = Resource(MeetingDeathPath + "MeetingDeathFrontBlood.png");

    public static LoadableAsset<Sprite> MeetingDeathRightPlayer { get; } = Resource(MeetingDeathPath + "MeetingDeathRightPlayer.png");

    public static LoadableAsset<Sprite> MeetingDeathRightBlood { get; } = Resource(MeetingDeathPath + "MeetingDeathRightBlood.png");

    public static LoadableAsset<Sprite> MeetingDeathBodyPlayer { get; } = Resource(MeetingDeathPath + "MeetingDeathBodyPlayer.png");

    public static LoadableAsset<Sprite> MeetingDeathBodyBlood { get; } = Resource(MeetingDeathPath + "MeetingDeathBodyBlood.png");

    public static LoadableAsset<Sprite> NinjaMarkButton { get; } =
        Resource(ButtonsPath + "NinjaMarkButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> NinjaAssassinateButton { get; } =
        Resource(ButtonsPath + "NinjaAssassinateButton.png", ButtonPixelsPerUnit);

    // Trace left by the Ninja (BetterOtherRoles 1.7.1, 225 pixels per unit).
    public static LoadableAsset<Sprite> NinjaTrace { get; } = Resource("BetterOtherRoles.Resources.Hud.NinjaTrace.png", 225f);

    public static LoadableAsset<Sprite> YoyoMarkButton { get; } =
        Resource(ButtonsPath + "YoyoMarkButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> YoyoBlinkButton { get; } =
        Resource(ButtonsPath + "YoyoBlinkButton.png", ButtonPixelsPerUnit);

    // Silhouette of the Yo-Yo (BetterOtherRoles 1.7.1, 225 pixels per unit).
    public static LoadableAsset<Sprite> YoyoSilhouette { get; } = Resource("BetterOtherRoles.Resources.Hud.YoyoSilhouette.png", 225f);

    public static LoadableAsset<Sprite> TricksterBoxButton { get; } =
        Resource(ButtonsPath + "PlaceJackInTheBoxButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> TricksterLightsOutButton { get; } =
        Resource(ButtonsPath + "LightsOutButton.png", ButtonPixelsPerUnit);

    // Frame of the jack-in-the-box animation (BetterOtherRoles 1.7.1, 18 frames, 175 pixels per unit).
    public static LoadableAsset<Sprite> TricksterBoxFrame(int index) =>
        Resource($"BetterOtherRoles.Resources.TricksterAnimation.trickster_box_{index + 1:0000}.png", 175f);

    public static LoadableAsset<Sprite> VampireBiteButton { get; } =
        Resource(ButtonsPath + "VampireButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> GarlicButton { get; } =
        Resource(ButtonsPath + "GarlicButton.png", ButtonPixelsPerUnit);

    // Garlic placed on the map and the disc turning behind it (BetterOtherRoles 1.7.1, 300 and 60 pixels per unit).
    public static LoadableAsset<Sprite> Garlic { get; } = Resource("BetterOtherRoles.Resources.Garlic.Garlic.png", 300f);

    public static LoadableAsset<Sprite> GarlicBackground { get; } = Resource("BetterOtherRoles.Resources.Garlic.GarlicBackground.png", 60f);

    public static LoadableAsset<Sprite> CamouflagerCamoButton { get; } =
        Resource(ButtonsPath + "CamoButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> TrackerTrackButton { get; } =
        Resource(ButtonsPath + "TrackerTrackButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> TrackerCorpsesButton { get; } =
        Resource(ButtonsPath + "TrackerCorpsesButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> MorphlingSampleButton { get; } =
        Resource(ButtonsPath + "SampleButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> MorphlingMorphButton { get; } =
        Resource(ButtonsPath + "MorphButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> CleanerCleanButton { get; } =
        Resource(ButtonsPath + "CleanButton.png", ButtonPixelsPerUnit);

    // Mobile emergency button of the Mayor (BetterOtherRoles 1.7.1, 550 pixels per unit).
    public static LoadableAsset<Sprite> MayorMeetingButton { get; } = Resource(ButtonsPath + "EmergencyButton.png", 550f);

    public static LoadableAsset<Sprite> PortalmakerPlaceButton { get; } =
        Resource(ButtonsPath + "PlacePortalButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> UsePortalButton { get; } =
        Resource(ButtonsPath + "UsePortalButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> EngineerRepairButton { get; } =
        Resource(ButtonsPath + "RepairButton.png", ButtonPixelsPerUnit);

    // Sabotage icons on the Repair button of the Engineer, in the style of the "commsdown" icon of the game (72 pixels,
    // 100 pixels per unit as it). SabotageMushroom.png (Fungle) is kept in the resources, not used: the Engineer does
    // not fix that sabotage.
    public static LoadableAsset<Sprite> SabotageLightsIcon { get; } = Resource(SabotagePath + "SabotageLights.png");

    public static LoadableAsset<Sprite> SabotageReactorIcon { get; } = Resource(SabotagePath + "SabotageReactor.png");

    public static LoadableAsset<Sprite> SabotageOxygenIcon { get; } = Resource(SabotagePath + "SabotageOxygen.png");

    public static LoadableAsset<Sprite> WitchSpellButton { get; } =
        Resource(ButtonsPath + "SpellButton.png", ButtonPixelsPerUnit);

    // Spell shown on the meeting line of a spelled player (BetterOtherRoles 1.7.1, 225 pixels per unit).
    public static LoadableAsset<Sprite> WitchSpelled { get; } =
        Resource(ButtonsPath + "SpellButtonMeeting.png", 225f);

    public static LoadableAsset<Sprite> BomberPlantButton { get; } =
        Resource(ButtonsPath + "BomberPlantButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> BomberDefuseButton { get; } =
        Resource(ButtonsPath + "BomberDefuseButton.png", ButtonPixelsPerUnit);

    // Bomb on the ground (BetterOtherRoles 1.7.1, 300 pixels per unit) and its disc showing the hearing range (the
    // size is set by the module: BetterOtherRoles 1.7.1 loads it with 110 / range pixels per unit).
    public static LoadableAsset<Sprite> Bomb { get; } = Resource("BetterOtherRoles.Resources.Bomber.Bomb.png", 300f);

    public static LoadableAsset<Sprite> BombBackground { get; } = Resource("BetterOtherRoles.Resources.Bomber.BombBackground.png");

    public static LoadableAsset<Sprite> StickyBombButton { get; } =
        Resource(ButtonsPath + "StickyBombButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> StickyBombTransferButton { get; } =
        Resource(ButtonsPath + "StickyBombTransferButton.png", ButtonPixelsPerUnit);

    // Arrow on the edge of the screen (BetterOtherRoles 1.7.1, 200 pixels per unit).
    public static LoadableAsset<Sprite> Arrow { get; } = Resource("BetterOtherRoles.Resources.Hud.Arrow.png", 200f);

    // Footprint seen by the Detective (BetterOtherRoles 1.7.1 Footprint.png), in the color of the player.
    public static LoadableAsset<Sprite> Footprint { get; } = Resource("BetterOtherRoles.Resources.Hud.Footprint.png", 600f);

    // Buttons and sealed vents of the Security Guard (BetterOtherRoles 1.7.1).
    public static LoadableAsset<Sprite> SecurityGuardSealButton { get; } = Resource(ButtonsPath + "SecurityGuardSealButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> SecurityGuardCameraButton { get; } = Resource(ButtonsPath + "SecurityGuardCameraButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> AnimatedVentSealed { get; } = Resource("BetterOtherRoles.Resources.Vents.AnimatedVentSealed.png", 185f);

    public static LoadableAsset<Sprite> StaticVentSealed { get; } = Resource("BetterOtherRoles.Resources.Vents.StaticVentSealed.png", 160f);

    public static LoadableAsset<Sprite> FungleVentSealed { get; } = Resource("BetterOtherRoles.Resources.Vents.FungleVentSealed.png", 160f);

    // Soul seen by the Medium and its question button (BetterOtherRoles 1.7.1 Soul.png, MediumButton.png).
    public static LoadableAsset<Sprite> MediumSoul { get; } = Resource("BetterOtherRoles.Resources.Hud.Soul.png", 500f);

    public static LoadableAsset<Sprite> MediumQuestionButton { get; } = Resource(ButtonsPath + "MediumQuestionButton.png", ButtonPixelsPerUnit);

    // Trap of the Trapper and its button (BetterOtherRoles 1.7.1 Trapper_Trap_Ingame.png, Trapper_Place_Button.png).
    public static LoadableAsset<Sprite> TrapperTrap { get; } = Resource("BetterOtherRoles.Resources.Hud.TrapperTrap.png", 300f);

    public static LoadableAsset<Sprite> TrapperPlaceButton { get; } = Resource(ButtonsPath + "TrapperPlaceButton.png", ButtonPixelsPerUnit);

    public static LoadableAsset<Sprite> DeputyHandcuffed { get; } =
        Resource(ButtonsPath + "DeputyHandcuffed.png", ButtonPixelsPerUnit);

    // Debug button (wrench), drawn on the role guide button sprites (same size: 102 x 92).
    public static LoadableAsset<Sprite> DebugButton { get; } = Resource(ButtonsPath + "DebugButton.png");

    public static LoadableAsset<Sprite> DebugButtonActive { get; } = Resource(ButtonsPath + "DebugButtonActive.png");

    // Zoom button (BetterOtherRoles 1.7.1 images, redrawn at the size of the guide ones: 102 x 92): minus to zoom out,
    // plus to zoom back in.
    public static LoadableAsset<Sprite> ZoomOutButton { get; } = Resource(ButtonsPath + "Minus_Button.png");

    public static LoadableAsset<Sprite> ZoomOutButtonActive { get; } = Resource(ButtonsPath + "Minus_ButtonActive.png");

    public static LoadableAsset<Sprite> ZoomInButton { get; } = Resource(ButtonsPath + "Plus_Button.png");

    public static LoadableAsset<Sprite> ZoomInButtonActive { get; } = Resource(ButtonsPath + "Plus_ButtonActive.png");

    // Close button of the role guide, like the game settings one (idle and under the mouse).
    public static LoadableAsset<Sprite> CloseButton { get; } = Resource(MenusPath + "CloseButton.png", MenuPixelsPerUnit);

    public static LoadableAsset<Sprite> CloseButtonHover { get; } = Resource(MenusPath + "CloseButtonHover.png", MenuPixelsPerUnit);

    // Round back button of the phone menus, at the size of their close button (65 px).
    public static LoadableAsset<Sprite> BackButton { get; } = Resource(MenusPath + "BackButton.png", MenuPixelsPerUnit);

    // Icons of the Presets tab, in the color of the refresh icon.
    public static LoadableAsset<Sprite> PresetTrash { get; } = Resource(MenusPath + "PresetTrash.png", MenuPixelsPerUnit);

    public static LoadableAsset<Sprite> PresetPencil { get; } = Resource(MenusPath + "PresetPencil.png", MenuPixelsPerUnit);

    // Button of the end game summary, right of the exit button (TOU-Mira 1.7.9 GameSummaryButton, Ressources/TOU-Ressources).
    public static LoadableAsset<Sprite> GameSummaryButton { get; } = Resource(MenusPath + "GameSummaryButton.png", MenuPixelsPerUnit);

    // Blood drops left by the killer of a Bloody (BetterOtherRoles 1.7.1 Bloodytrail, 700, 500 and 300 pixels per unit).
    public static LoadableAsset<Sprite>[] BloodDrops { get; } =
    [
        Resource("BetterOtherRoles.Resources.Blood.Blood1.png", 700f),
        Resource("BetterOtherRoles.Resources.Blood.Blood2.png", 500f),
        Resource("BetterOtherRoles.Resources.Blood.Blood3.png", 300f),
    ];
}
