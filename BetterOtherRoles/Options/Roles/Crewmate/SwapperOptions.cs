using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Swapper options, taken from BetterOtherRoles 1.7.1 (ids 151 to 154). The spawn chance is handled by MiraAPI
///     (<see cref="SwapperRole.Configuration"/>).
/// </summary>
public sealed class SwapperOptions : AbstractRoleOptionGroup<SwapperRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Swapper", "Swapper");

    /// <summary>
    ///     Gets whether the Swapper can call an emergency meeting.
    /// </summary>
    public ModdedToggleOption CanCallEmergency { get; } = new("BetterOtherRoles.Option.Swapper.CanCallEmergency", false);

    /// <summary>
    ///     Gets whether the Swapper can only swap other players.
    /// </summary>
    public ModdedToggleOption CanOnlySwapOthers { get; } = new("BetterOtherRoles.Option.Swapper.CanOnlySwapOthers", false);

    /// <summary>
    ///     Gets the swaps at the start of the game.
    /// </summary>
    public ModdedNumberOption InitialCharges { get; } =
        new("BetterOtherRoles.Option.Swapper.InitialCharges", 1f, 0f, 5f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the tasks to do for one more swap.
    /// </summary>
    public ModdedNumberOption RechargeTasks { get; } =
        new("BetterOtherRoles.Option.Swapper.RechargeTasks", 2f, 1f, 10f, 1f, MiraNumberSuffixes.None, "0");
}
