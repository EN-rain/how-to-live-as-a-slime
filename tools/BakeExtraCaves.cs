using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class BakeExtraCaves : SceneTree
{
    public const string OUT_DIR = "res://assets/dungeon";
    public Variant _terrain = default(Variant);
    public FastNoiseLite _n_macro;
    public FastNoiseLite _n_ridge;
    public FastNoiseLite _n_karst;
    public FastNoiseLite _n_warp;
    public float[] _th_grid = Array.Empty<float>();
    public int _th_gx = 0;
    public int _th_gz = 0;
    public float _th_x0 = 0.0f;
    public float _th_z0 = 0.0f;
    public float _th_voxel = 1.0f;

    public void _build_th_grid(float x0, float z0, int gx, int gz, float voxel, Vector2 world_off = default)
    {
        _th_x0 = x0;
        _th_z0 = z0;
        _th_gx = gx;
        _th_gz = gz;
        _th_voxel = voxel;
        ResizeArray(ref _th_grid, (gx * gz));
        for (int iz = 0; iz < gz; iz++)
        {
            float z = ((z0 + ((float)(iz) * voxel)) + world_off.Y);
            int row = (iz * gx);
            for (int ix = 0; ix < gx; ix++)
            {
                float x = ((x0 + ((float)(ix) * voxel)) + world_off.X);
                _th_grid[(row + ix)] = VFloat(CallMethod(_terrain.AsGodotObject(), "sample_height", x, z));
            }
        }
    }

    public float _lookup_th(float x, float z)
    {
        float fx = clampf((((x - _th_x0)) / _th_voxel), 0.0f, (float)((_th_gx - 2)));
        float fz = clampf((((z - _th_z0)) / _th_voxel), 0.0f, (float)((_th_gz - 2)));
        int ix = (int)(fx);
        int iz = (int)(fz);
        float tx = (fx - (float)(ix));
        float tz = (fz - (float)(iz));
        int r0 = ((iz * _th_gx) + ix);
        int r1 = (r0 + _th_gx);
        return lerpf(lerpf(_th_grid[r0], _th_grid[(r0 + 1)], tx), lerpf(_th_grid[r1], _th_grid[(r1 + 1)], tx), tz);
    }

    public override void _Initialize()
    {
        ulong t0 = Time.GetTicksMsec();
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(OUT_DIR));
        _terrain = new TerrainScene();
        _setup_noise();
        print("=== Baking Extra Organic Caves (SurfaceNets) ===");
        string only_arg = "";
        foreach (string ua in OS.GetCmdlineUserArgs())
        {
            if (ua.StartsWith("--only="))
            {
                only_arg = ua.Substring(7).ToLower();
            }
        }
        bool ok = true;
        if ((string.IsNullOrEmpty(only_arg) || (only_arg == "skel")))
        {
            ok = (ok && _bake_skeleton_cave());
        }
        if ((string.IsNullOrEmpty(only_arg) || (only_arg == "rat")))
        {
            ok = (ok && _bake_rat_warren());
        }
        if ((string.IsNullOrEmpty(only_arg) || (only_arg == "wolf")))
        {
            ok = (ok && _bake_wolf_den());
        }
        if ((_terrain.VariantType != Variant.Type.Nil))
        {
            CallMethod(_terrain.AsGodotObject(), "free");
            _terrain = default(Variant);
        }
        float dt = ((float)((Time.GetTicksMsec() - t0)) / 1000.0f);
        print(FormatArgs("=== Extra Caves Bake Complete in %.2f s (ok=%s) ===", dt, str(ok)));
        Quit((ok ? 0 : 1));
    }

    public void _setup_noise()
    {
        _n_macro = new FastNoiseLite();
        _n_macro.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        _n_macro.Seed = 4103;
        _n_macro.Frequency = 0.048f;
        _n_macro.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        _n_macro.FractalOctaves = 3;
        _n_ridge = new FastNoiseLite();
        _n_ridge.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        _n_ridge.Seed = 5309;
        _n_ridge.Frequency = 0.115f;
        _n_ridge.FractalType = FastNoiseLite.FractalTypeEnum.Ridged;
        _n_ridge.FractalOctaves = 2;
        _n_karst = new FastNoiseLite();
        _n_karst.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        _n_karst.Seed = 6733;
        _n_karst.Frequency = 0.19f;
        _n_karst.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        _n_karst.FractalOctaves = 3;
        _n_warp = new FastNoiseLite();
        _n_warp.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        _n_warp.Seed = 8191;
        _n_warp.Frequency = 0.065f;
        _n_warp.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        _n_warp.FractalOctaves = 2;
    }

    public static float _smin(float a, float b, float k)
    {
        float h = clampf((0.5f + ((0.5f * ((b - a))) / maxf(k, 0.001f))), 0.0f, 1.0f);
        return (lerpf(b, a, h) - ((k * h) * ((1.0f - h))));
    }

    public static float _smax(float a, float b, float k)
    {
        return -_smin(-a, -b, k);
    }

    public static float _sd_box(Vector3 p, Vector3 b)
    {
        Vector3 q = (new Vector3(absf(p.X), absf(p.Y), absf(p.Z)) - b);
        float outside = new Vector3(maxf(q.X, 0.0f), maxf(q.Y, 0.0f), maxf(q.Z, 0.0f)).Length();
        float inside = minf(maxf(q.X, maxf(q.Y, q.Z)), 0.0f);
        return (outside + inside);
    }

    public static float _sd_vault_chamber(Vector3 p, Vector2 center_xz, Vector2 half_xz, float floor_y, float ceil_y, float arch_roundness = 0.42f)
    {
        float dx = (absf((p.X - center_xz.X)) / maxf(half_xz.X, 0.1f));
        float dz = (absf((p.Z - center_xz.Y)) / maxf(half_xz.Y, 0.1f));
        float r_plan = lerpf(sqrt(((dx * dx) + (dz * dz))), maxf(dx, dz), 0.34f);
        float min_r = minf(half_xz.X, half_xz.Y);
        float d_wall = (((r_plan - 1.0f)) * min_r);
        float r_clamped = clampf(r_plan, 0.0f, 1.25f);
        float arch_drop = ((((r_clamped * r_clamped)) * ((ceil_y - floor_y))) * arch_roundness);
        float local_ceil = (ceil_y - arch_drop);
        float d_floor = (floor_y - p.Y);
        float d_ceil = (p.Y - local_ceil);
        return _smax(_smax(d_wall, d_floor, 0.9f), d_ceil, 1.35f);
    }

    public static float _sd_capsule_segment(Vector3 p, Vector3 a, Vector3 b, float r)
    {
        Vector3 pa = (p - a);
        Vector3 ba = (b - a);
        float h = clampf((pa.Dot(ba) / maxf(ba.LengthSquared(), 1e-5f)), 0.0f, 1.0f);
        return (((pa - (ba * h))).Length() - r);
    }

    public float _skel_eval_void(float x, float y, float z)
    {
        Vector3 wp = new Vector3(x, y, z);
        float wx = (_n_warp.GetNoise3D(x, (y * 1.15f), z) * 1.35f);
        float wy = (_n_macro.GetNoise3D((x * 1.1f), y, (z * 1.1f)) * 0.85f);
        float wz = (_n_warp.GetNoise3D((x + 31.0f), (y * 1.1f), (z - 19.0f)) * 1.35f);
        Vector3 p = new Vector3((x + wx), y, (z + wz));
        float tz_ent = clampf((((326.0f - z)) / 28.0f), 0.0f, 1.0f);
        float floor_ent = lerpf(WorldLandmarks.SKEL_FORECOURT_Y, WorldLandmarks.SKEL_UPPER_Y, tz_ent);
        float ent_half_x = lerpf(6.15f, 7.2f, smoothstep(318.0f, 298.0f, z));
        float sky_t = smoothstep(302.5f, 306.5f, z);
        float ent_ceil = lerpf((floor_ent + 9.4f), 32.0f, sky_t);
        float d_ent = _sd_vault_chamber(new Vector3((x + (wx * 0.28f)), y, z), new Vector2(-820.0f, 312.5f), new Vector2(ent_half_x, 15.8f), floor_ent, ent_ceil, lerpf(0.35f, 0.04f, sky_t));
        float d_atrium = _sd_vault_chamber(p, new Vector2(-820.0f, 282.5f), new Vector2(19.5f, 16.5f), WorldLandmarks.SKEL_UPPER_Y, (18.8f + (wy * 0.6f)), 0.36f);
        float d = _smin(d_ent, d_atrium, 2.0f);
        float d_squeeze_corr = _sd_vault_chamber(new Vector3(x, y, (z + (wz * 0.35f))), new Vector2(-854.0f, 263.5f), new Vector2(18.5f, 3.5f), WorldLandmarks.SKEL_UPPER_Y, 13.8f, 0.32f);
        d = _smin(d, d_squeeze_corr, 1.3f);
        float d_cistern_dom = _sd_vault_chamber(p, new Vector2(-860.5f, 263.5f), new Vector2(13.5f, 16.5f), WorldLandmarks.SKEL_UPPER_Y, (16.2f + (wy * 0.5f)), 0.38f);
        d = _smin(d, d_cistern_dom, 1.8f);
        float d_pool_n = _sd_vault_chamber(new Vector3((x + (wx * 0.4f)), y, z), new Vector2(-860.0f, 253.5f), new Vector2(11.5f, 5.2f), 5.8f, 15.2f, 0.35f);
        float d_pool_s = _sd_vault_chamber(new Vector3((x + (wx * 0.4f)), y, z), new Vector2(-860.0f, 274.5f), new Vector2(11.5f, 6.2f), 5.8f, 15.2f, 0.35f);
        d = _smin(d, d_pool_n, 1.1f);
        d = _smin(d, d_pool_s, 1.1f);
        float d_east_corr = _sd_vault_chamber(new Vector3(x, y, (z + (wz * 0.4f))), new Vector2(-799.5f, 272.0f), new Vector2(8.0f, 4.8f), WorldLandmarks.SKEL_UPPER_Y, 15.2f, 0.36f);
        float d_ossuary = _sd_vault_chamber(p, new Vector2(-786.5f, 270.0f), new Vector2(14.5f, 16.5f), WorldLandmarks.SKEL_UPPER_Y, (17.0f + (wy * 0.5f)), 0.36f);
        float d_east_trench = _sd_vault_chamber(new Vector3((x + (wx * 0.3f)), y, z), new Vector2(-775.5f, 270.0f), new Vector2(3.6f, 11.0f), 6.7f, 14.5f, 0.3f);
        d = _smin(d, d_east_corr, 1.4f);
        d = _smin(d, d_ossuary, 1.8f);
        d = _smin(d, d_east_trench, 0.9f);
        float tz_st = clampf((((268.0f - z)) / 16.0f), 0.0f, 1.0f);
        float floor_st = lerpf(WorldLandmarks.SKEL_UPPER_Y, WorldLandmarks.SKEL_SANCTUM_Y, tz_st);
        float d_stair = _sd_vault_chamber(new Vector3((x + (wx * 0.4f)), y, z), new Vector2(-820.0f, 260.0f), new Vector2(7.0f, 10.0f), floor_st, (floor_st + 10.8f), 0.32f);
        d = _smin(d, d_stair, 1.6f);
        float d_sanctum = _sd_vault_chamber(p, new Vector2(-820.0f, 229.5f), new Vector2(24.5f, 21.0f), WorldLandmarks.SKEL_SANCTUM_Y, (20.4f + (wy * 0.7f)), 0.42f);
        float d_apse = _sd_vault_chamber(p, new Vector2(-820.0f, 214.0f), new Vector2(12.0f, 7.5f), WorldLandmarks.SKEL_SANCTUM_Y, 16.8f, 0.45f);
        float d_moat_w = _sd_vault_chamber(new Vector3(x, y, z), new Vector2(-841.5f, 229.5f), new Vector2(3.6f, 15.5f), 2.2f, 14.8f, 0.3f);
        float d_moat_e = _sd_vault_chamber(new Vector3(x, y, z), new Vector2(-798.5f, 229.5f), new Vector2(3.6f, 15.5f), 2.2f, 14.8f, 0.3f);
        d = _smin(d, d_sanctum, 2.2f);
        d = _smin(d, d_apse, 1.6f);
        d = _smin(d, d_moat_w, 1.0f);
        d = _smin(d, d_moat_e, 1.0f);
        float above_floor = (((smoothstep(0.65f, 2.2f, absf((y - WorldLandmarks.SKEL_UPPER_Y))) * smoothstep(0.65f, 2.2f, absf((y - WorldLandmarks.SKEL_SANCTUM_Y)))) * smoothstep(0.55f, 1.9f, absf((y - floor_ent)))) * smoothstep(0.55f, 1.9f, absf((y - floor_st))));
        float k_detail = (((_n_karst.GetNoise3D(wp.X, (wp.Y * 1.35f), wp.Z) * 0.65f) + (_n_ridge.GetNoise3D((wp.X * 0.9f), (wp.Y * 0.75f), (wp.Z * 0.9f)) * 0.50f)));
        float strata = (sin(((y * 1.15f) + (_n_macro.GetNoise3D(x, 0.0f, z) * 2.5f))) * 0.32f);
        d += ((((k_detail * 0.85f) + strata)) * above_floor);
        return d;
    }

    public float _skel_eval_patch_t(float x, float z)
    {
        return new Vector2((((x + 820.0f)) / 14.0f), (((z - 315.5f)) / 16.5f)).Length();
    }

    public float _skel_eval_field(float x, float y, float z)
    {
        float th = _lookup_th(x, z);
        float pt = _skel_eval_patch_t(x, z);
        float surf_h = ((th - 0.55f) - (smoothstep(0.60f, 0.96f, pt) * 1.65f));
        float d_rock = (surf_h - y);
        float d_void = _skel_eval_void(x, y, z);
        float sub_mask = clampf((((306.5f - z)) / 4.0f), 0.0f, 1.0f);
        if ((sub_mask > 0.001f))
        {
            float roof_y = (th - 2.6f);
            d_void = lerpf(d_void, _smax(d_void, (y - roof_y), 1.4f), sub_mask);
        }
        return _smin(d_rock, d_void, 1.0f);
    }

    public bool _bake_skeleton_cave()
    {
        GDict cfg = new GDict { { "name", "skel_cave" }, { "x_min", -880.0f }, { "x_max", -764.0f }, { "y_min", 0.5f }, { "y_max", 29.0f }, { "z_min", 204.0f }, { "z_max", 335.0f }, { "voxel", 0.78f }, { "cutout_min", WorldLandmarks.SKEL_CUTOUT_MIN }, { "cutout_max", WorldLandmarks.SKEL_CUTOUT_MAX }, { "sky_open_dir", new Vector3(0.0f, 0.62f, 0.78f).Normalized() }, { "mouth_xz", new Vector2(-820.0f, 305.0f) }, { "pool_ys", new GArray { 7.65f, 3.65f } }, { "walk_ys", new GArray { 8.0f, 4.0f } } };
        return _bake_region(cfg, new Callable(this, "_skel_eval_field"), new Callable(this, "_skel_eval_void"), new Callable(this, "_skel_eval_patch_t"));
    }

    public static float _sd_organic_cavern(Vector3 p, Vector2 center_xz, float rx, float rz, float angle_rad, float floor_y, float ceil_y, float arch_roundness = 0.48f)
    {
        float c = cos(angle_rad);
        float s = sin(angle_rad);
        float lx = (p.X - center_xz.X);
        float lz = (p.Z - center_xz.Y);
        float ux = ((((lx * c) - (lz * s))) / maxf(rx, 0.2f));
        float uz = ((((lx * s) + (lz * c))) / maxf(rz, 0.2f));
        float r_plan = sqrt(((ux * ux) + (uz * uz)));
        float lobe = ((0.06f * sin(((atan2(uz, ux) * 3.0f) + (angle_rad * 2.0f)))) + (0.04f * cos((atan2(uz, ux) * 5.0f))));
        r_plan -= lobe;
        float min_r = minf(rx, rz);
        float d_wall = (((r_plan - 1.0f)) * min_r);
        float r_clamped = clampf(r_plan, 0.0f, 1.25f);
        float arch_drop = ((((r_clamped * r_clamped)) * ((ceil_y - floor_y))) * arch_roundness);
        float local_ceil = (ceil_y - arch_drop);
        float d_floor = (floor_y - p.Y);
        float d_ceil = (p.Y - local_ceil);
        return _smax(_smax(d_wall, d_floor, 1.05f), d_ceil, 1.45f);
    }

    public static float _sd_curved_tunnel(Vector3 p, GArray pts, float half_w, float head_h)
    {
        float best = 1e6f;
        for (int i = 0; i < (pts.Count - 1); i++)
        {
            Vector3 a = VVec3(pts[i]);
            Vector3 b = VVec3(pts[(i + 1)]);
            Vector3 ab = (b - a);
            Vector2 ab_xz = new Vector2(ab.X, ab.Z);
            float len2 = maxf(ab_xz.LengthSquared(), 1e-4f);
            Vector2 ap_xz = new Vector2((p.X - a.X), (p.Z - a.Z));
            float t = clampf((ap_xz.Dot(ab_xz) / len2), 0.0f, 1.0f);
            Vector3 c_pt = a.Lerp(b, t);
            float r_xz = (new Vector2((p.X - c_pt.X), (p.Z - c_pt.Z)).Length() / maxf(half_w, 0.3f));
            float d_w = (((r_xz - 1.0f)) * half_w);
            float arch_h = (head_h * maxf(0.18f, (1.0f - ((r_xz * r_xz) * 0.58f))));
            float d_v = _smax((c_pt.Y - p.Y), (p.Y - ((c_pt.Y + arch_h))), 1.1f);
            best = minf(best, _smax(d_w, d_v, 0.95f));
        }
        return best;
    }

    public float _rat_eval_void(float x, float y, float z)
    {
        float wx = (_n_warp.GetNoise3D((x * 1.15f), (y * 1.05f), (z * 1.15f)) * 1.45f);
        float wy = (_n_macro.GetNoise3D((x * 1.15f), y, (z * 1.15f)) * 0.90f);
        float wz = (_n_warp.GetNoise3D(((x * 1.15f) - 17.0f), y, ((z * 1.15f) + 23.0f)) * 1.45f);
        Vector3 p = new Vector3((x + wx), y, (z + wz));
        float d_ent = _sd_curved_tunnel(new Vector3((x + (wx * 0.45f)), y, z), new GArray { new Vector3(-240.0f, 22.0f, 281.0f), new Vector3(-239.8f, 22.0f, 278.0f), new Vector3(-239.4f, 19.38f, 271.0f), new Vector3(-234.2f, 15.81f, 261.5f), new Vector3(-235.5f, 14.5f, 258.0f), new Vector3(-236.5f, 14.5f, 253.0f) }, 6.0f, 8.2f);
        float d_flare = _sd_organic_cavern(new Vector3((x + (wx * 0.4f)), y, z), new Vector2(-240.0f, 278.5f), 6.8f, 5.4f, 0.12f, 21.95f, 29.5f, 0.38f);
        float d = _smin(d_ent, d_flare, 1.6f);
        float d_hub = _sd_organic_cavern(p, new Vector2(-239.5f, 244.0f), 20.5f, 16.5f, -0.32f, 14.50f, (27.0f + (wy * 0.55f)), 0.44f);
        d = _smin(d, d_hub, 2.2f);
        float d_ne_alcove = _sd_organic_cavern(p, new Vector2(-228.5f, 234.0f), 6.8f, 5.6f, -0.45f, 17.40f, 27.0f, 0.42f);
        d = _smin(d, d_ne_alcove, 1.4f);
        float d_cove_sw = _sd_organic_cavern(new Vector3((x + (wx * 0.35f)), y, (z + (wz * 0.35f))), new Vector2(-250.8f, 246.5f), 5.8f, 6.2f, 0.48f, 12.15f, 25.2f, 0.42f);
        float d_cove_se = _sd_organic_cavern(new Vector3((x + (wx * 0.35f)), y, (z + (wz * 0.35f))), new Vector2(-231.5f, 247.2f), 4.6f, 4.8f, 0.62f, 12.15f, 25.2f, 0.42f);
        d = _smin(d, d_cove_sw, 1.1f);
        d = _smin(d, d_cove_se, 1.1f);
        float d_sky_shaft = _sd_organic_cavern(new Vector3(x, y, z), new Vector2(-240.0f, 244.5f), 3.8f, 3.5f, 0.2f, 18.0f, 27.8f, 0.28f);
        d = _smin(d, d_sky_shaft, 1.2f);
        float d_w_corr = _sd_curved_tunnel(new Vector3(x, y, (z + (wz * 0.45f))), new GArray { new Vector3(-248.5f, 14.5f, 244.5f), new Vector3(-257.5f, 14.5f, 238.2f), new Vector3(-266.5f, 14.5f, 245.2f), new Vector3(-275.0f, 14.5f, 242.5f) }, 5.2f, 8.2f);
        float d_w_grotto = _sd_organic_cavern(p, new Vector2(-276.0f, 243.0f), 15.8f, 17.4f, 0.42f, 14.50f, (26.8f + (wy * 0.50f)), 0.44f);
        float d_w_spout = _sd_organic_cavern(p, new Vector2(-287.2f, 243.5f), 4.8f, 5.4f, 0.1f, 16.0f, 25.8f, 0.38f);
        float d_w_lagoon_n = _sd_organic_cavern(new Vector3((x + (wx * 0.3f)), y, (z + (wz * 0.3f))), new Vector2(-280.5f, 234.5f), 10.2f, 6.4f, -0.35f, 12.05f, 24.8f, 0.40f);
        float d_w_lagoon_s = _sd_organic_cavern(new Vector3((x + (wx * 0.3f)), y, (z + (wz * 0.3f))), new Vector2(-275.0f, 252.8f), 11.2f, 6.2f, 0.28f, 12.05f, 24.8f, 0.40f);
        float d_nw_loop = _sd_curved_tunnel(new Vector3(x, y, (z + (wz * 0.4f))), new GArray { new Vector3(-268.5f, 14.5f, 234.0f), new Vector3(-261.0f, 13.65f, 226.5f), new Vector3(-252.0f, 13.03f, 222.5f) }, 4.8f, 7.6f);
        d = _smin(d, d_w_corr, 1.6f);
        d = _smin(d, d_w_grotto, 1.9f);
        d = _smin(d, d_w_spout, 1.2f);
        d = _smin(d, d_w_lagoon_n, 1.2f);
        d = _smin(d, d_w_lagoon_s, 1.2f);
        d = _smin(d, d_nw_loop, 1.4f);
        float d_e_corr = _sd_curved_tunnel(new Vector3(x, y, (z + (wz * 0.45f))), new GArray { new Vector3(-231.0f, 14.5f, 241.5f), new Vector3(-221.0f, 14.8f, 247.8f), new Vector3(-211.0f, 15.0f, 239.8f), new Vector3(-203.0f, 14.5f, 242.0f) }, 5.5f, 8.4f);
        float d_e_nest = _sd_organic_cavern(p, new Vector2(-202.5f, 242.0f), 17.2f, 18.6f, -0.38f, 14.50f, (27.0f + (wy * 0.50f)), 0.44f);
        float d_e_shelf = _sd_organic_cavern(p, new Vector2(-194.2f, 241.5f), 7.0f, 10.0f, -0.25f, 16.0f, 26.8f, 0.40f);
        float d_e_loop = _sd_curved_tunnel(new Vector3(x, y, (z + (wz * 0.4f))), new GArray { new Vector3(-204.5f, 14.34f, 231.0f), new Vector3(-209.5f, 12.64f, 220.0f), new Vector3(-218.0f, 11.32f, 211.5f), new Vector3(-228.5f, 11.01f, 209.5f) }, 5.5f, 8.4f);
        d = _smin(d, d_e_corr, 1.6f);
        d = _smin(d, d_e_nest, 1.9f);
        d = _smin(d, d_e_shelf, 1.4f);
        d = _smin(d, d_e_loop, 1.6f);
        float ts_n = clampf((((232.0f - z)) / 29.0f), 0.0f, 1.0f);
        float floor_ns = lerpf(WorldLandmarks.RAT_VAULT_Y, WorldLandmarks.RAT_SANCTUM_Y, ts_n);
        float d_nw_burrow = _sd_curved_tunnel(new Vector3((x + (wx * 0.4f)), y, z), new GArray { new Vector3(-245.0f, 14.5f, 234.5f), new Vector3(-246.5f, 14.5f, 232.0f), new Vector3(-252.0f, 13.18f, 223.5f), new Vector3(-249.0f, 11.47f, 212.5f), new Vector3(-243.0f, 10.0f, 203.0f), new Vector3(-242.5f, 10.0f, 201.5f) }, 5.8f, 9.0f);
        float d_ne_burrow = _sd_curved_tunnel(new Vector3((x + (wx * 0.4f)), y, z), new GArray { new Vector3(-233.5f, 14.5f, 233.5f), new Vector3(-231.5f, 14.5f, 232.0f), new Vector3(-225.5f, 12.95f, 222.0f), new Vector3(-228.5f, 11.24f, 211.0f), new Vector3(-235.0f, 10.0f, 203.0f), new Vector3(-235.5f, 10.0f, 201.0f) }, 6.0f, 9.4f);
        float plateau_w = (((1.0f - smoothstep(7.5f, 11.5f, absf((x + 240.0f))))) * smoothstep(190.0f, 185.0f, z));
        float floor_cathedral = (10.0f + (1.45f * plateau_w));
        float d_ncath = _sd_organic_cavern(p, new Vector2(-239.0f, 194.0f), 25.0f, 18.2f, 0.34f, floor_cathedral, (26.6f + (wy * 0.55f)), 0.48f);
        float d_nmoat_w = _sd_organic_cavern(new Vector3((x + (wx * 0.28f)), y, (z + (wz * 0.28f))), new Vector2(-257.5f, 193.5f), 5.8f, 13.2f, 0.22f, 8.25f, 24.0f, 0.40f);
        d = _smin(d, d_nw_burrow, 1.8f);
        d = _smin(d, d_ne_burrow, 1.8f);
        d = _smin(d, d_ncath, 2.4f);
        d = _smin(d, d_nmoat_w, 1.1f);
        float above_floor = ((((smoothstep(0.55f, 1.9f, absf((y - 14.50f))) * smoothstep(0.55f, 1.9f, absf((y - floor_cathedral)))) * smoothstep(0.55f, 1.8f, absf((y - 16.0f)))) * smoothstep(0.55f, 1.8f, absf((y - 12.10f)))) * smoothstep(0.50f, 1.7f, absf((y - floor_ns))));
        float k_detail = ((_n_karst.GetNoise3D((x * 1.15f), (y * 1.35f), (z * 1.15f)) * 0.78f) + (_n_ridge.GetNoise3D(x, (y * 0.85f), z) * 0.56f));
        float strata = (sin(((y * 1.25f) + (_n_macro.GetNoise3D(x, 0.0f, z) * 2.4f))) * 0.34f);
        d += ((((k_detail * 0.92f) + strata)) * above_floor);
        return d;
    }

    public float _rat_eval_patch_t(float x, float z)
    {
        return new Vector2((((x + 240.0f)) / 14.5f), (((z - 275.5f)) / 10.5f)).Length();
    }

    public float _rat_eval_field(float x, float y, float z)
    {
        float th = _lookup_th(x, z);
        float surf_h = th;
        float d_rock = (surf_h - y);
        float d_void = _rat_eval_void(x, y, z);
        float sub_mask = clampf((((271.5f - z)) / 5.0f), 0.0f, 1.0f);
        if ((sub_mask > 0.001f))
        {
            float roof_y = (th - 4.2f);
            d_void = lerpf(d_void, _smax(d_void, (y - roof_y), 1.2f), sub_mask);
        }
        return _smin(d_rock, d_void, 0.95f);
    }

    public bool _bake_rat_warren()
    {
        GDict cfg = new GDict { { "name", "rat_warren" }, { "x_min", -298.0f }, { "x_max", -182.0f }, { "y_min", 6.5f }, { "y_max", 37.0f }, { "z_min", 172.0f }, { "z_max", 286.0f }, { "voxel", 0.62f }, { "world_offset", WorldLandmarks.RAT_WARREN_OFFSET }, { "cutout_min", new Vector2(-243.8f, 269.5f) }, { "cutout_max", new Vector2(-236.2f, 279.0f) }, { "sky_open_dir", new Vector3(0.0f, 0.50f, 0.86f).Normalized() }, { "mouth_xz", new Vector2(-240.0f, 279.0f) }, { "pool_ys", new GArray { 13.05f, 9.2f } }, { "walk_ys", new GArray { 14.5f, 10.0f } } };
        return _bake_region(cfg, new Callable(this, "_rat_eval_field"), new Callable(this, "_rat_eval_void"), new Callable(this, "_rat_eval_patch_t"));
    }

    public float _wolf_eval_void(float lx, float ly, float lz)
    {
        float wx = (_n_warp.GetNoise3D((lx + 290.0f), ly, (lz - 240.0f)) * 0.95f);
        float wy = (_n_macro.GetNoise3D((lx + 290.0f), (ly * 1.2f), (lz - 240.0f)) * 0.65f);
        float wz = (_n_warp.GetNoise3D((lx + 271.0f), ly, (lz - 213.0f)) * 0.95f);
        Vector3 p = new Vector3((lx + wx), ly, (lz + wz));
        float d_recess = _sd_vault_chamber(p, new Vector2(0.0f, -7.8f), new Vector2(5.8f, 5.2f), -0.45f, (4.75f + (wy * 0.55f)), 0.40f);
        float d_mouth = _sd_vault_chamber(new Vector3((lx + (wx * 0.5f)), ly, lz), new Vector2(0.0f, -3.0f), new Vector2(6.2f, 3.8f), -0.45f, 5.25f, 0.36f);
        float d = _smin(d_recess, d_mouth, 1.4f);
        float above_floor = smoothstep(0.35f, 1.2f, ly);
        d += ((((_n_karst.GetNoise3D((lx * 1.2f), (ly * 1.3f), (lz * 1.2f)) * 0.45f) + (_n_ridge.GetNoise3D(lx, ly, lz) * 0.42f))) * above_floor);
        return d;
    }

    public float _wolf_eval_field(float lx, float ly, float lz)
    {
        float rx = (lx / 12.2f);
        float rz = (((lz + 9.8f)) / 7.8f);
        float r2 = ((rx * rx) + (rz * rz));
        float ridge = (((8.2f * exp((-r2 * 1.15f))) + (3.5f * exp(-((pow((((lx - 4.8f)) / 5.2f), 2.0f) + pow((((lz + 9.0f)) / 4.8f), 2.0f)))))) + (3.1f * exp(-((pow((((lx + 5.2f)) / 4.8f), 2.0f) + pow((((lz + 9.2f)) / 4.5f), 2.0f))))));
        float crag_n = ((_n_ridge.GetNoise3D((((lx + 290.0f)) * 0.75f), (ly * 0.45f), (((lz - 240.0f)) * 0.75f)) * 1.65f) * clampf((1.2f - (r2 * 0.6f)), 0.0f, 1.0f));
        float mac_n = (_n_macro.GetNoise3D((lx + 290.0f), (ly * 0.6f), (lz - 240.0f)) * 0.85f);
        float top_h = (((ridge + crag_n) + mac_n) - 0.55f);
        float d_rock = minf((top_h - ly), (ly + 0.75f));
        float d_void = _wolf_eval_void(lx, ly, lz);
        return _smin(d_rock, d_void, 0.85f);
    }

    public bool _bake_wolf_den()
    {
        float gx_min = -15.5f;
        float gx_max = 15.5f;
        float gy_min = -1.2f;
        float gy_max = 11.2f;
        float gz_min = -20.5f;
        float gz_max = -0.5f;
        float voxel = 0.46f;
        int nx = VInt(ceilf((((gx_max - gx_min)) / voxel)));
        int ny = VInt(ceilf((((gy_max - gy_min)) / voxel)));
        int nz = VInt(ceilf((((gz_max - gz_min)) / voxel)));
        int gx = (nx + 1);
        int gy = (ny + 1);
        int gz = (nz + 1);
        int stride_y = gx;
        int stride_z = (gx * gy);
        var field = new List<float>();
        ResizeList(field, ((gx * gy) * gz));
        for (int iz = 0; iz < gz; iz++)
        {
            float z = (gz_min + ((float)(iz) * voxel));
            for (int iy = 0; iy < gy; iy++)
            {
                float y = (gy_min + ((float)(iy) * voxel));
                for (int ix = 0; ix < gx; ix++)
                {
                    float x = (gx_min + ((float)(ix) * voxel));
                    field[(((iz * stride_z) + (iy * stride_y)) + ix)] = _wolf_eval_field(x, y, z);
                }
            }
        }
        GDict res = _extract_surfacenets(field.ToArray(), nx, ny, nz, gx, gy, gz, gx_min, gy_min, gz_min, voxel, Callable.From((Vector3 p) => { return false; }), Callable.From((Vector3 p, Vector3 _n) => { return (p.Y > -0.65f); }), new Callable(this, "_wolf_eval_void"), new Vector3(0.0f, 0.35f, 0.94f).Normalized(), new GArray(), new GArray(), new Vector2(0.0f, -3.0f), false);
        ArrayMesh mesh = VObj<ArrayMesh>(res["mesh"]);
        List<Vector3> wall_faces = VVec3List(res["wall_faces"]);
        wall_faces.AddRange(VVec3List(res["floor_faces"]));
        ConcavePolygonShape3D wall_shape = new ConcavePolygonShape3D();
        wall_shape.BackfaceCollision = true;
        wall_shape.SetFaces(wall_faces.ToArray());
        Error err_m = ResourceSaver.Save(mesh, (OUT_DIR + "/wolf_den_mesh.res"), ResourceSaver.SaverFlags.Compress);
        Error err_w = ResourceSaver.Save(wall_shape, (OUT_DIR + "/wolf_den_wall_shape.res"), ResourceSaver.SaverFlags.Compress);
        print(FormatArgs("Saved wolf_den_mesh.res (%d, %d verts) wall_shape (%d, %d tris)", err_m, mesh.SurfaceGetArrayLen(0), err_w, (wall_faces.Count / 3)));
        return ((err_m == Error.Ok) && (err_w == Error.Ok));
    }

    public bool _bake_region(GDict cfg, Callable eval_field, Callable eval_void, Callable eval_patch_t)
    {
        ulong t0 = Time.GetTicksMsec();
        float x_min = VFloat(cfg["x_min"]);
        float x_max = VFloat(cfg["x_max"]);
        float y_min = VFloat(cfg["y_min"]);
        float y_max = VFloat(cfg["y_max"]);
        float z_min = VFloat(cfg["z_min"]);
        float z_max = VFloat(cfg["z_max"]);
        float voxel = VFloat(cfg["voxel"]);
        int nx = VInt(ceilf((((x_max - x_min)) / voxel)));
        int ny = VInt(ceilf((((y_max - y_min)) / voxel)));
        int nz = VInt(ceilf((((z_max - z_min)) / voxel)));
        int gx = (nx + 1);
        int gy = (ny + 1);
        int gz = (nz + 1);
        int stride_y = gx;
        int stride_z = (gx * gy);
        _build_th_grid(x_min, z_min, gx, gz, voxel, DVec2(cfg, "world_offset", Vector2.Zero));
        const int BRICK = 8;
        int bnx = ((((nx + BRICK) - 1)) / BRICK);
        int bny = ((((ny + BRICK) - 1)) / BRICK);
        int bnz = ((((nz + BRICK) - 1)) / BRICK);
        var active_seed = new List<byte>();
        ResizeList(active_seed, ((bnx * bny) * bnz));
        int b_stride_z = (bnx * bny);
        int cnx = (bnx + 1);
        int cny = (bny + 1);
        int cnz = (bnz + 1);
        int c_stride_y = cnx;
        int c_stride_z = (cnx * cny);
        var cf = new List<float>();
        ResizeList(cf, ((cnx * cny) * cnz));
        var cpt = new List<float>();
        ResizeList(cpt, (cnx * cnz));
        var cdv = new List<float>();
        ResizeList(cdv, ((cnx * cny) * cnz));
        for (int cz_i = 0; cz_i < cnz; cz_i++)
        {
            float wz = (z_min + ((float)(mini((cz_i * BRICK), nz)) * voxel));
            for (int cx_i = 0; cx_i < cnx; cx_i++)
            {
                float wx = (x_min + ((float)(mini((cx_i * BRICK), nx)) * voxel));
                cpt[((cz_i * cnx) + cx_i)] = VFloat(eval_patch_t.Call(wx, wz));
                for (int cy_i = 0; cy_i < cny; cy_i++)
                {
                    float wy = (y_min + ((float)(mini((cy_i * BRICK), ny)) * voxel));
                    int cidx = (((cz_i * c_stride_z) + (cy_i * c_stride_y)) + cx_i);
                    cf[cidx] = VFloat(eval_field.Call(wx, wy, wz));
                    cdv[cidx] = VFloat(eval_void.Call(wx, wy, wz));
                }
            }
        }
        for (int bz = 0; bz < bnz; bz++)
        {
            float cz = (z_min + (((((float)(bz) + 0.5f)) * (float)(BRICK)) * voxel));
            for (int bx = 0; bx < bnx; bx++)
            {
                float cx = (x_min + (((((float)(bx) + 0.5f)) * (float)(BRICK)) * voxel));
                float pt_min = minf(minf(cpt[((bz * cnx) + bx)], cpt[(((bz * cnx) + bx) + 1)]), minf(cpt[((((bz + 1)) * cnx) + bx)], cpt[(((((bz + 1)) * cnx) + bx) + 1)]));
                for (int by = 0; by < bny; by++)
                {
                    float f_min = 1e9f;
                    float f_max = -1e9f;
                    float dv_min = 1e9f;
                    for (int dz = 0; dz < 2; dz++)
                    {
                        for (int dy = 0; dy < 2; dy++)
                        {
                            for (int dx = 0; dx < 2; dx++)
                            {
                                int cidx = (((((bz + dz)) * c_stride_z) + (((by + dy)) * c_stride_y)) + ((bx + dx)));
                                float fv = cf[cidx];
                                f_min = minf(f_min, fv);
                                f_max = maxf(f_max, fv);
                                dv_min = minf(dv_min, cdv[cidx]);
                            }
                        }
                    }
                    float cy = (y_min + (((((float)(by) + 0.5f)) * (float)(BRICK)) * voxel));
                    float fc = VFloat(eval_field.Call(cx, cy, cz));
                    f_min = minf(f_min, fc);
                    f_max = maxf(f_max, fc);
                    dv_min = minf(dv_min, VFloat(eval_void.Call(cx, cy, cz)));
                    if (((pt_min > 1.08f) && (dv_min > 4.2f)))
                    {
                        continue;
                    }
                    if (((f_min <= 4.2f) && (f_max >= -4.2f)))
                    {
                        active_seed[(((bz * b_stride_z) + (by * bnx)) + bx)] = (byte)(1);
                    }
                }
            }
        }
        var active_mask = new List<byte>();
        ResizeList(active_mask, ((bnx * bny) * bnz));
        for (int bz = 0; bz < bnz; bz++)
        {
            for (int by = 0; by < bny; by++)
            {
                for (int bx = 0; bx < bnx; bx++)
                {
                    if ((active_seed[(((bz * b_stride_z) + (by * bnx)) + bx)] == 0))
                    {
                        continue;
                    }
                    for (int dz = maxi(0, (bz - 1)); dz < (mini((bnz - 1), (bz + 1)) + 1); dz++)
                    {
                        for (int dy = maxi(0, (by - 1)); dy < (mini((bny - 1), (by + 1)) + 1); dy++)
                        {
                            for (int dx = maxi(0, (bx - 1)); dx < (mini((bnx - 1), (bx + 1)) + 1); dx++)
                            {
                                active_mask[(((dz * b_stride_z) + (dy * bnx)) + dx)] = (byte)(1);
                            }
                        }
                    }
                }
            }
        }
        List<Vector3I> active_bricks = new List<Vector3I>();
        for (int bz = 0; bz < bnz; bz++)
        {
            for (int by = 0; by < bny; by++)
            {
                for (int bx = 0; bx < bnx; bx++)
                {
                    if ((active_mask[(((bz * b_stride_z) + (by * bnx)) + bx)] == 1))
                    {
                        active_bricks.Add(new Vector3I(bx, by, bz));
                    }
                }
            }
        }
        var field = new List<float>();
        ResizeList(field, ((gx * gy) * gz));
        for (int iz = 0; iz < gz; iz++)
        {
            int row_th = (iz * _th_gx);
            for (int iy = 0; iy < gy; iy++)
            {
                float y = (y_min + ((float)(iy) * voxel));
                int base_idx = ((iz * stride_z) + (iy * stride_y));
                for (int ix = 0; ix < gx; ix++)
                {
                    field[(base_idx + ix)] = clampf((_th_grid[(row_th + ix)] - y), -25.0f, 25.0f);
                }
            }
        }
        var computed = new List<byte>();
        ResizeList(computed, ((gx * gy) * gz));
        foreach (Vector3I bvec in active_bricks)
        {
            int ix0 = (bvec.X * BRICK);
            int ix1 = (mini((ix0 + BRICK), nx) + 1);
            int iy0 = (bvec.Y * BRICK);
            int iy1 = (mini((iy0 + BRICK), ny) + 1);
            int iz0 = (bvec.Z * BRICK);
            int iz1 = (mini((iz0 + BRICK), nz) + 1);
            for (int iz = iz0; iz < iz1; iz++)
            {
                float z = (z_min + ((float)(iz) * voxel));
                for (int iy = iy0; iy < iy1; iy++)
                {
                    float y = (y_min + ((float)(iy) * voxel));
                    for (int ix = ix0; ix < ix1; ix++)
                    {
                        int idx = (((iz * stride_z) + (iy * stride_y)) + ix);
                        if ((computed[idx] == 1))
                        {
                            continue;
                        }
                        computed[idx] = (byte)(1);
                        float x = (x_min + ((float)(ix) * voxel));
                        field[idx] = VFloat(eval_field.Call(x, y, z));
                    }
                }
            }
        }
        GDict res = _extract_surfacenets(field.ToArray(), nx, ny, nz, gx, gy, gz, x_min, y_min, z_min, voxel, Callable.From((Vector3 p) => { float pt = VFloat(eval_patch_t.Call(p.X, p.Z)); if ((pt > 0.99f)) { float dv = VFloat(eval_void.Call(p.X, p.Y, p.Z)); if ((dv > 2.2f)) { return true; } } return false; }), Callable.From((Vector3 p, Vector3 _n) => { float pt = VFloat(eval_patch_t.Call(p.X, p.Z)); if (((pt > 1.01f) && (VFloat(eval_void.Call(p.X, p.Y, p.Z)) > 2.1f))) { return false; } return true; }), eval_void, VVec3(cfg["sky_open_dir"]), VArr(cfg["pool_ys"]), VArr(cfg["walk_ys"]), VVec2(cfg["mouth_xz"]), true);
        ArrayMesh mesh = VObj<ArrayMesh>(res["mesh"]);
        List<Vector3> floor_faces = VVec3List(res["floor_faces"]);
        List<Vector3> wall_faces = VVec3List(res["wall_faces"]);
        ConcavePolygonShape3D floor_shape = new ConcavePolygonShape3D();
        floor_shape.BackfaceCollision = false;
        floor_shape.SetFaces(floor_faces.ToArray());
        ConcavePolygonShape3D wall_shape = new ConcavePolygonShape3D();
        wall_shape.BackfaceCollision = true;
        wall_shape.SetFaces(wall_faces.ToArray());
        string prefix = ((OUT_DIR + "/") + str(cfg["name"]));
        Error err_m = ResourceSaver.Save(mesh, (prefix + "_mesh.res"), ResourceSaver.SaverFlags.Compress);
        Error err_f = ResourceSaver.Save(floor_shape, (prefix + "_floor_shape.res"), ResourceSaver.SaverFlags.Compress);
        Error err_w = ResourceSaver.Save(wall_shape, (prefix + "_wall_shape.res"), ResourceSaver.SaverFlags.Compress);
        float dt = ((float)((Time.GetTicksMsec() - t0)) / 1000.0f);
        print(FormatArgs("Baked %s in %.2f s: verts=%d floor_tris=%d wall_tris=%d (errs=%d,%d,%d)", str(cfg["name"]), dt, mesh.SurfaceGetArrayLen(0), (floor_faces.Count / 3), (wall_faces.Count / 3), err_m, err_f, err_w));
        return (((err_m == Error.Ok) && (err_f == Error.Ok)) && (err_w == Error.Ok));
    }

    public GDict _extract_surfacenets(float[] field, int nx, int ny, int nz, int gx, int gy, int gz, float x_min, float y_min, float z_min, float voxel, Callable skip_cell_fn, Callable keep_physics_tri_fn, Callable eval_void, Vector3 sky_open_dir, GArray pool_ys, GArray walk_ys, Vector2 mouth_xz, bool is_subterranean_cave)
    {
        int stride_y = gx;
        int stride_z = (gx * gy);
        int c_stride_y = nx;
        int c_stride_z = (nx * ny);
        var cell_vert = new List<int>();
        ResizeList(cell_vert, ((nx * ny) * nz));
        FillList(cell_vert, -1);
        GArray edge_a = new GArray { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 };
        GArray edge_b = new GArray { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
        List<Vector3> corner_pos = new List<Vector3>();
        ResizeList(corner_pos, 8);
        var corner_val = new List<float>();
        ResizeList(corner_val, 8);
        var world_verts = new List<Vector3>();
        var vert_air_dirs = new List<Vector3>();
        for (int iz = 0; iz < nz; iz++)
        {
            float z = (z_min + ((float)(iz) * voxel));
            for (int iy = 0; iy < ny; iy++)
            {
                float y = (y_min + ((float)(iy) * voxel));
                for (int ix = 0; ix < nx; ix++)
                {
                    int cell_idx = (((iz * c_stride_z) + (iy * c_stride_y)) + ix);
                    bool has_neg = false;
                    bool has_pos = false;
                    for (int c = 0; c < 8; c++)
                    {
                        int dx = (c & 1);
                        int dy = (((c >> 1)) & 1);
                        int dz = (((c >> 2)) & 1);
                        float fv = field[(((((iz + dz)) * stride_z) + (((iy + dy)) * stride_y)) + ((ix + dx)))];
                        corner_val[c] = fv;
                        if ((fv < 0.0f))
                        {
                            has_neg = true;
                        }
                        else
                        {
                            has_pos = true;
                        }
                    }
                    if (!(((has_neg && has_pos))))
                    {
                        continue;
                    }
                    float x = (x_min + ((float)(ix) * voxel));
                    Vector3 center = new Vector3((x + (voxel * 0.5f)), (y + (voxel * 0.5f)), (z + (voxel * 0.5f)));
                    if (VBool(skip_cell_fn.Call(center)))
                    {
                        continue;
                    }
                    for (int c = 0; c < 8; c++)
                    {
                        corner_pos[c] = new Vector3((x + ((float)((c & 1)) * voxel)), (y + ((float)((((c >> 1)) & 1)) * voxel)), (z + ((float)((((c >> 2)) & 1)) * voxel)));
                    }
                    Vector3 sum_p = Vector3.Zero;
                    int cross_cnt = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        int ca = VInt(edge_a[e]);
                        int cb = VInt(edge_b[e]);
                        float va = corner_val[ca];
                        float vb = corner_val[cb];
                        if ((((va < 0.0f)) != ((vb < 0.0f))))
                        {
                            float t = (va / ((va - vb)));
                            sum_p += corner_pos[ca].Lerp(corner_pos[cb], clampf(t, 0.0f, 1.0f));
                            cross_cnt += 1;
                        }
                    }
                    if ((cross_cnt == 0))
                    {
                        continue;
                    }
                    Vector3 p_world = (sum_p / (float)(cross_cnt));
                    float gx_d = (((((corner_val[1] + corner_val[3]) + corner_val[5]) + corner_val[7])) - ((((corner_val[0] + corner_val[2]) + corner_val[4]) + corner_val[6])));
                    float gy_d = (((((corner_val[2] + corner_val[3]) + corner_val[6]) + corner_val[7])) - ((((corner_val[0] + corner_val[1]) + corner_val[4]) + corner_val[5])));
                    float gz_d = (((((corner_val[4] + corner_val[5]) + corner_val[6]) + corner_val[7])) - ((((corner_val[0] + corner_val[1]) + corner_val[2]) + corner_val[3])));
                    Vector3 air_dir = new Vector3(-gx_d, -gy_d, -gz_d);
                    air_dir = ((air_dir.LengthSquared() > 1e-8f) ? air_dir.Normalized() : Vector3.Up);
                    cell_vert[cell_idx] = world_verts.Count;
                    world_verts.Add(p_world);
                    vert_air_dirs.Add(air_dir);
                }
            }
        }
        var quad_verts = new List<int>();
        List<Vector3> quad_dirs = new List<Vector3>();
        for (int iz = 1; iz < nz; iz++)
        {
            for (int iy = 1; iy < ny; iy++)
            {
                for (int ix = 1; ix < nx; ix++)
                {
                    int c0 = (((iz * stride_z) + (iy * stride_y)) + ix);
                    float v0 = field[c0];
                    float vx = field[(c0 + 1)];
                    if ((((v0 < 0.0f)) != ((vx < 0.0f))))
                    {
                        int q0 = cell_vert[(((((iz - 1)) * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        int q1 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(new Vector3(((v0 < 0.0f) ? -1.0f : 1.0f), 0.0f, 0.0f));
                        }
                    }
                    float vy = field[(c0 + stride_y)];
                    if ((((v0 < 0.0f)) != ((vy < 0.0f))))
                    {
                        int q0 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q1 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(new Vector3(0.0f, ((v0 < 0.0f) ? -1.0f : 1.0f), 0.0f));
                        }
                    }
                    float vz = field[(c0 + stride_z)];
                    if ((((v0 < 0.0f)) != ((vz < 0.0f))))
                    {
                        int q0 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ((ix - 1)))];
                        int q1 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(new Vector3(0.0f, 0.0f, ((v0 < 0.0f) ? -1.0f : 1.0f)));
                        }
                    }
                }
            }
        }
        int vert_count = world_verts.Count;
        int quad_count = quad_dirs.Count;
        var relax_weights = new List<float>();
        ResizeList(relax_weights, vert_count);
        for (int i = 0; i < vert_count; i++)
        {
            float air_y = vert_air_dirs[i].Y;
            float floor_rw = 0.36f;
            float base_rw = lerpf(0.16f, floor_rw, clampf((((air_y - 0.25f)) / 0.55f), 0.0f, 1.0f));
            relax_weights[i] = base_rw;
        }
        var nb_sum = new List<Vector3>();
        ResizeList(nb_sum, vert_count);
        var nb_cnt = new List<int>();
        ResizeList(nb_cnt, vert_count);
        for (int _rp = 0; _rp < 3; _rp++)
        {
            FillList(nb_sum, Vector3.Zero);
            FillList(nb_cnt, 0);
            for (int qi = 0; qi < quad_count; qi++)
            {
                int b = (qi * 4);
                int q0 = quad_verts[b];
                int q1 = quad_verts[(b + 1)];
                int q2 = quad_verts[(b + 2)];
                int q3 = quad_verts[(b + 3)];
                Vector3 p0 = world_verts[q0];
                Vector3 p1 = world_verts[q1];
                Vector3 p2 = world_verts[q2];
                Vector3 p3 = world_verts[q3];
                nb_sum[q0] += (p1 + p3);
                nb_cnt[q0] += 2;
                nb_sum[q1] += (p0 + p2);
                nb_cnt[q1] += 2;
                nb_sum[q2] += (p1 + p3);
                nb_cnt[q2] += 2;
                nb_sum[q3] += (p2 + p0);
                nb_cnt[q3] += 2;
            }
            for (int vi = 0; vi < vert_count; vi++)
            {
                int cnt = nb_cnt[vi];
                if ((cnt > 0))
                {
                    Vector3 avg = (nb_sum[vi] / (float)(cnt));
                    world_verts[vi] = world_verts[vi].Lerp(avg, relax_weights[vi]);
                }
            }
        }
        var indices = new List<int>();
        var adj_sum = new List<Vector3>();
        ResizeList(adj_sum, vert_count);
        var adj_cnt = new List<int>();
        ResizeList(adj_cnt, vert_count);
        for (int qi = 0; qi < quad_count; qi++)
        {
            int b = (qi * 4);
            int q0 = quad_verts[b];
            int q1 = quad_verts[(b + 1)];
            int q2 = quad_verts[(b + 2)];
            int q3 = quad_verts[(b + 3)];
            Vector3 p0 = world_verts[q0];
            Vector3 p1 = world_verts[q1];
            Vector3 p2 = world_verts[q2];
            Vector3 p3 = world_verts[q3];
            adj_sum[q0] += (p1 + p3);
            adj_cnt[q0] += 2;
            adj_sum[q1] += (p0 + p2);
            adj_cnt[q1] += 2;
            adj_sum[q2] += (p1 + p3);
            adj_cnt[q2] += 2;
            adj_sum[q3] += (p2 + p0);
            adj_cnt[q3] += 2;
            Vector3 na0 = ((p2 - p0)).Cross((p1 - p0)).Normalized();
            Vector3 na1 = ((p3 - p0)).Cross((p2 - p0)).Normalized();
            Vector3 nb0 = ((p3 - p1)).Cross((p2 - p1)).Normalized();
            Vector3 nb1 = ((p0 - p1)).Cross((p3 - p1)).Normalized();
            if ((absf(na0.Dot(na1)) >= absf(nb0.Dot(nb1))))
            {
                _append_tri_oriented(q0, q1, q2, quad_dirs[qi], world_verts.ToArray(), vert_air_dirs.ToArray(), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel, indices.ToArray());
                _append_tri_oriented(q0, q2, q3, quad_dirs[qi], world_verts.ToArray(), vert_air_dirs.ToArray(), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel, indices.ToArray());
            }
            else
            {
                _append_tri_oriented(q1, q2, q3, quad_dirs[qi], world_verts.ToArray(), vert_air_dirs.ToArray(), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel, indices.ToArray());
                _append_tri_oriented(q1, q3, q0, quad_dirs[qi], world_verts.ToArray(), vert_air_dirs.ToArray(), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel, indices.ToArray());
            }
        }
        var normals = new List<Vector3>();
        ResizeList(normals, vert_count);
        for (int i = 0; i < indices.Count; i += 3)
        {
            int ia = indices[i];
            int ib = indices[(i + 1)];
            int ic = indices[(i + 2)];
            Vector3 fn = ((world_verts[ic] - world_verts[ia])).Cross((world_verts[ib] - world_verts[ia]));
            normals[ia] += fn;
            normals[ib] += fn;
            normals[ic] += fn;
        }
        for (int i = 0; i < vert_count; i++)
        {
            Vector3 n = normals[i];
            normals[i] = ((n.LengthSquared() > 1e-10f) ? n.Normalized() : Vector3.Up);
        }
        var colors = new List<Color>();
        ResizeList(colors, vert_count);
        var uvs = new List<Vector2>();
        ResizeList(uvs, vert_count);
        for (int i = 0; i < vert_count; i++)
        {
            Vector3 p = world_verts[i];
            Vector3 n = normals[i];
            int cnt = adj_cnt[i];
            float curv = 0.5f;
            if ((cnt > 0))
            {
                Vector3 avg = (adj_sum[i] / (float)(cnt));
                float lap = ((p - avg)).Dot(n);
                curv = clampf((0.5f + (lap * 1.45f)), 0.0f, 1.0f);
            }
            float ao = clampf(((0.50f + (0.42f * curv)) + (0.14f * maxf(n.Y, 0.0f))), 0.16f, 1.0f);
            float sky_vis = 0.0f;
            if (is_subterranean_cave)
            {
                float th = _lookup_th(p.X, p.Z);
                float dm = new Vector2((p.X - mouth_xz.X), (p.Z - mouth_xz.Y)).Length();
                float ext_sun = (smoothstep((th - 1.2f), (th + 1.5f), p.Y) * smoothstep((mouth_xz.Y - 14.0f), (mouth_xz.Y - 2.0f), p.Z));
                float slope_up = lerpf(0.54f, 1.0f, smoothstep(0.40f, 0.78f, n.Y));
                float m_fall = (((1.0f - smoothstep(3.0f, 18.0f, dm))) * clampf(((n.Dot(sky_open_dir) * 0.55f) + 0.30f), 0.0f, 0.68f));
                sky_vis = clampf(maxf((ext_sun * slope_up), m_fall), 0.0f, 1.0f);
                if ((p.Z < (mouth_xz.Y - 16.0f)))
                {
                    sky_vis *= 0.08f;
                }
            }
            else
            {
                float into_den = (clampf((((-p.Z - 3.5f)) / 8.0f), 0.0f, 1.0f) * smoothstep(4.6f, 1.6f, p.Y));
                sky_vis = clampf((lerpf(0.42f, 0.96f, smoothstep(0.25f, 0.80f, n.Y)) * ((1.0f - (into_den * 0.88f)))), 0.0f, 1.0f);
            }
            float wet = 0.15f;
            foreach (Variant _it1 in pool_ys)
            {
                float py = VFloat(_it1);
                float dist_w = absf((p.Y - py));
                if ((p.Y < (py + 1.3f)))
                {
                    wet = maxf(wet, (((1.0f - smoothstep(0.0f, 1.3f, maxf((p.Y - py), 0.0f)))) * 0.85f));
                }
            }
            if ((is_subterranean_cave && (n.Y < -0.35f)))
            {
                wet = maxf(wet, (0.32f * ((1.0f - sky_vis))));
            }
            if (!(is_subterranean_cave))
            {
                wet = maxf(0.08f, (((1.0f - sky_vis)) * 0.38f));
            }
            colors[i] = new Color(ao, sky_vis, clampf(wet, 0.0f, 1.0f), curv);
            uvs[i] = new Vector2((p.X * 0.1f), (p.Z * 0.1f));
        }
        GArray arrays = new GArray();
        arrays.Resize((int)(Mesh.ArrayType.Max));
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(world_verts.ToArray());
        arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        arrays[(int)(Mesh.ArrayType.Color)] = Variant.From(colors.ToArray());
        arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(indices.ToArray());
        ArrayMesh mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        if (is_subterranean_cave)
        {
            mesh.CustomAabb = mesh.GetAabb().Grow(4.0f);
        }
        var floor_faces = new List<Vector3>();
        var wall_faces = new List<Vector3>();
        for (int i = 0; i < indices.Count; i += 3)
        {
            Vector3 pa = world_verts[indices[i]];
            Vector3 pb = world_verts[indices[(i + 1)]];
            Vector3 pc = world_verts[indices[(i + 2)]];
            Vector3 tri_c = ((((pa + pb) + pc)) * ((1.0f / 3.0f)));
            Vector3 fn = ((pc - pa)).Cross((pb - pa));
            if ((fn.LengthSquared() < 1e-10f))
            {
                continue;
            }
            Vector3 fn_u = fn.Normalized();
            if (!(VBool(keep_physics_tri_fn.Call(tri_c, fn_u))))
            {
                continue;
            }
            if ((fn_u.Y >= 0.54f))
            {
                floor_faces.Add(pa);
                floor_faces.Add(pb);
                floor_faces.Add(pc);
            }
            else
            {
                wall_faces.Add(pa);
                wall_faces.Add(pb);
                wall_faces.Add(pc);
            }
        }
        return new GDict { { "mesh", mesh }, { "floor_faces", Variant.From(floor_faces.ToArray()) }, { "wall_faces", Variant.From(wall_faces.ToArray()) } };
    }

    public void _append_tri_oriented(int ia, int ib, int ic, Vector3 fallback_air, Vector3[] world_verts, Vector3[] vert_air_dirs, float[] field, int gx, int gy, int gz, int stride_y, int stride_z, float x_min, float y_min, float z_min, float voxel, int[] indices)
    {
        Vector3 pa = world_verts[ia];
        Vector3 pb = world_verts[ib];
        Vector3 pc = world_verts[ic];
        Vector3 center = ((((pa + pb) + pc)) * ((1.0f / 3.0f)));
        float eps = 0.32f;
        float gx_s = (_sample_field((center + new Vector3(eps, 0.0f, 0.0f)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel) - _sample_field((center - new Vector3(eps, 0.0f, 0.0f)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel));
        float gy_s = (_sample_field((center + new Vector3(0.0f, eps, 0.0f)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel) - _sample_field((center - new Vector3(0.0f, eps, 0.0f)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel));
        float gz_s = (_sample_field((center + new Vector3(0.0f, 0.0f, eps)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel) - _sample_field((center - new Vector3(0.0f, 0.0f, eps)), field, gx, gy, gz, stride_y, stride_z, x_min, y_min, z_min, voxel));
        Vector3 c_air = new Vector3(-gx_s, -gy_s, -gz_s);
        Vector3 v_air = ((((vert_air_dirs[ia] + vert_air_dirs[ib]) + vert_air_dirs[ic])) * 0.25f);
        Vector3 @ref = ((c_air.LengthSquared() > 1e-6f) ? c_air : (((v_air.LengthSquared() > 1e-6f) ? v_air : fallback_air)));
        Vector3 fn = ((pc - pa)).Cross((pb - pa));
        if ((fn.Dot(@ref) >= 0.0f))
        {
            indices = AppendArray(indices, ia);
            indices = AppendArray(indices, ib);
            indices = AppendArray(indices, ic);
        }
        else
        {
            indices = AppendArray(indices, ia);
            indices = AppendArray(indices, ic);
            indices = AppendArray(indices, ib);
        }
    }

    public float _sample_field(Vector3 p, float[] field, int gx, int gy, int gz, int stride_y, int stride_z, float x_min, float y_min, float z_min, float voxel)
    {
        float fx = clampf((((p.X - x_min)) / voxel), 0.0f, (float)((gx - 2)));
        float fy = clampf((((p.Y - y_min)) / voxel), 0.0f, (float)((gy - 2)));
        float fz = clampf((((p.Z - z_min)) / voxel), 0.0f, (float)((gz - 2)));
        int ix = (int)(fx);
        int iy = (int)(fy);
        int iz = (int)(fz);
        float tx = (fx - (float)(ix));
        float ty = (fy - (float)(iy));
        float tz = (fz - (float)(iz));
        int c0 = (((iz * stride_z) + (iy * stride_y)) + ix);
        float v000 = field[c0];
        float v100 = field[(c0 + 1)];
        float v010 = field[(c0 + stride_y)];
        float v110 = field[((c0 + stride_y) + 1)];
        float v001 = field[(c0 + stride_z)];
        float v101 = field[((c0 + stride_z) + 1)];
        float v011 = field[((c0 + stride_z) + stride_y)];
        float v111 = field[(((c0 + stride_z) + stride_y) + 1)];
        float x00 = lerpf(v000, v100, tx);
        float x10 = lerpf(v010, v110, tx);
        float x01 = lerpf(v001, v101, tx);
        float x11 = lerpf(v011, v111, tx);
        return lerpf(lerpf(x00, x10, ty), lerpf(x01, x11, ty), tz);
    }
}
