using System.Globalization;
using System.Text;
using BetterOtherRoles.Utilities;

namespace BetterOtherRoles.Modules.Commands;

/// <summary>
///     Tools shared by the chat commands: answers, player names, text comparison.
/// </summary>
public static class BorCommandUtils
{
    /// <summary>
    ///     Answers the player who typed the command, with a message of the mod ("[BOR] : ...").
    /// </summary>
    /// <param name="message">The message, already translated.</param>
    public static void Reply(string message)
    {
        Info($"[Command] Reply: {message}");
        BorChat.AddSystemMessage(message);
    }

    /// <summary>
    ///     Gets the players still in the game, the longest names first (a name may start with another one).
    /// </summary>
    /// <returns>The players.</returns>
    public static IEnumerable<PlayerControl> GetPlayers()
    {
        return PlayerControl.AllPlayerControls.ToArray()
            .Where(x => x.Data != null && !x.Data.Disconnected)
            .OrderByDescending(x => x.Data.PlayerName.Length);
    }

    /// <summary>
    ///     Reads the last argument (a role or a value, always one word) and the text before it (a player name, which may
    ///     contain spaces: /set Thilladon 1 Medic).
    /// </summary>
    /// <param name="args">The arguments of the command.</param>
    /// <param name="before">The text before the last word (empty if there is only one word).</param>
    /// <returns>The last word.</returns>
    public static string TakeLastArgument(string args, out string before)
    {
        args = args.Trim();
        var space = args.LastIndexOf(' ');
        before = space < 0 ? string.Empty : args[..space].Trim();
        return space < 0 ? args : args[(space + 1)..];
    }

    /// <summary>
    ///     Gets the player with this exact name (any case, spaces included).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The player, or null.</returns>
    public static PlayerControl? FindPlayer(string name)
    {
        return GetPlayers().FirstOrDefault(x => string.Equals(x.Data.PlayerName.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Gets the player named by all the arguments (spaces included), or the local player without a name.
    /// </summary>
    /// <param name="args">The arguments of the command: a player name, or empty.</param>
    /// <param name="name">The name read.</param>
    /// <returns>The player, or null if no player has this name.</returns>
    public static PlayerControl? FindPlayerOrSelf(string args, out string name)
    {
        name = args.Trim();
        return name.Length == 0 ? PlayerControl.LocalPlayer : FindPlayer(name);
    }

    /// <summary>
    ///     Reads "[player] value": the value is the last word, the player name everything before it (spaces included);
    ///     with only one word, the player is the local player.
    /// </summary>
    /// <param name="args">The arguments of the command.</param>
    /// <param name="name">The player name read (empty for the local player).</param>
    /// <param name="rest">The value, in one word.</param>
    /// <returns>The player named, the local player without a name, or null if no player has this name.</returns>
    public static PlayerControl? TakePlayerOrSelf(string args, out string name, out string rest)
    {
        rest = TakeLastArgument(args, out name);
        return name.Length == 0 ? PlayerControl.LocalPlayer : FindPlayer(name);
    }

    /// <summary>
    ///     Lower case, without spaces nor accents ("Shérif" == "sherif").
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text to compare.</returns>
    public static string Normalize(string text)
    {
        var builder = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (!char.IsWhiteSpace(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }

    /// <summary>
    ///     A whole number written without culture ("10").
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string ToText(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
