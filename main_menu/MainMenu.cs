using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class MainMenu : Control
{
    [Export(PropertyHint.File, "*.tscn")]
    public string game_scene_path = "res://scenes/main.tscn";
    public enum ActiveSheet
    {
        NONE,
        GUIDE,
        SETTINGS,
        CREDITS,
    }
    public ActiveSheet _active_sheet = ActiveSheet.NONE;
    public SlimeSettings _settings = null;
    [ExportGroup("Loading Screen")]
    [Export]
    public Control loading_overlay;
    [Export]
    public ProgressBar loading_bar;
    [Export]
    public Label loading_status_lbl;
    [Export]
    public float min_loading_duration = 0.3f;
    [ExportGroup("Navigation Buttons")]
    [Export]
    public Button play_btn;
    [Export]
    public Button guide_btn;
    [Export]
    public Button settings_btn;
    [Export]
    public Button credits_btn;
    [Export]
    public Button quit_btn;
    [ExportGroup("Sheet Cards")]
    [Export]
    public Control sheet_holder;
    [Export]
    public PanelContainer guide_card;
    [Export]
    public PanelContainer settings_card;
    [Export]
    public PanelContainer credits_card;
    [ExportGroup("Guide References")]
    [Export]
    public HBoxContainer guide_tab_bar;
    [Export]
    public MarginContainer guide_pages_container;
    [Export]
    public GridContainer controls_binding_grid;
    [Export]
    public HSlider gate_width_slider;
    [Export]
    public Label gate_width_val_lbl;
    [Export]
    public Label gate_status_lbl;
    [ExportGroup("Settings References")]
    [Export]
    public GridContainer settings_tab_bar;
    [Export]
    public VBoxContainer settings_pages_container;
    [Export]
    public Button settings_reset_btn;
    [ExportSubgroup("Display Settings")]
    [Export]
    public OptionButton win_mode_opt;
    [Export]
    public OptionButton res_opt;
    [Export]
    public CheckButton vsync_chk;
    [Export]
    public OptionButton fps_opt;
    [Export]
    public HSlider ui_scale_slider;
    [Export]
    public Label ui_scale_val;
    [ExportSubgroup("Graphics Settings")]
    [Export]
    public OptionButton preset_opt;
    [Export]
    public OptionButton msaa_opt;
    [Export]
    public OptionButton shadow_opt;
    [Export]
    public HSlider grass_slider;
    [Export]
    public Label grass_val;
    [Export]
    public HSlider jiggle_slider;
    [Export]
    public Label jiggle_val;
    [ExportSubgroup("Audio Settings")]
    [Export]
    public HSlider master_vol_slider;
    [Export]
    public Label master_vol_val;
    [Export]
    public HSlider music_vol_slider;
    [Export]
    public Label music_vol_val;
    [Export]
    public HSlider sfx_vol_slider;
    [Export]
    public Label sfx_vol_val;
    [Export]
    public HSlider ui_vol_slider;
    [Export]
    public Label ui_vol_val;
    [Export]
    public CheckButton mute_unfocused_chk;
    [ExportSubgroup("Controls Settings")]
    [Export]
    public HSlider sens_slider;
    [Export]
    public Label sens_val;
    [Export]
    public HSlider zoom_slider;
    [Export]
    public Label zoom_val;
    [Export]
    public CheckButton invert_y_chk;
    [Export]
    public VBoxContainer rebind_container;
    [ExportSubgroup("Accessibility Settings")]
    [Export]
    public CheckButton reduce_motion_chk;
    [Export]
    public CheckButton high_contrast_chk;
    [Export]
    public HSlider text_scale_slider;
    [Export]
    public Label text_scale_val;
    [ExportSubgroup("Gameplay Settings")]
    [Export]
    public CheckButton night_mode_chk;
    [Export]
    public CheckButton hud_hints_chk;
    [ExportGroup("Quit Modal")]
    [Export]
    public ColorRect quit_modal_bg;
    [Export]
    public Button quit_stay_btn;
    [Export]
    public Button quit_confirm_btn;
    public List<Button> _guide_tab_btns = new List<Button>();
    public List<Control> _guide_tab_pages = new List<Control>();
    public List<Button> _settings_tab_btns = new List<Button>();
    public List<Control> _settings_tab_pages = new List<Control>();
    public int _active_settings_tab = 0;
    public GDict _rebind_buttons = new GDict();
    public string _awaiting_rebind_action = "";
    public float _night_target = 0.0f;
    public HSlider _gate_width_slider
    {
        get
        {
            return gate_width_slider;
        }
    }
    public Label _gate_width_val_lbl
    {
        get
        {
            return gate_width_val_lbl;
        }
    }
    public bool _is_loading = false;
    public float _loading_elapsed = 0.0f;
    public float _display_progress = 0.0f;

    public override void _Ready()
    {
        _settings = SlimeSettings.get_or_create();
        SetAnchorsPreset(Control.LayoutPreset.FullRect);
        if ((loading_overlay != null))
        {
            loading_overlay.Visible = false;
        }
        SetProcess(false);
        _setup_exported_nodes();
        if (SkyDialSkin.Desktop) ApplySkyDialMenu();
        _sync_from_settings();
        Resized += FitNotebook;
        FitNotebook();
        if ((play_btn != null))
        {
            play_btn.GrabFocus();
        }
        if ((_settings != null))
        {
            _settings.Connect("settings_changed", new Callable(this, "_on_external_setting_changed"));
            _settings.Connect("keybindings_changed", Callable.From(_refresh_keybind_ui));
        }
    }

    private void ApplySkyDialMenu()
    {
        Theme = SkyDialSkin.DesktopTheme();
        var navy = GetNode<Control>("MainMargin/MainLayout/LeftMenu");
        navy.Theme = Theme;
        GetNode<ColorRect>("Background").Color = new Color("efe8d3");
        SkyDialSkin.Title(navy.GetNode<Label>("Lockup/GameTitle"), new Color("244139"));
        SkyDialSkin.Title(navy.GetNode<Label>("Lockup/SlimeTitle"), new Color("22556a"));
        play_btn.ThemeTypeVariation = "NotebookPrimary";
        credits_btn.ThemeTypeVariation = "";
        quit_btn.ThemeTypeVariation = "";
        foreach (var sheet in new[] { guide_card, settings_card, credits_card })
        {
            SkyDialSkin.Panel(sheet, 17, 12);
            SkyDialSkin.Title(sheet?.GetNodeOrNull<Label>("VBox/Header/Title"), SkyDialSkin.Cream);
        }
        PrepareDesktopSettings();
        var quitCard = GetNodeOrNull<PanelContainer>("QuitModalOverlay/Center/Card");
        SkyDialSkin.Panel(quitCard, 17, 12);
        SkyDialSkin.Title(quitCard?.GetNodeOrNull<Label>("VBox/Title"), SkyDialSkin.Cream);
        if (quit_stay_btn != null) quit_stay_btn.ThemeTypeVariation = "NotebookPrimary";

        if (loading_overlay != null)
        {
            loading_overlay.GetNode<ColorRect>("Bg").Color = new Color("152b32");
            SkyDialSkin.Title(loading_status_lbl, SkyDialSkin.Cream);
            if (loading_status_lbl != null) loading_status_lbl.AddThemeFontSizeOverride("font_size", 18);
            var loadingPaper = new Panel { Name = "SkyDialLoadPaper", MouseFilter = MouseFilterEnum.Ignore };
            loading_overlay.AddChild(loadingPaper);
            loading_overlay.MoveChild(loadingPaper, 1);
            loadingPaper.SetAnchorsPreset(LayoutPreset.Center);
            loadingPaper.OffsetLeft = -190;
            loadingPaper.OffsetRight = 190;
            loadingPaper.OffsetTop = -64;
            loadingPaper.OffsetBottom = 64;
            loadingPaper.AddThemeStyleboxOverride("panel", SkyDialSkin.Paint("notebook", Colors.White));
        }
        CreateDesktopLoadControls();
    }

    // Only the desktop labels changed here; setting indices and persisted values are untouched.
    private static string DisplayMultiplier(string text) => SkyDialSkin.Desktop
        ? text.Replace("\u00C3\u2014", "\u00D7", StringComparison.Ordinal)
        : text;

    public void _setup_exported_nodes()
    {
        if (((play_btn != null) && !(play_btn.IsConnected("pressed", new Callable(this, "_on_play_pressed")))))
        {
            play_btn.Pressed += _on_play_pressed;
        }
        if (((guide_btn != null) && !(guide_btn.IsConnected("pressed", new Callable(this, "_on_guide_btn_pressed")))))
        {
            guide_btn.Pressed += _on_guide_btn_pressed;
        }
        if (((settings_btn != null) && !(settings_btn.IsConnected("pressed", new Callable(this, "_on_settings_btn_pressed")))))
        {
            settings_btn.Pressed += _on_settings_btn_pressed;
        }
        if (((credits_btn != null) && !(credits_btn.IsConnected("pressed", new Callable(this, "_on_credits_btn_pressed")))))
        {
            credits_btn.Pressed += _on_credits_btn_pressed;
        }
        if (((quit_btn != null) && !(quit_btn.IsConnected("pressed", new Callable(this, "_open_quit_modal")))))
        {
            quit_btn.Visible = !(OS.HasFeature("web"));
            quit_btn.Pressed += _open_quit_modal;
        }
        if ((guide_card != null))
        {
            Button close_btn = (guide_card.FindChild("CloseGuideButton", true, false) as Button);
            if (((close_btn != null) && !(close_btn.IsConnected("pressed", new Callable(this, "_close_sheet")))))
            {
                close_btn.Pressed += _close_sheet;
            }
        }
        if ((settings_card != null))
        {
            Button close_btn = (settings_card.FindChild("CloseSettingsButton", true, false) as Button);
            if (((close_btn != null) && !(close_btn.IsConnected("pressed", new Callable(this, "_close_sheet")))))
            {
                close_btn.Pressed += _close_sheet;
            }
        }
        if ((credits_card != null))
        {
            Button close_btn = (credits_card.FindChild("CloseCreditsButton", true, false) as Button);
            if (((close_btn != null) && !(close_btn.IsConnected("pressed", new Callable(this, "_close_sheet")))))
            {
                close_btn.Pressed += _close_sheet;
            }
        }
        _guide_tab_btns.Clear();
        if ((guide_tab_bar != null))
        {
            foreach (Node c in guide_tab_bar.GetChildren())
            {
                if ((c is Button))
                {
                    int idx = _guide_tab_btns.Count;
                    ((Button)c).Pressed += () => _select_guide_tab(idx);
                    _guide_tab_btns.Add(((Button)c));
                }
            }
        }
        _guide_tab_pages.Clear();
        if ((guide_pages_container != null))
        {
            foreach (Node c in guide_pages_container.GetChildren())
            {
                if ((c is Control))
                {
                    _guide_tab_pages.Add(((Control)c));
                }
            }
        }
        _populate_guide_controls_grid();
        if ((gate_width_slider != null))
        {
            gate_width_slider.ValueChanged += (double _v) => _on_gate_width_slider_changed((float)_v);
        }
        _settings_tab_btns.Clear();
        if ((settings_tab_bar != null))
        {
            foreach (Node c in settings_tab_bar.GetChildren())
            {
                if ((c is Button))
                {
                    int idx = _settings_tab_btns.Count;
                    ((Button)c).Pressed += () => _select_settings_tab(idx);
                    _settings_tab_btns.Add(((Button)c));
                }
            }
        }
        _settings_tab_pages.Clear();
        if ((settings_pages_container != null))
        {
            foreach (Node c in settings_pages_container.GetChildren())
            {
                if ((c is Control))
                {
                    _settings_tab_pages.Add(((Control)c));
                }
            }
        }
        if ((settings_reset_btn != null))
        {
            settings_reset_btn.Pressed += _reset_current_settings_tab;
        }
        _setup_settings_controls();
        if (((quit_stay_btn != null) && !(quit_stay_btn.IsConnected("pressed", new Callable(this, "_close_quit_modal")))))
        {
            quit_stay_btn.Pressed += _close_quit_modal;
        }
        if (((quit_confirm_btn != null) && !(quit_confirm_btn.IsConnected("pressed", new Callable(this, "_on_quit_confirm_pressed")))))
        {
            quit_confirm_btn.Pressed += _on_quit_confirm_pressed;
        }
        _select_guide_tab(0, false);
        _select_settings_tab(0, false);
    }

    public void _setup_settings_controls()
    {
        if ((win_mode_opt != null))
        {
            win_mode_opt.Clear();
            foreach (Variant m in new GArray { "Windowed", "Fullscreen", "Borderless Fullscreen" })
            {
                win_mode_opt.AddItem(VStr(m));
            }
            win_mode_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; _settings.set_value("display", "window_mode", idx); };
        }
        if ((res_opt != null))
        {
            res_opt.Clear();
            foreach (Variant r in new GArray { "1280 Ã— 720", "1600 Ã— 900", "1920 Ã— 1080", "2560 Ã— 1440" })
            {
                res_opt.AddItem(DisplayMultiplier(VStr(r)));
            }
            res_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; _settings.set_value("display", "resolution_index", idx); };
        }
        if ((vsync_chk != null))
        {
            vsync_chk.Toggled += (bool pressed) => { _settings.set_value("display", "vsync", pressed); };
        }
        if ((fps_opt != null))
        {
            fps_opt.Clear();
            foreach (Variant f in new GArray { "Unlimited", "30 FPS", "60 FPS", "120 FPS", "144 FPS", "240 FPS" })
            {
                fps_opt.AddItem(VStr(f));
            }
            fps_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; int fps = SlimeSettings.FPS_OPTIONS[clampi(idx, 0, (SlimeSettings.FPS_OPTIONS.Count - 1))]; _settings.set_value("display", "max_fps", fps); };
        }
        if ((ui_scale_slider != null))
        {
            ui_scale_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("display", "ui_scale", v); if ((ui_scale_val != null)) { ui_scale_val.Text = Format("%d%%", (int)(round((v * 100.0f)))); } };
        }
        if ((preset_opt != null))
        {
            preset_opt.Clear();
            foreach (Variant p in new GArray { "Low", "Medium", "High", "Ultra" })
            {
                preset_opt.AddItem(VStr(p));
            }
            preset_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; _settings.set_value("graphics", "quality_preset", idx); _sync_from_settings(); };
        }
        if ((msaa_opt != null))
        {
            msaa_opt.Clear();
            foreach (Variant a in new GArray { "Disabled", "2Ã—", "4Ã—", "8Ã—" })
            {
                msaa_opt.AddItem(DisplayMultiplier(VStr(a)));
            }
            msaa_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; _settings.set_value("graphics", "msaa", idx); };
        }
        if ((shadow_opt != null))
        {
            shadow_opt.Clear();
            foreach (Variant s in new GArray { "Off", "Low", "Medium", "High" })
            {
                shadow_opt.AddItem(VStr(s));
            }
            shadow_opt.ItemSelected += (long _idx_l) => { int idx = (int)_idx_l; _settings.set_value("graphics", "shadow_quality", idx); };
        }
        if ((grass_slider != null))
        {
            grass_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("graphics", "grass_density", v); if ((grass_val != null)) { grass_val.Text = Format("%d%%", (int)(round((v * 100.0f)))); } };
        }
        if ((jiggle_slider != null))
        {
            jiggle_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("graphics", "jiggle_strength", v); if ((jiggle_val != null)) { jiggle_val.Text = DisplayMultiplier(Format("%.1fÃ—", v)); } };
        }
        if ((master_vol_slider != null))
        {
            master_vol_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("audio", "master_volume", v); if ((master_vol_val != null)) { master_vol_val.Text = Format("%d%%", (int)(round(v))); } };
        }
        if ((music_vol_slider != null))
        {
            music_vol_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("audio", "music_volume", v); if ((music_vol_val != null)) { music_vol_val.Text = Format("%d%%", (int)(round(v))); } };
        }
        if ((sfx_vol_slider != null))
        {
            sfx_vol_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("audio", "sfx_volume", v); if ((sfx_vol_val != null)) { sfx_vol_val.Text = Format("%d%%", (int)(round(v))); } };
        }
        if ((ui_vol_slider != null))
        {
            ui_vol_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("audio", "ui_volume", v); if ((ui_vol_val != null)) { ui_vol_val.Text = Format("%d%%", (int)(round(v))); } };
        }
        if ((mute_unfocused_chk != null))
        {
            mute_unfocused_chk.Toggled += (bool pressed) => { _settings.set_value("audio", "mute_unfocused", pressed); };
        }
        if ((sens_slider != null))
        {
            sens_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("controls", "mouse_sensitivity", v); if ((sens_val != null)) { sens_val.Text = Format("%.1f", ((v * 1000.0f))); } };
        }
        if ((zoom_slider != null))
        {
            zoom_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("controls", "zoom_speed", v); if ((zoom_val != null)) { zoom_val.Text = Format("%.2f", v); } };
        }
        if ((invert_y_chk != null))
        {
            invert_y_chk.Toggled += (bool pressed) => { _settings.set_value("controls", "invert_y", pressed); };
        }
        if ((reduce_motion_chk != null))
        {
            reduce_motion_chk.Toggled += (bool pressed) => { _settings.set_value("accessibility", "reduce_motion", pressed); };
        }
        if ((high_contrast_chk != null))
        {
            high_contrast_chk.Toggled += (bool pressed) => { _settings.set_value("accessibility", "high_contrast", pressed); };
        }
        if ((text_scale_slider != null))
        {
            text_scale_slider.ValueChanged += (double _val_d) => { float v = (float)_val_d; _settings.set_value("accessibility", "text_scale", v); if ((text_scale_val != null)) { text_scale_val.Text = Format("%d%%", (int)(round((v * 100.0f)))); } };
        }
        if ((night_mode_chk != null))
        {
            night_mode_chk.Toggled += (bool pressed) => { _settings.set_value("gameplay", "night_mode", pressed); _night_target = (pressed ? 1.0f : 0.0f); };
        }
        if ((hud_hints_chk != null))
        {
            hud_hints_chk.Toggled += (bool pressed) => { _settings.set_value("gameplay", "show_hud_hints", pressed); };
        }
        _setup_rebind_buttons();
    }

    public void _setup_rebind_buttons()
    {
        if ((rebind_container == null))
        {
            return;
        }
        foreach (Node c in rebind_container.GetChildren())
        {
            c.QueueFree();
        }
        _rebind_buttons.Clear();
        foreach (GDict item in SlimeSettings.REBINDABLE_ACTIONS)
        {
            string act = VStr(item["action"]);
            string lbl_txt = VStr(item["label"]);
            HBoxContainer row = new HBoxContainer();
            Label l = new Label();
            l.Text = lbl_txt;
            l.SizeFlagsHorizontal = (Control.SizeFlags.ExpandFill);
            row.AddChild(l);
            Button rb = new Button();
            rb.CustomMinimumSize = new Vector2(140, 0);
            rb.Text = _settings.get_action_primary_label(act);
            rb.Pressed += () => _begin_rebind(act);
            row.AddChild(rb);
            _rebind_buttons[act] = rb;
            rebind_container.AddChild(row);
        }
    }

    public void _on_gate_width_slider_changed(float v)
    {
        if ((gate_width_val_lbl != null))
        {
            gate_width_val_lbl.Text = Format("%.2f m", v);
        }
        if ((gate_status_lbl != null))
        {
            if ((v >= 0.72f))
            {
                gate_status_lbl.Text = "Status: Passable (Gate >= Core 0.72m)";
            }
            else
            {
                gate_status_lbl.Text = "Status: Blocked (Gate < Core 0.72m)";
            }
        }
    }

    public void _on_guide_btn_pressed()
    {
        _toggle_sheet(ActiveSheet.GUIDE);
    }

    public void _on_settings_btn_pressed()
    {
        _toggle_sheet(ActiveSheet.SETTINGS);
    }

    public void _on_credits_btn_pressed()
    {
        _toggle_sheet(ActiveSheet.CREDITS);
    }

    public void _close_sheet()
    {
        var returnTo = _active_sheet switch
        {
            ActiveSheet.GUIDE => guide_btn,
            ActiveSheet.SETTINGS => settings_btn,
            ActiveSheet.CREDITS => credits_btn,
            _ => play_btn,
        };
        _show_sheet(ActiveSheet.NONE);
        returnTo?.GrabFocus();
    }

    public void _on_quit_confirm_pressed()
    {
        GetTree().Quit();
    }

    public void _populate_guide_controls_grid()
    {
        if ((controls_binding_grid == null))
        {
            return;
        }
        foreach (Node c in controls_binding_grid.GetChildren())
        {
            c.QueueFree();
        }
        GArray rows = new GArray { new GArray { "move_forward", "Move Forward" }, new GArray { "move_back", "Move Backward" }, new GArray { "move_left", "Strafe Left" }, new GArray { "move_right", "Strafe Right" }, new GArray { "run", "Sprint / Fast Crawl" }, new GArray { "split_follow", "Split Follower" }, new GArray { "split_roam", "Split Roamer" }, new GArray { "merge_clones", "Merge Clones" } };
        foreach (Variant r in rows)
        {
            string key_str = ((_settings != null) ? _settings.get_action_primary_label(str(VArr(r)[0])) : str(VArr(r)[0]));
            Label k_lbl = new Label();
            k_lbl.Text = Format("[ %s ]", key_str);
            controls_binding_grid.AddChild(k_lbl);
            Label d_lbl = new Label();
            d_lbl.Text = VStr(VArr(r)[1]);
            controls_binding_grid.AddChild(d_lbl);
        }
    }

    public void _select_guide_tab(int idx, bool _play_snd = true)
    {
        for (int i = 0; i < _guide_tab_btns.Count; i++)
        {
            _guide_tab_btns[i].Flat = ((i != idx));
        }
        for (int i = 0; i < _guide_tab_pages.Count; i++)
        {
            _guide_tab_pages[i].Visible = ((i == idx));
        }
    }

    public void _select_settings_tab(int idx, bool _play_snd = true)
    {
        _active_settings_tab = idx;
        _cancel_rebind_capture();
        for (int i = 0; i < _settings_tab_btns.Count; i++)
        {
            _settings_tab_btns[i].Flat = ((i != idx));
        }
        for (int i = 0; i < _settings_tab_pages.Count; i++)
        {
            _settings_tab_pages[i].Visible = ((i == idx));
        }
        FitDesktopSettings();
    }

    public void _reset_current_settings_tab()
    {
        if ((_settings == null))
        {
            return;
        }
        GArray cats = new GArray { "display", "graphics", "audio", "controls", "accessibility", "gameplay" };
        string cat = VStr(cats[clampi(_active_settings_tab, 0, (cats.Count - 1))]);
        _settings.reset_category(cat);
        _sync_from_settings();
    }

    public void _toggle_sheet(ActiveSheet sheet)
    {
        if ((_active_sheet == sheet))
        {
            _show_sheet(ActiveSheet.NONE);
        }
        else
        {
            _show_sheet(sheet);
        }
    }

    // On compact screens give the open guide/settings sheet the whole page.
    private void FitNotebook()
    {
        var margin = GetNode<MarginContainer>("MainMargin");
        var layout = margin.GetNode<HBoxContainer>("MainLayout");
        var nav = layout.GetNode<VBoxContainer>("LeftMenu");
        var plate = sheet_holder.GetNode<Control>("FieldPlate");
        bool sheetOpen = _active_sheet != ActiveSheet.NONE;
        bool desktopSettings = SkyDialSkin.Desktop && _active_sheet == ActiveSheet.SETTINGS;
        bool stacked = Size.X < 700f;
        bool shortPage = Size.Y < 555f;
        bool fullSheet = desktopSettings || (sheetOpen && (Size.X < 1160f || shortPage));
        if (settings_tab_bar != null && !desktopSettings)
            settings_tab_bar.Columns = Size.X < 420f ? 2 : Size.X < 650f ? 3 : 6;
        int inset = stacked || shortPage ? 18 : Mathf.Clamp((int)(Size.X * 0.056f), 34, 114);
        margin.AddThemeConstantOverride("margin_left", desktopSettings ? 14 : inset);
        margin.AddThemeConstantOverride("margin_right", desktopSettings ? 14 : stacked || shortPage ? 18 : inset / 2);
        margin.AddThemeConstantOverride("margin_top", desktopSettings ? 12 : shortPage ? 12 : 28);
        margin.AddThemeConstantOverride("margin_bottom", desktopSettings ? 12 : shortPage ? 12 : 28);
        float navWidth = Mathf.Clamp(Size.X * 0.31f, 278f, 480f);
        if (stacked)
            navWidth = 0;
        nav.CustomMinimumSize = new Vector2(navWidth, 0);
        nav.Visible = !fullSheet;
        nav.AddThemeConstantOverride("separation", shortPage ? 5 : 13);
        nav.SizeFlagsHorizontal = stacked ? SizeFlags.ExpandFill : SizeFlags.Fill;
        sheet_holder.Visible = !stacked || sheetOpen;
        plate.Visible = !sheetOpen && !stacked;
        var cover = nav.GetNode<Control>("PocketMeadow");
        cover.Visible = stacked && !sheetOpen && Size.Y >= 478f;
        cover.CustomMinimumSize = new Vector2(0, Size.Y < 560f ? 116 : 155);
        var title = nav.GetNode<Label>("Lockup/GameTitle");
        var slime = nav.GetNode<Label>("Lockup/SlimeTitle");
        int labelSize = stacked ? Mathf.Clamp((int)(Size.X * 0.107f), 27, 53) : Mathf.Clamp((int)(navWidth * 0.154f), 41, 74);
        title.AddThemeFontSizeOverride("font_size", labelSize);
        slime.AddThemeFontSizeOverride("font_size", (int)(labelSize * 1.22f));
        title.HorizontalAlignment = stacked ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        slime.HorizontalAlignment = title.HorizontalAlignment;
        var sub = nav.GetNode<Label>("Subtitle");
        sub.Visible = Size.Y >= 385f;
        sub.HorizontalAlignment = title.HorizontalAlignment;
        var buttons = nav.GetNode<VBoxContainer>("NavButtons");
        buttons.SizeFlagsHorizontal = stacked ? SizeFlags.ShrinkCenter : SizeFlags.Fill;
        buttons.CustomMinimumSize = new Vector2(stacked ? Mathf.Min(Size.X - 36f, 300f) : 0, 0);
        play_btn.CustomMinimumSize = new Vector2(0, shortPage ? 46 : 60);
        guide_btn.CustomMinimumSize = new Vector2(0, shortPage ? 40 : 47);
        settings_btn.CustomMinimumSize = guide_btn.CustomMinimumSize;
        nav.GetNode<HBoxContainer>("NavButtons/Footer").Alignment =
            stacked ? BoxContainer.AlignmentMode.Center : BoxContainer.AlignmentMode.Begin;
        if (desktopSettings) FitDesktopSettings();
    }

    public void _show_sheet(ActiveSheet sheet)
    {
        _cancel_rebind_capture();
        _active_sheet = sheet;
        FitNotebook();
        if ((guide_card != null))
        {
            guide_card.Visible = ((sheet == ActiveSheet.GUIDE));
        }
        if ((settings_card != null))
        {
            settings_card.Visible = ((sheet == ActiveSheet.SETTINGS));
        }
        if ((credits_card != null))
        {
            credits_card.Visible = ((sheet == ActiveSheet.CREDITS));
        }
        var close = sheet switch
        {
            ActiveSheet.GUIDE => guide_card?.GetNodeOrNull<Button>("VBox/Header/CloseGuideButton"),
            ActiveSheet.SETTINGS => settings_card?.FindChild("CloseSettingsButton", true, false) as Button,
            ActiveSheet.CREDITS => credits_card?.GetNodeOrNull<Button>("VBox/Header/CloseCreditsButton"),
            _ => null,
        };
        close?.GrabFocus();
    }

    public void _open_quit_modal()
    {
        if ((quit_modal_bg != null))
        {
            quit_modal_bg.Visible = true;
        }
        if ((quit_stay_btn != null))
        {
            quit_stay_btn.GrabFocus();
        }
    }

    public void _close_quit_modal()
    {
        if ((quit_modal_bg != null))
        {
            quit_modal_bg.Visible = false;
        }
        if ((quit_btn != null))
        {
            quit_btn.GrabFocus();
        }
    }

    public void _on_play_pressed()
    {
        if (_is_loading)
        {
            return;
        }
        _start_loading();
    }

    public async void _start_loading()
    {
        if (SkyDialSkin.Desktop)
        {
            StartDesktopLoad();
            return;
        }
        _is_loading = true;
        _loading_elapsed = 0.0f;
        _display_progress = 0.0f;
        if ((_active_sheet != ActiveSheet.NONE))
        {
            _show_sheet(ActiveSheet.NONE);
        }
        if ((loading_overlay != null))
        {
            loading_overlay.Visible = true;
        }
        if ((loading_bar != null))
        {
            loading_bar.Value = 0.0f;
        }
        if ((loading_status_lbl != null))
        {
            loading_status_lbl.Text = "Loading...";
        }
        if ((OS.GetName() == "Android"))
        {
            SetProcess(false);
            _is_loading = false;
            if ((loading_bar != null))
            {
                loading_bar.Value = 12.0f;
            }
            if ((loading_status_lbl != null))
            {
                loading_status_lbl.Text = "Loading scene...";
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetTree().ChangeSceneToFile(game_scene_path);
            return;
        }
        Error err = ResourceLoader.LoadThreadedRequest(game_scene_path);
        if ((err != Error.Ok))
        {
            GetTree().ChangeSceneToFile(game_scene_path);
            return;
        }
        SetProcess(true);
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (_is_loading)
        {
            if (SkyDialSkin.Desktop) UpdateDesktopLoad();
            else _update_loading(delta);
        }
    }

    public async void _update_loading(float delta)
    {
        _loading_elapsed += delta;
        GArray progress_arr = new GArray();
        ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(game_scene_path, progress_arr);
        float raw_progress = 0.0f;
        if (!((progress_arr.Count == 0)))
        {
            raw_progress = VFloat(progress_arr[0]);
        }
        float time_ratio = clampf((_loading_elapsed / maxf(min_loading_duration, 0.01f)), 0.0f, 1.0f);
        float target_progress = 0.0f;
        if ((status == ResourceLoader.ThreadLoadStatus.Loaded))
        {
            target_progress = maxf(time_ratio, 1.0f);
        }
        else
        {
            target_progress = minf(time_ratio, (0.85f + (raw_progress * 0.1f)));
        }
        _display_progress = move_toward(_display_progress, target_progress, (delta * 2.5f));
        if ((loading_bar != null))
        {
            loading_bar.Value = (_display_progress * 100.0f);
        }
        if (((status == ResourceLoader.ThreadLoadStatus.Loaded) && (_loading_elapsed >= min_loading_duration)))
        {
            _display_progress = 1.0f;
            if ((loading_bar != null))
            {
                loading_bar.Value = 100.0f;
            }
            if ((loading_status_lbl != null))
            {
                loading_status_lbl.Text = "Loading world...";
            }
            _is_loading = false;
            SetProcess(false);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            PackedScene packed_res = (ResourceLoader.LoadThreadedGet(game_scene_path) as PackedScene);
            if ((packed_res != null))
            {
                GetTree().ChangeSceneToPacked(packed_res);
            }
            else
            {
                GetTree().ChangeSceneToFile(game_scene_path);
            }
        }
        else if (((status == ResourceLoader.ThreadLoadStatus.Failed) || (status == ResourceLoader.ThreadLoadStatus.InvalidResource)))
        {
            _is_loading = false;
            SetProcess(false);
            GetTree().ChangeSceneToFile(game_scene_path);
        }
    }

    public void _toggle_atmosphere()
    {
        _night_target = ((_night_target < 0.5f) ? 1.0f : 0.0f);
        if ((_settings != null))
        {
            _settings.set_value("gameplay", "night_mode", (_night_target > 0.5f));
        }
    }

    public void _sync_from_settings()
    {
        if ((_settings == null))
        {
            return;
        }
        if ((win_mode_opt != null))
        {
            win_mode_opt.Selected = VInt(_settings.get_value("display", "window_mode", 0));
        }
        if ((res_opt != null))
        {
            res_opt.Selected = VInt(_settings.get_value("display", "resolution_index", 2));
        }
        if ((vsync_chk != null))
        {
            vsync_chk.SetPressedNoSignal(VBool(_settings.get_value("display", "vsync", true)));
        }
        if ((fps_opt != null))
        {
            int cur_fps = VInt(_settings.get_value("display", "max_fps", 0));
            int idx = SlimeSettings.FPS_OPTIONS.IndexOf(cur_fps);
            fps_opt.Selected = ((idx >= 0) ? idx : 0);
        }
        if ((ui_scale_slider != null))
        {
            float sc = VFloat(_settings.get_value("display", "ui_scale", 1.0f));
            ui_scale_slider.SetValueNoSignal(sc);
            if ((ui_scale_val != null))
            {
                ui_scale_val.Text = Format("%d%%", (int)(round((sc * 100.0f))));
            }
        }
        if ((preset_opt != null))
        {
            preset_opt.Selected = VInt(_settings.get_value("graphics", "quality_preset", 0));
        }
        if ((msaa_opt != null))
        {
            msaa_opt.Selected = VInt(_settings.get_value("graphics", "msaa", 0));
        }
        if ((shadow_opt != null))
        {
            shadow_opt.Selected = VInt(_settings.get_value("graphics", "shadow_quality", 0));
        }
        if ((grass_slider != null))
        {
            float gd = VFloat(_settings.get_value("graphics", "grass_density", 0.4f));
            grass_slider.SetValueNoSignal(gd);
            if ((grass_val != null))
            {
                grass_val.Text = Format("%d%%", (int)(round((gd * 100.0f))));
            }
        }
        if ((jiggle_slider != null))
        {
            float jg = VFloat(_settings.get_value("graphics", "jiggle_strength", 1.0f));
            jiggle_slider.SetValueNoSignal(jg);
            if ((jiggle_val != null))
            {
                jiggle_val.Text = DisplayMultiplier(Format("%.1fÃ—", jg));
            }
        }
        if ((master_vol_slider != null))
        {
            float mv = VFloat(_settings.get_value("audio", "master_volume", 85.0f));
            master_vol_slider.SetValueNoSignal(mv);
            if ((master_vol_val != null))
            {
                master_vol_val.Text = Format("%d%%", (int)(round(mv)));
            }
        }
        if ((music_vol_slider != null))
        {
            float muv = VFloat(_settings.get_value("audio", "music_volume", 70.0f));
            music_vol_slider.SetValueNoSignal(muv);
            if ((music_vol_val != null))
            {
                music_vol_val.Text = Format("%d%%", (int)(round(muv)));
            }
        }
        if ((sfx_vol_slider != null))
        {
            float sv = VFloat(_settings.get_value("audio", "sfx_volume", 85.0f));
            sfx_vol_slider.SetValueNoSignal(sv);
            if ((sfx_vol_val != null))
            {
                sfx_vol_val.Text = Format("%d%%", (int)(round(sv)));
            }
        }
        if ((ui_vol_slider != null))
        {
            float uiv = VFloat(_settings.get_value("audio", "ui_volume", 80.0f));
            ui_vol_slider.SetValueNoSignal(uiv);
            if ((ui_vol_val != null))
            {
                ui_vol_val.Text = Format("%d%%", (int)(round(uiv)));
            }
        }
        if ((mute_unfocused_chk != null))
        {
            mute_unfocused_chk.SetPressedNoSignal(VBool(_settings.get_value("audio", "mute_unfocused", false)));
        }
        if ((sens_slider != null))
        {
            float sn = VFloat(_settings.get_value("controls", "mouse_sensitivity", 0.007f));
            sens_slider.SetValueNoSignal(sn);
            if ((sens_val != null))
            {
                sens_val.Text = Format("%.1f", ((sn * 1000.0f)));
            }
        }
        if ((zoom_slider != null))
        {
            float zm = VFloat(_settings.get_value("controls", "zoom_speed", 0.30f));
            zoom_slider.SetValueNoSignal(zm);
            if ((zoom_val != null))
            {
                zoom_val.Text = Format("%.2f", zm);
            }
        }
        if ((invert_y_chk != null))
        {
            invert_y_chk.SetPressedNoSignal(VBool(_settings.get_value("controls", "invert_y", false)));
        }
        if ((reduce_motion_chk != null))
        {
            reduce_motion_chk.SetPressedNoSignal(VBool(_settings.get_value("accessibility", "reduce_motion", false)));
        }
        if ((high_contrast_chk != null))
        {
            high_contrast_chk.SetPressedNoSignal(VBool(_settings.get_value("accessibility", "high_contrast", false)));
        }
        if ((text_scale_slider != null))
        {
            float ts = VFloat(_settings.get_value("accessibility", "text_scale", 1.0f));
            text_scale_slider.SetValueNoSignal(ts);
            if ((text_scale_val != null))
            {
                text_scale_val.Text = Format("%d%%", (int)(round((ts * 100.0f))));
            }
        }
        if ((night_mode_chk != null))
        {
            bool nm = VBool(_settings.get_value("gameplay", "night_mode", false));
            night_mode_chk.SetPressedNoSignal(nm);
            _night_target = (nm ? 1.0f : 0.0f);
        }
        if ((hud_hints_chk != null))
        {
            hud_hints_chk.SetPressedNoSignal(VBool(_settings.get_value("gameplay", "show_hud_hints", true)));
        }
    }

    public void _on_external_setting_changed(string _cat, string _key, Variant _val)
    {
    }

    public void _begin_rebind(string action)
    {
        _awaiting_rebind_action = action;
        foreach (Variant act in new GArray(_rebind_buttons.Keys))
        {
            Button b = VObj<Button>(_rebind_buttons[act]);
            if ((VStr(act) == action))
            {
                b.Text = "Press key...";
            }
            else
            {
                b.Text = _settings.get_action_primary_label(VStr(act));
            }
        }
    }

    public void _cancel_rebind_capture()
    {
        _awaiting_rebind_action = "";
        _refresh_keybind_ui();
    }

    public void _refresh_keybind_ui()
    {
        if ((_settings == null))
        {
            return;
        }
        foreach (Variant act in new GArray(_rebind_buttons.Keys))
        {
            Button b = VObj<Button>(_rebind_buttons[act]);
            if (is_instance_valid(b))
            {
                b.Text = _settings.get_action_primary_label(VStr(act));
            }
        }
        _populate_guide_controls_grid();
    }

    public override void _Input(InputEvent @event)
    {
        if (((((_awaiting_rebind_action != "") && (@event is InputEventKey)) && ((InputEventKey)@event).IsPressed()) && !(((InputEventKey)@event).IsEcho())))
        {
            InputEventKey ke = (((InputEventKey)@event) as InputEventKey);
            Key code = ((ke.PhysicalKeycode != 0) ? ke.PhysicalKeycode : ke.Keycode);
            GetViewport().SetInputAsHandled();
            if ((code == Key.Escape))
            {
                _cancel_rebind_capture();
                return;
            }
            string act = _awaiting_rebind_action;
            _awaiting_rebind_action = "";
            _settings.set_action_primary_key(act, (int)(code));
            _refresh_keybind_ui();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!(((((@event is InputEventKey) && ((InputEventKey)@event).IsPressed()) && !(((InputEventKey)@event).IsEcho())))))
        {
            return;
        }
        InputEventKey ke = (@event as InputEventKey);
        if ((ke.Keycode == Key.Escape))
        {
            if (((quit_modal_bg != null) && quit_modal_bg.Visible))
            {
                _close_quit_modal();
                GetViewport().SetInputAsHandled();
            }
            else if ((_active_sheet != ActiveSheet.NONE))
            {
                _show_sheet(ActiveSheet.NONE);
                GetViewport().SetInputAsHandled();
            }
            else if (!(OS.HasFeature("web")))
            {
                _open_quit_modal();
                GetViewport().SetInputAsHandled();
            }
        }
    }
}
