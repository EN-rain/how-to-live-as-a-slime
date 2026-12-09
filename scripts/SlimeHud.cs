using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeHud : Control
{
    [Export]
    public Slime slime;
    [Export]
    public SlimeProps props;
    [Export]
    public string hint_text = "WASD move · Space jump (hold) · Shift run · E split · Q roam · M merge · T time · Y weather · F4 dev · Esc menu/teleport";
    [Export]
    public bool debug_posture = false;
    [ExportGroup("Pill Styling")]
    [Export]
    public Color stat_color = new Color("eaf4fb");
    [Export]
    public Color hint_color = new Color("bcd3e4");
    [Export]
    public Color debug_color = new Color("a6f0c4");
    [Export]
    public Color dev_color = new Color("ffd97d");
    [Export]
    public Color pill_bg_color = new Color((16.0f / 255.0f), (32.0f / 255.0f), (48.0f / 255.0f), 0.55f);
    [Export]
    public int pill_corner_radius = 999;
    [Export]
    public int pill_font_size = 12;
    [Export]
    public float hud_padding_left = 12.0f;
    [Export]
    public float hud_padding_top = 12.0f;
    [Export]
    public int h_separation = 10;
    [Export]
    public int v_separation = 6;
    public Label _stat;
    public Label _perf_line;
    public PanelContainer _perf_pill;
    public Label _env_line;
    public PanelContainer _env_pill;
    public Label _hint;
    public Label _dev_line;
    public PanelContainer _dev_pill;
    public Label _debug_line;
    public PanelContainer _debug_pill;
    public Label _toast_line;
    public PanelContainer _toast_pill;
    public float _toast_timer = 0.0f;
    public string _last = "";
    public string _last_env = "";
    public string _last_dev = "";
    public string _last_dbg = "";
    public Node _time_weather;
    public Node _terrain_node;
    public float _perf_accum_dt = 0.0f;
    public int _perf_accum_frames = 0;
    public float _perf_cpu_ms_smooth = 0.0f;
    public float _perf_dt_ms_smooth = 16.67f;
    public ColorRect _dark_overlay;
    public float _dark_alpha = 0.0f;
    public Control _death_backdrop;
    public Label _death_title_label;
    public Label _death_reason_label;
    public Button _btn_new_game;
    public Button _btn_retry;
    public Button _btn_exit;
    public const int DBG_RING_SIZE = 300;
    public float[] _frames_ms = Array.Empty<float>();
    public float[] _phys_ms = Array.Empty<float>();
    public int _ring_head = 0;
    public int _ring_count = 0;
    public List<float> _ring_sort_buf = new List<float>();
    public float _stat_accum_dt = 0.2f;
    public int _stat_last_eaten = -1;
    public int _stat_last_clones = -1;
    public int _prev_pframe = 0;
    public GArray _prev_counts = new GArray { 0, 0, 0, 0, 0, 0 };
    public GArray _rates = new GArray { 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f };
    public MeshInstance3D _dbg_mesh;
    public ImmediateMesh _dbg_im;
    public Button _menu_btn;
    public ColorRect _menu_backdrop;
    public bool _menu_open = false;
    public Button _tab_tp_btn;
    public Button _tab_set_btn;
    public Control _tab_tp_page;
    public Control _tab_set_page;
    public List<Button> _quality_btns = new List<Button>();
    public GDict _time_btns = new GDict();
    public GDict _weather_btns = new GDict();
    public HSlider _master_slider;
    public Label _master_val_lbl;
    public HSlider _sfx_slider;
    public Label _sfx_val_lbl;
    public HSlider _sens_slider;
    public Label _sens_val_lbl;
    public CheckButton _invert_y_chk;
    public HSlider _joy_size_slider;
    public Label _joy_size_val_lbl;
    public HSlider _joy_x_slider;
    public Label _joy_x_val_lbl;
    public HSlider _joy_y_slider;
    public Label _joy_y_val_lbl;
    public HSlider _btn_size_slider;
    public Label _btn_size_val_lbl;
    public HSlider _btn_x_slider;
    public Label _btn_x_val_lbl;
    public HSlider _btn_y_slider;
    public Label _btn_y_val_lbl;
    public CheckButton _dev_chk;
    public CheckButton _fly_chk;
    public CheckButton _noclip_chk;
    public Label _dev_panel_status_lbl;
    public bool _syncing_menu_controls = false;
    public Button _settings_btn;
    public Control _mobile_controls_root;
    public VirtualJoystick _joystick;
    public Button _jump_btn;
    public Button _run_btn;
    private Control _androidLoadOverlay;
    private ProgressBar _androidLoadBar;
    private Label _androidLoadLbl;
    private int _androidLoadSettleFrames = 0;
    private Label _weatherNote;
    private double _nextWeatherRead;
    private Control _fieldHud;
    private Control _hintCard;
    private bool _wantsHint = true;
    private readonly List<GridContainer> _destinationGrids = new();

    private void BuildFieldCard(HFlowContainer row)
    {
        _env_pill = new PanelContainer { Name = "LocationCard", ThemeTypeVariation = "FieldBadge",
            MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(_env_pill);
        var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        stack.AddThemeConstantOverride("separation", 0);
        _env_pill.AddChild(stack);
        var caption = new Label { Text = "Location" };
        caption.AddThemeColorOverride("font_color", new Color("c7dca7"));
        caption.AddThemeFontSizeOverride("font_size", 11);
        stack.AddChild(caption);
        _env_line = new Label { Text = "Exploring", MouseFilter = MouseFilterEnum.Ignore };
        _env_line.AddThemeFontOverride("font", GD.Load<Font>("res://assets/fonts/FredokaOne-Regular.ttf"));
        _env_line.AddThemeFontSizeOverride("font_size", 20);
        stack.AddChild(_env_line);
        _weatherNote = new Label { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _weatherNote.AddThemeColorOverride("font_color", new Color("d6e7da"));
        _weatherNote.AddThemeFontSizeOverride("font_size", 13);
        stack.AddChild(_weatherNote);
    }

    private void ReadFieldWeather()
    {
        if (Time.GetTicksMsec() < _nextWeatherRead) return;
        _nextWeatherRead = Time.GetTicksMsec() + 650;
        if (_time_weather == null || !IsInstanceValid(_time_weather))
            _time_weather = GetTree().GetFirstNodeInGroup("world_time_weather");
        if (_time_weather is not WorldTimeWeather sky) return;
        if (_desktopSkyDial)
        {
            SetSkyWeather(sky);
            return;
        }
        _weatherNote.Text = sky.get_hour_minute_string() + "   /   " + sky.get_weather_label();
        _weatherNote.Visible = true;
    }

    private void RefreshFieldHints()
    {
        if (_hintCard == null) return;
        var settings = SlimeSettings.get_or_create();
        if (_desktopSkyDial)
        {
            UpdateCornerBindings(settings);
            _hintCard.Visible = _wantsHint && Size.X >= 580 && Size.Y >= 330;
            LayoutSkyDial();
            return;
        }
        bool touch = DisplayServer.IsTouchscreenAvailable();
        _hint.Text = touch ? "Hold jump to spring higher." :
            "Hold " + (settings?.get_action_primary_label("jump") ?? "Space") + " to charge a jump.";
        _hintCard.Visible = _wantsHint && Size.X >= 800 && Size.Y >= 470;
    }

    private bool _diedConnected = false;

    public override void _Ready()
    {
        AddToGroup("hud");
        SetAnchorsPreset(Control.LayoutPreset.FullRect);
        MouseFilter = Control.MouseFilterEnum.Ignore;
        _desktopSkyDial = SkyDialSkin.Desktop;
        Theme = _desktopSkyDial ? SkyDialSkin.DesktopTheme() : GD.Load<Theme>("res://ui/field_notes.tres");
        HFlowContainer row = new HFlowContainer { Name = "FieldHud" };
        _fieldHud = row;
        row.MouseFilter = Control.MouseFilterEnum.Ignore;
        row.AddThemeConstantOverride("h_separation", h_separation);
        row.AddThemeConstantOverride("v_separation", v_separation);
        row.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        row.OffsetLeft = hud_padding_left;
        row.OffsetTop = _desktopSkyDial ? 100 : hud_padding_top;
        row.OffsetRight = _desktopSkyDial ? -236 : -74;
        AddChild(row);
        if (_desktopSkyDial) BuildSkyDial();
        else BuildFieldCard(row);
        _stat = _make_pill(stat_color);
        ((CanvasItem)_stat.GetParent()).Visible = false;
        row.AddChild(_stat.GetParent());
        _perf_line = _make_pill(new Color("a6f0c4"));
        _perf_line.Text = "FPS --  ·  CPU --%";
        _perf_pill = (_perf_line.GetParent() as PanelContainer);
        row.AddChild(_perf_pill);
        _perf_pill.Visible = debug_posture;
        if (!_desktopSkyDial)
        {
            _hint = _make_pill(new Color("e3edce"));
            _hintCard = (Control)_hint.GetParent();
            _hintCard.Name = "FieldTip";
            _hintCard.SetAnchorsPreset(LayoutPreset.CenterBottom);
            _hintCard.GrowHorizontal = GrowDirection.Both;
            _hintCard.GrowVertical = GrowDirection.Begin;
            _hintCard.OffsetTop = -43;
            _hintCard.OffsetBottom = -15;
            AddChild(_hintCard);
        }
        var settings = SlimeSettings.get_or_create();
        _wantsHint = settings == null || VBool(settings.get_value("gameplay", "show_hud_hints", true));
        RefreshFieldHints();
        Resized += RefreshFieldHints;
        if (_desktopSkyDial && settings != null)
        {
            var onBindingChanged = Callable.From(RefreshFieldHints);
            settings.Connect("keybindings_changed", onBindingChanged);
            TreeExiting += () =>
            {
                if (IsInstanceValid(settings) && settings.IsConnected("keybindings_changed", onBindingChanged))
                    settings.Disconnect("keybindings_changed", onBindingChanged);
            };
        }
        _menu_btn = _make_menu_pill_button("Menu · Teleport (Esc)");
        _menu_btn.Pressed += () => { _set_menu_open(!(_menu_open)); };
        _menu_btn.Visible = false;
        row.AddChild(_menu_btn);
        _dev_line = _make_pill(dev_color);
        _dev_pill = (_dev_line.GetParent() as PanelContainer);
        _dev_pill.Visible = false;
        row.AddChild(_dev_pill);
        _debug_line = _make_pill(debug_color);
        _debug_pill = (_debug_line.GetParent() as PanelContainer);
        _debug_pill.Visible = debug_posture;
        row.AddChild(_debug_pill);
        _toast_line = _make_pill(new Color(0.62f, 0.96f, 1.0f));
        _toast_pill = (_toast_line.GetParent() as PanelContainer);
        if (_desktopSkyDial)
        {
            _toast_pill.Name = "WorldToast";
            _toast_pill.AddThemeStyleboxOverride("panel", SkyDialSkin.Paint("action-brush", Colors.White, 16, 6));
            SkyDialSkin.Title(_toast_line, SkyDialSkin.Cream, true);
        }
        _toast_pill.Visible = false;
        row.AddChild(_toast_pill);
        _build_death_ui();
        // The desktop startup carrier holds all input until actual dock/destination metadata is available.
        if (DesktopWorldBoot.For(GetParent()) == null) _build_pause_menu_ui();
        _build_mobile_and_settings_hud();
        if (OS.GetName() == "Android")
        {
            if (_terrain_node == null)
            {
                if (GetTree()?.CurrentScene != null)
                {
                    _terrain_node = GetTree().CurrentScene.GetNodeOrNull("TerrainScene");
                }
                if (_terrain_node == null && GetParent()?.GetParent() != null)
                {
                    _terrain_node = GetParent().GetParent().GetNodeOrNull("TerrainScene");
                }
            }
            if (_terrain_node is TerrainScene ts && ts._android_build_in_progress)
            {
                _build_android_load_overlay(ts);
            }
        }
        if ((((slime != null) && is_instance_valid(slime)) && slime.HasSignal("died")))
        {
            if (!(slime.IsConnected("died", new Callable(this, "_on_slime_died"))))
            {
                slime.Connect("died", new Callable(this, "_on_slime_died"));
            }
            _diedConnected = true;
        }
        _prev_pframe = (int)(Engine.GetPhysicsFrames());
        CallDeferred("_ensure_debug_mesh");
    }

    private void _build_android_load_overlay(TerrainScene ts)
    {
        var bg = new ColorRect
        {
            Name = "AndroidLoadOverlay",
            Color = new Color(0.11f, 0.11f, 0.12f, 1.0f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);
        _androidLoadOverlay = bg;

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.AddChild(center);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 12);
        center.AddChild(vbox);

        _androidLoadLbl = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Text = ts.AndroidBuildStatus,
        };
        _androidLoadLbl.AddThemeFontSizeOverride("font_size", 20);
        vbox.AddChild(_androidLoadLbl);

        _androidLoadBar = new ProgressBar
        {
            MinValue = 0.0,
            MaxValue = 100.0,
            Value = Mathf.Clamp(ts.AndroidBuildProgress * 100.0f, 0.0f, 100.0f),
            CustomMinimumSize = new Vector2(360.0f, 26.0f),
        };
        vbox.AddChild(_androidLoadBar);
        _androidLoadSettleFrames = 0;
    }

    public void _on_slime_died(string _reason)
    {
        _sync_death_ui(1.0f);
    }

    public void _sync_death_ui(float dt = 0.016f)
    {
        if (((slime == null) || !(is_instance_valid(slime))))
        {
            return;
        }
        float target_dark = (slime.is_dead ? 1.0f : clampf(slime.sea_darkness, 0.0f, 1.0f));
        if (slime.is_dead)
        {
            _dark_alpha = 1.0f;
        }
        else
        {
            _dark_alpha = lerpf(_dark_alpha, target_dark, (1.0f - exp((-14.0f * clampf(dt, 0.0f, 0.1f)))));
            if (((_dark_alpha < 0.004f) && (target_dark <= 0.0f)))
            {
                _dark_alpha = 0.0f;
            }
        }
        if ((_dark_overlay != null))
        {
            _dark_overlay.Visible = (_dark_alpha > 0.002f);
            _dark_overlay.Color = new Color(0.0f, 0.0f, 0.0f, _dark_alpha);
        }
        if ((_death_backdrop != null))
        {
            bool want_panel = slime.is_dead;
            if ((_death_backdrop.Visible != want_panel))
            {
                _death_backdrop.Visible = want_panel;
                if ((want_panel && (_death_reason_label != null)))
                {
                    _death_reason_label.Text = ((slime.death_reason != "") ? slime.death_reason : "You were killed by an unknown creature");
                    if (((_btn_retry != null) && IsInsideTree()))
                    {
                        _btn_retry.GrabFocus();
                    }
                }
            }
        }
    }

    public Button _make_death_button(string label_text, bool primary = false)
    {
        Button btn = new Button();
        btn.Text = label_text;
        btn.CustomMinimumSize = new Vector2(126.0f, 42.0f);
        btn.FocusMode = Control.FocusModeEnum.All;
        btn.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        btn.AddThemeFontSizeOverride("font_size", 14);
        btn.AddThemeColorOverride("font_color", new Color("f4f7fb"));
        btn.AddThemeColorOverride("font_hover_color", Colors.White);
        btn.AddThemeColorOverride("font_pressed_color", Colors.White);
        StyleBoxFlat make_style(Color bg, Color border)
        {
            StyleBoxFlat sb = new StyleBoxFlat();
            sb.BgColor = bg;
            sb.BorderColor = border;
            sb.SetBorderWidthAll(1);
            sb.SetCornerRadiusAll(10);
            sb.ContentMarginLeft = 14.0f;
            sb.ContentMarginRight = 14.0f;
            sb.ContentMarginTop = 8.0f;
            sb.ContentMarginBottom = 8.0f;
            return sb;
        }
        Color base_bg = (primary ? new Color(0.56f, 0.14f, 0.18f, 0.92f) : new Color(0.12f, 0.14f, 0.19f, 0.90f));
        Color base_bd = (primary ? new Color(0.95f, 0.42f, 0.46f, 0.78f) : new Color(0.42f, 0.48f, 0.58f, 0.45f));
        Color hover_bg = (primary ? new Color(0.70f, 0.18f, 0.23f, 0.96f) : new Color(0.20f, 0.24f, 0.32f, 0.95f));
        Color hover_bd = (primary ? new Color(1.0f, 0.58f, 0.60f, 0.92f) : new Color(0.68f, 0.78f, 0.90f, 0.75f));
        Color press_bg = (primary ? new Color(0.44f, 0.10f, 0.14f, 1.0f) : new Color(0.08f, 0.10f, 0.14f, 1.0f));
        btn.AddThemeStyleboxOverride("normal", make_style(base_bg, base_bd));
        btn.AddThemeStyleboxOverride("hover", make_style(hover_bg, hover_bd));
        btn.AddThemeStyleboxOverride("focus", make_style(hover_bg, hover_bd));
        btn.AddThemeStyleboxOverride("pressed", make_style(press_bg, hover_bd));
        return btn;
    }

    public void _build_death_ui()
    {
        _dark_overlay = new ColorRect();
        _dark_overlay.Name = "SeaDarknessOverlay";
        _dark_overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _dark_overlay.Color = new Color(0.0f, 0.0f, 0.0f, 0.0f);
        _dark_overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
        _dark_overlay.Visible = false;
        AddChild(_dark_overlay);
        PackedScene death_ps = (GD.Load("res://ui/death_overlay.tscn") as PackedScene);
        if ((death_ps != null))
        {
            CenterContainer loaded_center = (death_ps.Instantiate() as CenterContainer);
            loaded_center.Visible = false;
            AddChild(loaded_center);
            _death_backdrop = loaded_center;
            _death_title_label = (loaded_center.GetNodeOrNull("DeathCard/VBox/TitleLabel") as Label);
            _death_reason_label = (loaded_center.GetNodeOrNull("DeathCard/VBox/ReasonLabel") as Label);
            _btn_new_game = (loaded_center.GetNodeOrNull("DeathCard/VBox/ButtonsRow/BtnNewGame") as Button);
            _btn_retry = (loaded_center.GetNodeOrNull("DeathCard/VBox/ButtonsRow/BtnRetry") as Button);
            _btn_exit = (loaded_center.GetNodeOrNull("DeathCard/VBox/ButtonsRow/BtnExit") as Button);
            if ((_btn_new_game != null))
            {
                _btn_new_game.Pressed += _on_new_game_pressed;
            }
            if ((_btn_retry != null))
            {
                _btn_retry.Pressed += _on_retry_pressed;
            }
            if ((_btn_exit != null))
            {
                _btn_exit.Pressed += _on_exit_pressed;
            }
            SetSkyDeathStyle(loaded_center);
            return;
        }
        CenterContainer center = new CenterContainer();
        center.Name = "DeathPanelBackdrop";
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.MouseFilter = Control.MouseFilterEnum.Stop;
        center.Visible = false;
        AddChild(center);
        _death_backdrop = center;
        PanelContainer card = new PanelContainer();
        card.Name = "DeathCard";
        card.CustomMinimumSize = new Vector2(460.0f, 0.0f);
        StyleBoxFlat card_style = new StyleBoxFlat();
        card_style.BgColor = new Color(0.055f, 0.045f, 0.065f, 0.94f);
        card_style.BorderColor = new Color(0.86f, 0.22f, 0.26f, 0.58f);
        card_style.SetBorderWidthAll(2);
        card_style.SetCornerRadiusAll(18);
        card_style.ContentMarginLeft = 34.0f;
        card_style.ContentMarginRight = 34.0f;
        card_style.ContentMarginTop = 28.0f;
        card_style.ContentMarginBottom = 26.0f;
        card_style.ShadowColor = new Color(0.0f, 0.0f, 0.0f, 0.65f);
        card_style.ShadowSize = 24;
        card.AddThemeStyleboxOverride("panel", card_style);
        center.AddChild(card);
        VBoxContainer vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 14);
        card.AddChild(vbox);
        _death_title_label = new Label();
        _death_title_label.Text = "YOU DIED";
        _death_title_label.HorizontalAlignment = HorizontalAlignment.Center;
        _death_title_label.AddThemeFontSizeOverride("font_size", 28);
        _death_title_label.AddThemeColorOverride("font_color", new Color(0.98f, 0.36f, 0.38f));
        vbox.AddChild(_death_title_label);
        _death_reason_label = new Label();
        _death_reason_label.Text = "You were killed by an unknown creature";
        _death_reason_label.HorizontalAlignment = HorizontalAlignment.Center;
        _death_reason_label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _death_reason_label.AddThemeFontSizeOverride("font_size", 17);
        _death_reason_label.AddThemeColorOverride("font_color", new Color(0.91f, 0.93f, 0.96f));
        vbox.AddChild(_death_reason_label);
        HSeparator sep = new HSeparator();
        sep.Modulate = new Color(1.0f, 0.45f, 0.45f, 0.35f);
        vbox.AddChild(sep);
        HBoxContainer btn_row = new HBoxContainer();
        btn_row.Alignment = BoxContainer.AlignmentMode.Center;
        btn_row.AddThemeConstantOverride("separation", 14);
        vbox.AddChild(btn_row);
        _btn_new_game = _make_death_button("New Game", false);
        _btn_new_game.Name = "BtnNewGame";
        _btn_new_game.Pressed += _on_new_game_pressed;
        btn_row.AddChild(_btn_new_game);
        _btn_retry = _make_death_button("Retry", true);
        _btn_retry.Name = "BtnRetry";
        _btn_retry.Pressed += _on_retry_pressed;
        btn_row.AddChild(_btn_retry);
        _btn_exit = _make_death_button("Exit", false);
        _btn_exit.Name = "BtnExit";
        _btn_exit.Pressed += _on_exit_pressed;
        btn_row.AddChild(_btn_exit);
    }

    public void _on_new_game_pressed()
    {
        if ((GetTree() != null))
        {
            GetTree().ReloadCurrentScene();
        }
    }

    public void _on_retry_pressed()
    {
        if ((((slime != null) && is_instance_valid(slime)) && slime.HasMethod("revive_at_safe_pos")))
        {
            slime.revive_at_safe_pos();
        }
        _dark_alpha = 0.0f;
        if ((_dark_overlay != null))
        {
            _dark_overlay.Color = _dark_overlay.Color with { A = 0.0f };
            _dark_overlay.Visible = false;
        }
        if ((_death_backdrop != null))
        {
            _death_backdrop.Visible = false;
        }
    }

    public void _on_exit_pressed()
    {
        if ((GetTree() == null))
        {
            return;
        }
        if (FileAccess.FileExists("res://main_menu/main_menu.tscn"))
        {
            GetTree().ChangeSceneToFile("res://main_menu/main_menu.tscn");
        }
        else
        {
            GetTree().Quit();
        }
    }

    public void _update_perf_indicator(float delta)
    {
        if ((_perf_line == null))
        {
            return;
        }
        float dt = maxf(delta, 0.0001f);
        if ((dt <= 0.10f))
        {
            float proc_ms = ((float)Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0f);
            float phys_ms = ((float)Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0f);
            float sim_cpu_ms = (proc_ms + phys_ms);
            float frame_ms = maxf((dt * 1000.0f), 1.0f);
            float smooth_a = (1.0f - exp((-6.0f * dt)));
            _perf_cpu_ms_smooth = ((_perf_cpu_ms_smooth > 0.0f) ? lerpf(_perf_cpu_ms_smooth, sim_cpu_ms, smooth_a) : sim_cpu_ms);
            _perf_dt_ms_smooth = lerpf(_perf_dt_ms_smooth, frame_ms, smooth_a);
        }
        _perf_accum_dt += minf(dt, 0.10f);
        _perf_accum_frames += 1;
        if ((_perf_accum_dt < 0.25f))
        {
            return;
        }
        double eng_fps = Engine.GetFramesPerSecond();
        int inst_fps = roundi(((eng_fps > 0.5f) ? eng_fps : ((float)(_perf_accum_frames) / maxf(_perf_accum_dt, 0.001f))));
        float cpu_pct = clampf((((_perf_cpu_ms_smooth / maxf(_perf_dt_ms_smooth, 1.0f))) * 100.0f), 0.0f, 100.0f);
        _perf_accum_dt = 0.0f;
        _perf_accum_frames = 0;
        _perf_line.Text = FormatArgs("FPS %d  ·  CPU %.0f%% (%.1f ms)", inst_fps, cpu_pct, _perf_cpu_ms_smooth);
        Color c = new Color("a6f0c4");
        if ((inst_fps < 30))
        {
            c = new Color("ff8a8a");
        }
        else if ((inst_fps < 50))
        {
            c = new Color("ffd97d");
        }
        _perf_line.AddThemeColorOverride("font_color", c);
    }

    public void show_toast(string msg, Color color = default, float duration = 3.5f)
    {
        if (((_toast_line == null) || (_toast_pill == null)))
        {
            return;
        }
        _toast_line.Text = msg;
        _toast_line.AddThemeColorOverride("font_color", color.A > 0.0f ? color : new Color("ecf0c9"));
        _toast_pill.Modulate = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        _toast_pill.Visible = true;
        _toast_timer = maxf(duration, 0.25f);
    }

    public Label _make_pill(Color font_color)
    {
        PanelContainer panel = new PanelContainer();
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        StyleBoxFlat box = new StyleBoxFlat();
        box.BgColor = new Color("19332feb");
        box.BorderColor = new Color("709480");
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(9);
        box.ContentMarginLeft = 10.0f;
        box.ContentMarginRight = 8.0f;
        box.ContentMarginTop = 2.0f;
        box.ContentMarginBottom = 2.0f;
        panel.AddThemeStyleboxOverride("panel", box);
        Label label = new Label();
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AddThemeFontSizeOverride("font_size", (pill_font_size + 1));
        label.AddThemeColorOverride("font_color", font_color);
        label.AddThemeColorOverride("font_outline_color", new Color(0.0f, 0.0f, 0.0f, 0.88f));
        label.AddThemeConstantOverride("outline_size", 3);
        label.AddThemeColorOverride("font_shadow_color", new Color(0.0f, 0.0f, 0.0f, 0.72f));
        label.AddThemeConstantOverride("shadow_offset_x", 1);
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        panel.AddChild(label);
        return label;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!(@event is InputEventKey keyEv && keyEv.IsPressed() && !keyEv.IsEcho()))
        {
            return;
        }
        if ((keyEv.Keycode == Key.F3))
        {
            debug_posture = !(debug_posture);
            _debug_pill.Visible = debug_posture;
            _perf_pill.Visible = debug_posture;
            _stat_accum_dt = 0.2f;
            if ((!(debug_posture) && (_dbg_im != null)))
            {
                _dbg_im.ClearSurfaces();
            }
            else if (debug_posture)
            {
                _ring_head = 0;
                _ring_count = 0;
                _prev_pframe = (int)(Engine.GetPhysicsFrames());
                _ensure_debug_mesh();
            }
            AcceptEvent();
        }
        else if ((keyEv.Keycode == Key.Escape))
        {
            AcceptEvent();
            if ((((slime != null) && is_instance_valid(slime)) && slime.is_dead))
            {
                return;
            }
            _set_menu_open(!(_menu_open));
        }
        else if ((keyEv.Keycode == Key.F5))
        {
            SlimeSettings s = SlimeSettings.get_or_create();
            if ((s != null))
            {
                s.set_quality_preset(0);
                AcceptEvent();
            }
        }
        else if ((keyEv.Keycode == Key.F6))
        {
            SlimeSettings s = SlimeSettings.get_or_create();
            if ((s != null))
            {
                s.set_quality_preset(1);
                AcceptEvent();
            }
        }
        else if ((keyEv.Keycode == Key.F7))
        {
            SlimeSettings s = SlimeSettings.get_or_create();
            if ((s != null))
            {
                s.set_quality_preset(2);
                AcceptEvent();
            }
        }
        else if ((keyEv.Keycode == Key.F8))
        {
            SlimeSettings s = SlimeSettings.get_or_create();
            if ((s != null))
            {
                s.set_quality_preset(3);
                AcceptEvent();
            }
        }
        else if ((keyEv.Keycode == Key.F10))
        {
            SlimeSettings s = SlimeSettings.get_or_create();
            if ((s != null))
            {
                s.cycle_quality_preset();
                AcceptEvent();
            }
        }
    }

    public void set_hint_visible(bool is_visible)
    {
        if (((_hint != null) && (_hint.GetParent() != null)))
        {
            _wantsHint = is_visible;
            RefreshFieldHints();
        }
    }

    public void _ensure_debug_mesh()
    {
        if (((_dbg_mesh != null) && is_instance_valid(_dbg_mesh)))
        {
            return;
        }
        Node scene = GetTree().CurrentScene;
        if ((scene == null))
        {
            return;
        }
        _dbg_mesh = new MeshInstance3D();
        _dbg_mesh.Name = "SlimeDebugWire";
        _dbg_mesh.TopLevel = true;
        _dbg_mesh.GlobalTransform = Transform3D.Identity;
        _dbg_mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _dbg_im = new ImmediateMesh();
        _dbg_mesh.Mesh = _dbg_im;
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        mat.AlbedoColor = new Color(0.28f, 0.95f, 0.6f, 0.85f);
        mat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        mat.NoDepthTest = true;
        _dbg_mesh.MaterialOverride = mat;
        scene.AddChild(_dbg_mesh);
    }

    public void _sample(float delta)
    {
        if (!(debug_posture))
        {
            return;
        }
        if ((_frames_ms.Length != DBG_RING_SIZE))
        {
            ResizeArray(ref _frames_ms, DBG_RING_SIZE);
            ResizeArray(ref _phys_ms, DBG_RING_SIZE);
        }
        _frames_ms[_ring_head] = (delta * 1000.0f);
        _phys_ms[_ring_head] = ((float)Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0f);
        _ring_head = (((_ring_head + 1)) % DBG_RING_SIZE);
        if ((_ring_count < DBG_RING_SIZE))
        {
            _ring_count += 1;
        }
        ulong pf = Engine.GetPhysicsFrames();
        ulong df = (pf - (ulong)_prev_pframe);
        if ((df > 0))
        {
            _prev_pframe = (int)(pf);
            GArray now = new GArray { SlimeShapeModel.debug_rebuild_count, SlimeShapeModel.debug_baked_points_count, SlimeMotor.debug_set_points_count, SlimeMotor.debug_cast_count, SlimeMotor.debug_intersect_count, SlimeMotor.debug_rest_count };
            for (int i = 0; i < 6; i++)
            {
                _rates[i] = ((float)((VFloat(now[i]) - VFloat(_prev_counts[i]))) / (float)(df));
                _prev_counts[i] = now[i];
            }
        }
    }

    public float _percentile(float[] arr, float q)
    {
        if ((_ring_count <= 0))
        {
            return 0.0f;
        }
        ResizeList(_ring_sort_buf, _ring_count);
        for (int i = 0; i < _ring_count; i++)
        {
            _ring_sort_buf[i] = arr[i];
        }
        _ring_sort_buf.Sort();
        int idx = clampi((int)(round((q * (float)((_ring_count - 1))))), 0, (_ring_count - 1));
        return _ring_sort_buf[idx];
    }

    public void _update_debug_overlay()
    {
        if (!(debug_posture))
        {
            return;
        }
        _draw_debug_3d();
        string passage = "OPEN";
        if (((slime != null) && !((slime._passage_session.Count == 0))))
        {
            passage = "LATCHED";
        }
        string txt = FormatArgs("frame p50 %.1f p95 %.1f p99 %.1f ms · phys p50 %.1f p95 %.1f p99 %.1f ms\nset %d cast %d int %d rest %d bake %d rebuild %d /tick · clones %d · objs %d · nodes %d · dc %d · prims %d · %s · sq %.2f liq %.2f h %.2f", _percentile(_frames_ms, 0.5f), _percentile(_frames_ms, 0.95f), _percentile(_frames_ms, 0.99f), _percentile(_phys_ms, 0.5f), _percentile(_phys_ms, 0.95f), _percentile(_phys_ms, 0.99f), (int)(round(VFloat(_rates[2]))), (int)(round(VFloat(_rates[3]))), (int)(round(VFloat(_rates[4]))), (int)(round(VFloat(_rates[5]))), (int)(round(VFloat(_rates[1]))), (int)(round(VFloat(_rates[0]))), maxi(0, (props.registered_slimes.Count - 1)), (int)Performance.GetMonitor(Performance.Monitor.ObjectCount), (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount), (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame), (int)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame), passage, slime.squeeze_k, slime.liquid_amt, slime.height_ratio);
        if ((txt != _last_dbg))
        {
            _last_dbg = txt;
            _debug_line.Text = txt;
        }
    }

    public void _draw_debug_3d()
    {
        if (((_dbg_im == null) || (props == null)))
        {
            return;
        }
        _dbg_im.ClearSurfaces();
        _dbg_im.SurfaceBegin(Mesh.PrimitiveType.Lines);
        foreach (Slime s in props.registered_slimes)
        {
            if ((!(is_instance_valid(s)) || (s.model == null)))
            {
                continue;
            }
            Vector3 foot = s.model.foot;
            List<Vector3> pts = new List<Vector3>(s.model.resolved_points());
            int segs = SlimeShapeModel.PROFILE_SEGMENTS;
            int rings = SlimeShapeModel.PROFILE_RINGS;
            if ((pts.Count != (segs * rings)))
            {
                continue;
            }
            for (int r = 0; r < rings; r++)
            {
                for (int i = 0; i < segs; i++)
                {
                    _dbg_im.SurfaceAddVertex((foot + pts[((r * segs) + i)]));
                    _dbg_im.SurfaceAddVertex((foot + pts[((r * segs) + (((i + 1)) % segs))]));
                }
            }
            for (int i = 0; i < segs; i += 6)
            {
                for (int r = 0; r < (rings - 1); r++)
                {
                    _dbg_im.SurfaceAddVertex((foot + pts[((r * segs) + i)]));
                    _dbg_im.SurfaceAddVertex((foot + pts[((((r + 1)) * segs) + i)]));
                }
            }
            Vector3 ax = s.model.axis;
            _dbg_im.SurfaceAddVertex((foot + new Vector3(0.0f, 0.02f, 0.0f)));
            _dbg_im.SurfaceAddVertex((foot + ((new Vector3(ax.X, 0.02f, ax.Z) * s.model.semi_a) * 1.15f)));
            Vector3 cc = s.model.core_sphere_center();
            float cr = s.model.core_sphere_radius();
            for (int a = 0; a < 16; a++)
            {
                float th0 = (((float)(a) * TAU) / 16.0f);
                float th1 = (((float)((a + 1)) * TAU) / 16.0f);
                _dbg_im.SurfaceAddVertex((cc + new Vector3((cos(th0) * cr), 0.0f, (sin(th0) * cr))));
                _dbg_im.SurfaceAddVertex((cc + new Vector3((cos(th1) * cr), 0.0f, (sin(th1) * cr))));
                _dbg_im.SurfaceAddVertex((cc + new Vector3((cos(th0) * cr), (sin(th0) * cr), 0.0f)));
                _dbg_im.SurfaceAddVertex((cc + new Vector3((cos(th1) * cr), (sin(th1) * cr), 0.0f)));
            }
            if (!((s._passage.Count == 0)))
            {
                Vector3 c = DVec3(s._passage, "center", Vector3.Zero);
                Vector3 flow = DVec3(s._passage, "flow", Vector3.Zero);
                float half = DFloat(s._passage, "half_length", 0.0f);
                float yy = (foot.Y + 0.03f);
                _dbg_im.SurfaceAddVertex((new Vector3(c.X, yy, c.Z) - (flow * half)));
                _dbg_im.SurfaceAddVertex((new Vector3(c.X, yy, c.Z) + (flow * half)));
            }
        }
        _dbg_im.SurfaceEnd();
    }

    public override void _Process(double _delta_d)
    {
        float _delta = (float)_delta_d;
        if (_androidLoadOverlay != null && is_instance_valid(_androidLoadOverlay))
        {
            if (_terrain_node is TerrainScene tsLoad && is_instance_valid(tsLoad))
            {
                if (_androidLoadBar != null)
                {
                    _androidLoadBar.Value = Mathf.Clamp(tsLoad.AndroidBuildProgress * 100.0f, 0.0f, 100.0f);
                }
                if (_androidLoadLbl != null)
                {
                    _androidLoadLbl.Text = tsLoad.AndroidBuildStatus;
                }
                if (!tsLoad._android_build_in_progress)
                {
                    _androidLoadSettleFrames += 1;
                    if (_androidLoadSettleFrames >= 3)
                    {
                        _androidLoadOverlay.QueueFree();
                        _androidLoadOverlay = null;
                    }
                }
            }
            else
            {
                _androidLoadOverlay.QueueFree();
                _androidLoadOverlay = null;
            }
        }
        _sample(_delta);
        _update_perf_indicator(_delta);
        if (((_toast_timer > 0.0f) && (_toast_pill != null)))
        {
            _toast_timer -= _delta;
            if ((_toast_timer <= 0.0f))
            {
                _toast_pill.Visible = false;
            }
            else if ((_toast_timer < 0.75f))
            {
                _toast_pill.Modulate = new Color(1.0f, 1.0f, 1.0f, clampf((_toast_timer / 0.75f), 0.0f, 1.0f));
            }
        }
        if (((slime != null) && is_instance_valid(slime)))
        {
            if (!_diedConnected && slime.HasSignal("died"))
            {
                if (!(slime.IsConnected("died", new Callable(this, "_on_slime_died"))))
                {
                    slime.Connect("died", new Callable(this, "_on_slime_died"));
                }
                _diedConnected = true;
            }
            _sync_death_ui(_delta);
            bool show_touch = !_desktopSkyDial && !_menu_open && !slime.is_dead;
            if ((_mobile_controls_root != null))
            {
                _mobile_controls_root.Visible = show_touch;
            }
            if ((_joystick != null))
            {
                if (show_touch)
                {
                    slime.virtual_move = _joystick.output_vec;
                }
                else
                {
                    _joystick.reset();
                    slime.virtual_move = Vector2.Zero;
                    slime.virtual_jump_pressed = false;
                    slime.virtual_run_pressed = false;
                }
            }
        }
        if (((slime == null) || (props == null)))
        {
            return;
        }
        if (((_stat != null) && (_stat.GetParent() != null)))
        {
            ((CanvasItem)_stat.GetParent()).Visible = false;
        }
        _stat_accum_dt += _delta;
        if ((_stat_accum_dt >= 0.10f))
        {
            _stat_accum_dt = 0.0f;
            if ((_env_line != null))
            {
                ReadFieldWeather();
                float over_h = (slime.GlobalPosition.Y + 4.0f);
                if (((_terrain_node == null) || !(is_instance_valid(_terrain_node))))
                {
                    _terrain_node = GetTree().GetFirstNodeInGroup("terrain");
                    if (((_terrain_node == null) && (GetTree().CurrentScene != null)))
                    {
                        _terrain_node = GetTree().CurrentScene.GetNodeOrNull("TerrainScene");
                    }
                }
                if (((_terrain_node != null) && _terrain_node.HasMethod("sample_height")))
                {
                    over_h = (float)(((TerrainScene)_terrain_node).sample_height(slime.GlobalPosition.X, slime.GlobalPosition.Z));
                }
                Vector2 web_c = WorldLandmarks.SPIDER_FOREST_CENTER;
                if (((_terrain_node != null) && _terrain_node.HasMethod("get_webwood_center")))
                {
                    web_c = VVec2(_terrain_node.Call("get_webwood_center"));
                }
                string zone_label = WorldLandmarks.describe_zone(slime.GlobalPosition, over_h, web_c);
                if ((zone_label != _last_env))
                {
                    _last_env = zone_label;
                    _env_line.Text = zone_label;
                    SetSkyLocation(zone_label);
                }
                if ((_env_pill != null))
                {
                    _env_pill.Visible = ((zone_label != ""));
                }
            }
        }
        if ((_dev_pill != null))
        {
            _dev_pill.Visible = false;
        }
        string dev_txt = FormatArgs("DEV %s · FLY %s (V) · NOCLIP %s (N) · SPEED %.0f m/s ([ / ] or Alt+Wheel · Shift ×2.5 · F4 toggle)", (slime.dev_mode ? "ON" : "OFF"), (slime.dev_fly ? "ON" : "OFF"), (slime.dev_noclip ? "ON" : "OFF"), slime.dev_speed);
        if ((dev_txt != _last_dev))
        {
            _last_dev = dev_txt;
            if ((_dev_line != null))
            {
                _dev_line.Text = dev_txt;
            }
            if ((_dev_panel_status_lbl != null))
            {
                _dev_panel_status_lbl.Text = dev_txt;
            }
            if (_menu_open)
            {
                _sync_menu_controls();
            }
        }
        _update_debug_overlay();
    }

    public bool is_menu_open()
    {
        return ((_menu_open && (_menu_backdrop != null)) && _menu_backdrop.Visible);
    }

    public void open_menu(string tab = "teleport")
    {
        _set_menu_open(true, tab);
    }

    public void close_menu()
    {
        _set_menu_open(false);
    }

    public void _set_menu_open(bool open, string tab = "")
    {
        if ((((open && (slime != null)) && is_instance_valid(slime)) && slime.is_dead))
        {
            return;
        }
        _menu_open = open;
        if (_fieldHud != null) _fieldHud.Visible = !open;
        if (_skyDialHud != null) _skyDialHud.Visible = !open;
        if (_hintCard != null) _hintCard.Modulate = open ? Colors.Transparent : Colors.White;
        if ((_menu_backdrop != null))
        {
            _menu_backdrop.Visible = open;
        }
        if (open)
        {
            if (!(string.IsNullOrEmpty(tab)))
            {
                _switch_menu_tab(tab);
            }
            _sync_menu_controls();
        }
    }

    public void _switch_menu_tab(string tab)
    {
        bool show_tp = ((tab != "settings"));
        if ((_tab_tp_page != null))
        {
            _tab_tp_page.Visible = show_tp;
        }
        if ((_tab_set_page != null))
        {
            _tab_set_page.Visible = !(show_tp);
        }
        if ((_tab_tp_btn != null))
        {
            _tab_tp_btn.ButtonPressed = show_tp;
        }
        if ((_tab_set_btn != null))
        {
            _tab_set_btn.ButtonPressed = !(show_tp);
        }
    }

    public List<GDict> get_teleport_destinations()
    {
        if (((((_terrain_node == null) || !(is_instance_valid(_terrain_node)))) && IsInsideTree()))
        {
            _terrain_node = GetTree().GetFirstNodeInGroup("terrain");
            if (((_terrain_node == null) && (GetTree().CurrentScene != null)))
            {
                _terrain_node = GetTree().CurrentScene.GetNodeOrNull("TerrainScene");
            }
        }
        Vector2 dock_xz = new Vector2(670.0f, 2447.0f);
        if (((_terrain_node != null) && is_instance_valid(_terrain_node)))
        {
            Node v_node = _terrain_node.GetNodeOrNull("Village");
            if (((v_node != null) && v_node.HasMeta("dock_shore_xy")))
            {
                Variant meta_v = v_node.GetMeta("dock_shore_xy");
                if ((meta_v.VariantType == Variant.Type.Vector2))
                {
                    dock_xz = VVec2(meta_v);
                }
            }
        }
        Vector2 web_c = WorldLandmarks.SPIDER_FOREST_CENTER;
        if (((_terrain_node != null) && _terrain_node.HasMethod("get_webwood_center")))
        {
            web_c = VVec2(_terrain_node.Call("get_webwood_center"));
        }
        Vector3 skel_in = WorldLandmarks.skel_dungeon_vestibule_spawn;
        return new List<GDict> { new GDict { { "name", "Spawn Meadow" }, { "subtitle", "Surface Starting Glade" }, { "group", "Villages & Landmarks" }, { "xz", new Vector2(0.0f, 10.0f) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Forest Wildlife Glade" }, { "subtitle", "Roaming Deer, Stags, Foxes & Wild Horses" }, { "group", "Villages & Landmarks" }, { "xz", new Vector2(-62.0f, 54.0f) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Slimebrook Village Plaza" }, { "subtitle", "Walled Market Town" }, { "group", "Villages & Landmarks" }, { "xz", new Vector2(590.0f, 2200.0f) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Slimebrook Fishing Harbor" }, { "subtitle", "Southern Coastal Pier" }, { "group", "Villages & Landmarks" }, { "xz", dock_xz }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Crystal Cave Entrance" }, { "subtitle", "Glittering Sinkhole Rim" }, { "group", "Villages & Landmarks" }, { "xz", new Vector2(-16.0f, -28.0f) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Crystal Cave Interior" }, { "subtitle", "Subterranean River Cavern" }, { "group", "Villages & Landmarks" }, { "xz", new Vector2(CaveLayout.SPAWN.X, CaveLayout.SPAWN.Z) }, { "force_y", CaveLayout.SPAWN.Y }, { "underground", true } }, new GDict { { "name", "Alpine Hot Springs" }, { "subtitle", "Northern Geothermal Terrace" }, { "group", "Villages & Landmarks" }, { "xz", (WorldLandmarks.ALPINE_HOTSPRING_CENTER + new Vector2(0.0f, 12.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Amber Mesa Oasis" }, { "subtitle", "Western Sandstone Arches & Pool" }, { "group", "Villages & Landmarks" }, { "xz", (WorldLandmarks.MESA_OASIS_CENTER + new Vector2(0.0f, 13.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Shipwreck Cove & Tide Pools" }, { "subtitle", "Eastern Golden Coast" }, { "group", "Villages & Landmarks" }, { "xz", (WorldLandmarks.shipwreck_cove_xz + new Vector2(-8.0f, -8.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Howlcrest Wolf Territory" }, { "subtitle", "NE Granite Crag & Pine Grove" }, { "group", "Monster Territories & Dungeons" }, { "xz", (WorldLandmarks.WOLF_CRAG_CENTER + new Vector2(0.0f, 14.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Webwood Spider Forest" }, { "subtitle", "Haunted Canopy Silk Glade" }, { "group", "Monster Territories & Dungeons" }, { "xz", (web_c + new Vector2(0.0f, 18.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Sunken Swamp Ruins · Rat Territory" }, { "subtitle", "Eastern Bog Ruins & Burrow Mouth" }, { "group", "Monster Territories & Dungeons" }, { "xz", (WorldLandmarks.RAT_WARREN_MOUTH + new Vector2(0.0f, 22.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Skeleton Crypt Entrance" }, { "subtitle", "Barrow Ravine Cliff Portal" }, { "group", "Monster Territories & Dungeons" }, { "xz", (WorldLandmarks.SKEL_CAVE_MOUTH + new Vector2(0.0f, 14.0f)) }, { "force_y", NAN }, { "underground", false } }, new GDict { { "name", "Skeleton Catacombs Interior" }, { "subtitle", "Procedural Subterranean Vestibule" }, { "group", "Monster Territories & Dungeons" }, { "xz", new Vector2(skel_in.X, skel_in.Z) }, { "force_y", skel_in.Y }, { "underground", true } } };
    }

    public void teleport_to_destination(GDict dest)
    {
        if ((((slime == null) || !(is_instance_valid(slime))) || !(slime.HasMethod("teleport_to_world"))))
        {
            return;
        }
        Vector2 xz = DVec2(dest, "xz", Vector2.Zero);
        float fy = (float)(DFloat(dest, "force_y", NAN));
        bool ug = DBool(dest, "underground", false);
        slime.Call("teleport_to_world", xz, fy, ug);
        _set_menu_open(false);
        show_toast(Format("Teleported to %s", str(DStr(dest, "name", "Destination"))), new Color(0.56f, 0.96f, 1.0f), 2.8f);
    }

    public Button _make_menu_pill_button(string label_text)
    {
        Button btn = new Button();
        btn.Text = label_text;
        btn.FocusMode = Control.FocusModeEnum.None;
        btn.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        btn.MouseFilter = Control.MouseFilterEnum.Stop;
        btn.AddThemeFontSizeOverride("font_size", pill_font_size);
        btn.AddThemeColorOverride("font_color", new Color("eaf4fb"));
        btn.AddThemeColorOverride("font_hover_color", Colors.White);
        StyleBoxFlat sb = new StyleBoxFlat();
        sb.BgColor = new Color(0.11f, 0.22f, 0.34f, 0.78f);
        sb.BorderColor = new Color(0.45f, 0.78f, 0.98f, 0.55f);
        sb.SetBorderWidthAll(1);
        sb.SetCornerRadiusAll(pill_corner_radius);
        sb.ContentMarginLeft = 12.0f;
        sb.ContentMarginRight = 12.0f;
        sb.ContentMarginTop = 4.0f;
        sb.ContentMarginBottom = 4.0f;
        StyleBoxFlat sb_hov = (sb.Duplicate() as StyleBoxFlat);
        sb_hov.BgColor = new Color(0.18f, 0.36f, 0.54f, 0.92f);
        btn.AddThemeStyleboxOverride("normal", sb);
        btn.AddThemeStyleboxOverride("hover", sb_hov);
        btn.AddThemeStyleboxOverride("pressed", sb_hov);
        return btn;
    }

    public Button _make_panel_btn(string label_text, bool toggleable = false, bool _accent = false)
    {
        Button btn = new Button();
        btn.Text = label_text;
        btn.ToggleMode = toggleable;
        if (_accent && !toggleable) btn.ThemeTypeVariation = "NotebookPrimary";
        btn.FocusMode = Control.FocusModeEnum.All;
        btn.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        btn.AddThemeFontSizeOverride("font_size", 13);
        return btn;
    }

    public void _build_pause_menu_ui()
    {
        _menu_backdrop = new ColorRect();
        _menu_backdrop.Name = "PauseMenuBackdrop";
        _menu_backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _menu_backdrop.Color = new Color(0.0f, 0.0f, 0.0f, 0.45f);
        _menu_backdrop.MouseFilter = Control.MouseFilterEnum.Stop;
        _menu_backdrop.ZIndex = 40;
        _menu_backdrop.Visible = false;
        AddChild(_menu_backdrop);
        CenterContainer center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.MouseFilter = Control.MouseFilterEnum.Stop;
        _menu_backdrop.AddChild(center);
        PanelContainer card = new PanelContainer();
        card.Name = "MenuCard";
        if (_desktopSkyDial) SkyDialSkin.Panel(card, 17, 12);
        void FitFieldMenu()
        {
            card.CustomMinimumSize = new Vector2(Mathf.Clamp(Size.X - 26, 250, 940), Mathf.Clamp(Size.Y - 30, 220, 570));
            foreach (var g in _destinationGrids) g.Columns = Size.X < 710 ? 1 : 2;
        }
        Resized += FitFieldMenu;
        FitFieldMenu();
        center.AddChild(card);
        MarginContainer pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", 18);
        pad.AddThemeConstantOverride("margin_right", 18);
        pad.AddThemeConstantOverride("margin_top", 14);
        pad.AddThemeConstantOverride("margin_bottom", 14);
        card.AddChild(pad);
        VBoxContainer root_v = new VBoxContainer();
        root_v.AddThemeConstantOverride("separation", 10);
        pad.AddChild(root_v);
        HBoxContainer top_h = new HBoxContainer();
        top_h.AddThemeConstantOverride("separation", 10);
        root_v.AddChild(top_h);
        Label title = new Label();
        title.Text = "Field notebook";
        title.AddThemeFontOverride("font", GD.Load<Font>("res://assets/fonts/FredokaOne-Regular.ttf"));
        if (_desktopSkyDial) SkyDialSkin.Title(title, SkyDialSkin.Cream);
        title.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        title.AddThemeFontSizeOverride("font_size", 18);
        top_h.AddChild(title);
        _tab_tp_btn = _make_panel_btn("Teleport Map", true, true);
        _tab_tp_btn.ButtonPressed = true;
        _tab_tp_btn.Pressed += () => { _switch_menu_tab("teleport"); };
        top_h.AddChild(_tab_tp_btn);
        _tab_set_btn = _make_panel_btn("Settings", true, false);
        _tab_set_btn.Pressed += () => { _switch_menu_tab("settings"); };
        top_h.AddChild(_tab_set_btn);
        HSeparator sep = new HSeparator();
        root_v.AddChild(sep);
        ScrollContainer scroll = new ScrollContainer();
        scroll.SizeFlagsVertical = (Control.SizeFlags.ExpandFill);
        scroll.FollowFocus = true;
        root_v.AddChild(scroll);
        VBoxContainer pages_holder = new VBoxContainer();
        pages_holder.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        scroll.AddChild(pages_holder);
        VBoxContainer tp_v = new VBoxContainer();
        tp_v.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        tp_v.AddThemeConstantOverride("separation", 10);
        pages_holder.AddChild(tp_v);
        _tab_tp_page = tp_v;
        Label dev_hdr = new Label();
        dev_hdr.Text = "DEVELOPER MODE & FLIGHT";
        dev_hdr.AddThemeFontSizeOverride("font_size", 12);
        dev_hdr.AddThemeColorOverride("font_color", dev_color);
        tp_v.AddChild(dev_hdr);
        HBoxContainer dev_bar = new HBoxContainer();
        dev_bar.AddThemeConstantOverride("separation", 14);
        tp_v.AddChild(dev_bar);
        _dev_chk = new CheckButton();
        _dev_chk.Text = "Dev Mode (F4)";
        _dev_chk.Toggled += (bool on) => { if (((_syncing_menu_controls || (slime == null)) || !(is_instance_valid(slime)))) { return; } if (((slime.dev_mode != on) && slime.HasMethod("toggle_dev_mode"))) { slime.Call("toggle_dev_mode"); } _sync_menu_controls(); };
        dev_bar.AddChild(_dev_chk);
        _fly_chk = new CheckButton();
        _fly_chk.Text = "Fly (V)";
        _fly_chk.Toggled += (bool on) => { if (((_syncing_menu_controls || (slime == null)) || !(is_instance_valid(slime)))) { return; } if (((!(slime.dev_mode) && on) && slime.HasMethod("toggle_dev_mode"))) { slime.Call("toggle_dev_mode"); } if (((slime.dev_fly != on) && slime.HasMethod("toggle_dev_fly"))) { slime.Call("toggle_dev_fly"); } _sync_menu_controls(); };
        dev_bar.AddChild(_fly_chk);
        _noclip_chk = new CheckButton();
        _noclip_chk.Text = "Noclip (N)";
        _noclip_chk.Toggled += (bool on) => { if (((_syncing_menu_controls || (slime == null)) || !(is_instance_valid(slime)))) { return; } if (((!(slime.dev_mode) && on) && slime.HasMethod("toggle_dev_mode"))) { slime.Call("toggle_dev_mode"); } if (((slime.dev_noclip != on) && slime.HasMethod("toggle_dev_noclip"))) { slime.Call("toggle_dev_noclip"); } _sync_menu_controls(); };
        dev_bar.AddChild(_noclip_chk);
        Button spd_down_btn = _make_panel_btn("Speed -", false, false);
        spd_down_btn.Pressed += () => { if ((((slime != null) && is_instance_valid(slime)) && slime.HasMethod("adjust_dev_speed"))) { slime.Call("adjust_dev_speed", -1); _sync_menu_controls(); } };
        dev_bar.AddChild(spd_down_btn);
        Button spd_up_btn = _make_panel_btn("Speed +", false, false);
        spd_up_btn.Pressed += () => { if ((((slime != null) && is_instance_valid(slime)) && slime.HasMethod("adjust_dev_speed"))) { slime.Call("adjust_dev_speed", 1); _sync_menu_controls(); } };
        dev_bar.AddChild(spd_up_btn);
        _dev_panel_status_lbl = new Label();
        _dev_panel_status_lbl.Text = "DEV OFF · FLY ON (V) · NOCLIP ON (N) · SPEED 32 m/s";
        _dev_panel_status_lbl.AddThemeFontSizeOverride("font_size", 12);
        _dev_panel_status_lbl.AddThemeColorOverride("font_color", dev_color);
        tp_v.AddChild(_dev_panel_status_lbl);
        HSeparator dev_sep = new HSeparator();
        dev_sep.Modulate = new Color(0.45f, 0.76f, 0.96f, 0.28f);
        tp_v.AddChild(dev_sep);
        foreach (Variant _it1 in new GArray { "Villages & Landmarks", "Monster Territories & Dungeons" })
        {
            string grp_name = VStr(_it1);
            Label hdr = new Label();
            hdr.Text = grp_name.ToUpper();
            hdr.AddThemeFontSizeOverride("font_size", 12);
            hdr.AddThemeColorOverride("font_color", new Color("96c8ea"));
            tp_v.AddChild(hdr);
            GridContainer grid = new GridContainer();
            _destinationGrids.Add(grid);
            grid.Columns = Size.X < 710 ? 1 : 2;
            grid.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
            grid.AddThemeConstantOverride("h_separation", 10);
            grid.AddThemeConstantOverride("v_separation", 8);
            tp_v.AddChild(grid);
            foreach (GDict dest in get_teleport_destinations())
            {
                if ((str(DStr(dest, "group", "")) != grp_name))
                {
                    continue;
                }
                GDict d_snap = dest.Duplicate();
                Button b = _make_panel_btn(FormatArgs("%s\n%s", str(dest["name"]), str(dest["subtitle"])), false, false);
                b.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
                b.CustomMinimumSize = new Vector2(310.0f, 52.0f);
                b.Alignment = HorizontalAlignment.Left;
                b.Pressed += () => { teleport_to_destination(d_snap); };
                grid.AddChild(b);
            }
        }
        // Destinations come first; development tools remain available below them.
        foreach (Control tool in new Control[] { dev_hdr, dev_bar, _dev_panel_status_lbl, dev_sep })
            tp_v.MoveChild(tool, -1);
        VBoxContainer set_v = new VBoxContainer();
        set_v.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        set_v.AddThemeConstantOverride("separation", 7);
        set_v.Visible = false;
        pages_holder.AddChild(set_v);
        _tab_set_page = set_v;
        HBoxContainer q_row = new HBoxContainer();
        q_row.AddThemeConstantOverride("separation", 8);
        set_v.AddChild(q_row);
        Label q_lbl = new Label();
        q_lbl.Text = "Graphics Quality";
        q_lbl.CustomMinimumSize = new Vector2(150.0f, 0.0f);
        q_lbl.AddThemeColorOverride("font_color", new Color("dce8f5"));
        q_row.AddChild(q_lbl);
        _quality_btns.Clear();
        List<string> q_names = new List<string> { "Low", "Medium", "High", "Ultra" };
        for (int qi = 0; qi < 4; qi++)
        {
            int presetIndex = qi;
            string qname = q_names[qi];
            Button qb = _make_panel_btn(qname, true);
            qb.Pressed += () => { SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_quality_preset(presetIndex); } _sync_menu_controls(); };
            q_row.AddChild(qb);
            _quality_btns.Add(qb);
        }
        HBoxContainer t_row = new HBoxContainer();
        t_row.AddThemeConstantOverride("separation", 8);
        set_v.AddChild(t_row);
        Label t_lbl = new Label();
        t_lbl.Text = "Time of Day";
        t_lbl.CustomMinimumSize = new Vector2(150.0f, 0.0f);
        t_lbl.AddThemeColorOverride("font_color", new Color("dce8f5"));
        t_row.AddChild(t_lbl);
        _time_btns.Clear();
        foreach (Variant _it2 in new GArray { new GArray { "Dynamic", "dynamic" }, new GArray { "Dawn", "dawn" }, new GArray { "Day", "day" }, new GArray { "Dusk", "dusk" }, new GArray { "Night", "night" } })
        {
            GArray t_pair = VArr(_it2);
            string tm_key = str(t_pair[1]);
            Button tb = _make_panel_btn(str(t_pair[0]), true);
            tb.Pressed += () => { if (((((_time_weather == null) || !(is_instance_valid(_time_weather)))) && IsInsideTree())) { _time_weather = GetTree().GetFirstNodeInGroup("world_time_weather"); } if (((_time_weather != null) && _time_weather.HasMethod("set_time_mode"))) { _time_weather.Call("set_time_mode", tm_key); } _sync_menu_controls(); };
            t_row.AddChild(tb);
            _time_btns[tm_key] = tb;
        }
        HBoxContainer w_row = new HBoxContainer();
        w_row.AddThemeConstantOverride("separation", 8);
        set_v.AddChild(w_row);
        Label w_lbl = new Label();
        w_lbl.Text = "Weather";
        w_lbl.CustomMinimumSize = new Vector2(150.0f, 0.0f);
        w_lbl.AddThemeColorOverride("font_color", new Color("dce8f5"));
        w_row.AddChild(w_lbl);
        _weather_btns.Clear();
        List<string> w_names = new List<string> { "Clear", "Cloudy", "Light Rain", "Storm" };
        for (int wi = 0; wi < 4; wi++)
        {
            int weatherIndex = wi;
            string wn = w_names[wi];
            Button wb = _make_panel_btn(wn, true);
            wb.Pressed += () => { if (((((_time_weather == null) || !(is_instance_valid(_time_weather)))) && IsInsideTree())) { _time_weather = GetTree().GetFirstNodeInGroup("world_time_weather"); } if (((_time_weather != null) && _time_weather.HasMethod("set_weather_state"))) { _time_weather.Call("set_weather_state", weatherIndex, 999.0f); } _sync_menu_controls(); };
            w_row.AddChild(wb);
            _weather_btns[wi] = wb;
        }
        GArray m_pack = _make_slider_row(set_v, "Master Volume", 0.0f, 100.0f, 1.0f);
        _master_slider = VObj<HSlider>(m_pack[0]);
        _master_val_lbl = VObj<Label>(m_pack[1]);
        _master_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _master_val_lbl.Text = Format("%d%%", (int)(round(v))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("audio", "master_volume", v); } };
        GArray sfx_pack = _make_slider_row(set_v, "SFX Volume", 0.0f, 100.0f, 1.0f);
        _sfx_slider = VObj<HSlider>(sfx_pack[0]);
        _sfx_val_lbl = VObj<Label>(sfx_pack[1]);
        _sfx_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _sfx_val_lbl.Text = Format("%d%%", (int)(round(v))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("audio", "sfx_volume", v); } };
        GArray sens_pack = _make_slider_row(set_v, "Camera Sensitivity", 0.002f, 0.022f, 0.001f);
        _sens_slider = VObj<HSlider>(sens_pack[0]);
        _sens_val_lbl = VObj<Label>(sens_pack[1]);
        _sens_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _sens_val_lbl.Text = Format("%.3f", v); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("controls", "mouse_sensitivity", v); } Node cam_rig = ((((GetTree() != null) && (GetTree().CurrentScene != null))) ? GetTree().CurrentScene.GetNodeOrNull("CameraRig") : null); if (((cam_rig != null) && (cam_rig.Get("drag_sensitivity").VariantType != Variant.Type.Nil))) { cam_rig.Set("drag_sensitivity", v); } };
        HBoxContainer chk_row = new HBoxContainer();
        chk_row.AddThemeConstantOverride("separation", 18);
        set_v.AddChild(chk_row);
        _invert_y_chk = new CheckButton();
        _invert_y_chk.Text = "Invert Camera Y";
        _invert_y_chk.Toggled += (bool on) => { if (_syncing_menu_controls) { return; } SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("controls", "invert_y", on); } Node cam_rig = ((((GetTree() != null) && (GetTree().CurrentScene != null))) ? GetTree().CurrentScene.GetNodeOrNull("CameraRig") : null); if (((cam_rig != null) && (cam_rig.Get("invert_y").VariantType != Variant.Type.Nil))) { cam_rig.Set("invert_y", on); } };
        chk_row.AddChild(_invert_y_chk);
        HSeparator mob_sep = new HSeparator();
        set_v.AddChild(mob_sep);
        HBoxContainer mob_hdr_row = new HBoxContainer();
        mob_hdr_row.AddThemeConstantOverride("separation", 12);
        set_v.AddChild(mob_hdr_row);
        Label mob_hdr = new Label();
        mob_hdr.Text = "Mobile Controls Layout";
        mob_hdr.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        mob_hdr.AddThemeFontSizeOverride("font_size", 14);
        mob_hdr_row.AddChild(mob_hdr);
        Button mob_reset_btn = _make_panel_btn("Reset Mobile Layout", false, false);
        mob_reset_btn.Pressed += () => { SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "joystick_size", 1.0f); s.set_value("mobile", "joystick_x", 0.0f); s.set_value("mobile", "joystick_y", 0.0f); s.set_value("mobile", "buttons_size", 1.0f); s.set_value("mobile", "buttons_x", 0.0f); s.set_value("mobile", "buttons_y", 0.0f); } _sync_menu_controls(); _apply_mobile_controls_layout(); };
        mob_hdr_row.AddChild(mob_reset_btn);
        GridContainer mob_grid = new GridContainer();
        mob_grid.Columns = 2;
        mob_grid.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        mob_grid.AddThemeConstantOverride("h_separation", 24);
        mob_grid.AddThemeConstantOverride("v_separation", 8);
        set_v.AddChild(mob_grid);
        GArray jsz_pack = _make_slider_row(mob_grid, "Joystick Size", 0.50f, 1.80f, 0.05f);
        _joy_size_slider = VObj<HSlider>(jsz_pack[0]);
        _joy_size_val_lbl = VObj<Label>(jsz_pack[1]);
        _joy_size_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _joy_size_val_lbl.Text = Format("%.2fx", v); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "joystick_size", v); } _apply_mobile_controls_layout(); };
        GArray bsz_pack = _make_slider_row(mob_grid, "Buttons Size", 0.50f, 1.80f, 0.05f);
        _btn_size_slider = VObj<HSlider>(bsz_pack[0]);
        _btn_size_val_lbl = VObj<Label>(bsz_pack[1]);
        _btn_size_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _btn_size_val_lbl.Text = Format("%.2fx", v); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "buttons_size", v); } _apply_mobile_controls_layout(); };
        GArray jx_pack = _make_slider_row(mob_grid, "Joystick X Pos", 0.0f, 1.0f, 0.02f);
        _joy_x_slider = VObj<HSlider>(jx_pack[0]);
        _joy_x_val_lbl = VObj<Label>(jx_pack[1]);
        _joy_x_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _joy_x_val_lbl.Text = Format("%d%%", (int)(round((v * 100.0f)))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "joystick_x", v); } _apply_mobile_controls_layout(); };
        GArray bx_pack = _make_slider_row(mob_grid, "Buttons X Pos", 0.0f, 1.0f, 0.02f);
        _btn_x_slider = VObj<HSlider>(bx_pack[0]);
        _btn_x_val_lbl = VObj<Label>(bx_pack[1]);
        _btn_x_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _btn_x_val_lbl.Text = Format("%d%%", (int)(round((v * 100.0f)))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "buttons_x", v); } _apply_mobile_controls_layout(); };
        GArray jy_pack = _make_slider_row(mob_grid, "Joystick Y Pos", 0.0f, 1.0f, 0.02f);
        _joy_y_slider = VObj<HSlider>(jy_pack[0]);
        _joy_y_val_lbl = VObj<Label>(jy_pack[1]);
        _joy_y_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _joy_y_val_lbl.Text = Format("%d%%", (int)(round((v * 100.0f)))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "joystick_y", v); } _apply_mobile_controls_layout(); };
        GArray by_pack = _make_slider_row(mob_grid, "Buttons Y Pos", 0.0f, 1.0f, 0.02f);
        _btn_y_slider = VObj<HSlider>(by_pack[0]);
        _btn_y_val_lbl = VObj<Label>(by_pack[1]);
        _btn_y_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; if (_syncing_menu_controls) { return; } _btn_y_val_lbl.Text = Format("%d%%", (int)(round((v * 100.0f)))); SlimeSettings s = SlimeSettings.get_or_create(); if ((s != null)) { s.set_value("mobile", "buttons_y", v); } _apply_mobile_controls_layout(); };
        HSeparator foot_sep = new HSeparator();
        root_v.AddChild(foot_sep);
        HBoxContainer foot_h = new HBoxContainer();
        foot_h.Alignment = BoxContainer.AlignmentMode.End;
        foot_h.AddThemeConstantOverride("separation", 12);
        root_v.AddChild(foot_h);
        Button main_btn = _make_panel_btn("Return to Main Menu", false, false);
        main_btn.Pressed += () => { if (((GetTree() != null) && FileAccess.FileExists("res://main_menu/main_menu.tscn"))) { GetTree().ChangeSceneToFile("res://main_menu/main_menu.tscn"); } };
        foot_h.AddChild(main_btn);
        Button resume_btn = _make_panel_btn("Resume Game", false, true);
        resume_btn.Pressed += () => { close_menu(); };
        foot_h.AddChild(resume_btn);
    }

    public GArray _make_slider_row(Control parent, string label_text, float min_v, float max_v, float step_v)
    {
        HBoxContainer row = new HBoxContainer();
        row.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        row.AddThemeConstantOverride("separation", 10);
        parent.AddChild(row);
        Label lbl = new Label();
        lbl.Text = label_text;
        lbl.CustomMinimumSize = new Vector2(140.0f, 0.0f);
        row.AddChild(lbl);
        HSlider sl = new HSlider();
        sl.MinValue = min_v;
        sl.MaxValue = max_v;
        sl.Step = step_v;
        sl.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
        row.AddChild(sl);
        Label val_l = new Label();
        val_l.CustomMinimumSize = new Vector2(56.0f, 0.0f);
        val_l.HorizontalAlignment = HorizontalAlignment.Right;
        val_l.AddThemeColorOverride("font_color", new Color("a6e4ff"));
        row.AddChild(val_l);
        return new GArray { sl, val_l };
    }

    public void _sync_menu_controls()
    {
        _syncing_menu_controls = true;
        SlimeSettings s = SlimeSettings.get_or_create();
        int q_cur = ((s != null) ? VInt(s.get_value("graphics", "quality_preset", 0)) : 0);
        for (int qi = 0; qi < _quality_btns.Count; qi++)
        {
            _quality_btns[qi].ButtonPressed = ((qi == q_cur));
        }
        if (((((_time_weather == null) || !(is_instance_valid(_time_weather)))) && IsInsideTree()))
        {
            _time_weather = GetTree().GetFirstNodeInGroup("world_time_weather");
        }
        string tm_cur = ((_time_weather != null) ? str(_time_weather.Get("time_mode")) : "dynamic");
        foreach (Variant k in new GArray(_time_btns.Keys))
        {
            (VObj<Button>(_time_btns[k])).ButtonPressed = ((str(k) == tm_cur));
        }
        int w_cur = ((_time_weather != null) ? VInt(_time_weather.Get("weather_state")) : 0);
        foreach (Variant k in new GArray(_weather_btns.Keys))
        {
            (VObj<Button>(_weather_btns[k])).ButtonPressed = ((VInt(k) == w_cur));
        }
        if ((s != null))
        {
            float mv = VFloat(s.get_value("audio", "master_volume", 85.0f));
            if ((_master_slider != null))
            {
                _master_slider.Value = mv;
                _master_val_lbl.Text = Format("%d%%", (int)(round(mv)));
            }
            float sv = VFloat(s.get_value("audio", "sfx_volume", 85.0f));
            if ((_sfx_slider != null))
            {
                _sfx_slider.Value = sv;
                _sfx_val_lbl.Text = Format("%d%%", (int)(round(sv)));
            }
            float sens = VFloat(s.get_value("controls", "mouse_sensitivity", 0.007f));
            if ((_sens_slider != null))
            {
                _sens_slider.Value = sens;
                _sens_val_lbl.Text = Format("%.3f", sens);
            }
            if ((_invert_y_chk != null))
            {
                _invert_y_chk.ButtonPressed = VBool(s.get_value("controls", "invert_y", false));
            }
            float j_sz = VFloat(s.get_value("mobile", "joystick_size", 1.0f));
            if ((_joy_size_slider != null))
            {
                _joy_size_slider.Value = j_sz;
                _joy_size_val_lbl.Text = Format("%.2fx", j_sz);
            }
            float j_x = VFloat(s.get_value("mobile", "joystick_x", 0.0f));
            if ((_joy_x_slider != null))
            {
                _joy_x_slider.Value = j_x;
                _joy_x_val_lbl.Text = Format("%d%%", (int)(round((j_x * 100.0f))));
            }
            float j_y = VFloat(s.get_value("mobile", "joystick_y", 0.0f));
            if ((_joy_y_slider != null))
            {
                _joy_y_slider.Value = j_y;
                _joy_y_val_lbl.Text = Format("%d%%", (int)(round((j_y * 100.0f))));
            }
            float b_sz = VFloat(s.get_value("mobile", "buttons_size", 1.0f));
            if ((_btn_size_slider != null))
            {
                _btn_size_slider.Value = b_sz;
                _btn_size_val_lbl.Text = Format("%.2fx", b_sz);
            }
            float b_x = VFloat(s.get_value("mobile", "buttons_x", 0.0f));
            if ((_btn_x_slider != null))
            {
                _btn_x_slider.Value = b_x;
                _btn_x_val_lbl.Text = Format("%d%%", (int)(round((b_x * 100.0f))));
            }
            float b_y = VFloat(s.get_value("mobile", "buttons_y", 0.0f));
            if ((_btn_y_slider != null))
            {
                _btn_y_slider.Value = b_y;
                _btn_y_val_lbl.Text = Format("%d%%", (int)(round((b_y * 100.0f))));
            }
        }
        if (((slime != null) && is_instance_valid(slime)))
        {
            if ((_dev_chk != null))
            {
                _dev_chk.ButtonPressed = slime.dev_mode;
            }
            if ((_fly_chk != null))
            {
                _fly_chk.ButtonPressed = slime.dev_fly;
            }
            if ((_noclip_chk != null))
            {
                _noclip_chk.ButtonPressed = slime.dev_noclip;
            }
            if ((_dev_panel_status_lbl != null))
            {
                _dev_panel_status_lbl.Text = FormatArgs("DEV %s · FLY %s (V) · NOCLIP %s (N) · SPEED %.0f m/s ([ / ] or Alt+Wheel · Shift ×2.5 · F4 toggle)", (slime.dev_mode ? "ON" : "OFF"), (slime.dev_fly ? "ON" : "OFF"), (slime.dev_noclip ? "ON" : "OFF"), slime.dev_speed);
            }
        }
        _syncing_menu_controls = false;
    }

    public void _build_mobile_and_settings_hud()
    {
        _settings_btn = _desktopSkyDial
            ? new Button { FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand }
            : _make_icon_circle_button(42.0f, (int)_VectorIcon.Kind.GEAR);
        _settings_btn.Name = "SettingsIconButton";
        _settings_btn.TooltipText = "Settings (Esc)";
        _settings_btn.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _settings_btn.OffsetLeft = -56.0f;
        _settings_btn.OffsetTop = 12.0f;
        _settings_btn.OffsetRight = -14.0f;
        _settings_btn.OffsetBottom = 54.0f;
        _settings_btn.Pressed += () => { if ((((slime != null) && is_instance_valid(slime)) && slime.is_dead)) { return; } _set_menu_open(!(_menu_open), "settings"); };
        AddChild(_settings_btn);
        if (_desktopSkyDial)
        {
            SkyDialSkin.Gear(_settings_btn);
            LayoutSkyDial();
            return;
        }
        _mobile_controls_root = new Control();
        _mobile_controls_root.Name = "MobileControls";
        _mobile_controls_root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _mobile_controls_root.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_mobile_controls_root);
        _joystick = new VirtualJoystick();
        _joystick.Name = "VirtualJoystick";
        _joystick.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        _joystick.OffsetLeft = 26.0f;
        _joystick.OffsetTop = -170.0f;
        _joystick.OffsetRight = 170.0f;
        _joystick.OffsetBottom = -26.0f;
        _mobile_controls_root.AddChild(_joystick);
        _jump_btn = _make_icon_circle_button(68.0f, (int)_VectorIcon.Kind.JUMP);
        _jump_btn.Name = "MobileJumpButton";
        _jump_btn.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        _jump_btn.OffsetLeft = -94.0f;
        _jump_btn.OffsetTop = -94.0f;
        _jump_btn.OffsetRight = -26.0f;
        _jump_btn.OffsetBottom = -26.0f;
        _jump_btn.ButtonDown += () => { if (((slime != null) && is_instance_valid(slime))) { slime.virtual_jump_pressed = true; } };
        _jump_btn.ButtonUp += () => { if (((slime != null) && is_instance_valid(slime))) { slime.virtual_jump_pressed = false; } };
        _mobile_controls_root.AddChild(_jump_btn);
        _run_btn = _make_icon_circle_button(54.0f, (int)_VectorIcon.Kind.RUN);
        _run_btn.Name = "MobileRunButton";
        _run_btn.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        _run_btn.OffsetLeft = -164.0f;
        _run_btn.OffsetTop = -80.0f;
        _run_btn.OffsetRight = -110.0f;
        _run_btn.OffsetBottom = -26.0f;
        _run_btn.ButtonDown += () => { if (((slime != null) && is_instance_valid(slime))) { slime.virtual_run_pressed = true; } };
        _run_btn.ButtonUp += () => { if (((slime != null) && is_instance_valid(slime))) { slime.virtual_run_pressed = false; } };
        _mobile_controls_root.AddChild(_run_btn);
        _apply_mobile_controls_layout();
    }

    public void _apply_mobile_controls_layout()
    {
        SlimeSettings s = SlimeSettings.get_or_create();
        float j_sz = clampf(((s != null) ? VFloat(s.get_value("mobile", "joystick_size", 1.0f)) : 1.0f), 0.5f, 1.8f);
        float j_x = clampf(((s != null) ? VFloat(s.get_value("mobile", "joystick_x", 0.0f)) : 0.0f), 0.0f, 1.0f);
        float j_y = clampf(((s != null) ? VFloat(s.get_value("mobile", "joystick_y", 0.0f)) : 0.0f), 0.0f, 1.0f);
        float b_sz = clampf(((s != null) ? VFloat(s.get_value("mobile", "buttons_size", 1.0f)) : 1.0f), 0.5f, 1.8f);
        float b_x = clampf(((s != null) ? VFloat(s.get_value("mobile", "buttons_x", 0.0f)) : 0.0f), 0.0f, 1.0f);
        float b_y = clampf(((s != null) ? VFloat(s.get_value("mobile", "buttons_y", 0.0f)) : 0.0f), 0.0f, 1.0f);
        if ((_joystick != null))
        {
            float j_diam = (144.0f * j_sz);
            float j_left = lerpf(26.0f, 320.0f, j_x);
            float j_bot = lerpf(26.0f, 260.0f, j_y);
            _joystick.OffsetLeft = j_left;
            _joystick.OffsetRight = (j_left + j_diam);
            _joystick.OffsetBottom = -j_bot;
            _joystick.OffsetTop = -((j_bot + j_diam));
            _joystick.QueueRedraw();
        }
        float b_right = lerpf(26.0f, 320.0f, b_x);
        float b_bot = lerpf(26.0f, 260.0f, b_y);
        float jump_d = (68.0f * b_sz);
        float run_d = (54.0f * b_sz);
        float gap = (16.0f * b_sz);
        if ((_jump_btn != null))
        {
            _jump_btn.CustomMinimumSize = new Vector2(jump_d, jump_d);
            _jump_btn.OffsetRight = -b_right;
            _jump_btn.OffsetLeft = -((b_right + jump_d));
            _jump_btn.OffsetBottom = -b_bot;
            _jump_btn.OffsetTop = -((b_bot + jump_d));
            _update_circle_button_radius(_jump_btn, jump_d);
        }
        if ((_run_btn != null))
        {
            _run_btn.CustomMinimumSize = new Vector2(run_d, run_d);
            float run_right = ((b_right + jump_d) + gap);
            _run_btn.OffsetRight = -run_right;
            _run_btn.OffsetLeft = -((run_right + run_d));
            _run_btn.OffsetBottom = -b_bot;
            _run_btn.OffsetTop = -((b_bot + run_d));
            _update_circle_button_radius(_run_btn, run_d);
        }
    }

    public void _update_circle_button_radius(Button btn, float diameter)
    {
        foreach (Variant _it3 in new GArray { "normal", "hover", "pressed" })
        {
            string st_name = VStr(_it3);
            StyleBoxFlat sb = (btn.GetThemeStylebox(st_name) as StyleBoxFlat);
            if ((sb != null))
            {
                sb.SetCornerRadiusAll(VInt(ceilf(diameter)));
            }
        }
        foreach (Node ch in btn.GetChildren())
        {
            if ((ch is Control))
            {
                ((((Control)ch) as Control)).QueueRedraw();
            }
        }
    }

    public Button _make_icon_circle_button(float diameter, int icon_kind)
    {
        Button btn = new Button();
        btn.FocusMode = Control.FocusModeEnum.None;
        btn.MouseFilter = Control.MouseFilterEnum.Stop;
        btn.CustomMinimumSize = new Vector2(diameter, diameter);
        StyleBoxFlat make_style(Color bg, Color border)
        {
            StyleBoxFlat sb = new StyleBoxFlat();
            sb.BgColor = bg;
            sb.BorderColor = border;
            sb.SetBorderWidthAll(2);
            sb.SetCornerRadiusAll((int)(diameter));
            return sb;
        }
        btn.AddThemeStyleboxOverride("normal", make_style(new Color(0.06f, 0.12f, 0.19f, 0.46f), new Color(0.75f, 0.90f, 1.0f, 0.36f)));
        btn.AddThemeStyleboxOverride("hover", make_style(new Color(0.10f, 0.20f, 0.30f, 0.62f), new Color(0.82f, 0.94f, 1.0f, 0.60f)));
        btn.AddThemeStyleboxOverride("pressed", make_style(new Color(0.16f, 0.34f, 0.48f, 0.78f), new Color(0.62f, 0.96f, 1.0f, 0.88f)));
        _VectorIcon ico = new _VectorIcon();
        ico.kind = icon_kind;
        ico.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ico.MouseFilter = Control.MouseFilterEnum.Ignore;
        btn.AddChild(ico);
        return btn;
    }

    public partial class _VectorIcon : Control
    {
        public enum Kind
        {
            GEAR,
            JUMP,
            RUN,
        }
        public int kind = (int)(Kind.GEAR);

        public override void _Draw()
        {
            Vector2 c = (Size * 0.5f);
            float r = (minf(Size.X, Size.Y) * 0.5f);
            Color col = new Color(0.92f, 0.97f, 1.0f, 0.92f);
            if ((kind == (int)Kind.GEAR))
            {
                float outer_r = (r * 0.52f);
                float inner_r = (r * 0.35f);
                float hole_r = (r * 0.17f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = (((float)(i) * TAU) / 8.0f);
                    Vector2 dir = new Vector2(cos(ang), sin(ang));
                    DrawLine((c + (dir * ((inner_r * 0.9f)))), (c + (dir * outer_r)), col, maxf(2.2f, (r * 0.13f)), true);
                }
                DrawArc(c, inner_r, 0.0f, TAU, 24, col, maxf(2.2f, (r * 0.12f)), true);
                DrawArc(c, hole_r, 0.0f, TAU, 16, col, maxf(1.6f, (r * 0.09f)), true);
            }
            else if ((kind == (int)Kind.JUMP))
            {
                float w = (r * 0.34f);
                float h = (r * 0.34f);
                DrawLine((c + new Vector2(0.0f, h)), (c + new Vector2(0.0f, (-h * 0.85f))), col, maxf(2.8f, (r * 0.11f)), true);
                DrawLine((c + new Vector2(-w, (-h * 0.05f))), (c + new Vector2(0.0f, (-h * 0.90f))), col, maxf(2.8f, (r * 0.11f)), true);
                DrawLine((c + new Vector2(w, (-h * 0.05f))), (c + new Vector2(0.0f, (-h * 0.90f))), col, maxf(2.8f, (r * 0.11f)), true);
            }
            else if ((kind == (int)Kind.RUN))
            {
                float dx = (r * 0.18f);
                float h = (r * 0.30f);
                foreach (Variant ox in new GArray { (-dx * 0.9f), (dx * 0.7f) })
                {
                    DrawLine((c + new Vector2((VFloat(ox) - (dx * 0.7f)), -h)), (c + new Vector2((VFloat(ox) + (dx * 0.5f)), 0.0f)), col, maxf(2.6f, (r * 0.10f)), true);
                    DrawLine((c + new Vector2((VFloat(ox) + (dx * 0.5f)), 0.0f)), (c + new Vector2((VFloat(ox) - (dx * 0.7f)), h)), col, maxf(2.6f, (r * 0.10f)), true);
                }
            }
        }
    }


    public partial class VirtualJoystick : Control
    {
        public Vector2 output_vec = Vector2.Zero;
        public float deadzone = 0.12f;
        public int _touch_idx = -1;
        public bool _mouse_active = false;
        public Vector2 _knob_offset = Vector2.Zero;

        public VirtualJoystick()
        {
            MouseFilter = Control.MouseFilterEnum.Stop;
        }

        public void reset()
        {
            if ((((_touch_idx != -1) || _mouse_active) || (output_vec != Vector2.Zero)))
            {
                _touch_idx = -1;
                _mouse_active = false;
                _knob_offset = Vector2.Zero;
                output_vec = Vector2.Zero;
                QueueRedraw();
            }
        }

        public void _update_stick(Vector2 local_pos)
        {
            Vector2 center = (Size * 0.5f);
            float max_r = maxf(((minf(Size.X, Size.Y) * 0.5f) - 24.0f), 16.0f);
            Vector2 delta = (local_pos - center);
            float dist = delta.Length();
            if ((dist > max_r))
            {
                delta = (delta * ((max_r / dist)));
            }
            _knob_offset = delta;
            Vector2 norm = (delta / max_r);
            float mag = norm.Length();
            if ((mag < deadzone))
            {
                output_vec = Vector2.Zero;
            }
            else
            {
                float scaled = (((mag - deadzone)) / ((1.0f - deadzone)));
                Vector2 dir = (norm / mag);
                output_vec = new Vector2((dir.X * scaled), (-dir.Y * scaled));
            }
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent @event)
        {
            if ((@event is InputEventScreenTouch))
            {
                InputEventScreenTouch st = (((InputEventScreenTouch)@event) as InputEventScreenTouch);
                if ((st.IsPressed() && (_touch_idx == -1)))
                {
                    _touch_idx = st.Index;
                    _update_stick(st.Position);
                    AcceptEvent();
                }
                else if ((!(st.IsPressed()) && (st.Index == _touch_idx)))
                {
                    reset();
                    AcceptEvent();
                }
            }
            else if ((@event is InputEventScreenDrag))
            {
                InputEventScreenDrag sd = (((InputEventScreenDrag)@event) as InputEventScreenDrag);
                if ((sd.Index == _touch_idx))
                {
                    _update_stick(sd.Position);
                    AcceptEvent();
                }
            }
            else if ((@event is InputEventMouseButton))
            {
                InputEventMouseButton mb = (((InputEventMouseButton)@event) as InputEventMouseButton);
                if ((mb.ButtonIndex == MouseButton.Left))
                {
                    if (mb.IsPressed())
                    {
                        _mouse_active = true;
                        _update_stick(mb.Position);
                        AcceptEvent();
                    }
                    else if (_mouse_active)
                    {
                        reset();
                        AcceptEvent();
                    }
                }
            }
            else if (((@event is InputEventMouseMotion) && _mouse_active))
            {
                _update_stick(((((InputEventMouseMotion)@event) as InputEventMouseMotion)).Position);
                AcceptEvent();
            }
        }

        public override void _Draw()
        {
            Vector2 c = (Size * 0.5f);
            float base_r = ((minf(Size.X, Size.Y) * 0.5f) - 4.0f);
            float knob_r = maxf((base_r * 0.36f), 18.0f);
            DrawCircle(c, base_r, new Color(0.06f, 0.12f, 0.19f, 0.42f));
            DrawArc(c, base_r, 0.0f, TAU, 48, new Color(0.75f, 0.90f, 1.0f, 0.34f), 2.0f, true);
            DrawArc(c, (base_r * 0.52f), 0.0f, TAU, 32, new Color(0.75f, 0.90f, 1.0f, 0.14f), 1.5f, true);
            Vector2 kc = (c + _knob_offset);
            DrawCircle(kc, knob_r, new Color(0.84f, 0.95f, 1.0f, 0.72f));
            DrawArc(kc, knob_r, 0.0f, TAU, 32, new Color(1.0f, 1.0f, 1.0f, 0.88f), 2.0f, true);
        }
    }

}
