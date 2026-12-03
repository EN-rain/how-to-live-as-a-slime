using System;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeShapeModel : RefCounted
{
    public const int PROFILE_RINGS = 13;
    public const int PROFILE_SEGMENTS = 24;
    public const int RADIUS_SAMPLES = 48;
    public SlimeTuning tuning;
    public float rest_half_height = 1.27744f;
    public float rest_full_height = 2.55488f;
    public float rest_max_radius = 2.0f;
    public float scale = 1.0f;
    public float liquid = 0.0f;
    public float height_ratio = 1.0f;
    public float spread = 1.0f;
    public float squeeze = 1.0f;
    public float flow_stretch = 1.0f;
    public float height_boost = 1.0f;
    public Vector3 axis = new Vector3(1, 0, 0);
    public Vector3 foot = Vector3.Zero;
    public float full_height = 2.55488f;
    public float semi_a = 2.0f;
    public float semi_b = 2.0f;
    public ConvexPolygonShape3D shape;
    public static int debug_rebuild_count = 0;
    public static int debug_baked_points_count = 0;
    public const int HULL_CACHE_MAX = 512;
    public static GDict _hull_cache = new GDict();
    public static GArray _hull_order = new GArray();
    public Vector3[] _unit_points = Array.Empty<Vector3>();
    public float[] _rest_radius_table = Array.Empty<float>();
    public long _last_key_int = -1L;
    public Vector3[] _resolved_points = Array.Empty<Vector3>();
    public Vector3 _resolved_dims = Vector3.Zero;

    public void configure(SlimeTuning t)
    {
        tuning = t;
        t.validate();
        float k = (0.86f - (t.melt * 0.22f));
        rest_half_height = (t.reference_radius * k);
        rest_full_height = (2.0f * rest_half_height);
        _build_rest_profile();
        _last_key_int = -1;
        if ((shape == null))
        {
            shape = new ConvexPolygonShape3D();
        }
    }

    public void _build_rest_profile()
    {
        _unit_points = new Vector3[PROFILE_RINGS * PROFILE_SEGMENTS];
        var radii = new float[PROFILE_RINGS];
        var heights = new float[PROFILE_RINGS];
        float R = tuning.reference_radius;
        float k = (0.86f - (tuning.melt * 0.22f));
        float ground = (-R * k);
        rest_max_radius = 0.0f;
        for (int i = 0; i < PROFILE_RINGS; i++)
        {
            float y = (-R + (((2.0f * R) * (float)(i)) / (float)((PROFILE_RINGS - 1))));
            float h01 = clampf(((((y / R) + 1.0f)) * 0.5f), 0.0f, 1.0f);
            float lower = (pow((1.0f - h01), 1.35f) * _smoothstep(0.0f, 0.22f, h01));
            float belly = sin((h01 * PI));
            float spread_r = (1.0f + ((((lower * 0.34f) + (belly * 0.08f))) * ((0.8f + (tuning.melt * 1.1f)))));
            float r = (sqrt(maxf(0.0f, ((R * R) - (y * y)))) * spread_r);
            float ys = (y * k);
            float base_h = (ys - ground);
            if ((base_h < 0.9f))
            {
                float tb = clampf((base_h / 0.9f), 0.0f, 1.0f);
                ys = (ground + (0.9f * ((((2.0f * tb) * tb) - ((tb * tb) * tb)))));
            }
            float fh = (ys - ground);
            radii[i] = r;
            heights[i] = fh;
            if (r > rest_max_radius) _bellyFraction = fh / rest_full_height;
            rest_max_radius = maxf(rest_max_radius, r);
            for (int s = 0; s < PROFILE_SEGMENTS; s++)
            {
                float a = ((TAU * (float)(s)) / (float)(PROFILE_SEGMENTS));
                _unit_points[i * PROFILE_SEGMENTS + s] = new Vector3((cos(a) * r), fh, (sin(a) * r));
            }
        }
        _rest_radius_table = new float[RADIUS_SAMPLES];
        for (int i = 0; i < RADIUS_SAMPLES; i++)
        {
            float h = ((rest_full_height * (float)(i)) / (float)((RADIUS_SAMPLES - 1)));
            _rest_radius_table[i] = _interp_radius(heights, radii, h);
        }
    }

    public float _interp_radius(float[] heights, float[] radii, float h)
    {
        if ((h <= heights[0]))
        {
            return radii[0];
        }
        for (int i = 1; i < heights.Length; i++)
        {
            if ((h <= heights[i]))
            {
                float t = (((h - heights[(i - 1)])) / maxf(1e-6f, (heights[i] - heights[(i - 1)])));
                return lerpf(radii[(i - 1)], radii[i], t);
            }
        }
        return radii[(radii.Length - 1)];
    }

    public static float _smoothstep(float e0, float e1, float x)
    {
        float t = clampf((((x - e0)) / ((e1 - e0))), 0.0f, 1.0f);
        return ((t * t) * ((3.0f - (2.0f * t))));
    }

    public float rest_radius_at(float rest_height)
    {
        float f = (clampf((rest_height / maxf(1e-6f, rest_full_height)), 0.0f, 1.0f) * (float)((RADIUS_SAMPLES - 1)));
        int i = (int)(f);
        int j = mini((i + 1), (RADIUS_SAMPLES - 1));
        return lerpf(_rest_radius_table[i], _rest_radius_table[j], (f - (float)(i)));
    }

    public float min_squeeze()
    {
        return lerpf(tuning.min_normal_squeeze, tuning.min_liquid_squeeze, liquid);
    }

    public bool resolve(float p_scale, float _p_liquid, float _p_height_ratio, float _p_squeeze, Vector3 p_axis)
    {
        scale = p_scale;
        liquid = 0.0f;
        height_ratio = 1.0f;
        squeeze = min_squeeze();
        if ((p_axis.LengthSquared() > 1e-6f))
        {
            axis = new Vector3(p_axis.X, 0.0f, p_axis.Z).Normalized();
        }
        spread = 1.0f;
        flow_stretch = 1.0f;
        height_boost = 1.0f;
        full_height = (rest_full_height * scale);
        semi_a = (rest_max_radius * scale);
        semi_b = semi_a;
        long key = posture_key_for(scale, liquid, height_ratio, squeeze, axis);
        GDict e = _cache_entry(scale, liquid, height_ratio, squeeze, axis);
        Vector3 dims = VVec3(e["dims"]);
        if (((key == _last_key_int) && (dims == _resolved_dims)))
        {
            return false;
        }
        _last_key_int = key;
        _resolved_points = e["points"].AsVector3Array();
        _resolved_dims = dims;
        shape = _variant(e, 0);
        return true;
    }

    public void _rebuild()
    {
        debug_rebuild_count += 1;
        GDict e = _cache_entry(scale, liquid, height_ratio, squeeze, axis);
        _resolved_points = e["points"].AsVector3Array();
        _resolved_dims = VVec3(e["dims"]);
        shape = _variant(e, 0);
    }

    public Vector3[] resolved_points()
    {
        return _resolved_points;
    }

    public long posture_key()
    {
        return _last_key_int;
    }

    public static long posture_key_for(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 _p_axis)
    {
        long sx = (long)(round((p_scale * 200.0f)));
        long lq = (long)(round((p_liquid * 100.0f)));
        long hr = (long)(round((p_height_ratio * 100.0f)));
        long sq = (long)(round((p_squeeze * 200.0f)));
        return (((((sx << 40)) | ((lq << 32))) | ((hr << 24))) | ((sq << 16)));
    }

    public GDict _cache_entry(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 p_axis)
    {
        long key = posture_key_for(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis);
        Vector3 dims = _envelope_dims(p_scale, p_liquid, p_height_ratio, p_squeeze);
        Vector3 ax = _canonical_axis(p_axis);
        Variant e = DGet(_hull_cache, key);
        if ((e.VariantType != Variant.Type.Nil))
        {
            Vector3 have = VVec3(VDict(e)["dims"]);
            if ((((dims.X <= have.X) && (dims.Y <= have.Y)) && (dims.Z <= have.Z)))
            {
                return VDict(e);
            }
            dims = new Vector3(maxf(have.X, dims.X), maxf(have.Y, dims.Y), maxf(have.Z, dims.Z));
            VDict(e)["dims"] = dims;
            VDict(e)["axis"] = ax;
            VDict(e)["points"] = _bake_dims(dims, ax);
            VDict(e)["raw"] = default(Variant);
            VDict(e)["e2"] = default(Variant);
            VDict(e)["e05"] = default(Variant);
            return VDict(e);
        }
        e = new GDict { { "dims", dims }, { "axis", ax }, { "points", _bake_dims(dims, ax) }, { "raw", default(Variant) }, { "e2", default(Variant) }, { "e05", default(Variant) } };
        _hull_cache[key] = e;
        _hull_order.Add(key);
        while ((_hull_order.Count > HULL_CACHE_MAX))
        {
            _hull_cache.Remove(_hull_order.pop_front());
        }
        return VDict(e);
    }

    public Vector3 _envelope_dims(float p_scale, float p_liquid, float _p_height_ratio, float p_squeeze)
    {
        float sq = clampf(p_squeeze, lerpf(tuning.min_normal_squeeze, tuning.min_liquid_squeeze, p_liquid), 1.0f);
        float r = (p_scale * sq);
        return new Vector3(r, r, (p_scale * sq));
    }

    public Vector3 _canonical_axis(Vector3 p_axis)
    {
        Vector3 ax = new Vector3(p_axis.X, 0.0f, p_axis.Z);
        if ((ax.LengthSquared() < 1e-8f))
        {
            return Vector3.Right;
        }
        return ax.Normalized();
    }

    public Vector3[] _bake_dims(Vector3 dims, Vector3 _axis)
    {
        int n = _unit_points.Length;
        var pts = new Vector3[n];
        float rx = dims.X;
        float ry = dims.Z;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = _unit_points[i];
            pts[i] = new Vector3((p.X * rx), (p.Y * ry), (p.Z * rx));
        }
        return pts;
    }

    public Vector3[] cached_points(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 p_axis)
    {
        return _cache_entry(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis)["points"].AsVector3Array();
    }

    public ConvexPolygonShape3D cached_shape(float p_scale, float p_liquid, float p_height_ratio, float p_squeeze, Vector3 p_axis, int variant = 0)
    {
        return _variant(_cache_entry(p_scale, p_liquid, p_height_ratio, p_squeeze, p_axis), variant);
    }

    public ConvexPolygonShape3D _variant(GDict e, int variant)
    {
        string field = "raw";
        float margin = 0.0f;
        if ((variant == 1))
        {
            field = "e2";
            margin = (tuning.skin * 2.0f);
        }
        else if ((variant == 2))
        {
            field = "e05";
            margin = (tuning.skin * 0.5f);
        }
        if ((e[field].VariantType == Variant.Type.Nil))
        {
            // AsVector3Array returns a managed copy; erosion cannot alter the raw hull.
            Vector3[] pts = e["points"].AsVector3Array();
            if ((margin > 0.0f))
            {
                erode_points(pts, margin);
            }
            e[field] = _shape_from(pts);
        }
        return VObj<ConvexPolygonShape3D>(e[field]);
    }

    public static ConvexPolygonShape3D _shape_from(Vector3[] pts)
    {
        ConvexPolygonShape3D s = new ConvexPolygonShape3D();
        s.SetPoints(pts);
        return s;
    }

    public static Vector3[] erode_points(Vector3[] pts, float margin)
    {
        int n = pts.Length;
        float top = 0.0f;
        for (int i = 0; i < n; i++)
        {
            top = maxf(top, pts[i].Y);
        }
        top = maxf(0.0f, (top - margin));
        for (int i = 0; i < n; i++)
        {
            Vector3 p = pts[i];
            float r = sqrt(((p.X * p.X) + (p.Z * p.Z)));
            float f = (maxf(0.0f, (r - margin)) / maxf(r, 1e-5f));
            pts[i] = new Vector3((p.X * f), minf(p.Y, top), (p.Z * f));
        }
        return pts;
    }

    public Vector3[] baked_points(float p_scale, float p_liquid, float _p_height_ratio, float p_squeeze, Vector3 _p_axis)
    {
        debug_baked_points_count += 1;
        float sq = clampf(p_squeeze, lerpf(tuning.min_normal_squeeze, tuning.min_liquid_squeeze, p_liquid), 1.0f);
        float sa = (p_scale * sq);
        float sv = (p_scale * sq);
        int n = _unit_points.Length;
        var pts = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 p = _unit_points[i];
            pts[i] = new Vector3((p.X * sa), (p.Y * sv), (p.Z * sa));
        }
        return pts;
    }

    public void set_foot(Vector3 world_foot)
    {
        foot = world_foot;
    }

    public Transform3D query_transform()
    {
        return new Transform3D(Basis.Identity, foot);
    }

    // Interactions use the soft silhouette, not the motor's small hard core.
    // Pick the widest shared slice of the sampled rest profile. A frog below the
    // belly or a shelf just touching the crown must not inherit its full width.
    public float contact_radius(float bottom, float top, out float contactY)
    {
        float h = full_height;
        float lo = Mathf.Max(foot.Y, bottom);
        float hi = Mathf.Min(foot.Y + h, top);
        contactY = 0f;
        if (hi <= lo || h <= .0001f) return 0f;
        contactY = Mathf.Clamp(foot.Y + _bellyFraction * h, lo, hi);
        return rest_radius_at((contactY - foot.Y) / h * rest_full_height) * scale * spread;
    }

    private float _bellyFraction = .34f;

    public float horizontal_support(Vector3 _dir)
    {
        return semi_a;
    }

    public float world_radius_at(float world_y, Vector3 _dir)
    {
        if ((world_y >= (foot.Y + full_height)))
        {
            return semi_a;
        }
        float rest_h = (((world_y - foot.Y)) / maxf(1e-6f, (scale * height_ratio)));
        return ((rest_radius_at(rest_h) * scale) * spread);
    }

    public Vector3 mesh_local(Vector3 world_offset)
    {
        float s = maxf(1e-6f, scale);
        float r = maxf(1e-6f, spread);
        return new Vector3((world_offset.X / ((s * r))), (world_offset.Y / s), (world_offset.Z / ((s * r))));
    }

    public Vector3 center()
    {
        return (foot + new Vector3(0, (full_height * 0.5f), 0));
    }

    public float core_sphere_radius()
    {
        float r = (((rest_max_radius * scale) * spread) * min_squeeze());
        return maxf(r, 0.05f);
    }

    public Vector3 core_sphere_center()
    {
        return center();
    }

    public ConvexPolygonShape3D core_shape(int variant = 1)
    {
        return cached_shape(scale, liquid, height_ratio, min_squeeze(), Vector3.Right, variant);
    }
}
