using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class CaveSDF : RefCounted
{
    public float[] _seg_data = Array.Empty<float>();
    public int _seg_count = 0;
    public float[] _crawl_data = Array.Empty<float>();
    public int _crawl_count = 0;
    public float[] _ledge_data = Array.Empty<float>();
    public int _ledge_count = 0;
    public float[] _chamb_data = Array.Empty<float>();
    public int _chamb_count = 0;
    public float[] _alcove_data = Array.Empty<float>();
    public int _alcove_count = 0;
    public float[] _pillar_data = Array.Empty<float>();
    public int _pillar_count = 0;
    public FastNoiseLite _noise_macro;
    public FastNoiseLite _noise_fracture;

    public CaveSDF(int seed_val = 1337, CaveBakeConfig config = null, CaveLayoutData layout_data = null)
    {
        int s_val = ((config != null) ? config.seed_val : seed_val);
        _noise_macro = new FastNoiseLite();
        _noise_macro.Seed = (s_val + 311);
        _noise_macro.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        _noise_macro.Frequency = ((config != null) ? config.macro_frequency : 0.048f);
        _noise_macro.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        _noise_macro.FractalOctaves = ((config != null) ? config.macro_octaves : 2);
        _noise_fracture = new FastNoiseLite();
        _noise_fracture.Seed = (s_val + 887);
        _noise_fracture.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        _noise_fracture.Frequency = ((config != null) ? config.fracture_frequency : 0.095f);
        _noise_fracture.FractalType = FastNoiseLite.FractalTypeEnum.Ridged;
        _noise_fracture.FractalOctaves = ((config != null) ? config.fracture_octaves : 2);
        _compile_primitives(layout_data);
    }

    public void _compile_primitives(CaveLayoutData layout_data = null)
    {
        GDict tunnels_src = ((((layout_data != null) && !((layout_data.tunnels.Count == 0)))) ? layout_data.tunnels : CaveLayout.TUNNELS);
        GDict chambers_src = ((((layout_data != null) && !((layout_data.chambers.Count == 0)))) ? layout_data.chambers : CaveLayout.CHAMBERS);
        GArray ledge_src = ((((layout_data != null) && !((layout_data.ledge_route.Count == 0)))) ? ToGArray(layout_data.ledge_route) : CaveLayout.LEDGE_ROUTE);
        GDict leans = ((((layout_data != null) && !((layout_data.tunnel_leans.Count == 0)))) ? layout_data.tunnel_leans : new GDict { { "twilight_passage", -0.22f }, { "hall_throat", 0.18f }, { "stream_grotto", -0.20f }, { "deep_descent", -0.16f }, { "lake_tunnel", 0.14f }, { "door_tunnel", -0.12f } });
        foreach (Variant _it1 in new GArray { "twilight_passage", "hall_throat", "stream_grotto", "deep_descent", "lake_tunnel", "lake_shoreline", "door_tunnel" })
        {
            string tname = VStr(_it1);
            if (!(tunnels_src.ContainsKey(tname)))
            {
                continue;
            }
            GArray nodes = VArr(tunnels_src[tname]);
            float lean = (float)(DFloat(leans, tname, 0.04f));
            for (int i = 0; i < (nodes.Count - 1); i++)
            {
                GDict a = VDict(nodes[i]);
                GDict b = VDict(nodes[(i + 1)]);
                Vector3 pa = VVec3(a["p"]);
                Vector3 pb = VVec3(b["p"]);
                float hw = ((0.5f * ((VFloat(a["w"]) + VFloat(b["w"])))) * 0.5f);
                float hh = (0.5f * ((VFloat(a["h"]) + VFloat(b["h"]))));
                _seg_data = AppendRange<float>(_seg_data, new float[] { pa.X, pa.Y, pa.Z, pb.X, pb.Y, pb.Z, hw, hh, lean });
                _seg_count += 1;
            }
        }
        if (tunnels_src.ContainsKey("split_crawlway"))
        {
            GArray cnodes = VArr(tunnels_src["split_crawlway"]);
            for (int i = 0; i < (cnodes.Count - 1); i++)
            {
                GDict a = VDict(cnodes[i]);
                GDict b = VDict(cnodes[(i + 1)]);
                Vector3 pa = VVec3(a["p"]);
                Vector3 pb = VVec3(b["p"]);
                float hw = ((0.5f * ((VFloat(a["w"]) + VFloat(b["w"])))) * 0.5f);
                float hh = (0.5f * ((VFloat(a["h"]) + VFloat(b["h"]))));
                _crawl_data = AppendRange<float>(_crawl_data, new float[] { pa.X, pa.Y, pa.Z, pb.X, pb.Y, pb.Z, hw, hh });
                _crawl_count += 1;
            }
        }
        GDict ch_leans = ((((layout_data != null) && !((layout_data.chamber_leans.Count == 0)))) ? layout_data.chamber_leans : new GDict { { "breakdown_fork", -0.15f }, { "collapse_hall", 0.14f }, { "geode_pocket", -0.10f }, { "abyssal_atrium", 0.08f }, { "underground_lake", -0.12f }, { "vault_sanctum", 0.0f } });
        foreach (Variant _it2 in chambers_src.Keys)
        {
            string cname = VStr(_it2);
            GDict ch = VDict(chambers_src[cname]);
            Vector3 c = VVec3(ch["c"]);
            _chamb_data = AppendRange<float>(_chamb_data, new float[] { c.X, c.Y, c.Z, VFloat(ch["rx"]), VFloat(ch["rz"]), VFloat(ch["h"]), (float)(DFloat(ch_leans, cname, 0.0f)) });
            _chamb_count += 1;
        }
        GArray alcoves = new GArray { new GArray { -3.8f, 26.5f, 8.5f, 4.2f, 3.0f, 4.2f }, new GArray { 4.5f, 26.8f, 16.0f, 4.8f, 3.6f, 5.5f }, new GArray { -16.5f, 25.5f, 29.0f, 5.5f, 4.4f, 6.2f }, new GArray { -84.0f, 23.0f, 66.0f, 14.0f, 11.0f, 12.0f }, new GArray { -52.0f, 22.0f, 91.5f, 13.0f, 11.5f, 9.5f }, new GArray { -72.0f, 34.0f, 78.0f, 14.0f, 9.0f, 12.0f }, new GArray { -44.0f, 29.0f, 62.0f, 11.0f, 9.5f, 11.0f }, new GArray { -28.0f, 18.8f, 102.0f, 5.5f, 3.2f, 4.8f }, new GArray { -2.0f, 17.8f, 86.0f, 5.0f, 3.4f, 5.8f }, new GArray { 49.5f, 11.8f, 110.0f, 7.5f, 5.5f, 7.0f }, new GArray { 50.0f, 10.8f, 184.0f, 9.5f, 5.4f, 8.2f }, new GArray { -31.0f, 10.5f, 139.0f, 8.2f, 5.2f, 7.2f }, new GArray { -182.0f, 5.2f, 82.0f, 9.0f, 6.5f, 8.5f } };
        if (((layout_data != null) && !((layout_data.alcoves.Count == 0))))
        {
            foreach (Variant alc_d in layout_data.alcoves)
            {
                if ((alc_d.VariantType == Variant.Type.Dictionary))
                {
                    Vector3 ac = VVec3(VDict(alc_d)["c"]);
                    _alcove_data = AppendRange<float>(_alcove_data, new float[] { ac.X, ac.Y, ac.Z, VFloat(VDict(alc_d)["rx"]), VFloat(VDict(alc_d)["ry"]), VFloat(VDict(alc_d)["rz"]) });
                    _alcove_count += 1;
                }
            }
        }
        else
        {
            foreach (Variant _it3 in alcoves)
            {
                GArray alc = VArr(_it3);
                _alcove_data = AppendRange<float>(_alcove_data, new float[] { VFloat(alc[0]), VFloat(alc[1]), VFloat(alc[2]), VFloat(alc[3]), VFloat(alc[4]), VFloat(alc[5]) });
                _alcove_count += 1;
            }
        }
        GArray pillars = new GArray { new GArray { -35.0f, 74.0f, 17.0f, 52.0f, 4.4f, 6.2f }, new GArray { -36.5f, 59.5f, 17.0f, 50.0f, 4.2f, 5.8f } };
        if (((layout_data != null) && !((layout_data.pillars.Count == 0))))
        {
            foreach (Variant pl_d in layout_data.pillars)
            {
                if ((pl_d.VariantType == Variant.Type.Dictionary))
                {
                    _pillar_data = AppendRange<float>(_pillar_data, new float[] { VFloat(VDict(pl_d)["u"]), VFloat(VDict(pl_d)["s"]), VFloat(VDict(pl_d)["y0"]), VFloat(VDict(pl_d)["y1"]), VFloat(VDict(pl_d)["r_bot"]), VFloat(VDict(pl_d)["r_top"]) });
                    _pillar_count += 1;
                }
            }
        }
        else
        {
            foreach (Variant _it4 in pillars)
            {
                GArray pl = VArr(_it4);
                _pillar_data = AppendRange<float>(_pillar_data, new float[] { VFloat(pl[0]), VFloat(pl[1]), VFloat(pl[2]), VFloat(pl[3]), VFloat(pl[4]), VFloat(pl[5]) });
                _pillar_count += 1;
            }
        }
        GArray lpts = ledge_src;
        for (int i = 0; i < (lpts.Count - 1); i++)
        {
            Vector3 a = VVec3(lpts[i]);
            Vector3 b = VVec3(lpts[(i + 1)]);
            _ledge_data = AppendRange<float>(_ledge_data, new float[] { a.X, a.Y, a.Z, b.X, b.Y, b.Z });
            _ledge_count += 1;
        }
    }

    public static float smin(float a, float b, float k)
    {
        float h = clampf((0.5f + ((0.5f * ((b - a))) / maxf(k, 1e-4f))), 0.0f, 1.0f);
        return (lerpf(b, a, h) - ((k * h) * ((1.0f - h))));
    }

    public static float smax(float a, float b, float k)
    {
        return -smin(-a, -b, k);
    }

    public static float eval_karst_hill_height(float u, float s, float base_h)
    {
        float h = base_h;
        if ((((s > -18.0f) && (s < 3.0f)) && (absf(u) < 16.0f)))
        {
            float ws = (smoothstep(-18.0f, -4.5f, s) * ((1.0f - smoothstep(-1.0f, 3.0f, s))));
            float wu = (1.0f - smoothstep(6.0f, 16.0f, absf(u)));
            h = lerpf(h, CaveLayout.ORIGIN.Y, (ws * wu));
        }
        float du_hill = (((u + 68.0f)) / 172.0f);
        float ds_hill = (((s - 108.0f)) / 145.0f);
        float r2_hill = ((du_hill * du_hill) + (ds_hill * ds_hill));
        if ((r2_hill < 1.85f))
        {
            float dome_w = (1.0f - smoothstep(0.92f, 1.80f, r2_hill));
            float shoulder_delay = (smoothstep(8.0f, 48.0f, absf(u)) * 12.0f);
            float cliff_front = smoothstep((-2.0f + shoulder_delay), (34.0f + shoulder_delay), s);
            float target_hill = clampf((CaveLayout.MOUNTAIN_SURFACE_OVER_HALL + ((4.5f * sin((u * 0.045f))) * cos((s * 0.04f)))), 52.0f, 62.5f);
            h = lerpf(h, maxf(h, target_hill), (dome_w * cliff_front));
        }
        float du_brow = (u / 38.0f);
        float ds_brow = (((s - 9.0f)) / 21.0f);
        float d2_brow = ((du_brow * du_brow) + (ds_brow * ds_brow));
        if ((d2_brow < 1.0f))
        {
            float bell = (1.0f - smoothstep(0.10f, 1.0f, d2_brow));
            float lip_recede = smoothstep(4.0f, 30.0f, absf(u));
            float front_start = (-2.5f + (15.0f * lip_recede));
            float front_ramp = (5.0f + (11.0f * lip_recede));
            float brow_w = (bell * smoothstep(front_start, (front_start + front_ramp), s));
            float mouth_opening = (((1.0f - smoothstep(4.2f, 6.8f, absf(u)))) * ((1.0f - smoothstep(-3.5f, 0.2f, s))));
            brow_w *= ((1.0f - mouth_opening));
            float asym = ((0.8f * sin((u * 0.25f))) * cos((s * 0.20f)));
            float target_brow = clampf((41.8f + asym), 40.5f, 43.2f);
            h = lerpf(h, maxf(h, target_brow), brow_w);
        }
        Vector3 sky_c_hill = VVec3(CaveLayout.SKYLIGHT["c"]);
        Vector2 seg_a = new Vector2(sky_c_hill.X, sky_c_hill.Z);
        Vector2 seg_b = new Vector2(-50.5f, 69.5f);
        Vector2 ab = (seg_b - seg_a);
        float t_ab = clampf((new Vector2((u - seg_a.X), (s - seg_a.Y)).Dot(ab) / maxf(ab.LengthSquared(), 1e-5f)), 0.0f, 1.0f);
        float d_sky = new Vector2(u, s).DistanceTo((seg_a + (ab * t_ab)));
        if ((d_sky < 18.0f))
        {
            float sky_w = (1.0f - smoothstep(6.0f, 18.0f, d_sky));
            h = lerpf(h, (CaveLayout.MOUNTAIN_SURFACE_OVER_HALL - 0.5f), sky_w);
        }
        return h;
    }

    public static bool is_quad_in_cave_cutout(Vector3 v00, Vector3 v10, Vector3 v01, Vector3 v11)
    {
        float cx = (0.25f * ((((v00.X + v10.X) + v01.X) + v11.X)));
        float cz = (0.25f * ((((v00.Z + v10.Z) + v01.Z) + v11.Z)));
        Vector3 cl = CaveLayout.to_local(new Vector3(cx, 0.0f, cz));
        if (((((cl.X < -235.0f) || (cl.X > 85.0f)) || (cl.Z < -45.0f)) || (cl.Z > 245.0f)))
        {
            return false;
        }
        if ((eval_sky_patch_t(cl.X, cl.Z) < 0.64f))
        {
            return true;
        }
        if ((eval_mouth_patch_t(cl.X, cl.Z) < 0.64f))
        {
            return true;
        }
        return false;
    }

    public static bool is_in_overworld_scatter_exclusion(float wx, float wz, bool is_grass = false)
    {
        Vector3 p = CaveLayout.to_local(new Vector3(wx, 0.0f, wz));
        if (is_grass)
        {
            if ((((p.Z >= -4.0f) && (p.Z <= 10.0f)) && (absf(p.X) < 5.0f)))
            {
                return true;
            }
            if ((((p.Z >= -18.0f) && (p.Z < -4.0f)) && (absf(p.X) < 2.8f)))
            {
                return true;
            }
        }
        else
        {
            float box_half_u = 22.0f;
            float box_s_min = -18.0f;
            float box_s_max = 28.0f;
            if ((((p.Z > box_s_min) && (p.Z < box_s_max)) && (absf(p.X) < box_half_u)))
            {
                return true;
            }
            if (((p.Z >= -38.0f) && (p.Z <= box_s_min)))
            {
                float t_trail = clampf((((box_s_min - p.Z)) / ((box_s_min + 38.0f))), 0.0f, 1.0f);
                float half_w = 9.0f;
                if ((absf(p.X) < half_w))
                {
                    return true;
                }
            }
        }
        if (is_grass)
        {
            if ((eval_sky_patch_t(p.X, p.Z) < 0.68f))
            {
                return true;
            }
        }
        else
        {
            Vector3 sky_c_ex = VVec3(CaveLayout.SKYLIGHT["c"]);
            float ds = new Vector2((p.X - sky_c_ex.X), (p.Z - sky_c_ex.Z)).Length();
            if ((ds < 16.5f))
            {
                return true;
            }
            if (((((p.X > -65.0f) && (p.X < -45.0f)) && (p.Z > 61.0f)) && (p.Z < 77.0f)))
            {
                return true;
            }
        }
        return false;
    }

    public float _sd_karst_segment(float u, float y, float s, int idx9)
    {
        float ax = _seg_data[idx9];
        float ay = _seg_data[(idx9 + 1)];
        float az = _seg_data[(idx9 + 2)];
        float bx = _seg_data[(idx9 + 3)];
        float by = _seg_data[(idx9 + 4)];
        float bz = _seg_data[(idx9 + 5)];
        float hw = _seg_data[(idx9 + 6)];
        float hh = _seg_data[(idx9 + 7)];
        float lean = _seg_data[(idx9 + 8)];
        float abx = (bx - ax);
        float abz = (bz - az);
        float len2 = ((abx * abx) + (abz * abz));
        float t = clampf(((((((u - ax)) * abx) + (((s - az)) * abz))) / maxf(len2, 1e-5f)), 0.0f, 1.0f);
        float px = (ax + (abx * t));
        float py = (ay + (((by - ay)) * t));
        float pz = (az + (abz * t));
        float dx = (u - px);
        float dz = (s - pz);
        float seg_len = sqrt(maxf(len2, 1e-5f));
        float lat = ((((dx * (-abz)) + (dz * abx))) / seg_len);
        float along = maxf(((absf(((dx * abx) + (dz * abz))) / seg_len) - 0.0f), 0.0f);
        float rad_horiz = sqrt(((dx * dx) + (dz * dz)));
        float dy = (y - py);
        float lat_shifted = (lat - (clampf(dy, 0.0f, hh) * lean));
        float eff_horiz = sqrt(((lat_shifted * lat_shifted) + maxf(((rad_horiz * rad_horiz) - (lat * lat)), 0.0f)));
        float nx = (eff_horiz / hw);
        float ny = (maxf(dy, 0.0f) / hh);
        float d_arch = (((sqrt(((nx * nx) + (ny * ny))) - 1.0f)) * minf(hw, hh));
        float dish = (0.35f * ((1.0f - clampf((nx * nx), 0.0f, 1.0f))));
        float d_floor = -((dy + dish));
        float _unused = along;
        return smax(d_arch, d_floor, 0.90f);
    }

    public float _sd_chamber(float u, float y, float s, int idx7)
    {
        float cx = _chamb_data[idx7];
        float cy = _chamb_data[(idx7 + 1)];
        float cz = _chamb_data[(idx7 + 2)];
        float rx = _chamb_data[(idx7 + 3)];
        float rz = _chamb_data[(idx7 + 4)];
        float hh = _chamb_data[(idx7 + 5)];
        float lean = _chamb_data[(idx7 + 6)];
        float dy = (y - cy);
        float du = (((u - cx)) - (clampf(dy, 0.0f, hh) * lean));
        float ds = (s - cz);
        float nh = sqrt(((((du / rx)) * ((du / rx))) + (((ds / rz)) * ((ds / rz)))));
        float scale_r = minf(minf(rx, rz), hh);
        float ny = (maxf(dy, 0.0f) / hh);
        float d_dome = (((sqrt(((nh * nh) + (ny * ny))) - 1.0f)) * scale_r);
        float dish = (0.45f * ((1.0f - clampf((nh * nh), 0.0f, 1.0f))));
        float d_floor = -((dy + dish));
        return smax(d_dome, d_floor, 1.15f);
    }

    public float _sd_crawl_segment(float u, float y, float s, int idx8)
    {
        float ax = _crawl_data[idx8];
        float ay = _crawl_data[(idx8 + 1)];
        float az = _crawl_data[(idx8 + 2)];
        float bx = _crawl_data[(idx8 + 3)];
        float by = _crawl_data[(idx8 + 4)];
        float bz = _crawl_data[(idx8 + 5)];
        float hw = _crawl_data[(idx8 + 6)];
        float hh = _crawl_data[(idx8 + 7)];
        float abx = (bx - ax);
        float abz = (bz - az);
        float len2 = ((abx * abx) + (abz * abz));
        float t = clampf(((((((u - ax)) * abx) + (((s - az)) * abz))) / maxf(len2, 1e-5f)), 0.0f, 1.0f);
        float px = (ax + (abx * t));
        float py = (ay + (((by - ay)) * t));
        float pz = (az + (abz * t));
        float r_xz = sqrt(((((u - px)) * ((u - px))) + (((s - pz)) * ((s - pz)))));
        float dy = (y - py);
        float nx = (r_xz / hw);
        float ny = (maxf((dy - 1.45f), 0.0f) / maxf((hh - 1.45f), 0.5f));
        float d_arch = (((sqrt(((nx * nx) + (ny * ny))) - 1.0f)) * minf(hw, hh));
        return smax(d_arch, -dy, 0.22f);
    }

    public float eval_cave_void_smooth(float u, float y, float s)
    {
        float d = 1e6f;
        for (int i = 0; i < _chamb_count; i++)
        {
            float dc = _sd_chamber(u, y, s, (i * 7));
            d = ((i == 0) ? dc : smin(d, dc, 3.2f));
        }
        for (int i = 0; i < _seg_count; i++)
        {
            float ds = _sd_karst_segment(u, y, s, (i * 9));
            d = smin(d, ds, 2.6f);
        }
        for (int i = 0; i < _alcove_count; i++)
        {
            int b = (i * 6);
            float nx = (((u - _alcove_data[b])) / _alcove_data[(b + 3)]);
            float dy_a = (y - _alcove_data[(b + 1)]);
            float ry_up = _alcove_data[(b + 4)];
            float ry_down = minf((ry_up * 0.34f), 3.4f);
            float ny = (dy_a / (((dy_a >= 0.0f) ? ry_up : ry_down)));
            float nz = (((s - _alcove_data[(b + 2)])) / _alcove_data[(b + 5)]);
            float da = (((sqrt((((nx * nx) + (ny * ny)) + (nz * nz))) - 1.0f)) * minf(_alcove_data[(b + 3)], ry_down));
            d = smin(d, da, 2.2f);
        }
        Vector3 mound_c = VVec3(CaveLayout.MOUND["c"]);
        float md_xz = new Vector2((u - mound_c.X), (s - mound_c.Z)).Length();
        if ((md_xz < 16.5f))
        {
            float mound_top = (mound_c.Y + (VFloat(CaveLayout.MOUND["rise"]) * ((1.0f - smoothstep(0.0f, VFloat(CaveLayout.MOUND["r"]), md_xz)))));
            float d_mound_solid = (y - mound_top);
            d = smax(d, -d_mound_solid, 1.4f);
        }
        Vector3 rub_c = VVec3(CaveLayout.RUBBLE_CREST["c"]);
        float rd_xz = new Vector2((u - rub_c.X), (s - rub_c.Z)).Length();
        float rub_r = VFloat(CaveLayout.RUBBLE_CREST["r"]);
        if ((rd_xz < (rub_r * 1.65f)))
        {
            float t_rub = clampf((rd_xz / rub_r), 0.0f, 1.65f);
            float rub_top = (((rub_c.Y - 0.2f) + (VFloat(CaveLayout.RUBBLE_CREST["rise"]) * ((1.0f - smoothstep(0.0f, 1.0f, minf(t_rub, 1.0f)))))) - (maxf((t_rub - 0.72f), 0.0f) * 5.6f));
            d = smax(d, -((y - rub_top)), 1.35f);
        }
        for (int i = 0; i < _pillar_count; i++)
        {
            int b = (i * 6);
            float px = _pillar_data[b];
            float pz = _pillar_data[(b + 1)];
            float y0 = _pillar_data[(b + 2)];
            float y1 = _pillar_data[(b + 3)];
            float r_bot = _pillar_data[(b + 4)];
            float r_top = _pillar_data[(b + 5)];
            float tv = clampf((((y - y0)) / maxf((y1 - y0), 1.0f)), 0.0f, 1.0f);
            float du_p = (u - px);
            float ds_p = (s - pz);
            float ang = atan2(ds_p, du_p);
            float flute = ((1.0f + (0.14f * sin((((ang * 3.0f) + ((float)(i) * 1.7f)) + (y * 0.06f))))) + (0.08f * cos(((ang * 5.0f) - (y * 0.04f)))));
            float waist = ((lerpf(r_bot, r_top, tv) * ((0.86f + (0.28f * pow((tv - 0.35f), 2.0f))))) * flute);
            float d_pil = (sqrt(((du_p * du_p) + (ds_p * ds_p))) - waist);
            d = smax(d, -d_pil, 2.4f);
        }
        float lw_half = ((CaveLayout.LEDGE_WIDTH * 0.5f) + 0.6f);
        float lh = (CaveLayout.LEDGE_HEADROOM + 0.7f);
        float r_ledge_min = 1e6f;
        float w_ledge_sum = 0.0f;
        float py_ledge_sum = 0.0f;
        for (int i = 0; i < _ledge_count; i++)
        {
            int b = (i * 6);
            float ax = _ledge_data[b];
            float ay = _ledge_data[(b + 1)];
            float az = _ledge_data[(b + 2)];
            float bx = _ledge_data[(b + 3)];
            float by = _ledge_data[(b + 4)];
            float bz = _ledge_data[(b + 5)];
            float abx = (bx - ax);
            float abz = (bz - az);
            float len2 = ((abx * abx) + (abz * abz));
            float t = clampf(((((((u - ax)) * abx) + (((s - az)) * abz))) / maxf(len2, 1e-5f)), 0.0f, 1.0f);
            float px = (ax + (abx * t));
            float py = (ay + (((by - ay)) * t));
            float pz = (az + (abz * t));
            float r_xz = sqrt(((((u - px)) * ((u - px))) + (((s - pz)) * ((s - pz)))));
            r_ledge_min = minf(r_ledge_min, r_xz);
            float w = exp((-clampf(r_xz, 0.0f, 30.0f) * 1.35f));
            w_ledge_sum += w;
            py_ledge_sum += (w * py);
        }
        float py_ledge = (py_ledge_sum / maxf(w_ledge_sum, 1e-8f));
        float shelf_x = (r_ledge_min - lw_half);
        float shelf_y = maxf((y - py_ledge), (((py_ledge - 10.5f)) - y));
        float d_ledge_shelf = maxf(shelf_x, shelf_y);
        float dy_l = (y - py_ledge);
        float nx_l = (r_ledge_min / lw_half);
        float ny_l = (maxf((dy_l - 1.8f), 0.0f) / maxf((lh - 1.8f), 0.5f));
        float dl_arch = (((sqrt(((nx_l * nx_l) + (ny_l * ny_l))) - 1.0f)) * minf(lw_half, lh));
        Vector3 sky_c_lg = VVec3(CaveLayout.SKYLIGHT["c"]);
        float r_sky_lg = new Vector2((u - ((sky_c_lg.X - 0.8f))), (s - sky_c_lg.Z)).Length();
        float roof_cap_y = maxf((py_ledge + 4.8f), lerpf(60.0f, 50.8f, smoothstep(6.2f, 9.2f, r_sky_lg)));
        float d_ledge_air = smax(smax(dl_arch, -dy_l, 0.35f), (y - roof_cap_y), 0.8f);
        d = smax(d, -d_ledge_shelf, 1.05f);
        d = smin(d, d_ledge_air, 0.65f);
        Vector3 pool_c = VVec3(CaveLayout.POOL["c"]);
        float pool_rx = VFloat(CaveLayout.POOL["rx"]);
        float pool_rz = VFloat(CaveLayout.POOL["rz"]);
        float pu = (((u - pool_c.X)) / pool_rx);
        float ps = (((s - pool_c.Z)) / pool_rz);
        float pr = sqrt(((pu * pu) + (ps * ps)));
        if ((pr < 1.25f))
        {
            float pool_bot = pool_c.Y;
            float pool_top = (VFloat(CaveLayout.POOL["water_y"]) + 2.5f);
            float dy_pool = maxf((pool_bot - y), (y - pool_top));
            float d_pool = maxf((((pr - 1.0f)) * pool_rz), dy_pool);
            d = smin(d, d_pool, 1.4f);
        }
        Vector3 lake_c = VVec3(CaveLayout.UNDERGROUND_LAKE["c"]);
        float lake_rx = VFloat(CaveLayout.UNDERGROUND_LAKE["rx"]);
        float lake_rz = VFloat(CaveLayout.UNDERGROUND_LAKE["rz"]);
        float lu = (((u - lake_c.X)) / lake_rx);
        float ls = (((s - lake_c.Z)) / lake_rz);
        float lr_raw = sqrt(((lu * lu) + (ls * ls)));
        if ((lr_raw < 1.78f))
        {
            float lake_theta = atan2(ls, lu);
            float shore_scale = CaveLayout.lake_shore_radius_scale(lake_theta);
            float lr = (lr_raw / shore_scale);
            if ((lr < 1.38f))
            {
                float water_y = VFloat(CaveLayout.UNDERGROUND_LAKE["water_y"]);
                float lake_top = (water_y + 2.8f);
                float shore_floor_y = 7.50f;
                float pen_w = smoothstep(0.95f, 0.55f, shore_scale);
                float shelf_in = lerpf(0.84f, 0.68f, pen_w);
                float shelf_warp = ((0.045f * sin(((u * 0.24f) + (s * 0.19f)))) + (0.032f * cos(((u * 0.17f) - (s * 0.29f)))));
                float t_shore = smoothstep(shelf_in, 1.01f, (lr + (shelf_warp * ((1.0f - smoothstep(0.88f, 1.01f, lr))))));
                float ridge_nw_se = (0.85f * sin((((u * 0.145f) + (s * 0.095f)) + (0.6f * cos((s * 0.07f))))));
                float ridge_cross = (0.58f * cos((((u * 0.115f) - (s * 0.165f)) + (0.5f * sin((u * 0.09f))))));
                float shoal_ripple = ((0.34f * sin(((u * 0.31f) - (s * 0.24f)))) * cos(((u * 0.19f) + (s * 0.27f))));
                float raw_bed = (((3.95f + ridge_nw_se) + ridge_cross) + shoal_ripple);
                raw_bed += (0.24f * sin(((raw_bed * 3.8f) + (0.8f * sin(((u * 0.12f) - (s * 0.10f)))))));
                float d_ese = new Vector2((((u - 25.5f)) / 15.0f), (((s - 180.0f)) / 11.8f)).Length();
                raw_bed -= (1.15f * ((1.0f - smoothstep(0.32f, 1.05f, d_ese))));
                float sh1 = (exp(-new Vector2((((u + 27.5f)) / 5.5f), (((s - 160.5f)) / 4.8f)).LengthSquared()) * 0.95f);
                float sh2 = (exp(-new Vector2((((u - 28.0f)) / 5.2f), (((s - 164.0f)) / 4.6f)).LengthSquared()) * 0.85f);
                raw_bed += (sh1 + sh2);
                Vector3 pit_c = VVec3(CaveLayout.LAKE_ABYSS_PIT["c"]);
                float pit_rx = VFloat(CaveLayout.LAKE_ABYSS_PIT["rx"]);
                float pit_rz = VFloat(CaveLayout.LAKE_ABYSS_PIT["rz"]);
                float pit_yaw = VFloat(CaveLayout.LAKE_ABYSS_PIT["yaw"]);
                float cy_p = cos(pit_yaw);
                float sy_p = sin(pit_yaw);
                float pu_raw = (u - pit_c.X);
                float ps_raw = (s - pit_c.Z);
                float pu_rot = ((((pu_raw * cy_p) + (ps_raw * sy_p))) / pit_rx);
                float ps_rot = ((((-pu_raw * sy_p) + (ps_raw * cy_p))) / pit_rz);
                float pit_ang = atan2(ps_rot, pu_rot);
                float pit_warp = ((1.0f + (0.14f * sin(((pit_ang * 3.0f) + 0.9f)))) + (0.08f * cos(((pit_ang * 5.0f) - 1.4f))));
                float dp_pit = (sqrt(((pu_rot * pu_rot) + (ps_rot * ps_rot))) / pit_warp);
                float pit_w = (((1.0f - smoothstep(0.45f, 1.14f, dp_pit))) * ((1.0f - smoothstep(0.55f, 0.85f, t_shore))));
                float pit_floor = ((pit_c.Y + (0.28f * sin(((u * 0.34f) - (s * 0.27f))))) + (0.16f * cos(((u * 0.52f) + (s * 0.41f)))));
                float lake_bot = lerpf(raw_bed, pit_floor, pit_w);
                lake_bot += ((0.24f * exp(-pow((((dp_pit - 0.90f)) / 0.15f), 2.0f))) * ((1.0f - t_shore)));
                lake_bot = clampf(lake_bot, 1.25f, 5.70f);
                float basin_floor = lerpf(lake_bot, shore_floor_y, t_shore);
                float dy_lake = maxf((basin_floor - y), (y - lake_top));
                float d_lake = maxf(((((lr - 1.22f)) * minf(lake_rx, lake_rz)) * shore_scale), dy_lake);
                d = smin(d, d_lake, 1.4f);
                float clamp_fade = (1.0f - smoothstep(1.20f, 1.34f, lr));
                if ((clamp_fade > 0.001f))
                {
                    float d_shore_bedrock = (((basin_floor - 0.12f)) - y);
                    d = lerpf(d, smax(d, d_shore_bedrock, 0.45f), clamp_fade);
                }
            }
        }
        float stack_u = -17.0f;
        float stack_s = 167.5f;
        float st_du = (u - stack_u);
        float st_ds = (s - stack_s);
        float st_r2 = ((st_du * st_du) + (st_ds * st_ds));
        if ((st_r2 < 120.0f))
        {
            float st_tv = clampf((((y - 2.0f)) / 27.5f), 0.0f, 1.0f);
            float st_ang = atan2(st_ds, st_du);
            float st_flute = ((1.0f + (0.16f * sin((((st_ang * 3.0f) + 1.8f) + (y * 0.08f))))) + (0.09f * cos(((st_ang * 5.0f) - (y * 0.05f)))));
            float st_waist = ((lerpf(4.4f, 5.4f, st_tv) * ((0.80f + (0.34f * pow((st_tv - 0.38f), 2.0f))))) * st_flute);
            float d_stack = (sqrt(st_r2) - st_waist);
            d = smax(d, -d_stack, 2.0f);
        }
        float reef_u = 10.0f;
        float reef_s = 176.0f;
        float rf_du = (u - reef_u);
        float rf_ds = (s - reef_s);
        float rf_r2 = ((rf_du * rf_du) + (rf_ds * rf_ds));
        if ((rf_r2 < 90.0f))
        {
            float rf_ang = atan2(rf_ds, rf_du);
            float rf_rad = (5.2f * (((1.0f + (0.18f * sin(((rf_ang * 3.0f) - 0.7f)))) + (0.10f * cos(((rf_ang * 4.0f) + 1.2f))))));
            float rf_r = sqrt(rf_r2);
            float rf_top = ((8.15f - (2.2f * smoothstep(2.2f, rf_rad, rf_r))) + (0.25f * sin(((u * 0.45f) + (s * 0.35f)))));
            float d_reef_solid = maxf((y - rf_top), (rf_r - rf_rad));
            d = smax(d, -d_reef_solid, 1.15f);
        }
        if ((y > 36.0f))
        {
            Vector3 sky_c_ch = VVec3(CaveLayout.SKYLIGHT["c"]);
            float sky_r = (VFloat(CaveLayout.SKYLIGHT["r"]) + (smoothstep(46.0f, 58.0f, y) * 1.3f));
            float sky_u = ((u - ((sky_c_ch.X - (0.8f * smoothstep(46.0f, 56.0f, y))))) + (((y - 48.0f)) * 0.04f));
            float sky_s = (s - sky_c_ch.Z);
            float d_sky_cyl = maxf((new Vector2(sky_u, sky_s).Length() - sky_r), (38.0f - y));
            d = smin(d, d_sky_cyl, 2.4f);
        }
        float d_crawl = 1e6f;
        for (int i = 0; i < _crawl_count; i++)
        {
            d_crawl = minf(d_crawl, _sd_crawl_segment(u, y, s, (i * 8)));
        }
        d = smin(d, d_crawl, 0.45f);
        float min_bedrock = 0.6f;
        d = smax(d, (min_bedrock - y), 0.8f);
        return d;
    }

    public float dist_to_crawlway(float u, float y, float s)
    {
        float d = 1e6f;
        for (int i = 0; i < _crawl_count; i++)
        {
            d = minf(d, _sd_crawl_segment(u, y, s, (i * 8)));
        }
        return d;
    }

    public float dist_to_ledge_air(float u, float y, float s)
    {
        float lw_half = ((CaveLayout.LEDGE_WIDTH * 0.5f) + 0.6f);
        float lh = (CaveLayout.LEDGE_HEADROOM + 0.7f);
        float r_ledge_min = 1e6f;
        float w_ledge_sum = 0.0f;
        float py_ledge_sum = 0.0f;
        for (int i = 0; i < _ledge_count; i++)
        {
            int b = (i * 6);
            float ax = _ledge_data[b];
            float ay = _ledge_data[(b + 1)];
            float az = _ledge_data[(b + 2)];
            float bx = _ledge_data[(b + 3)];
            float by = _ledge_data[(b + 4)];
            float bz = _ledge_data[(b + 5)];
            float abx = (bx - ax);
            float abz = (bz - az);
            float len2 = ((abx * abx) + (abz * abz));
            float t = clampf(((((((u - ax)) * abx) + (((s - az)) * abz))) / maxf(len2, 1e-5f)), 0.0f, 1.0f);
            float px = (ax + (abx * t));
            float py = (ay + (((by - ay)) * t));
            float pz = (az + (abz * t));
            float r_xz = sqrt(((((u - px)) * ((u - px))) + (((s - pz)) * ((s - pz)))));
            r_ledge_min = minf(r_ledge_min, r_xz);
            float w = exp((-clampf(r_xz, 0.0f, 30.0f) * 1.35f));
            w_ledge_sum += w;
            py_ledge_sum += (w * py);
        }
        float py_ledge = (py_ledge_sum / maxf(w_ledge_sum, 1e-8f));
        float dy_l = (y - py_ledge);
        float nx_l = (r_ledge_min / lw_half);
        float ny_l = (maxf((dy_l - 1.8f), 0.0f) / maxf((lh - 1.8f), 0.5f));
        float dl_arch = (((sqrt(((nx_l * nx_l) + (ny_l * ny_l))) - 1.0f)) * minf(lw_half, lh));
        return smax(dl_arch, -dy_l, 0.35f);
    }

    public static float eval_mouth_patch_t(float u, float s)
    {
        float du = (absf(u) / 16.5f);
        float ds = (absf((s - 3.5f)) / 13.5f);
        float warp = ((0.025f * sin(((u * 0.23f) + (s * 0.17f)))) + (0.015f * cos(((u * 0.37f) - (s * 0.29f)))));
        return (pow((((du * du) * du) + ((ds * ds) * ds)), (1.0f / 3.0f)) + warp);
    }

    public static float eval_sky_patch_t(float u, float s)
    {
        Vector3 sky_c_pt = VVec3(CaveLayout.SKYLIGHT["c"]);
        float d_sky = (new Vector2((u - ((sky_c_pt.X - 0.8f))), (s - sky_c_pt.Z)).Length() / 18.0f);
        float d_exit = (new Vector2((u - (-52.8f)), (s - 70.2f)).Length() / 11.4f);
        return minf(d_sky, d_exit);
    }

    public static float eval_surface_patch_t(float u, float s)
    {
        return minf(eval_mouth_patch_t(u, s), eval_sky_patch_t(u, s));
    }

    public float eval_sdf_full(float u, float y, float s, float karst_h)
    {
        float d_cave = eval_cave_void_smooth(u, y, s);
        float sky_pt = eval_sky_patch_t(u, s);
        float mouth_pt = eval_mouth_patch_t(u, s);
        float patch_t = minf(mouth_pt, sky_pt);
        float rim_collar = ((0.06f * smoothstep(0.50f, 0.58f, patch_t)) * ((1.0f - smoothstep(0.74f, 0.84f, patch_t))));
        float skirt_drop = ((smoothstep(0.76f, 0.98f, patch_t) * 3.80f) - rim_collar);
        float d_sky_air = (((karst_h - skirt_drop)) - y);
        if ((((sky_pt >= 0.56f) && (sky_pt < 1.35f)) && (y > 44.0f)))
        {
            float seal_w = (smoothstep(0.56f, 0.66f, sky_pt) * ((1.0f - smoothstep(1.10f, 1.35f, sky_pt))));
            float thick = lerpf(0.35f, 2.6f, smoothstep(0.56f, 0.72f, sky_pt));
            float seal_y = (((karst_h - skirt_drop)) - thick);
            float d_sealed = smax(d_cave, (y - seal_y), 0.55f);
            d_cave = lerpf(d_cave, d_sealed, seal_w);
        }
        float mouth_floor_w = (((1.0f - smoothstep(-1.5f, 2.5f, s))) * ((1.0f - smoothstep(28.0f, 30.5f, y))));
        float mouth_rim_w = (smoothstep(0.45f, 0.58f, mouth_pt) * ((1.0f - smoothstep(0.78f, 0.94f, mouth_pt))));
        float sky_rim_w = (smoothstep(44.0f, 51.0f, y) * ((1.0f - smoothstep(0.78f, 0.94f, sky_pt))));
        float k_union = lerpf(2.0f, 0.18f, maxf(maxf(mouth_floor_w, mouth_rim_w), (sky_rim_w * 0.94f)));
        float d = smin(d_cave, d_sky_air, k_union);
        if ((absf(d) > 3.2f))
        {
            return d;
        }
        float dc = dist_to_crawlway(u, y, s);
        float crawl_calm = smoothstep(-0.2f, 1.8f, dc);
        if ((crawl_calm <= 0.01f))
        {
            return d;
        }
        float dl = dist_to_ledge_air(u, y, s);
        float ledge_calm = (0.22f + (0.78f * smoothstep(-0.3f, 2.2f, dl)));
        float d_cave_up = eval_cave_void_smooth(u, (y + 0.8f), s);
        float d_sky_up = (((karst_h - skirt_drop)) - ((y + 0.8f)));
        float d_up = smin(d_cave_up, d_sky_up, 2.0f);
        float up_grad = clampf((((d - d_up)) / 0.8f), -1.0f, 1.0f);
        float sub_lake = ((smoothstep(6.05f, 5.05f, y) * smoothstep(128.0f, 138.0f, s)) * smoothstep(-58.0f, -48.0f, u));
        float floor_atten = lerpf(0.88f, 0.42f, sub_lake);
        float lake_ceil_calm = (1.0f - (((0.85f * smoothstep(10.0f, 13.8f, y)) * smoothstep(128.0f, 138.0f, s)) * smoothstep(-62.0f, -52.0f, u)));
        float rim_calm = (1.0f - ((smoothstep(0.48f, 0.62f, patch_t) * ((1.0f - smoothstep(0.80f, 0.94f, patch_t)))) * smoothstep(0.0f, 0.30f, up_grad)));
        float wall_ceil_weight = ((((1.0f - (floor_atten * smoothstep(0.30f, 0.80f, up_grad)))) * rim_calm) * lake_ceil_calm);
        float n_mac = _noise_macro.GetNoise3D((u * 1.1f), (y * 1.35f), (s * 1.1f));
        float n_frac = _noise_fracture.GetNoise3D((u * 0.9f), (y * 1.15f), (s * 0.9f));
        float strata = (sin(((((y * 0.85f) + (n_mac * 2.2f)) + (u * 0.10f)) - (s * 0.08f))) * ((0.12f + (0.12f * sub_lake))));
        float disp = (((((((n_mac * 1.15f) + (((n_frac - 0.5f)) * ((0.55f + (0.30f * sub_lake))))) + strata)) * wall_ceil_weight) * crawl_calm) * ledge_calm);
        if (((((up_grad > 0.15f) && (((mouth_pt < 0.90f) || (((sky_pt < 0.90f) && (y > 44.0f)))))) && (patch_t > 0.50f)) && (sub_lake < 0.05f)))
        {
            disp = clampf(disp, -0.05f, (-0.01f * smoothstep(0.52f, 0.72f, patch_t)));
        }
        return (d + disp);
    }
}
