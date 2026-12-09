using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

// Presentation only. Never load this palette on the preserved Android/iOS/Web layouts.
internal static class SkyDialSkin
{
    internal static bool Desktop => OS.GetName() is "Windows" or "macOS" or "Linux" or "FreeBSD" or "NetBSD" or "OpenBSD" or "BSD";
    internal static readonly Color Cream = new("fff0cc");
    internal static readonly Color Sage = new("b0ce9b");
    internal static readonly Color Ink = new("13272c");
    private static readonly Dictionary<string, Texture2D> Pictures = new();
    private static Theme _theme;
    private static Font _serif;

    internal static Font Serif => _serif ??= new SystemFont
    {
        FontNames = new[] { "Georgia", "Liberation Serif", "Noto Serif", "serif" },
        FontWeight = 600,
    };

    internal static Texture2D Art(string name)
    {
        if (!Pictures.TryGetValue(name, out var texture))
            Pictures[name] = texture = GD.Load<Texture2D>($"res://assets/ui/sky_dial/{name}.png");
        return texture;
    }

    internal static StyleBoxTexture Paint(string name, Color tint, float horizontal = 0, float vertical = 0)
    {
        var box = new StyleBoxTexture
        {
            Texture = Art(name),
            ModulateColor = tint,
            ContentMarginLeft = horizontal,
            ContentMarginRight = horizontal,
            ContentMarginTop = vertical,
            ContentMarginBottom = vertical,
        };
        // Only the paper's broad interior stretches; edge and corner brushwork stay legible.
        if (name == "notebook")
        {
            box.TextureMarginLeft = 30;
            box.TextureMarginRight = 48;
            box.TextureMarginTop = 24;
            box.TextureMarginBottom = 45;
        }
        return box;
    }

    internal static void Panel(PanelContainer card, float h, float v)
    {
        card?.AddThemeStyleboxOverride("panel", Paint("notebook", Colors.White, h, v));
    }

    internal static void Title(Label label, Color color, bool outline = false)
    {
        if (label == null) return;
        label.AddThemeFontOverride("font", Serif);
        label.AddThemeColorOverride("font_color", color);
        if (!outline) return;
        label.AddThemeColorOverride("font_outline_color", new Color("101f22"));
        label.AddThemeConstantOverride("outline_size", 5);
    }

    private static StyleBoxFlat Focus(Color color)
    {
        var box = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = color,
            ContentMarginLeft = 0,
            ContentMarginRight = 0,
            ContentMarginTop = 0,
            ContentMarginBottom = 0,
        };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(6);
        return box;
    }

    private static void SetButton(Theme t, string kind, bool primary)
    {
        string plate = primary ? "paper-button" : "action-brush";
        var normal = Paint(plate, primary ? new Color("e8dabb") : Colors.White, 12, 6);
        var hover = Paint(plate, primary ? Colors.White : new Color(1.26f, 1.30f, 1.27f), 12, 6);
        var pressed = Paint(plate, primary ? new Color("d7e3ac") : new Color(1.51f, 1.56f, 1.28f), 12, 6);
        var disabled = Paint(plate, new Color("a7b7aa88"), 12, 6);
        t.SetStylebox("normal", kind, normal);
        t.SetStylebox("hover", kind, hover);
        t.SetStylebox("pressed", kind, pressed);
        t.SetStylebox("hover_pressed", kind, pressed);
        t.SetStylebox("disabled", kind, disabled);
        t.SetStylebox("focus", kind, Focus(primary ? Ink : Sage));
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            t.SetColor(state, kind, primary ? Ink : Cream);
        t.SetColor("font_disabled_color", kind, primary ? Ink : new Color("c9d5ce"));
    }

    internal static Theme DesktopTheme()
    {
        if (_theme != null) return _theme;
        var t = (Theme)GD.Load<Theme>("res://ui/field_notes.tres").Duplicate();
        t.SetColor("font_color", "Label", Cream);
        t.SetColor("font_color", "RichTextLabel", Cream);
        t.SetColor("default_color", "RichTextLabel", Cream);
        t.SetStylebox("panel", "PanelContainer", Paint("notebook", Colors.White, 17, 12));
        t.SetStylebox("panel", "Panel", Paint("notebook", Colors.White, 17, 12));
        var separator = new StyleBoxLine { Color = new Color("a3bf9460"), Thickness = 1 };
        t.SetStylebox("separator", "HSeparator", separator);
        SetButton(t, "Button", false);
        SetButton(t, "OptionButton", false);
        SetButton(t, "NotebookPrimary", true);
        // A settings toggle is a text row with a control, not a full-width brush button.
        var toggleRow = new StyleBoxEmpty
        {
            ContentMarginLeft = 8, ContentMarginRight = 8,
            ContentMarginTop = 6, ContentMarginBottom = 6,
        };
        foreach (string state in new[] { "normal", "pressed", "hover", "hover_pressed", "disabled" })
            t.SetStylebox(state, "CheckButton", toggleRow);
        t.SetStylebox("focus", "CheckButton", Focus(Sage));
        var track = new StyleBoxFlat { BgColor = new Color("101f26"), BorderColor = new Color("829c86") };
        track.SetBorderWidthAll(1);
        track.SetCornerRadiusAll(4);
        var fill = new StyleBoxFlat { BgColor = new Color("a7c596") };
        fill.SetCornerRadiusAll(4);
        t.SetStylebox("background", "ProgressBar", track);
        t.SetStylebox("fill", "ProgressBar", fill);
        _theme = t;
        return t;
    }

    internal static void Gear(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Paint("gear", Colors.White));
        button.AddThemeStyleboxOverride("hover", Paint("gear", new Color(1.17f, 1.17f, 1.08f)));
        button.AddThemeStyleboxOverride("pressed", Paint("gear", new Color("d2deb8")));
        button.AddThemeStyleboxOverride("focus", Focus(Cream));
    }
}
