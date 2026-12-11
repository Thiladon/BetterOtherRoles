using BetterOtherRoles.Patches.Options;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Maps;

/// <summary>
///     Better Fungle: one main toggle, then each change of the map, shown below it when it is on
///     (<see cref="Modules.Maps.BorBinoculars"/>).
/// </summary>
public sealed class BetterFungleOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.BetterFungle", "Better Fungle");

    public override uint GroupPriority => 12;

    public BetterFungleOptions()
    {
        BinocularsZone.SetNotificationParent(Enabled);
        BinocularsZoneBrightness.SetNotificationParent(BinocularsZone);
        BinocularsOneUser.SetNotificationParent(Enabled);
        BinocularsCooldown.SetNotificationParent(Enabled);
        BinocularsDuration.SetNotificationParent(Enabled);
        FishSwimSpeed.SetNotificationParent(Enabled);
        FishCookingTime.SetNotificationParent(Enabled);
    }

    /// <summary>
    ///     Gets whether Better Fungle is on: the options below are only applied with it.
    /// </summary>
    public ModdedToggleOption Enabled { get; } = new("BetterOtherRoles.Option.BetterFungle.Enabled", true);

    /// <summary>
    ///     Gets whether everyone sees on the ground, lit, the place looked at through the binoculars.
    /// </summary>
    public ModdedToggleOption BinocularsZone { get; } =
        new("BetterOtherRoles.Option.BetterFungle.BinocularsZone", true) { Visible = IsOn };

    /// <summary>
    ///     Gets how bright the zone of the binoculars is (opacity of its light).
    /// </summary>
    public ModdedNumberOption BinocularsZoneBrightness { get; } =
        new("BetterOtherRoles.Option.BetterFungle.BinocularsZoneBrightness", 40f, 10f, 100f, 5f, MiraNumberSuffixes.Percent, "0")
        {
            Visible = () => IsOn() && OptionGroupSingleton<BetterFungleOptions>.Instance.BinocularsZone.Value,
        };

    /// <summary>
    ///     Gets whether only one player at a time can use the binoculars.
    /// </summary>
    public ModdedToggleOption BinocularsOneUser { get; } =
        new("BetterOtherRoles.Option.BetterFungle.BinocularsOneUser", true) { Visible = IsOn };

    /// <summary>
    ///     Gets the time a player waits after leaving the binoculars before using them again (0: no wait).
    /// </summary>
    public ModdedNumberOption BinocularsCooldown { get; } =
        new("BetterOtherRoles.Option.BetterFungle.BinocularsCooldown", 10f, 0f, 60f, 1f, MiraNumberSuffixes.Seconds, "0") { Visible = IsOn };

    /// <summary>
    ///     Gets how long a player can stay on the binoculars before they close (0: no limit).
    /// </summary>
    public ModdedNumberOption BinocularsDuration { get; } =
        new("BetterOtherRoles.Option.BetterFungle.BinocularsDuration", 20f, 0f, 120f, 5f, MiraNumberSuffixes.Seconds, "0") { Visible = IsOn };

    /// <summary>
    ///     Gets how much faster the fish swim to the bait in the fishing task (Catch Fish), and away from it.
    /// </summary>
    public ModdedNumberOption FishSwimSpeed { get; } =
        new("BetterOtherRoles.Option.BetterFungle.FishSwimSpeed", 2f, 1f, 4f, 0.25f, MiraNumberSuffixes.Multiplier, "0.##") { Visible = IsOn };

    /// <summary>
    ///     Gets how long each side of the fish cooks in the cooking task (Cook Fish), 10 s in the game.
    /// </summary>
    public ModdedNumberOption FishCookingTime { get; } =
        new("BetterOtherRoles.Option.BetterFungle.FishCookingTime", 5f, 1f, 10f, 1f, MiraNumberSuffixes.Seconds, "0") { Visible = IsOn };

    /// <summary>
    ///     Gets whether Better Fungle is on.
    /// </summary>
    /// <returns>Whether the main toggle is on.</returns>
    public static bool IsOn() => OptionGroupSingleton<BetterFungleOptions>.Instance.Enabled.Value;
}
