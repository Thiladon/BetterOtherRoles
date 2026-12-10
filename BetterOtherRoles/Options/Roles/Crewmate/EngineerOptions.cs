using BetterOtherRoles.Roles;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Engineer options, taken from BetterOtherRoles 1.7.1 (ids 91 and 92; 93, for the Jackal, is not ported). The spawn
///     chance is handled by MiraAPI (<see cref="BorEngineerRole.Configuration"/>).
/// </summary>
public sealed class EngineerOptions : AbstractRoleOptionGroup<BorEngineerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Engineer", "Engineer");

    /// <summary>
    ///     Gets how many sabotage fixes the Engineer may have at once: a fix given by the tasks at this number is lost.
    ///     The start fixes go down to it.
    /// </summary>
    public ModdedNumberOption MaxFixes { get; } =
        new("BetterOtherRoles.Option.Engineer.MaxFixes", 3f, 0f, 10f, 1f, MiraNumberSuffixes.None, "0")
        {
            ChangedEvent = _ => OptionGroupSingleton<EngineerOptions>.Instance.ClampStartFixes(),
        };

    /// <summary>
    ///     Gets how many sabotage fixes the Engineer starts with (BetterOtherRoles 1.7.1 Number Of Sabotage Fixes),
    ///     at most <see cref="MaxFixes"/>.
    /// </summary>
    public ModdedNumberOption StartFixes { get; } =
        new("BetterOtherRoles.Option.Engineer.StartFixes", 1f, 0f, 10f, 1f, MiraNumberSuffixes.None, "0")
        {
            ChangedEvent = _ => OptionGroupSingleton<EngineerOptions>.Instance.ClampStartFixes(),
        };

    /// <summary>
    ///     Gets the fixes the Engineer starts with, never above <see cref="MaxFixes"/> (also for a value from the config).
    /// </summary>
    [MiraIgnore]
    public int StartFixCount => (int)Math.Min(StartFixes.Value, MaxFixes.Value);

    /// <summary>
    ///     Gets how many tasks give the Engineer one more fix (Town of Us Fix Per Tasks), up to <see cref="MaxFixes"/>
    ///     at once; 0: never, as in BetterOtherRoles.
    /// </summary>
    public ModdedNumberOption FixPerTasks { get; } =
        new("BetterOtherRoles.Option.Engineer.FixPerTasks", 0f, 0f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets what the Engineer can do with the vents (as the Jester): use them fully by default (BetterOtherRoles 1.7.1),
    ///     hide in one only, or nothing.
    /// </summary>
    public ModdedEnumOption<BorVentMode> VentMode { get; } =
        new("BetterOtherRoles.Option.Engineer.VentMode", BorVentMode.Full,
            ["BetterOtherRoles.Option.Jester.VentModeNone", "BetterOtherRoles.Option.Jester.VentModeHide", "BetterOtherRoles.Option.Jester.VentModeFull"]);

    /// <summary>
    ///     Gets a value indicating whether the Engineer can go into the vents.
    /// </summary>
    [MiraIgnore]
    public bool CanVent => VentMode.Value != BorVentMode.None;

    public ModdedNumberOption VentCooldown { get; } =
        BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Engineer.VentCooldown", 0f, () => OptionGroupSingleton<EngineerOptions>.Instance.CanVent);

    public ModdedNumberOption VentStartCooldown { get; } =
        BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Engineer.VentStartCooldown", () => OptionGroupSingleton<EngineerOptions>.Instance.CanVent);

    /// <summary>
    ///     Gets the longest time in the vents (0: no limit, as in BetterOtherRoles), then the Engineer goes out.
    /// </summary>
    public ModdedNumberOption VentDuration { get; } =
        new("BetterOtherRoles.Option.Engineer.VentDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0", zeroInfinity: true)
        {
            Visible = () => OptionGroupSingleton<EngineerOptions>.Instance.CanVent,
        };

    /// <summary>
    ///     Gets whether the impostors see the vents outlined while the Engineer is in one.
    /// </summary>
    public ModdedToggleOption HighlightForImpostors { get; } = new("BetterOtherRoles.Option.Engineer.HighlightForImpostors", true)
    {
        Visible = () => OptionGroupSingleton<EngineerOptions>.Instance.CanVent,
    };

    // The start fixes brought down to the max fixes (the host only: it sends the option to the others).
    private void ClampStartFixes()
    {
        if (!AmongUsClient.Instance || !AmongUsClient.Instance.AmHost || StartFixes.Value <= MaxFixes.Value) return;

        Info($"[Engineer] Start fixes {StartFixes.Value} above the max fixes {MaxFixes.Value}: brought down"); // Development Debug Log
        StartFixes.SetValue(MaxFixes.Value);
    }
}
