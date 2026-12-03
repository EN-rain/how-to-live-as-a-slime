using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WildlifeHabitatMap : RefCounted
{
    public const float CANOPY_CELL_SIZE = 20.0f;
    public GDict _tree_grid = new GDict();
    public Node _terrain = null;
    public Vector2 _village_center = new Vector2(590.0f, 2200.0f);
    public Vector2 _dock_shore = new Vector2(656.6f, 2448.0f);
    public Image _weight_mask_img = null;
    public Rect2 _weight_mask_bounds = new Rect2(-900.0f, -400.0f, 1800.0f, 3000.0f);

    public void build_from_terrain(Node terrain, Vector2 village_center, Vector2 dock_shore, Texture2D weight_mask_override = null)
    {
        _terrain = terrain;
        _village_center = village_center;
        _dock_shore = dock_shore;
        _tree_grid.Clear();
        _weight_mask_img = null;
        if ((weight_mask_override != null))
        {
            Image img = weight_mask_override.GetImage();
            if (((img != null) && !(img.IsEmpty())))
            {
                _weight_mask_img = img;
            }
        }
        if (((terrain != null) && (terrain.Get("_cached_tree_data").VariantType != Variant.Type.Nil)))
        {
            GArray tdata = VArr(terrain.Get("_cached_tree_data"));
            foreach (Variant rec in tdata)
            {
                if (((rec.VariantType == Variant.Type.Dictionary) && VDict(rec).ContainsKey("position")))
                {
                    Vector3 p = VVec3(VDict(rec)["position"]);
                    Vector2I cell = new Vector2I(floori((p.X / CANOPY_CELL_SIZE)), floori((p.Z / CANOPY_CELL_SIZE)));
                    _tree_grid[cell] = ((int)(DInt(_tree_grid, cell, 0)) + 1);
                }
            }
        }
    }

    public Vector4 _sample_surface(float x, float z)
    {
        if (((_terrain != null) && _terrain.HasMethod("sample_surface_exact")))
        {
            return (Vector4)_terrain.Call("sample_surface_exact", x, z);
        }
        float y = 22.0f;
        if (((_terrain != null) && _terrain.HasMethod("sample_height")))
        {
            y = VFloat(_terrain.Call("sample_height", x, z));
        }
        return new Vector4(0.0f, 1.0f, 0.0f, y);
    }

    public float _sample_grass_density(float x, float z)
    {
        if (((_terrain != null) && _terrain.HasMethod("sample_grass_density")))
        {
            return clampf(VFloat(_terrain.Call("sample_grass_density", x, z)), 0.0f, 1.0f);
        }
        return 0.75f;
    }

    public float sample_canopy_weight(float x, float z)
    {
        int cx = floori((x / CANOPY_CELL_SIZE));
        int cz = floori((z / CANOPY_CELL_SIZE));
        float weighted_trees = 0.0f;
        for (int ox = -1; ox < 2; ox++)
        {
            for (int oz = -1; oz < 2; oz++)
            {
                int cnt = (int)(DInt(_tree_grid, new Vector2I((cx + ox), (cz + oz)), 0));
                if ((cnt > 0))
                {
                    float w = ((((ox == 0) && (oz == 0))) ? 1.0f : (((((ox == 0) || (oz == 0))) ? 0.55f : 0.30f)));
                    weighted_trees += ((float)(cnt) * w);
                }
            }
        }
        return clampf((weighted_trees / 6.5f), 0.0f, 1.0f);
    }

    public float _sample_override_weight(float x, float z, int channel)
    {
        if ((_weight_mask_img == null))
        {
            return 1.0f;
        }
        float u = clampf((((x - _weight_mask_bounds.Position.X)) / maxf(1.0f, _weight_mask_bounds.Size.X)), 0.0f, 1.0f);
        float v = clampf((((z - _weight_mask_bounds.Position.Y)) / maxf(1.0f, _weight_mask_bounds.Size.Y)), 0.0f, 1.0f);
        int px = clampi((int)(round((u * (float)((_weight_mask_img.GetWidth() - 1))))), 0, (_weight_mask_img.GetWidth() - 1));
        int py = clampi((int)(round((v * (float)((_weight_mask_img.GetHeight() - 1))))), 0, (_weight_mask_img.GetHeight() - 1));
        Color c = _weight_mask_img.GetPixel(px, py);
        int _m1 = channel;
        if (_m1 == 0)
        {
            return c.R;
        }
        else if (_m1 == 1)
        {
            return c.G;
        }
        else if (_m1 == 2)
        {
            return c.B;
        }
        else
        {
            return c.A;
        }
    }

    public bool _is_blocked_for_wildlife(float x, float z, bool allow_village = false, bool allow_shore = false)
    {
        Vector2 p = new Vector2(x, z);
        if (((((x > -19.0f) && (x < 21.0f)) && (z > -19.0f)) && (z < 16.0f)))
        {
            return true;
        }
        if ((WorldLandmarks.min_dist_to_world_road(x, z) < 6.8f))
        {
            return true;
        }
        if ((((_terrain != null) && _terrain.HasMethod("is_point_in_cave_cutout")) && VBool(_terrain.Call("is_point_in_cave_cutout", x, z))))
        {
            return true;
        }
        if (CaveSystem.is_in_portal_scatter_exclusion(x, z, false))
        {
            return true;
        }
        if ((!(allow_village) && VillageBuilder.is_in_village_exclusion(x, z, false)))
        {
            return true;
        }
        if ((p.DistanceTo(WorldLandmarks.WOLF_CRAG_CENTER) < 46.0f))
        {
            return true;
        }
        if ((p.DistanceTo(WorldLandmarks.SPIDER_FOREST_CENTER) < 76.0f))
        {
            return true;
        }
        if ((p.DistanceTo(WorldLandmarks.SKEL_CAVE_MOUTH) < 52.0f))
        {
            return true;
        }
        if ((!(allow_shore) && (p.DistanceTo(new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 42.0f))) < 68.0f)))
        {
            return true;
        }
        if ((allow_shore && (p.DistanceTo(new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 38.0f))) < 46.0f)))
        {
            return true;
        }
        return false;
    }

    public float evaluate_habitat_weight(float x, float z, string channel)
    {
        bool allow_village = ((channel == "village_yard"));
        bool allow_shore = ((channel == "wetland_shore"));
        if (_is_blocked_for_wildlife(x, z, allow_village, allow_shore))
        {
            return 0.0f;
        }
        Vector4 surf = _sample_surface(x, z);
        float ny = surf.Y;
        float y = surf.W;
        if ((ny < 0.85f))
        {
            return 0.0f;
        }
        float flatness = clampf((((ny - 0.85f)) / 0.14f), 0.0f, 1.0f);
        float canopy = sample_canopy_weight(x, z);
        float grass_d = _sample_grass_density(x, z);
        Vector2 p = new Vector2(x, z);
        string _m2 = channel;
        if (_m2 == "meadow_glade")
        {
            if (((y < 6.5f) || (y > 78.0f)))
            {
                return 0.0f;
            }
            float open_w = clampf((1.0f - (canopy * 1.15f)), 0.0f, 1.0f);
            float basin_w = (1.0f + (0.35f * ((1.0f - smoothstep(25.0f, 145.0f, p.Length())))));
            float w = (((open_w * lerpf(0.45f, 1.0f, grass_d)) * flatness) * basin_w);
            return clampf((w * _sample_override_weight(x, z, 0)), 0.0f, 1.0f);
        }
        else if (_m2 == "dense_canopy")
        {
            if ((((y < 7.0f) || (y > 84.0f)) || (canopy < 0.25f)))
            {
                return 0.0f;
            }
            float grove_w = smoothstep(0.25f, 0.85f, canopy);
            float w = (grove_w * lerpf(0.65f, 1.0f, flatness));
            return clampf((w * _sample_override_weight(x, z, 1)), 0.0f, 1.0f);
        }
        else if (_m2 == "forest_ecotone")
        {
            if (((y < 6.5f) || (y > 82.0f)))
            {
                return 0.0f;
            }
            float ecotone = clampf((1.0f - (absf((canopy - 0.45f)) / 0.48f)), 0.0f, 1.0f);
            float w = ((ecotone * lerpf(0.55f, 1.0f, grass_d)) * flatness);
            return clampf((w * _sample_override_weight(x, z, 2)), 0.0f, 1.0f);
        }
        else if (_m2 == "wetland_shore")
        {
            Vector2 swamp_c = new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f));
            float d_swamp = p.DistanceTo(swamp_c);
            float swamp_bank = 0.0f;
            if (((((d_swamp >= 48.0f) && (d_swamp <= 115.0f)) && (y >= (WorldLandmarks.RAT_SWAMP_WATER_Y - 0.10f))) && (y <= (WorldLandmarks.RAT_SWAMP_WATER_Y + 3.2f))))
            {
                swamp_bank = (((1.0f - smoothstep(55.0f, 112.0f, d_swamp))) * ((1.0f - smoothstep(0.4f, 3.0f, absf((y - ((WorldLandmarks.RAT_SWAMP_WATER_Y + 0.55f))))))));
            }
            float d_cove = p.DistanceTo(_dock_shore);
            float cove_bank = 0.0f;
            if (((((d_cove >= 14.0f) && (d_cove <= 125.0f)) && (y >= 0.85f)) && (y <= 8.4f)))
            {
                cove_bank = (((1.0f - smoothstep(22.0f, 120.0f, d_cove))) * ((1.0f - smoothstep(1.2f, 5.2f, absf((y - 2.6f))))));
            }
            return clampf(((maxf(swamp_bank, cove_bank) * flatness) * _sample_override_weight(x, z, 3)), 0.0f, 1.0f);
        }
        else if (_m2 == "village_yard")
        {
            float d_v = p.DistanceTo(_village_center);
            if (((d_v > 125.0f) || (y < 6.0f)))
            {
                return 0.0f;
            }
            Vector2 rel = (p - _village_center);
            bool on_avenue = ((((absf(rel.X) < 6.5f) && (absf(rel.Y) < 82.0f))) || (((absf(rel.Y) < 6.5f) && (absf(rel.X) < 90.0f))));
            if (on_avenue)
            {
                return 0.0f;
            }
            float yard_w = (1.0f - smoothstep(75.0f, 125.0f, d_v));
            return clampf((yard_w * flatness), 0.0f, 1.0f);
        }
        return 0.0f;
    }

    public List<GDict> select_habitat_peaks(GArray zones, string channel, float grid_step, float min_weight, float min_spacing, int max_peaks, List<Vector2> occupied_peaks) =>
        SelectHabitatPeaks(zones, channel, grid_step, min_weight, min_spacing, max_peaks, occupied_peaks, null).GetAwaiter().GetResult();

    private async Task<List<GDict>> SelectHabitatPeaks(GArray zones, string channel, float grid_step, float min_weight, float min_spacing, int max_peaks, List<Vector2> occupied_peaks, DesktopWorldBoot boot)
    {
        List<GDict> candidates = new List<GDict>();
        foreach (Variant z_def in zones)
        {
            Vector2 center = VVec2(VArr(z_def)[0]);
            float radius = VFloat(VArr(z_def)[1]);
            float r2 = (radius * radius);
            int steps = (int)(ceil((radius / grid_step)));
            for (int gx = -steps; gx < (steps + 1); gx++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                for (int gz = -steps; gz < (steps + 1); gz++)
                {
                    Vector2 off = new Vector2(((float)(gx) * grid_step), ((float)(gz) * grid_step));
                    if ((off.LengthSquared() > r2))
                    {
                        continue;
                    }
                    float px = (center.X + off.X);
                    float pz = (center.Y + off.Y);
                    float w = evaluate_habitat_weight(px, pz, channel);
                    if ((w >= min_weight))
                    {
                        candidates.Add(new GDict { { "xz", new Vector2(px, pz) }, { "weight", w } });
                    }
                }
            }
        }
        candidates.sort_custom((GDict a, GDict b) => { float wa = VFloat(a["weight"]); float wb = VFloat(b["weight"]); if ((absf((wa - wb)) > 0.0005f)) { return (wa > wb); } Vector2 pa = VVec2(a["xz"]); Vector2 pb = VVec2(b["xz"]); if (!(is_equal_approx(pa.X, pb.X))) { return (pa.X < pb.X); } return (pa.Y < pb.Y); });
        List<GDict> chosen = new List<GDict>();
        float sp_sq = (min_spacing * min_spacing);
        foreach (GDict cand in candidates)
        {
            if ((chosen.Count >= max_peaks))
            {
                break;
            }
            Vector2 pt = VVec2(cand["xz"]);
            bool ok = true;
            foreach (GDict ex in chosen)
            {
                if ((pt.DistanceSquaredTo(VVec2(ex["xz"])) < sp_sq))
                {
                    ok = false;
                    break;
                }
            }
            if (ok)
            {
                foreach (Vector2 occ in occupied_peaks)
                {
                    if ((pt.DistanceSquaredTo(occ) < (((min_spacing * 0.45f)) * ((min_spacing * 0.45f)))))
                    {
                        ok = false;
                        break;
                    }
                }
            }
            if (ok)
            {
                chosen.Add(cand);
                occupied_peaks.Add(pt);
            }
        }
        return chosen;
    }

    public List<GDict> generate_wildlife_spawns() => GenerateWildlifeSpawns(null).GetAwaiter().GetResult();

    internal async Task<List<GDict>> GenerateWildlifeSpawns(DesktopWorldBoot boot)
    {
        List<GDict> spawns = new List<GDict>();
        List<Vector2> occupied = new List<Vector2>();
        GArray central_zones = new GArray { new GArray { new Vector2(0.0f, 0.0f), 115.0f }, new GArray { new Vector2(-68.0f, 60.0f), 75.0f }, new GArray { new Vector2(115.0f, 50.0f), 80.0f } };
        GArray broad_forest_zones = new GArray { new GArray { new Vector2(0.0f, 0.0f), 150.0f }, new GArray { new Vector2(150.0f, -135.0f), 95.0f }, new GArray { new Vector2(-165.0f, -155.0f), 90.0f }, new GArray { new Vector2(-230.0f, 155.0f), 95.0f }, new GArray { new Vector2(265.0f, 135.0f), 95.0f }, new GArray { new Vector2(140.0f, 440.0f), 100.0f }, new GArray { new Vector2(590.0f, 2040.0f), 185.0f } };
        GArray wetland_zones = new GArray { new GArray { new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f)), 115.0f }, new GArray { _dock_shore, 120.0f } };
        GArray village_zones = new GArray { new GArray { _village_center, 118.0f } };
        void add_cluster(Vector2 peak_xz, GArray members, float ring_r, float tr, bool allow_v, bool allow_s)
        {
            for (int mi = 0; mi < members.Count; mi++)
            {
                GDict m = VDict(members[mi]);
                float ang = (((float)(mi) * ((TAU / maxf(1.0f, (float)(members.Count))))) + (peak_xz.X * 0.07f));
                float rad = ((mi == 0) ? 0.0f : (ring_r * ((0.75f + (0.35f * (float)((mi % 2)))))));
                float px = (peak_xz.X + (cos(ang) * rad));
                float pz = (peak_xz.Y + (sin(ang) * rad));
                if (_is_blocked_for_wildlife(px, pz, allow_v, allow_s))
                {
                    px = peak_xz.X;
                    pz = peak_xz.Y;
                }
                GDict entry = m.Duplicate();
                entry["pos"] = new Vector2(px, pz);
                entry["tc"] = peak_xz;
                entry["tr"] = tr;
                spawns.Add(entry);
            }
        }
        List<GDict> bunny_peaks = await SelectHabitatPeaks(central_zones, "meadow_glade", 12.0f, 0.38f, 36.0f, 5, occupied, boot);
        bunny_peaks.AddRange(await SelectHabitatPeaks(new GArray { new GArray { new Vector2(590.0f, 2040.0f), 170.0f }, new GArray { new Vector2(140.0f, 440.0f), 90.0f } }, "meadow_glade", 18.0f, 0.35f, 65.0f, 2, occupied, boot));
        for (int bi = 0; bi < bunny_peaks.Count; bi++)
        {
            Vector2 pk = VVec2(bunny_peaks[bi]["xz"]);
            GArray group = new GArray { new GDict { { "name", "Meadow Bunny" }, { "glb", "res://assets/animals/Bunny.glb" }, { "target_height", 0.62f }, { "walk_spd", 2.4f }, { "run_spd", 6.8f }, { "hp", 25.0f }, { "rad", 0.38f }, { "hp_h", 1.05f }, { "gait", "hop" } }, new GDict { { "name", "Clover Bunny" }, { "glb", "res://assets/animals/Bunny.glb" }, { "target_height", 0.54f }, { "walk_spd", 2.5f }, { "run_spd", 7.0f }, { "hp", 22.0f }, { "rad", 0.35f }, { "hp_h", 0.98f }, { "gait", "hop" } } };
            if ((bi < 3))
            {
                group.Add(new GDict { { "name", "Young Cottontail" }, { "glb", "res://assets/animals/Bunny.glb" }, { "target_height", 0.44f }, { "walk_spd", 2.6f }, { "run_spd", 7.2f }, { "hp", 18.0f }, { "rad", 0.30f }, { "hp_h", 0.88f }, { "gait", "hop" } });
            }
            add_cluster(pk, group, 3.8f, 28.0f, false, false);
        }
        List<GDict> sq_peaks = await SelectHabitatPeaks(central_zones, "dense_canopy", 12.0f, 0.32f, 34.0f, 5, occupied, boot);
        sq_peaks.AddRange(await SelectHabitatPeaks(broad_forest_zones, "dense_canopy", 20.0f, 0.38f, 78.0f, 4, occupied, boot));
        for (int si = 0; si < sq_peaks.Count; si++)
        {
            Vector2 pk = VVec2(sq_peaks[si]["xz"]);
            GArray group = new GArray { new GDict { { "name", "Forest Squirrel" }, { "glb", "res://assets/animals/Squirrel.glb" }, { "target_height", 0.48f }, { "walk_spd", 2.8f }, { "run_spd", 7.4f }, { "hp", 20.0f }, { "rad", 0.32f }, { "hp_h", 0.95f }, { "gait", "hop" } } };
            if (((si % 2) == 0))
            {
                group.Add(new GDict { { "name", "Acorn Squirrel" }, { "glb", "res://assets/animals/Squirrel.glb" }, { "target_height", 0.42f }, { "walk_spd", 2.9f }, { "run_spd", 7.6f }, { "hp", 18.0f }, { "rad", 0.30f }, { "hp_h", 0.90f }, { "gait", "hop" } });
            }
            add_cluster(pk, group, 3.4f, 24.0f, false, false);
        }
        List<GDict> birb_peaks = await SelectHabitatPeaks(central_zones, "forest_ecotone", 14.0f, 0.34f, 42.0f, 4, occupied, boot);
        foreach (GDict bk in birb_peaks)
        {
            Vector2 pk = VVec2(bk["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Meadow Birb" }, { "glb", "res://assets/animals/Birb.glb" }, { "target_height", 0.48f }, { "walk_spd", 2.2f }, { "run_spd", 6.2f }, { "hp", 18.0f }, { "rad", 0.32f }, { "hp_h", 0.95f }, { "gait", "hop" } }, new GDict { { "name", "Songbird" }, { "glb", "res://assets/animals/Birb.glb" }, { "target_height", 0.44f }, { "walk_spd", 2.3f }, { "run_spd", 6.4f }, { "hp", 16.0f }, { "rad", 0.30f }, { "hp_h", 0.90f }, { "gait", "hop" } } }, 3.2f, 26.0f, false, false);
        }
        List<GDict> frog_peaks = await SelectHabitatPeaks(wetland_zones, "wetland_shore", 12.0f, 0.18f, 28.0f, 4, occupied, boot);
        foreach (GDict fk in frog_peaks)
        {
            Vector2 pk = VVec2(fk["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Marsh Frog" }, { "glb", "res://assets/animals/Frog.glb" }, { "target_height", 0.44f }, { "walk_spd", 1.8f }, { "run_spd", 5.2f }, { "hp", 18.0f }, { "rad", 0.32f }, { "hp_h", 0.85f }, { "gait", "hop" } }, new GDict { { "name", "Pond Frog" }, { "glb", "res://assets/animals/Frog.glb" }, { "target_height", 0.38f }, { "walk_spd", 1.9f }, { "run_spd", 5.4f }, { "hp", 16.0f }, { "rad", 0.28f }, { "hp_h", 0.80f }, { "gait", "hop" } } }, 3.0f, 20.0f, false, true);
        }
        List<GDict> duck_peaks = await SelectHabitatPeaks(wetland_zones, "wetland_shore", 12.0f, 0.16f, 32.0f, 4, occupied, boot);
        foreach (GDict dk in duck_peaks)
        {
            Vector2 pk = VVec2(dk["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Cove Duck" }, { "glb", "res://assets/animals/Duck.glb" }, { "target_height", 0.56f }, { "walk_spd", 1.9f }, { "run_spd", 5.0f }, { "hp", 24.0f }, { "rad", 0.38f }, { "hp_h", 1.00f }, { "gait", "waddle" } }, new GDict { { "name", "Pond Duck" }, { "glb", "res://assets/animals/Duck.glb" }, { "target_height", 0.52f }, { "walk_spd", 2.0f }, { "run_spd", 5.2f }, { "hp", 22.0f }, { "rad", 0.35f }, { "hp_h", 0.96f }, { "gait", "waddle" } } }, 3.2f, 24.0f, false, true);
        }
        List<GDict> turtle_peaks = await SelectHabitatPeaks(wetland_zones, "wetland_shore", 14.0f, 0.14f, 38.0f, 3, occupied, boot);
        foreach (GDict tk in turtle_peaks)
        {
            Vector2 pk = VVec2(tk["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Shore Turtle" }, { "glb", "res://assets/animals/Turtle.glb" }, { "target_height", 0.44f }, { "walk_spd", 1.05f }, { "run_spd", 2.1f }, { "hp", 40.0f }, { "rad", 0.42f }, { "hp_h", 0.90f }, { "gait", "waddle" } } }, 2.5f, 18.0f, false, true);
        }
        List<GDict> chick_peaks = await SelectHabitatPeaks(village_zones, "village_yard", 14.0f, 0.35f, 34.0f, 3, occupied, boot);
        for (int ci = 0; ci < chick_peaks.Count; ci++)
        {
            Vector2 pk = VVec2(chick_peaks[ci]["xz"]);
            if ((ci < 2))
            {
                add_cluster(pk, new GArray { new GDict { { "name", "Village Chick" }, { "glb", "res://assets/animals/Chick.glb" }, { "target_height", 0.46f }, { "walk_spd", 1.9f }, { "run_spd", 4.8f }, { "hp", 18.0f }, { "rad", 0.30f }, { "hp_h", 0.88f }, { "gait", "hop" } }, new GDict { { "name", "Yard Chick" }, { "glb", "res://assets/animals/Chick.glb" }, { "target_height", 0.42f }, { "walk_spd", 2.0f }, { "run_spd", 5.0f }, { "hp", 16.0f }, { "rad", 0.28f }, { "hp_h", 0.84f }, { "gait", "hop" } } }, 2.8f, 18.0f, true, false);
            }
            else
            {
                add_cluster(pk, new GArray { new GDict { { "name", "Town Pigeon" }, { "glb", "res://assets/animals/Pigeon.glb" }, { "target_height", 0.48f }, { "walk_spd", 2.1f }, { "run_spd", 5.6f }, { "hp", 18.0f }, { "rad", 0.30f }, { "hp_h", 0.90f }, { "gait", "hop" } }, new GDict { { "name", "Square Pigeon" }, { "glb", "res://assets/animals/Pigeon.glb" }, { "target_height", 0.46f }, { "walk_spd", 2.1f }, { "run_spd", 5.6f }, { "hp", 18.0f }, { "rad", 0.30f }, { "hp_h", 0.90f }, { "gait", "hop" } } }, 2.8f, 22.0f, true, false);
            }
        }
        List<GDict> deer_peaks = await SelectHabitatPeaks(central_zones, "forest_ecotone", 16.0f, 0.30f, 58.0f, 3, occupied, boot);
        deer_peaks.AddRange(await SelectHabitatPeaks(broad_forest_zones, "forest_ecotone", 24.0f, 0.30f, 125.0f, 5, occupied, boot));
        foreach (GDict dp in deer_peaks)
        {
            Vector2 pk = VVec2(dp["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Forest Stag" }, { "glb", "res://assets/animals/Stag.glb" }, { "scale", 0.68f }, { "walk_spd", 2.6f }, { "run_spd", 7.6f }, { "hp", 65.0f }, { "rad", 0.95f }, { "hp_h", 3.20f } }, new GDict { { "name", "Woodland Doe" }, { "glb", "res://assets/animals/Deer.glb" }, { "scale", 0.65f }, { "walk_spd", 2.6f }, { "run_spd", 7.6f }, { "hp", 55.0f }, { "rad", 0.88f }, { "hp_h", 2.70f } }, new GDict { { "name", "Spotted Fawn" }, { "glb", "res://assets/animals/Deer.glb" }, { "scale", 0.54f }, { "walk_spd", 2.7f }, { "run_spd", 7.8f }, { "hp", 42.0f }, { "rad", 0.78f }, { "hp_h", 2.25f } } }, 5.5f, 46.0f, false, false);
        }
        List<GDict> fox_peaks = await SelectHabitatPeaks(broad_forest_zones, "forest_ecotone", 22.0f, 0.28f, 105.0f, 6, occupied, boot);
        foreach (GDict fp in fox_peaks)
        {
            Vector2 pk = VVec2(fp["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Red Fox" }, { "glb", "res://assets/animals/Fox.glb" }, { "scale", 0.48f }, { "walk_spd", 2.8f }, { "run_spd", 8.0f }, { "hp", 45.0f }, { "rad", 0.72f }, { "hp_h", 1.55f } } }, 3.0f, 44.0f, false, false);
        }
        List<GDict> horse_peaks = await SelectHabitatPeaks(broad_forest_zones, "meadow_glade", 24.0f, 0.42f, 165.0f, 3, occupied, boot);
        foreach (GDict hp_d in horse_peaks)
        {
            Vector2 pk = VVec2(hp_d["xz"]);
            add_cluster(pk, new GArray { new GDict { { "name", "Wild Roan Horse" }, { "glb", "res://assets/animals/Horse.glb" }, { "scale", 0.68f }, { "walk_spd", 2.8f }, { "run_spd", 8.2f }, { "hp", 75.0f }, { "rad", 1.02f }, { "hp_h", 2.95f } }, new GDict { { "name", "Wild White Mare" }, { "glb", "res://assets/animals/Horse_White.glb" }, { "scale", 0.66f }, { "walk_spd", 2.8f }, { "run_spd", 8.2f }, { "hp", 72.0f }, { "rad", 1.02f }, { "hp_h", 2.90f } } }, 5.2f, 52.0f, false, false);
        }
        return spawns;
    }
}
