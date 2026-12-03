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
    public const int LAYER_WORLD = LAYER_TERRAIN | LAYER_OBSTACLES;
    public const int LAYER_SOLID = LAYER_WORLD | LAYER_SLIMES;
    private int MotionMask => tuning.use_analytic_slime_collision ? LAYER_WORLD : LAYER_SOLID;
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
    private readonly List<Vector3> _bodyContactNormals = new();
    private readonly List<Vector3> _slidePlanes = new(4);
    private CapsuleShape3D _motionCore;
    private float _motionCoreRadius = -1.0f;
    private float _motionCoreHeight = -1.0f;
    private const float CoreFloorInset = 0.02f;
    public float impact_speed = 0.0f;
    public Vector3 strongest_impact_normal = Vector3.Zero;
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
        _motionCore = new CapsuleShape3D();
        _motionCoreRadius = _motionCoreHeight = -1.0f;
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
        var sphere = core_sphere_shape(radius);
        debug_intersect_count++;
        var hit = _space().IntersectShape(_query(at_center, sphere, true, LAYER_WORLD), 1);
        return hit.Count == 0;
    }

    public GArray cast_core_sphere(Vector3 from_center, Vector3 motion, float radius = -1.0f)
    {
        return _cast(from_center, motion, true, core_sphere_shape(radius), LAYER_WORLD);
    }

    public bool core_can_pass_ahead(Vector3 fwd)
    {
        _sync_foot();
        float distance = model.rest_max_radius * model.scale * model.spread + 0.45f;
        return core_path_clear(model.foot + fwd * distance);
    }

    public void set_exclude(List<Rid> rids)
    {
        // Compare against a private snapshot; the controller now reuses its
        // scratch list, so retaining its reference would leave stale filters.
        if (_exclude == rids) return;
        if (_exclude.Count == rids.Count)
        {
            int i = 0;
            while (i < rids.Count && _exclude[i].Equals(rids[i])) i++;
            if (i == rids.Count) return;
        }
        _exclude.Clear();
        _exclude.AddRange(rids);
        if ((_query_params_excluded != null))
        {
            var exclusions = ToGodotTypedArray(_exclude);
            _query_params_excluded.Exclude = exclusions;
            if (_deep_ray_query != null)
                _deep_ray_query.Exclude = exclusions;
        }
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
        return model.foot + Vector3.Up * (model.core_sphere_radius() + CoreFloorInset);
    }

    private CapsuleShape3D CoreSpan(Vector3 foot, float scale, out Vector3 center)
    {
        // A capsule is the union of the lower/center sphere probes and the
        // segment joining them. No visual deformation or core width changes.
        float r = maxf(model.rest_max_radius * scale * model.spread * model.min_squeeze(), 0.05f);
        float lower = r + CoreFloorInset;
        float upper = maxf(lower, model.rest_half_height * scale);
        float height = (upper - lower) + 2.0f * r;
        if (r != _motionCoreRadius || height != _motionCoreHeight)
        {
            _motionCore.Height = height;
            _motionCore.Radius = r;
            _motionCoreRadius = r;
            _motionCoreHeight = height;
        }
        center = foot + Vector3.Up * ((lower + upper) * 0.5f);
        return _motionCore;
    }

    public bool core_span_clear(Vector3 foot, float scale, int mask = LAYER_WORLD)
    {
        var core = CoreSpan(foot, scale, out Vector3 center);
        debug_intersect_count++;
        var hit = _space().IntersectShape(_query(center, core, true, mask), 1);
        return hit.Count == 0;
    }

    public bool core_path_clear(Vector3 destinationFoot)
    {
        _sync_foot();
        if (!destinationFoot.IsFinite() || !core_span_clear(model.foot, model.scale))
            return false;
        var core = CoreSpan(model.foot, model.scale, out Vector3 center);
        Vector3 motion = destinationFoot - model.foot;
        if (Sweep(center, motion, core, LAYER_WORLD).Hit)
            return false;
        // CastMotion ignores shapes already touching the start. Confirm that
        // the destination itself isn't penetrating one of those shapes.
        return core_span_clear(destinationFoot, model.scale);
    }

    public PhysicsShapeQueryParameters3D _query(Vector3 at_foot, Shape3D probe = null, bool use_exclude = true, int mask = LAYER_SOLID)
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
        float maxStep = maxf(model.core_sphere_radius() * 0.65f, 0.12f);
        for (int i = 0; i < tuning.recovery_iterations; i++)
        {
            var core = CoreSpan(model.foot, model.scale, out Vector3 center);
            var query = _query(center, core, true, LAYER_WORLD);
            debug_intersect_count++;
            var overlaps = space.IntersectShape(query, 1);
            if (overlaps.Count == 0)
                return;

            Vector3 escape = Vector3.Zero;
            bool nearSupport = support_y > tuning.floor_y + 0.5f &&
                model.foot.Y >= support_y - 0.03f &&
                model.foot.Y <= support_y + model.core_sphere_radius() * 2.0f + 0.35f;
            debug_intersect_count++;
            var pairs = space.CollideShape(query, 16);
            if (pairs.Count >= 2)
            {
                for (int j = 0; j + 1 < pairs.Count; j += 2)
                {
                    Vector3 correction = pairs[j + 1] - pairs[j];
                    float depth = correction.Length();
                    if (depth > 0.00002f)
                        AddOverlapPlane(ref escape, correction / depth, depth + 0.0015f, nearSupport);
                }
            }
            else
            {
                debug_rest_count++;
                using var rest = space.GetRestInfo(query);
                if (rest.Count > 0)
                    AddOverlapPlane(ref escape, VVec3(rest["normal"]).Normalized(), tuning.skin + 0.005f, nearSupport);
            }
            if (nearSupport && escape.Y < 0.0f)
            {
                float minFoot = support_y + tuning.skin * 0.5f;
                escape.Y = minf(0.0f, maxf(escape.Y, minFoot - model.foot.Y));
            }
            if (escape.LengthSquared() < 1e-9f)
                // A pin between two bodies can have no single separating direction.
                return;

            escape = escape.LimitLength(maxStep);
            owner_node.GlobalPosition += escape;
            Vector3 direction = escape.Normalized();
            if (velocity.Dot(direction) < 0.0f)
                velocity = velocity.Slide(direction);
            if (vertical_vel * direction.Y < 0.0f && absf(direction.Y) >= 0.5f)
                vertical_vel = 0.0f;
            _sync_foot();
        }
    }

    private static void AddOverlapPlane(ref Vector3 escape, Vector3 normal, float depth, bool nearSupport)
    {
        if (nearSupport && normal.Y < -0.15f)
        {
            // A grounded slime may slide sideways out from underneath a lip,
            // but must never be depenetrated down through its supporting floor.
            normal.Y = 0.0f;
            if (normal.LengthSquared() < 1e-8f)
                return;
            normal = normal.Normalized();
        }
        float needed = depth - escape.Dot(normal);
        if (needed > 0.0f)
            escape += normal * needed;
    }

    public void clamp_to_arena(Vector3 center, float radius)
    {
        Vector3 fromCenter = owner_node.GlobalPosition - center;
        fromCenter.Y = 0.0f;
        float distance = fromCenter.Length();
        if (distance <= radius)
            return;

        _sync_foot();
        Vector3 inward = -fromCenter / distance * (distance - radius);
        var core = CoreSpan(model.foot, model.scale, out Vector3 origin);
        owner_node.GlobalPosition += inward * Sweep(origin, inward, core, MotionMask).Safe;
        _sync_foot();
    }

    private readonly record struct SweepResult(float Safe, float Unsafe)
    {
        // A hit can have an unsafe fraction of exactly 1 at the endpoint.
        public bool Hit => Safe < 1.0f || Unsafe < 1.0f;
    }

    private SweepResult Sweep(Vector3 from, Vector3 motion, Shape3D probe, int mask, bool exclude = true)
    {
        if (!motion.IsFinite())
            return new SweepResult(0.0f, 0.0f);
        if (motion.LengthSquared() <= 1e-14f)
            return new SweepResult(1.0f, 1.0f);

        debug_cast_count++;
        var query = _query(from, probe, exclude, mask);
        query.Motion = motion;
        var fractions = _space().CastMotion(query);
        if (fractions.Length != 2)
            return new SweepResult(0.0f, 0.0f);
        float safe = clampf(fractions[0], 0.0f, 1.0f);
        float unsafeFraction = clampf(fractions[1], 0.0f, 1.0f);
        if (safe < 1.0f || unsafeFraction < 1.0f)
        {
            // The reported boundary can still touch within backend tolerance.
            // Leave a tiny world-space gap so the next sweep doesn't begin in
            // contact and silently ignore the same thin wall.
            safe = maxf(0.0f, safe - 0.004f / motion.Length());
        }
        return new SweepResult(safe, unsafeFraction);
    }

    public GArray _cast(Vector3 from_foot, Vector3 motion, bool use_exclude = true, Shape3D probe = null, int mask = LAYER_SOLID)
    {
        var hit = Sweep(from_foot, motion, probe, mask, use_exclude);
        return new GArray { hit.Safe, hit.Unsafe };
    }

    public GDict _contact_rest(Vector3 at_foot, Shape3D probe = null)
    {
        debug_rest_count++;
        return _space().GetRestInfo(_query(at_foot, probe, true, MotionMask));
    }

    private static GodotObject ColliderFromRest(GDict rest)
    {
        // GetRestInfo exposes an instance ID, not IntersectRay's collider object.
        long id = VLong(DGet(rest, "collider_id"));
        return id > 0 ? GodotObject.InstanceFromId((ulong)id) : null;
    }

    private PhysicsRayQueryParameters3D _contactRay;

    // Queried only after a positive broadphase + vertical overlap. Do not use
    // movement exclusions: an almost-swallowed item can still hide another one.
    internal bool ContactVisible(Vector3 target, StaticBody3D permitted = null, CollisionShape3D station = null)
    {
        Vector3 start = model.center();
        if (!start.IsFinite() || !target.IsFinite()) return false;
        if (start.DistanceSquaredTo(target) < .000001f) return true;
        _contactRay ??= new PhysicsRayQueryParameters3D {
            CollisionMask = LAYER_WORLD, CollideWithBodies = true,
            CollideWithAreas = false, HitFromInside = true
        };
        _contactRay.From = start;
        _contactRay.To = target;
        using var hit = _space().IntersectRay(_contactRay);
        if (hit.Count == 0) return true;
        var body = VObj<StaticBody3D>(DGet(hit, "collider"));
        if (permitted != null && body == permitted) return true;
        // One SolidProps body represents several objects. Hitting a wall on
        // the same body as the chest is not permission to open that chest.
        return station != null && body != null && station.GetParent() == body &&
            body.ShapeOwnerGetOwner(body.ShapeFindOwner(VInt(hit["shape"]))) == station;
    }

    // Dampen only the incoming component. A glancing touch should slide, and
    // letting go should never fire the slime backwards or erase a jump.
    internal void CushionContact(Vector3 toward, float resistance, float dt)
    {
        float closing = velocity.Dot(toward);
        if (closing <= 0f || !float.IsFinite(closing)) return;
        float weight = 1f - Mathf.Exp(-Mathf.Clamp(resistance, 0f, 1f) * 26f * dt);
        velocity -= toward * (closing * weight);
    }

    internal void ResolveLivingContact(Vector2 separating, float dt)
    {
        if (!separating.IsFinite() || separating.LengthSquared() < 1e-8f) return;
        Vector2 change = separating.LimitLength(1f) * (1f - Mathf.Exp(-18f * dt));
        velocity += new Vector3(change.X, 0f, change.Y);
    }

    public bool has_contact_body(GodotObject body) => contact_bodies.Contains(body);

    public Vector3 contact_normal_for_body(int index) => index >= 0 && index < _bodyContactNormals.Count
        ? _bodyContactNormals[index] : Vector3.Zero;

    public void move_horizontal(Vector3 motion)
    {
        contact_normals.Clear();
        contact_bodies.Clear();
        _bodyContactNormals.Clear();
        impact_speed = 0.0f;
        strongest_impact_normal = Vector3.Zero;
        last_sweep_fraction = 1.0f;
        motion.Y = 0.0f;
        if (!motion.IsFinite() || motion.LengthSquared() < 1e-10f)
            return;

        _sync_foot();
        int mask = MotionMask;
        var core = CoreSpan(model.foot, model.scale, out Vector3 origin);
        Vector3 coreOffset = origin - model.foot;
        float maxStep = maxf(model.rest_max_radius * model.scale * tuning.max_step_fraction, 0.12f);
        int steps = clampi((int)ceil(motion.Length() / maxStep), 1, tuning.max_move_substeps);
        Vector3 chunk = motion / steps;
        var planes = _slidePlanes;
        for (int step = 0; step < steps; step++)
        {
            planes.Clear();
            Vector3 remaining = chunk;
            for (int i = 0; i < tuning.slide_iterations && remaining.LengthSquared() > 1e-10f; i++)
            {
                Vector3 start = model.foot + coreOffset;
                var hit = Sweep(start, remaining, core, mask);
                owner_node.GlobalPosition += remaining * hit.Safe;
                _sync_foot();
                if (!hit.Hit)
                    break;

                Vector3 untraveled = remaining * (1.0f - hit.Safe);
                Vector3 probe = ImpactProbe(start, remaining, hit);
                using var rest = _contact_rest(probe, core);
                Vector3 normal = rest.Count > 0 ? VVec3(rest["normal"]).Normalized() : Vector3.Zero;
                if (normal.LengthSquared() < 1e-6f)
                {
                    debug_intersect_count++;
                    var contacts = _space().CollideShape(_query(probe, core, true, mask), 8);
                    for (int j = 0; j + 1 < contacts.Count; j += 2)
                        normal += (contacts[j + 1] - contacts[j]).Normalized();
                    normal = normal.Normalized();
                }

                if (on_ground && !in_water && TryStep(core, coreOffset, untraveled, normal, mask))
                {
                    break;
                }

                last_sweep_fraction = minf(last_sweep_fraction, hit.Safe);
                normal.Y = 0.0f;
                if (normal.LengthSquared() < 1e-6f)
                    break;
                normal = normal.Normalized();
                if (!contact_normals.Contains(normal))
                    contact_normals.Add(normal);
                GodotObject collider = ColliderFromRest(rest);
                if (collider != null && !contact_bodies.Contains(collider))
                {
                    contact_bodies.Add(collider);
                    _bodyContactNormals.Add(normal);
                }

                float into = velocity.Dot(normal);
                if (into < 0.0f)
                {
                    if (-into > impact_speed)
                    {
                        impact_speed = -into;
                        strongest_impact_normal = normal;
                    }
                    velocity = velocity.Slide(normal);
                }
                bool newPlane = true;
                foreach (Vector3 plane in planes)
                {
                    if (plane.Dot(normal) > 0.998f)
                    {
                        newPlane = false;
                        break;
                    }
                }
                if (newPlane)
                    planes.Add(normal);
                else if (hit.Safe <= 1e-5f)
                    break; // No additional progress on the same contact.

                for (int pass = 0; pass < planes.Count * 2 + 1; pass++)
                {
                    bool changed = false;
                    foreach (Vector3 plane in planes)
                    {
                        float intoPlane = untraveled.Dot(plane);
                        if (intoPlane < -1e-5f)
                        {
                            untraveled -= plane * intoPlane;
                            changed = true;
                        }
                    }
                    if (!changed)
                        break;
                }
                if (untraveled.Dot(chunk) <= 1e-6f)
                    break;
                bool intoCorner = false;
                foreach (Vector3 plane in planes)
                {
                    if (untraveled.Dot(plane) < -1e-3f)
                    {
                        intoCorner = true;
                        break;
                    }
                }
                if (intoCorner)
                    break;
                remaining = untraveled;
            }
        }
    }

    private static Vector3 ImpactProbe(Vector3 start, Vector3 motion, SweepResult hit)
    {
        // Sample a hair past first contact so GetRestInfo can provide a normal
        // even when the backend marks the exact touching transform as clear.
        return start + motion * hit.Unsafe + motion.Normalized() * 0.003f;
    }

    private bool TryStep(Shape3D core, Vector3 coreOffset, Vector3 forward, Vector3 normal, int mask)
    {
        if (forward.LengthSquared() < 1e-8f)
            return false;
        float reach = lerpf(tuning.climb_reach, tuning.liquid_climb_reach, model.liquid) * model.scale;
        if (reach <= CoreFloorInset || normal.Y < -0.05f)
            return false;

        // A center-height hit isn't a curb or a climbable floor slope.
        if (Sweep(model.core_sphere_center(), forward, core_sphere_shape(), mask).Hit)
            return false;

        Vector3 origin = model.foot + coreOffset;
        Vector3 lift = Vector3.Up * reach;
        if (Sweep(origin, lift, core, mask).Hit || Sweep(origin + lift, forward, core, mask).Hit)
            return false;

        Vector3 raised = origin + lift + forward;
        var down = Sweep(raised, -lift, core, LAYER_WORLD);
        if (!down.Hit)
            return false; // No real surface to step onto within the allowed rise.
        debug_rest_count++;
        using var floor = _space().GetRestInfo(_query(ImpactProbe(raised, -lift, down), core, true, LAYER_WORLD));
        if (floor.Count == 0 || VVec3(floor["normal"]).Y < 0.5f)
            return false;

        float settleDistance = maxf(0.0f, down.Safe * reach - tuning.skin - CoreFloorInset);
        Vector3 move = forward + Vector3.Up * (reach - settleDistance);
        owner_node.GlobalPosition += move;
        _sync_foot();
        return true;
    }

    public float apply_slime_separation(Vector3 push, Vector3 normal)
    {
        if (!push.IsFinite() || push.LengthSquared() < 1e-10f)
            return 0.0f;

        Vector3 n = new Vector3(normal.X, 0.0f, normal.Z).Normalized();
        if (n.LengthSquared() > 1e-8f && velocity.Dot(n) < 0.0f)
            velocity = velocity.Slide(n);
        _sync_foot();
        var core = CoreSpan(model.foot, model.scale, out Vector3 center);
        float safe = Sweep(center, push, core, LAYER_WORLD).Safe;
        if (safe > 1e-5f)
        {
            owner_node.GlobalPosition += push * safe;
            _sync_foot();
        }
        return safe;
    }

    public void update_support()
    {
        _sync_foot();
        float reach = maxf(lerpf(tuning.climb_reach, tuning.liquid_climb_reach, model.liquid) * model.scale, 0.22f);
        float drop = maxf(reach + 2.0f * model.scale, 0.95f);
        float best = tuning.floor_y;
        GodotObject body = null;
        Vector3 normal = Vector3.Up;
        float coreRadius = model.core_sphere_radius();
        float wide = maxf(model.rest_max_radius * model.scale * 0.55f, coreRadius);
        bool found = TrySupport(wide, reach, drop, LAYER_WORLD, 0.5f, out best, out body, out normal);
        if (!found)
            found = TrySupport(coreRadius, reach, drop, LAYER_WORLD, 0.5f, out best, out body, out normal);
        if (!found)
            found = TrySupport(minf(coreRadius, 0.20f * model.scale), reach, drop, LAYER_TERRAIN, 0.35f,
                out best, out body, out normal);
        if (!found)
        {
            _deep_ray_query.From = model.foot + Vector3.Up * (reach + 0.5f);
            _deep_ray_query.To = model.foot with { Y = tuning.floor_y };
            _deep_ray_query.CollisionMask = (uint)LAYER_WORLD;
            _deep_ray_query.CollideWithBodies = true;
            _deep_ray_query.CollideWithAreas = false;
            using var hit = _space().IntersectRay(_deep_ray_query);
            if (hit.Count > 0)
            {
                Vector3 hitNormal = VVec3(hit["normal"]);
                float top = VVec3(hit["position"]).Y;
                if (hitNormal.Y > 0.35f && SupportTopReachable(top, reach))
                {
                    best = top;
                    normal = hitNormal;
                    body = VObj<GodotObject>(DGet(hit, "collider"));
                    found = true;
                }
            }
        }

        _analytical_floor_y = tuning.floor_y;
        if (_get_terrain() is TerrainScene terrain)
        {
            Vector4 sample = terrain.sample_support_floor(model.foot.X, model.foot.Z, model.foot.Y);
            if (is_finite(sample.W) && sample.W > tuning.floor_y + 1.0f)
            {
                _analytical_floor_y = sample.W;
                if (!found && SupportTopReachable(sample.W, reach))
                {
                    best = sample.W;
                    normal = new Vector3(sample.X, sample.Y, sample.Z).Normalized();
                    found = true;
                }
            }
        }
        ground_normal = normal;
        has_real_support = found;
        support_y = best;
        ground_body = body;
    }

    private bool TrySupport(float radius, float reach, float drop, int mask, float minNormalY,
        out float best, out GodotObject body, out Vector3 normal)
    {
        best = tuning.floor_y;
        body = null;
        normal = Vector3.Up;
        if (radius <= 0.0f)
            return false;

        var sphere = core_sphere_shape(radius);
        Vector3 start = model.foot + Vector3.Up * (reach + radius);
        Vector3 down = Vector3.Down * drop;
        var contact = Sweep(start, down, sphere, mask);
        if (!contact.Hit)
            return false;

        debug_rest_count++;
        using var rest = _space().GetRestInfo(_query(ImpactProbe(start, down, contact), sphere, true, mask));
        if (rest.Count == 0)
            return false;

        Vector3 n = VVec3(rest["normal"]);
        float top = VVec3(rest["point"]).Y;
        if (n.Y <= minNormalY || !SupportTopReachable(top, reach))
            return false;

        best = top;
        normal = n;
        body = ColliderFromRest(rest);
        return true;
    }

    private bool SupportTopReachable(float top, float reach)
    {
        if (top <= tuning.floor_y || top > model.foot.Y + reach + tuning.skin)
            return false;
        float rise = top + tuning.skin - model.foot.Y;
        return rise <= 1e-4f || ceiling_clearance_from(model.foot, rise) >= rise - 1e-4f;
    }

    public float ceiling_clearance_up(float max_rise, Shape3D probe = null)
    {
        _sync_foot();
        return ceiling_clearance_from(model.foot, max_rise, probe);
    }

    public float ceiling_clearance_from(Vector3 from_foot, float max_rise, Shape3D probe = null)
    {
        if (max_rise <= 0.0f)
            return 0.0f;

        Vector3 origin = from_foot;
        Shape3D shape = probe ?? CoreSpan(from_foot, model.scale, out origin);
        var hit = Sweep(origin, Vector3.Up * max_rise, shape, MotionMask);
        return hit.Hit ? hit.Safe * max_rise : INF;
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

    // A direct surface warp can put the center inside a bench, a stall, or a
    // trunk. Recovery is deliberately small each physics tick and cannot always
    // find a direction from the center of a thick box. Resolve that case once
    // at arrival, without moving cave exits, platforms or a normal walking step.
    internal Vector3 ClearSurfaceArrival(Vector3 destFoot, TerrainScene terrain)
    {
        if (terrain == null || !destFoot.IsFinite() || !owner_node.IsInsideTree() ||
            Mathf.Abs(terrain.sample_surface_exact(destFoot.X, destFoot.Z).W-destFoot.Y) > .35f)
            return destFoot;
        float r = Mathf.Clamp(model.semi_a*.89f,.16f,2.5f);
        var probe = new CylinderShape3D { Radius=r, Height=Mathf.Max(.17f,model.full_height*.67f) };
        var centerOffset = Vector3.Up * (.095f + probe.Height*.5f);
        bool Fits(Vector3 p)
        {
            var hit = _space().IntersectShape(_query(p+centerOffset, probe, true, LAYER_OBSTACLES), 1);
            return hit.Count == 0;
        }
        if (Fits(destFoot)) return destFoot;
        // Plaza paving sits 4-7 cm above the terrain sample. Settle the
        // capsule on its real walking plane, not through its collision faces.
        // A short probe deliberately rules out a bench, roof or catwalk.
        using var paving = new PhysicsRayQueryParameters3D { CollisionMask=LAYER_OBSTACLES };
        // Bound the search to the local street. Never jump floors, move into
        // the sea, or relocate to the next region when no suitable spot exists.
        for (int i=1;i<=5;i++)
        for (int j=0;j<12;j++)
        {
            float a = j*Mathf.Tau/12f + (i%2)*.26f;
            Vector3 p = destFoot + new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)) * (.78f*i);
            var surface = terrain.sample_surface_exact(p.X,p.Z);
            if (!surface.IsFinite() || surface.Y < .79f || Mathf.Abs(surface.W-destFoot.Y)>.84f ||
                surface.W <= terrain.sea_level+.025f || terrain.is_point_in_cave_cutout(p.X,p.Z))
                continue;
            p.Y=surface.W+tuning.skin;
            if (!Fits(p)) continue;
            paving.From = p + Vector3.Up * .21f;
            paving.To = p - Vector3.Up * .035f;
            using var floor = _space().IntersectRay(paving);
            if (floor.Count > 0 && VVec3(floor["normal"]).Y > .79f)
                p.Y = Mathf.Max(p.Y, VVec3(floor["position"]).Y + tuning.skin);
            if (core_span_clear(p, model.scale)) return p;
        }
        return destFoot;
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
        // Clamp the *requested* displacement, not the position after a sweep.
        // Overriding a checked position could push the core through an intervening solid.
        if (desired < 0.0f && foot_y >= target_foot)
            desired = maxf(desired, target_foot - foot_y);
        if (_analytical_floor_y > tuning.floor_y + 1.0f && foot_y >= _analytical_floor_y - 0.65f)
            desired = maxf(desired, _analytical_floor_y + tuning.skin - foot_y);

        desired = clampf(desired, -1.6f, 1.6f);
        if (absf(desired) <= 1e-7f)
        {
            _sync_foot();
            return;
        }
        float safe = _sweep_vertical(desired);
        float next_foot = foot_y + desired * safe;
        if (safe < 1.0f)
        {
            if (desired < 0.0f)
            {
                if (was_airborne)
                {
                    just_landed = true;
                    landing_impact_speed = absf(vertical_vel);
                }
                on_ground = true;
            }
            // An upward collision interrupts the jump but is not a landing.
            vertical_vel = 0.0f;
        }
        owner_node.GlobalPosition = owner_node.GlobalPosition with { Y = next_foot + model.rest_half_height * model.scale };
        _sync_foot();
    }

    public float _water_bob_phase(float _foot_y)
    {
        return ((float)(Time.GetTicksMsec()) * 0.0028f);
    }

    public float _sweep_vertical(float delta)
    {
        _sync_foot();
        Vector3 motion = Vector3.Up * delta;
        var core = CoreSpan(model.foot, model.scale, out Vector3 origin);
        int mask = MotionMask;
        float safe = Sweep(origin, motion, core, mask).Safe;
        if (delta < 0.0f)
            safe = minf(safe, Sweep(model.foot, motion, model.shape, mask).Safe);
        return safe;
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
        if (!core_span_clear(at_foot, p_scale, LAYER_SOLID))
            return false;
        ConvexPolygonShape3D shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        debug_intersect_count++;
        var hit = _space().IntersectShape(_query(at_foot, shape, true, LAYER_SOLID), 1);
        return hit.Count == 0;
    }

    public bool sweep_is_clear(Vector3 from_foot, Vector3 to_foot, float p_scale)
    {
        Vector3 motion = to_foot - from_foot;
        var core = CoreSpan(from_foot, p_scale, out Vector3 origin);
        if (Sweep(origin, motion, core, LAYER_WORLD).Hit || !core_span_clear(to_foot, p_scale))
            return false;
        var shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        return !Sweep(from_foot, motion, shape, LAYER_WORLD).Hit;
    }

    public float sweep_clear_distance(float p_scale, Vector3 motion)
    {
        float length = motion.Length();
        if (length <= 1e-6f)
            return 0.0f;

        _sync_foot();
        var core = CoreSpan(model.foot, p_scale, out Vector3 origin);
        var shape = model.cached_shape(p_scale, 0.0f, 1.0f, 1.0f, Vector3.Right, 1);
        return length * minf(Sweep(origin, motion, core, LAYER_WORLD).Safe,
            Sweep(model.foot, motion, shape, LAYER_WORLD).Safe);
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
