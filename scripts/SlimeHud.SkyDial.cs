using System;
using Godot;

namespace HowToLiveAsASlime;

public partial class SlimeHud
{
    private bool _desktopSkyDial;
    private Control _skyDialHud;
    private TextureRect _zoneBrush, _zoneIllustration, _dialCrescent, _dialSun;
    private Label _dialTime, _jumpKey;
    private Control _moveKeyGroup, _jumpKeyGroup;
    private readonly Label[] _moveKeys = new Label[4];
    private static readonly string[] MoveActions = { "move_forward", "move_left", "move_back", "move_right" };

    private static TextureRect SkyArt(string nodeName, string texture, bool keepRatio = true) => new()
    {
        Name = nodeName,
        Texture = SkyDialSkin.Art(texture),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = keepRatio ? TextureRect.StretchModeEnum.KeepAspectCentered : TextureRect.StretchModeEnum.Scale,
        MouseFilter = MouseFilterEnum.Ignore,
        TextureFilter = TextureFilterEnum.Linear,
    };

    private static Label PaintedLabel(string nodeName, string initial, Color ink, bool centered = false, bool darkOutline = true)
    {
        var label = new Label
        {
            Name = nodeName,
            Text = initial,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        SkyDialSkin.Title(label, ink, darkOutline);
        return label;
    }

    private void BuildSkyDial()
    {
        _skyDialHud = new Control { Name = "SkyDialHud", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_skyDialHud);
        _skyDialHud.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _env_pill = new PanelContainer { Name = "PaintedLocationSign", MouseFilter = MouseFilterEnum.Ignore };
        _env_pill.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _skyDialHud.AddChild(_env_pill);
        var signLayout = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _env_pill.AddChild(signLayout);
        _zoneBrush = SkyArt("SignBrush", "zone-brush", false);
        _zoneIllustration = SkyArt("BiomeIllustration", "meadow");
        _env_line = PaintedLabel("PlaceName", "Exploring", SkyDialSkin.Cream);
        signLayout.AddChild(_zoneBrush);
        signLayout.AddChild(_zoneIllustration);
        signLayout.AddChild(_env_line);

        _dialCrescent = SkyArt("SkyCrescent", "crescent");
        _dialSun = SkyArt("ClearDaySun", "sun");
        _dialTime = PaintedLabel("SkyTime", "", SkyDialSkin.Cream, true);
        _weatherNote = PaintedLabel("SkyWeather", "", SkyDialSkin.Sage, true);
        _skyDialHud.AddChild(_dialCrescent);
        _skyDialHud.AddChild(_dialSun);
        _skyDialHud.AddChild(_dialTime);
        _skyDialHud.AddChild(_weatherNote);
        _dialSun.Hide();

        var hints = new HBoxContainer { Name = "CornerKeyHints", MouseFilter = MouseFilterEnum.Ignore };
        _hintCard = hints;
        hints.AddThemeConstantOverride("separation", 13);
        var moveRow = new HBoxContainer { Name = "MovementKeys", MouseFilter = MouseFilterEnum.Ignore, AccessibilityName = "Movement keys" };
        var jumpRow = new HBoxContainer { Name = "JumpKey", MouseFilter = MouseFilterEnum.Ignore, AccessibilityName = "Jump key" };
        _moveKeyGroup = moveRow;
        _jumpKeyGroup = jumpRow;
        moveRow.AddThemeConstantOverride("separation", 4);
        jumpRow.AddThemeConstantOverride("separation", 6);
        hints.AddChild(moveRow);
        hints.AddChild(jumpRow);
        for (int i = 0; i < MoveActions.Length; i++)
            _moveKeys[i] = AddKeyChip(moveRow, $"MovementBinding{i}");
        _jumpKey = AddKeyChip(jumpRow, "JumpBinding");
        _hint = _jumpKey;
        _skyDialHud.AddChild(_hintCard);
        Resized += LayoutSkyDial;
        LayoutSkyDial();
    }

    private static Label AddKeyChip(HBoxContainer row, string name)
    {
        var chip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        chip.AddThemeStyleboxOverride("panel", SkyDialSkin.Paint("key-chip", Colors.White, 6, 2));
        chip.CustomMinimumSize = new Vector2(24, 24);
        var legend = PaintedLabel(name, "", new Color("1f4551"), true, false);
        legend.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        chip.AddChild(legend);
        row.AddChild(chip);
        return legend;
    }

    private void UpdateCornerBindings(SlimeSettings settings)
    {
        bool moveAvailable = false;
        for (int i = 0; i < MoveActions.Length; i++)
            moveAvailable |= UpdateKey(_moveKeys[i], settings, MoveActions[i]);
        _moveKeyGroup.Visible = moveAvailable;
        _jumpKeyGroup.Visible = UpdateKey(_jumpKey, settings, "jump");
    }

    private static bool UpdateKey(Label label, SlimeSettings settings, string action)
    {
        var keys = settings?.get_action_keys(action);
        string binding = keys is { Count: > 0 } ? OS.GetKeycodeString((Key)keys[0]) : "";
        bool available = !string.IsNullOrWhiteSpace(binding);
        label.Text = binding;
        if (label.GetParent() is Control chip) chip.Visible = available;
        return available;
    }

    private static void Place(Control control, float x, float y, float w, float h)
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(w, h);
    }

