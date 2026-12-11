using BetterOtherRoles.Modifiers.Universal;
using BetterOtherRoles.Options;
using BetterOtherRoles.Options.Modifiers.Universal;
using BetterOtherRoles.Patches.Misc;
using BetterOtherRoles.Patches.Roles;
using Hazel;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;
using UnityEngine;
using PoolList = Il2CppSystem.Collections.Generic.List<PoolableBehavior>;

namespace BetterOtherRoles.Modules.Chat;

/// <summary>
///     A chat of a team (<see cref="BorTeamChat"/>): who is in it, when it can be shown, its colors and texts, and its
///     own list of messages (the scroller content and the bubbles), its button and its unread dot.
/// </summary>
public abstract class BorChatTeam
{
    /// <summary>
    ///     Gets the tag of the logs.
    /// </summary>
    public abstract string Tag { get; }

    /// <summary>
    ///     Gets the start of the locale keys of its texts (Only, Active, ReadOnly, CannotWrite).
    /// </summary>
    public abstract string LocalePrefix { get; }

    /// <summary>
    ///     Gets the default texts: the chat alone, with the other chats, read only, and the refusal to a dead player.
    /// </summary>
    public abstract (string Only, string Active, string ReadOnly, string CannotWrite) DefaultTexts { get; }

    /// <summary>
    ///     Gets the background of the chat while it is shown.
    /// </summary>
    public abstract Color BackgroundColor { get; }

    /// <summary>
    ///     Gets the color of its bubbles.
    /// </summary>
    public abstract Color BubbleColor { get; }

    /// <summary>
    ///     Gets the color of its text under the chat.
    /// </summary>
    public abstract Color TextColor { get; }

    /// <summary>
    ///     Gets the tint of its button.
    /// </summary>
    public abstract Color ButtonColor { get; }

    /// <summary>
    ///     Gets whether the team chats have a list of their own (<see cref="ChatOptions.TeamChatsSeparate"/>, for all of
    ///     them); else their messages go to the public list, in their bubbles, and they are only the chat of a living
    ///     player out of meetings.
    /// </summary>
    public static bool Separate => OptionGroupSingleton<ChatOptions>.Instance.TeamChatsSeparate.Value;

    /// <summary>
    ///     Gets whether the chat can be shown now, for its members (options, meeting, in game).
    /// </summary>
    public abstract bool Available { get; }

    /// <summary>
    ///     Gets whether a player is in the team, dead or alive.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>Whether it is.</returns>
    public abstract bool IsMember(PlayerControl? player);

    /// <summary>
    ///     Sends a message to one member.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="clientId">The client of the member.</param>
    /// <param name="text">The text.</param>
    public abstract void SendTo(PlayerControl sender, int clientId, string text);

    /// <summary>
    ///     Gets whether the local player can show the chat.
    /// </summary>
    public bool CanShow => Available && IsMember(PlayerControl.LocalPlayer);

    /// <summary>
    ///     Gets whether the local player can write in the chat (alive).
    /// </summary>
    public bool CanWrite => CanShow && !PlayerControl.LocalPlayer.Data.IsDead;

    /// <summary>
    ///     Gets or sets its list of messages (scroller content).
    /// </summary>
    public Transform? Items { get; set; }

    /// <summary>
    ///     Gets or sets its active bubbles.
    /// </summary>
    public PoolList? Bubbles { get; set; }

    /// <summary>
    ///     Gets or sets its button, next to the chat button of the game.
    /// </summary>
    public PassiveButton? Button { get; set; }

    /// <summary>
    ///     Gets or sets the unread dot of its button.
    /// </summary>
    public SpriteRenderer? UnreadDot { get; set; }

    /// <summary>
    ///     Forgets the objects of the previous chat (a new chat was made).
    /// </summary>
    public void Reset()
    {
        Items = null;
        Bubbles = null;
        Button = null;
        UnreadDot = null;
    }

    // In game, out of the intro and the ejection.
    protected static bool IsInGame =>
        AmongUsClient.Instance && AmongUsClient.Instance.IsGameStarted && ShipStatus.Instance && IntroStatePatches.IntroEnded &&
        !ExileController.Instance;
}

/// <summary>
///     Impostor chat (TOU-Mira 1.7.9 team chat, impostors only), option <see cref="ChatOptions.ImpostorChat"/>: never,
///     in meetings, or during the whole game. With the team chats together (<see cref="ChatOptions.TeamChatsSeparate"/>
///     off), never in meetings: everyone has the public chat there.
/// </summary>
public sealed class BorImpostorChatTeam : BorChatTeam
{
    public static BorImpostorChatTeam Instance { get; } = new();

    public override string Tag => "[ImpostorChat]";

    public override string LocalePrefix => "BetterOtherRoles.ImpostorChat.";

    public override (string Only, string Active, string ReadOnly, string CannotWrite) DefaultTexts =>
        ("Impostor chat", "Impostor chat (Tab: next chat)", "Impostor chat, read only (Tab: next chat)", "Dead impostors can only read this chat.");

