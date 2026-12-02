using System.Collections.Generic;
using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

/// <summary>
/// Pooled 3D water droplet VFX for slime plunge crowns, swim bow sprays, and aerial drips.
/// </summary>
[GlobalClass]
public partial class WaterSplashVFX : MultiMeshInstance3D
{
    public const int MAX_PARTICLES = 96;

    private int _active_count = 0;
    private readonly Vector3[] _pos = new Vector3[MAX_PARTICLES];
    private readonly Vector3[] _vel = new Vector3[MAX_PARTICLES];
    private readonly float[] _age = new float[MAX_PARTICLES];
    private readonly float[] _max_age = new float[MAX_PARTICLES];
    private readonly float[] _size = new float[MAX_PARTICLES];
    private readonly Color[] _tint = new Color[MAX_PARTICLES];
    private readonly RandomNumberGenerator _rng = new();

    private static ArrayMesh _shared_mesh;
    private static ShaderMaterial _shared_mat;

    public WaterSplashVFX()
    {
        Name = "WaterSplashVFX";
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(new Vector3(-4200.0f, -120.0f, -4200.0f), new Vector3(8400.0f, 400.0f, 8400.0f));
        _rng.Seed = 98217;

        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = _get_droplet_mesh(),
            InstanceCount = MAX_PARTICLES,
            VisibleInstanceCount = 0,
        };
        Multimesh = mm;
    }

    public static ArrayMesh _get_droplet_mesh()
    {
        if (_shared_mesh != null)
            return _shared_mesh;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        int lat_segs = 7;
        int lon_segs = 10;
        float rx_bead = 0.086f;
        float ry_bead = 0.098f;
        var rings = new List<Vector3[]>(lat_segs + 1);
        for (int iy = 0; iy <= lat_segs; iy++)
        {
            float v = (float)iy / lat_segs;
            float phi = v * PI;
            float sp_y = -cos(phi) * ry_bead;
            float ring_r = sin(phi) * rx_bead;
            var row = new Vector3[lon_segs + 1];
            for (int ix = 0; ix <= lon_segs; ix++)
            {
                float u = ((float)ix / lon_segs) * TAU;
                row[ix] = new Vector3(cos(u) * ring_r, sp_y, sin(u) * ring_r);
            }
            rings.Add(row);
        }

        void emit_v(Vector3 p)
        {
            var sn = new Vector3(p.X / maxf(rx_bead, 1e-4f), p.Y / maxf(ry_bead, 1e-4f), p.Z / maxf(rx_bead, 1e-4f)).Normalized();
            st.SetNormal(sn);
            st.AddVertex(p);
        }

        void add_tri(Vector3 p0, Vector3 p1, Vector3 p2)
        {
            var tri_n = (p2 - p0).Cross(p1 - p0);
            if (tri_n.LengthSquared() < 1e-10f)
                return;
            var mid = (p0 + p1 + p2) * 0.3333333f;
            if (tri_n.Dot(mid) < 0.0f)
            {
                emit_v(p0); emit_v(p2); emit_v(p1);
            }
            else
            {
                emit_v(p0); emit_v(p1); emit_v(p2);
            }
        }

        for (int iy = 0; iy < lat_segs; iy++)
        {
            for (int ix = 0; ix < lon_segs; ix++)
            {
                var a = rings[iy][ix];
                var b = rings[iy][ix + 1];
                var c = rings[iy + 1][ix + 1];
                var d = rings[iy + 1][ix];
                if (iy > 0)
                    add_tri(a, b, c);
                if (iy < lat_segs - 1)
                    add_tri(a, c, d);
            }
        }

        _shared_mesh = st.Commit();

        if (_shared_mat == null)
        {
            var sh = new Shader
            {
                Code = """
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_lambert_wrap, specular_disabled;

varying vec4 v_col;

void vertex() {
	v_col = COLOR;
}

void fragment() {
	vec3 n = normalize(NORMAL);
	vec3 v = normalize(VIEW);
	float ndv = clamp(dot(n, v), 0.0, 1.0);
	float rim = pow(max(1.0 - ndv, 1e-4), 1.9);
	float edge_soft = smoothstep(0.06, 0.44, ndv);
	vec3 h_vec = normalize(normalize(vec3(0.42, 0.85, 0.36)) + v);
	float glint = pow(max(dot(n, h_vec), 1e-4), 48.0);
	vec3 deep_drop = v_col.rgb * vec3(0.55, 0.86, 1.0);
	vec3 col = mix(deep_drop, vec3(0.96, 0.99, 1.0), clamp(rim * 0.62 + glint * 0.95, 0.0, 1.0));
	ALBEDO = col;
	EMISSION = deep_drop * 0.30 + vec3(0.86, 0.98, 1.0) * (rim * 0.56 + glint * 1.15);
	ROUGHNESS = 0.06;
	SPECULAR = 0.0;
	ALPHA = clamp(v_col.a * edge_soft * (0.72 + rim * 0.40 + glint * 0.35), 0.0, 0.95);
}
"""
            };
            _shared_mat = new ShaderMaterial { Shader = sh };
        }
        _shared_mesh.SurfaceSetMaterial(0, _shared_mat);
        return _shared_mesh;
    }

    private void _spawn(Vector3 p, Vector3 v, float life, float sz, Color col)
    {
        int idx = _active_count;
        if (idx >= MAX_PARTICLES)
        {
            float best_ratio = -1.0f;
            idx = 0;
            for (int i = 0; i < _active_count; i++)
            {
                float r = _age[i] / maxf(_max_age[i], 0.01f);
                if (r > best_ratio)
                {
                    best_ratio = r;
                    idx = i;
                }
            }
        }
        else
        {
            _active_count += 1;
        }
        _pos[idx] = p;
        _vel[idx] = v;
        _age[idx] = 0.0f;
        _max_age[idx] = maxf(life, 0.12f);
        _size[idx] = sz;
        _tint[idx] = col;
    }

    public void emit_plunge(Vector3 center, float radius, float water_y, float impact_speed = 4.5f, bool is_cave = true)
    {
        int count = clampi(roundi(22.0f + impact_speed * 1.8f), 22, 34);
        float energy = clampf(impact_speed / 5.0f, 0.78f, 1.90f);
        var base_col = is_cave ? new Color(0.48f, 0.92f, 1.0f, 0.94f) : new Color(0.68f, 0.95f, 1.0f, 0.96f);
        for (int i = 0; i < count; i++)
        {
            float ang = ((float)i / count) * TAU + _rng.RandfRange(-0.14f, 0.14f);
            float ring_r = radius * _rng.RandfRange(0.55f, 1.02f);
            var dir_xz = new Vector3(cos(ang), 0.0f, sin(ang));
            var sp = center + dir_xz * ring_r;
            sp.Y = water_y + _rng.RandfRange(0.04f, 0.18f);
            bool is_mist = (i % 3 == 2);
            float v_out = (is_mist ? _rng.RandfRange(0.95f, 2.2f) : _rng.RandfRange(1.6f, 3.8f)) * energy;
            float v_up = (is_mist ? _rng.RandfRange(4.4f, 7.0f) : _rng.RandfRange(3.6f, 6.0f)) * energy;
            var vel = dir_xz * v_out + new Vector3(0.0f, v_up, 0.0f);
            float life = _rng.RandfRange(0.55f, 0.96f);
            float sz = is_mist ? _rng.RandfRange(0.48f, 0.78f) : _rng.RandfRange(0.64f, 1.06f);
            var col = base_col.Lerp(new Color(0.95f, 0.99f, 1.0f, 0.96f), _rng.RandfRange(0.25f, 0.78f));
            _spawn(sp, vel, life, sz, col);
        }
    }

    public void emit_swim_spray(Vector3 pos, Vector3 vel_xz, float radius, float water_y, bool is_cave = true)
    {
        float spd = new Vector2(vel_xz.X, vel_xz.Z).Length();
        if (spd < 1.0f)
            return;
        var fwd = new Vector3(vel_xz.X, 0.0f, vel_xz.Z).Normalized();
        var right = new Vector3(-fwd.Z, 0.0f, fwd.X);
        int count = spd > 3.5f ? 5 : 3;
        var base_col = is_cave ? new Color(0.56f, 0.95f, 1.0f, 0.94f) : new Color(0.76f, 0.98f, 1.0f, 0.96f);
        for (int _k = 0; _k < count; _k++)
        {
            float side = _rng.Randf() < 0.5f ? -1.0f : 1.0f;
            var bow_off = fwd * (radius * _rng.RandfRange(0.45f, 0.96f)) + right * (side * radius * _rng.RandfRange(0.32f, 0.88f));
            var sp = new Vector3(pos.X + bow_off.X, water_y + 0.06f, pos.Z + bow_off.Z);
            var pvel = right * (side * _rng.RandfRange(1.1f, 2.4f)) - fwd * _rng.RandfRange(0.2f, 1.0f) + new Vector3(0.0f, _rng.RandfRange(1.8f, 3.2f) * clampf(spd * 0.25f, 0.72f, 1.35f), 0.0f);
            _spawn(sp, pvel, _rng.RandfRange(0.38f, 0.65f), _rng.RandfRange(0.44f, 0.80f), base_col);
        }
    }

    public void emit_wet_drip(Vector3 pos, float radius, float wetness)
    {
        if (wetness < 0.2f)
            return;
        float ang = _rng.Randf() * TAU;
        float rr = radius * _rng.RandfRange(0.35f, 0.82f);
        var sp = pos + new Vector3(cos(ang) * rr, _rng.RandfRange(-0.15f, 0.45f) * radius, sin(ang) * rr);
        var pvel = new Vector3(cos(ang) * 0.35f, _rng.RandfRange(-0.6f, 0.35f), sin(ang) * 0.35f);
        _spawn(sp, pvel, _rng.RandfRange(0.25f, 0.45f), _rng.RandfRange(0.45f, 0.75f), new Color(0.68f, 0.94f, 1.0f, wetness * 0.82f));
    }

    public void step(float dt, float active_water_y)
    {
        if (Multimesh == null)
            return;
        if (_active_count <= 0)
        {
            if (Multimesh.VisibleInstanceCount != 0)
                Multimesh.VisibleInstanceCount = 0;
            return;
        }

        int i = 0;
        var grav = new Vector3(0.0f, -14.5f, 0.0f);
        while (i < _active_count)
        {
            float a = _age[i] + dt;
            float ma = _max_age[i];
            var v = _vel[i] + grav * dt;
            v *= clampf(1.0f - dt * 0.85f, 0.0f, 1.0f);
            var p = _pos[i] + v * dt;

            if (a >= ma || (active_water_y > -9000.0f && v.Y < 0.0f && p.Y < active_water_y - 0.14f))
            {
                int last = _active_count - 1;
                if (i != last)
                {
                    _pos[i] = _pos[last];
                    _vel[i] = _vel[last];
                    _age[i] = _age[last];
                    _max_age[i] = _max_age[last];
                    _size[i] = _size[last];
                    _tint[i] = _tint[last];
                }
                _active_count = last;
                continue;
            }

            _age[i] = a;
            _vel[i] = v;
            _pos[i] = p;

            float t = clampf(a / ma, 0.0f, 1.0f);
            float spd = v.Length();
            var up_d = spd > 0.08f ? v / spd : Vector3.Up;
            var refV = absf(up_d.Dot(Vector3.Forward)) < 0.9f ? Vector3.Forward : Vector3.Right;
            var rx = up_d.Cross(refV).Normalized();
            var rz = rx.Cross(up_d).Normalized();
            float sz = _size[i] * lerpf(1.0f, 0.48f, t * t);
            float stretch = sz * clampf(0.95f + spd * 0.055f, 0.95f, 1.38f);
            var b = new Basis(rx * sz, up_d * stretch, rz * sz);
            Multimesh.SetInstanceTransform(i, new Transform3D(b, p));

            var col = _tint[i];
            float fade = clampf(t / 0.10f, 0.0f, 1.0f) * (1.0f - smoothstep(0.45f, 1.0f, t));
            col.A *= fade;
            Multimesh.SetInstanceColor(i, col);
            i += 1;
        }

        Multimesh.VisibleInstanceCount = _active_count;
    }
}