    private void LayoutSkyDial()
    {
        if (_skyDialHud == null) return;
        float w = Size.X, h = Size.Y;
        float s = Mathf.Clamp(Mathf.Min(w / 1230f, h / 690f), 0.57f, 1.18f);
        float gutter = 23f * s;
        int locationFont = Mathf.RoundToInt(21 * s);
        float zoneText = SkyDialSkin.Serif.GetStringSize(_env_line.Text, HorizontalAlignment.Left, -1f, locationFont).X;
        float signWidth = Mathf.Clamp(zoneText + 114 * s, 254 * s, Mathf.Min(w * .60f, 530 * s));
        if (zoneText > signWidth - 97 * s)
            locationFont = Mathf.Max(11, Mathf.FloorToInt(locationFont * (signWidth - 97 * s) / zoneText));
        _env_line.AddThemeFontSizeOverride("font_size", locationFont);
        Place(_env_pill, gutter, 25 * s, signWidth, 65 * s);
        Place(_zoneBrush, 27 * s, 9 * s, signWidth - 27 * s, 49 * s);
        Place(_zoneIllustration, 0, 0, 78 * s, 61 * s);
        Place(_env_line, 82 * s, 9 * s, signWidth - 97 * s, 47 * s);

        float dialX = w - gutter - 198 * s;
        Place(_dialCrescent, dialX, 18 * s, 104 * s, 103 * s);
        Place(_dialSun, dialX + 49 * s, 23 * s, 42 * s, 42 * s);
        Place(_dialTime, dialX + 109 * s, 22 * s, 89 * s, 36 * s);
        Place(_weatherNote, dialX + 108 * s, 54 * s, 90 * s, 35 * s);
        _dialTime.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(27 * s));
        int weatherFont = Mathf.RoundToInt(22 * s);
        float weatherWidth = SkyDialSkin.Serif.GetStringSize(_weatherNote.Text, HorizontalAlignment.Left, -1f, weatherFont).X;
        if (weatherWidth > 87 * s) weatherFont = Mathf.Max(11, Mathf.FloorToInt(weatherFont * (87 * s) / weatherWidth));
        _weatherNote.AddThemeFontSizeOverride("font_size", weatherFont);
        if (_settings_btn != null)
        {
            _settings_btn.OffsetLeft = -(gutter + 9 * s + 39 * s);
            _settings_btn.OffsetRight = -(gutter + 9 * s);
            _settings_btn.OffsetTop = 99 * s;
            _settings_btn.OffsetBottom = 138 * s;
        }

        int hintSize = Mathf.Clamp(Mathf.RoundToInt(14 * s), 12, 15);
        _jumpKey.AddThemeFontSizeOverride("font_size", hintSize);
        foreach (var chip in _moveKeys) chip.AddThemeFontSizeOverride("font_size", hintSize);
        Place(_hintCard, gutter, h - Mathf.Max(41 * s, 35), 1, 26);
    }

    private void SetSkyLocation(string label)
    {
        if (!_desktopSkyDial) return;
        string art = label.Contains("Crystal Cave Interior", StringComparison.OrdinalIgnoreCase) ? "waterfall" :
            label.Contains("Cave", StringComparison.OrdinalIgnoreCase) || label.Contains("Crypt", StringComparison.OrdinalIgnoreCase)
                || label.Contains("Catacomb", StringComparison.OrdinalIgnoreCase) || label.Contains("Warren", StringComparison.OrdinalIgnoreCase)
                ? "crystal" : "meadow";
        _zoneIllustration.Texture = SkyDialSkin.Art(art);
        LayoutSkyDial();
    }

    private void SetSkyWeather(WorldTimeWeather sky)
    {
        string clock = sky.get_hour_minute_string(), conditions = sky.get_weather_label();
        if (_dialTime.Text != clock) _dialTime.Text = clock;
        if (_weatherNote.Text != conditions)
        {
            _weatherNote.Text = conditions;
            LayoutSkyDial();
        }
        _dialSun.Visible = !sky.is_night && sky.weather_state is WorldTimeWeather.WeatherState.CLEAR or WorldTimeWeather.WeatherState.CLEARING;
    }

    private void SetSkyDeathStyle(CenterContainer center)
    {
        if (!_desktopSkyDial) return;
        SkyDialSkin.Panel(center.GetNodeOrNull<PanelContainer>("DeathCard"), 34, 28);
        SkyDialSkin.Title(_death_title_label, new Color("eed2b5"));
        SkyDialSkin.Title(_death_reason_label, SkyDialSkin.Cream);
        if (_btn_retry != null) _btn_retry.ThemeTypeVariation = "NotebookPrimary";
        var separator = center.GetNodeOrNull<HSeparator>("DeathCard/VBox/Sep");
        if (separator != null) separator.Modulate = Colors.White;
    }

    internal void FinishDesktopNotebook()
    {
        if (_menu_backdrop == null) _build_pause_menu_ui();
    }
}
