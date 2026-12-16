using Godot;

namespace HowToLiveAsASlime;

// Keep the native Button, HSlider, CheckButton and ScrollBar controls. Only the
// paint, typography and spacing are shared; input and focus stay with Godot.
internal static class NotebookControls
{
    private static Theme _field;

    private static Texture2D Motif(int width, int height, string contents)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}'>{contents}</svg>", 2);
        image.Resize(width, height, Image.Interpolation.Lanczos);
        return ImageTexture.CreateFromImage(image);
    }

    private static Texture2D Bead(string rim, string jewel) => Motif(28, 30,
        $"<path d='M14 4 Q24 4 25 15 Q25 25 14 26 Q3 26 3 15 Q3 5 14 4Z' fill='{rim}' stroke='#0a2224' stroke-width='2'/>" +
        $"<path d='M14 8 Q21 8 21 15 Q20 22 14 22 Q7 22 7 15 Q7 8 14 8Z' fill='{jewel}' stroke='#735733' stroke-width='1.4'/>" +
        "<path d='M9 14 Q10 10 14 10' fill='none' stroke='#fff8d8' stroke-width='2' stroke-linecap='round'/>" +
        "<path d='M17 19 L19 17' stroke='#abebcd' stroke-width='1.3' stroke-linecap='round'/>");

    private static StyleBoxTexture Rail(string baseInk, string high, string low)
    {
        var texture = Motif(48, 10,
            $"<rect x='0' y='0' width='48' height='10' rx='5' fill='{low}'/>" +
            $"<rect x='1' y='1.4' width='46' height='7' rx='3.5' fill='{baseInk}'/>" +
            $"<path d='M3 4 Q5 2 8 2.6 L20 2.2 34 2.6 43 2.3 45 3.2' stroke='{high}' stroke-width='1.3' fill='none' stroke-linecap='round'/>");
        return new StyleBoxTexture
        {
            Texture = texture, TextureMarginLeft = 6, TextureMarginRight = 6,
            ContentMarginTop = 5, ContentMarginBottom = 5,
        };
    }

    internal static void StyleSliders(Theme theme)
    {
        const string slider = "HSlider";
        theme.SetStylebox("slider", slider, Rail("#09232a", "#36575a", "#617269"));
        theme.SetStylebox("grabber_area", slider, Rail("#e2b96e", "#fff0c3", "#986733"));
        theme.SetStylebox("grabber_area_highlight", slider, Rail("#f9d694", "#ffffe6", "#bc8644"));
        theme.SetIcon("grabber", slider, Bead("#f6deb0", "#288677"));
        theme.SetIcon("grabber_highlight", slider, Bead("#fff8d0", "#4ccba9"));
        theme.SetIcon("grabber_disabled", slider, Bead("#9a9e89", "#475958"));
        theme.SetStylebox("focus", slider, Ring());
    }

    private static StyleBoxFlat Ring()
    {
        var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color("afe8c4") };
        ring.SetCornerRadiusAll(8);
        ring.SetBorderWidthAll(2);
        return ring;
    }

    private static Texture2D Switch(bool on) => Motif(40, 22,
        $"<rect x='1' y='2' width='38' height='18' rx='9' fill='{(on ? "#337f69" : "#0a252a")}' stroke='#ad9e75' stroke-width='1.5'/>" +
        $"<circle cx='{(on ? 29 : 11)}' cy='11' r='7' fill='#f5dfb5' stroke='#8d6f44' stroke-width='1.3'/>" +
        (on ? "<path d='M6 11l3 3 6-7' stroke='#f2edbc' fill='none' stroke-width='2'/>" : ""));

    private static StyleBoxFlat ScrollInk(string ink)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(ink), ContentMarginLeft = 6, ContentMarginRight = 6,
            ContentMarginBottom = 6, ContentMarginTop = 6,
        };
        style.SetCornerRadiusAll(6);
        return style;
    }

    internal static Theme ThemeForField()
    {
        if (_field != null) return _field;
        var theme = (Theme)TitleNotebookSkin.ThemeForMenu().Duplicate();
        theme.DefaultFont = new SystemFont
        {
            FontNames = new[] { "Segoe UI", "Noto Sans", "Liberation Sans", "sans-serif" },
            FontWeight = 550,
        };
        theme.DefaultFontSize = 16;
        theme.SetFont("font", "Button", SkyDialSkin.Serif);
        theme.SetFontSize("font_size", "Button", 15);
        theme.SetStylebox("focus", "Button", Ring());
        theme.SetStylebox("focus", "NotebookPrimary", Ring());
        // Keep the parchment texture on selected choices, tint it a distinct sea-glass green.
        foreach (string state in new[] { "pressed", "hover_pressed" })
        {
            var plate = (StyleBoxTexture)theme.GetStylebox(state, "Button").Duplicate();
            plate.ModulateColor = new Color(state == "pressed" ? "89ceaf" : "bcecc1");
            theme.SetStylebox(state, "Button", plate);
        }
        theme.SetIcon("checked", "CheckButton", Switch(true));
        theme.SetIcon("unchecked", "CheckButton", Switch(false));
        theme.SetConstant("h_separation", "CheckButton", 10);
        theme.SetStylebox("focus", "CheckButton", Ring());
        foreach (string type in new[] { "VScrollBar", "HScrollBar" })
        {
            theme.SetStylebox("scroll", type, ScrollInk("0b2329"));
            theme.SetStylebox("scroll_focus", type, ScrollInk("1d403e"));
            theme.SetStylebox("grabber", type, ScrollInk("c9b883"));
            theme.SetStylebox("grabber_highlight", type, ScrollInk("f4dbab"));
            theme.SetStylebox("grabber_pressed", type, ScrollInk("a9d5ae"));
        }
        theme.SetTypeVariation("NotebookDestination", "Button");
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            var plate = (StyleBoxTexture)theme.GetStylebox(state, "Button").Duplicate();
            plate.ContentMarginLeft = 20;
            plate.ContentMarginTop = 8;
            plate.ContentMarginBottom = 28;
            theme.SetStylebox(state, "NotebookDestination", plate);
        }
        return _field = theme;
    }

    internal static void Section(Label label)
    {
        SkyDialSkin.Title(label, SkyDialSkin.Sage);
        label.AddThemeFontSizeOverride("font_size", 17);
    }

    internal static void Destination(Button b, string subtitle)
    {
        b.ThemeTypeVariation = "NotebookDestination";
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        b.CustomMinimumSize = new Vector2(295, 59);
        b.Alignment = HorizontalAlignment.Left;
        b.AccessibilityDescription = subtitle;
        var detail = new Label
        {
            Text = subtitle, MouseFilter = Control.MouseFilterEnum.Ignore,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        detail.AddThemeFontSizeOverride("font_size", 13);
        detail.AddThemeColorOverride("font_color", new Color("3e5146"));
        b.AddChild(detail);
        detail.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        detail.OffsetLeft = 20;
        detail.OffsetRight = -16;
        detail.OffsetTop = 25;
        detail.OffsetBottom = -6;
    }
}
