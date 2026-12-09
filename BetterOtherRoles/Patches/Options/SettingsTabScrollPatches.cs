using System.Reflection;
using HarmonyLib;
using MiraAPI.Patches.Options;
using MiraAPI.Translation;
using TMPro;
using UnityEngine;

namespace BetterOtherRoles.Patches.Options;

/// <summary>
///     The tab buttons on the left of the settings menu (Game Presets, Game Settings, Roles Settings, Modifiers...) scroll
///     inside the frame: MiraAPI stacks them under each other (<see cref="MenuState"/>.UpdateUi) without minding the frame,
///     the fourth one went out of it. The box above them ("Apply recommended settings...") does not move.
///     The mouse wheel over the buttons scrolls them; a sprite mask cuts their images at the frame, the text of a button
///     is hidden as soon as it goes out (TextMeshPro is not cut by a sprite mask), and a click out of the frame is ignored.
/// </summary>
[HarmonyPatch]
public static class SettingsTabScrollPatches
{
    // Room above the first button, and the bottom of the frame under it, in the local space of the buttons (measured on
    // the menu: buttons 0.637 apart, half a button 0.25, frame bottom 1.77 under the center of the first one).
    private const float TopMargin = 0.32f;
    private const float FrameBottom = 1.77f;
    private const float HalfButton = 0.25f;
    private const float WheelStep = 0.3f;

    // How far the mouse moves before a press becomes a drag; room under the last button at the end of the scrolling.
    private const float DragThreshold = 0.05f;
    private const float BottomRoom = 0.1f;

    // The buttons and their place as MiraAPI set it.
    private static readonly List<(PassiveButton Button, Vector3 Position)> Buttons = [];

    // Scrollers of the right side paused while the mouse is over the buttons.
    private static readonly List<Scroller> Paused = [];

    private static float _nextUnmask;
    private static bool _dragging;
    private static bool _dragged;
    private static float _dragStartMouse;
    private static float _dragStartScroll;
    private static SpriteMask? _mask;
    private static BoxCollider2D? _maskCollider;
    private static Collider2D? _gameClickMask;
    private static float _top;
    private static float _bottom;
    private static float _maxScroll;
    private static float _scroll;

    // The place of the Game Presets button without the scrolling (MiraAPI never moves it).
    private static Vector3? _presetsPosition;

    // The scrolling of each page of the menu (by its buttons), while the menu is open.
    private static readonly Dictionary<string, float> PageScrolls = [];
    private static string _pageKey = string.Empty;

