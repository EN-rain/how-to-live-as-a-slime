using Godot;

namespace HowToLiveAsASlime;

internal static class TitleTrailControls
{
    private const string Entry = "TrailEntry";
    private const string Action = "TrailAction";
    private static readonly Color Cream = new("fff1d7");

    internal static void Configure(Button play, Button guide, Button settings, Button credits, Button quit)
    {
        play.ThemeTypeVariation = Entry;
        play.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        play.Icon = null;
        play.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        foreach (Button button in new[] { guide, settings, credits, quit })
        {
            button.ThemeTypeVariation = Action;
            button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        }
    }

    internal static void Register(Theme theme)
    {
        var body = new SystemFont { FontNames = new[] { "Georgia", "Liberation Serif", "Noto Serif" } };
        foreach (string variation in new[] { Entry, Action })
        {
            theme.SetTypeVariation(variation, "Button");
            theme.SetFont("font", variation, body);
            foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
                theme.SetColor(state, variation, Cream);
            theme.SetColor("font_disabled_color", variation, new Color("a8ab96"));
        }
        // Keep the full responsive Play target, with only its lettering visible.
        var empty = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            theme.SetStylebox(state, Entry, empty);
        theme.SetConstant("outline_size", Entry, 0);
        theme.SetColor("font_focus_color", Entry, new Color("ffdb83"));
        theme.SetColor("font_hover_color", Entry, new Color("d7ffb0"));
        theme.SetColor("font_pressed_color", Entry, new Color("f2b674"));
        theme.SetColor("font_hover_pressed_color", Entry, new Color("f2b674"));

        theme.SetStylebox("normal", Action, Rule("#c5bd9a"));
        theme.SetStylebox("hover", Action, Rule("#fff1cc"));
        var down = Rule("#efcc93");
        theme.SetStylebox("pressed", Action, down);
        theme.SetStylebox("hover_pressed", Action, down);
        theme.SetStylebox("disabled", Action, Rule("#8d9382"));
        theme.SetStylebox("focus", Action, Rule("#f1d69f"));
    }

    internal static void WireFocus(Button play, Button guide, Button settings, Button credits, Button quit)
    {
        Button[] nav = { guide, settings, credits, quit };
        play.FocusNeighborBottom = play.GetPathTo(guide);
        for (int i = 0; i < nav.Length; ++i)
        {
            nav[i].FocusNeighborTop = nav[i].GetPathTo(play);
            if (i > 0) nav[i].FocusNeighborLeft = nav[i].GetPathTo(nav[i - 1]);
            if (i + 1 < nav.Length) nav[i].FocusNeighborRight = nav[i].GetPathTo(nav[i + 1]);
        }
    }

    private static StyleBoxTexture Rule(string ink) => new()
    {
        Texture = Svg(42, 37, $"<path d='M2 32.3 Q22 31.8 40 32.3 L40 33.3 Q19 32.8 2 33.4Z' fill='{ink}'/>"),
        TextureMarginLeft = 3, TextureMarginRight = 3,
        TextureMarginBottom = 7,
        ContentMarginLeft = 3, ContentMarginRight = 3,
        ContentMarginTop = 0, ContentMarginBottom = 6
    };

    private static Texture2D Svg(int w, int h, string path)
    {
        var image = new Image();
        image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{w}' height='{h}' viewBox='0 0 {w} {h}'>{path}</svg>");
        return ImageTexture.CreateFromImage(image);
    }
}
