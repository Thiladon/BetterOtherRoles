using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using MiraAPI.GameOptions;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Tie Breaker (BetterOtherRoles 1.7.1): its vote breaks a tie (<see cref="Modules.Modifiers.BorTiebreaker"/>).
/// </summary>
public sealed class TiebreakerModifier : BorGameModifier
{
    public override string IdPart => "Tiebreaker";

    public override IBorModifierOptions Options => OptionGroupSingleton<TiebreakerOptions>.Instance;
}
