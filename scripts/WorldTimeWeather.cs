using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WorldTimeWeather : Node
{
    public enum WeatherState
    {
        CLEAR = 0,
        CLOUDY = 1,
        LIGHT_RAIN = 2,
        HEAVY_RAIN = 3,
        CLEARING = 4,
    }
    [Export]
    public float cycle_duration_sec = 720.0f;
    [Export(PropertyHint.Range, "0.0,1.0")]
    public float time_of_day = 0.42f;
    [Export]
    public bool paused_time = false;
    [Export]
    public string time_mode = "dynamic";
    private WeatherProfile __backing_weather_profile;
    [Export]
    public WeatherProfile weather_profile { get => __backing_weather_profile ??= GD.Load<WeatherProfile>("res://resources/default_weather_profile.tres"); set => __backing_weather_profile = value; }
    public WeatherState weather_state = WeatherState.CLEAR;
    public float weather_timer = 115.0f;
    public float weather_wetness = 0.0f;
    public float rain_intensity = 0.0f;
    public float wind_strength = 0.22f;
    public float night_light_strength = 0.0f;
    public bool is_night = false;
    public DirectionalLight3D _sun;
    public WorldEnvironment _world_env;
    public Node _cave_atm;
    public Node _village_root;
    public Node _terrain;
    public Node _settings;
    public GpuParticles3D _rain_particles;
    public AudioStreamPlayer _rain_audio;
    public float _last_village_push = -1.0f;
    public float _last_wetness_push = -1.0f;
    public StandardMaterial3D _rain_streak_mat;
    public float _last_lit_tod = -10.0f;
    public float _last_lit_wet = -10.0f;
    public float _last_lit_rain = -10.0f;
    public float _last_lit_wind = -10.0f;
    public float _last_rain_alpha = -1.0f;
    public float _last_rain_wind = -10.0f;
    public bool _audio_muted = false;
    public float _audio_master_v = 0.8f;
    public float _audio_sfx_v = 0.8f;

    public override void _Ready()
    {
        AddToGroup("world_time_weather");
        Node parent = GetParent();
        if ((parent != null))
        {
            _sun = (parent.GetNodeOrNull("Sun") as DirectionalLight3D);
            _world_env = (parent.GetNodeOrNull("WorldEnvironment") as WorldEnvironment);
            _terrain = parent.GetNodeOrNull("TerrainScene");
        }
        _settings = GetNodeOrNull("/root/SettingsManager");
        if ((_settings != null))
        {
            bool night_pref = VBool(((SlimeSettings)_settings).get_value("gameplay", "night_mode", false));
            string saved_mode = str(((SlimeSettings)_settings).get_value("gameplay", "time_mode", (night_pref ? "night" : "dynamic")));
            set_time_mode(saved_mode);
            if (_settings.HasSignal("settings_changed"))
            {
                _settings.Connect("settings_changed", new Callable(this, "_on_settings_changed"));
            }
        }
        _sync_audio_prefs();
        _apply_sky_shader();
        _build_rain_particles();
        _build_rain_audio();
        _resolve_scene_refs();
        _apply_lighting_and_globals(true);
    }

    public void _sync_audio_prefs()
    {
        if (((_settings != null) && _settings.HasMethod("get_value")))
        {
            _audio_muted = VBool(((SlimeSettings)_settings).get_value("audio", "muted", false));
            _audio_master_v = clampf(VFloat(((SlimeSettings)_settings).get_value("audio", "master_volume", 85.0f)) / 100.0f, 0.0f, 1.0f);
            _audio_sfx_v = clampf(VFloat(((SlimeSettings)_settings).get_value("audio", "sfx_volume", 85.0f)) / 100.0f, 0.0f, 1.0f);
        }
    }

    public void _on_settings_changed(string _category, string key, Variant value)
    {
        if ((key == "night_mode"))
        {
            set_time_mode((VBool(value) ? "night" : "dynamic"));
        }
        else if ((key == "time_mode"))
        {
            set_time_mode(str(value));
        }
        else if ((key == "quality_preset"))
        {
            _update_rain_quality_budget();
        }
        else if ((((key == "sfx_volume") || (key == "master_volume")) || (key == "muted")))
        {
            _sync_audio_prefs();
            _update_rain_audio(0.0f);
        }
    }

    public void set_time_mode(string mode)
    {
        time_mode = mode;
        string _m1 = mode;
        if (_m1 == "day")
        {
            time_of_day = 0.45f;
            paused_time = true;
        }
        else if (_m1 == "dawn")
        {
            time_of_day = 0.26f;
            paused_time = true;
        }
        else if (_m1 == "dusk")
        {
            time_of_day = 0.74f;
            paused_time = true;
        }
        else if (_m1 == "night")
        {
            time_of_day = 0.04f;
            paused_time = true;
        }
        else
        {
            paused_time = false;
        }
        _apply_lighting_and_globals(true);
    }

    public void set_time_of_day(float t)
    {
        time_of_day = fposmod(t, 1.0f);
        _apply_lighting_and_globals(true);
    }

    public void set_weather_state(int state, float duration = 95.0f)
    {
        weather_state = (WeatherState)(clampi(state, 0, 4));
        weather_timer = maxf(duration, 10.0f);
        _apply_lighting_and_globals(true);
    }

    public string get_hour_minute_string()
    {
        int total_mins = ((int)(round((fposmod(time_of_day, 1.0f) * 1440.0f))) % 1440);
        int hh = (int)((total_mins / 60));
        int mm = (total_mins % 60);
        return FormatArgs("%02d:%02d", hh, mm);
    }

    public string get_weather_label()
    {
        WeatherState _m2 = weather_state;
        if (_m2 == WeatherState.CLEAR)
        {
            return "Clear";
        }
        else if (_m2 == WeatherState.CLOUDY)
        {
            return "Cloudy";
        }
        else if (_m2 == WeatherState.LIGHT_RAIN)
        {
            return "Rain";
        }
        else if (_m2 == WeatherState.HEAVY_RAIN)
        {
            return "Storm";
        }
        else if (_m2 == WeatherState.CLEARING)
        {
            return "Clearing";
        }
        return "Clear";
    }

    public string get_phase_label()
    {
        float h = (fposmod(time_of_day, 1.0f) * 24.0f);
        if (((h >= 5.0f) && (h < 7.5f)))
        {
            return "Dawn";
        }
        if (((h >= 7.5f) && (h < 17.0f)))
        {
            return "Day";
        }
        if (((h >= 17.0f) && (h < 19.5f)))
        {
            return "Dusk";
        }
        return "Night";
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if ((((@event is InputEventKey) && ((InputEventKey)@event).IsPressed()) && !(((InputEventKey)@event).IsEcho())))
        {
            InputEventKey k = (((InputEventKey)@event) as InputEventKey);
            if ((k.Keycode == Key.T))
            {
                set_time_of_day((time_of_day + 0.125f));
            }
            else if ((k.Keycode == Key.Y))
            {
                int next_w = ((((int)(weather_state) + 1)) % 4);
                set_weather_state(next_w, 90.0f);
            }
        }
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        bool newly_resolved = false;
        if (((_cave_atm == null) || (_village_root == null)))
        {
            newly_resolved = _resolve_scene_refs();
        }
        if ((!(paused_time) && (cycle_duration_sec > 1.0f)))
        {
            time_of_day = fposmod((time_of_day + (delta / cycle_duration_sec)), 1.0f);
        }
        _tick_weather(delta);
        _apply_lighting_and_globals(newly_resolved);
        _update_rain_particles();
        _update_rain_audio(delta);
    }

    public bool _resolve_scene_refs()
    {
        bool resolved_now = false;
        if ((_terrain != null))
        {
            if (((_village_root == null) || !(is_instance_valid(_village_root))))
            {
                _village_root = _terrain.GetNodeOrNull("Village");
                if ((_village_root != null))
                {
                    resolved_now = true;
                }
            }
            if (((_cave_atm == null) || !(is_instance_valid(_cave_atm))))
            {
                Node cave_sys = _terrain.GetNodeOrNull("Cave");
                if ((cave_sys == null))
                {
                    cave_sys = _terrain.GetNodeOrNull("CaveSystem");
                }
                if ((cave_sys != null))
                {
                    _cave_atm = cave_sys.GetNodeOrNull("CaveAtmosphere");
                    if ((_cave_atm != null))
                    {
                        resolved_now = true;
                    }
                }
            }
        }
        return resolved_now;
    }

    public void _tick_weather(float delta)
    {
        weather_timer -= delta;
        if ((weather_timer <= 0.0f))
        {
            WeatherProfile wp = ((weather_profile != null) ? weather_profile : new WeatherProfile());
            WeatherState _m3 = weather_state;
            if (_m3 == WeatherState.CLEAR)
            {
                weather_state = WeatherState.CLOUDY;
                weather_timer = randf_range(wp.cloudy_duration_range.X, wp.cloudy_duration_range.Y);
            }
            else if (_m3 == WeatherState.CLOUDY)
            {
                if ((randf() < wp.cloudy_to_rain_chance))
                {
                    weather_state = WeatherState.LIGHT_RAIN;
                    weather_timer = randf_range(wp.light_rain_duration_range.X, wp.light_rain_duration_range.Y);
                }
                else
                {
                    weather_state = WeatherState.CLEAR;
                    weather_timer = randf_range(wp.clear_duration_range.X, wp.clear_duration_range.Y);
                }
            }
            else if (_m3 == WeatherState.LIGHT_RAIN)
            {
                if ((randf() < wp.light_to_heavy_chance))
                {
                    weather_state = WeatherState.HEAVY_RAIN;
                    weather_timer = randf_range(wp.heavy_rain_duration_range.X, wp.heavy_rain_duration_range.Y);
                }
                else
                {
                    weather_state = WeatherState.CLEARING;
                    weather_timer = randf_range(wp.clearing_duration_range.X, wp.clearing_duration_range.Y);
                }
            }
            else if (_m3 == WeatherState.HEAVY_RAIN)
            {
                weather_state = WeatherState.CLEARING;
                weather_timer = randf_range((wp.clearing_duration_range.X + 3.0f), (wp.clearing_duration_range.Y + 5.0f));
            }
            else if (_m3 == WeatherState.CLEARING)
            {
                weather_state = WeatherState.CLEAR;
                weather_timer = randf_range((wp.clear_duration_range.X + 15.0f), (wp.clear_duration_range.Y + 25.0f));
            }
        }
        float target_cloud = 0.0f;
        float target_rain = 0.0f;
        float target_wind = 0.20f;
        WeatherState _m4 = weather_state;
        if (_m4 == WeatherState.CLEAR)
        {
            target_cloud = 0.0f;
            target_rain = 0.0f;
            target_wind = 0.18f;
        }
        else if (_m4 == WeatherState.CLOUDY)
        {
            target_cloud = 0.52f;
            target_rain = 0.0f;
            target_wind = 0.36f;
        }
        else if (_m4 == WeatherState.LIGHT_RAIN)
        {
            target_cloud = 0.80f;
            target_rain = 0.55f;
            target_wind = 0.56f;
        }
        else if (_m4 == WeatherState.HEAVY_RAIN)
        {
            target_cloud = 1.0f;
            target_rain = 1.0f;
            target_wind = 0.95f;
        }
        else if (_m4 == WeatherState.CLEARING)
        {
            target_cloud = 0.32f;
            target_rain = 0.0f;
            target_wind = 0.30f;
        }
        rain_intensity = move_toward(rain_intensity, target_rain, (delta * 0.24f));
        wind_strength = move_toward(wind_strength, target_wind, (delta * 0.22f));
        float target_wet = maxf((target_cloud * 0.35f), rain_intensity);
        float wet_rate = ((target_wet >= weather_wetness) ? 0.20f : 0.055f);
        weather_wetness = move_toward(weather_wetness, target_wet, (delta * wet_rate));
    }

    public void _apply_lighting_and_globals(bool force)
    {
        if (!(force))
        {
            float dtod = absf((fposmod(((time_of_day - _last_lit_tod) + 0.5f), 1.0f) - 0.5f));
            if (((((dtod < 0.00015f) && (absf((weather_wetness - _last_lit_wet)) < 0.002f)) && (absf((rain_intensity - _last_lit_rain)) < 0.002f)) && (absf((wind_strength - _last_lit_wind)) < 0.002f)))
            {
                return;
            }
        }
        _last_lit_tod = time_of_day;
        _last_lit_wet = weather_wetness;
        _last_lit_rain = rain_intensity;
        _last_lit_wind = wind_strength;
        RenderingServer.GlobalShaderParameterSet(new StringName("u_time_of_day"), time_of_day);
        RenderingServer.GlobalShaderParameterSet(new StringName("u_weather_wetness"), weather_wetness);
        RenderingServer.GlobalShaderParameterSet(new StringName("u_wind_strength"), wind_strength);
        float sun_angle = (((time_of_day - 0.25f)) * TAU);
        Vector3 sun_vec = new Vector3(cos(sun_angle), sin(sun_angle), 0.34f).Normalized();
        float day_w = smoothstep(-0.08f, 0.22f, sun_vec.Y);
        float twilight = (smoothstep(-0.22f, -0.02f, sun_vec.Y) * ((1.0f - smoothstep(0.04f, 0.28f, sun_vec.Y))));
        is_night = (sun_vec.Y < -0.01f);
        float min_sin_elev = 0.125f;
        Vector3 active_dir = (is_night ? -sun_vec : sun_vec);
        Vector2 horiz = new Vector2(active_dir.X, active_dir.Z);
        if ((horiz.LengthSquared() < 0.001f))
        {
            horiz = new Vector2(0.8f, 0.6f);
        }
        horiz = horiz.Normalized();
        float safe_y = clampf(absf(active_dir.Y), min_sin_elev, 0.96f);
        float h_scale = sqrt(maxf((1.0f - (safe_y * safe_y)), 0.01f));
        Vector3 light_from = new Vector3((horiz.X * h_scale), safe_y, (horiz.Y * h_scale)).Normalized();
        float overcast = weather_wetness;
        float sun_peak = lerpf(1.38f, 0.62f, (overcast * 0.85f));
        float moon_peak = lerpf(0.32f, 0.16f, (overcast * 0.85f));
        float sun_fade = clampf((((sun_vec.Y + 0.02f)) / 0.14f), 0.0f, 1.0f);
        float moon_fade = clampf((((-sun_vec.Y + 0.02f)) / 0.14f), 0.0f, 1.0f);
        float target_dir_energy = (is_night ? (moon_peak * moon_fade) : (sun_peak * sun_fade));
        Color day_col = new Color(1.0f, 0.95f, 0.86f);
        Color dusk_col = new Color(1.0f, 0.66f, 0.38f);
        Color moon_col = new Color(0.62f, 0.76f, 1.0f);
        Color storm_tint = new Color(0.76f, 0.81f, 0.90f);
        Color dir_col = (is_night ? moon_col : day_col.Lerp(dusk_col, (twilight * 0.88f)));
        dir_col = dir_col.Lerp(storm_tint, (overcast * 0.45f));
        if ((_sun != null))
        {
            Basis target_basis = new Transform3D().LookingAt(-light_from, Vector3.Up).Basis;
            _sun.GlobalTransform = new Transform3D(target_basis, _sun.GlobalPosition);
            _sun.LightColor = dir_col;
            _sun.ShadowOpacity = lerpf(0.56f, lerpf(0.84f, 0.45f, overcast), day_w);
        }
        Color night_amb = new Color(0.14f, 0.21f, 0.42f);
        Color dawn_amb = new Color(0.82f, 0.62f, 0.56f);
        Color day_amb = new Color(0.76f, 0.85f, 0.98f);
        Color amb_col = night_amb.Lerp(day_amb, day_w).Lerp(dawn_amb, (twilight * 0.72f));
        amb_col = amb_col.Lerp(new Color(0.46f, 0.52f, 0.60f), (overcast * 0.65f));
        float amb_energy = (lerpf(0.28f, 0.56f, day_w) * lerpf(1.0f, 0.84f, (overcast * 0.5f)));
        float sky_contrib = lerpf(0.30f, 0.58f, day_w);
        float exposure = lerpf(0.96f, 1.06f, day_w);
        Color rain_fog_col = night_amb.Lerp(new Color(0.58f, 0.66f, 0.74f), day_w);
        float rain_fog_density = (0.0022f * rain_intensity);
        if (((_cave_atm != null) && _cave_atm.HasMethod("set_outdoor_baseline")))
        {
            _cave_atm.Call("set_outdoor_baseline", target_dir_energy, amb_col, amb_energy, sky_contrib, exposure, rain_fog_col, rain_fog_density);
        }
        else
        {
            if ((_sun != null))
            {
                _sun.LightEnergy = target_dir_energy;
            }
            if (((_world_env != null) && (_world_env.Environment != null)))
            {
                Godot.Environment env = _world_env.Environment;
                env.AmbientLightColor = amb_col;
                env.AmbientLightEnergy = amb_energy;
                env.AmbientLightSkyContribution = sky_contrib;
                env.TonemapExposure = exposure;
                if ((rain_fog_density > 0.0001f))
                {
                    env.FogEnabled = true;
                    env.FogMode = Godot.Environment.FogModeEnum.Exponential;
                    env.FogLightColor = rain_fog_col;
                    env.FogDensity = rain_fog_density;
                }
                else
                {
                    env.FogEnabled = false;
                }
            }
        }
        night_light_strength = clampf(maxf(smoothstep(0.18f, -0.06f, sun_vec.Y), (rain_intensity * 0.45f)), 0.0f, 1.0f);
        if (((force || (absf((night_light_strength - _last_village_push)) > 0.015f)) || (absf((weather_wetness - _last_wetness_push)) > 0.025f)))
        {
            _last_village_push = night_light_strength;
            _last_wetness_push = weather_wetness;
            if (((_village_root != null) && is_instance_valid(_village_root)))
            {
                VillageBuilder.update_night_lights(_village_root, night_light_strength, weather_wetness);
            }
        }
    }

    public void _apply_sky_shader()
    {
        if (((_world_env == null) || (_world_env.Environment == null)))
        {
            return;
        }
        Shader sky_shader = (GD.Load("res://terrain/world_sky.gdshader") as Shader);
        if ((sky_shader == null))
        {
            return;
        }
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = sky_shader;
        Sky sky = new Sky();
        sky.SkyMaterial = mat;
        sky.RadianceSize = Sky.RadianceSizeEnum.Size128;
        sky.ProcessMode = Sky.ProcessModeEnum.Incremental;
        _world_env.Environment.Sky = sky;
        _world_env.Environment.BackgroundMode = Godot.Environment.BGMode.Sky;
    }

    public void _build_rain_particles()
    {
        GpuParticles3D gp = new GpuParticles3D();
        gp.Name = "RainVolume";
        gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        gp.Emitting = false;
        gp.Amount = 1400;
        gp.Lifetime = 0.85f;
        gp.Preprocess = 0.25f;
        gp.VisibilityAabb = new Aabb(new Vector3(-28.0f, -24.0f, -28.0f), new Vector3(56.0f, 48.0f, 56.0f));
        ParticleProcessMaterial pmat = new ParticleProcessMaterial();
        pmat.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        pmat.EmissionBoxExtents = new Vector3(20.0f, 2.0f, 20.0f);
        pmat.Direction = new Vector3(0.12f, -1.0f, 0.05f);
        pmat.Spread = 4.0f;
        pmat.InitialVelocityMin = 24.0f;
        pmat.InitialVelocityMax = 31.0f;
        pmat.Gravity = new Vector3(0.0f, -9.8f, 0.0f);
        gp.ProcessMaterial = pmat;
        QuadMesh mesh = new QuadMesh();
        mesh.Size = new Vector2(0.032f, 0.92f);
        _rain_streak_mat = new StandardMaterial3D();
        _rain_streak_mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        _rain_streak_mat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        _rain_streak_mat.AlbedoColor = new Color(0.76f, 0.86f, 0.98f, 0.34f);
        _rain_streak_mat.BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY;
        _rain_streak_mat.NoDepthTest = false;
        mesh.Material = _rain_streak_mat;
        gp.DrawPass1 = mesh;
        AddChild(gp);
        _rain_particles = gp;
        _update_rain_quality_budget();
    }

    public void _update_rain_quality_budget()
    {
        if ((_rain_particles == null))
        {
            return;
        }
        int q_idx = 1;
        if (((_settings != null) && _settings.HasMethod("get_value")))
        {
            q_idx = VInt(((SlimeSettings)_settings).get_value("graphics", "quality_preset", 1));
        }
        int _m5 = q_idx;
        if (_m5 == 0)
        {
            _rain_particles.Amount = 420;
        }
        else if (_m5 == 1)
        {
            _rain_particles.Amount = 900;
        }
        else if (_m5 == 2)
        {
            _rain_particles.Amount = 1400;
        }
        else
        {
            _rain_particles.Amount = 2000;
        }
    }

    public void _update_rain_particles()
    {
        if ((_rain_particles == null))
        {
            return;
        }
        float cave_f = 0.0f;
        if (_cave_atm != null)
        {
            Variant v = _cave_atm.Get("_cave_factor");
            if ((v.VariantType != Variant.Type.Nil))
            {
                cave_f = maxf(VFloat(v), 0.0f);
            }
        }
        float eff_rain = (rain_intensity * ((1.0f - smoothstep(0.18f, 0.55f, cave_f))));
        if ((eff_rain <= 0.03f))
        {
            if (_rain_particles.Emitting)
            {
                _rain_particles.Emitting = false;
            }
            return;
        }
        if (!(_rain_particles.Emitting))
        {
            _rain_particles.Emitting = true;
        }
        _rain_particles.AmountRatio = clampf(eff_rain, 0.05f, 1.0f);
        if ((_rain_streak_mat != null))
        {
            float target_a = lerpf(0.14f, 0.38f, eff_rain);
            if ((absf((target_a - _last_rain_alpha)) > 0.004f))
            {
                _last_rain_alpha = target_a;
                _rain_streak_mat.AlbedoColor = _rain_streak_mat.AlbedoColor with { A = target_a };
            }
        }
        Viewport vp = GetViewport();
        Camera3D cam = ((vp != null) ? vp.GetCamera3D() : null);
        if ((cam != null))
        {
            Vector3 fwd = -cam.GlobalTransform.Basis.Z;
            fwd.Y = 0.0f;
            if ((fwd.LengthSquared() > 0.001f))
            {
                fwd = fwd.Normalized();
            }
            else
            {
                fwd = Vector3.Forward;
            }
            _rain_particles.GlobalPosition = ((cam.GlobalPosition + (fwd * 12.0f)) + new Vector3(0.0f, 14.0f, 0.0f));
        }
        if ((absf((wind_strength - _last_rain_wind)) > 0.004f))
        {
            _last_rain_wind = wind_strength;
            ParticleProcessMaterial pmat = (_rain_particles.ProcessMaterial as ParticleProcessMaterial);
            if ((pmat != null))
            {
                pmat.Direction = new Vector3((0.28f * wind_strength), -1.0f, (0.14f * wind_strength)).Normalized();
            }
        }
    }

    public void _build_rain_audio()
    {
        int sample_rate = 22050;
        int count = (int)((sample_rate * 2.5f));
        var data = new List<byte>();
        ResizeList(data, (count * 2));
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(424291);
        float lp1 = 0.0f;
        float lp2 = 0.0f;
        var vals = new List<float>();
        ResizeList(vals, count);
        for (int i = 0; i < count; i++)
        {
            float w = rng.RandfRange(-1.0f, 1.0f);
            lp1 = ((lp1 * 0.84f) + (w * 0.16f));
            lp2 = ((lp2 * 0.94f) + (lp1 * 0.06f));
            float patters = ((rng.Randf() < 0.018f) ? ((rng.RandfRange(-1.0f, 1.0f) * 0.25f)) : 0.0f);
            vals[i] = clampf((((lp2 * 2.6f) + (lp1 * 0.45f)) + patters), -0.95f, 0.95f);
        }
        int seam = 2000;
        for (int i = 0; i < seam; i++)
        {
            float t = ((float)(i) / (float)(seam));
            int end_i = ((count - seam) + i);
            float blended = lerpf(vals[end_i], vals[i], t);
            vals[i] = blended;
            vals[end_i] = blended;
        }
        for (int i = 0; i < count; i++)
        {
            int s = clampi((int)((vals[i] * 32767.0f)), -32768, 32767);
            data[(i * 2)] = (byte)((s & 0xFF));
            data[((i * 2) + 1)] = (byte)((((s >> 8)) & 0xFF));
        }
        AudioStreamWav wav = new AudioStreamWav();
        wav.Format = AudioStreamWav.FormatEnum.Format16Bits;
        wav.MixRate = sample_rate;
        wav.Stereo = false;
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0;
        wav.LoopEnd = Mathf.Max(1, count - 4);
        wav.Data = data.ToArray();
        _rain_audio = new AudioStreamPlayer();
        _rain_audio.Name = "RainAmbience";
        _rain_audio.Stream = wav;
        _rain_audio.VolumeDb = -80.0f;
        AddChild(_rain_audio);
    }

    public void _update_rain_audio(float _delta)
    {
        if ((_rain_audio == null))
        {
            return;
        }
        if (((rain_intensity <= 0.001f) || _audio_muted))
        {
            if (_rain_audio.Playing)
            {
                _rain_audio.Stop();
            }
            return;
        }
        float cave_f = 0.0f;
        if (_cave_atm != null)
        {
            Variant v = _cave_atm.Get("_cave_factor");
            if ((v.VariantType != Variant.Type.Nil))
            {
                cave_f = maxf(VFloat(v), 0.0f);
            }
        }
        float eff = (((rain_intensity * ((1.0f - (cave_f * 0.72f)))) * _audio_master_v) * _audio_sfx_v);
        if ((eff <= 0.02f))
        {
            if (_rain_audio.Playing)
            {
                _rain_audio.Stop();
            }
            return;
        }
        if (!(_rain_audio.Playing))
        {
            _rain_audio.Play();
        }
        _rain_audio.VolumeDb = linear_to_db(clampf((eff * 0.42f), 0.001f, 1.0f));
    }
}
