using System.Reflection;
using BetterOtherRoles.Modifiers;
using BetterOtherRoles.Options.Modifiers;
using BetterOtherRoles.Options.Modifiers.Universal;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Options;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace BetterOtherRoles.Patches.Options;

/// <summary>
///     The modifiers shown as the roles of the Roles tab, in a "Modifiers" group under the global options of the
///     Modifiers tab: one line per modifier with its count and its chance (the role line of the game), and a cog opening
///     the page of the modifier (as the page of a role: description and other options). The options keep their place
///     (presets, sync): a line only reads and sets the Chance and Quantity of its modifier, which are no longer shown.
///     A modifier given to one player only goes from 0 to 1, the Lovers from 0 to 2 (one couple). As for the roles
///     (<see cref="RoleChanceMemoryPatches"/>), the count does not change the chance, and the chance may not be changed
///     while the count is 0.
///     MiraAPI places the options of the tab at each frame (GameOptionsMenuPatch.UpdatePatch): they are placed again here,
///     right after, with the lines. The groups of the modifiers are only shown on their page.
/// </summary>
[HarmonyPatch]
public static class ModifierRowsPatches
{
    // Steps of MiraAPI (header, option), of the role lines (Roles tab) and the places of the header and the options.
    private const float HeaderStep = 0.58f;
    private const float OptionStep = 0.45f;
    private const float RowStep = 0.43f;
    private const float HeaderX = -0.903f;
    private const float OptionX = 0.952f;
    private const float RowX = -0.563f;
    private const float Z = -2f;
    private const int MaskLayer = 20;

    // Place of the options in the page of a role without picture (MiraAPI, RoleSettingsMenuUpdater).
    private const float PageOptionX = 1.1f;
    private const float PageOptionTop = -1f;

    // Place of the page of a modifier in the content of the tab.
    private static readonly Vector3 PagePosition = new(-0.33f, 1.08f, -11f);

    private static readonly PropertyInfo? GroupHeader = AccessTools.Property(typeof(AbstractOptionGroup), "Header");
    private static readonly PropertyInfo? GroupHidden = AccessTools.Property(typeof(AbstractOptionGroup), "AllOptionsHidden");

    private static readonly List<Row> Rows = [];
    private static CategoryHeaderMasked? _header;
    private static TextMeshPro? _headerState;
    private static GameObject? _quotaTitles;
    private static bool _rowsHidden;