    /// <summary>
    ///     Takes the buttons MiraAPI just placed, then scrolls them (called by <see cref="UpdateUiPatch"/>).
    /// </summary>
    public static void OnButtonsPlaced()
    {
        var menu = GameSettingMenu.Instance;
        if (!menu || !menu.GamePresetsButton) return;

        var first = menu.GamePresetsButton.transform;
        var parent = first.parent;

        // MiraAPI puts back the Game Settings and Roles Settings buttons only (RestoreButtonLayout): the Game Presets
        // button would stay scrolled when the page changes (vanilla page: every button out of the frame).
        if (_presetsPosition.HasValue)
        {
            Info($"[TabScroll] Page changed with scroll {_scroll}: Game Presets put back from {first.localPosition} to {_presetsPosition.Value}"); // Development Debug Log
            first.localPosition = _presetsPosition.Value;
        }

        _presetsPosition = first.localPosition;

        // The scrolling of the page left, kept for when it comes back.
        if (Buttons.Count > 0) PageScrolls[_pageKey] = _scroll;
        Buttons.Clear();
        for (var i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            var button = child.GetComponent<PassiveButton>();
            if (!button || !child.gameObject.activeSelf || child.localPosition.y > first.localPosition.y + 0.01f) continue;

            // The large Modifiers tab is named as the Game Settings and Roles Settings ones (the small one keeps its short name).
            if (child.name == "ModifiersButton" && button.buttonText)
                button.buttonText.text = MiraLocaleManager.Get("BetterOtherRoles.Options.ModifiersTab", "Modifiers Settings");

            // Their place without the scrolling (MiraAPI set it just now).
            Buttons.Add((button, child.localPosition));
        }

        _top = first.localPosition.y + TopMargin;
        _bottom = first.localPosition.y - FrameBottom;
        var lowest = Buttons.Count > 0 ? Buttons.Min(x => x.Position.y) - HalfButton : _bottom;
        _maxScroll = lowest < _bottom ? _bottom - lowest + BottomRoom : 0f;

        // A page (its buttons) comes back with its scrolling; the same page placed again keeps the current one.
        var key = string.Join("|", Buttons.Select(x => x.Button.name));
        if (key != _pageKey)
        {
            _scroll = PageScrolls.GetValueOrDefault(key);
            Info($"[TabScroll] Page [{key}]: scroll {_scroll} restored"); // Development Debug Log
        }

        _pageKey = key;
        _scroll = Mathf.Clamp(_scroll, 0f, _maxScroll);

        MakeMask(parent);
        foreach (var (button, _) in Buttons)
        {
            // The click mask of the game, given back to the copies of the button (see UnmaskPresetButtons).
            if (button == menu.GameSettingsButton && (!_maskCollider || button.ClickMask != _maskCollider))
                _gameClickMask = button.ClickMask;

            // Clicked on release, not on press: a press that becomes a drag must not open the tab.
            button.OnDown = false;
            button.OnUp = true;
            button.ClickMask = _maskCollider;
            foreach (var renderer in button.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        Apply();
    }

    // The mouse wheel over the buttons scrolls them, and only them.
    [HarmonyPatch(typeof(GameSettingMenu), "Update")]
    [HarmonyPostfix]
    public static void MenuUpdatePostfix(GameSettingMenu __instance)
    {
        UnmaskPresetButtons(__instance);
        if (!_maskCollider || Buttons.Count == 0) return;

        var camera = Camera.main;
        if (!camera) return;

        var mouse = camera!.ScreenToWorldPoint(Input.mousePosition);
        var over = _maskCollider!.OverlapPoint(mouse);
        PauseOtherScrollers(__instance, (over || _dragging) && _maxScroll > 0f);
        if (_maxScroll <= 0f) return;

        // Dragged with the left button held, as the settings on the right; the mouse moving up moves the buttons up.
        var parent = _maskCollider.transform.parent;
        var mouseY = parent ? parent.InverseTransformPoint(mouse).y : mouse.y;
        if (Input.GetMouseButtonDown(0) && over)
        {
            _dragging = true;
            _dragged = false;
            _dragStartMouse = mouseY;
            _dragStartScroll = _scroll;
        }

        // A drag is not a click: the click the game sends for this press, whenever it comes, is dropped (ClickPrefix).
        if (_dragging && Mathf.Abs(mouseY - _dragStartMouse) > DragThreshold)
            _dragged = true;

        if (!Input.GetMouseButton(0))
            _dragging = false;

        var scroll = _scroll;
        if (_dragging)
            scroll = _dragStartScroll + (mouseY - _dragStartMouse);
        else if (over && Input.mouseScrollDelta.y != 0f)
            scroll = _scroll - (Input.mouseScrollDelta.y * WheelStep);

        scroll = Mathf.Clamp(scroll, 0f, _maxScroll);
        if (Mathf.Approximately(scroll, _scroll)) return;

        _scroll = scroll;
        Apply();
    }

    // The click of a tab button after a drag (the game clicks on release): dropped.
    [HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveClickUp))]
    [HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveClickDown))]
    [HarmonyPrefix]
    public static bool ClickPrefix(PassiveButton __instance) => !_dragged || !Buttons.Exists(x => x.Button == __instance);

    // The scrollers of the right side (settings, roles...) wait while the mouse is over the tab buttons.
    private static void PauseOtherScrollers(GameSettingMenu menu, bool pause)
    {
        if (pause == (Paused.Count > 0)) return;

        if (!pause)
        {
            foreach (var scroller in Paused)
            {
                if (scroller) scroller.enabled = true;
            }

            Paused.Clear();
            return;
        }

        foreach (var scroller in menu.GetComponentsInChildren<Scroller>())
        {
            if (!scroller.enabled) continue;

            scroller.enabled = false;
            Paused.Add(scroller);
        }
    }

    // MiraAPI makes the preset buttons from the Game Settings button, masked here: they would take the mask with them, and
    // its click mask (a click out of the tab buttons ignored).
    private static void UnmaskPresetButtons(GameSettingMenu menu)
    {
        if (Time.time < _nextUnmask || !menu.PresetsTab || !menu.PresetsTab.gameObject.activeInHierarchy) return;

        _nextUnmask = Time.time + 0.2f;
        foreach (var renderer in menu.PresetsTab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.maskInteraction != SpriteMaskInteraction.None)
                renderer.maskInteraction = SpriteMaskInteraction.None;
        }

        if (!_maskCollider) return;

        foreach (var button in menu.GetComponentsInChildren<PassiveButton>(true))
        {
            if (button.ClickMask != _maskCollider || Buttons.Exists(x => x.Button == button)) continue;

            Info($"[TabScroll] Click mask given back to {button.name}"); // Development Debug Log
            button.ClickMask = _gameClickMask;
        }
    }

    // The buttons moved up by the scrolling; the text of a button out of the frame hidden.
    private static void Apply()
    {
        foreach (var (button, position) in Buttons)
        {
            if (!button) continue;

            button.transform.localPosition = position + new Vector3(0f, _scroll, 0f);
            var y = position.y + _scroll;
            var inside = y + HalfButton <= _top + 0.01f && y - HalfButton >= _bottom - 0.01f;
            foreach (var text in button.GetComponentsInChildren<TextMeshPro>(true))
                text.enabled = inside;
        }
    }

    // A mask over the frame, from the top of the first button to the bottom of the frame, as wide as the buttons.
    private static void MakeMask(Transform parent)
    {
        if (!_mask)
        {
            var mask = new GameObject("BorTabScrollMask") { layer = parent.gameObject.layer };
            mask.transform.SetParent(parent, false);
            var texture = Texture2D.whiteTexture;
            _mask = mask.AddComponent<SpriteMask>();
            _mask.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            _maskCollider = mask.AddComponent<BoxCollider2D>();
            _maskCollider.isTrigger = true;
            _maskCollider.size = Vector2.one;
        }

        // Width: every button, its collider included.
        var left = float.MaxValue;
        var right = float.MinValue;
        foreach (var (button, position) in Buttons)
        {
            var collider = button.GetComponent<BoxCollider2D>();
            var half = collider ? collider!.size.x * button.transform.localScale.x / 2f : 1.4f;
            left = Mathf.Min(left, position.x - half);
            right = Mathf.Max(right, position.x + half);
        }

        if (Buttons.Count == 0)
        {
            left = -1f;
            right = 1f;
        }

        var transform = _mask!.transform;
        transform.localPosition = new Vector3((left + right) / 2f, (_top + _bottom) / 2f, 0f);
        transform.localScale = new Vector3(right - left + 0.2f, _top - _bottom, 1f);
    }

    // The menu is closed: the mask goes with it.
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Close))]
    [HarmonyPostfix]
    public static void ClosePostfix()
    {
        foreach (var scroller in Paused)
        {
            if (scroller) scroller.enabled = true;
        }

        Paused.Clear();
        Buttons.Clear();
        _dragging = false;
        _dragged = false;
        _mask = null;
        _maskCollider = null;
        _scroll = 0f;
        _maxScroll = 0f;
        _presetsPosition = null;
        PageScrolls.Clear();
        _pageKey = string.Empty;
    }

    /// <summary>
    ///     MiraAPI places the buttons of the page of a mod in MenuState.UpdateUi (each time the page or the tab changes).
    /// </summary>
    [HarmonyPatch]
    public static class UpdateUiPatch
    {
        public static MethodBase TargetMethod() => AccessTools.Method(typeof(MenuState), "UpdateUi");

        public static void Postfix() => OnButtonsPlaced();
    }
}
