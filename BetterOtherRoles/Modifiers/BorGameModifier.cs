using BetterOtherRoles.Options.Modifiers;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Player;
using MiraAPI.Modifiers.ModifierDisplay;
using MiraAPI.Modifiers.Types;
using MiraAPI.Translation;
using UnityEngine;

namespace BetterOtherRoles.Modifiers;

/// <summary>
///     Modifier of BetterOtherRoles 1.7.1. Given at the game start by <see cref="Modules.Modifiers.BorModifierSelector"/>
///     (as in BetterOtherRoles), not by MiraAPI: the chance and the quantity only read the options of the modifier.
/// </summary>
public abstract class BorGameModifier : GameModifier
{
    /// <summary>
    ///     Gets the color of the modifiers (yellow in BetterOtherRoles).
    /// </summary>
    public static Color ModifierColor => Color.yellow;

    /// <summary>
    ///     Gets the id of the modifier in the locale keys: BetterOtherRoles.Modifier.{IdPart}.
    /// </summary>
    public abstract override string IdPart { get; }

    public override string ModifierName => MiraLocaleManager.Get($"BetterOtherRoles.Modifier.{IdPart}", IdPart);

    public override Color FreeplayFileColor => ModifierColor;

    public override string GetDescription() => MiraLocaleManager.Get($"BetterOtherRoles.Modifier.{IdPart}.Description", string.Empty);

    /// <summary>
    ///     Gets the options of the modifier (chance and quantity).
    /// </summary>
    public abstract IBorModifierOptions Options { get; }

    /// <summary>
    ///     Gets whether only the crewmates get it (neither impostors nor neutrals; BetterOtherRoles Sunglasses, Shifter).
    /// </summary>
    public virtual bool CrewmatesOnly => false;

    /// <summary>
    ///     Gets whether it is given to a pair of players before the others (the Lovers), not by the draw.
    /// </summary>
    public virtual bool GivenByPair => false;

    /// <summary>
    ///     Gets whether a player of this role may get it.
    /// </summary>
    /// <param name="role">The role given to the player.</param>
    /// <returns>Whether it may.</returns>
    public virtual bool IsValidRole(RoleBehaviour role) => true;

    /// <summary>
    ///     Gets the chance of the modifier, in percent.
    /// </summary>
    /// <returns>The chance.</returns>
    public int GetChance() => Mathf.RoundToInt(Options.Chance.Value);

    /// <summary>
    ///     Gets how many players get it (1 for a modifier given to one player only).
    /// </summary>
    /// <returns>The quantity (0: not given).</returns>
    public int GetQuantity() => Mathf.RoundToInt(Options.Quantity.Value);

    // Given by BorModifierSelector: MiraAPI's assignment is off (ModifierManager.MiraAssignsModifiers); these values only
    // show the options.
    public override int GetAssignmentChance() => GetChance();

    public override int GetAmountPerGame() => GetChance() > 0 ? GetQuantity() : 0;

    // The local player dead: the modifiers hidden until death (ModifierOptions.IsHidden) now show in MiraAPI's modifier
    // tab, which only refreshes itself when the modifiers change.
    [RegisterEvent]
    public static void PlayerDeathHandler(PlayerDeathEvent @event)
    {
        if (!@event.Player || !@event.Player.AmOwner || !ModifierDisplayComponent.Instance) return;

        Info($"[Modifiers] Local player dead: modifier tab refreshed"); // Development Debug Log
        ModifierDisplayComponent.Instance!.RefreshModifiers();
    }
}
