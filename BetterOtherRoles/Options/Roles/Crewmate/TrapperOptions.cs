using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Trapper options, taken from BetterOtherRoles 1.7.1 (ids 420 to 454), with a start cooldown (the start cooldowns
///     of the mod). The spawn chance is handled by MiraAPI (<see cref="TrapperRole.Configuration"/>).
/// </summary>
public sealed class TrapperOptions : AbstractRoleOptionGroup<TrapperRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Trapper", "Trapper");

    /// <summary>
    ///     Gets the cooldown of the trap button.
    /// </summary>
    public ModdedNumberOption Cooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Trapper.Cooldown", 30f);

    /// <summary>
    ///     Gets the cooldown of the trap button when the game starts.
    /// </summary>
    public ModdedNumberOption StartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Trapper.StartCooldown");

    /// <summary>
    ///     Gets the most trap charges (half of them at the start).
    /// </summary>
    public ModdedNumberOption MaxCharges { get; } =
        new("BetterOtherRoles.Option.Trapper.MaxCharges", 5f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the tasks to do for one more charge.
    /// </summary>
    public ModdedNumberOption RechargeTasks { get; } =
        new("BetterOtherRoles.Option.Trapper.RechargeTasks", 2f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets how many players a trap catches before it tells who they were.
    /// </summary>
    public ModdedNumberOption TriggersToReveal { get; } =
        new("BetterOtherRoles.Option.Trapper.TriggersToReveal", 3f, 2f, 10f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether the trapped players are grey on the map of the Trapper.
    /// </summary>
    public ModdedToggleOption AnonymousMap { get; } = new("BetterOtherRoles.Option.Trapper.AnonymousMap", false);

    /// <summary>
    ///     Gets what the trap logs tell about the trapped players.
    /// </summary>
    public ModdedEnumOption<TrapperInfo> InfoType { get; } =
        new("BetterOtherRoles.Option.Trapper.InfoType", TrapperInfo.Role,
            ["BetterOtherRoles.Option.Trapper.InfoRole", "BetterOtherRoles.Option.Trapper.InfoGoodEvil", "BetterOtherRoles.Option.Trapper.InfoName"]);

    /// <summary>
    ///     Gets how long a trapped player is held (BOR "Time before trap is active").
    /// </summary>
    public ModdedNumberOption TrapDuration { get; } =
        new("BetterOtherRoles.Option.Trapper.TrapDuration", 5f, 1f, 15f, 1f, MiraNumberSuffixes.Seconds, "0");
}

/// <summary>
///     What the trap logs tell about the trapped players.
/// </summary>
public enum TrapperInfo
{
    Role,
    GoodEvil,
    Name,
}
