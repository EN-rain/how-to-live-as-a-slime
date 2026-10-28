using Godot;

namespace HowToLiveAsASlime;

internal static class TitleNotebookSkin
{
    private static Texture2D _paper;
    private static Texture2D _tealFrame;
    private static Texture2D _arrow;
    private static Theme _theme;

    internal static Theme ThemeForMenu()
    {
        if (_theme != null) return _theme;
        _theme = (Theme)SkyDialSkin.DesktopTheme().Duplicate();
        SetParchment(_theme, "Button");
        SetParchment(_theme, "OptionButton");
        SetParchment(_theme, "NotebookPrimary");
        _theme.SetTypeVariation("NotebookSelected", "Button");
        SetParchment(_theme, "NotebookSelected", selected: true);
        TitleTrailControls.Register(_theme);
        _theme.SetIcon("arrow", "OptionButton", DropdownArrow());
        _theme.SetConstant("arrow_margin", "OptionButton", 12);
        _theme.SetConstant("h_separation", "OptionButton", 9);
        // Inline toggles keep cream on the teal panel, not the default
        // Button ink intended for a parchment background.
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            _theme.SetColor(state, "CheckButton", SkyDialSkin.Cream);
        _theme.SetColor("font_disabled_color", "CheckButton", new Color("9dab9b"));
        return _theme;
    }

    private static Texture2D Parchment()
    {
        if (_paper != null) return _paper;
        // Normalize to the real Close button's art proportions before slicing.
        // Corners and outlines keep this scale regardless of the chosen label.
        Image paper = SkyDialSkin.Art("paper-button").GetImage();
        if (paper.IsCompressed()) paper.Decompress();
        paper.Convert(Image.Format.Rgba8);
        paper.Resize(104, 40, Image.Interpolation.Lanczos);
        return _paper = ImageTexture.CreateFromImage(paper);
    }

    private static StyleBoxTexture Paper(Color color) => new()
    {
        Texture = Parchment(),
        ModulateColor = color,
        TextureMarginLeft = 17,
        TextureMarginRight = 17,
        TextureMarginTop = 11,
        TextureMarginBottom = 11,
        ContentMarginLeft = 15,
        ContentMarginRight = 15,
        ContentMarginTop = 6,
        ContentMarginBottom = 6,
    };

    private static StyleBoxFlat Focus() 
    {
        var focus = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = new Color("2a6256"),
        };
        focus.SetBorderWidthAll(2);
        focus.SetCornerRadiusAll(5);
        return focus;
    }

    private static void SetParchment(Theme theme, string kind, bool selected = false)
    {
        theme.SetStylebox("normal", kind, Paper(new Color(selected ? "cfb778" : "e8dabb")));
        theme.SetStylebox("hover", kind, Paper(new Color(selected ? "e0c68a" : "fff9e9")));
        theme.SetStylebox("pressed", kind, Paper(new Color("c9ad75")));
        theme.SetStylebox("hover_pressed", kind, Paper(new Color("d8be82")));
        theme.SetStylebox("disabled", kind, Paper(new Color("c1b7a5ac")));
        theme.SetStylebox("focus", kind, Focus());
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, kind, SkyDialSkin.Ink);
        theme.SetColor("font_disabled_color", kind, new Color("49564e"));
    }

    private static Texture2D DropdownArrow()
    {
        if (_arrow != null) return _arrow;
        var image = new Image();
        image.LoadSvgFromString("<svg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'><path d='M2 2L6 6L10 2' fill='none' stroke='#233e37' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'/></svg>");
        return _arrow = ImageTexture.CreateFromImage(image);
    }

    internal static StyleBoxTexture SettingsBorder()
    {
        _tealFrame ??= RefineOriginalNotebook();
        var frame = SkyDialSkin.Paint("notebook", Colors.White, 29, 24);
        frame.Texture = _tealFrame;
        return frame;
    }

    internal static float PigmentValue(Color c) => c.R * .2126f + c.G * .7152f + c.B * .0722f;

    private static Texture2D RefineOriginalNotebook()
    {
        Image original = SkyDialSkin.Art("notebook").GetImage();
        if (original.IsCompressed()) original.Decompress();
        original.Convert(Image.Format.Rgba8);
        var revised = (Image)original.Duplicate();
        int w = original.GetWidth(), h = original.GetHeight();
        var mutedPigment = new Color("42554a");
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int distance = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
            if (distance > 25) continue;
            Color pixel = original.GetPixel(x, y);
            // Only the light, warm edge pigment: do not redraw the hand-painted silhouette,
            // alter the inner teal paper or recolor the bottom-right fern illustration.
            if (pixel.A < .04f || pixel.R < pixel.G * .88f || pixel.B > pixel.G * .91f) continue;
            float pigment = Mathf.SmoothStep(.23f, .66f, PigmentValue(pixel));
            if (pigment <= 0f) continue;
            var position = new Vector2(x, y);
            var inward = (new Vector2(Mathf.Clamp(x, 33, w - 34), Mathf.Clamp(y, 31, h - 32)) - position).Normalized();
            var sample = position + inward * 3f;
            float inner = 1f - Mathf.SmoothStep(.22f, .53f, PigmentValue(original.GetPixelv((Vector2I)sample.Round())));
            var wash = pixel.Lerp(mutedPigment, pigment * Mathf.Lerp(.50f, .23f, inner));
            revised.SetPixel(x, y, new Color(wash, pixel.A));
        }
        return ImageTexture.CreateFromImage(revised);
    }
}
