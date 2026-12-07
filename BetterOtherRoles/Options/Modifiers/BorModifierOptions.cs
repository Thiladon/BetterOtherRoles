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
    ///     Gets how many players get the modifier, or null for a modifier given to one player only.
    /// </summary>
    ModdedNumberOption? Quantity { get; }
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
    ///     Makes the quantity option of a modifier, shown when its chance is not 0.
    /// </summary>
    /// <param name="chance">Gets the chance option of the modifier.</param>
    /// <returns>The option.</returns>
    public static ModdedNumberOption Quantity(Func<ModdedNumberOption> chance) =>
        new("BetterOtherRoles.Option.Modifier.Quantity", 1f, 1f, 15f, 1f, MiraNumberSuffixes.None, "0")
        {
            Visible = () => chance().Value > 0f,
        };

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
