using System;
using Godot;

namespace HowToLiveAsASlime;

public partial class SlimeHud
{
    private Control _skyDialHud;
    private TextureRect _zoneBrush, _zoneIllustration, _dialCrescent, _dialSun;
    private Label _dialTime;

    // A title belongs to a stable visit, not to each map sample. Time is in
    // gameplay seconds so loading a world cannot consume its initial title.
    private const float EntryFadeIn = .20f, EntryHold = 2.25f, EntryFadeOut = .45f;
    private const float EntryLifetime = EntryFadeIn + EntryHold + EntryFadeOut;
    private string _candidateArea = "", _previousArea = "";
    private float _areaDwell, _entryAge = EntryLifetime;
    private bool _areaTitles = true, _reducedMotion, _awaitingTeleportArea;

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

        _env_pill = new PanelContainer { Name = "PaintedLocationSign", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _env_pill.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _skyDialHud.AddChild(_env_pill);
        var signLayout = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _env_pill.AddChild(signLayout);
        _zoneBrush = SkyArt("SignBrush", "zone-brush", false);
        _zoneIllustration = SkyArt("BiomeIllustration", "meadow");
        _env_line = PaintedLabel("PlaceName", "", SkyDialSkin.Cream, true);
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

        var settings = SlimeSettings.get_or_create();
        if (settings != null)
            ConfigureAreaTitles(settings.get_value("gameplay", "show_area_titles", true).AsBool(),
                                settings.get_value("accessibility", "reduce_motion", false).AsBool());
        Resized += LayoutSkyDial;
        LayoutSkyDial();
    }

    internal void ConfigureAreaTitles(bool show, bool reduceMotion)
    {
        _areaTitles = show;
        _reducedMotion = reduceMotion;
        if (!show) _env_pill?.Hide();
    }

    private void ResetAreaTitleForTeleport()
    {
        // Hide the previous location before closing the menu. The first HUD
        // sample uses the actual landing position, not the button caption.
        _env_pill?.Hide();
        _entryAge = EntryLifetime;
        _areaDwell = 0;
        _candidateArea = "";
        _awaitingTeleportArea = true;
        _stat_accum_dt = .10f;
    }

    private void ObserveArea(string area, float sampleSeconds)
    {
        if (_menu_open || slime.is_dead || string.IsNullOrWhiteSpace(area))
        {
            _candidateArea = "";
            return;
        }
        if (area != _candidateArea)
        {
            _candidateArea = area;
            _areaDwell = 0;
        }
        else _areaDwell += sampleSeconds;
        // Only the first valid sample after a jump bypasses border debounce.
        // A different destination in the same biome is not a new area visit.
        bool justTeleported = _awaitingTeleportArea;
        _awaitingTeleportArea = false;
        if (area == _last_env) return;

        // Across a seam the same two labels can alternate on successive ticks.
        // Require a longer stay before announcing an immediate turn back.
        float dwell = area == _previousArea && _entryAge < EntryLifetime ? .90f : .32f;
        if (!justTeleported && _last_env.Length != 0 && _areaDwell < dwell) return;
        _previousArea = _last_env;
        _last_env = area;
        _entryAge = 0;
        _env_line.Text = area;
        SetSkyLocation(area);
        if (!_areaTitles) return;
        _env_pill.Modulate = _reducedMotion ? Colors.White : Colors.Transparent;
        _env_pill.Show();
    }

    private void AdvanceAreaTitle(float dt)
    {
        if (_entryAge >= EntryLifetime) return;
        _entryAge += dt;
        if (!(_env_pill?.Visible ?? false)) return;
        if (_entryAge >= EntryLifetime || slime.is_dead)
        {
            _env_pill.Hide();
            return;
        }
        float opacity = _reducedMotion ? 1f : Mathf.Min(
            Mathf.SmoothStep(0f, EntryFadeIn, _entryAge),
            Mathf.SmoothStep(0f, EntryFadeOut, EntryLifetime - _entryAge));
        if (!Mathf.IsEqualApprox(_env_pill.Modulate.A, opacity))
            _env_pill.Modulate = new Color(1, 1, 1, opacity);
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
        // World notices stack below the top-left pocket atlas, not over it.
        if (_fieldHud != null) _fieldHud.OffsetTop = 162 * Mathf.Max(.73f, s);
        // Reserve symmetric gutters so both the crest and the type are truly
        // centered, even with the atlas on the left and the sky dial on the right.
        float available = Mathf.Max(1, w - 2 * (gutter + 212 * s));
        float padding = Mathf.Min(64 * s, available * .18f);
        int locationFont = Mathf.Max(12, Mathf.RoundToInt(24 * s));
        float zoneText = SkyDialSkin.Serif.GetStringSize(_env_line.Text, HorizontalAlignment.Center, -1f, locationFont).X;
        while (zoneText > available - padding && locationFont > 11)
            zoneText = SkyDialSkin.Serif.GetStringSize(_env_line.Text, HorizontalAlignment.Center, -1f, --locationFont).X;
        float signWidth = Mathf.Min(available, Mathf.Max(242 * s, zoneText + padding));
        _env_line.AddThemeFontSizeOverride("font_size", locationFont);
        Place(_env_pill, (w - signWidth) * .5f, 14 * s, signWidth, 83 * s);
        Place(_zoneBrush, 0, 31 * s, signWidth, 51 * s);
        Place(_zoneIllustration, (signWidth - 62 * s) * .5f, 0, 62 * s, 42 * s);
        Place(_env_line, 0, 32 * s, signWidth, 49 * s);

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
    }

    private static string LocationIllustration(string label)
    {
        const StringComparison match = StringComparison.OrdinalIgnoreCase;
        if (label.Equals("Skeleton Crypt Entrance", match) || label.StartsWith("Skeleton Catacombs", match))
            return "catacombs";
        if (label.Contains("Crystal Cave Interior", match))
            return "waterfall";
        if (label.Contains("Cave", match) || label.Contains("Warren", match)
            || label.Contains("Crypt", match) || label.Contains("Catacomb", match))
            return "crystal";
        return "meadow";
    }

    private void SetSkyLocation(string label)
    {
        _zoneIllustration.Texture = SkyDialSkin.Art(LocationIllustration(label));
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
