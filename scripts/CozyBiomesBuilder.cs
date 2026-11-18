using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class CozyBiomesBuilder : Node3D
{
    public const int LAYER_OBSTACLES = 4;
    public const float PROP_VIS_END = 260.0f;
    public const float PROP_VIS_MARGIN = 24.0f;
    public StaticBody3D _collider_body = null;
    public GDict _mesh_cache = new GDict();
    public GDict _harmonized_mat_cache = new GDict();
    public List<GDict> _steam_wisps = new List<GDict>();
    public Vector3 _hot_spring_center_w = Vector3.Zero;
    public int _fire_seed_counter = 200;

    public void build_all(Node terrain) => BuildAllPhased(terrain, null).GetAwaiter().GetResult();

    internal async Task BuildAllPhased(Node terrain, DesktopWorldBoot boot)
    {
        foreach (Node ch in GetChildren())
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            RemoveChild(ch);
            ch.QueueFree();
        }
        _steam_wisps.Clear();
        PoolMaterials.Clear();
        _harmonized_mat_cache.Clear();
        _fire_seed_counter = 200;
        _collider_body = new StaticBody3D();
        _collider_body.Name = "CozyBiomesColliders";
        _collider_body.CollisionLayer = (uint)(LAYER_OBSTACLES);
        _collider_body.CollisionMask = (uint)(0);
        AddChild(_collider_body);
        _build_alpine_hot_springs(terrain);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        _build_mesa_oasis(terrain);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        _build_shipwreck_cove(terrain);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        _build_roadside_pois(terrain);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        var wispSet = new HashSet<Node>();
        foreach (GDict w in _steam_wisps)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            MeshInstance3D wn = VObj<MeshInstance3D>(DGet(w, "node"));
            if (wn != null) wispSet.Add(wn);
        }
        bool ShouldSkipCozy(Node n)
        {
            if (wispSet.Contains(n)) return true;
            if (n is MeshInstance3D mi && mi.MaterialOverride is ShaderMaterial sm && sm.Shader != null)
            {
                string rp = sm.Shader.ResourcePath;
                if (!rp.EndsWith("landmark_rock.gdshader")) return true;
            }
            return false;
        }
        foreach (Node ch in GetChildren())
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            if (ch is Node3D biomeRoot && ch != _collider_body)
            {
                await StaticBatchUtility.MergeStaticMeshesPhased(biomeRoot, ShouldSkipCozy, boot);
                StaticBatchUtility.AttachParticleVisibilityGating(biomeRoot);
            }
        }
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if ((_steam_wisps.Count == 0))
        {
            return;
        }
        Camera3D cam = GetViewport().GetCamera3D();
        if (((cam == null) || (cam.GlobalPosition.DistanceSquaredTo(_hot_spring_center_w) > (95.0f * 95.0f))))
        {
            return;
        }
        foreach (GDict w in _steam_wisps)
        {
            MeshInstance3D m = VObj<MeshInstance3D>(w["node"]);
            if ((m == null))
            {
                continue;
            }
            float t = fmod((VFloat(w["phase"]) + (delta * VFloat(w["speed"]))), 1.0f);
            w["phase"] = t;
            Vector3 base_p = VVec3(w["base"]);
            float drift_x = (sin(((t * TAU) + VFloat(w["sway"]))) * 0.55f);
            float drift_z = (cos((((t * TAU) * 0.8f) + VFloat(w["sway"]))) * 0.55f);
            m.Position = (base_p + new Vector3(drift_x, (t * 4.4f), drift_z));
            float sc = lerpf(0.55f, 1.55f, t);
            m.Scale = new Vector3(sc, (sc * 0.65f), sc);
            float alpha = (sin((t * PI)) * 0.11f);
            m.SetInstanceShaderParameter(new StringName("u_alpha"), alpha);
        }
    }

    public float _sample_h(Node terrain, float x, float z)
    {
        if ((terrain is TerrainScene))
        {
            return ((((TerrainScene)terrain) as TerrainScene)).sample_height(x, z);
        }
        if (((terrain != null) && terrain.HasMethod("sample_height")))
        {
            return VFloat(terrain.Call("sample_height", x, z));
        }
        return 22.0f;
    }

    public void _apply_material_recursive(Node node, Material mat)
    {
        if ((node is MeshInstance3D))
        {
            ((((MeshInstance3D)node) as MeshInstance3D)).MaterialOverride = mat;
        }
        foreach (Node ch in node.GetChildren())
        {
            _apply_material_recursive(ch, mat);
        }
    }

    public void _harmonize_prop_mats(Node node, Color tint_mul = default, float min_rough = 0.88f, float max_spec = 0.10f)
    {
        if ((node == null))
        {
            return;
        }
        List<Node> stack = new List<Node> { node };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if ((cur is MeshInstance3D))
            {
                MeshInstance3D mi = (((MeshInstance3D)cur) as MeshInstance3D);
                Mesh m = mi.Mesh;
                if ((m != null))
                {
                    for (int si = 0; si < m.GetSurfaceCount(); si++)
                    {
                        Material src = mi.GetSurfaceOverrideMaterial(si);
                        if ((src == null))
                        {
                            src = m.SurfaceGetMaterial(si);
                        }
                        if ((src is BaseMaterial3D))
                        {
                            string cache_key = FormatArgs("%d|%.3f,%.3f,%.3f|%.2f|%.2f", ((BaseMaterial3D)src).GetInstanceId(), tint_mul.R, tint_mul.G, tint_mul.B, min_rough, max_spec);
                            BaseMaterial3D dup = VObj<BaseMaterial3D>(DGet(_harmonized_mat_cache, cache_key));
                            if ((dup == null))
                            {
                                dup = (((BaseMaterial3D)src).Duplicate() as BaseMaterial3D);
                                dup.AlbedoColor = new Color((dup.AlbedoColor.R * tint_mul.R), (dup.AlbedoColor.G * tint_mul.G), (dup.AlbedoColor.B * tint_mul.B), dup.AlbedoColor.A);
                                dup.Roughness = maxf(dup.Roughness, min_rough);
                                dup.Metallic = minf(dup.Metallic, 0.12f);
                                dup.MetallicSpecular = minf(dup.MetallicSpecular, max_spec);
                                _harmonized_mat_cache[cache_key] = dup;
                            }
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

    public void _configure_vis_recursive(Node node, float vis_end = default, bool cast_sh = true)
    {
        if ((node is GeometryInstance3D))
        {
            GeometryInstance3D gi = (((GeometryInstance3D)node) as GeometryInstance3D);
            gi.VisibilityRangeEnd = vis_end;
            gi.VisibilityRangeEndMargin = ((vis_end > 120.0f) ? PROP_VIS_MARGIN : 12.0f);
            if (!(cast_sh))
            {
                gi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
        }
        foreach (Node ch in node.GetChildren())
        {
            _configure_vis_recursive(ch, vis_end, cast_sh);
        }
    }

    public bool _is_small_ground_clutter(string gltf_path)
    {
        return (((((((gltf_path.EndsWith("Pebble_Round_1.gltf") || gltf_path.EndsWith("Fern_1.gltf")) || gltf_path.EndsWith("Mushroom_Common.gltf")) || gltf_path.EndsWith("Clover_1.gltf")) || gltf_path.EndsWith("Flower_3_Group.gltf")) || gltf_path.EndsWith("Grass_Wispy_Tall.gltf")) || gltf_path.EndsWith("Grass_Common_Tall.gltf")));
    }

    public Node3D _spawn_gltf(Node3D parent, string gltf_path, Vector3 pos, float yaw, Vector3 scale_v, float col_radius = 0.0f, float col_height = 0.0f, Vector3 rot_euler = default, Material mat_override = null, Vector3 box_col_size = default)
    {
        if (!(_mesh_cache.ContainsKey(gltf_path)))
        {
            PackedScene ps = (GD.Load(gltf_path) as PackedScene);
            _mesh_cache[gltf_path] = ps;
        }
        PackedScene scene_res = VObj<PackedScene>(DGet(_mesh_cache, gltf_path));
        if ((scene_res == null))
        {
            return null;
        }
        Node3D inst = (scene_res.Instantiate() as Node3D);
        if ((inst == null))
        {
            return null;
        }
        inst.Position = pos;
        if ((rot_euler != Vector3.Zero))
        {
            inst.Rotation = new Vector3(rot_euler.X, yaw, rot_euler.Z);
        }
        else
        {
            inst.Rotation = inst.Rotation with { Y = yaw };
        }
        bool isLandscapeGrass = gltf_path.StartsWith("res://assets/nature/Grass_", System.StringComparison.Ordinal);
        inst.Scale = isLandscapeGrass ? scale_v with { Y = scale_v.Y * TerrainScene.SurfaceGrassHeightScale } : scale_v;
        bool is_clutter = _is_small_ground_clutter(gltf_path);
        bool is_flat_flagstone = ((((scale_v.Y <= 0.30f) && (col_radius <= 0.0f)) && (box_col_size == Vector3.Zero)));
        _configure_vis_recursive(inst, (is_clutter ? 95.0f : PROP_VIS_END), !(((is_clutter || is_flat_flagstone))));
        if ((mat_override != null))
        {
            _apply_material_recursive(inst, mat_override);
        }
        parent.AddChild(inst);
        Basis basis = Basis.FromEuler(inst.Rotation);
        if ((box_col_size != Vector3.Zero))
        {
            CollisionShape3D cs_b = new CollisionShape3D();
            BoxShape3D bs = new BoxShape3D();
            bs.Size = box_col_size;
            cs_b.Shape = bs;
            cs_b.Transform = new Transform3D(basis, (pos + (basis * new Vector3(0.0f, (box_col_size.Y * 0.5f), 0.0f))));
            _collider_body.AddChild(cs_b);
        }
        else if (((col_radius > 0.05f) && (col_height > 0.05f)))
        {
            CollisionShape3D cs = new CollisionShape3D();
            CylinderShape3D cy = new CylinderShape3D();
            cy.Radius = col_radius;
            cy.Height = col_height;
            cs.Shape = cy;
            cs.Position = (pos + new Vector3(0.0f, (col_height * 0.5f), 0.0f));
            _collider_body.AddChild(cs);
        }
        return inst;
    }

    public void _add_flagstone(Node3D parent, Node terrain, float x, float z, float yaw, float scale_xz, Material rock_mat)
    {
        float sy = _sample_h(terrain, x, z);
        _spawn_gltf(parent, "res://assets/nature/Rock_Medium_1.gltf", new Vector3(x, (sy - 0.34f), z), yaw, new Vector3(scale_xz, 0.26f, (scale_xz * 0.9f)), 0.0f, 0.0f, Vector3.Zero, rock_mat);
    }

    public void _spawn_rock_cluster_with_scree(Node3D parent, Node terrain, Vector2 xz, float main_scale, float yaw, int seed_val, Material rock_mat)
    {
        GArray rocks = new GArray { "res://assets/nature/Rock_Medium_1.gltf", "res://assets/nature/Rock_Medium_2.gltf", "res://assets/nature/Rock_Medium_3.gltf" };
        float y_main = _sample_h(terrain, xz.X, xz.Y);
        _spawn_gltf(parent, VStr(rocks[(seed_val % rocks.Count)]), new Vector3(xz.X, (y_main - (0.22f * main_scale)), xz.Y), yaw, (Vector3.One * main_scale), (0.8f * main_scale), (1.2f * main_scale), Vector3.Zero, rock_mat);
        Vector2 sat_off = (new Vector2(cos((yaw + 0.8f)), sin((yaw + 0.8f))) * ((1.15f * main_scale)));
        Vector2 sat_xz = (xz + sat_off);
        _spawn_gltf(parent, VStr(rocks[(((seed_val + 1)) % rocks.Count)]), new Vector3(sat_xz.X, (_sample_h(terrain, sat_xz.X, sat_xz.Y) - 0.16f), sat_xz.Y), (yaw + 1.4f), (Vector3.One * ((main_scale * 0.52f))), (0.4f * main_scale), (0.65f * main_scale), Vector3.Zero, rock_mat);
        Vector2 peb_xz = (xz + (new Vector2(cos((yaw - 1.1f)), sin((yaw - 1.1f))) * ((1.05f * main_scale))));
        _spawn_gltf(parent, "res://assets/nature/Pebble_Round_1.gltf", new Vector3(peb_xz.X, (_sample_h(terrain, peb_xz.X, peb_xz.Y) - 0.05f), peb_xz.Y), (yaw - 0.6f), (Vector3.One * clampf((main_scale * 0.75f), 0.75f, 1.35f)));
    }

    public OmniLight3D _add_point_light(Node3D parent, Vector3 pos, Color col, float energy = 1.4f, float light_range = 15.0f)
    {
        OmniLight3D omni = new OmniLight3D();
        omni.Position = pos;
        omni.LightColor = col;
        omni.LightEnergy = energy;
        omni.OmniRange = light_range;
        omni.OmniAttenuation = 1.35f;
        omni.ShadowEnabled = false;
        omni.DistanceFadeEnabled = true;
        omni.DistanceFadeBegin = 48.0f;
        omni.DistanceFadeLength = 16.0f;
        parent.AddChild(omni);
        return omni;
    }

    internal readonly List<ShaderMaterial> PoolMaterials = new();

    private void AddPool(Node3D root, LandmarkWater.Basin pool, Color shallow, Color deep, Vector3 impact = default)
    {
        // R is the edge weight, G is *stream classification*. Alpha has no
        // meaning in the water shader. Carry the mesh slightly under its bank;
        // depth then resolves the contact curve, not a 24-sided outline.
        const int sides = 56;
        ReadOnlySpan<float> rings = [.19f, .38f, .56f, .69f, .78f, .86f, .94f, 1.02f, 1.12f];
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Up);
        st.SetColor(new Color(1, 0, 0, 1));
        st.SetUV(new Vector2(.5f, .5f));
        st.AddVertex(Vector3.Zero);
        int first = 1;
        foreach (float r in rings)
        {
            float weight = 1f - WorldLandmarks._smoothstep(.84f, 1.12f, r);
            st.SetColor(new Color(weight, 0, 0, 1));
            for (int i = 0; i < sides; i++)
            {
                float u = MathF.Cos(Mathf.Tau * i / sides) * r;
                float v = MathF.Sin(Mathf.Tau * i / sides) * r;
                Vector2 d = pool.Offset(u, v);
                st.SetUV(new Vector2(.5f + .425f * u, .5f + .425f * v));
                st.AddVertex(new Vector3(d.X, 0, d.Y));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = first + i, b = first + (i + 1) % sides;
                st.AddIndex(first == 1 ? 0 : a - sides);
                st.AddIndex(a);
                st.AddIndex(b);
                if (first == 1) continue;
                st.AddIndex(a - sides);
                st.AddIndex(b);
                st.AddIndex(b - sides);
            }
            first += sides;
        }
        var water = CavePropFX.make_cave_water_mat(shallow, deep, new Color(.83f, .96f, .93f), false, impact, .33f);
        water.SetShaderParameter("landmark_pool", true);
        water.SetShaderParameter("caustic_strength", .67f);
        water.SetShaderParameter("impact_radius", 2.75f);
        PoolMaterials.Add(water);
        root.AddChild(new MeshInstance3D {
            Name = pool.Name, Mesh = st.Commit(), MaterialOverride = water,
            Position = new Vector3(pool.Center.X, pool.Level, pool.Center.Y),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd = PROP_VIS_END + 60f, VisibilityRangeEndMargin = PROP_VIS_MARGIN
        });
    }

    // Core and broken spray share a lip and touchdown. Interior columns let
    // the vertex shader flutter the sheet instead of only moving two edges.
    internal static ArrayMesh FallMesh(Func<float, float, Vector3> point)
    {
        const int rows = 18, cols = 8;
        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int layer = 0; layer < 2; layer++)
        {
            int start = layer * (rows + 1) * (cols + 1);
            st.SetColor(new Color(layer, 0, 0, 1));
            for (int j = 0; j <= rows; j++)
            {
                float t = (float)j / rows;
                Vector3 down = point(MathF.Min(1, t + .025f), 0) - point(MathF.Max(0, t - .025f), 0);
                Vector3 across = (point(t, 1) - point(t, -1)).Normalized();
                Vector3 normal = across.Cross(down).Normalized();
                if (normal.Y < 0) normal = -normal;
                st.SetNormal(normal);
                st.SetTangent(new Plane(across, 1f));
                for (int i = 0; i <= cols; i++)
                {
                    float u = (float)i / cols, side = u * 2f - 1f;
                    float spray = layer * MathF.Sin(MathF.PI * t);
                    st.SetUV(new Vector2(u, t));
                    st.AddVertex(point(t, side * (.98f + .17f * spray)) + normal * (.063f * spray));
                    if (i == 0 || j == 0) continue;
                    int k = start + j * (cols + 1) + i;
                    // Godot uses clockwise fronts. Match the supplied uphill
                    // normal so the light-facing surface isn't treated as backface.
                    st.AddIndex(k - cols - 2); st.AddIndex(k); st.AddIndex(k - cols - 1);
                    st.AddIndex(k - cols - 2); st.AddIndex(k - 1); st.AddIndex(k);
                }
            }
        }
        return st.Commit();
    }

    private void AddCascade(Node3D root, Node terrain, string name, LandmarkWater.Spillway fall, Material rock)
    {
        var sheet = CavePropFX.make_cave_water_mat(new Color(.12f,.60f,.66f), new Color(.055f,.27f,.34f),
            new Color(.86f,.96f,.94f), true, fall.Point(.88f, 0), .93f);
        sheet.SetShaderParameter("landmark_pool", true);
        var anchor = fall.Point(.5f, 0);
        root.AddChild(new MeshInstance3D {
            Name = name, Mesh = FallMesh((t, side) => fall.Point(t, side) - anchor),
            Position = anchor, MaterialOverride = sheet,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = PROP_VIS_END
        });

        // Offset groups rather than a continuous stone ring; the slime still
        // has wide, open beach approaches to either side of the pools.
        int seed = fall.Start < 0 ? 613 : 631;
        foreach (var (t, side, size) in new[] { (.30f, -1.65f, .81f), (.48f, 1.89f, .91f),
                     (.64f, -1.73f, .69f), (.75f, 1.7f, .52f), (.78f, -2.27f, .40f) })
        {
            var p = fall.Point(t, side);
            p.Y = terrain is TerrainScene scene ? scene.sample_surface_exact(p.X, p.Z).W : _sample_h(terrain, p.X, p.Z);
            p.Y -= size * .24f;
            _spawn_gltf(root, "res://assets/nature/Rock_Medium_" + (seed % 3 + 1) + ".gltf",
                p, seed++ * 1.67f, new Vector3(size, size * .87f, size * 1.17f), 0, 0, Vector3.Zero, rock);
        }
    }

    public void _add_real_campfire(Node3D parent, Node terrain, Vector2 center_xz, int seed_val, Material stone_mat = null)
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(seed_val);
        float cy = _sample_h(terrain, center_xz.X, center_xz.Y);
        List<Vector2> stone_offsets = new List<Vector2> { new Vector2(0.68f, 0.14f), new Vector2(0.42f, 0.58f), new Vector2(-0.18f, 0.72f), new Vector2(-0.62f, 0.34f), new Vector2(-0.74f, -0.24f), new Vector2(-0.22f, -0.68f), new Vector2(0.45f, -0.56f) };
        for (int si = 0; si < stone_offsets.Count; si++)
        {
            Vector2 off = (stone_offsets[si] + new Vector2(rng.RandfRange(-0.10f, 0.10f), rng.RandfRange(-0.10f, 0.10f)));
            float sx = (center_xz.X + off.X);
            float sz = (center_xz.Y + off.Y);
            float sy = (_sample_h(terrain, sx, sz) - 0.05f);
            bool use_rock = (((si % 3) == 0));
            float sc = (use_rock ? rng.RandfRange(0.24f, 0.34f) : rng.RandfRange(0.65f, 0.98f));
            _spawn_gltf(parent, (use_rock ? "res://assets/nature/Rock_Medium_1.gltf" : "res://assets/nature/Pebble_Round_1.gltf"), new Vector3(sx, sy, sz), (rng.Randf() * TAU), new Vector3(sc, (sc * 0.85f), sc), 0.0f, 0.0f, Vector3.Zero, (use_rock ? stone_mat : null));
        }
        StandardMaterial3D bark_mat = CavePropFX.make_bark_mat(new Color(0.32f, 0.22f, 0.16f), new Vector2(1.0f, 2.0f));
        for (int li = 0; li < 3; li++)
        {
            float sang = (((float)(li) * 2.1f) + 0.4f);
            MeshInstance3D log_m = new MeshInstance3D();
            log_m.Name = Format("FireStick_%d", li);
            CylinderMesh cm = new CylinderMesh();
            cm.TopRadius = 0.06f;
            cm.BottomRadius = 0.08f;
            cm.Height = 0.95f;
            cm.RadialSegments = 8;
            log_m.Mesh = cm;
            log_m.MaterialOverride = bark_mat;
            log_m.Position = new Vector3(center_xz.X, (cy + 0.14f), center_xz.Y);
            log_m.Rotation = new Vector3(1.18f, sang, 0.18f);
            log_m.VisibilityRangeEnd = PROP_VIS_END;
            parent.AddChild(log_m);
        }
        _fire_seed_counter += 1;
        CavePropFX.attach_torch_fire(parent, new Vector3(center_xz.X, (cy + 0.18f), center_xz.Y), _fire_seed_counter, 0.62f);
        _add_point_light(parent, new Vector3(center_xz.X, (cy + 1.05f), center_xz.Y), new Color(1.0f, 0.66f, 0.30f), 1.65f, 16.0f);
    }

    public void _add_torch_sconce(Node3D parent, Vector3 pos, float yaw, Vector3 scale_v = default)
    {
        Node3D tr = _spawn_gltf(parent, "res://assets/dungeon/torch_lit.gltf.glb", pos, yaw, scale_v, 0.22f, 1.6f);
        _harmonize_prop_mats(tr, new Color(0.74f, 0.68f, 0.60f), 0.90f, 0.08f);
        _fire_seed_counter += 1;
        Vector3 flame_p = (pos + new Vector3(0.0f, (0.42f * scale_v.Y), 0.0f));
        CavePropFX.attach_torch_fire(parent, flame_p, _fire_seed_counter, 0.30f);
        _add_point_light(parent, (flame_p + new Vector3(0.0f, 0.35f, 0.0f)), new Color(1.0f, 0.76f, 0.42f), 1.45f, 16.0f);
    }

    public void _build_alpine_hot_springs(Node terrain)
    {
        Node3D root = new Node3D();
        root.Name = "AlpineHotSprings";
        AddChild(root);
        Vector2 c2 = WorldLandmarks.ALPINE_HOTSPRING_CENTER;
        float cy = _sample_h(terrain, c2.X, c2.Y);
        _hot_spring_center_w = new Vector3(c2.X, cy, c2.Y);
        ShaderMaterial rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.60f, 0.60f, 0.56f) }, { "cool_tint", new Color(0.36f, 0.40f, 0.46f) }, { "moss_tint", new Color(0.22f, 0.46f, 0.18f) }, { "meadow_blend", 0.0f } });
        Vector2 upper_xz = LandmarkWater.Source.Center;
        Vector2 lower_xz = LandmarkWater.Runoff.Center;
        AddPool(root, LandmarkWater.Source, new Color(.21f,.75f,.73f), new Color(.04f,.33f,.37f));
        AddPool(root, LandmarkWater.Thermal, new Color(.15f,.68f,.70f), new Color(.025f,.24f,.32f),
            LandmarkWater.UpperFall.Point(.88f, 0));
        AddPool(root, LandmarkWater.Runoff, new Color(.18f,.67f,.71f), new Color(.035f,.29f,.38f),
            LandmarkWater.LowerFall.Point(.88f, 0));
        AddCascade(root, terrain, "SpringWaterfall", LandmarkWater.UpperFall, rock_mat);
        AddCascade(root, terrain, "SpilloverCascade", LandmarkWater.LowerFall, rock_mat);
        GArray cliff_specs = new GArray { new GArray { new Vector2(-15.5f, -14.5f), new Vector3(5.2f, 5.2f, 4.4f) }, new GArray { new Vector2(-9.0f, -16.0f), new Vector3(4.6f, 4.4f, 3.8f) }, new GArray { new Vector2(-16.5f, -7.0f), new Vector3(4.2f, 3.8f, 3.4f) }, new GArray { new Vector2(-13.5f, 1.8f), new Vector3(3.4f, 2.8f, 2.9f) }, new GArray { new Vector2(-2.0f, -14.5f), new Vector3(4.0f, 3.4f, 3.2f) }, new GArray { new Vector2(-21.0f, -19.0f), new Vector3(5.8f, 5.8f, 4.8f) }, new GArray { new Vector2(-24.5f, -9.5f), new Vector3(5.0f, 4.6f, 4.0f) }, new GArray { new Vector2(5.5f, -17.5f), new Vector3(4.8f, 4.2f, 3.8f) } };
        for (int ci = 0; ci < cliff_specs.Count; ci++)
        {
            Vector2 coff = VVec2(VArr(cliff_specs[ci])[0]);
            Vector3 cr = VVec3(VArr(cliff_specs[ci])[1]);
            float cx = (c2.X + coff.X);
            float cz = (c2.Y + coff.Y);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(cx, (_sample_h(terrain, cx, cz) + (cr.Y * 0.16f)), cz), cr, rock_mat, (10 + ci), true);
        }
        GArray rock_clusters = new GArray { new GArray { new Vector2(-7.5f, -3.2f), .95f, 0.4f }, new GArray { new Vector2(-4.8f, 4.2f), 1.45f, 1.2f }, new GArray { new Vector2(0.4f, 6.2f), 1.20f, 2.1f }, new GArray { new Vector2(3.8f, -5.8f), 1.30f, 2.8f }, new GArray { new Vector2(11.8f, 5.2f), 1.15f, 0.9f }, new GArray { new Vector2(4.4f, 11.4f), 1.10f, 1.7f }, new GArray { new Vector2(-10.2f, -12.4f), 1.55f, 2.4f }, new GArray { new Vector2(-18.0f, 4.5f), 1.75f, 0.7f } };
        for (int rci = 0; rci < rock_clusters.Count; rci++)
        {
            _spawn_rock_cluster_with_scree(root, terrain, (c2 + (VVec2(VArr(rock_clusters[rci])[0]))), VFloat(VArr(rock_clusters[rci])[1]), VFloat(VArr(rock_clusters[rci])[2]), (200 + rci), rock_mat);
        }
        Vector2 dock_xz = (c2 + new Vector2(5.62f, -3.54f));
        float dock_y = _sample_h(terrain, dock_xz.X, dock_xz.Y);
        float dock_yaw = atan2((-dock_xz.X + c2.X), (-dock_xz.Y + c2.Y));
        Basis dock_b = new Basis(Vector3.Up, dock_yaw);
        Vector3 dock_w = new Vector3(dock_xz.X, (dock_y - 0.18f), dock_xz.Y);
        Node3D pier = _spawn_gltf(root, "res://assets/fishing/structure-platform-dock.glb", dock_w, dock_yaw, new Vector3(1.05f, 0.95f, 1.05f), 0.0f, 0.0f, Vector3.Zero, null, new Vector3(5.2f, 0.8f, 2.4f));
        _harmonize_prop_mats(pier, new Color(0.72f, 0.66f, 0.58f), 0.90f, 0.08f);
        Node3D towel_cr = _spawn_gltf(root, "res://assets/dungeon/crates_stacked.gltf.glb", (dock_w + (dock_b * new Vector3(2.8f, 0.04f, -1.6f))), (dock_yaw - 0.4f), (Vector3.One * 1.12f), 0.75f, 1.2f);
        _harmonize_prop_mats(towel_cr, new Color(0.72f, 0.66f, 0.58f), 0.90f, 0.08f);
        Node3D bath_keg = _spawn_gltf(root, "res://assets/dungeon/keg_decorated.gltf.glb", (dock_w + (dock_b * new Vector3(-2.6f, 0.04f, -1.9f))), (dock_yaw + 0.5f), (Vector3.One * 1.15f), 0.75f, 1.2f);
        _harmonize_prop_mats(bath_keg, new Color(0.72f, 0.66f, 0.58f), 0.90f, 0.08f);
        _add_torch_sconce(root, (dock_w + (dock_b * new Vector3(-2.1f, 0.72f, 1.1f))), (dock_yaw + 0.3f));
        _add_torch_sconce(root, (dock_w + (dock_b * new Vector3(2.1f, 0.72f, 1.1f))), (dock_yaw - 0.3f));
        List<Vector2> path_pts = new List<Vector2> { new Vector2(4.2f, 18.5f), new Vector2(6.5f, 15.2f), new Vector2(11.0f, 12.2f), new Vector2(13.2f, 8.2f), new Vector2(12.2f, 4.0f), new Vector2(10.0f, 0.2f), new Vector2(8.0f, -2.2f) };
        for (int pi_s = 0; pi_s < path_pts.Count; pi_s++)
        {
            Vector2 pp = (c2 + path_pts[pi_s]);
            _add_flagstone(root, terrain, pp.X, pp.Y, ((float)(pi_s) * 0.55f), 1.15f, rock_mat);
        }
        StandardMaterial3D bark_mat = CavePropFX.make_bark_mat(new Color(0.78f, 0.72f, 0.66f));
        Vector2 vista_log_xz = (c2 + new Vector2(1.4f, 10.6f));
        CavePropFX.spawn_bark_fallen_log(root, new Vector3(vista_log_xz.X, (_sample_h(terrain, vista_log_xz.X, vista_log_xz.Y) + 0.22f), vista_log_xz.Y), -0.78f, 0.04f, 3.6f, 0.34f, 71, bark_mat, true);
        GArray pine_spots = new GArray { new GArray { new Vector2(-19.0f, 6.0f), 1.15f, 0 }, new GArray { new Vector2(-23.5f, 1.5f), 1.40f, 1 }, new GArray { new Vector2(-26.0f, -14.0f), 1.35f, 0 }, new GArray { new Vector2(-16.0f, -22.5f), 1.50f, 1 }, new GArray { new Vector2(-4.0f, -23.0f), 1.25f, 0 }, new GArray { new Vector2(10.5f, -21.0f), 1.45f, 1 }, new GArray { new Vector2(18.0f, -14.5f), 1.30f, 0 }, new GArray { new Vector2(21.0f, -5.5f), 1.18f, 1 }, new GArray { new Vector2(-11.0f, 14.5f), 1.28f, 0 }, new GArray { new Vector2(-18.5f, 13.0f), 1.52f, 1 } };
        foreach (Variant ps in pine_spots)
        {
            float px = (c2.X + (VVec2(VArr(ps)[0])).X);
            float pz = (c2.Y + (VVec2(VArr(ps)[0])).Y);
            float psc = VFloat(VArr(ps)[1]);
            string p_model = ((VInt(VArr(ps)[2]) == 0) ? "res://assets/nature/Pine_1.gltf" : "res://assets/nature/Pine_2.gltf");
            _spawn_gltf(root, p_model, new Vector3(px, (_sample_h(terrain, px, pz) - 0.30f), pz), (psc * 2.1f), (Vector3.One * psc), (0.55f * psc), (4.2f * psc));
        }
        GArray alpine_flora = new GArray { new GArray { new Vector2(-11.8f, -5.0f), "res://assets/nature/Fern_1.gltf", 1.25f }, new GArray { new Vector2(-10.2f, -2.5f), "res://assets/nature/Mushroom_Common.gltf", 1.15f }, new GArray { new Vector2(-7.8f, 2.2f), "res://assets/nature/Fern_1.gltf", 1.35f }, new GArray { new Vector2(-6.4f, 5.4f), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.20f }, new GArray { new Vector2(-2.2f, -8.8f), "res://assets/nature/Fern_1.gltf", 1.30f }, new GArray { new Vector2(2.6f, -9.2f), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.25f }, new GArray { new Vector2(11.4f, -5.8f), "res://assets/nature/Fern_1.gltf", 1.18f }, new GArray { new Vector2(12.2f, 6.8f), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.25f }, new GArray { new Vector2(5.2f, 13.0f), "res://assets/nature/Fern_1.gltf", 1.22f }, new GArray { new Vector2(-0.5f, 8.8f), "res://assets/nature/Mushroom_Common.gltf", 1.10f } };
        foreach (Variant af in alpine_flora)
        {
            float fx = (c2.X + (VVec2(VArr(af)[0])).X);
            float fz = (c2.Y + (VVec2(VArr(af)[0])).Y);
            _spawn_gltf(root, str(VArr(af)[1]), new Vector3(fx, (_sample_h(terrain, fx, fz) - 0.05f), fz), (fx * 0.3f), (Vector3.One * VFloat(VArr(af)[2])));
        }
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(4108);
        SphereMesh sm = new SphereMesh();
        sm.Radius = 0.85f;
        sm.Height = 1.1f;
        sm.RadialSegments = 12;
        sm.Rings = 6;
        Shader w_shader = new Shader();
        w_shader.Code = """
shader_type spatial;
render_mode unshaded, depth_draw_never;
instance uniform float u_alpha = 0.18;
void fragment() {
	float ndotv = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	ALBEDO = vec3(0.92, 0.98, 1.0);
	ALPHA = u_alpha * pow(ndotv, 2.4);
}

""";
        ShaderMaterial wmat = new ShaderMaterial();
        wmat.Shader = w_shader;
        GArray steam_centers = new GArray { upper_xz, c2, (c2 + new Vector2(2.0f, -1.5f)), (c2 + new Vector2(-2.0f, 1.5f)), lower_xz };
        for (int wi = 0; wi < 10; wi++)
        {
            Vector2 sc_xz = (VVec2(steam_centers[(wi % steam_centers.Count)]) + new Vector2(rng.RandfRange(-1.8f, 1.8f), rng.RandfRange(-1.8f, 1.8f)));
            MeshInstance3D w_mi = new MeshInstance3D();
            w_mi.Name = Format("SteamWisp_%d", wi);
            w_mi.Mesh = sm;
            w_mi.MaterialOverride = wmat;
            w_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            w_mi.VisibilityRangeEnd = 115.0f;
            float surface = wi % 5 == 0 ? LandmarkWater.Source.Level :
                wi % 5 == 4 ? LandmarkWater.Runoff.Level : LandmarkWater.Thermal.Level;
            Vector3 base_p = new Vector3(sc_xz.X, surface + .06f, sc_xz.Y);
            w_mi.Position = base_p;
            w_mi.SetInstanceShaderParameter(new StringName("u_alpha"), 0.18f);
            root.AddChild(w_mi);
            _steam_wisps.Add(new GDict { { "node", w_mi }, { "base", base_p }, { "phase", ((float)(wi) / 10.0f) }, { "speed", rng.RandfRange(0.14f, 0.22f) }, { "sway", (rng.Randf() * TAU) } });
        }
    }

    public void _build_mesa_oasis(Node terrain)
    {
        Node3D root = new Node3D();
        root.Name = "AmberMesaOasis";
        AddChild(root);
        Vector2 c2 = WorldLandmarks.MESA_OASIS_CENTER;
        ShaderMaterial sand_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.76f, 0.44f, 0.24f) }, { "cool_tint", new Color(0.48f, 0.26f, 0.14f) }, { "moss_tint", new Color(0.64f, 0.48f, 0.28f) }, { "meadow_blend", 0.0f } });
        AddPool(root, LandmarkWater.West, new Color(.12f,.65f,.54f), new Color(.02f,.26f,.26f));
        AddPool(root, LandmarkWater.East, new Color(.13f,.67f,.56f), new Color(.02f,.28f,.27f));
        GArray cliff_specs = new GArray { new GArray { new Vector2(-25.0f, -7.5f), new Vector3(7.5f, 5.2f, 6.2f) }, new GArray { new Vector2(-19.0f, -16.0f), new Vector3(8.2f, 6.8f, 6.4f) }, new GArray { new Vector2(-11.0f, -20.5f), new Vector3(7.8f, 6.0f, 5.8f) }, new GArray { new Vector2(-2.0f, -21.5f), new Vector3(8.4f, 7.2f, 6.2f) }, new GArray { new Vector2(7.5f, -19.0f), new Vector3(7.2f, 5.6f, 5.6f) }, new GArray { new Vector2(15.5f, -13.5f), new Vector3(6.4f, 4.4f, 5.0f) }, new GArray { new Vector2(-27.0f, 2.0f), new Vector3(5.8f, 3.8f, 4.8f) }, new GArray { new Vector2(-14.0f, -29.0f), new Vector3(8.0f, 7.4f, 6.4f) }, new GArray { new Vector2(2.0f, -30.5f), new Vector3(7.8f, 7.0f, 6.0f) }, new GArray { new Vector2(14.5f, -26.0f), new Vector3(6.8f, 5.4f, 5.4f) } };
        for (int ci = 0; ci < cliff_specs.Count; ci++)
        {
            Vector2 coff = VVec2(VArr(cliff_specs[ci])[0]);
            Vector3 cr = VVec3(VArr(cliff_specs[ci])[1]);
            float cx = (c2.X + coff.X);
            float cz = (c2.Y + coff.Y);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(cx, (_sample_h(terrain, cx, cz) - (cr.Y * 0.08f)), cz), cr, sand_rock_mat, (30 + ci), true);
        }
        Vector2 aq_origin = (c2 + new Vector2(-11.5f, -8.0f));
        Vector2 aq_dir = new Vector2(0.86f, 0.51f).Normalized();
        float aq_yaw = (atan2(aq_dir.X, aq_dir.Y) + (PI * 0.5f));
        Vector2 aq_p0 = aq_origin;
        Vector2 aq_p1 = (aq_origin + (aq_dir * 6.4f));
        Vector2 aq_p2 = (aq_origin + (aq_dir * 12.6f));
        Vector2 aq_p3 = (aq_origin + (aq_dir * 18.8f));
        _spawn_gltf(root, "res://assets/dungeon/wall_arched.gltf.glb", new Vector3(aq_p0.X, (_sample_h(terrain, aq_p0.X, aq_p0.Y) - 0.14f), aq_p0.Y), aq_yaw, new Vector3(1.42f, 1.40f, 1.42f), 0.0f, 0.0f, Vector3.Zero, sand_rock_mat, new Vector3(4.2f, 3.8f, 1.0f));
        _spawn_gltf(root, "res://assets/dungeon/pillar_decorated.gltf.glb", new Vector3(aq_p1.X, (_sample_h(terrain, aq_p1.X, aq_p1.Y) - 0.12f), aq_p1.Y), (aq_yaw + 0.15f), (Vector3.One * 1.48f), 0.8f, 4.2f, new Vector3(0.05f, (aq_yaw + 0.15f), -0.04f), sand_rock_mat);
        _spawn_gltf(root, "res://assets/dungeon/rubble_large.gltf.glb", new Vector3(aq_p2.X, (_sample_h(terrain, aq_p2.X, aq_p2.Y) - 0.10f), aq_p2.Y), (aq_yaw - 0.25f), (Vector3.One * 1.40f), 0.9f, 1.3f, Vector3.Zero, sand_rock_mat);
        _spawn_gltf(root, "res://assets/dungeon/wall_broken.gltf.glb", new Vector3(aq_p3.X, (_sample_h(terrain, aq_p3.X, aq_p3.Y) - 0.14f), aq_p3.Y), (aq_yaw + 0.05f), new Vector3(1.42f, 1.36f, 1.42f), 0.0f, 0.0f, Vector3.Zero, sand_rock_mat, new Vector3(4.0f, 3.2f, 1.0f));
        GArray bank_clusters = new GArray { new GArray { new Vector2(-10.5f, 4.8f), 1.35f, 0.3f }, new GArray { new Vector2(-3.2f, -3.2f), 1.15f, 1.5f }, new GArray { new Vector2(2.2f, 1.6f), 1.10f, 2.2f }, new GArray { new Vector2(9.8f, -8.5f), 1.45f, 0.8f }, new GArray { new Vector2(12.2f, -2.0f), 1.20f, 2.7f }, new GArray { new Vector2(-14.0f, 9.5f), 1.60f, 1.1f }, new GArray { new Vector2(26.0f, 14.0f), 2.10f, 0.5f }, new GArray { new Vector2(-24.0f, 20.0f), 1.90f, 2.4f }, new GArray { new Vector2(34.0f, -18.0f), 2.20f, 1.8f } };
        for (int bi = 0; bi < bank_clusters.Count; bi++)
        {
            _spawn_rock_cluster_with_scree(root, terrain, (c2 + (VVec2(VArr(bank_clusters[bi])[0]))), VFloat(VArr(bank_clusters[bi])[1]), VFloat(VArr(bank_clusters[bi])[2]), (300 + bi), sand_rock_mat);
        }
        GArray oasis_trees = new GArray { new GArray { new Vector2(-14.5f, -2.5f), 1.25f, 0 }, new GArray { new Vector2(-10.5f, 9.5f), 1.38f, 1 }, new GArray { new Vector2(-2.0f, -12.5f), 1.18f, 0 }, new GArray { new Vector2(8.5f, -12.8f), 1.32f, 1 }, new GArray { new Vector2(15.5f, -6.5f), 1.20f, 0 }, new GArray { new Vector2(-17.5f, 7.0f), 1.40f, 1 }, new GArray { new Vector2(3.5f, 6.8f), 1.10f, 0 } };
        foreach (Variant ot in oasis_trees)
        {
            float tx = (c2.X + (VVec2(VArr(ot)[0])).X);
            float tz = (c2.Y + (VVec2(VArr(ot)[0])).Y);
            float tsc = VFloat(VArr(ot)[1]);
            string tp = ((VInt(VArr(ot)[2]) == 0) ? "res://assets/nature/CommonTree_1.gltf" : "res://assets/nature/CommonTree_2.gltf");
            _spawn_gltf(root, tp, new Vector3(tx, (_sample_h(terrain, tx, tz) - 0.24f), tz), (tsc * 1.9f), (Vector3.One * tsc), (0.55f * tsc), (3.6f * tsc));
        }
        GArray damp_flora = new GArray { new GArray { new Vector2(-9.6f, 1.2f), "res://assets/nature/Fern_1.gltf", 1.30f }, new GArray { new Vector2(-8.2f, 5.4f), "res://assets/nature/Grass_Common_Tall.gltf", 1.25f }, new GArray { new Vector2(-6.4f, -4.6f), "res://assets/nature/Fern_1.gltf", 1.20f }, new GArray { new Vector2(-1.8f, -6.4f), "res://assets/nature/Clover_1.gltf", 1.15f }, new GArray { new Vector2(1.6f, -7.8f), "res://assets/nature/Fern_1.gltf", 1.35f }, new GArray { new Vector2(6.8f, -8.2f), "res://assets/nature/Grass_Common_Tall.gltf", 1.28f }, new GArray { new Vector2(9.4f, -2.2f), "res://assets/nature/Flower_3_Group.gltf", 1.15f }, new GArray { new Vector2(2.4f, 3.2f), "res://assets/nature/Clover_1.gltf", 1.20f }, new GArray { new Vector2(-2.6f, 5.8f), "res://assets/nature/Grass_Common_Tall.gltf", 1.22f }, new GArray { new Vector2(-12.8f, 3.2f), "res://assets/nature/Bush_Common.gltf", 1.12f }, new GArray { new Vector2(10.8f, -9.8f), "res://assets/nature/Bush_Common.gltf", 1.15f }, new GArray { new Vector2(-5.4f, 9.2f), "res://assets/nature/Flower_3_Group.gltf", 1.18f } };
        foreach (Variant df in damp_flora)
        {
            float fx = (c2.X + (VVec2(VArr(df)[0])).X);
            float fz = (c2.Y + (VVec2(VArr(df)[0])).Y);
            Node3D fn = _spawn_gltf(root, str(VArr(df)[1]), new Vector3(fx, (_sample_h(terrain, fx, fz) - 0.06f), fz), (fx * 0.4f), (Vector3.One * VFloat(VArr(df)[2])));
            _harmonize_prop_mats(fn, new Color(0.76f, 0.78f, 0.66f), 0.90f, 0.06f);
        }
        Vector2 camp_xz = (c2 + new Vector2(14.5f, 12.5f));
        GDict camp_frame = WorldLandmarks.get_closest_road_frame(camp_xz);
        Vector2 road_tang = VVec2(camp_frame["tangent"]);
        Vector2 road_perp = new Vector2(-road_tang.Y, road_tang.X);
        float wag_yaw = atan2(road_tang.X, road_tang.Y);
        for (int fi_c = 0; fi_c < 4; fi_c++)
        {
            Vector2 fp = ((camp_xz + (road_tang * (((float)((fi_c - 1)) * 2.3f)))) + (road_perp * ((0.4f * sin((float)(fi_c))))));
            _add_flagstone(root, terrain, fp.X, fp.Y, (wag_yaw + ((float)(fi_c) * 0.4f)), 1.30f, sand_rock_mat);
        }
        Vector2 wag_xz = (camp_xz + (road_perp * 2.4f));
        Node3D wagon = _spawn_gltf(root, "res://assets/village/Prop_Wagon.gltf", new Vector3(wag_xz.X, (_sample_h(terrain, wag_xz.X, wag_xz.Y) - 0.06f), wag_xz.Y), wag_yaw, (Vector3.One * 1.48f), 0.0f, 0.0f, Vector3.Zero, null, new Vector3(3.5f, 2.5f, 2.6f));
        _harmonize_prop_mats(wagon, new Color(0.78f, 0.72f, 0.64f), 0.88f, 0.10f);
        Vector2 cr_xz = ((camp_xz - (road_tang * 4.8f)) + (road_perp * 3.0f));
        Node3D cr_stack = _spawn_gltf(root, "res://assets/dungeon/crates_stacked.gltf.glb", new Vector3(cr_xz.X, (_sample_h(terrain, cr_xz.X, cr_xz.Y) - 0.04f), cr_xz.Y), (wag_yaw - 0.4f), (Vector3.One * 1.42f), 0.85f, 1.6f);
        _harmonize_prop_mats(cr_stack, new Color(0.78f, 0.72f, 0.64f), 0.88f, 0.10f);
        Vector2 bar_xz = ((camp_xz - (road_tang * 2.8f)) + (road_perp * 5.2f));
        Node3D bar_dec = _spawn_gltf(root, "res://assets/dungeon/barrel_large_decorated.gltf.glb", new Vector3(bar_xz.X, (_sample_h(terrain, bar_xz.X, bar_xz.Y) - 0.04f), bar_xz.Y), (wag_yaw + 0.6f), (Vector3.One * 1.35f), 0.8f, 1.3f);
        _harmonize_prop_mats(bar_dec, new Color(0.78f, 0.72f, 0.64f), 0.88f, 0.10f);
        Vector2 fire_xz = ((camp_xz + (road_tang * 4.2f)) - (road_perp * 0.8f));
        Vector2 log_xz = (fire_xz - (road_perp * 2.0f));
        StandardMaterial3D log_bark = CavePropFX.make_bark_mat(new Color(0.84f, 0.78f, 0.70f));
        CavePropFX.spawn_bark_fallen_log(root, new Vector3(log_xz.X, (_sample_h(terrain, log_xz.X, log_xz.Y) + 0.22f), log_xz.Y), wag_yaw, 0.04f, 2.8f, 0.30f, 42, log_bark, true);
        _add_real_campfire(root, terrain, fire_xz, 4211, sand_rock_mat);
    }

    public void _build_shipwreck_cove(Node terrain)
    {
        Node3D root = new Node3D();
        root.Name = "ShipwreckCove";
        AddChild(root);
        float theta = atan2(2260.0f, 1060.0f);
        float r_shore = 2480.0f;
        if (((terrain != null) && terrain.HasMethod("_find_shoreline_radius")))
        {
            r_shore = (VFloat(terrain.Call("_find_shoreline_radius", theta)) - 6.0f);
        }
        Vector2 cove_xz = (new Vector2(cos(theta), sin(theta)) * r_shore);
        WorldLandmarks.shipwreck_cove_xz = cove_xz;
        Vector2 tang = new Vector2(-sin(theta), cos(theta));
        Vector2 outw = new Vector2(cos(theta), sin(theta));
        ShaderMaterial coast_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.54f, 0.54f, 0.52f) }, { "cool_tint", new Color(0.30f, 0.34f, 0.40f) }, { "moss_tint", new Color(0.20f, 0.42f, 0.22f) }, { "meadow_blend", 0.0f } });
        GArray prom_specs = new GArray { new GArray { -19.5f, -13.5f, new Vector3(5.4f, 5.2f, 4.4f) }, new GArray { -14.0f, -9.0f, new Vector3(4.6f, 4.2f, 3.8f) }, new GArray { -16.5f, -2.5f, new Vector3(3.8f, 3.4f, 3.2f) }, new GArray { -15.25f, 3.7f, new Vector3(2.15f, 1.8f, 1.87f) }, new GArray { -25.0f, -10.5f, new Vector3(4.8f, 4.4f, 4.0f) }, new GArray { -27.5f, -3.5f, new Vector3(3.8f, 3.0f, 3.2f) }, new GArray { -8.5f, -14.5f, new Vector3(4.2f, 3.6f, 3.4f) } };
        for (int pi = 0; pi < prom_specs.Count; pi++)
        {
            Vector2 pxz = ((cove_xz + (tang * VFloat(VArr(prom_specs[pi])[0]))) + (outw * VFloat(VArr(prom_specs[pi])[1])));
            Vector3 cr = VVec3(VArr(prom_specs[pi])[2]);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(pxz.X, (_sample_h(terrain, pxz.X, pxz.Y) + (cr.Y * 0.24f)), pxz.Y), cr, coast_rock_mat, (160 + pi), true);
        }
        // The ocean now fills the sculpted intertidal shelves at sea level.
        // Do not double-draw cave water over it or obstruct the player's wake.
        GArray shelf_clusters = new GArray { new GArray { -15.2f, 1.0f, 1.25f, 0.4f }, new GArray { -10.0f, 6.0f, 1.10f, 1.6f }, new GArray { -4.4f, 0.6f, 0.95f, 2.5f }, new GArray { -2.4f, 6.4f, 1.05f, 0.9f }, new GArray { -16.5f, 5.8f, 1.35f, 2.1f } };
        for (int si = 0; si < shelf_clusters.Count; si++)
        {
            GArray sc = VArr(shelf_clusters[si]);
            Vector2 sxz = ((cove_xz + (tang * VFloat(sc[0]))) + (outw * VFloat(sc[1])));
            _spawn_rock_cluster_with_scree(root, terrain, sxz, VFloat(sc[2]), VFloat(sc[3]), (500 + si), coast_rock_mat);
        }
        Vector2 reef_xz = ((cove_xz + (tang * 6.2f)) + (outw * 3.6f));
        _spawn_rock_cluster_with_scree(root, terrain, reef_xz, 1.45f, 0.8f, 520, coast_rock_mat);
        Vector2 hull_xz = ((cove_xz + (tang * 2.2f)) + (outw * 0.9f));
        float hull_y = maxf(_sample_h(terrain, hull_xz.X, hull_xz.Y), 0.35f);
        float yaw = (theta + 0.85f);
        StandardMaterial3D ship_wood = CavePropFX.make_bark_mat(new Color(0.58f, 0.48f, 0.38f), new Vector2(2.0f, 2.0f));
        Node3D main_boat = _spawn_gltf(root, "res://assets/fishing/boat-row-large.glb", new Vector3(hull_xz.X, (hull_y + 0.52f), hull_xz.Y), yaw, (Vector3.One * 1.90f), 0.0f, 0.0f, new Vector3(0.03f, yaw, -0.14f), null, new Vector3(4.8f, 1.4f, 2.2f));
        _harmonize_prop_mats(main_boat, new Color(0.72f, 0.66f, 0.58f), 0.90f, 0.06f);
        Vector2 dock_xz = ((cove_xz - (tang * 1.8f)) - (outw * 2.0f));
        Node3D dock_n = _spawn_gltf(root, "res://assets/fishing/structure-platform-dock.glb", new Vector3(dock_xz.X, (maxf(_sample_h(terrain, dock_xz.X, dock_xz.Y), 0.24f) - 0.24f), dock_xz.Y), (theta + 0.22f), new Vector3(1.25f, 1.05f, 1.25f), 0.0f, 0.0f, new Vector3(0.06f, (theta + 0.22f), -0.05f), null, new Vector3(6.2f, 0.8f, 2.8f));
        _harmonize_prop_mats(dock_n, new Color(0.68f, 0.62f, 0.56f), 0.92f, 0.06f);
        Vector2 skiff_xz = ((cove_xz + (tang * 8.4f)) - (outw * 2.4f));
        Node3D skiff = _spawn_gltf(root, "res://assets/fishing/boat-row-small.glb", new Vector3(skiff_xz.X, (_sample_h(terrain, skiff_xz.X, skiff_xz.Y) + 0.18f), skiff_xz.Y), (yaw + 1.1f), (Vector3.One * 1.45f), 0.0f, 0.0f, new Vector3(0.10f, (yaw + 1.1f), -0.22f), null, new Vector3(3.0f, 1.0f, 1.5f));
        _harmonize_prop_mats(skiff, new Color(0.72f, 0.66f, 0.58f), 0.90f, 0.06f);
        Vector2 pad_xz = ((cove_xz + (tang * 4.8f)) - (outw * 2.4f));
        _spawn_gltf(root, "res://assets/fishing/tool-paddle.glb", new Vector3(pad_xz.X, (_sample_h(terrain, pad_xz.X, pad_xz.Y) + 0.14f), pad_xz.Y), (yaw - 0.5f), (Vector3.One * 1.5f), 0.0f, 0.0f, new Vector3(1.42f, (yaw - 0.5f), 0.15f), ship_wood);
        GArray cargo_specs = new GArray { new GArray { "res://assets/fishing/crate.glb", ((tang * 0.8f) - (outw * 4.6f)), 0.4f, 1.25f, 0.75f, 1.1f }, new GArray { "res://assets/fishing/crate-bottles.glb", ((tang * 2.1f) - (outw * 5.2f)), -0.6f, 1.22f, 0.70f, 1.0f }, new GArray { "res://assets/fishing/barrel.glb", ((-tang * 4.5f) - (outw * 6.8f)), 1.1f, 1.25f, 0.65f, 1.1f }, new GArray { "res://assets/fishing/chest.glb", ((-tang * 6.4f) - (outw * 8.2f)), 0.75f, 1.20f, 0.70f, 0.9f } };
        foreach (Variant cs in cargo_specs)
        {
            Vector2 rel = VVec2(VArr(cs)[1]);
            float cx = (cove_xz.X + rel.X);
            float cz = (cove_xz.Y + rel.Y);
            Node3D cn = _spawn_gltf(root, str(VArr(cs)[0]), new Vector3(cx, (_sample_h(terrain, cx, cz) - 0.04f), cz), VFloat(VArr(cs)[2]), (Vector3.One * VFloat(VArr(cs)[3])), VFloat(VArr(cs)[4]), VFloat(VArr(cs)[5]));
            _harmonize_prop_mats(cn, new Color(0.66f, 0.60f, 0.54f), 0.92f, 0.06f);
        }
        Vector2 camp_xz = ((cove_xz - (tang * 10.2f)) - (outw * 8.4f));
        StandardMaterial3D drift_bark = CavePropFX.make_bark_mat(new Color(0.62f, 0.58f, 0.52f));
        Vector2 seat_xz = ((camp_xz - (outw * 1.9f)) + (tang * 1.2f));
        CavePropFX.spawn_bark_fallen_log(root, new Vector3(seat_xz.X, (_sample_h(terrain, seat_xz.X, seat_xz.Y) + 0.18f), seat_xz.Y), (theta + 0.45f), 0.05f, 3.2f, 0.30f, 53, drift_bark, true);
        Vector2 windbreak_xz = ((camp_xz - (tang * 2.8f)) - (outw * 1.6f));
        CavePropFX.spawn_bark_fallen_log(root, new Vector3(windbreak_xz.X, (_sample_h(terrain, windbreak_xz.X, windbreak_xz.Y) + 0.22f), windbreak_xz.Y), (theta - 0.75f), 0.08f, 3.8f, 0.34f, 54, drift_bark, true);
        _add_real_campfire(root, terrain, camp_xz, 4303, coast_rock_mat);
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(4309);
        for (int gi = 0; gi < 28; gi++)
        {
            float t_pos = (lerpf(-42.0f, 46.0f, ((float)(gi) / 27.0f)) + rng.RandfRange(-2.2f, 2.2f));
            float o_pos = rng.RandfRange(-17.0f, -7.2f);
            float gx = ((cove_xz.X + (tang.X * t_pos)) + (outw.X * o_pos));
            float gz = ((cove_xz.Y + (tang.Y * t_pos)) + (outw.Y * o_pos));
            string g_asset = (((gi % 3) != 0) ? "res://assets/nature/Grass_Wispy_Tall.gltf" : "res://assets/nature/Pebble_Round_1.gltf");
            _spawn_gltf(root, g_asset, new Vector3(gx, (_sample_h(terrain, gx, gz) - 0.06f), gz), (rng.Randf() * TAU), (Vector3.One * rng.RandfRange(0.95f, 1.45f)));
        }
    }

    public void _build_roadside_pois(Node terrain)
    {
        Node3D root = new Node3D();
        root.Name = "RoadsidePOIs";
        AddChild(root);
        WorldLandmarks.roadside_poi_spots.Clear();
        Vector2 web_c = WorldLandmarks.SPIDER_FOREST_CENTER;
        if (((terrain != null) && terrain.HasMethod("get_webwood_center")))
        {
            web_c = VVec2(terrain.Call("get_webwood_center"));
        }
        List<Vector2> candidates = WorldLandmarks.get_roadside_turnout_candidates();
        ShaderMaterial shrine_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.62f, 0.62f, 0.58f) }, { "cool_tint", new Color(0.38f, 0.42f, 0.48f) }, { "moss_tint", new Color(0.22f, 0.50f, 0.20f) } });
        StandardMaterial3D bark_mat = CavePropFX.make_bark_mat(new Color(0.84f, 0.78f, 0.70f));
        for (int idx = 0; idx < candidates.Count; idx++)
        {
            GDict frame = WorldLandmarks.get_closest_road_frame(candidates[idx], web_c);
            Vector2 r_pt = VVec2(frame["point"]);
            Vector2 tang = VVec2(frame["tangent"]);
            Vector2 nrm = VVec2(frame["normal"]);
            float road_yaw = atan2(tang.X, tang.Y);
            Vector2 layby_c = (r_pt + (nrm * 5.6f));
            WorldLandmarks.roadside_poi_spots.Add(layby_c);
            Node3D poi = new Node3D();
            poi.Name = Format("RoadsidePOI_%d", idx);
            root.AddChild(poi);
            int archetype = (idx % 3);
            if ((archetype == 0))
            {
                Vector2 tree_p = ((r_pt + (nrm * 8.4f)) + (tang * 1.6f));
                _spawn_gltf(poi, "res://assets/nature/CommonTree_2.gltf", new Vector3(tree_p.X, (_sample_h(terrain, tree_p.X, tree_p.Y) - 0.24f), tree_p.Y), (road_yaw + 0.5f), (Vector3.One * 1.24f), 0.6f, 3.6f);
                _spawn_rock_cluster_with_scree(poi, terrain, ((r_pt + (nrm * 7.6f)) - (tang * 1.8f)), 1.15f, (road_yaw + 1.1f), (600 + idx), shrine_rock_mat);
                Vector2 log_p = (r_pt + (nrm * 5.8f));
                CavePropFX.spawn_bark_fallen_log(poi, new Vector3(log_p.X, (_sample_h(terrain, log_p.X, log_p.Y) + 0.22f), log_p.Y), road_yaw, 0.04f, 2.9f, 0.30f, (60 + idx), bark_mat, true);
                Vector2 fire_p = ((r_pt + (nrm * 4.0f)) - (tang * 0.4f));
                _add_real_campfire(poi, terrain, fire_p, (4400 + idx), shrine_rock_mat);
                Vector2 pack_p = ((r_pt + (nrm * 6.2f)) + (tang * 2.5f));
                Node3D cr_n = _spawn_gltf(poi, "res://assets/dungeon/crates_stacked.gltf.glb", new Vector3(pack_p.X, (_sample_h(terrain, pack_p.X, pack_p.Y) - 0.04f), pack_p.Y), (road_yaw - 0.3f), (Vector3.One * 1.38f), 0.85f, 1.5f);
                _harmonize_prop_mats(cr_n, new Color(0.76f, 0.70f, 0.62f), 0.88f, 0.10f);
                foreach (Variant _it1 in new GArray { -1.4f, 0.2f, 1.9f })
                {
                    float fsi = VFloat(_it1);
                    Vector2 fp = ((r_pt + (nrm * 4.4f)) + (tang * fsi));
                    _add_flagstone(poi, terrain, fp.X, fp.Y, (road_yaw + (fsi * 0.3f)), 1.05f, shrine_rock_mat);
                }
                foreach (Variant _it2 in new GArray { ((nrm * 7.8f) + (tang * 3.4f)), ((nrm * 6.8f) - (tang * 3.2f)), ((nrm * 8.8f) - (tang * 0.5f)) })
                {
                    Vector2 gf = VVec2(_it2);
                    Vector2 gp = (r_pt + gf);
                    Node3D fn = _spawn_gltf(poi, "res://assets/nature/Fern_1.gltf", new Vector3(gp.X, (_sample_h(terrain, gp.X, gp.Y) - 0.05f), gp.Y), gp.X, (Vector3.One * 1.15f));
                    _harmonize_prop_mats(fn, new Color(0.76f, 0.78f, 0.66f), 0.90f, 0.06f);
                }
            }
            else if ((archetype == 1))
            {
                Vector2 wag_p = (r_pt + (nrm * 5.0f));
                Node3D wag_n = _spawn_gltf(poi, "res://assets/village/Prop_Wagon.gltf", new Vector3(wag_p.X, (_sample_h(terrain, wag_p.X, wag_p.Y) + 0.02f), wag_p.Y), road_yaw, (Vector3.One * 1.48f), 0.0f, 0.0f, Vector3.Zero, null, new Vector3(3.5f, 2.5f, 2.6f));
                _harmonize_prop_mats(wag_n, new Color(0.76f, 0.70f, 0.62f), 0.88f, 0.10f);
                Vector2 fn_p = ((r_pt + (nrm * 4.2f)) + (tang * 4.6f));
                Node3D fn_n = _spawn_gltf(poi, "res://assets/village/Prop_WoodenFence_Single.gltf", new Vector3(fn_p.X, (_sample_h(terrain, fn_p.X, fn_p.Y) - 0.04f), fn_p.Y), (road_yaw + (PI * 0.5f)), (Vector3.One * 1.38f), 0.0f, 0.0f, Vector3.Zero, null, new Vector3(2.4f, 1.2f, 0.4f));
                _harmonize_prop_mats(fn_n, new Color(0.76f, 0.70f, 0.62f), 0.88f, 0.10f);
                Vector2 cr_p = ((r_pt + (nrm * 7.2f)) - (tang * 5.6f));
                Node3D c_n = _spawn_gltf(poi, "res://assets/dungeon/crates_stacked.gltf.glb", new Vector3(cr_p.X, (_sample_h(terrain, cr_p.X, cr_p.Y) - 0.04f), cr_p.Y), (road_yaw - 0.4f), (Vector3.One * 1.35f), 0.85f, 1.5f);
                _harmonize_prop_mats(c_n, new Color(0.76f, 0.70f, 0.62f), 0.88f, 0.10f);
                Vector2 bar_p = ((r_pt + (nrm * 8.2f)) - (tang * 3.2f));
                Node3D b_n = _spawn_gltf(poi, "res://assets/dungeon/barrel_large_decorated.gltf.glb", new Vector3(bar_p.X, (_sample_h(terrain, bar_p.X, bar_p.Y) - 0.04f), bar_p.Y), (road_yaw + 0.7f), (Vector3.One * 1.32f), 0.75f, 1.3f);
                _harmonize_prop_mats(b_n, new Color(0.76f, 0.70f, 0.62f), 0.88f, 0.10f);
                Vector2 trc_p = ((r_pt + (nrm * 3.6f)) + (tang * 2.6f));
                float trc_y = _sample_h(terrain, trc_p.X, trc_p.Y);
                _add_flagstone(poi, terrain, trc_p.X, trc_p.Y, road_yaw, 0.95f, shrine_rock_mat);
                _add_torch_sconce(poi, new Vector3(trc_p.X, (trc_y + 0.02f), trc_p.Y), road_yaw);
                Vector2 tree_p = ((r_pt + (nrm * 8.8f)) - (tang * 2.2f));
                _spawn_gltf(poi, "res://assets/nature/CommonTree_1.gltf", new Vector3(tree_p.X, (_sample_h(terrain, tree_p.X, tree_p.Y) - 0.24f), tree_p.Y), (road_yaw + 1.2f), (Vector3.One * 1.24f), 0.6f, 3.6f);
                _spawn_rock_cluster_with_scree(poi, terrain, ((r_pt + (nrm * 9.0f)) - (tang * 0.2f)), 0.75f, (road_yaw + 0.5f), (620 + idx), shrine_rock_mat);
            }
            else
            {
                Vector2 pil_p = (r_pt + (nrm * 5.2f));
                float pil_y = _sample_h(terrain, pil_p.X, pil_p.Y);
                _spawn_gltf(poi, "res://assets/dungeon/pillar_decorated.gltf.glb", new Vector3(pil_p.X, (pil_y - 0.08f), pil_p.Y), road_yaw, (Vector3.One * 1.35f), 0.75f, 4.0f, new Vector3(0.06f, road_yaw, -0.05f), shrine_rock_mat);
                _spawn_rock_cluster_with_scree(poi, terrain, ((r_pt + (nrm * 6.8f)) + (tang * 1.6f)), 1.15f, (road_yaw + 0.8f), (640 + idx), shrine_rock_mat);
                Vector2 rb_p = ((r_pt + (nrm * 5.6f)) - (tang * 1.7f));
                _spawn_gltf(poi, "res://assets/dungeon/rubble_half.gltf.glb", new Vector3(rb_p.X, (_sample_h(terrain, rb_p.X, rb_p.Y) - 0.05f), rb_p.Y), (road_yaw + 1.1f), (Vector3.One * 1.25f), 0.7f, 0.9f, Vector3.Zero, shrine_rock_mat);
                _spawn_gltf(poi, "res://assets/village/Prop_Vine1.gltf", new Vector3((pil_p.X - (tang.X * 0.5f)), (pil_y + 0.1f), (pil_p.Y - (tang.Y * 0.5f))), road_yaw, (Vector3.One * 1.3f));
                Vector2 cd_p = ((r_pt + (nrm * 4.4f)) + (tang * 1.0f));
                float cd_y = _sample_h(terrain, cd_p.X, cd_p.Y);
                _spawn_gltf(poi, "res://assets/dungeon/candle_triple.gltf.glb", new Vector3(cd_p.X, (cd_y + 0.02f), cd_p.Y), (road_yaw + 0.4f), (Vector3.One * 1.55f));
                _add_point_light(poi, new Vector3(cd_p.X, (cd_y + 0.85f), cd_p.Y), new Color(1.0f, 0.82f, 0.48f), 1.25f, 13.0f);
                foreach (Variant _it3 in new GArray { -1.2f, 0.0f, 1.2f })
                {
                    float fsi = VFloat(_it3);
                    Vector2 fp = ((r_pt + (nrm * 3.6f)) + (tang * fsi));
                    _add_flagstone(poi, terrain, fp.X, fp.Y, (road_yaw + (fsi * 0.4f)), 0.95f, shrine_rock_mat);
                }
                foreach (Variant _it4 in new GArray { ((nrm * 6.6f) - (tang * 2.4f)), ((nrm * 7.2f) + (tang * 0.2f)) })
                {
                    Vector2 gf = VVec2(_it4);
                    Vector2 gp = (r_pt + gf);
                    Node3D fn = _spawn_gltf(poi, "res://assets/nature/Fern_1.gltf", new Vector3(gp.X, (_sample_h(terrain, gp.X, gp.Y) - 0.05f), gp.Y), gp.Y, (Vector3.One * 1.18f));
                    _harmonize_prop_mats(fn, new Color(0.76f, 0.78f, 0.66f), 0.90f, 0.06f);
                }
            }
        }
    }
}
