using BetterOtherRoles.Modules.Debug;
using BetterOtherRoles.Patches.Misc;
using BetterOtherRoles.Utilities;
using HarmonyLib;
using MiraAPI.Translation;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using PoolList = Il2CppSystem.Collections.Generic.List<PoolableBehavior>;

namespace BetterOtherRoles.Modules.Chat;

/// <summary>
///     Team chats (TOU-Mira 1.7.9 team chat): the impostor chat (<see cref="BorImpostorChatTeam"/>) and the Lovers chat
///     (<see cref="BorLoversChatTeam"/>), next to the public chat of the game.
///     <list type="bullet">
///         <item>
///             a colored chat button per team chat, left of the chat button of the game, opens it (closes the chat when
///             it is shown), the button of the game the public chat; Tab goes to the next chat while the chat is open;
///             each chat has its own list of messages, with a tinted background and a text; every meeting starts on the
///             public chat;
///         </item>
///         <item>
///             without the public chat (a living player out of meetings, the game gives it no chat), the first team chat
///             takes the chat button of the game, in its color, and the others keep their button: an impostor Lover has
///             two chats, each with its own bubble;
///         </item>
///         <item>
///             the living members write and read, the dead ones only read; a message is only sent to the members (one
///             RPC per member), so nobody else receives it; a dot on a team button tells a message was not read.
///         </item>
///     </list>
///     The lists share the bubble pool of the game: the shown list is the scroller content and the active bubbles of the
///     pool, swapped when switching. With the team chats together (<see cref="BorChatTeam.Separate"/> off, for all of
///     them), they have no list nor button of their own: they are only the chats of a living player out of meetings,
///     their messages in the public list, in their bubbles; with two of them (an impostor Lover), Tab chooses the one
///     written to (the text under the chat and the background tell it).
/// </summary>
[HarmonyPatch]
public static class BorTeamChat
{
    private static readonly Color ReadOnlyTint = new(0.6f, 0.6f, 0.6f, 1f);

    // Team chats, in the order of the buttons from the game button to the left (and of Tab).
    private static readonly BorChatTeam[] Teams = [BorImpostorChatTeam.Instance, BorLoversChatTeam.Instance];

    // The chat box of a dead member is greyed (RefreshInput), with the colors to give back.
    private static readonly Dictionary<IntPtr, (SpriteRenderer Renderer, Color Color)> GreyedColors = [];
    private static bool _inputReadOnly;

    // Rate limit of the game between two messages.
    private const float SendRate = 3f;

    // Space between two chat buttons, beyond the width of the icon.
    private const float ButtonGap = 0f;

    private static Transform? _publicItems;
    private static PoolList? _publicBubbles;
    private static TextMeshPro? _label;
    private static Color _backgroundColor = Color.white;
    private static bool _gameButtonHooked;

    // A bubble added to a team list (not moved to the public one).
    private static BorChatTeam? _adding;

    // The chat was made visible for a living player out of meetings.
    private static bool _shownForTeam;

    // Children of the chat button of the game: its panel, its icons (one per state) and its unread dot.
    private const string PanelName = "Background";
    private const string DotName = "chatIconNotification";
    private static readonly string[] IconNames = ["Inactive", "Active", "Selected"];

    // Width of the game icon when it is missing.
    private const float DefaultIconWidth = 0.56f;

    // One button (team button to game button, in the space of the game button), the frame under the team buttons, the
    // tint of the game button.
    private static float _pitch;
    private static bool _chatButtonMoved;
    private static bool _panelGrown;
    private static Color? _gameButtonTint;

    /// <summary>
    ///     Gets the team chat shown, or null for the public chat.
    /// </summary>
    public static BorChatTeam? Shown { get; private set; }

    // The public chat, as the game gives it: in meetings, or dead; and to the host in game with the Debug Mode
    // (TestModePatches).
    private static bool CanShowPublic =>
        MeetingHud.Instance || (PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.Data.IsDead) ||
        (BorDebugActions.CanUse && IntroStatePatches.IntroEnded);

    private static bool Separate => BorChatTeam.Separate;

    // Team chat chosen with Tab when they are together.
    private static BorChatTeam? _selected;

    // Without the public chat: the first team chat that can be shown takes the game button (together: the one chosen
    // with Tab).
    private static BorChatTeam? Main
    {
        get
        {
            if (CanShowPublic) return null;
            if (!Separate && _selected is { CanShow: true }) return _selected;

            return Teams.FirstOrDefault(x => x.CanShow);
        }
    }

