using Godot;

namespace HowToLiveAsASlime;

public partial class MainMenu
{
    private Label _skySettingsSection;
    private Button _skySettingsClose;
    private Theme _skySettingsTheme;
    private HSeparator _skySettingsFooterRule;
    private ScrollContainer _skySettingsTabs;

    private void PrepareDesktopSettings()
    {
        if (settings_card == null || settings_tab_bar == null || settings_pages_container == null) return;
        _skySettingsTheme = (Theme)TitleNotebookSkin.ThemeForMenu().Duplicate();
        _skySettingsTheme.DefaultFont = new SystemFont
        {
            FontNames = new[] { "Segoe UI", "Noto Sans", "Liberation Sans", "sans-serif" },
            FontWeight = 500,
        };
        _skySettingsTheme.DefaultFontSize = 17;
        settings_card.Theme = _skySettingsTheme;
        SkyDialSkin.Panel(settings_card, 29, 24);
        var stack = settings_card.GetNode<VBoxContainer>("VBox");
        var head = stack.GetNode<HBoxContainer>("Header");
        var title = head.GetNode<Label>("Title");
        title.AddThemeFontSizeOverride("font_size", 34);
        SkyDialSkin.Title(title, SkyDialSkin.Cream);
        var emblem = new TextureRect
        {
            Name = "SettingsSkySeal", Texture = SkyDialSkin.Art("crescent"),
            CustomMinimumSize = new Vector2(43, 43),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        head.AddChild(emblem);

        _skySettingsSection = new Label
        {
            Name = "SettingsActiveSection",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        SkyDialSkin.Title(_skySettingsSection, SkyDialSkin.Sage);
        _skySettingsSection.AddThemeFontSizeOverride("font_size", 21);
        stack.AddChild(_skySettingsSection);
        int tabIndex = settings_tab_bar.GetIndex();
        _skySettingsTabs = new ScrollContainer
        {
            Name = "SettingsSingleRowTabs", FollowFocus = true,
            FocusMode = FocusModeEnum.None,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        stack.AddChild(_skySettingsTabs);
        stack.MoveChild(_skySettingsTabs, tabIndex);
        settings_tab_bar.Reparent(_skySettingsTabs, false);
        stack.MoveChild(_skySettingsSection, tabIndex + 1);
        var scroll = stack.GetNode<ScrollContainer>("Scroll");
        scroll.FollowFocus = true;
        scroll.CustomMinimumSize = Vector2.Zero;
        settings_pages_container.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;

        _skySettingsClose = head.GetNode<Button>("CloseSettingsButton");
        var footer = stack.GetNode<HBoxContainer>("BottomRow");
        _skySettingsFooterRule = new HSeparator { Name = "SettingsFooterRule" };
        stack.AddChild(_skySettingsFooterRule);
        stack.MoveChild(_skySettingsFooterRule, footer.GetIndex());
        var spacer = new Control { Name = "SettingsFooterSpacer", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        footer.AddChild(spacer);
        _skySettingsClose.Reparent(footer, false);
        _skySettingsClose.ThemeTypeVariation = "NotebookPrimary";
        _skySettingsClose.CustomMinimumSize = new Vector2(92, 38);
        _skySettingsClose.AddThemeFontSizeOverride("font_size", 16);
        settings_reset_btn.CustomMinimumSize = new Vector2(128, 38);
        settings_reset_btn.AddThemeFontSizeOverride("font_size", 15);
        settings_tab_bar.AddThemeConstantOverride("h_separation", 10);
        settings_tab_bar.AddThemeConstantOverride("v_separation", 6);
        settings_tab_bar.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        foreach (var tab in _settings_tab_btns)
        {
            tab.SizeFlagsHorizontal = Control.SizeFlags.Fill;
            tab.AddThemeFontSizeOverride("font_size", 16);
        }
        FitDesktopSettings();
    }

    private void FitDesktopSettings()
    {
        if (_skySettingsSection == null || settings_card == null || _active_sheet != ActiveSheet.SETTINGS) return;
        float panelWidth = Mathf.Clamp(Size.X - 54, 295, 778);
        float idealHeight = _active_settings_tab == 3 ? 620 : 525;
        float panelHeight = Mathf.Clamp(Size.Y - 34, 310, idealHeight);
        settings_card.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        settings_card.OffsetLeft = -panelWidth / 2;
        settings_card.OffsetRight = panelWidth / 2;
        settings_card.OffsetTop = -panelHeight / 2;
        settings_card.OffsetBottom = panelHeight / 2;
        bool compact = panelWidth < 650 || (Size.X < 1050 && GetWindow().ContentScaleFactor > 1.15f);
        // Six readable tabs always share one row. Only truly narrow viewports scroll the strip.
        settings_tab_bar.Columns = 6;
        settings_tab_bar.AddThemeConstantOverride("h_separation", compact ? 7 : 10);
        int tabSize = compact ? 15 : 16;
        foreach (var tab in _settings_tab_btns)
        {
            tab.CustomMinimumSize = new Vector2(0, compact ? 33 : 37);
            tab.AddThemeFontSizeOverride("font_size", tabSize);
        }
        _skySettingsSection.Text = _settings_tab_btns[Mathf.Clamp(_active_settings_tab, 0, _settings_tab_btns.Count - 1)].Text;

        float contentWidth = Mathf.Min(panelWidth - 72, 608);
        float labelWidth = Mathf.Clamp(contentWidth * .41f, 104, 218);
        float sliderWidth = Mathf.Max(54, Mathf.Min(contentWidth - labelWidth - 94, 244));
        float pickWidth = Mathf.Max(104, Mathf.Min(192, contentWidth - labelWidth - 24));
        settings_pages_container.CustomMinimumSize = new Vector2(contentWidth, 0);
        foreach (Control page in _settings_tab_pages)
        {
            if (page is VBoxContainer vbox) vbox.AddThemeConstantOverride("separation", 8);
            foreach (Node child in page.GetChildren())
            {
                if (child is CheckButton check)
                {
                    check.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                    check.CustomMinimumSize = new Vector2(Mathf.Min(contentWidth, labelWidth + 93), compact ? 29 : 33);
                    continue;
                }
                if (child is not HBoxContainer row || row.GetChildCount() < 2 || row.GetChild(0) is not Label label) continue;
                row.AddThemeConstantOverride("separation", 14);
                row.CustomMinimumSize = new Vector2(0, compact ? 32 : 39);
                label.SizeFlagsHorizontal = Control.SizeFlags.Fill;
                label.VerticalAlignment = VerticalAlignment.Center;
                label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                label.CustomMinimumSize = new Vector2(labelWidth, 0);
                if (row.GetChild(1) is OptionButton option)
                {
                    option.CustomMinimumSize = new Vector2(pickWidth, compact ? 30 : 34);
                    option.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                    option.FitToLongestItem = false;
                    option.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                }
                else if (row.GetChild(1) is HSlider slider)
                {
                    slider.CustomMinimumSize = new Vector2(sliderWidth, 0);
                    slider.SizeFlagsHorizontal = Control.SizeFlags.Fill;
                    if (row.GetChildCount() > 2 && row.GetChild(2) is Label value)
                    {
                        value.VerticalAlignment = VerticalAlignment.Center;
                        value.AddThemeColorOverride("font_color", SkyDialSkin.Sage);
                    }
                }
            }
        }
    }
}
