using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeProps : Node3D
{
    [Signal] public delegate void eaten_changedEventHandler(int total);
    public const int SHAPE_BOX = 0;
    public const int SHAPE_PRISM = 1;
    public const int SHAPE_CONE = 2;
    public const int STATE_IDLE = 0;
    public const int STATE_EATING = 1;
    public const int STATE_GONE = 2;
    public const int LAYER_OBSTACLES = 4;
    [Export]
    public Slime slime;
    [Export]
    public MeshInstance3D floor_mesh;
    [Export]
    public Shader prop_shader;
    [Export]
    public int prop_count = 36;
    [Export]
    public int spawn_seed = 0;
    [Export]
    public SlimeTuning tuning;
    [Export]
    public bool enable_test_structures = true;
    [Export]
    public bool enable_food_cubes = true;
    [Export]
    public PackedScene test_fixture_scene = null;
    [ExportGroup("Simulation Tuning")]
    [Export]
    public float press_decay_rate = 15.0f;
    [Export]
    public float engulf_decay_rate = 2.5f;
    [ExportGroup("Structure Colors")]
    [Export]
    public Color gate_color = new Color(0.32f, 0.72f, 0.88f);
    [Export]
    public Color tunnel_color = new Color(0.42f, 0.62f, 0.92f);
    [Export]
    public Color corridor_color = new Color(0.36f, 0.82f, 0.76f);
    [Export]
    public Color wall_color = new Color(0.52f, 0.56f, 0.68f);
    public List<SlimeProps.PropData> props = new List<SlimeProps.PropData>();
    public List<Slime> registered_slimes = new List<Slime>();
    public Slime player_slime = null;
    public int eaten = 0;
    public RandomNumberGenerator _rng = new RandomNumberGenerator();
    public Node3D _prop_root;
    public ShaderMaterial _floor_mat;
    public StaticBody3D _floor_body;
    public GDict _body_to_prop = new GDict();
    public GDict _collider_shape_cache = new GDict();
    public List<SlimeProps.PropData> active_eating_props = new List<SlimeProps.PropData>();
    public const float GRID_CELL = 10.0f;
    private readonly Dictionary<Vector2I, List<PropData>> _grid = new();
    public GArray _candidate_passage_pairs = new GArray();
    public int _spawned_total = 0;
    public List<Slime> _slime_pool = new List<Slime>();
    public Vector3[] _eat_pos_buf = Array.Empty<Vector3>();
    public Vector3[] _eat_param_buf = Array.Empty<Vector3>();
    private readonly List<PropData> _edibleScratch = new(16);
    private float _hintAfter = -1f;
    private static readonly StringName CaveCrystal = new("cave_crystals");
    public List<GDict> _transient_eaten_nodes = new List<GDict>();
    public Node _cached_terrain = null;
    public Vector3[] _box_half_buf = Array.Empty<Vector3>();
    public Vector3[] _solid_pos_buf = Array.Empty<Vector3>();
    public Vector3[] _solid_param_buf = Array.Empty<Vector3>();
    public Vector3[] _solid_half_buf = Array.Empty<Vector3>();
    public Vector3[] _solid_dir_buf = Array.Empty<Vector3>();
    public Vector3[] _blob_pos_buf = Array.Empty<Vector3>();
    public float[] _blob_scale_buf = Array.Empty<float>();
    public GDict _floor_param_cache = new GDict();
    public List<SlimeProps.PropData> _nearby_scratch = new List<SlimeProps.PropData>();
    public List<SlimeProps.PropData> _top_props = new List<SlimeProps.PropData>();
    public List<float> _top_dists = new List<float>();
    public List<Vector3> _top_normals = new List<Vector3>();
    public List<SlimeProps.PropData> _relaxing_props = new List<SlimeProps.PropData>();
    public Vector3 _cn_point = Vector3.Zero;
    public Vector3 _cn_normal = Vector3.Up;
    public static readonly StringName SN_DISSOLVE = new StringName("uDissolve");
    public static readonly StringName SN_SPLAT = new StringName("uSplat");
    public static readonly StringName SN_SPREAD = new StringName("uSpread");
    public static readonly StringName SN_WALL = new StringName("uWall");
    public static readonly StringName SN_SPLAT_DIR = new StringName("uSplatDir");
    public static readonly StringName SN_BLOB_COUNT = new StringName("uBlobCount");
    public static readonly StringName SN_BLOB_POS = new StringName("uBlobPos");
    public static readonly StringName SN_BLOB_SCALE = new StringName("uBlobScale");
    private static readonly StringName SN_PRESS_AMT = new StringName("uPressAmt");
    private static readonly StringName SN_SOLID_DIRTY = new StringName("_solid_dirty");
    private static readonly StringName SN_ACTIVE_SOLID_COUNT = new StringName("uActiveSolidCount");
    private static readonly StringName SN_SOLID_POS = new StringName("uSolidPos");
    private static readonly StringName SN_SOLID_PARAM = new StringName("uSolidParam");
    private static readonly StringName SN_SOLID_HALF = new StringName("uSolidHalf");
    private static readonly StringName SN_SOLID_DIR = new StringName("uSolidDir");

    public partial class PropData : RefCounted
    {
        public MeshInstance3D mesh;
        public ShaderMaterial material;
        public StaticBody3D body;
        public CollisionShape3D collider;
        public float radius = 1.0f;
        public float fp = 1.0f;
        public int shape = 0;
        public float base_r = 1.0f;
        public int sides = 0;
        public float phase = 0.0f;
        public Vector3 half = Vector3.One;
        public int state = 0;
        public float t = 0.0f;
        public float pd = 0.0f;
        public float pv = 0.0f;
        public float p_ro = 0.0f;
        public float p_thr = 1.0f;
        public float hold = 0.0f;
        public Vector3 start = Vector3.Zero;
        public Vector3 off = Vector3.Zero;
        public Vector3 vel = Vector3.Zero;
        public float touch = -1000.0f;
        public Slime touch_slime = null;
        public float cnx = 0.0f;
        public float cnz = 0.0f;
        public float hit_cd = -1000.0f;
        public Slime eater = null;
        public Slime last_presser = null;
        public Vector3 base_scale = Vector3.One;
        public bool is_static = false;
        public float total_mass = 0.0f;
        public float absorbed_mass = 0.0f;
        public float real_volume = 0.0f;
        public float engulf_front = 0.0f;
        public bool duplicate_mat_on_eat = false;
        public bool no_passage_pair = false;
        public bool use_equiv_dim = false;
        public StringName external_group = new StringName("");
        public bool _is_relaxing = false;
        public string food_name = "";
        public float last_refusal = -10f;
        public Vector3 intake_offset;
        public float intake_time;
        public float digest_time;

        public float _poly_area(float r)
        {
            if (((sides >= 3) && (sides < 12)))
            {
                return ((((0.5f * (float)(sides)) * r) * r) * sin((TAU / (float)(sides))));
            }
            return ((PI * r) * r);
        }

        public float calc_real_volume()
        {
            float sx = ((mesh != null) ? mesh.Scale.X : radius);
            float sy = ((mesh != null) ? mesh.Scale.Y : radius);
            float sz = ((mesh != null) ? mesh.Scale.Z : radius);
            int _m1 = shape;
            if (_m1 == SHAPE_BOX)
            {
                real_volume = (((((2.0f * half.X) * sx)) * (((2.0f * half.Y) * sy))) * (((2.0f * half.Z) * sz)));
            }
            else if (_m1 == SHAPE_PRISM)
            {
                real_volume = (((_poly_area(base_r) * sx) * sz) * (((2.0f * half.Y) * sy)));
            }
            else if (_m1 == SHAPE_CONE)
            {
                real_volume = ((((_poly_area(base_r) * sx) * sz) * (((2.0f * half.Y) * sy))) / 3.0f);
            }
            else
            {
                real_volume = ((((4.0f / 3.0f)) * PI) * pow(radius, 3.0f));
            }
            total_mass = real_volume;
            return real_volume;
        }
    }


    public override void _Ready()
    {
        ProcessPhysicsPriority = 100;
        if ((tuning == null))
        {
            tuning = (GD.Load("res://resources/slime_tuning.tres") as SlimeTuning);
        }
        if ((prop_shader == null))
        {
            prop_shader = GD.Load<Shader>("res://shaders/prop.gdshader");
        }
        if ((spawn_seed == 0))
        {
            _rng.Randomize();
        }
        else
        {
            _rng.Seed = (ulong)(spawn_seed);
        }
        if ((floor_mesh == null))
        {
            floor_mesh = (GetNodeOrNull("../Floor") as MeshInstance3D);
        }
        if ((floor_mesh != null))
        {
            _floor_mat = (floor_mesh.MaterialOverride as ShaderMaterial);
        }
        _ensure_prop_root();
        _add_floor_collider();
        if (enable_test_structures)
        {
            _spawn_test_structures();
        }
        if (enable_food_cubes)
        {
            _spawn_props();
        }
        _spawned_total = props.Count;
        ResizeArray(ref _eat_pos_buf, 6);
        ResizeArray(ref _eat_param_buf, 6);
        ResizeArray(ref _box_half_buf, 6);
        ResizeArray(ref _solid_pos_buf, 8);
        ResizeArray(ref _solid_param_buf, 8);
        ResizeArray(ref _solid_half_buf, 8);
        ResizeArray(ref _solid_dir_buf, 8);
        ResizeArray(ref _blob_pos_buf, 8);
        ResizeArray(ref _blob_scale_buf, 8);
        rebuild_grid();
        if ((slime != null))
        {
            register_slime(slime);
        }
    }

    public void register_slime(Slime s)
    {
        if (!(registered_slimes.Contains(s)))
        {
            registered_slimes.Add(s);
            if ((s.role == Slime.Role.PLAYER))
            {
                player_slime = s;
            }
            refresh_follower_slots();
        }
    }

    public void unregister_slime(Slime s)
    {
        registered_slimes.Remove(s);
        if ((player_slime == s))
        {
            player_slime = null;
        }
        foreach (SlimeProps.PropData p in props)
        {
            if ((p.last_presser == s))
            {
                p.last_presser = null;
                p.pd = 0.0f;
                p.pv = 0.0f;
                p.hold = 0.0f;
            }
            if ((p.touch_slime == s))
            {
                p.touch_slime = null;
            }
        }
        refresh_follower_slots();
    }

    public void refresh_follower_slots()
    {
        GDict counts = new GDict();
        foreach (Slime s in registered_slimes)
        {
            if ((!(is_instance_valid(s)) || (s.role != Slime.Role.FOLLOWER)))
            {
                continue;
            }
            Slime leader = s.target_leader;
            if (((leader == null) || !(is_instance_valid(leader))))
            {
                s.follower_slot_index = 0;
                continue;
            }
            int n = DInt(counts, leader, 0);
            s.follower_slot_index = n;
            counts[leader] = (n + 1);
        }
    }

    public void recycle_slime(Slime s)
    {
        s._prepare_for_pool();
        if ((!(_slime_pool.Contains(s)) && (_slime_pool.Count < 8)))
        {
            _slime_pool.Add(s);
        }
    }

    public Slime take_pooled_slime()
    {
        while (!((_slime_pool.Count == 0)))
        {
            Slime s = PopBack(_slime_pool);
            if (is_instance_valid(s))
            {
                return s;
            }
        }
        return null;
    }

    public int next_slime_seed()
    {
        return (int)(_rng.Randi());
    }

    public void slime_ticked(Slime _s, float _dt)
    {
    }

    public override void _PhysicsProcess(double _delta_d)
    {
        float delta = (float)_delta_d;
        step(delta);
    }

    public void step(float dt)
    {
        foreach (Slime s in registered_slimes)
        {
            if (!(is_instance_valid(s)))
            {
                continue;
            }
            if (!s.is_merging && !s.is_budding && !s.is_fissioning && !s.is_dead &&
                !s.dev_mode && !s._is_sleeping)
            {
                _register_motor_contacts(s, dt);
                _process_edible_props(s, dt);
                _process_world_eating(s, dt);
            }
            else if (s.pressing_props.Count != 0)
            {
                s.pressing_props.Clear();
            }
            _update_inside_props(s, dt);
            _update_slime_splat(s, dt);
        }
        _separate_slimes();
        foreach (Slime s in registered_slimes)
        {
            if (!(is_instance_valid(s)))
            {
                continue;
            }
            _update_eat_uniforms(s, dt);
            _update_solid_uniforms(s);
        }
        _update_transient_eaten(dt);
        for (int i = (_relaxing_props.Count - 1); i > -1; i += -1)
        {
            SlimeProps.PropData p = _relaxing_props[i];
            if (((p.state != STATE_IDLE) || (((p.pd <= 0.0f) && (p.engulf_front <= 0.0f)))))
            {
                p._is_relaxing = false;
                _relaxing_props.RemoveAt(i);
                continue;
            }
            Slime presser = p.last_presser;
            if ((((presser != null) && is_instance_valid(presser)) && presser.pressing_props.Contains(p)))
            {
                continue;
            }
            p.pd = maxf(0.0f, (p.pd * exp((-press_decay_rate * dt))));
            p.pv = 0.0f;
            p.engulf_front = maxf(0.0f, (p.engulf_front - (dt * engulf_decay_rate)));
            if (((p.pd <= 0.001f) && (p.engulf_front <= 0.001f)))
            {
                p.pd = 0.0f;
                p.engulf_front = 0.0f;
                p.last_presser = null;
                p.hold = 0.0f;
                p._is_relaxing = false;
                _relaxing_props.RemoveAt(i);
            }
        }
        _update_digesting_props(dt);
        _update_floor_shadows();
    }

    private struct SeparationBody
    {
        internal Slime Slime;
        internal Vector2 Xz;
        internal float Bottom, Top, Reach, Mass;
    }

    // This is per ecosystem, only used synchronously within step(). Grow with actual active
    // clone count, keep no references to bodies afterwards, and reuse all working storage.
    private readonly List<SeparationBody> _separationBodies = new(8);
    private readonly List<(int Left, int Right)> _separationPairs = new(16);
    private Vector2[] _separationPushes = new Vector2[8];
    private Vector2[] _separationDenied = new Vector2[8];
    private static readonly Comparison<SeparationBody> CompareSeparationX =
        (a, b) => a.Xz.X < b.Xz.X ? -1 : (b.Xz.X < a.Xz.X ? 1 : 0);

    public void _separate_slimes()
    {
        if (registered_slimes.Count < 2)
            return;
        if (!tuning.use_analytic_slime_collision)
        {
            _separate_slimes_legacy();
            return;
        }
        try
        {
            var bodies = _separationBodies;
            float maxReach = GatherSeparationBodies();
            int count = bodies.Count;
            if (count < 2)
                return;
            PrepareSeparationBuffers(count);
            bodies.Sort(CompareSeparationX);
            var pairs = _separationPairs;
            var pushes = _separationPushes;
            var denied = _separationDenied;
            for (int iter = 0; iter < 2; iter++)
            {
                Array.Clear(pushes, 0, count);
                pairs.Clear();
                for (int i = 0; i < count; i++)
                {
                    var a = bodies[i];
                    for (int j = i + 1; j < count; j++)
                    {
                        var b = bodies[j];
                        if (b.Xz.X - a.Xz.X > maxReach * 2.0f)
                            break;
                        if (AccumulateSeparation(a, b, ref pushes[i], ref pushes[j]))
                            pairs.Add((i, j));
                    }
                }
                if (pairs.Count == 0)
                    return;

                bool moved = false;
                Array.Clear(denied, 0, count);
                for (int i = 0; i < count; i++)
                {
                    Slime slime = bodies[i].Slime;
                    Vector2 push = pushes[i];
                    if (!is_instance_valid(slime) || push.LengthSquared() < 1e-8f)
                        continue;
                    float cap = (bodies[i].Reach * tuning.max_step_fraction) * 0.5f;
                    if (push.Length() > cap)
                        push *= cap / push.Length();
                    Vector2 n = push.Normalized();
                    float frac = slime.motor.apply_slime_separation(new Vector3(push.X, 0, push.Y), new Vector3(n.X, 0, n.Y));
                    if (frac < 0.999f)
                        denied[i] = push * (1.0f - frac);
                    if (frac > 1e-4f)
                    {
                        moved = true;
                        slime._sync_proxy();
                    }
                }
                foreach (var (i, j) in pairs)
                {
                    Slime a = bodies[i].Slime, b = bodies[j].Slime;
                    if (!is_instance_valid(a) || !is_instance_valid(b))
                        continue;
                    if (denied[i].LengthSquared() > 1e-8f)
                    {
                        Vector2 da = denied[i];
                        Vector3 pushA = new(-da.X, 0, -da.Y);
                        if (b.motor.apply_slime_separation(pushA, pushA.Normalized()) > 1e-4f)
                        {
                            b._sync_proxy();
                            moved = true;
                        }
                        denied[i] = Vector2.Zero;
                    }
                    if (denied[j].LengthSquared() > 1e-8f)
                    {
                        Vector2 db = denied[j];
                        Vector3 pushB = new(-db.X, 0, -db.Y);
                        if (a.motor.apply_slime_separation(pushB, pushB.Normalized()) > 1e-4f)
                        {
                            a._sync_proxy();
                            moved = true;
                        }
                        denied[j] = Vector2.Zero;
                    }
                }
                if (!moved)
                    return;
                for (int i = 0; i < count; i++)
                {
                    var body = bodies[i];
                    if (is_instance_valid(body.Slime))
                    {
                        Vector3 p = body.Slime.GlobalPosition;
                        body.Xz = new Vector2(p.X, p.Z);
                        bodies[i] = body;
                    }
                }
            }
        }
        finally
        {
            _separationBodies.Clear();
        }
    }

    public void _separate_slimes_legacy()
    {
        if (registered_slimes.Count < 2)
            return;
        try
        {
            GatherSeparationBodies();
            var bodies = _separationBodies;
            int count = bodies.Count;
            if (count < 2)
                return;
            PrepareSeparationBuffers(count);
            var pushes = _separationPushes;
            Array.Clear(pushes, 0, count);
            // The legacy solver intentionally retains registration order and its single pass.
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                    AccumulateSeparation(bodies[i], bodies[j], ref pushes[i], ref pushes[j]);
            for (int i = 0; i < count; i++)
            {
                Slime slime = bodies[i].Slime;
                Vector2 push = pushes[i];
                if (!is_instance_valid(slime) || push.LengthSquared() < 1e-8f)
                    continue;
                float cap = ((slime.model.rest_max_radius * slime.model.scale) * tuning.max_step_fraction) * 0.5f;
                if (push.Length() > cap)
                    push *= cap / push.Length();
                slime.motor.move_horizontal(new Vector3(push.X, 0, push.Y));
                slime._sync_proxy();
            }
        }
        finally
        {
            _separationBodies.Clear();
        }
    }

    private float GatherSeparationBodies()
    {
        float maxReach = 0;
        foreach (Slime slime in registered_slimes)
        {
            if (!is_instance_valid(slime) || slime.is_merging || slime.model == null)
                continue;
            var model = slime.model;
            Vector3 p = slime.GlobalPosition;
            float bottom = p.Y + (-model.rest_half_height * model.scale);
            float reach = model.rest_max_radius * model.scale;
            _separationBodies.Add(new SeparationBody
            {
                Slime = slime, Xz = new Vector2(p.X, p.Z),
                Bottom = bottom, Top = bottom + model.full_height,
                Reach = reach, Mass = slime.get_volume() * (slime.role == Slime.Role.PLAYER ? 2.0f : 1.0f)
            });
            maxReach = maxf(maxReach, reach);
        }
        return maxReach;
    }

    private void PrepareSeparationBuffers(int count)
    {
        if (_separationPushes.Length >= count)
            return;
        int capacity = Math.Max(count, _separationPushes.Length * 2);
        _separationPushes = new Vector2[capacity];
        _separationDenied = new Vector2[capacity];
    }

    private bool AccumulateSeparation(SeparationBody a, SeparationBody b, ref Vector2 pushA, ref Vector2 pushB)
    {
        if (_pair_exempt(a.Slime, b.Slime) ||
            a.Top <= b.Bottom + tuning.skin || b.Top <= a.Bottom + tuning.skin)
            return false;
        Vector2 d = b.Xz - a.Xz;
        float dist = d.Length();
        Vector2 dir = dist > 1e-5f ? d / dist : Vector2.Right;
        float ra = a.Slime.model.horizontal_support(new Vector3(dir.X, 0, dir.Y));
        float rb = b.Slime.model.horizontal_support(new Vector3(-dir.X, 0, -dir.Y));
        float pen = ((ra + rb) - tuning.skin) - dist;
        if (pen <= 0)
            return false;
        float total = a.Mass + b.Mass;
        if (total <= 1e-6f)
            return false;
        pushA -= dir * ((pen * b.Mass) / total);
        pushB += dir * ((pen * a.Mass) / total);
        return true;
    }

    public bool _pair_exempt(Slime a, Slime b)
    {
        if ((a.is_merging || b.is_merging))
        {
            return true;
        }
        if (((a.is_budding && (a.bud_parent == b)) && !(((a._bud_snapped && a._bud_clear)))))
        {
            return true;
        }
        if (((b.is_budding && (b.bud_parent == a)) && !(((b._bud_snapped && b._bud_clear)))))
        {
            return true;
        }
        if (((a.is_fissioning && (a.fission_clone == b)) && !(((b._bud_snapped && b._bud_clear)))))
        {
            return true;
        }
        if (((b.is_fissioning && (b.fission_clone == a)) && !(((a._bud_snapped && a._bud_clear)))))
        {
            return true;
        }
        return false;
    }

    public void _add_floor_collider()
    {
        _floor_body = new StaticBody3D();
        _floor_body.Name = "FloorCollider";
        _floor_body.CollisionLayer = (uint)(LAYER_OBSTACLES);
        _floor_body.CollisionMask = (uint)(0);
        _floor_body.Position = new Vector3(0.0f, (tuning.floor_y - 0.5f), 0.0f);
        AddChild(_floor_body);
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D box = new BoxShape3D();
        box.Size = new Vector3(400.0f, 1.0f, 400.0f);
        cs.Shape = box;
        _floor_body.AddChild(cs);
    }

    public Shape3D _make_collider_shape(SlimeProps.PropData p)
    {
        string key = FormatArgs("%d|%.3f,%.3f,%.3f|%.3f|%.3f|%d", p.shape, p.half.X, p.half.Y, p.half.Z, p.base_r, p.radius, p.sides);
        if (_collider_shape_cache.ContainsKey(key))
        {
            return VObj<Shape3D>(_collider_shape_cache[key]);
        }
        Shape3D built = null;
        int _m1 = p.shape;
        if (_m1 == SHAPE_BOX)
        {
            BoxShape3D box = new BoxShape3D();
            box.Size = (p.half * 2.0f);
            built = box;
        }
        else if (_m1 == SHAPE_PRISM)
        {
            if (((p.sides >= 3) && (p.sides < 12)))
            {
                var pts = new List<Vector3>();
                for (int i = 0; i < p.sides; i++)
                {
                    float a = ((TAU * (float)(i)) / (float)(p.sides));
                    pts.Add(new Vector3((sin(a) * p.base_r), -p.half.Y, (cos(a) * p.base_r)));
                    pts.Add(new Vector3((sin(a) * p.base_r), p.half.Y, (cos(a) * p.base_r)));
                }
                ConvexPolygonShape3D convex = new ConvexPolygonShape3D();
                convex.SetPoints(pts.ToArray());
                built = convex;
            }
            else
            {
                CylinderShape3D cyl = new CylinderShape3D();
                cyl.Radius = p.base_r;
                cyl.Height = (p.half.Y * 2.0f);
                built = cyl;
            }
        }
        else if (_m1 == SHAPE_CONE)
        {
            int n = maxi(p.sides, 12);
            var pts = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float a = ((TAU * (float)(i)) / (float)(n));
                pts.Add(new Vector3((sin(a) * p.base_r), -p.half.Y, (cos(a) * p.base_r)));
            }
            pts.Add(new Vector3(0.0f, p.half.Y, 0.0f));
            ConvexPolygonShape3D convex = new ConvexPolygonShape3D();
            convex.SetPoints(pts.ToArray());
            built = convex;
        }
        if ((built == null))
        {
            SphereShape3D sphere = new SphereShape3D();
            sphere.Radius = p.radius;
            built = sphere;
        }
        _collider_shape_cache[key] = built;
        return built;
    }

    public void _attach_collider(SlimeProps.PropData p)
    {
        StaticBody3D body = new StaticBody3D();
        body.Name = "Body";
        body.CollisionLayer = ((p.state == STATE_IDLE) ? (uint)(LAYER_OBSTACLES) : (uint)(0));
        body.CollisionMask = (uint)(0);
        p.mesh.AddChild(body);
        CollisionShape3D cs = new CollisionShape3D();
        cs.Shape = _make_collider_shape(p);
        body.AddChild(cs);
        p.body = body;
        p.collider = cs;
        body.SetMeta(new StringName("occluder_visual"), p.mesh);
        _body_to_prop[body] = p;
    }

    public Node3D _ensure_prop_root()
    {
        if (((_prop_root == null) || !(is_instance_valid(_prop_root))))
        {
            _prop_root = (GetNodeOrNull("Generated") as Node3D);
            if ((_prop_root == null))
            {
                _prop_root = new Node3D();
                _prop_root.Name = "Generated";
                AddChild(_prop_root);
            }
        }
        return _prop_root;
    }

    public SlimeProps.PropData register_external_prop(MeshInstance3D mi, ShaderMaterial mat, int p_shape, Vector3 half_ext, float p_base_r, int p_sides, float volume_override = -1.0f, bool add_to_total = true, StringName group_tag = null, bool duplicate_mat_on_eat = true, bool equiv_dim = true, bool no_passage = true)
    {
        group_tag ??= new StringName("");
        if (((mi == null) || !(is_instance_valid(mi))))
        {
            return null;
        }
        Node3D root = _ensure_prop_root();
        if ((mi.GetParent() != root))
        {
            Transform3D saved_xf = mi.GlobalTransform;
            if ((mi.GetParent() != null))
            {
                mi.GetParent().RemoveChild(mi);
            }
            root.AddChild(mi);
            mi.GlobalTransform = saved_xf;
        }
        PropData p = new PropData();
        p.is_static = false;
        p.shape = p_shape;
        p.half = half_ext;
        p.base_r = p_base_r;
        p.sides = p_sides;
        Vector3 sc = mi.Scale;
        Vector3 h_w = (half_ext * sc);
        p.radius = maxf(h_w.X, maxf(h_w.Y, h_w.Z));
        p.fp = new Vector2(h_w.X, h_w.Z).Length();
        p.material = mat;
        p.duplicate_mat_on_eat = duplicate_mat_on_eat;
        p.no_passage_pair = no_passage;
        p.use_equiv_dim = equiv_dim;
        p.external_group = group_tag;
        p.mesh = mi;
        p.base_scale = mi.Scale;
        if ((volume_override > 0.0f))
        {
            p.real_volume = volume_override;
            p.total_mass = volume_override;
        }
        else
        {
            p.calc_real_volume();
        }
        _attach_collider(p);
        props.Add(p);
        _grid_insert(p);
        if (add_to_total)
        {
            _spawned_total += 1;
        }
        return p;
    }

    public void clear_external_group(StringName group_tag)
    {
        for (int i = (props.Count - 1); i > -1; i += -1)
        {
            SlimeProps.PropData p = props[i];
            if ((p.external_group != group_tag))
            {
                continue;
            }
            _grid_remove(p);
            if ((p.body != null))
            {
                _body_to_prop.Remove(p.body);
            }
            if (((p.eater != null) && is_instance_valid(p.eater)))
            {
                p.eater.inside_props.Remove(p);
            }
            active_eating_props.Remove(p);
            for (int idx = (_candidate_passage_pairs.Count - 1); idx > -1; idx += -1)
            {
                GDict pair = VDict(_candidate_passage_pairs[idx]);
                if ((((SlimeProps.PropData)pair["a"] == p) || ((SlimeProps.PropData)pair["b"] == p)))
                {
                    _candidate_passage_pairs.RemoveAt(idx);
                }
            }
            if (((p.mesh != null) && is_instance_valid(p.mesh)))
            {
                p.mesh.QueueFree();
            }
            p.mesh = null;
            p.body = null;
            p.collider = null;
            p.material = null;
            props.RemoveAt(i);
            if (((p.state == STATE_IDLE) && (_spawned_total > 0)))
            {
                _spawned_total -= 1;
            }
        }
    }

    public void _set_prop_solid(SlimeProps.PropData p, bool solid)
    {
        if ((p.body != null))
        {
            p.body.CollisionLayer = (solid ? (uint)(LAYER_OBSTACLES) : (uint)(0));
        }
    }

    public void rebuild_grid()
    {
        _grid.Clear();
        foreach (SlimeProps.PropData p in props)
        {
            if ((((p.state == STATE_IDLE) && (p.mesh != null)) && is_instance_valid(p.mesh)))
            {
                _grid_insert(p);
            }
        }
        rebuild_passage_pairs();
    }

    public void rebuild_passage_pairs()
    {
        List<SlimeProps.PropData> idle = new List<SlimeProps.PropData>();
        foreach (SlimeProps.PropData p in props)
        {
            if (((((p.state == STATE_IDLE) && !(p.no_passage_pair)) && (p.mesh != null)) && is_instance_valid(p.mesh)))
            {
                idle.Add(p);
            }
        }
        _candidate_passage_pairs.Clear();
        for (int i = 0; i < idle.Count; i++)
        {
            SlimeProps.PropData a = idle[i];
            Vector3 ax = a.mesh.GlobalPosition;
            for (int j = (i + 1); j < idle.Count; j++)
            {
                SlimeProps.PropData b = idle[j];
                Vector3 bx = b.mesh.GlobalPosition;
                if ((new Vector2((ax.X - bx.X), (ax.Z - bx.Z)).LengthSquared() > 144.0f))
                {
                    continue;
                }
                GDict m = _measure_pair_geometry(a, b);
                if ((m.Count == 0))
                {
                    continue;
                }
                if (((VFloat(m["width"]) >= GRID_CELL) || (VFloat(m["half_length"]) < 0.025f)))
                {
                    continue;
                }
                _candidate_passage_pairs.Add(new GDict { { "a", a }, { "b", b } });
            }
        }
    }

    public Vector2I _grid_key(Vector3 pos)
    {
        return new Vector2I(floori((pos.X / GRID_CELL)), floori((pos.Z / GRID_CELL)));
    }

    public void _grid_insert(PropData p)
    {
        var key = _grid_key(p.mesh.GlobalPosition);
        if (!_grid.TryGetValue(key, out var bucket))
            _grid.Add(key, bucket = new List<PropData>(4));
        bucket.Add(p);
    }

    public void _grid_remove(PropData p)
    {
        if (!is_instance_valid(p.mesh)) return;
        var key = _grid_key(p.mesh.GlobalPosition);
        if (!_grid.TryGetValue(key, out var bucket)) return;
        bucket.Remove(p);
        if (bucket.Count == 0) _grid.Remove(key);
    }

    // Shared by intake, AI and gel deformation. These are per-tick probes;
    // avoid converting every cell and item to and from a Godot Variant.
    public void query_nearby_props_into(Vector2 xz, float radius, List<PropData> result)
    {
        result.Clear();
        if (_grid.Count == 0) return;
        float r2 = radius * radius;
        int x0 = floori((xz.X - radius) / GRID_CELL), x1 = floori((xz.X + radius) / GRID_CELL);
        int z0 = floori((xz.Y - radius) / GRID_CELL), z1 = floori((xz.Y + radius) / GRID_CELL);
        for (int cx = x0; cx <= x1; cx++)
        for (int cz = z0; cz <= z1; cz++)
        {
            if (!_grid.TryGetValue(new Vector2I(cx,cz), out var bucket)) continue;
            foreach (var p in bucket)
            {
                if (!is_instance_valid(p.mesh)) continue;
                var pos = p.mesh.GlobalPosition;
                float dx = pos.X - xz.X, dz = pos.Z - xz.Y;
                if (dx*dx + dz*dz <= r2) result.Add(p);
            }
        }
    }

    public List<SlimeProps.PropData> query_nearby_props(Vector2 xz, float radius)
    {
        List<SlimeProps.PropData> @out = new List<SlimeProps.PropData>();
        query_nearby_props_into(xz, radius, @out);
        return @out;
    }

    internal void AddFoodExclusions(Slime s, List<Rid> rids)
    {
        foreach (SlimeProps.PropData p in active_eating_props)
        {
            if (((p.eater == s) && (p.body != null)))
            {
                rids.Add(p.body.GetRid());
            }
        }
        foreach (Variant item in s.pressing_props)
        {
            if (item.AsGodotObject() is PropData p && p.state == STATE_IDLE &&
                p.last_presser == s && p.engulf_front >= .85f && is_instance_valid(p.body))
                rids.Add(p.body.GetRid());
        }
    }

    public SlimeProps.PropData _prop_of_body(GodotObject body)
    {
        if ((body == null))
        {
            return null;
        }
        return VObj<SlimeProps.PropData>(DGet(_body_to_prop, body, default));
    }

    public SlimeProps.PropData _spawn_cube_box(string cname, Vector3 pos, Vector3 size, Color color, bool p_static)
    {
        BoxMesh box = new BoxMesh();
        box.Size = size;
        PropData p = new PropData();
        p.is_static = p_static;
        p.shape = SHAPE_BOX;
        p.half = (size * 0.5f);
        p.radius = (maxf(size.X, maxf(size.Y, size.Z)) * 0.5f);
        p.fp = (new Vector2(size.X, size.Z).Length() * 0.5f);
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = prop_shader;
        mat.SetShaderParameter("uColor", color);
        mat.SetShaderParameter("uDissolve", 0.0f);
        p.material = mat;
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = cname;
        mi.Mesh = box;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        _prop_root.AddChild(mi);
        p.mesh = mi;
        p.base_scale = Vector3.One;
        p.calc_real_volume();
        _attach_collider(p);
        props.Add(p);
        return p;
    }

    public void _spawn_props()
    {
        GArray row1_sizes = new GArray { 0.55f, 0.65f, 0.75f, 0.85f, 0.95f, 1.05f, 1.15f };
        for (int i = 0; i < row1_sizes.Count; i++)
        {
            float s = VFloat(row1_sizes[i]);
            float x = (-7.8f + ((float)(i) * 2.6f));
            float z = -9.0f;
            Color col = _hsl((0.32f - ((float)(i) * 0.04f)), 0.70f, 0.58f);
            _spawn_cube_box(Format("EdibleCube_S%d", i), new Vector3(x, (tuning.floor_y + (s * 0.5f)), z), new Vector3(s, s, s), col, false);
        }
        GArray row2_sizes = new GArray { 1.25f, 1.40f, 1.60f, 1.80f, 2.05f, 2.35f };
        for (int i = 0; i < row2_sizes.Count; i++)
        {
            float s = VFloat(row2_sizes[i]);
            float x = (-8.75f + ((float)(i) * 3.5f));
            float z = -14.0f;
            Color col = _hsl((0.08f - ((float)(i) * 0.012f)), 0.75f, 0.56f);
            _spawn_cube_box(Format("EdibleCube_L%d", i), new Vector3(x, (tuning.floor_y + (s * 0.5f)), z), new Vector3(s, s, s), col, false);
        }
    }

    public void _spawn_test_structures()
    {
        Color gate_col = gate_color;
        Color tunnel_col = tunnel_color;
        Color corridor_col = corridor_color;
        Color wall_col = wall_color;
        Vector3 gate_28 = new Vector3(-9.0f, 0.0f, 9.0f);
        foreach (Variant side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("Gate28_%s", (((VInt(side) < 0) ? "L" : "R"))), (gate_28 + new Vector3((VFloat(side) * ((1.4f + 0.7f))), (tuning.floor_y + 1.5f), 0.0f)), new Vector3(1.4f, 3.0f, 1.4f), gate_col, true);
        }
        Vector3 gate_14 = new Vector3(0.0f, 0.0f, 9.0f);
        foreach (Variant side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("Gate14_%s", (((VInt(side) < 0) ? "L" : "R"))), (gate_14 + new Vector3((VFloat(side) * ((0.7f + 0.7f))), (tuning.floor_y + 1.5f), 0.0f)), new Vector3(1.4f, 3.0f, 1.4f), gate_col, true);
        }
        Vector3 gate_11 = new Vector3(8.0f, 0.0f, 9.0f);
        foreach (Variant side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("Gate11_%s", (((VInt(side) < 0) ? "L" : "R"))), (gate_11 + new Vector3((VFloat(side) * ((0.56f + 0.7f))), (tuning.floor_y + 1.5f), 0.0f)), new Vector3(1.4f, 3.0f, 1.4f), gate_col, true);
        }
        Vector3 gate_05 = new Vector3(15.5f, 0.0f, 9.0f);
        foreach (Variant side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("Gate05_%s", (((VInt(side) < 0) ? "L" : "R"))), (gate_05 + new Vector3((VFloat(side) * ((0.275f + 0.7f))), (tuning.floor_y + 1.5f), 0.0f)), new Vector3(1.4f, 3.0f, 1.4f), wall_col, true);
        }
        Vector3 bridge_low = new Vector3(-11.0f, 0.0f, 1.0f);
        _spawn_cube_box("LowTunnel_Roof", (bridge_low + new Vector3(0.0f, ((tuning.floor_y + 0.75f) + 0.35f), 0.0f)), new Vector3(3.6f, 0.7f, 3.0f), tunnel_col, true);
        foreach (Variant leg_side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("LowTunnel_Leg_%s", (((VInt(leg_side) < 0) ? "L" : "R"))), (bridge_low + new Vector3((VFloat(leg_side) * 1.5f), (tuning.floor_y + 0.375f), 0.0f)), new Vector3(0.6f, 0.75f, 3.0f), tunnel_col, true);
        }
        Vector3 bridge_med = new Vector3(-11.0f, 0.0f, -5.5f);
        _spawn_cube_box("MedTunnel_Roof", (bridge_med + new Vector3(0.0f, ((tuning.floor_y + 1.25f) + 0.35f), 0.0f)), new Vector3(3.6f, 0.7f, 2.6f), tunnel_col, true);
        foreach (Variant leg_side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("MedTunnel_Leg_%s", (((VInt(leg_side) < 0) ? "L" : "R"))), (bridge_med + new Vector3((VFloat(leg_side) * 1.5f), (tuning.floor_y + 0.625f), 0.0f)), new Vector3(0.6f, 1.25f, 2.6f), tunnel_col, true);
        }
        Vector3 corr_pos = new Vector3(11.0f, 0.0f, 1.5f);
        foreach (Variant side in new GArray { -1.0f, 1.0f })
        {
            _spawn_cube_box(Format("CorridorWall_%s", (((VInt(side) < 0) ? "L" : "R"))), (corr_pos + new Vector3((VFloat(side) * ((0.75f + 0.6f))), (tuning.floor_y + 1.4f), 0.0f)), new Vector3(1.2f, 2.8f, 4.4f), corridor_col, true);
        }
        _spawn_cube_box("SlalomCube_A", new Vector3(9.4f, (tuning.floor_y + 1.1f), -4.2f), new Vector3(1.6f, 2.2f, 1.6f), corridor_col, true);
        _spawn_cube_box("SlalomCube_B", new Vector3(12.6f, (tuning.floor_y + 1.1f), -5.8f), new Vector3(1.6f, 2.2f, 1.6f), corridor_col, true);
        _spawn_cube_box("SlalomCube_C", new Vector3(9.4f, (tuning.floor_y + 1.1f), -7.4f), new Vector3(1.6f, 2.2f, 1.6f), corridor_col, true);
        _spawn_cube_box("SolidWall_Test", new Vector3(-12.5f, (tuning.floor_y + 1.5f), -11.5f), new Vector3(1.2f, 3.0f, 5.0f), wall_col, true);
    }

    public static bool evaluate_vegetation_scatter(float normal_y, float height, float min_h = 4.0f, float max_h = 75.0f)
    {
        if (((height < min_h) || (height > max_h)))
        {
            return false;
        }
        return (normal_y >= 0.866f);
    }

    public static bool evaluate_rock_scatter(float normal_y, float ridge_val, float height, float min_h = 1.5f, float max_h = 135.0f, float min_rock_norm_y = 0.42f)
    {
        if (((height < min_h) || (height > max_h)))
        {
            return false;
        }
        if ((normal_y < min_rock_norm_y))
        {
            return false;
        }
        bool is_steep = (normal_y <= 0.94f);
        bool is_ridge = (ridge_val >= 0.62f);
        return (is_steep || is_ridge);
    }

    public static bool is_far_from_trees(float x, float z, List<Vector3> tree_positions, float min_dist)
    {
        float min_d_sq = (min_dist * min_dist);
        foreach (Vector3 tp in tree_positions)
        {
            float dx = (tp.X - x);
            float dz = (tp.Z - z);
            if (((((dx * dx) + (dz * dz))) < min_d_sq))
            {
                return false;
            }
        }
        return true;
    }

    public static Transform3D compute_grounded_transform(Vector4 surf, float yaw, float scale_xz, float scale_y, float root_burial = 0.15f, float normal_blend = 0.20f, float pitch = 0.0f, float roll = 0.0f)
    {
        float y = (surf.W - root_burial);
        Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
        Vector3 up = (((Vector3.Up * ((1.0f - normal_blend))) + (normal * normal_blend))).Normalized();
        Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
        Vector3 right = up.Cross(fwd).Normalized();
        fwd = right.Cross(up).Normalized();
        Basis basis = new Basis((right * scale_xz), (up * scale_y), (fwd * scale_xz));
        if ((absf(pitch) > 1e-4f))
        {
            basis = basis.Rotated(right, pitch);
        }
        if ((absf(roll) > 1e-4f))
        {
            basis = basis.Rotated(fwd, roll);
        }
        return new Transform3D(basis, new Vector3(surf.X, y, surf.Z));
    }

    public Color _hsl(float h, float s, float l)
    {
        if ((s <= 0.0f))
        {
            return new Color(l, l, l);
        }
        float q = ((l < 0.5f) ? (l * ((1.0f + s))) : ((l + s) - (l * s)));
        float p = ((2.0f * l) - q);
        return new Color(_hue(p, q, (h + (1.0f / 3.0f))), _hue(p, q, h), _hue(p, q, (h - (1.0f / 3.0f))));
    }

    public float _hue(float p, float q, float t)
    {
        if ((t < 0.0f))
        {
            t += 1.0f;
        }
        if ((t > 1.0f))
        {
            t -= 1.0f;
        }
        if ((t < (1.0f / 6.0f)))
        {
            return (p + ((((q - p)) * 6.0f) * t));
        }
        if ((t < 0.5f))
        {
            return q;
        }
        if ((t < (2.0f / 3.0f)))
        {
            return (p + ((((q - p)) * ((2.0f - t))) * 6.0f));
        }
        return p;
    }

    public float _prop_size_ratio(Slime s, SlimeProps.PropData p)
    {
        float S = maxf(s.model.scale, 1e-4f);
        Vector3 he = _half_of(p);
        float prop_max_dim = (2.0f * maxf(he.X, maxf(he.Y, he.Z)));
        if (p.use_equiv_dim)
        {
            float eq_dim = (2.0f * pow(maxf(((he.X * he.Y) * he.Z), 1e-6f), (1.0f / 3.0f)));
            prop_max_dim = lerpf(eq_dim, prop_max_dim, 0.5f);
        }
        float slime_h = (s.model.rest_full_height * S);
        float dim_ratio = (prop_max_dim / maxf(slime_h, 1e-4f));
        float vol_ratio = (p.real_volume / maxf(1e-4f, s.get_volume()));
        return maxf(vol_ratio, pow(dim_ratio, 1.45f));
    }

    public bool is_edible_by_push(Slime s, SlimeProps.PropData p)
    {
        if ((((p.state != STATE_IDLE) || p.is_static) || (p.mesh == null)))
        {
            return false;
        }
        return (_prop_size_ratio(s, p) <= 0.78f);
    }

    public void devour(SlimeProps.PropData p, Slime s)
    {
        if ((p.state == STATE_IDLE))
        {
            _begin_eating(p, s);
        }
    }

    public void record_external_eat(int count = 1)
    {
        eaten += count;
        EmitSignal(SignalName.eaten_changed, eaten);
    }

    public void spawn_transient_eat_visual(Mesh mesh, Transform3D world_xf, Slime eater)
    {
        if ((((mesh == null) || (eater == null)) || !(is_instance_valid(eater))))
        {
            return;
        }
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = mesh;
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _ensure_prop_root().AddChild(mi);
        mi.GlobalTransform = world_xf;
        _transient_eaten_nodes.Add(new GDict { { "node", mi }, { "eater", eater }, { "start_pos", world_xf.Origin }, { "start_scale", world_xf.Basis.get_scale() }, { "t", 0.0f }, { "dur", 0.42f } });
    }

    // Buildings and batched shop displays are scenery. Loose produce is
    // registered individually, with its own collider and measured portion;
    // never delete another object's collider by overlap with a building AABB.
    public void _process_world_eating(Slime s, float _dt)
    {
        if (s.slime_scale < 1.65f || s.is_dead || s.dev_mode ||
            !s.motor.on_ground || s.pre_move_velocity.LengthSquared() < .01f) return;
        if (!is_instance_valid(_cached_terrain))
            _cached_terrain = GetParent()?.GetNodeOrNull("TerrainScene");
        if (_cached_terrain is TerrainScene terrain) terrain.try_eat_nearby_trees(s, this);
    }

    public void _update_transient_eaten(float dt)
    {
        for (int i = (_transient_eaten_nodes.Count - 1); i > -1; i += -1)
        {
            GDict item = _transient_eaten_nodes[i];
            Node3D n3 = VObj<Node3D>(item["node"]);
            Slime eater = VObj<Slime>(item["eater"]);
            if (((n3 == null) || !(is_instance_valid(n3))))
            {
                _transient_eaten_nodes.RemoveAt(i);
                continue;
            }
            float t = (VFloat(item["t"]) + dt);
            float dur = VFloat(item["dur"]);
            item["t"] = t;
            float frac = clampf((t / maxf(dur, 0.01f)), 0.0f, 1.0f);
            Vector3 target_pos = ((((eater != null) && is_instance_valid(eater))) ? (eater.GlobalPosition + new Vector3(0.0f, (0.45f * eater.slime_scale), 0.0f)) : (VVec3(item["start_pos"])));
            n3.GlobalPosition = (VVec3(item["start_pos"])).Lerp(target_pos, (frac * frac));
            n3.Scale = ((VVec3(item["start_scale"])) * maxf(0.02f, (1.0f - frac)));
            if ((frac >= 1.0f))
            {
                n3.QueueFree();
                _transient_eaten_nodes.RemoveAt(i);
            }
        }
    }

    public void _begin_eating(SlimeProps.PropData p, Slime s)
    {
        if (p == null || p.state != STATE_IDLE || p.is_static || !is_instance_valid(p.mesh) ||
            !is_instance_valid(s) || s.is_dead || s.dev_mode || s.model == null) return;
        p.state = STATE_EATING;
        p.eater = s;
        p.last_presser = null;
        p.base_scale = p.mesh.Scale;
        p.t = 0.0f;
        p.start = p.mesh.GlobalPosition;
        p.intake_offset = p.start - s.model.center();
        float fraction = Mathf.Clamp(_prop_size_ratio(s, p) / .78f, 0f, 1f);
        p.intake_time = Mathf.Max(.10f, tuning.eat_time * Mathf.Lerp(.28f, .66f, fraction));
        p.digest_time = p.intake_time + Mathf.Max(.12f, tuning.eat_linger * Mathf.Lerp(.33f, .8f, fraction));
        s.Swallow(p.start, fraction);
        if (s == player_slime && s.time >= _hintAfter)
        {
            string name = FoodName(p);
            if (name.Length != 0)
            {
                GetTree().CallGroup("hud", "show_toast", "Absorbed " + name, new Color("c3ebbc"), 1.3f);
                _hintAfter = s.time + 1.1f;
            }
        }
        p.off = new Vector3((_rng.Randf() - 0.5f), (-0.1f + (_rng.Randf() * 0.3f)), (_rng.Randf() - 0.5f));
        p.total_mass = p.real_volume;
        p.absorbed_mass = 0.0f;
        if (((p.duplicate_mat_on_eat && (p.material != null)) && is_instance_valid(p.material)))
        {
            p.material = (p.material.Duplicate() as ShaderMaterial);
            p.mesh.MaterialOverride = p.material;
            p.duplicate_mat_on_eat = false;
        }
        _set_prop_solid(p, false);
        active_eating_props.Add(p);
        _grid_remove(p);
        for (int idx = (_candidate_passage_pairs.Count - 1); idx > -1; idx += -1)
        {
            GDict pair = VDict(_candidate_passage_pairs[idx]);
            if ((((SlimeProps.PropData)pair["a"] == p) || ((SlimeProps.PropData)pair["b"] == p)))
            {
                _candidate_passage_pairs.RemoveAt(idx);
            }
        }
        eaten += 1;
        EmitSignal(SignalName.eaten_changed, eaten);
    }

    private static string FoodName(PropData p) => p.food_name.Length != 0 ? p.food_name :
        p.external_group == CaveCrystal ? "cave crystal" : "";

    public void _process_edible_props(Slime s, float dt)
    {
        if (s.pressing_props.Count != 0) s.pressing_props.Clear();
        if (s.is_dead || s.is_budding || s.is_fissioning || s.is_merging || s.dev_mode || dt <= 0f) return;
        Vector3 center = s.model.center();
        float reach = s.model.semi_a;
        query_nearby_props_into(new Vector2(center.X, center.Z), reach + 2.5f, _edibleScratch);
        foreach (PropData p in _edibleScratch)
        {
            if (p.is_static || p.state != STATE_IDLE || !is_instance_valid(p.mesh)) continue;
            Vector3 m = p.mesh.GlobalPosition;
            Vector3 he = _half_of(p);
            Vector3 toFood = new(m.X - center.X, 0f, m.Z - center.Z);
            if (toFood.LengthSquared() > Mathf.Pow(reach + p.fp + tuning.skin, 2f)) continue;
            bool standing = s.motor.on_ground && s.motor.ground_body == p.body;
            float bottom = m.Y - he.Y;
            float top = m.Y + he.Y;
            float support = s.model.contact_radius(bottom, top, out float y);
            if (!standing && support <= 0f) continue;
            if (standing) y = top;
            Vector3 direction = toFood.Normalized();
            float approach = s.pre_move_velocity.Dot(direction);
            bool land = standing && s.motor.just_landed && s.motor.landing_impact_speed > 1f;
            bool advancing = approach > .055f || land;
            bool held = p.last_presser == s && p.engulf_front > 0f;
            if (!advancing && !held) continue;
            _compute_closest_and_normal(p, center with { Y = y });
            Vector3 toFace = _cn_point - center;
            toFace.Y = 0f;
            float penetration = support - toFace.Length();
            bool contact = standing || penetration >= -tuning.skin;
            if (!contact || !s.motor.ContactVisible(m, p.body)) continue;

            float ratio = _prop_size_ratio(s, p) / .78f;
            if (ratio > 1f)
            {
                if (advancing && s == player_slime && s.time - p.last_refusal > 2.5f &&
                    s.time >= _hintAfter && (penetration >= .03f || standing))
                {
                    p.last_refusal = s.time;
                    string what = FoodName(p);
                    if (what.Length != 0)
                    {
                        GetTree().CallGroup("hud", "show_toast", "Too big to absorb yet: " + what,
                            new Color("f7d89c"), 1.6f);
                        _hintAfter = s.time + 1.45f;
                    }
                    s.trigger_poke(direction * s.tuning.reference_radius, -direction * .34f);
                }
                continue;
            }
            // The outer gel gathers a small bite as it passes over it. Bigger
            // pieces must be pressed against; walking away releases them.
            bool covered = penetration > support * .34f || standing;
            if (!advancing && !(held && covered && approach >= -.04f)) continue;
            if (p.last_presser != null && p.last_presser != s && is_instance_valid(p.last_presser))
            {
                if (m.DistanceSquaredTo(p.last_presser.GlobalPosition) <= m.DistanceSquaredTo(center)) continue;
                p.engulf_front = 0f;
            }
            p.last_presser = s;
            if (!p._is_relaxing)
            {
                p._is_relaxing = true;
                _relaxing_props.Add(p);
            }
            float resistance = Mathf.SmoothStep(.25f, 1f, ratio);
            float seconds = Mathf.Lerp(.095f, .86f, resistance);
            float strength = 1f + .55f * Mathf.Clamp(approach / 5f, 0f, 1f);
            p.pd = Mathf.Max(0f, penetration);
            p.engulf_front = Mathf.Min(1f, p.engulf_front + dt * strength / seconds);
            s.press_amt = Mathf.Max(s.press_amt, (.18f + resistance * .6f) * (1f - p.engulf_front));
            s.motor.CushionContact(direction, resistance * .68f, dt);
            if (p.engulf_front >= .999f || (ratio < .55f && covered) || (land && ratio <= .84f))
                _begin_eating(p, s);
            else
                s.pressing_props.Add(p);
        }
    }

    public GDict measure_passage_pair(Slime s, SlimeProps.PropData a, SlimeProps.PropData b)
    {
        if (((((a == null) || (b == null)) || !(is_instance_valid(a))) || !(is_instance_valid(b))))
        {
            return new GDict();
        }
        if (((((a.state != STATE_IDLE) || (b.state != STATE_IDLE)) || (a.mesh == null)) || (b.mesh == null)))
        {
            return new GDict();
        }
        if ((!(props.Contains(a)) || !(props.Contains(b))))
        {
            return new GDict();
        }
        Vector3 foot = s.model.foot;
        float top = (foot.Y + s.model.full_height);
        foreach (Variant _it2 in new GArray { a, b })
        {
            SlimeProps.PropData p = (SlimeProps.PropData)_it2;
            Vector3 he = _half_of(p);
            Node3D m = p.mesh;
            float bottom = (m.GlobalPosition.Y - he.Y);
            float top_y = (m.GlobalPosition.Y + he.Y);
            if ((((bottom > (tuning.floor_y + 0.5f)) || (top_y < foot.Y)) || (bottom > top)))
            {
                return new GDict();
            }
        }
        return _measure_pair_geometry(a, b);
    }

    public GDict _measure_pair_geometry(SlimeProps.PropData a, SlimeProps.PropData b)
    {
        float ya = a.mesh.GlobalPosition.Y;
        float yb = b.mesh.GlobalPosition.Y;
        _compute_closest_and_normal(a, new Vector3(b.mesh.GlobalPosition.X, ya, b.mesh.GlobalPosition.Z));
        Vector3 ca_pt = _cn_point;
        _compute_closest_and_normal(b, new Vector3(a.mesh.GlobalPosition.X, yb, a.mesh.GlobalPosition.Z));
        Vector3 cb_pt = _cn_point;
        _compute_closest_and_normal(a, new Vector3(cb_pt.X, ya, cb_pt.Z));
        ca_pt = _cn_point;
        Vector3 ca_n = _cn_normal;
        _compute_closest_and_normal(b, new Vector3(ca_pt.X, yb, ca_pt.Z));
        cb_pt = _cn_point;
        Vector3 cb_n = _cn_normal;
        Vector3 gap_vec = new Vector3((cb_pt.X - ca_pt.X), 0.0f, (cb_pt.Z - ca_pt.Z));
        float w = gap_vec.Length();
        if ((w < 1e-3f))
        {
            return new GDict();
        }
        Vector3 gap_dir = (gap_vec / w);
        Vector3 na = new Vector3(ca_n.X, 0.0f, ca_n.Z);
        Vector3 nb = new Vector3(cb_n.X, 0.0f, cb_n.Z);
        if (((na.Length() < 0.3f) || (nb.Length() < 0.3f)))
        {
            return new GDict();
        }
        na = na.Normalized();
        nb = nb.Normalized();
        if (((na.Dot(gap_dir) < 0.9f) || (nb.Dot(gap_dir) > -0.9f)))
        {
            return new GDict();
        }
        Vector3 flow = new Vector3(-gap_dir.Z, 0.0f, gap_dir.X);
        Vector3 center = new Vector3((((ca_pt.X + cb_pt.X)) * 0.5f), 0.0f, (((ca_pt.Z + cb_pt.Z)) * 0.5f));
        float ea = _flow_extent(a, flow);
        float eb = _flow_extent(b, flow);
        float fa = new Vector3(a.mesh.GlobalPosition.X, 0.0f, a.mesh.GlobalPosition.Z).Dot(flow);
        float fb = new Vector3(b.mesh.GlobalPosition.X, 0.0f, b.mesh.GlobalPosition.Z).Dot(flow);
        float lo = maxf((fa - ea), (fb - eb));
        float hi = minf((fa + ea), (fb + eb));
        if (((hi - lo) < 0.05f))
        {
            return new GDict();
        }
        float half_length = (((hi - lo)) * 0.5f);
        center += (flow * (((((lo + hi)) * 0.5f) - center.Dot(flow))));
        return new GDict { { "width", w }, { "center", center }, { "axis", gap_dir }, { "flow", flow }, { "half_length", half_length } };
    }

    public GDict find_passage(Slime s)
    {
        Vector3 move_dir = new Vector3(s.motor.velocity.X, 0.0f, s.motor.velocity.Z);
        bool moving = (move_dir.Length() > 0.05f);
        if (!(moving))
        {
            return new GDict();
        }
        move_dir = move_dir.Normalized();
        if (((s.role != Slime.Role.PLAYER) && ((Engine.GetPhysicsFrames() % 4) != 0)))
        {
            return new GDict();
        }
        GDict result = new GDict();
        float S = s.model.scale;
        float rest_radius = (s.model.rest_max_radius * S);
        float stretch_max = (1.0f + (((1.0f - tuning.min_liquid_squeeze)) * tuning.squeeze_elongation));
        float reach = ((rest_radius * maxf(s.model.spread, tuning.liquid_spread_ratio)) * stretch_max);
        List<SlimeProps.PropData> near = query_nearby_props(new Vector2(s.GlobalPosition.X, s.GlobalPosition.Z), ((reach * 3.0f) + 3.0f));
        GDict near_set = new GDict();
        foreach (SlimeProps.PropData p in near)
        {
            near_set[p] = true;
        }
        Vector3 sp = new Vector3(s.GlobalPosition.X, 0.0f, s.GlobalPosition.Z);
        float best_score = -INF;
        foreach (Variant pair in _candidate_passage_pairs)
        {
            SlimeProps.PropData a = (SlimeProps.PropData)VDict(pair)["a"];
            SlimeProps.PropData b = (SlimeProps.PropData)VDict(pair)["b"];
            if ((!(near_set.ContainsKey(a)) || !(near_set.ContainsKey(b))))
            {
                continue;
            }
            if ((is_edible_by_push(s, a) || is_edible_by_push(s, b)))
            {
                continue;
            }
            GDict m = measure_passage_pair(s, a, b);
            if (!((m.Count == 0)))
            {
                float w = VFloat(m["width"]);
                if ((w >= ((2.0f * rest_radius) - (2.0f * tuning.skin))))
                {
                    continue;
                }
                Vector3 flow = VVec3(m["flow"]);
                float half_length = VFloat(m["half_length"]);
                Vector3 center = VVec3(m["center"]);
                Vector3 to_gap = (center - sp);
                if ((to_gap.Length() > (((reach * 1.15f) + half_length) + 0.5f)))
                {
                    continue;
                }
                if ((moving && (to_gap.Dot(move_dir) < 0.1f)))
                {
                    continue;
                }
                float score = ((1.0f / ((1.0f + to_gap.Length()))) + ((moving ? ((absf(move_dir.Dot(flow)) * 2.0f)) : 0.5f)));
                if ((score > best_score))
                {
                    best_score = score;
                    result = m.Duplicate();
                    result["a"] = a;
                    result["b"] = b;
                }
            }
        }
        return result;
    }

    public void _compute_closest_and_normal(SlimeProps.PropData p, Vector3 target)
    {
        MeshInstance3D m = p.mesh;
        Vector3 local = m.ToLocal(target);
        Vector3 he = p.half;
        Vector3 lp = Vector3.Zero;
        Vector3 ln = Vector3.Zero;
        if ((p.shape == SHAPE_BOX))
        {
            if ((((absf(local.X) < he.X) && (absf(local.Y) < he.Y)) && (absf(local.Z) < he.Z)))
            {
                float px = (he.X - absf(local.X));
                float pz = (he.Z - absf(local.Z));
                if ((px < pz))
                {
                    lp = new Vector3(((local.X >= 0.0f) ? he.X : -he.X), local.Y, local.Z);
                    ln = new Vector3(((local.X >= 0.0f) ? 1.0f : -1.0f), 0.0f, 0.0f);
                }
                else
                {
                    lp = new Vector3(local.X, local.Y, ((local.Z >= 0.0f) ? he.Z : -he.Z));
                    ln = new Vector3(0.0f, 0.0f, ((local.Z >= 0.0f) ? 1.0f : -1.0f));
                }
            }
            else
            {
                lp = new Vector3(clampf(local.X, -he.X, he.X), clampf(local.Y, -he.Y, he.Y), clampf(local.Z, -he.Z, he.Z));
                Vector3 dvec = (local - lp);
                ln = ((dvec.LengthSquared() > 1e-8f) ? dvec.Normalized() : new Vector3(0, 1, 0));
            }
        }
        else
        {
            float y = clampf(local.Y, -he.Y, he.Y);
            Vector2 dxz = new Vector2(local.X, local.Z);
            float d = maxf(dxz.Length(), 1e-4f);
            float ux = (dxz.X / d);
            float uz = (dxz.Y / d);
            float sup = _poly_support_local(p, ux, uz);
            if ((p.shape == SHAPE_CONE))
            {
                sup *= maxf(0.06f, (1.0f - (((y + he.Y)) / maxf((2.0f * he.Y), 1e-4f))));
            }
            lp = new Vector3((ux * sup), y, (uz * sup));
            if (((p.sides >= 3) && (p.sides < 12)))
            {
                float sector = (TAU / (float)(p.sides));
                float ang = (atan2(ux, uz) - p.phase);
                float dsec = fmod(ang, sector);
                if ((dsec < 0.0f))
                {
                    dsec += sector;
                }
                float face_ang = ((ang - dsec) + (sector * 0.5f));
                ln = new Vector3(sin(face_ang), 0.0f, cos(face_ang));
            }
            else
            {
                ln = new Vector3(ux, 0.0f, uz);
            }
        }
        _cn_point = m.ToGlobal(lp);
        _cn_normal = ((m.Basis * ln)).Normalized();
    }

    public GDict _closest_and_normal(SlimeProps.PropData p, Vector3 target)
    {
        _compute_closest_and_normal(p, target);
        return new GDict { { "point", _cn_point }, { "normal", _cn_normal } };
    }

    public float _flow_extent(SlimeProps.PropData p, Vector3 flow)
    {
        Vector3 he = _half_of(p);
        if ((p.shape == SHAPE_BOX))
        {
            Vector3 ld = (p.mesh.Basis.Inverse() * flow);
            Vector2 l = new Vector2(ld.X, ld.Z);
            if ((l.LengthSquared() < 1e-8f))
            {
                return maxf(he.X, he.Z);
            }
            l = l.Normalized();
            return ((absf(l.X) * he.X) + (absf(l.Y) * he.Z));
        }
        return _poly_support(p, flow.X, flow.Z);
    }

    public float _horizontal_reach(SlimeProps.PropData p, Vector3 dir_world, float foot_y)
    {
        Vector3 he = _half_of(p);
        if ((p.shape == SHAPE_BOX))
        {
            Vector3 ld = (p.mesh.Basis.Inverse() * dir_world);
            Vector2 l = new Vector2(ld.X, ld.Z);
            if ((l.LengthSquared() < 1e-8f))
            {
                return maxf(he.X, he.Z);
            }
            l = l.Normalized();
            return ((absf(l.X) * he.X) + (absf(l.Y) * he.Z));
        }
        float sup = _poly_support(p, dir_world.X, dir_world.Z);
        if ((p.shape == SHAPE_CONE))
        {
            float bottom = (p.mesh.GlobalPosition.Y - he.Y);
            float y_lo = maxf(bottom, foot_y);
            float taper = maxf(0.06f, (1.0f - (((y_lo - bottom)) / maxf((2.0f * he.Y), 1e-4f))));
            return (sup * taper);
        }
        return sup;
    }

    public void _register_motor_contacts(Slime s, float dt)
    {
        List<GodotObject> bodies = s.motor.contact_bodies;
        if ((bodies.Count == 0))
        {
            return;
        }
        float S = s.model.scale;
        for (int i = 0; i < bodies.Count; i++)
        {
            SlimeProps.PropData p = _prop_of_body(bodies[i]);
            if ((p == null))
            {
                continue;
            }
            Vector3 n = s.motor.contact_normal_for_body(i);
            p.touch = s.time;
            p.touch_slime = s;
            p.cnx = n.X;
            p.cnz = n.Z;
            if ((i == 0))
            {
                s.impact_dir = new Vector3(-n.X, 0.0f, -n.Z);
                s.touch_time = s.time;
                Vector3 to_prop = new Vector3((p.mesh.GlobalPosition.X - s.GlobalPosition.X), 0.0f, (p.mesh.GlobalPosition.Z - s.GlobalPosition.Z));
                s.contact_r = (s.model.horizontal_support(to_prop) / maxf(S, 1e-4f));
                float sharp = _contact_sharpness(p, s);
                s.sharp_amt += (((sharp - s.sharp_amt)) * ((1.0f - exp((-15.0f * dt)))));
            }
        }
        SlimeProps.PropData p0 = _prop_of_body(bodies[0]);
        float vin = s.motor.impact_speed;
        if (((((p0 != null) && (vin > 0.6f)) && (s.squeeze_k > 0.85f)) && ((s.time - p0.hit_cd) > 0.3f)))
        {
            p0.hit_cd = s.time;
            Vector3 n0 = s.motor.contact_normal_for_body(0);
            float sev = minf(1.0f, pow((vin / 8.5f), 0.9f));
            s.splat_v = minf(7f, s.splat_v + sev * (4f + 1.2f * s.sharp_amt));
            s.trigger_poke((new Vector3(-n0.X, -0.15f, -n0.Z).Normalized() * 1.6f), new Vector3(((n0.X * 1.6f) * sev), (0.18f * sev), ((n0.Z * 1.6f) * sev)));
        }
    }

    public float _contact_sharpness(SlimeProps.PropData p, Slime s)
    {
        Vector3 local = p.mesh.ToLocal(s.GlobalPosition);
        Vector3 he = p.half;
        if ((p.shape == SHAPE_BOX))
        {
            float ox = (absf(local.X) - he.X);
            float oz = (absf(local.Z) - he.Z);
            float r = maxf((s.model.rest_max_radius * s.model.scale), 0.1f);
            float t = clampf((minf(ox, oz) / ((0.22f * r))), 0.0f, 1.0f);
            return ((t * t) * ((3.0f - (2.0f * t))));
        }
        if (((p.sides >= 3) && (p.sides < 12)))
        {
            Vector2 d = new Vector2(local.X, local.Z);
            if ((d.LengthSquared() < 1e-6f))
            {
                return 0.0f;
            }
            d = d.Normalized();
            float sup = _poly_support_local(p, d.X, d.Y);
            float ap = (p.base_r * cos((PI / (float)(p.sides))));
            float t = clampf((((sup - ap)) / maxf((p.base_r - ap), 1e-4f)), 0.0f, 1.0f);
            return ((t * t) * ((3.0f - (2.0f * t))));
        }
        return 0.0f;
    }

    public void _update_slime_splat(Slime s, float dt)
    {
        // Slime.StepGel owns the oscillator. Here we send only the spatial
        // metadata for the new contact, never a second integration step.
        s.set_shader_param(SN_WALL, s.contact_r);
        s.set_shader_param(SN_SPLAT_DIR, s.impact_dir);
    }

    public void _update_digesting_props(float dt)
    {
        for (int i = (active_eating_props.Count - 1); i > -1; i += -1)
        {
            SlimeProps.PropData p = active_eating_props[i];
            bool mesh_ok = ((p.mesh != null) && is_instance_valid(p.mesh));
            p.t += dt;
            p.pd = maxf(0.0f, (p.pd * exp((-10.0f * dt))));
            p.pv = maxf(0.0f, (p.pv * exp((-10.0f * dt))));
            float k = minf(p.t / p.intake_time, 1f);
            float e = ((k * k) * ((3.0f - (2.0f * k))));
            float dis = 1f - Mathf.SmoothStep(p.intake_time, p.digest_time, p.t);
            if (mesh_ok)
            {
                // Even plain material meshes shrink instead of popping out of existence.
                p.mesh.Scale = p.base_scale * Mathf.Max(.012f, (1f - .24f * e) * dis);
                if (((p.material != null) && is_instance_valid(p.material)))
                {
                    p.material.SetShaderParameter(SN_DISSOLVE, (1.0f - dis));
                }
                p.mesh.Rotation = p.mesh.Rotation with { Y = p.mesh.Rotation.Y + ((dt * 0.4f)) };
            }
            Slime s = (((p.eater != null) && is_instance_valid(p.eater)) ? p.eater : player_slime);
            if (((s != null) && is_instance_valid(s)))
            {
                float total_digest_time = p.digest_time;
                float progress = clampf((p.t / total_digest_time), 0.0f, 1.0f);
                float e_mass = ((progress * progress) * ((3.0f - (2.0f * progress))));
                float target_absorbed = (p.total_mass * e_mass);
                float delta_m = (target_absorbed - p.absorbed_mass);
                if ((delta_m > 0.0f))
                {
                    p.absorbed_mass = target_absorbed;
                    s.add_volume(delta_m);
                }
                if (p.t < p.intake_time)
                {
                    if (mesh_ok)
                    {
                        Vector3 center = s.model.center();
                        Vector3 target = p.off * (s.model.scale * .58f);
                        // Stay in the moving slime's frame throughout the gulp.
                        Vector3 lift = Vector3.Up * (.16f * s.model.full_height * Mathf.Sin(k * Mathf.Pi));
                        p.mesh.GlobalPosition = center + p.intake_offset.Lerp(target, e) + lift;
                    }
                    p.vel = Vector3.Zero;
                }
                else
                {
                    if (!(s.inside_props.Contains(p)))
                    {
                        s.inside_props.Add(p);
                    }
                }
            }
            if ((dis <= 0.0f))
            {
                if (((p.eater != null) && is_instance_valid(p.eater)))
                {
                    p.eater.inside_props.Remove(p);
                }
                else if ((player_slime != null))
                {
                    player_slime.inside_props.Remove(p);
                }
                if (((p.mesh != null) && is_instance_valid(p.mesh)))
                {
                    p.mesh.QueueFree();
                }
                if ((p.body != null))
                {
                    _body_to_prop.Remove(p.body);
                }
                p.mesh = null;
                p.body = null;
                p.collider = null;
                p.material = null;
                p.state = STATE_GONE;
                active_eating_props.RemoveAt(i);
                props.Remove(p);
            }
        }
    }

    public void _update_inside_props(Slime s, float dt)
    {
        Vector3 center = s.model.center();
        foreach (Variant item in s.inside_props)
        {
            SlimeProps.PropData p = (SlimeProps.PropData)item;
            if ((((p == null) || (p.mesh == null)) || !(is_instance_valid(p.mesh))))
            {
                continue;
            }
            p.vel = p.vel with { Y = p.vel.Y - ((7.0f * dt)) };
            p.vel *= exp((-2.0f * dt));
            MeshInstance3D m = p.mesh;
            m.GlobalPosition += (p.vel * dt);
            Vector3 he = _half_of(p);
            float rr = (maxf(maxf(he.X, he.Y), he.Z) * 0.8f);
            float rh = maxf(0.15f, ((maxf(s.model.semi_a, s.model.semi_b) * 0.8f) - rr));
            float rv = maxf(0.15f, ((s.model.full_height * 0.45f) - rr));
            Vector3 l = (m.GlobalPosition - center);
            float qx = (l.X / rh);
            float qy = (l.Y / rv);
            float qz = (l.Z / rh);
            float ql = sqrt((((qx * qx) + (qy * qy)) + (qz * qz)));
            if ((ql > 1.0f))
            {
                m.GlobalPosition = (center + (l / ql));
                Vector3 n = new Vector3((qx / rh), (qy / rv), (qz / rh)).Normalized();
                float vn = p.vel.Dot(n);
                if ((vn > 0.0f))
                {
                    p.vel -= ((n * vn) * 1.4f);
                }
            }
            float floor_limit = s.model.foot.Y;
            float belly_he_y = minf(he.Y, (s.model.full_height * 0.32f));
            if ((m.GlobalPosition.Y < (floor_limit + belly_he_y)))
            {
                m.GlobalPosition = m.GlobalPosition with { Y = (floor_limit + belly_he_y) };
                if ((p.vel.Y < 0.0f))
                {
                    p.vel = p.vel with { Y = p.vel.Y * (-0.2f) };
                }
            }
        }
    }

    public void _update_eat_uniforms(Slime s, float dt)
    {
        s.press_amt = lerpf(s.press_amt, 0.0f, (1.0f - exp((-15.0f * dt))));
        s.set_shader_param(SN_PRESS_AMT, s.press_amt);
        s.calm = lerpf(s.calm, 0.0f, (1.0f - exp((-12.0f * dt))));
    }

    public void _ensure_solid_cand_buffers()
    {
        if ((_top_props.Count < 8))
        {
            ResizeList(_top_props, 8);
            ResizeList(_top_dists, 8);
            ResizeList(_top_normals, 8);
        }
    }

    public void _update_solid_uniforms(Slime s, bool use_visual_body = false)
    {
        if ((s.model == null))
        {
            return;
        }
        if (use_visual_body)
        {
            _update_solid_uniforms_visual(s);
            return;
        }
        _ensure_solid_cand_buffers();
        float S = maxf(s.model.scale, 1e-4f);
        Vector3 sp = s.GlobalPosition;
        float foot_y = (sp.Y - (s.model.rest_half_height * S));
        float top_y = (foot_y + (s.model.rest_full_height * S));
        float vis_r = ((s.model.rest_max_radius * S) * s.model.spread);
        query_nearby_props_into(new Vector2(sp.X, sp.Z), (vis_r + 5.0f), _nearby_scratch);
        int count = 0;
        foreach (SlimeProps.PropData p in _nearby_scratch)
        {
            if ((((p.state != STATE_IDLE) || (p.mesh == null)) || !(is_instance_valid(p.mesh))))
            {
                continue;
            }
            Vector3 he = _half_of(p);
            Vector3 m = p.mesh.GlobalPosition;
            if ((((m.Y - he.Y) > (top_y + 0.3f)) || ((m.Y + he.Y) < (foot_y - 0.1f))))
            {
                continue;
            }
            _compute_closest_and_normal(p, new Vector3(sp.X, m.Y, sp.Z));
            Vector3 pt = _cn_point;
            float surf_dist = new Vector2((pt.X - sp.X), (pt.Z - sp.Z)).Length();
            if ((surf_dist > (vis_r + 0.12f)))
            {
                continue;
            }
            Vector3 n_out = _cn_normal;
            if (((count < 8) || (surf_dist < _top_dists[7])))
            {
                int ins = mini(count, 7);
                while (((ins > 0) && (surf_dist < _top_dists[(ins - 1)])))
                {
                    _top_props[ins] = _top_props[(ins - 1)];
                    _top_dists[ins] = _top_dists[(ins - 1)];
                    _top_normals[ins] = _top_normals[(ins - 1)];
                    ins -= 1;
                }
                _top_props[ins] = p;
                _top_dists[ins] = surf_dist;
                _top_normals[ins] = n_out;
                if ((count < 8))
                {
                    count += 1;
                }
            }
        }
        s._solid_dent_props.Clear();
        for (int i = 0; i < count; i++)
        {
            s._solid_dent_props.Add(_top_props[i]);
        }
        bool had_solids = VBool(s.GetMeta(SN_SOLID_DIRTY, true));
        if (((count == 0) && !(had_solids)))
        {
            return;
        }
        s.SetMeta(SN_SOLID_DIRTY, (count > 0));
        if ((s._mat == null))
        {
            return;
        }
        s._mat.SetShaderParameter(SN_ACTIVE_SOLID_COUNT, count);
        if ((count == 0))
        {
            return;
        }
        for (int i = 0; i < 8; i++)
        {
            if ((i < count))
            {
                SlimeProps.PropData p = _top_props[i];
                float surf_dist = _top_dists[i];
                Vector3 n_out = _top_normals[i];
                Vector3 m = p.mesh.GlobalPosition;
                _solid_pos_buf[i] = (((m - sp)) / S);
                _solid_dir_buf[i] = new Vector3(-n_out.X, 0.0f, -n_out.Z);
                float weight = clampf(((((vis_r + 0.10f) - surf_dist)) / 0.10f), 0.0f, 1.0f);
                if (((is_edible_by_push(s, p) && (p.last_presser == s)) && (p.engulf_front > 0.01f)))
                {
                    weight *= clampf((1.0f - (pow(p.engulf_front, 1.5f) * 0.85f)), 0.15f, 1.0f);
                }
                _solid_param_buf[i] = new Vector3(((float)(p.shape) + (p.sides * 0.01f)), weight, (p.mesh.Rotation.Y + p.phase));
                _solid_half_buf[i] = _box_half(p, S);
            }
            else
            {
                _solid_pos_buf[i] = Vector3.Zero;
                _solid_param_buf[i] = Vector3.Zero;
                _solid_half_buf[i] = new Vector3(0.01f, 0.01f, 0.01f);
                _solid_dir_buf[i] = Vector3.Zero;
            }
        }
        s._mat.SetShaderParameter(SN_SOLID_POS, _solid_pos_buf);
        s._mat.SetShaderParameter(SN_SOLID_PARAM, _solid_param_buf);
        s._mat.SetShaderParameter(SN_SOLID_HALF, _solid_half_buf);
        s._mat.SetShaderParameter(SN_SOLID_DIR, _solid_dir_buf);
    }

    public void _update_solid_uniforms_visual(Slime s)
    {
        if ((((s.model == null) || (s._mat == null)) || (s._solid_dent_props.Count == 0)))
        {
            return;
        }
        float S = ((s.body != null) ? maxf((s.slime_scale * s.body.Scale.X), 1e-4f) : maxf(s.model.scale, 1e-4f));
        Vector3 sp = ((s.body != null) ? s.body.GlobalPosition : s.GlobalPosition);
        int count = mini(s._solid_dent_props.Count, 8);
        int valid_count = 0;
        for (int i = 0; i < count; i++)
        {
            SlimeProps.PropData p = (SlimeProps.PropData)s._solid_dent_props[i];
            if (((((p != null) && (p.state == STATE_IDLE)) && (p.mesh != null)) && is_instance_valid(p.mesh)))
            {
                _solid_pos_buf[valid_count] = (((p.mesh.GlobalPosition - sp)) / S);
                valid_count += 1;
            }
        }
        if ((valid_count > 0))
        {
            s._mat.SetShaderParameter(SN_SOLID_POS, _solid_pos_buf);
        }
    }

    public void _update_floor_shadows()
    {
        if ((((_floor_mat == null) || (floor_mesh == null)) || !(floor_mesh.Visible)))
        {
            return;
        }
        List<Slime> candidates = new List<Slime>();
        foreach (Slime s in registered_slimes)
        {
            if ((is_instance_valid(s) && (s.model != null)))
            {
                candidates.Add(s);
            }
        }
        if ((candidates.Count > 8))
        {
            Camera3D cam = GetViewport().GetCamera3D();
            if ((cam != null))
            {
                Vector3 cam_pos = cam.GlobalPosition;
                candidates.sort_custom((Slime a, Slime b) => { return (a.GlobalPosition.DistanceSquaredTo(cam_pos) < b.GlobalPosition.DistanceSquaredTo(cam_pos)); });
            }
            ResizeList(candidates, 8);
        }
        for (int i = 0; i < 8; i++)
        {
            if ((i < candidates.Count))
            {
                Slime s = candidates[i];
                _blob_pos_buf[i] = s.GlobalPosition;
                _blob_scale_buf[i] = (s.model.scale * s.model.spread);
            }
            else
            {
                _blob_pos_buf[i] = Vector3.Zero;
                _blob_scale_buf[i] = 0.0f;
            }
        }
        _set_floor_param(SN_BLOB_COUNT, candidates.Count);
        _set_floor_param(SN_BLOB_POS, _blob_pos_buf);
        _set_floor_param(SN_BLOB_SCALE, _blob_scale_buf);
    }

    public void _set_floor_param(StringName param, Variant value)
    {
        Variant prev = DGet(_floor_param_cache, param);
        if (((prev.VariantType != Variant.Type.Nil) && VariantEquals(prev, value)))
        {
            return;
        }
        _floor_param_cache[param] = value;
        _floor_mat.SetShaderParameter(param, value);
    }

    public Vector3 _half_of(SlimeProps.PropData p)
    {
        return (p.half * p.mesh.Scale);
    }

    public float _poly_support_local(SlimeProps.PropData p, float ux, float uz)
    {
        if (((p.sides < 3) || (p.sides >= 12)))
        {
            return p.base_r;
        }
        float sector = (TAU / (float)(p.sides));
        float d = fmod((atan2(ux, uz) - p.phase), sector);
        if ((d < 0.0f))
        {
            d += sector;
        }
        float from_face = absf((d - (sector * 0.5f)));
        return ((p.base_r * cos((sector * 0.5f))) / cos(from_face));
    }

    public float _poly_support(SlimeProps.PropData p, float ux, float uz)
    {
        Vector3 ld = (p.mesh.Basis.Inverse() * new Vector3(ux, 0.0f, uz));
        Vector2 l = new Vector2(ld.X, ld.Z);
        if ((l.LengthSquared() < 1e-8f))
        {
            return (p.base_r * p.mesh.Scale.X);
        }
        l = l.Normalized();
        return (_poly_support_local(p, l.X, l.Y) * p.mesh.Scale.X);
    }

    public Vector3 _box_half(SlimeProps.PropData p, float S)
    {
        Vector3 he = _half_of(p);
        if ((p.shape == SHAPE_BOX))
        {
            return (he / maxf(S, 1e-4f));
        }
        float r = (p.base_r * p.mesh.Scale.X);
        return (new Vector3(r, he.Y, r) / maxf(S, 1e-4f));
    }

    public int total()
    {
        return _spawned_total;
    }
}