    public override Color BackgroundColor => new(0.35f, 0.12f, 0.12f, 0.85f);

    public override Color BubbleColor => new(1f, 0.82f, 0.82f, 1f);

    public override Color TextColor => new(1f, 0.45f, 0.45f, 1f);

    public override Color ButtonColor => new(1f, 0.35f, 0.35f, 1f);

    private static ImpostorChatMode Mode => OptionGroupSingleton<ChatOptions>.Instance.ImpostorChat.Value;

    public override bool Available
    {
        get
        {
            if (Mode == ImpostorChatMode.Off) return false;
            if (MeetingHud.Instance) return Separate;

            return Mode == ImpostorChatMode.WholeGame && IsInGame;
        }
    }

    // A dead player has a ghost role, not always of the impostor team for the roles of the mod: its role while alive
    // (AliveRolePatches) tells it.
    public override bool IsMember(PlayerControl? player)
    {
        if (!player || !player!.Data || !player.Data.Role) return false;
        if (player.Data.Role.IsImpostor) return true;
        if (!player.Data.IsDead) return false;

        var aliveRole = AliveRolePatches.Get(player);
        if (aliveRole == null || !RoleManager.InstanceExists) return false;

        var role = RoleManager.Instance.GetRole(aliveRole.Value);
        return role && role.IsImpostor;
    }

    public override void SendTo(PlayerControl sender, int clientId, string text) =>
        Rpc<ImpostorChatRpc>.Instance.SendTo(sender, clientId, text);

    /// <summary>
    ///     Impostor chat message, sent to one impostor (SendTo): its sender is the player object of the RPC.
    /// </summary>
    [RegisterCustomRpc((uint)BorRpc.ImpostorChat)]
    public sealed class ImpostorChatRpc(BetterOtherRolesPlugin plugin, uint id) : BorTeamChatRpc(plugin, id)
    {
        protected override BorChatTeam Team => Instance;
    }
}

/// <summary>
///     Lovers chat (BetterOtherRoles 1.7.1 Lovers.enableChat, <see cref="LoversOptions.EnableChat"/>): the two Lovers,
///     in game, out of meetings (in meetings, the public chat only); a dead Lover reads only.
/// </summary>
public sealed class BorLoversChatTeam : BorChatTeam
{
    public static BorLoversChatTeam Instance { get; } = new();

    public override string Tag => "[LoversChat]";

    public override string LocalePrefix => "BetterOtherRoles.LoversChat.";

    public override (string Only, string Active, string ReadOnly, string CannotWrite) DefaultTexts =>
        ("Lovers chat", "Lovers chat (Tab: next chat)", "Lovers chat, read only (Tab: next chat)", "A dead Lover can only read this chat.");

    public override Color BackgroundColor => new(0.35f, 0.1f, 0.27f, 0.85f);

    public override Color BubbleColor => new(1f, 0.82f, 0.95f, 1f);

    public override Color TextColor => new(1f, 0.5f, 0.85f, 1f);

    public override Color ButtonColor => new(1f, 0.45f, 0.85f, 1f);

    public override bool Available =>
        OptionGroupSingleton<LoversOptions>.Instance.EnableChat.Value && !MeetingHud.Instance && IsInGame;

    public override bool IsMember(PlayerControl? player) => player && player!.HasModifier<LoversModifier>();

    public override void SendTo(PlayerControl sender, int clientId, string text) =>
        Rpc<LoversChatRpc>.Instance.SendTo(sender, clientId, text);

    /// <summary>
    ///     Lovers chat message, sent to the other Lover (SendTo): its sender is the player object of the RPC.
    /// </summary>
    [RegisterCustomRpc((uint)BorRpc.LoversChat)]
    public sealed class LoversChatRpc(BetterOtherRolesPlugin plugin, uint id) : BorTeamChatRpc(plugin, id)
    {
        protected override BorChatTeam Team => Instance;
    }
}

/// <summary>
///     Message of a team chat, sent to one member: shown by a member, from a member, when the chat can be shown.
/// </summary>
public abstract class BorTeamChatRpc(BetterOtherRolesPlugin plugin, uint id) : PlayerCustomRpc<BetterOtherRolesPlugin, string>(plugin, id)
{
    protected abstract BorChatTeam Team { get; }

    public override RpcLocalHandling LocalHandling => RpcLocalHandling.None;

    public override void Write(MessageWriter writer, string? data) => writer.Write(data ?? string.Empty);

    public override string Read(MessageReader reader) => reader.ReadString();

    public override void Handle(PlayerControl innerNetObject, string? data)
    {
        var team = Team;
        Info($"{team.Tag} RPC from {(innerNetObject ? innerNetObject.Data?.PlayerName : "?")}: \"{data}\", can show {team.CanShow}, sender member {team.IsMember(innerNetObject)}");
        if (string.IsNullOrEmpty(data) || !team.CanShow || !team.IsMember(innerNetObject)) return;

        BorTeamChat.AddMessage(team, innerNetObject, data!);
    }
}
