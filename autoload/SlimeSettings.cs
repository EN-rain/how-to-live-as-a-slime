using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeSettings : Node
{
    public static SlimeSettings _instance = null;

    public static SlimeSettings get_or_create()
    {
        if (((_instance != null) && is_instance_valid(_instance)))
        {
            return _instance;
        }
        SceneTree loop = (Engine.GetMainLoop() as SceneTree);
        if (((loop != null) && (loop.Root != null)))
        {
            SlimeSettings existing = (loop.Root.GetNodeOrNull("SettingsManager") as SlimeSettings);
            if ((existing != null))
            {
                _instance = existing;
                return _instance;
            }
            SlimeSettings created = new SlimeSettings();
            created.Name = "SettingsManager";
            loop.Root.CallDeferred("add_child", created);
            created._ensure_initialized();
            _instance = created;
            return _instance;
        }
        return null;
    }
    [Signal] public delegate void settings_changedEventHandler(string category, string key, Variant value);
    [Signal] public delegate void keybindings_changedEventHandler();
    public const string SAVE_PATH = "user://settings.cfg";
    public static readonly List<Vector2I> RESOLUTIONS = new List<Vector2I> { new Vector2I(1280, 720), new Vector2I(1600, 900), new Vector2I(1920, 1080), new Vector2I(2560, 1440), new Vector2I(3840, 2160) };
    public const int DefaultResolutionIndex = 1; // 1600 x 900; keep existing saved indices stable.
    public static readonly List<int> FPS_OPTIONS = new List<int> { 0, 30, 60, 120, 144, 240 };
    public static readonly List<GDict> QUALITY_PRESETS = new List<GDict> { new GDict { { "index", 0 }, { "name", "Low" }, { "render_scale", 0.58f }, { "scaling_mode", (int)(Viewport.Scaling3DModeEnum.Bilinear) }, { "fxaa", false }, { "msaa", (int)(Viewport.Msaa.Disabled) }, { "msaa_idx", 0 }, { "shadow_enabled", false }, { "shadow_distance", 16.0f }, { "shadow_splits", (int)(DirectionalLight3D.ShadowMode.Orthogonal) }, { "shadow_idx", 1 }, { "grass_mult", 0.20f }, { "vis_grass", 50.0f }, { "vis_trees_3d", 75.0f }, { "vis_trees", 280.0f }, { "vis_rocks", 120.0f }, { "vis_veg", 100.0f }, { "dof_far", false } }, new GDict { { "index", 1 }, { "name", "Medium" }, { "render_scale", 0.78f }, { "scaling_mode", (int)(Viewport.Scaling3DModeEnum.Fsr) }, { "fxaa", true }, { "msaa", (int)(Viewport.Msaa.Disabled) }, { "msaa_idx", 0 }, { "shadow_enabled", true }, { "shadow_distance", 42.0f }, { "shadow_splits", (int)(DirectionalLight3D.ShadowMode.Orthogonal) }, { "shadow_idx", 1 }, { "grass_mult", 0.55f }, { "vis_grass", 105.0f }, { "vis_trees_3d", 115.0f }, { "vis_trees", 420.0f }, { "vis_rocks", 300.0f }, { "vis_veg", 260.0f }, { "dof_far", false } }, new GDict { { "index", 2 }, { "name", "High" }, { "render_scale", 1.0f }, { "scaling_mode", (int)(Viewport.Scaling3DModeEnum.Bilinear) }, { "fxaa", false }, { "msaa", (int)(Viewport.Msaa.Msaa2X) }, { "msaa_idx", 1 }, { "shadow_enabled", true }, { "shadow_distance", 120.0f }, { "shadow_splits", (int)(DirectionalLight3D.ShadowMode.Parallel2Splits) }, { "shadow_idx", 2 }, { "grass_mult", 1.0f }, { "vis_grass", 160.0f }, { "vis_trees_3d", 150.0f }, { "vis_trees", 600.0f }, { "vis_rocks", 450.0f }, { "vis_veg", 400.0f }, { "dof_far", false } }, new GDict { { "index", 3 }, { "name", "Ultra" }, { "render_scale", 1.0f }, { "scaling_mode", (int)(Viewport.Scaling3DModeEnum.Bilinear) }, { "fxaa", false }, { "msaa", (int)(Viewport.Msaa.Msaa4X) }, { "msaa_idx", 2 }, { "shadow_enabled", true }, { "shadow_distance", 200.0f }, { "shadow_splits", (int)(DirectionalLight3D.ShadowMode.Parallel4Splits) }, { "shadow_idx", 3 }, { "grass_mult", 1.3f }, { "vis_grass", 220.0f }, { "vis_trees_3d", 190.0f }, { "vis_trees", 800.0f }, { "vis_rocks", 600.0f }, { "vis_veg", 550.0f }, { "dof_far", true } } };
    public const int BASE_GRASS_COUNT = 38000;
    public static readonly List<GDict> REBINDABLE_ACTIONS = new List<GDict> { new GDict { { "action", "move_forward" }, { "label", "Move Forward" } }, new GDict { { "action", "move_back" }, { "label", "Move Backward" } }, new GDict { { "action", "move_left" }, { "label", "Move Left" } }, new GDict { { "action", "move_right" }, { "label", "Move Right" } }, new GDict { { "action", "run" }, { "label", "Sprint / Fast Crawl" } }, new GDict { { "action", "jump" }, { "label", "Jump (Hold to Charge)" } }, new GDict { { "action", "split_follow" }, { "label", "Split Follower Clone" } }, new GDict { { "action", "split_roam" }, { "label", "Split Roamer Clone" } }, new GDict { { "action", "merge_clones" }, { "label", "Merge Nearby Clones" } }, new GDict { { "action", "open_map" }, { "label", "Field Atlas" } } };
    public static readonly GDict DEFAULTS = new GDict { { "display", new GDict { { "window_mode", 0 }, { "resolution_index", DefaultResolutionIndex }, { "vsync", false }, { "max_fps", 0 }, { "ui_scale", 1.0f } } }, { "graphics", new GDict { { "quality_preset", 0 }, { "msaa", 0 }, { "shadow_quality", 1 }, { "grass_density", 0.4f }, { "jiggle_strength", 1.0f } } }, { "audio", new GDict { { "master_volume", 85.0f }, { "music_volume", 70.0f }, { "sfx_volume", 85.0f }, { "ui_volume", 80.0f }, { "mute_unfocused", true }, { "muted", false } } }, { "controls", new GDict { { "mouse_sensitivity", 0.007f }, { "invert_y", false }, { "zoom_speed", 0.30f } } }, { "accessibility", new GDict { { "reduce_motion", false }, { "high_contrast", false }, { "text_scale", 1.0f } } }, { "gameplay", new GDict { { "night_mode", false }, { "time_mode", "dynamic" }, { "show_hud_hints", true }, { "show_area_titles", true } } } };
    public GDict _data = new GDict();
    public GDict _default_bindings = new GDict();
    public GDict _custom_bindings = new GDict();
    public List<AudioStreamPlayer> _audio_players = new List<AudioStreamPlayer>();
    public int _audio_idx = 0;
    public GDict _sound_bank = new GDict();
    public bool _window_focused = true;
    public bool _initialized = false;
    public int _last_applied_scene_id = 0;

    public override void _Ready()
    {
        _instance = this;
        _ensure_initialized();
        if (((GetTree() != null) && !(GetTree().IsConnected("node_added", new Callable(this, "_on_tree_node_added")))))
        {
            GetTree().NodeAdded += _on_tree_node_added;
        }
    }

    public void _ensure_initialized()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        _capture_default_bindings();
        _reset_all_to_defaults_in_memory();
        _setup_ui_sound_bank();
        load_settings();
        _check_cli_and_project_settings_overrides();
        _sync_preset_data();
        apply_all();
    }

    public override void _Notification(int what)
    {
        if ((what == (int)MainLoop.NotificationApplicationFocusIn))
        {
            _window_focused = true;
            _apply_audio();
        }
        else if ((what == (int)MainLoop.NotificationApplicationFocusOut))
        {
            _window_focused = false;
            _apply_audio();
        }
    }

    public void _capture_default_bindings()
    {
        foreach (GDict item in REBINDABLE_ACTIONS)
        {
            string act = VStr(item["action"]);
            if (!(InputMap.HasAction(act)))
            {
                continue;
            }
            List<int> codes = new List<int>();
            foreach (InputEvent ev in InputMap.ActionGetEvents(act))
            {
                if ((ev is InputEventKey))
                {
                    InputEventKey ke = (((InputEventKey)ev) as InputEventKey);
                    Key code = ((ke.PhysicalKeycode != 0) ? ke.PhysicalKeycode : ke.Keycode);
                    if (((code != 0) && !(codes.Contains((int)(code)))))
                    {
                        codes.Add((int)(code));
                    }
                }
            }
            _default_bindings[act] = Variant.From(new List<int>(codes).ToArray());
            _custom_bindings[act] = Variant.From(new List<int>(codes).ToArray());
        }
    }

    public void _reset_all_to_defaults_in_memory()
    {
        _data.Clear();
        foreach (Variant cat in new GArray(DEFAULTS.Keys))
        {
            _data[cat] = (VDict(DEFAULTS[cat])).Duplicate(true);
        }
    }

    public Variant get_value(string category, string key, Variant fallback = default)
    {
        if ((_data.ContainsKey(category) && (VDict(_data[category])).ContainsKey(key)))
        {
            return VDict(_data[category])[key];
        }
        if ((DEFAULTS.ContainsKey(category) && (VDict(DEFAULTS[category])).ContainsKey(key)))
        {
            return VDict(DEFAULTS[category])[key];
        }
        return fallback;
    }

    public void set_value(string category, string key, Variant value, bool save_now = true)
    {
        if (((category == "graphics") && (key == "quality_preset")))
        {
            set_quality_preset(VInt(value), save_now);
            return;
        }
        if (!(_data.ContainsKey(category)))
        {
            _data[category] = new GDict();
        }
        Variant prev = DGet(VDict(_data[category]), key);
        VDict(_data[category])[key] = value;
        // A UI-scale, FPS or VSync change must not undo a manually dragged window size.
        if (category == "display" && key is not ("resolution_index" or "window_mode"))
            ApplyDisplay(applyWindow: false);
        else
            _apply_category(category);
        if (!VariantEquals(prev, value))
        {
            EmitSignal(SignalName.settings_changed, category, key, value);
        }
        if (save_now)
        {
            save_settings();
        }
    }

    public GDict get_quality_preset(int idx = -1)
    {
        if ((idx < 0))
        {
            idx = VInt(get_value("graphics", "quality_preset", 0));
        }
        idx = clampi(idx, 0, (QUALITY_PRESETS.Count - 1));
        return QUALITY_PRESETS[idx];
    }

    public string get_quality_preset_name(int idx = -1)
    {
        return str(DStr(get_quality_preset(idx), "name", "Low"));
    }

    public void set_quality_preset(int idx, bool save_now = true)
    {
        idx = clampi(idx, 0, (QUALITY_PRESETS.Count - 1));
        GDict preset = QUALITY_PRESETS[idx];
        if (!(_data.ContainsKey("graphics")))
        {
            _data["graphics"] = new GDict();
        }
        VDict(_data["graphics"])["quality_preset"] = idx;
        VDict(_data["graphics"])["msaa"] = preset["msaa_idx"];
        VDict(_data["graphics"])["shadow_quality"] = preset["shadow_idx"];
        VDict(_data["graphics"])["grass_density"] = preset["grass_mult"];
        _apply_graphics();
        if (save_now)
        {
            save_settings();
        }
        EmitSignal(SignalName.settings_changed, "graphics", "quality_preset", idx);
        EmitSignal(SignalName.settings_changed, "graphics", "msaa", preset["msaa_idx"]);
        EmitSignal(SignalName.settings_changed, "graphics", "shadow_quality", preset["shadow_idx"]);
        EmitSignal(SignalName.settings_changed, "graphics", "grass_density", preset["grass_mult"]);
        SceneTree st = _scene_tree();
        if (((st != null) && (st.CurrentScene != null)))
        {
            SlimeHud hud = (st.CurrentScene.GetNodeOrNull("HudLayer/Hud") as SlimeHud);
            if ((hud == null))
            {
                hud = (st.CurrentScene.GetNodeOrNull("CanvasLayer/HUD") as SlimeHud);
            }
            if ((hud != null))
            {
                hud.show_toast(FormatArgs("Quality Preset: %s (F%d)", preset["name"], (5 + idx)), new Color(0.62f, 0.96f, 1.0f), 2.2f);
            }
        }
        play_ui_sound("poke");
    }

    public void cycle_quality_preset(bool save_now = true)
    {
        int current = VInt(get_value("graphics", "quality_preset", 0));
        int next_idx = (((current + 1)) % QUALITY_PRESETS.Count);
        set_quality_preset(next_idx, save_now);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        InputEventKey kev = (@event as InputEventKey);
        if ((((kev == null) || !(kev.IsPressed())) || kev.IsEcho()))
        {
            return;
        }
        int key = (int)(((kev.Keycode != Key.None) ? kev.Keycode : kev.PhysicalKeycode));
        int _m1 = key;
        if (_m1 == (int)(Key.F5))
        {
            set_quality_preset(0);
            _mark_input_handled();
        }
        else if (_m1 == (int)(Key.F6))
        {
            set_quality_preset(1);
            _mark_input_handled();
        }
        else if (_m1 == (int)(Key.F7))
        {
            set_quality_preset(2);
            _mark_input_handled();
        }
        else if (_m1 == (int)(Key.F8))
        {
            set_quality_preset(3);
            _mark_input_handled();
        }
        else if (_m1 == (int)(Key.F10))
        {
            cycle_quality_preset();
            _mark_input_handled();
        }
    }

    public void _mark_input_handled()
    {
        SceneTree st = _scene_tree();
        if (((st != null) && (st.Root != null)))
        {
            st.Root.SetInputAsHandled();
        }
    }

    public void _check_cli_and_project_settings_overrides()
    {
        if (ProjectSettings.HasSetting("slime/graphics/quality_preset"))
        {
            Variant p = ProjectSettings.GetSetting("slime/graphics/quality_preset");
            int idx = _parse_preset_name_or_index(str(p));
            if ((idx >= 0))
            {
                VDict(_data["graphics"])["quality_preset"] = idx;
            }
        }
        else if (ProjectSettings.HasSetting("rendering/quality/preset"))
        {
            Variant p = ProjectSettings.GetSetting("rendering/quality/preset");
            int idx = _parse_preset_name_or_index(str(p));
            if ((idx >= 0))
            {
                VDict(_data["graphics"])["quality_preset"] = idx;
            }
        }
        string[] args = OS.GetCmdlineArgs();
        args = AppendRange<string>(args, OS.GetCmdlineUserArgs());
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i].ToLower();
            string val = "";
            if ((((arg.StartsWith("--preset=") || arg.StartsWith("-preset=")) || arg.StartsWith("--quality=")) || arg.StartsWith("-quality=")))
            {
                val = arg.get_slice("=", 1).Trim();
            }
            else if (((((((arg == "--preset") || (arg == "-preset")) || (arg == "--quality")) || (arg == "-quality"))) && ((i + 1) < args.Length)))
            {
                val = args[(i + 1)].ToLower().Trim();
            }
            if (!(string.IsNullOrEmpty(val)))
            {
                int p_idx = _parse_preset_name_or_index(val);
                if ((p_idx >= 0))
                {
                    VDict(_data["graphics"])["quality_preset"] = p_idx;
                }
            }
        }
    }

    public int _parse_preset_name_or_index(string val)
    {
        val = val.ToLower().Trim();
        string _m2 = val;
        if (_m2 == "0" || _m2 == "low")
        {
            return 0;
        }
        else if (_m2 == "1" || _m2 == "med" || _m2 == "medium")
        {
            return 1;
        }
        else if (_m2 == "2" || _m2 == "high")
        {
            return 2;
        }
        else if (_m2 == "3" || _m2 == "ultra")
        {
            return 3;
        }
        if (VBool(val.is_valid_int()))
        {
            return clampi(int.Parse(val), 0, (QUALITY_PRESETS.Count - 1));
        }
        return -1;
    }

    public void _sync_preset_data()
    {
        if (!(_data.ContainsKey("graphics")))
        {
            _data["graphics"] = new GDict();
        }
        int q_idx = clampi(VInt(get_value("graphics", "quality_preset", 0)), 0, (QUALITY_PRESETS.Count - 1));
        GDict preset = QUALITY_PRESETS[q_idx];
        VDict(_data["graphics"])["quality_preset"] = q_idx;
        if (!(VDict(_data["graphics"]).ContainsKey("msaa")))
        {
            VDict(_data["graphics"])["msaa"] = preset["msaa_idx"];
        }
        if (!(VDict(_data["graphics"]).ContainsKey("shadow_quality")))
        {
            VDict(_data["graphics"])["shadow_quality"] = preset["shadow_idx"];
        }
        if (!(VDict(_data["graphics"]).ContainsKey("grass_density")))
        {
            VDict(_data["graphics"])["grass_density"] = preset["grass_mult"];
        }
    }

    public void reset_category(string category)
    {
        if (DEFAULTS.ContainsKey(category))
        {
            _data[category] = (VDict(DEFAULTS[category])).Duplicate(true);
            _apply_category(category);
            GDict cat_dict = VDict(_data[category]);
            foreach (Variant k in cat_dict.Keys)
            {
                EmitSignal(SignalName.settings_changed, category, k, cat_dict[k]);
            }
        }
        if ((category == "controls"))
        {
            reset_keybindings();
        }
        save_settings();
    }

    public List<int> get_action_keys(string action)
    {
        if (_custom_bindings.ContainsKey(action))
        {
            List<int> arr = new List<int>();
            foreach (Variant c in VArr(_custom_bindings[action]))
            {
                arr.Add(VInt(c));
            }
            return arr;
        }
        return new List<int>();
    }

    public string get_action_primary_label(string action)
    {
        List<int> codes = get_action_keys(action);
        if ((codes.Count == 0))
        {
            return "Unbound";
        }
        List<string> parts = new List<string>();
        for (int i = 0; i < mini(codes.Count, 2); i++)
        {
            parts.Add(OS.GetKeycodeString((Key)(codes[i])));
        }
        return string.Join(" / ", parts);
    }

    public string set_action_primary_key(string action, int keycode)
    {
        if ((keycode == 0))
        {
            return "";
        }
        string displaced_action = "";
        foreach (GDict item in REBINDABLE_ACTIONS)
        {
            string other = VStr(item["action"]);
            if ((other == action))
            {
                continue;
            }
            List<int> other_codes = get_action_keys(other);
            if (other_codes.Contains(keycode))
            {
                other_codes.Remove(keycode);
                _custom_bindings[other] = Variant.From(other_codes.ToArray());
                _rebuild_input_map_action(other);
                displaced_action = VStr(item["label"]);
            }
        }
        List<int> new_codes = new List<int> { keycode };
        _custom_bindings[action] = Variant.From(new_codes.ToArray());
        _rebuild_input_map_action(action);
        EmitSignal(SignalName.keybindings_changed);
        save_settings();
        return displaced_action;
    }

    public void reset_keybindings()
    {
        foreach (Variant act in new GArray(_default_bindings.Keys))
        {
            _custom_bindings[act] = (VArr(_default_bindings[act])).Duplicate();
            _rebuild_input_map_action(VStr(act));
        }
        EmitSignal(SignalName.keybindings_changed);
        save_settings();
    }

    public void _rebuild_input_map_action(string action)
    {
        if (!(InputMap.HasAction(action)))
        {
            return;
        }
        List<InputEvent> non_key_events = new List<InputEvent>();
        foreach (InputEvent ev in InputMap.ActionGetEvents(action))
        {
            if (!(((ev is InputEventKey))))
            {
                non_key_events.Add(ev);
            }
        }
        InputMap.ActionEraseEvents(action);
        foreach (InputEvent ev in non_key_events)
        {
            InputMap.ActionAddEvent(action, ev);
        }
        List<int> codes = get_action_keys(action);
        foreach (int code in codes)
        {
            InputEventKey k_phys = new InputEventKey();
            k_phys.PhysicalKeycode = (Key)(code);
            InputMap.ActionAddEvent(action, k_phys);
            InputEventKey k_log = new InputEventKey();
            k_log.Keycode = (Key)(code);
            InputMap.ActionAddEvent(action, k_log);
        }
    }

    public void save_settings()
    {
        ConfigFile cfg = new ConfigFile();
        foreach (Variant cat in new GArray(_data.Keys))
        {
            GDict section = VDict(_data[cat]);
            foreach (Variant k in new GArray(section.Keys))
            {
                cfg.SetValue(VStr(cat), VStr(k), section[k]);
            }
        }
        foreach (Variant act in new GArray(_custom_bindings.Keys))
        {
            cfg.SetValue("keybindings", VStr(act), _custom_bindings[act]);
        }
        cfg.Save(SAVE_PATH);
    }

    public void load_settings()
    {
        ConfigFile cfg = new ConfigFile();
        if ((cfg.Load(SAVE_PATH) != Error.Ok))
        {
            return;
        }
        foreach (Variant cat in new GArray(DEFAULTS.Keys))
        {
            if (!(cfg.HasSection(VStr(cat))))
            {
                continue;
            }
            GDict def_sec = VDict(DEFAULTS[cat]);
            foreach (Variant k in new GArray(def_sec.Keys))
            {
                if (cfg.HasSectionKey(VStr(cat), VStr(k)))
                {
                    VDict(_data[cat])[k] = cfg.GetValue(VStr(cat), VStr(k), def_sec[k]);
                }
            }
        }
        if (cfg.HasSection("keybindings"))
        {
            foreach (Variant act in new GArray(_default_bindings.Keys))
            {
                if (cfg.HasSectionKey("keybindings", VStr(act)))
                {
                    Variant loaded = cfg.GetValue("keybindings", VStr(act), _default_bindings[act]);
                    if (TryReadKeyBinding(loaded, out int[] codes))
                    {
                        _custom_bindings[act] = Variant.From(codes);
                        _rebuild_input_map_action(VStr(act));
                    }
                }
            }
            // An older custom layout may already own J. Keep the existing
            // action intact; Map can still be opened on the HUD or rebound.
            if (!cfg.HasSectionKey("keybindings", "open_map"))
            {
                foreach (Variant action in _default_bindings.Keys)
                {
                    if (VStr(action) == "open_map" || !get_action_keys(VStr(action)).Contains((int)Key.J))
                        continue;
                    _custom_bindings["open_map"] = Variant.From(Array.Empty<int>());
                    _rebuild_input_map_action("open_map");
                    break;
                }
            }
        }
    }

    private static bool TryReadKeyBinding(Variant saved, out int[] codes)
    {
        codes = Array.Empty<int>();
        if (saved.VariantType == Variant.Type.PackedInt32Array)
        {
            codes = saved.AsInt32Array();
        }
        else if (saved.VariantType == Variant.Type.Array)
        {
            using var legacy = saved.AsGodotArray();
            var parsed = new int[legacy.Count];
            for (int i = 0; i < parsed.Length; i++)
            {
                Variant code = legacy[i];
                if (code.VariantType != Variant.Type.Int || code.AsInt64() is <= 0 or > int.MaxValue)
                    return false;
                parsed[i] = code.AsInt32();
            }
            codes = parsed;
        }
        else
        {
            return false;
        }

        // An empty array is intentional when moving a key away from an action.
        // Malformed values must not erase a working default binding.
        foreach (int code in codes)
            if (code <= 0 || !Enum.IsDefined((Key)code)) return false;
        return true;
    }

    public void apply_all()
    {
        foreach (Variant cat in new GArray(DEFAULTS.Keys))
        {
            _apply_category(VStr(cat));
        }
    }

    public void _apply_category(string category)
    {
        string _m3 = category;
        if (_m3 == "display")
        {
            _apply_display();
        }
        else if (_m3 == "graphics")
        {
            _apply_graphics();
        }
        else if (_m3 == "audio")
        {
            _apply_audio();
        }
        else if (_m3 == "controls")
        {
            _apply_to_active_scene();
        }
        else if (_m3 == "accessibility")
        {
            _apply_accessibility();
        }
        else if (_m3 == "gameplay")
        {
            _apply_to_active_scene();
        }
    }

    public void _apply_display() => ApplyDisplay(applyWindow: true);

    private void ApplyDisplay(bool applyWindow)
    {
        if ((DisplayServer.GetName() == "headless"))
        {
            return;
        }
        SceneTree st = _scene_tree();
        Window root_win = ((st != null) ? st.Root : null);
        bool is_embedded_win = (((((root_win != null) && root_win.IsEmbedded())) || Engine.IsEmbeddedInEditor()) || ((Array.IndexOf(OS.GetCmdlineArgs(), "--wid") >= 0)));
        if (!is_embedded_win && applyWindow)
        {
            int mode = VInt(get_value("display", "window_mode", 0));
            DisplayServer.WindowMode cur_mode = DisplayServer.WindowGetMode();
            bool cur_borderless = DisplayServer.WindowGetFlag(DisplayServer.WindowFlags.Borderless);
            int _m4 = mode;
            if (_m4 == 0)
            {
                if (cur_borderless)
                {
                    DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
                }
                if ((cur_mode != DisplayServer.WindowMode.Windowed))
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                }
                int res_idx = clampi(VInt(get_value("display", "resolution_index", DefaultResolutionIndex)), 0, (RESOLUTIONS.Count - 1));
                Vector2I target_size = RESOLUTIONS[res_idx];
                if ((DisplayServer.WindowGetSize() != target_size))
                {
                    DisplayServer.WindowSetSize(target_size);
                }
            }
            else if (_m4 == 1)
            {
                if (cur_borderless)
                {
                    DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
                }
                if ((cur_mode != DisplayServer.WindowMode.Fullscreen))
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
                }
            }
            else if (_m4 == 2)
            {
                if (!(cur_borderless))
                {
                    DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
                }
                if ((cur_mode != DisplayServer.WindowMode.Fullscreen))
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
                }
            }
        }
        if (!is_embedded_win)
        {
            bool vsync = VBool(get_value("display", "vsync", false));
            DisplayServer.VSyncMode target_vsync = (vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
            if ((DisplayServer.WindowGetVsyncMode() != target_vsync))
            {
                DisplayServer.WindowSetVsyncMode(target_vsync);
            }
        }
        int fps = VInt(get_value("display", "max_fps", 0));
        Engine.MaxFps = maxi(0, fps);
        _apply_ui_scale();
    }

    public SceneTree _scene_tree()
    {
        if (IsInsideTree())
        {
            return GetTree();
        }
        return (Engine.GetMainLoop() as SceneTree);
    }

    public void _apply_ui_scale()
    {
        SceneTree st = _scene_tree();
        if (((st == null) || (st.Root == null)))
        {
            return;
        }
        float ui_s = clampf(VFloat(get_value("display", "ui_scale", 1.0f)), 0.80f, 1.35f);
        float txt_s = clampf(VFloat(get_value("accessibility", "text_scale", 1.0f)), 0.85f, 1.25f);
        st.Root.ContentScaleFactor = clampf((ui_s * txt_s), 0.80f, 1.40f);
    }

    public void _apply_graphics()
    {
        SceneTree st = _scene_tree();
        if (((st != null) && (st.Root != null)))
        {
            int q_idx = clampi(VInt(get_value("graphics", "quality_preset", 0)), 0, (QUALITY_PRESETS.Count - 1));
            GDict preset = QUALITY_PRESETS[q_idx];
            float target_scale = VFloat(preset["render_scale"]);
            Viewport.Scaling3DModeEnum target_mode = (Viewport.Scaling3DModeEnum)VInt(preset["scaling_mode"]);
            string renderer_method = VStr(ProjectSettings.GetSetting("rendering/renderer/rendering_method", "mobile"));
            if (((renderer_method != "forward_plus") && (target_mode == Viewport.Scaling3DModeEnum.Fsr)))
            {
                target_mode = Viewport.Scaling3DModeEnum.Bilinear;
            }
            Viewport.Msaa msaa_val = (Viewport.Msaa)VInt(preset["msaa"]);
            Viewport.ScreenSpaceAAEnum screen_aa = (VBool(preset["fxaa"]) ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled);
            Variant custom_msaa = get_value("graphics", "msaa", -1);
            if (((custom_msaa.VariantType != Variant.Type.Nil) && (VInt(custom_msaa) != VInt(preset["msaa_idx"]))))
            {
                msaa_val = (Viewport.Msaa)(clampi(VInt(custom_msaa), 0, 3));
                if ((msaa_val != Viewport.Msaa.Disabled))
                {
                    screen_aa = Viewport.ScreenSpaceAAEnum.Disabled;
                }
            }
            st.Root.Scaling3DScale = target_scale;
            st.Root.Scaling3DMode = target_mode;
            st.Root.Msaa3D = msaa_val;
            st.Root.ScreenSpaceAA = screen_aa;
            if (((st.CurrentScene != null) && st.CurrentScene.IsInsideTree()))
            {
                Viewport vp = st.CurrentScene.GetViewport();
                if (((vp != null) && (vp != st.Root)))
                {
                    vp.Scaling3DScale = target_scale;
                    vp.Scaling3DMode = target_mode;
                    vp.Msaa3D = msaa_val;
                    vp.ScreenSpaceAA = screen_aa;
                }
            }
        }
        _apply_to_active_scene();
    }

    public void _apply_audio()
    {
        int master_idx = AudioServer.GetBusIndex("Master");
        if ((master_idx < 0))
        {
            return;
        }
        bool muted = VBool(get_value("audio", "muted", false));
        bool mute_unfocused = VBool(get_value("audio", "mute_unfocused", true));
        bool should_mute = (muted || ((mute_unfocused && !(_window_focused))));
        AudioServer.SetBusMute(master_idx, should_mute);
        float master_v = clampf((VFloat(get_value("audio", "master_volume", 85.0f)) / 100.0f), 0.0f, 1.0f);
        AudioServer.SetBusVolumeDb(master_idx, linear_to_db(maxf(master_v, 0.0001f)));
    }

    public void _apply_accessibility()
    {
        _apply_ui_scale();
        _apply_to_active_scene();
    }

    // Both the authored cave scene and the procedural vault can arrive
    // after settings have been applied. Keep only those two keys in sync
    // rather than scanning every light or waking up the whole world.
    private const string CaveKeys = "cave_sky_shadow_keys";
    private bool _useCaveShadowMaps;

    public void _on_tree_node_added(Node node)
    {
        if (node is SpotLight3D spot &&
            (spot.Name == "SkylightKeySpot" || spot.Name == "RatVaultSkylightSpot"))
        {
            if (!spot.IsInGroup(CaveKeys)) spot.AddToGroup(CaveKeys);
            spot.ShadowEnabled = _useCaveShadowMaps;
        }
        SceneTree st = _scene_tree();
        if (((st != null) && (node == st.CurrentScene)))
        {
            CallDeferred("_apply_to_active_scene");
        }
    }

    public void _apply_to_active_scene()
    {
        SceneTree st = _scene_tree();
        if ((st == null))
        {
            return;
        }
        Node scene = st.CurrentScene;
        if (((scene == null) || !(is_instance_valid(scene))))
        {
            return;
        }
        ulong scene_id = scene.GetInstanceId();
        bool is_scene_first_run = (((ulong)_last_applied_scene_id != scene_id));
        _last_applied_scene_id = (int)(scene_id);
        int q_idx = clampi(VInt(get_value("graphics", "quality_preset", 0)), 0, (QUALITY_PRESETS.Count - 1));
        GDict preset = QUALITY_PRESETS[q_idx];
        float jiggle = VFloat(get_value("graphics", "jiggle_strength", 1.0f));
        if (VBool(get_value("accessibility", "reduce_motion", false)))
        {
            jiggle = minf(jiggle, 0.35f);
        }
        bool has_time_weather = scene.GetNodeOrNull("WorldTimeWeather") != null;
        float night = !has_time_weather && VBool(get_value("gameplay", "night_mode", false)) ? 1.0f : 0.0f;
        float sens = VFloat(get_value("controls", "mouse_sensitivity", 0.007f));
        float zoom_spd = VFloat(get_value("controls", "zoom_speed", 0.30f));
        float grass_mult = VFloat(get_value("graphics", "grass_density", preset["grass_mult"]));
        int shadow_q = VInt(get_value("graphics", "shadow_quality", preset["shadow_idx"]));
        bool low_lod = ((q_idx == 0));
        // Low uses camera-local, instanced ground shadows instead of a
        // second render of the terrain. Off disables this layer too. Higher
        // presets and an explicit higher shadow override keep their cascades.
        bool groundOnly = low_lod && shadow_q == 1;
        scene.GetNodeOrNull<WorldEcosystem>("WorldEcosystem")?.SetGroundShadows(groundOnly);
        _useCaveShadowMaps = shadow_q > 0 && !groundOnly;
        foreach (var key in st.GetNodesInGroup(CaveKeys))
            if (key is SpotLight3D spot) spot.ShadowEnabled = _useCaveShadowMaps;
        SlimeProps props = (scene.GetNodeOrNull("Ecosystem") as SlimeProps);
        if ((props != null))
        {
            foreach (Slime s in props.registered_slimes)
            {
                if (is_instance_valid(s))
                {
                    s.set_shader_param("uJiggleStrength", jiggle);
                    s.set_shader_param("uNightMode", night);
                    s.force_low_lod = low_lod;
                    s._lod_timer = 0.0f;
                    s._update_lod(0.0f);
                }
            }
        }
        Slime player_slime = (scene.GetNodeOrNull("Slime") as Slime);
        if ((player_slime != null))
        {
            player_slime.set_shader_param("uJiggleStrength", jiggle);
            player_slime.set_shader_param("uNightMode", night);
            player_slime.force_low_lod = low_lod;
            player_slime._lod_timer = 0.0f;
            player_slime._update_lod(0.0f);
        }
        OrbitCamera cam_rig = (scene.GetNodeOrNull("CameraRig") as OrbitCamera);
        if ((cam_rig != null))
        {
            if ((cam_rig.Get("drag_sensitivity").VariantType != Variant.Type.Nil))
            {
                cam_rig.drag_sensitivity = sens;
            }
            if ((cam_rig.Get("zoom_step").VariantType != Variant.Type.Nil))
            {
                cam_rig.zoom_step = zoom_spd;
            }
            if ((cam_rig.Get("invert_y").VariantType != Variant.Type.Nil))
            {
                cam_rig.invert_y = VBool(get_value("controls", "invert_y", false));
            }
        }
        SlimeHud hud = (scene.GetNodeOrNull("HudLayer/Hud") as SlimeHud);
        if ((hud == null))
        {
            hud = (scene.GetNodeOrNull("CanvasLayer/HUD") as SlimeHud);
        }
        hud?.ConfigureAreaTitles(VBool(get_value("gameplay", "show_area_titles", true)),
                                 VBool(get_value("accessibility", "reduce_motion", false)));
        DirectionalLight3D sun = (scene.GetNodeOrNull("Sun") as DirectionalLight3D);
        if ((sun != null))
        {
            // Low + Near uses the ground layer above. Higher explicit
            // shadow settings remain independent of the render scale.
            int presetShadow = VInt(preset["shadow_idx"]);
            var shadowProfile = shadow_q == presetShadow ? preset :
                QUALITY_PRESETS[Mathf.Clamp(shadow_q, 0, QUALITY_PRESETS.Count-1)];
            sun.ShadowEnabled = shadow_q > 0 && VBool(shadowProfile["shadow_enabled"]);
            sun.DirectionalShadowMaxDistance = VFloat(shadowProfile["shadow_distance"]);
            sun.DirectionalShadowMode = (DirectionalLight3D.ShadowMode)VInt(shadowProfile["shadow_splits"]);
            sun.DirectionalShadowFadeStart = .74f;
            sun.ShadowNormalBias = 1.32f;
            sun.ShadowBias = .115f;
            sun.ShadowBlur = .72f;
            if (!(has_time_weather))
            {
                float day_sun_energy = 1.38f;
                sun.LightEnergy = lerpf(day_sun_energy, 0.34f, night);
            }
        }
        WorldEnvironment world_env = (scene.GetNodeOrNull("WorldEnvironment") as WorldEnvironment);
        if (((world_env != null) && IsTruthy(world_env.Environment)))
        {
            Godot.Environment env = world_env.Environment;
            if (!(has_time_weather))
            {
                Color day_amb = new Color(0.76f, 0.85f, 0.98f, 1.0f);
                Color night_amb = new Color(0.28f, 0.48f, 0.78f, 1.0f);
                env.AmbientLightColor = day_amb.Lerp(night_amb, night);
                float day_amb_energy = 0.56f;
                env.AmbientLightEnergy = lerpf(day_amb_energy, 0.42f, night);
            }
            env.GlowEnabled = ((q_idx > 0));
            bool dof_enabled = DBool(preset, "dof_far", false);
            CameraAttributesPractical cap = (world_env.CameraAttributes as CameraAttributesPractical);
            if (((cap == null) && dof_enabled))
            {
                cap = new CameraAttributesPractical();
                world_env.CameraAttributes = cap;
            }
            if ((cap != null))
            {
                cap.DofBlurFarEnabled = dof_enabled;
                if (dof_enabled)
                {
                    cap.DofBlurFarDistance = 180.0f;
                    cap.DofBlurFarTransition = 80.0f;
                }
            }
        }
        Node terrain = scene.GetNodeOrNull("TerrainScene");
        if ((terrain != null))
        {
            _apply_terrain_visibility_ranges(terrain, preset);
            if ((terrain.Get("grass_count").VariantType != Variant.Type.Nil))
            {
                int current_grass = VInt(terrain.Get("grass_count"));
                int authored_base = VInt(terrain.GetMeta("authored_grass_count", -1));
                if ((authored_base < 0))
                {
                    authored_base = current_grass;
                    terrain.SetMeta("authored_grass_count", authored_base);
                }
                int target_grass = (int)(round(((float)(authored_base) * grass_mult)));
                if (is_scene_first_run)
                {
                    if ((current_grass != target_grass))
                    {
                        _fast_update_terrain_grass(terrain, target_grass);
                    }
                }
                else
                {
                    if ((current_grass != target_grass))
                    {
                        _fast_update_terrain_grass(terrain, target_grass);
                    }
                }
            }
        }
    }

    // Keep startup, terrain rebuilds and live quality changes on the same range.
    // On desktop Low, retain the authored 50 m so the inexpensive distant tufts
    // fill the next field, not just the patch containing the camera.
    internal static float GrassVisibilityDistance(GDict preset)
    {
        return clampf(DFloat(preset, "vis_grass", 160.0f) * 0.56f, 50.0f, 95.0f);
    }

    public void _apply_terrain_visibility_ranges(Node terrain, GDict preset)
    {
        float vis_grass = GrassVisibilityDistance(preset);
        float vis_trees_3d = DFloat(preset, "vis_trees_3d", 115.0f);
        float vis_trees = DFloat(preset, "vis_trees", 420.0f);
        float vis_rocks = DFloat(preset, "vis_rocks", 450.0f);
        float vis_veg = DFloat(preset, "vis_veg", 400.0f);
        if ((terrain.Get("_active_grass_vis_end").VariantType != Variant.Type.Nil))
        {
            terrain.Set("_active_grass_vis_end", vis_grass);
        }
        void apply_group_range(Node node, float range_val)
        {
            if ((node is GeometryInstance3D))
            {
                GeometryInstance3D gi = (((GeometryInstance3D)node) as GeometryInstance3D);
                float hd = VFloat(gi.GetMeta("half_diag", 0.0f));
                gi.VisibilityRangeEnd = ((range_val > 0.0f) ? ((range_val + hd)) : 0.0f);
            }
            foreach (Node child in node.GetChildren())
            {
                if ((child is GeometryInstance3D))
                {
                    GeometryInstance3D gi = (((GeometryInstance3D)child) as GeometryInstance3D);
                    float hd = VFloat(gi.GetMeta("half_diag", 0.0f));
                    gi.VisibilityRangeEnd = ((range_val > 0.0f) ? ((range_val + hd)) : 0.0f);
                }
            }
        }
        Node grass_node = terrain.GetNodeOrNull("Grass");
        if ((grass_node != null))
        {
            apply_group_range(grass_node, vis_grass);
        }
        Node wispy_node = terrain.GetNodeOrNull("GrassWispy");
        if ((wispy_node != null))
        {
            apply_group_range(wispy_node, vis_grass);
        }
        Node trees_node = terrain.GetNodeOrNull("Trees");
        if ((trees_node != null))
        {
            foreach (Node child in trees_node.GetChildren())
            {
                foreach (Node sub in child.GetChildren())
                {
                    if ((sub is GeometryInstance3D))
                    {
                        GeometryInstance3D gi = (((GeometryInstance3D)sub) as GeometryInstance3D);
                        float hd = VFloat(gi.GetMeta("half_diag", 0.0f));
                        if (((GeometryInstance3D)sub).Name.ToString().StartsWith("ImpostorChunk_"))
                        {
                            gi.VisibilityRangeBegin = ((vis_trees_3d > 0.0f) ? vis_trees_3d : 0.0f);
                            gi.VisibilityRangeBeginMargin = 10.0f;
                            gi.VisibilityRangeEnd = ((vis_trees > 0.0f) ? ((vis_trees + hd)) : 0.0f);
                            gi.VisibilityRangeEndMargin = 25.0f;
                        }
                        else if (((GeometryInstance3D)sub).Name.ToString().StartsWith("Chunk_"))
                        {
                            gi.VisibilityRangeBegin = 0.0f;
                            gi.VisibilityRangeBeginMargin = 0.0f;
                            gi.VisibilityRangeEnd = ((vis_trees_3d > 0.0f) ? ((vis_trees_3d + hd)) : (vis_trees + hd));
                            gi.VisibilityRangeEndMargin = 10.0f;
                        }
                    }
                }
            }
        }
        Node rocks_node = terrain.GetNodeOrNull("Rocks");
        if ((rocks_node != null))
        {
            foreach (Node child in rocks_node.GetChildren())
            {
                apply_group_range(child, vis_rocks);
            }
        }
        Node veg_node = terrain.GetNodeOrNull("Vegetation");
        if ((veg_node != null))
        {
            foreach (Node child in veg_node.GetChildren())
            {
                apply_group_range(child, vis_veg);
            }
        }
        Node village_node = terrain.GetNodeOrNull("Village");
        if ((village_node != null))
        {
            _apply_recursive_vis_range(village_node, vis_trees);
        }
    }

    public void _apply_recursive_vis_range(Node node, float range_val)
    {
        if (((node is GeometryInstance3D) && ((GeometryInstance3D)node).HasMeta("base_vis_range")))
        {
            float base_r = VFloat(((GeometryInstance3D)node).GetMeta("base_vis_range"));
            ((((GeometryInstance3D)node) as GeometryInstance3D)).VisibilityRangeEnd = ((range_val > 0.0f) ? minf(base_r, (range_val + 38.0f)) : base_r);
        }
        foreach (Node child in node.GetChildren())
        {
            _apply_recursive_vis_range(child, range_val);
        }
    }

    public void _fast_update_terrain_grass(Node terrain, int target_grass)
    {
        terrain.Set("grass_count", target_grass);
        if ((terrain.Get("_rebuild_pending").VariantType != Variant.Type.Nil))
        {
            terrain.Set("_rebuild_pending", false);
        }
        MultiMeshInstance3D grass_node = (terrain.GetNodeOrNull("Grass") as MultiMeshInstance3D);
        MultiMeshInstance3D wispy_node = (terrain.GetNodeOrNull("GrassWispy") as MultiMeshInstance3D);
        if (((grass_node != null) || (wispy_node != null)))
        {
            if ((terrain.Get("_cached_grass_data").VariantType != Variant.Type.Nil))
            {
                GDict cache_dict = VDict(terrain.Get("_cached_grass_data"));
                if ((cache_dict != null))
                {
                    cache_dict.Clear();
                }
            }
            int q_idx = clampi(VInt(get_value("graphics", "quality_preset", 0)), 0, (QUALITY_PRESETS.Count - 1));
            GDict preset = QUALITY_PRESETS[q_idx];
            if ((terrain.Get("_active_grass_vis_end").VariantType != Variant.Type.Nil))
            {
                float grass_vis_end = GrassVisibilityDistance(preset);
                terrain.Set("_active_grass_vis_end", grass_vis_end);
            }
            if (((grass_node != null) && terrain.HasMethod("_build_grass_multimesh")))
            {
                grass_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                terrain.Call("_build_grass_multimesh", grass_node, true);
            }
            if (((wispy_node != null) && terrain.HasMethod("_build_grass_wispy_multimesh")))
            {
                wispy_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                terrain.Call("_build_grass_wispy_multimesh", wispy_node, true);
            }
        }
    }

    public void _setup_ui_sound_bank()
    {
        for (int i = 0; i < 4; i++)
        {
            AudioStreamPlayer p = new AudioStreamPlayer();
            p.Bus = "Master";
            AddChild(p);
            _audio_players.Add(p);
        }
        _sound_bank["hover"] = _synth_tone(520.0f, 660.0f, 0.045f, 0.18f);
        _sound_bank["click"] = _synth_tone(440.0f, 780.0f, 0.075f, 0.32f);
        _sound_bank["tab"] = _synth_tone(480.0f, 620.0f, 0.060f, 0.25f);
        _sound_bank["back"] = _synth_tone(540.0f, 340.0f, 0.080f, 0.28f);
        _sound_bank["poke"] = _synth_jelly_boing(290.0f, 580.0f, 0.16f, 0.38f);
        _sound_bank["jump"] = _synth_jelly_boing(240.0f, 620.0f, 0.18f, 0.36f);
        _sound_bank["confirm"] = _synth_jelly_boing(380.0f, 860.0f, 0.20f, 0.40f);
    }

    public void play_ui_sound(string kind)
    {
        if ((DisplayServer.GetName() == "headless"))
        {
            return;
        }
        if (VBool(get_value("audio", "muted", false)))
        {
            return;
        }
        if ((!(_sound_bank.ContainsKey(kind)) || (_audio_players.Count == 0)))
        {
            return;
        }
        float ui_vol = clampf((VFloat(get_value("audio", "ui_volume", 80.0f)) / 100.0f), 0.0f, 1.0f);
        float master_vol = clampf((VFloat(get_value("audio", "master_volume", 85.0f)) / 100.0f), 0.0f, 1.0f);
        float combined = (ui_vol * master_vol);
        if ((combined <= 0.005f))
        {
            return;
        }
        AudioStreamPlayer p = _audio_players[(_audio_idx % _audio_players.Count)];
        _audio_idx += 1;
        p.Stream = VObj<AudioStream>(_sound_bank[kind]);
        p.VolumeDb = linear_to_db(combined);
        p.PitchScale = randf_range(0.96f, 1.04f);
        p.Play();
    }

    public AudioStreamWav _synth_tone(float f_start, float f_end, float duration, float amp)
    {
        int mix_rate = 22050;
        int samples = (int)((duration * (float)(mix_rate)));
        var bytes = new List<byte>();
        ResizeList(bytes, (samples * 2));
        float phase = 0.0f;
        for (int i = 0; i < samples; i++)
        {
            float t = ((float)(i) / (float)(maxi((samples - 1), 1)));
            float freq = lerpf(f_start, f_end, pow(t, 0.7f));
            phase += ((TAU * freq) / (float)(mix_rate));
            float env = (sin(((minf((t / 0.12f), 1.0f) * PI) * 0.5f)) * pow((1.0f - t), 1.8f));
            float sig = (((((sin(phase) * 0.8f) + (sin((phase * 2.0f)) * 0.2f))) * amp) * env);
            int pcm = clampi((int)((sig * 32767.0f)), -32768, 32767);
            bytes[(i * 2)] = (byte)((pcm & 0xFF));
            bytes[((i * 2) + 1)] = (byte)((((pcm >> 8)) & 0xFF));
        }
        AudioStreamWav wav = new AudioStreamWav();
        wav.Format = AudioStreamWav.FormatEnum.Format16Bits;
        wav.MixRate = mix_rate;
        wav.Stereo = false;
        wav.Data = bytes.ToArray();
        return wav;
    }

    public AudioStreamWav _synth_jelly_boing(float f_base, float f_peak, float duration, float amp)
    {
        int mix_rate = 22050;
        int samples = (int)((duration * (float)(mix_rate)));
        var bytes = new List<byte>();
        ResizeList(bytes, (samples * 2));
        float phase = 0.0f;
        for (int i = 0; i < samples; i++)
        {
            float t = ((float)(i) / (float)(maxi((samples - 1), 1)));
            float wobble = (sin(((t * TAU) * 4.5f)) * exp((-t * 3.0f)));
            float freq = lerpf(f_base, f_peak, clampf(((t * 1.4f) + (wobble * 0.35f)), 0.0f, 1.0f));
            phase += ((TAU * freq) / (float)(mix_rate));
            float env = (sin(((minf((t / 0.08f), 1.0f) * PI) * 0.5f)) * pow((1.0f - t), 1.5f));
            float sig = (((((sin(phase) * 0.75f) + (sin((phase * 1.5f)) * 0.25f))) * amp) * env);
            int pcm = clampi((int)((sig * 32767.0f)), -32768, 32767);
            bytes[(i * 2)] = (byte)((pcm & 0xFF));
            bytes[((i * 2) + 1)] = (byte)((((pcm >> 8)) & 0xFF));
        }
        AudioStreamWav wav = new AudioStreamWav();
        wav.Format = AudioStreamWav.FormatEnum.Format16Bits;
        wav.MixRate = mix_rate;
        wav.Stereo = false;
        wav.Data = bytes.ToArray();
        return wav;
    }
}
