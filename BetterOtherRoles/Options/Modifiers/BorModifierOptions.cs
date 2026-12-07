using BetterOtherRoles.Modifiers;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers;

/// <summary>
///     Options every modifier has (BetterOtherRoles 1.7.1): its chance, from 0 % to 100 % by 10 %, and how many players
///     get it (1 to 15), when it can be given to several players.
///     MiraAPI only registers the properties declared by the group itself: each group declares its own
///     <see cref="Chance"/> and <see cref="Quantity"/>, made with <see cref="BorModifierOptionUtils"/>.
/// </summary>
public interface IBorModifierOptions
{
    /// <summary>
    ///     Gets the chance of the modifier, in percent.
    /// </summary>
    ModdedNumberOption Chance { get; }

    /// <summary>
    ///     Gets how many players get the modifier: 0 to 15, 0 or 1 for a modifier given to one player only, 0 or 2 for the
    ///     Lovers (one couple). The modifier is given when both its quantity and its chance are not 0.
    /// </summary>
    ModdedNumberOption Quantity { get; }
}

/// <summary>
///     Makes the options of <see cref="IBorModifierOptions"/>, and gives the look of the modifier groups.
/// </summary>
public static class BorModifierOptionUtils
{
    /// <summary>
    ///     Makes the chance option of a modifier (0 % by default, as in BetterOtherRoles).
    /// </summary>
    /// <returns>The option.</returns>
    public static ModdedNumberOption Chance() =>
        new("BetterOtherRoles.Option.Modifier.Chance", 0f, 0f, 100f, 10f, MiraNumberSuffixes.Percent, "0");

    /// <summary>
    ///     Makes the quantity option of a modifier (set by its line in the modifiers tab, as the count of a role).
    /// </summary>
    /// <param name="max">The most players getting it: 15, 1 for a modifier given to one player only.</param>
    /// <param name="step">The step: 2 for a modifier given to a couple (0 or 2).</param>
    /// <returns>The option.</returns>
    public static ModdedNumberOption Quantity(float max = 15f, float step = 1f) =>
        new("BetterOtherRoles.Option.Modifier.Quantity", step, 0f, max, step, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the name of the group of a modifier.
    /// </summary>
    /// <param name="idPart">The id of the modifier (<see cref="BorGameModifier.IdPart"/>).</param>
    /// <returns>The name.</returns>
    public static string GroupName(string idPart) => MiraLocaleManager.Get($"BetterOtherRoles.Modifier.{idPart}", idPart);

    /// <summary>
    ///     Gets the color of the modifier groups: the one of the Game Settings page (the MiraAPI default), as the user asked.
    /// </summary>
    public static Color GroupColor => MiraAPI.MiraApiPlugin.DefaultHeaderColor;
}