    // The team chats with a button of their own, next to the game one.
    private static List<BorChatTeam> GetButtonTeams()
    {
        var main = Main;
        return Separate ? Teams.Where(x => x != main && x.CanShow).ToList() : [];
    }

    private static bool AnyCanShow => Teams.Any(x => x.CanShow);

    /// <summary>
    ///     Sends the text of the chat box to the members when a team chat is shown. Called by
    ///     <see cref="Commands.BorCommandManager"/> for a message that is not a command.
    /// </summary>
    /// <param name="chat">The chat.</param>
    /// <param name="text">The text, trimmed.</param>
    /// <returns>True if the message was taken (sent, or refused with a message).</returns>
    public static bool TrySend(ChatController chat, string text)
    {
        var team = Shown;
        if (team == null || text.Length == 0) return false;

        if (!team.CanWrite)
        {
            Info($"{team.Tag} Message refused: dead member, read only");
            BorChat.AddSystemMessage(GetText(team, "CannotWrite", team.DefaultTexts.CannotWrite));
            return true;
        }

        // The game shows the rate limit and sends nothing.
        if (chat.timeSinceLastMessage < SendRate) return false;

        chat.timeSinceLastMessage = 0f;
        var sender = PlayerControl.LocalPlayer;
        Info($"{team.Tag} {sender.Data?.PlayerName} sends \"{text}\" (separate {Separate}, main {Main == team})");
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player || player.AmOwner || !team.IsMember(player)) continue;

