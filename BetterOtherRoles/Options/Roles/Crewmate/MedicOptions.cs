using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Crewmate;

/// <summary>
///     Medic options, taken from BetterOtherRoles 1.7.1 (ids 143 to 146). The spawn chance is handled by MiraAPI
///     (<see cref="MedicRole.Configuration"/>).
/// </summary>
public sealed class MedicOptions : AbstractRoleOptionGroup<MedicRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Medic", "Medic");

    /// <summary>
    ///     Gets who sees the shield.
    /// </summary>
    public ModdedEnumOption<MedicShowShielded> ShowShielded { get; } =
        new("BetterOtherRoles.Option.Medic.ShowShielded", MedicShowShielded.Everyone,
            ["BetterOtherRoles.Option.Medic.ShowEveryone", "BetterOtherRoles.Option.Medic.ShowShieldedAndMedic",
                "BetterOtherRoles.Option.Medic.ShowMedic"]);

    /// <summary>
    ///     Gets whether the shielded player sees a flash when a kill on them fails.
    /// </summary>
    public ModdedToggleOption ShowAttemptToShielded { get; } = new("BetterOtherRoles.Option.Medic.ShowAttemptToShielded", false);

    /// <summary>
    ///     Gets when the shield starts, and when it can be seen.
    /// </summary>
    public ModdedEnumOption<MedicShieldActivation> ShieldActivation { get; } =
        new("BetterOtherRoles.Option.Medic.ShieldActivation", MedicShieldActivation.Instantly,
            ["BetterOtherRoles.Option.Medic.ActivationInstantly", "BetterOtherRoles.Option.Medic.ActivationVisibleAfterMeeting",
                "BetterOtherRoles.Option.Medic.ActivationAfterMeeting"]);

    /// <summary>
    ///     Gets whether the Medic sees a flash when a kill on the shielded player fails.
    /// </summary>
    public ModdedToggleOption ShowAttemptToMedic { get; } = new("BetterOtherRoles.Option.Medic.ShowAttemptToMedic", false);

    /// <summary>
    ///     Gets whether a body reported by the Medic gives the time since the murder in the chat (BetterOtherRoles 1.7.1
    ///     BodyReportPatch, always on there; on by default).
    /// </summary>
    public ModdedToggleOption ShowKillTime { get; } = new("BetterOtherRoles.Option.Medic.ShowKillTime", true);

    /// <summary>
    ///     Gets whether a body reported by the Medic gives information on the killer in the chat, as the Detective
    ///     (Town of Us Show Reports In Chat; off by default, not in BetterOtherRoles); on the same line as the time.
    /// </summary>
    public ModdedToggleOption ShowReports { get; } = new("BetterOtherRoles.Option.Medic.ShowReports", false);

    /// <summary>
    ///     Gets how long after the death the report of the Medic gives the name of the killer.
    /// </summary>
    public ModdedNumberOption ReportNameDuration { get; } =
        new("BetterOtherRoles.Option.Medic.ReportNameDuration", 0f, 0f, 60f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")
        {
            Visible = () => OptionGroupSingleton<MedicOptions>.Instance.ShowReports.Value,
        };

    /// <summary>
    ///     Gets how long after the death the report of the Medic gives the color type (lighter or darker) of the killer.
    /// </summary>
    public ModdedNumberOption ReportColorDuration { get; } =
        new("BetterOtherRoles.Option.Medic.ReportColorDuration", 15f, 0f, 120f, 2.5f, MiraNumberSuffixes.Seconds, "0.0")
        {
            Visible = () => OptionGroupSingleton<MedicOptions>.Instance.ShowReports.Value,
        };
}

/// <summary>
///     Who sees the shield of the Medic.
/// </summary>
public enum MedicShowShielded
{
    Everyone,
    ShieldedAndMedic,
    Medic,
}

/// <summary>
///     When the shield of the Medic starts.
/// </summary>
public enum MedicShieldActivation
{
    /// <summary>At once, seen at once.</summary>
    Instantly,

    /// <summary>At once, seen by the others after the next meeting.</summary>
    VisibleAfterMeeting,

    /// <summary>After the next meeting.</summary>
    AfterMeeting,
}
