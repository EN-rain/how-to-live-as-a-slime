using Godot;

namespace HowToLiveAsASlime;

public partial class SlimeUITheme : RefCounted
{
    public static readonly Color COL_BG_DEFAULT = new Color(0.12f, 0.14f, 0.18f, 0.92f);
    public static readonly Color COL_BORDER_DEFAULT = new Color(0.35f, 0.40f, 0.48f, 0.6f);
    public static readonly Color COL_TEXT_PRIMARY = new Color(0.95f, 0.95f, 0.95f, 1.0f);
    public static readonly Color COL_TEXT_SECONDARY = new Color(0.75f, 0.78f, 0.82f, 1.0f);
    public static readonly Color COL_ACCENT = new Color(0.32f, 0.65f, 0.95f, 1.0f);
    public static readonly Color COL_DANGER = new Color(0.85f, 0.35f, 0.35f, 1.0f);

    public static Theme build_theme(bool _high_contrast = false, bool _night_mode = false)
    {
        var t = new Theme();
        t.DefaultFontSize = 14;
        return t;
    }

    public static StyleBoxFlat make_glass_card_style(bool _high_contrast = false, bool _night_mode = false)
    {
        var box = new StyleBoxFlat();
        box.BgColor = COL_BG_DEFAULT;
        box.BorderColor = COL_BORDER_DEFAULT;
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = 16.0f;
        box.ContentMarginRight = 16.0f;
        box.ContentMarginTop = 12.0f;
        box.ContentMarginBottom = 12.0f;
        return box;
    }

    public static StyleBoxFlat make_pill_style(Color? border_col = null, float bg_alpha = 0.85f)
    {
        var box = new StyleBoxFlat();
        box.BgColor = new Color(0.12f, 0.14f, 0.18f, bg_alpha);
        box.BorderColor = border_col ?? COL_BORDER_DEFAULT;
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.ContentMarginLeft = 10.0f;
        box.ContentMarginRight = 10.0f;
        box.ContentMarginTop = 4.0f;
        box.ContentMarginBottom = 4.0f;
        return box;
    }

    public static StyleBoxFlat make_row_box(bool hovered)
    {
        var box = new StyleBoxFlat();
        box.BgColor = hovered ? new Color(0.18f, 0.22f, 0.28f, 0.85f) : new Color(0.14f, 0.16f, 0.20f, 0.65f);
        box.BorderColor = hovered ? new Color(0.40f, 0.45f, 0.55f, 0.5f) : new Color(0.25f, 0.28f, 0.34f, 0.4f);
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.ContentMarginLeft = 12.0f;
        box.ContentMarginRight = 12.0f;
        box.ContentMarginTop = 8.0f;
        box.ContentMarginBottom = 8.0f;
        return box;
    }

    public static void style_primary_cta(Button btn)
    {
        if (btn == null) return;
        btn.AddThemeFontSizeOverride("font_size", 16);
    }

    public static void style_danger_button(Button btn)
    {
        if (btn == null) return;
        btn.AddThemeColorOverride("font_color", COL_DANGER);
    }

    public static void style_tab_button(Button _btn, bool _active) { }

    public static PanelContainer make_key_badge(string key_text)
    {
        var panel = new PanelContainer();
        var box = new StyleBoxFlat();
        box.BgColor = new Color(0.18f, 0.20f, 0.24f, 0.9f);
        box.BorderColor = new Color(0.35f, 0.40f, 0.48f, 0.7f);
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.ContentMarginLeft = 8.0f;
        box.ContentMarginRight = 8.0f;
        box.ContentMarginTop = 3.0f;
        box.ContentMarginBottom = 3.0f;
        panel.AddThemeStyleboxOverride("panel", box);

        var lbl = new Label();
        lbl.Text = key_text;
        lbl.HorizontalAlignment = HorizontalAlignment.Center;
        lbl.AddThemeFontSizeOverride("font_size", 12);
        lbl.AddThemeColorOverride("font_color", new Color(0.9f, 0.9f, 0.9f));
        panel.AddChild(lbl);
        return panel;
    }

    public static Font get_display_font() => null;
    public static Font get_body_font() => null;
    public static Font get_bold_font() => null;
    public static Control make_ornate_divider() => new HSeparator();
    public static void add_gold_filigree_overlay(Control _target_card) { }
}
