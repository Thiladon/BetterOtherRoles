using BetterOtherRoles.Modifiers;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using UnityEngine;

namespace BetterOtherRoles.Options.Modifiers;

/// <summary>
///     General options of the modifiers (BetterOtherRoles 1.7.1, ids 306, 307 and 1009), at the top of the modifiers
///     menu: how many players get a modifier, and the modifiers hidden from their own player until death.
/// </summary>
public sealed class ModifierOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.Modifiers", "Modifiers");

    public override MenuCategory ParentMenu => MenuCategory.Modifiers;

    public override Color GroupColor => BorGameModifier.ModifierColor;

    public override uint GroupPriority => 0;

    /// <summary>
    ///     Gets the fewest modifiers given in a game.
    /// </summary>
    public ModdedNumberOption MinModifiers { get; } =
        new("BetterOtherRoles.Option.Modifiers.Min", 15f, 0f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets the most modifiers given in a game.
    /// </summary>
    public ModdedNumberOption MaxModifiers { get; } =
        new("BetterOtherRoles.Option.Modifiers.Max", 15f, 0f, 15f, 1f, MiraNumberSuffixes.None, "0");

    /// <summary>
    ///     Gets whether the VIP, the Bait and the Bloody do not know their modifier until they die.
    /// </summary>
    public ModdedToggleOption HiddenUntilDeath { get; } = new("BetterOtherRoles.Option.Modifiers.HiddenUntilDeath", true);

    /// <summary>
    ///     Gets whether the local player sees a modifier hidden until death (<see cref="HiddenUntilDeath"/>): once dead,
    ///     or once the game is over.
    /// </summary>
    /// <param name="player">The player who has the modifier.</param>
    /// <returns>Whether the modifier is hidden.</returns>
    public static bool IsHidden(PlayerControl? player)
    {
        var local = PlayerControl.LocalPlayer;
        return OptionGroupSingleton<ModifierOptions>.Instance.HiddenUntilDeath.Value && player && player!.AmOwner &&
               local && local.Data != null && !local.Data.IsDead && AmongUsClient.Instance && !AmongUsClient.Instance.IsGameOver;
    }
}
