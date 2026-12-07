using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using MiraAPI.GameOptions;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Mini (BetterOtherRoles 1.7.1): one player per game, small, who grows up in
///     <see cref="MiniOptions.GrowingUpDuration"/> seconds. Everything it does is in <see cref="Modules.Modifiers.BorMini"/>.
/// </summary>
public sealed class MiniModifier : BorGameModifier
{
    public override string IdPart => "Mini";

    public override IBorModifierOptions Options => OptionGroupSingleton<MiniOptions>.Instance;
}
