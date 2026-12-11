using BetterOtherRoles.Modules.Spawn;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;

namespace BetterOtherRoles.Options.Maps;

/// <summary>
///     Spawn room chosen in a window, as on the Airship, on the other maps (<see cref="BorSpawnChoice"/>; TOU-Mira 1.7.9
///     BetterAirshipOptions.SpawnMode for the rooms offered): at the start of the game only, or after each meeting too.
///     The Airship always has its window; with "start of the game", its choice after a meeting is left out.
/// </summary>
public sealed class SpawnChoiceOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.SpawnChoice", "Spawn Room");

    public override uint GroupPriority => 15;

    /// <summary>
    ///     Gets when the spawn room is chosen.
    /// </summary>
    public ModdedEnumOption<BorSpawnChoiceMode> Mode { get; } = new("BetterOtherRoles.Option.SpawnChoice.Mode", BorSpawnChoiceMode.Off,
        ["BetterOtherRoles.Option.SpawnChoice.ModeOff", "BetterOtherRoles.Option.SpawnChoice.ModeStart",
         "BetterOtherRoles.Option.SpawnChoice.ModeStartAndMeetings"]);

    public ModdedToggleOption Skeld { get; } = NewMap("Skeld");

    public ModdedToggleOption Mira { get; } = NewMap("Mira");

    public ModdedToggleOption Polus { get; } = NewMap("Polus");

    public ModdedToggleOption Dleks { get; } = NewMap("Dleks");

    public ModdedToggleOption Fungle { get; } = NewMap("Fungle");

    /// <summary>
    ///     Gets the rooms offered: drawn for each player, the same ones for everyone, or the one set by the host.
    /// </summary>
    public ModdedEnumOption<BorSpawnLocations> Locations { get; } = new("BetterOtherRoles.Option.SpawnChoice.Locations",
        BorSpawnLocations.Normal,
        ["BetterOtherRoles.Option.SpawnChoice.LocationsNormal", "BetterOtherRoles.Option.SpawnChoice.LocationsSame",
         "BetterOtherRoles.Option.SpawnChoice.LocationsHost"])
    {
        Visible = IsOn,
    };

    // Room set by the host on each map: its locale key (BorSpawnRoom.NameKey), as a list of rooms is no enum.
    public ModdedStringOption SkeldRoom { get; } = NewRoom(MapNames.Skeld, "Skeld");

    public ModdedStringOption MiraRoom { get; } = NewRoom(MapNames.MiraHQ, "Mira");

    public ModdedStringOption PolusRoom { get; } = NewRoom(MapNames.Polus, "Polus");

    public ModdedStringOption DleksRoom { get; } = NewRoom(MapNames.Dleks, "Dleks");

    public ModdedStringOption AirshipRoom { get; } = NewRoom(MapNames.Airship, "Airship");

    public ModdedStringOption FungleRoom { get; } = NewRoom(MapNames.Fungle, "Fungle");

    /// <summary>
    ///     Gets the room options, by map (codes written with numbers before MiraAPI 0.6.1: see BorPresetMigration).
    /// </summary>
    public IEnumerable<(MapNames Map, ModdedStringOption Option)> Rooms =>
    [
        (MapNames.Skeld, SkeldRoom),
        (MapNames.MiraHQ, MiraRoom),
        (MapNames.Polus, PolusRoom),
        (MapNames.Dleks, DleksRoom),
        (MapNames.Airship, AirshipRoom),
        (MapNames.Fungle, FungleRoom),
    ];

    /// <summary>
    ///     Gets when the spawn room is chosen.
    /// </summary>
    public BorSpawnChoiceMode ChoiceMode => Mode.Value;

    /// <summary>
    ///     Gets the rooms offered.
    /// </summary>
    public BorSpawnLocations OfferedRooms => Locations.Value;

    /// <summary>
    ///     Gets whether the spawn room is chosen on a map (always on the Airship), when the choice is on.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <returns>Whether its box is ticked.</returns>
    public bool AppliesTo(MapNames map) => map switch
    {
        MapNames.Skeld => Skeld.Value,
        MapNames.MiraHQ => Mira.Value,
        MapNames.Polus => Polus.Value,
        MapNames.Dleks => Dleks.Value,
        MapNames.Airship => true,
        MapNames.Fungle => Fungle.Value,
        _ => false,
    };

    /// <summary>
    ///     Gets the room set by the host on a map (index in <see cref="BorSpawnRooms.Of"/>).
    /// </summary>
    /// <param name="map">The map.</param>
    /// <returns>The index of the room.</returns>
    public int HostRoom(MapNames map)
    {
        var option = Rooms.FirstOrDefault(x => x.Map == map).Option;
        return option == null ? 0 : Math.Max(0, option.GetIndex(option.Value));
    }

    /// <summary>
    ///     Gets whether the spawn room is chosen.
    /// </summary>
    /// <returns>Whether the choice is on.</returns>
    public static bool IsOn() =>
        OptionGroupSingleton<SpawnChoiceOptions>.Instance.ChoiceMode != BorSpawnChoiceMode.Off;

    private static ModdedToggleOption NewMap(string map) =>
        new($"BetterOtherRoles.Option.SpawnChoice.{map}", true) { Visible = IsOn };

    // Shown with "set by the host", for the Airship and the maps whose box is ticked.
    private static ModdedStringOption NewRoom(MapNames map, string name)
    {
        var rooms = BorSpawnRooms.Of(map).Select(x => x.NameKey).ToArray();
        return new ModdedStringOption($"BetterOtherRoles.Option.SpawnChoice.{name}Room", rooms[0], rooms)
        {
            Visible = () =>
            {
                var options = OptionGroupSingleton<SpawnChoiceOptions>.Instance;
                return IsOn() && options.OfferedRooms == BorSpawnLocations.Host && options.AppliesTo(map);
            },
        };
    }
}

/// <summary>
///     When the spawn room is chosen.
/// </summary>
public enum BorSpawnChoiceMode
{
    /// <summary>As in the game (the Airship only, at the start and after each meeting).</summary>
    Off,

    /// <summary>At the start of the game only.</summary>
    Start,

    /// <summary>At the start of the game and after each meeting.</summary>
    StartAndMeetings,
}

/// <summary>
///     Rooms offered in the window.
/// </summary>
public enum BorSpawnLocations
{
    /// <summary>Drawn for each player.</summary>
    Normal,

    /// <summary>Drawn by the host, the same ones for everyone.</summary>
    Same,

    /// <summary>No window: everyone is put in the room set by the host.</summary>
    Host,
}
