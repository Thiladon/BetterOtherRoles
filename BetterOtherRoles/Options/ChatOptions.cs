using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Translation;

namespace BetterOtherRoles.Options;

/// <summary>
///     Chat options: the impostor chat (<see cref="Modules.Chat.BorImpostorChatTeam"/>) and how all the team chats are
///     shown (<see cref="Modules.Chat.BorTeamChat"/>).
/// </summary>
public sealed class ChatOptions : AbstractOptionGroup
{
    public override string GroupName => MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.Chat", "Chat");

    public override uint GroupPriority => 6;

    /// <summary>
    ///     Gets when the impostors have their own chat (<see cref="Modules.Chat.BorImpostorChatTeam"/>): never, in meetings,
    ///     or during the whole game (<see cref="ImpostorChatMode"/>).
    /// </summary>
    public ModdedEnumOption<ImpostorChatMode> ImpostorChat { get; } =
        new("BetterOtherRoles.Option.Gameplay.ImpostorChat", ImpostorChatMode.Meetings,
            ["BetterOtherRoles.Option.Gameplay.ImpostorChatOff", "BetterOtherRoles.Option.Gameplay.ImpostorChatMeetings", "BetterOtherRoles.Option.Gameplay.ImpostorChatWholeGame"]);

    /// <summary>
    ///     Gets whether every team chat (impostors, Lovers) is a chat of its own (colored button, own list). Off: all of
    ///     them in the public list (in the bubbles of their team), only out of meetings for a living player, who writes
    ///     in the chat of the game, to the team chosen with Tab; in meetings, everyone has the public chat only.
    /// </summary>
    public ModdedToggleOption TeamChatsSeparate { get; } = new("BetterOtherRoles.Option.Gameplay.ImpostorChatSeparate", true);
}

/// <summary>
///     When the impostors have their own chat.
/// </summary>
public enum ImpostorChatMode
{
    Off,
    Meetings,
    WholeGame,
}
