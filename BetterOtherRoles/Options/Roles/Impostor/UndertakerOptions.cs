using BetterOtherRoles.Roles.Impostor;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;

namespace BetterOtherRoles.Options.Roles.Impostor;

/// <summary>
///     Undertaker options, taken from BetterOtherRoles 1.7.1 (ids 5010 and 5011), with a cooldown after a drop (TOU-Mira
///     1.7.9 DragCooldown, none by default as in BOR) and the vents with the body (TOU-Mira 1.7.9 CanVentWithBody, instead
///     of BOR "Disable vent while dragging"). The spawn chance is handled by MiraAPI (<see cref="UndertakerRole.Configuration"/>).
/// </summary>
public sealed class UndertakerOptions : AbstractRoleOptionGroup<UndertakerRole>
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Role.Undertaker", "Undertaker");

    /// <summary>
    ///     Gets the cooldown before dragging again, after a drop.
    /// </summary>
    public ModdedNumberOption DragCooldown { get; } = BorCooldownOptions.Cooldown("BetterOtherRoles.Option.Undertaker.DragCooldown", 0f);

    public ModdedNumberOption DragStartCooldown { get; } = BorCooldownOptions.StartCooldown("BetterOtherRoles.Option.Undertaker.DragStartCooldown");

    /// <summary>
    ///     Gets the change of speed while dragging a body, in percent (BetterOtherRoles 1.7.1).
    /// </summary>
    public ModdedNumberOption SpeedModifier { get; } =
        new("BetterOtherRoles.Option.Undertaker.SpeedModifier", 0f, -100f, 100f, 5f, MiraNumberSuffixes.Percent);

    /// <summary>
    ///     Gets whether the Undertaker may go into the vents with a body: it is then on the vent of the Undertaker.
    /// </summary>
    [ModdedToggleOption("BetterOtherRoles.Option.Undertaker.VentWithBody")]
    public bool VentWithBody { get; set; } = false;
}
