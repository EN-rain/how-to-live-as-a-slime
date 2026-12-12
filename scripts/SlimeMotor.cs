using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeMotor : RefCounted
{
    public const int LAYER_TERRAIN = 1;
    public const int LAYER_SLIMES = 2;
    public const int LAYER_OBSTACLES = 4;
    internal const int LAYER_WORLD = LAYER_TERRAIN | LAYER_OBSTACLES;
    private PhysicsRayQueryParameters3D _passengerRay;
    public static readonly int LAYER_SOLID = ((LAYER_TERRAIN | LAYER_OBSTACLES) | LAYER_SLIMES);
    public const int PROBE_STEPS = 2;
    public const int MAX_PROBE_STEPS = 12;
    public const int MAX_MOVE_SUBSTEPS = 6;
    public Node3D owner_node;
    public SlimeShapeModel model;
    public SlimeTuning tuning;
    public Vector3 velocity = Vector3.Zero;
    public float vertical_vel = 0.0f;
    public float support_y = -1.2f;
    public bool on_ground = true;
    public GodotObject ground_body = null;
    public Vector3 ground_normal = Vector3.Up;
    public bool just_landed = false;
    public bool just_jumped = false;
    public float landing_impact_speed = 0.0f;
    public bool in_water = false;
    public float water_y = -9999.0f;
    public float water_depth = 0.0f;
    public float water_submersion = 0.0f;
    public float water_wetness = 0.0f;
    public Vector3 water_flow_vel = Vector3.Zero;
    public bool just_splashed = false;
    public Vector3 last_splash_pos = Vector3.Zero;
    public float splash_age = 99.0f;
    public int splash_seq = 0;
    public float water_enter_speed = 0.0f;
    public bool want_run_swim = false;
    public string expansion_blocked = "";
    public float last_sweep_fraction = 1.0f;
    public List<Vector3> contact_normals = new List<Vector3>();
    public List<GodotObject> contact_bodies = new List<GodotObject>();
    public float impact_speed = 0.0f;
    public ConvexPolygonShape3D _probe_shape;
    public ConvexPolygonShape3D _adhoc_shape;
    public PhysicsShapeQueryParameters3D _query_params_excluded;
    public PhysicsShapeQueryParameters3D _query_params_unexcluded;
    public PhysicsRayQueryParameters3D _deep_ray_query;
    public List<Rid> _exclude = new List<Rid>();
    public Node _terrain_ref = null;
    public bool has_real_support = false;
    public float _analytical_floor_y = -45.0f;
    public static int debug_cast_count = 0;
    public static int debug_intersect_count = 0;
    public static int debug_rest_count = 0;
    public static int debug_set_points_count = 0;

    public void _apply_probe(Vector3[] pts)
    {
        debug_set_points_count += 1;
        _probe_shape.SetPoints(pts);
    }

    public ConvexPolygonShape3D adhoc_probe(Vector3[] pts)
    {
        debug_set_points_count += 1;
        _adhoc_shape.SetPoints(pts);
        return _adhoc_shape;
    }

    public void setup(Node3D node, SlimeShapeModel shape_model, SlimeTuning t)
    {
        owner_node = node;
        model = shape_model;
        tuning = t;
        support_y = t.floor_y;
        _probe_shape = new ConvexPolygonShape3D();
        _adhoc_shape = new ConvexPolygonShape3D();
        _query_params_excluded = new PhysicsShapeQueryParameters3D();
        _query_params_excluded.CollideWithBodies = true;
        _query_params_excluded.CollideWithAreas = false;
        _query_params_unexcluded = new PhysicsShapeQueryParameters3D();
        _query_params_unexcluded.CollideWithBodies = true;
        _query_params_unexcluded.CollideWithAreas = false;
        _query_params_unexcluded.Exclude = new Godot.Collections.Array<Rid>();
        _deep_ray_query = new PhysicsRayQueryParameters3D();
        _core_sphere_shape = new SphereShape3D();
    }
    public SphereShape3D _core_sphere_shape;

    public SphereShape3D core_sphere_shape(float radius = -1.0f)
    {
        if ((_core_sphere_shape == null))
        {
            _core_sphere_shape = new SphereShape3D();
        }
        float r = ((radius > 0.0f) ? radius : model.core_sphere_radius());
        _core_sphere_shape.Radius = r;
        return _core_sphere_shape;
    }

    public bool core_sphere_clear(Vector3 at_center, float radius = -1.0f)
    {
        PhysicsShapeQueryParameters3D q = _query(at_center, core_sphere_shape(radius), true, LAYER_OBSTACLES);
        q.Transform = new Transform3D(Basis.Identity, at_center);
        debug_intersect_count += 1;
        return (_space().IntersectShape(q, 1).Count == 0);
    }

    public GArray cast_core_sphere(Vector3 from_center, Vector3 motion, float radius = -1.0f)
    {
        debug_cast_count += 1;
        SphereShape3D shape = core_sphere_shape(radius);
        PhysicsShapeQueryParameters3D q = _query_params_excluded;
        q.Shape = shape;
        q.Transform = new Transform3D(Basis.Identity, from_center);
        q.Motion = motion;
        q.CollisionMask = (uint)(LAYER_OBSTACLES);
        return ToGArray(_space().CastMotion(q));
    }

    public bool core_can_pass_ahead(Vector3 fwd)
    {
        _sync_foot();
        float r_outer = ((model.rest_max_radius * model.scale) * model.spread);
        float probe_dist = (r_outer + 0.45f);
        ConvexPolygonShape3D core = model.core_shape(1);
        GArray fr = _cast(model.foot, (fwd * probe_dist), true, core, LAYER_OBSTACLES);
        return (VFloat(fr[1]) >= 0.99f);
    }

    public void set_exclude(List<Rid> rids)
    {
        if ((_exclude == rids))
        {
            return;
        }
        _exclude = rids;
        if ((_query_params_excluded != null))
        {
            _query_params_excluded.Exclude = ToGodotTypedArray(_exclude);
        }
    }

    internal bool ContactVisible(Vector3 target)
    {
        Vector3 start = model.center();
        if (!start.IsFinite() || !target.IsFinite()) return false;
        if (start.DistanceSquaredTo(target) < .000001f) return true;
        _passengerRay ??= new PhysicsRayQueryParameters3D
        {
            CollisionMask = LAYER_WORLD, CollideWithAreas = false,
            CollideWithBodies = true, HitFromInside = true
        };
        _passengerRay.From = start;
        _passengerRay.To = target;
        using var hit = _space().IntersectRay(_passengerRay);
        return hit.Count == 0;
    }

    public PhysicsDirectSpaceState3D _space()
    {
        return owner_node.GetWorld3D().DirectSpaceState;
    }

    public Node _get_terrain()
    {
        if (((_terrain_ref == null) || !(is_instance_valid(_terrain_ref))))
        {
            if (((owner_node != null) && (owner_node.GetParent() != null)))
            {
                _terrain_ref = owner_node.GetParent().GetNodeOrNull("TerrainScene");
            }
            if ((((_terrain_ref == null) && (owner_node != null)) && owner_node.IsInsideTree()))
            {
                _terrain_ref = owner_node.GetTree().GetFirstNodeInGroup("terrain");
            }
        }
        return _terrain_ref;
    }

    public void _sync_foot()
    {
        model.set_foot((owner_node.GlobalPosition + new Vector3(0, (-model.rest_half_height * model.scale), 0)));
    }

    public Vector3 core_sweep_origin()
    {
        return (model.foot + new Vector3(0.0f, (model.core_sphere_radius() + 0.02f), 0.0f));
    }

    public PhysicsShapeQueryParameters3D _query(Vector3 at_foot, Shape3D probe = null, bool use_exclude = true, int mask = default)
    {
        PhysicsShapeQueryParameters3D q = (use_exclude ? _query_params_excluded : _query_params_unexcluded);
        q.Shape = ((probe != null) ? probe : model.shape);
        q.Transform = new Transform3D(Basis.Identity, at_foot);
        q.Motion = Vector3.Zero;
        q.CollisionMask = (uint)(mask);
        return q;
    }

    public void recover_overlap()
    {
        _sync_foot();
        PhysicsDirectSpaceState3D space = _space();
        float core_r = model.core_sphere_radius();
        SphereShape3D sphere = core_sphere_shape(core_r);
        float max_step = maxf((core_r * 0.65f), 0.12f);
        for (int _i = 0; _i < tuning.recovery_iterations; _i++)
        {
            List<Vector3> origins = new List<Vector3> { core_sweep_origin(), model.core_sphere_center() };
            Vector3 escape = Vector3.Zero;
            float max_depth = 0.0f;
            bool grounded_floor = ((support_y > (tuning.floor_y + 0.5f)) && (model.foot.Y <= ((support_y + (model.core_sphere_radius() * 2.0f)) + 0.35f)));
            foreach (Vector3 orig in origins)
            {
                PhysicsShapeQueryParameters3D q = _query(orig, sphere, true, LAYER_OBSTACLES);
                debug_intersect_count += 1;
                if ((space.IntersectShape(q, 1).Count == 0))
                {
                    continue;
                }
                debug_intersect_count += 1;
                Godot.Collections.Array<Vector3> pairs = space.CollideShape(q, 16);
                if ((pairs.Count >= 2))
                {
                    int pair_count = (pairs.Count / 2);
                    for (int pi = 0; pi < pair_count; pi++)
                    {
                        Vector3 pt_self = pairs[(pi * 2)];
                        Vector3 pt_world = pairs[((pi * 2) + 1)];
                        Vector3 d = (pt_world - pt_self);
                        float depth = d.Length();
                        if ((depth < 0.00002f))
                        {
                            continue;
                        }
                        Vector3 n = (d / depth);
                        if (((absf(n.Y) < 0.72f) || ((grounded_floor && (n.Y < -0.15f)))))
                        {
                            Vector3 nh = new Vector3(n.X, 0.0f, n.Z);
                            if ((nh.LengthSquared() < 1e-6f))
                            {
                                continue;
                            }
                            n = nh.Normalized();
                            depth = maxf(new Vector2(d.X, d.Z).Length(), (depth * 0.7f));
                        }
                        max_depth = maxf(max_depth, depth);
                        float rem = ((depth + 0.0015f) - escape.Dot(n));
                        if ((rem > 0.0f))
                        {
                            escape += (n * rem);
                        }
                    }
                }
                else
                {
                    debug_rest_count += 1;
                    GDict rest = space.GetRestInfo(q);
                    if (!((rest.Count == 0)))
                    {
                        Vector3 rn = VVec3(rest["normal"]);
                        if ((rn.LengthSquared() >= 1e-6f))
                        {
                            rn = rn.Normalized();
                            if (((absf(rn.Y) < 0.72f) || ((grounded_floor && (rn.Y < -0.15f)))))
                            {
                                rn = new Vector3(rn.X, 0.0f, rn.Z);
                            }
                            if ((rn.LengthSquared() >= 1e-6f))
                            {
                                rn = rn.Normalized();
                                float fallback_d = (tuning.skin + 0.005f);
                                max_depth = maxf(max_depth, fallback_d);
                                float rem_r = (fallback_d - escape.Dot(rn));
                                if ((rem_r > 0.0f))
                                {
                                    escape += (rn * rem_r);
                                }
                            }
                        }
                    }
                }
            }
            if (((max_depth < 0.00002f) || (escape.LengthSquared() < 1e-11f)))
            {
                return;
            }
            float step_len = escape.Length();
            if ((step_len > max_step))
            {
                escape *= (max_step / step_len);
            }
            if ((grounded_floor && (escape.Y < 0.0f)))
            {
                float min_foot = (support_y + (tuning.skin * 0.5f));
                if (((model.foot.Y + escape.Y) < min_foot))
                {
                    escape.Y = maxf(escape.Y, (min_foot - model.foot.Y));
                    if ((escape.Y > 0.0f))
                    {
                        escape.Y = 0.0f;
                    }
                }
            }
            if ((escape.LengthSquared() < 1e-9f))
            {
                return;
            }
            owner_node.GlobalPosition += escape;
            Vector3 esc_dir = escape.Normalized();
            float into = velocity.Dot(esc_dir);
            if ((into < 0.0f))
            {
                velocity = velocity.Slide(esc_dir);
            }
            _sync_foot();
        }
    }

    public void clamp_to_arena(Vector3 center, float radius)
    {
        Vector2 flat = new Vector2((owner_node.GlobalPosition.X - center.X), (owner_node.GlobalPosition.Z - center.Z));
        float dist = flat.Length();
        if ((dist <= radius))
        {
            return;
        }
        _sync_foot();
        Vector3 inward = ((new Vector3(-flat.X, 0.0f, -flat.Y) / maxf(dist, 1e-4f)) * ((dist - radius)));
        GArray fr = _cast(model.foot, inward);
        float safe = VFloat(fr[0]);
        float @unsafe = VFloat(fr[1]);
        if ((@unsafe >= 0.999999f))
        {
            safe = 1.0f;
        }
        owner_node.GlobalPosition += (inward * clampf(safe, 0.0f, 1.0f));
        _sync_foot();
    }

    public GArray _cast(Vector3 from_foot, Vector3 motion, bool use_exclude = true, Shape3D probe = null, int mask = default)
    {
        debug_cast_count += 1;
        PhysicsShapeQueryParameters3D q = _query(from_foot, probe, use_exclude, mask);
        q.Motion = motion;
        return ToGArray(_space().CastMotion(q));
    }

    public GDict _contact_rest(Vector3 at_foot, Shape3D probe = null)
    {
        debug_rest_count += 1;
        return _space().GetRestInfo(_query(at_foot, probe));
    }

    public void move_horizontal(Vector3 motion)
    {
        contact_normals.Clear();
        contact_bodies.Clear();
        impact_speed = 0.0f;
        last_sweep_fraction = 1.0f;
        _sync_foot();
        SphereShape3D sphere = core_sphere_shape();
        float max_step = maxf(((model.rest_max_radius * model.scale) * tuning.max_step_fraction), 0.12f);
        int steps = clampi((int)(ceil((motion.Length() / maxf(max_step, 1e-3f)))), 1, MAX_MOVE_SUBSTEPS);
        Vector3 chunk = (motion / (float)(steps));
        PhysicsDirectSpaceState3D space = _space();
        for (int _s = 0; _s < steps; _s++)
        {
            if ((chunk.LengthSquared() < 1e-10f))
            {
                break;
            }
            int stalled = 0;
            Vector3 slid = chunk;
            List<Vector3> active_planes = new List<Vector3>();
            for (int _i = 0; _i < tuning.slide_iterations; _i++)
            {
                if ((slid.LengthSquared() < 1e-10f))
                {
                    break;
                }
                Vector3 center_pos = model.core_sphere_center();
                Vector3 base_pos = core_sweep_origin();
                GArray fr_center = _cast(center_pos, slid, true, sphere);
                GArray fr_base = _cast(base_pos, slid, true, sphere);
                bool use_center = (VFloat(fr_center[1]) <= VFloat(fr_base[1]));
                Vector3 hit_origin = (use_center ? center_pos : base_pos);
                GArray fr = (use_center ? fr_center : fr_base);
                float safe = VFloat(fr[0]);
                float @unsafe = VFloat(fr[1]);
                if ((@unsafe >= 0.999999f))
                {
                    owner_node.GlobalPosition += slid;
                    _sync_foot();
                    last_sweep_fraction = minf(last_sweep_fraction, safe);
                    break;
                }
                owner_node.GlobalPosition += (slid * safe);
                _sync_foot();
                last_sweep_fraction = minf(last_sweep_fraction, safe);
                if ((safe <= 1e-5f))
                {
                    stalled += 1;
                    if (((stalled >= 2) && (active_planes.Count >= 1)))
                    {
                        break;
                    }
                }
                else
                {
                    stalled = 0;
                }
                Vector3 hit_now = (use_center ? model.core_sphere_center() : core_sweep_origin());
                Vector3 probe_pos = ((((safe <= 1e-5f) && (@unsafe <= 1e-5f))) ? hit_origin : ((hit_origin + (slid * @unsafe))));
                GDict rest = _contact_rest(probe_pos, sphere);
                if ((rest.Count == 0))
                {
                    rest = _contact_rest(hit_now, sphere);
                }
                Vector3 n = Vector3.Zero;
                GodotObject hit_collider = null;
                if (!((rest.Count == 0)))
                {
                    n = VVec3(rest["normal"]);
                    hit_collider = VObj<GodotObject>(DGet(rest, "collider"));
                }
                else
                {
                    debug_intersect_count += 1;
                    Godot.Collections.Array<Vector3> pairs = space.CollideShape(_query(probe_pos, sphere, true, LAYER_SOLID), 8);
                    if ((pairs.Count >= 2))
                    {
                        Vector3 sum_n = Vector3.Zero;
                        for (int pi = 0; pi < ((pairs.Count / 2)); pi++)
                        {
                            Vector3 d = (pairs[((pi * 2) + 1)] - pairs[(pi * 2)]);
                            if ((d.LengthSquared() > 1e-10f))
                            {
                                sum_n += d.Normalized();
                            }
                        }
                        n = sum_n;
                    }
                }
                Vector3 full_n = ((n.LengthSquared() >= 1e-6f) ? n.Normalized() : Vector3.Zero);
                if ((!(use_center) && (full_n.Y >= 0.48f)))
                {
                    Vector3 rem_horiz = (slid * maxf((1.0f - safe), 0.0f));
                    float rem_len = rem_horiz.Length();
                    if ((rem_len > 1e-5f))
                    {
                        float horiz_n_len = new Vector2(full_n.X, full_n.Z).Length();
                        float slope_rise = ((rem_len * ((horiz_n_len / maxf(full_n.Y, 0.25f)))) + 0.03f);
                        float max_climb = maxf((lerpf(tuning.climb_reach, tuning.liquid_climb_reach, model.liquid) * model.scale), 0.22f);
                        float step_up = clampf(slope_rise, 0.04f, max_climb);
                        if ((ceiling_clearance_up(step_up, sphere) >= (step_up - 1e-4f)))
                        {
                            GArray fr_up = _cast((core_sweep_origin() + new Vector3(0.0f, step_up, 0.0f)), rem_horiz, true, sphere);
                            float up_safe = VFloat(fr_up[0]);
                            float up_unsafe = VFloat(fr_up[1]);
                            if ((up_unsafe >= 0.999999f))
                            {
                                owner_node.GlobalPosition += (new Vector3(0.0f, step_up, 0.0f) + rem_horiz);
                                _sync_foot();
                                last_sweep_fraction = 1.0f;
                                break;
                            }
                            else if ((up_safe > 1e-4f))
                            {
                                owner_node.GlobalPosition += (new Vector3(0.0f, step_up, 0.0f) + (rem_horiz * up_safe));
                                _sync_foot();
                                slid = (rem_horiz * ((1.0f - up_safe)));
                                continue;
                            }
                        }
                    }
                }
                n = new Vector3(n.X, 0.0f, n.Z);
                if ((n.LengthSquared() < 1e-6f))
                {
                    break;
                }
                n = n.Normalized();
                if (!(contact_normals.Contains(n)))
                {
                    contact_normals.Add(n);
                }
                if (((hit_collider != null) && !(contact_bodies.Contains(hit_collider))))
                {
                    contact_bodies.Add(hit_collider);
                }
                float into = velocity.Dot(n);
                if ((into < 0.0f))
                {
                    impact_speed = maxf(impact_speed, -into);
                    velocity = velocity.Slide(n);
                }
                bool has_plane = false;
                foreach (Vector3 p in active_planes)
                {
                    if ((p.Dot(n) > 0.998f))
                    {
                        has_plane = true;
                        break;
                    }
                }
                if (!(has_plane))
                {
                    active_planes.Add(n);
                }
                Vector3 rem = (slid * maxf((1.0f - safe), 0.0f));
                for (int _pass = 0; _pass < ((active_planes.Count * 2) + 1); _pass++)
                {
                    bool changed = false;
                    foreach (Vector3 p in active_planes)
                    {
                        float dp = rem.Dot(p);
                        if ((dp < -1e-5f))
                        {
                            rem = (rem - (p * dp));
                            changed = true;
                        }
                    }
                    if (!(changed))
                    {
                        break;
                    }
                }
                bool blocked_by_corner = ((rem.LengthSquared() < 1e-10f) || (rem.Dot(chunk) <= 1e-6f));
                if (!(blocked_by_corner))
                {
                    foreach (Vector3 p in active_planes)
                    {
                        if ((rem.Dot(p) < -1e-3f))
                        {
                            blocked_by_corner = true;
                            break;
                        }
                    }
                }
                if (blocked_by_corner)
                {
                    slid = Vector3.Zero;
                    break;
                }
                slid = rem;
            }
        }
    }

    public float apply_slime_separation(Vector3 push, Vector3 normal)
    {
        if ((push.LengthSquared() < 1e-10f))
        {
            return 0.0f;
        }
        Vector3 n = new Vector3(normal.X, 0.0f, normal.Z);
        if ((n.LengthSquared() > 1e-8f))
        {
            n = n.Normalized();
            if ((velocity.Dot(n) < 0.0f))
            {
                velocity = velocity.Slide(n);
            }
        }
        _sync_foot();
        GArray fr = _cast(core_sweep_origin(), push, true, core_sphere_shape(), LAYER_OBSTACLES);
        float safe = VFloat(fr[0]);
        float @unsafe = VFloat(fr[1]);
        if ((@unsafe >= 0.999999f))
        {
            safe = 1.0f;
        }
        safe = clampf(safe, 0.0f, 1.0f);
        if ((safe > 1e-5f))
        {
            owner_node.GlobalPosition += (push * safe);
            _sync_foot();
        }
        return safe;
    }

    public void update_support()
    {
        _sync_foot();
        float reach = maxf((lerpf(tuning.climb_reach, tuning.liquid_climb_reach, model.liquid) * model.scale), 0.22f);
        float drop = maxf((reach + (2.0f * model.scale)), 0.95f);
        Vector3 start = (model.foot + new Vector3(0, reach, 0));
        float best = tuning.floor_y;
        GodotObject body = null;
        bool found = false;
        float wide_r = maxf(((model.rest_max_radius * model.scale) * 0.55f), model.core_sphere_radius());
        SphereShape3D wide_sph = core_sphere_shape(wide_r);
        Vector3 wide_start = (model.foot + new Vector3(0, (reach + wide_r), 0));
        GArray fr = _cast(wide_start, new Vector3(0, -drop, 0), false, wide_sph, (LAYER_TERRAIN | LAYER_OBSTACLES));
        float @unsafe = VFloat(fr[1]);
        if ((@unsafe < 0.999999f))
        {
            Vector3 at = (wide_start + (new Vector3(0, -drop, 0) * @unsafe));
            debug_rest_count += 1;
            GDict rest = _space().GetRestInfo(_query(at, wide_sph, false, (LAYER_TERRAIN | LAYER_OBSTACLES)));
            if ((!((rest.Count == 0)) && (VVec3(rest["normal"]).Y > 0.5f)))
            {
                float top = VVec3(rest["point"]).Y;
                if (((top <= ((model.foot.Y + reach) + tuning.skin)) && (top > best)))
                {
                    float rise = ((top + tuning.skin) - model.foot.Y);
                    if (((rise <= 1e-4f) || (ceiling_clearance_up(rise) >= (rise - 1e-4f))))
                    {
                        best = top;
                        body = VObj<GodotObject>(DGet(rest, "collider"));
                        ground_normal = VVec3(rest["normal"]);
                        found = true;
                    }
                }
            }
        }
        if (!(found))
        {
            float core_r = model.core_sphere_radius();
            SphereShape3D core_sph = core_sphere_shape(core_r);
            Vector3 core_start = (model.foot + new Vector3(0, (reach + core_r), 0));
            GArray fr_c = _cast(core_start, new Vector3(0, -drop, 0), false, core_sph, (LAYER_TERRAIN | LAYER_OBSTACLES));
            float u_c = VFloat(fr_c[1]);
            if ((u_c < 0.999999f))
            {
                Vector3 at_c = (core_start + (new Vector3(0, -drop, 0) * u_c));
                debug_rest_count += 1;
                GDict rest_c = _space().GetRestInfo(_query(at_c, core_sph, false, (LAYER_TERRAIN | LAYER_OBSTACLES)));
                if ((!((rest_c.Count == 0)) && (VVec3(rest_c["normal"]).Y > 0.5f)))
                {
                    float top_c = VVec3(rest_c["point"]).Y;
                    if (((top_c <= ((model.foot.Y + reach) + tuning.skin)) && (top_c > best)))
                    {
                        float rise_c = ((top_c + tuning.skin) - model.foot.Y);
                        if (((rise_c <= 1e-4f) || (ceiling_clearance_up(rise_c, model.core_shape(2)) >= (rise_c - 1e-4f))))
                        {
                            best = top_c;
                            body = VObj<GodotObject>(DGet(rest_c, "collider"));
                            ground_normal = VVec3(rest_c["normal"]);
                            found = true;
                        }
                    }
                }
            }
        }
        if (!(found))
        {
            float slim_r = minf(model.core_sphere_radius(), (0.20f * model.scale));
            SphereShape3D slim_sph = core_sphere_shape(slim_r);
            Vector3 slim_start = (model.foot + new Vector3(0, (reach + slim_r), 0));
            GArray fr_t = _cast(slim_start, new Vector3(0, -drop, 0), false, slim_sph, LAYER_TERRAIN);
            float u_t = VFloat(fr_t[1]);
            if ((u_t < 0.999999f))
            {
                Vector3 at_t = (slim_start + (new Vector3(0, -drop, 0) * u_t));
                debug_rest_count += 1;
                GDict rest_t = _space().GetRestInfo(_query(at_t, slim_sph, false, LAYER_TERRAIN));
                if ((!((rest_t.Count == 0)) && (VVec3(rest_t["normal"]).Y > 0.35f)))
                {
                    float top_t = VVec3(rest_t["point"]).Y;
                    if (((top_t <= ((model.foot.Y + reach) + tuning.skin)) && (top_t > best)))
                    {
                        float rise_t = ((top_t + tuning.skin) - model.foot.Y);
                        if (((rise_t <= 1e-4f) || (ceiling_clearance_up(rise_t, model.core_shape(2)) >= (rise_t - 1e-4f))))
                        {
                            best = top_t;
                            body = VObj<GodotObject>(DGet(rest_t, "collider"));
                            ground_normal = VVec3(rest_t["normal"]);
                            found = true;
                        }
                    }
                }
            }
        }
        if (!(found))
        {
            if ((_deep_ray_query == null))
            {
                _deep_ray_query = new PhysicsRayQueryParameters3D();
            }
            _deep_ray_query.From = (model.foot + new Vector3(0.0f, (reach + 0.5f), 0.0f));
            _deep_ray_query.To = new Vector3(model.foot.X, tuning.floor_y, model.foot.Z);
            _deep_ray_query.CollisionMask = (uint)((LAYER_TERRAIN | LAYER_OBSTACLES));
            _deep_ray_query.CollideWithBodies = true;
            _deep_ray_query.CollideWithAreas = false;
            _deep_ray_query.Exclude = ToGodotTypedArray(_exclude);
            GDict deep_hit = _space().IntersectRay(_deep_ray_query);
            if (!((deep_hit.Count == 0)))
            {
                Vector3 d_norm = VVec3(deep_hit["normal"]);
                float d_y = (VVec3(deep_hit["position"])).Y;
                if ((((d_norm.Y > 0.35f) && (d_y <= ((model.foot.Y + reach) + tuning.skin))) && (d_y > best)))
                {
                    best = d_y;
                    body = VObj<GodotObject>(DGet(deep_hit, "collider"));
                    ground_normal = d_norm;
                    found = true;
                }
            }
        }
        _analytical_floor_y = tuning.floor_y;
        Node terrain = _get_terrain();
        if (((terrain != null) && terrain.HasMethod(new StringName("sample_support_floor"))))
        {
            Vector4 ana = ((TerrainScene)terrain).sample_support_floor(model.foot.X, model.foot.Z, model.foot.Y);
            if ((is_finite(ana.W) && (ana.W > (tuning.floor_y + 1.0f))))
            {
                _analytical_floor_y = ana.W;
                if (((!(found) && (ana.W <= ((model.foot.Y + reach) + tuning.skin))) && (ana.W > best)))
                {
                    best = ana.W;
                    ground_normal = new Vector3(ana.X, ana.Y, ana.Z).Normalized();
                    found = true;
                }
            }
        }
        has_real_support = found;
        support_y = best;
        ground_body = body;
    }

    public float ceiling_clearance_up(float max_rise, Shape3D probe = null)
    {
        _sync_foot();
        return ceiling_clearance_from(model.foot, max_rise, probe);
    }

    public float ceiling_clearance_from(Vector3 from_foot, float max_rise, Shape3D probe = null)
    {
        if ((max_rise <= 0.0f))
        {
            return 0.0f;
        }
        GArray fr = _cast(from_foot, new Vector3(0.0f, max_rise, 0.0f), false, probe, LAYER_OBSTACLES);
        float @unsafe = VFloat(fr[1]);
        if ((@unsafe >= 0.999999f))
        {
            return INF;
        }
        return maxf(0.0f, ((@unsafe * max_rise) - tuning.skin));
    }

    public void update_water_state(float dt, bool is_subterranean)
    {
        just_splashed = false;
        splash_age = minf((splash_age + dt), 99.0f);
        _sync_foot();
        float foot_y = model.foot.Y;
        GDict winfo = CaveSystem.sample_water_at(owner_node.GlobalPosition, support_y, is_subterranean);
        bool was_in = in_water;
        if ((DBool(winfo, "in_water", false) && (foot_y < (VFloat(winfo["water_y"]) - 0.03f))))
        {
            in_water = true;
            water_y = VFloat(winfo["water_y"]);
            water_depth = maxf((water_y - foot_y), 0.0f);
            water_submersion = clampf((((water_depth - 0.03f)) / maxf((model.full_height * 0.72f), 0.25f)), 0.0f, 1.0f);
            water_flow_vel = (Vector3)(DVec3(winfo, "flow_vel", Vector3.Zero));
            water_wetness = clampf(maxf(water_wetness, (0.52f + (water_submersion * 0.48f))), 0.0f, 1.0f);
            if ((((!(was_in) && (((water_depth > 0.14f) || (absf(vertical_vel) > 1.5f))))) || (((absf(vertical_vel) > 4.0f) && (splash_age > 0.35f)))))
            {
                just_splashed = true;
                last_splash_pos = new Vector3(owner_node.GlobalPosition.X, water_y, owner_node.GlobalPosition.Z);
                splash_age = 0.0f;
                splash_seq += 1;
                water_enter_speed = clampf((absf(vertical_vel) + (new Vector2(velocity.X, velocity.Z).Length() * 0.45f)), 2.2f, 14.0f);
            }
        }
        else
        {
            in_water = false;
            water_y = (float)(DFloat(winfo, "water_y", -9999.0f));
            water_depth = 0.0f;
            water_submersion = 0.0f;
            water_flow_vel = Vector3.Zero;
            water_wetness = maxf(0.0f, (water_wetness - (dt * 0.22f)));
        }
    }

    public void jump(float impulse_vy)
    {
        if ((impulse_vy <= 0.0f))
        {
            return;
        }
        vertical_vel = impulse_vy;
        on_ground = false;
        just_jumped = true;
    }

    public void apply_knockback_impulse(Vector3 impulse)
    {
        if (!(impulse.IsFinite()))
        {
            return;
        }
        Vector2 horiz = new Vector2((velocity.X + impulse.X), (velocity.Z + impulse.Z));
        if ((horiz.Length() > 14.0f))
        {
            horiz = (horiz.Normalized() * 14.0f);
        }
        velocity.X = horiz.X;
        velocity.Z = horiz.Y;
        vertical_vel = clampf((vertical_vel + clampf(impulse.Y, -2.0f, 6.5f)), -18.0f, 9.0f);
        if ((impulse.Y > 0.5f))
        {
            on_ground = false;
        }
    }

    public void teleport_to(Vector3 dest_foot)
    {
        if (!(dest_foot.IsFinite()))
        {
            return;
        }
        velocity = Vector3.Zero;
        vertical_vel = 0.0f;
        in_water = false;
        water_submersion = 0.0f;
        water_depth = 0.0f;
        water_flow_vel = Vector3.Zero;
        on_ground = true;
        owner_node.GlobalPosition = (dest_foot + new Vector3(0.0f, (model.rest_half_height * model.scale), 0.0f));
        _sync_foot();
        if (owner_node.IsInsideTree())
        {
            update_support();
            recover_overlap();
        }
    }

    public void move_vertical(float dt, float target_scale)
    {
        just_landed = false;
        just_jumped = false;
        float target_foot = (support_y + tuning.skin);
        float foot_y = (owner_node.GlobalPosition.Y - (model.rest_half_height * model.scale));
        bool shrinking = (target_scale < (model.scale - 0.01f));
        float desired = 0.0f;
        bool was_airborne = !(on_ground);
        float buoy_depth = (model.full_height * 0.30f);
        float swim_spd = new Vector2(velocity.X, velocity.Z).Length();
        bool is_run_swim = (want_run_swim || (swim_spd > (tuning.walk_speed * 1.15f)));
        bool deep_water = (in_water && (((water_y - target_foot)) > buoy_depth));
        float max_step_down = (lerpf(tuning.climb_reach, tuning.liquid_climb_reach, model.liquid) * model.scale);
        bool stick_to_slope = (((on_ground && (vertical_vel <= 0.0f)) && (support_y > (tuning.floor_y + 0.5f))) && (((foot_y - target_foot)) <= max_step_down));
        bool safe_shrink_snap = ((shrinking && has_real_support) && (((foot_y - target_foot)) <= max_step_down));
        if ((((deep_water && (foot_y < (water_y + 0.12f))) && !(safe_shrink_snap)) && (vertical_vel <= 0.0f)))
        {
            if (is_run_swim)
            {
                float neutral_foot = maxf(target_foot, (water_y - buoy_depth));
                float b_phase = ((_water_bob_phase(foot_y) + (owner_node.GlobalPosition.X * 0.55f)) + (owner_node.GlobalPosition.Z * 0.42f));
                float bob_wave = ((sin(b_phase) * 0.018f) + (cos((b_phase * 1.63f)) * 0.010f));
                float target_buoy = maxf(target_foot, (neutral_foot + bob_wave));
                if (((was_airborne && (foot_y <= target_buoy)) && (vertical_vel < -2.0f)))
                {
                    just_splashed = true;
                    last_splash_pos = new Vector3(owner_node.GlobalPosition.X, water_y, owner_node.GlobalPosition.Z);
                    splash_age = 0.0f;
                    splash_seq += 1;
                    water_enter_speed = clampf((absf(vertical_vel) + (swim_spd * 0.45f)), 2.2f, 14.0f);
                }
                float disp_err = (target_buoy - foot_y);
                float target_vy = clampf((disp_err * 4.5f), -2.6f, 3.4f);
                vertical_vel = lerpf(vertical_vel, target_vy, (1.0f - exp((-6.5f * dt))));
                desired = (vertical_vel * dt);
                on_ground = ((foot_y <= (target_foot + 0.03f)) && (disp_err <= 0.02f));
            }
            else
            {
                if ((foot_y > (target_foot + 0.03f)))
                {
                    float dist_to_floor = (foot_y - target_foot);
                    float sink_speed = minf(2.4f, ((dist_to_floor * 4.2f) + 0.35f));
                    vertical_vel = lerpf(vertical_vel, -sink_speed, (1.0f - exp((-5.0f * dt))));
                    desired = (vertical_vel * dt);
                    on_ground = false;
                }
                else
                {
                    if (was_airborne)
                    {
                        just_landed = true;
                        landing_impact_speed = absf(vertical_vel);
                    }
                    vertical_vel = 0.0f;
                    on_ground = true;
                    float follow_rate = ((target_foot > foot_y) ? 120.0f : 16.0f);
                    desired = (((target_foot - foot_y)) * ((1.0f - exp((-follow_rate * dt)))));
                }
            }
        }
        else if (((((((foot_y > (target_foot + 0.02f)) && !(stick_to_slope))) || (vertical_vel > 0.0f))) && !(safe_shrink_snap)))
        {
            on_ground = false;
            vertical_vel = clampf((vertical_vel - (tuning.gravity * dt)), -24.0f, 14.0f);
            desired = (vertical_vel * dt);
        }
        else
        {
            if (was_airborne)
            {
                just_landed = true;
                landing_impact_speed = absf(vertical_vel);
            }
            vertical_vel = 0.0f;
            on_ground = true;
            float follow_rate = 120.0f;
            desired = (((target_foot - foot_y)) * ((1.0f - exp((-follow_rate * dt)))));
        }
        desired = clampf(desired, -1.6f, 1.6f);
        if ((absf(desired) <= 1e-7f))
        {
            _sync_foot();
            return;
        }
        float safe = _sweep_vertical(desired);
        float next_foot = (foot_y + (desired * safe));
        if (((desired < 0.0f) && (next_foot < target_foot)))
        {
            next_foot = target_foot;
        }
        if ((safe < 0.999999f))
        {
            if (was_airborne)
            {
                just_landed = true;
                landing_impact_speed = absf(vertical_vel);
            }
            vertical_vel = 0.0f;
            if ((desired < 0.0f))
            {
                on_ground = true;
            }
        }
        if ((_analytical_floor_y > (tuning.floor_y + 1.0f)))
        {
            if (((foot_y >= (_analytical_floor_y - 0.65f)) && (next_foot < (_analytical_floor_y + tuning.skin))))
            {
                next_foot = (_analytical_floor_y + tuning.skin);
                vertical_vel = maxf(vertical_vel, 0.0f);
                on_ground = true;
            }
        }
        owner_node.GlobalPosition = owner_node.GlobalPosition with { Y = (next_foot + (model.rest_half_height * model.scale)) };
        _sync_foot();
    }

    public float _water_bob_phase(float _foot_y)
    {
        return ((float)(Time.GetTicksMsec()) * 0.0028f);
    }

    public float _sweep_vertical(float delta)
    {
        _sync_foot();
        float best_safe = 1.0f;
        GArray fr = _cast(model.foot, new Vector3(0.0f, delta, 0.0f));
        if ((VFloat(fr[1]) < 0.999999f))
        {
            best_safe = minf(best_safe, clampf(VFloat(fr[0]), 0.0f, 1.0f));
        }
        if ((delta < 0.0f))
        {
            SphereShape3D sphere = core_sphere_shape();
            GArray fr_base = _cast(core_sweep_origin(), new Vector3(0.0f, delta, 0.0f), true, sphere, LAYER_OBSTACLES);
            if (((VFloat(fr_base[1]) < 0.999999f) && !((((VFloat(fr_base[0]) <= 0.0f) && (VFloat(fr_base[1]) <= 0.0f))))))
            {
                best_safe = minf(best_safe, clampf(VFloat(fr_base[0]), 0.0f, 1.0f));
            }
            GArray fr_ctr = _cast(model.core_sphere_center(), new Vector3(0.0f, delta, 0.0f), true, sphere, LAYER_OBSTACLES);
            if (((VFloat(fr_ctr[1]) < 0.999999f) && !((((VFloat(fr_ctr[0]) <= 0.0f) && (VFloat(fr_ctr[1]) <= 0.0f))))))
            {
                best_safe = minf(best_safe, clampf(VFloat(fr_ctr[0]), 0.0f, 1.0f));
            }
        }
        return best_safe;
    }

    public bool posture_is_legal(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 p_axis)
    {
        if ((((p_axis.LengthSquared() > 1e-8f) && (model.axis.LengthSquared() > 1e-8f)) && (p_axis.Dot(model.axis) < 0.0f)))
        {
            p_axis = -p_axis;
        }
        if ((((((absf((p_scale - model.scale)) < 1e-4f) && (absf((p_liquid - model.liquid)) < 1e-4f)) && (absf((p_height_ratio - model.height_ratio)) < 1e-4f)) && (absf((p_squeeze - model.squeeze)) < 1e-4f)) && (p_axis.DistanceSquaredTo(model.axis) < 1e-4f)))
        {
            return true;
        }
        _sync_foot();
        PhysicsDirectSpaceState3D space = _space();
        Vector3[] cur_pts = model.resolved_points();
        Vector3[] dst_pts = model.baked_points(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis);
        float max_disp_sq = 0.0f;
        for (int i = 0; i < mini(cur_pts.Length, dst_pts.Length); i++)
        {
            max_disp_sq = maxf(max_disp_sq, cur_pts[i].DistanceSquaredTo(dst_pts[i]));
        }
        int steps = clampi((int)(ceil((sqrt(max_disp_sq) / maxf((tuning.skin * 0.5f), 1e-4f)))), PROBE_STEPS, MAX_PROBE_STEPS);
        int variant = _probe_variant_for(p_scale, p_liquid, p_squeeze);
        if (!(_probe_shape_at(space, model.cached_shape(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis, variant))))
        {
            return false;
        }
        ConvexPolygonShape3D last_shape = null;
        for (int s = 1; s < steps; s++)
        {
            float t = ((float)(s) / (float)(steps));
            ConvexPolygonShape3D shape = model.cached_shape(lerpf(model.scale, p_scale, t), lerpf(model.liquid, p_liquid, t), lerpf(model.height_ratio, p_height_ratio, t), lerpf(model.squeeze, p_squeeze, t), model.axis.Lerp(p_axis, t), variant);
            if ((shape == last_shape))
            {
                continue;
            }
            last_shape = shape;
            if (!(_probe_shape_at(space, shape)))
            {
                return false;
            }
        }
        return true;
    }

    public int _probe_variant_for(float p_scale, float p_liquid, float p_squeeze)
    {
        if ((((p_scale > (model.scale + 1e-4f)) || (p_liquid > (model.liquid + 1e-4f))) || (p_squeeze > (model.squeeze + 1e-4f))))
        {
            return 2;
        }
        return 1;
    }

    public bool _probe_shape_at(PhysicsDirectSpaceState3D space, Shape3D shape)
    {
        debug_intersect_count += 1;
        return (space.IntersectShape(_query(model.foot, shape, true, LAYER_OBSTACLES), 1).Count == 0);
    }

    public bool posture_target_is_legal(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 p_axis)
    {
        if ((((p_axis.LengthSquared() > 1e-8f) && (model.axis.LengthSquared() > 1e-8f)) && (p_axis.Dot(model.axis) < 0.0f)))
        {
            p_axis = -p_axis;
        }
        _sync_foot();
        ConvexPolygonShape3D shape = model.cached_shape(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis, _probe_variant_for(p_scale, p_liquid, p_squeeze));
        debug_intersect_count += 1;
        return (_space().IntersectShape(_query(model.foot, shape, true, LAYER_OBSTACLES), 1).Count == 0);
    }

    public bool hull_clear(float margin)
    {
        return hull_clear_mask(margin, LAYER_OBSTACLES);
    }

    public bool hull_clear_mask(float margin, int mask)
    {
        _sync_foot();
        Shape3D shape = default;
        if ((absf((margin - (tuning.skin * 0.5f))) < 1e-5f))
        {
            shape = model.cached_shape(model.scale, model.liquid, model.height_ratio, model.squeeze, model.axis, 2);
        }
        else if ((absf((margin - (tuning.skin * 2.0f))) < 1e-5f))
        {
            shape = model.cached_shape(model.scale, model.liquid, model.height_ratio, model.squeeze, model.axis, 1);
        }
        else
        {
            _apply_probe(SlimeShapeModel.erode_points((Vector3[])model.resolved_points().Clone(), margin));
            shape = _probe_shape;
        }
        debug_intersect_count += 1;
        return (_space().IntersectShape(_query(model.foot, shape, true, mask), 1).Count == 0);
    }

    public bool spawn_is_clear(Vector3 at_foot, float p_scale)
    {
        ConvexPolygonShape3D shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        debug_intersect_count += 1;
        return (_space().IntersectShape(_query(at_foot, shape, true, LAYER_SOLID), 1).Count == 0);
    }

    public bool sweep_is_clear(Vector3 from_foot, Vector3 to_foot, float p_scale)
    {
        ConvexPolygonShape3D shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        GArray fr = _cast(from_foot, (to_foot - from_foot), true, shape, LAYER_OBSTACLES);
        return (VFloat(fr[1]) >= 0.999999f);
    }

    public float sweep_clear_distance(float p_scale, Vector3 motion)
    {
        float len = motion.Length();
        if ((len <= 1e-6f))
        {
            return 0.0f;
        }
        ConvexPolygonShape3D shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        _sync_foot();
        GArray fr = _cast(model.foot, motion, true, shape, LAYER_OBSTACLES);
        float @unsafe = VFloat(fr[1]);
        if ((@unsafe >= 0.999999f))
        {
            return len;
        }
        return (clampf(@unsafe, 0.0f, 1.0f) * len);
    }

    public string describe_block(float p_height_ratio, float p_squeeze)
    {
        if ((p_height_ratio > (model.height_ratio + 1e-4f)))
        {
            return "overhead/ceiling blocks standing";
        }
        if ((p_squeeze < (model.squeeze - 1e-4f)))
        {
            return "side walls block narrowing";
        }
        return "expansion blocked by geometry";
    }
}
