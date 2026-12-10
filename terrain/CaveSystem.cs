using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveSystem : Node3D
{
    public const string CAVE_MESH_PATH = "res://terrain/cave/cave_mesh.res";
    public const string CAVE_FLOOR_SHAPE_PATH = "res://terrain/cave/cave_floor_shape.res";
    public const string CAVE_WALL_SHAPE_PATH = "res://terrain/cave/cave_wall_shape.res";
    public const string CAVE_PROPS_CACHE_PATH = "res://terrain/cave/cave_props_cache.dat";
    public const string CAVE_SHELL_CHUNKS_PATH = "user://cache/cave_shell_chunks.res";
    // v2 caps the waterfall mouth endpoints analytically and retains only finite meshes.
    public const string CAVE_WATER_MESHES_PATH = "user://cache/cave_water_meshes_v2.res";
    private const string LegacyCaveWaterCachePath = "user://cache/cave_water_meshes.res";
    public const string DOOR_WALL_MESH_PATH = "res://terrain/cave/door_wall_mesh.res";
    public const string DOOR_MONOLITH_MESH_PATH = "user://cache/door_monolith_mesh.res";
    public const string CRYSTAL_INTERIOR_TEX_PATH = "res://terrain/cave/crystal_interior_tex.res";
    public const string FIRE_NOISE_TEX_PATH = "res://terrain/cave/fire_noise_tex.res";
    public const string FIRE_FLIPBOOK_TEX_PATH = "res://terrain/cave/fire_flipbook_tex.res";
    public const float GEOFENCE_OVERWORLD_H = 56.5f;
    [Export]
    public bool greybox_mode = false;
    [ExportGroup("Inspector Configs")]
    [Export]
    public CaveBakeConfig bake_config;
    [Export]
    public CaveScatterConfig scatter_config;
    [Export]
    public CaveWaterConfig water_config;
    [Export]
    public CaveLayoutData layout_data;
    [ExportGroup("Landmarks & Gameplay")]
    [Export(PropertyHint.Range, "1.0,25.0,0.5")]
    public float geode_volume_bonus = 8.0f;
    [Export(PropertyHint.Range, "5.0,60.0,1.0")]
    public float door_awaken_distance = 28.0f;
    [Export(PropertyHint.Range, "0.0,1.0,0.02")]
    public float door_idle_glow = 0.18f;
    [ExportToolButton("Export CaveOrigin -> cave_layout.tres")]
    public Callable btn_export_layout => Callable.From(_editor_export_layout);
    [ExportToolButton("Rebuild Cave Preview")]
    public Callable btn_rebuild_cave => Callable.From(_editor_rebuild_preview);
    public static CaveSDF _shared_sdf = null;
    public static GDict _cached_props_data = new GDict();
    public static Mesh _cached_pebble_mesh = null;
    public static Mesh _cached_speleothem_mesh = null;
    public static Mesh _cached_crystal_stone_mesh = null;
    public static Mesh _cached_crystal_shards_mesh = null;
    public static ArrayMesh _cached_abyssal_stone_mesh = null;
    public static GDict _cached_water_meshes = new GDict();
    private static readonly string[] WaterCacheKeys = { "pool", "lake", "stream", "waterfall", "waterfall_spout" };
    public static float _cached_wf_ceil_y = 34.0f;
    public static ImageTexture _crystal_striation_tex = null;
    public static ImageTexture _crystal_interior_tex = null;
    public static ImageTexture _fire_flipbook_tex = null;
    public static ImageTexture _fire_noise_tex = null;
    public static ArrayMesh _cached_door_wall_mesh = null;
    public static ArrayMesh _cached_door_monolith_mesh = null;

    public static void _save_cached_res(Resource res, string path)
    {
        if ((res == null))
        {
            return;
        }
        string dir_abs = ProjectSettings.GlobalizePath(path.GetBaseDir());
        if (!(DirAccess.DirExistsAbsolute(dir_abs)))
        {
            if (path.StartsWith("user://"))
            {
                DirAccess.MakeDirRecursiveAbsolute(dir_abs);
            }
            else
            {
                return;
            }
        }
        ResourceSaver.Save(res, path, ResourceSaver.SaverFlags.Compress);
    }
    public List<GDict> _pending_crystal_props = new List<GDict>();
    public GDict _crystal_mat_cache = new GDict();
    public ShaderMaterial _cached_rock_mat = null;
    public ShaderMaterial _grass_shader_mat = null;
    public Node3D _flora_grass_node = null;
    public List<MeshInstance3D> _cave_shell_chunks = new List<MeshInstance3D>();
    public MeshInstance3D _cave_shell_shadow_proxy = null;
    public GArray _zoned_mmis = new GArray { new GArray(), new GArray(), new GArray(), new GArray(), new GArray() };
    public List<bool> _zone_vis_state = new List<bool> { true, true, true, true, true };
    public Node3D _lake_water_node = null;
    public Node3D _pool_water_node = null;
    public Node3D _stream_water_node = null;
    public Node3D _waterfall_node = null;
    public List<Shape3D> _cave_boulder_shapes = new List<Shape3D>();
    public Node3D _slime_ref = null;
    public ShaderMaterial _pool_water_mat = null;
    public ShaderMaterial _lake_water_mat = null;
    public float _surface_sea_level = 0.0f;
    public static float _active_sea_level = 0.0f;
    public static CaveWaterConfig _active_water_config = null;
    public ShaderMaterial _stream_water_mat = null;
    public ShaderMaterial _ocean_water_mat = null;
    public Node3D _geode_reward_node = null;
    public Node3D _geode_reward_mesh = null;
    public Area3D _geode_reward_area = null;
    public bool _geode_reward_collected = false;
    public float _geode_spin_t = 0.0f;
    public List<Node3D> _geode_orb_satellites = new List<Node3D>();
    public float _door_anim_t = 0.0f;
    public float _fire_flicker_t = 0.0f;
    public float _door_awaken_val = 0.18f;
    public Node3D _door_astrolabe_outer = null;
    public Node3D _door_astrolabe_inner = null;
    public ShaderMaterial _door_relief_mat = null;
    public static readonly StringName SN_SLIME_POS = new StringName("slime_pos");
    public static readonly StringName SN_SLIME_RADIUS = new StringName("slime_radius");
    public static readonly StringName SN_SLIME_VEL = new StringName("slime_vel");
    public static readonly StringName SN_SLIME_SUBMERSION = new StringName("slime_submersion");
    public static readonly StringName SN_ACTIVE_WAKE_COUNT = new StringName("active_wake_count");
    public static readonly StringName SN_WAKE_POINTS = new StringName("wake_points");
    public static readonly StringName SN_AWAKEN_AMOUNT = new StringName("awaken_amount");
    public List<ShaderMaterial> _torch_flame_mats = new List<ShaderMaterial>();
    public List<ShaderMaterial> _torch_card_mats = new List<ShaderMaterial>();
    public List<ShaderMaterial> _torch_haze_mats = new List<ShaderMaterial>();
    public List<MeshInstance3D> _door_haze_meshes = new List<MeshInstance3D>();
    public List<GpuParticles3D> _door_particles = new List<GpuParticles3D>();
    public bool _door_vfx_active = true;
    public float _last_pushed_awaken = -1.0f;
    public OmniLight3D _vault_door_omni = null;
    public Vector3 _vault_door_omni_base_pos = Vector3.Zero;
    public int _reverb_bus_idx = -1;
    public List<Vector4> _wake_points = new List<Vector4>();
    public int _wake_head = 0;
    public Vector3 _last_wake_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
    public float _wake_emit_timer = 0.0f;
    public float _water_ripple_submersion = 0.0f;
    public Vector3 _water_ripple_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
    public float _water_ripple_rad = 1.6f;
    public bool _water_uniforms_dirty = true;
    public MeshInstance3D _cave_shell = null;
    public Node3D _lighting_rig = null;
    public SpotLight3D _skylight_spot = null;
    public List<OmniLight3D> _accent_lights = new List<OmniLight3D>();
    public Node3D _water_holder = null;
    public Node3D _shards_holder = null;
    public Node3D _abyssal_holder = null;
    public Node3D _crystal_stones_node = null;
    public MeshInstance3D _abyssal_base_node = null;
    public Node3D _pebbles_node = null;
    public Node3D _speleothems_node = null;
    public Node3D _flora_node = null;
    public Node3D _beams_node = null;
    public Node3D _door_node = null;
    public MeshInstance3D _pedestal_node = null;
    public Node3D _boulders_node = null;
    public Node3D _ow_terrain = null;
    public Node3D _ow_grass = null;
    public Node3D _ow_wispy = null;
    public Node3D _ow_trees = null;
    public Node3D _ow_rocks = null;
    public Node3D _ow_veg = null;
    public Node3D _ow_water = null;
    public Node3D _ow_village = null;
    public DirectionalLight3D _ow_sun = null;
    public int _zone_cull_mode = -1;
    public Vector3 _last_cull_cam = new Vector3(1e9f, 1e9f, 1e9f);

    public override void _Ready()
    {
        if (((Engine.IsEditorHint() && (GetTree() != null)) && (GetTree().EditedSceneRoot == this)))
        {
            if (((GetNodeOrNull("BakedCaveMesh") == null) && ResourceLoader.Exists(CAVE_MESH_PATH)))
            {
                MeshInstance3D mi = new MeshInstance3D();
                mi.Name = "BakedCaveMesh";
                mi.Mesh = (ResourceLoader.Load(CAVE_MESH_PATH) as Mesh);
                mi.MaterialOverride = _get_cave_rock_material();
                AddChild(mi);
            }
        }
    }

    public static CaveSDF get_sdf()
    {
        if ((_shared_sdf == null))
        {
            _shared_sdf = new CaveSDF(1337);
        }
        return _shared_sdf;
    }

    public static float apply_overworld_mountain_and_plaza(float x, float z, float base_land_h, FastNoiseLite _terrain_noise)
    {
        if (((((x < -440.0f) || (x > 170.0f)) || (z < -410.0f)) || (z > 120.0f)))
        {
            return base_land_h;
        }
        Vector3 cl = CaveLayout.to_local(new Vector3(x, 0.0f, z));
        if (((((cl.X < -310.0f) || (cl.X > 175.0f)) || (cl.Z < -45.0f)) || (cl.Z > 310.0f)))
        {
            return base_land_h;
        }
        return CaveSDF.eval_karst_hill_height(cl.X, cl.Z, base_land_h);
    }

    public static bool is_quad_in_portal_cutout(Vector3 v00, Vector3 v10, Vector3 v01, Vector3 v11)
    {
        return CaveSDF.is_quad_in_cave_cutout(v00, v10, v01, v11);
    }

    public static bool is_in_portal_scatter_exclusion(float x, float z, bool is_grass = false)
    {
        if (((((x < -150.0f) || (x > 30.0f)) || (z < -155.0f)) || (z > 30.0f)))
        {
            return false;
        }
        return CaveSDF.is_in_overworld_scatter_exclusion(x, z, is_grass);
    }

    public static bool is_subterranean_or_cutout(float x, float z, float foot_y, float overworld_h)
    {
        if (((((x < -350.0f) || (x > 85.0f)) || (z < -330.0f)) || (z > 105.0f)))
        {
            return false;
        }
        Vector3 cl = CaveLayout.to_local(new Vector3(x, foot_y, z));
        if (((((cl.X < -225.0f) || (cl.X > 80.0f)) || (cl.Z < -38.0f)) || (cl.Z > 245.0f)))
        {
            return false;
        }
        if (((CaveSDF.eval_mouth_patch_t(cl.X, cl.Z) < 0.68f) || (CaveSDF.eval_sky_patch_t(cl.X, cl.Z) < 0.68f)))
        {
            return true;
        }
        if ((foot_y >= (overworld_h - 2.2f)))
        {
            return false;
        }
        CaveSDF sdf = get_sdf();
        return (sdf.eval_cave_void_smooth(cl.X, (foot_y + 1.1f), cl.Z) < 3.2f);
    }

    public static Vector4 sample_sdf_floor_below(float x, float z, float foot_y, float overworld_h)
    {
        CaveSDF sdf = get_sdf();
        Vector3 cl = CaveLayout.to_local(new Vector3(x, foot_y, z));
        float u = cl.X;
        float s = cl.Z;
        bool use_fast = (((foot_y < 46.0f) && (s > 4.0f)));
        float y_air = (foot_y + 1.1f);
        float f_air = (use_fast ? sdf.eval_cave_void_smooth(u, y_air, s) : sdf.eval_sdf_full(u, y_air, s, overworld_h));
        if ((f_air >= 0.0f))
        {
            for (int lift = 0; lift < 3; lift++)
            {
                float try_y = ((foot_y + 1.8f) + ((float)(lift) * 0.8f));
                float try_f = (use_fast ? sdf.eval_cave_void_smooth(u, try_y, s) : sdf.eval_sdf_full(u, try_y, s, overworld_h));
                if ((try_f < 0.0f))
                {
                    y_air = try_y;
                    f_air = try_f;
                    break;
                }
            }
        }
        float y_prev = y_air;
        float step = 0.85f;
        float y_min = ((foot_y > 46.0f) ? 0.2f : maxf(0.2f, (foot_y - 9.0f)));
        float hit_y = foot_y;
        bool found = false;
        bool nudged = false;
        Vector3 ln = Vector3.Up;
        float eps = 0.45f;
        float y_cur = (y_air - step);
        while ((y_cur >= y_min))
        {
            float f_cur = (use_fast ? sdf.eval_cave_void_smooth(u, y_cur, s) : sdf.eval_sdf_full(u, y_cur, s, overworld_h));
            if (((f_air < 0.0f) && (f_cur >= 0.0f)))
            {
                float lo = y_cur;
                float hi = y_prev;
                for (int _b = 0; _b < 4; _b++)
                {
                    float mid = (0.5f * ((lo + hi)));
                    float f_mid = (use_fast ? sdf.eval_cave_void_smooth(u, mid, s) : sdf.eval_sdf_full(u, mid, s, overworld_h));
                    if ((f_mid >= 0.0f))
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid;
                    }
                }
                float cand_y = (0.5f * ((lo + hi)));
                float gx = default;
                float gy = default;
                float gz = default;
                if (use_fast)
                {
                    gx = (sdf.eval_cave_void_smooth((u + eps), cand_y, s) - sdf.eval_cave_void_smooth((u - eps), cand_y, s));
                    gy = (sdf.eval_cave_void_smooth(u, (cand_y + eps), s) - sdf.eval_cave_void_smooth(u, (cand_y - eps), s));
                    gz = (sdf.eval_cave_void_smooth(u, cand_y, (s + eps)) - sdf.eval_cave_void_smooth(u, cand_y, (s - eps)));
                }
                else
                {
                    gx = (sdf.eval_sdf_full((u + eps), cand_y, s, overworld_h) - sdf.eval_sdf_full((u - eps), cand_y, s, overworld_h));
                    gy = (sdf.eval_sdf_full(u, (cand_y + eps), s, overworld_h) - sdf.eval_sdf_full(u, (cand_y - eps), s, overworld_h));
                    gz = (sdf.eval_sdf_full(u, cand_y, (s + eps), overworld_h) - sdf.eval_sdf_full(u, cand_y, (s - eps), overworld_h));
                }
                Vector3 cand_ln = new Vector3(-gx, -gy, -gz).Normalized();
                if ((cand_ln.Y >= 0.45f))
                {
                    hit_y = cand_y;
                    ln = cand_ln;
                    found = true;
                    break;
                }
                if (!(nudged))
                {
                    nudged = true;
                    Vector2 lat = new Vector2(cand_ln.X, cand_ln.Z);
                    if ((lat.LengthSquared() > 1e-4f))
                    {
                        lat = (lat.Normalized() * 0.85f);
                        u += lat.X;
                        s += lat.Y;
                        f_cur = (use_fast ? sdf.eval_cave_void_smooth(u, y_cur, s) : sdf.eval_sdf_full(u, y_cur, s, overworld_h));
                    }
                }
                else
                {
                    break;
                }
            }
            y_prev = y_cur;
            f_air = f_cur;
            y_cur -= step;
        }
        if (!(found))
        {
            hit_y = maxf(0.5f, (foot_y - 2.0f));
            ln = Vector3.Up;
        }
        Vector3 wn = ((CaveLayout.to_world(ln) - CaveLayout.ORIGIN));
        wn.Y = ln.Y;
        wn = wn.Normalized();
        return new Vector4(wn.X, wn.Y, wn.Z, hit_y);
    }

    public static Vector3 _local_dir_to_world_xz(float du, float ds)
    {
        return new Vector3(((CaveLayout.FWD_XZ.X * ds) + (CaveLayout.RIGHT_XZ.X * du)), 0.0f, ((CaveLayout.FWD_XZ.Y * ds) + (CaveLayout.RIGHT_XZ.Y * du)));
    }

    public GDict sample_world_water_at(Vector3 world_pos, float ground_y, bool is_subterranean)
    {
        return sample_water_at(world_pos, ground_y, is_subterranean, water_config, _surface_sea_level);
    }

    public static GDict sample_water_at(Vector3 world_pos, float ground_y, bool is_subterranean, CaveWaterConfig water_cfg = null, float sea_level = default)
    {
        CaveWaterConfig eff_wcfg = ((water_cfg != null) ? water_cfg : _active_water_config);
        float sl = (!(is_nan(sea_level)) ? sea_level : _active_sea_level);
        Vector3 cl = CaveLayout.to_local(world_pos);
        bool in_cave_box = (((((cl.Z > -4.0f) && (cl.Z < 245.0f)) && (cl.X > -225.0f)) && (cl.X < 80.0f)) && (world_pos.Y < 52.0f));
        if ((is_subterranean || in_cave_box))
        {
            Vector3 pool_c = VVec3(CaveLayout.POOL["c"]);
            float pool_rx = (VFloat(CaveLayout.POOL["rx"]) + 0.42f);
            float pool_rz = (VFloat(CaveLayout.POOL["rz"]) + 0.42f);
            float p_wy = ((eff_wcfg != null) ? eff_wcfg.pool_water_y : VFloat(CaveLayout.POOL["water_y"]));
            float pu = (((cl.X - pool_c.X)) / pool_rx);
            float ps = (((cl.Z - pool_c.Z)) / pool_rz);
            if (((((pu * pu) + (ps * ps)) <= 1.0f) && (ground_y < (p_wy + 0.04f))))
            {
                Vector3 wf = CaveLayout.WATERFALL;
                Vector2 away_wf = new Vector2((cl.X - wf.X), (cl.Z - wf.Z));
                Vector2 to_mouth = new Vector2((-44.0f - cl.X), (88.5f - cl.Z));
                Vector2 flow_loc = Vector2.Zero;
                if (((away_wf.Length() < 4.5f) && (away_wf.LengthSquared() > 1e-4f)))
                {
                    flow_loc += (away_wf.Normalized() * 0.55f);
                }
                if ((to_mouth.LengthSquared() > 0.25f))
                {
                    flow_loc += (to_mouth.Normalized() * 0.30f);
                }
                return new GDict { { "in_water", true }, { "water_y", p_wy }, { "flow_vel", _local_dir_to_world_xz(flow_loc.X, flow_loc.Y) } };
            }
            Vector3 lake_c = VVec3(CaveLayout.UNDERGROUND_LAKE["c"]);
            float lake_rx = VFloat(CaveLayout.UNDERGROUND_LAKE["rx"]);
            float lake_rz = VFloat(CaveLayout.UNDERGROUND_LAKE["rz"]);
            float l_wy = ((eff_wcfg != null) ? eff_wcfg.lake_water_y : VFloat(CaveLayout.UNDERGROUND_LAKE["water_y"]));
            float lu = (((cl.X - lake_c.X)) / lake_rx);
            float ls = (((cl.Z - lake_c.Z)) / lake_rz);
            float l_raw = sqrt(((lu * lu) + (ls * ls)));
            if ((l_raw < 1.45f))
            {
                float lr = (l_raw / CaveLayout.lake_shore_radius_scale(atan2(ls, lu)));
                if (((lr <= 1.0f) && (ground_y < (l_wy + 0.04f))))
                {
                    return new GDict { { "in_water", true }, { "water_y", l_wy }, { "flow_vel", Vector3.Zero } };
                }
            }
            List<Vector3> ctrl = CaveLayout.STREAM_CTRL;
            float best_d2 = 1.21f;
            float best_wy = -9999.0f;
            Vector2 best_dir = Vector2.Zero;
            for (int i = 0; i < (ctrl.Count - 1); i++)
            {
                Vector3 a = ctrl[i];
                Vector3 b = ctrl[(i + 1)];
                float abx = (b.X - a.X);
                float abz = (b.Z - a.Z);
                float l2 = ((abx * abx) + (abz * abz));
                if ((l2 < 1e-5f))
                {
                    continue;
                }
                float t = clampf(((((((cl.X - a.X)) * abx) + (((cl.Z - a.Z)) * abz))) / l2), 0.0f, 1.0f);
                float px = (a.X + (abx * t));
                float pz = (a.Z + (abz * t));
                float d2 = ((((cl.X - px)) * ((cl.X - px))) + (((cl.Z - pz)) * ((cl.Z - pz))));
                if ((d2 < best_d2))
                {
                    best_d2 = d2;
                    best_wy = lerpf(a.Y, b.Y, t);
                    best_dir = new Vector2(abx, abz).Normalized();
                }
            }
            if (((best_wy > -9000.0f) && (ground_y < (best_wy + 0.16f))))
            {
                float eff_wy = maxf(best_wy, (ground_y + 0.06f));
                float flow_spd = ((eff_wcfg != null) ? eff_wcfg.stream_flow_speed : 1.45f);
                return new GDict { { "in_water", true }, { "water_y", eff_wy }, { "flow_vel", _local_dir_to_world_xz((best_dir.X * flow_spd), (best_dir.Y * flow_spd)) } };
            }
            return new GDict { { "in_water", false }, { "water_y", -9999.0f }, { "flow_vel", Vector3.Zero } };
        }
        if ((((!(in_cave_box) && (world_pos.Y >= (sl - 48.0f))) && (world_pos.Y < (sl + 5.0f))) && (ground_y < (sl + 0.04f))))
        {
            float r2_ow = ((world_pos.X * world_pos.X) + (world_pos.Z * world_pos.Z));
            if ((r2_ow > (1500.0f * 1500.0f)))
            {
                return new GDict { { "in_water", true }, { "water_y", sl }, { "flow_vel", Vector3.Zero } };
            }
        }
        if ((((!(is_subterranean) && (world_pos.Z > (WorldLandmarks.RAT_WARREN_MOUTH.Y + 1.0f))) && (world_pos.Z < (WorldLandmarks.RAT_WARREN_MOUTH.Y + 141.0f))) && (absf((world_pos.X - WorldLandmarks.RAT_WARREN_MOUTH.X)) < 95.0f)))
        {
            float sw_y = WorldLandmarks.RAT_SWAMP_WATER_Y;
            if (((ground_y < (sw_y + 0.03f)) && (world_pos.Y < (sw_y + 1.8f))))
            {
                return new GDict { { "in_water", true }, { "water_y", sw_y }, { "flow_vel", Vector3.Zero } };
            }
        }
        return new GDict { { "in_water", false }, { "water_y", -9999.0f }, { "flow_vel", Vector3.Zero } };
    }

    public void rebuild_cave(Node3D terrain_scene, int seed_val = 1337, bool build_colliders = true)
    {
        RebuildCavePhased(terrain_scene, seed_val, build_colliders, null).GetAwaiter().GetResult();
    }

    internal async System.Threading.Tasks.Task RebuildCavePhased(Node3D terrain_scene, int seed_val, bool build_colliders, DesktopWorldBoot boot)
    {
        if (boot != null) await boot.PaintPhase("Preparing the crystal cave shell…");
        _clear_generated_children();
        _flora_grass_node = null;
        _grass_shader_mat = null;
        _pool_water_mat = null;
        _lake_water_mat = null;
        _stream_water_mat = null;
        _ocean_water_mat = null;
        if ((terrain_scene != null))
        {
            _surface_sea_level = VFloat(terrain_scene.Get("sea_level"));
            _active_sea_level = _surface_sea_level;
            _active_water_config = water_config;
            MeshInstance3D ow_water = (terrain_scene.GetNodeOrNull("Water") as MeshInstance3D);
            if (((ow_water != null) && (ow_water.MaterialOverride is ShaderMaterial)))
            {
                _ocean_water_mat = (ow_water.MaterialOverride as ShaderMaterial);
            }
        }
        _geode_reward_node = null;
        _geode_reward_mesh = null;
        _geode_reward_area = null;
        _geode_reward_collected = false;
        _geode_orb_satellites.Clear();
        _door_anim_t = 0.0f;
        _fire_flicker_t = 0.0f;
        _door_awaken_val = 0.18f;
        _door_astrolabe_outer = null;
        _door_astrolabe_inner = null;
        _door_relief_mat = null;
        _torch_flame_mats.Clear();
        _torch_card_mats.Clear();
        _torch_haze_mats.Clear();
        _vault_door_omni = null;
        _vault_door_omni_base_pos = Vector3.Zero;
        _wake_points.Clear();
        for (int _wi = 0; _wi < 12; _wi++)
        {
            _wake_points.Add(new Vector4(0.0f, -1.0f, 0.0f, 0.0f));
        }
        _wake_head = 0;
        _last_wake_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
        _wake_emit_timer = 0.0f;
        _water_ripple_submersion = 0.0f;
        _water_ripple_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
        _water_ripple_rad = 1.6f;
        if (!(ResourceLoader.Exists(CAVE_MESH_PATH)))
        {
            push_warning(Format("CaveSystem: Baked mesh missing at %s (run tools/bake_cave.gd)", CAVE_MESH_PATH));
            return;
        }
        ArrayMesh cave_mesh = (GD.Load(CAVE_MESH_PATH) as ArrayMesh);
        if ((cave_mesh == null))
        {
            return;
        }
        MeshInstance3D shell = new MeshInstance3D();
        shell.Name = "CaveShell";
        shell.Mesh = cave_mesh;
        shell.Layers = (uint)(0);
        shell.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        shell.CustomAabb = new Aabb(new Vector3(-345.0f, -5.0f, -325.0f), new Vector3(425.0f, 85.0f, 420.0f));
        AddChild(shell);
        _build_chunked_cave_shell(shell, cave_mesh, _get_cave_rock_material());
        if (build_colliders)
        {
            if (ResourceLoader.Exists(CAVE_FLOOR_SHAPE_PATH))
            {
                Shape3D floor_shape = (GD.Load(CAVE_FLOOR_SHAPE_PATH) as Shape3D);
                if ((floor_shape != null))
                {
                    StaticBody3D fb = new StaticBody3D();
                    fb.Name = "CaveFloorBody";
                    fb.CollisionLayer = (uint)(1);
                    fb.CollisionMask = (uint)(0);
                    CollisionShape3D fcs = new CollisionShape3D();
                    fcs.Shape = floor_shape;
                    fb.AddChild(fcs);
                    shell.AddChild(fb);
                }
            }
            if (ResourceLoader.Exists(CAVE_WALL_SHAPE_PATH))
            {
                Shape3D wall_shape = (GD.Load(CAVE_WALL_SHAPE_PATH) as Shape3D);
                if ((wall_shape != null))
                {
                    StaticBody3D wb = new StaticBody3D();
                    wb.Name = "CaveWallBody";
                    wb.CollisionLayer = (uint)(4);
                    wb.CollisionMask = (uint)(0);
                    CollisionShape3D wcs = new CollisionShape3D();
                    wcs.Shape = wall_shape;
                    wb.AddChild(wcs);
                    shell.AddChild(wb);
                }
            }
        }
        if (boot != null) await boot.PaintPhase("Placing cave lights, rocks and crystals…");
        _build_interior_lighting_rig();
        StaticBody3D boulder_body = null;
        if (build_colliders)
        {
            boulder_body = new StaticBody3D();
            boulder_body.Name = "CaveBoulderBody";
            boulder_body.CollisionLayer = (uint)(4);
            boulder_body.CollisionMask = (uint)(0);
            AddChild(boulder_body);
        }
        List<Mesh> rock_meshes = _load_rock_meshes();
        List<ConvexPolygonShape3D> rock_shapes = _build_rock_convex_shapes(rock_meshes);
        GDict props_data = _load_or_compute_props(terrain_scene, seed_val);
        Transform3D fallen_log_xf = _build_boulders_and_trees(terrain_scene, boulder_body, rock_meshes, rock_shapes, null, props_data);
        if (!(Engine.IsEditorHint()))
        {
            CaveAtmosphere atmos = new CaveAtmosphere();
            atmos.Name = "CaveAtmosphere";
            AddChild(atmos);
        }
        _pending_crystal_props.Clear();
        _crystal_mat_cache.Clear();
        _build_crystals(null, props_data);
        _build_abyssal_shard_bundle(boulder_body);
        if (boot != null) await boot.PaintPhase("Preparing the underground river…");
        await BuildWaterFeatures(boot);
        if (boot != null) await boot.PaintPhase("Placing cave flora and stone…");
        _build_pebbles(null, props_data);
        _build_speleothems(boulder_body, null, props_data);
        _build_flora(terrain_scene, fallen_log_xf, null, props_data);
        if (boot != null) await boot.PaintPhase("Assembling the ancient door…");
        _build_ancient_big_door();
        _build_geode_reward();
        _build_reverb_zones();
        _init_zone_culling_refs();
        if (((!(Engine.IsEditorHint()) && build_colliders) && !((_pending_crystal_props.Count == 0))))
        {
            CallDeferred("_register_crystal_props_deferred");
        }
    }

    public void _init_zone_culling_refs()
    {
        _cave_shell = (GetNodeOrNull("CaveShell") as MeshInstance3D);
        _lighting_rig = (GetNodeOrNull("CaveLighting") as Node3D);
        _skylight_spot = ((_lighting_rig != null) ? (_lighting_rig.GetNodeOrNull("SkylightKeySpot") as SpotLight3D) : null);
        _accent_lights.Clear();
        _vault_door_omni = null;
        if ((_lighting_rig != null))
        {
            foreach (Node ch in _lighting_rig.GetChildren())
            {
                if ((ch is OmniLight3D))
                {
                    _accent_lights.Add((((OmniLight3D)ch) as OmniLight3D));
                    if ((((OmniLight3D)ch).Name.ToString() == "VaultDoorOmni"))
                    {
                        _vault_door_omni = (((OmniLight3D)ch) as OmniLight3D);
                        _vault_door_omni_base_pos = _vault_door_omni.Position;
                    }
                }
            }
        }
        _water_holder = (GetNodeOrNull("CaveWater") as Node3D);
        _lake_water_node = ((_water_holder != null) ? (_water_holder.GetNodeOrNull("UndergroundLakeWater") as Node3D) : null);
        _pool_water_node = ((_water_holder != null) ? (_water_holder.GetNodeOrNull("PoolWater") as Node3D) : null);
        _stream_water_node = ((_water_holder != null) ? (_water_holder.GetNodeOrNull("StreamWater") as Node3D) : null);
        _waterfall_node = ((_water_holder != null) ? (_water_holder.GetNodeOrNull("WaterfallRibbon") as Node3D) : null);
        _shards_holder = (GetNodeOrNull("CaveCrystalShards") as Node3D);
        _abyssal_holder = (GetNodeOrNull("CaveAbyssalCrystalShards") as Node3D);
        _crystal_stones_node = (GetNodeOrNull("CaveCrystalStones") as Node3D);
        _abyssal_base_node = (GetNodeOrNull("CaveAbyssalShards") as MeshInstance3D);
        _pebbles_node = (GetNodeOrNull("CavePebbles") as Node3D);
        _speleothems_node = (GetNodeOrNull("CaveSpeleothems") as Node3D);
        _flora_node = (GetNodeOrNull("CaveFlora") as Node3D);
        _beams_node = (GetNodeOrNull("SkylightBeams") as Node3D);
        _door_node = (GetNodeOrNull("AncientBigDoor") as Node3D);
        _pedestal_node = (GetNodeOrNull("GeodeAltarPedestal") as MeshInstance3D);
        _boulders_node = (GetNodeOrNull("CaveBoulders") as Node3D);
        Node terrain_p = GetParent();
        if ((terrain_p != null))
        {
            _ow_terrain = (terrain_p.GetNodeOrNull("Terrain") as Node3D);
            _ow_grass = (terrain_p.GetNodeOrNull("Grass") as Node3D);
            _ow_wispy = (terrain_p.GetNodeOrNull("GrassWispy") as Node3D);
            _ow_trees = (terrain_p.GetNodeOrNull("Trees") as Node3D);
            _ow_rocks = (terrain_p.GetNodeOrNull("Rocks") as Node3D);
            _ow_veg = (terrain_p.GetNodeOrNull("Vegetation") as Node3D);
            _ow_water = (terrain_p.GetNodeOrNull("Water") as Node3D);
            _ow_village = (terrain_p.GetNodeOrNull("Village") as Node3D);
            Node main_n = terrain_p.GetParent();
            _ow_sun = ((main_n != null) ? (main_n.GetNodeOrNull("Sun") as DirectionalLight3D) : null);
        }
        _zone_cull_mode = -1;
        _zone_vis_state = new List<bool> { false, false, false, false, false };
        _last_cull_cam = new Vector3(1e9f, 1e9f, 1e9f);
        _water_uniforms_dirty = true;
    }

    public void update_zone_culling(Vector3 cam_pos, Vector3 cl, float cave_factor)
    {
        if ((Engine.IsEditorHint() || (_cave_shell == null)))
        {
            return;
        }
        if (((cam_pos.DistanceSquaredTo(_last_cull_cam) < 0.36f) && (_zone_cull_mode >= 0)))
        {
            return;
        }
        _last_cull_cam = cam_pos;
        Vector3 sky_c = VVec3(CaveLayout.SKYLIGHT["c"]);
        float d_skylight_2d = new Vector2((cl.X - sky_c.X), (cl.Z - sky_c.Z)).Length();
        float d_mouth_2d = new Vector2(cl.X, cl.Z).Length();
        bool in_crystal_xy = ((absf(cl.X) < 190.0f) && (cl.Z < 260.0f));
        int target_mode = 0;
        if (((cave_factor < 0.03f) && (((!(in_crystal_xy) || (cl.Z < -8.0f)) || ((((cl.Y > 41.0f) && (d_skylight_2d > 42.0f)) && (d_mouth_2d > 54.0f)))))))
        {
            target_mode = 1;
        }
        else if ((((((in_crystal_xy && (cave_factor > 0.85f)) && (cl.Z > 44.0f)) && (cl.Y < 36.0f)) && (d_skylight_2d > 48.0f)) && (d_mouth_2d > 56.0f)))
        {
            target_mode = 2;
        }
        bool show_cave_interior = ((target_mode != 1));
        bool show_overworld = ((((target_mode != 2)) || ((d_mouth_2d < 85.0f))) || ((d_skylight_2d < 60.0f)));
        bool hide_ocean_in_cave = ((((cave_factor > 0.70f) && (cl.Z > 20.0f)) && (cl.Y < 40.0f)));
        List<bool> zone_vis = new List<bool>();
        if ((target_mode == 1))
        {
            zone_vis = new List<bool> { (d_mouth_2d <= 125.0f), (((d_mouth_2d <= 78.0f)) || ((d_skylight_2d <= 72.0f))), (d_skylight_2d <= 85.0f), false, false };
        }
        else
        {
            zone_vis = new List<bool> { (((cl.Z < 94.0f)) || ((d_mouth_2d <= 98.0f))), (cl.Z < 144.0f), ((((cl.Z >= 12.0f) && (cl.Z < 166.0f)) && (cl.X > -72.0f))), (((cl.Z >= 78.0f)) || ((cl.X > -2.0f))), ((((cl.X < -30.0f) && (cl.Z >= 115.0f))) || ((cl.X < -68.0f))) };
        }
        if ((_zone_cull_mode != target_mode))
        {
            _zone_cull_mode = target_mode;
            if ((_lighting_rig != null))
            {
                _lighting_rig.Visible = show_cave_interior;
            }
            if ((_water_holder != null))
            {
                _water_holder.Visible = show_cave_interior;
            }
            if ((_shards_holder != null))
            {
                _shards_holder.Visible = show_cave_interior;
            }
            if ((_crystal_stones_node != null))
            {
                _crystal_stones_node.Visible = show_cave_interior;
            }
            if ((_pebbles_node != null))
            {
                _pebbles_node.Visible = show_cave_interior;
            }
            if ((_speleothems_node != null))
            {
                _speleothems_node.Visible = show_cave_interior;
            }
            if ((_flora_node != null))
            {
                _flora_node.Visible = show_cave_interior;
            }
            if ((_beams_node != null))
            {
                _beams_node.Visible = show_cave_interior;
            }
            if ((_ow_terrain != null))
            {
                _ow_terrain.Visible = show_overworld;
            }
            if ((_ow_grass != null))
            {
                _ow_grass.Visible = show_overworld;
            }
            if ((_ow_wispy != null))
            {
                _ow_wispy.Visible = show_overworld;
            }
            if ((_ow_trees != null))
            {
                _ow_trees.Visible = show_overworld;
            }
            if ((_ow_rocks != null))
            {
                _ow_rocks.Visible = show_overworld;
            }
            if ((_ow_veg != null))
            {
                _ow_veg.Visible = show_overworld;
            }
            if ((_ow_village != null))
            {
                _ow_village.Visible = show_overworld;
            }
            if ((_ow_sun != null))
            {
                _ow_sun.Visible = show_overworld;
            }
        }
        if ((_door_node != null))
        {
            bool want_door = (show_cave_interior && zone_vis[4]);
            if ((_door_node.Visible != want_door))
            {
                _door_node.Visible = want_door;
            }
        }
        if ((_pedestal_node != null))
        {
            bool want_geo = (show_cave_interior && zone_vis[2]);
            if ((_pedestal_node.Visible != want_geo))
            {
                _pedestal_node.Visible = want_geo;
            }
        }
        if ((_geode_reward_node != null))
        {
            bool want_rew = (show_cave_interior && zone_vis[2]);
            if ((_geode_reward_node.Visible != want_rew))
            {
                _geode_reward_node.Visible = want_rew;
            }
        }
        bool want_abyss = (show_cave_interior && ((zone_vis[2] || zone_vis[3])));
        if (((_abyssal_holder != null) && (_abyssal_holder.Visible != want_abyss)))
        {
            _abyssal_holder.Visible = want_abyss;
        }
        if (((_abyssal_base_node != null) && (_abyssal_base_node.Visible != want_abyss)))
        {
            _abyssal_base_node.Visible = want_abyss;
        }
        if (show_cave_interior)
        {
            if (((_lake_water_node != null) && (_lake_water_node.Visible != zone_vis[3])))
            {
                _lake_water_node.Visible = zone_vis[3];
            }
            bool want_grotto_w = (zone_vis[1] || zone_vis[2]);
            if (((_pool_water_node != null) && (_pool_water_node.Visible != want_grotto_w)))
            {
                _pool_water_node.Visible = want_grotto_w;
            }
            if (((_stream_water_node != null) && (_stream_water_node.Visible != want_grotto_w)))
            {
                _stream_water_node.Visible = want_grotto_w;
            }
            if (((_waterfall_node != null) && (_waterfall_node.Visible != want_grotto_w)))
            {
                _waterfall_node.Visible = want_grotto_w;
            }
            for (int zid = 0; zid < 5; zid++)
            {
                bool zv = zone_vis[zid];
                if ((_zone_vis_state[zid] != zv))
                {
                    _zone_vis_state[zid] = zv;
                    GArray arr = VArr(_zoned_mmis[zid]);
                    foreach (Variant mmi in arr)
                    {
                        if ((((mmi.VariantType != Variant.Type.Nil) && is_instance_valid(mmi)) && ((VObj<Node3D>(mmi)).Visible != zv)))
                        {
                            (VObj<Node3D>(mmi)).Visible = zv;
                        }
                    }
                }
            }
        }
        if ((_ow_water != null))
        {
            bool want_ocean = (show_overworld && !(hide_ocean_in_cave));
            if ((_ow_water.Visible != want_ocean))
            {
                _ow_water.Visible = want_ocean;
            }
        }
        if (((_skylight_spot != null) && _skylight_spot.Visible))
        {
            _skylight_spot.Visible = false;
        }
        if (show_cave_interior)
        {
            foreach (OmniLight3D omni in _accent_lights)
            {
                if ((omni != null))
                {
                    bool ok_zone = true;
                    if ((omni.Name.ToString() == "UndergroundLakeOmni"))
                    {
                        ok_zone = zone_vis[3];
                    }
                    else if ((omni.Name.ToString() == "VaultDoorOmni"))
                    {
                        ok_zone = zone_vis[4];
                    }
                    else if ((omni.Name.ToString() == "GeodeCrystalOmni"))
                    {
                        ok_zone = (zone_vis[2] || (cl.X > -28.0f));
                    }
                    else if ((omni.Name.ToString() == "GrottoArchOmni"))
                    {
                        ok_zone = (zone_vis[1] || zone_vis[3]);
                    }
                    float max_r = (omni.OmniRange + 16.0f);
                    omni.Visible = (ok_zone && (cam_pos.DistanceSquaredTo(omni.GlobalPosition) <= (max_r * max_r)));
                }
            }
        }
        if ((_cave_shell != null))
        {
            bool want_shell_shadow = (((target_mode != 1) && (d_skylight_2d < 34.0f)));
            bool want_mouth_shadow = ((d_mouth_2d < 38.0f));
            bool want_shell_vis = !(((((target_mode == 1) && (d_mouth_2d > 125.0f)) && (d_skylight_2d > 85.0f))));
            if ((_cave_shell.Visible != want_shell_vis))
            {
                _cave_shell.Visible = want_shell_vis;
            }
            if ((_cave_shell.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off))
            {
                _cave_shell.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
            if (want_shell_vis)
            {
                foreach (MeshInstance3D chunk_mi in _cave_shell_chunks)
                {
                    if (((chunk_mi == null) || !(is_instance_valid(chunk_mi))))
                    {
                        continue;
                    }
                    int zid = VInt(chunk_mi.GetMeta("zid", 0));
                    bool cvis = ((((zid >= 0) && (zid < 5))) ? zone_vis[zid] : false);
                    if ((chunk_mi.Visible != cvis))
                    {
                        chunk_mi.Visible = cvis;
                    }
                    GeometryInstance3D.ShadowCastingSetting c_sh = GeometryInstance3D.ShadowCastingSetting.Off;
                    if (cvis)
                    {
                        if (((zid == 0) && want_mouth_shadow))
                        {
                            c_sh = GeometryInstance3D.ShadowCastingSetting.On;
                        }
                        else if ((((zid == 1) && want_shell_shadow) && (_cave_shell_shadow_proxy == null)))
                        {
                            c_sh = GeometryInstance3D.ShadowCastingSetting.On;
                        }
                    }
                    if ((chunk_mi.CastShadow != c_sh))
                    {
                        chunk_mi.CastShadow = c_sh;
                    }
                }
            }
            if (((_cave_shell_shadow_proxy != null) && is_instance_valid(_cave_shell_shadow_proxy)))
            {
                bool want_proxy = ((want_shell_vis && want_shell_shadow) && zone_vis[1]);
                if ((_cave_shell_shadow_proxy.Visible != want_proxy))
                {
                    _cave_shell_shadow_proxy.Visible = want_proxy;
                }
            }
        }
        bool want_vault_vfx = (show_cave_interior && zone_vis[4]);
        if ((_door_vfx_active != want_vault_vfx))
        {
            _door_vfx_active = want_vault_vfx;
            foreach (GpuParticles3D gp in _door_particles)
            {
                if (((gp != null) && is_instance_valid(gp)))
                {
                    gp.Emitting = want_vault_vfx;
                    gp.Visible = want_vault_vfx;
                }
            }
            if (!(want_vault_vfx))
            {
                foreach (MeshInstance3D hmi in _door_haze_meshes)
                {
                    if (((hmi != null) && is_instance_valid(hmi)))
                    {
                        hmi.Visible = false;
                    }
                }
            }
        }
    }

    public GDict _load_or_compute_props(Node3D terrain_scene, int seed_val = 1337)
    {
        if (!((_cached_props_data.Count == 0)))
        {
            return _cached_props_data;
        }
        string userCachePath = "user://cache/cave_props_cache.dat";
        foreach (string pathCandidate in new[] { CAVE_PROPS_CACHE_PATH, userCachePath })
        {
            if (FileAccess.FileExists(pathCandidate))
            {
                FileAccess f = FileAccess.Open(pathCandidate, FileAccess.ModeFlags.Read);
                if ((f != null))
                {
                    Variant d = f.GetVar(true);
                    f.Close();
                    if (d.VariantType == Variant.Type.Dictionary)
                    {
                        GDict gd = d.AsGodotDictionary();
                        if (gd.Count > 0)
                        {
                            _cached_props_data = gd;
                            return _cached_props_data;
                        }
                    }
                }
            }
        }
        GDict computed = compute_cave_props(terrain_scene, seed_val);
        _cached_props_data = computed;
        string outPath = Engine.IsEditorHint() ? CAVE_PROPS_CACHE_PATH : userCachePath;
        if (outPath.StartsWith("user://"))
        {
            string dirAbs = ProjectSettings.GlobalizePath(outPath.GetBaseDir());
            if (!DirAccess.DirExistsAbsolute(dirAbs))
            {
                DirAccess.MakeDirRecursiveAbsolute(dirAbs);
            }
        }
        FileAccess f_out = FileAccess.Open(outPath, FileAccess.ModeFlags.Write);
        if ((f_out != null))
        {
            f_out.StoreVar(computed, true);
            f_out.Close();
        }
        return _cached_props_data;
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (Engine.IsEditorHint())
        {
            return;
        }
        Node parent = GetParent();
        if (((_slime_ref == null) || !(is_instance_valid(_slime_ref))))
        {
            if (((parent != null) && (parent.GetParent() != null)))
            {
                _slime_ref = (parent.GetParent().GetNodeOrNull("Slime") as Node3D);
            }
        }
        if (((_ocean_water_mat == null) && (parent != null)))
        {
            MeshInstance3D ow_w = (parent.GetNodeOrNull("Water") as MeshInstance3D);
            if (((ow_w != null) && (ow_w.MaterialOverride is ShaderMaterial)))
            {
                _ocean_water_mat = (ow_w.MaterialOverride as ShaderMaterial);
            }
        }
        Node3D active_water_slime = _slime_ref;
        if ((active_water_slime is Slime slRef && slRef.motor != null && !slRef.motor.in_water && slRef.props != null))
        {
            foreach (Slime other in slRef.props.registered_slimes)
            {
                if ((((is_instance_valid(other) && ((Node3D)other != active_water_slime)) && (other.motor != null)) && other.motor.in_water))
                {
                    active_water_slime = other;
                    break;
                }
            }
        }
        float dt_safe = clampf(delta, 0.0f, 0.05f);
        if ((_wake_points.Count != 12))
        {
            _wake_points.Clear();
            for (int _wi = 0; _wi < 12; _wi++)
            {
                _wake_points.Add(new Vector4(0.0f, -1.0f, 0.0f, 0.0f));
            }
        }
        bool any_in_water = false;
        Vector3 s_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
        Vector3 s_vel = Vector3.Zero;
        float s_rad = 1.6f;
        if (((active_water_slime != null) && is_instance_valid(active_water_slime)))
        {
            Variant m = active_water_slime.Get("motor");
            if ((((m.VariantType != Variant.Type.Nil) && VBool(m.AsGodotObject().Get("in_water"))) && (VFloat(m.AsGodotObject().Get("water_submersion")) > 0.01f)))
            {
                any_in_water = true;
                Variant mod = active_water_slime.Get("model");
                float sc_val = VFloat(active_water_slime.Get("slime_scale"));
                s_rad = ((mod.VariantType != Variant.Type.Nil) ? (((VFloat(mod.AsGodotObject().Get("rest_max_radius")) * sc_val) * VFloat(mod.AsGodotObject().Get("spread")))) : 1.6f);
                s_pos = active_water_slime.GlobalPosition;
                float surf_presence = 1.0f;
                if ((mod.VariantType != Variant.Type.Nil))
                {
                    float foot_y_w = (s_pos.Y - (VFloat(mod.AsGodotObject().Get("rest_half_height")) * sc_val));
                    float top_y_w = (foot_y_w + (VFloat(mod.AsGodotObject().Get("rest_full_height")) * sc_val));
                    float depth_below_surf = maxf((VFloat(m.AsGodotObject().Get("water_y")) - top_y_w), 0.0f);
                    surf_presence = exp((-depth_below_surf * 1.35f));
                    float rest_h_w = clampf((((VFloat(m.AsGodotObject().Get("water_y")) - foot_y_w)) / maxf(sc_val, 0.01f)), 0.0f, (VFloat(mod.AsGodotObject().Get("rest_full_height")) * 0.5f));
                    s_rad = maxf(((VFloat(CallMethod(mod.AsGodotObject(), "call", "rest_radius_at", rest_h_w)) * sc_val) * VFloat(mod.AsGodotObject().Get("spread"))), 0.45f);
                }
                s_vel = VVec3(m.AsGodotObject().Get("velocity"));
                _water_ripple_submersion = (VFloat(m.AsGodotObject().Get("water_submersion")) * surf_presence);
                _water_ripple_pos = s_pos;
                _water_ripple_rad = s_rad;
                if ((_last_wake_pos.DistanceSquaredTo(s_pos) > 2500.0f))
                {
                    for (int wi = 0; wi < 12; wi++)
                    {
                        _wake_points[wi] = new Vector4(0.0f, -1.0f, 0.0f, 0.0f);
                    }
                    _last_wake_pos = s_pos;
                }
                float spd_xz = new Vector2(s_vel.X, s_vel.Z).Length();
                if ((((spd_xz > 0.30f) && (_water_ripple_submersion > 0.08f)) && (surf_presence > 0.15f)))
                {
                    _wake_emit_timer += dt_safe;
                    float d_since = new Vector2((s_pos.X - _last_wake_pos.X), (s_pos.Z - _last_wake_pos.Z)).Length();
                    if (((d_since >= 0.68f) || (_wake_emit_timer >= 0.16f)))
                    {
                        _wake_points[_wake_head] = new Vector4(s_pos.X, 0.0f, s_pos.Z, (clampf((spd_xz / 5.5f), 0.22f, 0.95f) * surf_presence));
                        _wake_head = (((_wake_head + 1)) % 12);
                        _last_wake_pos = s_pos;
                        _wake_emit_timer = 0.0f;
                    }
                }
            }
        }
        if (!(any_in_water))
        {
            _water_ripple_submersion *= exp((-28.0f * dt_safe));
            if ((_water_ripple_submersion < 0.025f))
            {
                _water_ripple_submersion = 0.0f;
                _water_ripple_pos = new Vector3(9999.0f, -9999.0f, 9999.0f);
            }
            s_pos = _water_ripple_pos;
            s_rad = _water_ripple_rad;
            _wake_emit_timer = 0.0f;
        }
        int active_wakes = 0;
        for (int wi = 0; wi < 12; wi++)
        {
            Vector4 wp = _wake_points[wi];
            if ((wp.Y >= 0.0f))
            {
                wp.Y += dt_safe;
                if (any_in_water)
                {
                    if ((wp.Y > 2.65f))
                    {
                        wp = new Vector4(0.0f, -1.0f, 0.0f, 0.0f);
                    }
                }
                else
                {
                    wp.W *= exp((-16.0f * dt_safe));
                    if (((wp.W < 0.02f) || (wp.Y > 2.2f)))
                    {
                        wp = new Vector4(0.0f, -1.0f, 0.0f, 0.0f);
                    }
                }
                _wake_points[wi] = wp;
                if ((wp.Y >= 0.0f))
                {
                    active_wakes += 1;
                }
            }
        }
        bool water_active = ((any_in_water || (_water_ripple_submersion > 0.0f)) || (active_wakes > 0));
        if ((water_active || _water_uniforms_dirty))
        {
            _water_uniforms_dirty = water_active;
            foreach (Variant _it1 in new GArray { _pool_water_mat, _lake_water_mat, _stream_water_mat, _ocean_water_mat })
            {
                ShaderMaterial wmat = VObj<ShaderMaterial>(_it1);
                if ((wmat != null))
                {
                    wmat.SetShaderParameter(SN_SLIME_POS, s_pos);
                    wmat.SetShaderParameter(SN_SLIME_VEL, s_vel);
                    wmat.SetShaderParameter(SN_SLIME_RADIUS, s_rad);
                    wmat.SetShaderParameter(SN_SLIME_SUBMERSION, _water_ripple_submersion);
                    wmat.SetShaderParameter(SN_ACTIVE_WAKE_COUNT, active_wakes);
                    if (((active_wakes > 0) || !(water_active)))
                    {
                        wmat.SetShaderParameter(SN_WAKE_POINTS, ToGArray(_wake_points));
                    }
                }
            }
        }
        if ((((!(_geode_reward_collected) && (((_geode_reward_node == null) || _geode_reward_node.Visible))) && (_geode_reward_mesh != null)) && is_instance_valid(_geode_reward_mesh)))
        {
            _geode_spin_t += delta;
            _geode_reward_mesh.Rotation = _geode_reward_mesh.Rotation with { Y = (_geode_spin_t * 0.42f) };
            _geode_reward_mesh.Position = _geode_reward_mesh.Position with { Y = (sin((_geode_spin_t * 1.9f)) * 0.14f) };
            Node3D core_node = (_geode_reward_mesh.GetNodeOrNull("OrbCore") as Node3D);
            if ((core_node != null))
            {
                core_node.Rotation = core_node.Rotation with { Y = (-_geode_spin_t * 0.72f) };
                core_node.Rotation = core_node.Rotation with { X = (sin((_geode_spin_t * 1.05f)) * 0.08f) };
            }
            for (int sat_i = 0; sat_i < _geode_orb_satellites.Count; sat_i++)
            {
                Node3D sat = _geode_orb_satellites[sat_i];
                if (((sat != null) && is_instance_valid(sat)))
                {
                    float orb_ang = ((_geode_spin_t * ((1.08f + ((float)(sat_i) * 0.16f)))) + ((float)(sat_i) * ((TAU / maxf((float)(_geode_orb_satellites.Count), 1.0f)))));
                    float orb_r = (1.02f + ((float)((sat_i % 2)) * 0.22f));
                    float tilt = ((((sat_i % 2) == 0)) ? 0.34f : -0.30f);
                    sat.Position = new Vector3((cos(orb_ang) * orb_r), ((sin(orb_ang) * tilt) + (0.12f * cos((orb_ang * 2.0f)))), (sin(orb_ang) * orb_r));
                    sat.Rotation = new Vector3((sin(orb_ang) * 0.32f), (-orb_ang + (PI * 0.5f)), (cos(orb_ang) * 0.28f));
                }
            }
        }
        if ((((_door_node != null) && _door_node.Visible) && is_instance_valid(_door_node)))
        {
            float target_awaken = door_idle_glow;
            if (((_slime_ref != null) && is_instance_valid(_slime_ref)))
            {
                float d_door = _slime_ref.GlobalPosition.DistanceTo(_door_node.GlobalPosition);
                target_awaken = clampf((1.0f - (((d_door - 7.5f)) / maxf(door_awaken_distance, 1.0f))), door_idle_glow, 1.0f);
            }
            _door_awaken_val = lerpf(_door_awaken_val, target_awaken, minf((delta * 3.2f), 1.0f));
            float speed_mult = (1.0f + (_door_awaken_val * 0.55f));
            _door_anim_t += (delta * speed_mult);
            _fire_flicker_t += delta;
            if ((absf((_door_awaken_val - _last_pushed_awaken)) > 1e-4f))
            {
                _last_pushed_awaken = _door_awaken_val;
                foreach (ShaderMaterial mat in _torch_flame_mats)
                {
                    if ((mat != null))
                    {
                        mat.SetShaderParameter(SN_AWAKEN_AMOUNT, _door_awaken_val);
                    }
                }
                foreach (ShaderMaterial mat in _torch_card_mats)
                {
                    if ((mat != null))
                    {
                        mat.SetShaderParameter(SN_AWAKEN_AMOUNT, _door_awaken_val);
                    }
                }
                foreach (ShaderMaterial mat in _torch_haze_mats)
                {
                    if ((mat != null))
                    {
                        mat.SetShaderParameter(SN_AWAKEN_AMOUNT, _door_awaken_val);
                    }
                }
            }
            Viewport vp = GetViewport();
            Camera3D cam = ((vp != null) ? vp.GetCamera3D() : null);
            float cam_d_door = ((cam != null) ? cam.GlobalPosition.DistanceTo(_door_node.GlobalPosition) : (((((_slime_ref != null) && is_instance_valid(_slime_ref))) ? _slime_ref.GlobalPosition.DistanceTo(_door_node.GlobalPosition) : 999.0f)));
            bool show_haze = (_door_vfx_active && (cam_d_door <= 38.0f));
            foreach (MeshInstance3D hmi in _door_haze_meshes)
            {
                if ((((hmi != null) && is_instance_valid(hmi)) && (hmi.Visible != show_haze)))
                {
                    hmi.Visible = show_haze;
                }
            }
            if ((((_vault_door_omni != null) && is_instance_valid(_vault_door_omni)) && _vault_door_omni.Visible))
            {
                float ft = _fire_flicker_t;
                float wave_a = (sin((ft * 7.31f)) * 0.42f);
                float wave_b = (sin(((ft * 13.73f) + 1.17f)) * 0.28f);
                float wave_c = (cos(((ft * 21.19f) + 2.41f)) * 0.18f);
                float wave_d = (sin(((ft * 33.47f) + 0.53f)) * 0.12f);
                float flicker_raw = (((wave_a + wave_b) + wave_c) + wave_d);
                float flicker_e = clampf((0.95f + (0.16f * flicker_raw)), 0.76f, 1.16f);
                _vault_door_omni.LightEnergy = (((3.55f + (_door_awaken_val * 0.55f))) * flicker_e);
                float jx = ((((sin((ft * 9.13f)) * 0.6f) + (cos((ft * 19.31f)) * 0.4f))) * 0.14f);
                float jy = ((((sin(((ft * 11.47f) + 0.8f)) * 0.6f) + (sin((ft * 24.71f)) * 0.4f))) * 0.13f);
                float jz = ((((cos(((ft * 8.29f) + 1.9f)) * 0.6f) + (sin((ft * 17.53f)) * 0.4f))) * 0.14f);
                _vault_door_omni.Position = (_vault_door_omni_base_pos + new Vector3(jx, jy, jz));
                Color ember_c = new Color(1.0f, 0.56f, 0.22f);
                Color flame_gold_c = new Color(1.0f, 0.80f, 0.48f);
                float color_t = clampf(((0.50f + (0.42f * flicker_raw)) + (_door_awaken_val * 0.12f)), 0.0f, 1.0f);
                _vault_door_omni.LightColor = ember_c.Lerp(flame_gold_c, color_t);
            }
        }
    }

    public override void _PhysicsProcess(double _delta_d)
    {
        float _delta = (float)_delta_d;
        if ((((Engine.IsEditorHint() || _geode_reward_collected) || (_zone_cull_mode == 1)) || (_geode_reward_node == null)))
        {
            return;
        }
        GArray candidates = new GArray();
        Node parent = GetParent();
        Node main_node = ((parent != null) ? parent.GetParent() : null);
        if ((main_node != null))
        {
            Node eco = main_node.GetNodeOrNull("Ecosystem");
            if (((eco != null) && (eco.Get("registered_slimes").VariantType != Variant.Type.Nil)))
            {
                candidates.AddRange(((SlimeProps)eco).registered_slimes);
            }
            Node direct_slime = main_node.GetNodeOrNull("Slime");
            if (((direct_slime != null) && !(candidates.Contains(direct_slime))))
            {
                candidates.Add(direct_slime);
            }
        }
        Vector3 rpos = _geode_reward_node.GlobalPosition;
        foreach (Variant s in candidates)
        {
            if (!(is_instance_valid(s)))
            {
                continue;
            }
            Vector3 sp = (VObj<Node3D>(s)).GlobalPosition;
            float dx = (sp.X - rpos.X);
            float dz = (sp.Z - rpos.Z);
            float dy = absf((sp.Y - rpos.Y));
            if ((((((dx * dx) + (dz * dz))) <= 7.84f) && (dy <= 3.5f)))
            {
                _collect_geode_reward(s);
                break;
            }
        }
    }

    public void _register_crystal_props_deferred()
    {
        if ((Engine.IsEditorHint() || (_pending_crystal_props.Count == 0)))
        {
            return;
        }
        Node parent = GetParent();
        Node main_node = ((parent != null) ? parent.GetParent() : null);
        SlimeProps eco = ((main_node != null) ? (main_node.GetNodeOrNull("Ecosystem") as SlimeProps) : null);
        if ((eco == null))
        {
            return;
        }
        foreach (GDict item in _pending_crystal_props)
        {
            MeshInstance3D mi = VObj<MeshInstance3D>(item["mi"]);
            ShaderMaterial mat = VObj<ShaderMaterial>(item["mat"]);
            if (((mi == null) || !(is_instance_valid(mi))))
            {
                continue;
            }
            eco.register_external_prop(mi, mat, VInt(item["shape"]), VVec3(item["half"]), VFloat(item["base_r"]), VInt(item["sides"]), VFloat(item["vol"]), true, new StringName("cave_crystals"), true, true, true);
        }
        _pending_crystal_props.Clear();
    }

    public void _collect_geode_reward(Variant collector)
    {
        if (_geode_reward_collected)
        {
            return;
        }
        _geode_reward_collected = true;
        SetPhysicsProcess(false);
        Variant target_slime = collector;
        if ((((collector.VariantType != Variant.Type.Nil) && (collector.VariantType == Variant.Type.Object && collector.AsGodotObject() is GodotObject)) && (((GodotObject)collector).Get("role").VariantType != Variant.Type.Nil)))
        {
            Node main_node = ((GetParent() != null) ? GetParent().GetParent() : null);
            Node player_slime = ((main_node != null) ? main_node.GetNodeOrNull("Slime") : null);
            if ((((player_slime != null) && (((GodotObject)collector) != player_slime)) && (VInt(((GodotObject)collector).Get("role")) != 0)))
            {
                target_slime = player_slime;
            }
        }
        if (((target_slime.VariantType != Variant.Type.Nil) && VBool(CallMethod(target_slime.AsGodotObject(), "has_method", "add_volume"))))
        {
            CallMethod(target_slime.AsGodotObject(), "add_volume", geode_volume_bonus);
        }
        if ((_geode_reward_mesh != null))
        {
            _geode_reward_mesh.Visible = false;
        }
        if ((_geode_reward_area != null))
        {
            _geode_reward_area.Monitoring = false;
        }
        SceneTree st = GetTree();
        if ((st != null))
        {
            st.CallGroup("hud", "show_toast", Format("Geode Heart Absorbed! (+%.1f m³)", geode_volume_bonus), new Color(0.55f, 0.94f, 1.0f), 4.0f);
        }
        if ((DisplayServer.GetName() != "headless"))
        {
            Node sm = GetNodeOrNull("/root/SettingsManager");
            if (((sm != null) && sm.HasMethod("play_ui_sound")))
            {
                ((SlimeSettings)sm).play_ui_sound("confirm");
            }
        }
    }

    public void _on_geode_area_body_entered(Node3D body)
    {
        if ((_geode_reward_collected || (body == null)))
        {
            return;
        }
        Node p = body.GetParent();
        if (((p != null) && p.HasMethod("add_volume")))
        {
            _collect_geode_reward(p);
        }
    }

    public bool is_geode_reward_collected()
    {
        return _geode_reward_collected;
    }

    public void _clear_generated_children()
    {
        _pending_crystal_props.Clear();
        _crystal_mat_cache.Clear();
        _cave_shell_chunks.Clear();
        _cave_shell_shadow_proxy = null;
        _zoned_mmis = new GArray { new GArray(), new GArray(), new GArray(), new GArray(), new GArray() };
        _cave_boulder_shapes.Clear();
        if ((!(Engine.IsEditorHint()) && IsInsideTree()))
        {
            Node parent = GetParent();
            Node main_node = ((parent != null) ? parent.GetParent() : null);
            SlimeProps eco = ((main_node != null) ? (main_node.GetNodeOrNull("Ecosystem") as SlimeProps) : null);
            if ((eco != null))
            {
                eco.clear_external_group(new StringName("cave_crystals"));
            }
        }
        foreach (Node c in GetChildren())
        {
            if (((((c is CaveOriginNode) || c.HasMeta("_authored")) || (c.SceneFilePath != "")) || (((c.Name.ToString() == "CaveLighting") && (c.Owner != null)))))
            {
                continue;
            }
            RemoveChild(c);
            c.Free();
        }
    }

    public void _editor_export_layout()
    {
        CaveOriginNode origin = (GetNodeOrNull("CaveOrigin") as CaveOriginNode);
        if ((origin != null))
        {
            origin.export_layout_resource();
            layout_data = CaveLayout.load_active_layout();
        }
        else
        {
            push_warning("[CaveSystem] No CaveOrigin child node found to export.");
        }
    }

    public void _editor_rebuild_preview()
    {
        Node parent_ts = GetParent();
        if ((parent_ts != null))
        {
            rebuild_cave((parent_ts as Node3D), ((bake_config != null) ? bake_config.seed_val : 1337), false);
        }
    }

    public ShaderMaterial _get_cave_rock_material()
    {
        if ((_cached_rock_mat == null))
        {
            _cached_rock_mat = new ShaderMaterial();
            _cached_rock_mat.Shader = (GD.Load("res://terrain/cave_rock.gdshader") as Shader);
            Texture2D rock_tex = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
            Texture2D floor_tex = (GD.Load("res://assets/nature/PathRocks_Diffuse.png") as Texture2D);
            if ((rock_tex != null))
            {
                _cached_rock_mat.SetShaderParameter("rock_texture", rock_tex);
            }
            if ((floor_tex != null))
            {
                _cached_rock_mat.SetShaderParameter("floor_texture", floor_tex);
            }
        }
        _cached_rock_mat.SetShaderParameter("cave_origin_xz", new Vector2(CaveLayout.ORIGIN.X, CaveLayout.ORIGIN.Z));
        _cached_rock_mat.SetShaderParameter("cave_fwd_xz", CaveLayout.FWD_XZ);
        _cached_rock_mat.SetShaderParameter("cave_right_xz", CaveLayout.RIGHT_XZ);
        Vector3 sky_c_mat = VVec3(CaveLayout.SKYLIGHT["c"]);
        _cached_rock_mat.SetShaderParameter("skylight_local_xz", new Vector2(sky_c_mat.X, sky_c_mat.Z));
        _cached_rock_mat.SetShaderParameter("greybox_mode", greybox_mode);
        return _cached_rock_mat;
    }

    public static int _cave_zone_for_world_pos(Vector3 wp)
    {
        Vector3 cl = CaveLayout.to_local(wp);
        if ((cl.Z < 42.0f))
        {
            return 0;
        }
        if (((cl.Z < 106.0f) && (cl.X <= 0.0f)))
        {
            return 1;
        }
        if (((cl.Z < 130.0f) && (cl.X > 0.0f)))
        {
            return 2;
        }
        if ((cl.X >= -75.0f))
        {
            return 3;
        }
        return 4;
    }

    public static ArrayMesh _build_decimated_shadow_mesh(Vector3[] src_verts, int[] src_indices, float grid_step = 0.92f)
    {
        float inv = (1.0f / maxf(grid_step, 0.25f));
        GDict cell_to_idx = new GDict();
        List<Vector3> sum_pos = new List<Vector3>();
        List<int> sum_cnt = new List<int>();
        var vmap = new List<int>();
        ResizeList(vmap, src_verts.Length);
        for (int vi = 0; vi < src_verts.Length; vi++)
        {
            Vector3 p = src_verts[vi];
            Vector3I key = new Vector3I(roundi((p.X * inv)), roundi((p.Y * inv)), roundi((p.Z * inv)));
            int ci = DInt(cell_to_idx, key, -1);
            if ((ci < 0))
            {
                ci = sum_pos.Count;
                cell_to_idx[key] = ci;
                sum_pos.Add(p);
                sum_cnt.Add(1);
            }
            else
            {
                sum_pos[ci] += p;
                sum_cnt[ci] += 1;
            }
            vmap[vi] = ci;
        }
        var out_verts = new List<Vector3>();
        ResizeList(out_verts, sum_pos.Count);
        for (int i = 0; i < sum_pos.Count; i++)
        {
            out_verts[i] = (sum_pos[i] / (float)(sum_cnt[i]));
        }
        var out_idx = new List<int>();
        int tri_n = (src_indices.Length / 3);
        for (int ti = 0; ti < tri_n; ti++)
        {
            int b = (ti * 3);
            int a = vmap[src_indices[b]];
            int bb = vmap[src_indices[(b + 1)]];
            int c = vmap[src_indices[(b + 2)]];
            if ((((a == bb) || (bb == c)) || (a == c)))
            {
                continue;
            }
            out_idx.Add(a);
            out_idx.Add(bb);
            out_idx.Add(c);
        }
        if ((out_idx.Count == 0))
        {
            return null;
        }
        GArray arr = new GArray();
        arr.Resize((int)(Mesh.ArrayType.Max));
        arr[(int)(Mesh.ArrayType.Vertex)] = Variant.From(out_verts.ToArray());
        arr[(int)(Mesh.ArrayType.Index)] = Variant.From(out_idx.ToArray());
        ArrayMesh mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return mesh;
    }

    public void _attach_shadow_proxy_node(MeshInstance3D shell, Mesh sh_mesh, Aabb aabb)
    {
        if ((sh_mesh == null))
        {
            return;
        }
        MeshInstance3D sp = new MeshInstance3D();
        sp.Name = "CaveShellChunk_1_Shadow";
        sp.Mesh = sh_mesh;
        sp.Layers = (uint)(2);
        sp.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        sp.CustomAabb = aabb;
        sp.Visible = false;
        shell.AddChild(sp);
        _cave_shell_shadow_proxy = sp;
    }

    public void _build_chunked_cave_shell(MeshInstance3D shell, ArrayMesh cave_mesh, Material mat)
    {
        _cave_shell_chunks.Clear();
        _cave_shell_shadow_proxy = null;
        if ((cave_mesh.GetSurfaceCount() == 0))
        {
            return;
        }
        GArray arrs = cave_mesh.SurfaceGetArrays(0);
        List<Vector3> verts = VVec3List(arrs[(int)(Mesh.ArrayType.Vertex)]);
        if ((verts.Count == 0))
        {
            return;
        }
        if (ResourceLoader.Exists(CAVE_SHELL_CHUNKS_PATH))
        {
            ArrayMesh cached = (GD.Load(CAVE_SHELL_CHUNKS_PATH) as ArrayMesh);
            if ((((cached != null) && (VInt(cached.GetMeta("vert_count", -1)) == verts.Count)) && VBool(cached.GetMeta("has_shadow_proxy_v2", false))))
            {
                List<int> zids = VIntList(cached.GetMeta("zids", Array.Empty<int>()));
                GArray aabbs = VArr(cached.GetMeta("aabbs", new GArray()));
                int chunk_surf_n = zids.Count;
                if ((((chunk_surf_n > 0) && (chunk_surf_n <= cached.GetSurfaceCount())) && (aabbs.Count == chunk_surf_n)))
                {
                    Aabb z1_aabb = new Aabb();
                    for (int si = 0; si < chunk_surf_n; si++)
                    {
                        ArrayMesh c_mesh = new ArrayMesh();
                        c_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, cached.SurfaceGetArrays(si));
                        MeshInstance3D chunk_mi = new MeshInstance3D();
                        int zid = (int)(zids[si]);
                        chunk_mi.Name = Format("CaveShellChunk_%d", zid);
                        chunk_mi.SetMeta("zid", zid);
                        chunk_mi.Mesh = c_mesh;
                        chunk_mi.MaterialOverride = mat;
                        chunk_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                        chunk_mi.CustomAabb = VAabb(aabbs[si]);
                        if ((zid == 1))
                        {
                            z1_aabb = chunk_mi.CustomAabb;
                        }
                        shell.AddChild(chunk_mi);
                        _cave_shell_chunks.Add(chunk_mi);
                    }
                    if ((cached.GetSurfaceCount() > chunk_surf_n))
                    {
                        ArrayMesh sh_mesh = new ArrayMesh();
                        sh_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, cached.SurfaceGetArrays(chunk_surf_n));
                        _attach_shadow_proxy_node(shell, sh_mesh, z1_aabb);
                    }
                    return;
                }
            }
        }
        List<Vector3> normals = VVec3List(arrs[(int)(Mesh.ArrayType.Normal)]);
        List<Color> colors = VColorList(arrs[(int)(Mesh.ArrayType.Color)]);
        List<Vector2> uvs = VVec2List(arrs[(int)(Mesh.ArrayType.TexUV)]);
        List<int> indices = VIntList(arrs[(int)(Mesh.ArrayType.Index)]);
        bool has_nrm = (normals.Count == verts.Count);
        bool has_col = (colors.Count == verts.Count);
        bool has_uv = (uvs.Count == verts.Count);
        bool use_idx = !((indices.Count == 0));
        int tri_count = (((use_idx ? indices.Count : verts.Count)) / 3);
        List<int[]> zone_tris = new List<int[]>();
        for (int _z = 0; _z < 5; _z++)
        {
            zone_tris.Add(Array.Empty<int>());
        }
        for (int ti = 0; ti < tri_count; ti++)
        {
            int b = (ti * 3);
            int i0 = (use_idx ? indices[b] : b);
            int i1 = (use_idx ? indices[(b + 1)] : ((b + 1)));
            int i2 = (use_idx ? indices[(b + 2)] : ((b + 2)));
            Vector3 centroid = ((((verts[i0] + verts[i1]) + verts[i2])) * ((1.0f / 3.0f)));
            int zid = _cave_zone_for_world_pos(centroid);
            int[] zarr = zone_tris[zid];
            zarr = AppendArray(zarr, i0);
            zarr = AppendArray(zarr, i1);
            zarr = AppendArray(zarr, i2);
        }
        var vmap_local = new List<int>();
        ResizeList(vmap_local, verts.Count);
        var vmap_stamp = new List<int>();
        ResizeList(vmap_stamp, verts.Count);
        int stamp = 0;
        ArrayMesh cache_pack = new ArrayMesh();
        var cache_zids = new List<int>();
        List<Aabb> cache_aabbs = new List<Aabb>();
        for (int zid = 0; zid < 5; zid++)
        {
            int[] tris = zone_tris[zid];
            if ((tris == null || tris.Length == 0))
            {
                continue;
            }
            stamp += 1;
            var c_verts = new List<Vector3>();
            var c_normals = new List<Vector3>();
            var c_colors = new List<Color>();
            var c_uvs = new List<Vector2>();
            var c_indices = new List<int>();
            ResizeList(c_indices, tris.Length);
            Vector3 min_pt = new Vector3(INF, INF, INF);
            Vector3 max_pt = new Vector3(-INF, -INF, -INF);
            for (int k = 0; k < tris.Length; k++)
            {
                int gi = tris[k];
                int li = default;
                if ((vmap_stamp[gi] == stamp))
                {
                    li = vmap_local[gi];
                }
                else
                {
                    li = c_verts.Count;
                    vmap_stamp[gi] = stamp;
                    vmap_local[gi] = li;
                    Vector3 vp = verts[gi];
                    c_verts.Add(vp);
                    if (has_nrm)
                    {
                        c_normals.Add(normals[gi]);
                    }
                    if (has_col)
                    {
                        c_colors.Add(colors[gi]);
                    }
                    if (has_uv)
                    {
                        c_uvs.Add(uvs[gi]);
                    }
                    min_pt.X = minf(min_pt.X, vp.X);
                    min_pt.Y = minf(min_pt.Y, vp.Y);
                    min_pt.Z = minf(min_pt.Z, vp.Z);
                    max_pt.X = maxf(max_pt.X, vp.X);
                    max_pt.Y = maxf(max_pt.Y, vp.Y);
                    max_pt.Z = maxf(max_pt.Z, vp.Z);
                }
                c_indices[k] = li;
            }
            GArray c_arrs = new GArray();
            c_arrs.Resize((int)(Mesh.ArrayType.Max));
            c_arrs[(int)(Mesh.ArrayType.Vertex)] = Variant.From(c_verts.ToArray());
            if (has_nrm)
            {
                c_arrs[(int)(Mesh.ArrayType.Normal)] = Variant.From(c_normals.ToArray());
            }
            if (has_col)
            {
                c_arrs[(int)(Mesh.ArrayType.Color)] = Variant.From(c_colors.ToArray());
            }
            if (has_uv)
            {
                c_arrs[(int)(Mesh.ArrayType.TexUV)] = Variant.From(c_uvs.ToArray());
            }
            c_arrs[(int)(Mesh.ArrayType.Index)] = Variant.From(c_indices.ToArray());
            ArrayMesh c_mesh = new ArrayMesh();
            c_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, c_arrs);
            Aabb chunk_aabb = new Aabb(min_pt, (max_pt - min_pt)).Grow(0.5f);
            MeshInstance3D chunk_mi = new MeshInstance3D();
            chunk_mi.Name = Format("CaveShellChunk_%d", zid);
            chunk_mi.SetMeta("zid", zid);
            chunk_mi.Mesh = c_mesh;
            chunk_mi.MaterialOverride = mat;
            chunk_mi.CastShadow = shell.CastShadow;
            chunk_mi.CustomAabb = chunk_aabb;
            shell.AddChild(chunk_mi);
            _cave_shell_chunks.Add(chunk_mi);
            cache_pack.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, c_arrs);
            cache_zids.Add(zid);
            cache_aabbs.Add(chunk_aabb);
            if ((zid == 1))
            {
                ArrayMesh sh_proxy = _build_decimated_shadow_mesh(c_verts.ToArray(), c_indices.ToArray(), 1.65f);
                if ((sh_proxy != null))
                {
                    _attach_shadow_proxy_node(shell, sh_proxy, chunk_aabb);
                }
            }
        }
        if (((_cave_shell_shadow_proxy != null) && (_cave_shell_shadow_proxy.Mesh is ArrayMesh)))
        {
            ArrayMesh shm = (_cave_shell_shadow_proxy.Mesh as ArrayMesh);
            if ((shm.GetSurfaceCount() > 0))
            {
                cache_pack.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, shm.SurfaceGetArrays(0));
            }
        }
        if ((cache_pack.GetSurfaceCount() > 0))
        {
            cache_pack.SetMeta("vert_count", verts.Count);
            cache_pack.SetMeta("zids", Variant.From(cache_zids.ToArray()));
            cache_pack.SetMeta("aabbs", ToGArray(cache_aabbs));
            cache_pack.SetMeta("has_shadow_proxy_v2", true);
            _save_cached_res(cache_pack, CAVE_SHELL_CHUNKS_PATH);
        }
    }

    public void _add_zoned_multimeshes(Node3D parent_node, string base_name, Mesh mesh, GArray xforms, GArray colors, GeometryInstance3D.ShadowCastingSetting cast_shadow, Material mat_ov = null, float vis_end = 0.0f, float vis_margin = 0.0f, float aabb_grow = 3.0f)
    {
        if ((((parent_node == null) || (mesh == null)) || (xforms.Count == 0)))
        {
            return;
        }
        List<GArray> zone_xfs = new List<GArray> { new GArray(), new GArray(), new GArray(), new GArray(), new GArray() };
        List<GArray> zone_cols = new List<GArray> { new GArray(), new GArray(), new GArray(), new GArray(), new GArray() };
        bool use_cols = (colors.Count == xforms.Count);
        for (int i = 0; i < xforms.Count; i++)
        {
            Transform3D xf = VTransform3D(xforms[i]);
            int zid = _cave_zone_for_world_pos(xf.Origin);
            zone_xfs[zid].Add(xf);
            if (use_cols)
            {
                zone_cols[zid].Add(colors[i]);
            }
        }
        for (int zid = 0; zid < 5; zid++)
        {
            GArray zxfs = zone_xfs[zid];
            if ((zxfs.Count == 0))
            {
                continue;
            }
            Vector3 min_pt = new Vector3(INF, INF, INF);
            Vector3 max_pt = new Vector3(-INF, -INF, -INF);
            for (int i = 0; i < zxfs.Count; i++)
            {
                Vector3 o = (VTransform3D(zxfs[i])).Origin;
                min_pt.X = minf(min_pt.X, o.X);
                min_pt.Y = minf(min_pt.Y, o.Y);
                min_pt.Z = minf(min_pt.Z, o.Z);
                max_pt.X = maxf(max_pt.X, o.X);
                max_pt.Y = maxf(max_pt.Y, o.Y);
                max_pt.Z = maxf(max_pt.Z, o.Z);
            }
            Vector3 center = (((min_pt + max_pt)) * 0.5f);
            MultiMesh mm = new MultiMesh();
            mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
            mm.UseColors = use_cols;
            mm.Mesh = mesh;
            mm.InstanceCount = zxfs.Count;
            GArray zcols = zone_cols[zid];
            for (int i = 0; i < zxfs.Count; i++)
            {
                Transform3D xf = VTransform3D(zxfs[i]);
                xf.Origin -= center;
                mm.SetInstanceTransform(i, xf);
                if (use_cols)
                {
                    mm.SetInstanceColor(i, VColor(zcols[i]));
                }
            }
            MultiMeshInstance3D mmi = new MultiMeshInstance3D();
            mmi.Name = FormatArgs("%s_Z%d", base_name, zid);
            mmi.Position = center;
            mmi.Multimesh = mm;
            mmi.CastShadow = cast_shadow;
            if ((mat_ov != null))
            {
                mmi.MaterialOverride = mat_ov;
            }
            if ((vis_end > 0.0f))
            {
                mmi.VisibilityRangeEnd = vis_end;
                mmi.VisibilityRangeEndMargin = vis_margin;
                mmi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            }
            mmi.CustomAabb = new Aabb((min_pt - center), (max_pt - min_pt)).Grow(aabb_grow);
            parent_node.AddChild(mmi);
            VArr(_zoned_mmis[zid]).Add(mmi);
        }
    }

    public void _build_interior_lighting_rig()
    {
        Node existing = GetNodeOrNull("CaveLighting");
        if ((existing != null))
        {
            return;
        }
        Node3D rig = new Node3D();
        rig.Name = "CaveLighting";
        AddChild(rig);
        ReflectionProbe probe = new ReflectionProbe();
        probe.Name = "CaveInteriorProbe";
        probe.Interior = true;
        probe.BoxProjection = false;
        probe.UpdateMode = ReflectionProbe.UpdateModeEnum.Once;
        probe.AmbientMode = ReflectionProbe.AmbientModeEnum.Color;
        probe.AmbientColor = new Color(0.38f, 0.43f, 0.52f, 1.0f);
        probe.AmbientColorEnergy = 0.65f;
        Vector3 p_center = CaveLayout.to_world(new Vector3(-68.0f, 24.0f, 116.0f));
        probe.Basis = new Basis(new Vector3(CaveLayout.RIGHT_XZ.X, 0.0f, CaveLayout.RIGHT_XZ.Y), Vector3.Up, new Vector3(-CaveLayout.FWD_XZ.X, 0.0f, -CaveLayout.FWD_XZ.Y));
        probe.Position = p_center;
        probe.Size = new Vector3(286.0f, 56.0f, 244.0f);
        rig.AddChild(probe);
        SpotLight3D key_spot = new SpotLight3D();
        key_spot.Name = "SkylightKeySpot";
        Vector3 sky_c_spot = VVec3(CaveLayout.SKYLIGHT["c"]);
        Vector3 mound_c_spot = VVec3(CaveLayout.MOUND["c"]);
        Vector3 sky_from = CaveLayout.to_world(new Vector3((sky_c_spot.X + 2.0f), 64.0f, (sky_c_spot.Z - 2.0f)));
        Vector3 sky_aim = CaveLayout.to_world(new Vector3(mound_c_spot.X, 20.0f, mound_c_spot.Z));
        key_spot.LightColor = new Color(1.0f, 0.95f, 0.84f, 1.0f);
        key_spot.LightEnergy = 0.0f;
        key_spot.Visible = false;
        key_spot.SpotRange = 74.0f;
        key_spot.SpotAttenuation = 0.85f;
        key_spot.SpotAngle = 40.0f;
        key_spot.SpotAngleAttenuation = 2.05f;
        key_spot.ShadowEnabled = true;
        key_spot.LightCullMask = (uint)(3);
        key_spot.ShadowBias = 0.08f;
        key_spot.ShadowNormalBias = 0.2f;
        key_spot.ShadowBlur = 0.0f;
        rig.AddChild(key_spot);
        key_spot.LookAtFromPosition(sky_from, sky_aim, Vector3.Up);
        GArray accents = new GArray { new GArray { "CollapseBounceOmni", new Vector3(-56.0f, 26.5f, 67.0f), new Color(0.98f, 0.88f, 0.72f), 1.15f, 29.0f, 1.45f }, new GArray { "TwilightArchOmni", new Vector3(-34.0f, 22.5f, 42.0f), new Color(0.95f, 0.78f, 0.52f), 1.35f, 22.0f, 1.50f }, new GArray { "GrottoArchOmni", new Vector3(-42.0f, 20.8f, 86.0f), new Color(0.32f, 0.86f, 0.98f), 1.65f, 24.0f, 1.45f }, new GArray { "SpiralLedgeStartOmni", new Vector3(-73.0f, 23.5f, 81.0f), new Color(0.65f, 0.55f, 1.0f), 1.45f, 22.0f, 1.45f }, new GArray { "GeodeCrystalOmni", new Vector3(5.5f, 20.8f, 55.0f), new Color(0.56f, 0.72f, 1.0f), 4.20f, 44.0f, 0.85f }, new GArray { "UndergroundLakeOmni", new Vector3(-6.0f, 15.2f, 178.0f), new Color(0.58f, 0.92f, 1.00f), 5.10f, 116.0f, 0.60f }, new GArray { "VaultDoorOmni", new Vector3(-183.6f, 7.2f, 66.4f), new Color(0.96f, 0.80f, 0.56f), 3.65f, 42.0f, 0.96f } };
        foreach (Variant _it2 in accents)
        {
            GArray a = VArr(_it2);
            OmniLight3D omni = new OmniLight3D();
            omni.Name = str(a[0]);
            omni.Position = CaveLayout.to_world(VVec3(a[1]));
            omni.LightColor = VColor(a[2]);
            omni.LightEnergy = VFloat(a[3]);
            omni.OmniRange = VFloat(a[4]);
            omni.OmniAttenuation = VFloat(a[5]);
            omni.ShadowEnabled = false;
            omni.DistanceFadeEnabled = true;
            omni.DistanceFadeBegin = 55.0f;
            omni.DistanceFadeLength = 20.0f;
            rig.AddChild(omni);
        }
    }

    public static float _dist_to_segment_2d(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = (b - a);
        float l2 = ab.LengthSquared();
        if ((l2 < 1e-6f))
        {
            return p.DistanceTo(a);
        }
        float t = clampf((((p - a)).Dot(ab) / l2), 0.0f, 1.0f);
        return p.DistanceTo((a + (ab * t)));
    }

    public static bool _is_clear_of_all_routes(float u, float s, float min_clear)
    {
        Vector2 pt = new Vector2(u, s);
        if ((pt.DistanceTo(new Vector2(CaveLayout.SPAWN.X, CaveLayout.SPAWN.Z)) < (min_clear + 2.2f)))
        {
            return false;
        }
        Vector3 gc = VVec3(VDict(CaveLayout.CHAMBERS["geode_pocket"])["c"]);
        if ((pt.DistanceTo(new Vector2(gc.X, gc.Z)) < (min_clear + 1.5f)))
        {
            return false;
        }
        if ((pt.DistanceTo(new Vector2(-52.0f, 74.0f)) < (min_clear + 1.5f)))
        {
            return false;
        }
        Vector3 aa_c = VVec3(VDict(CaveLayout.CHAMBERS["abyssal_atrium"])["c"]);
        if ((pt.DistanceTo(new Vector2(aa_c.X, aa_c.Z)) < (min_clear + 2.0f)))
        {
            return false;
        }
        GArray lake_nodes_cl = VArr(CaveLayout.TUNNELS["lake_tunnel"]);
        Vector3 lake_entry_pt = VVec3(VDict(lake_nodes_cl[(lake_nodes_cl.Count - 1)])["p"]);
        if ((pt.DistanceTo(new Vector2(lake_entry_pt.X, lake_entry_pt.Z)) < (min_clear + 2.0f)))
        {
            return false;
        }
        if ((pt.DistanceTo(new Vector2(-182.0f, 68.0f)) < (min_clear + 3.0f)))
        {
            return false;
        }
        foreach (Variant _it3 in new GArray { "twilight_passage", "hall_throat", "stream_grotto", "split_crawlway", "deep_descent", "lake_tunnel", "lake_shoreline", "door_tunnel" })
        {
            string tname = VStr(_it3);
            GArray nodes = VArr(CaveLayout.TUNNELS[tname]);
            float req = (min_clear + (((tname == "split_crawlway") ? 2.0f : (((tname == "lake_shoreline") ? 4.2f : 1.6f)))));
            for (int i = 0; i < (nodes.Count - 1); i++)
            {
                Vector3 pa = VVec3(VDict(nodes[i])["p"]);
                Vector3 pb = VVec3(VDict(nodes[(i + 1)])["p"]);
                if ((_dist_to_segment_2d(pt, new Vector2(pa.X, pa.Z), new Vector2(pb.X, pb.Z)) < req))
                {
                    return false;
                }
            }
        }
        if ((_dist_to_segment_2d(pt, new Vector2(-32.0f, 40.5f), new Vector2(-27.0f, 42.5f)) < (min_clear + 2.2f)))
        {
            return false;
        }
        GArray lpts = CaveLayout.LEDGE_ROUTE;
        for (int i = 0; i < (lpts.Count - 1); i++)
        {
            Vector3 pa = VVec3(lpts[i]);
            Vector3 pb = VVec3(lpts[(i + 1)]);
            if ((_dist_to_segment_2d(pt, new Vector2(pa.X, pa.Z), new Vector2(pb.X, pb.Z)) < (min_clear + 2.5f)))
            {
                return false;
            }
        }
        return true;
    }

    public static float _sample_ceiling_y(CaveSDF sdf, float u, float y_start, float s, float y_max = 54.0f)
    {
        float y = y_start;
        float prev_f = sdf.eval_sdf_full(u, y, s, GEOFENCE_OVERWORLD_H);
        while ((y < y_max))
        {
            y += 0.6f;
            float cur_f = sdf.eval_sdf_full(u, y, s, GEOFENCE_OVERWORLD_H);
            if (((prev_f < 0.0f) && (cur_f >= 0.0f)))
            {
                float lo = (y - 0.6f);
                float hi = y;
                for (int _i = 0; _i < 4; _i++)
                {
                    float mid = (0.5f * ((lo + hi)));
                    if ((sdf.eval_sdf_full(u, mid, s, GEOFENCE_OVERWORLD_H) >= 0.0f))
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                return (0.5f * ((lo + hi)));
            }
            prev_f = cur_f;
        }
        return y_max;
    }

    public static float _sample_floor_y(CaveSDF sdf, float u, float y_start, float s)
    {
        Vector3 wp = CaveLayout.to_world(new Vector3(u, y_start, s));
        return sample_sdf_floor_below(wp.X, wp.Z, y_start, GEOFENCE_OVERWORLD_H).W;
    }

    public static float _sample_exterior_sdf_y(CaveSDF sdf, Node3D terrain_scene, float u, float s)
    {
        Vector3 w_xz = CaveLayout.to_world(new Vector3(u, 26.0f, s));
        float ov_h = ((terrain_scene != null) ? VFloat(terrain_scene.Call("sample_height", w_xz.X, w_xz.Z)) : CaveLayout.ORIGIN.Y);
        float y_top = maxf((ov_h + 6.0f), 38.0f);
        float y_prev = y_top;
        float prev_f = sdf.eval_sdf_full(u, y_prev, s, ov_h);
        float y_cur = (y_prev - 0.5f);
        while ((y_cur >= 20.0f))
        {
            float cur_f = sdf.eval_sdf_full(u, y_cur, s, ov_h);
            if (((prev_f < 0.0f) && (cur_f >= 0.0f)))
            {
                float lo = y_cur;
                float hi = y_prev;
                for (int _b = 0; _b < 5; _b++)
                {
                    float mid = (0.5f * ((lo + hi)));
                    if ((sdf.eval_sdf_full(u, mid, s, ov_h) >= 0.0f))
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid;
                    }
                }
                return (0.5f * ((lo + hi)));
            }
            y_prev = y_cur;
            prev_f = cur_f;
            y_cur -= 0.5f;
        }
        return ov_h;
    }
    public static GDict _extracted_mesh_cache = new GDict();
    public static List<ConvexPolygonShape3D> _cached_rock_convex_shapes = new List<ConvexPolygonShape3D>();
    public static List<Mesh> _cached_rock_meshes = new List<Mesh>();

    public List<Mesh> _load_rock_meshes()
    {
        if (!((_cached_rock_meshes.Count == 0)))
        {
            return _cached_rock_meshes;
        }
        StandardMaterial3D rock_mat = new StandardMaterial3D();
        Texture2D rock_tex = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
        if ((rock_tex != null))
        {
            rock_mat.AlbedoTexture = rock_tex;
        }
        rock_mat.AlbedoColor = new Color(0.84f, 0.82f, 0.78f);
        rock_mat.Roughness = 0.92f;
        rock_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        rock_mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
        List<Mesh> @out = new List<Mesh>();
        foreach (Variant _it4 in new GArray { "res://assets/nature/Rock_Medium_1.gltf", "res://assets/nature/Rock_Medium_2.gltf", "res://assets/nature/Rock_Medium_3.gltf" })
        {
            string p = VStr(_it4);
            PackedScene sc = (GD.Load(p) as PackedScene);
            Mesh found = null;
            if ((sc != null))
            {
                Node inst = sc.Instantiate();
                foreach (Node c in inst.GetChildren())
                {
                    if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                    {
                        found = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                        break;
                    }
                }
                inst.Free();
            }
            if ((found != null))
            {
                found.SurfaceSetMaterial(0, rock_mat);
            }
            @out.Add(found);
        }
        _cached_rock_meshes = @out;
        return @out;
    }

    public List<ConvexPolygonShape3D> _build_rock_convex_shapes(List<Mesh> rock_meshes)
    {
        if (!((_cached_rock_convex_shapes.Count == 0)))
        {
            return _cached_rock_convex_shapes;
        }
        List<ConvexPolygonShape3D> shapes = new List<ConvexPolygonShape3D>();
        foreach (Mesh m in rock_meshes)
        {
            if ((m != null))
            {
                shapes.Add(m.CreateConvexShape(false, false));
            }
            else
            {
                shapes.Add(null);
            }
        }
        _cached_rock_convex_shapes = shapes;
        return shapes;
    }

    public Mesh _extract_surface_mesh(string gltf_path, List<int> surface_indices, List<Material> mats)
    {
        string key = FormatArgs("%s_%s", gltf_path, str(surface_indices));
        if (_extracted_mesh_cache.ContainsKey(key))
        {
            return VObj<Mesh>(_extracted_mesh_cache[key]);
        }
        PackedScene sc = (GD.Load(gltf_path) as PackedScene);
        if ((sc == null))
        {
            return null;
        }
        Node inst = sc.Instantiate();
        Mesh src = null;
        foreach (Node c in inst.GetChildren())
        {
            if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
            {
                src = ((MeshInstance3D)c).Mesh;
                break;
            }
        }
        ArrayMesh out_mesh = null;
        if ((src != null))
        {
            out_mesh = new ArrayMesh();
            for (int i = 0; i < surface_indices.Count; i++)
            {
                int si = surface_indices[i];
                if ((si < src.GetSurfaceCount()))
                {
                    GArray arr = src.SurfaceGetArrays(si);
                    int s_idx = out_mesh.GetSurfaceCount();
                    out_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
                    if (((i < mats.Count) && (mats[i] != null)))
                    {
                        out_mesh.SurfaceSetMaterial(s_idx, mats[i]);
                    }
                }
            }
        }
        inst.Free();
        _extracted_mesh_cache[key] = out_mesh;
        return out_mesh;
    }

    public static GDict compute_cave_props(Node3D terrain_scene, int seed_val = 1337)
    {
        CaveSDF sdf = get_sdf();
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)((seed_val + 9091));
        List<GArray> grouped = new List<GArray> { new GArray(), new GArray(), new GArray() };
        List<GDict> collider_items = new List<GDict>();
        void add_boulder(int arch, Vector3 wp, Vector3 rot, Vector3 sc, bool collide)
        {
            Basis b = Basis.FromEuler(rot).Scaled(sc);
            Transform3D xf = new Transform3D(b, wp);
            grouped[(arch % 3)].Add(xf);
            if (collide)
            {
                collider_items.Add(new GDict { { "arch", (arch % 3) }, { "xf", xf } });
            }
        }
        GArray mouth_boulders = new GArray { new GArray { new Vector3(-7.6f, 0.0f, -3.5f), 1.9f, true }, new GArray { new Vector3(-10.5f, 0.0f, -6.5f), 1.7f, true }, new GArray { new Vector3(-12.2f, 0.0f, -3.2f), 2.1f, true }, new GArray { new Vector3(-8.4f, 0.0f, -7.2f), 1.4f, true }, new GArray { new Vector3(7.6f, 0.0f, -3.8f), 1.9f, true }, new GArray { new Vector3(10.5f, 0.0f, -6.5f), 1.7f, true }, new GArray { new Vector3(12.2f, 0.0f, -2.8f), 2.1f, true }, new GArray { new Vector3(8.2f, 0.0f, -7.4f), 1.3f, true } };
        for (int idx = 0; idx < mouth_boulders.Count; idx++)
        {
            GArray item = VArr(mouth_boulders[idx]);
            Vector3 loc = VVec3(item[0]);
            float sc_base = VFloat(item[1]);
            Vector3 w_xz = CaveLayout.to_world(loc);
            float sdf_y = _sample_exterior_sdf_y(sdf, terrain_scene, loc.X, loc.Z);
            float ov_y = ((terrain_scene != null) ? VFloat(terrain_scene.Call("sample_height", w_xz.X, w_xz.Z)) : sdf_y);
            float gy = minf(sdf_y, ov_y);
            if (((gy < 25.0f) || (gy > 31.0f)))
            {
                continue;
            }
            int arch = (idx % 3);
            float sx = (sc_base * rng.RandfRange(0.95f, 1.25f));
            float sy = (sc_base * rng.RandfRange(0.75f, 1.02f));
            float sz = (sc_base * rng.RandfRange(0.95f, 1.25f));
            Vector3 rot = new Vector3(rng.RandfRange(-0.15f, 0.15f), rng.RandfRange(0.0f, TAU), rng.RandfRange(-0.15f, 0.15f));
            add_boulder(arch, new Vector3(w_xz.X, (gy - (0.78f * sy)), w_xz.Z), rot, new Vector3(sx, sy, sz), VBool(item[2]));
        }
        Vector3 sky_c = VVec3(CaveLayout.SKYLIGHT["c"]);
        GArray rim_angles = new GArray { 0.65f, 1.35f, 2.10f, 2.85f, 3.60f, 4.35f, 5.10f };
        for (int idx = 0; idx < rim_angles.Count; idx++)
        {
            float ang = VFloat(rim_angles[idx]);
            float r = rng.RandfRange(12.2f, 15.2f);
            float lu = (((sky_c.X - 0.8f)) + (cos(ang) * r));
            float ls = (sky_c.Z + (sin(ang) * r));
            if (!(_is_clear_of_all_routes(lu, ls, 2.8f)))
            {
                continue;
            }
            Vector3 w_xz = CaveLayout.to_world(new Vector3(lu, 56.0f, ls));
            float ov_y = ((terrain_scene != null) ? VFloat(terrain_scene.Call("sample_height", w_xz.X, w_xz.Z)) : _sample_exterior_sdf_y(sdf, terrain_scene, lu, ls));
            if (((ov_y < 52.0f) || (ov_y > 61.0f)))
            {
                continue;
            }
            if ((sdf.eval_cave_void_smooth(lu, (ov_y - 2.2f), ls) <= 0.6f))
            {
                continue;
            }
            float sc_base = rng.RandfRange(1.2f, 1.8f);
            add_boulder((idx % 3), new Vector3(w_xz.X, (ov_y - (0.70f * sc_base)), w_xz.Z), new Vector3(rng.RandfRange(-0.14f, 0.14f), rng.RandfRange(0.0f, TAU), rng.RandfRange(-0.14f, 0.14f)), new Vector3((sc_base * 1.15f), (sc_base * 0.8f), sc_base), true);
        }
        GArray hall_blocks = new GArray { new GArray { -64.5f, 67.0f, 1.5f }, new GArray { -68.0f, 65.5f, 1.7f }, new GArray { -66.5f, 72.5f, 1.8f }, new GArray { -62.0f, 74.5f, 1.4f }, new GArray { -70.5f, 69.0f, 2.0f }, new GArray { -72.0f, 64.0f, 1.6f }, new GArray { -59.0f, 75.5f, 1.3f }, new GArray { -38.5f, 44.5f, 1.3f }, new GArray { -36.5f, 37.5f, 1.2f }, new GArray { -27.5f, 37.0f, 1.2f } };
        for (int idx = 0; idx < hall_blocks.Count; idx++)
        {
            GArray b_arr = VArr(hall_blocks[idx]);
            float lu = VFloat(b_arr[0]);
            float ls = VFloat(b_arr[1]);
            if (!(_is_clear_of_all_routes(lu, ls, 2.6f)))
            {
                continue;
            }
            float fy = _sample_floor_y(sdf, lu, 25.0f, ls);
            float sc_base = VFloat(b_arr[2]);
            Vector3 wp = CaveLayout.to_world(new Vector3(lu, (fy - (0.35f * sc_base)), ls));
            add_boulder((((idx + 1)) % 3), wp, new Vector3(rng.RandfRange(-0.22f, 0.22f), rng.RandfRange(0.0f, TAU), rng.RandfRange(-0.22f, 0.22f)), new Vector3((sc_base * 1.15f), (sc_base * 0.85f), sc_base), true);
        }
        Vector3 brow_loc = new Vector3(-19.5f, 38.0f, 14.5f);
        Vector3 brow_w = CaveLayout.to_world(brow_loc);
        float brow_ov_y = ((terrain_scene != null) ? VFloat(terrain_scene.Call("sample_height", brow_w.X, brow_w.Z)) : _sample_exterior_sdf_y(sdf, terrain_scene, brow_loc.X, brow_loc.Z));
        Basis bt_basis = Basis.FromEuler(new Vector3(0.04f, 0.55f, -0.08f)).Scaled(new Vector3(2.25f, 2.35f, 2.25f));
        Transform3D brow_tree_xf = new Transform3D(bt_basis, new Vector3(brow_w.X, (brow_ov_y - 1.15f), brow_w.Z));
        float log_base_u = -65.5f;
        float log_base_s = 71.2f;
        float log_fy = _sample_floor_y(sdf, log_base_u, 25.0f, log_base_s);
        Vector3 log_wp = CaveLayout.to_world(new Vector3(log_base_u, (log_fy + 0.55f), log_base_s));
        Basis log_basis = Basis.FromEuler(new Vector3(1.42f, 0.65f, 0.14f)).Scaled(new Vector3(1.95f, 2.05f, 1.95f));
        Transform3D fallen_log_xf = new Transform3D(log_basis, log_wp);
        Vector3 trunk_dir = (log_basis.Y).Normalized();
        Transform3D log_cs_xf = new Transform3D(log_basis.Orthonormalized(), (log_wp + (trunk_dir * 3.1f)));
        List<Transform3D> crystal_xforms = new List<Transform3D>();
        List<Color> crystal_colors = new List<Color>();
        GArray palette = new GArray { new Color(0.08f, 0.85f, 1.0f), new Color(0.20f, 0.42f, 1.0f), new Color(0.62f, 0.22f, 1.0f), new Color(0.10f, 0.94f, 0.72f) };
        Vector3 gc = VVec3(VDict(CaveLayout.CHAMBERS["geode_pocket"])["c"]);
        Vector3 seed_pt = new Vector3(gc.X, (gc.Y + 1.8f), gc.Z);
        for (int _c = 0; _c < 22; _c++)
        {
            float az = (((((float)(_c) / 22.0f)) * TAU) + rng.RandfRange(-0.10f, 0.10f));
            float el = rng.RandfRange(-0.32f, -0.04f);
            Vector3 d_loc = new Vector3((cos(az) * cos(el)), sin(el), (sin(az) * cos(el))).Normalized();
            float r_hit = -1.0f;
            float r_cur = 3.6f;
            float r_prev = r_cur;
            float prev_d = sdf.eval_sdf_full((seed_pt.X + (d_loc.X * r_cur)), (seed_pt.Y + (d_loc.Y * r_cur)), (seed_pt.Z + (d_loc.Z * r_cur)), GEOFENCE_OVERWORLD_H);
            while ((r_cur < 11.2f))
            {
                r_prev = r_cur;
                r_cur += 0.36f;
                Vector3 hp = (seed_pt + (d_loc * r_cur));
                float cur_d = sdf.eval_sdf_full(hp.X, hp.Y, hp.Z, GEOFENCE_OVERWORLD_H);
                if (((prev_d < 0.0f) && (cur_d >= 0.0f)))
                {
                    float lo = r_prev;
                    float hi = r_cur;
                    for (int _bs = 0; _bs < 5; _bs++)
                    {
                        float mid = (0.5f * ((lo + hi)));
                        Vector3 mp = (seed_pt + (d_loc * mid));
                        if ((sdf.eval_sdf_full(mp.X, mp.Y, mp.Z, GEOFENCE_OVERWORLD_H) >= 0.0f))
                        {
                            hi = mid;
                        }
                        else
                        {
                            lo = mid;
                        }
                    }
                    r_hit = hi;
                    break;
                }
                prev_d = cur_d;
            }
            if ((r_hit < 0.0f))
            {
                continue;
            }
            Vector3 lp = (seed_pt + (d_loc * r_hit));
            if (((lp.Z > 59.5f) && (absf((lp.X - gc.X)) < 4.5f)))
            {
                continue;
            }
            if ((((lp.X < -0.5f) && (lp.Z > 50.5f)) && (lp.Z < 59.5f)))
            {
                continue;
            }
            if ((((lp.X > (gc.X + 2.5f)) && (lp.Z > 47.0f)) && (lp.Z < 58.5f)))
            {
                continue;
            }
            if (((lp.Y < (gc.Y + 0.1f)) || (lp.Y > (gc.Y + 2.6f))))
            {
                continue;
            }
            float eps = 0.35f;
            float gx = (sdf.eval_sdf_full((lp.X + eps), lp.Y, lp.Z, GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full((lp.X - eps), lp.Y, lp.Z, GEOFENCE_OVERWORLD_H));
            float gy = (sdf.eval_sdf_full(lp.X, (lp.Y + eps), lp.Z, GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full(lp.X, (lp.Y - eps), lp.Z, GEOFENCE_OVERWORLD_H));
            float gz = (sdf.eval_sdf_full(lp.X, lp.Y, (lp.Z + eps), GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full(lp.X, lp.Y, (lp.Z - eps), GEOFENCE_OVERWORLD_H));
            Vector3 n_loc = new Vector3(-gx, -gy, -gz).Normalized();
            if ((n_loc.LengthSquared() < 0.1f))
            {
                n_loc = -d_loc;
            }
            if ((n_loc.Y < 0.20f))
            {
                continue;
            }
            Vector3 n_world = new Vector3(((CaveLayout.FWD_XZ.X * n_loc.Z) + (CaveLayout.RIGHT_XZ.X * n_loc.X)), clampf(n_loc.Y, 0.25f, 0.96f), ((CaveLayout.FWD_XZ.Y * n_loc.Z) + (CaveLayout.RIGHT_XZ.Y * n_loc.X))).Normalized();
            Vector3 w_anchor = CaveLayout.to_world((lp - (n_loc * 0.14f)));
            int shards = rng.RandiRange(1, 2);
            Color cluster_col = VColor(palette[(int)((rng.Randi() % palette.Count))]);
            for (int _s = 0; _s < shards; _s++)
            {
                Vector3 splay = new Vector3(rng.RandfRange(-0.18f, 0.18f), rng.RandfRange(0.10f, 0.36f), rng.RandfRange(-0.18f, 0.18f));
                Vector3 s_dir = ((n_world + splay)).Normalized();
                Basis b = _basis_align_y(s_dir, (rng.Randf() * TAU));
                float sc_h = rng.RandfRange(1.05f, 1.72f);
                float sc_w = (sc_h * rng.RandfRange(1.00f, 1.14f));
                b = b.Scaled(new Vector3(sc_w, sc_h, sc_w));
                Vector3 lat = (splay * 0.45f);
                crystal_xforms.Add(new Transform3D(b, (w_anchor + new Vector3(lat.X, 0.0f, lat.Z))));
                crystal_colors.Add(cluster_col);
            }
        }
        GArray landmark_clusters = new GArray { new GArray { new Vector3(-46.5f, 19.5f, 84.5f), new Color(0.08f, 0.88f, 1.0f), 1.35f, 3 }, new GArray { new Vector3(-38.0f, 19.5f, 86.5f), new Color(0.14f, 0.78f, 1.0f), 1.25f, 2 }, new GArray { new Vector3(-68.5f, 21.5f, 82.0f), new Color(0.62f, 0.26f, 1.0f), 1.30f, 3 }, new GArray { new Vector3(-76.5f, 25.0f, 74.5f), new Color(0.54f, 0.32f, 1.0f), 1.15f, 2 }, new GArray { new Vector3(-74.0f, 31.0f, 56.5f), new Color(0.32f, 0.56f, 1.0f), 1.15f, 2 }, new GArray { new Vector3(-56.0f, 37.5f, 51.0f), new Color(0.16f, 0.84f, 1.0f), 1.15f, 2 }, new GArray { new Vector3(9.2f, 14.8f, 46.2f), new Color(0.18f, 0.76f, 1.0f), 1.35f, 3 }, new GArray { new Vector3(11.8f, 14.8f, 55.2f), new Color(0.20f, 0.62f, 1.0f), 1.35f, 3 }, new GArray { new Vector3(30.2f, 12.6f, 72.8f), new Color(0.12f, 0.78f, 1.0f), 1.30f, 2 }, new GArray { new Vector3(49.5f, 10.6f, 110.0f), new Color(0.10f, 0.88f, 0.96f), 1.40f, 3 }, new GArray { new Vector3(-29.5f, 19.2f, 43.2f), new Color(0.64f, 0.28f, 1.0f), 0.90f, 2 }, new GArray { new Vector3(14.5f, 7.8f, 134.5f), new Color(0.08f, 0.90f, 0.94f), 1.45f, 3 }, new GArray { new Vector3(10.0f, 8.0f, 176.0f), new Color(0.10f, 0.92f, 1.0f), 1.28f, 3 }, new GArray { new Vector3(-2.7f, 7.6f, 199.2f), new Color(0.24f, 0.68f, 1.0f), 1.24f, 3 }, new GArray { new Vector3(-58.2f, 7.2f, 190.6f), new Color(1.0f, 0.64f, 0.16f), 1.32f, 3 }, new GArray { new Vector3(-63.8f, 7.2f, 200.2f), new Color(1.0f, 0.64f, 0.16f), 1.32f, 2 }, new GArray { new Vector3(-120.0f, 4.0f, 146.0f), new Color(1.0f, 0.62f, 0.14f), 1.30f, 2 }, new GArray { new Vector3(-185.0f, 3.0f, 72.0f), new Color(1.0f, 0.60f, 0.14f), 1.65f, 3 } };
        foreach (Variant _it5 in landmark_clusters)
        {
            GArray lc_item = VArr(_it5);
            Vector3 lpos = VVec3(lc_item[0]);
            Color lcol = VColor(lc_item[1]);
            float lscale = VFloat(lc_item[2]);
            int lcnt = VInt(lc_item[3]);
            float fy_c = _sample_floor_y(sdf, lpos.X, (lpos.Y + 3.0f), lpos.Z);
            Vector3 w_base = CaveLayout.to_world(new Vector3(lpos.X, (fy_c - 0.08f), lpos.Z));
            for (int s_idx = 0; s_idx < lcnt; s_idx++)
            {
                float ang_c = (((((float)(s_idx) / (float)(lcnt))) * TAU) + rng.RandfRange(-0.18f, 0.18f));
                float tilt_c = ((s_idx == 0) ? 0.08f : rng.RandfRange(0.18f, 0.36f));
                Vector3 dir_c = new Vector3((cos(ang_c) * sin(tilt_c)), cos(tilt_c), (sin(ang_c) * sin(tilt_c))).Normalized();
                Basis b_c = _basis_align_y(dir_c, (rng.Randf() * TAU));
                float sh = (lscale * (((s_idx == 0) ? 1.28f : rng.RandfRange(0.84f, 1.08f))));
                float sw = (sh * rng.RandfRange(1.00f, 1.12f));
                b_c = b_c.Scaled(new Vector3(sw, sh, sw));
                Vector3 off_xz = ((s_idx == 0) ? new Vector3(0.0f, 0.0f, 0.0f) : new Vector3((cos(ang_c) * 0.55f), 0.0f, (sin(ang_c) * 0.55f)));
                crystal_xforms.Add(new Transform3D(b_c, (w_base + off_xz)));
                crystal_colors.Add(lcol);
            }
        }
        RandomNumberGenerator frag_rng = new RandomNumberGenerator();
        frag_rng.Seed = (ulong)((seed_val + 44117));
        GArray frag_zones = new GArray { new GArray { new Vector3(-56.5f, 21.4f, 62.5f), 2.0f, 9.5f, 18, 0.24f, 0.42f }, new GArray { new Vector3(-60.5f, 19.5f, 70.0f), 3.0f, 13.5f, 14, 0.26f, 0.48f }, new GArray { new Vector3(-42.0f, 20.5f, 51.0f), 1.5f, 7.5f, 10, 0.28f, 0.50f }, new GArray { new Vector3(-32.5f, 23.5f, 41.5f), 1.5f, 7.0f, 8, 0.26f, 0.48f }, new GArray { new Vector3(-18.0f, 21.2f, 47.5f), 0.4f, 2.2f, 5, 0.24f, 0.38f }, new GArray { new Vector3(-8.0f, 18.2f, 51.5f), 0.4f, 2.2f, 5, 0.24f, 0.38f }, new GArray { new Vector3(-24.0f, 17.2f, 97.0f), 1.0f, 5.5f, 8, 0.30f, 0.54f }, new GArray { new Vector3(2.0f, 15.2f, 56.0f), 1.5f, 5.2f, 10, 0.28f, 0.54f }, new GArray { new Vector3(36.0f, 12.0f, 82.0f), 1.5f, 6.5f, 8, 0.32f, 0.58f } };
        foreach (Variant _it6 in frag_zones)
        {
            GArray fz = VArr(_it6);
            Vector3 zc = VVec3(fz[0]);
            float r_min = VFloat(fz[1]);
            float r_max = VFloat(fz[2]);
            int f_cnt = VInt(fz[3]);
            float sc_min = VFloat(fz[4]);
            float sc_max = VFloat(fz[5]);
            for (int fi = 0; fi < f_cnt; fi++)
            {
                float ang_f = (((((float)(fi) / (float)(maxi(f_cnt, 1)))) * TAU) + frag_rng.RandfRange(-0.28f, 0.28f));
                float rad_f = lerpf(r_min, r_max, sqrt(frag_rng.Randf()));
                float lu_f = (zc.X + (cos(ang_f) * rad_f));
                float ls_f = (zc.Z + (sin(ang_f) * rad_f));
                if ((new Vector2((lu_f - CaveLayout.SPAWN.X), (ls_f - CaveLayout.SPAWN.Z)).Length() < 1.85f))
                {
                    continue;
                }
                if ((sdf.eval_cave_void_smooth(lu_f, (zc.Y + 1.1f), ls_f) > -0.25f))
                {
                    continue;
                }
                float fy_f = _sample_floor_y(sdf, lu_f, (zc.Y + 3.2f), ls_f);
                if ((absf((fy_f - zc.Y)) > 4.2f))
                {
                    continue;
                }
                Vector3 w_frag = CaveLayout.to_world(new Vector3(lu_f, (fy_f - 0.04f), ls_f));
                float tilt_f = frag_rng.RandfRange(0.06f, 0.34f);
                float t_ang = (frag_rng.Randf() * TAU);
                Vector3 dir_f = new Vector3((cos(t_ang) * sin(tilt_f)), cos(tilt_f), (sin(t_ang) * sin(tilt_f))).Normalized();
                float sh_f = frag_rng.RandfRange(sc_min, sc_max);
                float sw_f = (sh_f * frag_rng.RandfRange(0.96f, 1.16f));
                Basis b_f = _basis_align_y(dir_f, (frag_rng.Randf() * TAU)).Scaled(new Vector3(sw_f, sh_f, sw_f));
                crystal_xforms.Add(new Transform3D(b_f, w_frag));
                crystal_colors.Add(VColor(palette[(((fi + (int)(absf(zc.X)))) % palette.Count)]));
            }
        }
        Vector3 pit_c = VVec3(CaveLayout.LAKE_ABYSS_PIT["c"]);
        float pit_rx = VFloat(CaveLayout.LAKE_ABYSS_PIT["rx"]);
        float pit_rz = VFloat(CaveLayout.LAKE_ABYSS_PIT["rz"]);
        float pit_yaw = VFloat(CaveLayout.LAKE_ABYSS_PIT["yaw"]);
        float cy_pit = cos(pit_yaw);
        float sy_pit = sin(pit_yaw);
        GArray pit_palette = new GArray { new Color(0.08f, 0.92f, 1.0f), new Color(0.12f, 0.96f, 0.80f), new Color(0.18f, 0.56f, 1.0f), new Color(0.56f, 0.30f, 1.0f) };
        Vector3 lake_c = VVec3(CaveLayout.UNDERGROUND_LAKE["c"]);
        List<Vector2> placed_hubs = new List<Vector2> { new Vector2(pit_c.X, pit_c.Z) };
        List<Vector2> placed_pods = new List<Vector2>();
        bool spawn_underwater_pod(float lu_p, float ls_p, float min_pod_gap, float min_pit_dist, float target_sc, Vector3 tilt_bias, Color col_p, float sink_extra = 0.0f)
        {
            Vector2 pt = new Vector2(lu_p, ls_p);
            if ((pt.DistanceTo(new Vector2(pit_c.X, pit_c.Z)) < min_pit_dist))
            {
                return false;
            }
            if ((((pt.DistanceTo(new Vector2(-17.0f, 167.5f)) < 6.4f) || (pt.DistanceTo(new Vector2(10.0f, 176.0f)) < 6.0f)) || (pt.DistanceTo(new Vector2(-2.7f, 199.2f)) < 5.6f)))
            {
                return false;
            }
            foreach (Vector2 prev_pod in placed_pods)
            {
                if ((pt.DistanceTo(prev_pod) < min_pod_gap))
                {
                    return false;
                }
            }
            float fy_p = _sample_floor_y(sdf, lu_p, 6.2f, ls_p);
            if (((fy_p < 1.05f) || (fy_p > 4.25f)))
            {
                return false;
            }
            float fx1 = _sample_floor_y(sdf, (lu_p + 0.65f), 6.2f, ls_p);
            float fx0 = _sample_floor_y(sdf, (lu_p - 0.65f), 6.2f, ls_p);
            float fz1 = _sample_floor_y(sdf, lu_p, 6.2f, (ls_p + 0.65f));
            float fz0 = _sample_floor_y(sdf, lu_p, 6.2f, (ls_p - 0.65f));
            Vector3 n_loc = new Vector3((-((fx1 - fx0)) / 1.3f), 1.0f, (-((fz1 - fz0)) / 1.3f)).Normalized();
            Vector3 n_world = new Vector3(((CaveLayout.FWD_XZ.X * n_loc.Z) + (CaveLayout.RIGHT_XZ.X * n_loc.X)), clampf(n_loc.Y, 0.52f, 1.0f), ((CaveLayout.FWD_XZ.Y * n_loc.Z) + (CaveLayout.RIGHT_XZ.Y * n_loc.X))).Normalized();
            placed_pods.Add(pt);
            float base_y = ((fy_p - 0.18f) - sink_extra);
            Vector3 w_base_p = CaveLayout.to_world(new Vector3(lu_p, base_y, ls_p));
            float max_sh = clampf((((4.95f - base_y)) / 1.15f), 0.50f, 2.30f);
            float sh_p = clampf(target_sc, 0.52f, max_sh);
            float sw_p = (sh_p * rng.RandfRange(1.02f, 1.18f));
            Vector3 raw_dir = ((new Vector3(0.0f, 1.0f, 0.0f) + tilt_bias)).Normalized();
            Vector3 s_dir = raw_dir.Lerp(n_world, 0.36f).Normalized();
            Basis b_s = _basis_align_y(s_dir, (rng.Randf() * TAU)).Scaled(new Vector3(sw_p, sh_p, sw_p));
            crystal_xforms.Add(new Transform3D(b_s, w_base_p));
            crystal_colors.Add(col_p);
            return true;
        }
        void add_crystal_grove(float hub_u, float hub_s, float hub_gap, int pods_in_grove, float spread_r, float min_sc, float max_sc, int col_idx)
        {
            Vector2 hub_pt = new Vector2(hub_u, hub_s);
            if ((hub_pt.DistanceTo(new Vector2(pit_c.X, pit_c.Z)) < 3.05f))
            {
                return;
            }
            if ((((hub_pt.DistanceTo(new Vector2(-17.0f, 167.5f)) < 6.6f) || (hub_pt.DistanceTo(new Vector2(10.0f, 176.0f)) < 6.2f)) || (hub_pt.DistanceTo(new Vector2(-2.7f, 199.2f)) < 5.8f)))
            {
                return;
            }
            foreach (Vector2 prev_hub in placed_hubs)
            {
                if ((hub_pt.DistanceTo(prev_hub) < hub_gap))
                {
                    return;
                }
            }
            float fy_h = _sample_floor_y(sdf, hub_u, 6.2f, hub_s);
            if (((fy_h < 1.08f) || (fy_h > 4.20f)))
            {
                return;
            }
            placed_hubs.Add(hub_pt);
            float drift_ang = (rng.Randf() * TAU);
            float core_sc = rng.RandfRange(min_sc, max_sc);
            Vector3 core_tilt = new Vector3(rng.RandfRange(-0.14f, 0.14f), 0.0f, rng.RandfRange(-0.14f, 0.14f));
            spawn_underwater_pod(hub_u, hub_s, 0.52f, 2.25f, core_sc, core_tilt, VColor(pit_palette[(col_idx % pit_palette.Count)]), 0.0f);
            for (int gi = 1; gi < pods_in_grove; gi++)
            {
                float t_g = ((float)(gi) / (float)(maxi((pods_in_grove - 1), 1)));
                float f_ang = ((drift_ang + (((((gi % 2) == 1)) ? PI : 0.0f))) + rng.RandfRange(-0.82f, 0.82f));
                float dist_g = (lerpf(0.66f, spread_r, sqrt(t_g)) * rng.RandfRange(0.84f, 1.10f));
                float pu = (hub_u + (cos(f_ang) * dist_g));
                float ps = (hub_s + (sin(f_ang) * dist_g));
                Vector2 out_v = ((CaveLayout.FWD_XZ * sin(f_ang)) + (CaveLayout.RIGHT_XZ * cos(f_ang)));
                float tilt_mag = rng.RandfRange(0.18f, 0.38f);
                Vector3 tilt_v = new Vector3((out_v.X * tilt_mag), 0.0f, (out_v.Y * tilt_mag));
                float sc_fac = (lerpf(0.92f, 0.56f, t_g) * rng.RandfRange(0.86f, 1.10f));
                Color c_pick = ((((gi % 3) != 2)) ? VColor(pit_palette[(col_idx % pit_palette.Count)]) : VColor(pit_palette[(((col_idx + 1)) % pit_palette.Count)]));
                spawn_underwater_pod(pu, ps, 0.54f, 2.15f, (core_sc * sc_fac), tilt_v, c_pick, 0.03f);
            }
        }
        for (int si = 0; si < 14; si++)
        {
            float ang_s = ((((((float)(si) / 14.0f)) * TAU) + (0.18f * sin(((float)(si) * 2.1f)))) + rng.RandfRange(-0.10f, 0.10f));
            float r_skirt = ((2.25f + (0.65f * ((0.5f + (0.5f * cos(((ang_s * 2.0f) - 0.8f))))))) + rng.RandfRange(-0.22f, 0.35f));
            float lu_s = (pit_c.X + (cos(ang_s) * r_skirt));
            float ls_s = (pit_c.Z + (sin(ang_s) * r_skirt));
            Vector2 out_s = ((CaveLayout.FWD_XZ * sin(ang_s)) + (CaveLayout.RIGHT_XZ * cos(ang_s)));
            Vector3 tilt_s = new Vector3((out_s.X * rng.RandfRange(0.24f, 0.44f)), 0.0f, (out_s.Y * rng.RandfRange(0.24f, 0.44f)));
            spawn_underwater_pod(lu_s, ls_s, 0.72f, 2.02f, rng.RandfRange(0.82f, 1.38f), tilt_s, VColor(pit_palette[(si % pit_palette.Count)]), 0.05f);
        }
        float phi = 2.3999632f;
        for (int pi = 0; pi < 24; pi++)
        {
            float ang_p = (((float)(pi) * phi) + rng.RandfRange(-0.20f, 0.20f));
            float r_fac = lerpf(0.32f, 0.98f, sqrt(((((float)(pi) + 0.5f)) / 24.0f)));
            float lx_e = (((cos(ang_p) * pit_rx) * r_fac) + rng.RandfRange(-0.95f, 0.95f));
            float lz_e = (((sin(ang_p) * pit_rz) * r_fac) + rng.RandfRange(-0.85f, 0.85f));
            float lu_p = (pit_c.X + (((lx_e * cy_pit) - (lz_e * sy_pit))));
            float ls_p = (pit_c.Z + (((lx_e * sy_pit) + (lz_e * cy_pit))));
            int n_pods = ((((pi % 3) != 2)) ? 6 : 5);
            add_crystal_grove(lu_p, ls_p, 2.45f, n_pods, 1.92f, 1.28f, 2.05f, pi);
        }
        for (int li = 0; li < 30; li++)
        {
            float ang_l = (((float)(li) * phi) + 0.65f);
            float t_l = ((((float)(li) + 0.5f)) / 30.0f);
            float r_l = lerpf(0.18f, 0.78f, sqrt(t_l));
            Vector2 shore_pt = CaveLayout.lake_shore_point(ang_l, r_l);
            float lu_l = (shore_pt.X + rng.RandfRange(-1.3f, 1.3f));
            float ls_l = (shore_pt.Y + rng.RandfRange(-1.3f, 1.3f));
            if ((new Vector2((lu_l - lake_c.X), (ls_l - lake_c.Z)).Length() > 40.0f))
            {
                continue;
            }
            int n_pods_l = ((((li % 2) == 0)) ? 5 : 4);
            add_crystal_grove(lu_l, ls_l, 3.65f, n_pods_l, 1.68f, 1.05f, 1.72f, (li + 2));
        }
        List<Transform3D> pebble_xforms = new List<Transform3D>();
        Vector3 pool_c = VVec3(CaveLayout.POOL["c"]);
        float rx = VFloat(CaveLayout.POOL["rx"]);
        float rz = VFloat(CaveLayout.POOL["rz"]);
        for (int _i = 0; _i < 85; _i++)
        {
            float ang = (rng.Randf() * TAU);
            float rr = rng.RandfRange(0.72f, 1.15f);
            float lu = (pool_c.X + ((cos(ang) * rx) * rr));
            float ls = (pool_c.Z + ((sin(ang) * rz) * rr));
            float fy = _sample_floor_y(sdf, lu, 21.0f, ls);
            if ((fy > 19.3f))
            {
                continue;
            }
            Vector3 wp = CaveLayout.to_world(new Vector3(lu, (fy - 0.02f), ls));
            float scv = rng.RandfRange(0.85f, 2.35f);
            Basis b = Basis.FromEuler(new Vector3(rng.RandfRange(-0.15f, 0.15f), (rng.Randf() * TAU), rng.RandfRange(-0.15f, 0.15f))).Scaled(new Vector3(scv, (scv * 0.85f), scv));
            pebble_xforms.Add(new Transform3D(b, wp));
        }
        GArray grotto_nodes = VArr(CaveLayout.TUNNELS["stream_grotto"]);
        for (int i = 0; i < (grotto_nodes.Count - 1); i++)
        {
            Vector3 pa = VVec3(VDict(grotto_nodes[i])["p"]);
            Vector3 pb = VVec3(VDict(grotto_nodes[(i + 1)])["p"]);
            for (int _k = 0; _k < 24; _k++)
            {
                float t = rng.Randf();
                Vector3 p = pa.Lerp(pb, t);
                float lu = (p.X + rng.RandfRange(-2.8f, 2.8f));
                float ls = (p.Z + rng.RandfRange(-2.8f, 2.8f));
                float fy = _sample_floor_y(sdf, lu, (p.Y + 2.0f), ls);
                if ((absf((fy - p.Y)) > 1.8f))
                {
                    continue;
                }
                Vector3 wp = CaveLayout.to_world(new Vector3(lu, (fy - 0.02f), ls));
                float scv = rng.RandfRange(0.80f, 2.15f);
                Basis b = Basis.FromEuler(new Vector3(rng.RandfRange(-0.15f, 0.15f), (rng.Randf() * TAU), rng.RandfRange(-0.15f, 0.15f))).Scaled(new Vector3(scv, (scv * 0.85f), scv));
                pebble_xforms.Add(new Transform3D(b, wp));
            }
        }
        List<Transform3D> speleo_xforms = new List<Transform3D>();
        List<GDict> stalagmites = new List<GDict>();
        GArray zones = new GArray { new GArray { -12.0f, 27.0f, 5.5f, 10 }, new GArray { -49.0f, 88.0f, 9.5f, 16 }, new GArray { -78.0f, 72.0f, 10.0f, 14 }, new GArray { -22.0f, 99.0f, 4.5f, 12 } };
        foreach (Variant _it7 in zones)
        {
            GArray z_arr = VArr(_it7);
            float cu = VFloat(z_arr[0]);
            float cs = VFloat(z_arr[1]);
            float rad = VFloat(z_arr[2]);
            int cnt = VInt(z_arr[3]);
            for (int _i = 0; _i < cnt; _i++)
            {
                float ang = (rng.Randf() * TAU);
                float dist = rng.RandfRange((rad * 0.45f), rad);
                float lu = (cu + (cos(ang) * dist));
                float ls = (cs + (sin(ang) * dist));
                if ((new Vector2((lu + 62.0f), (ls - 68.0f)).Length() < 9.5f))
                {
                    continue;
                }
                if ((sdf.eval_cave_void_smooth(lu, 22.0f, ls) > -0.35f))
                {
                    continue;
                }
                float cy = _sample_ceiling_y(sdf, lu, 22.0f, ls, 49.0f);
                if (((cy > 47.0f) || (cy < 22.5f)))
                {
                    continue;
                }
                float fy = _sample_floor_y(sdf, lu, 22.0f, ls);
                float gap = (cy - fy);
                if ((gap < 4.5f))
                {
                    continue;
                }
                bool is_hero = (rng.Randf() < 0.16f);
                float len_top = (is_hero ? rng.RandfRange(3.2f, 4.8f) : rng.RandfRange(1.4f, 3.0f));
                len_top = minf(len_top, (gap * 0.42f));
                float w_top = (len_top * rng.RandfRange(0.30f, 0.46f));
                Basis b_top = Basis.FromEuler(new Vector3(PI, (rng.Randf() * TAU), 0.0f)).Scaled(new Vector3(w_top, len_top, w_top));
                speleo_xforms.Add(new Transform3D(b_top, CaveLayout.to_world(new Vector3(lu, (cy + 0.25f), ls))));
                if ((_is_clear_of_all_routes(lu, ls, 4.4f) && (new Vector2((lu + 48.0f), (ls - 87.5f)).Length() > 11.5f)))
                {
                    float len_bot = (len_top * rng.RandfRange(0.45f, 0.78f));
                    float w_bot = (len_bot * rng.RandfRange(0.42f, 0.58f));
                    Vector3 wp_bot = CaveLayout.to_world(new Vector3(lu, (fy - 0.22f), ls));
                    Basis b_bot = Basis.FromEuler(new Vector3(0.0f, (rng.Randf() * TAU), 0.0f)).Scaled(new Vector3(w_bot, len_bot, w_bot));
                    speleo_xforms.Add(new Transform3D(b_bot, wp_bot));
                    stalagmites.Add(new GDict { { "radius", maxf((0.45f * w_bot), 0.35f) }, { "height", len_bot }, { "pos", (wp_bot + new Vector3(0.0f, (len_bot * 0.5f), 0.0f)) } });
                }
            }
        }
        List<Transform3D> grass_xf = new List<Transform3D>();
        List<Transform3D> fern_xf = new List<Transform3D>();
        List<Transform3D> plant_xf = new List<Transform3D>();
        List<Transform3D> bush_xf = new List<Transform3D>();
        List<Transform3D> shelf_xf = new List<Transform3D>();
        List<Transform3D> grotto_mush_xf = new List<Transform3D>();
        Vector3 mound_c = VVec3(CaveLayout.MOUND["c"]);
        for (int _i = 0; _i < 95; _i++)
        {
            float ang = (rng.Randf() * TAU);
            float rr = (sqrt(rng.Randf()) * 5.2f);
            float lu = (mound_c.X + (cos(ang) * rr));
            float ls = (mound_c.Z + (sin(ang) * rr));
            if ((((ls < 62.0f) || (ls > 72.5f)) || (new Vector2((lu - pool_c.X), (ls - pool_c.Z)).Length() < 12.2f)))
            {
                continue;
            }
            if ((new Vector2((lu - CaveLayout.SPAWN.X), (ls - CaveLayout.SPAWN.Z)).Length() < 2.2f))
            {
                continue;
            }
            float fy = _sample_floor_y(sdf, lu, 26.0f, ls);
            if (((fy < 19.5f) || (fy > 25.0f)))
            {
                continue;
            }
            Vector3 wp = CaveLayout.to_world(new Vector3(lu, (fy - 0.06f), ls));
            float sc = (rng.RandfRange(0.45f, 0.72f) * ((1.0f - (0.35f * smoothstep(3.0f, 5.2f, rr)))));
            grass_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(0, (rng.Randf() * TAU), 0)).Scaled(new Vector3(sc, (sc * rng.RandfRange(0.55f, 0.78f)), sc)), wp));
        }
        for (int _i = 0; _i < 44; _i++)
        {
            float ang = (rng.Randf() * TAU);
            float rr = rng.RandfRange(1.6f, 10.8f);
            float lu = (mound_c.X + (cos(ang) * rr));
            float ls = (mound_c.Z + (sin(ang) * rr));
            if ((new Vector2((lu - CaveLayout.SPAWN.X), (ls - CaveLayout.SPAWN.Z)).Length() < 2.8f))
            {
                continue;
            }
            if ((_dist_to_segment_2d(new Vector2(lu, ls), new Vector2(-60.2f, 57.0f), new Vector2(-55.5f, 63.5f)) < 3.5f))
            {
                continue;
            }
            if ((_dist_to_segment_2d(new Vector2(lu, ls), new Vector2(-59.5f, 73.5f), new Vector2(-53.5f, 81.5f)) < 4.2f))
            {
                continue;
            }
            if ((((ls < 59.5f) || (ls > 74.5f)) || (new Vector2((lu - pool_c.X), (ls - pool_c.Z)).Length() < 12.2f)))
            {
                continue;
            }
            float fy = _sample_floor_y(sdf, lu, 26.0f, ls);
            if ((fy < 19.2f))
            {
                continue;
            }
            Vector3 wp = CaveLayout.to_world(new Vector3(lu, (fy - 0.06f), ls));
            if ((rng.Randf() < 0.56f))
            {
                float fsc = rng.RandfRange(0.30f, 0.48f);
                fern_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(rng.RandfRange(-0.1f, 0.1f), (rng.Randf() * TAU), rng.RandfRange(-0.1f, 0.1f))).Scaled(new Vector3(fsc, fsc, fsc)), wp));
            }
            else
            {
                float psc = rng.RandfRange(0.85f, 1.35f);
                plant_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(0, (rng.Randf() * TAU), 0)).Scaled(new Vector3(psc, psc, psc)), wp));
            }
        }
        GArray bush_spots = new GArray { new Vector3(-68.0f, 22.0f, 71.0f), new Vector3(-69.5f, 22.0f, 63.5f), new Vector3(-63.5f, 21.0f, 75.5f) };
        foreach (Variant _it8 in bush_spots)
        {
            Vector3 bpt = VVec3(_it8);
            float fy = _sample_floor_y(sdf, bpt.X, (bpt.Y + 2.0f), bpt.Z);
            float bsc = rng.RandfRange(0.85f, 1.35f);
            bush_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(0, (rng.Randf() * TAU), 0)).Scaled(new Vector3(bsc, bsc, bsc)), CaveLayout.to_world(new Vector3(bpt.X, (fy - 0.08f), bpt.Z))));
        }
        for (int _i = 0; _i < 65; _i++)
        {
            float side = ((rng.Randf() < 0.5f) ? -1.0f : 1.0f);
            float lu = (side * rng.RandfRange(4.2f, 7.6f));
            float ls = rng.RandfRange(-11.2f, -6.2f);
            Vector3 w_xz = CaveLayout.to_world(new Vector3(lu, 27.2f, ls));
            float fy = _sample_exterior_sdf_y(sdf, terrain_scene, lu, ls);
            if ((terrain_scene != null))
            {
                fy = minf(fy, VFloat(terrain_scene.Call("sample_height", w_xz.X, w_xz.Z)));
            }
            if (((fy < 25.8f) || (fy > 30.8f)))
            {
                continue;
            }
            float gsc = rng.RandfRange(0.85f, 1.30f);
            grass_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(0, (rng.Randf() * TAU), 0)).Scaled(new Vector3(gsc, gsc, gsc)), new Vector3(w_xz.X, (fy - 0.04f), w_xz.Z)));
            if ((rng.Randf() < 0.16f))
            {
                float fsc = rng.RandfRange(0.28f, 0.42f);
                fern_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(0, (rng.Randf() * TAU), 0)).Scaled(new Vector3(fsc, fsc, fsc)), new Vector3(w_xz.X, (fy - 0.05f), w_xz.Z)));
            }
        }
        if ((fallen_log_xf != Transform3D.Identity))
        {
            Vector3 trunk_axis = fallen_log_xf.Basis.Y.Normalized();
            Vector3 trunk_origin = fallen_log_xf.Origin;
            for (int _i = 0; _i < 8; _i++)
            {
                float d_along = rng.RandfRange(1.2f, 5.6f);
                float ang = rng.RandfRange(-0.9f, 0.9f);
                Vector3 outward = ((((fallen_log_xf.Basis.X.Normalized() * cos(ang)) + ((Vector3.Up * sin(ang)) * 0.4f)) + (Vector3.Up * 0.4f))).Normalized();
                Vector3 pos = ((trunk_origin + (trunk_axis * d_along)) + (outward * 0.42f));
                Basis b = Basis.FromEuler(new Vector3(rng.RandfRange(-0.15f, 0.15f), (rng.Randf() * TAU), rng.RandfRange(-0.15f, 0.15f)));
                float sc = rng.RandfRange(0.75f, 1.30f);
                shelf_xf.Add(new Transform3D(b.Scaled(new Vector3(sc, sc, sc)), pos));
            }
        }
        for (int i = 0; i < (grotto_nodes.Count - 1); i++)
        {
            Vector3 pa = VVec3(VDict(grotto_nodes[i])["p"]);
            Vector3 pb = VVec3(VDict(grotto_nodes[(i + 1)])["p"]);
            Vector2 dir2 = new Vector2((pb.X - pa.X), (pb.Z - pa.Z)).Normalized();
            Vector2 right2 = new Vector2(-dir2.Y, dir2.X);
            for (int _c = 0; _c < 9; _c++)
            {
                float t = rng.Randf();
                Vector3 p = pa.Lerp(pb, t);
                float side = ((rng.Randf() < 0.5f) ? -1.0f : 1.0f);
                float bank_dist = (rng.RandfRange(1.9f, 4.1f) * side);
                float lu = ((p.X + (right2.X * bank_dist)) + rng.RandfRange(-0.6f, 0.6f));
                float ls = ((p.Z + (right2.Y * bank_dist)) + rng.RandfRange(-0.6f, 0.6f));
                if ((sdf.eval_cave_void_smooth(lu, (p.Y + 1.2f), ls) > -0.1f))
                {
                    continue;
                }
                float fy = _sample_floor_y(sdf, lu, (p.Y + 2.5f), ls);
                if ((absf((fy - p.Y)) > 1.8f))
                {
                    continue;
                }
                float msc = rng.RandfRange(0.85f, 1.65f);
                grotto_mush_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(rng.RandfRange(-0.12f, 0.12f), (rng.Randf() * TAU), rng.RandfRange(-0.12f, 0.12f))).Scaled(new Vector3(msc, (msc * rng.RandfRange(0.9f, 1.25f)), msc)), CaveLayout.to_world(new Vector3(lu, (fy - 0.04f), ls))));
            }
        }
        for (int _p = 0; _p < 76; _p++)
        {
            float th_p = (rng.Randf() * TAU);
            float rr_p = rng.RandfRange(0.96f, 1.05f);
            Vector2 pt_p = CaveLayout.lake_shore_point(th_p, rr_p);
            float lu_p = pt_p.X;
            float ls_p = pt_p.Y;
            float fy_p = _sample_floor_y(sdf, lu_p, 10.5f, ls_p);
            if (((fy_p < 6.05f) || (fy_p > 7.65f)))
            {
                continue;
            }
            Vector3 wp_p = CaveLayout.to_world(new Vector3(lu_p, (fy_p - 0.02f), ls_p));
            float scv_p = rng.RandfRange(0.90f, 2.10f);
            Basis b_p = Basis.FromEuler(new Vector3(rng.RandfRange(-0.15f, 0.15f), (rng.Randf() * TAU), rng.RandfRange(-0.15f, 0.15f))).Scaled(new Vector3(scv_p, (scv_p * 0.85f), scv_p));
            pebble_xforms.Add(new Transform3D(b_p, wp_p));
        }
        for (int _sp = 0; _sp < 72; _sp++)
        {
            float th_sp = (rng.Randf() * TAU);
            float rr_sp = rng.RandfRange(0.18f, 0.90f);
            Vector2 pt_sp = CaveLayout.lake_shore_point(th_sp, rr_sp);
            float lu_sp = pt_sp.X;
            float ls_sp = pt_sp.Y;
            if (((new Vector2((lu_sp + 17.0f), (ls_sp - 167.5f)).Length() < 6.5f) || (new Vector2((lu_sp - 10.0f), (ls_sp - 176.0f)).Length() < 6.2f)))
            {
                continue;
            }
            float fy_sp = _sample_floor_y(sdf, lu_sp, 6.3f, ls_sp);
            if (((fy_sp < 1.25f) || (fy_sp > 6.10f)))
            {
                continue;
            }
            Vector3 wp_sp = CaveLayout.to_world(new Vector3(lu_sp, (fy_sp - 0.03f), ls_sp));
            float scv_sp = rng.RandfRange(0.95f, 2.35f);
            Basis b_sp = Basis.FromEuler(new Vector3(rng.RandfRange(-0.18f, 0.18f), (rng.Randf() * TAU), rng.RandfRange(-0.18f, 0.18f))).Scaled(new Vector3(scv_sp, (scv_sp * 0.78f), scv_sp));
            pebble_xforms.Add(new Transform3D(b_sp, wp_sp));
        }
        for (int _m = 0; _m < 46; _m++)
        {
            float th = (rng.Randf() * TAU);
            float rr = rng.RandfRange(1.32f, 1.48f);
            Vector2 pt_m = CaveLayout.lake_shore_point(th, rr);
            float lu = pt_m.X;
            float ls = pt_m.Y;
            if (!(_is_clear_of_all_routes(lu, ls, 1.0f)))
            {
                continue;
            }
            if ((sdf.eval_cave_void_smooth(lu, 8.8f, ls) > -0.1f))
            {
                continue;
            }
            float fy = _sample_floor_y(sdf, lu, 11.0f, ls);
            if (((fy < 7.1f) || (fy > 11.5f)))
            {
                continue;
            }
            float msc = rng.RandfRange(1.1f, 2.0f);
            grotto_mush_xf.Add(new Transform3D(Basis.FromEuler(new Vector3(rng.RandfRange(-0.12f, 0.12f), (rng.Randf() * TAU), rng.RandfRange(-0.12f, 0.12f))).Scaled(new Vector3(msc, (msc * rng.RandfRange(0.9f, 1.3f)), msc)), CaveLayout.to_world(new Vector3(lu, (fy - 0.04f), ls))));
        }
        return new GDict { { "boulders", new GDict { { "grouped", ToGArray(grouped) }, { "collider_items", ToGArray(collider_items) }, { "brow_tree_xf", brow_tree_xf }, { "fallen_log_xf", fallen_log_xf }, { "log_cs_xf", log_cs_xf } } }, { "crystals", new GDict { { "xforms", ToGArray(crystal_xforms) }, { "colors", Variant.From(crystal_colors.ToArray()) } } }, { "pebbles", new GDict { { "xforms", ToGArray(pebble_xforms) } } }, { "speleothems", new GDict { { "xforms", ToGArray(speleo_xforms) }, { "stalagmites", ToGArray(stalagmites) } } }, { "flora", new GDict { { "grass_xf", ToGArray(grass_xf) }, { "fern_xf", ToGArray(fern_xf) }, { "plant_xf", ToGArray(plant_xf) }, { "bush_xf", ToGArray(bush_xf) }, { "shelf_xf", ToGArray(shelf_xf) }, { "grotto_mush_xf", ToGArray(grotto_mush_xf) } } } };
    }

    public Transform3D _build_boulders_and_trees(Node3D terrain_scene, StaticBody3D boulder_body, List<Mesh> rock_meshes, List<ConvexPolygonShape3D> rock_shapes, RandomNumberGenerator _rng = null, GDict props_data = null)
    {
        props_data ??= new GDict();
        if ((props_data.Count == 0))
        {
            props_data = _load_or_compute_props(terrain_scene);
        }
        GDict b_data = VDict(DGet(props_data, "boulders", new GDict()));
        GArray grouped = VArr(DGet(b_data, "grouped", new GArray { new GArray(), new GArray(), new GArray() }));
        GArray collider_items = VArr(DGet(b_data, "collider_items", new GArray()));
        Transform3D brow_tree_xf = VTransform3D(DGet(b_data, "brow_tree_xf", Transform3D.Identity));
        Transform3D fallen_log_xf = VTransform3D(DGet(b_data, "fallen_log_xf", Transform3D.Identity));
        Transform3D log_cs_xf = VTransform3D(DGet(b_data, "log_cs_xf", Transform3D.Identity));
        Node3D holder = new Node3D();
        holder.Name = "CaveBoulders";
        AddChild(holder);
        for (int a = 0; a < 3; a++)
        {
            Mesh m = ((a < rock_meshes.Count) ? rock_meshes[a] : null);
            GArray xforms = ((a < grouped.Count) ? VArr(grouped[a]) : new GArray());
            _add_zoned_multimeshes(holder, Format("CaveRock%d", ((a + 1))), m, xforms, new GArray(), GeometryInstance3D.ShadowCastingSetting.On, null, 0.0f, 0.0f, 5.0f);
        }
        if ((boulder_body != null))
        {
            Rid body_rid = boulder_body.GetRid();
            PhysicsServer3D.BodyClearShapes(body_rid);
            _cave_boulder_shapes.Clear();
            foreach (Variant _it9 in collider_items)
            {
                GDict c_item = VDict(_it9);
                int arch = VInt(c_item["arch"]);
                ConvexPolygonShape3D conv = ((arch < rock_shapes.Count) ? rock_shapes[arch] : null);
                if ((conv != null))
                {
                    _cave_boulder_shapes.Add(conv);
                    PhysicsServer3D.BodyAddShape(body_rid, conv.GetRid(), VTransform3D(c_item["xf"]));
                }
            }
        }
        StandardMaterial3D bark_mat = new StandardMaterial3D();
        bark_mat.AlbedoTexture = (GD.Load("res://assets/nature/Bark_NormalTree.png") as Texture2D);
        bark_mat.NormalEnabled = true;
        bark_mat.NormalTexture = (GD.Load("res://assets/nature/Bark_NormalTree_Normal.png") as Texture2D);
        bark_mat.Roughness = 0.92f;
        bark_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        StandardMaterial3D leaf_mat = new StandardMaterial3D();
        leaf_mat.AlbedoTexture = (GD.Load("res://assets/nature/Leaves_NormalTree_C.png") as Texture2D);
        leaf_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        leaf_mat.AlphaScissorThreshold = 0.45f;
        leaf_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        leaf_mat.Roughness = 0.85f;
        leaf_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        Mesh brow_tree_mesh = _extract_surface_mesh("res://assets/nature/CommonTree_1.gltf", new List<int> { 0, 1 }, new List<Material> { bark_mat, leaf_mat });
        if (((brow_tree_mesh != null) && (brow_tree_xf != Transform3D.Identity)))
        {
            MeshInstance3D bt = new MeshInstance3D();
            bt.Name = "EntranceBrowTree";
            bt.Mesh = brow_tree_mesh;
            bt.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            bt.Transform = brow_tree_xf;
            holder.AddChild(bt);
        }
        StandardMaterial3D dead_bark_mat = (bark_mat.Duplicate() as StandardMaterial3D);
        dead_bark_mat.AlbedoColor = new Color(0.76f, 0.72f, 0.66f);
        Mesh dead_trunk_mesh = _extract_surface_mesh("res://assets/nature/CommonTree_1.gltf", new List<int> { 0 }, new List<Material> { dead_bark_mat });
        if (((dead_trunk_mesh != null) && (fallen_log_xf != Transform3D.Identity)))
        {
            MeshInstance3D log_mi = new MeshInstance3D();
            log_mi.Name = "FallenDeadwoodLog";
            log_mi.Mesh = dead_trunk_mesh;
            log_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            log_mi.Transform = fallen_log_xf;
            holder.AddChild(log_mi);
            if (((boulder_body != null) && (log_cs_xf != Transform3D.Identity)))
            {
                CollisionShape3D log_cs = new CollisionShape3D();
                CapsuleShape3D log_cap = new CapsuleShape3D();
                log_cap.Radius = 0.68f;
                log_cap.Height = 6.2f;
                log_cs.Shape = log_cap;
                log_cs.Transform = log_cs_xf;
                boulder_body.AddChild(log_cs);
            }
        }
        return fallen_log_xf;
    }

    public void _build_skylight_beams_and_dust()
    {
        Vector3 sky_c = VVec3(CaveLayout.SKYLIGHT["c"]);
        Vector3 mound_c = VVec3(CaveLayout.MOUND["c"]);
        Vector3 p_top = CaveLayout.to_world(new Vector3((sky_c.X + 1.5f), 50.8f, (sky_c.Z - 1.5f)));
        Vector3 p_bot = CaveLayout.to_world(new Vector3(mound_c.X, 19.6f, mound_c.Z));
        Shader beam_shader = (GD.Load("res://terrain/cave_sunbeam.gdshader") as Shader);
        if ((beam_shader != null))
        {
            GArray specs = new GArray { new GArray { 5.0f, 10.6f, 0.14f, new Color(1.0f, 0.93f, 0.74f) }, new GArray { 3.4f, 7.2f, 0.18f, new Color(1.0f, 0.94f, 0.78f) }, new GArray { 1.9f, 4.0f, 0.22f, new Color(1.0f, 0.96f, 0.84f) } };
            Node3D beams = new Node3D();
            beams.Name = "SkylightBeams";
            AddChild(beams);
            Vector3 dir = ((p_bot - p_top));
            float h_len = dir.Length();
            Vector3 up_a = -dir.Normalized();
            Vector3 @ref = ((absf(up_a.Dot(Vector3.Forward)) < 0.9f) ? Vector3.Forward : Vector3.Right);
            Vector3 rt = @ref.Cross(up_a).Normalized();
            Vector3 fw = up_a.Cross(rt).Normalized();
            for (int idx = 0; idx < specs.Count; idx++)
            {
                GArray sp = VArr(specs[idx]);
                float r_top = VFloat(sp[0]);
                float r_bot = VFloat(sp[1]);
                int segs = 18;
                SurfaceTool st = new SurfaceTool();
                st.Begin(Mesh.PrimitiveType.Triangles);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = ((((float)(i) / (float)(segs))) * TAU);
                    float a1 = ((((float)((i + 1)) / (float)(segs))) * TAU);
                    Vector3 vt0 = new Vector3((cos(a0) * r_top), 0.0f, (sin(a0) * r_top));
                    Vector3 vt1 = new Vector3((cos(a1) * r_top), 0.0f, (sin(a1) * r_top));
                    Vector3 vb0 = new Vector3((cos(a0) * r_bot), -h_len, (sin(a0) * r_bot));
                    Vector3 vb1 = new Vector3((cos(a1) * r_bot), -h_len, (sin(a1) * r_bot));
                    Vector3 n0 = new Vector3(cos(a0), 0.15f, sin(a0)).Normalized();
                    Vector3 n1 = new Vector3(cos(a1), 0.15f, sin(a1)).Normalized();
                    st.SetNormal(n0);
                    st.SetUV(new Vector2(0.0f, 0.0f));
                    st.AddVertex(vt0);
                    st.SetNormal(n1);
                    st.SetUV(new Vector2(1.0f, 0.0f));
                    st.AddVertex(vt1);
                    st.SetNormal(n1);
                    st.SetUV(new Vector2(1.0f, 1.0f));
                    st.AddVertex(vb1);
                    st.SetNormal(n0);
                    st.SetUV(new Vector2(0.0f, 0.0f));
                    st.AddVertex(vt0);
                    st.SetNormal(n1);
                    st.SetUV(new Vector2(1.0f, 1.0f));
                    st.AddVertex(vb1);
                    st.SetNormal(n0);
                    st.SetUV(new Vector2(0.0f, 1.0f));
                    st.AddVertex(vb0);
                }
                MeshInstance3D mi = new MeshInstance3D();
                mi.Name = Format("SunbeamCone%d", idx);
                mi.Mesh = st.Commit();
                mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                ShaderMaterial mat = new ShaderMaterial();
                mat.Shader = beam_shader;
                mat.SetShaderParameter("beam_color", VColor(sp[3]));
                mat.SetShaderParameter("beam_intensity", VFloat(sp[2]));
                mi.MaterialOverride = mat;
                mi.Transform = new Transform3D(new Basis(rt, up_a, fw), p_top);
                beams.AddChild(mi);
            }
        }
    }

    public static ImageTexture _get_crystal_striation_normal_tex()
    {
        if ((_crystal_striation_tex != null))
        {
            return _crystal_striation_tex;
        }
        int size = 256;
        Image img = Image.Create(size, size, true, Image.Format.Rgba8);
        var hfield = new List<float>();
        ResizeList(hfield, (size * size));
        for (int y = 0; y < size; y++)
        {
            float v = ((float)(y) / (float)(size));
            float band = (((sin(((v * TAU) * 9.0f)) * 0.36f) + (sin((((v * TAU) * 21.0f) + 1.1f)) * 0.22f)) + (sin((((v * TAU) * 37.0f) + 2.4f)) * 0.11f));
            float step_notch = (sin((((v * TAU) * 4.0f) + (sin(((v * TAU) * 2.0f)) * 0.35f))) * 0.28f);
            float h_row = (band + step_notch);
            for (int x = 0; x < size; x++)
            {
                float u = ((float)(x) / (float)(size));
                float diag_shear = (sin(((((u * 3.0f) + (v * 7.0f))) * TAU)) * 0.08f);
                float micro = (sin(((((u * 11.0f) - (v * 5.0f))) * TAU)) * 0.04f);
                float n = (sin((float)(((x * 127) + (y * 311)))) * 43758.5453f);
                float grain = (((n - VFloat(floorf(n)))) * 0.03f);
                hfield[((y * size) + x)] = (((h_row + diag_shear) + micro) + grain);
            }
        }
        for (int y = 0; y < size; y++)
        {
            int ym = ((((y - 1) + size)) % size);
            int yp = (((y + 1)) % size);
            for (int x = 0; x < size; x++)
            {
                int xm = ((((x - 1) + size)) % size);
                int xp = (((x + 1)) % size);
                float dx = (((hfield[((y * size) + xp)] - hfield[((y * size) + xm)])) * 0.55f);
                float dy = (((hfield[((yp * size) + x)] - hfield[((ym * size) + x)])) * 1.15f);
                Vector3 nrm = new Vector3(-dx, -dy, 1.0f).Normalized();
                img.SetPixel(x, y, new Color(((nrm.X * 0.5f) + 0.5f), ((nrm.Y * 0.5f) + 0.5f), ((nrm.Z * 0.5f) + 0.5f), 1.0f));
            }
        }
        img.GenerateMipmaps();
        _crystal_striation_tex = ImageTexture.CreateFromImage(img);
        return _crystal_striation_tex;
    }

    public static ImageTexture _get_crystal_interior_tex()
    {
        if ((_crystal_interior_tex != null))
        {
            return _crystal_interior_tex;
        }
        if (ResourceLoader.Exists(CRYSTAL_INTERIOR_TEX_PATH))
        {
            ImageTexture loaded = (GD.Load(CRYSTAL_INTERIOR_TEX_PATH) as ImageTexture);
            if ((loaded != null))
            {
                _crystal_interior_tex = loaded;
                return _crystal_interior_tex;
            }
        }
        int size = 128;
        Image img = Image.Create(size, size, true, Image.Format.Rgba8);
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(42069);
        int n1 = 6;
        List<Vector2> pts1 = new List<Vector2>();
        List<float> hash1 = new List<float>();
        for (int cy = 0; cy < n1; cy++)
        {
            for (int cx = 0; cx < n1; cx++)
            {
                pts1.Add(new Vector2(((((float)(cx) + rng.RandfRange(0.14f, 0.86f))) / (float)(n1)), ((((float)(cy) + rng.RandfRange(0.14f, 0.86f))) / (float)(n1))));
                hash1.Add(rng.RandfRange(0.22f, 1.0f));
            }
        }
        int n2 = 9;
        List<Vector2> pts2 = new List<Vector2>();
        List<float> hash2 = new List<float>();
        for (int cy = 0; cy < n2; cy++)
        {
            for (int cx = 0; cx < n2; cx++)
            {
                pts2.Add(new Vector2(((((float)(cx) + rng.RandfRange(0.12f, 0.88f))) / (float)(n2)), ((((float)(cy) + rng.RandfRange(0.12f, 0.88f))) / (float)(n2))));
                hash2.Add(rng.RandfRange(0.20f, 1.0f));
            }
        }
        Vector3 eval_vor(float u, float v, int n, List<Vector2> pts, List<float> hashes)
        {
            int gx = (VInt(floorf((u * (float)(n)))) % n);
            int gy = (VInt(floorf((v * (float)(n)))) % n);
            float f1 = 9.0f;
            float f2 = 9.0f;
            float id_val = 0.5f;
            for (int oy = -1; oy < 2; oy++)
            {
                int ny = ((((gy + oy) + n)) % n);
                for (int ox = -1; ox < 2; ox++)
                {
                    int nx = ((((gx + ox) + n)) % n);
                    int idx = ((ny * n) + nx);
                    Vector2 p = pts[idx];
                    float dx = (u - p.X);
                    if ((dx > 0.5f))
                    {
                        dx -= 1.0f;
                    }
                    else if ((dx < -0.5f))
                    {
                        dx += 1.0f;
                    }
                    float dy = (v - p.Y);
                    if ((dy > 0.5f))
                    {
                        dy -= 1.0f;
                    }
                    else if ((dy < -0.5f))
                    {
                        dy += 1.0f;
                    }
                    float d = (sqrt(((dx * dx) + (dy * dy))) * (float)(n));
                    if ((d < f1))
                    {
                        f2 = f1;
                        f1 = d;
                        id_val = hashes[idx];
                    }
                    else if ((d < f2))
                    {
                        f2 = d;
                    }
                }
            }
            return new Vector3(f1, f2, id_val);
        }
        for (int y = 0; y < size; y++)
        {
            float v = ((float)(y) / (float)(size));
            for (int x = 0; x < size; x++)
            {
                float u = ((float)(x) / (float)(size));
                Vector3 v1 = eval_vor(u, v, n1, pts1, hash1);
                Vector3 v2 = eval_vor(u, v, n2, pts2, hash2);
                float ridge1 = clampf((1.0f - clampf((((v1.Y - v1.X)) / 0.14f), 0.0f, 1.0f)), 0.0f, 1.0f);
                float ridge2 = clampf((1.0f - clampf((((v2.Y - v2.X)) / 0.16f), 0.0f, 1.0f)), 0.0f, 1.0f);
                float cleave = clampf(((pow(ridge1, 1.45f) * 0.82f) + (pow(ridge2, 1.8f) * 0.55f)), 0.0f, 1.0f);
                float cell_bright = clampf(((v1.Z * 0.65f) + (v2.Z * 0.35f)), 0.0f, 1.0f);
                float diag_veil = clampf(((0.45f + (0.32f * sin((((((u * 2.0f) + (v * 3.0f))) * TAU) + (v1.X * 2.2f))))) + (0.23f * ((v2.Z - 0.5f)))), 0.0f, 1.0f);
                float h = (sin(((float)(((x * 73) + (y * 197))) + 1.9f)) * 9183.41f);
                float basalt_grain = clampf((((0.28f + (0.44f * v1.Z)) + (0.18f * v2.Z)) + (0.14f * ((h - VFloat(floorf(h)))))), 0.0f, 1.0f);
                img.SetPixel(x, y, new Color(cleave, cell_bright, diag_veil, basalt_grain));
            }
        }
        img.GenerateMipmaps();
        _crystal_interior_tex = ImageTexture.CreateFromImage(img);
        _save_cached_res(_crystal_interior_tex, CRYSTAL_INTERIOR_TEX_PATH);
        return _crystal_interior_tex;
    }

    public static void _add_tri_outward(SurfaceTool st, Vector3 p0, Vector3 p1, Vector3 p2, Vector2 uv0, Vector2 uv1, Vector2 uv2_v, Vector3 ref_center, float part_u = 1.0f, Color col = default, bool use_col = false, float part_v = 0.0f)
    {
        Vector3 n = ((p2 - p0)).Cross((p1 - p0));
        if ((n.LengthSquared() < 1e-10f))
        {
            return;
        }
        Vector3 centroid = (((((p0 + p1) + p2)) * 0.3333333f) - ref_center);
        Vector3 a0 = p0;
        Vector3 a1 = p1;
        Vector3 a2 = p2;
        Vector2 u0 = uv0;
        Vector2 u1 = uv1;
        Vector2 u2 = uv2_v;
        if ((n.Dot(centroid) < 0.0f))
        {
            a1 = p2;
            a2 = p1;
            u1 = uv2_v;
            u2 = uv1;
            n = -n;
        }
        n = n.Normalized();
        if (use_col)
        {
            st.SetColor(col);
        }
        st.SetUV2(new Vector2(part_u, part_v));
        st.SetNormal(n);
        st.SetUV(u0);
        st.AddVertex(a0);
        if (use_col)
        {
            st.SetColor(col);
        }
        st.SetUV2(new Vector2(part_u, part_v));
        st.SetNormal(n);
        st.SetUV(u1);
        st.AddVertex(a1);
        if (use_col)
        {
            st.SetColor(col);
        }
        st.SetUV2(new Vector2(part_u, part_v));
        st.SetNormal(n);
        st.SetUV(u2);
        st.AddVertex(a2);
    }

    public static void _add_chisel_crystal_to_st(SurfaceTool st_t, Vector3 base_pos, Vector3 dir_axis, float r_base, float _r_waist_unused, float r_shoulder, float shaft_h, float tip_h, float twist, float asym_x = 1.0f, float asym_z = 1.0f, Color col = default, bool use_col = false, bool dbl_ended = false, float bot_tip_h = 0.35f, float part_u = 1.0f, bool sharp_apex = false)
    {
        Vector3 up_d = dir_axis.Normalized();
        Vector3 @ref = ((absf(up_d.Dot(Vector3.Forward)) < 0.9f) ? Vector3.Forward : Vector3.Right);
        Vector3 rx_ax = up_d.Cross(@ref).Normalized();
        Vector3 rz_ax = rx_ax.Cross(up_d).Normalized();
        Basis xf = new Basis(rx_ax, up_d, rz_ax).Rotated(up_d, twist);
        int sides = 6;
        GArray angs = new GArray { 0.00f, 0.88f, 2.04f, 3.12f, 4.02f, 5.18f };
        GArray fmods = new GArray { 1.10f, 0.88f, 1.08f, 0.90f, 1.12f, 0.86f };
        float sink_y = (!(dbl_ended) ? -0.10f : 0.0f);
        float taper = clampf((r_shoulder / maxf(r_base, 1e-4f)), 0.36f, 0.96f);
        float span_y = maxf((shaft_h - sink_y), 0.12f);
        float h_cone = (sink_y + (span_y / ((1.0f - taper))));
        Vector3 cone_apex = new Vector3(0.0f, h_cone, 0.0f);
        List<Vector3> base_loc = new List<Vector3>();
        List<Vector3> ring_b = new List<Vector3>();
        List<Vector3> ring_u = new List<Vector3>();
        float max_sh_y = sink_y;
        for (int i = 0; i < sides; i++)
        {
            float ang = VFloat(angs[i]);
            float fm = VFloat(fmods[i]);
            float cx = ((cos(ang) * fm) * asym_x);
            float cz = ((sin(ang) * fm) * asym_z);
            Vector3 pb = new Vector3((cx * r_base), sink_y, (cz * r_base));
            base_loc.Add(pb);
            ring_b.Add((base_pos + (xf * pb)));
            float base_t = (1.0f - taper);
            float obl = (0.16f * cos((ang - 0.18f)));
            float rhomb = ((((i % 2) == 0)) ? 0.045f : -0.045f);
            float frac = clampf((base_t * (((1.0f + obl) + rhomb))), (base_t * 0.78f), minf(0.72f, (base_t * 1.24f)));
            Vector3 pu = pb.Lerp(cone_apex, frac);
            max_sh_y = maxf(max_sh_y, pu.Y);
            ring_u.Add((base_pos + (xf * pu)));
        }
        Vector3 prism_ref = (base_pos + (up_d * ((shaft_h * 0.45f))));
        float v_bot_uv = (dbl_ended ? 0.28f : 0.06f);
        float v_top_uv = 0.76f;
        for (int i = 0; i < sides; i++)
        {
            int nxt = (((i + 1)) % sides);
            float u0 = ((float)(i) / (float)(sides));
            float u1 = ((float)((i + 1)) / (float)(sides));
            _add_tri_outward(st_t, ring_b[i], ring_u[nxt], ring_b[nxt], new Vector2(u0, v_bot_uv), new Vector2(u1, v_top_uv), new Vector2(u1, v_bot_uv), prism_ref, part_u, col, use_col, 0.0f);
            _add_tri_outward(st_t, ring_b[i], ring_u[i], ring_u[nxt], new Vector2(u0, v_bot_uv), new Vector2(u0, v_top_uv), new Vector2(u1, v_top_uv), prism_ref, part_u, col, use_col, 0.0f);
        }
        float top_y = maxf(tip_h, (max_sh_y + (r_shoulder * 0.30f)));
        if (sharp_apex)
        {
            Vector3 apex_pt = (base_pos + (xf * new Vector3(((r_shoulder * 0.20f) * asym_x), top_y, ((-r_shoulder * 0.06f) * asym_z))));
            for (int i = 0; i < sides; i++)
            {
                int nxt = (((i + 1)) % sides);
                float u0 = ((float)(i) / (float)(sides));
                float u1 = ((float)((i + 1)) / (float)(sides));
                _add_tri_outward(st_t, ring_u[i], apex_pt, ring_u[nxt], new Vector2(u0, v_top_uv), new Vector2((0.5f * ((u0 + u1))), 1.0f), new Vector2(u1, v_top_uv), prism_ref, part_u, col, use_col, 1.0f);
            }
        }
        else
        {
            float lo_y = maxf((max_sh_y + 0.05f), (top_y - (r_shoulder * 0.42f)));
            Vector3 ridge_hi = (base_pos + (xf * new Vector3(((r_shoulder * 0.30f) * asym_x), top_y, ((-r_shoulder * 0.04f) * asym_z))));
            Vector3 ridge_lo = (base_pos + (xf * new Vector3(((-r_shoulder * 0.28f) * asym_x), lo_y, ((r_shoulder * 0.05f) * asym_z))));
            _add_tri_outward(st_t, ring_u[5], ridge_hi, ring_u[0], new Vector2(0.83f, v_top_uv), new Vector2(0.92f, 1.0f), new Vector2(1.00f, v_top_uv), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[0], ridge_hi, ring_u[1], new Vector2(0.00f, v_top_uv), new Vector2(0.10f, 1.0f), new Vector2(0.17f, v_top_uv), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[1], ridge_lo, ridge_hi, new Vector2(0.17f, v_top_uv), new Vector2(0.28f, 0.96f), new Vector2(0.18f, 1.0f), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[1], ring_u[2], ridge_lo, new Vector2(0.17f, v_top_uv), new Vector2(0.33f, v_top_uv), new Vector2(0.28f, 0.96f), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[2], ring_u[3], ridge_lo, new Vector2(0.33f, v_top_uv), new Vector2(0.50f, v_top_uv), new Vector2(0.42f, 0.96f), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[3], ring_u[4], ridge_lo, new Vector2(0.50f, v_top_uv), new Vector2(0.67f, v_top_uv), new Vector2(0.58f, 0.96f), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[4], ring_u[5], ridge_hi, new Vector2(0.67f, v_top_uv), new Vector2(0.83f, v_top_uv), new Vector2(0.80f, 1.0f), prism_ref, part_u, col, use_col, 1.0f);
            _add_tri_outward(st_t, ring_u[4], ridge_hi, ridge_lo, new Vector2(0.67f, v_top_uv), new Vector2(0.80f, 1.0f), new Vector2(0.64f, 0.96f), prism_ref, part_u, col, use_col, 1.0f);
        }
        if (dbl_ended)
        {
            Vector3 bot_cone = new Vector3(((-r_base * 0.08f) * asym_x), (-bot_tip_h * 1.18f), ((0.04f * r_base) * asym_z));
            List<Vector3> ring_l = new List<Vector3>();
            float min_kl_y = 0.0f;
            for (int i = 0; i < sides; i++)
            {
                float ang_b = VFloat(angs[i]);
                float kl_frac = ((0.44f + (0.08f * cos((ang_b + 0.3f)))) + (((((i % 2) == 1)) ? 0.04f : -0.04f)));
                Vector3 pl = base_loc[i].Lerp(bot_cone, kl_frac);
                min_kl_y = minf(min_kl_y, pl.Y);
                ring_l.Add((base_pos + (xf * pl)));
            }
            for (int i = 0; i < sides; i++)
            {
                int nxt = (((i + 1)) % sides);
                float u0 = ((float)(i) / (float)(sides));
                float u1 = ((float)((i + 1)) / (float)(sides));
                _add_tri_outward(st_t, ring_l[i], ring_b[nxt], ring_b[i], new Vector2(u0, 0.14f), new Vector2(u1, v_bot_uv), new Vector2(u0, v_bot_uv), prism_ref, part_u, col, use_col, 1.0f);
                _add_tri_outward(st_t, ring_l[i], ring_l[nxt], ring_b[nxt], new Vector2(u0, 0.14f), new Vector2(u1, 0.14f), new Vector2(u1, v_bot_uv), prism_ref, part_u, col, use_col, 1.0f);
            }
            Vector3 bot_pt = (base_pos + (xf * new Vector3(((-r_base * 0.10f) * asym_x), minf(-bot_tip_h, (min_kl_y - 0.14f)), ((0.04f * r_base) * asym_z))));
            for (int i = 0; i < sides; i++)
            {
                int nxt = (((i + 1)) % sides);
                float u0 = ((float)(i) / (float)(sides));
                float u1 = ((float)((i + 1)) / (float)(sides));
                _add_tri_outward(st_t, ring_l[nxt], bot_pt, ring_l[i], new Vector2(u1, 0.14f), new Vector2((0.5f * ((u0 + u1))), 0.0f), new Vector2(u0, 0.14f), prism_ref, part_u, col, use_col, 1.0f);
            }
        }
    }

    public ShaderMaterial _get_crystal_material(float emission_str = 0.92f, float fresnel_pw = 3.4f)
    {
        ShaderMaterial cmat = new ShaderMaterial();
        cmat.Shader = (GD.Load("res://terrain/cave_crystal.gdshader") as Shader);
        cmat.SetShaderParameter("emission_strength", emission_str);
        cmat.SetShaderParameter("fresnel_power", fresnel_pw);
        cmat.SetShaderParameter("striation_normal", _get_crystal_striation_normal_tex());
        cmat.SetShaderParameter("interior_veil_tex", _get_crystal_interior_tex());
        return cmat;
    }

    public ShaderMaterial _get_absorbable_crystal_material(Color tint, float emission_str = 0.92f, float fresnel_pw = 3.4f)
    {
        Vector4 qtint = new Vector4(snappedf(tint.R, 0.02f), snappedf(tint.G, 0.02f), snappedf(tint.B, 0.02f), snappedf(emission_str, 0.05f));
        string key = FormatArgs("%s|%.1f", str(qtint), fresnel_pw);
        if (_crystal_mat_cache.ContainsKey(key))
        {
            return VObj<ShaderMaterial>(_crystal_mat_cache[key]);
        }
        ShaderMaterial cmat = _get_crystal_material(emission_str, fresnel_pw);
        cmat.SetShaderParameter("uTintColor", new Vector3(tint.R, tint.G, tint.B));
        cmat.SetShaderParameter("uGlow", new Vector3(clampf(((tint.R * 0.4f) + 0.3f), 0.0f, 1.0f), clampf(((tint.G * 0.4f) + 0.55f), 0.0f, 1.0f), clampf(((tint.B * 0.4f) + 0.55f), 0.0f, 1.0f)));
        cmat.SetShaderParameter("uDissolve", 0.0f);
        _crystal_mat_cache[key] = cmat;
        return cmat;
    }

    public ArrayMesh _build_crystal_stone_mesh()
    {
        if ((_cached_crystal_stone_mesh != null))
        {
            return (_cached_crystal_stone_mesh as ArrayMesh);
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rock_sides = 8;
        List<Vector3> rock_bot = new List<Vector3>();
        List<Vector3> rock_mid = new List<Vector3>();
        List<Vector3> rock_top = new List<Vector3>();
        Vector3 rock_peak = new Vector3(0.0f, 0.62f, 0.0f);
        Vector3 rock_ref = new Vector3(0.0f, -0.20f, 0.0f);
        for (int i = 0; i < rock_sides; i++)
        {
            float a = (((((float)(i) / (float)(rock_sides))) * TAU) + (0.14f * sin(((float)(i) * 2.3f))));
            float rb = (1.08f + (0.15f * cos(((float)(i) * 2.9f))));
            float rm = (0.86f + (0.12f * sin(((float)(i) * 3.1f))));
            float rt = (0.56f + (0.08f * cos(((float)(i) * 2.1f))));
            float hm = (0.24f + (0.08f * sin(((float)(i) * 1.9f))));
            float ht = (0.46f + (0.09f * cos((((float)(i) * 2.4f) + 0.7f))));
            rock_bot.Add(new Vector3((cos(a) * rb), -0.75f, (sin(a) * rb)));
            rock_mid.Add(new Vector3((cos(a) * rm), hm, (sin(a) * rm)));
            rock_top.Add(new Vector3((cos(a) * rt), ht, (sin(a) * rt)));
        }
        for (int i = 0; i < rock_sides; i++)
        {
            int nxt = (((i + 1)) % rock_sides);
            float u0 = ((float)(i) / (float)(rock_sides));
            float u1 = ((float)((i + 1)) / (float)(rock_sides));
            _add_tri_outward(st, rock_bot[i], rock_mid[nxt], rock_bot[nxt], new Vector2(u0, 0.0f), new Vector2(u1, 0.45f), new Vector2(u1, 0.0f), rock_ref, 0.0f);
            _add_tri_outward(st, rock_bot[i], rock_mid[i], rock_mid[nxt], new Vector2(u0, 0.0f), new Vector2(u0, 0.45f), new Vector2(u1, 0.45f), rock_ref, 0.0f);
            _add_tri_outward(st, rock_mid[i], rock_top[nxt], rock_mid[nxt], new Vector2(u0, 0.45f), new Vector2(u1, 0.85f), new Vector2(u1, 0.45f), rock_ref, 0.0f);
            _add_tri_outward(st, rock_mid[i], rock_top[i], rock_top[nxt], new Vector2(u0, 0.45f), new Vector2(u0, 0.85f), new Vector2(u1, 0.85f), rock_ref, 0.0f);
            _add_tri_outward(st, rock_top[i], rock_peak, rock_top[nxt], new Vector2(u0, 0.85f), new Vector2((0.5f * ((u0 + u1))), 1.0f), new Vector2(u1, 0.85f), rock_ref, 0.0f);
        }
        st.GenerateTangents();
        _cached_crystal_stone_mesh = st.Commit();
        _cached_crystal_stone_mesh.SurfaceSetMaterial(0, _get_crystal_material());
        return (_cached_crystal_stone_mesh as ArrayMesh);
    }

    public ArrayMesh _build_crystal_shards_mesh()
    {
        if ((_cached_crystal_shards_mesh != null))
        {
            return (_cached_crystal_shards_mesh as ArrayMesh);
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 y_off = new Vector3(0.0f, -0.68f, 0.0f);
        _add_chisel_crystal_to_st(st, (new Vector3(0.00f, 0.24f, 0.00f) + y_off), new Vector3(0.06f, 1.00f, -0.04f), 0.320f, 0.320f, 0.290f, 0.78f, 1.04f, 0.24f, 1.24f, 0.84f, Colors.White, false, false, 0.35f, 1.0f, false);
        _add_chisel_crystal_to_st(st, (new Vector3(-0.14f, 0.23f, 0.12f) + y_off), new Vector3(-0.18f, 0.97f, 0.15f), 0.255f, 0.255f, 0.230f, 0.56f, 0.76f, 1.45f, 0.86f, 1.18f, Colors.White, false, false, 0.35f, 1.0f, false);
        _add_chisel_crystal_to_st(st, (new Vector3(0.18f, 0.20f, 0.05f) + y_off), new Vector3(0.36f, 0.92f, 0.12f), 0.240f, 0.240f, 0.214f, 0.52f, 0.70f, 1.05f, 0.88f, 1.16f, Colors.White, false, false, 0.35f, 1.0f, true);
        _add_chisel_crystal_to_st(st, (new Vector3(-0.18f, 0.20f, -0.08f) + y_off), new Vector3(-0.38f, 0.91f, -0.16f), 0.220f, 0.220f, 0.194f, 0.45f, 0.61f, -0.78f, 1.16f, 0.86f, Colors.White, false, false, 0.35f, 1.0f, true);
        _add_chisel_crystal_to_st(st, (new Vector3(0.04f, 0.19f, -0.17f) + y_off), new Vector3(0.12f, 0.89f, -0.44f), 0.200f, 0.200f, 0.174f, 0.40f, 0.54f, 2.35f, 0.90f, 1.14f, Colors.White, false, false, 0.35f, 1.0f, false);
        _add_chisel_crystal_to_st(st, (new Vector3(0.09f, 0.19f, 0.17f) + y_off), new Vector3(0.20f, 0.89f, 0.42f), 0.190f, 0.190f, 0.164f, 0.36f, 0.50f, 0.62f, 1.14f, 0.88f, Colors.White, false, false, 0.35f, 1.0f, true);
        st.GenerateTangents();
        _cached_crystal_shards_mesh = st.Commit();
        _cached_crystal_shards_mesh.SurfaceSetMaterial(0, _get_crystal_material());
        return (_cached_crystal_shards_mesh as ArrayMesh);
    }

    public static Basis _basis_align_y(Vector3 up_dir, float twist)
    {
        Vector3 y = up_dir.Normalized();
        Vector3 @ref = ((absf(y.Dot(Vector3.Forward)) < 0.9f) ? Vector3.Forward : Vector3.Right);
        Vector3 x = y.Cross(@ref).Normalized();
        Vector3 z = x.Cross(y).Normalized();
        return new Basis(x, y, z).Rotated(y, twist);
    }

    public void _build_crystals(RandomNumberGenerator _rng = null, GDict props_data = null)
    {
        props_data ??= new GDict();
        if ((props_data.Count == 0))
        {
            props_data = _load_or_compute_props(null);
        }
        GDict c_data = VDict(DGet(props_data, "crystals", new GDict()));
        GArray xforms = VArr(DGet(c_data, "xforms", new GArray()));
        GArray colors = VArr(DGet(c_data, "colors", new GArray()));
        if ((xforms.Count == 0))
        {
            return;
        }
        Node3D stones_holder = new Node3D();
        stones_holder.Name = "CaveCrystalStones";
        AddChild(stones_holder);
        _add_zoned_multimeshes(stones_holder, "CaveCrystalStones", _build_crystal_stone_mesh(), xforms, colors, GeometryInstance3D.ShadowCastingSetting.Off, null, 0.0f, 0.0f, 2.5f);
        Node3D shards_holder = new Node3D();
        shards_holder.Name = "CaveCrystalShards";
        AddChild(shards_holder);
        ArrayMesh shards_mesh = _build_crystal_shards_mesh();
        for (int i = 0; i < xforms.Count; i++)
        {
            Transform3D xf = VTransform3D(xforms[i]);
            Color col = VColor(colors[i]);
            Basis rot_b = xf.Basis.Orthonormalized();
            float sh = xf.Basis.Y.Length();
            float center_lift = ((sh < 0.72f) ? 0.46f : 0.68f);
            Vector3 world_center = (xf.Origin + (rot_b.Y * ((center_lift * sh))));
            ShaderMaterial mat = _get_absorbable_crystal_material(col, 0.92f, 3.4f);
            MeshInstance3D mi = new MeshInstance3D();
            mi.Name = Format("CaveCrystalShard_%d", i);
            mi.Mesh = shards_mesh;
            mi.MaterialOverride = mat;
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mi.VisibilityRangeEnd = 105.0f;
            mi.VisibilityRangeEndMargin = 14.0f;
            mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            mi.Transform = new Transform3D(rot_b.Scaled((Vector3.One * sh)), world_center);
            shards_holder.AddChild(mi);
            _pending_crystal_props.Add(new GDict { { "mi", mi }, { "mat", mat }, { "shape", SlimeProps.SHAPE_PRISM }, { "half", new Vector3(0.46f, 0.56f, 0.46f) }, { "base_r", 0.44f }, { "sides", 6 }, { "vol", clampf((((0.56f * sh) * sh) * sh), 0.025f, 1.85f) } });
        }
    }

    public void _build_abyssal_shard_bundle(StaticBody3D boulder_body)
    {
        CaveSDF sdf = get_sdf();
        Vector3 pit_c = VVec3(CaveLayout.LAKE_ABYSS_PIT["c"]);
        float fy_pit = clampf(_sample_floor_y(sdf, pit_c.X, 5.5f, pit_c.Z), 1.15f, 2.25f);
        Vector3 bundle_pos = CaveLayout.to_world(new Vector3(pit_c.X, (fy_pit - 0.12f), pit_c.Z));
        if ((_cached_abyssal_stone_mesh == null))
        {
            SurfaceTool st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            int r_sides = 10;
            List<Vector3> rock_bot = new List<Vector3>();
            List<Vector3> rock_mid = new List<Vector3>();
            List<Vector3> rock_top = new List<Vector3>();
            Vector3 rock_peak = new Vector3(0.0f, 0.90f, 0.0f);
            Vector3 rock_ref = new Vector3(0.0f, -0.45f, 0.0f);
            Color basalt_col = new Color(0.06f, 0.09f, 0.14f);
            for (int i = 0; i < r_sides; i++)
            {
                float a = (((((float)(i) / (float)(r_sides))) * TAU) + (0.13f * sin(((float)(i) * 2.3f))));
                float rb = (3.15f + (0.38f * cos(((float)(i) * 2.9f))));
                float rm = (2.34f + (0.28f * sin(((float)(i) * 3.1f))));
                float rt = (1.48f + (0.18f * cos(((float)(i) * 2.1f))));
                float hm = (0.28f + (0.12f * sin(((float)(i) * 1.9f))));
                float ht = (0.70f + (0.16f * cos((((float)(i) * 2.4f) + 0.7f))));
                rock_bot.Add(new Vector3((cos(a) * rb), -1.05f, (sin(a) * rb)));
                rock_mid.Add(new Vector3((cos(a) * rm), hm, (sin(a) * rm)));
                rock_top.Add(new Vector3((cos(a) * rt), ht, (sin(a) * rt)));
            }
            for (int i = 0; i < r_sides; i++)
            {
                int nxt = (((i + 1)) % r_sides);
                float u0 = ((float)(i) / (float)(r_sides));
                float u1 = ((float)((i + 1)) / (float)(r_sides));
                _add_tri_outward(st, rock_bot[i], rock_mid[nxt], rock_bot[nxt], new Vector2(u0, 0.0f), new Vector2(u1, 0.45f), new Vector2(u1, 0.0f), rock_ref, 0.0f, basalt_col, true);
                _add_tri_outward(st, rock_bot[i], rock_mid[i], rock_mid[nxt], new Vector2(u0, 0.0f), new Vector2(u0, 0.45f), new Vector2(u1, 0.45f), rock_ref, 0.0f, basalt_col, true);
                _add_tri_outward(st, rock_mid[i], rock_top[nxt], rock_mid[nxt], new Vector2(u0, 0.45f), new Vector2(u1, 0.85f), new Vector2(u1, 0.45f), rock_ref, 0.0f, basalt_col, true);
                _add_tri_outward(st, rock_mid[i], rock_top[i], rock_top[nxt], new Vector2(u0, 0.45f), new Vector2(u0, 0.85f), new Vector2(u1, 0.85f), rock_ref, 0.0f, basalt_col, true);
                _add_tri_outward(st, rock_top[i], rock_peak, rock_top[nxt], new Vector2(u0, 0.85f), new Vector2((0.5f * ((u0 + u1))), 1.0f), new Vector2(u1, 0.85f), rock_ref, 0.0f, basalt_col, true);
            }
            st.GenerateTangents();
            _cached_abyssal_stone_mesh = st.Commit();
            _cached_abyssal_stone_mesh.SurfaceSetMaterial(0, _get_crystal_material(1.38f, 2.9f));
        }
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = "CaveAbyssalShards";
        mi.Mesh = _cached_abyssal_stone_mesh;
        mi.Position = bundle_pos;
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(mi);
        RandomNumberGenerator brng = new RandomNumberGenerator();
        brng.Seed = (ulong)(7734);
        GArray shard_palette = new GArray { new Color(0.08f, 0.92f, 1.0f), new Color(0.14f, 0.62f, 1.0f), new Color(0.10f, 0.96f, 0.80f), new Color(0.54f, 0.30f, 1.0f) };
        float max_tip_reach = clampf((4.65f - ((fy_pit - 0.12f))), 2.20f, 3.25f);
        List<GDict> shard_items = new List<GDict>();
        GArray hero_specs = new GArray { new GArray { new Vector3(0.0f, 0.34f, 0.0f), new Vector3(0.08f, 0.99f, -0.05f), 0.66f, 0.96f, 1.18f, 0.86f }, new GArray { new Vector3(-0.62f, 0.28f, 0.40f), new Vector3(-0.22f, 0.96f, 0.16f), 0.56f, 0.82f, 0.88f, 1.16f }, new GArray { new Vector3(0.64f, 0.30f, -0.34f), new Vector3(0.24f, 0.95f, -0.18f), 0.52f, 0.74f, 1.15f, 0.88f } };
        for (int hi = 0; hi < hero_specs.Count; hi++)
        {
            GArray hs = VArr(hero_specs[hi]);
            float th_tot = (max_tip_reach * VFloat(hs[3]));
            float rb = VFloat(hs[2]);
            Vector3 dir_h = (VVec3(hs[1])).Normalized();
            shard_items.Add(new GDict { { "base", VVec3(hs[0]) }, { "dir", dir_h }, { "twist", (brng.Randf() * TAU) }, { "col", shard_palette[(hi % shard_palette.Count)] }, { "h", th_tot }, { "r", rb }, { "ax", VFloat(hs[4]) }, { "az", VFloat(hs[5]) }, { "vol", 1.35f } });
        }
        for (int mi_idx = 0; mi_idx < 7; mi_idx++)
        {
            float ang_m = (((((float)(mi_idx) / 7.0f)) * TAU) + brng.RandfRange(-0.14f, 0.14f));
            float rad_m = brng.RandfRange(0.76f, 1.18f);
            float tilt_m = brng.RandfRange(0.26f, 0.46f);
            Vector3 dir_m = new Vector3((cos(ang_m) * sin(tilt_m)), cos(tilt_m), (sin(ang_m) * sin(tilt_m))).Normalized();
            Vector3 base_m = new Vector3((cos(ang_m) * rad_m), brng.RandfRange(0.34f, 0.52f), (sin(ang_m) * rad_m));
            float tot_m = (max_tip_reach * brng.RandfRange(0.46f, 0.68f));
            float rb_m = brng.RandfRange(0.36f, 0.46f);
            float ax_m = ((((mi_idx % 2) == 0)) ? 1.18f : 0.86f);
            float az_m = ((((mi_idx % 2) == 0)) ? 0.86f : 1.18f);
            shard_items.Add(new GDict { { "base", base_m }, { "dir", dir_m }, { "twist", (brng.Randf() * TAU) }, { "col", shard_palette[(((mi_idx + 1)) % shard_palette.Count)] }, { "h", tot_m }, { "r", rb_m }, { "ax", ax_m }, { "az", az_m }, { "vol", 0.90f } });
        }
        for (int oi = 0; oi < 10; oi++)
        {
            float ang_o = ((((((float)(oi) / 10.0f)) * TAU) + 0.31f) + brng.RandfRange(-0.12f, 0.12f));
            float rad_o = brng.RandfRange(0.96f, 1.42f);
            float tilt_o = brng.RandfRange(0.38f, 0.58f);
            Vector3 dir_o = new Vector3((cos(ang_o) * sin(tilt_o)), cos(tilt_o), (sin(ang_o) * sin(tilt_o))).Normalized();
            Vector3 base_o = new Vector3((cos(ang_o) * rad_o), brng.RandfRange(0.42f, 0.60f), (sin(ang_o) * rad_o));
            float tot_o = (max_tip_reach * brng.RandfRange(0.34f, 0.50f));
            float rb_o = brng.RandfRange(0.28f, 0.38f);
            float ax_o = ((((oi % 2) == 0)) ? 1.16f : 0.88f);
            float az_o = ((((oi % 2) == 0)) ? 0.88f : 1.16f);
            shard_items.Add(new GDict { { "base", base_o }, { "dir", dir_o }, { "twist", (brng.Randf() * TAU) }, { "col", shard_palette[(((oi + 2)) % shard_palette.Count)] }, { "h", tot_o }, { "r", rb_o }, { "ax", ax_o }, { "az", az_o }, { "vol", 0.60f } });
        }
        Node3D abyss_holder = new Node3D();
        abyss_holder.Name = "CaveAbyssalCrystalShards";
        AddChild(abyss_holder);
        for (int si = 0; si < shard_items.Count; si++)
        {
            GDict item = shard_items[si];
            float rb_s = VFloat(item["r"]);
            float h_s = VFloat(item["h"]);
            float ax_s = VFloat(item["ax"]);
            float az_s = VFloat(item["az"]);
            Vector3 dir_s = VVec3(item["dir"]);
            float twist_s = VFloat(item["twist"]);
            Vector3 base_s = VVec3(item["base"]);
            Color col_s = VColor(item["col"]);
            SurfaceTool st_sh = new SurfaceTool();
            st_sh.Begin(Mesh.PrimitiveType.Triangles);
            _add_chisel_crystal_to_st(st_sh, new Vector3(0.0f, (-0.45f * h_s), 0.0f), Vector3.Up, rb_s, rb_s, (rb_s * 0.88f), (0.74f * h_s), h_s, 0.0f, ax_s, az_s, Colors.White, false, false, 0.35f, 1.0f, false);
            st_sh.GenerateTangents();
            ArrayMesh sh_mesh = st_sh.Commit();
            ShaderMaterial mat_s = _get_absorbable_crystal_material(col_s, 1.38f, 2.9f);
            MeshInstance3D sh_mi = new MeshInstance3D();
            sh_mi.Name = Format("CaveAbyssalCrystalShard_%d", si);
            sh_mi.Mesh = sh_mesh;
            sh_mi.MaterialOverride = mat_s;
            sh_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            sh_mi.VisibilityRangeEnd = 105.0f;
            sh_mi.VisibilityRangeEndMargin = 14.0f;
            sh_mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            Vector3 world_pos_s = ((bundle_pos + base_s) + (dir_s * ((0.45f * h_s))));
            sh_mi.Transform = new Transform3D(_basis_align_y(dir_s, twist_s), world_pos_s);
            abyss_holder.AddChild(sh_mi);
            float rad_eff = (rb_s * maxf(ax_s, az_s));
            _pending_crystal_props.Add(new GDict { { "mi", sh_mi }, { "mat", mat_s }, { "shape", SlimeProps.SHAPE_PRISM }, { "half", new Vector3(rad_eff, (h_s * 0.50f), rad_eff) }, { "base_r", rad_eff }, { "sides", 6 }, { "vol", VFloat(item["vol"]) } });
        }
        if ((boulder_body != null))
        {
            CollisionShape3D cs = new CollisionShape3D();
            CylinderShape3D cyl = new CylinderShape3D();
            cyl.Radius = 1.45f;
            cyl.Height = 1.4f;
            cs.Shape = cyl;
            cs.Position = (bundle_pos + new Vector3(0.0f, 0.25f, 0.0f));
            boulder_body.AddChild(cs);
        }
    }

    public void _build_water_features() => BuildWaterFeatures(null).GetAwaiter().GetResult();

    private static bool HasCompleteWaterMeshes(GDict meshes)
    {
        foreach (string key in WaterCacheKeys)
            if (!meshes.ContainsKey(key) || VObj<Mesh>(meshes[key]) == null) return false;
        return true;
    }

    private static GDict TryLoadCaveWaterCache(string path)
    {
        if (!ResourceLoader.Exists(path) || GD.Load<ArrayMesh>(path) is not ArrayMesh cache)
            return null;
        List<string> keys = VStrList(cache.GetMeta("keys", Array.Empty<string>()));
        if (keys.Count != WaterCacheKeys.Length || keys.Count != cache.GetSurfaceCount())
            return null;

        GDict restored = new GDict();
        for (int i = 0; i < keys.Count; i++)
        {
            if (Array.IndexOf(WaterCacheKeys, keys[i]) < 0 || restored.ContainsKey(keys[i]))
                return null;
            using var arrays = cache.SurfaceGetArrays(i);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (vertices.Length == 0 || Array.Exists(vertices, static v => !v.IsFinite()))
                return null;
            Variant normals = arrays[(int)Mesh.ArrayType.Normal];
            if (normals.VariantType == Variant.Type.PackedVector3Array &&
                Array.Exists(normals.AsVector3Array(), static v => !v.IsFinite()))
                return null;
            Variant tangents = arrays[(int)Mesh.ArrayType.Tangent];
            if (tangents.VariantType == Variant.Type.PackedFloat32Array &&
                Array.Exists(tangents.AsFloat32Array(), static v => !float.IsFinite(v)))
                return null;

            var surface = new ArrayMesh();
            surface.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            Material material = cache.SurfaceGetMaterial(i);
            if (material != null)
                surface.SurfaceSetMaterial(0, material);
            restored[keys[i]] = surface;
        }
        return HasCompleteWaterMeshes(restored) ? restored : null;
    }

    private async Task BuildWaterFeatures(DesktopWorldBoot boot)
    {
        Node3D holder = new Node3D();
        holder.Name = "CaveWater";
        AddChild(holder);
        Shader water_shader = (GD.Load("res://terrain/cave_water.gdshader") as Shader);
        if ((water_shader == null))
        {
            return;
        }
        Vector3 wf_world = CaveLayout.to_world(CaveLayout.WATERFALL);
        ShaderMaterial pool_mat = new ShaderMaterial();
        pool_mat.Shader = water_shader;
        pool_mat.SetShaderParameter("is_waterfall", false);
        pool_mat.SetShaderParameter("waterfall_impact_world", wf_world);
        ShaderMaterial wf_mat = new ShaderMaterial();
        wf_mat.Shader = water_shader;
        wf_mat.SetShaderParameter("is_waterfall", true);
        ShaderMaterial lake_mat = (pool_mat.Duplicate() as ShaderMaterial);
        Color lake_sc = ((water_config != null) ? water_config.lake_shallow_color : new Color(0.10f, 0.48f, 0.55f, 1.0f));
        Color lake_dc = ((water_config != null) ? water_config.lake_deep_color : new Color(0.02f, 0.08f, 0.18f, 1.0f));
        lake_mat.SetShaderParameter("shallow_color", new Vector3(lake_sc.R, lake_sc.G, lake_sc.B));
        lake_mat.SetShaderParameter("deep_color", new Vector3(lake_dc.R, lake_dc.G, lake_dc.B));
        lake_mat.SetShaderParameter("foam_color", new Vector3(0.72f, 0.92f, 1.0f));
        ShaderMaterial stream_mat = (pool_mat.Duplicate() as ShaderMaterial);
        _pool_water_mat = pool_mat;
        _lake_water_mat = lake_mat;
        _stream_water_mat = stream_mat;
        if (!HasCompleteWaterMeshes(_cached_water_meshes))
        {
            // A known-good existing generated cache can keep its prior appearance.
            // A missing or damaged legacy cache is never required to start the world.
            _cached_water_meshes = TryLoadCaveWaterCache(CAVE_WATER_MESHES_PATH)
                ?? TryLoadCaveWaterCache(LegacyCaveWaterCachePath)
                ?? new GDict();
        }
        if (HasCompleteWaterMeshes(_cached_water_meshes))
        {
            MeshInstance3D p_mi = new MeshInstance3D();
            p_mi.Name = "PoolWater";
            p_mi.Mesh = VObj<Mesh>(_cached_water_meshes["pool"]);
            p_mi.MaterialOverride = pool_mat;
            p_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            holder.AddChild(p_mi);
            MeshInstance3D l_mi = new MeshInstance3D();
            l_mi.Name = "UndergroundLakeWater";
            l_mi.Mesh = VObj<Mesh>(_cached_water_meshes["lake"]);
            l_mi.MaterialOverride = lake_mat;
            l_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            holder.AddChild(l_mi);
            MeshInstance3D s_mi = new MeshInstance3D();
            s_mi.Name = "StreamWater";
            s_mi.Mesh = VObj<Mesh>(_cached_water_meshes["stream"]);
            s_mi.MaterialOverride = stream_mat;
            s_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            holder.AddChild(s_mi);
            MeshInstance3D w_mi = new MeshInstance3D();
            w_mi.Name = "WaterfallRibbon";
            w_mi.Mesh = VObj<Mesh>(_cached_water_meshes["waterfall"]);
            w_mi.MaterialOverride = wf_mat;
            w_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            holder.AddChild(w_mi);
            if (_cached_water_meshes.ContainsKey("waterfall_spout"))
            {
                MeshInstance3D sp_mi = new MeshInstance3D();
                sp_mi.Name = "WaterfallSpoutRock";
                sp_mi.Mesh = VObj<Mesh>(_cached_water_meshes["waterfall_spout"]);
                sp_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                holder.AddChild(sp_mi);
            }
            return;
        }
        GDict generatedMeshes = new GDict();
        GDict bed_bins = _build_pool_stream_bed_bins();
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        Vector3 pool_c = VVec3(CaveLayout.POOL["c"]);
        float pool_y = VFloat(CaveLayout.POOL["water_y"]);
        float rx = (VFloat(CaveLayout.POOL["rx"]) + 1.45f);
        float rz = (VFloat(CaveLayout.POOL["rz"]) + 1.35f);
        int rings = 22;
        int segs = 64;
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        List<GArray> ring_verts = new List<GArray>();
        for (int ir = 0; ir < (rings + 1); ir++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float rt = ((float)(ir) / (float)(rings));
            GArray arr_row = new GArray();
            for (int iseg = 0; iseg < (segs + 1); iseg++)
            {
                float th = ((((float)(iseg) / (float)(segs))) * TAU);
                float d_ang = absf(wrapf((th - 0.73f), -PI, PI));
                float spill_w = (1.0f - smoothstep(0.16f, 0.50f, d_ang));
                Vector3 lp = new Vector3((pool_c.X + ((cos(th) * rx) * rt)), pool_y, (pool_c.Z + ((sin(th) * rz) * rt)));
                Vector3 wp = CaveLayout.to_world(lp);
                float bed_y = _sample_bed_tri_y(bed_bins, wp.X, wp.Z, 21.2f, -9999.0f);
                if (((spill_w > 0.005f) && (rt > 0.72f)))
                {
                    float rt_s = smoothstep(0.72f, 1.00f, rt);
                    float spill_target = ((bed_y > 14.0f) ? maxf((bed_y + 0.065f), 16.95f) : 16.95f);
                    wp.Y = lerpf(wp.Y, minf(pool_y, spill_target), (spill_w * rt_s));
                }
                if (((ir >= (rings - 1)) && (bed_y > 14.0f)))
                {
                    float wall_embed = (bed_y - (((ir == rings) ? 0.14f : 0.02f)));
                    if ((wp.Y > wall_embed))
                    {
                        wp.Y = lerpf(wall_embed, wp.Y, (spill_w * (((ir == (rings - 1)) ? 1.0f : 0.85f))));
                    }
                }
                float r_col = clampf((((1.0f - rt)) * 3.8f), 0.0f, 1.0f);
                if ((ir == rings))
                {
                    r_col = 0.0f;
                }
                arr_row.Add(new GDict { { "pos", wp }, { "uv", new Vector2((((rt * cos(th)) * 0.5f) + 0.5f), (((rt * sin(th)) * 0.5f) + 0.5f)) }, { "col", new Color(r_col, 0.0f, 0.0f, 1.0f) } });
            }
            ring_verts.Add(arr_row);
        }
        for (int ir = 0; ir < rings; ir++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            for (int iseg = 0; iseg < segs; iseg++)
            {
                GDict a = VDict(ring_verts[ir][iseg]);
                GDict b = VDict(ring_verts[ir][(iseg + 1)]);
                GDict c = VDict(ring_verts[(ir + 1)][(iseg + 1)]);
                GDict d = VDict(ring_verts[(ir + 1)][iseg]);
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(a["col"]));
                st.SetUV(VVec2(a["uv"]));
                st.AddVertex(VVec3(a["pos"]));
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(b["col"]));
                st.SetUV(VVec2(b["uv"]));
                st.AddVertex(VVec3(b["pos"]));
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(c["col"]));
                st.SetUV(VVec2(c["uv"]));
                st.AddVertex(VVec3(c["pos"]));
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(a["col"]));
                st.SetUV(VVec2(a["uv"]));
                st.AddVertex(VVec3(a["pos"]));
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(c["col"]));
                st.SetUV(VVec2(c["uv"]));
                st.AddVertex(VVec3(c["pos"]));
                st.SetNormal(Vector3.Up);
                st.SetColor(VColor(d["col"]));
                st.SetUV(VVec2(d["uv"]));
                st.AddVertex(VVec3(d["pos"]));
            }
        }
        MeshInstance3D pool_mi = new MeshInstance3D();
        pool_mi.Name = "PoolWater";
        pool_mi.Mesh = st.Commit();
        generatedMeshes["pool"] = pool_mi.Mesh;
        pool_mi.MaterialOverride = pool_mat;
        pool_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        holder.AddChild(pool_mi);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        Vector3 lake_c = VVec3(CaveLayout.UNDERGROUND_LAKE["c"]);
        float lake_y = VFloat(CaveLayout.UNDERGROUND_LAKE["water_y"]);
        int l_rings = 36;
        int l_segs = 112;
        using var st_lake = new SurfaceTool();
        st_lake.Begin(Mesh.PrimitiveType.Triangles);
        List<GArray> lake_ring_verts = new List<GArray>();
        for (int ir = 0; ir < (l_rings + 1); ir++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float rt = ((float)(ir) / (float)(l_rings));
            GArray arr_row = new GArray();
            for (int iseg = 0; iseg < (l_segs + 1); iseg++)
            {
                float th = ((((float)(iseg) / (float)(l_segs))) * TAU);
                Vector2 shore_p = CaveLayout.lake_shore_point(th, (rt * 1.03f));
                Vector3 lp = new Vector3(shore_p.X, lake_y, shore_p.Y);
                Vector3 wp = CaveLayout.to_world(lp);
                float r_col = clampf((1.0f - rt), 0.0f, 1.0f);
                float u_norm = (0.5f + (((lp.X - lake_c.X)) / 120.0f));
                float v_norm = (0.5f + (((lp.Z - lake_c.Z)) / 120.0f));
                arr_row.Add(new GDict { { "pos", wp }, { "uv", new Vector2(u_norm, v_norm) }, { "col", new Color(r_col, 0.0f, 0.0f, 1.0f) } });
            }
            lake_ring_verts.Add(arr_row);
        }
        for (int ir = 0; ir < l_rings; ir++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            for (int iseg = 0; iseg < l_segs; iseg++)
            {
                GDict a = VDict(lake_ring_verts[ir][iseg]);
                GDict b = VDict(lake_ring_verts[ir][(iseg + 1)]);
                GDict c = VDict(lake_ring_verts[(ir + 1)][(iseg + 1)]);
                GDict d = VDict(lake_ring_verts[(ir + 1)][iseg]);
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(a["col"]));
                st_lake.SetUV(VVec2(a["uv"]));
                st_lake.AddVertex(VVec3(a["pos"]));
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(b["col"]));
                st_lake.SetUV(VVec2(b["uv"]));
                st_lake.AddVertex(VVec3(b["pos"]));
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(c["col"]));
                st_lake.SetUV(VVec2(c["uv"]));
                st_lake.AddVertex(VVec3(c["pos"]));
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(a["col"]));
                st_lake.SetUV(VVec2(a["uv"]));
                st_lake.AddVertex(VVec3(a["pos"]));
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(c["col"]));
                st_lake.SetUV(VVec2(c["uv"]));
                st_lake.AddVertex(VVec3(c["pos"]));
                st_lake.SetNormal(Vector3.Up);
                st_lake.SetColor(VColor(d["col"]));
                st_lake.SetUV(VVec2(d["uv"]));
                st_lake.AddVertex(VVec3(d["pos"]));
            }
        }
        MeshInstance3D lake_mi = new MeshInstance3D();
        lake_mi.Name = "UndergroundLakeWater";
        lake_mi.Mesh = st_lake.Commit();
        generatedMeshes["lake"] = lake_mi.Mesh;
        lake_mi.MaterialOverride = lake_mat;
        lake_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        holder.AddChild(lake_mi);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        CaveSDF sdf = get_sdf();
        List<Vector3> s_ctrl = CaveLayout.STREAM_CTRL;
        List<Vector3> s_pts = new List<Vector3>();
        for (int seg_i = 0; seg_i < (s_ctrl.Count - 1); seg_i++)
        {
            Vector3 p0 = s_ctrl[maxi((seg_i - 1), 0)];
            Vector3 p1 = s_ctrl[seg_i];
            Vector3 p2 = s_ctrl[(seg_i + 1)];
            Vector3 p3 = s_ctrl[mini((seg_i + 2), (s_ctrl.Count - 1))];
            for (int sub = 0; sub < 6; sub++)
            {
                float st_t = ((float)(sub) / 6.0f);
                s_pts.Add(p1.CubicInterpolate(p2, p0, p3, st_t));
            }
        }
        s_pts.Add(s_ctrl[(s_ctrl.Count - 1)]);
        int n_st = s_pts.Count;
        List<Vector2> dirs = new List<Vector2>();
        List<Vector2> rights = new List<Vector2>();
        var center_beds = new List<float>();
        ResizeList(center_beds, n_st);
        for (int i = 0; i < n_st; i++)
        {
            Vector3 p = s_pts[i];
            Vector2 dir2 = default;
            if ((i == 0))
            {
                dir2 = new Vector2((s_pts[1].X - p.X), (s_pts[1].Z - p.Z));
            }
            else if ((i == (n_st - 1)))
            {
                dir2 = new Vector2((p.X - s_pts[(i - 1)].X), (p.Z - s_pts[(i - 1)].Z));
            }
            else
            {
                dir2 = new Vector2((s_pts[(i + 1)].X - s_pts[(i - 1)].X), (s_pts[(i + 1)].Z - s_pts[(i - 1)].Z));
            }
            dir2 = dir2.Normalized();
            dirs.Add(dir2);
            rights.Add(new Vector2(-dir2.Y, dir2.X));
            Vector3 cw = CaveLayout.to_world(p);
            float fallback_c = _sample_floor_y(sdf, p.X, (p.Y + 3.0f), p.Z);
            center_beds[i] = _sample_bed_tri_y(bed_bins, cw.X, cw.Z, 20.5f, fallback_c);
        }
        using var st_s = new SurfaceTool();
        st_s.Begin(Mesh.PrimitiveType.Triangles);
        List<GArray> rows_s = new List<GArray>();
        for (int i = 0; i < n_st; i++)
        {
            Vector3 p = s_pts[i];
            Vector2 right2 = rights[i];
            float vfrac = ((float)(i) / (float)((n_st - 1)));
            float bed_c = center_beds[i];
            float bed_avg = 0.0f;
            float w_sum = 0.0f;
            for (int k = maxi(0, (i - 3)); k < mini(n_st, (i + 4)); k++)
            {
                float w_k = (1.0f - (absf((float)((k - i))) * 0.22f));
                bed_avg += (center_beds[k] * w_k);
                w_sum += w_k;
            }
            bed_avg /= maxf(w_sum, 1e-4f);
            float water_center_y = clampf((bed_avg + 0.068f), (bed_c + 0.048f), (bed_c + 0.135f));
            float start_tuck = (1.0f - smoothstep(0.025f, 0.115f, vfrac));
            float r_start = (1.0f - start_tuck);
            float end_fade = smoothstep(0.86f, 1.0f, vfrac);
            float r_end = (((1.0f - end_fade)) * r_start);
            if ((start_tuck > 0.001f))
            {
                float sill_y = lerpf(water_center_y, minf((pool_y - 0.10f), maxf((bed_c + 0.04f), 16.92f)), start_tuck);
                water_center_y = sill_y;
            }
            if ((end_fade > 0.001f))
            {
                water_center_y = lerpf(water_center_y, (bed_c - 0.14f), end_fade);
            }
            float hw_cur = lerpf(1.30f, 1.48f, start_tuck);
            hw_cur = lerpf(hw_cur, 0.58f, end_fade);
            GArray row = new GArray();
            foreach (Variant _it10 in new GArray { -1.0f, -0.46f, 0.0f, 0.46f, 1.0f })
            {
                float side = VFloat(_it10);
                Vector2 off = (right2 * ((hw_cur * side)));
                Vector3 w_xz = CaveLayout.to_world(new Vector3((p.X + off.X), 0.0f, (p.Z + off.Y)));
                float side_bed = _sample_bed_tri_y(bed_bins, w_xz.X, w_xz.Z, 20.5f, bed_c);
                float vy = default;
                float r_val = default;
                if ((absf(side) < 0.05f))
                {
                    vy = water_center_y;
                    r_val = r_end;
                }
                else if ((absf(side) < 0.80f))
                {
                    float sheet_y = minf((water_center_y - 0.008f), (side_bed + 0.032f));
                    vy = lerpf(sheet_y, (water_center_y - 0.02f), start_tuck);
                    vy = lerpf(vy, (side_bed - 0.12f), end_fade);
                    r_val = (0.62f * r_end);
                }
                else
                {
                    float outer_y = (minf(side_bed, water_center_y) - 0.18f);
                    vy = lerpf(outer_y, (water_center_y - 0.06f), start_tuck);
                    r_val = 0.0f;
                }
                Vector3 wp = CaveLayout.to_world(new Vector3((p.X + off.X), vy, (p.Z + off.Y)));
                row.Add(new GDict { { "pos", wp }, { "uv", new Vector2(((side * 0.5f) + 0.5f), (vfrac * 6.0f)) }, { "col", new Color(r_val, 1.0f, 0.0f, 1.0f) } });
            }
            rows_s.Add(row);
        }
        for (int r_i = 0; r_i < (rows_s.Count - 1); r_i++)
        {
            for (int c_i = 0; c_i < 4; c_i++)
            {
                GDict a = VDict(rows_s[r_i][c_i]);
                GDict b = VDict(rows_s[r_i][(c_i + 1)]);
                GDict c = VDict(rows_s[(r_i + 1)][(c_i + 1)]);
                GDict d = VDict(rows_s[(r_i + 1)][c_i]);
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(a["col"]));
                st_s.SetUV(VVec2(a["uv"]));
                st_s.AddVertex(VVec3(a["pos"]));
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(b["col"]));
                st_s.SetUV(VVec2(b["uv"]));
                st_s.AddVertex(VVec3(b["pos"]));
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(c["col"]));
                st_s.SetUV(VVec2(c["uv"]));
                st_s.AddVertex(VVec3(c["pos"]));
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(a["col"]));
                st_s.SetUV(VVec2(a["uv"]));
                st_s.AddVertex(VVec3(a["pos"]));
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(c["col"]));
                st_s.SetUV(VVec2(c["uv"]));
                st_s.AddVertex(VVec3(c["pos"]));
                st_s.SetNormal(Vector3.Up);
                st_s.SetColor(VColor(d["col"]));
                st_s.SetUV(VVec2(d["uv"]));
                st_s.AddVertex(VVec3(d["pos"]));
            }
        }
        MeshInstance3D stream_mi = new MeshInstance3D();
        stream_mi.Name = "StreamWater";
        stream_mi.Mesh = st_s.Commit();
        generatedMeshes["stream"] = stream_mi.Mesh;
        stream_mi.MaterialOverride = stream_mat;
        stream_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        holder.AddChild(stream_mi);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        Vector3 wf_loc = CaveLayout.WATERFALL;
        float wf_ceil_y = clampf(_sample_ceiling_y(sdf, wf_loc.X, (wf_loc.Y + 4.0f), (wf_loc.Z + 0.5f), 45.0f), (wf_loc.Y + 9.5f), 36.5f);
        _cached_wf_ceil_y = wf_ceil_y;
        float spout_y = clampf((wf_ceil_y - 2.45f), (wf_loc.Y + 8.5f), 31.4f);
        using var st_spout = new SurfaceTool();
        st_spout.Begin(Mesh.PrimitiveType.Triangles);
        int u_segs = 18;
        float half_span_u = 4.65f;
        float s_back = (wf_loc.Z + 6.4f);
        int p_count = 10;
        List<GArray> sp_grid = new List<GArray>();
        List<GArray> sp_cols = new List<GArray>();
        List<GArray> sp_uvs = new List<GArray>();
        List<GArray> sp_outs_local = new List<GArray>();
        for (int iu = 0; iu < (u_segs + 1); iu++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float ut = ((float)(iu) / (float)(u_segs));
            float u_off = ((((ut * 2.0f) - 1.0f)) * half_span_u);
            float u_world_loc = (wf_loc.X + u_off);
            // MathF.Sin(MathF.PI) is slightly negative. Raising it to a
            // fractional power produces NaN vertices and can hang tangent generation.
            float end_w = iu == 0 || iu == u_segs ? 0.0f : pow(sin(ut * PI), 0.45f);
            float ch_u = smoothstep(0.0f, 1.0f, clampf((absf(u_off) / 1.28f), 0.0f, 1.0f));
            float crag = ((0.26f * sin(((u_off * 1.45f) + 0.6f))) + (0.13f * cos(((u_off * 3.1f) - 0.9f))));
            float s_lip = lerpf((s_back - 1.2f), ((wf_loc.Z + lerpf(0.52f, 1.45f, ch_u)) + ((crag * 0.34f) * ch_u)), end_w);
            float recess_depth = (lerpf(3.35f, 0.15f, ch_u) * end_w);
            float s_trough_back = (s_lip + recess_depth);
            float s_chin = lerpf((s_lip + 0.55f), (s_back - 0.8f), 0.15f);
            float s_belly = lerpf((s_lip + 1.85f), (s_back - 0.4f), 0.22f);
            float s_brow = lerpf((s_lip + 0.85f), (s_lip + 0.18f), ch_u);
            float y_bed_lip = ((spout_y + lerpf(0.0f, 1.05f, ch_u)) + ((crag * 0.35f) * ch_u));
            float y_bed_back = (y_bed_lip + lerpf(0.46f, 0.10f, ch_u));
            float y_chin = ((spout_y - lerpf(1.20f, 1.85f, end_w)) + (crag * 0.40f));
            float y_belly = ((spout_y - lerpf(2.75f, 3.35f, end_w)) + (crag * 0.28f));
            float mouth_open_h = lerpf(1.45f, 0.08f, ch_u);
            float y_brow = ((spout_y + lerpf(1.75f, 2.25f, ch_u)) + (crag * 0.35f));
            float ceil_front = _sample_ceiling_y(sdf, u_world_loc, (wf_loc.Y + 4.0f), minf(s_brow, (wf_loc.Z + 3.0f)), 45.0f);
            float y_crown_front = maxf((ceil_front + 2.2f), (y_brow + 1.4f));
            float y_crown_back = maxf((y_crown_front + 0.45f), (spout_y + 4.6f));
            List<Vector2> prof = new List<Vector2> { new Vector2(s_back, (y_belly + 0.55f)), new Vector2(s_belly, y_belly), new Vector2(s_chin, y_chin), new Vector2(s_lip, y_bed_lip), new Vector2(lerpf(s_lip, s_trough_back, 0.52f), lerpf(y_bed_lip, y_bed_back, 0.52f)), new Vector2(s_trough_back, y_bed_back), new Vector2((s_trough_back + (0.18f * ((1.0f - ch_u)))), (y_bed_back + mouth_open_h)), new Vector2(s_brow, y_brow), new Vector2((s_brow - 0.35f), y_crown_front), new Vector2(s_back, y_crown_back) };
            float wet_trough = (lerpf(0.95f, 0.28f, ch_u) * end_w);
            List<Color> prof_col = new List<Color> { new Color(0.14f, 0.04f, 0.25f, 0.28f), new Color(0.32f, 0.06f, 0.55f, 0.34f), new Color(0.50f, 0.08f, 0.72f, 0.58f), new Color(0.70f, 0.10f, maxf(wet_trough, 0.55f), 0.76f), new Color(0.40f, 0.07f, wet_trough, 0.44f), new Color(0.18f, 0.04f, wet_trough, 0.26f), new Color(0.14f, 0.04f, 0.65f, 0.24f), new Color(0.46f, 0.09f, 0.45f, 0.68f), new Color(0.24f, 0.05f, 0.20f, 0.40f), new Color(0.12f, 0.03f, 0.15f, 0.25f) };
            List<Vector3> row_p = new List<Vector3>();
            List<Color> row_c = new List<Color>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Vector3> row_out = new List<Vector3>();
            for (int ip = 0; ip < p_count; ip++)
            {
                Vector2 cur_sy = prof[ip];
                Vector2 prev_sy = prof[((((ip - 1) + p_count)) % p_count)];
                Vector2 nxt_sy = prof[(((ip + 1)) % p_count)];
                Vector2 d_sy = (nxt_sy - prev_sy);
                Vector3 out_n_loc = new Vector3(0.0f, d_sy.X, -d_sy.Y).Normalized();
                Vector3 out_n_w = ((CaveLayout.to_world(new Vector3((u_world_loc + out_n_loc.X), out_n_loc.Y, (cur_sy.X + out_n_loc.Z))) - CaveLayout.to_world(new Vector3(u_world_loc, 0.0f, cur_sy.X))));
                out_n_w.Y = out_n_loc.Y;
                out_n_w = out_n_w.Normalized();
                row_p.Add(CaveLayout.to_world(new Vector3(u_world_loc, cur_sy.Y, cur_sy.X)));
                row_c.Add(prof_col[ip]);
                row_uv.Add(new Vector2(ut, ((float)(ip) / (float)(p_count))));
                row_out.Add(out_n_w);
            }
            sp_grid.Add(ToGArray(row_p));
            sp_cols.Add(ToGArray(row_c));
            sp_uvs.Add(ToGArray(row_uv));
            sp_outs_local.Add(ToGArray(row_out));
        }
        List<GArray> sp_nrms = new List<GArray>();
        for (int iu = 0; iu < (u_segs + 1); iu++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            List<Vector3> nrow = new List<Vector3>();
            for (int ip = 0; ip < p_count; ip++)
            {
                Vector3 p_l = VVec3(sp_grid[maxi((iu - 1), 0)][ip]);
                Vector3 p_r = VVec3(sp_grid[mini((iu + 1), u_segs)][ip]);
                Vector3 p_prev = VVec3(sp_grid[iu][((((ip - 1) + p_count)) % p_count)]);
                Vector3 p_nxt = VVec3(sp_grid[iu][(((ip + 1)) % p_count)]);
                Vector3 tu = (p_r - p_l);
                Vector3 tp = (p_nxt - p_prev);
                Vector3 wn = tp.Cross(tu).Normalized();
                if ((wn.LengthSquared() < 1e-6f))
                {
                    wn = VVec3(sp_outs_local[iu][ip]);
                }
                else if ((wn.Dot(VVec3(sp_outs_local[iu][ip])) < 0.0f))
                {
                    wn = -wn;
                }
                nrow.Add(wn);
            }
            sp_nrms.Add(ToGArray(nrow));
        }
        void add_spout_tri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 n0, Vector3 n1, Vector3 n2, Color c0, Color c1, Color c2, Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector3 hint_out)
        {
            Vector3 fn = ((p2 - p0)).Cross((p1 - p0));
            if ((fn.LengthSquared() < 1e-10f))
            {
                return;
            }
            Vector3 a1 = p1;
            Vector3 a2 = p2;
            Vector3 an1 = n1;
            Vector3 an2 = n2;
            Color ac1 = c1;
            Color ac2 = c2;
            Vector2 au1 = uv1;
            Vector2 au2 = uv2;
            if ((fn.Dot(hint_out) < 0.0f))
            {
                a1 = p2;
                a2 = p1;
                an1 = n2;
                an2 = n1;
                ac1 = c2;
                ac2 = c1;
                au1 = uv2;
                au2 = uv1;
            }
            st_spout.SetNormal(n0);
            st_spout.SetColor(c0);
            st_spout.SetUV(uv0);
            st_spout.AddVertex(p0);
            st_spout.SetNormal(an1);
            st_spout.SetColor(ac1);
            st_spout.SetUV(au1);
            st_spout.AddVertex(a1);
            st_spout.SetNormal(an2);
            st_spout.SetColor(ac2);
            st_spout.SetUV(au2);
            st_spout.AddVertex(a2);
        }
        for (int iu = 0; iu < u_segs; iu++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            for (int ip = 0; ip < p_count; ip++)
            {
                int ip_nxt = (((ip + 1)) % p_count);
                Vector3 hint = (((VVec3(sp_outs_local[iu][ip]) + VVec3(sp_outs_local[(iu + 1)][ip])) + VVec3(sp_outs_local[iu][ip_nxt])) + VVec3(sp_outs_local[(iu + 1)][ip_nxt])).Normalized();
                add_spout_tri(VVec3(sp_grid[iu][ip]), VVec3(sp_grid[(iu + 1)][ip]), VVec3(sp_grid[(iu + 1)][ip_nxt]), VVec3(sp_nrms[iu][ip]), VVec3(sp_nrms[(iu + 1)][ip]), VVec3(sp_nrms[(iu + 1)][ip_nxt]), VColor(sp_cols[iu][ip]), VColor(sp_cols[(iu + 1)][ip]), VColor(sp_cols[(iu + 1)][ip_nxt]), VVec2(sp_uvs[iu][ip]), VVec2(sp_uvs[(iu + 1)][ip]), VVec2(sp_uvs[(iu + 1)][ip_nxt]), hint);
                add_spout_tri(VVec3(sp_grid[iu][ip]), VVec3(sp_grid[(iu + 1)][ip_nxt]), VVec3(sp_grid[iu][ip_nxt]), VVec3(sp_nrms[iu][ip]), VVec3(sp_nrms[(iu + 1)][ip_nxt]), VVec3(sp_nrms[iu][ip_nxt]), VColor(sp_cols[iu][ip]), VColor(sp_cols[(iu + 1)][ip_nxt]), VColor(sp_cols[iu][ip_nxt]), VVec2(sp_uvs[iu][ip]), VVec2(sp_uvs[(iu + 1)][ip_nxt]), VVec2(sp_uvs[iu][ip_nxt]), hint);
            }
        }
        st_spout.GenerateTangents();
        MeshInstance3D spout_mi = new MeshInstance3D();
        spout_mi.Name = "WaterfallSpoutRock";
        spout_mi.Mesh = st_spout.Commit();
        spout_mi.Mesh.SurfaceSetMaterial(0, _get_cave_rock_material());
        generatedMeshes["waterfall_spout"] = spout_mi.Mesh;
        spout_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        holder.AddChild(spout_mi);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        using var st_wf = new SurfaceTool();
        st_wf.Begin(Mesh.PrimitiveType.Triangles);
        void add_waterfall_sheet(Color col_tag, float w_trough, float w_lip, float w_bot, float bow_depth, float fwd_shift)
        {
            int w_segs = 16;
            int h_segs = 30;
            float trough_end = 0.18f;
            List<GArray> grid = new List<GArray>();
            for (int iy = 0; iy < (h_segs + 1); iy++)
            {
                float vt = ((float)(iy) / (float)(h_segs));
                float y_cur = 0.0f;
                float s_center = 0.0f;
                float w_half = 0.0f;
                float bow_k = 0.0f;
                if ((vt <= trough_end))
                {
                    float k = (vt / trough_end);
                    float ks = smoothstep(0.0f, 1.0f, k);
                    y_cur = lerpf((spout_y + 0.62f), (spout_y + 0.14f), pow(k, 1.25f));
                    s_center = ((wf_loc.Z + lerpf(3.55f, 0.42f, k)) - (fwd_shift * 0.25f));
                    w_half = lerpf(w_trough, w_lip, ks);
                    bow_k = (0.28f + (0.42f * ks));
                }
                else
                {
                    float u_fall = (((vt - trough_end)) / ((1.0f - trough_end)));
                    float pitch_arch = smoothstep(0.0f, 0.22f, u_fall);
                    y_cur = lerpf((spout_y + 0.14f), (wf_loc.Y - 0.34f), pow(u_fall, 0.86f));
                    s_center = ((wf_loc.Z + 0.42f) - ((((pitch_arch * 1.48f) + (((u_fall * u_fall)) * 0.72f)) + fwd_shift)));
                    w_half = lerpf(w_lip, w_bot, pow(u_fall, 0.78f));
                    bow_k = (0.70f + (0.30f * u_fall));
                }
                GArray row_wf = new GArray();
                for (int ix = 0; ix < (w_segs + 1); ix++)
                {
                    float ut = ((float)(ix) / (float)(w_segs));
                    float u_off = ((((ut * 2.0f) - 1.0f)) * w_half);
                    float s_cur = (s_center - ((sin((ut * PI)) * bow_depth) * bow_k));
                    Vector3 lp = new Vector3((wf_loc.X + u_off), y_cur, s_cur);
                    row_wf.Add(new GDict { { "pos", CaveLayout.to_world(lp) }, { "uv", new Vector2(ut, vt) } });
                }
                grid.Add(row_wf);
            }
            for (int iy = 0; iy < (h_segs + 1); iy++)
            {
                for (int ix = 0; ix < (w_segs + 1); ix++)
                {
                    Vector3 p_left = VVec3(VDict(grid[iy][maxi((ix - 1), 0)])["pos"]);
                    Vector3 p_right = VVec3(VDict(grid[iy][mini((ix + 1), w_segs)])["pos"]);
                    Vector3 p_top = VVec3(VDict(grid[maxi((iy - 1), 0)][ix])["pos"]);
                    Vector3 p_bot = VVec3(VDict(grid[mini((iy + 1), h_segs)][ix])["pos"]);
                    Vector3 tu = (p_right - p_left);
                    Vector3 tv = (p_bot - p_top);
                    VDict(grid[iy][ix])["nrm"] = tv.Cross(tu).Normalized();
                }
            }
            for (int iy = 0; iy < h_segs; iy++)
            {
                for (int ix = 0; ix < w_segs; ix++)
                {
                    GDict a = VDict(grid[iy][ix]);
                    GDict b = VDict(grid[iy][(ix + 1)]);
                    GDict c = VDict(grid[(iy + 1)][(ix + 1)]);
                    GDict d = VDict(grid[(iy + 1)][ix]);
                    st_wf.SetNormal(VVec3(a["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(a["uv"]));
                    st_wf.AddVertex(VVec3(a["pos"]));
                    st_wf.SetNormal(VVec3(b["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(b["uv"]));
                    st_wf.AddVertex(VVec3(b["pos"]));
                    st_wf.SetNormal(VVec3(c["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(c["uv"]));
                    st_wf.AddVertex(VVec3(c["pos"]));
                    st_wf.SetNormal(VVec3(a["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(a["uv"]));
                    st_wf.AddVertex(VVec3(a["pos"]));
                    st_wf.SetNormal(VVec3(c["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(c["uv"]));
                    st_wf.AddVertex(VVec3(c["pos"]));
                    st_wf.SetNormal(VVec3(d["nrm"]));
                    st_wf.SetColor(col_tag);
                    st_wf.SetUV(VVec2(d["uv"]));
                    st_wf.AddVertex(VVec3(d["pos"]));
                }
            }
        }
        add_waterfall_sheet(new Color(0.0f, 0.0f, 0.0f, 1.0f), 0.92f, 1.02f, 1.58f, 0.42f, 0.0f);
        add_waterfall_sheet(new Color(1.0f, 0.0f, 0.0f, 1.0f), 0.98f, 1.14f, 1.98f, 0.56f, 0.22f);
        st_wf.GenerateTangents();
        MeshInstance3D wf_mi = new MeshInstance3D();
        wf_mi.Name = "WaterfallRibbon";
        wf_mi.Mesh = st_wf.Commit();
        generatedMeshes["waterfall"] = wf_mi.Mesh;
        wf_mi.MaterialOverride = wf_mat;
        wf_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        holder.AddChild(wf_mi);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        if (HasCompleteWaterMeshes(generatedMeshes))
        {
            _cached_water_meshes = generatedMeshes;
            ArrayMesh wc_pack = new ArrayMesh();
            var wc_keys = new List<string>();
            foreach (string k in WaterCacheKeys)
            {
                Mesh cm = VObj<Mesh>(DGet(_cached_water_meshes, k, default));
                if (((cm != null) && (cm.GetSurfaceCount() > 0)))
                {
                    int si_new = wc_pack.GetSurfaceCount();
                    wc_pack.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, cm.SurfaceGetArrays(0));
                    Material cmat = cm.SurfaceGetMaterial(0);
                    if ((cmat != null))
                    {
                        wc_pack.SurfaceSetMaterial(si_new, cmat);
                    }
                    wc_keys.Add(k);
                }
            }
            if ((wc_pack.GetSurfaceCount() > 0))
            {
                wc_pack.SetMeta("keys", Variant.From(wc_keys.ToArray()));
                _save_cached_res(wc_pack, CAVE_WATER_MESHES_PATH);
            }
        }
    }

    public GDict _build_pool_stream_bed_bins()
    {
        GDict bins = new GDict();
        ConcavePolygonShape3D floor_shape = (GD.Load(CAVE_FLOOR_SHAPE_PATH) as ConcavePolygonShape3D);
        if ((floor_shape == null))
        {
            return bins;
        }
        Vector3[] faces = floor_shape.GetFaces();
        Vector3 min_w = CaveLayout.to_world(new Vector3(-68.0f, 0.0f, 52.0f));
        Vector3 max_w = CaveLayout.to_world(new Vector3(14.0f, 0.0f, 110.0f));
        float bx0 = (minf(min_w.X, max_w.X) - 22.0f);
        float bx1 = (maxf(min_w.X, max_w.X) + 22.0f);
        float bz0 = (minf(min_w.Z, max_w.Z) - 22.0f);
        float bz1 = (maxf(min_w.Z, max_w.Z) + 22.0f);
        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = faces[i];
            Vector3 b = faces[(i + 1)];
            Vector3 c = faces[(i + 2)];
            float minx = minf(a.X, minf(b.X, c.X));
            float maxx = maxf(a.X, maxf(b.X, c.X));
            float minz = minf(a.Z, minf(b.Z, c.Z));
            float maxz = maxf(a.Z, maxf(b.Z, c.Z));
            if (((((maxx < bx0) || (minx > bx1)) || (maxz < bz0)) || (minz > bz1)))
            {
                continue;
            }
            if ((absf(((b - a)).Cross((c - a)).Y) < 0.04f))
            {
                continue;
            }
            GArray tri = new GArray { a, b, c };
            int cx0 = (int)(floor((minx * 0.5f)));
            int cx1 = (int)(floor((maxx * 0.5f)));
            int cz0 = (int)(floor((minz * 0.5f)));
            int cz1 = (int)(floor((maxz * 0.5f)));
            for (int cz = cz0; cz < (cz1 + 1); cz++)
            {
                for (int cx = cx0; cx < (cx1 + 1); cx++)
                {
                    Vector2I key = new Vector2I(cx, cz);
                    if (!(bins.ContainsKey(key)))
                    {
                        bins[key] = new GArray();
                    }
                    (VArr(bins[key])).Add(tri);
                }
            }
        }
        return bins;
    }

    public static float _sample_bed_tri_y(GDict bins, float wx, float wz, float y_max, float fallback_y)
    {
        if ((bins.Count == 0))
        {
            return fallback_y;
        }
        Vector2I key = new Vector2I((int)(floor((wx * 0.5f))), (int)(floor((wz * 0.5f))));
        if (!(bins.ContainsKey(key)))
        {
            return fallback_y;
        }
        GArray tris = VArr(bins[key]);
        float best_y = -9999.0f;
        foreach (Variant _it11 in tris)
        {
            GArray tri = VArr(_it11);
            Vector3 a = VVec3(tri[0]);
            Vector3 b = VVec3(tri[1]);
            Vector3 c = VVec3(tri[2]);
            float v0x = (c.X - a.X);
            float v0z = (c.Z - a.Z);
            float v1x = (b.X - a.X);
            float v1z = (b.Z - a.Z);
            float v2x = (wx - a.X);
            float v2z = (wz - a.Z);
            float dot00 = ((v0x * v0x) + (v0z * v0z));
            float dot01 = ((v0x * v1x) + (v0z * v1z));
            float dot02 = ((v0x * v2x) + (v0z * v2z));
            float dot11 = ((v1x * v1x) + (v1z * v1z));
            float dot12 = ((v1x * v2x) + (v1z * v2z));
            float denom = ((dot00 * dot11) - (dot01 * dot01));
            if ((absf(denom) < 1e-8f))
            {
                continue;
            }
            float inv = (1.0f / denom);
            float u = ((((dot11 * dot02) - (dot01 * dot12))) * inv);
            float v = ((((dot00 * dot12) - (dot01 * dot02))) * inv);
            if ((((u >= -0.002f) && (v >= -0.002f)) && (((u + v)) <= 1.004f)))
            {
                float hy = ((a.Y + (u * ((c.Y - a.Y)))) + (v * ((b.Y - a.Y))));
                if (((hy <= y_max) && (hy > best_y)))
                {
                    best_y = hy;
                }
            }
        }
        return ((best_y > -9000.0f) ? best_y : fallback_y);
    }

    public Mesh _get_pebble_mesh()
    {
        if ((_cached_pebble_mesh != null))
        {
            return _cached_pebble_mesh;
        }
        PackedScene sc = (GD.Load("res://assets/nature/Pebble_Round_1.gltf") as PackedScene);
        if ((sc == null))
        {
            return null;
        }
        Node inst = sc.Instantiate();
        Mesh pmesh = null;
        foreach (Node c in inst.GetChildren())
        {
            if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
            {
                pmesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                break;
            }
        }
        inst.Free();
        if ((pmesh == null))
        {
            return null;
        }
        StandardMaterial3D pmat = new StandardMaterial3D();
        pmat.AlbedoTexture = (GD.Load("res://assets/nature/PathRocks_Diffuse.png") as Texture2D);
        pmat.AlbedoColor = new Color(0.68f, 0.72f, 0.75f);
        pmat.Roughness = 0.35f;
        pmat.SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx;
        pmat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        pmesh.SurfaceSetMaterial(0, pmat);
        _cached_pebble_mesh = pmesh;
        return _cached_pebble_mesh;
    }

    public void _build_pebbles(RandomNumberGenerator _rng = null, GDict props_data = null)
    {
        props_data ??= new GDict();
        if ((props_data.Count == 0))
        {
            props_data = _load_or_compute_props(null);
        }
        GDict p_data = VDict(DGet(props_data, "pebbles", new GDict()));
        GArray xforms = VArr(DGet(p_data, "xforms", new GArray()));
        if (((scatter_config != null) && (scatter_config.pebble_count < xforms.Count)))
        {
            xforms = VArr(xforms.slice(0, maxi(scatter_config.pebble_count, 0)));
        }
        if ((xforms.Count == 0))
        {
            return;
        }
        Mesh pmesh = _get_pebble_mesh();
        if ((pmesh == null))
        {
            return;
        }
        Node3D pebbles_holder = new Node3D();
        pebbles_holder.Name = "CavePebbles";
        AddChild(pebbles_holder);
        _add_zoned_multimeshes(pebbles_holder, "CavePebbles", pmesh, xforms, new GArray(), GeometryInstance3D.ShadowCastingSetting.Off, null, 105.0f, 14.0f, 2.5f);
    }

    public ArrayMesh _build_speleothem_mesh()
    {
        if ((_cached_speleothem_mesh != null))
        {
            return (_cached_speleothem_mesh as ArrayMesh);
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 5;
        int segs = 8;
        GArray profile_r = new GArray { 0.42f, 0.34f, 0.24f, 0.16f, 0.08f, 0.02f };
        GArray profile_y = new GArray { 0.0f, 0.25f, 0.55f, 0.80f, 0.96f, 1.05f };
        for (int ir = 0; ir < rings; ir++)
        {
            for (int iseg = 0; iseg < segs; iseg++)
            {
                float a0 = ((((float)(iseg) / (float)(segs))) * TAU);
                float a1 = ((((float)((iseg + 1)) / (float)(segs))) * TAU);
                float r0 = VFloat(profile_r[ir]);
                float r1 = VFloat(profile_r[(ir + 1)]);
                float y0 = VFloat(profile_y[ir]);
                float y1 = VFloat(profile_y[(ir + 1)]);
                Vector3 v00 = new Vector3((cos(a0) * r0), y0, (sin(a0) * r0));
                Vector3 v10 = new Vector3((cos(a1) * r0), y0, (sin(a1) * r0));
                Vector3 v01 = new Vector3((cos(a0) * r1), y1, (sin(a0) * r1));
                Vector3 v11 = new Vector3((cos(a1) * r1), y1, (sin(a1) * r1));
                Vector3 n0 = new Vector3(cos(a0), 0.2f, sin(a0)).Normalized();
                Vector3 n1 = new Vector3(cos(a1), 0.2f, sin(a1)).Normalized();
                st.SetNormal(n0);
                st.SetUV(new Vector2(0, y0));
                st.AddVertex(v00);
                st.SetNormal(n1);
                st.SetUV(new Vector2(1, y0));
                st.AddVertex(v10);
                st.SetNormal(n1);
                st.SetUV(new Vector2(1, y1));
                st.AddVertex(v11);
                st.SetNormal(n0);
                st.SetUV(new Vector2(0, y0));
                st.AddVertex(v00);
                st.SetNormal(n1);
                st.SetUV(new Vector2(1, y1));
                st.AddVertex(v11);
                st.SetNormal(n0);
                st.SetUV(new Vector2(0, y1));
                st.AddVertex(v01);
            }
        }
        _cached_speleothem_mesh = st.Commit();
        StandardMaterial3D smat = new StandardMaterial3D();
        smat.AlbedoTexture = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
        smat.AlbedoColor = new Color(0.72f, 0.70f, 0.67f);
        smat.Roughness = 0.72f;
        smat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        _cached_speleothem_mesh.SurfaceSetMaterial(0, smat);
        return (_cached_speleothem_mesh as ArrayMesh);
    }

    public void _build_speleothems(StaticBody3D boulder_body, RandomNumberGenerator _rng = null, GDict props_data = null)
    {
        props_data ??= new GDict();
        if ((props_data.Count == 0))
        {
            props_data = _load_or_compute_props(null);
        }
        GDict s_data = VDict(DGet(props_data, "speleothems", new GDict()));
        GArray xforms = VArr(DGet(s_data, "xforms", new GArray()));
        GArray stalagmites = VArr(DGet(s_data, "stalagmites", new GArray()));
        if ((xforms.Count == 0))
        {
            return;
        }
        ArrayMesh smesh = _build_speleothem_mesh();
        Node3D spele_holder = new Node3D();
        spele_holder.Name = "CaveSpeleothems";
        AddChild(spele_holder);
        _add_zoned_multimeshes(spele_holder, "CaveSpeleothems", smesh, xforms, new GArray(), GeometryInstance3D.ShadowCastingSetting.Off, null, 115.0f, 16.0f, 4.0f);
        if ((boulder_body != null))
        {
            Rid body_rid = boulder_body.GetRid();
            foreach (Variant _it12 in stalagmites)
            {
                GDict col_info = VDict(_it12);
                CylinderShape3D cyl = new CylinderShape3D();
                cyl.Radius = (float)(DFloat(col_info, "radius", 0.4f));
                cyl.Height = (float)(DFloat(col_info, "height", 2.0f));
                _cave_boulder_shapes.Add(cyl);
                PhysicsServer3D.BodyAddShape(body_rid, cyl.GetRid(), new Transform3D(Basis.Identity, (Vector3)(DVec3(col_info, "pos", Vector3.Zero))));
            }
        }
    }

    public ArrayMesh _build_vine_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int segs = 6;
        float prev_w = 0.22f;
        for (int i = 0; i < segs; i++)
        {
            float t0 = ((float)(i) / (float)(segs));
            float t1 = ((float)((i + 1)) / (float)(segs));
            float y0 = (-t0 * 1.0f);
            float y1 = (-t1 * 1.0f);
            float w0 = lerpf(prev_w, 0.03f, t0);
            float w1 = lerpf(prev_w, 0.03f, t1);
            float x0 = (sin((t0 * 4.5f)) * 0.05f);
            float x1 = (sin((t1 * 4.5f)) * 0.05f);
            foreach (Variant _it13 in new GArray { 0.0f, (PI * 0.5f) })
            {
                float ang = VFloat(_it13);
                float ca = cos(ang);
                float sa = sin(ang);
                Vector3 d0 = new Vector3((w0 * ca), 0, (w0 * sa));
                Vector3 d1 = new Vector3((w1 * ca), 0, (w1 * sa));
                Vector3 n = new Vector3(-sa, 0.0f, ca);
                Vector3 a0 = (new Vector3(x0, y0, 0.0f) - d0);
                Vector3 b0 = (new Vector3(x0, y0, 0.0f) + d0);
                Vector3 a1 = (new Vector3(x1, y1, 0.0f) - d1);
                Vector3 b1 = (new Vector3(x1, y1, 0.0f) + d1);
                st.SetNormal(n);
                st.SetUV(new Vector2(0.0f, t0));
                st.AddVertex(a0);
                st.SetNormal(n);
                st.SetUV(new Vector2(1.0f, t0));
                st.AddVertex(b0);
                st.SetNormal(n);
                st.SetUV(new Vector2(1.0f, t1));
                st.AddVertex(b1);
                st.SetNormal(n);
                st.SetUV(new Vector2(0.0f, t0));
                st.AddVertex(a0);
                st.SetNormal(n);
                st.SetUV(new Vector2(1.0f, t1));
                st.AddVertex(b1);
                st.SetNormal(n);
                st.SetUV(new Vector2(0.0f, t1));
                st.AddVertex(a1);
            }
        }
        return st.Commit();
    }

    public void _build_flora(Node3D terrain_scene, Transform3D fallen_log_xf, RandomNumberGenerator _rng = null, GDict props_data = null)
    {
        props_data ??= new GDict();
        Node3D flora = new Node3D();
        flora.Name = "CaveFlora";
        AddChild(flora);
        if ((props_data.Count == 0))
        {
            props_data = _load_or_compute_props(terrain_scene);
        }
        GDict f_data = VDict(DGet(props_data, "flora", new GDict()));
        GArray grass_xf = VArr(DGet(f_data, "grass_xf", new GArray()));
        GArray fern_xf = VArr(DGet(f_data, "fern_xf", new GArray()));
        GArray plant_xf = VArr(DGet(f_data, "plant_xf", new GArray()));
        GArray bush_xf = VArr(DGet(f_data, "bush_xf", new GArray()));
        GArray shelf_xf = VArr(DGet(f_data, "shelf_xf", new GArray()));
        GArray grotto_mush_xf = VArr(DGet(f_data, "grotto_mush_xf", new GArray()));
        Texture2D leaves_tex = (GD.Load("res://assets/nature/Leaves.png") as Texture2D);
        Texture2D bush_tex = (GD.Load("res://assets/nature/Leaves_TwistedTree_C.png") as Texture2D);
        Texture2D mush_tex = (GD.Load("res://assets/nature/Mushrooms.png") as Texture2D);
        StandardMaterial3D leaves_mat = new StandardMaterial3D();
        leaves_mat.AlbedoTexture = leaves_tex;
        leaves_mat.AlbedoColor = new Color(0.84f, 0.96f, 0.72f);
        leaves_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        leaves_mat.AlphaScissorThreshold = 0.42f;
        leaves_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        leaves_mat.Roughness = 0.85f;
        leaves_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        StandardMaterial3D bush_mat = new StandardMaterial3D();
        bush_mat.AlbedoTexture = bush_tex;
        bush_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        bush_mat.AlphaScissorThreshold = 0.45f;
        bush_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        bush_mat.Roughness = 0.85f;
        bush_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        if ((terrain_scene != null))
        {
            MultiMeshInstance3D ov_grass = (terrain_scene.GetNodeOrNull("Grass") as MultiMeshInstance3D);
            if (((ov_grass != null) && (ov_grass.MaterialOverride is ShaderMaterial)))
            {
                _grass_shader_mat = (((ov_grass.MaterialOverride as ShaderMaterial)).Duplicate() as ShaderMaterial);
            }
        }
        if ((_grass_shader_mat == null))
        {
            _grass_shader_mat = new ShaderMaterial();
            _grass_shader_mat.Shader = (GD.Load("res://terrain/grass.gdshader") as Shader);
            _grass_shader_mat.SetShaderParameter("grass_texture", (GD.Load("res://assets/nature/Grass.png") as Texture2D));
            _grass_shader_mat.SetShaderParameter("alpha_scissor_threshold", 0.45f);
        }
        Mesh fern_mesh = _extract_surface_mesh("res://assets/nature/Fern_1.gltf", new List<int> { 0 }, new List<Material> { leaves_mat });
        Mesh plant_mesh = _extract_surface_mesh("res://assets/nature/Plant_1.gltf", new List<int> { 0 }, new List<Material> { leaves_mat });
        Mesh bush_mesh = _extract_surface_mesh("res://assets/nature/Bush_Common.gltf", new List<int> { 0 }, new List<Material> { bush_mat });
        Mesh grass_mesh = _extract_surface_mesh("res://assets/nature/Grass_Common_Tall.gltf", new List<int> { 0 }, new List<Material>());
        StandardMaterial3D shelf_mat = new StandardMaterial3D();
        shelf_mat.AlbedoTexture = mush_tex;
        shelf_mat.AlbedoColor = new Color(1.0f, 0.92f, 0.78f);
        shelf_mat.Roughness = 0.78f;
        shelf_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        Mesh shelf_mesh = _extract_surface_mesh("res://assets/nature/Mushroom_Laetiporus.gltf", new List<int> { 0 }, new List<Material> { shelf_mat });
        StandardMaterial3D grotto_mush_mat = new StandardMaterial3D();
        grotto_mush_mat.AlbedoTexture = mush_tex;
        grotto_mush_mat.AlbedoColor = new Color(0.84f, 0.90f, 0.95f);
        grotto_mush_mat.EmissionEnabled = true;
        grotto_mush_mat.Emission = new Color(0.14f, 0.50f, 0.64f);
        grotto_mush_mat.EmissionEnergyMultiplier = 0.06f;
        grotto_mush_mat.Roughness = 0.72f;
        grotto_mush_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        Mesh grotto_mush_mesh = _extract_surface_mesh("res://assets/nature/Mushroom_Common.gltf", new List<int> { 0 }, new List<Material> { grotto_mush_mat });
        Node3D add_mm(string n_name, Mesh m, Material mat_ov, GArray xfs, bool shadows)
        {
            if (((m == null) || (xfs.Count == 0)))
            {
                return null;
            }
            Node3D holder = new Node3D();
            holder.Name = n_name;
            flora.AddChild(holder);
            GeometryInstance3D.ShadowCastingSetting sh = (shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
            _add_zoned_multimeshes(holder, n_name, m, xfs, new GArray(), sh, mat_ov, 105.0f, 14.0f, 2.5f);
            return holder;
        }
        _flora_grass_node = add_mm("MoundGrass", grass_mesh, _grass_shader_mat, grass_xf, false);
        add_mm("MoundFerns", fern_mesh, null, fern_xf, false);
        add_mm("MoundPlants", plant_mesh, null, plant_xf, false);
        add_mm("MoundBushes", bush_mesh, null, bush_xf, false);
        add_mm("LogShelfFungi", shelf_mesh, null, shelf_xf, false);
        add_mm("GrottoMushrooms", grotto_mush_mesh, null, grotto_mush_xf, false);
    }

    public ArrayMesh _build_faceted_icosahedron(float radius, int subdivisions = 2)
    {
        float t_gold = (((1.0f + sqrt(5.0f))) * 0.5f);
        List<Vector3> base_v = new List<Vector3> { new Vector3(-1, t_gold, 0).Normalized(), new Vector3(1, t_gold, 0).Normalized(), new Vector3(-1, -t_gold, 0).Normalized(), new Vector3(1, -t_gold, 0).Normalized(), new Vector3(0, -1, t_gold).Normalized(), new Vector3(0, 1, t_gold).Normalized(), new Vector3(0, -1, -t_gold).Normalized(), new Vector3(0, 1, -t_gold).Normalized(), new Vector3(t_gold, 0, -1).Normalized(), new Vector3(t_gold, 0, 1).Normalized(), new Vector3(-t_gold, 0, -1).Normalized(), new Vector3(-t_gold, 0, 1).Normalized() };
        List<Vector3I> tris = new List<Vector3I> { new Vector3I(0, 11, 5), new Vector3I(0, 5, 1), new Vector3I(0, 1, 7), new Vector3I(0, 7, 10), new Vector3I(0, 10, 11), new Vector3I(1, 5, 9), new Vector3I(5, 11, 4), new Vector3I(11, 10, 2), new Vector3I(10, 7, 6), new Vector3I(7, 1, 8), new Vector3I(3, 9, 4), new Vector3I(3, 4, 2), new Vector3I(3, 2, 6), new Vector3I(3, 6, 8), new Vector3I(3, 8, 9), new Vector3I(4, 9, 5), new Vector3I(2, 4, 11), new Vector3I(6, 2, 10), new Vector3I(8, 6, 7), new Vector3I(9, 8, 1) };
        for (int _s = 0; _s < subdivisions; _s++)
        {
            GDict mid_cache = new GDict();
            List<Vector3I> new_tris = new List<Vector3I>();
            int get_mid(int i0, int i1)
            {
                int a = mini(i0, i1);
                int b = maxi(i0, i1);
                int key = (((a << 16)) | b);
                if (mid_cache.ContainsKey(key))
                {
                    return VInt(mid_cache[key]);
                }
                Vector3 vm = ((base_v[i0] + base_v[i1])).Normalized();
                int nid = base_v.Count;
                base_v.Add(vm);
                mid_cache[key] = nid;
                return nid;
            }
            foreach (Vector3I tri in tris)
            {
                int a = get_mid(tri.X, tri.Y);
                int b = get_mid(tri.Y, tri.Z);
                int c = get_mid(tri.Z, tri.X);
                new_tris.Add(new Vector3I(tri.X, a, c));
                new_tris.Add(new Vector3I(tri.Y, b, a));
                new_tris.Add(new Vector3I(tri.Z, c, b));
                new_tris.Add(new Vector3I(a, b, c));
            }
            tris = new_tris;
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (Vector3I tri in tris)
        {
            Vector3 p0 = (base_v[tri.X] * radius);
            Vector3 p1 = (base_v[tri.Y] * radius);
            Vector3 p2 = (base_v[tri.Z] * radius);
            Vector2 uv0 = new Vector2(((atan2(p0.Z, p0.X) / TAU) + 0.5f), ((asin(clampf(base_v[tri.X].Y, -1.0f, 1.0f)) / PI) + 0.5f));
            Vector2 uv1 = new Vector2(((atan2(p1.Z, p1.X) / TAU) + 0.5f), ((asin(clampf(base_v[tri.Y].Y, -1.0f, 1.0f)) / PI) + 0.5f));
            Vector2 uv2_v = new Vector2(((atan2(p2.Z, p2.X) / TAU) + 0.5f), ((asin(clampf(base_v[tri.Z].Y, -1.0f, 1.0f)) / PI) + 0.5f));
            _add_tri_outward(st, p0, p1, p2, uv0, uv1, uv2_v, Vector3.Zero, 1.0f);
        }
        return st.Commit();
    }

    public static ArrayMesh _build_octa_heart_crystal_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        _add_chisel_crystal_to_st(st, new Vector3(0.0f, -0.02f, 0.0f), new Vector3(0.08f, 1.00f, -0.05f), 0.43f, 0.43f, 0.38f, 0.54f, 0.84f, 0.28f, 1.20f, 0.84f, new Color(0.18f, 0.90f, 1.0f), true, true, 0.62f, 1.0f, false);
        _add_chisel_crystal_to_st(st, new Vector3(0.22f, -0.06f, 0.14f), new Vector3(0.50f, 0.85f, 0.22f), 0.295f, 0.295f, 0.255f, 0.38f, 0.62f, 1.15f, 1.16f, 0.86f, new Color(0.76f, 0.22f, 1.0f), true, true, 0.44f, 1.0f, true);
        _add_chisel_crystal_to_st(st, new Vector3(-0.23f, -0.02f, -0.12f), new Vector3(-0.54f, 0.83f, -0.20f), 0.275f, 0.275f, 0.235f, 0.34f, 0.56f, -0.90f, 0.88f, 1.16f, new Color(0.08f, 0.98f, 0.86f), true, true, 0.40f, 1.0f, false);
        _add_chisel_crystal_to_st(st, new Vector3(0.03f, -0.14f, -0.20f), new Vector3(0.16f, 0.76f, -0.62f), 0.225f, 0.225f, 0.188f, 0.26f, 0.44f, 2.20f, 1.12f, 0.88f, new Color(0.24f, 0.56f, 1.0f), true, true, 0.32f, 1.0f, true);
        st.GenerateTangents();
        return st.Commit();
    }

    public void _build_geode_reward()
    {
        CaveSDF sdf = get_sdf();
        Vector3 gc = VVec3(VDict(CaveLayout.CHAMBERS["geode_pocket"])["c"]);
        float altar_fy = _sample_floor_y(sdf, gc.X, (gc.Y + 3.0f), (gc.Z - 0.4f));
        Vector3 altar_world = CaveLayout.to_world(new Vector3(gc.X, (altar_fy - 0.08f), (gc.Z - 0.4f)));
        Vector3 reward_world = CaveLayout.to_world(new Vector3(gc.X, (altar_fy + 2.02f), (gc.Z - 0.4f)));
        Shader crystal_shader = (GD.Load("res://terrain/cave_crystal.gdshader") as Shader);
        ShaderMaterial crown_mat = new ShaderMaterial();
        crown_mat.Shader = crystal_shader;
        crown_mat.SetShaderParameter("emission_strength", 1.15f);
        crown_mat.SetShaderParameter("striation_normal", _get_crystal_striation_normal_tex());
        crown_mat.SetShaderParameter("interior_veil_tex", _get_crystal_interior_tex());
        SurfaceTool st_altar = new SurfaceTool();
        st_altar.Begin(Mesh.PrimitiveType.Triangles);
        int altar_sides = 10;
        List<Vector3> b0 = new List<Vector3>();
        List<Vector3> b1 = new List<Vector3>();
        List<Vector3> b2 = new List<Vector3>();
        List<Vector3> b_rim = new List<Vector3>();
        for (int i = 0; i < altar_sides; i++)
        {
            float a = (((((float)(i) / (float)(altar_sides))) * TAU) + (0.14f * sin(((float)(i) * 2.7f))));
            float r0 = (1.48f + (0.16f * cos(((float)(i) * 3.1f))));
            float r1 = (1.12f + (0.12f * sin(((float)(i) * 2.3f))));
            float r2 = (0.84f + (0.09f * cos(((float)(i) * 3.7f))));
            float r3 = (0.56f + (0.05f * sin(((float)(i) * 2.9f))));
            float h1 = (0.42f + (0.08f * sin(((float)(i) * 2.5f))));
            float h2 = (0.94f + (0.10f * cos((((float)(i) * 2.0f) + 0.5f))));
            float h3 = (0.72f + (0.05f * cos(((float)(i) * 3.3f))));
            b0.Add(new Vector3((cos(a) * r0), -0.40f, (sin(a) * r0)));
            b1.Add(new Vector3((cos(a) * r1), h1, (sin(a) * r1)));
            b2.Add(new Vector3((cos(a) * r2), h2, (sin(a) * r2)));
            b_rim.Add(new Vector3((cos(a) * r3), h3, (sin(a) * r3)));
        }
        Vector3 bowl_center = new Vector3(0.0f, 0.52f, 0.0f);
        Vector3 plinth_ref = new Vector3(0.0f, 0.18f, 0.0f);
        Color plinth_col = new Color(0.06f, 0.09f, 0.14f);
        for (int i = 0; i < altar_sides; i++)
        {
            int nxt = (((i + 1)) % altar_sides);
            float u0 = ((float)(i) / (float)(altar_sides));
            float u1 = ((float)((i + 1)) / (float)(altar_sides));
            _add_tri_outward(st_altar, b0[i], b1[nxt], b0[nxt], new Vector2(u0, 0.0f), new Vector2(u1, 0.35f), new Vector2(u1, 0.0f), plinth_ref, 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b0[i], b1[i], b1[nxt], new Vector2(u0, 0.0f), new Vector2(u0, 0.35f), new Vector2(u1, 0.35f), plinth_ref, 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b1[i], b2[nxt], b1[nxt], new Vector2(u0, 0.35f), new Vector2(u1, 0.72f), new Vector2(u1, 0.35f), plinth_ref, 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b1[i], b2[i], b2[nxt], new Vector2(u0, 0.35f), new Vector2(u0, 0.72f), new Vector2(u1, 0.72f), plinth_ref, 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b2[i], b_rim[nxt], b2[nxt], new Vector2(u0, 0.72f), new Vector2(u1, 0.88f), new Vector2(u1, 0.72f), new Vector3(0.0f, 0.25f, 0.0f), 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b2[i], b_rim[i], b_rim[nxt], new Vector2(u0, 0.72f), new Vector2(u0, 0.88f), new Vector2(u1, 0.88f), new Vector3(0.0f, 0.25f, 0.0f), 0.0f, plinth_col, true);
            _add_tri_outward(st_altar, b_rim[i], bowl_center, b_rim[nxt], new Vector2(u0, 0.88f), new Vector2((0.5f * ((u0 + u1))), 1.0f), new Vector2(u1, 0.88f), new Vector3(0.0f, -0.25f, 0.0f), 0.0f, plinth_col, true);
        }
        GArray jaw_cols = new GArray { new Color(0.10f, 0.86f, 1.0f), new Color(0.58f, 0.26f, 1.0f), new Color(0.16f, 0.94f, 0.84f), new Color(0.24f, 0.58f, 1.0f), new Color(0.10f, 0.88f, 1.0f), new Color(0.64f, 0.28f, 1.0f) };
        for (int ji = 0; ji < 6; ji++)
        {
            float th = (((((float)(ji) / 6.0f)) * TAU) + (0.18f * sin(((float)(ji) * 1.9f))));
            float r_ring = (0.82f + (0.08f * cos(((float)(ji) * 2.3f))));
            Vector3 j_pos = new Vector3((cos(th) * r_ring), 0.66f, (sin(th) * r_ring));
            float out_lean = (0.40f + (0.12f * (float)((ji % 2))));
            float tang_lean = (0.10f * ((((ji % 2) == 0) ? 1.0f : -1.0f)));
            Vector3 j_dir = new Vector3(((cos(th) * out_lean) - (sin(th) * tang_lean)), 0.90f, ((sin(th) * out_lean) + (cos(th) * tang_lean))).Normalized();
            float h_sc = ((((ji % 3) == 1)) ? 0.86f : (((((ji % 3) == 0)) ? 1.18f : 1.02f)));
            _add_chisel_crystal_to_st(st_altar, j_pos, j_dir, (0.225f * ((0.90f + (0.12f * h_sc)))), 0.225f, (0.195f * ((0.90f + (0.12f * h_sc)))), (0.54f * h_sc), (0.74f * h_sc), (th * 1.4f), ((((ji % 2) == 0)) ? 1.18f : 0.88f), ((((ji % 2) == 0)) ? 0.86f : 1.16f), VColor(jaw_cols[ji]), true, false, 0.35f, 1.0f, (((ji % 2) == 1)));
        }
        for (int ci = 0; ci < 3; ci++)
        {
            float ca = (((float)(ci) * ((TAU / 3.0f))) + 0.40f);
            _add_chisel_crystal_to_st(st_altar, new Vector3((cos(ca) * 0.20f), 0.48f, (sin(ca) * 0.20f)), new Vector3((cos(ca) * 0.24f), 0.97f, (sin(ca) * 0.24f)), 0.15f, 0.15f, 0.128f, 0.25f, 0.36f, ca, 1.14f, 0.88f, new Color(0.12f, 0.94f, 1.0f), true, false, 0.35f, 1.0f, true);
        }
        st_altar.GenerateTangents();
        ArrayMesh altar_mesh = st_altar.Commit();
        altar_mesh.SurfaceSetMaterial(0, crown_mat);
        MeshInstance3D altar_mi = new MeshInstance3D();
        altar_mi.Name = "GeodeAltarPedestal";
        altar_mi.Mesh = altar_mesh;
        altar_mi.Position = altar_world;
        altar_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        AddChild(altar_mi);
        Node3D root_r = new Node3D();
        root_r.Name = "GeodeReward";
        root_r.Position = reward_world;
        AddChild(root_r);
        _geode_reward_node = root_r;
        Node3D orb_pivot = new Node3D();
        orb_pivot.Name = "GeodeHeartMesh";
        root_r.AddChild(orb_pivot);
        _geode_reward_mesh = orb_pivot;
        ShaderMaterial orb_mat = new ShaderMaterial();
        orb_mat.Shader = (GD.Load("res://terrain/cave_orb.gdshader") as Shader);
        orb_mat.SetShaderParameter("interior_veil_tex", _get_crystal_interior_tex());
        orb_mat.SetShaderParameter("emission_strength", 1.38f);
        MeshInstance3D orb_mi = new MeshInstance3D();
        orb_mi.Name = "OrbCore";
        orb_mi.Mesh = _build_octa_heart_crystal_mesh();
        orb_mi.Scale = new Vector3(1.10f, 1.10f, 1.10f);
        orb_mi.MaterialOverride = orb_mat;
        orb_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        orb_pivot.AddChild(orb_mi);
        GArray sat_cols = new GArray { new Color(0.14f, 0.94f, 1.0f), new Color(0.68f, 0.30f, 1.0f), new Color(0.18f, 0.96f, 0.84f), new Color(0.28f, 0.64f, 1.0f), new Color(0.56f, 0.34f, 1.0f) };
        for (int si = 0; si < 5; si++)
        {
            SurfaceTool st_sat = new SurfaceTool();
            st_sat.Begin(Mesh.PrimitiveType.Triangles);
            float s_sc = (0.86f + (0.24f * (float)((si % 2))));
            _add_chisel_crystal_to_st(st_sat, Vector3.Zero, Vector3.Up, (0.135f * s_sc), (0.135f * s_sc), (0.112f * s_sc), (0.16f * s_sc), (0.27f * s_sc), ((float)(si) * 0.9f), 1.20f, 0.82f, VColor(sat_cols[si]), true, true, (0.20f * s_sc), 2.0f, (((si % 2) == 1)));
            st_sat.GenerateTangents();
            ArrayMesh sat_mesh = st_sat.Commit();
            sat_mesh.SurfaceSetMaterial(0, crown_mat);
            MeshInstance3D sat_mi = new MeshInstance3D();
            sat_mi.Name = Format("OrbSat%d", si);
            sat_mi.Mesh = sat_mesh;
            sat_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            float a0_s = ((float)(si) * ((TAU / 5.0f)));
            sat_mi.Position = new Vector3((cos(a0_s) * 1.08f), (sin(a0_s) * 0.28f), (sin(a0_s) * 1.08f));
            orb_pivot.AddChild(sat_mi);
            _geode_orb_satellites.Add(sat_mi);
        }
        Area3D area = new Area3D();
        area.Name = "GeodeRewardArea";
        area.Monitoring = true;
        area.Monitorable = false;
        area.CollisionLayer = (uint)(0);
        area.CollisionMask = (uint)((1 | 2));
        CollisionShape3D cs = new CollisionShape3D();
        SphereShape3D sph = new SphereShape3D();
        sph.Radius = 2.6f;
        cs.Shape = sph;
        area.AddChild(cs);
        area.BodyEntered += _on_geode_area_body_entered;
        root_r.AddChild(area);
        _geode_reward_area = area;
    }

    public static void _add_smooth_tri_outward(SurfaceTool st, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 n0, Vector3 n1, Vector3 n2, Vector2 uv0, Vector2 uv1, Vector2 uv2_v, Color c0, Color c1, Color c2, Vector3 hint_out, bool use_uv2 = false, Vector2 uv2_0 = default, Vector2 uv2_1 = default, Vector2 uv2_2 = default)
    {
        Vector3 fn = ((p2 - p0)).Cross((p1 - p0));
        if ((fn.LengthSquared() < 1e-10f))
        {
            return;
        }
        Vector3 a1 = p1;
        Vector3 a2 = p2;
        Vector3 an1 = n1;
        Vector3 an2 = n2;
        Vector2 au1 = uv1;
        Vector2 au2 = uv2_v;
        Color ac1 = c1;
        Color ac2 = c2;
        Vector2 ax1 = uv2_1;
        Vector2 ax2 = uv2_2;
        if ((fn.Dot(hint_out) < 0.0f))
        {
            a1 = p2;
            a2 = p1;
            an1 = n2;
            an2 = n1;
            au1 = uv2_v;
            au2 = uv1;
            ac1 = c2;
            ac2 = c1;
            ax1 = uv2_2;
            ax2 = uv2_1;
        }
        st.SetColor(c0);
        if (use_uv2)
        {
            st.SetUV2(uv2_0);
        }
        st.SetNormal(n0.Normalized());
        st.SetUV(uv0);
        st.AddVertex(p0);
        st.SetColor(ac1);
        if (use_uv2)
        {
            st.SetUV2(ax1);
        }
        st.SetNormal(an1.Normalized());
        st.SetUV(au1);
        st.AddVertex(a1);
        st.SetColor(ac2);
        if (use_uv2)
        {
            st.SetUV2(ax2);
        }
        st.SetNormal(an2.Normalized());
        st.SetUV(au2);
        st.AddVertex(a2);
    }

    public static void _emit_smooth_grid(SurfaceTool st, GArray grid_pts, GArray grid_uvs, GArray grid_cols, GArray grid_outs, bool closed_u = false, bool closed_v = false, bool use_uv2 = false, float mat_id = 0.0f, GArray grid_phases = null, GArray grid_explicit_nrms = null)
    {
        grid_phases ??= new GArray();
        grid_explicit_nrms ??= new GArray();
        int nu = grid_pts.Count;
        if ((nu < 2))
        {
            return;
        }
        GArray row0 = VArr(grid_pts[0]);
        int nv = row0.Count;
        if ((nv < 2))
        {
            return;
        }
        bool has_explicit_nrms = (grid_explicit_nrms.Count == nu);
        GArray grid_nrms = new GArray();
        for (int iu = 0; iu < nu; iu++)
        {
            List<Vector3> nrow = new List<Vector3>();
            int iu_prev = (closed_u ? ((((iu - 1) + nu)) % nu) : maxi((iu - 1), 0));
            int iu_next = (closed_u ? (((iu + 1)) % nu) : mini((iu + 1), (nu - 1)));
            GArray row_cur = VArr(grid_pts[iu]);
            GArray row_prev = VArr(grid_pts[iu_prev]);
            GArray row_next = VArr(grid_pts[iu_next]);
            GArray out_row = VArr(grid_outs[iu]);
            GArray exp_row = (has_explicit_nrms ? VArr(grid_explicit_nrms[iu]) : new GArray());
            for (int iv = 0; iv < nv; iv++)
            {
                if ((has_explicit_nrms && (iv < exp_row.Count)))
                {
                    nrow.Add((VVec3(exp_row[iv])).Normalized());
                    continue;
                }
                int iv_prev = (closed_v ? ((((iv - 1) + nv)) % nv) : maxi((iv - 1), 0));
                int iv_next = (closed_v ? (((iv + 1)) % nv) : mini((iv + 1), (nv - 1)));
                Vector3 p_u0 = VVec3(row_prev[iv]);
                Vector3 p_u1 = VVec3(row_next[iv]);
                Vector3 p_v0 = VVec3(row_cur[iv_prev]);
                Vector3 p_v1 = VVec3(row_cur[iv_next]);
                Vector3 tu = (p_u1 - p_u0);
                Vector3 tv = (p_v1 - p_v0);
                Vector3 hint_v = VVec3(out_row[iv]);
                Vector3 nrm = tv.Cross(tu);
                if ((nrm.LengthSquared() < 1e-9f))
                {
                    nrm = hint_v.Normalized();
                }
                else
                {
                    nrm = nrm.Normalized();
                    if ((nrm.Dot(hint_v) < 0.0f))
                    {
                        nrm = -nrm;
                    }
                }
                nrow.Add(nrm);
            }
            grid_nrms.Add(Variant.From(nrow.ToArray()));
        }
        int u_quads = (closed_u ? nu : ((nu - 1)));
        int v_quads = (closed_v ? nv : ((nv - 1)));
        bool has_phases = (grid_phases.Count == nu);
        for (int iu = 0; iu < u_quads; iu++)
        {
            int iu1 = (((iu + 1)) % nu);
            GArray pts0 = VArr(grid_pts[iu]);
            GArray pts1 = VArr(grid_pts[iu1]);
            GArray nrm0 = VArr(grid_nrms[iu]);
            GArray nrm1 = VArr(grid_nrms[iu1]);
            GArray uvs0 = VArr(grid_uvs[iu]);
            GArray uvs1 = VArr(grid_uvs[iu1]);
            GArray col0 = VArr(grid_cols[iu]);
            GArray col1 = VArr(grid_cols[iu1]);
            GArray out0 = VArr(grid_outs[iu]);
            GArray out1 = VArr(grid_outs[iu1]);
            GArray ph0 = (has_phases ? VArr(grid_phases[iu]) : new GArray());
            GArray ph1 = (has_phases ? VArr(grid_phases[iu1]) : new GArray());
            for (int iv = 0; iv < v_quads; iv++)
            {
                int iv1 = (((iv + 1)) % nv);
                Vector3 p00 = VVec3(pts0[iv]);
                Vector3 p10 = VVec3(pts1[iv]);
                Vector3 p11 = VVec3(pts1[iv1]);
                Vector3 p01 = VVec3(pts0[iv1]);
                Vector3 n00 = VVec3(nrm0[iv]);
                Vector3 n10 = VVec3(nrm1[iv]);
                Vector3 n11 = VVec3(nrm1[iv1]);
                Vector3 n01 = VVec3(nrm0[iv1]);
                Vector2 uv00 = VVec2(uvs0[iv]);
                Vector2 uv10 = VVec2(uvs1[iv]);
                Vector2 uv11 = VVec2(uvs1[iv1]);
                Vector2 uv01 = VVec2(uvs0[iv1]);
                Color c00 = VColor(col0[iv]);
                Color c10 = VColor(col1[iv]);
                Color c11 = VColor(col1[iv1]);
                Color c01 = VColor(col0[iv1]);
                Vector3 h00 = VVec3(out0[iv]);
                Vector3 h10 = VVec3(out1[iv]);
                Vector3 h11 = VVec3(out1[iv1]);
                Vector3 h01 = VVec3(out0[iv1]);
                Vector3 q_hint = ((((h00 + h10) + h11) + h01));
                if ((q_hint.LengthSquared() < 1e-8f))
                {
                    q_hint = Vector3.Back;
                }
                else
                {
                    q_hint = q_hint.Normalized();
                }
                Vector2 x00 = new Vector2(mat_id, (has_phases ? VFloat(ph0[iv]) : 0.0f));
                Vector2 x10 = new Vector2(mat_id, (has_phases ? VFloat(ph1[iv]) : 0.0f));
                Vector2 x11 = new Vector2(mat_id, (has_phases ? VFloat(ph1[iv1]) : 0.0f));
                Vector2 x01 = new Vector2(mat_id, (has_phases ? VFloat(ph0[iv1]) : 0.0f));
                _add_smooth_tri_outward(st, p00, p10, p11, n00, n10, n11, uv00, uv10, uv11, c00, c10, c11, q_hint, use_uv2, x00, x10, x11);
                _add_smooth_tri_outward(st, p00, p11, p01, n00, n11, n01, uv00, uv11, uv01, c00, c11, c01, q_hint, use_uv2, x00, x11, x01);
            }
        }
    }

    public static float _ogive_half_width_at_y(float y, float half_span = 3.55f, float spring_y = 4.60f, float apex_y = 11.45f, float y_root = -0.55f, float flare_amt = 0.56f)
    {
        if ((y <= spring_y))
        {
            float root_t = clampf((1.0f - (((y - y_root)) / maxf((spring_y - y_root), 0.01f))), 0.0f, 1.0f);
            return (half_span + (flare_amt * pow(root_t, 2.15f)));
        }
        if ((y >= apex_y))
        {
            return 0.0f;
        }
        float h_arch = (apex_y - spring_y);
        float c_off = ((((h_arch * h_arch) - (half_span * half_span))) / maxf((2.0f * half_span), 0.01f));
        float r_arch = (half_span + c_off);
        float dy = (y - spring_y);
        float rad_sq = maxf(((r_arch * r_arch) - (dy * dy)), 0.0f);
        return maxf((sqrt(rad_sq) - c_off), 0.0f);
    }

    public static GDict _ogive_arch_frame(float t, float half_span = 3.55f, float spring_y = 4.60f, float apex_y = 11.45f, float y_root = -0.55f, float flare_amt = 0.56f)
    {
        bool is_right = (t > 0.5f);
        float u = (is_right ? (((1.0f - t)) * 2.0f) : ((t * 2.0f)));
        float side_s = (is_right ? 1.0f : -1.0f);
        float spring_frac = 0.40f;
        Vector2 pos_2d = Vector2.Zero;
        Vector2 out_2d = Vector2.Zero;
        if ((u <= spring_frac))
        {
            float f = (u / spring_frac);
            float y = lerpf(y_root, spring_y, f);
            float root_t = (1.0f - f);
            float hw = (half_span + (flare_amt * pow(root_t, 2.15f)));
            float dhw_dy = (((-flare_amt * 2.15f) * pow(maxf(root_t, 0.0f), 1.15f)) / maxf((spring_y - y_root), 0.01f));
            pos_2d = new Vector2((side_s * hw), y);
            out_2d = new Vector2(side_s, -dhw_dy).Normalized();
        }
        else
        {
            float fa = (((u - spring_frac)) / ((1.0f - spring_frac)));
            float h_arch = (apex_y - spring_y);
            float c_off = ((((h_arch * h_arch) - (half_span * half_span))) / maxf((2.0f * half_span), 0.01f));
            float r_arch = (half_span + c_off);
            float alpha_top = acos(clampf((c_off / r_arch), -1.0f, 1.0f));
            float alpha = (fa * alpha_top);
            float hw = (-c_off + (r_arch * cos(alpha)));
            float y = (spring_y + (r_arch * sin(alpha)));
            pos_2d = new Vector2((side_s * maxf(hw, 0.0f)), y);
            out_2d = new Vector2((side_s * cos(alpha)), sin(alpha)).Normalized();
            float apex_blend = smoothstep(0.88f, 1.0f, fa);
            out_2d = out_2d.Lerp(new Vector2(0.0f, 1.0f), (apex_blend * 0.86f)).Normalized();
        }
        return new GDict { { "pos", pos_2d }, { "out", out_2d } };
    }

    public static void _sculpt_lofted_tube(SurfaceTool st, List<Vector3> spine_pts, List<float> radii_a, List<float> radii_b, int sides, float mat_id, float phase = 0.0f, float ao_start = 0.84f, float ao_end = 0.96f, float bevel = 0.82f, float accent = 0.25f, float flute_amp = 0.0f, float flute_freq = 5.0f, float twist_rad = 0.0f, bool use_uv2 = true, float rock_wet = 0.30f, float rock_curv = 0.65f)
    {
        int n_spine = spine_pts.Count;
        if (((n_spine < 2) || (sides < 4)))
        {
            return;
        }
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phases = new GArray();
        Vector3 prev_nrm = Vector3.Zero;
        for (int si = 0; si < n_spine; si++)
        {
            float f = ((float)(si) / (float)((n_spine - 1)));
            Vector3 p_cur = spine_pts[si];
            Vector3 tang = default;
            if ((si == 0))
            {
                tang = ((spine_pts[1] - spine_pts[0])).Normalized();
            }
            else if ((si == (n_spine - 1)))
            {
                tang = ((spine_pts[(n_spine - 1)] - spine_pts[(n_spine - 2)])).Normalized();
            }
            else
            {
                tang = ((spine_pts[(si + 1)] - spine_pts[(si - 1)])).Normalized();
            }
            if ((tang.LengthSquared() < 1e-6f))
            {
                tang = Vector3.Up;
            }
            Vector3 frame_n = default;
            if ((si == 0))
            {
                Vector3 @ref = ((absf(tang.Dot(Vector3.Back)) < 0.90f) ? Vector3.Back : Vector3.Right);
                frame_n = ((@ref - (tang * @ref.Dot(tang)))).Normalized();
            }
            else
            {
                frame_n = (prev_nrm - (tang * prev_nrm.Dot(tang)));
                if ((frame_n.LengthSquared() < 1e-6f))
                {
                    Vector3 ref2 = ((absf(tang.Dot(Vector3.Right)) < 0.90f) ? Vector3.Right : Vector3.Up);
                    frame_n = ((ref2 - (tang * ref2.Dot(tang)))).Normalized();
                }
                else
                {
                    frame_n = frame_n.Normalized();
                }
            }
            prev_nrm = frame_n;
            Vector3 frame_b = tang.Cross(frame_n).Normalized();
            float ra = radii_a[mini(si, (radii_a.Count - 1))];
            float rb = radii_b[mini(si, (radii_b.Count - 1))];
            float ao_cur = lerpf(ao_start, ao_end, f);
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int vi = 0; vi < sides; vi++)
            {
                float vf = ((float)(vi) / (float)(sides));
                float ang = ((vf * TAU) + (f * twist_rad));
                float flute = (1.0f + (flute_amp * cos(((vf * TAU) * flute_freq))));
                float ca = cos(ang);
                float sa = sin(ang);
                Vector3 out_dir = (((frame_n * ((ca * maxf(rb, 0.004f)))) + (frame_b * ((sa * maxf(ra, 0.004f)))))).Normalized();
                Vector3 offset = ((((frame_n * ((ca * ra))) + (frame_b * ((sa * rb))))) * flute);
                row_p.Add((p_cur + offset));
                row_uv.Add(new Vector2(vf, f));
                float back_ao = lerpf(0.72f, 1.0f, clampf((0.5f + (0.5f * out_dir.Z)), 0.0f, 1.0f));
                if (use_uv2)
                {
                    row_c.Add(new Color((ao_cur * back_ao), bevel, accent, 1.0f));
                }
                else
                {
                    float rock_back_ao = lerpf(0.88f, 1.0f, clampf((0.5f + (0.5f * out_dir.Z)), 0.0f, 1.0f));
                    float curv_v = clampf((rock_curv + ((flute_amp * cos(((vf * TAU) * flute_freq))) * 0.6f)), 0.22f, 0.92f);
                    row_c.Add(new Color((ao_cur * rock_back_ao), 0.0f, rock_wet, curv_v));
                }
                row_o.Add(out_dir);
                row_ph.Add((phase + (f * 0.35f)));
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phases.Add(Variant.From(row_ph.ToArray()));
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, false, true, use_uv2, mat_id, grid_phases);
    }

    public static void _sculpt_smooth_torus_arc(SurfaceTool st, Vector3 center, float r_in, float r_out, float depth, int segs, int prof_segs, float mat_id, float phase = 0.0f, float ao = 0.94f, float bevel = 0.88f, float accent = 0.32f, float arc_start = 0.0f, float arc_span = TAU)
    {
        bool closed = (absf((arc_span - TAU)) < 1e-3f);
        float r_mid = (((r_in + r_out)) * 0.5f);
        float r_tube = maxf((((r_out - r_in)) * 0.5f), 0.008f);
        float z_tube = maxf((depth * 0.5f), 0.008f);
        int u_count = (closed ? segs : ((segs + 1)));
        int v_count = maxi(prof_segs, 6);
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phases = new GArray();
        for (int iu = 0; iu < u_count; iu++)
        {
            float uf = ((float)(iu) / (float)(segs));
            float ang = (arc_start + (uf * arc_span));
            Vector3 rad_dir = new Vector3(cos(ang), sin(ang), 0.0f);
            Vector3 ring_c = (center + (rad_dir * r_mid));
            float pinch_end = 1.0f;
            if (!(closed))
            {
                pinch_end = clampf((sin((uf * PI)) * 2.6f), 0.14f, 1.0f);
            }
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int iv = 0; iv < v_count; iv++)
            {
                float vf = ((float)(iv) / (float)(v_count));
                float pa = (vf * TAU);
                float cp = cos(pa);
                float sp = sin(pa);
                float sx = (signf(cp) * pow(absf(cp), 0.82f));
                float sz = (signf(sp) * pow(absf(sp), 0.82f));
                Vector3 p = ((ring_c + (rad_dir * (((sx * r_tube) * pinch_end)))) + new Vector3(0.0f, 0.0f, ((sz * z_tube) * pinch_end)));
                Vector3 out_v = (((rad_dir * ((cp / maxf(r_tube, 0.005f)))) + new Vector3(0.0f, 0.0f, (sp / maxf(z_tube, 0.005f))))).Normalized();
                float shade_ao = (ao * lerpf(0.76f, 1.0f, clampf((0.5f + (0.5f * sz)), 0.0f, 1.0f)));
                row_p.Add(p);
                row_uv.Add(new Vector2(vf, uf));
                row_c.Add(new Color(shade_ao, (bevel * ((0.65f + (0.35f * absf(cp))))), accent, 1.0f));
                row_o.Add(out_v);
                row_ph.Add((phase + (uf * 0.25f)));
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phases.Add(Variant.From(row_ph.ToArray()));
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, closed, true, true, mat_id, grid_phases);
    }

    public static GDict _sample_door_wall_z_and_nrm(CaveSDF sdf, Transform3D door_xf, Basis inv_basis_door, float px, float py, float z_aim = 0.6f)
    {
        float py_wall = maxf(py, 0.75f);
        Vector3 p_air = new Vector3(clampf((px * 0.14f), -2.5f, 2.5f), clampf(((py_wall * 0.44f) + 3.0f), 2.8f, 10.6f), 14.2f);
        Vector3 p_mid = new Vector3(px, py_wall, z_aim);
        Vector3 p_deep = (p_air + (((p_mid - p_air)) * 2.30f));
        int step_n = 20;
        Vector3 prev_p = p_air;
        Vector3 lp0 = CaveLayout.to_local((door_xf * prev_p));
        float prev_d = sdf.eval_sdf_full(lp0.X, lp0.Y, lp0.Z, GEOFENCE_OVERWORLD_H);
        Vector3 hit_p = (p_mid + new Vector3(0.0f, 0.0f, -2.5f));
        bool found = false;
        for (int si = 1; si < (step_n + 1); si++)
        {
            Vector3 cur_p = p_air.Lerp(p_deep, ((float)(si) / (float)(step_n)));
            Vector3 lp = CaveLayout.to_local((door_xf * cur_p));
            float cur_d = sdf.eval_sdf_full(lp.X, lp.Y, lp.Z, GEOFENCE_OVERWORLD_H);
            if (((prev_d < 0.0f) && (cur_d >= 0.0f)))
            {
                Vector3 lo_air = prev_p;
                Vector3 hi_rock = cur_p;
                for (int _bs = 0; _bs < 6; _bs++)
                {
                    Vector3 mid_p = (0.5f * ((lo_air + hi_rock)));
                    Vector3 lpm = CaveLayout.to_local((door_xf * mid_p));
                    if ((sdf.eval_sdf_full(lpm.X, lpm.Y, lpm.Z, GEOFENCE_OVERWORLD_H) >= 0.0f))
                    {
                        hi_rock = mid_p;
                    }
                    else
                    {
                        lo_air = mid_p;
                    }
                }
                hit_p = (0.5f * ((lo_air + hi_rock)));
                found = true;
                break;
            }
            prev_p = cur_p;
            prev_d = cur_d;
        }
        if (!(found))
        {
            hit_p = ((prev_d >= 0.0f) ? p_air : p_deep);
        }
        Vector3 w_hit = (door_xf * hit_p);
        Vector3 l_hit = CaveLayout.to_local(w_hit);
        float eps_f = 0.66f;
        float gu_f = (sdf.eval_sdf_full((l_hit.X + eps_f), l_hit.Y, l_hit.Z, GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full((l_hit.X - eps_f), l_hit.Y, l_hit.Z, GEOFENCE_OVERWORLD_H));
        float gy_f = (sdf.eval_sdf_full(l_hit.X, (l_hit.Y + eps_f), l_hit.Z, GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full(l_hit.X, (l_hit.Y - eps_f), l_hit.Z, GEOFENCE_OVERWORLD_H));
        float gs_f = (sdf.eval_sdf_full(l_hit.X, l_hit.Y, (l_hit.Z + eps_f), GEOFENCE_OVERWORLD_H) - sdf.eval_sdf_full(l_hit.X, l_hit.Y, (l_hit.Z - eps_f), GEOFENCE_OVERWORLD_H));
        Vector3 grad_f = new Vector3(gu_f, gy_f, gs_f);
        float grad_len = maxf((grad_f.Length() / ((2.0f * eps_f))), 0.35f);
        Vector3 nrm_f = ((grad_f.LengthSquared() > 1e-6f) ? (-grad_f).Normalized() : new Vector3(0.0f, 0.0f, 1.0f));
        float eps_s = 0.80f;
        float gu_s = (sdf.eval_cave_void_smooth((l_hit.X + eps_s), l_hit.Y, l_hit.Z) - sdf.eval_cave_void_smooth((l_hit.X - eps_s), l_hit.Y, l_hit.Z));
        float gy_s = (sdf.eval_cave_void_smooth(l_hit.X, (l_hit.Y + eps_s), l_hit.Z) - sdf.eval_cave_void_smooth(l_hit.X, (l_hit.Y - eps_s), l_hit.Z));
        float gs_s = (sdf.eval_cave_void_smooth(l_hit.X, l_hit.Y, (l_hit.Z + eps_s)) - sdf.eval_cave_void_smooth(l_hit.X, l_hit.Y, (l_hit.Z - eps_s)));
        Vector3 grad_s = new Vector3(gu_s, gy_s, gs_s);
        Vector3 nrm_s = ((grad_s.LengthSquared() > 1e-6f) ? (-grad_s).Normalized() : nrm_f);
        Vector3 l_nrm = (((nrm_f * 0.68f) + (nrm_s * 0.32f))).Normalized();
        if ((l_nrm.Dot(nrm_s) < 0.40f))
        {
            l_nrm = (((l_nrm * 0.40f) + (nrm_s * 0.60f))).Normalized();
        }
        Vector3 w_nrm = new Vector3(((CaveLayout.RIGHT_XZ.X * l_nrm.X) + (CaveLayout.FWD_XZ.X * l_nrm.Z)), l_nrm.Y, ((CaveLayout.RIGHT_XZ.Y * l_nrm.X) + (CaveLayout.FWD_XZ.Y * l_nrm.Z))).Normalized();
        Vector3 d_nrm = ((inv_basis_door * w_nrm)).Normalized();
        Vector3 ref_up = ((absf(l_nrm.Y) < 0.85f) ? Vector3.Up : Vector3.Right);
        Vector3 t1 = ref_up.Cross(l_nrm).Normalized();
        Vector3 t2 = l_nrm.Cross(t1).Normalized();
        float h_vox = 0.55f;
        Vector3 p1 = (l_hit + (t1 * h_vox));
        Vector3 p2 = (l_hit - (t1 * h_vox));
        Vector3 p3 = (l_hit + (t2 * h_vox));
        Vector3 p4 = (l_hit - (t2 * h_vox));
        float f_sum = ((((sdf.eval_sdf_full(p1.X, p1.Y, p1.Z, GEOFENCE_OVERWORLD_H) + sdf.eval_sdf_full(p2.X, p2.Y, p2.Z, GEOFENCE_OVERWORLD_H)) + sdf.eval_sdf_full(p3.X, p3.Y, p3.Z, GEOFENCE_OVERWORLD_H)) + sdf.eval_sdf_full(p4.X, p4.Y, p4.Z, GEOFENCE_OVERWORLD_H)));
        float avg_delta = ((0.25f * f_sum) / grad_len);
        float relax_shift = clampf((avg_delta * 0.40f), -0.15f, 0.18f);
        Vector3 p_relaxed = (hit_p + (d_nrm * relax_shift));
        float sdf_curv = clampf((0.5f - (avg_delta * 0.62f)), 0.18f, 0.84f);
        GArray ao_dists = new GArray { 0.65f, 1.45f, 2.80f, 4.80f };
        float occ = 0.0f;
        float w_sum = 0.0f;
        for (int ai = 0; ai < 4; ai++)
        {
            float ds = VFloat(ao_dists[ai]);
            Vector3 sp = (l_hit + (l_nrm * ds));
            float clr = maxf(-sdf.eval_cave_void_smooth(sp.X, sp.Y, sp.Z), 0.0f);
            float wt = (1.0f / (float)((ai + 1)));
            occ += (clampf((clr / ds), 0.0f, 1.0f) * wt);
            w_sum += wt;
        }
        float sdf_ao = clampf((occ / maxf(w_sum, 0.01f)), 0.12f, 1.0f);
        return new GDict { { "pos", p_relaxed }, { "nrm", d_nrm }, { "ao", sdf_ao }, { "curv", sdf_curv } };
    }

    public static ArrayMesh _build_door_wall_integration_mesh(Transform3D door_xf, GArray debug_grid = null, bool use_cache = false)
    {
        debug_grid ??= new GArray();
        if (use_cache)
        {
            if ((_cached_door_wall_mesh != null))
            {
                Vector3 cached_o = VVec3(_cached_door_wall_mesh.GetMeta("door_origin", Vector3.Inf));
                if ((cached_o.DistanceTo(door_xf.Origin) < 0.01f))
                {
                    return _cached_door_wall_mesh;
                }
            }
            if (ResourceLoader.Exists(DOOR_WALL_MESH_PATH))
            {
                ArrayMesh loaded = (GD.Load(DOOR_WALL_MESH_PATH) as ArrayMesh);
                if (((loaded != null) && (VFloat(CallMethod(loaded.GetMeta("door_origin", Vector3.Inf).AsGodotObject(), "distance_to", door_xf.Origin)) < 0.01f)))
                {
                    _cached_door_wall_mesh = loaded;
                    return loaded;
                }
            }
        }
        SurfaceTool st_wall = new SurfaceTool();
        st_wall.Begin(Mesh.PrimitiveType.Triangles);
        CaveSDF sdf = get_sdf();
        Basis inv_basis_door = door_xf.Basis.Inverse();
        int u_steps = 92;
        int v_steps = 24;
        GArray wall_pts = new GArray();
        GArray wall_uvs = new GArray();
        GArray wall_cols = new GArray();
        GArray wall_outs = new GArray();
        GArray sdf_nrms_grid = new GArray();
        GArray sdf_curv_grid = new GArray();
        GArray blend_grid = new GArray();
        for (int iu = 0; iu < (u_steps + 1); iu++)
        {
            float u = ((float)(iu) / (float)(u_steps));
            GDict frame = _round_arch_frame(u, 3.55f, 6.20f, -1.05f);
            Vector2 base_xy = VVec2(frame["pos"]);
            Vector2 out_xy = VVec2(frame["out"]);
            float crown_w = exp(-pow((((u - 0.5f)) / 0.18f), 2.0f));
            float floor_skirt_w = pow(clampf((1.0f - (minf(u, (1.0f - u)) / 0.17f)), 0.0f, 1.0f), 1.45f);
            float rim_undul = (((1.0f + (0.09f * sin(((u * 13.0f) + 0.5f)))) + (0.06f * cos(((u * 23.0f) - 1.4f)))) + (0.04f * sin(((u * 37.0f) + 2.2f))));
            float inner_clasp_wave = (((0.12f * sin(((u * 19.0f) + 0.8f))) + (0.08f * cos(((u * 33.0f) - 0.5f)))) + (0.05f * sin(((u * 53.0f) + 1.7f))));
            float r_clasping = (0.92f + inner_clasp_wave);
            float r_far = (((lerpf(11.65f, 7.65f, crown_w) + (0.72f * floor_skirt_w))) * rim_undul);
            float y_rad_scale = lerpf(0.86f, 1.0f, crown_w);
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<Vector3> row_sn = new List<Vector3>();
            List<float> row_sc = new List<float>();
            List<float> row_bw = new List<float>();
            for (int iv = 0; iv < (v_steps + 1); iv++)
            {
                float v = ((float)(iv) / (float)(v_steps));
                float cliff_bell = (smoothstep(0.02f, 0.16f, v) * ((1.0f - smoothstep(0.46f, 0.76f, v))));
                float socket_fade = (1.0f - smoothstep(0.48f, 0.76f, v));
                float crag_a = ((((sin((((u * 23.0f) + (v * 4.2f)) + 0.7f)) * 0.14f) + (cos((((u * 39.0f) - (v * 6.5f)) + 1.9f)) * 0.08f))) * socket_fade);
                float crag_b = ((((sin((((u * 13.0f) - (v * 3.5f)) + 2.3f)) * 0.14f) + (cos((((u * 19.0f) + (v * 5.2f)) - 0.8f)) * 0.08f))) * socket_fade);
                float strata_ledge = ((sin(((((base_xy.Y + (v * 2.8f))) * 1.65f) + (crag_a * 1.5f))) * 0.11f) * socket_fade);
                float root_buttress = (((((exp(-pow((((u - 0.08f)) / 0.055f), 2.0f)) * 0.58f) + (exp(-pow((((u - 0.92f)) / 0.058f), 2.0f)) * 0.55f)) + (exp(-pow((((u - 0.17f)) / 0.050f), 2.0f)) * 0.44f)) + (exp(-pow((((u - 0.82f)) / 0.052f), 2.0f)) * 0.42f)));
                float haunch_spur = (((exp(-pow((((u - 0.29f)) / 0.055f), 2.0f)) * 0.36f) + (exp(-pow((((u - 0.72f)) / 0.058f), 2.0f)) * 0.38f)));
                float brow_drapery = (crown_w * ((0.36f + (0.24f * pow((0.5f + (0.5f * cos((((u - 0.5f)) * 68.0f)))), 1.6f)))));
                float buttress_lobe = ((((root_buttress + haunch_spur) + brow_drapery)) * socket_fade);
                float radial_dist = lerpf(r_clasping, r_far, pow(v, 0.94f));
                float px_aim = ((base_xy.X + (out_xy.X * radial_dist)) + (crag_a * ((0.10f + (0.18f * v)))));
                float py_aim = ((base_xy.Y + ((out_xy.Y * radial_dist) * y_rad_scale)) + ((crag_b * 0.10f) * v));
                py_aim -= (floor_skirt_w * ((0.46f + (1.35f * v))));
                float start_tuck = (((1.0f - smoothstep(0.0f, 0.18f, v))) * 0.42f);
                float z_arch_0 = ((0.92f - start_tuck) + ((floor_skirt_w * ((1.0f - v))) * 0.18f));
                Vector3 p_arch_0 = new Vector3((base_xy.X + (out_xy.X * r_clasping)), (base_xy.Y + ((out_xy.Y * r_clasping) * y_rad_scale)), z_arch_0);
                GDict wall_sample = _sample_door_wall_z_and_nrm(sdf, door_xf, inv_basis_door, px_aim, py_aim, z_arch_0);
                Vector3 p_cave = VVec3(wall_sample["pos"]);
                Vector3 nrm_cave = VVec3(wall_sample["nrm"]);
                float ao_cave = VFloat(wall_sample["ao"]);
                float curv_cave = VFloat(wall_sample["curv"]);
                float outer_w = smoothstep(0.04f, 0.42f, v);
                Vector3 p_pos = p_arch_0.Lerp(p_cave, outer_w);
                Vector3 lp_m = CaveLayout.to_local((door_xf * p_pos));
                float n_mac = sdf._noise_macro.GetNoise3D((lp_m.X * 1.1f), (lp_m.Y * 1.35f), (lp_m.Z * 1.1f));
                float n_frac = sdf._noise_fracture.GetNoise3D((lp_m.X * 0.9f), (lp_m.Y * 1.15f), (lp_m.Z * 0.9f));
                float strata_3d = (sin(((((lp_m.Y * 0.85f) + (n_mac * 2.2f)) + (lp_m.X * 0.10f)) - (lp_m.Z * 0.08f))) * 0.12f);
                float karst_disp = (((((n_mac * 0.52f) + (((n_frac - 0.5f)) * 0.30f)) + (strata_3d * 0.7f))) * cliff_bell);
                float buttress_disp = ((((0.16f * buttress_lobe) + (strata_ledge * 0.30f))) * cliff_bell);
                float proud_h = ((lerpf(0.06f, 0.22f, smoothstep(0.0f, 0.22f, v)) * ((1.0f - smoothstep(0.30f, 0.86f, v)))) + (0.07f * smoothstep(0.22f, 0.84f, v)));
                float tuck_start = ((0.80f + (0.03f * sin(((u * 27.0f) + 1.1f)))) + (0.02f * cos(((u * 41.0f) - 0.7f))));
                float feather_tuck = (smoothstep(tuck_start, 1.0f, v) * 0.16f);
                Vector3 cliff_nrm_dir = new Vector3((-out_xy.X * 0.22f), ((-out_xy.Y * 0.26f) * crown_w), 0.96f).Normalized().Lerp(nrm_cave, smoothstep(0.25f, 0.70f, v)).Normalized();
                p_pos += (cliff_nrm_dir * ((((karst_disp + buttress_disp) + proud_h) - feather_tuck)));
                float dx_torch = (absf(p_pos.X) - 6.05f);
                float dy_torch = (((p_pos.Y - 2.35f)) / 2.85f);
                float torch_niche = ((exp(((-((dx_torch * dx_torch)) / 2.8f) - (dy_torch * dy_torch))) * smoothstep(0.04f, 0.14f, v)) * ((1.0f - smoothstep(0.34f, 0.54f, v))));
                p_pos.Z -= (torch_niche * 0.24f);
                if (((py_aim < -0.10f) || (floor_skirt_w > 0.12f)))
                {
                    Vector3 wp_f = (door_xf * new Vector3(p_pos.X, 1.5f, maxf(p_pos.Z, 0.2f)));
                    float floor_w_y = sample_sdf_floor_below(wp_f.X, wp_f.Z, (wp_f.Y + 2.5f), GEOFENCE_OVERWORLD_H).W;
                    float floor_local_y = (floor_w_y - door_xf.Origin.Y);
                    if ((py_aim < -0.10f))
                    {
                        p_pos.Y = minf(p_pos.Y, ((floor_local_y - 0.28f) - (0.48f * v)));
                    }
                }
                Vector3 wp_v = (door_xf * p_pos);
                row_p.Add(p_pos);
                row_uv.Add(new Vector2((wp_v.X * 0.12f), (wp_v.Z * 0.12f)));
                float outer_match = smoothstep(0.46f, 0.76f, v);
                Vector3 l_pos = CaveLayout.to_local(wp_v);
                Vector3 w_cliff_n = ((door_xf.Basis * cliff_nrm_dir)).Normalized();
                Vector3 l_cliff_n = new Vector3(((w_cliff_n.X * CaveLayout.RIGHT_XZ.X) + (w_cliff_n.Z * CaveLayout.RIGHT_XZ.Y)), w_cliff_n.Y, ((w_cliff_n.X * CaveLayout.FWD_XZ.X) + (w_cliff_n.Z * CaveLayout.FWD_XZ.Y))).Normalized();
                float ao_pos_occ = 0.0f;
                float ao_pos_w = 0.0f;
                GArray ao_steps_c = new GArray { 0.65f, 1.45f, 2.80f, 4.80f };
                for (int ai = 0; ai < 4; ai++)
                {
                    float ds_c = VFloat(ao_steps_c[ai]);
                    Vector3 sp_c = (l_pos + (l_cliff_n * ds_c));
                    float clr_c = maxf(-sdf.eval_cave_void_smooth(sp_c.X, sp_c.Y, sp_c.Z), 0.0f);
                    float wt_c = (1.0f / (float)((ai + 1)));
                    ao_pos_occ += (clampf((clr_c / ds_c), 0.0f, 1.0f) * wt_c);
                    ao_pos_w += wt_c;
                }
                float ao_cliff = clampf((ao_pos_occ / maxf(ao_pos_w, 0.01f)), 0.56f, 0.94f);
                float socket_crevice_ao = lerpf(0.74f, 0.92f, smoothstep(0.0f, 0.30f, v));
                float karst_pocket_ao = clampf(((0.84f + (karst_disp * 0.28f)) + (strata_3d * 0.32f)), 0.62f, 1.04f);
                float collar_ao = clampf((((ao_cliff * socket_crevice_ao) * karst_pocket_ao) * ((1.0f - (torch_niche * 0.14f)))), 0.44f, 0.90f);
                float ao_val = lerpf(collar_ao, ao_cave, outer_match);
                float wet_val = clampf(((0.02f * ((1.0f - clampf((p_pos.Y / 4.5f), 0.0f, 1.0f)))) * ((1.0f - outer_match))), 0.0f, 0.03f);
                row_c.Add(new Color(ao_val, 0.0f, wet_val, curv_cave));
                row_o.Add(cliff_nrm_dir);
                row_sn.Add(nrm_cave);
                row_sc.Add(curv_cave);
                row_bw.Add(outer_match);
            }
            wall_pts.Add(Variant.From(row_p.ToArray()));
            wall_uvs.Add(Variant.From(row_uv.ToArray()));
            wall_cols.Add(Variant.From(row_c.ToArray()));
            wall_outs.Add(Variant.From(row_o.ToArray()));
            sdf_nrms_grid.Add(Variant.From(row_sn.ToArray()));
            sdf_curv_grid.Add(Variant.From(row_sc.ToArray()));
            blend_grid.Add(Variant.From(row_bw.ToArray()));
        }
        GArray explicit_nrms = new GArray();
        int nu_w = wall_pts.Count;
        int nv_w = (VArr(wall_pts[0])).Count;
        for (int iu = 0; iu < nu_w; iu++)
        {
            List<Vector3> nrow_e = new List<Vector3>();
            int iu_prev = maxi((iu - 1), 0);
            int iu_next = mini((iu + 1), (nu_w - 1));
            GArray r_cur = VArr(wall_pts[iu]);
            GArray r_prev = VArr(wall_pts[iu_prev]);
            GArray r_next = VArr(wall_pts[iu_next]);
            GArray c_row = VArr(wall_cols[iu]);
            GArray o_row = VArr(wall_outs[iu]);
            GArray sn_row = VArr(sdf_nrms_grid[iu]);
            GArray sc_row = VArr(sdf_curv_grid[iu]);
            GArray bw_row = VArr(blend_grid[iu]);
            for (int iv = 0; iv < nv_w; iv++)
            {
                int iv_prev = maxi((iv - 1), 0);
                int iv_next = mini((iv + 1), (nv_w - 1));
                Vector3 p_cur = VVec3(r_cur[iv]);
                Vector3 p_u0 = VVec3(r_prev[iv]);
                Vector3 p_u1 = VVec3(r_next[iv]);
                Vector3 p_v0 = VVec3(r_cur[iv_prev]);
                Vector3 p_v1 = VVec3(r_cur[iv_next]);
                Vector3 tu = (p_u1 - p_u0);
                Vector3 tv = (p_v1 - p_v0);
                Vector3 hint_v = VVec3(o_row[iv]);
                Vector3 geo_n = tv.Cross(tu);
                if ((geo_n.LengthSquared() < 1e-9f))
                {
                    geo_n = hint_v;
                }
                else
                {
                    geo_n = geo_n.Normalized();
                    if ((geo_n.Dot(hint_v) < 0.0f))
                    {
                        geo_n = -geo_n;
                    }
                }
                float lip_guard = (0.34f * ((1.0f - smoothstep(0.02f, 0.16f, ((float)(iv) / (float)(maxi((nv_w - 1), 1)))))));
                Vector3 cliff_n = (((hint_v * lip_guard) + (geo_n * ((1.0f - lip_guard))))).Normalized();
                Vector3 sdf_n = VVec3(sn_row[iv]);
                float bw = VFloat(bw_row[iv]);
                Vector3 final_n = cliff_n.Lerp(sdf_n, bw).Normalized();
                nrow_e.Add(final_n);
                float span_u = maxf((0.5f * tu.Length()), 0.20f);
                float span_v = maxf((0.5f * tv.Length()), 0.20f);
                float lap_u = (((p_cur - (0.5f * ((p_u0 + p_u1))))).Dot(final_n) * clampf(pow((0.55f / span_u), 1.5f), 0.5f, 2.2f));
                float lap_v = (((p_cur - (0.5f * ((p_v0 + p_v1))))).Dot(final_n) * clampf(pow((0.55f / span_v), 1.5f), 0.5f, 2.2f));
                float curv_mesh = clampf((0.5f + ((0.5f * ((lap_u + lap_v))) * 0.65f)), 0.20f, 0.82f);
                float curv_sdf = VFloat(sc_row[iv]);
                Color col_prev = VColor(c_row[iv]);
                c_row[iv] = new Color(col_prev.R, col_prev.G, col_prev.B, lerpf(curv_mesh, curv_sdf, bw));
            }
            explicit_nrms.Add(Variant.From(nrow_e.ToArray()));
        }
        _emit_smooth_grid(st_wall, wall_pts, wall_uvs, wall_cols, wall_outs, false, false, false, 0.0f, new GArray(), explicit_nrms);
        if ((debug_grid != null))
        {
            debug_grid.Add(wall_pts);
        }
        st_wall.GenerateTangents();
        ArrayMesh built_mesh = st_wall.Commit();
        if ((built_mesh != null))
        {
            built_mesh.SetMeta("door_origin", door_xf.Origin);
            if (use_cache)
            {
                _cached_door_wall_mesh = built_mesh;
                _save_cached_res(built_mesh, DOOR_WALL_MESH_PATH);
            }
        }
        return built_mesh;
    }

    public static float[] _build_periodic_lattice(int res, int seed_val)
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(seed_val);
        var arr = new List<float>();
        ResizeList(arr, (res * res));
        for (int i = 0; i < (res * res); i++)
        {
            arr[i] = rng.Randf();
        }
        return arr.ToArray();
    }

    public static float _sample_periodic_noise(float u, float v, float[] grid, int res)
    {
        float gx = (fposmod(u, 1.0f) * (float)(res));
        float gy = (fposmod(v, 1.0f) * (float)(res));
        int x0 = (VInt(floorf(gx)) % res);
        int y0 = (VInt(floorf(gy)) % res);
        int x1 = (((x0 + 1)) % res);
        int y1 = (((y0 + 1)) % res);
        float fx = (gx - VFloat(floorf(gx)));
        float fy = (gy - VFloat(floorf(gy)));
        float sx = ((fx * fx) * ((3.0f - (2.0f * fx))));
        float sy = ((fy * fy) * ((3.0f - (2.0f * fy))));
        float a = grid[((y0 * res) + x0)];
        float b = grid[((y0 * res) + x1)];
        float c = grid[((y1 * res) + x0)];
        float d = grid[((y1 * res) + x1)];
        return lerpf(lerpf(a, b, sx), lerpf(c, d, sx), sy);
    }

    public static float _sample_periodic_fbm(float u, float v, float[] g0, int r0, float[] g1, int r1, float[] g2, int r2)
    {
        float n0 = _sample_periodic_noise(u, v, g0, r0);
        float n1 = _sample_periodic_noise((u * 2.0f), (v * 2.0f), g1, r1);
        float n2 = _sample_periodic_noise((u * 4.0f), (v * 4.0f), g2, r2);
        return clampf((((n0 * 0.54f) + (n1 * 0.30f)) + (n2 * 0.16f)), 0.0f, 1.0f);
    }

    public static ImageTexture _get_fire_noise_tex()
    {
        if ((_fire_noise_tex != null))
        {
            return _fire_noise_tex;
        }
        if (ResourceLoader.Exists(FIRE_NOISE_TEX_PATH))
        {
            ImageTexture loaded = (GD.Load(FIRE_NOISE_TEX_PATH) as ImageTexture);
            if ((loaded != null))
            {
                _fire_noise_tex = loaded;
                return _fire_noise_tex;
            }
        }
        int size = 128;
        Image img = Image.Create(size, size, true, Image.Format.Rgba8);
        float[] g0 = _build_periodic_lattice(8, 7103);
        float[] g1 = _build_periodic_lattice(16, 7211);
        float[] g2 = _build_periodic_lattice(32, 7331);
        float[] g3 = _build_periodic_lattice(32, 7459);
        for (int y = 0; y < size; y++)
        {
            float v = ((float)(y) / (float)(size));
            for (int x = 0; x < size; x++)
            {
                float u = ((float)(x) / (float)(size));
                float r = _sample_periodic_fbm(u, v, g0, 8, g1, 16, g2, 32);
                float g = _sample_periodic_fbm((u + 0.37f), (v + 0.19f), g1, 16, g2, 32, g3, 32);
                float b = _sample_periodic_fbm(((u * 2.0f) + 0.11f), ((v * 2.0f) + 0.63f), g2, 32, g3, 32, g0, 8);
                float a = _sample_periodic_noise((u * 3.0f), (v * 3.0f), g3, 32);
                img.SetPixel(x, y, new Color(r, g, b, a));
            }
        }
        img.GenerateMipmaps();
        _fire_noise_tex = ImageTexture.CreateFromImage(img);
        _save_cached_res(_fire_noise_tex, FIRE_NOISE_TEX_PATH);
        return _fire_noise_tex;
    }

    public static ImageTexture _get_fire_flipbook_tex()
    {
        if ((_fire_flipbook_tex != null))
        {
            return _fire_flipbook_tex;
        }
        if (ResourceLoader.Exists(FIRE_FLIPBOOK_TEX_PATH))
        {
            ImageTexture loaded = (GD.Load(FIRE_FLIPBOOK_TEX_PATH) as ImageTexture);
            if ((loaded != null))
            {
                _fire_flipbook_tex = loaded;
                return _fire_flipbook_tex;
            }
        }
        int tile_sz = 64;
        int grid_n = 4;
        int total_sz = (tile_sz * grid_n);
        Image img = Image.Create(total_sz, total_sz, true, Image.Format.Rgba8);
        float[] g0 = _build_periodic_lattice(8, 9101);
        float[] g1 = _build_periodic_lattice(16, 9227);
        float[] g2 = _build_periodic_lattice(32, 9349);
        for (int fi = 0; fi < 16; fi++)
        {
            float phase = ((float)(fi) / 16.0f);
            int col_i = (fi % grid_n);
            int row_i = VInt(floorf(((float)(fi) / (float)(grid_n))));
            int ox = (col_i * tile_sz);
            int oy = (row_i * tile_sz);
            for (int ly = 0; ly < tile_sz; ly++)
            {
                float v = ((((float)(ly) + 0.5f)) / (float)(tile_sz));
                float up_t = (1.0f - v);
                float edge_v = (smoothstep(0.05f, 0.22f, v) * ((1.0f - smoothstep(0.80f, 0.95f, v))));
                for (int lx = 0; lx < tile_sz; lx++)
                {
                    float u = ((((float)(lx) + 0.5f)) / (float)(tile_sz));
                    float x_rel = (((u - 0.5f)) * 2.0f);
                    float edge_u = (smoothstep(0.06f, 0.20f, u) * ((1.0f - smoothstep(0.80f, 0.94f, u))));
                    float n_coarse = _sample_periodic_fbm(((u * 1.0f) + (0.15f * sin((phase * TAU)))), ((v * 1.0f) + phase), g0, 8, g1, 16, g2, 32);
                    float n_fine = _sample_periodic_fbm(((u * 2.0f) - (0.10f * cos((phase * TAU)))), ((v * 2.0f) + (phase * 2.0f)), g1, 16, g2, 32, g0, 8);
                    float width_prof = (lerpf(0.68f, 0.16f, pow(up_t, 0.72f)) * ((0.86f + (0.14f * sin(minf((up_t * 3.1f), (PI * 0.5f)))))));
                    float warp_x = ((((n_coarse - 0.5f)) * ((0.28f + (0.34f * up_t)))) + (((n_fine - 0.5f)) * 0.16f));
                    float dist_x = (absf((x_rel + warp_x)) / maxf(width_prof, 0.08f));
                    float rad_mask = (1.0f - smoothstep(0.18f, 0.96f, dist_x));
                    float top_erode = (1.0f - smoothstep(0.32f, 0.96f, (up_t + (((1.0f - n_fine)) * 0.36f))));
                    float body = (((rad_mask * edge_v) * edge_u) * top_erode);
                    float heat = clampf((body * ((0.58f + (0.82f * n_coarse)))), 0.0f, 1.0f);
                    float alpha = clampf(((smoothstep(0.06f, 0.65f, heat) * edge_v) * edge_u), 0.0f, 1.0f);
                    img.SetPixel((ox + lx), (oy + ly), new Color(heat, n_fine, body, alpha));
                }
            }
        }
        img.GenerateMipmaps();
        _fire_flipbook_tex = ImageTexture.CreateFromImage(img);
        _save_cached_res(_fire_flipbook_tex, FIRE_FLIPBOOK_TEX_PATH);
        return _fire_flipbook_tex;
    }

    public static ArrayMesh _build_crossed_flame_cards_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        GArray card_angles = new GArray { 0.0f, (PI / 3.0f), ((2.0f * PI) / 3.0f) };
        float width = 1.12f;
        float height = 1.78f;
        float y_base = -0.04f;
        int nx = 6;
        int ny = 8;
        float cup_depth = 0.085f;
        foreach (Variant _it14 in card_angles)
        {
            float ca = VFloat(_it14);
            Vector3 dir_x = new Vector3(cos(ca), 0.0f, sin(ca));
            Vector3 dir_n = new Vector3(-sin(ca), 0.0f, cos(ca));
            GArray grid = new GArray();
            GArray nrms = new GArray();
            GArray uvs = new GArray();
            for (int iy = 0; iy < (ny + 1); iy++)
            {
                float vf = ((float)(iy) / (float)(ny));
                float y = (y_base + (vf * height));
                List<Vector3> row_p = new List<Vector3>();
                List<Vector3> row_n = new List<Vector3>();
                List<Vector2> row_uv = new List<Vector2>();
                for (int ix = 0; ix < (nx + 1); ix++)
                {
                    float uf = ((float)(ix) / (float)(nx));
                    float x_off = (((uf - 0.5f)) * width);
                    float cup = ((sin((uf * PI)) * cup_depth) * ((1.0f - (0.35f * vf))));
                    float slope = (((cos((uf * PI)) * PI) * cup_depth) / maxf(width, 0.01f));
                    Vector3 p = (((dir_x * x_off) + (dir_n * cup)) + new Vector3(0.0f, y, 0.0f));
                    Vector3 nrm = ((dir_n - (dir_x * slope))).Normalized();
                    row_p.Add(p);
                    row_n.Add(nrm);
                    row_uv.Add(new Vector2(uf, vf));
                }
                grid.Add(Variant.From(row_p.ToArray()));
                nrms.Add(Variant.From(row_n.ToArray()));
                uvs.Add(Variant.From(row_uv.ToArray()));
            }
            for (int iy = 0; iy < ny; iy++)
            {
                GArray r0 = VArr(grid[iy]);
                GArray r1 = VArr(grid[(iy + 1)]);
                GArray n0 = VArr(nrms[iy]);
                GArray n1 = VArr(nrms[(iy + 1)]);
                GArray u0 = VArr(uvs[iy]);
                GArray u1 = VArr(uvs[(iy + 1)]);
                for (int ix = 0; ix < nx; ix++)
                {
                    st.SetNormal(VVec3(n0[ix]));
                    st.SetUV(VVec2(u0[ix]));
                    st.AddVertex(VVec3(r0[ix]));
                    st.SetNormal(VVec3(n0[(ix + 1)]));
                    st.SetUV(VVec2(u0[(ix + 1)]));
                    st.AddVertex(VVec3(r0[(ix + 1)]));
                    st.SetNormal(VVec3(n1[(ix + 1)]));
                    st.SetUV(VVec2(u1[(ix + 1)]));
                    st.AddVertex(VVec3(r1[(ix + 1)]));
                    st.SetNormal(VVec3(n0[ix]));
                    st.SetUV(VVec2(u0[ix]));
                    st.AddVertex(VVec3(r0[ix]));
                    st.SetNormal(VVec3(n1[(ix + 1)]));
                    st.SetUV(VVec2(u1[(ix + 1)]));
                    st.AddVertex(VVec3(r1[(ix + 1)]));
                    st.SetNormal(VVec3(n1[ix]));
                    st.SetUV(VVec2(u1[ix]));
                    st.AddVertex(VVec3(r1[ix]));
                }
            }
        }
        return st.Commit();
    }

    public static ArrayMesh _build_brazier_coal_bed_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 8;
        int segs = 18;
        float max_r = 0.62f;
        GArray pts = new GArray();
        GArray uvs = new GArray();
        GArray cols = new GArray();
        GArray outs = new GArray();
        for (int ri = 0; ri < (rings + 1); ri++)
        {
            float rf = maxf(((float)(ri) / (float)(rings)), 0.004f);
            List<Vector3> rp = new List<Vector3>();
            List<Vector2> ruv = new List<Vector2>();
            List<Color> rc = new List<Color>();
            List<Vector3> ro = new List<Vector3>();
            for (int si = 0; si < segs; si++)
            {
                float uf = ((float)(si) / (float)(segs));
                float ang = (uf * TAU);
                float rad = (max_r * rf);
                float lump = ((0.024f * sin(((ang * 5.0f) + (rf * 9.0f)))) + (0.016f * cos(((ang * 9.0f) - (rf * 13.0f)))));
                float dome_h = ((((1.0f - (rf * rf))) * 0.11f) + (lump * sin((rf * PI))));
                float px = (cos(ang) * rad);
                float pz = (sin(ang) * rad);
                rp.Add(new Vector3(px, dome_h, pz));
                ruv.Add(new Vector2((0.5f + ((0.5f * cos(ang)) * rf)), (0.5f + ((0.5f * sin(ang)) * rf))));
                float ao_v = lerpf(0.95f, 0.55f, pow(rf, 1.8f));
                rc.Add(new Color(ao_v, 1.0f, 1.0f, 1.0f));
                ro.Add(new Vector3((px * 0.55f), 1.0f, (pz * 0.55f)).Normalized());
            }
            pts.Add(Variant.From(rp.ToArray()));
            uvs.Add(Variant.From(ruv.ToArray()));
            cols.Add(Variant.From(rc.ToArray()));
            outs.Add(Variant.From(ro.ToArray()));
        }
        _emit_smooth_grid(st, pts, uvs, cols, outs, false, true, false, 0.0f);
        return st.Commit();
    }

    public void _attach_brazier_fire_vfx(Node3D torch_pivot, int ti, ArrayMesh coal_mesh, ArrayMesh cards_mesh, Shader coal_shader, Shader card_shader, Shader particle_shader, Shader smoke_shader, Shader ember_shader, Shader haze_shader, ImageTexture noise_tex, ImageTexture flipbook_tex, ImageTexture coal_tex)
    {
        float side_seed = ((float)(ti) * 1.37f);
        Aabb vfx_bounds = new Aabb(new Vector3(-1.8f, -0.5f, -1.8f), new Vector3(3.6f, 5.5f, 3.6f));
        ShaderMaterial coal_mat = new ShaderMaterial();
        coal_mat.Shader = coal_shader;
        coal_mat.SetShaderParameter("veil_tex", coal_tex);
        coal_mat.SetShaderParameter("torch_side_seed", side_seed);
        coal_mat.SetShaderParameter("awaken_amount", _door_awaken_val);
        _torch_flame_mats.Add(coal_mat);
        MeshInstance3D coal_mi = new MeshInstance3D();
        coal_mi.Name = "BrazierCoalBed";
        coal_mi.Mesh = coal_mesh;
        coal_mi.MaterialOverride = coal_mat;
        coal_mi.Position = new Vector3(0.0f, -0.02f, 0.0f);
        coal_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        torch_pivot.AddChild(coal_mi);
        ShaderMaterial haze_mat = new ShaderMaterial();
        haze_mat.Shader = haze_shader;
        haze_mat.RenderPriority = -1;
        haze_mat.SetShaderParameter("noise_tex", noise_tex);
        haze_mat.SetShaderParameter("torch_seed", side_seed);
        haze_mat.SetShaderParameter("awaken_amount", _door_awaken_val);
        _torch_haze_mats.Add(haze_mat);
        QuadMesh haze_quad = new QuadMesh();
        haze_quad.Size = new Vector2(1.38f, 1.92f);
        MeshInstance3D haze_mi = new MeshInstance3D();
        haze_mi.Name = "HeatHazeEnvelope";
        haze_mi.Mesh = haze_quad;
        haze_mi.MaterialOverride = haze_mat;
        haze_mi.Position = new Vector3(0.0f, 1.18f, 0.0f);
        haze_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        haze_mi.VisibilityRangeEnd = 36.0f;
        haze_mi.VisibilityRangeEndMargin = 4.0f;
        haze_mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
        torch_pivot.AddChild(haze_mi);
        _door_haze_meshes.Add(haze_mi);
        ShaderMaterial smoke_mat = new ShaderMaterial();
        smoke_mat.Shader = smoke_shader;
        smoke_mat.RenderPriority = 0;
        smoke_mat.SetShaderParameter("noise_tex", noise_tex);
        QuadMesh smoke_quad = new QuadMesh();
        smoke_quad.Size = new Vector2(1.22f, 1.22f);
        Curve smoke_curve = new Curve();
        smoke_curve.AddPoint(new Vector2(0.0f, 0.42f));
        smoke_curve.AddPoint(new Vector2(0.45f, 0.88f));
        smoke_curve.AddPoint(new Vector2(1.0f, 1.42f));
        CurveTexture smoke_curve_tex = new CurveTexture();
        smoke_curve_tex.Curve = smoke_curve;
        ParticleProcessMaterial smoke_pm = new ParticleProcessMaterial();
        smoke_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere;
        smoke_pm.EmissionSphereRadius = 0.24f;
        smoke_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
        smoke_pm.Spread = 12.0f;
        smoke_pm.InitialVelocityMin = 0.72f;
        smoke_pm.InitialVelocityMax = 1.08f;
        smoke_pm.Gravity = new Vector3(0.0f, 0.14f, 0.0f);
        smoke_pm.DampingMin = 0.15f;
        smoke_pm.DampingMax = 0.30f;
        smoke_pm.AngleMin = -180.0f;
        smoke_pm.AngleMax = 180.0f;
        smoke_pm.AngularVelocityMin = -22.0f;
        smoke_pm.AngularVelocityMax = 22.0f;
        smoke_pm.ScaleMin = 0.78f;
        smoke_pm.ScaleMax = 1.18f;
        smoke_pm.ScaleCurve = smoke_curve_tex;
        smoke_pm.TurbulenceEnabled = true;
        smoke_pm.TurbulenceNoiseStrength = 0.28f;
        smoke_pm.TurbulenceNoiseScale = 1.6f;
        smoke_pm.AnimOffsetMin = 0.0f;
        smoke_pm.AnimOffsetMax = 1.0f;
        GpuParticles3D smoke_gp = new GpuParticles3D();
        smoke_gp.Name = "SmokeParticles";
        smoke_gp.Amount = 16;
        smoke_gp.Lifetime = 2.85f;
        smoke_gp.Preprocess = 2.85f;
        smoke_gp.LocalCoords = true;
        smoke_gp.CustomAabb = vfx_bounds;
        smoke_gp.ProcessMaterial = smoke_pm;
        smoke_gp.DrawPass1 = smoke_quad;
        smoke_gp.MaterialOverride = smoke_mat;
        smoke_gp.Position = new Vector3(0.0f, 0.92f, 0.0f);
        smoke_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        torch_pivot.AddChild(smoke_gp);
        _door_particles.Add(smoke_gp);
        ShaderMaterial card_mat = new ShaderMaterial();
        card_mat.Shader = card_shader;
        card_mat.RenderPriority = 1;
        card_mat.SetShaderParameter("noise_tex", noise_tex);
        card_mat.SetShaderParameter("torch_seed", side_seed);
        card_mat.SetShaderParameter("awaken_amount", _door_awaken_val);
        _torch_card_mats.Add(card_mat);
        MeshInstance3D cards_mi = new MeshInstance3D();
        cards_mi.Name = "FlameCoreCards";
        cards_mi.Mesh = cards_mesh;
        cards_mi.MaterialOverride = card_mat;
        cards_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        torch_pivot.AddChild(cards_mi);
        ShaderMaterial fp_mat = new ShaderMaterial();
        fp_mat.Shader = particle_shader;
        fp_mat.RenderPriority = 2;
        fp_mat.SetShaderParameter("flipbook_tex", flipbook_tex);
        QuadMesh fp_quad = new QuadMesh();
        fp_quad.Size = new Vector2(0.92f, 1.15f);
        Curve fp_curve = new Curve();
        fp_curve.AddPoint(new Vector2(0.0f, 0.72f));
        fp_curve.AddPoint(new Vector2(0.28f, 1.04f));
        fp_curve.AddPoint(new Vector2(1.0f, 0.28f));
        CurveTexture fp_curve_tex = new CurveTexture();
        fp_curve_tex.Curve = fp_curve;
        ParticleProcessMaterial fp_pm = new ParticleProcessMaterial();
        fp_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere;
        fp_pm.EmissionSphereRadius = 0.26f;
        fp_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
        fp_pm.Spread = 14.0f;
        fp_pm.InitialVelocityMin = 0.92f;
        fp_pm.InitialVelocityMax = 1.55f;
        fp_pm.Gravity = new Vector3(0.0f, 0.72f, 0.0f);
        fp_pm.DampingMin = 0.35f;
        fp_pm.DampingMax = 0.70f;
        fp_pm.AngleMin = -18.0f;
        fp_pm.AngleMax = 18.0f;
        fp_pm.AngularVelocityMin = -42.0f;
        fp_pm.AngularVelocityMax = 42.0f;
        fp_pm.ScaleMin = 0.68f;
        fp_pm.ScaleMax = 1.08f;
        fp_pm.ScaleCurve = fp_curve_tex;
        fp_pm.TurbulenceEnabled = true;
        fp_pm.TurbulenceNoiseStrength = 0.24f;
        fp_pm.TurbulenceNoiseScale = 2.4f;
        fp_pm.AnimSpeedMin = 0.85f;
        fp_pm.AnimSpeedMax = 1.25f;
        fp_pm.AnimOffsetMin = 0.0f;
        fp_pm.AnimOffsetMax = 1.0f;
        GpuParticles3D fp_gp = new GpuParticles3D();
        fp_gp.Name = "FlameParticles";
        fp_gp.Amount = 22;
        fp_gp.Lifetime = 0.95f;
        fp_gp.Preprocess = 1.5f;
        fp_gp.LocalCoords = true;
        fp_gp.CustomAabb = vfx_bounds;
        fp_gp.ProcessMaterial = fp_pm;
        fp_gp.DrawPass1 = fp_quad;
        fp_gp.MaterialOverride = fp_mat;
        fp_gp.Position = new Vector3(0.0f, 0.08f, 0.0f);
        fp_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        torch_pivot.AddChild(fp_gp);
        _door_particles.Add(fp_gp);
        ShaderMaterial ember_mat = new ShaderMaterial();
        ember_mat.Shader = ember_shader;
        ember_mat.RenderPriority = 3;
        QuadMesh ember_quad = new QuadMesh();
        ember_quad.Size = new Vector2(0.085f, 0.11f);
        Curve ember_curve = new Curve();
        ember_curve.AddPoint(new Vector2(0.0f, 0.65f));
        ember_curve.AddPoint(new Vector2(0.30f, 1.0f));
        ember_curve.AddPoint(new Vector2(1.0f, 0.15f));
        CurveTexture ember_curve_tex = new CurveTexture();
        ember_curve_tex.Curve = ember_curve;
        ParticleProcessMaterial ember_pm = new ParticleProcessMaterial();
        ember_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring;
        ember_pm.EmissionRingAxis = Vector3.Up;
        ember_pm.EmissionRingRadius = 0.42f;
        ember_pm.EmissionRingInnerRadius = 0.08f;
        ember_pm.EmissionRingHeight = 0.08f;
        ember_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
        ember_pm.Spread = 20.0f;
        ember_pm.InitialVelocityMin = 1.05f;
        ember_pm.InitialVelocityMax = 2.05f;
        ember_pm.Gravity = new Vector3(0.0f, 0.35f, 0.0f);
        ember_pm.DampingMin = 0.25f;
        ember_pm.DampingMax = 0.55f;
        ember_pm.ScaleMin = 0.70f;
        ember_pm.ScaleMax = 1.30f;
        ember_pm.ScaleCurve = ember_curve_tex;
        ember_pm.TurbulenceEnabled = true;
        ember_pm.TurbulenceNoiseStrength = 0.85f;
        ember_pm.TurbulenceNoiseScale = 1.8f;
        ember_pm.TurbulenceNoiseSpeedRandom = 0.5f;
        ember_pm.AnimOffsetMin = 0.0f;
        ember_pm.AnimOffsetMax = 1.0f;
        GpuParticles3D ember_gp = new GpuParticles3D();
        ember_gp.Name = "EmberParticles";
        ember_gp.Amount = 28;
        ember_gp.Lifetime = 1.75f;
        ember_gp.Preprocess = 2.0f;
        ember_gp.LocalCoords = true;
        ember_gp.CustomAabb = vfx_bounds;
        ember_gp.ProcessMaterial = ember_pm;
        ember_gp.DrawPass1 = ember_quad;
        ember_gp.MaterialOverride = ember_mat;
        ember_gp.Position = new Vector3(0.0f, 0.04f, 0.0f);
        ember_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        torch_pivot.AddChild(ember_gp);
        _door_particles.Add(ember_gp);
    }

    public static float _round_arch_y_at_x(float x_abs, float half_span = 3.55f, float spring_y = 6.20f)
    {
        float x_c = clampf(x_abs, 0.0f, half_span);
        return (spring_y + sqrt(maxf(((half_span * half_span) - (x_c * x_c)), 0.0f)));
    }

    public static GDict _round_arch_frame(float u, float half_span = 3.55f, float spring_y = 6.20f, float y_root = -0.80f)
    {
        float jamb_h = (spring_y - y_root);
        float arch_len = (PI * half_span);
        float total_len = ((2.0f * jamb_h) + arch_len);
        float s = (clampf(u, 0.0f, 1.0f) * total_len);
        if ((s <= jamb_h))
        {
            return new GDict { { "pos", new Vector2(-half_span, (y_root + s)) }, { "out", new Vector2(-1.0f, 0.0f) } };
        }
        else if ((s <= (jamb_h + arch_len)))
        {
            float ang = (PI - (((((s - jamb_h)) / arch_len)) * PI));
            return new GDict { { "pos", new Vector2((cos(ang) * half_span), (spring_y + (sin(ang) * half_span))) }, { "out", new Vector2(cos(ang), sin(ang)) } };
        }
        else
        {
            float ds = (s - ((jamb_h + arch_len)));
            return new GDict { { "pos", new Vector2(half_span, (spring_y - ds)) }, { "out", new Vector2(1.0f, 0.0f) } };
        }
    }

    public void _add_sculpted_stone_to_st(SurfaceTool st, Transform3D xf, float hx_bot, float hx_top, float hy, float hz, float roundness, float mat_id, float phase, float ao_front, float ao_back, float accent = 0.0f, float chisel_amp = 0.022f)
    {
        int perim_segs = 16;
        GArray prof_y = new GArray { -1.0f, -0.95f, -0.74f, 0.0f, 0.74f, 0.95f, 1.0f };
        GArray prof_r = new GArray { 0.18f, 0.78f, 0.97f, 1.00f, 0.97f, 0.78f, 0.18f };
        float p_exp = clampf(roundness, 0.28f, 0.70f);
        Vector3 ref_c = (xf * Vector3.Zero);
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phs = new GArray();
        for (int iy = 0; iy < prof_y.Count; iy++)
        {
            float yn = VFloat(prof_y[iy]);
            float rs = VFloat(prof_r[iy]);
            float yf = (((yn + 1.0f)) * 0.5f);
            float hx = lerpf(hx_bot, hx_top, yf);
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int iu = 0; iu < perim_segs; iu++)
            {
                float uf = ((float)(iu) / (float)(perim_segs));
                float ang = (uf * TAU);
                float ca = cos(ang);
                float sa = sin(ang);
                float sx = (signf(ca) * pow(absf(ca), p_exp));
                float sz = (signf(sa) * pow(absf(sa), p_exp));
                float undul = (((((sin(((((uf * TAU) * 3.0f) + (phase * 11.0f)) + (yn * 2.4f))) * 0.6f) + (cos((((uf * TAU) * 2.0f) - (phase * 7.0f))) * 0.4f))) * chisel_amp) * rs);
                float lx = (((sx * hx) * rs) + (ca * undul));
                float ly = ((yn * hy) + (((sin((((uf * TAU) * 2.0f) + (phase * 5.0f))) * chisel_amp) * 0.35f) * ((1.0f - absf(yn)))));
                float lz = (((sz * hz) * rs) + (sa * undul));
                Vector3 wp = (xf * new Vector3(lx, ly, lz));
                Vector3 ln = new Vector3((ca / maxf((hx * rs), 0.05f)), ((yn * 0.55f) / maxf(hy, 0.05f)), (sa / maxf((hz * rs), 0.05f))).Normalized();
                Vector3 wn = ((xf.Basis * ln)).Normalized();
                float front_w = clampf((0.5f + (0.5f * sa)), 0.0f, 1.0f);
                float mortar_ao = lerpf(0.84f, 1.0f, (1.0f - pow(absf(yn), 2.2f)));
                float ao_v = (lerpf(ao_back, ao_front, front_w) * mortar_ao);
                row_p.Add(wp);
                row_uv.Add(new Vector2(uf, yf));
                row_c.Add(new Color(ao_v, 0.35f, accent, 1.0f));
                row_o.Add(wn);
                row_ph.Add(phase);
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phs.Add(Variant.From(row_ph.ToArray()));
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, false, true, true, mat_id, grid_phs);
        Vector3 bot_center = (xf * new Vector3(0.0f, -hy, 0.0f));
        Vector3 top_center = (xf * new Vector3(0.0f, hy, 0.0f));
        GArray bot_row = VArr(grid_pts[0]);
        GArray top_row = VArr(grid_pts[(prof_y.Count - 1)]);
        Color cap_col_b = new Color((ao_back * 0.84f), 0.25f, accent, 1.0f);
        Color cap_col_t = new Color((ao_front * 0.86f), 0.25f, accent, 1.0f);
        for (int iu = 0; iu < perim_segs; iu++)
        {
            int iu_n = (((iu + 1)) % perim_segs);
            _add_tri_outward(st, bot_center, VVec3(bot_row[iu]), VVec3(bot_row[iu_n]), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.1f), new Vector2(0.7f, 0.1f), ref_c, mat_id, cap_col_b, true, phase);
            _add_tri_outward(st, top_center, VVec3(top_row[iu_n]), VVec3(top_row[iu]), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.9f), new Vector2(0.7f, 0.9f), ref_c, mat_id, cap_col_t, true, phase);
        }
    }

    public void _add_domed_rivet_to_st(SurfaceTool st, Vector3 center, Vector3 out_dir, float radius, float height, float mat_id, float phase, float ao = 0.94f)
    {
        Vector3 n_dir = out_dir.Normalized();
        Vector3 up_ref = ((absf(n_dir.Dot(Vector3.Up)) < 0.9f) ? Vector3.Up : Vector3.Right);
        Vector3 t1 = up_ref.Cross(n_dir).Normalized();
        Vector3 t2 = n_dir.Cross(t1).Normalized();
        int segs = 10;
        int rings = 3;
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phs = new GArray();
        for (int ri = 0; ri < (rings + 1); ri++)
        {
            float rf = ((float)(ri) / (float)(rings));
            float r_cur = maxf((radius * cos(((rf * PI) * 0.5f))), 0.004f);
            float h_cur = (height * sin(((rf * PI) * 0.5f)));
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int si = 0; si < segs; si++)
            {
                float sf = ((float)(si) / (float)(segs));
                float ang = (sf * TAU);
                Vector3 rad_v = ((t1 * cos(ang)) + (t2 * sin(ang)));
                row_p.Add(((center + (rad_v * r_cur)) + (n_dir * h_cur)));
                row_uv.Add(new Vector2((0.5f + ((0.4f * cos(ang)) * ((1.0f - rf)))), (0.5f + ((0.4f * sin(ang)) * ((1.0f - rf))))));
                row_c.Add(new Color(lerpf((ao * 0.78f), ao, rf), 0.35f, 0.0f, 1.0f));
                row_o.Add((((rad_v * cos(((rf * PI) * 0.5f))) + (n_dir * sin(((rf * PI) * 0.5f))))).Normalized());
                row_ph.Add(phase);
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phs.Add(Variant.From(row_ph.ToArray()));
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, false, true, true, mat_id, grid_phs);
    }

    public void _sculpt_horizontal_ring_to_st(SurfaceTool st, Vector3 center, float r_in, float r_out, float height, int segs, int prof_segs, float mat_id, float phase = 0.0f, float ao = 0.92f, float bevel = 0.45f, float accent = 0.0f)
    {
        float r_mid = (((r_in + r_out)) * 0.5f);
        float r_tube = maxf((((r_out - r_in)) * 0.5f), 0.008f);
        float y_tube = maxf((height * 0.5f), 0.008f);
        int v_cnt = maxi(prof_segs, 6);
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phs = new GArray();
        for (int iu = 0; iu < segs; iu++)
        {
            float uf = ((float)(iu) / (float)(segs));
            float ang = (uf * TAU);
            Vector3 rad_xz = new Vector3(cos(ang), 0.0f, sin(ang));
            Vector3 ring_c = (center + (rad_xz * r_mid));
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int iv = 0; iv < v_cnt; iv++)
            {
                float vf = ((float)(iv) / (float)(v_cnt));
                float pa = (vf * TAU);
                float cp = cos(pa);
                float sp = sin(pa);
                Vector3 p = ((ring_c + (rad_xz * ((cp * r_tube)))) + new Vector3(0.0f, (sp * y_tube), 0.0f));
                Vector3 out_n = (((rad_xz * ((cp / r_tube))) + new Vector3(0.0f, (sp / y_tube), 0.0f))).Normalized();
                row_p.Add(p);
                row_uv.Add(new Vector2(vf, (uf * 4.0f)));
                row_c.Add(new Color((ao * lerpf(0.84f, 1.0f, clampf((0.5f + (0.5f * cp)), 0.0f, 1.0f))), bevel, accent, 1.0f));
                row_o.Add(out_n);
                row_ph.Add((phase + (uf * 0.25f)));
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phs.Add(Variant.From(row_ph.ToArray()));
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, true, true, true, mat_id, grid_phs);
    }

    public void _add_planked_round_door_leaf_to_st(SurfaceTool st, float side_f, float half_span, float spring_y, float y_bot, float z_front)
    {
        int x_steps = 26;
        int y_steps = 28;
        float x_in = 0.035f;
        float x_out = (half_span + 0.12f);
        GArray grid_pts = new GArray();
        GArray grid_uvs = new GArray();
        GArray grid_cols = new GArray();
        GArray grid_outs = new GArray();
        GArray grid_phs = new GArray();
        for (int iy = 0; iy < (y_steps + 1); iy++)
        {
            float yf = ((float)(iy) / (float)(y_steps));
            List<Vector3> row_p = new List<Vector3>();
            List<Vector2> row_uv = new List<Vector2>();
            List<Color> row_c = new List<Color>();
            List<Vector3> row_o = new List<Vector3>();
            List<float> row_ph = new List<float>();
            for (int ix = 0; ix < (x_steps + 1); ix++)
            {
                float xf = ((float)(ix) / (float)(x_steps));
                float x_abs = lerpf(x_in, x_out, xf);
                float px = (side_f * x_abs);
                float y_top = (_round_arch_y_at_x(x_abs, half_span, spring_y) + 0.14f);
                float py = lerpf(y_bot, y_top, yf);
                float bx = (smoothstep(0.15f, 0.23f, xf) * ((1.0f - smoothstep(0.77f, 0.85f, xf))));
                float lower_coffer = (smoothstep(0.09f, 0.15f, yf) * ((1.0f - smoothstep(0.41f, 0.47f, yf))));
                float upper_coffer = (smoothstep(0.53f, 0.59f, yf) * ((1.0f - smoothstep(0.83f, 0.89f, yf))));
                float coffer = (bx * maxf(lower_coffer, upper_coffer));
                float panel_recess = (coffer * 0.085f);
                float leaf_bow = (cos(((clampf((x_abs / half_span), 0.0f, 1.0f) * PI) * 0.45f)) * 0.10f);
                float warp_z = (((sin(((py * 0.75f) + (px * 0.65f))) * 0.010f) + (cos(((py * 1.35f) - (px * 1.05f))) * 0.007f)));
                float pz = ((((z_front + 0.02f) + leaf_bow) - panel_recess) + warp_z);
                Vector3 nrm = new Vector3(((-side_f * 0.08f) * ((x_abs / half_span))), 0.0f, 1.0f).Normalized();
                float bevel_shadow = ((coffer * ((1.0f - coffer))) * 4.0f);
                float panel_ao = lerpf(0.94f, 0.74f, ((coffer * 0.65f) + (bevel_shadow * 0.35f)));
                float arch_ao = lerpf(0.86f, 0.96f, sin((yf * PI)));
                float slab_phase = (0.22f + (((side_f < 0.0f) ? 0.0f : 0.41f)));
                row_p.Add(new Vector3(px, py, pz));
                row_uv.Add(new Vector2(xf, (yf * 2.0f)));
                row_c.Add(new Color((panel_ao * arch_ao), 0.38f, 0.0f, 1.0f));
                row_o.Add(nrm);
                row_ph.Add(slab_phase);
            }
            grid_pts.Add(Variant.From(row_p.ToArray()));
            grid_uvs.Add(Variant.From(row_uv.ToArray()));
            grid_cols.Add(Variant.From(row_c.ToArray()));
            grid_outs.Add(Variant.From(row_o.ToArray()));
            grid_phs.Add(Variant.From(row_ph.ToArray()));
        }
        if ((side_f < 0.0f))
        {
            for (int iy = 0; iy < grid_pts.Count; iy++)
            {
                (VArr(grid_pts[iy])).Reverse();
                (VArr(grid_uvs[iy])).Reverse();
                (VArr(grid_cols[iy])).Reverse();
                (VArr(grid_outs[iy])).Reverse();
                (VArr(grid_phs[iy])).Reverse();
            }
        }
        _emit_smooth_grid(st, grid_pts, grid_uvs, grid_cols, grid_outs, false, false, true, 1.0f, grid_phs);
    }

    public void _build_ancient_big_door()
    {
        GDict door_info = CaveLayout.ANCIENT_DOOR;
        Vector3 door_loc = VVec3(door_info["pos"]);
        float door_w = VFloat(door_info["width"]);
        float door_h = VFloat(door_info["height"]);
        float door_d = VFloat(door_info["depth"]);
        Vector3 door_world_pos = CaveLayout.to_world(door_loc);
        float yaw_loc = VFloat(door_info["yaw"]);
        Vector3 fwd_loc = new Vector3(sin(yaw_loc), 0.0f, cos(yaw_loc)).Normalized();
        Vector3 fwd_world = new Vector3(((CaveLayout.FWD_XZ.X * fwd_loc.Z) + (CaveLayout.RIGHT_XZ.X * fwd_loc.X)), 0.0f, ((CaveLayout.FWD_XZ.Y * fwd_loc.Z) + (CaveLayout.RIGHT_XZ.Y * fwd_loc.X))).Normalized();
        Vector3 right_world = Vector3.Up.Cross(fwd_world).Normalized();
        Basis basis_door = new Basis(right_world, Vector3.Up, fwd_world);
        Transform3D door_xf = new Transform3D(basis_door, door_world_pos);
        Node3D door_root = new Node3D();
        door_root.Name = "AncientBigDoor";
        door_root.Transform = door_xf;
        AddChild(door_root);
        Shader relief_shader = (GD.Load("res://terrain/cave_door_relief.gdshader") as Shader);
        ShaderMaterial relief_mat = new ShaderMaterial();
        relief_mat.Shader = relief_shader;
        relief_mat.SetShaderParameter("detail_veil_tex", _get_crystal_interior_tex());
        relief_mat.SetShaderParameter("cave_rock_tex", GD.Load("res://assets/nature/Rocks_Diffuse.png"));
        _door_relief_mat = relief_mat;
        MeshInstance3D wall_int_mi = new MeshInstance3D();
        wall_int_mi.Name = "DoorWallIntegrationMesh";
        wall_int_mi.Mesh = _build_door_wall_integration_mesh(door_xf, new GArray(), true);
        wall_int_mi.MaterialOverride = _get_cave_rock_material();
        wall_int_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        door_root.AddChild(wall_int_mi);
        Shader torch_shader = (GD.Load("res://terrain/cave_weird_torch.gdshader") as Shader);
        Shader flame_card_shader = (GD.Load("res://shaders/torch_flame_card.gdshader") as Shader);
        Shader flame_particle_shader = (GD.Load("res://shaders/torch_flame_particle.gdshader") as Shader);
        Shader smoke_shader = (GD.Load("res://shaders/torch_smoke.gdshader") as Shader);
        Shader ember_shader = (GD.Load("res://shaders/torch_ember.gdshader") as Shader);
        Shader haze_shader = (GD.Load("res://shaders/torch_heat_haze.gdshader") as Shader);
        float torch_x_abs = ((door_w * 0.5f) + 1.75f);
        float torch_z = 2.38f;
        ArrayMesh main_mesh = null;
        if ((_cached_door_monolith_mesh != null))
        {
            if ((VFloat(CallMethod(_cached_door_monolith_mesh.GetMeta("door_origin", Vector3.Inf).AsGodotObject(), "distance_to", door_world_pos)) < 0.01f))
            {
                main_mesh = _cached_door_monolith_mesh;
            }
        }
        if (((main_mesh == null) && ResourceLoader.Exists(DOOR_MONOLITH_MESH_PATH)))
        {
            ArrayMesh loaded_mono = (GD.Load(DOOR_MONOLITH_MESH_PATH) as ArrayMesh);
            if (((loaded_mono != null) && (VFloat(CallMethod(loaded_mono.GetMeta("door_origin", Vector3.Inf).AsGodotObject(), "distance_to", door_world_pos)) < 0.01f)))
            {
                _cached_door_monolith_mesh = loaded_mono;
                main_mesh = loaded_mono;
            }
        }
        if ((main_mesh == null))
        {
            SurfaceTool st_main = new SurfaceTool();
            st_main.Begin(Mesh.PrimitiveType.Triangles);
            CaveSDF floor_sdf = CaveSystem.get_sdf();
            GArray sill_xs = new GArray { -2.68f, 0.0f, 2.68f };
            GArray sill_hx = new GArray { 1.46f, 1.40f, 1.46f };
            for (int si = 0; si < 3; si++)
            {
                float sill_drop = ((si == 1) ? -0.018f : 0.0f);
                Transform3D sill_xf = new Transform3D(Basis.Identity, new Vector3(VFloat(sill_xs[si]), (-0.26f + sill_drop), 0.44f));
                _add_sculpted_stone_to_st(st_main, sill_xf, VFloat(sill_hx[si]), (VFloat(sill_hx[si]) * 0.98f), 0.30f, 0.78f, 0.38f, 0.0f, (0.14f + ((float)(si) * 0.23f)), 0.88f, 0.68f, 0.08f, 0.018f);
            }
            GArray apron_courses = new GArray { new GArray { 1.48f, 0.44f, 4.65f, 5, 0.01f, 0.18f }, new GArray { 2.32f, 0.42f, 5.05f, 6, -0.01f, 0.40f }, new GArray { 3.12f, 0.38f, 4.15f, 5, -0.03f, 0.68f } };
            for (int ci = 0; ci < apron_courses.Count; ci++)
            {
                GArray cspec = VArr(apron_courses[ci]);
                float zc = VFloat(cspec[0]);
                float hz_p = VFloat(cspec[1]);
                float span_x = VFloat(cspec[2]);
                int p_cnt = VInt(cspec[3]);
                float y_lift = VFloat(cspec[4]);
                float rock_bl = VFloat(cspec[5]);
                for (int pi = 0; pi < p_cnt; pi++)
                {
                    float pf = ((((float)(pi) + 0.5f)) / (float)(p_cnt));
                    float px = (lerpf(-span_x, span_x, pf) + (sin(((float)(((ci * 7) + pi)) * 1.9f)) * 0.10f));
                    float pz = (zc + (cos(((float)(((pi * 5) + ci)) * 1.7f)) * 0.07f));
                    Vector3 wp_p = (door_world_pos + (basis_door * new Vector3(px, 0.0f, pz)));
                    Vector4 f_sample = CaveSystem.sample_sdf_floor_below(wp_p.X, wp_p.Z, (door_world_pos.Y + 1.4f), GEOFENCE_OVERWORLD_H);
                    float cave_floor_y = ((((floor_sdf != null) && (f_sample.W > -50.0f))) ? ((f_sample.W - door_world_pos.Y)) : ((-0.16f - (0.06f * (float)(ci)))));
                    float stone_top = (((cave_floor_y + 0.042f) + y_lift) + (sin(((float)(((pi * 3) + ci)) * 2.3f)) * 0.014f));
                    float hy_p = 0.24f;
                    float yaw_p = (sin((float)(((pi * 11) + (ci * 3)))) * 0.08f);
                    float hx_p = (((span_x / (float)(p_cnt))) * 0.88f);
                    Transform3D p_xf = new Transform3D(new Basis(Vector3.Up, yaw_p), new Vector3(px, (stone_top - hy_p), pz));
                    _add_sculpted_stone_to_st(st_main, p_xf, hx_p, (hx_p * 0.94f), hy_p, hz_p, 0.56f, 0.0f, ((0.11f + ((float)(pi) * 0.19f)) + ((float)(ci) * 0.27f)), 0.86f, 0.72f, rock_bl, 0.028f);
                }
            }
            float arch_half_span = 3.55f;
            float arch_spring_y = 6.20f;
            int arch_u_steps = 44;
            int arch_v_segs = 10;
            float r_rev_off = 0.12f;
            float r_rev_thk = 0.22f;
            float z_rev_cen = 0.18f;
            float z_rev_thk = 0.48f;
            GArray rev_pts = new GArray();
            GArray rev_uvs = new GArray();
            GArray rev_cols = new GArray();
            GArray rev_outs = new GArray();
            GArray rev_phs = new GArray();
            for (int iu = 0; iu < (arch_u_steps + 1); iu++)
            {
                float uf = ((float)(iu) / (float)(arch_u_steps));
                GDict fr = _round_arch_frame(uf, arch_half_span, arch_spring_y, -0.75f);
                Vector2 b_xy = VVec2(fr["pos"]);
                Vector2 o_xy = VVec2(fr["out"]);
                Vector3 ring_c = new Vector3((b_xy.X + (o_xy.X * r_rev_off)), (b_xy.Y + (o_xy.Y * r_rev_off)), z_rev_cen);
                Vector3 rad_3d = new Vector3(o_xy.X, o_xy.Y, 0.0f).Normalized();
                List<Vector3> rp = new List<Vector3>();
                List<Vector2> ruv = new List<Vector2>();
                List<Color> rc = new List<Color>();
                List<Vector3> ro = new List<Vector3>();
                List<float> rph = new List<float>();
                for (int iv = 0; iv < arch_v_segs; iv++)
                {
                    float vf = ((float)(iv) / (float)(arch_v_segs));
                    float pa = (vf * TAU);
                    float cp = cos(pa);
                    float sp = sin(pa);
                    float sx = (signf(cp) * pow(absf(cp), 0.76f));
                    float sz = (signf(sp) * pow(absf(sp), 0.76f));
                    Vector3 p = ((ring_c + (rad_3d * ((sx * r_rev_thk)))) + new Vector3(0.0f, 0.0f, (sz * z_rev_thk)));
                    Vector3 out_n = (((rad_3d * ((cp / r_rev_thk))) + new Vector3(0.0f, 0.0f, (sp / z_rev_thk)))).Normalized();
                    float ao_v = (0.68f * lerpf(0.75f, 1.0f, clampf((0.5f + (0.5f * sz)), 0.0f, 1.0f)));
                    rp.Add(p);
                    ruv.Add(new Vector2(vf, (uf * 4.0f)));
                    rc.Add(new Color(ao_v, 0.35f, 0.04f, 1.0f));
                    ro.Add(out_n);
                    rph.Add((uf * 0.9f));
                }
                rev_pts.Add(Variant.From(rp.ToArray()));
                rev_uvs.Add(Variant.From(ruv.ToArray()));
                rev_cols.Add(Variant.From(rc.ToArray()));
                rev_outs.Add(Variant.From(ro.ToArray()));
                rev_phs.Add(Variant.From(rph.ToArray()));
            }
            _emit_smooth_grid(st_main, rev_pts, rev_uvs, rev_cols, rev_outs, false, true, true, 0.0f, rev_phs);
            GArray spandrel_rows = new GArray { new GArray { 9.75f, 0.55f, 4.75f, 6, 0.36f }, new GArray { 10.75f, 0.58f, 4.15f, 5, 0.54f }, new GArray { 11.75f, 0.62f, 2.95f, 4, 0.74f } };
            for (int sri = 0; sri < spandrel_rows.Count; sri++)
            {
                GArray rspec = VArr(spandrel_rows[sri]);
                float sy_c = VFloat(rspec[0]);
                float hy_s = VFloat(rspec[1]);
                float span_s = VFloat(rspec[2]);
                int cnt_s = VInt(rspec[3]);
                float r_bl = VFloat(rspec[4]);
                for (int sci = 0; sci < cnt_s; sci++)
                {
                    float scf = ((((float)(sci) + 0.5f)) / (float)(cnt_s));
                    float sx = lerpf(-span_s, span_s, scf);
                    float hx_s = (((span_s / (float)(cnt_s))) * 1.08f);
                    Transform3D sp_xf = new Transform3D(Basis.Identity, new Vector3(sx, sy_c, 0.34f));
                    _add_sculpted_stone_to_st(st_main, sp_xf, hx_s, (hx_s * 0.96f), hy_s, 0.44f, 0.46f, 0.0f, ((0.19f + ((float)(sci) * 0.21f)) + ((float)(sri) * 0.17f)), 0.84f, 0.62f, r_bl, 0.028f);
                }
            }
            foreach (Variant _it15 in new GArray { -1.0f, 1.0f })
            {
                float side_f = VFloat(_it15);
                for (int oji = 0; oji < 6; oji++)
                {
                    float oy = (-0.25f + ((float)(oji) * 1.38f));
                    Transform3D o_xf = new Transform3D(Basis.Identity, new Vector3((side_f * 4.82f), oy, 0.32f));
                    _add_sculpted_stone_to_st(st_main, o_xf, 0.56f, 0.54f, 0.74f, 0.48f, 0.50f, 0.0f, (0.33f + ((float)(oji) * 0.18f)), 0.82f, 0.62f, 0.62f, 0.032f);
                }
                Transform3D plinth_xf = new Transform3D(Basis.Identity, new Vector3((side_f * 4.18f), -0.10f, 0.48f));
                _add_sculpted_stone_to_st(st_main, plinth_xf, 0.74f, 0.66f, 0.74f, 0.68f, 0.42f, 0.0f, (0.18f + (side_f * 0.07f)), 0.88f, 0.64f, 0.12f, 0.024f);
                Transform3D plinth_cap_xf = new Transform3D(Basis.Identity, new Vector3((side_f * 4.16f), 0.64f, 0.50f));
                _add_sculpted_stone_to_st(st_main, plinth_cap_xf, 0.68f, 0.60f, 0.16f, 0.70f, 0.42f, 0.0f, 0.34f, 0.90f, 0.68f, 0.06f, 0.018f);
                float pil_y0 = 0.78f;
                float pil_y1 = 5.95f;
                int pil_courses = 6;
                float pil_step = (((pil_y1 - pil_y0)) / (float)(pil_courses));
                for (int pi = 0; pi < pil_courses; pi++)
                {
                    float cy = (pil_y0 + ((((float)(pi) + 0.5f)) * pil_step));
                    float alt = ((((pi % 2) == 0)) ? 0.03f : -0.02f);
                    float cx = (side_f * (((arch_half_span + 0.58f) + (alt * 0.3f))));
                    Transform3D pil_xf = new Transform3D(Basis.Identity, new Vector3(cx, cy, (0.50f + (alt * 0.4f))));
                    _add_sculpted_stone_to_st(st_main, pil_xf, (0.58f + alt), (0.56f - (alt * 0.4f)), (pil_step * 0.51f), (0.60f + (alt * 0.5f)), 0.44f, 0.0f, ((0.25f + ((float)(pi) * 0.21f)) + (side_f * 0.09f)), 0.90f, 0.68f, 0.06f, 0.024f);
                }
                Transform3D imp_xf = new Transform3D(Basis.Identity, new Vector3((side_f * ((arch_half_span + 0.60f))), 6.14f, 0.54f));
                _add_sculpted_stone_to_st(st_main, imp_xf, 0.60f, 0.70f, 0.22f, 0.68f, 0.42f, 0.0f, 0.67f, 0.92f, 0.70f, 0.04f, 0.020f);
                int voussoir_count = 7;
                float ang_key_half = 0.135f;
                float ang_start = ((side_f < 0.0f) ? PI : 0.0f);
                float ang_end = ((side_f < 0.0f) ? (((PI * 0.5f) + ang_key_half)) : (((PI * 0.5f) - ang_key_half)));
                for (int vi = 0; vi < voussoir_count; vi++)
                {
                    float aa = lerpf(ang_start, ang_end, ((float)(vi) / (float)(voussoir_count)));
                    float ab = lerpf(ang_start, ang_end, ((float)((vi + 1)) / (float)(voussoir_count)));
                    float am = (0.5f * ((aa + ab)));
                    Vector2 out_2d = new Vector2(cos(am), sin(am));
                    float r_mid = ((arch_half_span + 0.58f) + (((((vi % 2) == 0)) ? 0.025f : -0.015f)));
                    Vector3 v_pos = new Vector3((out_2d.X * r_mid), (arch_spring_y + (out_2d.Y * r_mid)), (0.54f + (((((vi % 2) == 1)) ? 0.025f : 0.0f))));
                    Vector2 pa_2d = new Vector2((cos(aa) * arch_half_span), (arch_spring_y + (sin(aa) * arch_half_span)));
                    Vector2 pb_2d = new Vector2((cos(ab) * arch_half_span), (arch_spring_y + (sin(ab) * arch_half_span)));
                    Vector3 tang_3d = new Vector3((pb_2d.X - pa_2d.X), (pb_2d.Y - pa_2d.Y), 0.0f).Normalized();
                    Vector3 out_3d = new Vector3(out_2d.X, out_2d.Y, 0.0f).Normalized();
                    if ((tang_3d.Cross(out_3d).Z < 0.0f))
                    {
                        tang_3d = -tang_3d;
                    }
                    Basis v_basis = new Basis(tang_3d, out_3d, Vector3.Back);
                    float seg_len = (((arch_half_span + 0.58f)) * absf((ab - aa)));
                    float hx_in = (seg_len * 0.45f);
                    float hx_out = (seg_len * 0.56f);
                    Transform3D v_xf = new Transform3D(v_basis, v_pos);
                    _add_sculpted_stone_to_st(st_main, v_xf, hx_in, hx_out, 0.40f, 0.54f, 0.44f, 0.0f, ((0.12f + ((float)(vi) * 0.17f)) + (side_f * 0.05f)), 0.90f, 0.68f, 0.06f, 0.024f);
                }
            }
            Transform3D key_xf = new Transform3D(Basis.Identity, new Vector3(0.0f, ((arch_spring_y + arch_half_span) + 0.60f), 0.62f));
            _add_sculpted_stone_to_st(st_main, key_xf, 0.44f, 0.64f, 0.68f, 0.62f, 0.42f, 0.0f, 0.89f, 0.94f, 0.70f, 0.04f, 0.026f);
            float door_bot_y = -0.06f;
            GArray back_pts = new GArray();
            GArray back_uvs = new GArray();
            GArray back_cols = new GArray();
            GArray back_outs = new GArray();
            GArray back_phs = new GArray();
            for (int iy = 0; iy < 13; iy++)
            {
                float yf = ((float)(iy) / 12.0f);
                List<Vector3> row_p = new List<Vector3>();
                List<Vector2> row_uv = new List<Vector2>();
                List<Color> row_c = new List<Color>();
                List<Vector3> row_o = new List<Vector3>();
                List<float> row_ph = new List<float>();
                for (int ix = 0; ix < 17; ix++)
                {
                    float xf = ((float)(ix) / 16.0f);
                    float px = lerpf((-arch_half_span - 0.10f), (arch_half_span + 0.10f), xf);
                    float y_top = (_round_arch_y_at_x(absf(px), arch_half_span, arch_spring_y) + 0.14f);
                    row_p.Add(new Vector3(px, lerpf((door_bot_y - 0.15f), y_top, yf), 0.16f));
                    row_uv.Add(new Vector2(xf, yf));
                    row_c.Add(new Color(0.36f, 0.15f, 0.0f, 1.0f));
                    row_o.Add(Vector3.Back);
                    row_ph.Add(0.5f);
                }
                back_pts.Add(Variant.From(row_p.ToArray()));
                back_uvs.Add(Variant.From(row_uv.ToArray()));
                back_cols.Add(Variant.From(row_c.ToArray()));
                back_outs.Add(Variant.From(row_o.ToArray()));
                back_phs.Add(Variant.From(row_ph.ToArray()));
            }
            _emit_smooth_grid(st_main, back_pts, back_uvs, back_cols, back_outs, false, false, true, 1.0f, back_phs);
            foreach (Variant _it16 in new GArray { -1.0f, 1.0f })
            {
                float side_f = VFloat(_it16);
                _add_planked_round_door_leaf_to_st(st_main, side_f, arch_half_span, arch_spring_y, door_bot_y, 0.34f);
                foreach (Variant _it17 in new GArray { (door_bot_y + 0.38f), (arch_spring_y - 0.28f) })
                {
                    float piv_y = VFloat(_it17);
                    _add_sculpted_stone_to_st(st_main, new Transform3D(Basis.Identity, new Vector3((side_f * ((arch_half_span - 0.14f))), piv_y, 0.43f)), 0.18f, 0.18f, 0.24f, 0.075f, 0.88f, 1.0f, 0.31f, 0.88f, 0.55f, 0.0f, 0.015f);
                }
                float ring_x = (side_f * 1.12f);
                float ring_bow = (cos(((clampf((1.12f / arch_half_span), 0.0f, 1.0f) * PI) * 0.45f)) * 0.10f);
                float ring_z = (0.34f + ring_bow);
                _add_domed_rivet_to_st(st_main, new Vector3(ring_x, 2.65f, ring_z), Vector3.Back, 0.28f, 0.065f, 1.0f, 0.38f);
                _add_domed_rivet_to_st(st_main, new Vector3(ring_x, 2.65f, (ring_z + 0.05f)), Vector3.Back, 0.095f, 0.070f, 2.0f, 0.52f);
                _sculpt_smooth_torus_arc(st_main, new Vector3(ring_x, 2.38f, (ring_z + 0.08f)), 0.195f, 0.285f, 0.095f, 22, 8, 2.0f, 0.62f, 0.92f, 0.45f, 0.0f);
            }
            List<Vector3> seam_pts = new List<Vector3>();
            List<float> seam_ra = new List<float>();
            List<float> seam_rb = new List<float>();
            for (int si = 0; si < 13; si++)
            {
                float sy = lerpf((door_bot_y + 0.04f), ((arch_spring_y + arch_half_span) - 0.04f), ((float)(si) / 12.0f));
                seam_pts.Add(new Vector3(0.0f, sy, 0.45f));
                seam_ra.Add(0.115f);
                seam_rb.Add(0.065f);
            }
            _sculpt_lofted_tube(st_main, seam_pts, seam_ra, seam_rb, 10, 1.0f, 0.19f, 0.84f, 0.90f, 0.35f, 0.0f);
            _sculpt_smooth_torus_arc(st_main, new Vector3(0.0f, 5.05f, 0.45f), 0.88f, 1.06f, 0.11f, 32, 8, 1.0f, 0.27f, 0.88f, 0.45f, 0.0f);
            _sculpt_smooth_torus_arc(st_main, new Vector3(0.0f, 5.05f, 0.46f), 0.48f, 0.62f, 0.09f, 26, 8, 1.0f, 0.41f, 0.90f, 0.45f, 0.0f);
            Transform3D esc_xf = new Transform3D(Basis.Identity, new Vector3(0.0f, 5.05f, 0.47f));
            _add_sculpted_stone_to_st(st_main, esc_xf, 0.34f, 0.34f, 0.34f, 0.075f, 0.92f, 3.0f, 0.44f, 0.92f, 0.72f, 0.0f, 0.008f);
            _add_domed_rivet_to_st(st_main, new Vector3(0.0f, 5.05f, 0.56f), Vector3.Back, 0.14f, 0.055f, 3.0f, 0.48f);
            foreach (Variant _it18 in new GArray { -1.0f, 1.0f })
            {
                float side_f = VFloat(_it18);
                float tx = (side_f * torch_x_abs);
                Vector3 tc_base = new Vector3(tx, 0.0f, torch_z);
                List<Vector3> ped_spine = new List<Vector3> { (tc_base + new Vector3(0.0f, -0.68f, 0.0f)), (tc_base + new Vector3(0.0f, -0.10f, 0.0f)), (tc_base + new Vector3(0.0f, 0.18f, 0.0f)), (tc_base + new Vector3(0.0f, 0.22f, 0.0f)), (tc_base + new Vector3(0.0f, 0.48f, 0.0f)), (tc_base + new Vector3(0.0f, 0.54f, 0.0f)) };
                List<float> ped_ra = new List<float> { 0.90f, 0.88f, 0.86f, 0.68f, 0.64f, 0.46f };
                _sculpt_lofted_tube(st_main, ped_spine, ped_ra, ped_ra, 8, 0.0f, 0.22f, 0.80f, 0.90f, 0.45f, 0.46f);
                _sculpt_horizontal_ring_to_st(st_main, (tc_base + new Vector3(0.0f, 0.56f, 0.0f)), 0.36f, 0.54f, 0.14f, 20, 7, 0.0f, 0.28f, 0.88f, 0.42f, 0.08f);
                List<Vector3> shaft_spine = new List<Vector3> { (tc_base + new Vector3(0.0f, 0.56f, 0.0f)), (tc_base + new Vector3(0.0f, 1.05f, 0.0f)), (tc_base + new Vector3(0.0f, 1.65f, 0.0f)), (tc_base + new Vector3(0.0f, 2.22f, 0.0f)) };
                List<float> shaft_ra = new List<float> { 0.43f, 0.40f, 0.38f, 0.36f };
                _sculpt_lofted_tube(st_main, shaft_spine, shaft_ra, shaft_ra, 24, 0.0f, 0.16f, 0.84f, 0.90f, 0.40f, 0.06f, 0.055f, 12.0f, 0.0f);
                _sculpt_horizontal_ring_to_st(st_main, (tc_base + new Vector3(0.0f, 2.20f, 0.0f)), 0.32f, 0.46f, 0.12f, 20, 7, 0.0f, 0.36f, 0.90f, 0.42f, 0.04f);
                List<Vector3> cap_spine = new List<Vector3> { (tc_base + new Vector3(0.0f, 2.20f, 0.0f)), (tc_base + new Vector3(0.0f, 2.36f, 0.0f)), (tc_base + new Vector3(0.0f, 2.50f, 0.0f)) };
                List<float> cap_ra = new List<float> { 0.37f, 0.48f, 0.44f };
                _sculpt_lofted_tube(st_main, cap_spine, cap_ra, cap_ra, 8, 0.0f, 0.42f, 0.86f, 0.92f, 0.42f, 0.04f);
                for (int bi = 0; bi < 4; bi++)
                {
                    float ba = ((PI * 0.25f) + ((float)(bi) * ((PI * 0.5f))));
                    Vector3 b_dir = new Vector3(cos(ba), 0.0f, sin(ba));
                    List<Vector3> lug_pts = new List<Vector3> { ((tc_base + new Vector3(0.0f, 2.24f, 0.0f)) + (b_dir * 0.36f)), ((tc_base + new Vector3(0.0f, 2.44f, 0.0f)) + (b_dir * 0.58f)), ((tc_base + new Vector3(0.0f, 2.68f, 0.0f)) + (b_dir * 0.78f)), ((tc_base + new Vector3(0.0f, 2.92f, 0.0f)) + (b_dir * 0.86f)) };
                    _sculpt_lofted_tube(st_main, lug_pts, new List<float> { 0.068f, 0.072f, 0.066f, 0.056f }, new List<float> { 0.052f, 0.056f, 0.052f, 0.046f }, 8, 2.0f, ((float)(bi) * 0.22f), 0.86f, 0.94f, 0.45f, 0.0f);
                }
                List<Vector3> bowl_spine = new List<Vector3> { (tc_base + new Vector3(0.0f, 2.48f, 0.0f)), (tc_base + new Vector3(0.0f, 2.64f, 0.0f)), (tc_base + new Vector3(0.0f, 2.84f, 0.0f)), (tc_base + new Vector3(0.0f, 3.01f, 0.0f)), (tc_base + new Vector3(0.0f, 3.03f, 0.0f)), (tc_base + new Vector3(0.0f, 2.92f, 0.0f)), (tc_base + new Vector3(0.0f, 2.78f, 0.0f)), (tc_base + new Vector3(0.0f, 2.73f, 0.0f)) };
                List<float> bowl_ra = new List<float> { 0.42f, 0.64f, 0.80f, 0.87f, 0.77f, 0.69f, 0.52f, 0.05f };
                _sculpt_lofted_tube(st_main, bowl_spine, bowl_ra, bowl_ra, 24, 2.0f, 0.45f, 0.84f, 0.94f, 0.45f, 0.0f);
                _sculpt_horizontal_ring_to_st(st_main, (tc_base + new Vector3(0.0f, 2.97f, 0.0f)), 0.78f, 0.90f, 0.11f, 24, 7, 2.0f, 0.55f, 0.92f, 0.45f, 0.0f);
                _sculpt_horizontal_ring_to_st(st_main, (tc_base + new Vector3(0.0f, 2.68f, 0.0f)), 0.62f, 0.71f, 0.08f, 24, 6, 3.0f, 0.40f, 0.90f, 0.45f, 0.0f);
                for (int ri = 0; ri < 12; ri++)
                {
                    float ra = ((float)(ri) * ((TAU / 12.0f)));
                    Vector3 r_dir = new Vector3(cos(ra), 0.0f, sin(ra));
                    _add_domed_rivet_to_st(st_main, ((tc_base + new Vector3(0.0f, 2.97f, 0.0f)) + (r_dir * 0.885f)), r_dir, 0.036f, 0.026f, 2.0f, (0.12f + ((float)(ri) * 0.08f)));
                }
            }
            st_main.GenerateTangents();
            main_mesh = st_main.Commit();
            if ((main_mesh != null))
            {
                main_mesh.SetMeta("door_origin", door_world_pos);
                _cached_door_monolith_mesh = main_mesh;
                _save_cached_res(main_mesh, DOOR_MONOLITH_MESH_PATH);
            }
        }
        MeshInstance3D main_mi = new MeshInstance3D();
        main_mi.Name = "DoorMonolithMesh";
        main_mi.Mesh = main_mesh;
        main_mi.MaterialOverride = relief_mat;
        main_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        door_root.AddChild(main_mi);
        _door_astrolabe_outer = null;
        _door_astrolabe_inner = null;
        ArrayMesh coal_mesh = _build_brazier_coal_bed_mesh();
        ArrayMesh flame_cards_mesh = _build_crossed_flame_cards_mesh();
        ImageTexture fire_noise_tex = _get_fire_noise_tex();
        ImageTexture fire_flipbook_tex = _get_fire_flipbook_tex();
        ImageTexture coal_tex = _get_crystal_interior_tex();
        for (int ti = 0; ti < 2; ti++)
        {
            float side_f = ((ti == 0) ? -1.0f : 1.0f);
            string sfx = ((ti == 0) ? "L" : "R");
            Node3D torch_pivot = new Node3D();
            torch_pivot.Name = Format("WeirdTorch_%s", sfx);
            torch_pivot.Position = new Vector3((side_f * torch_x_abs), 2.86f, torch_z);
            door_root.AddChild(torch_pivot);
            _attach_brazier_fire_vfx(torch_pivot, ti, coal_mesh, flame_cards_mesh, torch_shader, flame_card_shader, flame_particle_shader, smoke_shader, ember_shader, haze_shader, fire_noise_tex, fire_flipbook_tex, coal_tex);
        }
        StaticBody3D static_body = new StaticBody3D();
        static_body.Name = "AncientDoorBody";
        static_body.CollisionLayer = (uint)(4);
        static_body.CollisionMask = (uint)(0);
        CollisionShape3D col_portal = new CollisionShape3D();
        col_portal.Name = "PortalCollider";
        BoxShape3D box_portal = new BoxShape3D();
        box_portal.Size = new Vector3((door_w + 5.8f), (door_h + 4.2f), (door_d + 1.6f));
        col_portal.Shape = box_portal;
        col_portal.Position = new Vector3(0.0f, 6.8f, -0.65f);
        static_body.AddChild(col_portal);
        foreach (Variant _it19 in new GArray { -1.0f, 1.0f })
        {
            float side_f = VFloat(_it19);
            string sfx = ((side_f < 0.0f) ? "L" : "R");
            CollisionShape3D col_flank = new CollisionShape3D();
            col_flank.Name = Format("CliffFlankCollider_%s", sfx);
            BoxShape3D box_flank = new BoxShape3D();
            box_flank.Size = new Vector3(9.4f, 15.0f, 4.6f);
            col_flank.Shape = box_flank;
            col_flank.Position = new Vector3((side_f * 9.8f), 6.6f, -1.40f);
            col_flank.Rotation = new Vector3(0.0f, (-side_f * deg_to_rad(8.0f)), 0.0f);
            static_body.AddChild(col_flank);
            CollisionShape3D col_torch = new CollisionShape3D();
            col_torch.Name = Format("TorchPedestalCollider_%s", sfx);
            CylinderShape3D cyl_torch = new CylinderShape3D();
            cyl_torch.Radius = 0.92f;
            cyl_torch.Height = 5.0f;
            col_torch.Shape = cyl_torch;
            col_torch.Position = new Vector3((side_f * torch_x_abs), 2.1f, torch_z);
            static_body.AddChild(col_torch);
            CollisionShape3D col_bridge = new CollisionShape3D();
            col_bridge.Name = Format("TorchRootBridge_%s", sfx);
            BoxShape3D box_bridge = new BoxShape3D();
            box_bridge.Size = new Vector3(1.84f, 5.0f, 1.85f);
            col_bridge.Shape = box_bridge;
            col_bridge.Position = new Vector3((side_f * torch_x_abs), 2.1f, 1.45f);
            static_body.AddChild(col_bridge);
        }
        door_root.AddChild(static_body);
    }

    public void _build_reverb_zones()
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        StringName bus_name = new StringName("CaveReverb");
        int idx = AudioServer.GetBusIndex(bus_name);
        if ((idx < 0))
        {
            AudioServer.AddBus();
            idx = (AudioServer.BusCount - 1);
            AudioServer.SetBusName(idx, bus_name.ToString());
            AudioServer.SetBusSend(idx, new StringName("Master"));
            AudioEffectReverb rev = new AudioEffectReverb();
            rev.RoomSize = 0.82f;
            rev.Damping = 0.45f;
            rev.Wet = 0.42f;
            AudioServer.AddBusEffect(idx, rev);
        }
        _reverb_bus_idx = idx;
        GArray zones = new GArray { new GArray { "HallReverbZone", new Vector3(-60.0f, 28.0f, 72.0f), new Vector3(72.0f, 34.0f, 48.0f), 0.45f }, new GArray { "GrottoReverbZone", new Vector3(-16.0f, 19.0f, 82.0f), new Vector3(44.0f, 16.0f, 44.0f), 0.32f }, new GArray { "AtriumReverbZone", new Vector3(38.0f, 13.0f, 112.0f), new Vector3(36.0f, 18.0f, 42.0f), 0.42f }, new GArray { "LakeReverbZone", new Vector3(-5.0f, 14.0f, 178.0f), new Vector3(132.0f, 26.0f, 114.0f), 0.58f }, new GArray { "VaultSanctumReverbZone", new Vector3(-179.0f, 10.0f, 71.0f), new Vector3(44.0f, 22.0f, 40.0f), 0.44f } };
        Node3D rz_parent = new Node3D();
        rz_parent.Name = "CaveReverbZones";
        AddChild(rz_parent);
        foreach (Variant _it20 in zones)
        {
            GArray z = VArr(_it20);
            Area3D a = new Area3D();
            a.Name = str(z[0]);
            a.ReverbBusEnabled = true;
            a.ReverbBusName = bus_name;
            a.ReverbBusAmount = VFloat(z[3]);
            a.Monitoring = false;
            a.Monitorable = false;
            a.Position = CaveLayout.to_world(VVec3(z[1]));
            CollisionShape3D b_cs = new CollisionShape3D();
            BoxShape3D box = new BoxShape3D();
            box.Size = VVec3(z[2]);
            b_cs.Shape = box;
            a.AddChild(b_cs);
            rz_parent.AddChild(a);
        }
    }
}
