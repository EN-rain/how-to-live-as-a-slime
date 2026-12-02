using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class RenderCaveLayout : SceneTree
{
    public const float PX_PER_M = 5.0f;
    public const float U_MIN = -105.0f;
    public const float U_MAX = 25.0f;
    public const float S_MIN = -22.0f;
    public const float S_MAX = 112.0f;
    public const float Y_LO = 14.0f;
    public const float Y_HI = 28.0f;

    public RenderCaveLayout()
    {
        _render_top_down("res://cave_layout_map.png");
        _render_profile("res://cave_layout_profile.png");
        Quit(0);
    }

    public GDict _sample(float u, float s)
    {
        GDict best = new GDict { { "inside", false }, { "floor", 0.0f }, { "ceil", 0.0f }, { "kind", "" }, { "score", 1e9f } };
        foreach (Variant _it1 in CaveLayout.TUNNELS.Keys)
        {
            string name = VStr(_it1);
            GArray nodes = VArr(CaveLayout.TUNNELS[name]);
            for (int i = 0; i < (nodes.Count - 1); i++)
            {
                GDict a = VDict(nodes[i]);
                GDict b = VDict(nodes[(i + 1)]);
                Vector3 ap = VVec3(a["p"]);
                Vector3 bp = VVec3(b["p"]);
                Vector2 pa = new Vector2(ap.X, ap.Z);
                Vector2 pb = new Vector2(bp.X, bp.Z);
                Vector2 ab = (pb - pa);
                float t = clampf((((new Vector2(u, s) - pa)).Dot(ab) / maxf(ab.LengthSquared(), 1e-6f)), 0.0f, 1.0f);
                float d = new Vector2(u, s).DistanceTo((pa + (ab * t)));
                float half_w = (lerpf(VFloat(a["w"]), VFloat(b["w"]), t) * 0.5f);
                float score = (d / half_w);
                if (((score < 1.0f) && (score < VFloat(best["score"]))))
                {
                    float fy = lerpf(ap.Y, bp.Y, t);
                    best = new GDict { { "inside", true }, { "floor", fy }, { "ceil", (fy + lerpf(VFloat(a["h"]), VFloat(b["h"]), t)) }, { "kind", name }, { "score", score } };
                }
            }
        }
        foreach (Variant _it2 in CaveLayout.CHAMBERS.Keys)
        {
            string name = VStr(_it2);
            GDict c = VDict(CaveLayout.CHAMBERS[name]);
            Vector3 cc = VVec3(c["c"]);
            float nu = (((u - cc.X)) / VFloat(c["rx"]));
            float ns = (((s - cc.Z)) / VFloat(c["rz"]));
            float score = sqrt(((nu * nu) + (ns * ns)));
            if (((score < 1.0f) && (score < VFloat(best["score"]))))
            {
                float dome = sqrt(maxf((1.0f - (score * score)), 0.0f));
                best = new GDict { { "inside", true }, { "floor", cc.Y }, { "ceil", (cc.Y + (VFloat(c["h"]) * dome)) }, { "kind", name }, { "score", score } };
            }
        }
        if (VBool(best["inside"]))
        {
            float bf = ((VFloat(best["floor"]) + _bump(u, s, CaveLayout.MOUND)) + _bump(u, s, CaveLayout.RUBBLE_CREST));
            GDict p = CaveLayout.POOL;
            Vector3 pc = VVec3(p["c"]);
            float pn = new Vector2((((u - pc.X)) / VFloat(p["rx"])), (((s - pc.Z)) / VFloat(p["rz"]))).Length();
            if ((pn < 1.0f))
            {
                bf = lerpf(pc.Y, bf, smoothstep(0.55f, 1.0f, pn));
                best["water"] = true;
            }
            best["floor"] = bf;
        }
        return best;
    }

    public float _bump(float u, float s, GDict f)
    {
        Vector3 fc = VVec3(f["c"]);
        float d = (new Vector2((u - fc.X), (s - fc.Z)).Length() / VFloat(f["r"]));
        return (VFloat(f["rise"]) * ((1.0f - smoothstep(0.0f, 1.0f, d))));
    }

    public Vector2I _to_px(float u, float s, int h)
    {
        return new Vector2I((int)((((u - U_MIN)) * PX_PER_M)), ((h - 1) - (int)((((s - S_MIN)) * PX_PER_M))));
    }

    public void _render_top_down(string path)
    {
        int w = (int)((((U_MAX - U_MIN)) * PX_PER_M));
        int h = (int)((((S_MAX - S_MIN)) * PX_PER_M));
        Image img = Image.Create(w, h, false, Image.Format.Rgb8);
        var inside = new List<byte>();
        ResizeList(inside, (w * h));
        for (int py = 0; py < h; py++)
        {
            float s = (S_MIN + ((float)(((h - 1) - py)) / PX_PER_M));
            for (int px = 0; px < w; px++)
            {
                float u = (U_MIN + ((float)(px) / PX_PER_M));
                GDict smp = _sample(u, s);
                Color col = new Color(0.12f, 0.11f, 0.10f);
                if (VBool(smp["inside"]))
                {
                    inside[((py * w) + px)] = (byte)(1);
                    float s_floor = VFloat(smp["floor"]);
                    float t = clampf((((s_floor - Y_LO)) / ((Y_HI - Y_LO))), 0.0f, 1.0f);
                    col = new Color(0.20f, 0.36f, 0.40f).Lerp(new Color(0.86f, 0.76f, 0.52f), t);
                    if ((str(smp["kind"]) == "split_crawlway"))
                    {
                        col = (((((px + py)) % 6) < 3) ? new Color(0.85f, 0.35f, 0.70f) : col);
                    }
                    if (DBool(smp, "water", false))
                    {
                        col = new Color(0.22f, 0.62f, 0.70f);
                    }
                    if ((fmod(s_floor, 2.0f) < 0.12f))
                    {
                        col = col.Darkened(0.25f);
                    }
                }
                else if ((s < 0.0f))
                {
                    col = new Color(0.30f, 0.48f, 0.24f);
                }
                img.SetPixel(px, py, col);
            }
        }
        for (int py = 1; py < (h - 1); py++)
        {
            for (int px = 1; px < (w - 1); px++)
            {
                if (((inside[((py * w) + px)] == 1) && (((((inside[(((py * w) + px) - 1)] == 0) || (inside[(((py * w) + px) + 1)] == 0)) || (inside[((((py - 1)) * w) + px)] == 0)) || (inside[((((py + 1)) * w) + px)] == 0)))))
                {
                    img.SetPixel(px, py, new Color(0.02f, 0.02f, 0.02f));
                }
            }
        }
        for (int gu = (int)(U_MIN); gu < ((int)(U_MAX) + 1); gu += 10)
        {
            for (int py = 0; py < h; py += 4)
            {
                Vector2I p = _to_px((float)(gu), 0.0f, h);
                img.SetPixel(clampi(p.X, 0, (w - 1)), py, img.GetPixel(clampi(p.X, 0, (w - 1)), py).Lightened(0.12f));
            }
        }
        for (int i = 0; i < (CaveLayout.LEDGE_ROUTE.Count - 1); i++)
        {
            _line(img, VVec3(CaveLayout.LEDGE_ROUTE[i]), VVec3(CaveLayout.LEDGE_ROUTE[(i + 1)]), new Color(1.0f, 0.55f, 0.10f), 3, h);
        }
        Vector3 sky_c = VVec3(CaveLayout.SKYLIGHT["c"]);
        _ring(img, new Vector2(sky_c.X, sky_c.Z), VFloat(CaveLayout.SKYLIGHT["r"]), new Color(1.0f, 0.92f, 0.35f), h);
        _dot(img, new Vector2(CaveLayout.WATERFALL.X, CaveLayout.WATERFALL.Z), 1.4f, new Color(1, 1, 1), h);
        _dot(img, new Vector2(CaveLayout.SPAWN.X, CaveLayout.SPAWN.Z), 1.6f, new Color(0.95f, 0.15f, 0.15f), h);
        _line(img, CaveLayout.SPAWN, CaveLayout.SPAWN.Lerp(CaveLayout.SPAWN_LOOK_AT, 0.35f), new Color(0.95f, 0.15f, 0.15f), 2, h);
        _dot(img, new Vector2(0.0f, 0.0f), 1.6f, new Color(0.2f, 0.95f, 0.3f), h);
        img.SavePng(path);
        print("Saved ", path, " (", w, "x", h, ")");
    }

    public void _dot(Image img, Vector2 c, float r_m, Color col, int h)
    {
        Vector2I cp = _to_px(c.X, c.Y, h);
        int r = (int)((r_m * PX_PER_M));
        for (int dy = -r; dy < (r + 1); dy++)
        {
            for (int dx = -r; dx < (r + 1); dx++)
            {
                if ((((dx * dx) + (dy * dy)) <= (r * r)))
                {
                    int x = (cp.X + dx);
                    int y = (cp.Y + dy);
                    if (((((x >= 0) && (y >= 0)) && (x < img.GetWidth())) && (y < img.GetHeight())))
                    {
                        img.SetPixel(x, y, col);
                    }
                }
            }
        }
    }

    public void _ring(Image img, Vector2 c, float r_m, Color col, int h)
    {
        for (int i = 0; i < 180; i++)
        {
            float a = (((float)(i) / 180.0f) * TAU);
            _dot(img, (c + (new Vector2(cos(a), sin(a)) * r_m)), 0.25f, col, h);
        }
    }

    public void _line(Image img, Vector3 a, Vector3 b, Color col, int thick, int h)
    {
        int steps = ((int)(((a.DistanceTo(b) * PX_PER_M) * 1.5f)) + 1);
        for (int i = 0; i < (steps + 1); i++)
        {
            Vector3 p = a.Lerp(b, ((float)(i) / (float)(steps)));
            _dot(img, new Vector2(p.X, p.Z), (((float)(thick) * 0.5f) / PX_PER_M), col, h);
        }
    }

    public GArray _route_points()
    {
        GArray pts = new GArray();
        foreach (Variant _it3 in CaveLayout.MAIN_ROUTE)
        {
            string item = VStr(_it3);
            if (item.StartsWith("@"))
            {
                GDict c = VDict(CaveLayout.CHAMBERS[item.Substring(1)]);
                Vector3 cc = VVec3(c["c"]);
                pts.Add(new Vector3(cc.X, 0.0f, cc.Z));
            }
            else
            {
                foreach (Variant _it4 in VArr(CaveLayout.TUNNELS[item]))
                {
                    GDict n = VDict(_it4);
                    pts.Add(VVec3(n["p"]));
                }
            }
        }
        return pts;
    }

    public void _render_profile(string path)
    {
        int w = 1100;
        int h = 420;
        float y_min = 10.0f;
        float y_max = 64.0f;
        Image img = Image.Create(w, h, false, Image.Format.Rgb8);
        img.Fill(new Color(0.12f, 0.11f, 0.10f));
        GArray pts = _route_points();
        GArray samples = new GArray();
        float total = 0.0f;
        Vector3 sky_c_prof = VVec3(CaveLayout.SKYLIGHT["c"]);
        float sky_r_prof = VFloat(CaveLayout.SKYLIGHT["r"]);
        for (int i = 0; i < (pts.Count - 1); i++)
        {
            Vector3 a = VVec3(pts[i]);
            Vector3 b = VVec3(pts[(i + 1)]);
            float seg = new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z));
            int n = maxi((int)((seg * 2.0f)), 1);
            for (int k = 0; k < n; k++)
            {
                float t = ((float)(k) / (float)(n));
                float u = lerpf(a.X, b.X, t);
                float s = lerpf(a.Z, b.Z, t);
                GDict smp = _sample(u, s);
                if ((new Vector2((u - sky_c_prof.X), (s - sky_c_prof.Z)).Length() < (sky_r_prof + 2.5f)))
                {
                    smp["skylight"] = true;
                }
                samples.Add(new GDict { { "d", (total + (seg * t)) }, { "smp", smp } });
            }
            total += seg;
        }
        foreach (Variant _it5 in samples)
        {
            GDict e = VDict(_it5);
            int x = (int)(((VFloat(e["d"]) / total) * (float)((w - 1))));
            GDict smp = VDict(e["smp"]);
            if (!(VBool(smp["inside"])))
            {
                continue;
            }
            float s_floor = VFloat(smp["floor"]);
            float s_ceil = VFloat(smp["ceil"]);
            if (DBool(smp, "skylight", false))
            {
                s_ceil = y_max;
            }
            int fy = (int)((((1.0f - (((s_floor - y_min)) / ((y_max - y_min))))) * (float)((h - 1))));
            int cy = (int)((((1.0f - (((s_ceil - y_min)) / ((y_max - y_min))))) * (float)((h - 1))));
            Color air_col = (DBool(smp, "skylight", false) ? new Color(0.55f, 0.62f, 0.58f) : new Color(0.30f, 0.34f, 0.38f));
            for (int y = clampi(cy, 0, (h - 1)); y < clampi(fy, 0, (h - 1)); y++)
            {
                img.SetPixel(x, y, air_col);
            }
            for (int y = clampi(fy, 0, (h - 1)); y < mini((fy + 3), h); y++)
            {
                img.SetPixel(x, y, new Color(0.86f, 0.76f, 0.52f));
            }
            if (DBool(smp, "water", false))
            {
                int wy = (int)((((1.0f - (((VFloat(CaveLayout.POOL["water_y"]) - y_min)) / ((y_max - y_min))))) * (float)((h - 1))));
                for (int y = clampi(wy, 0, (h - 1)); y < clampi(fy, 0, (h - 1)); y++)
                {
                    img.SetPixel(x, y, new Color(0.22f, 0.62f, 0.70f));
                }
            }
        }
        int my = (int)((((1.0f - (((CaveLayout.MOUNTAIN_SURFACE_OVER_HALL - y_min)) / ((y_max - y_min))))) * (float)((h - 1))));
        for (int x = 0; x < w; x += 3)
        {
            img.SetPixel(x, my, new Color(0.35f, 0.70f, 0.30f));
        }
        for (int gy = 10; gy < 65; gy += 10)
        {
            int py = (int)((((1.0f - ((((float)(gy) - y_min)) / ((y_max - y_min))))) * (float)((h - 1))));
            for (int x = 0; x < w; x += 8)
            {
                img.SetPixel(x, clampi(py, 0, (h - 1)), new Color(0.25f, 0.24f, 0.22f));
            }
        }
        img.SavePng(path);
        print("Saved ", path, Format(" route length = %.1f m", total));
    }
}