    // Page of a modifier: copy of the page of a role, and the group shown in it (none: the list).
    private static GameObject? _page;
    private static TextMeshPro? _pageTitle;
    private static TextMeshPro? _pageDescription;
    private static SpriteRenderer? _pageHeaderSprite;
    private static TextMeshPro? _pageHeaderText;
    private static AbstractOptionGroup? _shownGroup;
    private static BorGameModifier? _shownModifier;

    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.Update))]
    [HarmonyPostfix]
    [HarmonyAfter("mira.api")]
    [HarmonyPriority(Priority.Low)]
    public static void UpdatePostfix(GameOptionsMenu __instance)
    {
        var menu = GameSettingMenu.Instance;
        var state = menu ? menu.GetComponent<MenuState>() : null;
        if (!state || state!.CurrentModIdx == 0 || state.CurrentMenu != MenuCategory.Modifiers ||
            state.CurrentMod.PluginId != BetterOtherRolesPlugin.Id || GroupHeader == null)
            return;

        // The global options are built first: the lines go into their container, once.
        var groups = state.CurrentMod.OptionGroups.Where(IsModifierGroup).ToList();
        if (GroupHeader.GetValue(OptionGroupSingleton<ModifierOptions>.Instance) is not CategoryHeaderMasked globalHeader || !globalHeader)
            return;

        var container = globalHeader.transform.parent;
        if (!_header || _header!.transform.parent != container)
            Build(__instance, menu!, container, groups);

        if (_shownGroup != null)
        {
            RefreshDescription();
            PlacePage(__instance, groups);
            return;
        }

        if (_page) _page!.SetActive(false);

        var num = 2.1f;
        foreach (var group in groups)
        {
            if (group is IBorModifierOptions)
            {
                HideGroup(group);
                continue;
            }

            PlaceGroup(group, ref num);
            if (group is ModifierOptions) PlaceRows(ref num);
        }

        __instance.scrollBar.SetYBoundsMax(-num - 1.65f);
    }

    private static bool IsModifierGroup(AbstractOptionGroup group) =>
        group.ParentMenu == MenuCategory.Modifiers || (group.OptionableType?.IsAssignableTo(typeof(BaseModifier)) ?? false);

    // Options of a modifier shown on its page (not its Chance and Quantity, shown by its line).
    private static List<IModdedOption> PageOptions(AbstractOptionGroup group)
    {
        var lines = group as IBorModifierOptions;
        return group.Children.Where(x => x != lines?.Chance && x != lines?.Quantity).ToList();
    }

    // A group placed as MiraAPI does.
    private static void PlaceGroup(AbstractOptionGroup group, ref float num)
    {
        if (GroupHeader!.GetValue(group) is not CategoryHeaderMasked header || !header) return;

        var visible = group.GroupVisible();
        var hidden = visible && GroupHidden?.GetValue(group) is true;
        header.gameObject.SetActive(visible);
        if (visible)
        {
            header.transform.localScale = Vector3.one * 0.63f;
            header.transform.localPosition = new Vector3(HeaderX, num, Z);
            num -= HeaderStep;
        }

        foreach (var option in group.Children)
        {
            var behaviour = option.OptionBehaviour;
            if (!behaviour) continue;

            var show = visible && !hidden && option.Visible();
            behaviour!.gameObject.SetActive(show);
            if (!show) continue;

            behaviour.LabelBackground.enabled = true;
            behaviour.transform.localPosition = new Vector3(OptionX, num, Z);
            num -= OptionStep;
        }
    }

    private static void HideGroup(AbstractOptionGroup group)
    {
        if (GroupHeader!.GetValue(group) is CategoryHeaderMasked header && header) header.gameObject.SetActive(false);

        foreach (var option in group.Children)
        {
            if (option.OptionBehaviour) option.OptionBehaviour!.gameObject.SetActive(false);
        }
    }

    // The "Modifiers" header and a line per modifier (unless the header was clicked to close them).
    private static void PlaceRows(ref float num)
    {
        if (!_header) return;

        _header!.gameObject.SetActive(true);
        _header.transform.localScale = Vector3.one * 0.63f;
        _header.transform.localPosition = new Vector3(HeaderX, num, Z);
        if (_quotaTitles) _quotaTitles!.SetActive(!_rowsHidden);

        num -= HeaderStep;
        foreach (var row in Rows)
        {
            if (!row.Setting) continue;

            row.Setting.gameObject.SetActive(!_rowsHidden);
            if (_rowsHidden) continue;

            row.Setting.transform.localPosition = new Vector3(RowX, num, Z);
            row.Refresh();
            num -= RowStep;
        }
    }

    // The page of a modifier: everything else hidden, its options under the info box, as for a role.
    private static void PlacePage(GameOptionsMenu options, List<AbstractOptionGroup> groups)
    {
        foreach (var group in groups)
        {
            if (group != _shownGroup) HideGroup(group);
        }

        if (GroupHeader!.GetValue(_shownGroup!) is CategoryHeaderMasked shownHeader && shownHeader) shownHeader.gameObject.SetActive(false);
        if (_header) _header!.gameObject.SetActive(false);
        foreach (var row in Rows)
        {
            if (row.Setting) row.Setting.gameObject.SetActive(false);
        }

        if (!_page) return;

        _page!.SetActive(true);
        var origin = _page.transform.localPosition;
        var y = PageOptionTop;
        foreach (var option in PageOptions(_shownGroup!))
        {
            var behaviour = option.OptionBehaviour;
            if (!behaviour) continue;

            var show = option.Visible();
            behaviour!.gameObject.SetActive(show);
            if (!show) continue;

            behaviour.LabelBackground.enabled = false;
            // In front of the background of the page (the page is at z -11, the options of the tab at z -2).
            behaviour.transform.localPosition = new Vector3(origin.x + PageOptionX, origin.y + y, origin.z - 1f);
            y -= OptionStep;
        }

        LogPageOptions(); // Development Debug Log
        options.scrollBar.SetYBoundsMax(-(origin.y + y) - 1.65f);
    }

    // Development Debug Log
    private static bool _pageLogged;

    // Development Debug Log
    private static void LogPageOptions()
    {
        if (_pageLogged || _shownGroup == null) return;

        _pageLogged = true;
        Info($"[ModifierRows] Page {_shownGroup.GroupName}: page {(_page ? $"{_page!.transform.localPosition} in {_page.transform.parent?.name}" : "missing")}, group visible {_shownGroup.GroupVisible()}, {_shownGroup.Children.Count} children");
        foreach (var option in PageOptions(_shownGroup))
        {
            var behaviour = option.OptionBehaviour;
            Info($"[ModifierRows]   {option.Title}: behaviour {(behaviour ? behaviour!.name : "none")}, visible {option.Visible()}" +
                 (behaviour ? $", active {behaviour!.gameObject.activeInHierarchy} (self {behaviour.gameObject.activeSelf}), position {behaviour.transform.localPosition} in {behaviour.transform.parent?.name}" : string.Empty));
        }
    }

    // The description may depend on the options of the page (Shifter): written again when it changes.
    private static void RefreshDescription()
    {
        if (!_pageDescription || _shownModifier == null) return;

        var description = _shownModifier.GetDescription();
        if (_pageDescription!.text == description) return;

        Info($"[ModifierRows] Description of {_shownModifier.IdPart} refreshed"); // Development Debug Log
        _pageDescription.text = description;
    }

    private static void OpenPage(GameOptionsMenu options, AbstractOptionGroup group, Color color)
    {
        _pageLogged = false; // Development Debug Log
        var modifier = ModifierManager.Modifiers.OfType<BorGameModifier>().FirstOrDefault(x => x.GetType() == group.OptionableType);
        _shownModifier = modifier;
        if (_pageTitle) _pageTitle!.text = group.GroupName;
        if (_pageDescription) _pageDescription!.text = modifier?.GetDescription() ?? string.Empty;
        if (_pageHeaderSprite) _pageHeaderSprite!.color = color;
        if (_pageHeaderText) _pageHeaderText!.color = color.FindAlternateColor();

        Info($"[ModifierRows] Page of {group.GroupName} opened ({PageOptions(group).Count} options)"); // Development Debug Log
        _shownGroup = group;
        options.scrollBar.ScrollToTop();
        PlacePageCopy();
    }

    private static void ClosePage(GameOptionsMenu options)
    {
        Info("[ModifierRows] Back to the modifiers"); // Development Debug Log
        _shownGroup = null;
        options.scrollBar.ScrollToTop();
    }

    private static void Build(GameOptionsMenu options, GameSettingMenu menu, Transform container, List<AbstractOptionGroup> groups)
    {
        foreach (var row in Rows)
        {
            if (row.Setting) Object.Destroy(row.Setting.gameObject);
        }

        Rows.Clear();
        if (_header) Object.Destroy(_header!.gameObject);
        if (_page) Object.Destroy(_page);

        _shownGroup = null;
        _header = MakeHeader(options, menu, container);
        MakePage(options, menu, container);
        var origin = menu.RoleSettingsTab.roleOptionSettingOrigin;
        foreach (var group in groups)
        {
            if (group is not IBorModifierOptions lines) continue;

            var color = group is LoversOptions ? BorColors.Lover : Color.yellow;
            var setting = Object.Instantiate(origin, container);
            var row = new Row(setting, lines);
            row.Setup(options, group.GroupName, color);
            row.AddCog(() => OpenPage(options, group, color));

            Rows.Add(row);
        }

        Info($"[ModifierRows] {Rows.Count} modifier lines built, page copied: {(bool)_page}"); // Development Debug Log
    }

    // Header of the group, as MiraAPI makes those of the tab (click to close or open), with the "#" and "Chance" titles of
    // the Roles tab.
    private static CategoryHeaderMasked MakeHeader(GameOptionsMenu options, GameSettingMenu menu, Transform container)
    {
        var header = Object.Instantiate(options.categoryHeaderOrigin, container);
        header.SetHeader(MiraLocaleManager.GetOrCreateLocaleString(
            MiraLocaleManager.Get("BetterOtherRoles.Options.Groups.ModifierList", "Modifiers")), MaskLayer);
        header.Background.sprite = MiraAssets.CategoryHeader.LoadAsset();
        header.Background.transform.localPosition = new Vector3(0.5f, -0.1833f, 0f);
        header.Background.size = new Vector2(header.Background.size.x + 1.5f, header.Background.size.y);
        header.Background.color = MiraAPI.MiraApiPlugin.DefaultHeaderColor;
        header.Divider.color = MiraAPI.MiraApiPlugin.DefaultHeaderColor;
        header.Title.color = Color.white;

        _headerState = Object.Instantiate(header.Title, header.transform);
        _headerState.transform.localPosition = new Vector3(2.6249f, -0.165f, 0f);
        var translator = _headerState.GetComponent<TextTranslatorTMP>();
        if (translator) Object.Destroy(translator);

        SetHeaderState();
        var button = MakeClickable(header.gameObject, options);
        button.OnClick.AddListener((Action)(() =>
        {
            _rowsHidden = !_rowsHidden;
            SetHeaderState();
        }));

        var quota = menu.RoleSettingsTab.categoryHeaderEditRoleOrigin.transform.FindChild("QuotaHeader");
        if (quota)
        {
            var titles = Object.Instantiate(quota, header.transform);
            titles.localScale = new Vector3(1.3f, 1.3f, 1.3f);
            titles.localPosition = new Vector3(0.7f, -0.82f, 0f);
            MoveChild(titles, "Chance Text", new Vector3(4.3f, 0.0993f, 0f));
            MoveChild(titles, "# Text", new Vector3(1.9f, 0.0993f, 0f));
            var count = titles.FindChild("# Text");
            var countText = count ? count.GetComponent<TextMeshPro>() : null;
            if (countText)
            {
                var countTranslator = countText!.GetComponent<TextTranslatorTMP>();
                if (countTranslator) Object.Destroy(countTranslator);

                countText.text = MiraLocaleManager.Get("BetterOtherRoles.Options.ModifierCount", "# of Modifiers");
            }

            _quotaTitles = titles.gameObject;
            foreach (var name in new[] { "BlankLabel", "Chance Label", "# Label" })
            {
                var child = titles.FindChild(name);
                if (child) Object.Destroy(child.gameObject);
            }
        }

        Mask(header.gameObject);

        // Without the line across the page (not on the headers of MiraAPI).
        header.Divider.enabled = false;
        header.gameObject.SetActive(true);
        return header;
    }

    private static void SetHeaderState()
    {
        if (!_headerState) return;

        var key = _rowsHidden ? "MiraApi.GameSetting.Global.ClickToOpen" : "MiraApi.GameSetting.Global.ClickToClose";
        _headerState!.text = $"<size=70%>({key.Translate()})</size>";
    }

    // A header clicked as those of MiraAPI.
    private static PassiveButton MakeClickable(GameObject target, GameOptionsMenu options)
    {
        if (!target.GetComponent<BoxCollider2D>())
        {
            var collider = target.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(7f, 0.7f);
            collider.offset = new Vector2(1.5f, -0.3f);
        }

        var button = target.GetComponent<PassiveButton>();
        if (!button) button = target.AddComponent<PassiveButton>();

        button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.ClickSound = options.BackButton.GetComponent<PassiveButton>().ClickSound;
        button.OnMouseOver = new UnityEvent();
        button.OnMouseOut = new UnityEvent();
        button.ClickMask = options.ButtonClickMask;
        button.SetButtonEnableState(true);
        return button;
    }

    // Copy of the page of a role (Roles tab), without picture, its header going back to the list.
    private static void MakePage(GameOptionsMenu options, GameSettingMenu menu, Transform container)
    {
        var tab = menu.RoleSettingsTab;
        var source = tab.AdvancedRolesSettings;
        if (!source) return;

        _page = Object.Instantiate(source, container);
        _page.name = "BorModifierPage";
        foreach (var option in _page.GetComponentsInChildren<OptionBehaviour>(true))
            Object.DestroyImmediate(option.gameObject);

        _pageTitle = Twin(tab.roleTitleText.transform, source.transform)?.GetComponent<TextMeshPro>();
        _pageDescription = Twin(tab.roleDescriptionText.transform, source.transform)?.GetComponent<TextMeshPro>();
        _pageHeaderSprite = Twin(tab.roleHeaderSprite.transform, source.transform)?.GetComponent<SpriteRenderer>();
        _pageHeaderText = Twin(tab.roleHeaderText.transform, source.transform)?.GetComponent<TextMeshPro>();
        foreach (var text in new[] { _pageTitle, _pageDescription, _pageHeaderText })
        {
            var translator = text ? text!.GetComponent<TextTranslatorTMP>() : null;
            if (translator) Object.Destroy(translator);
        }

        // No picture (as MiraAPI for a role without one).
        var picture = Twin(tab.roleScreenshot.transform, source.transform);
        if (picture) picture!.gameObject.SetActive(false);

        var pictureBackground = _page.transform.FindChild("Imagebackground");
        if (pictureBackground) pictureBackground.gameObject.SetActive(false);

        if (_pageDescription)
        {
            _pageDescription!.transform.parent.localPosition = new Vector3(1.5f, -0.2731f, -1f);
            _pageDescription.transform.parent.localScale = new Vector3(0.09f, 0.2f, 0.5687f);
        }

        var info = _page.transform.FindChild("InfoLabelBackground");
        if (info) info.localPosition = new Vector3(-0.7f, 0.1054f, -2.5f);

        var background = _page.transform.Find("Background");
        if (background)
        {
            background.localPosition = new Vector3(1.4041f, -7.08f, 0f);
            background.GetComponent<SpriteRenderer>().size = new Vector2(89.4628f, 100f);
        }

        var back = _page.transform.Find("CategoryHeaderMasked");
        if (back)
        {
            var header = back.GetComponent<CategoryHeaderMasked>();
            var translator = header.Title.GetComponent<TextTranslatorTMP>();
            if (translator) Object.Destroy(translator);

            header.Title.text = MiraLocaleManager.Get("BetterOtherRoles.Options.ReturnToModifiers", "Return to Modifiers Settings");
            MakeClickable(back.gameObject, options).OnClick.AddListener((Action)(() => ClosePage(options)));
        }

        Mask(_page);

        // Without the line across the page (not on the role page).
        if (back) back.GetComponent<CategoryHeaderMasked>().Divider.enabled = false;
        _page.SetActive(false);
    }

    // Same place in this tab as the role page in the Roles tab (measured on the menu): the content of the tab keeps its
    // own space while scrolled, the page is scrolled with it (to the top when opened).
    private static void PlacePageCopy()
    {
        if (!_page) return;

        _page!.transform.localPosition = PagePosition;
        Info($"[ModifierRows] Page placed at {_page.transform.localPosition}"); // Development Debug Log
    }

    // The object of the copy at the place of an object of the source.
    private static Transform? Twin(Transform original, Transform source)
    {
        var path = new List<string>();
        for (var current = original; current && current != source; current = current.parent)
            path.Insert(0, current.name);

        var twin = path.Count == 0 ? null : _page!.transform.Find(string.Join("/", path));
        if (!twin) Warning($"[ModifierRows] {string.Join("/", path)} not found in the copied page");

        return twin;
    }

    private static void MoveChild(Transform parent, string name, Vector3 position)
    {
        var child = parent.FindChild(name);
        if (child) child.localPosition = position;
    }

    // Cut by the frame of the tab, as the options of MiraAPI.
    private static void Mask(GameObject target)
    {
        foreach (var renderer in target.GetComponentsInChildren<SpriteRenderer>(true))
            renderer.material.SetInt(PlayerMaterial.MaskLayer, MaskLayer);

        foreach (var text in target.GetComponentsInChildren<TextMeshPro>(true))
        {
            text.fontMaterial.SetFloat(ShaderID.StencilComp, 3f);
            text.fontMaterial.SetFloat(ShaderID.Stencil, MaskLayer);
        }
    }

    /// <summary>
    ///     A line of a modifier: count and chance of its options.
    /// </summary>
    private sealed class Row(RoleOptionSetting setting, IBorModifierOptions options)
    {
        private int _shownCount = -1;
        private int _shownChance = -1;

        public RoleOptionSetting Setting { get; } = setting;

        // One step of the count: a couple for the Lovers.
        private int Step => Mathf.RoundToInt(options.Quantity.Increment);

        private int Max => Mathf.RoundToInt(options.Quantity.Max);

        private int Chance => Mathf.RoundToInt(options.Chance.Value);

        private int Count => Mathf.RoundToInt(options.Quantity.Value);

        public void Setup(GameOptionsMenu menu, string name, Color color)
        {
            Mask(Setting.gameObject);
            Setting.titleText.text = name;
            Setting.titleText.color = color.FindAlternateColor();
            Setting.titleText.transform.localPosition = new Vector3(-0.25f, -0.2923f, 0f);
            Setting.titleText.horizontalAlignment = HorizontalAlignmentOptions.Left;
            Setting.labelSprite.color = color;
            Setting.SetClickMask(menu.ButtonClickMask);
            SetButton(Setting.CountMinusBtn, () => ChangeCount(-1));
            SetButton(Setting.CountPlusBtn, () => ChangeCount(1));
            SetButton(Setting.ChanceMinusBtn, () => ChangeChance(-1));
            SetButton(Setting.ChancePlusBtn, () => ChangeChance(1));
            if (AmongUsClient.Instance && !AmongUsClient.Instance.AmHost) Setting.SetAsPlayer();

            Setting.gameObject.SetActive(true);
            Refresh();
        }

        // The cog of the roles (MiraAPI), opening the page of the modifier.
        public void AddCog(Action open)
        {
            var cog = Object.Instantiate(Setting.buttons[0], Setting.transform);
            cog.name = "ConfigButton";
            cog.transform.localPosition = new Vector3(0.4473f, -0.3f, Z);
            var text = cog.transform.FindChild("Text_TMP");
            if (text) Object.Destroy(text.gameObject);
            if (cog.activeSprites) Object.Destroy(cog.activeSprites);

            var sprite = cog.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>();
            sprite.sprite = MiraAssets.Cog.LoadAsset();
            var button = cog.GetComponent<GameOptionButton>();
            var color = Setting.labelSprite.color.FindAlternateColor();
            sprite.color = color;
            button.interactableColor = color;
            button.interactableHoveredColor = Color.white;
            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.OnClick.AddListener(open);
            cog.gameObject.SetActive(true);
        }

        // Texts of the line, when the options changed (here, by a preset or by the host).
        public void Refresh()
        {
            var count = Count;
            var chance = Chance;
            if (count == _shownCount && chance == _shownChance) return;

            _shownCount = count;
            _shownChance = chance;
            Setting.countText.text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Setting.chanceText.text = chance.ToString(System.Globalization.CultureInfo.InvariantCulture);

            // As for the roles: with a count of 0, the chance is shown but may not be changed.
            Setting.ChanceMinusBtn.SetInteractable(count > 0);
            Setting.ChancePlusBtn.SetInteractable(count > 0);
        }

        private static void SetButton(GameOptionButton button, Action action)
        {
            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.OnClick.AddListener(action);
            button.SetInteractable(true);
        }

        // Count up or down, round from the max to 0 (as for the roles); the chance stays as it is.
        private void ChangeCount(int direction)
        {
            var count = Count + (direction * Step);
            if (count > Max) count = 0;
            else if (count < 0) count = Max;

            Info($"[ModifierRows] {Setting.titleText.text}: count {Count} -> {count}"); // Development Debug Log
            options.Quantity.SetValue(count);
            Refresh();
        }

        // Chance up or down by 10 % (5 % with Shift), round from 100 % to 0 %; not with a count of 0 (as for the roles).
        private void ChangeChance(int direction)
        {
            if (Count == 0) return;

            var chance = Chance + ((Input.GetKey(KeyCode.LeftShift) ? 5 : 10) * direction);
            if (chance > 100) chance = 0;
            else if (chance < 0) chance = 100;

            Info($"[ModifierRows] {Setting.titleText.text}: chance {Chance} -> {chance}"); // Development Debug Log
            options.Chance.SetValue(chance);
            Refresh();
        }
    }
}
