using BetterOtherRoles.Modules.Modifiers;
using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using MiraAPI.GameOptions;
using MiraAPI.Translation;

namespace BetterOtherRoles.Modifiers.Universal;

/// <summary>
///     Lovers (BetterOtherRoles 1.7.1): two players in love, given before the other modifiers. Everything they do is in
///     <see cref="BorLovers"/>.
/// </summary>
public sealed class LoversModifier : BorGameModifier
{
    public override string IdPart => "Lovers";

    public override IBorModifierOptions Options => OptionGroupSingleton<LoversOptions>.Instance;

    public override bool GivenByPair => true;

    public override string GetDescription()
    {
        var other = Player ? BorLovers.OtherLover(Player) : null;
        return string.Format(BetterOtherRolesPlugin.Culture, MiraLocaleManager.Get("BetterOtherRoles.Modifier.Lovers.Description", "You are in love with {0}"),
            other && other!.Data != null ? other.Data.PlayerName : string.Empty);
    }

    // The win of the Lovers (BetterOtherRoles EndGamePatch): their own win, or the crew's win while both are alive and
    // none of them is a killer; else the win of their role.
    public override bool? DidWin(GameOverReason reason) => BorLovers.DidWin(Player, reason);
}
