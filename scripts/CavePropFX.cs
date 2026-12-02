using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class CavePropFX : RefCounted
{
    public const int LAYER_TERRAIN = 1;
    public const int LAYER_OBSTACLES = 4;
    public static GDict _shared_cache = new GDict();

    public static Texture2D _get_tex(string path)
    {
        if (_shared_cache.ContainsKey(path))
        {
            return VObj<Texture2D>(_shared_cache[path]);
        }
        Texture2D t = (GD.Load(path) as Texture2D);
        _shared_cache[path] = t;
        return t;
    }

    public static ShaderMaterial make_rock_shader_mat(GDict cfg = null)
    {
        cfg ??= new GDict();
        Shader sh = (GD.Load("res://shaders/landmark_rock.gdshader") as Shader);
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = sh;
        mat.SetShaderParameter(new StringName("rock_texture"), _get_tex("res://terrain/textures/rock_albedo.jpg"));
        mat.SetShaderParameter(new StringName("floor_texture"), _get_tex("res://terrain/textures/dirt_albedo.jpg"));
        mat.SetShaderParameter(new StringName("rock_warm_tint"), DColor(cfg, "warm_tint", new Color(0.76f, 0.72f, 0.65f)));
        mat.SetShaderParameter(new StringName("rock_cool_tint"), DColor(cfg, "cool_tint", new Color(0.46f, 0.50f, 0.58f)));
        mat.SetShaderParameter(new StringName("moss_tint"), DColor(cfg, "moss_tint", new Color(0.32f, 0.66f, 0.24f)));
        mat.SetShaderParameter(new StringName("triplanar_scale"), (float)(DFloat(cfg, "triplanar_scale", 0.26f)));
        mat.SetShaderParameter(new StringName("normal_bump_strength"), (float)(DFloat(cfg, "bump", 1.25f)));
        mat.SetShaderParameter(new StringName("meadow_blend_enable"), (float)(DFloat(cfg, "meadow_blend", 1.0f)));
        mat.SetShaderParameter(new StringName("meadow_sky_min"), (float)(DFloat(cfg, "meadow_sky_min", 0.76f)));
        mat.SetShaderParameter(new StringName("abyss_glow_pos"), DVec3(cfg, "abyss_pos", new Vector3(0.0f, -9999.0f, 0.0f)));
        mat.SetShaderParameter(new StringName("abyss_glow_col"), DColor(cfg, "abyss_col", new Color(0.18f, 0.42f, 0.52f)));
        mat.SetShaderParameter(new StringName("abyss_glow_radius"), (float)(DFloat(cfg, "abyss_radius", 18.0f)));
        foreach (Variant _it1 in new GArray { "rough_dry", "rough_wet", "spec_dry", "spec_wet", "spec_light_strength", "bump_detail_scale" })
        {
            string p_key = VStr(_it1);
            if (cfg.ContainsKey(p_key))
            {
                mat.SetShaderParameter(new StringName(p_key), VFloat(cfg[p_key]));
            }
        }
        return mat;
    }

    public static ShaderMaterial make_cave_water_mat(Color shallow = default, Color deep = default, Color foam = default, bool is_waterfall = false, Vector3 impact_pos = default, float flow_speed = 0.28f)
    {
        Shader sh = (GD.Load("res://terrain/cave_water.gdshader") as Shader);
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = sh;
        mat.SetShaderParameter(new StringName("is_waterfall"), is_waterfall);
        mat.SetShaderParameter(new StringName("shallow_color"), shallow);
        mat.SetShaderParameter(new StringName("deep_color"), deep);
        mat.SetShaderParameter(new StringName("foam_color"), foam);
        mat.SetShaderParameter(new StringName("waterfall_impact_world"), impact_pos);
        mat.SetShaderParameter(new StringName("flow_speed"), flow_speed);
        return mat;
    }

    public static StandardMaterial3D make_bark_mat(Color tint = default, Vector2 uv_scale = default)
    {
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.AlbedoTexture = _get_tex("res://assets/nature/Bark_NormalTree.png");
        mat.NormalEnabled = true;
        mat.NormalTexture = _get_tex("res://assets/nature/Bark_NormalTree_Normal.png");
        mat.NormalScale = 1.15f;
        mat.AlbedoColor = tint;
        mat.Roughness = 0.92f;
        mat.Metallic = 0.02f;
        mat.Uv1Scale = new Vector3(uv_scale.X, uv_scale.Y, 1.0f);
        return mat;
    }

    public static StandardMaterial3D make_diffuse_rock_mat(Color tint = default)
    {
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.AlbedoTexture = _get_tex("res://assets/nature/Rocks_Diffuse.png");
        mat.AlbedoColor = tint;
        mat.Roughness = 0.93f;
        mat.Metallic = 0.02f;
        mat.Uv1Scale = new Vector3(2.2f, 2.2f, 1.0f);
        return mat;
    }

    public static MeshInstance3D mount_baked_cavern(Node3D parent, string res_prefix, ShaderMaterial rock_mat, bool mount_floor = true, Vector3 local_offset = default)
    {
        Mesh mesh = (GD.Load((res_prefix + "_mesh.res")) as Mesh);
        if ((mesh == null))
        {
            return null;
        }
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = (res_prefix.GetFile() + "_Mesh");
        mi.Mesh = mesh;
        mi.MaterialOverride = rock_mat;
        mi.Position = local_offset;
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided;
        parent.AddChild(mi);
        if (mount_floor)
        {
            Shape3D floor_sh = (GD.Load((res_prefix + "_floor_shape.res")) as Shape3D);
            if ((floor_sh != null))
            {
                StaticBody3D sb_f = new StaticBody3D();
                sb_f.Name = "BakedFloorCol";
                sb_f.CollisionLayer = (uint)(LAYER_TERRAIN);
                sb_f.CollisionMask = (uint)(0);
                sb_f.Position = local_offset;
                CollisionShape3D cs_f = new CollisionShape3D();
                cs_f.Shape = floor_sh;
                sb_f.AddChild(cs_f);
                parent.AddChild(sb_f);
            }
        }
        Shape3D wall_sh = (GD.Load((res_prefix + "_wall_shape.res")) as Shape3D);
        if ((wall_sh != null))
        {
            StaticBody3D sb_w = new StaticBody3D();
            sb_w.Name = "BakedWallCol";
            sb_w.CollisionLayer = (uint)(LAYER_OBSTACLES);
            sb_w.CollisionMask = (uint)(0);
            sb_w.Position = local_offset;
            CollisionShape3D cs_w = new CollisionShape3D();
            cs_w.Shape = wall_sh;
            sb_w.AddChild(cs_w);
            parent.AddChild(sb_w);
        }
        return mi;
    }

    public static Mesh extract_gltf_mesh(string gltf_path)
    {
        string key = ("mesh_" + gltf_path);
        if (_shared_cache.ContainsKey(key))
        {
            return VObj<Mesh>(_shared_cache[key]);
        }
        PackedScene ps = (GD.Load(gltf_path) as PackedScene);
        if ((ps == null))
        {
            return null;
        }
        Node root = ps.Instantiate();
        Mesh found = null;
        List<Node> stack = new List<Node> { root };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if (((cur is MeshInstance3D) && (((((MeshInstance3D)cur) as MeshInstance3D)).Mesh != null)))
            {
                found = (((((MeshInstance3D)cur) as MeshInstance3D)).Mesh.Duplicate() as Mesh);
                for (int si = 0; si < found.GetSurfaceCount(); si++)
                {
                    Material om = ((((MeshInstance3D)cur) as MeshInstance3D)).GetSurfaceOverrideMaterial(si);
                    if ((om != null))
                    {
                        found.SurfaceSetMaterial(si, om);
                    }
                }
                break;
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Add(ch);
            }
        }
        root.Free();
        _shared_cache[key] = found;
        return found;
    }

    public static MultiMeshInstance3D spawn_gltf_batch(Node3D parent, string batch_name, string gltf_path, List<Transform3D> transforms, Material mat_override = null, bool cast_shadows = false)
    {
        if ((transforms.Count == 0))
        {
            return null;
        }
        Mesh mesh = extract_gltf_mesh(gltf_path);
        if ((mesh == null))
        {
            return null;
        }
        MultiMesh mm = new MultiMesh();
        mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        mm.Mesh = mesh;
        mm.InstanceCount = transforms.Count;
        for (int i = 0; i < transforms.Count; i++)
        {
            mm.SetInstanceTransform(i, transforms[i]);
        }
        MultiMeshInstance3D mmi = new MultiMeshInstance3D();
        mmi.Name = batch_name;
        mmi.Multimesh = mm;
        if ((mat_override != null))
        {
            mmi.MaterialOverride = mat_override;
        }
        mmi.CastShadow = (cast_shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        parent.AddChild(mmi);
        return mmi;
    }

    public static ArrayMesh build_speleothem_mesh(float length, float base_r, float seed_val, bool is_ceiling)
    {
        string key = FormatArgs("spel_%.1f_%.2f_%s_%.1f", length, base_r, (is_ceiling ? "c" : "f"), fmod(seed_val, 7.0f));
        if (_shared_cache.ContainsKey(key))
        {
            return VObj<ArrayMesh>(_shared_cache[key]);
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int segs = 10;
        int rings = 7;
        GArray pts = new GArray();
        GArray uvs = new GArray();
        GArray cols = new GArray();
        GArray outs = new GArray();
        for (int ri = 0; ri < (rings + 1); ri++)
        {
            float v = ((float)(ri) / (float)(rings));
            float y = (is_ceiling ? (-v * length) : (v * length));
            float taper = pow(maxf((1.0f - (v * 0.90f)), 0.06f), 1.35f);
            float ring_r = ((base_r * taper) * ((1.0f + (0.14f * sin(((v * 9.0f) + seed_val))))));
            List<Vector3> rp = new List<Vector3>();
            List<Vector2> ruv = new List<Vector2>();
            List<Color> rc = new List<Color>();
            List<Vector3> ro = new List<Vector3>();
            for (int si = 0; si < segs; si++)
            {
                float u = ((float)(si) / (float)(segs));
                float ang = (u * TAU);
                float rib = ((1.0f + (0.18f * sin((((ang * 4.0f) + (v * 3.0f)) + seed_val)))) + (0.10f * cos(((ang * 7.0f) - seed_val))));
                float rr = (ring_r * rib);
                float px = (cos(ang) * rr);
                float pz = (sin(ang) * rr);
                rp.Add(new Vector3(px, y, pz));
                ruv.Add(new Vector2((u * 2.0f), ((v * length) * 0.45f)));
                float ao = lerpf(0.38f, 0.85f, v);
                rc.Add(new Color(ao, 0.08f, 0.48f, 0.55f));
                ro.Add(new Vector3(px, (!(is_ceiling) ? 0.25f : -0.25f), pz).Normalized());
            }
            pts.Add(Variant.From(rp.ToArray()));
            uvs.Add(Variant.From(ruv.ToArray()));
            cols.Add(Variant.From(rc.ToArray()));
            outs.Add(Variant.From(ro.ToArray()));
        }
        CaveSystem._emit_smooth_grid(st, pts, uvs, cols, outs, false, true, false, 0.0f);
        st.GenerateTangents();
        ArrayMesh m = st.Commit();
        _shared_cache[key] = m;
        return m;
    }

    public static void spawn_speleothem_cluster(Node3D parent, List<GDict> specs, Material mat)
    {
        for (int i = 0; i < specs.Count; i++)
        {
            GDict s = specs[i];
            Vector3 pos = VVec3(s["pos"]);
            float len_m = (float)(DFloat(s, "len", 3.4f));
            float rad_m = (float)(DFloat(s, "rad", 0.42f));
            bool ceil_flag = DBool(s, "ceiling", true);
            float seed_v = (((float)(i) * 2.37f) + (float)(DFloat(s, "seed", 0.0f)));
            MeshInstance3D mi = new MeshInstance3D();
            mi.Mesh = build_speleothem_mesh(len_m, rad_m, seed_v, ceil_flag);
            mi.MaterialOverride = mat;
            mi.Position = pos;
            mi.Rotation = mi.Rotation with { Y = fmod((seed_v * 1.9f), TAU) };
            parent.AddChild(mi);
            if (DBool(s, "collider", false))
            {
                StaticBody3D sb = new StaticBody3D();
                sb.CollisionLayer = (uint)(LAYER_OBSTACLES);
                sb.CollisionMask = (uint)(0);
                CollisionShape3D cs = new CollisionShape3D();
                CapsuleShape3D cap = new CapsuleShape3D();
                cap.Radius = (rad_m * 0.72f);
                cap.Height = len_m;
                cs.Shape = cap;
                sb.Position = new Vector3(0.0f, (((ceil_flag ? -len_m : len_m)) * 0.5f), 0.0f);
                sb.AddChild(cs);
                mi.AddChild(sb);
            }
        }
    }

    public static void spawn_vine_batch(Node3D parent, List<GDict> points)
    {
        if ((points.Count == 0))
        {
            return;
        }
        string key = "vine_mesh_shared";
        ArrayMesh mesh = VObj<ArrayMesh>(DGet(_shared_cache, key, default));
        if ((mesh == null))
        {
            SurfaceTool st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float t0 = ((float)(i) / (float)(segs));
                float t1 = ((float)((i + 1)) / (float)(segs));
                float w0 = lerpf(0.24f, 0.03f, t0);
                float w1 = lerpf(0.24f, 0.03f, t1);
                float x0 = (sin((t0 * 4.5f)) * 0.06f);
                float x1 = (sin((t1 * 4.5f)) * 0.06f);
                foreach (Variant _it2 in new GArray { 0.0f, (PI * 0.5f) })
                {
                    float ang = VFloat(_it2);
                    float ca = cos(ang);
                    float sa = sin(ang);
                    Vector3 d0 = new Vector3((w0 * ca), 0.0f, (w0 * sa));
                    Vector3 d1 = new Vector3((w1 * ca), 0.0f, (w1 * sa));
                    Vector3 n = new Vector3(-sa, 0.0f, ca);
                    Vector3 a0 = (new Vector3(x0, -t0, 0.0f) - d0);
                    Vector3 b0 = (new Vector3(x0, -t0, 0.0f) + d0);
                    Vector3 a1 = (new Vector3(x1, -t1, 0.0f) - d1);
                    Vector3 b1 = (new Vector3(x1, -t1, 0.0f) + d1);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(0.0f, t0));
                    st.AddVertex(a0);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(1.0f, t0));
                    st.AddVertex(b0);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(1.0f, t1));
                    st.AddVertex(b1);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(0.0f, t0));
                    st.AddVertex(a0);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(1.0f, t1));
                    st.AddVertex(b1);
                    st.SetNormal(n);
                    st.SetUV(new Vector2(0.0f, t1));
                    st.AddVertex(a1);
                }
            }
            mesh = st.Commit();
            _shared_cache[key] = mesh;
        }
        StandardMaterial3D vine_mat = new StandardMaterial3D();
        vine_mat.AlbedoTexture = _get_tex("res://assets/nature/Leaves.png");
        vine_mat.AlbedoColor = new Color(0.26f, 0.34f, 0.22f);
        vine_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
        vine_mat.AlphaScissorThreshold = 0.38f;
        vine_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        vine_mat.Roughness = 0.88f;
        MultiMesh mm = new MultiMesh();
        mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        mm.Mesh = mesh;
        mm.InstanceCount = points.Count;
        for (int i = 0; i < points.Count; i++)
        {
            GDict pt = points[i];
            Basis basis = Basis.FromEuler(new Vector3(0.0f, (float)(DFloat(pt, "rot", ((float)(i) * 1.3f))), 0.0f));
            float sx = (float)(DFloat(pt, "width", 1.1f));
            float sy = (float)(DFloat(pt, "len", 3.5f));
            basis = basis.Scaled(new Vector3(sx, sy, sx));
            mm.SetInstanceTransform(i, new Transform3D(basis, VVec3(pt["pos"])));
        }
        MultiMeshInstance3D mmi = new MultiMeshInstance3D();
        mmi.Name = "CaveVines";
        mmi.Multimesh = mm;
        mmi.MaterialOverride = vine_mat;
        mmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        parent.AddChild(mmi);
    }

    public static Node3D attach_torch_fire(Node3D parent, Vector3 pos, int seed_idx, float flame_scale = 0.65f)
    {
        Node3D pivot = new Node3D();
        pivot.Name = Format("FireVFX_%d", seed_idx);
        pivot.Position = pos;
        pivot.Scale = (Vector3.One * flame_scale);
        parent.AddChild(pivot);
        ImageTexture noise_tex = CaveSystem._get_fire_noise_tex();
        ImageTexture flipbook_tex = CaveSystem._get_fire_flipbook_tex();
        ArrayMesh coal_mesh = CaveSystem._build_brazier_coal_bed_mesh();
        ArrayMesh cards_mesh = CaveSystem._build_crossed_flame_cards_mesh();
        Shader coal_shader = (GD.Load("res://terrain/cave_weird_torch.gdshader") as Shader);
        Shader card_shader = (GD.Load("res://shaders/torch_flame_card.gdshader") as Shader);
        Shader part_shader = (GD.Load("res://shaders/torch_flame_particle.gdshader") as Shader);
        Shader smoke_shader = (GD.Load("res://shaders/torch_smoke.gdshader") as Shader);
        Shader ember_shader = (GD.Load("res://shaders/torch_ember.gdshader") as Shader);
        Shader haze_shader = (GD.Load("res://shaders/torch_heat_haze.gdshader") as Shader);
        float side_seed = ((float)(seed_idx) * 1.37f);
        Aabb vfx_bounds = new Aabb(new Vector3(-1.8f, -0.5f, -1.8f), new Vector3(3.6f, 5.5f, 3.6f));
        ShaderMaterial coal_mat = new ShaderMaterial();
        coal_mat.Shader = coal_shader;
        coal_mat.SetShaderParameter(new StringName("veil_tex"), noise_tex);
        coal_mat.SetShaderParameter(new StringName("torch_side_seed"), side_seed);
        coal_mat.SetShaderParameter(new StringName("awaken_amount"), 0.0f);
        MeshInstance3D coal_mi = new MeshInstance3D();
        coal_mi.Mesh = coal_mesh;
        coal_mi.MaterialOverride = coal_mat;
        coal_mi.Position = new Vector3(0.0f, -0.02f, 0.0f);
        coal_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        pivot.AddChild(coal_mi);
        if ((haze_shader != null))
        {
            ShaderMaterial haze_mat = new ShaderMaterial();
            haze_mat.Shader = haze_shader;
            haze_mat.RenderPriority = -1;
            haze_mat.SetShaderParameter(new StringName("noise_tex"), noise_tex);
            haze_mat.SetShaderParameter(new StringName("torch_seed"), side_seed);
            haze_mat.SetShaderParameter(new StringName("awaken_amount"), 0.0f);
            QuadMesh haze_q = new QuadMesh();
            haze_q.Size = new Vector2(1.25f, 1.75f);
            MeshInstance3D haze_mi = new MeshInstance3D();
            haze_mi.Mesh = haze_q;
            haze_mi.MaterialOverride = haze_mat;
            haze_mi.Position = new Vector3(0.0f, 1.12f, 0.0f);
            haze_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            haze_mi.VisibilityRangeEnd = 42.0f;
            pivot.AddChild(haze_mi);
        }
        ShaderMaterial card_mat = new ShaderMaterial();
        card_mat.Shader = card_shader;
        card_mat.RenderPriority = 1;
        card_mat.SetShaderParameter(new StringName("noise_tex"), noise_tex);
        card_mat.SetShaderParameter(new StringName("torch_seed"), side_seed);
        card_mat.SetShaderParameter(new StringName("awaken_amount"), 0.0f);
        MeshInstance3D cards_mi = new MeshInstance3D();
        cards_mi.Mesh = cards_mesh;
        cards_mi.MaterialOverride = card_mat;
        cards_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        pivot.AddChild(cards_mi);
        if ((part_shader != null))
        {
            ShaderMaterial fp_mat = new ShaderMaterial();
            fp_mat.Shader = part_shader;
            fp_mat.RenderPriority = 2;
            fp_mat.SetShaderParameter(new StringName("flipbook_tex"), flipbook_tex);
            QuadMesh fp_q = new QuadMesh();
            fp_q.Size = new Vector2(0.88f, 1.12f);
            ParticleProcessMaterial fp_pm = new ParticleProcessMaterial();
            fp_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere;
            fp_pm.EmissionSphereRadius = 0.24f;
            fp_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
            fp_pm.Spread = 14.0f;
            fp_pm.InitialVelocityMin = 0.85f;
            fp_pm.InitialVelocityMax = 1.45f;
            fp_pm.Gravity = new Vector3(0.0f, 0.72f, 0.0f);
            fp_pm.DampingMin = 0.35f;
            fp_pm.DampingMax = 0.65f;
            fp_pm.ScaleMin = 0.65f;
            fp_pm.ScaleMax = 1.05f;
            fp_pm.AnimSpeedMin = 0.85f;
            fp_pm.AnimSpeedMax = 1.25f;
            fp_pm.AnimOffsetMax = 1.0f;
            GpuParticles3D fp_gp = new GpuParticles3D();
            fp_gp.Amount = 16;
            fp_gp.Lifetime = 0.92f;
            fp_gp.Preprocess = 1.4f;
            fp_gp.LocalCoords = true;
            fp_gp.CustomAabb = vfx_bounds;
            fp_gp.ProcessMaterial = fp_pm;
            fp_gp.DrawPass1 = fp_q;
            fp_gp.MaterialOverride = fp_mat;
            fp_gp.Position = new Vector3(0.0f, 0.06f, 0.0f);
            fp_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            pivot.AddChild(fp_gp);
        }
        if ((smoke_shader != null))
        {
            ShaderMaterial sm_mat = new ShaderMaterial();
            sm_mat.Shader = smoke_shader;
            sm_mat.RenderPriority = 0;
            sm_mat.SetShaderParameter(new StringName("noise_tex"), noise_tex);
            QuadMesh sm_q = new QuadMesh();
            sm_q.Size = new Vector2(1.12f, 1.12f);
            ParticleProcessMaterial sm_pm = new ParticleProcessMaterial();
            sm_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere;
            sm_pm.EmissionSphereRadius = 0.22f;
            sm_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
            sm_pm.Spread = 12.0f;
            sm_pm.InitialVelocityMin = 0.68f;
            sm_pm.InitialVelocityMax = 1.02f;
            sm_pm.Gravity = new Vector3(0.0f, 0.14f, 0.0f);
            sm_pm.ScaleMin = 0.75f;
            sm_pm.ScaleMax = 1.15f;
            sm_pm.AnimOffsetMax = 1.0f;
            GpuParticles3D sm_gp = new GpuParticles3D();
            sm_gp.Amount = 10;
            sm_gp.Lifetime = 2.5f;
            sm_gp.Preprocess = 2.5f;
            sm_gp.LocalCoords = true;
            sm_gp.CustomAabb = vfx_bounds;
            sm_gp.ProcessMaterial = sm_pm;
            sm_gp.DrawPass1 = sm_q;
            sm_gp.MaterialOverride = sm_mat;
            sm_gp.Position = new Vector3(0.0f, 0.85f, 0.0f);
            sm_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            pivot.AddChild(sm_gp);
        }
        if ((ember_shader != null))
        {
            ShaderMaterial em_mat = new ShaderMaterial();
            em_mat.Shader = ember_shader;
            em_mat.RenderPriority = 3;
            QuadMesh em_q = new QuadMesh();
            em_q.Size = new Vector2(0.08f, 0.10f);
            ParticleProcessMaterial em_pm = new ParticleProcessMaterial();
            em_pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring;
            em_pm.EmissionRingAxis = Vector3.Up;
            em_pm.EmissionRingRadius = 0.36f;
            em_pm.EmissionRingInnerRadius = 0.08f;
            em_pm.Direction = new Vector3(0.0f, 1.0f, 0.0f);
            em_pm.Spread = 20.0f;
            em_pm.InitialVelocityMin = 1.0f;
            em_pm.InitialVelocityMax = 1.9f;
            em_pm.Gravity = new Vector3(0.0f, 0.32f, 0.0f);
            em_pm.ScaleMin = 0.7f;
            em_pm.ScaleMax = 1.25f;
            em_pm.AnimOffsetMax = 1.0f;
            GpuParticles3D em_gp = new GpuParticles3D();
            em_gp.Amount = 18;
            em_gp.Lifetime = 1.65f;
            em_gp.Preprocess = 1.8f;
            em_gp.LocalCoords = true;
            em_gp.CustomAabb = vfx_bounds;
            em_gp.ProcessMaterial = em_pm;
            em_gp.DrawPass1 = em_q;
            em_gp.MaterialOverride = em_mat;
            em_gp.Position = new Vector3(0.0f, 0.04f, 0.0f);
            em_gp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            pivot.AddChild(em_gp);
        }
        return pivot;
    }

    public static MeshInstance3D spawn_fractured_boulder(Node3D parent, Vector3 pos, Vector3 radii, Material rock_mat, int seed_idx, bool with_collider = true)
    {
        SphereMesh ico = new SphereMesh();
        ico.RadialSegments = 11;
        ico.Rings = 7;
        ico.IsHemisphere = false;
        SurfaceTool st = new SurfaceTool();
        st.CreateFrom(ico, 0);
        GArray arrays = st.CommitToArrays();
        List<Vector3> verts = VVec3List(arrays[(int)(Mesh.ArrayType.Vertex)]);
        float sf = ((float)(seed_idx) * 2.13f);
        List<Vector3> planes = new List<Vector3> { new Vector3(0.75f, 0.55f, 0.35f).Rotated(Vector3.Up, sf).Normalized(), new Vector3(-0.65f, 0.42f, 0.62f).Rotated(Vector3.Up, (sf * 1.7f)).Normalized(), new Vector3(0.28f, 0.86f, -0.42f).Rotated(Vector3.Up, (sf * 0.6f)).Normalized(), new Vector3(-0.40f, -0.25f, -0.88f).Rotated(Vector3.Up, (sf * 2.1f)).Normalized() };
        var cols = new List<Color>();
        ResizeList(cols, verts.Count);
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 d = verts[i].Normalized();
            float fac = 1.0f;
            foreach (Vector3 pn in planes)
            {
                float dp = d.Dot(pn);
                if ((dp > 0.52f))
                {
                    fac = minf(fac, ((0.52f / dp) + (((dp - 0.52f)) * 0.28f)));
                }
            }
            float rib = ((1.0f + ((0.14f * sin(((d.X * 5.2f) + sf))) * cos(((d.Z * 4.7f) - sf)))) + (0.09f * sin(((d.Y * 8.0f) + (d.X * 3.0f)))));
            float y_squash = d.Y;
            if ((y_squash < -0.25f))
            {
                y_squash = lerpf(y_squash, -0.25f, 0.45f);
            }
            Vector3 pv = new Vector3((((d.X * radii.X) * fac) * rib), (((y_squash * radii.Y) * fac) * rib), (((d.Z * radii.Z) * fac) * rib));
            verts[i] = pv;
            float sky_v = clampf((0.28f + (0.38f * maxf(d.Y, 0.0f))), 0.0f, 0.66f);
            float ao_v = clampf((0.45f + (0.50f * clampf((((d.Y + 0.8f)) / 1.6f), 0.0f, 1.0f))), 0.2f, 1.0f);
            cols[i] = new Color(ao_v, sky_v, 0.14f, 0.55f);
        }
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        arrays[(int)(Mesh.ArrayType.Color)] = Variant.From(cols.ToArray());
        ArrayMesh m_tmp = new ArrayMesh();
        m_tmp.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        SurfaceTool st_n = new SurfaceTool();
        st_n.CreateFrom(m_tmp, 0);
        st_n.GenerateNormals();
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = st_n.Commit();
        mi.MaterialOverride = rock_mat;
        mi.Position = pos;
        mi.Rotation = new Vector3((0.05f * sin(sf)), (sf * 0.9f), (0.04f * cos(sf)));
        parent.AddChild(mi);
        if (with_collider)
        {
            StaticBody3D sb = new StaticBody3D();
            sb.CollisionLayer = (uint)(LAYER_OBSTACLES);
            sb.CollisionMask = (uint)(0);
            CollisionShape3D cs = new CollisionShape3D();
            BoxShape3D bs = new BoxShape3D();
            bs.Size = (radii * 1.48f);
            cs.Shape = bs;
            sb.AddChild(cs);
            mi.AddChild(sb);
        }
        return mi;
    }

    public static Node3D spawn_bark_fallen_log(Node3D parent, Vector3 pos, float rot_y, float tilt_z, float length, float radius, int seed_idx, Material bark_mat, bool add_collider = true)
    {
        Node3D root = new Node3D();
        root.Position = pos;
        root.Rotation = new Vector3(0.0f, rot_y, tilt_z);
        parent.AddChild(root);
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 9;
        int segs = 12;
        GArray pts = new GArray();
        GArray uvs = new GArray();
        GArray cols = new GArray();
        GArray outs = new GArray();
        float sf = ((float)(seed_idx) * 1.73f);
        for (int ri = 0; ri < (rings + 1); ri++)
        {
            float u = ((float)(ri) / (float)(rings));
            float x = (((u - 0.5f)) * length);
            float y_arc = (sin((u * PI)) * 0.08f);
            float z_bow = (sin((((u * PI) * 1.2f) + sf)) * 0.16f);
            float r_flare = ((1.0f + (0.45f * pow(maxf((1.0f - (u * 4.5f)), 0.0f), 2.0f))) - (u * 0.18f));
            List<Vector3> rp = new List<Vector3>();
            List<Vector2> ruv = new List<Vector2>();
            List<Color> rc = new List<Color>();
            List<Vector3> ro = new List<Vector3>();
            for (int si = 0; si < segs; si++)
            {
                float v = ((float)(si) / (float)(segs));
                float ang = (v * TAU);
                float bark_ridge = ((1.0f + (0.09f * sin((((ang * 5.0f) + (u * 6.0f)) + sf)))) + (0.05f * cos((ang * 8.0f))));
                float rr = ((radius * r_flare) * bark_ridge);
                float py = (y_arc + (cos(ang) * rr));
                float pz = (z_bow + (sin(ang) * rr));
                rp.Add(new Vector3(x, py, pz));
                ruv.Add(new Vector2(v, ((u * length) * 0.42f)));
                rc.Add(Colors.White);
                ro.Add(new Vector3(0.0f, cos(ang), sin(ang)).Normalized());
            }
            pts.Add(Variant.From(rp.ToArray()));
            uvs.Add(Variant.From(ruv.ToArray()));
            cols.Add(Variant.From(rc.ToArray()));
            outs.Add(Variant.From(ro.ToArray()));
        }
        CaveSystem._emit_smooth_grid(st, pts, uvs, cols, outs, false, true, false, 0.0f);
        st.GenerateTangents();
        MeshInstance3D trunk_mi = new MeshInstance3D();
        trunk_mi.Mesh = st.Commit();
        trunk_mi.MaterialOverride = bark_mat;
        root.AddChild(trunk_mi);
        for (int bi = 0; bi < 2; bi++)
        {
            CylinderMesh stub = new CylinderMesh();
            stub.TopRadius = (radius * 0.22f);
            stub.BottomRadius = (radius * 0.42f);
            stub.Height = (radius * 2.2f);
            stub.RadialSegments = 8;
            MeshInstance3D smi = new MeshInstance3D();
            smi.Mesh = stub;
            smi.MaterialOverride = bark_mat;
            float bx = lerpf((-length * 0.22f), (length * 0.28f), (float)(bi));
            smi.Position = new Vector3(bx, (radius * 0.85f), ((((bi == 0) ? 0.28f : -0.26f)) * radius));
            smi.Rotation = new Vector3(((bi == 0) ? 0.65f : -0.58f), (0.2f * (float)((bi + 1))), -0.42f);
            root.AddChild(smi);
        }
        if (add_collider)
        {
            StaticBody3D sb = new StaticBody3D();
            sb.CollisionLayer = (uint)(LAYER_OBSTACLES);
            sb.CollisionMask = (uint)(0);
            CollisionShape3D cs = new CollisionShape3D();
            CapsuleShape3D cap = new CapsuleShape3D();
            cap.Radius = (radius * 0.96f);
            cap.Height = length;
            cs.Shape = cap;
            cs.Rotation = cs.Rotation with { Z = (PI * 0.5f) };
            sb.AddChild(cs);
            root.AddChild(sb);
        }
        return root;
    }
}
