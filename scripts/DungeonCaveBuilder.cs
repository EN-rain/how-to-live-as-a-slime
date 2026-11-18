using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class DungeonCaveBuilder : Node3D
{
    public const int LAYER_TERRAIN = 1;
    public const int LAYER_OBSTACLES = 4;
    public static readonly float CX = WorldLandmarks.SKEL_CAVE_MOUTH.X;
    public static readonly float EXT_Y = WorldLandmarks.SKEL_FORECOURT_Y;
    public static readonly float UPPER_Y = WorldLandmarks.SKEL_UPPER_Y;
    public static readonly float MID_Y = WorldLandmarks.SKEL_MID_Y;
    public static readonly float SANCTUM_Y = WorldLandmarks.SKEL_SANCTUM_Y;
    public const float CELL_STEP = 44.0f;
    public const float CORR_HALF_W = 4.8f;
    public const float DOOR_W = 9.6f;
    public const float DOOR_H = 8.0f;
    public const float CORR_H = 8.4f;
    public const string RES_BASE = "res://assets/dungeon/";
    public const string NATURE_BASE = "res://assets/nature/";
    public static readonly List<GDict> DIR_DEFS = new List<GDict> { new GDict { { "name", "n" }, { "opp", "s" }, { "grid", new Vector2I(0, 1) }, { "world", new Vector2(0.0f, -1.0f) } }, new GDict { { "name", "s" }, { "opp", "n" }, { "grid", new Vector2I(0, -1) }, { "world", new Vector2(0.0f, 1.0f) } }, new GDict { { "name", "w" }, { "opp", "e" }, { "grid", new Vector2I(-1, 0) }, { "world", new Vector2(-1.0f, 0.0f) } }, new GDict { { "name", "e" }, { "opp", "w" }, { "grid", new Vector2I(1, 0) }, { "world", new Vector2(1.0f, 0.0f) } } };
    public GDict _scene_cache = new GDict();
    public ShaderMaterial _crypt_rock_mat = null;
    public ShaderMaterial _surface_moss_rock_mat = null;
    public ShaderMaterial _crypt_floor_mat = null;
    public ShaderMaterial _crypt_ashlar_mat = null;
    public ShaderMaterial _crypt_trim_mat = null;
    public Material _crypt_iron_mat = null;
    public ShaderMaterial _water_cistern_mat = null;
    public ShaderMaterial _water_fall_mat = null;
    public ShaderMaterial _water_abyss_mat = null;
    public StandardMaterial3D _stone_props_mat = null;
    public List<GDict> _timed_spikes = new List<GDict>();
    public float _abyss_time = 0.0f;
    public Node crypt_region = null;
    public float _spike_cycle_speed = 1.0f;
    public int dungeon_seed = 0;
    [Export]
    public bool preview_in_editor = true;

    public override void _Ready()
    {
        Name = "SkeletonDungeonCave";
        AddToGroup("skeleton_dungeon_cave");
        if ((((crypt_region == null) && (GetParent() != null)) && GetParent().HasMethod("get_profile")))
        {
            crypt_region = GetParent();
        }
        if ((Engine.IsEditorHint() && !(preview_in_editor)))
        {
            SetProcess(false);
            return;
        }
        if (((crypt_region != null) && crypt_region.HasMethod("get_profile")))
        {
            Variant prof = crypt_region.Call("get_profile");
            if ((prof.VariantType != Variant.Type.Nil))
            {
                _spike_cycle_speed = VFloat(CallMethod(prof.AsGodotObject(), "get", "spike_cycle_speed"));
            }
        }
        dungeon_seed = _resolve_dungeon_seed();
        _build_crypt(dungeon_seed);
        SetProcess(!(Engine.IsEditorHint()));
    }

    public void rebuild_with_seed(int seed_val)
    {
        dungeon_seed = maxi(seed_val, 1);
        foreach (Node ch in GetChildren())
        {
            ch.QueueFree();
        }
        _timed_spikes.Clear();
        _build_crypt(dungeon_seed);
    }

    public int _resolve_dungeon_seed()
    {
        if (((crypt_region != null) && crypt_region.HasMethod("get_profile")))
        {
            Variant prof = crypt_region.Call("get_profile");
            if ((prof.VariantType != Variant.Type.Nil))
            {
                int fixed_v = VInt(CallMethod(prof.AsGodotObject(), "get", "fixed_dungeon_seed"));
                bool use_rand = VBool(CallMethod(prof.AsGodotObject(), "get", "randomize_dungeon_seed"));
                if (((fixed_v > 0) && !(use_rand)))
                {
                    return fixed_v;
                }
            }
        }
        RandomNumberGenerator r = new RandomNumberGenerator();
        r.Randomize();
        return maxi((int)((r.Randi() & 0x3fffffff)), 1);
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        _abyss_time += (delta * _spike_cycle_speed);
        foreach (GDict entry in _timed_spikes)
        {
            Node3D spike_node = VObj<Node3D>(DGet(entry, "node"));
            if (((spike_node == null) || !(is_instance_valid(spike_node))))
            {
                continue;
            }
            float phase = fmod(((_abyss_time * 1.15f) + VFloat(entry["phase"])), 3.4f);
            float thrust = 0.0f;
            if ((phase < 0.35f))
            {
                thrust = lerpf(0.0f, 1.0f, (phase / 0.35f));
            }
            else if ((phase < 1.35f))
            {
                thrust = 1.0f;
            }
            else if ((phase < 1.85f))
            {
                thrust = lerpf(1.0f, 0.0f, (((phase - 1.35f)) / 0.50f));
            }
            spike_node.Position = spike_node.Position with { Y = (VFloat(entry["base_y"]) + (thrust * 0.55f)) };
        }
    }

    public PackedScene _get_scene(string rel)
    {
        string path = (rel.StartsWith("res://") ? rel : ((RES_BASE + rel)));
        if (_scene_cache.ContainsKey(path))
        {
            return VObj<PackedScene>(_scene_cache[path]);
        }
        PackedScene ps = (GD.Load(path) as PackedScene);
        _scene_cache[path] = ps;
        return ps;
    }

    public void _init_materials()
    {
        Texture2D rock_tex = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
        _crypt_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.58f, 0.55f, 0.50f) }, { "cool_tint", new Color(0.35f, 0.39f, 0.46f) }, { "moss_tint", new Color(0.24f, 0.50f, 0.19f) }, { "triplanar_scale", 0.25f }, { "bump", 1.38f }, { "meadow_blend", 0.0f }, { "abyss_pos", new Vector3(CX, SANCTUM_Y, 184.0f) }, { "abyss_col", new Color(0.22f, 0.11f, 0.38f) }, { "abyss_radius", 24.0f } });
        _surface_moss_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.46f, 0.44f, 0.39f) }, { "cool_tint", new Color(0.28f, 0.31f, 0.35f) }, { "moss_tint", new Color(0.18f, 0.36f, 0.13f) }, { "triplanar_scale", 0.24f }, { "bump", 1.15f }, { "meadow_blend", 0.0f } });
        Shader masonry_sh = (GD.Load("res://shaders/crypt_masonry.gdshader") as Shader);
        _crypt_floor_mat = new ShaderMaterial();
        _crypt_floor_mat.Shader = masonry_sh;
        _crypt_floor_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _crypt_floor_mat.SetShaderParameter(new StringName("surface_mode"), 0.0f);
        _crypt_floor_mat.SetShaderParameter(new StringName("block_scale"), 0.72f);
        _crypt_floor_mat.SetShaderParameter(new StringName("bump_strength"), 1.25f);
        _crypt_floor_mat.SetShaderParameter(new StringName("moss_strength"), 0.42f);
        _crypt_floor_mat.SetShaderParameter(new StringName("base_roughness"), 0.87f);
        _crypt_floor_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.11f, 0.12f, 0.15f));
        _crypt_floor_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.25f, 0.26f, 0.28f));
        _crypt_floor_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.34f, 0.31f, 0.27f));
        _crypt_floor_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.03f, 0.035f, 0.04f));
        _crypt_floor_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.18f, 0.39f, 0.13f));
        _crypt_floor_mat.SetShaderParameter(new StringName("moss_sky_y"), 24.5f);
        _crypt_floor_mat.SetShaderParameter(new StringName("abyss_glow_pos"), new Vector3(CX, SANCTUM_Y, 184.0f));
        _crypt_floor_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.22f, 0.11f, 0.40f));
        _crypt_floor_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 24.0f);
        _crypt_ashlar_mat = new ShaderMaterial();
        _crypt_ashlar_mat.Shader = masonry_sh;
        _crypt_ashlar_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("surface_mode"), 1.0f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("block_scale"), 0.62f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("bump_strength"), 1.32f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("moss_strength"), 0.48f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("base_roughness"), 0.89f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.12f, 0.13f, 0.15f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.27f, 0.28f, 0.29f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.37f, 0.33f, 0.29f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.035f, 0.038f, 0.045f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.19f, 0.42f, 0.14f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("moss_sky_y"), 23.5f);
        _crypt_ashlar_mat.SetShaderParameter(new StringName("abyss_glow_pos"), new Vector3(CX, SANCTUM_Y, 184.0f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.22f, 0.11f, 0.40f));
        _crypt_ashlar_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 24.0f);
        _crypt_trim_mat = new ShaderMaterial();
        _crypt_trim_mat.Shader = masonry_sh;
        _crypt_trim_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _crypt_trim_mat.SetShaderParameter(new StringName("surface_mode"), 2.0f);
        _crypt_trim_mat.SetShaderParameter(new StringName("block_scale"), 0.88f);
        _crypt_trim_mat.SetShaderParameter(new StringName("bump_strength"), 1.15f);
        _crypt_trim_mat.SetShaderParameter(new StringName("moss_strength"), 0.30f);
        _crypt_trim_mat.SetShaderParameter(new StringName("base_roughness"), 0.80f);
        _crypt_trim_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.07f, 0.075f, 0.095f));
        _crypt_trim_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.17f, 0.18f, 0.20f));
        _crypt_trim_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.25f, 0.23f, 0.21f));
        _crypt_trim_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.025f, 0.025f, 0.03f));
        _crypt_trim_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.18f, 0.38f, 0.14f));
        _crypt_trim_mat.SetShaderParameter(new StringName("moss_sky_y"), 23.0f);
        _crypt_trim_mat.SetShaderParameter(new StringName("abyss_glow_pos"), new Vector3(CX, SANCTUM_Y, 184.0f));
        _crypt_trim_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.22f, 0.11f, 0.40f));
        _crypt_trim_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 24.0f);
        StandardMaterial3D iron_std = new StandardMaterial3D();
        iron_std.AlbedoColor = new Color(0.075f, 0.08f, 0.095f);
        iron_std.Metallic = 0.50f;
        iron_std.Roughness = 0.44f;
        iron_std.SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx;
        _crypt_iron_mat = iron_std;
        _stone_props_mat = CavePropFX.make_diffuse_rock_mat(new Color(0.56f, 0.57f, 0.60f));
        _water_cistern_mat = CavePropFX.make_cave_water_mat(new Color(0.04f, 0.30f, 0.28f), new Color(0.01f, 0.06f, 0.07f), new Color(0.50f, 0.76f, 0.70f), false, new Vector3(CX, (UPPER_Y - 0.35f), 248.0f), 0.32f);
        _water_fall_mat = CavePropFX.make_cave_water_mat(new Color(0.14f, 0.56f, 0.50f), new Color(0.04f, 0.18f, 0.20f), new Color(0.76f, 0.92f, 0.88f), true, new Vector3(CX, (UPPER_Y - 0.35f), 248.0f), 0.56f);
        _water_abyss_mat = CavePropFX.make_cave_water_mat(new Color(0.08f, 0.26f, 0.34f), new Color(0.015f, 0.04f, 0.08f), new Color(0.42f, 0.70f, 0.82f), false, new Vector3(0.0f, -9999.0f, 0.0f), 0.22f);
    }

    public void _build_crypt(int seed_val)
    {
        _init_materials();
        GDict layout = _generate_dungeon_layout(seed_val);
        Vector3 sanctum_c = WorldLandmarks.skel_dungeon_sanctum_center;
        foreach (Variant mat in new GArray { _crypt_rock_mat, _crypt_floor_mat, _crypt_ashlar_mat, _crypt_trim_mat })
        {
            if ((mat.VariantType != Variant.Type.Nil))
            {
                CallMethod(mat.AsGodotObject(), "set_shader_parameter", new StringName("abyss_glow_pos"), sanctum_c);
                CallMethod(mat.AsGodotObject(), "set_shader_parameter", new StringName("abyss_pos"), sanctum_c);
            }
        }
        _build_barrow_hillside_portal();
        List<GDict> rooms = GArrayToList<GDict>(VArr(layout["rooms"]));
        List<GDict> corridors = GArrayToList<GDict>(VArr(layout["corridors"]));
        foreach (GDict rm in rooms)
        {
            _build_room(rm);
        }
        foreach (GDict corr in corridors)
        {
            _build_corridor_segment(corr);
        }
        var skipNodes = new HashSet<Node>();
        foreach (GDict sp in _timed_spikes)
        {
            Node3D sn = VObj<Node3D>(DGet(sp, "node"));
            if (sn != null)
            {
                skipNodes.Add(sn);
            }
        }
        bool ShouldSkip(Node n) =>
            skipNodes.Contains(n)
            || (n is MeshInstance3D mi && (mi.MaterialOverride == _water_cistern_mat || mi.MaterialOverride == _water_fall_mat || mi.MaterialOverride == _water_abyss_mat));
        StaticBatchUtility.MergeStaticMeshes(this, ShouldSkip);
        StaticBatchUtility.MergeStaticColliders(this, LAYER_OBSTACLES, ShouldSkip);
        StaticBatchUtility.MergeStaticColliders(this, LAYER_TERRAIN, ShouldSkip);
        StaticBatchUtility.AttachParticleVisibilityGating(this);
    }

    public static Vector2 _cell_world(Vector2I g)
    {
        return new Vector2((CX + ((float)(g.X) * CELL_STEP)), (280.0f - ((float)(g.Y) * CELL_STEP)));
    }

    public static GDict _dir_info(Vector2I delta)
    {
        foreach (GDict d in DIR_DEFS)
        {
            if (((VVec2I(d["grid"])) == delta))
            {
                return d;
            }
        }
        return new GDict();
    }

    public static string _edge_key(Vector2I a, Vector2I b)
    {
        if (((a.X < b.X) || (((a.X == b.X) && (a.Y < b.Y)))))
        {
            return FormatArgs("%d,%d->%d,%d", a.X, a.Y, b.X, b.Y);
        }
        return FormatArgs("%d,%d->%d,%d", b.X, b.Y, a.X, a.Y);
    }

    public GDict _generate_dungeon_layout(int seed_val)
    {
        List<GDict> best_rooms = new List<GDict>();
        List<GDict> best_corridors = new List<GDict>();
        for (int attempt = 0; attempt < 12; attempt++)
        {
            RandomNumberGenerator rng = new RandomNumberGenerator();
            rng.Seed = (ulong)((seed_val + (attempt * 7919)));
            GDict occupied = new GDict();
            GDict adj = new GDict();
            List<GArray> edge_list = new List<GArray>();
            GDict edge_set = new GDict();
            void add_cell(Vector2I g)
            {
                occupied[g] = true;
                if (!(adj.ContainsKey(g)))
                {
                    adj[g] = new GArray();
                }
            }
            void connect_cells(Vector2I a, Vector2I b)
            {
                string ek = _edge_key(a, b);
                if (edge_set.ContainsKey(ek))
                {
                    return;
                }
                edge_set[ek] = true;
                edge_list.Add(new GArray { a, b });
                (VArr(adj[a])).Add(b);
                (VArr(adj[b])).Add(a);
            }
            Vector2I root = new Vector2I(0, 0);
            Vector2I first_hop = new Vector2I(0, 1);
            add_cell(root);
            add_cell(first_hop);
            connect_cells(root, first_hop);
            List<Vector2I> spine = new List<Vector2I> { root, first_hop };
            Vector2I cur = first_hop;
            Vector2I prev_dir = new Vector2I(0, 1);
            int spine_target = rng.RandiRange(6, 7);
            GDict used_cols = new GDict { { 0, true } };
            for (int _si = 2; _si < spine_target; _si++)
            {
                List<GDict> candidates = new List<GDict>();
                foreach (GDict d in DIR_DEFS)
                {
                    Vector2I dg = VVec2I(d["grid"]);
                    Vector2I nb = (cur + dg);
                    if (((((nb.X < -3) || (nb.X > 3)) || (nb.Y < 1)) || (nb.Y > 5)))
                    {
                        continue;
                    }
                    if (occupied.ContainsKey(nb))
                    {
                        continue;
                    }
                    float w = 1.0f;
                    if ((dg != prev_dir))
                    {
                        w += 2.6f;
                    }
                    if (((dg.X != 0) && !(used_cols.ContainsKey(nb.X))))
                    {
                        w += 2.4f;
                    }
                    if ((dg.Y > 0))
                    {
                        w += 0.9f;
                    }
                    candidates.Add(new GDict { { "cell", nb }, { "dir", dg }, { "w", w } });
                }
                if ((candidates.Count == 0))
                {
                    break;
                }
                float total_w = 0.0f;
                foreach (GDict c in candidates)
                {
                    total_w += VFloat(c["w"]);
                }
                float pick_r = (rng.Randf() * total_w);
                GDict chosen = candidates[0];
                float acc = 0.0f;
                foreach (GDict c in candidates)
                {
                    acc += VFloat(c["w"]);
                    if ((acc >= pick_r))
                    {
                        chosen = c;
                        break;
                    }
                }
                Vector2I next_c = VVec2I(chosen["cell"]);
                prev_dir = VVec2I(chosen["dir"]);
                add_cell(next_c);
                connect_cells(cur, next_c);
                spine.Add(next_c);
                used_cols[next_c.X] = true;
                cur = next_c;
            }
            int desired_rooms = rng.RandiRange(9, 11);
            int branch_tries = 0;
            while (((occupied.Count < desired_rooms) && (branch_tries < 48)))
            {
                branch_tries += 1;
                GArray keys = new GArray(occupied.Keys);
                Vector2I parent_c = VVec2I(keys[rng.RandiRange(0, (keys.Count - 1))]);
                if ((parent_c == root))
                {
                    continue;
                }
                List<Vector2I> free_nbs = new List<Vector2I>();
                foreach (GDict d in DIR_DEFS)
                {
                    Vector2I nb = (parent_c + (VVec2I(d["grid"])));
                    if (((((nb.X < -3) || (nb.X > 3)) || (nb.Y < 1)) || (nb.Y > 5)))
                    {
                        continue;
                    }
                    if (!(occupied.ContainsKey(nb)))
                    {
                        free_nbs.Add(nb);
                    }
                }
                if ((free_nbs.Count == 0))
                {
                    continue;
                }
                Vector2I pick_nb = free_nbs[rng.RandiRange(0, (free_nbs.Count - 1))];
                add_cell(pick_nb);
                connect_cells(parent_c, pick_nb);
            }
            if ((occupied.Count < 9))
            {
                continue;
            }
            GDict init_dist = new GDict { { root, 0 } };
            List<Vector2I> q = new List<Vector2I> { root };
            int qi = 0;
            while ((qi < q.Count))
            {
                Vector2I u = q[qi];
                qi += 1;
                foreach (Variant _it1 in (VArr(adj[u])))
                {
                    Vector2I v = VVec2I(_it1);
                    if (!(init_dist.ContainsKey(v)))
                    {
                        init_dist[v] = (VInt(init_dist[u]) + 1);
                        q.Add(v);
                    }
                }
            }
            Vector2I sanctum_cell = first_hop;
            int max_d = -1;
            foreach (Variant g_k in new GArray(init_dist.Keys))
            {
                Vector2I g = VVec2I(g_k);
                int dval = VInt(init_dist[g]);
                if (((dval > max_d) || (((dval == max_d) && ((VArr(adj[g])).Count == 1)))))
                {
                    max_d = dval;
                    sanctum_cell = g;
                }
            }
            Vector2I squeeze_cell = new Vector2I(999, 999);
            List<Vector2I> squeeze_candidates = new List<Vector2I>();
            foreach (Variant g_k in new GArray(occupied.Keys))
            {
                Vector2I g = VVec2I(g_k);
                if ((((g != root) && (g != sanctum_cell)) && ((VArr(adj[g])).Count == 1)))
                {
                    squeeze_candidates.Add(g);
                }
            }
            if (!((squeeze_candidates.Count == 0)))
            {
                squeeze_cell = squeeze_candidates[rng.RandiRange(0, (squeeze_candidates.Count - 1))];
            }
            List<GArray> loop_pairs = new List<GArray>();
            foreach (Variant g_k in new GArray(occupied.Keys))
            {
                Vector2I g = VVec2I(g_k);
                if ((((g == root) || (g == sanctum_cell)) || (g == squeeze_cell)))
                {
                    continue;
                }
                foreach (Variant _it2 in new GArray { new Vector2I(1, 0), new Vector2I(0, 1) })
                {
                    Vector2I dg = VVec2I(_it2);
                    Vector2I nb = (g + dg);
                    if (!(occupied.ContainsKey(nb)))
                    {
                        continue;
                    }
                    if ((((nb == root) || (nb == sanctum_cell)) || (nb == squeeze_cell)))
                    {
                        continue;
                    }
                    if (!(edge_set.ContainsKey(_edge_key(g, nb))))
                    {
                        loop_pairs.Add(new GArray { g, nb });
                    }
                }
            }
            for (int li = 0; li < mini(2, loop_pairs.Count); li++)
            {
                int pick_i = rng.RandiRange(0, (loop_pairs.Count - 1));
                GArray lp = loop_pairs[pick_i];
                loop_pairs.RemoveAt(pick_i);
                connect_cells(VVec2I(lp[0]), VVec2I(lp[1]));
            }
            GDict bfs_dist = new GDict { { root, 0 } };
            GDict bfs_parent = new GDict { { root, root } };
            q = new List<Vector2I> { root };
            qi = 0;
            while ((qi < q.Count))
            {
                Vector2I u = q[qi];
                qi += 1;
                foreach (Variant _it3 in (VArr(adj[u])))
                {
                    Vector2I v = VVec2I(_it3);
                    if (!(bfs_dist.ContainsKey(v)))
                    {
                        bfs_dist[v] = (VInt(bfs_dist[u]) + 1);
                        bfs_parent[v] = u;
                        q.Add(v);
                    }
                }
            }
            GDict floor_map = new GDict();
            foreach (Variant g_k in new GArray(occupied.Keys))
            {
                Vector2I g = VVec2I(g_k);
                int d_b = (int)(DInt(bfs_dist, g, 1));
                if (((g == sanctum_cell) || (d_b >= 5)))
                {
                    floor_map[g] = SANCTUM_Y;
                }
                else if ((d_b >= 3))
                {
                    floor_map[g] = MID_Y;
                }
                else
                {
                    floor_map[g] = UPPER_Y;
                }
            }
            foreach (Variant _it4 in (VArr(adj[sanctum_cell])))
            {
                Vector2I nb = VVec2I(_it4);
                if ((VFloat(floor_map[nb]) > MID_Y))
                {
                    floor_map[nb] = MID_Y;
                }
            }
            List<string> theme_pool = new List<string> { "cistern", "ossuary", "spike_gallery", "nave", "reliquary", "rotunda", "barracks", "nave", "ossuary" };
            for (int si = (theme_pool.Count - 1); si > 0; si += -1)
            {
                int sj = rng.RandiRange(0, si);
                string tmp = theme_pool[si];
                theme_pool[si] = theme_pool[sj];
                theme_pool[sj] = tmp;
            }
            int theme_idx = 0;
            List<GDict> built_rooms = new List<GDict>();
            GDict room_lookup = new GDict();
            GDict col_used = new GDict();
            GDict row_used = new GDict();
            foreach (Variant g_k in new GArray(occupied.Keys))
            {
                Vector2I g = VVec2I(g_k);
                col_used[g.X] = true;
                row_used[g.Y] = true;
                Vector2 center = _cell_world(g);
                float fy = VFloat(floor_map[g]);
                GDict doors = new GDict { { "n", false }, { "s", false }, { "w", false }, { "e", false } };
                if ((g == root))
                {
                    doors["s"] = true;
                }
                foreach (Variant _it5 in (VArr(adj[g])))
                {
                    Vector2I nb = VVec2I(_it5);
                    GDict di = _dir_info((nb - g));
                    if (!((di.Count == 0)))
                    {
                        doors[str(di["name"])] = true;
                    }
                }
                Vector2I parent_g = VVec2I(DGet(bfs_parent, g, root));
                Vector2I entry_delta = ((g == root) ? new Vector2I(0, 1) : ((g - parent_g)));
                GDict entry_info = _dir_info(entry_delta);
                Vector2 entry_dir = ((entry_info.Count == 0) ? new Vector2(0.0f, -1.0f) : (VVec2(entry_info["world"])));
                string theme = "";
                string title = "";
                Vector2 half = new Vector2(rng.RandfRange(11.0f, 13.5f), rng.RandfRange(11.0f, 13.5f));
                float ceil_h = rng.RandfRange(9.4f, 10.6f);
                if ((g == root))
                {
                    theme = "vestibule";
                    title = "Entry Vestibule";
                    half = new Vector2(12.6f, 12.6f);
                    ceil_h = 10.8f;
                }
                else if ((g == sanctum_cell))
                {
                    theme = "sanctum";
                    title = "Overlord Sanctum";
                    half = new Vector2(15.0f, 15.0f);
                    ceil_h = 13.2f;
                }
                else if ((g == squeeze_cell))
                {
                    theme = "squeeze_vault";
                    title = "Sealed Reliquary";
                    half = new Vector2(12.0f, 12.0f);
                    ceil_h = 9.6f;
                }
                else
                {
                    theme = theme_pool[(theme_idx % theme_pool.Count)];
                    theme_idx += 1;
                    string _m6 = theme;
                    if (_m6 == "cistern")
                    {
                        title = "Flooded Cistern";
                        half = new Vector2(13.5f, 13.5f);
                        ceil_h = 10.8f;
                    }
                    else if (_m6 == "ossuary")
                    {
                        title = "Bone Ossuary";
                        half = new Vector2(12.4f, 11.6f);
                    }
                    else if (_m6 == "spike_gallery")
                    {
                        title = "Trapped Gallery";
                        half = new Vector2(11.8f, 11.8f);
                    }
                    else if (_m6 == "nave")
                    {
                        title = "Pillared Nave";
                        half = new Vector2(13.0f, 13.0f);
                    }
                    else if (_m6 == "reliquary")
                    {
                        title = "Crypt Reliquary";
                    }
                    else if (_m6 == "rotunda")
                    {
                        title = "Sunken Rotunda";
                    }
                    else
                    {
                        title = "Bone Watchroom";
                    }
                }
                GDict rm = new GDict { { "id", built_rooms.Count }, { "grid", g }, { "center", center }, { "half", half }, { "floor_y", fy }, { "ceil_h", ceil_h }, { "theme", theme }, { "title", title }, { "doors", doors }, { "entry_dir", entry_dir }, { "depth", (int)(DInt(bfs_dist, g, 0)) } };
                built_rooms.Add(rm);
                room_lookup[g] = rm;
            }
            if ((((col_used.Count < 3) || (row_used.Count < 3)) || (edge_list.Count < 8)))
            {
                continue;
            }
            List<GDict> built_corrs = new List<GDict>();
            foreach (GArray ep in edge_list)
            {
                Vector2I ga = VVec2I(ep[0]);
                Vector2I gb = VVec2I(ep[1]);
                GDict ra = VDict(room_lookup[ga]);
                GDict rb = VDict(room_lookup[gb]);
                Vector2 ca = VVec2(ra["center"]);
                Vector2 cb = VVec2(rb["center"]);
                Vector2 ha = VVec2(ra["half"]);
                Vector2 hb = VVec2(rb["half"]);
                Vector2 dir2 = ((cb - ca)).Normalized();
                Vector2 start_p = (ca + new Vector2((dir2.X * ha.X), (dir2.Y * ha.Y)));
                Vector2 end_p = (cb - new Vector2((dir2.X * hb.X), (dir2.Y * hb.Y)));
                built_corrs.Add(new GDict { { "a", start_p }, { "b", end_p }, { "y_a", VFloat(ra["floor_y"]) }, { "y_b", VFloat(rb["floor_y"]) }, { "half_w", CORR_HALF_W }, { "dir", dir2 } });
            }
            best_rooms = built_rooms;
            best_corridors = built_corrs;
            break;
        }
        Vector2 bmin = new Vector2((CX - 25.0f), 270.0f);
        Vector2 bmax = new Vector2((CX + 25.0f), 338.0f);
        Vector3 v_spawn = DefaultVestibuleArrival;
        Vector3 s_center = new Vector3(CX, SANCTUM_Y, 184.0f);
        foreach (GDict rm in best_rooms)
        {
            Vector2 c = VVec2(rm["center"]);
            Vector2 h = VVec2(rm["half"]);
            bmin.X = minf(bmin.X, ((c.X - h.X) - 4.0f));
            bmin.Y = minf(bmin.Y, ((c.Y - h.Y) - 4.0f));
            bmax.X = maxf(bmax.X, ((c.X + h.X) + 4.0f));
            bmax.Y = maxf(bmax.Y, ((c.Y + h.Y) + 4.0f));
            if ((str(rm["theme"]) == "vestibule"))
            {
                // The center is occupied by the 5.6 m dais and table. Stay on
                // the open inbound aisle, with the doorway behind the camera.
                Vector2 lane = c - VVec2(rm["entry_dir"]) * (h.Y * .60f);
                v_spawn = new Vector3(lane.X, VFloat(rm["floor_y"]), lane.Y);
            }
            else if ((str(rm["theme"]) == "sanctum"))
            {
                s_center = new Vector3(c.X, VFloat(rm["floor_y"]), c.Y);
            }
        }
        WorldLandmarks.skel_dungeon_seed = seed_val;
        WorldLandmarks.skel_dungeon_rooms = best_rooms;
        WorldLandmarks.skel_dungeon_corridors = best_corridors;
        WorldLandmarks.skel_dungeon_bounds_min = bmin;
        WorldLandmarks.skel_dungeon_bounds_max = bmax;
        WorldLandmarks.skel_dungeon_vestibule_spawn = v_spawn;
        WorldLandmarks.skel_dungeon_sanctum_center = s_center;
        return new GDict { { "rooms", ToGArray(best_rooms) }, { "corridors", ToGArray(best_corridors) } };
    }

    internal static Vector3 DefaultVestibuleArrival => new(CX, UPPER_Y, 280.0f + 12.6f * .60f);

    public MeshInstance3D _box_mesh(Node3D parent, Vector3 pos, Vector3 size, Material mat, Vector3 rot_deg = default, bool cast_shadow = true)
    {
        BoxMesh bm = new BoxMesh();
        bm.Size = size;
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = bm;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        if ((rot_deg != Vector3.Zero))
        {
            mi.RotationDegrees = rot_deg;
        }
        mi.CastShadow = (cast_shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        parent.AddChild(mi);
        return mi;
    }

    public MeshInstance3D _box_solid(Node3D parent, Vector3 pos, Vector3 size, Material mat, int layer, Vector3 rot_deg = default, string bname = "MasonryBlock")
    {
        MeshInstance3D mi = _box_mesh(parent, pos, size, mat, rot_deg, true);
        StaticBody3D sb = new StaticBody3D();
        sb.Name = bname;
        sb.CollisionLayer = (uint)(layer);
        sb.CollisionMask = (uint)(0);
        sb.Position = pos;
        if ((rot_deg != Vector3.Zero))
        {
            sb.RotationDegrees = rot_deg;
        }
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D sh = new BoxShape3D();
        sh.Size = size;
        cs.Shape = sh;
        sb.AddChild(cs);
        parent.AddChild(sb);
        return mi;
    }

    public void _oriented_box(Node3D parent, Transform3D xform, Vector3 size, Material mat, int layer, string bname = "OrientedBlock")
    {
        BoxMesh bm = new BoxMesh();
        bm.Size = size;
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = bm;
        mi.MaterialOverride = mat;
        mi.Transform = xform;
        parent.AddChild(mi);
        StaticBody3D sb = new StaticBody3D();
        sb.Name = bname;
        sb.CollisionLayer = (uint)(layer);
        sb.CollisionMask = (uint)(0);
        sb.Transform = xform;
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D sh = new BoxShape3D();
        sh.Size = size;
        cs.Shape = sh;
        sb.AddChild(cs);
        parent.AddChild(sb);
    }

    public void _col_box(Node3D parent, Vector3 pos, Vector3 size, int layer, Vector3 rot_deg = default, string cname = "Col")
    {
        StaticBody3D sb = new StaticBody3D();
        sb.Name = cname;
        sb.CollisionLayer = (uint)(layer);
        sb.CollisionMask = (uint)(0);
        sb.Position = pos;
        if ((rot_deg != Vector3.Zero))
        {
            sb.RotationDegrees = rot_deg;
        }
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D sh = new BoxShape3D();
        sh.Size = size;
        cs.Shape = sh;
        sb.AddChild(cs);
        parent.AddChild(sb);
    }

    public Node3D _spawn_piece(string rel, Vector3 pos, float rot_deg = 0.0f, Variant scl = default, string layer_mode = "none", Material override_mat = null)
    {
        if (scl.VariantType == Variant.Type.Nil) scl = 1.0f;
        PackedScene ps = _get_scene(rel);
        if ((ps == null))
        {
            return null;
        }
        Node3D node = (ps.Instantiate() as Node3D);
        if ((node == null))
        {
            return null;
        }
        node.Position = pos;
        node.RotationDegrees = node.RotationDegrees with { Y = rot_deg };
        if ((scl.VariantType == Variant.Type.Vector3))
        {
            node.Scale = VVec3(scl);
        }
        else
        {
            float sf = VFloat(scl);
            node.Scale = new Vector3(sf, sf, sf);
        }
        AddChild(node);
        _normalize_piece_materials(node, override_mat);
        if ((layer_mode == "wall"))
        {
            _assign_collision_layer(node, LAYER_OBSTACLES);
        }
        else if ((layer_mode == "floor"))
        {
            _assign_collision_layer(node, LAYER_TERRAIN);
        }
        else if ((layer_mode == "none"))
        {
            _strip_all_colliders(node);
        }
        return node;
    }

    public void _normalize_piece_materials(Node node, Material override_mat)
    {
        List<Node> stack = new List<Node> { node };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if ((cur is MeshInstance3D))
            {
                MeshInstance3D mi = (((MeshInstance3D)cur) as MeshInstance3D);
                if ((override_mat != null))
                {
                    mi.MaterialOverride = override_mat;
                }
                else if ((mi.Mesh != null))
                {
                    for (int si = 0; si < mi.Mesh.GetSurfaceCount(); si++)
                    {
                        Material mat = mi.GetActiveMaterial(si);
                        if ((mat is StandardMaterial3D))
                        {
                            StandardMaterial3D dup = (((((StandardMaterial3D)mat) as StandardMaterial3D)).Duplicate() as StandardMaterial3D);
                            dup.Roughness = maxf(dup.Roughness, 0.78f);
                            dup.Metallic = minf(dup.Metallic, 0.16f);
                            dup.AlbedoColor = (dup.AlbedoColor * new Color(0.80f, 0.78f, 0.74f));
                            mi.SetSurfaceOverrideMaterial(si, dup);
                        }
                    }
                }
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Add(ch);
            }
        }
    }

    public void _strip_all_colliders(Node root)
    {
        List<Node> stack = new List<Node> { root };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if ((cur is CollisionObject3D))
            {
                ((CollisionObject3D)cur).QueueFree();
                continue;
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Add(ch);
            }
        }
    }

    public void _assign_collision_layer(Node root, int layer_bit)
    {
        List<Node> stack = new List<Node> { root };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if ((cur is CollisionObject3D))
            {
                CollisionObject3D co = (((CollisionObject3D)cur) as CollisionObject3D);
                co.CollisionLayer = (uint)(layer_bit);
                co.CollisionMask = (uint)(0);
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Add(ch);
            }
        }
    }

    public void _place_floor_grid(float xmin, float xmax, float zmin, float zmax, float y, float step = 5.6f)
    {
        float x = xmin;
        int toggle = 0;
        float tile_scale = (((step * 0.94f)) / 4.0f);
        while ((x <= (xmax + 0.01f)))
        {
            float z = zmin;
            while ((z <= (zmax + 0.01f)))
            {
                string rel = ((((toggle % 4) == 1)) ? "floor_tile_large_rocks.gltf.glb" : "floor_tile_large.gltf.glb");
                float y_stagger = (0.035f + ((float)((toggle % 5)) * 0.004f));
                _spawn_piece(rel, new Vector3(x, (y + y_stagger), z), (float)((((toggle % 4)) * 90)), tile_scale, "none", _crypt_floor_mat);
                toggle += 1;
                z += step;
            }
            x += step;
        }
    }

    public void _spawn_brazier(Vector3 pos, int seed_idx, float height_scale = 1.0f, float flame_scale = 0.62f, float light_energy = 2.6f, float light_range = 17.5f, Color light_color = default)
    {
        Node3D root = new Node3D();
        root.Position = pos;
        AddChild(root);
        float ped_h = (1.05f * height_scale);
        CylinderMesh ped = new CylinderMesh();
        ped.TopRadius = 0.36f;
        ped.BottomRadius = 0.52f;
        ped.Height = ped_h;
        ped.RadialSegments = 10;
        MeshInstance3D ped_mi = new MeshInstance3D();
        ped_mi.Mesh = ped;
        ped_mi.MaterialOverride = _crypt_trim_mat;
        ped_mi.Position = new Vector3(0.0f, (ped_h * 0.5f), 0.0f);
        root.AddChild(ped_mi);
        CylinderMesh rim = new CylinderMesh();
        rim.TopRadius = 0.56f;
        rim.BottomRadius = 0.38f;
        rim.Height = 0.28f;
        rim.RadialSegments = 10;
        MeshInstance3D rim_mi = new MeshInstance3D();
        rim_mi.Mesh = rim;
        rim_mi.MaterialOverride = _crypt_iron_mat;
        rim_mi.Position = new Vector3(0.0f, (ped_h + 0.12f), 0.0f);
        root.AddChild(rim_mi);
        _col_box(root, new Vector3(0.0f, (ped_h * 0.5f), 0.0f), new Vector3(0.92f, (ped_h + 0.3f), 0.92f), LAYER_OBSTACLES, Vector3.Zero, "BrazierCol");
        CavePropFX.attach_torch_fire(root, new Vector3(0.0f, (ped_h + 0.22f), 0.0f), seed_idx, flame_scale);
        OmniLight3D pl = new OmniLight3D();
        pl.Position = new Vector3(0.0f, (ped_h + 0.85f), 0.0f);
        pl.LightColor = light_color;
        pl.LightEnergy = light_energy;
        pl.OmniRange = light_range;
        pl.OmniAttenuation = 1.35f;
        pl.ShadowEnabled = false;
        root.AddChild(pl);
    }

    public void _spawn_wall_torch(Vector3 pos, float yaw_deg, int seed_idx, float light_energy = 2.2f, float light_range = 18.0f)
    {
        _spawn_piece("torch_mounted.gltf.glb", pos, yaw_deg, 1.75f, "none", _crypt_iron_mat);
        Vector3 fwd = Vector3.Forward.Rotated(Vector3.Up, deg_to_rad(yaw_deg));
        CavePropFX.attach_torch_fire(this, ((pos + (fwd * 0.56f)) + new Vector3(0.0f, 0.62f, 0.0f)), seed_idx, 0.64f);
        OmniLight3D pl = new OmniLight3D();
        pl.Position = ((pos + (fwd * 0.65f)) + new Vector3(0.0f, 0.85f, 0.0f));
        pl.LightColor = new Color(1.0f, 0.58f, 0.24f);
        pl.LightEnergy = light_energy;
        pl.OmniRange = light_range;
        pl.OmniAttenuation = 1.35f;
        pl.ShadowEnabled = false;
        AddChild(pl);
    }

    public void _spawn_stair_treads(Vector2 a, Vector2 b, float y_a, float y_b, float width, int num_steps, Material tread_mat)
    {
        Vector2 ab = (b - a);
        float L = ab.Length();
        if (((L < 0.1f) || (num_steps < 1)))
        {
            return;
        }
        Vector2 dir2 = (ab / L);
        float yaw = atan2(-dir2.X, -dir2.Y);
        float dy = (((y_a - y_b)) / (float)(num_steps));
        float step_d = (L / (float)(num_steps));
        for (int i = 0; i < num_steps; i++)
        {
            float t = ((((float)(i) + 0.5f)) / (float)(num_steps));
            Vector2 p2 = a.Lerp(b, t);
            float yt = lerpf(y_a, y_b, t);
            float step_h = (absf(dy) + 0.28f);
            BoxMesh bm = new BoxMesh();
            float w_alt = (width + (((((i % 2) == 0)) ? 0.014f : -0.014f)));
            bm.Size = new Vector3(w_alt, step_h, (step_d * 1.14f));
            MeshInstance3D mi = new MeshInstance3D();
            mi.Mesh = bm;
            mi.MaterialOverride = tread_mat;
            mi.Position = new Vector3(p2.X, ((yt - (step_h * 0.5f)) + 0.025f), p2.Y);
            mi.Rotation = mi.Rotation with { Y = yaw };
            AddChild(mi);
        }
    }

    public void _build_barrow_hillside_portal()
    {
        _col_box(this, new Vector3(CX, (EXT_Y - 0.35f), 332.5f), new Vector3(15.0f, 0.70f, 15.0f), LAYER_TERRAIN, Vector3.Zero, "RavineThresholdDeck");
        // Stay on the flat part of the ravine (|x - CX| <= 7.2, z <= 338).
        // Beyond it the rising path used to slice the last row into tiny islands.
        const float startZ = 325f, rowDepth = 4.25f, tileWidth = 4.6f;
        const float slabSize = 4f; // Both flagstone assets span [-2, 2] in X and Z.
        // The cutout follows the subdivided terrain edge (z=324.74 at runtime),
        // not the collision deck's z=325. Carry only the visible stone over it.
        const float lip = .35f;
        _box_mesh(this, new Vector3(CX, EXT_Y - .43f, startZ + (rowDepth * 3f - lip) * .5f),
            new Vector3(tileWidth * 3f, .70f, rowDepth * 3f + lip), _crypt_floor_mat, Vector3.Zero, false);
        for (int row = 0; row < 3; row++)
        {
            for (int column = -1; column <= 1; column++)
            {
                // Step back the two outer ends, keeping every shared edge flush.
                float north = startZ + row * rowDepth - (row == 0 ? lip : 0f);
                float length = row < 2 ? rowDepth : column switch { -1 => 2.9f, 1 => 3.5f, _ => rowDepth };
                float south = startZ + row * rowDepth + length;
                float depth = south - north;
                float z = (north + south) * .5f;
                bool rubble = (row == 1 && column == -1) || (row == 2 && column == 1);
                string asset = rubble ? "floor_tile_large_rocks.gltf.glb" : "floor_tile_large.gltf.glb";
                _spawn_piece(asset, new Vector3(CX + column * tileWidth, EXT_Y, z),
                    column < 0 ? 180f : 0f, new Vector3(tileWidth / slabSize, 1f, depth / slabSize),
                    "none", _crypt_floor_mat);
            }
        }
        List<GArray> cliff_boulders = new List<GArray> { new GArray { new Vector3((CX - 10.6f), (EXT_Y + 3.6f), 323.5f), new Vector3(5.6f, 6.2f, 5.8f), 301, true }, new GArray { new Vector3((CX + 10.6f), (EXT_Y + 3.6f), 323.5f), new Vector3(5.6f, 6.2f, 5.8f), 302, true }, new GArray { new Vector3((CX - 13.6f), (EXT_Y + 3.0f), 330.0f), new Vector3(5.2f, 4.8f, 5.0f), 303, true }, new GArray { new Vector3((CX + 13.6f), (EXT_Y + 3.0f), 330.0f), new Vector3(5.2f, 4.8f, 5.0f), 304, true }, new GArray { new Vector3((CX - 11.4f), (EXT_Y + 1.9f), 337.5f), new Vector3(4.2f, 3.4f, 4.2f), 305, true }, new GArray { new Vector3((CX + 11.4f), (EXT_Y + 1.9f), 337.5f), new Vector3(4.2f, 3.4f, 4.2f), 306, true }, new GArray { new Vector3(CX, (EXT_Y + 11.2f), 320.5f), new Vector3(10.8f, 4.2f, 6.2f), 307, true }, new GArray { new Vector3((CX - 6.6f), (EXT_Y + 9.4f), 321.5f), new Vector3(5.4f, 4.6f, 5.8f), 308, true }, new GArray { new Vector3((CX + 6.6f), (EXT_Y + 9.4f), 321.5f), new Vector3(5.4f, 4.6f, 5.8f), 309, true }, new GArray { new Vector3(CX, (EXT_Y + 10.6f), 314.5f), new Vector3(13.0f, 4.8f, 6.8f), 310, true } };
        foreach (GArray cb in cliff_boulders)
        {
            CavePropFX.spawn_fractured_boulder(this, VVec3(cb[0]), VVec3(cb[1]), _surface_moss_rock_mat, VInt(cb[2]), VBool(cb[3]));
        }
        foreach (Variant _it9 in new GArray { -1.0f, 1.0f })
        {
            float side_s = VFloat(_it9);
            _box_solid(this, new Vector3((CX + (side_s * 6.3f)), (EXT_Y + 4.4f), 324.2f), new Vector3(3.0f, 8.8f, 3.4f), _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, "BarrowArchPier");
            _spawn_piece("pillar_decorated.gltf.glb", new Vector3((CX + (side_s * 5.7f)), EXT_Y, 325.6f), 0.0f, 2.20f, "none", _crypt_trim_mat);
            _spawn_piece("pillar_decorated.gltf.glb", new Vector3((CX + (side_s * 5.7f)), (EXT_Y + 4.2f), 325.6f), 0.0f, 2.20f, "none", _crypt_trim_mat);
            _spawn_brazier(new Vector3((CX + (side_s * 7.6f)), EXT_Y, 331.5f), (110 + (((side_s < 0.0f) ? 0 : 1))), 1.35f, 0.92f, 3.2f, 24.0f);
        }
        _box_solid(this, new Vector3(CX, (EXT_Y + 9.1f), 324.2f), new Vector3(15.6f, 2.2f, 3.6f), _crypt_trim_mat, LAYER_OBSTACLES, Vector3.Zero, "BarrowArchLintel");
        _spawn_piece("sword_shield_gold.gltf.glb", new Vector3(CX, (EXT_Y + 9.1f), 326.25f), 0.0f, 2.0f, "none", _crypt_trim_mat);
        Vector2 tun_a = new Vector2(CX, 326.0f);
        Vector2 tun_b = new Vector2(CX, 289.0f);
        _build_corridor_segment(new GDict { { "a", tun_a }, { "b", tun_b }, { "y_a", EXT_Y }, { "y_b", UPPER_Y }, { "half_w", 4.9f }, { "dir", new Vector2(0.0f, -1.0f) }, { "is_entrance", true } });
        CavePropFX.spawn_vine_batch(this, new List<GDict> { new GDict { { "pos", new Vector3((CX - 3.6f), (EXT_Y + 7.9f), 325.7f) }, { "len", 3.0f }, { "width", 1.4f }, { "rot", 0.4f } }, new GDict { { "pos", new Vector3((CX + 3.8f), (EXT_Y + 8.0f), 325.6f) }, { "len", 3.2f }, { "width", 1.4f }, { "rot", 1.9f } } });
    }

    public void _build_corridor_segment(GDict corr)
    {
        Vector2 a = VVec2(corr["a"]);
        Vector2 b = VVec2(corr["b"]);
        float y_a = VFloat(corr["y_a"]);
        float y_b = VFloat(corr["y_b"]);
        float hw = (float)(DFloat(corr, "half_w", CORR_HALF_W));
        bool is_entrance = DBool(corr, "is_entrance", false);
        Vector2 ab = (b - a);
        float horiz_len = ab.Length();
        if ((horiz_len < 0.2f))
        {
            return;
        }
        Vector2 dir2 = (ab / horiz_len);
        float dy = (y_b - y_a);
        Vector3 chord3 = new Vector3((dir2.X * horiz_len), dy, (dir2.Y * horiz_len));
        float slope_len = chord3.Length();
        Vector3 z_axis = chord3.Normalized();
        Vector3 x_axis = new Vector3(dir2.Y, 0.0f, -dir2.X).Normalized();
        Vector3 y_axis = z_axis.Cross(x_axis).Normalized();
        Basis basis = new Basis(x_axis, y_axis, z_axis);
        Vector3 mid_pos = new Vector3((((a.X + b.X)) * 0.5f), (((y_a + y_b)) * 0.5f), (((a.Y + b.Y)) * 0.5f));
        float eff_len = (slope_len + ((is_entrance ? 1.05f : 1.85f)));
        _oriented_box(this, new Transform3D(basis, (mid_pos - (y_axis * 0.498f))), new Vector3(((hw * 2.0f) + 1.48f), 0.96f, eff_len), _crypt_floor_mat, LAYER_TERRAIN, "CorrFloor");
        _oriented_box(this, new Transform3D(basis, (mid_pos + (y_axis * ((CORR_H + 0.57f))))), new Vector3(((hw * 2.0f) + 2.48f), 1.1f, eff_len), _crypt_ashlar_mat, LAYER_OBSTACLES, "CorrCeil");
        foreach (Variant _it10 in new GArray { -1.0f, 1.0f })
        {
            float side_s = VFloat(_it10);
            _oriented_box(this, new Transform3D(basis, ((mid_pos + (x_axis * ((side_s * ((hw + 0.67f)))))) + (y_axis * ((CORR_H * 0.5f))))), new Vector3(1.26f, (CORR_H + 0.86f), eff_len), _crypt_ashlar_mat, LAYER_OBSTACLES, "CorrWall");
        }
        if ((absf(dy) > 0.35f))
        {
            int steps = clampi((int)(round((absf(dy) * 2.4f))), 6, 36);
            _spawn_stair_treads(a, b, y_a, y_b, (hw * 1.92f), steps, _crypt_floor_mat);
        }
        int num_ribs = maxi(2, (int)((horiz_len / 7.5f)));
        for (int ri = 1; ri < num_ribs; ri++)
        {
            float t = ((float)(ri) / (float)(num_ribs));
            Vector2 rp = a.Lerp(b, t);
            float ry = lerpf(y_a, y_b, t);
            Vector3 r_pos = new Vector3(rp.X, ry, rp.Y);
            _oriented_box(this, new Transform3D(basis, (r_pos + (y_axis * ((CORR_H - 0.15f))))), new Vector3(((hw * 2.0f) + 0.4f), 0.55f, 0.85f), _crypt_trim_mat, LAYER_OBSTACLES, "CorrRib");
            if ((((ri % 2)) == 1))
            {
                float side_sign = ((((((ri / 2)) % 2) == 0)) ? -1.0f : 1.0f);
                Vector3 w_dir = (x_axis * (-side_sign));
                float torch_yaw = rad_to_deg(atan2(-w_dir.X, -w_dir.Z));
                _spawn_wall_torch(((r_pos + (x_axis * ((side_sign * ((hw - 0.14f)))))) + (y_axis * 3.8f)), torch_yaw, (ri + (int)(absf((rp.X + rp.Y)))), 2.2f, 18.0f);
            }
        }
    }

    public void _build_room(GDict room)
    {
        Vector2 c = VVec2(room["center"]);
        Vector2 half = VVec2(room["half"]);
        float fy = VFloat(room["floor_y"]);
        float ceil_h = VFloat(room["ceil_h"]);
        GDict doors = VDict(room["doors"]);
        string theme = str(room["theme"]);
        _box_solid(this, new Vector3(c.X, (fy - 0.50f), c.Y), new Vector3(((half.X * 2.0f) + 2.6f), 1.0f, ((half.Y * 2.0f) + 2.6f)), _crypt_floor_mat, LAYER_TERRAIN, Vector3.Zero, "RoomFloor");
        _box_solid(this, new Vector3(c.X, ((fy + ceil_h) + 0.65f), c.Y), new Vector3(((half.X * 2.0f) + 2.6f), 1.3f, ((half.Y * 2.0f) + 2.6f)), _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, "RoomCeiling");
        _build_room_wall(c, half.X, half.Y, fy, ceil_h, "n", DBool(doors, "n", false));
        _build_room_wall(c, half.X, half.Y, fy, ceil_h, "s", DBool(doors, "s", false));
        _build_room_wall(c, half.X, half.Y, fy, ceil_h, "w", DBool(doors, "w", false));
        _build_room_wall(c, half.X, half.Y, fy, ceil_h, "e", DBool(doors, "e", false));
        foreach (Variant _it11 in new GArray { -1.0f, 1.0f })
        {
            float sx = VFloat(_it11);
            foreach (Variant _it12 in new GArray { -1.0f, 1.0f })
            {
                float sz = VFloat(_it12);
                float px = (c.X + (sx * ((half.X - 1.4f))));
                float pz = (c.Y + (sz * ((half.Y - 1.4f))));
                _spawn_piece("column.gltf.glb", new Vector3(px, fy, pz), 0.0f, new Vector3(1.5f, (ceil_h / 4.2f), 1.5f), "wall", _crypt_trim_mat);
            }
        }
        if ((theme != "squeeze_vault"))
        {
            foreach (Variant _it13 in new GArray { -0.45f, 0.45f })
            {
                float bx_s = VFloat(_it13);
                Vector3 bp = new Vector3((c.X + (bx_s * ((half.X - 1.8f)))), fy, (c.Y + ((((bx_s > 0.0f) ? -0.45f : 0.45f)) * ((half.Y - 1.8f)))));
                _spawn_brazier(bp, ((VInt(room["id"]) * 10) + (((bx_s > 0.0f) ? 1 : 2))), 1.30f, 0.84f, 2.9f, 23.0f);
            }
        }
        int r_id = VInt(room["id"]);
        string _m14 = theme;
        if (_m14 == "vestibule")
        {
            _box_mesh(this, new Vector3(c.X, (fy + 0.30f), c.Y), new Vector3(5.6f, 0.60f, 5.6f), _crypt_trim_mat);
            _spawn_piece("table_long_decorated_A.gltf.glb", new Vector3(c.X, (fy + 0.60f), c.Y), 90.0f, 1.55f, "wall", null);
            _spawn_piece("candle_triple.gltf.glb", new Vector3(c.X, (fy + 1.98f), c.Y), 25.0f, 1.65f, "none", null);
            _place_floor_grid(((c.X - half.X) + 2.8f), ((c.X + half.X) - 2.8f), ((c.Y - half.Y) + 2.8f), ((c.Y + half.Y) - 2.8f), fy, 5.6f);
        }
        else if (_m14 == "sanctum")
        {
            Vector2 entry_d = VVec2(room["entry_dir"]);
            Vector2 back_d = -entry_d;
            Vector2 dais_pos = (new Vector2(c.X, c.Y) - (back_d * 5.2f));
            float yaw_boss = rad_to_deg(atan2(-entry_d.X, -entry_d.Y));
            _box_solid(this, new Vector3(dais_pos.X, (fy + 0.20f), dais_pos.Y), new Vector3(10.8f, 0.40f, 10.8f), _crypt_trim_mat, LAYER_TERRAIN, Vector3.Zero, "SanctumDais");
            _box_solid(this, new Vector3(dais_pos.X, (fy + 0.56f), dais_pos.Y), new Vector3(7.4f, 0.34f, 7.4f), _crypt_ashlar_mat, LAYER_TERRAIN, Vector3.Zero, "SanctumDaisTop");
            _spawn_piece("table_long_decorated_A.gltf.glb", new Vector3(dais_pos.X, (fy + 0.74f), dais_pos.Y), yaw_boss, 1.75f, "wall", _crypt_trim_mat);
            _spawn_piece("chest_gold.glb", new Vector3(dais_pos.X, (fy + 2.30f), dais_pos.Y), yaw_boss, 1.65f, "none", null);
            _spawn_brazier(new Vector3((dais_pos.X - 5.2f), (fy + 0.40f), dais_pos.Y), 91, 1.45f, 0.98f, 3.4f, 26.0f, new Color(0.68f, 0.38f, 0.96f));
            _spawn_brazier(new Vector3((dais_pos.X + 5.2f), (fy + 0.40f), dais_pos.Y), 92, 1.45f, 0.98f, 3.4f, 26.0f, new Color(0.68f, 0.38f, 0.96f));
            OmniLight3D boss_pl = new OmniLight3D();
            boss_pl.Position = new Vector3(dais_pos.X, (fy + 5.6f), dais_pos.Y);
            boss_pl.LightColor = new Color(0.50f, 0.26f, 0.88f);
            boss_pl.LightEnergy = 3.0f;
            boss_pl.OmniRange = 28.0f;
            boss_pl.ShadowEnabled = false;
            AddChild(boss_pl);
        }
        else if (_m14 == "cistern")
        {
            float pw = (half.X * 1.05f);
            float pd = (half.Y * 1.05f);
            _box_solid(this, new Vector3(c.X, (fy - 1.85f), c.Y), new Vector3(pw, 0.45f, pd), _crypt_trim_mat, LAYER_TERRAIN, Vector3.Zero, "CisternBed");
            PlaneMesh wq = new PlaneMesh();
            wq.Size = new Vector2((pw - 0.6f), (pd - 0.6f));
            wq.SubdivideWidth = 16;
            wq.SubdivideDepth = 16;
            MeshInstance3D wmi = new MeshInstance3D();
            wmi.Mesh = wq;
            wmi.MaterialOverride = _water_cistern_mat;
            wmi.Position = new Vector3(c.X, (fy - 0.34f), c.Y);
            wmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(wmi);
            foreach (Variant _it15 in new GArray { (-pd * 0.5f), (pd * 0.5f) })
            {
                float side_z = VFloat(_it15);
                _box_solid(this, new Vector3(c.X, (fy - 0.15f), (c.Y + side_z)), new Vector3((pw + 0.6f), 0.65f, 0.65f), _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, "PoolCurbZ");
            }
            foreach (Variant _it16 in new GArray { (-pw * 0.5f), (pw * 0.5f) })
            {
                float side_x = VFloat(_it16);
                _box_solid(this, new Vector3((c.X + side_x), (fy - 0.15f), c.Y), new Vector3(0.65f, 0.65f, (pd + 0.6f)), _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, "PoolCurbX");
            }
            _box_solid(this, new Vector3(c.X, (fy - 0.04f), c.Y), new Vector3(4.2f, 0.26f, (pd + 0.6f)), _crypt_trim_mat, LAYER_TERRAIN, Vector3.Zero, "CisternBridge");
            PlaneMesh wf = new PlaneMesh();
            wf.Size = new Vector2(3.6f, 7.6f);
            wf.SubdivideDepth = 12;
            MeshInstance3D wfi = new MeshInstance3D();
            wfi.Mesh = wf;
            wfi.MaterialOverride = _water_fall_mat;
            wfi.Position = new Vector3(c.X, (fy + 3.4f), (c.Y - (pd * 0.35f)));
            wfi.RotationDegrees = new Vector3(82.0f, 0.0f, 0.0f);
            wfi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(wfi);
        }
        else if (_m14 == "ossuary")
        {
            _spawn_piece("wall_shelves.gltf.glb", new Vector3(((c.X + half.X) - 1.6f), fy, c.Y), -90.0f, 1.70f, "wall", _crypt_ashlar_mat);
            _spawn_piece("wall_shelves.gltf.glb", new Vector3(((c.X - half.X) + 1.6f), fy, c.Y), 90.0f, 1.70f, "wall", _crypt_ashlar_mat);
            _spawn_piece("chest.glb", new Vector3((c.X + 2.6f), fy, (c.Y + 2.2f)), -35.0f, 1.65f, "wall", null);
            _spawn_piece("keg_decorated.gltf.glb", new Vector3((c.X - 2.8f), fy, (c.Y - 2.2f)), 22.0f, 1.60f, "wall", null);
            _spawn_piece("candle_triple.gltf.glb", new Vector3((c.X - 2.8f), (fy + 1.46f), (c.Y - 2.2f)), 0.0f, 1.65f, "none", null);
        }
        else if (_m14 == "spike_gallery")
        {
            for (int ti = 0; ti < 2; ti++)
            {
                Vector3 sp_pos = new Vector3((c.X + ((((float)(ti) - 0.5f)) * 6.4f)), fy, c.Y);
                _spawn_piece("floor_tile_big_grate.gltf.glb", (sp_pos + new Vector3(0.0f, 0.01f, 0.0f)), 0.0f, 1.45f, "none", _crypt_iron_mat);
                Node3D spk = _spawn_piece("floor_tile_big_spikes.glb", (sp_pos + new Vector3(0.0f, -0.34f, 0.0f)), 0.0f, 1.45f, "none", _crypt_iron_mat);
                if ((spk != null))
                {
                    _timed_spikes.Add(new GDict { { "node", spk }, { "base_y", (fy - 0.34f) }, { "phase", ((float)(ti) * 1.45f) } });
                }
            }
        }
        else if (_m14 == "squeeze_vault")
        {
            Vector2 ed = VVec2(room["entry_dir"]);
            Vector3 g_fwd = new Vector3(ed.X, 0.0f, ed.Y).Normalized();
            Vector3 g_right = new Vector3(-ed.Y, 0.0f, ed.X).Normalized();
            Basis g_basis = new Basis(g_right, Vector3.Up, g_fwd);
            Vector3 gate_origin = (new Vector3(c.X, fy, c.Y) - (g_fwd * 2.4f));
            float gate_yaw = rad_to_deg(atan2(ed.X, ed.Y));
            _spawn_piece("wall_gated.gltf.glb", (gate_origin + new Vector3(0.0f, 1.55f, 0.0f)), gate_yaw, new Vector3(2.1f, 1.9f, 1.7f), "none", _crypt_iron_mat);
            _oriented_box(this, new Transform3D(g_basis, (gate_origin + new Vector3(0.0f, (1.55f + 3.4f), 0.0f))), new Vector3(10.6f, 6.8f, 1.4f), _crypt_iron_mat, LAYER_OBSTACLES, "SqueezePortcullisCol");
            foreach (Variant _it17 in new GArray { -1.0f, 1.0f })
            {
                float ws = VFloat(_it17);
                _oriented_box(this, new Transform3D(g_basis, ((gate_origin + (g_right * ((ws * 8.6f)))) + new Vector3(0.0f, (ceil_h * 0.5f), 0.0f))), new Vector3(7.2f, (ceil_h + 0.6f), 1.5f), _crypt_ashlar_mat, LAYER_OBSTACLES, "SqueezeWingWall");
            }
            Vector3 chest_pos = (new Vector3(c.X, fy, c.Y) + (g_fwd * 5.2f));
            _spawn_piece("chest_gold.glb", chest_pos, (gate_yaw + 180.0f), 1.75f, "wall", null);
            _spawn_brazier((chest_pos + (g_right * 3.8f)), 87, 1.25f, 0.80f, 2.8f, 22.0f, new Color(0.55f, 0.95f, 0.85f));
            _spawn_brazier((chest_pos - (g_right * 3.8f)), 88, 1.25f, 0.80f, 2.8f, 22.0f, new Color(0.55f, 0.95f, 0.85f));
        }
        else
        {
            _spawn_piece("crates_stacked.gltf.glb", new Vector3((c.X + 3.6f), fy, (c.Y + 3.4f)), 30.0f, 1.60f, "wall", null);
            _spawn_piece("barrel_large_decorated.gltf.glb", new Vector3((c.X - 3.8f), fy, (c.Y - 3.4f)), -20.0f, 1.60f, "wall", null);
        }
        CavePropFX.spawn_speleothem_cluster(this, new List<GDict> { new GDict { { "pos", new Vector3((c.X - 5.2f), ((fy + ceil_h) - 0.1f), (c.Y - 4.8f)) }, { "len", 3.2f }, { "rad", 0.45f }, { "seed", (float)(((r_id * 11) + 1)) }, { "ceiling", true } }, new GDict { { "pos", new Vector3((c.X + 5.4f), ((fy + ceil_h) - 0.1f), (c.Y + 4.6f)) }, { "len", 3.4f }, { "rad", 0.48f }, { "seed", (float)(((r_id * 11) + 2)) }, { "ceiling", true } } }, _stone_props_mat);
    }

    public void _build_room_wall(Vector2 center, float hx, float hz, float fy, float ceil_h, string side, bool has_door)
    {
        bool along_x = (((side == "n") || (side == "s")));
        float span = (along_x ? (((hx * 2.0f) + 2.2f)) : (((hz * 2.0f) + 2.2f)));
        Vector3 wall_pos = Vector3.Zero;
        if ((side == "n"))
        {
            wall_pos = new Vector3(center.X, fy, ((center.Y - hz) - 0.6f));
        }
        else if ((side == "s"))
        {
            wall_pos = new Vector3(center.X, fy, ((center.Y + hz) + 0.6f));
        }
        else if ((side == "w"))
        {
            wall_pos = new Vector3(((center.X - hx) - 0.6f), fy, center.Y);
        }
        else
        {
            wall_pos = new Vector3(((center.X + hx) + 0.6f), fy, center.Y);
        }
        float thick = 1.2f;
        float total_h = (ceil_h + 1.2f);
        if (!(has_door))
        {
            Vector3 sz = (along_x ? new Vector3(span, total_h, thick) : new Vector3(thick, total_h, span));
            _box_solid(this, (wall_pos + new Vector3(0.0f, (total_h * 0.5f), 0.0f)), sz, _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, ("RoomWall_" + side));
            return;
        }
        float pier_w = maxf((((span - DOOR_W)) * 0.5f), 0.8f);
        float pier_off = ((DOOR_W * 0.5f) + (pier_w * 0.5f));
        foreach (Variant _it18 in new GArray { -1.0f, 1.0f })
        {
            float s = VFloat(_it18);
            Vector3 p_off = (along_x ? new Vector3((s * pier_off), (total_h * 0.5f), 0.0f) : new Vector3(0.0f, (total_h * 0.5f), (s * pier_off)));
            Vector3 p_sz = (along_x ? new Vector3(pier_w, total_h, thick) : new Vector3(thick, total_h, pier_w));
            _box_solid(this, (wall_pos + p_off), p_sz, _crypt_ashlar_mat, LAYER_OBSTACLES, Vector3.Zero, ("DoorPier_" + side));
        }
        float lintel_h = maxf((total_h - DOOR_H), 0.8f);
        Vector3 l_pos = (wall_pos + new Vector3(0.0f, (DOOR_H + (lintel_h * 0.5f)), 0.0f));
        Vector3 l_sz = (along_x ? new Vector3(DOOR_W, lintel_h, thick) : new Vector3(thick, lintel_h, DOOR_W));
        _box_solid(this, l_pos, l_sz, _crypt_trim_mat, LAYER_OBSTACLES, Vector3.Zero, ("DoorLintel_" + side));
    }
}
