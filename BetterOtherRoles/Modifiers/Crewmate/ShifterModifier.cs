using BetterOtherRoles.Buttons.Modifiers;
using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Crewmate;
using BetterOtherRoles.Roles.Crewmate;
using MiraAPI.GameOptions;
using MiraAPI.Hud;

namespace BetterOtherRoles.Modifiers.Crewmate;

/// <summary>
///     Shifter (BetterOtherRoles 1.7.1): one crewmate, not the Spy, who may choose a player once; at the next ejection it
///     takes its role and gives its own, or dies if the player is an impostor or a neutral (<see cref="Modules.Modifiers.BorShifter"/>).
/// </summary>
public sealed class ShifterModifier : BorGameModifier
{
    public override string IdPart => "Shifter";

    public override IBorModifierOptions Options => OptionGroupSingleton<ShifterOptions>.Instance;

    public override bool CrewmatesOnly => true;

    public override bool IsValidRole(RoleBehaviour role) => role is not SpyRole;

    // The game shows the buttons when the role is set (RoleBehaviour.Initialize → HudManager.SetHudActive), before the
    // modifier comes: the shift button is shown now, else only after the first meeting.
    public override void OnActivate()
    {
        base.OnActivate();
        if (!Player || !Player.AmOwner || Player.Data == null || !Player.Data.Role) return;

        Info("[Shifter] Modifier given to the local player: shift button shown"); // Development Debug Log
        CustomButtonSingleton<ShifterShiftButton>.Instance.SetActive(true, Player.Data.Role);
    }
}
