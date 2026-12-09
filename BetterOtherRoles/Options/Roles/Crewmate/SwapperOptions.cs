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
    ///     Gets how many swaps the Swapper may have at once: a swap given by the tasks at this number is lost. The start
    ///     swaps go down to it.
    /// </summary>
    public ModdedNumberOption MaxCharges { get; } =
        new("BetterOtherRoles.Option.Swapper.MaxCharges", 5f, 0f, 10f, 1f, MiraNumberSuffixes.None, "0")
        {
            ChangedEvent = _ => OptionGroupSingleton<SwapperOptions>.Instance.ClampInitialCharges(),
        };

    /// <summary>
    ///     Gets the swaps at the start of the game, at most <see cref="MaxCharges"/>.
    /// </summary>
    public ModdedNumberOption InitialCharges { get; } =
        new("BetterOtherRoles.Option.Swapper.InitialCharges", 1f, 0f, 10f, 1f, MiraNumberSuffixes.None, "0")
        {
            ChangedEvent = _ => OptionGroupSingleton<SwapperOptions>.Instance.ClampInitialCharges(),
        };

    /// <summary>
    ///     Gets the swaps the Swapper starts with, never above <see cref="MaxCharges"/> (also for a value from the config).
    /// </summary>
    [MiraIgnore]
    public int InitialChargeCount => (int)Math.Min(InitialCharges.Value, MaxCharges.Value);

    /// <summary>
    ///     Gets the tasks to do for one more swap.
    /// </summary>
    public ModdedNumberOption RechargeTasks { get; } =
        new("BetterOtherRoles.Option.Swapper.RechargeTasks", 2f, 1f, 10f, 1f, MiraNumberSuffixes.None, "0");

    // The start swaps brought down to the max swaps (the host only: it sends the option to the others).
    private void ClampInitialCharges()
    {
        if (!AmongUsClient.Instance || !AmongUsClient.Instance.AmHost || InitialCharges.Value <= MaxCharges.Value) return;

        Info($"[Swapper] Start swaps {InitialCharges.Value} above the max swaps {MaxCharges.Value}: brought down"); // Development Debug Log
        InitialCharges.SetValue(MaxCharges.Value);
    }
}
