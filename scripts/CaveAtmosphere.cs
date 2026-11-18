using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class CaveAtmosphere : Node
{
    private AtmosphereProfile __backing_atmosphere_profile;
    [Export]
    public AtmosphereProfile atmosphere_profile { get => __backing_atmosphere_profile ??= GD.Load<AtmosphereProfile>("res://resources/default_atmosphere_profile.tres"); set => __backing_atmosphere_profile = value; }
    public WorldEnvironment _world_env = null;
    public DirectionalLight3D _sun = null;
    public Node _settings = null;
    public Node _terrain_node = null;
    public float _outdoor_exposure = 1.05f;
    public float _outdoor_sky_contrib = 0.55f;
    public Color _outdoor_amb_color = new Color(0.76f, 0.85f, 0.98f, 1.0f);
    public float _outdoor_amb_energy = 0.56f;
    public float _outdoor_sun_energy = 1.38f;
    public Color _outdoor_fog_color = new Color(0.65f, 0.74f, 0.82f, 1.0f);
    public float _outdoor_fog_density = 0.0f;
    public bool _external_baseline_active = false;
    public float _cave_factor = -1.0f;
    public float _grotto_factor = 0.0f;
    public float _alpine_factor = -1.0f;
    public float _webwood_factor = -1.0f;
    public float _ruins_factor = -1.0f;
    public float _wolf_factor = -1.0f;
    public float _extra_cave_factor = 0.0f;
    public bool _in_extra_cave = false;
    public bool _initialized = false;
    public Vector3 _last_cam_pos = new Vector3(1e9f, 1e9f, 1e9f);
    public float _last_target_cave = 0.0f;
    public float _last_target_grotto = 0.0f;
    public float _last_target_alpine = 0.0f;
    public float _last_target_webwood = 0.0f;
    public float _last_target_ruins = 0.0f;
    public float _last_target_wolf = 0.0f;
    public bool _settled = false;
    public CaveSystem _cave_sys = null;
    public int _quality_idx = 1;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            SetProcess(false);
            return;
        }
        CallDeferred("_bind_scene_nodes");
    }

    public void _bind_scene_nodes()
    {
        SceneTree st = GetTree();
        if ((st == null))
        {
            return;
        }
        Node root_node = st.CurrentScene;
        if ((root_node == null))
        {
            Node p = this;
            while (((p.GetParent() != null) && (p.GetParent() != st.Root)))
            {
                p = p.GetParent();
            }
            root_node = p;
        }
        if ((root_node != null))
        {
            _world_env = (root_node.GetNodeOrNull("WorldEnvironment") as WorldEnvironment);
            _sun = (root_node.GetNodeOrNull("Sun") as DirectionalLight3D);
        }
        _settings = GetNodeOrNull("/root/SettingsManager");
        if ((_settings != null))
        {
            if (_settings.HasMethod("get_value"))
            {
                _quality_idx = VInt(((SlimeSettings)_settings).get_value("graphics", "quality_preset", 1));
            }
            if (_settings.HasSignal("settings_changed"))
            {
                if (!(_settings.IsConnected("settings_changed", new Callable(this, "_on_settings_changed"))))
                {
                    _settings.Connect("settings_changed", new Callable(this, "_on_settings_changed"));
                }
            }
        }
        _capture_outdoor_baseline();
        _initialized = true;
        _cave_sys = (GetParent() as CaveSystem);
        _last_cam_pos = new Vector3(1e9f, 1e9f, 1e9f);
        _settled = false;
        _evaluate_and_apply(1.0f);
    }

    public void _on_settings_changed(string _category, string key, Variant value)
    {
        if ((key == "quality_preset"))
        {
            _quality_idx = VInt(value);
            _settled = false;
        }
        else if (((((key == "night_mode") || (key == "shadow_quality"))) && !(_external_baseline_active)))
        {
            _capture_outdoor_baseline();
            _cave_factor = -1.0f;
            _settled = false;
            _last_cam_pos = new Vector3(1e9f, 1e9f, 1e9f);
        }
    }

    public void set_outdoor_baseline(float sun_energy, Color amb_color, float amb_energy, float sky_contrib, float exposure, Color fog_color, float fog_density)
    {
        if ((((((((_external_baseline_active && (absf((sun_energy - _outdoor_sun_energy)) <= 1e-4f)) && (absf((amb_energy - _outdoor_amb_energy)) <= 1e-4f)) && (absf((sky_contrib - _outdoor_sky_contrib)) <= 1e-4f)) && (absf((exposure - _outdoor_exposure)) <= 1e-4f)) && (absf((fog_density - _outdoor_fog_density)) <= 1e-5f)) && amb_color.IsEqualApprox(_outdoor_amb_color)) && fog_color.IsEqualApprox(_outdoor_fog_color)))
        {
            return;
        }
        _external_baseline_active = true;
        _outdoor_sun_energy = sun_energy;
        _outdoor_amb_color = amb_color;
        _outdoor_amb_energy = amb_energy;
        _outdoor_sky_contrib = sky_contrib;
        _outdoor_exposure = exposure;
        _outdoor_fog_color = fog_color;
        _outdoor_fog_density = fog_density;
        _settled = false;
    }

    public void _capture_outdoor_baseline()
    {
        if (_external_baseline_active)
        {
            return;
        }
        bool night = false;
        if (((_settings != null) && _settings.HasMethod("get_value")))
        {
            night = VBool(((SlimeSettings)_settings).get_value("gameplay", "night_mode", false));
        }
        if (night)
        {
            _outdoor_amb_color = new Color(0.28f, 0.48f, 0.78f, 1.0f);
            _outdoor_amb_energy = 0.42f;
            _outdoor_sun_energy = 0.34f;
        }
        else
        {
            _outdoor_amb_color = new Color(0.76f, 0.85f, 0.98f, 1.0f);
            _outdoor_amb_energy = 0.56f;
            _outdoor_sun_energy = 1.38f;
        }
        if (((_world_env != null) && (_world_env.Environment != null)))
        {
            Godot.Environment env = _world_env.Environment;
            if (!(_initialized))
            {
                _outdoor_exposure = env.TonemapExposure;
                _outdoor_sky_contrib = env.AmbientLightSkyContribution;
            }
            if (!(night))
            {
                _outdoor_amb_color = env.AmbientLightColor;
                _outdoor_amb_energy = env.AmbientLightEnergy;
            }
        }
        if ((((_sun != null) && !(night)) && !(_initialized)))
        {
            _outdoor_sun_energy = _sun.LightEnergy;
        }
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (!(_initialized))
        {
            return;
        }
        _evaluate_and_apply(clampf((delta * 4.5f), 0.08f, 1.0f));
    }

    public void _evaluate_and_apply(float blend_rate)
    {
        Viewport vp = GetViewport();
        if ((vp == null))
        {
            return;
        }
        Camera3D cam = vp.GetCamera3D();
        if ((cam == null))
        {
            return;
        }
        Vector3 cam_pos = cam.GlobalPosition;
        bool cam_moved = (cam_pos.DistanceSquaredTo(_last_cam_pos) > 0.0064f);
        if ((!(cam_moved) && _settled))
        {
            return;
        }
        Vector3 cl = CaveLayout.to_local(cam_pos);
        float target_cave = 0.0f;
        float target_grotto = 0.0f;
        float target_alpine = 0.0f;
        float target_webwood = 0.0f;
        float target_ruins = 0.0f;
        float target_wolf = 0.0f;
        if ((cam_moved || (_cave_factor < 0.0f)))
        {
            _last_cam_pos = cam_pos;
            float past_mouth = smoothstep(0.0f, 22.0f, cl.Z);
            float under_rim = (1.0f - smoothstep(47.5f, 56.0f, cl.Y));
            // Both are exact gates in the original blend. In open country the
            // main cave's chambers and tunnels cannot affect this camera sample.
            if (past_mouth > 0.0f && under_rim > 0.0f)
            {
                float d_void = CaveSystem.get_sdf().eval_cave_void_smooth(cl.X, cl.Y, cl.Z);
                float in_void = (1.0f - smoothstep(-0.5f, 4.2f, d_void));
                target_cave = clampf(((in_void * past_mouth) * under_rim), 0.0f, 1.0f);
            }
            if (target_cave > 0.0f)
            {
                float dist_to_grotto_x = (smoothstep(-40.0f, -14.0f, cl.X) * smoothstep(68.0f, 88.0f, cl.Z));
                float in_geode = (((1.0f - smoothstep(6.0f, 14.0f, new Vector2((cl.X - 2.0f), (cl.Z - 56.0f)).Length()))) * smoothstep(32.0f, 12.0f, cl.Y));
                float in_east_descent = ((smoothstep(4.0f, 12.0f, cl.X) * smoothstep(40.0f, 52.0f, cl.Z)) * smoothstep(26.0f, 12.0f, cl.Y));
                float sanctum_atten = (1.0f - (smoothstep(-140.0f, -175.0f, cl.X) * 0.65f));
                target_grotto = clampf(((maxf(maxf(dist_to_grotto_x, in_geode), in_east_descent) * target_cave) * sanctum_atten), 0.0f, 1.0f);
            }
            float extra_cf = WorldLandmarks.eval_underground_atmosphere(cam_pos);
            _extra_cave_factor = extra_cf;
            _in_extra_cave = (extra_cf > 0.15f);
            target_cave = maxf(target_cave, extra_cf);
            target_alpine = (smoothstep(95.0f, 185.0f, cam_pos.Y) * ((1.0f - target_cave)));
            Vector2 web_c = WorldLandmarks.SPIDER_FOREST_CENTER;
            if (((_terrain_node == null) || !(is_instance_valid(_terrain_node))))
            {
                _terrain_node = GetTree().GetFirstNodeInGroup("terrain");
                if (((_terrain_node == null) && (GetTree().CurrentScene != null)))
                {
                    _terrain_node = GetTree().CurrentScene.GetNodeOrNull("TerrainScene");
                }
            }
            if (((_terrain_node != null) && _terrain_node.HasMethod("get_webwood_center")))
            {
                web_c = VVec2(_terrain_node.Call("get_webwood_center"));
            }
            float d_web = new Vector2((cam_pos.X - web_c.X), (cam_pos.Z - web_c.Y)).Length();
            AtmosphereProfile ap = ((atmosphere_profile != null) ? atmosphere_profile : new AtmosphereProfile());
            target_webwood = (((1.0f - smoothstep(ap.webwood_fade_range.X, ap.webwood_fade_range.Y, d_web))) * ((1.0f - target_cave)));
            float d_ruins = new Vector2((cam_pos.X - WorldLandmarks.RAT_WARREN_MOUTH.X), (cam_pos.Z - ((WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f)))).Length();
            target_ruins = (((1.0f - smoothstep(ap.ruins_fade_range.X, ap.ruins_fade_range.Y, d_ruins))) * ((1.0f - target_cave)));
            float d_wolf = new Vector2((cam_pos.X - WorldLandmarks.WOLF_CRAG_CENTER.X), (cam_pos.Z - WorldLandmarks.WOLF_CRAG_CENTER.Y)).Length();
            target_wolf = (((1.0f - smoothstep(ap.wolf_fade_range.X, ap.wolf_fade_range.Y, d_wolf))) * ((1.0f - target_cave)));
            _last_target_cave = target_cave;
            _last_target_grotto = target_grotto;
            _last_target_alpine = target_alpine;
            _last_target_webwood = target_webwood;
            _last_target_ruins = target_ruins;
            _last_target_wolf = target_wolf;
        }
        else
        {
            target_cave = _last_target_cave;
            target_grotto = _last_target_grotto;
            target_alpine = _last_target_alpine;
            target_webwood = _last_target_webwood;
            target_ruins = _last_target_ruins;
            target_wolf = _last_target_wolf;
        }
        float away_from_mouth = smoothstep(4.0f, 20.0f, cl.Z);
        float sun_attenuation = clampf((1.0f - (0.96f * maxf((target_cave * away_from_mouth), _extra_cave_factor))), 0.04f, 1.0f);
        if ((_cave_factor < 0.0f))
        {
            _cave_factor = target_cave;
            _grotto_factor = target_grotto;
            _alpine_factor = target_alpine;
            _webwood_factor = target_webwood;
            _ruins_factor = target_ruins;
            _wolf_factor = target_wolf;
        }
        else
        {
            _cave_factor = lerpf(_cave_factor, target_cave, blend_rate);
            _grotto_factor = lerpf(_grotto_factor, target_grotto, blend_rate);
            _alpine_factor = lerpf(_alpine_factor, target_alpine, blend_rate);
            _webwood_factor = lerpf(_webwood_factor, target_webwood, blend_rate);
            _ruins_factor = lerpf(_ruins_factor, target_ruins, blend_rate);
            _wolf_factor = lerpf(_wolf_factor, target_wolf, blend_rate);
        }
        _settled = ((((((absf((_cave_factor - target_cave)) < 0.0005f) && (absf((_grotto_factor - target_grotto)) < 0.0005f)) && (absf((_alpine_factor - target_alpine)) < 0.0005f)) && (absf((_webwood_factor - target_webwood)) < 0.0005f)) && (absf((_ruins_factor - target_ruins)) < 0.0005f)) && (absf((_wolf_factor - target_wolf)) < 0.0005f));
        if (_settled)
        {
            _cave_factor = target_cave;
            _grotto_factor = target_grotto;
            _alpine_factor = target_alpine;
            _webwood_factor = target_webwood;
            _ruins_factor = target_ruins;
            _wolf_factor = target_wolf;
        }
        if (((_cave_sys != null) && ((cam_moved || !(_settled)))))
        {
            _cave_sys.update_zone_culling(cam_pos, cl, _cave_factor);
        }
        if (((_world_env != null) && (_world_env.Environment != null)))
        {
            Godot.Environment env = _world_env.Environment;
            AtmosphereProfile ap_col = ((atmosphere_profile != null) ? atmosphere_profile : new AtmosphereProfile());
            Color hall_amb = ap_col.hall_ambient_color;
            Color grotto_amb = ap_col.grotto_ambient_color;
            Color interior_amb = hall_amb.Lerp(grotto_amb, _grotto_factor);
            Color webwood_amb = _outdoor_amb_color.Lerp(ap_col.webwood_ambient_tint, 0.68f);
            Color ruins_amb = _outdoor_amb_color.Lerp(ap_col.ruins_ambient_tint, 0.44f);
            Color wolf_amb = _outdoor_amb_color.Lerp(ap_col.wolf_ambient_tint, 0.38f);
            Color ext_amb_col = _outdoor_amb_color.Lerp(webwood_amb, _webwood_factor).Lerp(ruins_amb, (_ruins_factor * ((1.0f - _webwood_factor)))).Lerp(wolf_amb, (_wolf_factor * ((1.0f - _webwood_factor))));
            float ext_amb_nrg = (((_outdoor_amb_energy * lerpf(1.0f, 0.68f, _webwood_factor)) * lerpf(1.0f, 0.85f, (_ruins_factor * ((1.0f - _webwood_factor))))) * lerpf(1.0f, 0.92f, _wolf_factor));
            env.TonemapExposure = lerpf(_outdoor_exposure, 1.18f, _cave_factor);
            env.AmbientLightSkyContribution = lerpf(_outdoor_sky_contrib, 0.0f, _cave_factor);
            env.AmbientLightColor = ext_amb_col.Lerp(interior_amb, _cave_factor);
            env.AmbientLightEnergy = lerpf(ext_amb_nrg, 0.28f, _cave_factor);
            bool fog_on = ((((((_cave_factor > 0.04f) || (_alpine_factor > 0.04f)) || (_webwood_factor > 0.04f)) || (_ruins_factor > 0.04f)) || (_wolf_factor > 0.04f)) || (_outdoor_fog_density > 0.0001f));
            env.FogEnabled = fog_on;
            if (fog_on)
            {
                env.FogMode = Godot.Environment.FogModeEnum.Exponential;
                Color hall_fog = ap_col.hall_fog_color;
                Color grotto_fog = ap_col.grotto_fog_color;
                Color cave_fog_col = hall_fog.Lerp(grotto_fog, _grotto_factor);
                Color alpine_fog_col = ap_col.alpine_fog_color;
                Color web_fog_col = _outdoor_fog_color.Lerp(ap_col.webwood_fog_tint, 0.76f);
                Color ruins_fog_col = _outdoor_fog_color.Lerp(new Color(0.39f, 0.49f, 0.44f, 1.0f), clampf(_outdoor_sun_energy, 0.18f, 0.72f));
                Color wolf_fog_col = _outdoor_fog_color.Lerp(ap_col.wolf_fog_tint, 0.45f);
                Color exterior_fog_col = _outdoor_fog_color.Lerp(alpine_fog_col, _alpine_factor).Lerp(web_fog_col, (_webwood_factor * ((1.0f - _alpine_factor)))).Lerp(ruins_fog_col, ((_ruins_factor * ((1.0f - _alpine_factor))) * ((1.0f - _webwood_factor)))).Lerp(wolf_fog_col, ((_wolf_factor * ((1.0f - _alpine_factor))) * ((1.0f - _webwood_factor))));
                float cave_w = (_cave_factor / maxf((((((_cave_factor + _alpine_factor) + (_webwood_factor * 0.5f)) + (_ruins_factor * 0.45f)) + (_wolf_factor * 0.35f)) + (((_outdoor_fog_density > 0.0001f) ? 0.25f : 0.0f))), 0.0001f));
                env.FogLightColor = exterior_fog_col.Lerp(cave_fog_col, cave_w);
                float cave_density = lerpf(0.0f, lerpf(0.0082f, 0.0118f, _grotto_factor), _cave_factor);
                float alpine_density = ((0.0042f * _alpine_factor) * ((1.0f - _cave_factor)));
                float web_density = ((0.0080f * _webwood_factor) * ((1.0f - _cave_factor)));
                float ruins_density = ((0.0038f * _ruins_factor) * ((1.0f - _cave_factor)));
                float wolf_density = ((0.0022f * _wolf_factor) * ((1.0f - _cave_factor)));
                float rain_density = (_outdoor_fog_density * ((1.0f - _cave_factor)));
                env.FogDensity = maxf(cave_density, maxf(alpine_density, maxf(web_density, maxf(ruins_density, maxf(wolf_density, rain_density)))));
                env.FogSkyAffect = lerpf(maxf(maxf(maxf((0.28f * _alpine_factor), (0.22f * _webwood_factor)), maxf((0.18f * _ruins_factor), (0.14f * _wolf_factor))), clampf((_outdoor_fog_density * 140.0f), 0.0f, 0.48f)), 0.0f, _cave_factor);
            }
            bool glow_on = (((_cave_factor > 0.05f)) || ((_quality_idx > 0)));
            env.GlowEnabled = glow_on;
            if (glow_on)
            {
                env.GlowIntensity = lerpf(0.38f, 0.45f, _cave_factor);
                env.GlowStrength = 0.85f;
                env.GlowBloom = lerpf(0.08f, 0.10f, _cave_factor);
                env.GlowHdrThreshold = lerpf(1.25f, 1.05f, _cave_factor);
            }
        }
        if ((_sun != null))
        {
            _sun.LightEnergy = (((_outdoor_sun_energy * sun_attenuation) * lerpf(1.0f, 0.63f, _webwood_factor)) * lerpf(1.0f, 0.84f, _ruins_factor));
        }
    }
}
