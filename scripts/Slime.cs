using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class Slime : Node3D
{
    [Signal] public delegate void pokedEventHandler(Vector3 local_point, Vector3 impulse);
    [Signal] public delegate void diedEventHandler(string reason);
    public enum Role
    {
        PLAYER,
        FOLLOWER,
        ROAMER,
    }
    public enum PassageState
    {
        OPEN,
        APPROACHING,
        ENTERING,
        INSIDE,
        EXITING,
    }
    public const float LIQUID_BLEND_RATE = 2.8f;
    public const int LAYER_TERRAIN = 1;
    public const int LAYER_SLIMES = 2;
    public const int LAYER_OBSTACLES = 4;
    public static readonly int LAYER_SOLID = ((LAYER_TERRAIN | LAYER_OBSTACLES) | LAYER_SLIMES);
    public static PackedScene _slime_scene = null;
    public static List<SphereMesh> _lod_meshes = new List<SphereMesh>();
    [Export]
    public Role role = Role.PLAYER;
    [Export]
    public SlimeTuning tuning;
    [ExportGroup("LOD & Mesh Optimization")]
    [Export]
    public float lod_far_distance = 18.0f;
    [Export]
    public float lod_small_scale = 0.22f;
    [ExportGroup("Mitosis & Fission Shape")]
    [Export(PropertyHint.Range, "0.1,0.95,0.01")]
    public float split_snap = 0.68f;
    [Export(PropertyHint.Range, "0.05,0.8,0.01")]
    public float split_neck_ratio = 0.32f;
    [Export]
    public Godot.Collections.Array<float> split_angles = new Godot.Collections.Array<float> { 0.0f, 30.0f, -30.0f, 60.0f, -60.0f, 90.0f, -90.0f, 135.0f, -135.0f, 180.0f };
    [ExportGroup("Nodes")]
    [Export]
    public MeshInstance3D body;
    [Export]
    public Camera3D camera;
    [Export]
    public MeshInstance3D floor_mesh;
    [Export]
    public SlimeProps props;
    [ExportGroup("Agent")]
    [Export]
    public float start_scale = 0.36f;
    [Export]
    public Slime target_leader = null;
    [ExportGroup("Developer Mode")]
    [Export]
    public bool dev_mode = false;
    [Export]
    public bool dev_fly = true;
    [Export]
    public bool dev_noclip = true;
    [Export]
    public float dev_speed = 32.0f;
    public static readonly GArray DEV_SPEED_STEPS = new GArray { 8.0f, 16.0f, 32.0f, 64.0f, 128.0f, 240.0f, 420.0f };
    public SlimeShapeModel model;
    public SlimeMotor motor;
    public float slime_scale = 1.0f;
    public float target_scale = 1.0f;
    public float speed01 = 0.0f;
    public float liquid_amt = 0.0f;
    public float height_ratio = 1.0f;
    public float squeeze_k = 1.0f;
    public float squeeze_v = 0.0f;
    public Vector3 sq_dir = new Vector3(1.0f, 0.0f, 0.0f);
    public float sq_target = 1.0f;
    public string expansion_blocked = "";
    public float cur_max = 3.0f;
    public float calm = 0.0f;
    public float touch_time = -10.0f;
    public float splat_x = 0.0f;
    public float splat_v = 0.0f;
    public float spread_x = 0.0f;
    public float spread_v = 0.0f;
    public float sharp_amt = 0.0f;
    public float contact_r = 2.15f;
    public Vector3 impact_dir = new Vector3(0.0f, 0.0f, 1.0f);
    public float press_amt = 0.0f;
    public bool is_charging_jump = false;
    public float jump_charge = 0.0f;
    public float _coyote_timer = 0.0f;
    public float _jump_buffer_timer = 0.0f;
    public bool _air_leap_active = false;
    public float _ai_hop_block_timer = 0.0f;
    public float _ai_hop_cooldown = 0.0f;
    public Vector2 cur_gap_center = Vector2.Zero;
    public float cur_gap_w = INF;
    public Vector2 cur_gap_dir = Vector2.Zero;
    public GDict _passage = new GDict();
    public PassageState passage_state = PassageState.OPEN;
    public GDict _passage_session = new GDict();
    public float _passage_cooldown = 0.0f;
    public static readonly StringName SN_IMPULSE_TIME = new StringName("uImpulseTime");
    public static readonly StringName SN_IMPULSE2_TIME = new StringName("uImpulse2Time");
    public static readonly StringName SN_IMPULSE2_POS = new StringName("uImpulse2Pos");
    public static readonly StringName SN_IMPULSE2_VECTOR = new StringName("uImpulse2Vector");
    public static readonly StringName SN_MOVE_DIR = new StringName("uMoveDir");
    public static readonly StringName SN_MOVE_AMT = new StringName("uMoveAmt");
    public static readonly StringName SN_CRAWL = new StringName("uCrawl");
    public static readonly StringName SN_LEAN = new StringName("uLean");
    public static readonly StringName SN_SPLAT = new StringName("uSplat");
    public static readonly StringName SN_SPREAD = new StringName("uSpread");
    public static readonly StringName SN_RIPPLE_INTENSITY = new StringName("uRippleIntensity");
    public static readonly StringName SN_FACING = new StringName("uFacing");
    public static readonly StringName SN_BLINK = new StringName("uBlink");
    public static readonly StringName SN_LIQUID = new StringName("uLiquid");
    public static readonly StringName SN_LIQUID_HEIGHT = new StringName("uLiquidHeight");
    public static readonly StringName SN_LIQUID_SPREAD = new StringName("uLiquidSpread");
    public static readonly StringName SN_SQUEEZE_DIR = new StringName("uSqueezeDir");
    public static readonly StringName SN_SKIN_LOCAL = new StringName("uSkinLocal");
    public static readonly StringName SN_WATER_SUBMERSION = new StringName("uWaterSubmersion");
    public static readonly StringName SN_WATER_Y = new StringName("uWaterY");
    public static readonly StringName SN_WETNESS = new StringName("uWetness");
    public static readonly StringName SN_WATER_VEL = new StringName("uWaterVel");
    public static readonly StringName SN_REF_RADIUS = new StringName("uRefRadius");
    public static readonly StringName SN_MELT = new StringName("uMelt");
    public static readonly StringName SN_SHADER_LOD = new StringName("uShaderLOD");
    public static readonly StringName SN_IMPULSE_POS = new StringName("uImpulsePos");
    public static readonly StringName SN_IMPULSE_VECTOR = new StringName("uImpulseVector");
    public static readonly StringName SN_DRAPE_AMT = new StringName("uDrapeAmt");
    public static readonly StringName SN_SPLIT_AMT = new StringName("uSplitAmt");
    public static readonly StringName SN_SPLIT_DIR = new StringName("uSplitDir");
    public static readonly StringName SN_SPLIT_NECK_RADIUS = new StringName("uSplitNeckRadius");
    public static readonly StringName SN_SPLIT_PARTNER_LOCAL = new StringName("uSplitPartnerLocal");
    public static readonly StringName SN_NOISE_TEX = new StringName("uNoiseTex");
    public static readonly StringName SN_HAS_NOISE_TEX = new StringName("uHasNoiseTex");
    public Variant engulf_target = default(Variant);
    public float engulf_progress = 0.0f;
    public GArray _solid_dent_props = new GArray();
    public bool is_fissioning = false;
    public float fission_timer = 0.0f;
    public Vector3 fission_fwd = Vector3.Forward;
    public float fission_start_scale = 1.0f;
    public float fission_target_scale = 1.0f;
    public bool _fission_snapped = false;
    public float fission_d_snap = 0.0f;
    public float fission_parent_share = 0.0f;
    public float fission_back_done = 0.0f;
    public bool is_budding = false;
    public float bud_timer = 0.0f;
    public Slime bud_parent = null;
    public float bud_target_scale = 1.0f;
    public Vector3 bud_fwd = Vector3.Forward;
    public float bud_start_scale = 1.0f;
    public float bud_sep = 0.0f;
    public float bud_d0 = 0.0f;
    public float bud_d_snap = 0.0f;
    public bool bud_growth_blocked = false;
    public bool _bud_snapped = false;
    public bool _bud_clear = false;
    public bool is_merging = false;
    public Slime merge_target = null;
    public float merge_timer = 0.0f;
    public float merge_source_scale = 1.0f;
    public bool _has_merged = false;
    public List<GDict> breadcrumbs = new List<GDict>();
    public float _breadcrumb_timer = 0.0f;
    public GArray inside_props = new GArray();
    public GArray pressing_props = new GArray();
    public float _ai_roam_timer = 0.0f;
    public float _ai_recovery_timer = 0.0f;
    public Vector3 _ai_target_pos = Vector3.Zero;
    public float _ai_stuck_timer = 0.0f;
    public Vector3 _ai_last_pos = Vector3.Zero;
    public RandomNumberGenerator _rng = new RandomNumberGenerator();
    public bool _following_flatten = false;
    public float _follower_stuck_timer = 0.0f;
    public float _follower_sidestep_timer = 0.0f;
    public Vector3 _follower_sidestep_target = Vector3.Zero;
    public float _roamer_wall_block_timer = 0.0f;
    public int follower_slot_index = 0;
    public bool _is_sleeping = false;
    public int _lod_level = -1;
    public float _lod_timer = 0.0f;
    public ShaderMaterial _mat;
    public GDict _shader_param_cache = new GDict();
    public float _time = 0.0f;
    public float _impulse_time = 10.0f;
    public float _impulse2_time = 10.0f;
    public Vector3 _crawl_dir = new Vector3(0.0f, 0.0f, 1.0f);
    public float _crawl_phase = 0.0f;
    public float _facing_yaw = 0.0f;
    public Vector3 _lean = Vector3.Zero;
    public Vector3 _lean_vel = Vector3.Zero;
    public Vector3 _velocity_cache = Vector3.Zero;
    public Vector3 pre_move_velocity = Vector3.Zero;
    public GArray _safe_posture = new GArray();
    public Vector3 _prev_global_pos = Vector3.Zero;
    public float _prev_scale = 1.0f;
    public Vector3 _visual_up = Vector3.Up;
    public StaticBody3D _proxy;
    public CollisionShape3D _proxy_cs;
    public MeshInstance3D _core_mesh;
    public static SphereMesh _core_sphere_mesh;
    public static StandardMaterial3D _core_material;
    public static ImageTexture3D _noise_tex_3d = null;

    public static ImageTexture3D _get_noise_tex_3d()
    {
        if ((_noise_tex_3d != null))
        {
            return _noise_tex_3d;
        }
        const int SZ = 32;
        FastNoiseLite n1 = new FastNoiseLite();
        n1.Seed = 4099;
        n1.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        n1.FractalType = FastNoiseLite.FractalTypeEnum.None;
        n1.Frequency = 0.085f;
        FastNoiseLite n2 = new FastNoiseLite();
        n2.Seed = 8191;
        n2.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        n2.FractalType = FastNoiseLite.FractalTypeEnum.None;
        n2.Frequency = 0.11f;
        List<Image> slices1 = new List<Image>(n1.GetSeamlessImage3D(SZ, SZ, SZ));
        List<Image> slices2 = new List<Image>(n2.GetSeamlessImage3D(SZ, SZ, SZ));
        if (((slices1.Count == SZ) && (slices2.Count == SZ)))
        {
            List<Image> rg_slices = new List<Image>();
            ResizeList(rg_slices, SZ);
            int px_count = (SZ * SZ);
            for (int z = 0; z < SZ; z++)
            {
                Byte[] b1 = slices1[z].GetData();
                Byte[] b2 = slices2[z].GetData();
                var rg = new List<byte>();
                ResizeList(rg, (px_count * 2));
                for (int i = 0; i < px_count; i++)
                {
                    rg[(i * 2)] = b1[i];
                    rg[((i * 2) + 1)] = b2[i];
                }
                rg_slices[z] = Image.CreateFromData(SZ, SZ, false, Image.Format.Rg8, rg.ToArray());
            }
            ImageTexture3D tex = new ImageTexture3D();
            if ((tex.Create(Image.Format.Rg8, SZ, SZ, SZ, false, ToGodotTypedArray(rg_slices)) == Error.Ok))
            {
                _noise_tex_3d = tex;
            }
        }
        return _noise_tex_3d;
    }
    public long _verified_key = -1L;
    public Slime fission_clone = null;
    public int _dev_speed_idx = 2;
    public float _swim_ripple_timer = 0.0f;
    public bool is_dead = false;
    public float sea_darkness = 0.0f;
    public string death_reason = "";
    public Vector3 _last_safe_pos = Vector3.Zero;
    public Node _terrain_ref = null;
    public bool _sea_warned = false;
    public Vector2 virtual_move = Vector2.Zero;
    public bool virtual_jump_pressed = false;
    public bool virtual_run_pressed = false;
    public bool _prev_virtual_jump = false;
    public float _last_web_toast_t = -999.0f;
    public float _combat_hit_cd = 0.0f;
    public float _slam_bounce_cd = 0.0f;
    public float time
    {
        get
        {
            return _time;
        }
    }
    private Vector3 __prop_velocity;
    public Vector3 velocity
    {
        get
        {
            return ((motor != null) ? motor.velocity : _velocity_cache);
        }
        set
        {
            if ((motor != null))
            {
                motor.velocity = value;
            }
            else
            {
                _velocity_cache = value;
            }
        }
    }

    public float get_volume()
    {
        return (tuning.volume_per_scale_cubed() * pow(target_scale, 3.0f));
    }

    public void set_volume(float v)
    {
        target_scale = pow((maxf(v, 0.0f) / tuning.volume_per_scale_cubed()), (1.0f / 3.0f));
    }

    public void add_volume(float delta)
    {
        set_volume((get_volume() + delta));
    }

    public void _prepare_for_pool()
    {
        _is_sleeping = true;
        is_merging = false;
        merge_target = null;
        Visible = false;
        if ((_proxy != null))
        {
            _proxy.CollisionLayer = (uint)(0);
        }
        ProcessMode = Node.ProcessModeEnum.Disabled;
    }

    public void _activate_from_pool()
    {
        ProcessMode = Node.ProcessModeEnum.Inherit;
        Visible = true;
        if ((body != null))
        {
            body.Position = Vector3.Zero;
            body.Scale = Vector3.One;
        }
        if ((_proxy != null))
        {
            _proxy.CollisionLayer = (uint)(LAYER_SLIMES);
        }
        is_fissioning = false;
        fission_timer = 0.0f;
        fission_clone = null;
        _fission_snapped = false;
        fission_d_snap = 0.0f;
        fission_parent_share = 0.0f;
        fission_back_done = 0.0f;
        is_budding = false;
        bud_timer = 0.0f;
        bud_parent = null;
        bud_growth_blocked = false;
        bud_d0 = 0.0f;
        bud_d_snap = 0.0f;
        _bud_snapped = false;
        _bud_clear = false;
        is_merging = false;
        merge_target = null;
        merge_timer = 0.0f;
        _has_merged = false;
        liquid_amt = 0.0f;
        height_ratio = 1.0f;
        squeeze_k = 1.0f;
        squeeze_v = 0.0f;
        sq_target = 1.0f;
        sq_dir = model.axis;
        expansion_blocked = "";
        breadcrumbs.Clear();
        _breadcrumb_timer = 0.0f;
        inside_props.Clear();
        pressing_props.Clear();
        _passage.Clear();
        _passage_session.Clear();
        _passage_cooldown = 0.0f;
        cur_gap_w = INF;
        cur_gap_center = Vector2.Zero;
        cur_gap_dir = Vector2.Zero;
        engulf_target = default(Variant);
        engulf_progress = 0.0f;
        _ai_roam_timer = 0.0f;
        _ai_recovery_timer = 0.0f;
        _ai_target_pos = Vector3.Zero;
        _ai_stuck_timer = 0.0f;
        _ai_last_pos = GlobalPosition;
        _following_flatten = false;
        _follower_stuck_timer = 0.0f;
        _follower_sidestep_timer = 0.0f;
        _follower_sidestep_target = Vector3.Zero;
        _roamer_wall_block_timer = 0.0f;
        follower_slot_index = 0;
        _time = 0.0f;
        _impulse_time = 10.0f;
        _impulse2_time = 10.0f;
        _crawl_dir = new Vector3(0.0f, 0.0f, 1.0f);
        _crawl_phase = 0.0f;
        _lean = Vector3.Zero;
        _lean_vel = Vector3.Zero;
        speed01 = 0.0f;
        press_amt = 0.0f;
        calm = 0.0f;
        cur_max = tuning.walk_speed;
        touch_time = -10.0f;
        splat_x = 0.0f;
        splat_v = 0.0f;
        spread_x = 0.0f;
        spread_v = 0.0f;
        sharp_amt = 0.0f;
        contact_r = 2.15f;
        impact_dir = new Vector3(0.0f, 0.0f, 1.0f);
        _velocity_cache = Vector3.Zero;
        _is_sleeping = false;
        _lod_level = -1;
        _lod_timer = 0.0f;
        _safe_posture.Clear();
        _verified_key = -1;
        motor.velocity = Vector3.Zero;
        motor.vertical_vel = 0.0f;
        motor.impact_speed = 0.0f;
        motor.last_sweep_fraction = 1.0f;
        motor.contact_normals.Clear();
        motor.contact_bodies.Clear();
        motor.on_ground = true;
        motor.ground_body = null;
        motor.support_y = tuning.floor_y;
        _shader_param_cache.Clear();
        _reset_array_uniforms();
        set_shader_param(SN_REF_RADIUS, tuning.reference_radius);
        set_shader_param(SN_SPLIT_AMT, 0.0f);
        set_shader_param(SN_SPLIT_NECK_RADIUS, 0.0f);
        set_shader_param(SN_SPLIT_PARTNER_LOCAL, Vector3.Zero);
    }

    public Camera3D get_active_camera()
    {
        if (is_instance_valid(camera))
        {
            return camera;
        }
        Viewport vp = GetViewport();
        if ((vp != null))
        {
            Camera3D cam = vp.GetCamera3D();
            if (is_instance_valid(cam))
            {
                camera = cam;
                return cam;
            }
        }
        Camera3D rig_cam = (GetNodeOrNull("../CameraRig/Camera3D") as Camera3D);
        if (is_instance_valid(rig_cam))
        {
            camera = rig_cam;
            return rig_cam;
        }
        return null;
    }

    public override void _Ready()
    {
        if (role == Role.PLAYER && !IsInGroup("player_slime"))
        {
            AddToGroup("player_slime");
        }
        if ((tuning == null))
        {
            tuning = (GD.Load("res://resources/slime_tuning.tres") as SlimeTuning);
        }
        if ((camera == null))
        {
            camera = get_active_camera();
        }
        if ((floor_mesh == null))
        {
            floor_mesh = (GetNodeOrNull("../Floor") as MeshInstance3D);
        }
        if ((props == null))
        {
            props = (GetNodeOrNull("../Ecosystem") as SlimeProps);
        }
        if (((body != null) && (body.MaterialOverride is ShaderMaterial)))
        {
            _mat = (body.MaterialOverride.Duplicate() as ShaderMaterial);
            body.MaterialOverride = _mat;
            set_shader_param(SN_MELT, tuning.melt);
            set_shader_param(SN_REF_RADIUS, tuning.reference_radius);
            ImageTexture3D ntex = _get_noise_tex_3d();
            if ((ntex != null))
            {
                set_shader_param(SN_NOISE_TEX, ntex);
                set_shader_param(SN_HAS_NOISE_TEX, 1.0f);
            }
            _reset_array_uniforms();
        }
        if (!(is_budding))
        {
            slime_scale = start_scale;
            target_scale = start_scale;
            _facing_yaw = tuning.start_facing;
        }
        else if ((target_scale <= 0.0f))
        {
            target_scale = start_scale;
        }
        model = new SlimeShapeModel();
        model.configure(tuning);
        motor = new SlimeMotor();
        motor.setup(this, model, tuning);
        motor.velocity = _velocity_cache;
        _resolve_model(0.0f, 1.0f, 1.0f);
        sq_dir = model.axis;
        float start_surface_y = 1.25f;
        Node terrain_node = GetNodeOrNull("../TerrainScene");
        if (((terrain_node != null) && terrain_node.HasMethod("sample_spawn_floor_y")))
        {
            float est_foot_y = (GlobalPosition.Y - (model.rest_half_height * slime_scale));
            start_surface_y = (float)(((TerrainScene)terrain_node).sample_spawn_floor_y(GlobalPosition.X, GlobalPosition.Z, est_foot_y));
        }
        else if (((terrain_node != null) && terrain_node.HasMethod("sample_height")))
        {
            start_surface_y = ((TerrainScene)terrain_node).sample_height(GlobalPosition.X, GlobalPosition.Z);
        }
        else
        {
            PhysicsDirectSpaceState3D space = (IsInsideTree() ? GetWorld3D().DirectSpaceState : null);
            if ((space != null))
            {
                PhysicsRayQueryParameters3D ray = new PhysicsRayQueryParameters3D();
                ray.From = new Vector3(GlobalPosition.X, 30.0f, GlobalPosition.Z);
                ray.To = new Vector3(GlobalPosition.X, tuning.floor_y, GlobalPosition.Z);
                ray.CollisionMask = (uint)(LAYER_OBSTACLES);
                GDict hit = space.IntersectRay(ray);
                if (!((hit.Count == 0)))
                {
                    start_surface_y = (VVec3(hit["position"])).Y;
                }
            }
        }
        GlobalPosition = GlobalPosition with { Y = ((start_surface_y + tuning.skin) + (model.rest_half_height * slime_scale)) };
        motor.support_y = start_surface_y;
        motor.on_ground = true;
        model.set_foot((GlobalPosition + new Vector3(0.0f, (-model.rest_half_height * slime_scale), 0.0f)));
        _apply_transform();
        _setup_proxy();
        _setup_core_visual();
        _prev_global_pos = GlobalPosition;
        _prev_scale = slime_scale;
        _last_safe_pos = GlobalPosition;
        if ((props != null))
        {
            _rng.Seed = (ulong)(props.next_slime_seed());
            props.register_slime(this);
        }
    }

    public override void _ExitTree()
    {
        if (((props != null) && is_instance_valid(props)))
        {
            props.unregister_slime(this);
        }
    }

    public void _setup_core_visual()
    {
        if ((body == null))
        {
            return;
        }
        if ((_core_sphere_mesh == null))
        {
            _core_sphere_mesh = new SphereMesh();
            _core_sphere_mesh.Radius = 1.0f;
            _core_sphere_mesh.Height = 2.0f;
            _core_sphere_mesh.RadialSegments = 24;
            _core_sphere_mesh.Rings = 12;
        }
        if ((_core_material == null))
        {
            _core_material = new StandardMaterial3D();
            _core_material.AlbedoColor = new Color(0.10f, 0.50f, 0.90f, 1.0f);
            _core_material.EmissionEnabled = true;
            _core_material.Emission = new Color(0.22f, 0.85f, 1.0f, 1.0f);
            _core_material.EmissionEnergyMultiplier = 0.70f;
            _core_material.Roughness = 0.20f;
            _core_material.Metallic = 0.12f;
        }
        _core_mesh = new MeshInstance3D();
        _core_mesh.Name = "CoreSphere";
        _core_mesh.Mesh = _core_sphere_mesh;
        _core_mesh.MaterialOverride = _core_material;
        _core_mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        body.AddChild(_core_mesh);
        _sync_core_visual();
    }

    public void _sync_core_visual()
    {
        if (((_core_mesh == null) || (model == null)))
        {
            return;
        }
        float s = maxf(slime_scale, 1e-4f);
        float rxz = (model.core_sphere_radius() / s);
        _core_mesh.Position = Vector3.Zero;
        _core_mesh.Scale = new Vector3(rxz, rxz, rxz);
    }

    public void _setup_proxy()
    {
        _proxy = new StaticBody3D();
        _proxy.Name = "SlimeProxy";
        _proxy.TopLevel = true;
        _proxy.CollisionLayer = (uint)(LAYER_SLIMES);
        _proxy.CollisionMask = (uint)(0);
        _proxy_cs = new CollisionShape3D();
        _proxy_cs.Shape = model.shape;
        _proxy.AddChild(_proxy_cs);
        AddChild(_proxy);
        _sync_proxy();
    }

    public void _resolve_model(float p_liquid = -1.0f, float p_height_ratio = -1.0f, float p_squeeze = -1.0f)
    {
        float liq = ((p_liquid < 0.0f) ? liquid_amt : p_liquid);
        float hr = ((p_height_ratio < 0.0f) ? height_ratio : p_height_ratio);
        float sq = ((p_squeeze < 0.0f) ? squeeze_k : p_squeeze);
        if (model.resolve(slime_scale, liq, hr, sq, sq_dir))
        {
            _verified_key = -1;
            if ((_proxy_cs != null))
            {
                _proxy_cs.Shape = model.shape;
            }
        }
        _sync_core_visual();
    }

    public void _sync_proxy()
    {
        if (((_proxy == null) || (model == null)))
        {
            return;
        }
        Vector3 foot = (GlobalPosition + new Vector3(0.0f, (-model.rest_half_height * model.scale), 0.0f));
        model.set_foot(foot);
        _proxy.GlobalTransform = new Transform3D(Basis.Identity, foot);
    }

    public Rid get_proxy_rid()
    {
        return ((_proxy != null) ? _proxy.GetRid() : new Rid());
    }

    public static SphereMesh _lod_mesh(int level)
    {
        if ((_lod_meshes.Count == 0))
        {
            SphereMesh hi = new SphereMesh();
            hi.Radius = 1.6f;
            hi.Height = 3.2f;
            hi.RadialSegments = 28;
            hi.Rings = 20;
            SphereMesh lo = new SphereMesh();
            lo.Radius = 1.6f;
            lo.Height = 3.2f;
            lo.RadialSegments = 16;
            lo.Rings = 12;
            _lod_meshes = new List<SphereMesh> { hi, lo };
        }
        return _lod_meshes[clampi(level, 0, (_lod_meshes.Count - 1))];
    }
    public bool force_low_lod = false;

    public void _update_lod(float dt)
    {
        if ((body == null))
        {
            return;
        }
        _lod_timer -= dt;
        if ((_lod_timer > 0.0f))
        {
            return;
        }
        _lod_timer = 0.5f;
        int level = 0;
        if (force_low_lod)
        {
            level = 1;
        }
        else if ((role != Role.PLAYER))
        {
            Camera3D cam = GetViewport().GetCamera3D();
            bool far = ((cam == null) || (cam.GlobalPosition.DistanceTo(GlobalPosition) > lod_far_distance));
            if ((far || (slime_scale < lod_small_scale)))
            {
                level = 1;
            }
        }
        if ((level == _lod_level))
        {
            return;
        }
        _lod_level = level;
        body.Mesh = _lod_mesh(level);
        set_shader_param(SN_SHADER_LOD, ((level == 1) ? 1.0f : 0.0f));
    }

    public void _refresh_exclusions()
    {
        List<Rid> rids = new List<Rid>();
        if ((_proxy != null))
        {
            rids.Add(_proxy.GetRid());
        }
        rids.AddRange(_exempt_rids());
        if ((props != null))
        {
            rids.AddRange(props.rids_edible_by(this));
        }
        motor.set_exclude(rids);
    }

    public List<Rid> _exempt_rids()
    {
        List<Rid> rids = new List<Rid>();
        if ((((is_budding && (bud_parent != null)) && is_instance_valid(bud_parent)) && !(((_bud_snapped && _bud_clear)))))
        {
            rids.Add(bud_parent.get_proxy_rid());
        }
        if ((((is_fissioning && (fission_clone != null)) && is_instance_valid(fission_clone)) && !(((fission_clone._bud_snapped && fission_clone._bud_clear)))))
        {
            rids.Add(fission_clone.get_proxy_rid());
        }
        if (((is_merging && (merge_target != null)) && is_instance_valid(merge_target)))
        {
            rids.Add(merge_target.get_proxy_rid());
        }
        if ((props != null))
        {
            foreach (Slime other in props.registered_slimes)
            {
                if (((other == this) || !(is_instance_valid(other))))
                {
                    continue;
                }
                if ((((other.is_merging && (other.merge_target == this))) || ((other.is_budding && (other.bud_parent == this)))))
                {
                    rids.Add(other.get_proxy_rid());
                }
            }
        }
        return rids;
    }

    public void _reset_array_uniforms()
    {
        if ((_mat == null))
        {
            return;
        }
        var zeros6 = new List<Vector3>();
        var small6 = new List<Vector3>();
        for (int i = 0; i < 6; i++)
        {
            zeros6.Add(Vector3.Zero);
            small6.Add(new Vector3(0.01f, 0.01f, 0.01f));
        }
        var zeros8 = new List<Vector3>();
        var small8 = new List<Vector3>();
        for (int i = 0; i < 8; i++)
        {
            zeros8.Add(Vector3.Zero);
            small8.Add(new Vector3(0.01f, 0.01f, 0.01f));
        }
        set_shader_param(new StringName("uEatPos"), Variant.From(zeros6.ToArray()));
        set_shader_param(new StringName("uEatParam"), Variant.From(zeros6.ToArray()));
        set_shader_param(new StringName("uBoxHalf"), Variant.From(small6.ToArray()));
        set_shader_param(new StringName("uActiveEatCount"), 0);
        set_shader_param(new StringName("uSolidPos"), Variant.From(zeros8.ToArray()));
        set_shader_param(new StringName("uSolidParam"), Variant.From(zeros8.ToArray()));
        set_shader_param(new StringName("uSolidHalf"), Variant.From(small8.ToArray()));
        set_shader_param(new StringName("uSolidDir"), Variant.From(zeros8.ToArray()));
        set_shader_param(new StringName("uActiveSolidCount"), 0);
        set_shader_param(new StringName("uDrapeAmt"), 0.0f);
        set_shader_param(new StringName("uSplitAmt"), 0.0f);
        set_shader_param(new StringName("uSplitNeckRadius"), 0.0f);
        set_shader_param(new StringName("uSplitPartnerLocal"), Vector3.Zero);
        set_shader_param(new StringName("uSqueeze"), 0.0f);
        set_shader_param(new StringName("uSqueezeLat"), 1.0f);
        set_shader_param(new StringName("uSqueezeLong"), 1.0f);
        set_shader_param(new StringName("uSqueezeHeight"), 1.0f);
        set_shader_param(new StringName("uGapLocal"), Vector3.Zero);
    }

    public bool _is_hud_menu_open()
    {
        if (!(IsInsideTree()))
        {
            return false;
        }
        Node hud = GetTree().GetFirstNodeInGroup("hud");
        return (((hud != null) && hud.HasMethod("is_menu_open")) && VBool(hud.Call("is_menu_open")));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (((role != Role.PLAYER) || is_dead))
        {
            return;
        }
        if (_is_hud_menu_open())
        {
            return;
        }
        if ((((@event is InputEventKey) && ((InputEventKey)@event).IsPressed()) && !(((InputEventKey)@event).IsEcho())))
        {
            InputEventKey kev = (((InputEventKey)@event) as InputEventKey);
            if ((((kev.Keycode == Key.F4) || (kev.Keycode == Key.Quoteleft)) || (kev.PhysicalKeycode == Key.Quoteleft)))
            {
                toggle_dev_mode();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (dev_mode)
            {
                if ((kev.Keycode == Key.N))
                {
                    toggle_dev_noclip();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                else if ((kev.Keycode == Key.V))
                {
                    toggle_dev_fly();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                else if ((((kev.Keycode == Key.Bracketright) || (kev.Keycode == Key.Equal)) || (kev.Keycode == Key.KpAdd)))
                {
                    adjust_dev_speed(1);
                    GetViewport().SetInputAsHandled();
                    return;
                }
                else if ((((kev.Keycode == Key.Bracketleft) || (kev.Keycode == Key.Minus)) || (kev.Keycode == Key.KpSubtract)))
                {
                    adjust_dev_speed(-1);
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
        }
        if ((dev_mode && (@event is InputEventMouseButton)))
        {
            InputEventMouseButton mb = (((InputEventMouseButton)@event) as InputEventMouseButton);
            if ((mb.IsPressed() && mb.AltPressed))
            {
                if ((mb.ButtonIndex == MouseButton.WheelUp))
                {
                    adjust_dev_speed(1);
                    GetViewport().SetInputAsHandled();
                    return;
                }
                else if ((mb.ButtonIndex == MouseButton.WheelDown))
                {
                    adjust_dev_speed(-1);
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
        }
        Camera3D cam = get_active_camera();
        if ((@event.IsActionPressed("slime_poke") && (cam != null)))
        {
            if ((@event is InputEventMouse mouseEv))
            {
                _try_poke(mouseEv.Position);
            }
            else if ((@event is InputEventScreenTouch))
            {
                _try_poke(((InputEventScreenTouch)@event).Position);
            }
            else
            {
                Viewport vp = GetViewport();
                if ((vp != null))
                {
                    _try_poke((vp.GetVisibleRect().Size * 0.5f));
                }
            }
        }
        else if (@event.IsActionPressed("split_follow"))
        {
            split_clone(Role.FOLLOWER);
        }
        else if (@event.IsActionPressed("split_roam"))
        {
            split_clone(Role.ROAMER);
        }
        else if (@event.IsActionPressed("merge_clones"))
        {
            merge_nearby_clones();
        }
    }

    public bool is_dev_fly_active()
    {
        return (((role == Role.PLAYER) && dev_mode) && dev_fly);
    }

    public bool is_dev_noclip_active()
    {
        return (((role == Role.PLAYER) && dev_mode) && dev_noclip);
    }

    public void toggle_dev_mode()
    {
        dev_mode = !(dev_mode);
        if (dev_mode)
        {
            _dev_speed_idx = clampi(_dev_speed_idx, 0, (DEV_SPEED_STEPS.Count - 1));
            dev_speed = VFloat(DEV_SPEED_STEPS[_dev_speed_idx]);
            motor.vertical_vel = 0.0f;
        }
        else
        {
            motor.vertical_vel = 0.0f;
            motor.velocity = (new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * 0.25f);
            _sync_proxy();
            if (IsInsideTree())
            {
                motor.update_support();
            }
        }
    }

    public void toggle_dev_fly()
    {
        dev_fly = !(dev_fly);
        motor.vertical_vel = 0.0f;
    }

    public void toggle_dev_noclip()
    {
        dev_noclip = !(dev_noclip);
        if ((!(dev_noclip) && IsInsideTree()))
        {
            _sync_proxy();
            motor.update_support();
        }
    }

    public void adjust_dev_speed(int step_delta)
    {
        _dev_speed_idx = clampi((_dev_speed_idx + step_delta), 0, (DEV_SPEED_STEPS.Count - 1));
        dev_speed = VFloat(DEV_SPEED_STEPS[_dev_speed_idx]);
    }

    public void _try_poke(Vector2 screen_pos)
    {
        Camera3D cam = get_active_camera();
        if (((cam == null) || (model == null)))
        {
            return;
        }
        Vector3 origin = cam.ProjectRayOrigin(screen_pos);
        Vector3 dir = cam.ProjectRayNormal(screen_pos);
        Vector3 center = model.center();
        Vector3 ax = model.axis;
        Vector3 perp = new Vector3(-ax.Z, 0.0f, ax.X);
        float sa = maxf(model.semi_a, 1e-3f);
        float sb = maxf(model.semi_b, 1e-3f);
        float sy = maxf((model.full_height * 0.5f), 1e-3f);
        Vector3 oc = (origin - center);
        float oa = (oc.Dot(ax) / sa);
        float ob = (oc.Dot(perp) / sb);
        float oy = (oc.Y / sy);
        float da = (dir.Dot(ax) / sa);
        float db = (dir.Dot(perp) / sb);
        float dy = (dir.Y / sy);
        float a = (((da * da) + (db * db)) + (dy * dy));
        float b = (((oa * da) + (ob * db)) + (oy * dy));
        float c = ((((oa * oa) + (ob * ob)) + (oy * oy)) - 1.0f);
        float disc = ((b * b) - (a * c));
        if ((disc < 0.0f))
        {
            return;
        }
        float sq = sqrt(disc);
        float t = (((-b - sq)) / maxf(a, 1e-6f));
        if ((t < 0.0f))
        {
            t = (((-b + sq)) / maxf(a, 1e-6f));
        }
        if ((t < 0.0f))
        {
            return;
        }
        Vector3 hit = (origin + (dir * t));
        Vector3 local_point = (((((hit - GlobalPosition)) / maxf(slime_scale, 1e-4f))).Normalized() * tuning.reference_radius);
        Vector3 push = (((hit - cam.GlobalPosition)).Normalized() * tuning.poke_strength);
        push.Y -= tuning.poke_downward;
        trigger_poke(local_point, push);
    }

    public void trigger_poke(Vector3 local_point, Vector3 impulse)
    {
        _impulse_time = 0.001f;
        if ((_mat != null))
        {
            set_shader_param(SN_IMPULSE_POS, local_point);
            set_shader_param(SN_IMPULSE_VECTOR, impulse);
        }
        EmitSignal(SignalName.poked, local_point, impulse);
    }

    public void trigger_poke2(Vector3 local_point, Vector3 impulse)
    {
        _impulse2_time = 0.001f;
        if ((_mat != null))
        {
            set_shader_param(SN_IMPULSE2_POS, local_point);
            set_shader_param(SN_IMPULSE2_VECTOR, impulse);
        }
    }

    public void set_shader_param(StringName param, Variant value)
    {
        if ((_mat == null))
        {
            return;
        }
        Variant prev = DGet(_shader_param_cache, param);
        if (((prev.VariantType != Variant.Type.Nil) && _same_param(prev, value)))
        {
            return;
        }
        _shader_param_cache[param] = value;
        _mat.SetShaderParameter(param, value);
    }

    public static bool _same_param(Variant a, Variant b)
    {
        if ((@typeof(a) != @typeof(b)))
        {
            return false;
        }
        Variant.Type _m1 = @typeof(a);
        if (_m1 == Variant.Type.Float)
        {
            return is_equal_approx(VFloat(a), VFloat(b));
        }
        else if (_m1 == Variant.Type.Vector3)
        {
            return (VVec3(a)).IsEqualApprox(VVec3(b));
        }
        else if (_m1 == Variant.Type.Vector2)
        {
            return (VVec2(a)).IsEqualApprox(VVec2(b));
        }
        else if (_m1 == Variant.Type.Color)
        {
            return (VColor(a)).IsEqualApprox(VColor(b));
        }
        else
        {
            return VariantEquals(a, b);
        }
    }

    public Vector3 get_visual_position()
    {
        if (!(IsInsideTree()))
        {
            return Position;
        }
        if ((_prev_global_pos.DistanceSquaredTo(GlobalPosition) > 400.0f))
        {
            return GlobalPosition;
        }
        return _prev_global_pos.Lerp(GlobalPosition, (float)(Engine.GetPhysicsInterpolationFraction()));
    }

    public override void _Process(double _delta_d)
    {
        float _delta = (float)_delta_d;
        if ((body == null))
        {
            return;
        }
        double f = Engine.GetPhysicsInterpolationFraction();
        Vector3 interp_pos = get_visual_position();
        float s = lerpf(_prev_scale, slime_scale, f);
        float dt_vis = clampf(_delta, 0.0f, 0.1f);
        if (((_visual_up.LengthSquared() < 1e-6f) || !(_visual_up.IsFinite())))
        {
            _visual_up = Vector3.Up;
        }
        else
        {
            _visual_up = _visual_up.Normalized();
        }
        Vector3 target_up = Vector3.Up;
        if ((((motor != null) && motor.in_water) && (motor.water_submersion > 0.08f)))
        {
            Vector2 spd_xz = new Vector2(motor.velocity.X, motor.velocity.Z);
            float spd_len = spd_xz.Length();
            Vector3 bob_tilt = (new Vector3((sin(((_time * 2.35f) + (interp_pos.Z * 0.55f))) * 0.042f), 0.0f, (cos(((_time * 2.05f) + (interp_pos.X * 0.50f))) * 0.042f)) * motor.water_submersion);
            Vector3 pitch_back = ((spd_len > 0.25f) ? (new Vector3(-spd_xz.X, 0.0f, -spd_xz.Y).Normalized() * clampf((spd_len * 0.015f), 0.0f, 0.085f)) : Vector3.Zero);
            Vector3 cand = ((Vector3.Up + bob_tilt) + pitch_back);
            target_up = ((cand.LengthSquared() > 1e-6f) ? cand.Normalized() : Vector3.Up);
        }
        else if (((((motor != null) && motor.on_ground) && motor.ground_normal.IsFinite()) && (motor.ground_normal.Y > 0.3f)))
        {
            target_up = motor.ground_normal.Normalized();
        }
        Vector3 blended_up = _visual_up.Lerp(target_up, (1.0f - exp((-14.0f * dt_vis))));
        _visual_up = ((blended_up.LengthSquared() > 1e-6f) ? blended_up.Normalized() : target_up);
        float d_up = clampf(Vector3.Up.Dot(_visual_up), -1.0f, 1.0f);
        Quaternion rot_q = Quaternion.Identity;
        if ((d_up > 0.9999f))
        {
            rot_q = Quaternion.Identity;
        }
        else if ((d_up < -0.9999f))
        {
            rot_q = new Quaternion(Vector3.Right, PI);
        }
        else
        {
            Vector3 raw_axis = Vector3.Up.Cross(_visual_up);
            if ((raw_axis.LengthSquared() > 1e-8f))
            {
                Vector3 axis = raw_axis.Normalized();
                if (axis.IsNormalized())
                {
                    rot_q = new Quaternion(axis, acos(d_up)).Normalized();
                }
            }
        }
        float foot_offset = ((((model != null) ? model.rest_half_height : 1.28f)) * s);
        Vector3 visual_foot = (interp_pos - new Vector3(0.0f, foot_offset, 0.0f));
        body.GlobalPosition = (visual_foot + (_visual_up * foot_offset));
        body.Basis = new Basis(rot_q).Orthonormalized().Scaled((Vector3.One * ((s / maxf(slime_scale, 1e-4f)))));
        if ((((props != null) && !(_is_sleeping)) && !((_solid_dent_props.Count == 0))))
        {
            props._update_solid_uniforms_visual(this);
        }
    }

    public override void _PhysicsProcess(double _delta_d)
    {
        float delta = (float)_delta_d;
        _prev_global_pos = GlobalPosition;
        _prev_scale = slime_scale;
        float dt = delta;
        _time += dt;
        _combat_hit_cd = maxf(0.0f, (_combat_hit_cd - dt));
        _slam_bounce_cd = maxf(0.0f, (_slam_bounce_cd - dt));
        _impulse_time = minf((_impulse_time + dt), 4.0f);
        _impulse2_time = minf((_impulse2_time + dt), 4.0f);
        expansion_blocked = "";
        if (((role == Role.PLAYER) && is_dead))
        {
            motor.velocity = Vector3.Zero;
            motor.vertical_vel = 0.0f;
            _update_presentation(dt);
            _tick_props(dt);
            return;
        }
        if (is_merging)
        {
            _tick_merge(dt);
            return;
        }
        if (is_budding)
        {
            _tick_budding(dt);
            _tick_props(dt);
            return;
        }
        if (is_fissioning)
        {
            _tick_fission(dt);
            _tick_props(dt);
            return;
        }
        Vector3 desired = Vector3.Zero;
        Role _m2 = role;
        if (_m2 == Role.PLAYER)
        {
            desired = _process_player_input();
        }
        else if (_m2 == Role.FOLLOWER)
        {
            desired = _process_follower_ai(dt);
        }
        else if (_m2 == Role.ROAMER)
        {
            desired = _process_roamer_ai(dt);
        }
        _update_lod(dt);
        if (_can_sleep(desired))
        {
            if (!(_is_sleeping))
            {
                _is_sleeping = true;
                motor.velocity = Vector3.Zero;
                _update_presentation(dt);
            }
            _tick_props(dt);
            return;
        }
        _is_sleeping = false;
        _refresh_exclusions();
        if (((role == Role.PLAYER) && dev_mode))
        {
            _tick_dev_movement(dt);
            return;
        }
        motor.want_run_swim = ((((role == Role.PLAYER) && ((Input.IsActionPressed("run") || virtual_run_pressed))) && (desired.LengthSquared() > 0.01f)));
        motor.update_water_state(dt, _is_subterranean_for_water());
        if ((motor.on_ground || motor.in_water))
        {
            _air_leap_active = false;
        }
        if ((role == Role.PLAYER))
        {
            desired = _tick_player_jump(dt, desired);
        }
        if ((motor.water_submersion > 0.02f))
        {
            desired *= lerpf(1.0f, 0.78f, motor.water_submersion);
            desired += (motor.water_flow_vel * clampf((motor.water_submersion * 1.4f), 0.25f, 1.0f));
        }
        bool in_sticky = false;
        if ((((role == Role.PLAYER) && motor.on_ground) && !(motor.in_water)))
        {
            Node t_node = GetTree().GetFirstNodeInGroup("terrain");
            if (((t_node == null) && (GetParent() != null)))
            {
                t_node = GetParent().GetNodeOrNull("TerrainScene");
            }
            if (((t_node != null) && t_node.HasMethod("get_webwood_region")))
            {
                Variant wreg = t_node.Call("get_webwood_region");
                if (((wreg.VariantType != Variant.Type.Nil) && VBool(CallMethod(wreg.AsGodotObject(), "has_method", "is_in_sticky_web"))))
                {
                    in_sticky = VBool(CallMethod(wreg.AsGodotObject(), "call", "is_in_sticky_web", GlobalPosition));
                }
            }
            else
            {
                in_sticky = WorldLandmarks.is_in_sticky_web(GlobalPosition);
            }
        }
        if (in_sticky)
        {
            desired *= tuning.sticky_web_speed_mult;
            if (((_time - _last_web_toast_t) > 6.5f))
            {
                _last_web_toast_t = _time;
                Node web_hud = GetTree().GetFirstNodeInGroup("hud");
                if (((web_hud != null) && web_hud.HasMethod("show_toast")))
                {
                    web_hud.Call("show_toast", "Sticky Spider Webs! (Jump to break free)", new Color(0.92f, 0.88f, 0.98f), 2.2f);
                }
            }
        }
        float v_resp = tuning.velocity_response;
        if (motor.just_jumped)
        {
        }
        else if (((!(motor.on_ground) && !(motor.in_water)) && _air_leap_active))
        {
            float cur_spd = new Vector2(motor.velocity.X, motor.velocity.Z).Length();
            if (((desired.LengthSquared() > 0.01f) && (cur_spd > 0.1f)))
            {
                Vector3 desired_h = new Vector3(desired.X, 0.0f, desired.Z);
                Vector3 cur_h = new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z);
                if ((desired_h.Dot(cur_h) < 0.0f))
                {
                    motor.velocity = motor.velocity.Lerp(desired, (1.0f - exp(((-v_resp * tuning.jump_air_control) * dt))));
                }
                else
                {
                    Vector3 target_dir = desired_h.Normalized();
                    Vector3 steered_dir = cur_h.Normalized().Lerp(target_dir, (1.0f - exp(((-3.5f * tuning.jump_air_control) * dt)))).Normalized();
                    float target_spd = maxf(cur_spd, desired_h.Length());
                    motor.velocity = motor.velocity with { X = (steered_dir.X * target_spd) };
                    motor.velocity = motor.velocity with { Z = (steered_dir.Z * target_spd) };
                }
            }
        }
        else
        {
            if (motor.in_water)
            {
                v_resp = lerpf(v_resp, 5.2f, motor.water_submersion);
            }
            else if (!(motor.on_ground))
            {
                v_resp *= tuning.jump_air_control;
            }
            motor.velocity = motor.velocity.Lerp(desired, (1.0f - exp((-v_resp * dt))));
        }
        pre_move_velocity = motor.velocity;
        _update_scale(dt);
        _resolve_posture(dt);
        _resolve_model();
        motor.recover_overlap();
        motor.move_horizontal((new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * dt));
        if ((role != Role.PLAYER))
        {
            _ai_hop_cooldown = maxf(0.0f, (_ai_hop_cooldown - dt));
            if ((((desired.LengthSquared() > 0.25f) && (motor.last_sweep_fraction < 0.25f)) && ((motor.on_ground || motor.in_water))))
            {
                _ai_hop_block_timer += dt;
                if (((_ai_hop_block_timer >= 0.18f) && (_ai_hop_cooldown <= 0.0f)))
                {
                    _ai_hop_block_timer = 0.0f;
                    _ai_hop_cooldown = 1.2f;
                    _execute_jump(0.0f, desired);
                }
            }
            else
            {
                _ai_hop_block_timer = 0.0f;
            }
        }
        motor.update_support();
        motor.move_vertical(dt, target_scale);
        motor.recover_overlap();
        _clamp_arena();
        _apply_transform();
        _verify_posture_after_move();
        _sync_proxy();
        if (((role == Role.PLAYER) && !(is_dev_noclip_active())))
        {
            _tick_ocean_boundary(dt);
        }
        _update_presentation(dt);
        _update_engulf(dt);
        _tick_props(dt);
    }

    public void _tick_ocean_boundary(float dt)
    {
        if ((is_dead || _is_subterranean_for_water()))
        {
            if (_is_subterranean_for_water())
            {
                sea_darkness = maxf(0.0f, (sea_darkness - (dt * 0.65f)));
            }
            return;
        }
        if (((_terrain_ref == null) || !(is_instance_valid(_terrain_ref))))
        {
            Node parent_node = GetParent();
            if ((parent_node != null))
            {
                _terrain_ref = parent_node.GetNodeOrNull("TerrainScene");
            }
        }
        if (((_terrain_ref == null) || !(_terrain_ref.HasMethod("sample_coast_distance"))))
        {
            return;
        }
        float coast_dist = (float)(((TerrainScene)_terrain_ref).sample_coast_distance(GlobalPosition.X, GlobalPosition.Z));
        float sl = VFloat(_terrain_ref.Get("sea_level"));
        if ((((!(motor.in_water) && motor.on_ground) && (coast_dist < -20.0f)) && (GlobalPosition.Y >= (sl + 0.6f))))
        {
            _last_safe_pos = GlobalPosition;
        }
        float warn_d = tuning.ocean_warning_distance;
        float lethal_d = tuning.get_validated_ocean_lethal_distance();
        bool in_ocean_zone = (motor.in_water || (GlobalPosition.Y < (sl + 14.0f)));
        if (((in_ocean_zone && (coast_dist >= warn_d)) && !(_sea_warned)))
        {
            _sea_warned = true;
            Node hud = GetTree().GetFirstNodeInGroup("hud");
            if (((hud != null) && hud.HasMethod("show_toast")))
            {
                ((SlimeHud)hud).show_toast("Something stirs in the abyssal sea... turn back!", new Color(1.0f, 0.52f, 0.48f), 4.0f);
            }
        }
        if ((in_ocean_zone && (coast_dist >= lethal_d)))
        {
            float darken_rate = clampf((0.18f + (((coast_dist - lethal_d)) * 0.0014f)), 0.18f, 0.42f);
            sea_darkness = clampf((sea_darkness + (darken_rate * dt)), 0.0f, 1.0f);
            if ((sea_darkness >= 1.0f))
            {
                trigger_death("You were killed by an unknown creature");
            }
        }
        else
        {
            sea_darkness = maxf(0.0f, (sea_darkness - (dt * 0.48f)));
            if ((coast_dist < maxf((warn_d - 25.0f), 5.0f)))
            {
                _sea_warned = false;
            }
        }
    }

    public void apply_combat_hit(float volume_loss, Vector3 impulse, string attacker_name, bool bypass_cd = false)
    {
        if (is_dead)
        {
            return;
        }
        if (((role == Role.PLAYER) && is_dev_noclip_active()))
        {
            return;
        }
        if (((!(impulse.IsFinite()) || is_nan(volume_loss)) || is_inf(volume_loss)))
        {
            return;
        }
        if ((!(bypass_cd) && (_combat_hit_cd > 0.0f)))
        {
            return;
        }
        _combat_hit_cd = 0.32f;
        float clamped_loss = clampf(volume_loss, 0.0f, maxf((get_volume() * 0.25f), 0.5f));
        float new_vol = maxf(0.05f, (get_volume() - clamped_loss));
        set_volume(new_vol);
        if ((motor != null))
        {
            motor.apply_knockback_impulse(impulse);
        }
        Vector3 local_pt = new Vector3(0.0f, 0.3f, 0.6f);
        if ((((impulse.LengthSquared() > 1e-4f) && (body != null)) && (absf(body.GlobalTransform.Basis.Determinant()) > 1e-5f)))
        {
            local_pt = ((body.GlobalTransform.Basis.Inverse() * ((-impulse.Normalized() * 0.7f)))).LimitLength(1.1f);
        }
        Vector3 poke_vec = ((impulse * 0.45f)).LimitLength(1.2f);
        trigger_poke(local_pt, poke_vec);
        if ((target_scale <= tuning.lethal_scale_threshold))
        {
            trigger_death(Format("You were overwhelmed by %s", attacker_name));
        }
    }

    public void trigger_death(string reason = "You were killed by an unknown creature")
    {
        if (is_dead)
        {
            return;
        }
        is_dead = true;
        sea_darkness = 1.0f;
        death_reason = reason;
        if ((motor != null))
        {
            motor.velocity = Vector3.Zero;
            motor.vertical_vel = 0.0f;
        }
        EmitSignal(SignalName.died, reason);
    }

    public void revive_at_safe_pos()
    {
        Vector3 fallback = new Vector3(0.0f, 22.0f, 0.0f);
        Vector3 safe = ((_last_safe_pos.LengthSquared() > 0.001f) ? _last_safe_pos : fallback);
        target_scale = maxf(target_scale, start_scale);
        slime_scale = maxf(slime_scale, start_scale);
        if (((_terrain_ref == null) || !(is_instance_valid(_terrain_ref))))
        {
            if ((GetParent() != null))
            {
                _terrain_ref = GetParent().GetNodeOrNull("TerrainScene");
            }
        }
        float foot_y = safe.Y;
        if (((_terrain_ref != null) && _terrain_ref.HasMethod("sample_height")))
        {
            foot_y = (float)(((TerrainScene)_terrain_ref).sample_height(safe.X, safe.Z));
        }
        else
        {
            float half_h = ((((model != null) ? model.rest_half_height : 1.28f)) * slime_scale);
            foot_y = (safe.Y - half_h);
        }
        is_dead = false;
        sea_darkness = 0.0f;
        death_reason = "";
        _sea_warned = false;
        _combat_hit_cd = 0.0f;
        _slam_bounce_cd = 0.0f;
        _release_passage(0.0f);
        if ((motor != null))
        {
            motor.teleport_to(new Vector3(safe.X, (foot_y + tuning.skin), safe.Z));
        }
        _prev_global_pos = GlobalPosition;
        _apply_transform();
        _sync_proxy();
        if (IsInsideTree())
        {
            Node eco = GetTree().GetFirstNodeInGroup("world_ecosystem");
            if (((eco != null) && eco.HasMethod("clear_all_slime_aggro")))
            {
                eco.Call("clear_all_slime_aggro");
            }
        }
    }

    public void teleport_to_world(Vector2 target_xz, float force_y = default, bool is_underground = false)
    {
        if (!(target_xz.IsFinite()))
        {
            return;
        }
        if (((_terrain_ref == null) || !(is_instance_valid(_terrain_ref))))
        {
            if ((GetParent() != null))
            {
                _terrain_ref = GetParent().GetNodeOrNull("TerrainScene");
            }
            if (((_terrain_ref == null) && IsInsideTree()))
            {
                _terrain_ref = GetTree().GetFirstNodeInGroup("terrain");
            }
        }
        float dest_foot_y = 22.0f;
        if (is_finite(force_y))
        {
            dest_foot_y = force_y;
        }
        else if ((_terrain_ref != null))
        {
            if ((is_underground && _terrain_ref.HasMethod(new StringName("sample_spawn_floor_y"))))
            {
                dest_foot_y = (float)(((TerrainScene)_terrain_ref).sample_spawn_floor_y(target_xz.X, target_xz.Y, 12.0f));
            }
            else if (_terrain_ref.HasMethod(new StringName("sample_height")))
            {
                dest_foot_y = (float)(((TerrainScene)_terrain_ref).sample_height(target_xz.X, target_xz.Y));
            }
        }
        is_dead = false;
        sea_darkness = 0.0f;
        death_reason = "";
        _sea_warned = false;
        _combat_hit_cd = 0.0f;
        _slam_bounce_cd = 0.0f;
        _release_passage(0.0f);
        breadcrumbs.Clear();
        _breadcrumb_timer = 0.0f;
        if ((motor != null))
        {
            motor.teleport_to(new Vector3(target_xz.X, (dest_foot_y + tuning.skin), target_xz.Y));
        }
        _prev_global_pos = GlobalPosition;
        _apply_transform();
        _sync_proxy();
        if (((_terrain_ref != null) && (_terrain_ref.Get("_grass_recenter_cooldown").VariantType != Variant.Type.Nil)))
        {
            _terrain_ref.Set("_grass_recenter_cooldown", 0.0f);
        }
        if (IsInsideTree())
        {
            Node eco = GetTree().GetFirstNodeInGroup("world_ecosystem");
            if (((eco != null) && eco.HasMethod("clear_all_slime_aggro")))
            {
                eco.Call("clear_all_slime_aggro");
            }
            Node cave_atm = GetTree().GetFirstNodeInGroup("cave_atmosphere");
            if (((cave_atm == null) && (_terrain_ref != null)))
            {
                cave_atm = _terrain_ref.GetNodeOrNull("Cave/CaveAtmosphere");
            }
            if ((cave_atm != null))
            {
                cave_atm.Set("_last_cam_pos", new Vector3(1e9f, 1e9f, 1e9f));
                cave_atm.Set("_settled", false);
            }
        }
        Node rig = GetNodeOrNull("../CameraRig");
        if (((rig != null) && rig.HasMethod("snap_to_follow")))
        {
            rig.Call("snap_to_follow");
        }
    }

    public bool _is_subterranean_for_water()
    {
        Vector3 cl = CaveLayout.to_local(GlobalPosition);
        return (((((cl.Z > -4.0f) && (cl.Z < 245.0f)) && (cl.X > -225.0f)) && (cl.X < 80.0f)) && (GlobalPosition.Y < 52.0f));
    }

    public void _tick_props(float dt)
    {
        if ((props != null))
        {
            props.slime_ticked(this, dt);
        }
    }

    public bool _can_sleep(Vector3 desired)
    {
        if (((role == Role.PLAYER) || (props == null)))
        {
            return false;
        }
        if (motor.in_water)
        {
            return false;
        }
        if (((motor.velocity.LengthSquared() > 1e-4f) || (desired.LengthSquared() > 1e-4f)))
        {
            return false;
        }
        if ((absf((slime_scale - target_scale)) > 1e-4f))
        {
            return false;
        }
        if (((absf((height_ratio - 1.0f)) > 1e-4f) || (squeeze_k < 0.999f)))
        {
            return false;
        }
        Vector3 pos = GlobalPosition;
        foreach (Slime other in props.registered_slimes)
        {
            if (((other == this) || !(is_instance_valid(other))))
            {
                continue;
            }
            if (((other.motor.velocity.LengthSquared() > 0.01f) && (other.GlobalPosition.DistanceSquaredTo(pos) < 12.25f)))
            {
                return false;
            }
        }
        return true;
    }

    public void _verify_posture_after_move()
    {
        _verified_key = model.posture_key();
        _safe_posture = new GArray { slime_scale, liquid_amt, height_ratio, squeeze_k, sq_dir };
    }

    public void _update_scale(float dt)
    {
        if ((absf((target_scale - slime_scale)) < 1e-5f))
        {
            return;
        }
        float new_scale = lerpf(slime_scale, target_scale, (1.0f - exp((-tuning.scale_response * dt))));
        if ((absf((new_scale - target_scale)) < 0.001f))
        {
            new_scale = target_scale;
        }
        if ((new_scale > (slime_scale + 1e-6f)))
        {
            float new_core_r = ((model.rest_max_radius * new_scale) * model.min_squeeze());
            Vector3 new_sweep_orig = (model.foot + new Vector3(0.0f, (new_core_r + 0.04f), 0.0f));
            Vector3 new_center = (model.foot + new Vector3(0.0f, (model.rest_half_height * new_scale), 0.0f));
            if ((!(motor.core_sphere_clear(new_sweep_orig, new_core_r)) || !(motor.core_sphere_clear(new_center, new_core_r))))
            {
                expansion_blocked = "growth blocked by geometry";
                return;
            }
        }
        _set_scale_anchored(new_scale);
    }

    public void _set_scale_anchored(float new_scale)
    {
        float foot_y = model.foot.Y;
        slime_scale = new_scale;
        GlobalPosition = GlobalPosition with { Y = (foot_y + (model.rest_half_height * new_scale)) };
        model.set_foot(new Vector3(model.foot.X, foot_y, model.foot.Z));
    }

    public void _update_passage()
    {
        if (!((_passage_session.Count == 0)))
        {
            Variant a = _passage_session["a"];
            Variant b = _passage_session["b"];
            GDict m = props.measure_passage_pair(this, (SlimeProps.PropData)a, (SlimeProps.PropData)b);
            if ((m.Count == 0))
            {
                passage_state = PassageState.OPEN;
                _release_passage(0.0f);
                return;
            }
            Vector3 session_axis = VVec3(_passage_session["axis"]);
            Vector3 session_flow = VVec3(_passage_session["flow"]);
            if ((VVec3(m["flow"]).Dot(session_flow) < 0.0f))
            {
                m["axis"] = -VVec3(m["axis"]);
                m["flow"] = -VVec3(m["flow"]);
            }
            Vector3 m_axis = VVec3(m["axis"]).Normalized();
            if ((m_axis.Dot(session_axis) < 0.0f))
            {
                m_axis = -m_axis;
                m["axis"] = m_axis;
            }
            session_axis = m_axis;
            _passage_session["axis"] = session_axis;
            Vector3 p_flow = VVec3(m["flow"]);
            Vector3 center = VVec3(m["center"]);
            Vector3 to_center = (GlobalPosition - new Vector3(center.X, GlobalPosition.Y, center.Z));
            float rel = to_center.Dot(p_flow);
            float half = VFloat(m["half_length"]);
            float hold_margin = (tuning.use_passage_fsm ? 0.15f : 0.0f);
            bool cleared = ((rel - model.semi_b) > (half + hold_margin));
            float lat_offset = ((to_center - (p_flow * rel))).Length();
            float passage_w = VFloat(m["width"]);
            float rest_radius = (model.rest_max_radius * slime_scale);
            bool moving_away_from_entrance = ((rel < -half) && (motor.velocity.Dot(p_flow) < -0.1f));
            bool far_before_entrance = (rel < -10.0f);
            bool far_after_exit = (rel > 10.0f);
            bool sideways_escape = (lat_offset > (((passage_w * 0.5f) + rest_radius) + 2.5f));
            bool stopped_outside = ((rel < (-half - 1.0f)) && (motor.velocity.LengthSquared() < 0.01f));
            if (((((moving_away_from_entrance || far_before_entrance) || far_after_exit) || sideways_escape) || stopped_outside))
            {
                passage_state = PassageState.OPEN;
                _release_passage(0.0f);
                return;
            }
            if ((rel < (-half * 0.5f)))
            {
                passage_state = PassageState.APPROACHING;
            }
            else if ((rel <= (half * 0.5f)))
            {
                passage_state = PassageState.ENTERING;
            }
            else if ((rel <= ((half + model.semi_b) + hold_margin)))
            {
                passage_state = PassageState.INSIDE;
            }
            else
            {
                passage_state = PassageState.EXITING;
            }
            float rt = _height_ratio_for(liquid_amt, 1.0f);
            if ((rel > (half * 0.5f)))
            {
                if (motor.posture_target_is_legal(slime_scale, liquid_amt, rt, 1.0f, session_axis))
                {
                    passage_state = PassageState.OPEN;
                    _release_passage(0.35f);
                    return;
                }
            }
            if (cleared)
            {
                bool free = (tuning.use_passage_fsm ? motor.posture_target_is_legal(slime_scale, liquid_amt, rt, 1.0f, session_axis) : motor.posture_is_legal(slime_scale, liquid_amt, rt, 1.0f, session_axis));
                if ((free || (rel > (half + 1.5f))))
                {
                    passage_state = PassageState.OPEN;
                    _release_passage(0.35f);
                    return;
                }
            }
            _passage = m;
            return;
        }
        if ((_passage_cooldown > 0.0f))
        {
            return;
        }
        GDict hint = props.find_passage(this);
        if ((hint.Count == 0))
        {
            passage_state = PassageState.OPEN;
            return;
        }
        float required = _required_squeeze(VFloat(hint["width"]));
        float floor_sq = tuning.min_normal_squeeze;
        if (((required >= 1.0f) || (required < (floor_sq - 1e-3f))))
        {
            return;
        }
        Vector3 ax = VVec3(hint["axis"]);
        if (((ax.X < -1e-5f) || (((absf(ax.X) <= 1e-5f) && (ax.Z < 0.0f)))))
        {
            ax = -ax;
        }
        ax = ax.Normalized();
        Vector3 flow = VVec3(hint["flow"]).Normalized();
        Vector3 to_gap = (new Vector3(VVec3(hint["center"]).X, 0.0f, VVec3(hint["center"]).Z) - new Vector3(GlobalPosition.X, 0.0f, GlobalPosition.Z));
        if ((to_gap.Dot(flow) < 0.0f))
        {
            flow = -flow;
        }
        hint["flow"] = flow;
        _passage_session = new GDict { { "a", hint["a"] }, { "b", hint["b"] }, { "axis", ax }, { "flow", flow } };
        _passage = hint;
        passage_state = PassageState.APPROACHING;
    }

    public void _release_passage(float cooldown)
    {
        _passage_session = new GDict();
        _passage = new GDict();
        passage_state = PassageState.OPEN;
        cur_gap_w = INF;
        _passage_cooldown = maxf(_passage_cooldown, cooldown);
    }

    public float _required_squeeze(float gap_w)
    {
        float spread_now = pow(maxf(lerpf(1.0f, tuning.liquid_height_ratio, liquid_amt), 1e-3f), -0.5f);
        float full_w = (((2.0f * model.rest_max_radius) * slime_scale) * spread_now);
        return (((gap_w - (2.0f * tuning.skin))) / maxf(full_w, 1e-4f));
    }

    public void _resolve_posture(float _dt)
    {
        _passage = new GDict();
        cur_gap_w = INF;
        sq_target = 1.0f;
        squeeze_k = 1.0f;
        squeeze_v = 0.0f;
        liquid_amt = 0.0f;
        height_ratio = 1.0f;
    }

    public float _height_ratio_for(float _liq, float _sq)
    {
        return 1.0f;
    }

    public Vector3 _process_player_input()
    {
        if (_is_hud_menu_open())
        {
            virtual_move = Vector2.Zero;
            virtual_jump_pressed = false;
            virtual_run_pressed = false;
            return Vector3.Zero;
        }
        float in_z = clampf((Input.GetAxis("move_back", "move_forward") + virtual_move.Y), -1.0f, 1.0f);
        float in_x = clampf((Input.GetAxis("move_left", "move_right") + virtual_move.X), -1.0f, 1.0f);
        Camera3D cam = get_active_camera();
        Vector3 fwd = new Vector3(0.0f, 0.0f, -1.0f);
        Vector3 right = new Vector3(1.0f, 0.0f, 0.0f);
        if ((cam != null))
        {
            fwd = -cam.GlobalTransform.Basis.Z;
            fwd.Y = 0.0f;
            if ((fwd.LengthSquared() < 0.0001f))
            {
                fwd = -cam.GlobalTransform.Basis.Y;
                fwd.Y = 0.0f;
            }
            if ((fwd.LengthSquared() > 0.0001f))
            {
                fwd = fwd.Normalized();
            }
            else
            {
                fwd = new Vector3(0.0f, 0.0f, -1.0f);
            }
            right = cam.GlobalTransform.Basis.X;
            right.Y = 0.0f;
            if ((right.LengthSquared() > 0.0001f))
            {
                right = right.Normalized();
            }
            else
            {
                right = fwd.Cross(Vector3.Up).Normalized();
            }
        }
        else
        {
            right = fwd.Cross(Vector3.Up).Normalized();
        }
        Vector3 desired = ((fwd * in_z) + (right * in_x));
        if (dev_mode)
        {
            cur_max = (dev_speed * ((((Input.IsActionPressed("run") || virtual_run_pressed)) ? 2.5f : 1.0f)));
        }
        else if ((Input.IsActionPressed("run") || virtual_run_pressed))
        {
            cur_max = tuning.run_speed;
        }
        else
        {
            cur_max = tuning.walk_speed;
        }
        if ((desired.LengthSquared() > 0.0f))
        {
            float mag = clampf(new Vector2(in_x, in_z).Length(), 0.0f, 1.0f);
            desired = (desired.Normalized() * ((cur_max * mag)));
        }
        return desired;
    }

    public float jump_impulse_for_height(float height_m)
    {
        return sqrt(maxf(0.0f, (((2.0f * tuning.gravity) * height_m) * sqrt(maxf(slime_scale, 0.1f)))));
    }

    public void _execute_jump(float charge, Vector3 move_dir = default)
    {
        float c = clampf(charge, 0.0f, 1.0f);
        float min_h = (motor.in_water ? tuning.jump_water_min_height : tuning.jump_min_height);
        float max_h = (motor.in_water ? tuning.jump_water_max_height : tuning.jump_max_height);
        float target_h = lerpf(min_h, max_h, pow(c, 0.85f));
        motor.jump(jump_impulse_for_height(target_h));
        Vector3 horiz_dir = new Vector3(move_dir.X, 0.0f, move_dir.Z);
        if ((horiz_dir.LengthSquared() > 0.01f))
        {
            horiz_dir = horiz_dir.Normalized();
            float scale_boost = pow(maxf(slime_scale, 0.1f), 0.25f);
            float leap_speed = (lerpf(tuning.jump_forward_min_speed, tuning.jump_forward_max_speed, pow(c, 0.85f)) * scale_boost);
            float cur_horiz_speed = new Vector2(motor.velocity.X, motor.velocity.Z).Length();
            float final_speed = maxf(cur_horiz_speed, leap_speed);
            motor.velocity = motor.velocity with { X = (horiz_dir.X * final_speed) };
            motor.velocity = motor.velocity with { Z = (horiz_dir.Z * final_speed) };
            _air_leap_active = true;
        }
        else
        {
            _air_leap_active = false;
        }
        is_charging_jump = false;
        jump_charge = 0.0f;
        _coyote_timer = 0.0f;
        _jump_buffer_timer = 0.0f;
        splat_x = minf(splat_x, -0.18f);
        splat_v -= (6.8f + (4.5f * c));
        spread_v -= (3.6f + (2.2f * c));
        Vector3 poke_dir = (new Vector3(0.0f, (1.05f + (0.85f * c)), 0.0f) + (horiz_dir * ((0.55f + (0.50f * c)))));
        trigger_poke(new Vector3(0.0f, (-0.65f * tuning.reference_radius), 0.0f), poke_dir);
        if (((role == Role.PLAYER) && HasNode("/root/SettingsManager")))
        {
            ((SlimeSettings)GetNode("/root/SettingsManager")).play_ui_sound("jump");
        }
    }

    public Vector3 _tick_player_jump(float dt, Vector3 desired)
    {
        Vector3 raw_desired = desired;
        bool can_jump_now = (motor.on_ground || motor.in_water);
        if (can_jump_now)
        {
            _coyote_timer = tuning.jump_coyote_time;
        }
        else
        {
            _coyote_timer = maxf(0.0f, (_coyote_timer - dt));
        }
        _jump_buffer_timer = maxf(0.0f, (_jump_buffer_timer - dt));
        bool jump_pressed = (Input.IsActionPressed("jump") || virtual_jump_pressed);
        bool jump_just_pressed = (Input.IsActionJustPressed("jump") || ((virtual_jump_pressed && !(_prev_virtual_jump))));
        _prev_virtual_jump = virtual_jump_pressed;
        if (jump_just_pressed)
        {
            if ((_coyote_timer > 0.0f))
            {
                is_charging_jump = true;
                jump_charge = 0.0f;
            }
            else
            {
                _jump_buffer_timer = tuning.jump_buffer_time;
            }
        }
        if (is_charging_jump)
        {
            if ((jump_pressed && (((_coyote_timer > 0.0f) || can_jump_now))))
            {
                jump_charge = minf(1.0f, (jump_charge + (dt / maxf(tuning.jump_charge_time, 0.05f))));
                desired *= tuning.jump_charge_move_mult;
            }
            else
            {
                _execute_jump(jump_charge, raw_desired);
            }
        }
        else if (((_jump_buffer_timer > 0.0f) && can_jump_now))
        {
            _jump_buffer_timer = 0.0f;
            if (jump_pressed)
            {
                is_charging_jump = true;
                jump_charge = 0.0f;
            }
            else
            {
                _execute_jump(0.0f, raw_desired);
            }
        }
        return desired;
    }

    public void _tick_dev_movement(float dt)
    {
        Vector3 desired_horiz = _process_player_input();
        float in_y = 0.0f;
        if (dev_fly)
        {
            if (Input.IsKeyPressed(Key.Space))
            {
                in_y += 1.0f;
            }
            if ((Input.IsKeyPressed(Key.C) || Input.IsKeyPressed(Key.Ctrl)))
            {
                in_y -= 1.0f;
            }
        }
        float active_speed = (dev_speed * ((Input.IsActionPressed("run") ? 2.5f : 1.0f)));
        cur_max = active_speed;
        Vector3 desired = (desired_horiz + new Vector3(0.0f, (in_y * active_speed), 0.0f));
        if (((desired.LengthSquared() > (active_speed * active_speed)) && dev_fly))
        {
            desired = (desired.Normalized() * active_speed);
        }
        motor.velocity = motor.velocity.Lerp(desired, (1.0f - exp((-18.0f * dt))));
        pre_move_velocity = motor.velocity;
        _update_scale(dt);
        _resolve_posture(dt);
        _resolve_model();
        if (dev_noclip)
        {
            if (dev_fly)
            {
                GlobalPosition += (motor.velocity * dt);
                motor.vertical_vel = 0.0f;
                motor.on_ground = false;
                motor.ground_normal = Vector3.Up;
                motor.support_y = (GlobalPosition.Y - (model.rest_half_height * model.scale));
            }
            else
            {
                GlobalPosition += (new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * dt);
                motor.update_support();
                motor.move_vertical(dt, target_scale);
            }
        }
        else
        {
            motor.recover_overlap();
            if (dev_fly)
            {
                motor.move_horizontal((new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * dt));
                float dy = (motor.velocity.Y * dt);
                if ((absf(dy) > 1e-6f))
                {
                    motor._sync_foot();
                    GArray fr_v = motor._cast(model.foot, new Vector3(0.0f, dy, 0.0f), true, null, LAYER_SOLID);
                    float safe_v = ((VFloat(fr_v[1]) >= 0.999999f) ? 1.0f : clampf(VFloat(fr_v[0]), 0.0f, 1.0f));
                    GlobalPosition = GlobalPosition with { Y = GlobalPosition.Y + ((dy * safe_v)) };
                }
                motor.vertical_vel = 0.0f;
                motor.on_ground = false;
                motor.ground_normal = Vector3.Up;
                motor.support_y = (GlobalPosition.Y - (model.rest_half_height * model.scale));
            }
            else
            {
                motor.move_horizontal((new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * dt));
                motor.update_support();
                motor.move_vertical(dt, target_scale);
            }
            motor.recover_overlap();
        }
        if (dev_noclip)
        {
            motor.in_water = false;
            motor.water_y = -9999.0f;
            motor.water_depth = 0.0f;
            motor.water_submersion = 0.0f;
            motor.water_flow_vel = Vector3.Zero;
            motor.water_wetness = maxf(0.0f, (motor.water_wetness - (dt * 0.5f)));
            motor.just_splashed = false;
        }
        else
        {
            motor.update_water_state(dt, _is_subterranean_for_water());
        }
        if ((_mat != null))
        {
            set_shader_param(SN_WATER_SUBMERSION, motor.water_submersion);
            set_shader_param(SN_WATER_Y, (motor.in_water ? motor.water_y : -9999.0f));
            set_shader_param(SN_WETNESS, motor.water_wetness);
            set_shader_param(SN_WATER_VEL, new Vector3(motor.velocity.X, motor.vertical_vel, motor.velocity.Z));
        }
        _apply_transform();
        _verify_posture_after_move();
    }

    public Vector3 _process_follower_ai(float dt)
    {
        if (((target_leader == null) || !(is_instance_valid(target_leader))))
        {
            target_leader = null;
            if (((((props != null) && (props.player_slime != null)) && is_instance_valid(props.player_slime)) && (props.player_slime != this)))
            {
                target_leader = props.player_slime;
                props.refresh_follower_slots();
            }
            else
            {
                _following_flatten = false;
                return Vector3.Zero;
            }
        }
        float slot_spacing = (((model.rest_max_radius * slime_scale) * 2.0f) + 0.8f);
        float desired_dist = (((tuning.follow_distance * ((target_leader.slime_scale + slime_scale))) * 0.5f) + ((float)(follower_slot_index) * slot_spacing));
        Vector3 target_pt = target_leader.GlobalPosition;
        float env_ceiling_h = INF;
        float env_gap_w = INF;
        List<GDict> trail = target_leader.breadcrumbs;
        if (!((trail.Count == 0)))
        {
            GDict newest = trail[(trail.Count - 1)];
            float leader_cum = (VFloat(newest["cum_dist"]) + (VVec3(newest["pos"])).DistanceTo(target_leader.GlobalPosition));
            int lo = 0;
            int hi = (trail.Count - 1);
            int found = -1;
            while ((lo <= hi))
            {
                int mid = (((lo + hi)) >> 1);
                if (((leader_cum - VFloat(trail[mid]["cum_dist"])) >= desired_dist))
                {
                    found = mid;
                    lo = (mid + 1);
                }
                else
                {
                    hi = (mid - 1);
                }
            }
            if ((found >= 0))
            {
                GDict b = trail[found];
                target_pt = VVec3(b["pos"]);
                env_ceiling_h = DFloat(b, "ceiling_h", INF);
                env_gap_w = DFloat(b, "gap_w", INF);
            }
        }
        if ((target_pt == target_leader.GlobalPosition))
        {
            Vector3 leader_back = -target_leader._crawl_dir;
            if ((leader_back.LengthSquared() < 0.01f))
            {
                leader_back = new Vector3(0.0f, 0.0f, 1.0f);
            }
            target_pt = (target_leader.GlobalPosition + (leader_back.Normalized() * desired_dist));
        }
        Vector3 to_target = (target_pt - GlobalPosition);
        to_target.Y = 0.0f;
        float dist = to_target.Length();
        _follower_stuck_timer += dt;
        if ((_ai_last_pos.DistanceSquaredTo(GlobalPosition) > 0.08f))
        {
            _follower_stuck_timer = 0.0f;
            _ai_last_pos = GlobalPosition;
        }
        if ((_follower_sidestep_timer > 0.0f))
        {
            _follower_sidestep_timer = maxf(0.0f, (_follower_sidestep_timer - dt));
            target_pt = _follower_sidestep_target;
            to_target = (target_pt - GlobalPosition);
            to_target.Y = 0.0f;
            dist = to_target.Length();
        }
        else if (((((_follower_stuck_timer > minf(tuning.follower_stuck_time, 0.85f)) || (motor.last_sweep_fraction < 0.15f))) && (dist > 0.8f)))
        {
            Vector3 fwd_n = ((dist > 1e-4f) ? to_target.Normalized() : Vector3.Forward);
            Vector3 perp = fwd_n.Cross(Vector3.Up).Normalized();
            Vector3 opt_a = ((perp * 2.4f) + (fwd_n * 1.6f));
            Vector3 opt_b = ((-perp * 2.4f) + (fwd_n * 1.6f));
            float clear_a = motor.sweep_clear_distance(slime_scale, opt_a);
            float clear_b = motor.sweep_clear_distance(slime_scale, opt_b);
            Vector3 chosen = ((clear_a >= clear_b) ? opt_a : opt_b);
            _follower_sidestep_target = (GlobalPosition + chosen);
            _follower_sidestep_timer = 0.75f;
            _follower_stuck_timer = 0.0f;
            target_pt = _follower_sidestep_target;
            to_target = (target_pt - GlobalPosition);
            to_target.Y = 0.0f;
            dist = to_target.Length();
        }
        cur_max = tuning.walk_speed;
        if ((dist > tuning.follower_catch_up_distance))
        {
            cur_max = (tuning.run_speed * 0.9f);
        }
        float stop_dist = ((slime_scale * 0.35f) + 0.16f);
        float slow_dist = (stop_dist + 1.8f);
        if ((dist <= stop_dist))
        {
            return Vector3.Zero;
        }
        float speed_factor = clampf((((dist - stop_dist)) / ((slow_dist - stop_dist))), 0.0f, 1.0f);
        speed_factor = ((speed_factor * speed_factor) * ((3.0f - (2.0f * speed_factor))));
        return (to_target.Normalized() * ((cur_max * speed_factor)));
    }

    public Vector3 _process_roamer_ai(float dt)
    {
        _ai_roam_timer += dt;
        _ai_stuck_timer += dt;
        if ((_ai_recovery_timer > 0.0f))
        {
            _ai_recovery_timer = maxf(0.0f, (_ai_recovery_timer - dt));
        }
        if ((_ai_last_pos.DistanceSquaredTo(GlobalPosition) > 0.08f))
        {
            _ai_stuck_timer = 0.0f;
            _ai_last_pos = GlobalPosition;
        }
        if ((motor.last_sweep_fraction < 0.18f))
        {
            _roamer_wall_block_timer += dt;
        }
        else
        {
            _roamer_wall_block_timer = 0.0f;
        }
        if (((props != null) && (_ai_recovery_timer <= 0.0f)))
        {
            List<SlimeProps.PropData> near_props = props.query_nearby_props(new Vector2(GlobalPosition.X, GlobalPosition.Z), 13.0f);
            Variant best_p = default(Variant);
            float best_d2 = INF;
            foreach (SlimeProps.PropData p in near_props)
            {
                if (((!(props.is_edible_by_push(this, p)) || (p.mesh == null)) || !(is_instance_valid(p.mesh))))
                {
                    continue;
                }
                Vector3 ppos = p.mesh.GlobalPosition;
                if ((absf((ppos.Y - GlobalPosition.Y)) > 2.4f))
                {
                    continue;
                }
                float d2 = GlobalPosition.DistanceSquaredTo(ppos);
                if ((d2 < best_d2))
                {
                    Vector3 to_p = new Vector3((ppos.X - GlobalPosition.X), 0.0f, (ppos.Z - GlobalPosition.Z));
                    if (((to_p.Length() < 1.2f) || (motor.sweep_clear_distance(slime_scale, to_p) >= (to_p.Length() * 0.75f))))
                    {
                        best_d2 = d2;
                        best_p = p;
                    }
                }
            }
            if ((best_p.VariantType != Variant.Type.Nil))
            {
                Vector3 f_dir = (VVec3(best_p.AsGodotObject().Get("mesh").AsGodotObject().Get("global_position")) - GlobalPosition);
                f_dir.Y = 0.0f;
                if ((f_dir.LengthSquared() > 0.001f))
                {
                    cur_max = tuning.walk_speed;
                    return (f_dir.Normalized() * cur_max);
                }
            }
        }
        bool need_new_target = ((((((_ai_target_pos == Vector3.Zero)) || ((GlobalPosition.DistanceSquaredTo(_ai_target_pos) < 2.25f))) || ((_ai_roam_timer > 0.0f))) || ((_roamer_wall_block_timer > 0.32f))) || ((_ai_stuck_timer > minf(tuning.roamer_stuck_time, 1.1f))));
        if (need_new_target)
        {
            _ai_roam_timer = -_rng.RandfRange(2.2f, 4.2f);
            _roamer_wall_block_timer = 0.0f;
            _ai_stuck_timer = 0.0f;
            float base_ang = ((_crawl_dir.LengthSquared() > 0.01f) ? atan2(_crawl_dir.X, _crawl_dir.Z) : (_rng.Randf() * TAU));
            float wander_dist = _rng.RandfRange(5.5f, 11.5f);
            Vector3 best_dest = GlobalPosition;
            float best_clear = -1.0f;
            GArray cand_offsets = new GArray { 0.0f, 0.55f, -0.55f, 1.15f, -1.15f, 1.85f, -1.85f, 2.65f, -2.65f, PI };
            for (int ci = 0; ci < cand_offsets.Count; ci++)
            {
                float ang = ((base_ang + VFloat(cand_offsets[ci])) + _rng.RandfRange(-0.22f, 0.22f));
                Vector3 step_v = new Vector3((sin(ang) * wander_dist), 0.0f, (cos(ang) * wander_dist));
                float clear_d = motor.sweep_clear_distance(slime_scale, step_v);
                float score = (clear_d - ((float)(ci) * 0.15f));
                if ((score > best_clear))
                {
                    best_clear = score;
                    float use_d = maxf((clear_d * 0.85f), 1.5f);
                    best_dest = (GlobalPosition + new Vector3((sin(ang) * use_d), 0.0f, (cos(ang) * use_d)));
                }
            }
            Vector2 flat = new Vector2(best_dest.X, best_dest.Z);
            if ((flat.Length() > (tuning.arena_radius * 0.85f)))
            {
                flat = (flat.Normalized() * ((tuning.arena_radius * 0.75f)));
                best_dest.X = flat.X;
                best_dest.Z = flat.Y;
            }
            _ai_target_pos = best_dest;
        }
        Vector3 wander_dir = (_ai_target_pos - GlobalPosition);
        wander_dir.Y = 0.0f;
        Vector3 desired_heading = ((wander_dir.LengthSquared() > 0.01f) ? wander_dir.Normalized() : _crawl_dir);
        cur_max = ((liquid_amt > 0.5f) ? tuning.liquid_speed : tuning.walk_speed);
        return (desired_heading * cur_max);
    }

    public void _update_presentation(float dt)
    {
        float speed = motor.velocity.Length();
        speed01 = minf((speed / maxf(tuning.speed_for_full_crawl, 0.01f)), 1.0f);
        if ((speed > 0.05f))
        {
            _crawl_dir = new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z).Normalized();
        }
        float crawl_strain = (1.0f - clampf((press_amt * 0.55f), 0.0f, 0.6f));
        _crawl_phase += (((speed * dt) * tuning.crawl_rate) * crawl_strain);
        Vector3 lean_target = (new Vector3(((motor.velocity.X * tuning.lean_gain) * ((1.0f - calm))), 0.0f, ((motor.velocity.Z * tuning.lean_gain) * ((1.0f - calm)))) - _lean);
        if ((!(motor.on_ground) && !(motor.in_water)))
        {
            Vector3 arc_lean = ((new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * clampf((motor.vertical_vel / 14.0f), -0.8f, 1.2f)) * 0.16f);
            lean_target = (arc_lean - _lean);
        }
        float sdt = minf(dt, (1.0f / 30.0f));
        _lean_vel += ((lean_target * tuning.lean_stiffness) * sdt);
        _lean_vel += (_lean_vel * ((-tuning.lean_damping * sdt)));
        _lean += (_lean_vel * sdt);
        if (((_time - touch_time) < 0.2f))
        {
            _lean_vel = Vector3.Zero;
            _lean *= exp((-14.0f * dt));
        }
        if (motor.just_landed)
        {
            float imp = clampf((motor.landing_impact_speed / 15.0f), 0.22f, 1.45f);
            splat_v += (imp * 7.5f);
            spread_v += (imp * 5.2f);
            trigger_poke(new Vector3(0.0f, (0.85f * tuning.reference_radius), 0.0f), new Vector3(0.0f, (-imp * 1.65f), 0.0f));
            trigger_poke2(new Vector3(0.0f, (-0.45f * tuning.reference_radius), 0.0f), new Vector3(0.0f, (imp * 1.05f), 0.0f));
        }
        if (motor.just_splashed)
        {
            float simp = clampf(((absf(motor.vertical_vel) * 0.12f) + (speed * 0.08f)), 0.24f, 1.15f);
            splat_v += (simp * 4.4f);
            spread_v += (simp * 4.8f);
            trigger_poke(new Vector3(0.0f, (-0.55f * tuning.reference_radius), 0.0f), new Vector3(0.0f, (simp * 1.15f), 0.0f));
        }
        else if ((motor.in_water && (speed > 1.6f)))
        {
            _swim_ripple_timer += dt;
            if ((_swim_ripple_timer >= 0.34f))
            {
                _swim_ripple_timer = 0.0f;
                Vector3 fdir = new Vector3(_crawl_dir.X, 0.0f, _crawl_dir.Z).Normalized();
                trigger_poke2(((fdir * 1.1f) * tuning.reference_radius), ((-fdir * 0.32f) + new Vector3(0.0f, 0.18f, 0.0f)));
            }
        }
        else
        {
            _swim_ripple_timer = 0.34f;
        }
        float air_stretch = (((!(motor.on_ground) && !(motor.in_water))) ? clampf((((absf(motor.vertical_vel) - 0.8f)) / 14.0f), 0.0f, 0.42f) : 0.0f);
        float splat_target = (is_charging_jump ? (0.56f * jump_charge) : -air_stretch);
        splat_v += (((((splat_target - splat_x)) * 48.0f) * sdt) - ((splat_v * 8.5f) * sdt));
        splat_x = clampf((splat_x + (splat_v * sdt)), -0.44f, 0.68f);
        float spread_target = (is_charging_jump ? (0.36f * jump_charge) : ((-0.14f * ((air_stretch / 0.42f)))));
        spread_v += (((((spread_target - spread_x)) * 34.0f) * sdt) - ((spread_v * 7.2f) * sdt));
        spread_x = clampf((spread_x + (spread_v * sdt)), -0.24f, 0.58f);
        if ((speed > tuning.moving_threshold))
        {
            float diff = (atan2(_crawl_dir.X, _crawl_dir.Z) - _facing_yaw);
            diff = atan2(sin(diff), cos(diff));
            _facing_yaw += (diff * ((1.0f - exp((-tuning.facing_response * dt)))));
        }
        float blink = ((fmod(_time, tuning.blink_period) > tuning.blink_start) ? tuning.blink_closed_amount : 1.0f);
        if ((_mat != null))
        {
            float air_crawl_mult = (((!(motor.on_ground) && !(motor.in_water))) ? 0.15f : 1.0f);
            float charge_tremble = (is_charging_jump ? (0.25f * jump_charge) : 0.0f);
            set_shader_param(SN_IMPULSE_TIME, _impulse_time);
            set_shader_param(SN_IMPULSE2_TIME, _impulse2_time);
            set_shader_param(SN_MOVE_DIR, _crawl_dir);
            set_shader_param(SN_MOVE_AMT, ((speed01 * ((1.0f - (0.95f * calm)))) * air_crawl_mult));
            set_shader_param(SN_CRAWL, _crawl_phase);
            set_shader_param(SN_LEAN, _lean);
            set_shader_param(SN_SPLAT, splat_x);
            set_shader_param(SN_SPREAD, spread_x);
            set_shader_param(SN_RIPPLE_INTENSITY, (((((tuning.ripple_base + (tuning.ripple_per_speed * speed01)) + (liquid_amt * 0.15f)) + (press_amt * 0.28f)) + (absf(splat_x) * 0.35f)) + charge_tremble));
            set_shader_param(SN_FACING, _facing_yaw);
            set_shader_param(SN_BLINK, blink);
            set_shader_param(SN_LIQUID, liquid_amt);
            set_shader_param(SN_LIQUID_HEIGHT, height_ratio);
            set_shader_param(SN_LIQUID_SPREAD, model.spread);
            set_shader_param(SN_SQUEEZE_DIR, sq_dir);
            set_shader_param(SN_SKIN_LOCAL, (tuning.skin / maxf((slime_scale * model.spread), 1e-3f)));
            set_shader_param(SN_WATER_SUBMERSION, motor.water_submersion);
            set_shader_param(SN_WATER_Y, (motor.in_water ? motor.water_y : -9999.0f));
            set_shader_param(SN_WETNESS, motor.water_wetness);
            set_shader_param(SN_WATER_VEL, new Vector3(motor.velocity.X, motor.vertical_vel, motor.velocity.Z));
        }
        if ((role == Role.PLAYER))
        {
            _breadcrumb_timer += dt;
            if ((_breadcrumb_timer >= tuning.breadcrumb_interval))
            {
                _breadcrumb_timer = 0.0f;
                Vector3 pos = GlobalPosition;
                float cum = 0.0f;
                if (!((breadcrumbs.Count == 0)))
                {
                    GDict last = breadcrumbs[(breadcrumbs.Count - 1)];
                    cum = (VFloat(last["cum_dist"]) + (VVec3(last["pos"])).DistanceTo(pos));
                }
                float ceiling = INF;
                if ((((liquid_amt > 0.01f) || (squeeze_k < 0.999f)) || (((props != null) && !((props.query_nearby_props(new Vector2(pos.X, pos.Z), 1.0f).Count == 0))))))
                {
                    ceiling = _measure_ceiling_clearance();
                }
                breadcrumbs.Add(new GDict { { "pos", pos }, { "ceiling_h", ceiling }, { "gap_w", cur_gap_w }, { "cum_dist", cum }, { "time", _time } });
                while ((breadcrumbs.Count > tuning.breadcrumb_limit))
                {
                    breadcrumbs.pop_front();
                }
            }
        }
    }

    public float _measure_ceiling_clearance()
    {
        float rise = motor.ceiling_clearance_up((model.rest_full_height * slime_scale));
        if ((rise == INF))
        {
            return INF;
        }
        return (model.full_height + rise);
    }

    public void _update_engulf(float dt)
    {
        if ((props == null))
        {
            return;
        }
        if ((engulf_progress > 0.0f))
        {
            engulf_progress = maxf(0.0f, (engulf_progress - (dt * 2.0f)));
            set_shader_param(SN_DRAPE_AMT, engulf_progress);
            if ((engulf_progress <= 0.001f))
            {
                engulf_progress = 0.0f;
                engulf_target = default(Variant);
                set_shader_param(SN_DRAPE_AMT, 0.0f);
            }
        }
        else
        {
            engulf_target = default(Variant);
        }
    }

    public void _tick_fission(float dt)
    {
        _refresh_exclusions();
        float duration = maxf(tuning.fission_duration, 0.01f);
        float prev_k = clampf((fission_timer / duration), 0.0f, 1.0f);
        float k_next = clampf((((fission_timer + dt)) / duration), 0.0f, 1.0f);
        float k = prev_k;
        Slime clone = (((fission_clone != null) && is_instance_valid(fission_clone)) ? fission_clone : null);
        if (((clone == null) || clone.set_bud_scale(k_next)))
        {
            fission_timer += dt;
            k = k_next;
        }
        else if ((prev_k != k_next))
        {
            clone.set_bud_scale(prev_k);
        }
        _set_scale_anchored(_parent_scale_for(k));
        _resolve_model(0.0f, 1.0f);
        if (((tuning.use_coupled_split && (clone != null)) && (k < 1.0f)))
        {
            float progress = smoothstep(0.0f, split_snap, k);
            if (((role == Role.PLAYER) && !(is_merging)))
            {
                Vector3 desired = (_process_player_input() * 0.45f);
                motor.velocity = motor.velocity.Lerp(desired, (1.0f - exp((-tuning.velocity_response * dt))));
            }
            else
            {
                motor.velocity = Vector3.Zero;
            }
            motor.move_horizontal((new Vector3(motor.velocity.X, 0.0f, motor.velocity.Z) * dt));
            float back_needed = ((fission_d_snap * fission_parent_share) * progress);
            float back_step = (back_needed - fission_back_done);
            if ((back_step > 1e-5f))
            {
                fission_back_done = back_needed;
                motor.move_horizontal((-fission_fwd * back_step));
            }
        }
        if ((k < split_snap))
        {
            float stretch_k = (k / split_snap);
            float e = sin(((stretch_k * PI) * 0.5f));
            set_shader_param(SN_SPLIT_AMT, (e * 0.95f));
        }
        else
        {
            if (!(_fission_snapped))
            {
                _fission_snapped = true;
                trigger_poke((new Vector3(fission_fwd.X, 0.25f, fission_fwd.Z).Normalized() * 1.5f), (-fission_fwd * 1.6f));
                trigger_poke2((new Vector3(-fission_fwd.X, -0.1f, -fission_fwd.Z).Normalized() * 1.5f), (fission_fwd * 0.8f));
            }
            float snap_k = (((k - split_snap)) / ((1.0f - split_snap)));
            float snap_decay = (exp((-snap_k * 5.5f)) * cos(((snap_k * PI) * 2.5f)));
            set_shader_param(SN_SPLIT_AMT, maxf(0.0f, (snap_decay * 0.85f)));
        }
        _update_split_neck(k, clone);
        motor.update_support();
        motor.move_vertical(dt, target_scale);
        _apply_transform();
        set_shader_param(SN_SPLIT_DIR, fission_fwd);
        if ((k >= 1.0f))
        {
            is_fissioning = false;
            if ((((clone != null) && is_instance_valid(clone)) && clone.is_budding))
            {
                clone._finish_budding();
            }
            fission_clone = null;
            _set_scale_anchored(fission_target_scale);
            _resolve_model(0.0f, 1.0f, 1.0f);
            _apply_transform();
            set_shader_param(SN_SPLIT_AMT, 0.0f);
            set_shader_param(SN_SPLIT_NECK_RADIUS, 0.0f);
            set_shader_param(SN_SPLIT_PARTNER_LOCAL, Vector3.Zero);
        }
        _sync_proxy();
    }

    public float _split_alpha(float k)
    {
        if (!(tuning.use_coupled_split))
        {
            return (0.5f * clampf(k, 0.0f, 1.0f));
        }
        return (0.5f * smoothstep(0.0f, split_snap, k));
    }

    public float _parent_scale_for(float k)
    {
        return (fission_start_scale * pow(maxf((1.0f - _split_alpha(k)), 0.0f), (1.0f / 3.0f)));
    }

    public void _update_split_neck(float k, Slime partner)
    {
        if ((((!(tuning.use_coupled_split) || (partner == null)) || !(is_instance_valid(partner))) || (k >= split_snap)))
        {
            set_shader_param(SN_SPLIT_NECK_RADIUS, 0.0f);
            set_shader_param(SN_SPLIT_PARTNER_LOCAL, Vector3.Zero);
            return;
        }
        float ramp = sin((clampf((((k - 0.15f)) / ((split_snap - 0.15f))), 0.0f, 1.0f) * PI));
        float r_self = (model.rest_max_radius * slime_scale);
        float r_partner = (partner.model.rest_max_radius * partner.slime_scale);
        float neck_world = ((minf(r_self, r_partner) * split_neck_ratio) * ramp);
        float local_radius = (neck_world / maxf((slime_scale * model.spread), 1e-4f));
        set_shader_param(SN_SPLIT_PARTNER_LOCAL, model.mesh_local((partner.GlobalPosition - GlobalPosition)));
        set_shader_param(SN_SPLIT_NECK_RADIUS, local_radius);
    }

    public float _bud_scale_for(float k)
    {
        return (bud_start_scale * pow(maxf(_split_alpha(k), 0.0f), (1.0f / 3.0f)));
    }

    public bool set_bud_scale(float k)
    {
        float s = maxf(_bud_scale_for(k), 0.02f);
        bud_growth_blocked = false;
        if ((absf((s - slime_scale)) > 1e-6f))
        {
            _set_scale_anchored(s);
            _resolve_model(0.0f, 1.0f, 1.0f);
        }
        return true;
    }

    public void _finish_budding()
    {
        is_budding = false;
        bud_parent = null;
        _set_scale_anchored(bud_target_scale);
        _resolve_model(0.0f, 1.0f, 1.0f);
        _apply_transform();
        set_shader_param(SN_SPLIT_AMT, 0.0f);
        set_shader_param(SN_SPLIT_NECK_RADIUS, 0.0f);
        set_shader_param(SN_SPLIT_PARTNER_LOCAL, Vector3.Zero);
        _sync_proxy();
    }

    public void _tick_budding(float dt)
    {
        _refresh_exclusions();
        float k = 0.0f;
        bool parent_driven = (((bud_parent != null) && is_instance_valid(bud_parent)) && bud_parent.is_fissioning);
        if (parent_driven)
        {
            k = clampf((bud_parent.fission_timer / maxf(bud_parent.tuning.fission_duration, 0.01f)), 0.0f, 1.0f);
            bud_timer = (k * tuning.bud_duration);
        }
        else
        {
            bud_timer += dt;
            k = clampf((bud_timer / maxf(tuning.bud_duration, 0.01f)), 0.0f, 1.0f);
            set_bud_scale(k);
        }
        bool coupled = ((tuning.use_coupled_split && (bud_parent != null)) && is_instance_valid(bud_parent));
        float progress = smoothstep(0.0f, split_snap, k);
        if ((k < split_snap))
        {
            float stretch_k = (k / split_snap);
            float e = sin(((stretch_k * PI) * 0.5f));
            set_shader_param(SN_SPLIT_AMT, (e * 0.95f));
            if (((bud_parent != null) && is_instance_valid(bud_parent)))
            {
                if (coupled)
                {
                    _bud_separation_step(dt, lerpf(bud_d0, bud_d_snap, progress));
                }
                else
                {
                    float pull = pow(stretch_k, 1.6f);
                    _bud_separation_step(dt, (bud_sep + ((bud_separation_extra(slime_scale) * 0.25f) * pull)));
                }
            }
        }
        else
        {
            if (!(_bud_snapped))
            {
                _bud_snapped = true;
                trigger_poke((new Vector3(-bud_fwd.X, 0.25f, -bud_fwd.Z).Normalized() * 1.5f), (bud_fwd * 1.6f));
                trigger_poke2((new Vector3(bud_fwd.X, -0.1f, bud_fwd.Z).Normalized() * 1.4f), (-bud_fwd * 0.8f));
            }
            float snap_k = (((k - split_snap)) / ((1.0f - split_snap)));
            float snap_e = sin(((snap_k * PI) * 0.5f));
            float snap_decay = (exp((-snap_k * 5.5f)) * cos(((snap_k * PI) * 2.5f)));
            set_shader_param(SN_SPLIT_AMT, maxf(0.0f, (snap_decay * 0.85f)));
            if (((bud_parent != null) && is_instance_valid(bud_parent)))
            {
                if (coupled)
                {
                    _bud_separation_step(dt, (bud_d_snap + (0.10f * snap_e)));
                }
                else
                {
                    _bud_separation_step(dt, (bud_sep + (bud_separation_extra(slime_scale) * ((0.25f + (0.18f * snap_e))))));
                }
            }
            if ((!(_bud_clear) && _is_clear_of_parent()))
            {
                _bud_clear = true;
            }
        }
        _update_split_neck(k, bud_parent);
        _resolve_model(0.0f, 1.0f, 1.0f);
        motor.update_support();
        motor.move_vertical(dt, target_scale);
        _apply_transform();
        set_shader_param(SN_SPLIT_DIR, -bud_fwd);
        if ((k >= 1.0f))
        {
            _finish_budding();
        }
        else
        {
            _sync_proxy();
        }
    }

    public float bud_separation_extra(float clone_scale)
    {
        float r = model.rest_max_radius;
        if (((bud_parent == null) || !(is_instance_valid(bud_parent))))
        {
            return ((r * 2.0f) * clone_scale);
        }
        return (r * ((bud_parent.slime_scale + clone_scale)));
    }

    public void _bud_separation_step(float dt, float sep)
    {
        if (((bud_parent == null) || !(is_instance_valid(bud_parent))))
        {
            return;
        }
        Vector3 target_pos = (bud_parent.GlobalPosition + (bud_fwd * sep));
        Vector3 delta = (target_pos - GlobalPosition);
        delta.Y = 0.0f;
        if (tuning.use_coupled_split)
        {
            motor.move_horizontal(delta);
            return;
        }
        Vector3 v = (delta / maxf(dt, 1e-4f));
        if ((v.Length() > tuning.walk_speed))
        {
            v = (v.Normalized() * tuning.walk_speed);
        }
        motor.move_horizontal((v * dt));
    }

    public bool _is_clear_of_parent()
    {
        if (((bud_parent == null) || !(is_instance_valid(bud_parent))))
        {
            return true;
        }
        Vector2 d = new Vector2((GlobalPosition.X - bud_parent.GlobalPosition.X), (GlobalPosition.Z - bud_parent.GlobalPosition.Z));
        if ((d.LengthSquared() < 1e-8f))
        {
            return false;
        }
        Vector3 dir = (new Vector3(d.X, 0.0f, d.Y) / d.Length());
        float radius = (model.horizontal_support(dir) + bud_parent.model.horizontal_support(-dir));
        return (d.Length() >= (radius + tuning.skin));
    }

    public void _tick_merge(float dt)
    {
        _refresh_exclusions();
        merge_timer += dt;
        if ((((merge_target == null) || !(is_instance_valid(merge_target))) || merge_target.is_merging))
        {
            _cancel_merge();
            _tick_props(dt);
            return;
        }
        Vector3 delta = (merge_target.GlobalPosition - GlobalPosition);
        delta.Y = 0.0f;
        float dist = delta.Length();
        if ((dist > 1e-4f))
        {
            motor.move_horizontal(delta);
        }
        _set_scale_anchored(maxf(0.02f, lerpf(slime_scale, 0.02f, (1.0f - exp((-12.0f * dt))))));
        _resolve_model(0.0f, 1.0f, 1.0f);
        motor.update_support();
        motor.move_vertical(dt, 0.02f);
        _apply_transform();
        _sync_proxy();
        bool close = (dist < (0.6f * maxf((merge_target.model.rest_max_radius * merge_target.slime_scale), 0.2f)));
        if ((close && !(_has_merged)))
        {
            _has_merged = true;
            merge_target.add_volume(get_volume());
            merge_target.trigger_poke(new Vector3(0.0f, 0.3f, 0.0f), new Vector3(0.0f, -0.65f, 0.0f));
            merge_target.trigger_poke2(new Vector3(0.0f, -0.3f, 0.0f), new Vector3(0.0f, 0.5f, 0.0f));
            if ((props != null))
            {
                foreach (SlimeProps.PropData p in props.props)
                {
                    if (((VInt(p.state) == SlimeProps.STATE_EATING) && (VObj<Slime>(p.eater) == this)))
                    {
                        p.eater = merge_target;
                        if (!(merge_target.inside_props.Contains(p)))
                        {
                            merge_target.inside_props.Add(p);
                        }
                    }
                }
                props.unregister_slime(this);
                props.recycle_slime(this);
            }
            inside_props.Clear();
            return;
        }
        if ((merge_timer >= tuning.merge_duration))
        {
            _cancel_merge();
            _update_scale(dt);
            _resolve_model(0.0f, 1.0f, 1.0f);
            _apply_transform();
            _sync_proxy();
        }
        _tick_props(dt);
    }

    public void _cancel_merge()
    {
        is_merging = false;
        merge_target = null;
        merge_timer = 0.0f;
        _has_merged = false;
    }

    public void split_clone(Role clone_role)
    {
        if (((((target_scale < tuning.min_split_scale) || is_fissioning) || is_budding) || is_merging))
        {
            return;
        }
        if (((liquid_amt > 0.1f) || (engulf_target.VariantType != Variant.Type.Nil)))
        {
            return;
        }
        if (tuning.use_coupled_split)
        {
            if ((((slime_scale < tuning.min_split_scale) || (squeeze_k < 0.85f)) || (passage_state != PassageState.OPEN)))
            {
                return;
            }
        }
        Camera3D cam = get_active_camera();
        Vector3 fwd = default;
        if ((motor.velocity.Length() > 0.3f))
        {
            fwd = _crawl_dir.Normalized();
        }
        else if ((cam != null))
        {
            fwd = -cam.GlobalTransform.Basis.Z;
            fwd.Y = 0.0f;
            fwd = fwd.Normalized();
        }
        else
        {
            fwd = _crawl_dir.Normalized();
        }
        if ((fwd.LengthSquared() < 0.01f))
        {
            fwd = new Vector3(0.0f, 0.0f, -1.0f);
        }
        Vector3 split_fwd = -fwd;
        float half_volume = (get_volume() * 0.5f);
        float new_target_scale = pow((half_volume / tuning.volume_per_scale_cubed()), (1.0f / 3.0f));
        _refresh_exclusions();
        float d0 = (model.horizontal_support(split_fwd) * 0.45f);
        float d_snap = d0;
        float parent_share = 0.0f;
        Vector3 spawn_offset = Vector3.Zero;
        if (tuning.use_coupled_split)
        {
            bool found = false;
            foreach (float deg in split_angles)
            {
                Vector3 d = split_fwd.Rotated(Vector3.Up, deg_to_rad(deg));
                float r_dir = (model.horizontal_support(d) * ((new_target_scale / maxf(slime_scale, 1e-4f))));
                float need = ((r_dir * 2.0f) + (tuning.skin * 2.0f));
                float reach = (need + 0.4f);
                float fwd_clear = motor.sweep_clear_distance(new_target_scale, (d * reach));
                float back_clear = motor.sweep_clear_distance(new_target_scale, (-d * reach));
                if (((fwd_clear + back_clear) < need))
                {
                    continue;
                }
                split_fwd = d;
                d_snap = need;
                parent_share = clampf((1.0f - (fwd_clear / maxf(need, 1e-4f))), 0.0f, 0.75f);
                d0 = (model.horizontal_support(d) * 0.45f);
                spawn_offset = (d * d0);
                found = true;
                break;
            }
            if (!(found))
            {
                return;
            }
        }
        else
        {
            float clone_radius = (model.rest_max_radius * new_target_scale);
            foreach (Variant deg in new GArray { 0.0f, 45.0f, -45.0f, 90.0f, -90.0f, 180.0f })
            {
                Vector3 d = split_fwd.Rotated(Vector3.Up, deg_to_rad(VFloat(deg)));
                float offset = ((model.horizontal_support(d) + clone_radius) + tuning.skin);
                if (motor.spawn_is_clear((model.foot + (d * offset)), new_target_scale))
                {
                    split_fwd = d;
                    spawn_offset = (d * offset);
                    d0 = offset;
                    d_snap = offset;
                    break;
                }
            }
            if ((spawn_offset == Vector3.Zero))
            {
                return;
            }
        }
        Slime clone = _spawn_fission_clone(clone_role, split_fwd, new_target_scale, spawn_offset);
        if ((clone == null))
        {
            return;
        }
        fission_clone = clone;
        fission_fwd = split_fwd;
        fission_start_scale = slime_scale;
        fission_target_scale = new_target_scale;
        fission_d_snap = d_snap;
        fission_parent_share = parent_share;
        fission_back_done = 0.0f;
        clone.bud_d0 = d0;
        clone.bud_d_snap = d_snap;
        set_volume(half_volume);
        is_fissioning = true;
        fission_timer = 0.0f;
        _fission_snapped = false;
        float k0 = clampf((GetPhysicsProcessDeltaTime() / maxf(tuning.fission_duration, 0.01f)), 0.0f, 1.0f);
        _set_scale_anchored(_parent_scale_for(k0));
    }

    public Slime _spawn_fission_clone(Role clone_role, Vector3 fwd_dir, float clone_target_scale, Vector3 spawn_offset)
    {
        Node parent_node = GetParent();
        if ((parent_node == null))
        {
            return null;
        }
        Slime clone = ((props != null) ? props.take_pooled_slime() : null);
        bool reused = (((clone != null) && is_instance_valid(clone)) && (clone.GetParent() == parent_node));
        if (!(reused))
        {
            if (((clone != null) && is_instance_valid(clone)))
            {
                clone.QueueFree();
            }
            if ((_slime_scene == null))
            {
                _slime_scene = (GD.Load("res://scenes/slime.tscn") as PackedScene);
            }
            if ((_slime_scene == null))
            {
                return null;
            }
            clone = (_slime_scene.Instantiate() as Slime);
            if ((clone == null))
            {
                return null;
            }
        }
        float k_first = ((float)GetPhysicsProcessDeltaTime() / maxf(tuning.fission_duration, 0.01f));
        float clone_start_scale = clampf((slime_scale * pow(maxf(_split_alpha(k_first), 0.0f), (1.0f / 3.0f))), 0.02f, clone_target_scale);
        clone.role = clone_role;
        clone.tuning = tuning;
        clone.props = props;
        clone.floor_mesh = floor_mesh;
        clone.camera = null;
        clone.start_scale = clone_start_scale;
        clone.target_scale = clone_target_scale;
        if (reused)
        {
            clone._activate_from_pool();
        }
        clone.slime_scale = clone_start_scale;
        clone.target_scale = clone_target_scale;
        if ((clone.body != null))
        {
            clone.body.Mesh = _lod_mesh(1);
        }
        clone._velocity_cache = Vector3.Zero;
        clone.Position = (GlobalPosition + spawn_offset);
        clone.Position = clone.Position with { Y = (model.foot.Y + (model.rest_half_height * clone_start_scale)) };
        clone._facing_yaw = _facing_yaw;
        clone.target_leader = ((clone_role == Role.FOLLOWER) ? this : null);
        clone.is_budding = true;
        clone.bud_parent = this;
        clone.bud_timer = 0.0f;
        clone.bud_start_scale = slime_scale;
        clone.bud_sep = spawn_offset.Length();
        clone.bud_target_scale = clone_target_scale;
        clone.bud_fwd = fwd_dir;
        if (reused)
        {
            clone._rng.Seed = ((props != null) ? (ulong)(props.next_slime_seed()) : clone._rng.Seed);
            clone.props.register_slime(clone);
            clone._ai_last_pos = clone.GlobalPosition;
            clone._resolve_model(0.0f, 1.0f, 1.0f);
            clone._apply_transform();
            clone._prev_global_pos = clone.GlobalPosition;
            clone._prev_scale = clone.slime_scale;
            clone._refresh_exclusions();
            clone.motor.recover_overlap();
            clone._sync_proxy();
            return clone;
        }
        parent_node.AddChild(clone);
        clone._prev_global_pos = clone.GlobalPosition;
        clone._prev_scale = clone.slime_scale;
        clone._refresh_exclusions();
        clone.motor.recover_overlap();
        clone._sync_proxy();
        return clone;
    }

    public void merge_nearby_clones()
    {
        if (((((props == null) || is_merging) || is_fissioning) || is_budding))
        {
            return;
        }
        if ((liquid_amt > 0.1f))
        {
            return;
        }
        float merge_rad = maxf((((model.rest_max_radius * slime_scale) * tuning.merge_range_factor) + 1.0f), 14.0f);
        List<Slime> to_merge = new List<Slime>();
        foreach (Slime s in props.registered_slimes)
        {
            if ((((((s == this) || !(is_instance_valid(s))) || s.is_merging) || s.is_fissioning) || s.is_budding))
            {
                continue;
            }
            if ((s.liquid_amt > 0.1f))
            {
                continue;
            }
            float dist = GlobalPosition.DistanceTo(s.GlobalPosition);
            if ((dist > (merge_rad + (s.model.rest_max_radius * s.slime_scale))))
            {
                continue;
            }
            if (!(_merge_path_clear(s)))
            {
                continue;
            }
            to_merge.Add(s);
        }
        if ((to_merge.Count == 0))
        {
            return;
        }
        foreach (Slime s in to_merge)
        {
            s.is_merging = true;
            s.merge_target = this;
            s.merge_timer = 0.0f;
            s.merge_source_scale = s.target_scale;
            s.velocity = Vector3.Zero;
            s.set_shader_param(SN_DRAPE_AMT, 0.0f);
        }
        trigger_poke(new Vector3(0.0f, 0.3f, 0.0f), new Vector3(0.0f, -0.6f, 0.0f));
    }

    public bool _merge_path_clear(Slime other)
    {
        Vector3 from = (other.motor.core_sweep_origin() + new Vector3(0.0f, 0.18f, 0.0f));
        Vector3 to = (motor.core_sweep_origin() + new Vector3(0.0f, 0.18f, 0.0f));
        GArray fr = other.motor.cast_core_sphere(from, (to - from));
        return ((VFloat(fr[1]) >= 0.95f) || (from.DistanceTo(to) <= 5.0f));
    }

    public void _clamp_arena()
    {
        motor.clamp_to_arena(Vector3.Zero, tuning.arena_radius);
    }

    public void _apply_transform()
    {
        Scale = (Vector3.One * slime_scale);
    }
}