            Info($"{team.Tag} Routed to {player.Data?.PlayerName} (client {player.OwnerId})");
            team.SendTo(sender, player.OwnerId, text);
        }

        AddMessage(team, sender, text);
        chat.freeChatField.Clear();
        chat.quickChatMenu.Clear();
        chat.quickChatField.Clear();
        chat.UpdateChatMode();
        return true;
    }

    /// <summary>
    ///     Shows the public chat or a team chat (a team chat only, without the public chat).
    /// </summary>
    /// <param name="team">The team chat, or null for the public chat.</param>
    public static void Show(BorChatTeam? team)
    {
        var chat = GetChat();
        if (!chat || !EnsureLists(chat!)) return;

        if (team != null && !team.CanShow) team = null;

        // Together: a team chat is chosen (Tab), as the chat of a living player out of meetings.
        if (!Separate && team != null && !CanShowPublic) _selected = team;

        var main = Main;
        if (team == null && main != null) team = main;

        // Together, a team chat is only the chat of a living player out of meetings.
        if (!Separate && team != main) team = null;

        if (team != Shown)
        {
            Info($"[TeamChat] Shown chat: {team?.Tag ?? "public"} (main {main?.Tag ?? "none"}, buttons {GetButtonTeams().Count})");
            Shown = team;
            SwapLists(chat!, team);
            var list = ListOf(team);
            _publicItems!.gameObject.SetActive(list == _publicItems);
            foreach (var other in Teams)
            {
                if (other.Items) other.Items!.gameObject.SetActive(other.Items == list);
            }

            chat!.AlignAllBubbles();
        }

        if (team?.UnreadDot) team!.UnreadDot!.enabled = false;

        RefreshLook(chat!);
    }

    // A team button: opens its chat, shows it, or closes the chat when it is shown.
    private static void OnTeamButton(BorChatTeam team)
    {
        var chat = GetChat();
        if (!chat) return;

        if (!chat!.IsOpenOrOpening)
        {
            Show(team);
            chat.Toggle();
        }
        else if (Shown != team)
        {
            Show(team);
        }
        else
        {
            chat.Toggle();
        }
    }

    // Button of the game: the same for the public chat (for the main team chat without the public chat).
    private static void OnPublicButton()
    {
        var chat = GetChat();
        if (!chat) return;

        // Escape: the game clicks this button (back button of the open chat) to close the chat, whichever is shown.
        if (chat!.IsOpenOrOpening && Input.GetKeyDown(KeyCode.Escape))
        {
            chat.Toggle();
            return;
        }

        if (Main is { } main)
        {
            OnTeamButton(main);
            return;
        }

        if (chat.IsOpenOrOpening && Shown != null)
        {
            Show(null);
            return;
        }

        if (!chat.IsOpenOrOpening)
            Show(null);

        chat.Toggle();
    }

    /// <summary>
    ///     Adds a message of a team chat to its list.
    /// </summary>
    /// <param name="team">The team chat.</param>
    /// <param name="sender">The sender.</param>
    /// <param name="text">The text.</param>
    public static void AddMessage(BorChatTeam team, PlayerControl sender, string text)
    {
        var chat = GetChat();
        if (!chat || !EnsureLists(chat!)) return;

        // The game lights its unread dot for any message: kept only when its button shows the message (the main chat,
        // or a chat without its own list).
        var gameDot = chat!.chatNotifyDot;
        var gameDotWasOn = gameDot && gameDot.enabled;
        var onGameButton = !Separate || team == Main;

        _adding = team;
        try
        {
            SwapLists(chat, team);
            chat.AddChat(sender, text, true);
            if (gameDot && !gameDotWasOn && !onGameButton)
                gameDot.enabled = false;

            var bubbles = chat.chatBubblePool.activeChildren;
            var bubble = bubbles.Count > 0 ? bubbles[bubbles.Count - 1].TryCast<ChatBubble>() : null;
            if (bubble)
                bubble!.Background.color = team.BubbleColor;
        }
        finally
        {
            SwapLists(chat, Shown);
            chat.AlignAllBubbles();
            _adding = null;
        }

        if (!onGameButton && (Shown != team || !chat.IsOpenOrOpening) && team.UnreadDot)
            team.UnreadDot!.enabled = true;
    }

    private static string GetText(BorChatTeam team, string key, string fallback) => MiraLocaleManager.Get(team.LocalePrefix + key, fallback);

    private static ChatController? GetChat() => HudManager.InstanceExists ? HudManager.Instance.Chat : null;

    // The list of a chat: its own, or the public one.
    private static Transform? ListOf(BorChatTeam? team) => team != null && Separate ? team.Items : _publicItems;

    // The team lists: empty copies of the scroller content, next to it, each with its own active bubbles.
    private static bool EnsureLists(ChatController chat)
    {
        if (_publicItems && Teams.All(x => x.Items)) return true;

        var inner = _publicItems ? _publicItems! : chat.scroller.Inner;
        if (!inner) return false;

        if (!_publicItems)
        {
            _publicItems = inner;
            _publicBubbles = chat.chatBubblePool.activeChildren;
        }

        foreach (var team in Teams.Where(x => !x.Items))
        {
            team.Bubbles = new PoolList();
            var items = new GameObject($"Bor{team.Tag.Trim('[', ']')}Items") { layer = inner.gameObject.layer };
            items.transform.SetParent(inner.parent, false);
            items.transform.localPosition = inner.localPosition;
            items.transform.localRotation = inner.localRotation;
            items.transform.localScale = inner.localScale;
            items.SetActive(false);
            team.Items = items.transform;
        }

        return true;
    }

    private static void SwapLists(ChatController chat, BorChatTeam? team)
    {
        var own = team != null && Separate;
        chat.scroller.Inner = own ? team!.Items : _publicItems;
        chat.chatBubblePool.activeChildren = own ? team!.Bubbles : _publicBubbles;
    }

    // Buttons, background and text of the team chats.
    private static void RefreshLook(ChatController chat)
    {
        CreateButtons(chat);
        RefreshButtons(chat);
        var open = chat.IsOpenOrOpening;
        foreach (var team in Teams)
        {
            if (team.Button) team.Button!.SelectButton(open && Shown == team);
        }

        var main = Main;
        if (open)
            chat.chatButton.SelectButton(Shown == null || Shown == main);

        var background = chat.backgroundImage;
        if (background)
            background.color = Shown?.BackgroundColor ?? _backgroundColor;

        if (!_label)
        {
            _label = Object.Instantiate(chat.sendRateMessageText, chat.sendRateMessageText.transform.parent);
            _label.name = "BorTeamChatLabel";
        }

        _label!.gameObject.SetActive(Shown != null);
        if (Shown == null) return;

        _label.color = Shown.TextColor;
        var texts = Shown.DefaultTexts;
        if (Shown == main && GetButtonTeams().Count == 0 && Teams.Count(x => x.CanShow) <= 1)
            _label.text = GetText(Shown, "Only", texts.Only);
        else if (Shown.CanWrite)
            _label.text = GetText(Shown, "Active", texts.Active);
        else
            _label.text = GetText(Shown, "ReadOnly", texts.ReadOnly);
    }

    // Copies of the chat button of the game, in the color of each team, on its left; the click of the game button
    // goes through OnPublicButton.
    private static void CreateButtons(ChatController chat)
    {
        var gameButton = chat.chatButton;
        if (!gameButton) return;

        if (!_gameButtonHooked)
        {
            _gameButtonHooked = true;
            gameButton.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            gameButton.OnClick.AddListener((Action)OnPublicButton);

            // One button to the left: the width of the icon and a gap, in the space of the game button.
            var gameIcon = gameButton.transform.Find(IconNames[0])?.GetComponent<SpriteRenderer>();
            var width = gameIcon ? IconMax(gameIcon!) - IconMin(gameIcon!) : DefaultIconWidth;
            _pitch = (width + ButtonGap) / Mathf.Max(gameButton.transform.lossyScale.x, 0.0001f);
        }

        foreach (var team in Teams.Where(x => !x.Button))
        {
            var button = Object.Instantiate(gameButton, gameButton.transform.parent);
            button.name = $"Bor{team.Tag.Trim('[', ']')}Button";
            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.OnClick.AddListener((Action)(() => OnTeamButton(team)));
            button.gameObject.SetActive(false);

            // Placed by the mod next to the game button (PlaceButton), not on the screen edge; in the panel of the
            // game, which grows for it (GrowPanel): its own panel is not shown.
            var aspect = button.GetComponent<AspectPosition>();
            if (aspect)
                aspect.enabled = false;

            button.transform.Find(PanelName)?.gameObject.SetActive(false);

            // The icons of the game button may be tinted already (main team chat): the tint is taken off.
            foreach (var name in IconNames)
            {
                var icon = button.transform.Find(name)?.GetComponent<SpriteRenderer>();
                if (!icon) continue;

                var color = _gameButtonTint is { } tint ? Untint(icon!.color, tint) : icon!.color;
                icon.color = color * team.ButtonColor;
            }

            team.UnreadDot = button.transform.Find(DotName)?.GetComponent<SpriteRenderer>();
            if (team.UnreadDot)
                team.UnreadDot!.enabled = false;

            team.Button = button;
        }
    }

    // A team button "index" buttons left of the game button, at its scale, wherever the game puts it (lobby, game,
    // meeting). Child of the game button: it follows its place and scale. Its icons and dot take the place the game
    // gives to its own (moved in meetings).
    private static void PlaceButton(ChatController chat, PassiveButton teamButton, int index)
    {
        var gameButton = chat.chatButton.transform;
        var button = teamButton.transform;
        if (button.parent != gameButton)
            button.SetParent(gameButton, false);

        button.localPosition = new Vector3(-_pitch * index, 0f, 0f);
        button.localRotation = Quaternion.identity;
        button.localScale = Vector3.one;

        // Its panel (hidden) too: the frame of the button group is placed from it (the game moves the one of the game
        // button between the lobby and the game).
        foreach (var name in IconNames.Append(DotName).Append(PanelName))
        {
            var gameChild = gameButton.Find(name);
            var child = button.Find(name);
            if (!gameChild || !child) continue;

            child!.localPosition = gameChild!.localPosition;
            child.localScale = gameChild.localScale;
        }
    }

    // The frame of the button group (ButtonGroupPatches) under the team buttons too, with the margins it has for the
    // other buttons: one frame for the chat buttons and the settings button. Given back when they are hidden.
    private static void GrowPanel(ChatController chat, List<BorChatTeam> shown)
    {
        if (shown.Count == 0)
        {
            if (!_panelGrown) return;

            _panelGrown = false;
            ButtonGroupPatches.SetExtraPanels([]);
            return;
        }

        var panel = chat.chatButton ? chat.chatButton.transform.Find(PanelName) : null;
        if (!panel) return;

        var panels = new List<Transform> { panel! };
        foreach (var team in shown)
        {
            var teamPanel = team.Button ? team.Button!.transform.Find(PanelName) : null;
            if (teamPanel) panels.Add(teamPanel!);
        }

        _panelGrown = true;
        ButtonGroupPatches.SetExtraPanels(panels);
    }

    // Span of an icon from its sprite and transform: an inactive icon (the Inactive one while the button is hovered or
    // selected) has empty bounds.
    private static float IconMin(SpriteRenderer icon) => Mathf.Min(IconEdge(icon, true), IconEdge(icon, false));

    private static float IconMax(SpriteRenderer icon) => Mathf.Max(IconEdge(icon, true), IconEdge(icon, false));

    private static float IconCenter(SpriteRenderer icon) => (IconMin(icon) + IconMax(icon)) / 2f;

    private static float IconEdge(SpriteRenderer icon, bool min)
    {
        if (!icon.sprite) return icon.transform.position.x;

        var bounds = icon.sprite.bounds;
        return icon.transform.TransformPoint(min ? bounds.min : bounds.max).x;
    }

    // The team buttons next to the game one, in its panel; the game button in the color of the main team chat.
    private static void RefreshButtons(ChatController chat)
    {
        var shown = GetButtonTeams().Where(x => x.Button).ToList();
        foreach (var team in Teams)
        {
            if (team.Button && team.Button!.gameObject.activeSelf != shown.Contains(team))
                team.Button.gameObject.SetActive(shown.Contains(team));
        }

        if (shown.Count > 0)
        {
            MoveChatButton(chat);
            for (var i = 0; i < shown.Count; i++)
                PlaceButton(chat, shown[i].Button!, i + 1);
        }
        else if (_chatButtonMoved)
        {
            // Back where the game puts it.
            _chatButtonMoved = false;
            chat.chatButtonAspectPosition.AdjustPosition();
        }

        GrowPanel(chat, shown);
        var main = Main;
        TintGameButton(chat, main != null && Separate ? main.ButtonColor : null);
    }

    // The chat button of the game one button left of the settings button (the team buttons further left): the icons
    // evenly spaced. Measured on the icons every frame, so a move of the game is followed.
    private static void MoveChatButton(ChatController chat)
    {
        var settings = HudManager.InstanceExists ? HudManager.Instance.SettingsButton : null;
        var settingsIcon = settings ? settings!.transform.Find(IconNames[0])?.GetComponent<SpriteRenderer>() : null;
        var chatIcon = chat.chatButton.transform.Find(IconNames[0])?.GetComponent<SpriteRenderer>();
        if (!settingsIcon || !chatIcon) return;

        var pitch = _pitch * chat.chatButton.transform.lossyScale.x;
        var shift = IconCenter(settingsIcon!) - pitch - IconCenter(chatIcon!);
        if (Mathf.Abs(shift) < 0.001f) return;

        chat.chatButton.transform.position += new Vector3(shift, 0f, 0f);
        _chatButtonMoved = true;
    }

    private static Color Untint(Color color, Color tint) =>
        new(color.r / tint.r, color.g / tint.g, color.b / tint.b, color.a);

    private static void TintGameButton(ChatController chat, Color? tint)
    {
        if (tint == _gameButtonTint || !chat.chatButton) return;

        foreach (var name in IconNames)
        {
            var icon = chat.chatButton.transform.Find(name)?.GetComponent<SpriteRenderer>();
            if (!icon) continue;

            var color = _gameButtonTint is { } previous ? Untint(icon!.color, previous) : icon!.color;
            icon.color = tint is { } next ? color * next : color;
        }

        _gameButtonTint = tint;
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Awake))]
    [HarmonyPostfix]
    public static void ChatAwakePostfix(ChatController __instance)
    {
        _publicItems = null;
        _publicBubbles = null;
        foreach (var team in Teams)
            team.Reset();
        _label = null;
        _gameButtonHooked = false;
        Shown = null;
        _selected = null;
        _shownForTeam = false;
        _gameButtonTint = null;
        _panelGrown = false;
        ButtonGroupPatches.SetExtraPanels([]);
        _chatButtonMoved = false;
        _inputReadOnly = false;
        GreyedColors.Clear();
        if (__instance.backgroundImage)
            _backgroundColor = __instance.backgroundImage.color;
    }

    // The chat of a living player out of meetings with a team chat: shown by the mod, with the team chats only.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    [HarmonyPostfix]
    public static void HudUpdatePostfix(HudManager __instance)
    {
        var chat = __instance.Chat;
        if (!chat) return;

        var teamOnly = Main != null && !Minigame.Instance;
        if (teamOnly && !chat.gameObject.activeSelf)
        {
            Info($"[TeamChat] Chat made visible for a living player out of meetings ({Main!.Tag})");
            chat.SetVisible(true);
            _shownForTeam = true;
        }
        else if (!teamOnly && _shownForTeam && !CanShowPublic)
        {
            Info("[TeamChat] Chat hidden again (no team chat only)");
            _shownForTeam = false;
            chat.SetVisible(false);
        }
        else if (CanShowPublic)
        {
            _shownForTeam = false;
        }

        // Hidden chat (end of a meeting for a living player): the panel of the settings button, made transparent while
        // the panel of the chat button was grown under it, is shown again.
        if (chat.gameObject.activeSelf)
            RefreshButtons(chat);
        else
            GrowPanel(chat, []);
    }

    // A dead member reads its team chat only: its chat box is greyed and cannot be written in.
    private static void RefreshInput(ChatController chat)
    {
        var field = chat.freeChatField;
        var box = field ? field.textArea : null;
        if (!field || box == null) return;

        var readOnly = Shown != null && !Shown.CanWrite;

        // The game enables the box again when it shows it (UpdateChatMode).
        if (readOnly && box.enabled)
        {
            box.LoseFocus();
            box.Clear();
            box.enabled = false;
        }

        if (readOnly == _inputReadOnly) return;

        // Its button would give the box its colors back on hover, and the focus on click.
        _inputReadOnly = readOnly;
        Info($"[TeamChat] Chat box read only: {readOnly}");
        if (field.fieldButton)
            field.fieldButton.enabled = !readOnly;

        if (readOnly)
        {
            foreach (var renderer in field.GetComponentsInChildren<SpriteRenderer>(true))
            {
                GreyedColors[renderer.Pointer] = (renderer, renderer.color);
                renderer.color *= ReadOnlyTint;
            }

            return;
        }

        foreach (var (renderer, color) in GreyedColors.Values)
        {
            if (renderer)
                renderer.color = color;
        }

        GreyedColors.Clear();
        box.enabled = field.Visible;
    }

    // Tab goes to the next chat while the chat is open; the shown chat follows what can be shown (meeting started or
    // ended, death).
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
    [HarmonyPostfix]
    public static void ChatUpdatePostfix(ChatController __instance)
    {
        RefreshInput(__instance);
        var main = Main;
        if ((Shown != null && !Shown.CanShow) || (Shown == null && main != null) || (!Separate && Shown != main))
        {
            Show(main);
            return;
        }

        var buttons = GetButtonTeams();
        if (__instance.IsOpenOrOpening && Input.GetKeyDown(KeyCode.Tab))
        {
            // Separate: the chat of the game button (public or main), then the team buttons, from right to left.
            // Together: the team chats the living player has, out of meetings.
            var order = new List<BorChatTeam?>();
            if (Separate)
            {
                order.Add(main);
                order.AddRange(buttons);
            }
            else if (main != null)
            {
                order.AddRange(Teams.Where(x => x.CanShow));
            }

            if (order.Count > 1)
            {
                Show(order[(order.IndexOf(Shown) + 1) % order.Count]);
                return;
            }
        }

        if (Teams.Any(x => !x.Button || x.Button!.gameObject.activeSelf != buttons.Contains(x)))
            RefreshLook(__instance);
    }

    // The chat window points at the chat button (placed by the game in LateUpdate): at the team one while its chat is
    // shown next to it.
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.LateUpdate))]
    [HarmonyPostfix]
    public static void LateUpdatePostfix(ChatController __instance)
    {
        var button = Shown?.Button;
        if (!button || !button!.gameObject.activeInHierarchy || !__instance.chatScreen) return;

        var shift = button.transform.position.x - __instance.chatButton.transform.position.x;
        __instance.chatScreen.transform.position += new Vector3(shift, 0f, 0f);
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Toggle))]
    [HarmonyPostfix]
    public static void TogglePostfix(ChatController __instance)
    {
        if (AnyCanShow || Shown != null)
            RefreshLook(__instance);
    }

    // Every meeting starts on the public chat.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    [HarmonyPostfix]
    public static void MeetingStartPostfix()
    {
        Show(null);
    }

    // A player message (or vote note) goes to the public list, even while a team chat is shown.
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChatNote))]
    [HarmonyPrefix]
    public static void AddPublicPrefix(ChatController __instance, out bool __state)
    {
        __state = Shown != null && Separate && _adding == null && _publicItems;
        if (__state)
            SwapLists(__instance, null);
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChatNote))]
    [HarmonyFinalizer]
    public static void AddPublicFinalizer(ChatController __instance, bool __state)
    {
        if (!__state) return;

        SwapLists(__instance, Shown);
        __instance.AlignAllBubbles();
    }

    /// <summary>
    ///     Clears the team messages of the last game (called when a game starts, with the public chat).
    /// </summary>
    public static void Clear()
    {
        var chat = GetChat();
        _selected = null;
        Show(null);
        foreach (var team in Teams)
        {
            Info($"{team.Tag} Messages cleared ({team.Bubbles?.Count ?? 0} bubbles)");
            if (team.UnreadDot)
                team.UnreadDot!.enabled = false;

            if (!chat || team.Bubbles == null || !team.Items) continue;

            SwapLists(chat!, team);
            chat!.chatBubblePool.ReclaimAll();
            SwapLists(chat, Shown);
        }
    }
}
