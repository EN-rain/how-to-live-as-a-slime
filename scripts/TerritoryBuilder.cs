using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class TerritoryBuilder : Node3D
{
    public const string ASSET_DIR = "res://assets/dungeon/";
    public const int LAYER_TERRAIN = 1;
    public const int LAYER_OBSTACLES = 4;
    public Node _terrain = null;
    public GDict _scene_cache = new GDict();
    public GDict _mat_norm_cache = new GDict();
    public ShaderMaterial _granite_shader_mat;
    public ShaderMaterial _webwood_rock_mat;
    public ShaderMaterial _warren_shader_mat;
    public ShaderMaterial _vault_floor_mat;
    public ShaderMaterial _vault_wall_mat;
    public ShaderMaterial _vault_trim_mat;
    public ShaderMaterial _vault_rock_mat;
    public ShaderMaterial _vault_waterfall_mat;
    public Material _vault_iron_mat;
    public StandardMaterial3D _vault_crystal_mat;
    public StandardMaterial3D _speleothem_mat;
    public StandardMaterial3D _bark_mat;
    public StandardMaterial3D _warren_spel_mat;
    public StandardMaterial3D _warren_bark_mat;
    public StandardMaterial3D _bone_mat;
    public StandardMaterial3D _cocoon_mat;
    public ShaderMaterial _silk_cord_mat;
    public ShaderMaterial _warren_water_mat;
    public ShaderMaterial _swamp_water_mat;
    public ShaderMaterial _orb_web_mat;
    public ShaderMaterial _funnel_web_mat;
    public Node3D _warren_interior = null;
    public Node3D _spider_root = null;
    public Node3D _slime_ref = null;
    public bool _warren_culled = false;
    public List<GDict> _flicker_lights = new List<GDict>();
    public int _fire_seed_counter = 80;
    public float _time_acc = 0.0f;

    public void setup_territories(Node terrain_node, List<GDict> spider_trees, WebwoodRegion webwood_region = null, Node wolf_region = null, Node waystones_region = null, Node rat_region = null)
    {
        SetupTerritoriesPhased(terrain_node, spider_trees, webwood_region, wolf_region, waystones_region, rat_region, null).GetAwaiter().GetResult();
    }

    internal async System.Threading.Tasks.Task SetupTerritoriesPhased(Node terrain_node, List<GDict> spider_trees, WebwoodRegion webwood_region, Node wolf_region, Node waystones_region, Node rat_region, DesktopWorldBoot boot)
    {
        _terrain = terrain_node;
        _init_materials();
        if (boot != null) await boot.PaintPhase("Placing the Webwood forest…");
        await BuildSpiderWebwood(spider_trees, webwood_region, boot);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        _build_wolf_crag(wolf_region);
        if (boot != null) await boot.PaintPhase("Preparing the rat warren and waystones…");
        await BuildRatWarren(rat_region, boot);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        _build_world_waystones(waystones_region);
        if (boot != null) await boot.PaintPhase("Combining territory scenery meshes…");
        await OptimizeStaticTerritories(webwood_region, wolf_region, waystones_region, rat_region, boot);
    }

    private bool _should_skip_territory_batch(Node n)
    {
        if (n == _warren_interior)
        {
            return true;
        }
        if (n is MeshInstance3D mi && mi.MaterialOverride is ShaderMaterial sm)
        {
            if (sm == _warren_water_mat || sm == _swamp_water_mat || sm == _orb_web_mat || sm == _funnel_web_mat)
            {
                return true;
            }
            string sp = sm.Shader != null ? sm.Shader.ResourcePath : "";
            if (sp.EndsWith("spider_web.gdshader") || sp.EndsWith("cave_water.gdshader"))
            {
                return true;
            }
        }
        return false;
    }

    private async Task BatchTerritorySubtree(Node3D sub, bool allowSkipInterior, DesktopWorldBoot boot, float casterCellSize = 0f)
    {
        if (sub == null || !is_instance_valid(sub))
        {
            return;
        }
        Func<Node, bool> pred = allowSkipInterior
            ? _should_skip_territory_batch
            : (n => n != _warren_interior && _should_skip_territory_batch(n));
        await StaticBatchUtility.MergeStaticMeshesPhased(sub, pred, boot, casterCellSize);
        await StaticBatchUtility.MergeStaticCollidersPhased(sub, LAYER_OBSTACLES, pred, boot);
        await StaticBatchUtility.MergeStaticCollidersPhased(sub, LAYER_TERRAIN, pred, boot);
        StaticBatchUtility.AttachParticleVisibilityGating(sub);
    }

    private async Task OptimizeStaticTerritories(WebwoodRegion webwood_region, Node wolf_region, Node waystones_region, Node rat_region, DesktopWorldBoot boot)
    {
        // The surface and vault cover ~130 m each. Preserve one material
        // group per local cell so both the viewer and the shadow pass cull.
        const float warrenCell = 28f;
        if (is_instance_valid(_warren_interior))
        {
            await StaticBatchUtility.MergeStaticMeshesPhased(_warren_interior, n => _should_skip_territory_batch(n) && n != _warren_interior, boot, warrenCell);
            await StaticBatchUtility.MergeStaticCollidersPhased(_warren_interior, LAYER_OBSTACLES, null, boot);
            await StaticBatchUtility.MergeStaticCollidersPhased(_warren_interior, LAYER_TERRAIN, null, boot);
            StaticBatchUtility.AttachParticleVisibilityGating(_warren_interior);
        }
        foreach (Node ch in GetChildren())
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            if (ch is Node3D n3) await BatchTerritorySubtree(n3, true, boot);
        }
        foreach (Node reg in new[] { webwood_region as Node, wolf_region, waystones_region, rat_region })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            if (reg is Node3D reg3d)
            {
                await BatchTerritorySubtree(reg3d, true, boot, reg == rat_region ? warrenCell : 0f);
            }
        }
    }

    public void _init_materials()
    {
        _granite_shader_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.56f, 0.54f, 0.50f) }, { "cool_tint", new Color(0.36f, 0.40f, 0.45f) }, { "moss_tint", new Color(0.18f, 0.34f, 0.13f) }, { "triplanar_scale", 0.28f }, { "bump", 1.10f }, { "meadow_blend", 0.0f } });
        _webwood_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.46f, 0.50f, 0.42f) }, { "cool_tint", new Color(0.26f, 0.32f, 0.28f) }, { "moss_tint", new Color(0.18f, 0.36f, 0.13f) }, { "triplanar_scale", 0.30f }, { "bump", 1.28f }, { "meadow_blend", 0.0f } });
        Texture2D rock_tex = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
        Texture2D path_rock_tex = (GD.Load("res://assets/nature/PathRocks_Diffuse.png") as Texture2D);
        Shader masonry_sh = (GD.Load("res://shaders/crypt_masonry.gdshader") as Shader);
        Vector3 rw_off3 = new Vector3(WorldLandmarks.RAT_WARREN_OFFSET.X, 0.0f, WorldLandmarks.RAT_WARREN_OFFSET.Y);
        Vector3 rw_hub_glow = (new Vector3(WorldLandmarks.RAT_WARREN_BAKED.X, 13.5f, 244.5f) + rw_off3);
        _warren_shader_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.55f, 0.51f, 0.46f) }, { "cool_tint", new Color(0.30f, 0.34f, 0.40f) }, { "moss_tint", new Color(0.18f, 0.36f, 0.14f) }, { "triplanar_scale", 0.25f }, { "bump", 1.32f }, { "meadow_blend", 1.0f }, { "meadow_sky_min", 0.48f }, { "abyss_pos", rw_hub_glow }, { "abyss_col", new Color(0.06f, 0.24f, 0.24f) }, { "abyss_radius", 10.5f }, { "rough_dry", 0.97f }, { "rough_wet", 0.88f }, { "spec_dry", 0.01f }, { "spec_wet", 0.04f }, { "spec_light_strength", 0.002f }, { "bump_detail_scale", 0.135f } });
        if ((rock_tex != null))
        {
            _warren_shader_mat.SetShaderParameter(new StringName("rock_texture"), rock_tex);
        }
        if ((path_rock_tex != null))
        {
            _warren_shader_mat.SetShaderParameter(new StringName("floor_texture"), path_rock_tex);
        }
        _warren_shader_mat.SetShaderParameter("sluice_floor", true);
        _warren_shader_mat.SetShaderParameter("sluice_origin", WorldLandmarks.RAT_WARREN_MOUTH);
        _vault_rock_mat = CavePropFX.make_rock_shader_mat(new GDict { { "warm_tint", new Color(0.52f, 0.49f, 0.44f) }, { "cool_tint", new Color(0.29f, 0.33f, 0.38f) }, { "moss_tint", new Color(0.18f, 0.36f, 0.14f) }, { "triplanar_scale", 0.25f }, { "bump", 1.28f }, { "meadow_blend", 0.0f }, { "abyss_pos", rw_hub_glow }, { "abyss_col", new Color(0.06f, 0.24f, 0.24f) }, { "abyss_radius", 10.5f }, { "rough_dry", 0.97f }, { "rough_wet", 0.88f }, { "spec_dry", 0.01f }, { "spec_wet", 0.04f }, { "spec_light_strength", 0.002f }, { "bump_detail_scale", 0.135f } });
        if ((rock_tex != null))
        {
            _vault_rock_mat.SetShaderParameter(new StringName("rock_texture"), rock_tex);
        }
        if ((path_rock_tex != null))
        {
            _vault_rock_mat.SetShaderParameter(new StringName("floor_texture"), path_rock_tex);
        }
        _speleothem_mat = CavePropFX.make_diffuse_rock_mat(new Color(0.50f, 0.51f, 0.53f));
        _bark_mat = CavePropFX.make_bark_mat(new Color(0.84f, 0.78f, 0.72f), new Vector2(2.0f, 2.8f));
        _warren_spel_mat = CavePropFX.make_diffuse_rock_mat(new Color(0.48f, 0.49f, 0.51f));
        _warren_spel_mat.Roughness = 0.97f;
        _warren_spel_mat.Metallic = 0.0f;
        _warren_spel_mat.MetallicSpecular = 0.02f;
        _warren_bark_mat = CavePropFX.make_bark_mat(new Color(0.80f, 0.74f, 0.68f), new Vector2(2.0f, 2.8f));
        _warren_bark_mat.Roughness = 0.97f;
        _warren_bark_mat.Metallic = 0.0f;
        _warren_bark_mat.MetallicSpecular = 0.02f;
        _vault_floor_mat = new ShaderMaterial();
        _vault_floor_mat.Shader = masonry_sh;
        _vault_floor_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _vault_floor_mat.SetShaderParameter(new StringName("surface_mode"), 0.0f);
        _vault_floor_mat.SetShaderParameter(new StringName("block_scale"), 0.74f);
        _vault_floor_mat.SetShaderParameter(new StringName("bump_strength"), 1.25f);
        _vault_floor_mat.SetShaderParameter(new StringName("moss_strength"), 0.56f);
        _vault_floor_mat.SetShaderParameter(new StringName("base_roughness"), 0.96f);
        _vault_floor_mat.SetShaderParameter(new StringName("spec_scale"), 0.05f);
        _vault_floor_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.12f, 0.14f, 0.15f));
        _vault_floor_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.26f, 0.29f, 0.29f));
        _vault_floor_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.36f, 0.35f, 0.30f));
        _vault_floor_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.030f, 0.036f, 0.035f));
        _vault_floor_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.16f, 0.40f, 0.13f));
        _vault_floor_mat.SetShaderParameter(new StringName("moss_sky_y"), 21.2f);
        _vault_floor_mat.SetShaderParameter(new StringName("abyss_glow_pos"), (rw_hub_glow + new Vector3(0.0f, 0.3f, 0.0f)));
        _vault_floor_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.08f, 0.28f, 0.28f));
        _vault_floor_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 12.0f);
        _vault_wall_mat = new ShaderMaterial();
        _vault_wall_mat.Shader = masonry_sh;
        _vault_wall_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _vault_wall_mat.SetShaderParameter(new StringName("surface_mode"), 1.0f);
        _vault_wall_mat.SetShaderParameter(new StringName("block_scale"), 0.66f);
        _vault_wall_mat.SetShaderParameter(new StringName("bump_strength"), 1.28f);
        _vault_wall_mat.SetShaderParameter(new StringName("moss_strength"), 0.62f);
        _vault_wall_mat.SetShaderParameter(new StringName("base_roughness"), 0.96f);
        _vault_wall_mat.SetShaderParameter(new StringName("spec_scale"), 0.05f);
        _vault_wall_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.13f, 0.15f, 0.16f));
        _vault_wall_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.28f, 0.30f, 0.30f));
        _vault_wall_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.38f, 0.36f, 0.31f));
        _vault_wall_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.030f, 0.036f, 0.035f));
        _vault_wall_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.16f, 0.41f, 0.13f));
        _vault_wall_mat.SetShaderParameter(new StringName("moss_sky_y"), 20.8f);
        _vault_wall_mat.SetShaderParameter(new StringName("abyss_glow_pos"), (rw_hub_glow + new Vector3(0.0f, 0.3f, 0.0f)));
        _vault_wall_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.08f, 0.26f, 0.26f));
        _vault_wall_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 12.0f);
        _vault_trim_mat = new ShaderMaterial();
        _vault_trim_mat.Shader = masonry_sh;
        _vault_trim_mat.SetShaderParameter(new StringName("rock_detail_tex"), rock_tex);
        _vault_trim_mat.SetShaderParameter(new StringName("surface_mode"), 2.0f);
        _vault_trim_mat.SetShaderParameter(new StringName("block_scale"), 0.88f);
        _vault_trim_mat.SetShaderParameter(new StringName("bump_strength"), 1.22f);
        _vault_trim_mat.SetShaderParameter(new StringName("moss_strength"), 0.48f);
        _vault_trim_mat.SetShaderParameter(new StringName("base_roughness"), 0.95f);
        _vault_trim_mat.SetShaderParameter(new StringName("spec_scale"), 0.05f);
        _vault_trim_mat.SetShaderParameter(new StringName("stone_dark"), new Color(0.095f, 0.11f, 0.13f));
        _vault_trim_mat.SetShaderParameter(new StringName("stone_mid"), new Color(0.20f, 0.22f, 0.23f));
        _vault_trim_mat.SetShaderParameter(new StringName("stone_warm"), new Color(0.29f, 0.28f, 0.25f));
        _vault_trim_mat.SetShaderParameter(new StringName("mortar_tint"), new Color(0.028f, 0.032f, 0.034f));
        _vault_trim_mat.SetShaderParameter(new StringName("moss_tint"), new Color(0.16f, 0.40f, 0.13f));
        _vault_trim_mat.SetShaderParameter(new StringName("moss_sky_y"), 20.8f);
        _vault_trim_mat.SetShaderParameter(new StringName("abyss_glow_pos"), (rw_hub_glow + new Vector3(0.0f, 0.3f, 0.0f)));
        _vault_trim_mat.SetShaderParameter(new StringName("abyss_glow_col"), new Color(0.08f, 0.26f, 0.26f));
        _vault_trim_mat.SetShaderParameter(new StringName("abyss_glow_radius"), 12.0f);
        StandardMaterial3D iron_std = new StandardMaterial3D();
        iron_std.AlbedoColor = new Color(0.055f, 0.058f, 0.068f);
        iron_std.Metallic = 0.22f;
        iron_std.Roughness = 0.82f;
        iron_std.MetallicSpecular = 0.08f;
        iron_std.SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx;
        _vault_iron_mat = iron_std;
        StandardMaterial3D crys_std = new StandardMaterial3D();
        crys_std.AlbedoColor = new Color(0.14f, 0.44f, 0.42f);
        crys_std.Roughness = 0.28f;
        crys_std.EmissionEnabled = true;
        crys_std.Emission = new Color(0.10f, 0.36f, 0.34f);
        crys_std.EmissionEnergyMultiplier = 0.52f;
        _vault_crystal_mat = crys_std;
        _warren_water_mat = CavePropFX.make_cave_water_mat(new Color(0.025f, 0.16f, 0.16f), new Color(0.008f, 0.045f, 0.055f), new Color(0.42f, 0.66f, 0.62f), false, (new Vector3((WorldLandmarks.RAT_WARREN_BAKED.X - 13.4f), 14.15f, 246.5f) + rw_off3), 0.28f);
        _swamp_water_mat = CavePropFX.make_cave_water_mat(new Color(0.04f, 0.12f, 0.08f), new Color(0.012f, 0.036f, 0.025f), new Color(0.22f, 0.30f, 0.18f), false, (new Vector3((WorldLandmarks.RAT_WARREN_BAKED.X - 7.9f), WorldLandmarks.RAT_SWAMP_WATER_Y, 283.55f) + rw_off3), 0.12f);
        _swamp_water_mat.SetShaderParameter("impact_radius", 2.05f);
        _swamp_water_mat.SetShaderParameter(new StringName("caustic_strength"), 0.05f);
        _swamp_water_mat.SetShaderParameter(new StringName("swamp_turbidity"), 0.92f);
        _vault_waterfall_mat = CavePropFX.make_cave_water_mat(new Color(0.12f, 0.42f, 0.38f), new Color(0.03f, 0.12f, 0.14f), new Color(0.68f, 0.84f, 0.80f), true, (new Vector3((WorldLandmarks.RAT_WARREN_BAKED.X - 13.4f), 14.15f, 246.5f) + rw_off3), 0.56f);
        FastNoiseLite bone_fnl = new FastNoiseLite();
        bone_fnl.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        bone_fnl.FractalOctaves = 3;
        bone_fnl.Frequency = 0.085f;
        Image bone_img = Image.Create(64, 64, false, Image.Format.Rgba8);
        Image coc_img = Image.Create(64, 64, false, Image.Format.Rgba8);
        for (int py = 0; py < 64; py++)
        {
            for (int px = 0; px < 64; px++)
            {
                float g_b = (0.5f + (0.5f * bone_fnl.GetNoise2D(((float)(px) * 0.65f), ((float)(py) * 3.8f))));
                float stria = ((0.80f + (0.22f * g_b)) + (0.08f * sin((((float)(px) * 0.55f) + (g_b * 3.0f)))));
                bone_img.SetPixel(px, py, new Color(clampf((0.84f * stria), 0.45f, 0.98f), clampf((0.79f * stria), 0.42f, 0.95f), clampf((0.68f * stria), 0.35f, 0.88f), 1.0f));
                float wrap_b = absf(sin((((float)(py) * 0.42f) + (bone_fnl.GetNoise2D(((float)(px) * 1.4f), ((float)(py) * 1.4f)) * 2.5f))));
                float silk_g = (0.68f + (0.28f * wrap_b));
                coc_img.SetPixel(px, py, new Color(clampf((0.78f * silk_g), 0.42f, 0.96f), clampf((0.80f * silk_g), 0.44f, 0.98f), clampf((0.76f * silk_g), 0.42f, 0.95f), 1.0f));
            }
        }
        bone_img.GenerateMipmaps();
        coc_img.GenerateMipmaps();
        _bone_mat = new StandardMaterial3D();
        _bone_mat.AlbedoTexture = ImageTexture.CreateFromImage(bone_img);
        _bone_mat.AlbedoColor = new Color(0.95f, 0.92f, 0.86f);
        _bone_mat.Roughness = 0.66f;
        _bone_mat.Uv1Scale = new Vector3(2.0f, 2.0f, 2.0f);
        _cocoon_mat = new StandardMaterial3D();
        _cocoon_mat.AlbedoTexture = ImageTexture.CreateFromImage(coc_img);
        _cocoon_mat.AlbedoColor = new Color(0.84f, 0.86f, 0.85f);
        _cocoon_mat.Roughness = 0.84f;
        _cocoon_mat.Uv1Scale = new Vector3(3.0f, 4.0f, 3.0f);
        _silk_cord_mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/forest_silk.gdshader") };
        FastNoiseLite fnl = new FastNoiseLite();
        fnl.NoiseType = FastNoiseLite.NoiseTypeEnum.Value;
        fnl.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        fnl.FractalOctaves = 3;
        fnl.Frequency = 0.045f;
        Image n_img = fnl.GetSeamlessImage(128, 128);
        ImageTexture n_tex = null;
        if ((n_img != null))
        {
            n_img.GenerateMipmaps();
            n_tex = ImageTexture.CreateFromImage(n_img);
        }
        Shader web_shader = (GD.Load("res://shaders/spider_web.gdshader") as Shader);
        _orb_web_mat = new ShaderMaterial();
        _orb_web_mat.Shader = web_shader;
        _orb_web_mat.SetShaderParameter(new StringName("silk_color"), new Color(0.90f, 0.95f, 0.99f, 0.92f));
        _orb_web_mat.SetShaderParameter(new StringName("thread_width"), 0.075f);
        _orb_web_mat.SetShaderParameter(new StringName("web_mode"), 4.0f);
        _orb_web_mat.SetShaderParameter(new StringName("is_funnel"), 0.0f);
        if ((n_tex != null))
        {
            _orb_web_mat.SetShaderParameter(new StringName("noise_tex"), n_tex);
            _orb_web_mat.SetShaderParameter(new StringName("use_noise_tex"), true);
        }
        _funnel_web_mat = new ShaderMaterial();
        _funnel_web_mat.Shader = web_shader;
        _funnel_web_mat.SetShaderParameter(new StringName("silk_color"), new Color(0.88f, 0.94f, 0.98f, 0.88f));
        _funnel_web_mat.SetShaderParameter(new StringName("thread_width"), 0.075f);
        _funnel_web_mat.SetShaderParameter(new StringName("sway_amp"), 0.020f);
        _funnel_web_mat.SetShaderParameter(new StringName("web_mode"), 1.0f);
        _funnel_web_mat.SetShaderParameter(new StringName("is_funnel"), 1.0f);
        if ((n_tex != null))
        {
            _funnel_web_mat.SetShaderParameter(new StringName("noise_tex"), n_tex);
            _funnel_web_mat.SetShaderParameter(new StringName("use_noise_tex"), true);
        }
    }

    public float _sample_h(float x, float z)
    {
        if (((_terrain != null) && _terrain.HasMethod("sample_height")))
        {
            return VFloat(_terrain.Call("sample_height", x, z));
        }
        return 22.0f;
    }

    public Node3D _load_piece(string file_name)
    {
        string full_path = (ASSET_DIR + file_name);
        PackedScene ps = VObj<PackedScene>(DGet(_scene_cache, full_path, default));
        if ((ps == null))
        {
            ps = (GD.Load(full_path) as PackedScene);
            if ((ps == null))
            {
                return null;
            }
            _scene_cache[full_path] = ps;
        }
        Node3D inst = (ps.Instantiate() as Node3D);
        if ((inst != null))
        {
            List<Node> stack = new List<Node> { inst };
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
                            Material mat = mi.GetSurfaceOverrideMaterial(si);
                            if ((mat == null))
                            {
                                mat = m.SurfaceGetMaterial(si);
                            }
                            if ((mat is BaseMaterial3D))
                            {
                                ulong k = ((BaseMaterial3D)mat).GetInstanceId();
                                StandardMaterial3D c = VObj<StandardMaterial3D>(DGet(_mat_norm_cache, k, default));
                                if ((c == null))
                                {
                                    c = (((BaseMaterial3D)mat).Duplicate() as StandardMaterial3D);
                                    c.Roughness = maxf(c.Roughness, 0.72f);
                                    c.MetallicSpecular = minf(c.MetallicSpecular, 0.25f);
                                    _mat_norm_cache[k] = c;
                                }
                                mi.SetSurfaceOverrideMaterial(si, c);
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
        return inst;
    }

    public Node3D _place_piece(Node3D parent, string file_name, Vector3 pos, float rot_y = 0.0f, Vector3 scl = default)
    {
        Node3D n = _load_piece(file_name);
        if ((n == null))
        {
            return null;
        }
        n.Position = pos;
        n.Rotation = n.Rotation with { Y = rot_y };
        n.Scale = scl;
        parent.AddChild(n);
        return n;
    }

    public Node3D _place_nature_scene(Node3D parent, string gltf_path, Vector3 pos, float rot_y, float scl)
    {
        PackedScene ps = VObj<PackedScene>(DGet(_scene_cache, gltf_path, default));
        if ((ps == null))
        {
            ps = (GD.Load(gltf_path) as PackedScene);
            if ((ps == null))
            {
                return null;
            }
            _scene_cache[gltf_path] = ps;
        }
        Node3D inst = (ps.Instantiate() as Node3D);
        if ((inst != null))
        {
            inst.Position = pos;
            inst.Rotation = inst.Rotation with { Y = rot_y };
            inst.Scale = (Vector3.One * scl);
            parent.AddChild(inst);
        }
        return inst;
    }

    public StaticBody3D _add_box_body(Node3D parent, Vector3 pos, Vector3 size, int layer, float rot_x = 0.0f, float rot_y = 0.0f)
    {
        StaticBody3D sb = new StaticBody3D();
        sb.CollisionLayer = (uint)(layer);
        sb.CollisionMask = (uint)(0);
        sb.Position = pos;
        sb.Rotation = new Vector3(rot_x, rot_y, 0.0f);
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D bs = new BoxShape3D();
        bs.Size = size;
        cs.Shape = bs;
        sb.AddChild(cs);
        parent.AddChild(sb);
        return sb;
    }

    public void _add_flicker_light(Node3D parent, Vector3 pos, Color col, float energy, float radius)
    {
        OmniLight3D l = new OmniLight3D();
        l.Position = pos;
        l.LightColor = col;
        l.LightEnergy = energy;
        l.OmniRange = radius;
        l.OmniAttenuation = 1.35f;
        l.ShadowEnabled = false;
        l.DistanceFadeEnabled = true;
        l.DistanceFadeBegin = 48.0f;
        l.DistanceFadeLength = 16.0f;
        parent.AddChild(l);
        _flicker_lights.Add(new GDict { { "light", l }, { "base", energy }, { "phase", ((float)(_flicker_lights.Count) * 1.73f) } });
    }

    public void _build_spider_webwood(List<GDict> spider_trees, WebwoodRegion webwood_region = null) =>
        BuildSpiderWebwood(spider_trees, webwood_region, null).GetAwaiter().GetResult();

    private async Task BuildSpiderWebwood(List<GDict> spider_trees, WebwoodRegion webwood_region, DesktopWorldBoot boot)
    {
        _spider_root = new Node3D();
        _spider_root.Name = "SpiderWebwood";
        AddChild(_spider_root);
        WorldLandmarks.sticky_web_zones.Clear();
        GDict layout = ((webwood_region != null) ? webwood_region.get_effective_layout() : new GDict());
        Vector2 center = DVec2(layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER);
        float cy = _sample_h(center.X, center.Y);
        List<Vector3> boulder_pts = new List<Vector3>();
        List<Vector2> rock_offsets = new List<Vector2> { new Vector2(-8, 5), new Vector2(-12, 8), new Vector2(-16, 6), new Vector2(9, 10), new Vector2(14, 13), new Vector2(-10, -12) };
        for (int i = 0; i < rock_offsets.Count; i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float rx = (center.X + rock_offsets[i].X);
            float rz = (center.Y + rock_offsets[i].Y);
            float ry = _sample_h(rx, rz);
            boulder_pts.Add(new Vector3(rx, ry, rz));
            CavePropFX.spawn_fractured_boulder(_spider_root, new Vector3(rx, (ry + 0.72f), rz), new Vector3((2.1f + ((float)((i % 3)) * 0.35f)), 1.55f, 1.90f), _webwood_rock_mat, (200 + i), true);
        }
        List<Vector3> snag_pts = new List<Vector3>();
        GArray snag_offsets = VArr(DGet(layout, "snag_offsets", Variant.From(WorldLandmarks.SPIDER_NEST_SNAGS.ToArray())));
        for (int di = 0; di < snag_offsets.Count; di++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 off = VVec2(snag_offsets[di]);
            float dx = (center.X + off.X);
            float dz = (center.Y + off.Y);
            float dy = _sample_h(dx, dz);
            snag_pts.Add(new Vector3(dx, dy, dz));
            Node3D snag = _place_nature_scene(_spider_root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3(dx, (dy - 0.12f), dz), ((float)(di) * 2.4f), (3.9f + (0.4f * (float)((di % 3)))));
            if ((snag != null))
            {
                _add_box_body(_spider_root, new Vector3(dx, (dy + 2.4f), dz), new Vector3(1.1f, 4.8f, 1.1f), LAYER_OBSTACLES);
            }
        }
        List<GArray> log_specs = new List<GArray> { new GArray { new Vector2((center.X - 10.5f), (center.Y - 7.0f)), 0.55f, 6.8f, 0.52f }, new GArray { new Vector2((center.X + 11.2f), (center.Y + 6.4f)), -0.82f, 6.2f, 0.48f } };
        for (int li = 0; li < log_specs.Count; li++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 l_xz = VVec2(log_specs[li][0]);
            float lx = l_xz.X;
            float lz = l_xz.Y;
            float ly = _sample_h(lx, lz);
            CavePropFX.spawn_bark_fallen_log(_spider_root, new Vector3(lx, (ly + 0.34f), lz), VFloat(log_specs[li][1]), 0.03f, VFloat(log_specs[li][2]), VFloat(log_specs[li][3]), (40 + li), _bark_mat, true);
        }
        List<Transform3D> fern_xfs = new List<Transform3D>();
        List<Transform3D> bush_xfs = new List<Transform3D>();
        List<Transform3D> mush_xfs = new List<Transform3D>();
        List<Transform3D> rock_xfs = new List<Transform3D>();
        for (int k = 0; k < 38; k++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float ang = ((float)(k) * 2.39996f);
            float rad = (5.2f + (sqrt(((float)(k) + 0.5f)) * 3.6f));
            float fx = (center.X + (cos(ang) * rad));
            float fz = (center.Y + (sin(ang) * rad));
            if ((WorldLandmarks.min_dist_to_world_road(fx, fz, center) < 5.6f))
            {
                continue;
            }
            float fy = _sample_h(fx, fz);
            Basis b = Basis.FromEuler(new Vector3(0.0f, (ang * 1.3f), 0.0f));
            if ((((k % 3)) == 0))
            {
                fern_xfs.Add(new Transform3D(b.Scaled((Vector3.One * ((1.25f + (0.25f * (float)((k % 2))))))), new Vector3(fx, (fy - 0.04f), fz)));
            }
            else if ((((k % 3)) == 1))
            {
                bush_xfs.Add(new Transform3D(b.Scaled((Vector3.One * ((1.20f + (0.30f * (float)((k % 2))))))), new Vector3(fx, (fy - 0.05f), fz)));
            }
            else
            {
                mush_xfs.Add(new Transform3D(b.Scaled((Vector3.One * 1.45f)), new Vector3(fx, (fy - 0.02f), fz)));
            }
            if (((((k % 3)) == 0) && (WorldLandmarks.min_dist_to_world_road((fx + 1.1f), (fz - 0.8f), center) >= 5.6f)))
            {
                rock_xfs.Add(new Transform3D(b.Scaled(new Vector3(1.35f, 0.72f, 1.35f)), new Vector3((fx + 1.1f), (fy - 0.14f), (fz - 0.8f))));
            }
        }
        CavePropFX.spawn_gltf_batch(_spider_root, "WebwoodFerns", "res://assets/nature/Fern_1.gltf", fern_xfs);
        CavePropFX.spawn_gltf_batch(_spider_root, "WebwoodPlants", "res://assets/nature/Plant_1.gltf", bush_xfs);
        CavePropFX.spawn_gltf_batch(_spider_root, "WebwoodMushrooms", "res://assets/nature/Mushroom_Common.gltf", mush_xfs);
        CavePropFX.spawn_gltf_batch(_spider_root, "WebwoodRocks", "res://assets/nature/Rock_Medium_2.gltf", rock_xfs, _granite_shader_mat);
        List<TerritoryBuilder.WebwoodBatch> orbs = _new_webwood_batches();
        List<TerritoryBuilder.WebwoodBatch> canopies = _new_webwood_batches();
        List<TerritoryBuilder.WebwoodBatch> veils = _new_webwood_batches();
        List<TerritoryBuilder.WebwoodBatch> shrouds = _new_webwood_batches();
        void build_tangled_span(Vector3 p0, Vector3 p1, float height, float sag)
        {
            Vector3 half = ((Vector3.Up * height) * 0.5f);
            float seed01 = fposmod(((p0.X * 0.129f) + (p1.Z * 0.083f)), 1.0f);
            _emit_webwood_orb(orbs, center, (p0 + half), (p1 + half), (p1 - (half * 0.1f)), (p0 - half), sag, seed01, false);
            _emit_webwood_sheet(veils, center, (p0 + (half * 1.15f)), (p1 + (half * 1.15f)), (p0 - (half * 0.6f)), (p1 - (half * 0.6f)), (sag * 0.8f), seed01);
            _emit_webwood_sheet(canopies, center, (p0 + (half * 1.3f)), (p1 + (half * 1.3f)), p1, p0, (sag * 0.6f), seed01);
        }
        for (int si = 0; si < snag_pts.Count; si++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 sp = snag_pts[si];
            float seed_s = fposmod((((float)(si) * 0.371f) + (sp.X * 0.05f)), 1.0f);
            _emit_trunk_shroud(_webwood_batch_at(shrouds, center, sp), (sp - (Vector3.Up * 0.15f)), 0.85f, 0.28f, 5.8f, seed_s);
            Vector3 bp = boulder_pts[(si % boulder_pts.Count)];
            float d_sb = new Vector2((sp.X - bp.X), (sp.Z - bp.Z)).Length();
            if (((d_sb >= 3.5f) && (d_sb <= 18.0f)))
            {
                build_tangled_span((sp + new Vector3(0.0f, 2.8f, 0.0f)), (bp + new Vector3(0.0f, 1.7f, 0.0f)), 3.8f, 0.58f);
            }
            if ((((si % 2)) == 0))
            {
                _spawn_sculpted_cocoon(_spider_root, (sp + new Vector3((-0.35f * (float)(((si == 0) ? 1 : -1))), 2.35f, 0.28f)), new Vector3(0.12f, ((float)(si) * 1.2f), 0.08f), 0.92f, (float)((20 + si)));
            }
        }
        float shroud_h_scale = (float)(DFloat(layout, "shroud_height_scale", 0.88f));
        for (int ti = 0; ti < spider_trees.Count; ti++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 tr_pos = VVec3(spider_trees[ti]["position"]);
            float tr_dist = new Vector2((tr_pos.X - center.X), (tr_pos.Z - center.Y)).Length();
            if (((tr_dist < 78.0f) && ((((ti % 2) == 0) || (tr_dist < 48.0f)))))
            {
                float sy_t = maxf(VFloat(spider_trees[ti]["scale_y"]), 1.0f);
                float sh_h = clampf((sy_t * 3.8f), 4.0f, 6.2f);
                float sh_seed = fposmod((((float)(ti) * 0.618f) + (tr_pos.X * 0.03f)), 1.0f);
                _emit_trunk_shroud(_webwood_batch_at(shrouds, center, tr_pos), (tr_pos - (Vector3.Up * 0.15f)), 0.72f, 0.24f, (sh_h * shroud_h_scale), sh_seed);
            }
        }
        await WeaveWebwoodForest(spider_trees, center, orbs, canopies, veils, layout, boot);
        await WeaveWebwoodCrossings(spider_trees, center, orbs, canopies, veils, layout, boot);
        Vector3 left = snag_pts[4];
        Vector3 right = snag_pts[3];
        Vector3 crown = (snag_pts[0] + (Vector3.Up * 13.4f));
        List<TerritoryBuilder.WebwoodBatch> hero = _new_webwood_batches();
        Vector3 upper_left = (left + (Vector3.Up * 13.0f));
        Vector3 upper_right = (right + (Vector3.Up * 11.8f));
        _emit_webwood_orb(new List<TerritoryBuilder.WebwoodBatch> { hero[0], hero[0], hero[0], hero[0] }, center, upper_left, upper_right, (right + (Vector3.Up * 2.1f)), (left + (Vector3.Up * 3.2f)), 1.55f, 0.38f, true);
        _emit_silk_curve(hero[0], upper_left, upper_right, (Vector3.Down * 0.85f), 0.052f);
        List<GArray> dome_sheets = new List<GArray> { new GArray { crown, (snag_pts[1] + (Vector3.Up * 13.0f)), (left + (Vector3.Up * 11.0f)), (right + (Vector3.Up * 14.2f)), 2.15f, 0.71f }, new GArray { (right + (Vector3.Up * 14.2f)), (snag_pts[2] + (Vector3.Up * 11.6f)), (left + (Vector3.Up * 11.0f)), (left + (Vector3.Up * 11.0f)), 1.95f, 0.19f }, new GArray { (snag_pts[0] + (Vector3.Up * 10.6f)), (snag_pts[3] + (Vector3.Up * 10.2f)), (snag_pts[2] + (Vector3.Up * 9.8f)), (snag_pts[4] + (Vector3.Up * 9.5f)), 1.85f, 0.43f }, new GArray { (snag_pts[1] + (Vector3.Up * 11.4f)), (snag_pts[4] + (Vector3.Up * 10.0f)), (snag_pts[0] + (Vector3.Up * 10.2f)), (snag_pts[3] + (Vector3.Up * 10.6f)), 1.65f, 0.82f }, new GArray { (snag_pts[2] + (Vector3.Up * 9.2f)), (snag_pts[1] + (Vector3.Up * 8.8f)), (snag_pts[3] + (Vector3.Up * 7.8f)), (snag_pts[4] + (Vector3.Up * 7.5f)), 1.40f, 0.27f }, new GArray { (crown - (Vector3.Up * 2.8f)), (snag_pts[2] + (Vector3.Up * 8.4f)), (left + (Vector3.Up * 7.2f)), (right + (Vector3.Up * 7.8f)), 1.55f, 0.56f }, new GArray { (snag_pts[0] + (Vector3.Up * 7.2f)), (snag_pts[1] + (Vector3.Up * 7.5f)), (boulder_pts[0] + (Vector3.Up * 2.4f)), (boulder_pts[3] + (Vector3.Up * 2.6f)), 1.25f, 0.64f }, new GArray { (snag_pts[2] + (Vector3.Up * 7.0f)), (snag_pts[3] + (Vector3.Up * 7.4f)), (boulder_pts[4] + (Vector3.Up * 2.2f)), (boulder_pts[2] + (Vector3.Up * 2.0f)), 1.20f, 0.31f } };
        foreach (GArray ds in dome_sheets)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            _emit_webwood_sheet(canopies, center, VVec3(ds[0]), VVec3(ds[1]), VVec3(ds[2]), VVec3(ds[3]), VFloat(ds[4]), VFloat(ds[5]));
        }
        List<GArray> cathedral_curtains = new List<GArray> { new GArray { crown, (left + (Vector3.Up * 11.0f)), (crown - (Vector3.Up * 6.8f)), (left + (Vector3.Up * 4.8f)), 1.45f, 0.61f }, new GArray { crown, (snag_pts[1] + (Vector3.Up * 13.0f)), (crown - (Vector3.Up * 6.2f)), (snag_pts[1] + (Vector3.Up * 5.2f)), 1.35f, 0.22f }, new GArray { (snag_pts[1] + (Vector3.Up * 11.2f)), (snag_pts[2] + (Vector3.Up * 10.6f)), (snag_pts[1] + (Vector3.Up * 4.0f)), (snag_pts[2] + (Vector3.Up * 3.8f)), 1.25f, 0.48f }, new GArray { (snag_pts[3] + (Vector3.Up * 11.8f)), (snag_pts[2] + (Vector3.Up * 10.8f)), (snag_pts[3] + (Vector3.Up * 4.2f)), (snag_pts[2] + (Vector3.Up * 4.0f)), 1.30f, 0.85f }, new GArray { (left + (Vector3.Up * 10.2f)), (snag_pts[4] + (Vector3.Up * 7.2f)), (left + (Vector3.Up * 3.5f)), (boulder_pts[1] + (Vector3.Up * 1.4f)), 1.15f, 0.14f }, new GArray { (right + (Vector3.Up * 10.4f)), (snag_pts[(5 % snag_pts.Count)] + (Vector3.Up * 8.0f)), (right + (Vector3.Up * 3.8f)), (boulder_pts[3] + (Vector3.Up * 1.6f)), 1.15f, 0.77f } };
        foreach (GArray cc in cathedral_curtains)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            _emit_webwood_sheet(veils, center, VVec3(cc[0]), VVec3(cc[1]), VVec3(cc[2]), VVec3(cc[3]), VFloat(cc[4]), VFloat(cc[5]));
        }
        _emit_silk_curve(_webwood_batch_at(orbs, center, crown), crown, (snag_pts[1] + (Vector3.Up * 13.0f)), (Vector3.Down * 1.18f), 0.042f);
        _emit_silk_curve(_webwood_batch_at(orbs, center, right), (right + (Vector3.Up * 14.2f)), (snag_pts[2] + (Vector3.Up * 11.6f)), (Vector3.Down * 1.07f), 0.038f);
        List<Transform3D> drops = new List<Transform3D>();
        for (int i = 0; i < 8; i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float t = (0.12f + ((float)(i) * 0.105f));
            Vector3 span_p0 = ((((i % 2) == 0)) ? upper_left : (crown - (Vector3.Up * 1.2f)));
            Vector3 span_p1 = ((((i % 2) == 0)) ? upper_right : (snag_pts[2] + (Vector3.Up * 10.4f)));
            Vector3 anchor = (span_p0.Lerp(span_p1, t) - (Vector3.Up * ((sin((t * PI)) * 0.92f))));
            float length = ((1.25f + (0.75f * (float)((i % 3)))) + (0.25f * (float)((i % 2))));
            float size = (0.72f + (0.16f * (float)((i % 3))));
            drops.Add(new Transform3D(Basis.Identity.Scaled(new Vector3(1.0f, length, 1.0f)), (anchor - ((Vector3.Up * length) * 0.5f))));
            _spawn_sculpted_cocoon(_spider_root, (anchor - (Vector3.Up * ((length + (0.68f * size))))), new Vector3(0.05f, ((float)(i) * 0.9f), 0.05f), size, (float)((i + 31)));
        }
        CylinderMesh strand_mesh = new CylinderMesh();
        strand_mesh.Height = 1.0f;
        strand_mesh.TopRadius = 0.026f;
        strand_mesh.BottomRadius = 0.026f;
        strand_mesh.RadialSegments = 5;
        strand_mesh.Rings = 0;
        strand_mesh.Material = _silk_cord_mat;
        MultiMesh strands = new MultiMesh();
        strands.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        strands.Mesh = strand_mesh;
        strands.InstanceCount = drops.Count;
        for (int i = 0; i < drops.Count; i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            strands.SetInstanceTransform(i, drops[i]);
        }
        MultiMeshInstance3D strand_node = new MultiMeshInstance3D();
        strand_node.Name = "BroodCocoonThreads";
        strand_node.Multimesh = strands;
        strand_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _spider_root.AddChild(strand_node);
        ShaderMaterial canopy_mat = (_funnel_web_mat.Duplicate() as ShaderMaterial);
        canopy_mat.SetShaderParameter(new StringName("web_mode"), 4.0f);
        canopy_mat.SetShaderParameter(new StringName("silk_color"), DColor(layout, "canopy_color", new Color(0.77f, 0.86f, 0.91f, 0.80f)));
        canopy_mat.SetShaderParameter(new StringName("sway_amp"), (float)(DFloat(layout, "canopy_sway_amp", 0.020f)));
        ShaderMaterial veil_mat = (canopy_mat.Duplicate() as ShaderMaterial);
        veil_mat.SetShaderParameter(new StringName("web_mode"), 2.0f);
        veil_mat.SetShaderParameter(new StringName("silk_color"), DColor(layout, "veil_color", new Color(0.75f, 0.84f, 0.89f, 0.74f)));
        ShaderMaterial shroud_mat = (canopy_mat.Duplicate() as ShaderMaterial);
        shroud_mat.SetShaderParameter(new StringName("web_mode"), 3.0f);
        shroud_mat.SetShaderParameter(new StringName("silk_color"), DColor(layout, "shroud_color", new Color(0.76f, 0.84f, 0.89f, 0.82f)));
        await CommitWebwoodBatches(hero, "WebwoodBroodOrb", _silk_cord_mat, boot);
        await CommitWebwoodBatches(orbs, "WebwoodOrbs", _silk_cord_mat, boot);
        await CommitWebwoodBatches(canopies, "WebwoodCanopy", canopy_mat, boot);
        await CommitWebwoodBatches(veils, "WebwoodVeil", veil_mat, boot);
        await CommitWebwoodBatches(shrouds, "WebwoodShrouds", shroud_mat, boot);
        List<GArray> web_patches = new List<GArray>();
        if (layout.ContainsKey("ground_web_patches"))
        {
            foreach (Variant _it1 in VArr(layout["ground_web_patches"]))
            {
                Vector4 gp = (Vector4)_it1;
                web_patches.Add(new GArray { (center + new Vector2(gp.X, gp.Y)), gp.Z, gp.W });
            }
        }
        else
        {
            web_patches = new List<GArray> { new GArray { new Vector2(center.X, center.Y), 9.6f, 0.4f }, new GArray { new Vector2((center.X - 7.8f), (center.Y - 5.4f)), 7.4f, 1.3f }, new GArray { new Vector2((center.X + 10.2f), (center.Y - 1.8f)), 6.8f, 2.2f }, new GArray { new Vector2((center.X - 6.0f), (center.Y + 7.8f)), 7.2f, 3.1f }, new GArray { new Vector2((center.X + 7.2f), (center.Y + 6.8f)), 6.6f, 4.0f }, new GArray { new Vector2((center.X - 14.5f), (center.Y + 1.5f)), 6.4f, 5.2f }, new GArray { new Vector2((center.X + 14.0f), (center.Y + 11.5f)), 6.2f, 6.1f }, new GArray { new Vector2((center.X - 2.0f), (center.Y - 13.5f)), 6.5f, 7.0f }, new GArray { new Vector2((center.X + 19.5f), (center.Y - 12.0f)), 5.8f, 7.8f }, new GArray { new Vector2((center.X - 21.0f), (center.Y - 14.0f)), 5.8f, 8.4f }, new GArray { new Vector2((center.X - 22.0f), (center.Y + 16.0f)), 6.0f, 9.2f } };
        }
        GArray sat_list = VArr(DGet(layout, "satellites", Variant.From(WorldLandmarks.SPIDER_NEST_SATELLITES.ToArray())));
        foreach (Variant anchor in sat_list)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            web_patches.Add(new GArray { anchor, 7.2f, ((VVec2(anchor)).X * 0.1f) });
        }
        if ((webwood_region != null))
        {
            webwood_region.sticky_web_zones.Clear();
        }
        foreach (GArray wp in web_patches)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 wpos = VVec2(wp[0]);
            float sz = VFloat(wp[1]);
            _build_draped_ground_web(_spider_root, wpos, sz, VFloat(wp[2]), boulder_pts, snag_pts);
            GDict zone_rec = new GDict { { "xz", wpos }, { "radius", (sz * 0.48f) } };
            if ((webwood_region != null))
            {
                webwood_region.sticky_web_zones.Add(zone_rec);
            }
            WorldLandmarks.sticky_web_zones.Add(zone_rec);
        }
        for (int bi = 0; bi < boulder_pts.Count; bi++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 bp = boulder_pts[bi];
            Vector3 to_c = ((new Vector3(center.X, bp.Y, center.Y) - bp)).Normalized();
            for (int ci = 0; ci < 3; ci++)
            {
                Vector3 cpos = ((bp + (to_c * ((1.45f + ((float)(ci) * 0.55f))))) + (new Vector3(-to_c.Z, 0.0f, to_c.X) * ((((float)(ci) * 0.65f) - 0.55f))));
                cpos.Y = (_sample_h(cpos.X, cpos.Z) + 0.42f);
                _spawn_sculpted_cocoon(_spider_root, cpos, new Vector3(0.45f, (((float)(bi) * 1.1f) + (float)(ci)), 0.25f), (0.74f + (0.16f * (float)(ci))), (float)(((bi * 7) + ci)));
            }
        }
        _add_webwood_egg_cache((center + new Vector2(-3.2f, 2.4f)));
        _add_flicker_light(_spider_root, new Vector3((center.X - 3.0f), (cy + 2.7f), (center.Y + 1.0f)), new Color(1.0f, 0.68f, 0.34f), 1.7f, 14.0f);
    }

    public void _add_webwood_egg_cache(Vector2 center)
    {
        SphereMesh egg = new SphereMesh();
        egg.Radius = 0.5f;
        egg.Height = 1.0f;
        egg.RadialSegments = 10;
        egg.Rings = 6;
        StandardMaterial3D shell = new StandardMaterial3D();
        shell.AlbedoColor = new Color(0.78f, 0.58f, 0.36f);
        shell.Roughness = 0.76f;
        shell.EmissionEnabled = true;
        shell.Emission = new Color(0.62f, 0.32f, 0.09f);
        shell.EmissionEnergyMultiplier = 0.28f;
        egg.Material = shell;
        MultiMesh cache = new MultiMesh();
        cache.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        cache.Mesh = egg;
        cache.InstanceCount = 21;
        for (int i = 0; i < cache.InstanceCount; i++)
        {
            float angle = ((float)(i) * 2.39996f);
            Vector2 pos = (center + ((new Vector2(cos(angle), sin(angle)) * sqrt(((float)(i) / 20.0f))) * 3.1f));
            float height = (0.44f + (0.43f * absf(sin((angle * 1.7f)))));
            Basis @base = Basis.FromEuler(new Vector3((0.18f * sin(angle)), angle, (0.24f * cos(angle))));
            @base = @base.ScaledLocal(new Vector3((height * 0.76f), height, (height * 0.81f)));
            cache.SetInstanceTransform(i, new Transform3D(@base, new Vector3(pos.X, (_sample_h(pos.X, pos.Y) + (height * 0.4f)), pos.Y)));
        }
        MultiMeshInstance3D cluster = new MultiMeshInstance3D();
        cluster.Name = "BroodEggCache";
        cluster.Multimesh = cache;
        _spider_root.AddChild(cluster);
    }

    public class WebwoodBatch
    {
        public List<Vector3> verts = new List<Vector3>();
        public List<Vector3> normals = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<Color> colors = new List<Color>();
        public List<int> indices = new List<int>();
    }


    public List<TerritoryBuilder.WebwoodBatch> _new_webwood_batches()
    {
        List<TerritoryBuilder.WebwoodBatch> batches = new List<TerritoryBuilder.WebwoodBatch>();
        for (int i = 0; i < 4; i++)
        {
            batches.Add(new WebwoodBatch());
        }
        return batches;
    }

    public void _commit_webwood_batches(List<TerritoryBuilder.WebwoodBatch> batches, string label, Material material) =>
        CommitWebwoodBatches(batches, label, material, null).GetAwaiter().GetResult();

    private async Task CommitWebwoodBatches(List<TerritoryBuilder.WebwoodBatch> batches, string label, Material material, DesktopWorldBoot boot)
    {
        for (int i = 0; i < batches.Count; i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            TerritoryBuilder.WebwoodBatch batch = batches[i];
            if (((batch == null) || (batch.verts == null || batch.verts.Count == 0)))
            {
                continue;
            }
            GArray arrays = new GArray();
            arrays.Resize((int)(Mesh.ArrayType.Max));
            arrays[(int)(Mesh.ArrayType.Vertex)] = batch.verts.ToArray();
            arrays[(int)(Mesh.ArrayType.Normal)] = batch.normals.ToArray();
            arrays[(int)(Mesh.ArrayType.Index)] = batch.indices.ToArray();
            if ((batch.uvs.Count == batch.verts.Count))
            {
                arrays[(int)(Mesh.ArrayType.TexUV)] = batch.uvs.ToArray();
            }
            if ((batch.colors.Count == batch.verts.Count))
            {
                arrays[(int)(Mesh.ArrayType.Color)] = batch.colors.ToArray();
            }
            ArrayMesh mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            MeshInstance3D instance = new MeshInstance3D();
            instance.Name = FormatArgs("%s_%d", label, i);
            instance.Mesh = mesh;
            instance.MaterialOverride = material;
            instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _spider_root.AddChild(instance);
        }
    }

    public TerritoryBuilder.WebwoodBatch _webwood_batch_at(List<TerritoryBuilder.WebwoodBatch> batches, Vector2 center, Vector3 point)
    {
        return batches[(((point.X >= center.X) ? 1 : 0) + (2 * ((point.Z >= center.Y) ? 1 : 0)))];
    }

    public void _emit_silk_segment(TerritoryBuilder.WebwoodBatch batch, Vector3 a, Vector3 b, float radius)
    {
        Vector3 axis = ((b - a)).Normalized();
        if (axis.IsZeroApprox())
        {
            return;
        }
        Vector3 side = axis.Cross(((absf(axis.Y) < 0.94f) ? Vector3.Up : Vector3.Right)).Normalized();
        Vector3 other = axis.Cross(side);
        Vector3 r0 = (side * radius);
        Vector3 r1 = ((((side * -0.5f) + (other * 0.866f))) * radius);
        Vector3 r2 = ((((side * -0.5f) - (other * 0.866f))) * radius);
        int @base = batch.verts.Count;
        for (int face_idx = 0; face_idx < 3; face_idx++)
        {
            Vector3 p = ((face_idx == 0) ? r0 : (((face_idx == 1) ? r1 : r2)));
            Vector3 q = ((face_idx == 0) ? r1 : (((face_idx == 1) ? r2 : r0)));
            Vector3 n = ((p + q)).Normalized();
            int v0 = (@base + (face_idx * 4));
            batch.verts.Add(a + p);
            batch.verts.Add(b + p);
            batch.verts.Add(b + q);
            batch.verts.Add(a + q);
            batch.normals.Add(n);
            batch.normals.Add(n);
            batch.normals.Add(n);
            batch.normals.Add(n);
            batch.indices.Add(v0);
            batch.indices.Add(v0 + 1);
            batch.indices.Add(v0 + 2);
            batch.indices.Add(v0);
            batch.indices.Add(v0 + 2);
            batch.indices.Add(v0 + 3);
        }
    }

    public void _emit_silk_curve(TerritoryBuilder.WebwoodBatch batch, Vector3 a, Vector3 b, Vector3 sag, float radius, int steps = 6)
    {
        Vector3 previous = a;
        for (int i = 1; i < (steps + 1); i++)
        {
            float t = ((float)(i) / (float)(steps));
            Vector3 point = (a.Lerp(b, t) + (sag * sin((t * PI))));
            _emit_silk_segment(batch, previous, point, radius);
            previous = point;
        }
    }

    public void _emit_webwood_orb(List<TerritoryBuilder.WebwoodBatch> batches, Vector2 center, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float belly, float seed01, bool focal)
    {
        Vector3 mid = (((((a + b) + c) + d)) * 0.25f);
        Vector3 raw_n = ((b - a)).Cross((d - a));
        Vector3 normal = ((raw_n.LengthSquared() > 0.001f) ? raw_n.Normalized() : Vector3.Up);
        Vector3 hub = ((mid + (normal * ((belly * 0.95f)))) + (Vector3.Down * 0.30f));
        TerritoryBuilder.WebwoodBatch st = _webwood_batch_at(batches, center, mid);
        // Sample attachments on the actual bent perimeter. Previously the two
        // extra anchors were appended out of order and every row missed its
        // spoke: the central web read as crossed wires and short loose ends.
        Vector3[] corners = { a,b,c,d };
        int divisions = focal ? 4 : 2;
        int spokeCount = divisions * 4;
        int rings = focal ? 5 : 2;
        Span<Vector3> anchors = stackalloc Vector3[16];
        Span<Vector3> row = stackalloc Vector3[16];
        for (int k = 0; k < 4; k++)
        {
            var from = corners[k];
            var to = corners[(k+1)%4];
            var sag = Vector3.Down * (k == 0 ? .28f : .18f) + normal * (belly * .21f);
            int edgeSteps = divisions * 2;
            _emit_silk_curve(st, from, to, sag, focal ? .034f : .016f, edgeSteps);
            for (int j = 0; j < divisions; j++)
            {
                float w = (float)j / divisions;
                int idx = k * divisions + j;
                anchors[idx] = from.Lerp(to,w) + sag*Mathf.Sin(w*Mathf.Pi);
                _emit_silk_curve(st, hub, anchors[idx], Vector3.Zero, focal ? .016f : .008f, 1);
            }
        }
        for (int ring = 1; ring <= rings; ring++)
        {
            float fraction = ring/(rings+1f);
            for (int i = 0; i < spokeCount; i++)
                row[i] = hub.Lerp(anchors[i], fraction + .025f * Mathf.Sin(i * 2.4f + seed01 * Mathf.Tau));
            for (int i = 0; i < spokeCount; i++)
            {
                Vector3 p = row[i], q = row[(i+1)%spokeCount];
                var inward = (hub-p.Lerp(q,.5f)) * (focal ? .035f : .065f);
                _emit_silk_curve(st,p,q,inward+Vector3.Down*.026f, focal ? .012f : .0065f, 2);
            }
        }
    }

    public void _emit_trunk_shroud(TerritoryBuilder.WebwoodBatch batch, Vector3 base_pos, float base_r, float top_r, float height, float seed01)
    {
        const int SIDES = 6;
        const int RINGS = 4;
        Color col = new Color(seed01, 1.15f, 1.0f);
        GArray ring_pts = new GArray();
        for (int ri = 0; ri < (RINGS + 1); ri++)
        {
            float v = ((float)(ri) / (float)(RINGS));
            float y = (((1.0f - v)) * height);
            float root_flare = ((pow(v, 3.0f) * base_r) * 1.15f);
            float rad = (lerpf(top_r, base_r, v) + root_flare);
            List<Vector3> row = new List<Vector3>();
            for (int si = 0; si < (SIDES + 1); si++)
            {
                float u = ((float)(si) / (float)(SIDES));
                float ang = ((u * TAU) + ((v * 0.45f) * sin((seed01 * TAU))));
                float warp = (1.0f + (0.18f * sin((((ang * 3.0f) + (seed01 * 9.0f)) + (v * 4.0f)))));
                row.Add((base_pos + new Vector3(((cos(ang) * rad) * warp), y, ((sin(ang) * rad) * warp))));
            }
            ring_pts.Add(Variant.From(row.ToArray()));
        }
        for (int ri = 0; ri < RINGS; ri++)
        {
            float v0 = ((float)(ri) / (float)(RINGS));
            float v1 = ((float)((ri + 1)) / (float)(RINGS));
            for (int si = 0; si < SIDES; si++)
            {
                float u0 = ((float)(si) / (float)(SIDES));
                float u1 = ((float)((si + 1)) / (float)(SIDES));
                Vector3 p00 = VVec3(VArr(ring_pts[ri])[si]);
                Vector3 p10 = VVec3(VArr(ring_pts[ri])[(si + 1)]);
                Vector3 p01 = VVec3(VArr(ring_pts[(ri + 1)])[si]);
                Vector3 p11 = VVec3(VArr(ring_pts[(ri + 1)])[(si + 1)]);
                Vector3 n = ((p10 - p00)).Cross((p01 - p00)).Normalized();
                if ((n.LengthSquared() < 0.2f))
                {
                    n = Vector3.Up;
                }
                int @base = batch.verts.Count;
                batch.verts.Add(p00);
                batch.verts.Add(p10);
                batch.verts.Add(p11);
                batch.verts.Add(p01);
                batch.normals.Add(n);
                batch.normals.Add(n);
                batch.normals.Add(n);
                batch.normals.Add(n);
                batch.colors.Add(col);
                batch.colors.Add(col);
                batch.colors.Add(col);
                batch.colors.Add(col);
                batch.uvs.Add(new Vector2(u0, v0));
                batch.uvs.Add(new Vector2(u1, v0));
                batch.uvs.Add(new Vector2(u1, v1));
                batch.uvs.Add(new Vector2(u0, v1));
                batch.indices.Add(@base);
                batch.indices.Add(@base + 1);
                batch.indices.Add(@base + 2);
                batch.indices.Add(@base);
                batch.indices.Add(@base + 2);
                batch.indices.Add(@base + 3);
            }
        }
    }

    public void _build_draped_ground_web(Node3D parent, Vector2 center_xz, float size_m, float seed_f, List<Vector3> boulders, List<Vector3> snags)
    {
        const int SUB = 10;
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        float half = (size_m * 0.5f);
        float cos_r = cos(seed_f);
        float sin_r = sin(seed_f);
        Color col = new Color(fposmod((seed_f * 0.27f), 1.0f), clampf((size_m / 6.2f), 0.9f, 1.5f), 1.0f);
        GArray grid = new GArray();
        for (int zi = 0; zi < (SUB + 1); zi++)
        {
            float v = ((float)(zi) / (float)(SUB));
            float lz = (((v - 0.5f)) * size_m);
            List<Vector3> row = new List<Vector3>();
            for (int xi = 0; xi < (SUB + 1); xi++)
            {
                float u = ((float)(xi) / (float)(SUB));
                float lx = (((u - 0.5f)) * size_m);
                float wx = ((center_xz.X + (lx * cos_r)) - (lz * sin_r));
                float wz = ((center_xz.Y + (lx * sin_r)) + (lz * cos_r));
                float wy = (_sample_h(wx, wz) + 0.11f);
                float rad_n = clampf((new Vector2(lx, lz).Length() / maxf(half, 0.5f)), 0.0f, 1.0f);
                float lift = ((((1.0f - rad_n)) * 0.16f) + (0.08f * sin((((wx * 0.8f) + (wz * 0.7f)) + seed_f))));
                foreach (Vector3 bp in boulders)
                {
                    float d_b = new Vector2((wx - bp.X), (wz - bp.Z)).Length();
                    if ((d_b < 2.8f))
                    {
                        lift = maxf(lift, (((1.0f - (d_b / 2.8f))) * 0.98f));
                    }
                }
                foreach (Vector3 sp in snags)
                {
                    float d_s = new Vector2((wx - sp.X), (wz - sp.Z)).Length();
                    if ((d_s < 2.2f))
                    {
                        lift = maxf(lift, (((1.0f - (d_s / 2.2f))) * 1.15f));
                    }
                }
                row.Add(new Vector3(wx, (wy + lift), wz));
            }
            grid.Add(Variant.From(row.ToArray()));
        }
        GArray norms = new GArray();
        for (int zi = 0; zi < (SUB + 1); zi++)
        {
            List<Vector3> nrow = new List<Vector3>();
            for (int xi = 0; xi < (SUB + 1); xi++)
            {
                Vector3 pL = VVec3(VArr(grid[zi])[maxi((xi - 1), 0)]);
                Vector3 pR = VVec3(VArr(grid[zi])[mini((xi + 1), SUB)]);
                Vector3 pD = VVec3(VArr(grid[maxi((zi - 1), 0)])[xi]);
                Vector3 pU = VVec3(VArr(grid[mini((zi + 1), SUB)])[xi]);
                Vector3 vn = ((pU - pD)).Cross((pR - pL)).Normalized();
                if ((vn.LengthSquared() < 0.2f))
                {
                    vn = Vector3.Up;
                }
                else if ((vn.Y < 0.0f))
                {
                    vn = -vn;
                }
                nrow.Add(vn);
            }
            norms.Add(Variant.From(nrow.ToArray()));
        }
        for (int zi = 0; zi < SUB; zi++)
        {
            for (int xi = 0; xi < SUB; xi++)
            {
                float u0 = ((float)(xi) / (float)(SUB));
                float u1 = ((float)((xi + 1)) / (float)(SUB));
                float v0 = ((float)(zi) / (float)(SUB));
                float v1 = ((float)((zi + 1)) / (float)(SUB));
                List<GArray> corners = new List<GArray> { new GArray { VArr(grid[zi])[xi], VArr(norms[zi])[xi], new Vector2(u0, v0) }, new GArray { VArr(grid[zi])[(xi + 1)], VArr(norms[zi])[(xi + 1)], new Vector2(u1, v0) }, new GArray { VArr(grid[(zi + 1)])[(xi + 1)], VArr(norms[(zi + 1)])[(xi + 1)], new Vector2(u1, v1) }, new GArray { VArr(grid[zi])[xi], VArr(norms[zi])[xi], new Vector2(u0, v0) }, new GArray { VArr(grid[(zi + 1)])[(xi + 1)], VArr(norms[(zi + 1)])[(xi + 1)], new Vector2(u1, v1) }, new GArray { VArr(grid[(zi + 1)])[xi], VArr(norms[(zi + 1)])[xi], new Vector2(u0, v1) } };
                foreach (GArray vert in corners)
                {
                    st.SetNormal(VVec3(vert[1]));
                    st.SetColor(col);
                    st.SetUV(VVec2(vert[2]));
                    st.AddVertex(VVec3(vert[0]));
                }
            }
        }
        ArrayMesh mesh = st.Commit();
        if ((mesh != null))
        {
            MeshInstance3D mi = new MeshInstance3D();
            mi.Mesh = mesh;
            mi.MaterialOverride = _funnel_web_mat;
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            parent.AddChild(mi);
        }
        WebwoodBatch cord_batch = new WebwoodBatch();
        Vector3 mid_p = (VVec3(VArr(grid[(SUB / 2)])[(SUB / 2)]) + (Vector3.Up * 0.25f));
        List<Vector2I> corner_cells = new List<Vector2I> { new Vector2I(1, 1), new Vector2I(1, (SUB - 1)), new Vector2I((SUB - 1), (SUB - 1)), new Vector2I((SUB - 1), 1) };
        for (int ci = 0; ci < 4; ci++)
        {
            Vector2I c_idx = corner_cells[ci];
            Vector3 edge_p = VVec3(VArr(grid[c_idx.X])[c_idx.Y]);
            _emit_silk_curve(cord_batch, mid_p, edge_p, (Vector3.Up * 0.14f), 0.024f, 4);
        }
        if (!((cord_batch.verts == null || cord_batch.verts.Count == 0)))
        {
            GArray c_arr = new GArray();
            c_arr.Resize((int)(Mesh.ArrayType.Max));
            c_arr[(int)(Mesh.ArrayType.Vertex)] = cord_batch.verts.ToArray();
            c_arr[(int)(Mesh.ArrayType.Normal)] = cord_batch.normals.ToArray();
            c_arr[(int)(Mesh.ArrayType.Index)] = cord_batch.indices.ToArray();
            ArrayMesh cm = new ArrayMesh();
            cm.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, c_arr);
            MeshInstance3D cmi = new MeshInstance3D();
            cmi.Mesh = cm;
            cmi.MaterialOverride = _silk_cord_mat;
            cmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            parent.AddChild(cmi);
        }
    }

    public void _emit_webwood_sheet(List<TerritoryBuilder.WebwoodBatch> batches, Vector2 center, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float sag, float seed01)
    {
        Vector3 mid = (((((a + b) + c) + d)) * 0.25f);
        int quadrant = (((mid.X >= center.X) ? 1 : 0) + (2 * ((mid.Z >= center.Y) ? 1 : 0)));
        TerritoryBuilder.WebwoodBatch batch = batches[quadrant];
        Vector3 raw_n = ((b - a)).Cross((c - a));
        if ((raw_n.LengthSquared() < 0.05f))
        {
            return;
        }
        Vector3 normal = raw_n.Normalized();
        const int STEPS = 7;
        // Some call sites list corners clockwise, others in row order.
        // Match the two banks before interpolating so no canopy folds back
        // into an hourglass of overdraw at its midpoint.
        if ((b-a).Dot(d-c)<0f) (c,d)=(d,c);
        bool tapered = c.IsEqualApprox(d);
        Color col = new Color(seed01, clampf((a.DistanceTo(b) / 11.0f), 0.65f, 1.6f), 1.0f);
        int @base = batch.verts.Count;
        int stride = (STEPS + 1);
        Span<Vector3> grid = stackalloc Vector3[(STEPS+1)*(STEPS+1)];
        for (int column = 0; column <= STEPS; column++)
        {
            float u = (float)column/STEPS;
            Vector3 start = a.Lerp(b,u), end = c.Lerp(d,u);
            float bow = Mathf.Sin(u*Mathf.Pi)*sag;
            for (int y = 0; y <= STEPS; y++)
            {
                float v = (float)y/STEPS;
                Vector3 p = start.Lerp(end,v);
                p.Y -= bow * (tapered ? .55f*(1f-v) : Mathf.Lerp(.55f,1f,v));
                grid[y*stride+column] = p + normal*(bow*Mathf.Sin(v*Mathf.Pi)*.42f);
            }
        }
        for (int row = 0; row <= STEPS; row++)
        {
            float v = (float)row/STEPS;
            for (int col_idx = 0; col_idx <= STEPS; col_idx++)
            {
                float u = (float)col_idx/STEPS;
                int index = row*stride+col_idx;
                Vector3 p = grid[index];
                Vector3 pL = grid[col_idx>0 ? index-1 : index];
                Vector3 pR = grid[col_idx<STEPS ? index+1 : index];
                Vector3 pD = grid[row>0 ? index-stride : index];
                Vector3 pU = grid[row<STEPS ? index+stride : index];
                Vector3 vn = ((pR - pL)).Cross((pU - pD)).Normalized();
                if ((vn.LengthSquared() < 0.2f))
                {
                    vn = normal;
                }
                batch.verts.Add(p);
                batch.normals.Add(vn);
                batch.colors.Add(col);
                batch.uvs.Add(new Vector2(u, v));
            }
        }
        for (int row = 0; row < STEPS; row++)
        {
            for (int col_idx = 0; col_idx < STEPS; col_idx++)
            {
                int i00 = ((@base + (row * stride)) + col_idx);
                int i10 = (i00 + 1);
                int i01 = (i00 + stride);
                int i11 = (i01 + 1);
                batch.indices.Add(i00);
                batch.indices.Add(i10);
                batch.indices.Add(i11);
                if (!(((tapered && (row == (STEPS - 1))))))
                {
                    batch.indices.Add(i00);
                    batch.indices.Add(i11);
                    batch.indices.Add(i01);
                }
            }
        }
    }

    public void _weave_webwood_forest(List<GDict> trees, Vector2 center, List<TerritoryBuilder.WebwoodBatch> orbs, List<TerritoryBuilder.WebwoodBatch> canopies, List<TerritoryBuilder.WebwoodBatch> veils, GDict layout = null) =>
        WeaveWebwoodForest(trees, center, orbs, canopies, veils, layout, null).GetAwaiter().GetResult();

    private async Task WeaveWebwoodForest(List<GDict> trees, Vector2 center, List<TerritoryBuilder.WebwoodBatch> orbs, List<TerritoryBuilder.WebwoodBatch> canopies, List<TerritoryBuilder.WebwoodBatch> veils, GDict layout, DesktopWorldBoot boot)
    {
        layout ??= new GDict();
        const float CELL = 24.0f;
        GDict grid = new GDict();
        for (int ti = 0; ti < trees.Count; ti++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 p = VVec3(trees[ti]["position"]);
            Vector2I cell = new Vector2I(floori((p.X / CELL)), floori((p.Z / CELL)));
            if (!(grid.ContainsKey(cell)))
            {
                grid[cell] = new GArray();
            }
            (VArr(grid[cell])).Add(ti);
        }
        Vector2 trail_start = DVec2(layout, "trail_start", WorldLandmarks.SPIDER_TRAIL_START);
        float neighbor_range = (float)(DFloat(layout, "silk_neighbor_range", 23.0f));
        float neighbor_sq = (neighbor_range * neighbor_range);
        Vector2 road = ((trail_start - center)).Normalized();
        GDict linked = new GDict();
        for (int i = 0; i < trees.Count; i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 a = VVec3(trees[i]["position"]);
            Vector2 axz = new Vector2(a.X, a.Z);
            float radius = axz.DistanceTo(center);
            int stride = radius < 72f ? 2 : (radius < 124f ? 3 : 5);
            if (((i % stride) != 0))
            {
                continue;
            }
            List<int> best_list = new List<int> { -1, -1 };
            GArray best_d = new GArray { neighbor_sq, neighbor_sq };
            Vector2I acell = new Vector2I(floori((a.X / CELL)), floori((a.Z / CELL)));
            for (int gx = (acell.X - 1); gx < (acell.X + 2); gx++)
            {
                for (int gz = (acell.Y - 1); gz < (acell.Y + 2); gz++)
                {
                    Variant bucket = DGet(grid, new Vector2I(gx, gz));
                    if ((bucket.VariantType == Variant.Type.Nil))
                    {
                        continue;
                    }
                    foreach (Variant j_var in VArr(bucket))
                    {
                        int j = VInt(j_var);
                        if (((j == i) || linked.ContainsKey(new Vector2I(mini(i, j), maxi(i, j)))))
                        {
                            continue;
                        }
                        Vector3 pos = VVec3(trees[j]["position"]);
                        Vector3 delta = (pos - a);
                        float dist_sq = new Vector2(delta.X, delta.Z).LengthSquared();
                        if (((dist_sq > (4.5f * 4.5f)) && (absf(delta.Y) < 5.5f)))
                        {
                            if (((dist_sq < VFloat(best_d[0])) || (((dist_sq == VFloat(best_d[0])) && (j < best_list[0])))))
                            {
                                best_d[1] = best_d[0];
                                best_list[1] = best_list[0];
                                best_d[0] = dist_sq;
                                best_list[0] = j;
                            }
                            else if (((dist_sq < VFloat(best_d[1])) || (((dist_sq == VFloat(best_d[1])) && (j < best_list[1])))))
                            {
                                best_d[1] = dist_sq;
                                best_list[1] = j;
                            }
                        }
                    }
                }
            }
            for (int bi = 0; bi < 2; bi++)
            {
                int nearest = best_list[bi];
                if ((nearest < 0))
                {
                    continue;
                }
                if (bi == 1 && (radius >= 68f || i % 6 != 0))
                {
                    continue;
                }
                linked[new Vector2I(mini(i, nearest), maxi(i, nearest))] = true;
                Vector3 b = VVec3(trees[nearest]["position"]);
                Vector2 bxz = new Vector2(b.X, b.Z);
                float seed01 = fposmod(((float)(((i * 3) + bi)) * 0.618034f), 1.0f);
                Vector3 up_a = (Vector3.Up * VFloat(trees[i]["scale_y"]));
                Vector3 up_b = (Vector3.Up * VFloat(trees[nearest]["scale_y"]));
                float side_a = road.Cross((axz - center));
                float side_b = road.Cross((bxz - center));
                bool near_trail = ((road.Dot(((((axz + bxz)) * 0.5f) - center)) > -6.0f) && ((((side_a * side_b) <= 0.0f) || (minf(absf(side_a), absf(side_b)) < 5.0f))));
                if ((near_trail || (radius < 126.0f)))
                {
                    Vector3 mid = (((a + b)) * 0.5f);
                    Vector3 across = new Vector3(-((b.Z - a.Z)), 0.0f, (b.X - a.X)).Normalized();
                    int third = -1;
                    float third_dist = (19.0f * 19.0f);
                    Vector2I mcell = new Vector2I(floori((mid.X / CELL)), floori((mid.Z / CELL)));
                    for (int gx = (mcell.X - 1); gx < (mcell.X + 2); gx++)
                    {
                        for (int gz = (mcell.Y - 1); gz < (mcell.Y + 2); gz++)
                        {
                            Variant bucket = DGet(grid, new Vector2I(gx, gz));
                            if ((bucket.VariantType == Variant.Type.Nil))
                            {
                                continue;
                            }
                            foreach (Variant k_var in VArr(bucket))
                            {
                                int k = VInt(k_var);
                                Vector3 pos = VVec3(trees[k]["position"]);
                                Vector3 delta = (pos - mid);
                                float dist_sq = delta.LengthSquared();
                                if ((((((dist_sq < third_dist) || (((dist_sq == third_dist) && (k < third))))) && (absf(delta.Dot(across)) > 4.2f)) && (absf(delta.Y) < 5.0f)))
                                {
                                    third = k;
                                    third_dist = dist_sq;
                                }
                            }
                        }
                    }
                    if ((third >= 0))
                    {
                        Vector3 c = VVec3(trees[third]["position"]);
                        c.Y += maxf(7.5f, (VFloat(trees[third]["scale_y"]) * 3.35f));
                        _emit_webwood_sheet(canopies, center, (a + (up_a * 3.6f)), (b + (up_b * 3.6f)), c, c, 1.45f, seed01);
                    }
                }
                // Keep the central brood orb legible. A single old veil or
                // orb per torn span, never three superimposed surfaces.
                if (!near_trail && radius > 14f)
                {
                    if (seed01 < .32f) _emit_webwood_sheet(canopies, center, (a + (up_a * 2.8f)), (b + (up_b * 2.6f)), (b + (up_b * 0.9f)), (a + (up_a * 0.8f)), 0.95f, seed01);
                    else if (seed01 < .81f) _emit_webwood_orb(orbs, center, (a + (up_a * 2.4f)), (b + (up_b * 2.2f)), (b + (up_b * 0.75f)), (a + (up_a * 0.65f)), 0.72f, seed01, false);
                    else _emit_webwood_sheet(veils, center, (a + (up_a * 3.3f)), (b + (up_b * 3.0f)), (a + (up_a * 0.45f)), (b + (up_b * 0.65f)), 1.05f, seed01);
                }
            }
        }
    }

    public void _weave_webwood_crossings(List<GDict> trees, Vector2 center, List<TerritoryBuilder.WebwoodBatch> orbs, List<TerritoryBuilder.WebwoodBatch> canopies, List<TerritoryBuilder.WebwoodBatch> veils, GDict layout = null) =>
        WeaveWebwoodCrossings(trees, center, orbs, canopies, veils, layout, null).GetAwaiter().GetResult();

    private async Task WeaveWebwoodCrossings(List<GDict> trees, Vector2 center, List<TerritoryBuilder.WebwoodBatch> orbs, List<TerritoryBuilder.WebwoodBatch> canopies, List<TerritoryBuilder.WebwoodBatch> veils, GDict layout, DesktopWorldBoot boot)
    {
        layout ??= new GDict();
        Vector2 start = DVec2(layout, "trail_start", WorldLandmarks.SPIDER_TRAIL_START);
        Vector2 end = DVec2(layout, "trail_bend", WorldLandmarks.SPIDER_TRAIL_BEND);
        Vector2 forward = ((end - start)).Normalized();
        Vector2 across = new Vector2(-forward.Y, forward.X);
        Vector3 prev_a = Vector3.Zero;
        Vector3 prev_b = Vector3.Zero;
        for (int idx_t = 0; idx_t < 7; idx_t++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float t = VFloat(new GArray { 0.16f, 0.28f, 0.40f, 0.52f, 0.64f, 0.77f, 0.90f }[idx_t]);
            Vector2 station = start.Lerp(end, t);
            GDict left = _webwood_trail_anchor(trees, station, forward, across, -1.0f);
            GDict right = _webwood_trail_anchor(trees, station, forward, across, 1.0f);
            if (((left.Count == 0) || (right.Count == 0)))
            {
                continue;
            }
            Vector3 a = VVec3(left["position"]);
            Vector3 b = VVec3(right["position"]);
            float deck = maxf(maxf(a.Y, b.Y), _sample_h(station.X, station.Y));
            if (((deck - minf(a.Y, b.Y)) > 4.5f))
            {
                continue;
            }
            Vector3 a_top = new Vector3(a.X, ((deck + 7.2f) + (sin((t * 9.0f)) * 0.8f)), a.Z);
            Vector3 b_top = new Vector3(b.X, ((deck + 8.4f) + (cos((t * 7.0f)) * 0.7f)), b.Z);
            _emit_silk_curve(_webwood_batch_at(orbs, center, (((a_top + b_top)) * 0.5f)), a_top, b_top, (Vector3.Down * 0.95f), 0.042f);
            _emit_webwood_sheet(canopies, center, a_top, b_top, (a_top + (Vector3.Up * 2.4f)), (b_top + (Vector3.Up * 1.6f)), 1.55f, t);
            if ((prev_a != Vector3.Zero))
            {
                _emit_webwood_sheet(canopies, center, prev_a, prev_b, b_top, a_top, 1.35f, (t + 0.15f));
            }
            prev_a = a_top;
            prev_b = b_top;
            Vector3 sh_l = a_top.Lerp(b_top, 0.26f);
            Vector3 sh_r = b_top.Lerp(a_top, 0.26f);
            _emit_webwood_sheet(veils, center, a_top, sh_l, (a_top - (Vector3.Up * 5.6f)), (sh_l - (Vector3.Up * 3.4f)), 0.75f, t);
            _emit_webwood_sheet(veils, center, b_top, sh_r, (b_top - (Vector3.Up * 5.4f)), (sh_r - (Vector3.Up * 3.2f)), 0.75f, (t + 0.3f));
        }
    }

    public GDict _webwood_trail_anchor(List<GDict> trees, Vector2 station, Vector2 forward, Vector2 across, float side)
    {
        GDict best = new GDict();
        float score = INF;
        foreach (GDict tree in trees)
        {
            Vector3 p = VVec3(tree["position"]);
            Vector2 delta = (new Vector2(p.X, p.Z) - station);
            float lateral = (delta.Dot(across) * side);
            float along = absf(delta.Dot(forward));
            if ((((lateral < 4.0f) || (lateral > 17.0f)) || (along > 12.0f)))
            {
                continue;
            }
            float candidate = (absf((lateral - 7.0f)) + (along * 1.25f));
            if ((candidate < score))
            {
                best = tree;
                score = candidate;
            }
        }
        return best;
    }

    public void _spawn_sculpted_cocoon(Node3D parent, Vector3 pos, Vector3 rot, float scale_m, float seed_v)
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rings = 10;
        int segs = 12;
        GArray pts = new GArray();
        GArray uvs = new GArray();
        GArray cols = new GArray();
        GArray outs = new GArray();
        for (int ri = 0; ri < (rings + 1); ri++)
        {
            float v = ((float)(ri) / (float)(rings));
            float y = ((((v - 0.5f)) * 1.45f) * scale_m);
            float base_prof = sin((pow(v, 0.82f) * PI));
            float bind_pinch = (1.0f - (0.14f * pow(absf(sin(((v * PI) * 4.5f))), 3.0f)));
            float r = (((0.04f + ((0.44f * base_prof) * bind_pinch))) * scale_m);
            List<Vector3> rp = new List<Vector3>();
            List<Vector2> ruv = new List<Vector2>();
            List<Color> rc = new List<Color>();
            List<Vector3> ro = new List<Vector3>();
            for (int si = 0; si < segs; si++)
            {
                float u = ((float)(si) / (float)(segs));
                float ang = (u * TAU);
                float crease = (1.0f + (0.08f * sin((((ang * 3.0f) + (v * 9.0f)) + seed_v))));
                float px = ((cos(ang) * r) * crease);
                float pz = ((sin(ang) * r) * crease);
                rp.Add(new Vector3(px, y, pz));
                ruv.Add(new Vector2(u, v));
                float shade = lerpf(0.74f, 0.98f, (0.5f + (0.5f * sin(((v * PI) * 4.5f)))));
                rc.Add(new Color(shade, shade, shade));
                ro.Add(new Vector3(px, (y * 0.25f), pz).Normalized());
            }
            pts.Add(Variant.From(rp.ToArray()));
            uvs.Add(Variant.From(ruv.ToArray()));
            cols.Add(Variant.From(rc.ToArray()));
            outs.Add(Variant.From(ro.ToArray()));
        }
        CavePropFX._shared_cache["temp_wrap"] = true;
        CaveSystem._emit_smooth_grid(st, pts, uvs, cols, outs, false, true, false, 0.0f);
        st.GenerateTangents();
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = st.Commit();
        mi.MaterialOverride = _cocoon_mat;
        mi.Position = pos;
        mi.Rotation = rot;
        parent.AddChild(mi);
    }

    public void _build_wolf_crag(Node wolf_region = null)
    {
        Node3D root = new Node3D();
        root.Name = "WolfPackCrag";
        AddChild(root);
        GDict w_cfg = ((((wolf_region != null) && wolf_region.HasMethod("get_effective_settings"))) ? VDict(wolf_region.Call("get_effective_settings")) : new GDict());
        Vector2 center = DVec2(w_cfg, "crag_center", WorldLandmarks.WOLF_CRAG_CENTER);
        float cy = _sample_h(center.X, center.Y);
        CavePropFX.mount_baked_cavern(root, (ASSET_DIR + "wolf_den"), _granite_shader_mat, false, new Vector3(center.X, cy, center.Y));
        OmniLight3D den_fill = new OmniLight3D();
        den_fill.Position = new Vector3(center.X, (cy + 2.4f), (center.Y - 6.8f));
        den_fill.LightColor = new Color(0.60f, 0.74f, 0.94f);
        den_fill.LightEnergy = 1.35f;
        den_fill.OmniRange = 14.0f;
        den_fill.OmniAttenuation = 1.2f;
        den_fill.ShadowEnabled = false;
        root.AddChild(den_fill);
        foreach (Variant _it2 in new GArray { new GArray { new Vector2(-3.2f, -3.5f), new Vector3(0.48f, 0.20f, 0.42f), 11 }, new GArray { new Vector2(3.6f, -2.8f), new Vector3(0.52f, 0.22f, 0.44f), 12 }, new GArray { new Vector2(-1.8f, -5.8f), new Vector3(0.42f, 0.18f, 0.38f), 13 } })
        {
            GArray scree_off = VArr(_it2);
            Vector2 so = VVec2(scree_off[0]);
            float sx = (center.X + so.X);
            float sz = (center.Y + so.Y);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(sx, (_sample_h(sx, sz) + 0.04f), sz), VVec3(scree_off[1]), _granite_shader_mat, VInt(scree_off[2]), false);
        }
        Vector3 flank_pos = new Vector3((center.X + 5.2f), _sample_h((center.X + 5.2f), (center.Y - 2.6f)), (center.Y - 2.6f));
        CavePropFX.spawn_fractured_boulder(root, (flank_pos + new Vector3(0.0f, 0.48f, 0.0f)), new Vector3(1.15f, 0.78f, 0.96f), _granite_shader_mat, 91, true);
        CavePropFX.spawn_bark_fallen_log(root, (flank_pos + new Vector3(-1.4f, 0.24f, 1.1f)), 0.62f, 0.04f, 3.2f, 0.28f, 88, _bark_mat, true);
        List<GArray> crag_specs = new List<GArray> { new GArray { new Vector3(-7.6f, 1.35f, -4.8f), new Vector3(3.4f, 2.8f, 3.0f) }, new GArray { new Vector3(7.9f, 1.40f, -4.5f), new Vector3(3.5f, 2.9f, 3.0f) }, new GArray { new Vector3(-10.5f, 2.05f, -9.2f), new Vector3(4.1f, 3.6f, 3.4f) }, new GArray { new Vector3(10.8f, 2.10f, -8.8f), new Vector3(4.2f, 3.7f, 3.4f) }, new GArray { new Vector3(-16.8f, 2.65f, -11.5f), new Vector3(4.6f, 4.5f, 4.0f) }, new GArray { new Vector3(17.2f, 2.55f, -10.8f), new Vector3(4.5f, 4.4f, 3.8f) }, new GArray { new Vector3(-23.5f, 2.20f, -4.5f), new Vector3(4.2f, 3.8f, 3.6f) }, new GArray { new Vector3(24.0f, 2.15f, -3.8f), new Vector3(4.1f, 3.6f, 3.5f) }, new GArray { new Vector3(-14.5f, 1.65f, 8.5f), new Vector3(3.8f, 2.8f, 3.2f) }, new GArray { new Vector3(-11.2f, 0.90f, 2.6f), new Vector3(2.6f, 1.7f, 2.3f) }, new GArray { new Vector3(11.6f, 0.95f, 4.0f), new Vector3(2.7f, 1.8f, 2.4f) }, new GArray { new Vector3(0.2f, 3.15f, -14.2f), new Vector3(5.6f, 4.2f, 4.0f) }, new GArray { new Vector3(-7.4f, 2.85f, -16.8f), new Vector3(4.8f, 4.6f, 3.8f) }, new GArray { new Vector3(7.8f, 2.90f, -16.4f), new Vector3(4.9f, 4.7f, 3.8f) } };
        for (int bi = 0; bi < crag_specs.Count; bi++)
        {
            Vector3 off = VVec3(crag_specs[bi][0]);
            float wx = (center.X + off.X);
            float wz = (center.Y + off.Z);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(wx, (_sample_h(wx, wz) + off.Y), wz), VVec3(crag_specs[bi][1]), _granite_shader_mat, (140 + bi), true);
        }
        foreach (Variant _it3 in new GArray { new GArray { "res://assets/nature/Rock_Medium_1.gltf", new Vector2(-6.2f, -0.8f), 0.4f, 1.35f }, new GArray { "res://assets/nature/Rock_Medium_2.gltf", new Vector2(6.8f, 0.4f), -0.7f, 1.40f }, new GArray { "res://assets/nature/Rock_Medium_3.gltf", new Vector2(-9.2f, -1.6f), 1.2f, 1.50f }, new GArray { "res://assets/nature/Rock_Medium_1.gltf", new Vector2(9.4f, -1.2f), -1.1f, 1.55f }, new GArray { "res://assets/nature/Rock_Medium_2.gltf", new Vector2(-19.5f, 1.5f), 0.65f, 1.75f }, new GArray { "res://assets/nature/Rock_Medium_3.gltf", new Vector2(20.2f, 2.2f), -0.85f, 1.70f }, new GArray { "res://assets/nature/Rock_Medium_2.gltf", new Vector2(-8.6f, -13.4f), 0.85f, 1.95f }, new GArray { "res://assets/nature/Rock_Medium_3.gltf", new Vector2(8.8f, -13.0f), -0.95f, 1.95f }, new GArray { "res://assets/nature/Rock_Medium_1.gltf", new Vector2(-4.4f, -16.8f), 2.1f, 2.15f }, new GArray { "res://assets/nature/Rock_Medium_2.gltf", new Vector2(4.6f, -16.6f), -1.8f, 2.15f }, new GArray { "res://assets/nature/Rock_Medium_3.gltf", new Vector2(0.2f, -18.2f), 0.3f, 2.25f } })
        {
            GArray g_spec = VArr(_it3);
            Vector2 goff = VVec2(g_spec[1]);
            float gx = (center.X + goff.X);
            float gz = (center.Y + goff.Y);
            float gy = (_sample_h(gx, gz) - 0.35f);
            Node3D rn = _place_nature_scene(root, str(g_spec[0]), new Vector3(gx, gy, gz), VFloat(g_spec[2]), VFloat(g_spec[3]));
            if ((rn != null))
            {
                _apply_mat_recursive(rn, _granite_shader_mat);
            }
        }
        foreach (Variant _it4 in new GArray { new GArray { new Vector2(-11.2f, 12.8f), 0.45f, 421 }, new GArray { new Vector2(11.6f, 11.4f), -0.55f, 422 } })
        {
            GArray cairn_spec = VArr(_it4);
            Vector2 coff = VVec2(cairn_spec[0]);
            float cx_c = (center.X + coff.X);
            float cz_c = (center.Y + coff.Y);
            float cy_c = _sample_h(cx_c, cz_c);
            float cyaw = VFloat(cairn_spec[1]);
            CavePropFX.spawn_fractured_boulder(root, new Vector3(cx_c, (cy_c + 1.05f), cz_c), new Vector3(1.45f, 2.35f, 1.35f), _granite_shader_mat, VInt(cairn_spec[2]), true);
            Node3D side_b = _place_nature_scene(root, "res://assets/nature/Rock_Medium_2.gltf", new Vector3((cx_c + 1.25f), (_sample_h((cx_c + 1.25f), (cz_c - 0.5f)) - 0.25f), (cz_c - 0.5f)), cyaw, 1.55f);
            if ((side_b != null))
            {
                _apply_mat_recursive(side_b, _granite_shader_mat);
            }
        }
        Vector2 howl_xy = new Vector2((center.X - 13.5f), (center.Y + 4.2f));
        float howl_y = _sample_h(howl_xy.X, howl_xy.Y);
        for (int hs_i = 0; hs_i < 3; hs_i++)
        {
            float hx = ((howl_xy.X + ((float)(hs_i) * 1.45f)) - 1.2f);
            float hz = (howl_xy.Y + ((float)((hs_i % 2)) * 1.1f));
            Node3D hslab = _place_nature_scene(root, "res://assets/nature/Rock_Medium_2.gltf", new Vector3(hx, ((_sample_h(hx, hz) - 0.22f) + ((float)(hs_i) * 0.22f)), hz), ((float)(hs_i) * 0.9f), 1.0f);
            if ((hslab != null))
            {
                hslab.Scale = new Vector3(1.75f, 0.36f, 1.45f);
                _apply_mat_recursive(hslab, _granite_shader_mat);
            }
        }
        CavePropFX.spawn_bark_fallen_log(root, new Vector3((howl_xy.X + 2.2f), (howl_y + 0.42f), (howl_xy.Y + 1.8f)), 0.38f, 0.14f, 8.4f, 0.42f, 431, _bark_mat, true);
        float camp_x = (center.X + 9.5f);
        float camp_z = (center.Y - 3.5f);
        float camp_y = _sample_h(camp_x, camp_z);
        Node3D h_wag = _place_ruin_wall(root, "res://assets/village/Prop_Wagon.gltf", new Vector3((camp_x + 3.4f), (camp_y - 0.08f), (camp_z - 1.8f)), -0.95f, (Vector3.One * 1.55f), new Vector2(0.16f, -0.14f), null, true, new Vector3(3.7f, 2.6f, 2.7f));
        _harmonize_prop_mats(h_wag, new Color(0.76f, 0.72f, 0.68f), 0.85f, 0.14f);
        Node3D h_cr = _place_piece(root, "crates_stacked.gltf.glb", new Vector3((camp_x - 0.8f), (camp_y - 0.04f), (camp_z + 2.2f)), 0.48f, (Vector3.One * 1.55f));
        _harmonize_prop_mats(h_cr, new Color(0.78f, 0.74f, 0.68f), 0.85f, 0.14f);
        _add_box_body(root, new Vector3((camp_x - 0.8f), (camp_y + 1.15f), (camp_z + 2.2f)), new Vector3(2.4f, 2.3f, 2.4f), LAYER_OBSTACLES);
        Node3D h_bar = _place_piece(root, "barrel_large_decorated.gltf.glb", new Vector3((camp_x + 1.8f), (camp_y - 0.04f), (camp_z + 3.1f)), -0.65f, (Vector3.One * 1.55f));
        _harmonize_prop_mats(h_bar, new Color(0.78f, 0.74f, 0.68f), 0.85f, 0.14f);
        foreach (Variant _it5 in new GArray { new GArray { new Vector2(-2.2f, 1.8f), 0.35f, 1.45f }, new GArray { new Vector2(2.6f, 2.4f), -0.82f, 1.35f }, new GArray { new Vector2(-0.4f, 5.2f), 1.15f, 1.55f }, new GArray { new Vector2(3.8f, -1.5f), -0.25f, 1.25f }, new GArray { new Vector2(-5.4f, 2.2f), 0.65f, 1.30f }, new GArray { new Vector2(-2.8f, 9.5f), -0.45f, 1.40f }, new GArray { new Vector2(2.2f, 10.8f), 0.75f, 1.35f } })
        {
            GArray s_spec = VArr(_it5);
            Vector2 soff = VVec2(s_spec[0]);
            float sx = (center.X + soff.X);
            float sz = (center.Y + soff.Y);
            float sy = _sample_h(sx, sz);
            Node3D slab = _place_nature_scene(root, "res://assets/nature/Rock_Medium_1.gltf", new Vector3(sx, (sy - 0.36f), sz), VFloat(s_spec[1]), 1.0f);
            if ((slab != null))
            {
                slab.Scale = new Vector3(VFloat(s_spec[2]), 0.28f, (VFloat(s_spec[2]) * 0.9f));
                _apply_mat_recursive(slab, _granite_shader_mat);
            }
        }
        CavePropFX.spawn_fractured_boulder(root, new Vector3((center.X - 6.8f), (_sample_h((center.X - 6.8f), (center.Y + 3.2f)) + 0.45f), (center.Y + 3.2f)), new Vector3(1.15f, 1.05f, 0.95f), _granite_shader_mat, 148, true);
        List<Transform3D> fern_xfs = new List<Transform3D>();
        List<Transform3D> bush_xfs = new List<Transform3D>();
        List<Transform3D> rock_xfs = new List<Transform3D>();
        for (int k = 0; k < 48; k++)
        {
            float ang = ((float)(k) * 2.39996f);
            float rad = (7.5f + ((float)(k) * 0.62f));
            float fx = (center.X + (cos(ang) * rad));
            float fz = (center.Y + (sin(ang) * rad));
            if (((absf((fx - center.X)) < 6.5f) && (fz < (center.Y - 2.0f))))
            {
                continue;
            }
            if ((WorldLandmarks.min_dist_to_world_road(fx, fz) < 6.2f))
            {
                continue;
            }
            float fy = _sample_h(fx, fz);
            Basis b = Basis.FromEuler(new Vector3(0.0f, ang, 0.0f));
            if ((((k % 2)) == 0))
            {
                fern_xfs.Add(new Transform3D(b.Scaled((Vector3.One * 1.35f)), new Vector3(fx, (fy - 0.04f), fz)));
            }
            else
            {
                bush_xfs.Add(new Transform3D(b.Scaled((Vector3.One * 1.25f)), new Vector3(fx, (fy - 0.05f), fz)));
            }
            if (((((k % 3)) == 0) && (WorldLandmarks.min_dist_to_world_road((fx + 0.8f), (fz - 0.7f)) >= 6.2f)))
            {
                rock_xfs.Add(new Transform3D(b.Scaled((Vector3.One * 1.40f)), new Vector3((fx + 0.8f), (fy - 0.06f), (fz - 0.7f))));
            }
        }
        CavePropFX.spawn_gltf_batch(root, "WolfFerns", "res://assets/nature/Fern_1.gltf", fern_xfs);
        CavePropFX.spawn_gltf_batch(root, "WolfPlants", "res://assets/nature/Plant_1.gltf", bush_xfs);
        CavePropFX.spawn_gltf_batch(root, "WolfRocks", "res://assets/nature/Rock_Medium_1.gltf", rock_xfs, _granite_shader_mat);
        foreach (Variant _it6 in new GArray { new GArray { new Vector2(15.5f, -4.5f), 2.35f }, new GArray { new Vector2(-15.5f, -5.0f), 2.35f }, new GArray { new Vector2(17.5f, 9.5f), 2.45f }, new GArray { new Vector2(-17.8f, 10.2f), 2.40f }, new GArray { new Vector2(24.0f, -14.0f), 2.50f }, new GArray { new Vector2(-24.5f, -13.5f), 2.50f }, new GArray { new Vector2(1.5f, 23.0f), 2.30f } })
        {
            GArray dt_off = VArr(_it6);
            Vector2 doff = VVec2(dt_off[0]);
            float dx = (center.X + doff.X);
            float dz = (center.Y + doff.Y);
            float dy = _sample_h(dx, dz);
            Node3D snag = _place_nature_scene(root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3(dx, (dy - 0.14f), dz), ((dx * 0.35f) + (dz * 0.25f)), VFloat(dt_off[1]));
            if ((snag != null))
            {
                _add_box_body(root, new Vector3(dx, (dy + 2.4f), dz), new Vector3(1.1f, 4.8f, 1.1f), LAYER_OBSTACLES);
            }
        }
        List<GArray> log_specs = new List<GArray> { new GArray { new Vector2((center.X - 8.5f), (center.Y + 4.0f)), 0.42f, 7.6f, 0.52f }, new GArray { new Vector2((center.X + 8.8f), (center.Y + 3.5f)), -0.68f, 6.8f, 0.46f }, new GArray { new Vector2((center.X + 12.2f), (center.Y + 9.2f)), 1.35f, 5.8f, 0.42f }, new GArray { new Vector2((center.X - 19.5f), (center.Y - 1.5f)), 0.78f, 8.2f, 0.50f }, new GArray { new Vector2((center.X + 19.0f), (center.Y + 1.0f)), -0.92f, 7.8f, 0.48f } };
        List<Transform3D> lf_xfs = new List<Transform3D>();
        for (int li = 0; li < log_specs.Count; li++)
        {
            Vector2 l_xz = VVec2(log_specs[li][0]);
            float lx = l_xz.X;
            float lz = l_xz.Y;
            float ly = _sample_h(lx, lz);
            CavePropFX.spawn_bark_fallen_log(root, new Vector3(lx, (ly + 0.34f), lz), VFloat(log_specs[li][1]), 0.04f, VFloat(log_specs[li][2]), VFloat(log_specs[li][3]), (10 + li), _bark_mat, true);
            Basis bf = Basis.FromEuler(new Vector3(0.0f, (VFloat(log_specs[li][1]) + 1.2f), 0.0f)).Scaled((Vector3.One * 1.4f));
            lf_xfs.Add(new Transform3D(bf, new Vector3(lx, (ly + (VFloat(log_specs[li][3]) * 1.1f)), lz)));
        }
        CavePropFX.spawn_gltf_batch(root, "WolfLogFungi", "res://assets/nature/Mushroom_Laetiporus.gltf", lf_xfs);
        List<GArray> bone_spots = new List<GArray> { new GArray { new Vector2(-3.2f, -5.8f), 0.4f, 0.95f }, new GArray { new Vector2(-2.6f, -5.2f), 1.3f, 0.78f }, new GArray { new Vector2(2.4f, -6.1f), -0.8f, 1.02f }, new GArray { new Vector2(3.1f, -5.5f), 2.1f, 0.82f }, new GArray { new Vector2(4.0f, -3.5f), 0.9f, 0.88f }, new GArray { new Vector2(-4.4f, -2.4f), -1.6f, 0.92f }, new GArray { new Vector2(-10.6f, 12.2f), 0.7f, 0.90f }, new GArray { new Vector2(11.0f, 10.9f), -0.9f, 0.94f }, new GArray { new Vector2(8.8f, -2.2f), 1.4f, 0.96f }, new GArray { new Vector2(10.2f, -1.5f), -0.3f, 0.86f } };
        foreach (GArray bsp in bone_spots)
        {
            Vector2 b_xz = VVec2(bsp[0]);
            float bx = (center.X + b_xz.X);
            float bz = (center.Y + b_xz.Y);
            float by = _sample_h(bx, bz);
            _spawn_articulated_bone(root, new Vector3(bx, (by + 0.09f), bz), VFloat(bsp[1]), VFloat(bsp[2]));
        }
    }

    public void _spawn_articulated_bone(Node3D parent, Vector3 pos, float rot_y, float length)
    {
        Node3D grp = new Node3D();
        grp.Position = pos;
        grp.Rotation = new Vector3(0.0f, rot_y, 0.04f);
        parent.AddChild(grp);
        CylinderMesh shaft = new CylinderMesh();
        shaft.TopRadius = 0.065f;
        shaft.BottomRadius = 0.072f;
        shaft.Height = (length * 0.78f);
        shaft.RadialSegments = 12;
        MeshInstance3D sm = new MeshInstance3D();
        sm.Mesh = shaft;
        sm.MaterialOverride = _bone_mat;
        sm.Rotation = sm.Rotation with { Z = (PI * 0.5f) };
        grp.AddChild(sm);
        SphereMesh knob = new SphereMesh();
        knob.Radius = 0.11f;
        knob.Height = 0.20f;
        knob.RadialSegments = 12;
        knob.Rings = 6;
        foreach (Variant end_s in new GArray { -1.0f, 1.0f })
        {
            foreach (Variant k_side in new GArray { -1.0f, 1.0f })
            {
                MeshInstance3D km = new MeshInstance3D();
                km.Mesh = knob;
                km.MaterialOverride = _bone_mat;
                km.Position = new Vector3(((VFloat(end_s) * length) * 0.40f), 0.015f, (VFloat(k_side) * 0.075f));
                km.Scale = new Vector3(1.15f, 0.85f, 0.95f);
                grp.AddChild(km);
            }
        }
    }

    public MeshInstance3D _vault_box_mesh(Node3D parent, Vector3 pos, Vector3 sz, Material mat, Vector3 rot_deg = default)
    {
        BoxMesh bm = new BoxMesh();
        bm.Size = sz;
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = bm;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        mi.RotationDegrees = rot_deg;
        parent.AddChild(mi);
        return mi;
    }

    public void _vault_box_solid(Node3D parent, Vector3 pos, Vector3 sz, Material mat, int layer = default, Vector3 rot_deg = default)
    {
        _vault_box_mesh(parent, pos, sz, mat, rot_deg);
        StaticBody3D sb = new StaticBody3D();
        sb.CollisionLayer = (uint)(layer);
        sb.CollisionMask = (uint)(0);
        sb.Position = pos;
        sb.RotationDegrees = rot_deg;
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D bs = new BoxShape3D();
        bs.Size = sz;
        cs.Shape = bs;
        sb.AddChild(cs);
        parent.AddChild(sb);
    }

    public void _vault_brazier(Node3D parent, Vector3 pos, float scale_v = 0.85f, float flame_scale = 0.62f, float energy = 2.6f, float range_m = 18.0f, Color light_col = default)
    {
        Node3D grp = new Node3D();
        grp.Position = pos;
        grp.Scale = (Vector3.One * scale_v);
        parent.AddChild(grp);
        BoxMesh base_m = new BoxMesh();
        base_m.Size = new Vector3(1.12f, 0.24f, 1.12f);
        MeshInstance3D base_mi = new MeshInstance3D();
        base_mi.Mesh = base_m;
        base_mi.MaterialOverride = _vault_trim_mat;
        base_mi.Position = new Vector3(0.0f, 0.12f, 0.0f);
        grp.AddChild(base_mi);
        CylinderMesh ped = new CylinderMesh();
        ped.TopRadius = 0.34f;
        ped.BottomRadius = 0.46f;
        ped.Height = 0.88f;
        ped.RadialSegments = 8;
        MeshInstance3D ped_mi = new MeshInstance3D();
        ped_mi.Mesh = ped;
        ped_mi.MaterialOverride = _vault_trim_mat;
        ped_mi.Position = new Vector3(0.0f, 0.56f, 0.0f);
        grp.AddChild(ped_mi);
        CylinderMesh bowl = new CylinderMesh();
        bowl.TopRadius = 0.54f;
        bowl.BottomRadius = 0.34f;
        bowl.Height = 0.26f;
        bowl.RadialSegments = 8;
        MeshInstance3D bowl_mi = new MeshInstance3D();
        bowl_mi.Mesh = bowl;
        bowl_mi.MaterialOverride = _vault_iron_mat;
        bowl_mi.Position = new Vector3(0.0f, 1.06f, 0.0f);
        grp.AddChild(bowl_mi);
        _add_box_body(grp, new Vector3(0.0f, 0.55f, 0.0f), new Vector3(0.9f, 1.1f, 0.9f), LAYER_OBSTACLES);
        _fire_seed_counter += 1;
        CavePropFX.attach_torch_fire(grp, new Vector3(0.0f, 1.16f, 0.0f), _fire_seed_counter, flame_scale);
        _add_flicker_light(grp, new Vector3(0.0f, 1.75f, 0.0f), light_col, energy, range_m);
    }

    public void _vault_torch(Node3D parent, Vector3 pos, float yaw, float energy = 2.0f, float range_m = 15.0f)
    {
        Node3D tp = _place_piece(parent, "torch_mounted.gltf.glb", pos, yaw, (Vector3.One * 1.32f));
        if ((tp != null))
        {
            _apply_mat_recursive(tp, _vault_iron_mat);
        }
        Vector3 fwd = Vector3.Forward.Rotated(Vector3.Up, yaw);
        _fire_seed_counter += 1;
        CavePropFX.attach_torch_fire(parent, ((pos + (fwd * 0.40f)) + new Vector3(0.0f, 0.46f, 0.0f)), _fire_seed_counter, 0.48f);
        _add_flicker_light(parent, ((pos + (fwd * 0.62f)) + new Vector3(0.0f, 0.85f, 0.0f)), new Color(1.0f, 0.62f, 0.26f), energy, range_m);
    }

    public void _vault_post_torch(Node3D parent, Vector3 base_pos, float yaw, int seed_val, float energy = 2.0f, float range_m = 15.0f)
    {
        CavePropFX.spawn_bark_fallen_log(parent, (base_pos + new Vector3(0.0f, 1.30f, 0.0f)), yaw, (PI * 0.5f), 3.1f, 0.17f, seed_val, _warren_bark_mat, true);
        Vector3 fwd = Vector3.Forward.Rotated(Vector3.Up, yaw);
        _vault_torch(parent, ((base_pos + new Vector3(0.0f, 2.25f, 0.0f)) + (fwd * 0.14f)), yaw, energy, range_m);
    }

    public void _harmonize_prop_mats(Node node, Color tint_mul = default, float min_rough = 0.94f, float max_spec = 0.04f)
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
                            BaseMaterial3D dup = (((BaseMaterial3D)src).Duplicate() as BaseMaterial3D);
                            dup.AlbedoColor = new Color((dup.AlbedoColor.R * tint_mul.R), (dup.AlbedoColor.G * tint_mul.G), (dup.AlbedoColor.B * tint_mul.B), dup.AlbedoColor.A);
                            dup.Roughness = maxf(dup.Roughness, min_rough);
                            dup.Metallic = minf(dup.Metallic, 0.15f);
                            dup.MetallicSpecular = minf(dup.MetallicSpecular, max_spec);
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

    public void _spawn_vault_crystal_cluster(Node3D parent, Vector3 base_pos, int count, int seed_val)
    {
        Node3D grp = new Node3D();
        grp.Position = base_pos;
        parent.AddChild(grp);
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(seed_val);
        for (int i = 0; i < count; i++)
        {
            CylinderMesh cy = new CylinderMesh();
            cy.TopRadius = rng.RandfRange(0.015f, 0.04f);
            cy.BottomRadius = rng.RandfRange(0.14f, 0.25f);
            cy.Height = rng.RandfRange(0.75f, 1.65f);
            cy.RadialSegments = 6;
            MeshInstance3D mi = new MeshInstance3D();
            mi.Mesh = cy;
            mi.MaterialOverride = _vault_crystal_mat;
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            float yaw = (((float)(i) * ((TAU / maxf(1.0f, (float)(count))))) + rng.RandfRange(-0.35f, 0.35f));
            float tilt = rng.RandfRange(0.18f, 0.54f);
            mi.Rotation = new Vector3((cos(yaw) * tilt), yaw, (sin(yaw) * tilt));
            mi.Position = new Vector3((sin(yaw) * 0.16f), (cy.Height * 0.42f), (cos(yaw) * 0.16f));
            grp.AddChild(mi);
        }
    }

    public void _vault_solid_column(Node3D parent, Vector3 base_pos, float height, float rad, float yaw)
    {
        CylinderMesh shaft = new CylinderMesh();
        shaft.TopRadius = (rad * 0.46f);
        shaft.BottomRadius = (rad * 0.54f);
        shaft.Height = (height + 0.8f);
        shaft.RadialSegments = 8;
        MeshInstance3D shaft_mi = new MeshInstance3D();
        shaft_mi.Mesh = shaft;
        shaft_mi.MaterialOverride = _vault_trim_mat;
        shaft_mi.Position = (base_pos + new Vector3(0.0f, (height * 0.5f), 0.0f));
        shaft_mi.Rotation = shaft_mi.Rotation with { Y = yaw };
        parent.AddChild(shaft_mi);
        float step_h = (1.85f * rad);
        float h_cur = (0.25f * rad);
        while ((h_cur < (height - (1.1f * rad))))
        {
            Node3D drum = _place_piece(parent, "column.gltf.glb", (base_pos + new Vector3(0.0f, h_cur, 0.0f)), yaw, new Vector3((1.22f * rad), (1.45f * rad), (1.22f * rad)));
            if ((drum != null))
            {
                _apply_mat_recursive(drum, _vault_trim_mat);
            }
            h_cur += step_h;
        }
        CavePropFX.spawn_fractured_boulder(parent, (base_pos + new Vector3(0.0f, (0.55f * rad), 0.0f)), new Vector3((1.55f * rad), (1.25f * rad), (1.55f * rad)), _vault_rock_mat, (int)(absf((base_pos.X + base_pos.Z))), false);
        CavePropFX.spawn_fractured_boulder(parent, (base_pos + new Vector3(0.0f, (height - 0.15f), 0.0f)), new Vector3((1.75f * rad), (1.35f * rad), (1.75f * rad)), _vault_rock_mat, (int)(absf(((base_pos.X * 2.0f) + base_pos.Z))), false);
        _add_box_body(parent, (base_pos + new Vector3(0.0f, (height * 0.5f), 0.0f)), new Vector3((1.15f * rad), (height + 0.4f), (1.15f * rad)), LAYER_OBSTACLES);
    }

    public void _vault_timber_bent(Node3D parent, Vector3 center, float half_span, float height, float yaw, int seed_val)
    {
        Vector3 lat = new Vector3(-sin(yaw), 0.0f, -cos(yaw));
        float post_h = (height + 0.6f);
        foreach (Variant _it7 in new GArray { -1.0f, 1.0f })
        {
            float side_s = VFloat(_it7);
            float side_o = (side_s * half_span);
            Vector3 post_pos = ((center + (lat * side_o)) + new Vector3(0.0f, (height * 0.48f), 0.0f));
            CavePropFX.spawn_bark_fallen_log(parent, post_pos, yaw, (PI * 0.5f), post_h, 0.28f, (seed_val + (int)((side_s * 7.0f))), _warren_bark_mat, true);
            Vector3 brace_pos = ((center + (lat * ((side_o * 0.66f)))) + new Vector3(0.0f, (height - 1.15f), 0.0f));
            CavePropFX.spawn_bark_fallen_log(parent, brace_pos, (yaw + (PI * 0.5f)), (-side_s * 0.72f), 2.75f, 0.18f, ((seed_val + 20) + (int)((side_s * 5.0f))), _warren_bark_mat, false);
        }
        CavePropFX.spawn_bark_fallen_log(parent, (center + new Vector3(0.0f, (height - 0.18f), 0.0f)), (yaw + (PI * 0.5f)), 0.0f, (half_span * 2.35f), 0.31f, (seed_val + 50), _warren_bark_mat, false);
    }

    public void _vault_stone_arch_rib(Node3D parent, Vector3 left_pt, Vector3 right_pt, float rise_h, float seg_r, bool hang_brazier = true)
    {
        Vector3 span_v = (right_pt - left_pt);
        float yaw = atan2(-span_v.Z, span_v.X);
        int steps = 5;
        for (int i = 0; i < steps; i++)
        {
            float t0 = ((float)(i) / (float)(steps));
            float t1 = ((float)((i + 1)) / (float)(steps));
            Vector3 p0 = (left_pt.Lerp(right_pt, t0) + new Vector3(0.0f, (sin((t0 * PI)) * rise_h), 0.0f));
            Vector3 p1 = (left_pt.Lerp(right_pt, t1) + new Vector3(0.0f, (sin((t1 * PI)) * rise_h), 0.0f));
            Vector3 seg_d = (p1 - p0);
            CylinderMesh cy = new CylinderMesh();
            cy.TopRadius = seg_r;
            cy.BottomRadius = (seg_r * 1.06f);
            cy.Height = (seg_d.Length() + 0.35f);
            cy.RadialSegments = 8;
            MeshInstance3D mi = new MeshInstance3D();
            mi.Mesh = cy;
            mi.MaterialOverride = _vault_trim_mat;
            mi.Position = (((p0 + p1)) * 0.5f);
            mi.Rotation = new Vector3(0.0f, yaw, (atan2(seg_d.Y, new Vector2(seg_d.X, seg_d.Z).Length()) - (PI * 0.5f)));
            parent.AddChild(mi);
        }
        if (hang_brazier)
        {
            Vector3 apex = ((((left_pt + right_pt)) * 0.5f) + new Vector3(0.0f, rise_h, 0.0f));
            float chain_len = 2.45f;
            CylinderMesh ch = new CylinderMesh();
            ch.TopRadius = 0.05f;
            ch.BottomRadius = 0.05f;
            ch.Height = chain_len;
            ch.RadialSegments = 6;
            MeshInstance3D ch_mi = new MeshInstance3D();
            ch_mi.Mesh = ch;
            ch_mi.MaterialOverride = _vault_iron_mat;
            ch_mi.Position = (apex - new Vector3(0.0f, (chain_len * 0.5f), 0.0f));
            parent.AddChild(ch_mi);
            CylinderMesh bowl = new CylinderMesh();
            bowl.TopRadius = 0.52f;
            bowl.BottomRadius = 0.24f;
            bowl.Height = 0.32f;
            bowl.RadialSegments = 8;
            MeshInstance3D b_mi = new MeshInstance3D();
            b_mi.Mesh = bowl;
            b_mi.MaterialOverride = _vault_iron_mat;
            b_mi.Position = (apex - new Vector3(0.0f, (chain_len + 0.12f), 0.0f));
            parent.AddChild(b_mi);
            _fire_seed_counter += 1;
            CavePropFX.attach_torch_fire(parent, (apex - new Vector3(0.0f, (chain_len - 0.02f), 0.0f)), _fire_seed_counter, 0.52f);
            _add_flicker_light(parent, (apex - new Vector3(0.0f, (chain_len + 0.4f), 0.0f)), new Color(1.0f, 0.64f, 0.28f), 1.9f, 17.0f);
        }
    }

    public void _strip_piece_colliders(Node node)
    {
        if ((node == null))
        {
            return;
        }
        List<Node> stack = new List<Node> { node };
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

    public Node3D _place_ruin_wall(Node3D parent, string piece, Vector3 pos, float yaw, Vector3 scl = default, Vector2 tilt_xz = default, Material mat = null, bool add_col = true, Vector3 col_size = default)
    {
        Node3D node = (piece.StartsWith("res://") ? _place_nature_scene(parent, piece, pos, yaw, 1.0f) : _place_piece(parent, piece, pos, yaw, scl));
        if ((node == null))
        {
            return null;
        }
        if (piece.StartsWith("res://"))
        {
            node.Scale = scl;
        }
        _strip_piece_colliders(node);
        if ((tilt_xz != Vector2.Zero))
        {
            node.Rotation = node.Rotation with { X = tilt_xz.X };
            node.Rotation = node.Rotation with { Z = tilt_xz.Y };
        }
        if ((mat != null))
        {
            _apply_mat_recursive(node, mat);
        }
        if (add_col)
        {
            StaticBody3D sb = _add_box_body(parent, (pos + new Vector3(0.0f, (col_size.Y * 0.5f), 0.0f)), col_size, LAYER_OBSTACLES, 0.0f, yaw);
            if ((tilt_xz != Vector2.Zero))
            {
                sb.Rotation = new Vector3(tilt_xz.X, yaw, tilt_xz.Y);
            }
        }
        return node;
    }

    public void _build_rat_warren(Node rat_region = null) => BuildRatWarren(rat_region, null).GetAwaiter().GetResult();

    private async Task BuildRatWarren(Node rat_region, DesktopWorldBoot boot)
    {
        if (((rat_region != null) && rat_region.HasMethod("clear_editor_preview")))
        {
            rat_region.Call("clear_editor_preview");
        }
        Node3D warren_root = new Node3D();
        warren_root.Name = "UndergroundRatWarren";
        warren_root.Position = new Vector3(WorldLandmarks.RAT_WARREN_OFFSET.X, 0.0f, WorldLandmarks.RAT_WARREN_OFFSET.Y);
        if (((rat_region != null) && is_instance_valid(rat_region)))
        {
            rat_region.AddChild(warren_root);
        }
        else
        {
            AddChild(warren_root);
        }
        float mx = WorldLandmarks.RAT_WARREN_BAKED.X;
        float my = WorldLandmarks.RAT_FORECOURT_Y;
        float vy = WorldLandmarks.RAT_VAULT_Y;
        float sy = WorldLandmarks.RAT_SANCTUM_Y;
        float basin_y = 13.05f;
        float sample_rw_h(float bx, float bz)
        {
            // The warren is authored in a translated XZ frame. Converting its
            // Vector2 offset to a Variant Vector3 silently returned zero, so
            // walls, paving and plants sampled an unrelated patch of ground.
            Vector2 offset = WorldLandmarks.RAT_WARREN_OFFSET;
            return _sample_h(bx + offset.X, bz + offset.Y);
        }
        CavePropFX.mount_baked_cavern(warren_root, (ASSET_DIR + "rat_warren"), _warren_shader_mat, true);
        // The vault ramp meets the flat landing at baked z=278, not 276.
        // Extending the apron over the descent left a 68 cm vertical riser
        // directly across the exit. Keep the forecourt edge at z=288.
        _add_box_body(warren_root, new Vector3(mx, my - .52f, 283f), new Vector3(14f, 1f, 10f), LAYER_TERRAIN);
        List<Vector2> pave_pts = new List<Vector2>();
        foreach (Variant _it8 in new GArray { 376.0f, 372.0f, 368.0f, 364.0f, 360.0f, 356.0f, 352.0f, 348.0f, 344.0f, 340.0f, 336.0f, 332.0f, 328.0f, 324.0f, 320.0f, 316.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float gz_c = VFloat(_it8);
            List<float> row_offsets = new List<float> { -3.85f, 0.0f, 3.85f };
            if ((gz_c > 362.0f))
            {
                row_offsets = new List<float> { -2.10f, 2.10f };
            }
            foreach (float gx_c in row_offsets)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                pave_pts.Add(new Vector2((mx + gx_c), gz_c));
            }
        }
        foreach (Variant _it9 in new GArray { 312.0f, 308.0f, 304.0f, 300.0f, 296.0f, 292.0f, 288.0f, 284.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float tz_p = VFloat(_it9);
            foreach (Variant _it10 in new GArray { -11.55f, -7.70f, -3.85f, 0.0f, 3.85f, 7.70f, 11.55f })
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                float gx_p = VFloat(_it10);
                float wx_p = (mx + gx_p);
                if (((((wx_p > (mx - 11.2f)) && (wx_p < (mx - 4.8f))) && (tz_p >= 283.5f)) && (tz_p <= 294.5f)))
                {
                    continue;
                }
                if (((absf(gx_p) > 10.5f) && (((tz_p < 289.0f) || (tz_p > 310.0f)))))
                {
                    continue;
                }
                pave_pts.Add(new Vector2(wx_p, tz_p));
            }
        }
        foreach (Variant _it11 in new GArray { 316.0f, 312.0f, 308.0f, 304.0f, 300.0f, 296.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float tz_w = VFloat(_it11);
            pave_pts.Add(new Vector2((mx - 34.65f), tz_w));
            pave_pts.Add(new Vector2((mx - 30.80f), tz_w));
            pave_pts.Add(new Vector2((mx - 26.95f), tz_w));
            pave_pts.Add(new Vector2((mx - 23.10f), tz_w));
            pave_pts.Add(new Vector2((mx - 19.25f), tz_w));
            pave_pts.Add(new Vector2((mx - 15.40f), tz_w));
            pave_pts.Add(new Vector2((mx + 15.40f), tz_w));
            pave_pts.Add(new Vector2((mx + 19.25f), tz_w));
            pave_pts.Add(new Vector2((mx + 23.10f), tz_w));
            pave_pts.Add(new Vector2((mx + 26.95f), tz_w));
            pave_pts.Add(new Vector2((mx + 30.80f), tz_w));
        }
        pave_pts.Add(new Vector2(mx, 280.4f));
        var apron = (ShaderMaterial)_vault_floor_mat.Duplicate();
        apron.SetShaderParameter("moss_strength",.36f);
        apron.SetShaderParameter("moss_tint",new Color(.24f,.33f,.16f));
        apron.SetShaderParameter("stone_mid",new Color(.31f,.34f,.31f));
        for (int pi = 0; pi < pave_pts.Count; pi++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 pt = pave_pts[pi];
            // Match the 4 m source slabs to the actual paving pitch. The last
            // threshold piece ends at z=282, flush with the first plaza row,
            // and stays on the landing rather than overhanging the ramp.
            float width = pt.Y > 362f ? 4.2f : 3.85f;
            float depth = pt.Y < 282f ? 3.2f : 4f;
            // Trim just the inner edges bordering the 6.4 m spillway. Keep
            // their opposite edges on the same grid as the neighboring slabs.
            if (pt.Y >= 284f && pt.Y <= 292f)
            {
                float sluiceCenter = mx - 7.9f;
                float left = pt.X - width * .5f;
                float right = pt.X + width * .5f;
                if (pt.X < sluiceCenter)
                    right = minf(right, sluiceCenter - 3.2f);
                else
                    left = maxf(left, sluiceCenter + 3.2f);
                if (right <= left) continue;
                width = right - left;
                pt.X = (left + right) * .5f;
            }
            bool is_outer = absf(pt.X - mx) > 10f || pt.Y > 325f || pt.Y < 285f;
            int sel = ((((pi * 7) + (int)(absf((pt.X + pt.Y))))) % 10);
            string tile_rel = "floor_tile_large.gltf.glb";
            float py = sample_rw_h(pt.X, pt.Y);
            if (absf(pt.X - mx) > 3f && is_outer && sel < 4)
            {
                tile_rel = "floor_dirt_large_rocky.gltf.glb";
                py += .03f; // Dirt edges sit at +.02; flagstone edges at +.05.
            }
            else if (absf(pt.X - mx) > 3f && (sel == 5 || sel == 8))
            {
                tile_rel = "floor_tile_large_rocks.gltf.glb";
            }
            // Keep the world footprint fixed even when artwork turns 90 degrees.
            int quarterTurns = pi * 3 % 4;
            float rot_y = quarterTurns * (PI * .5f);
            Vector3 scl_v = (quarterTurns & 1) == 0
                ? new Vector3(width / 4f, 1f, depth / 4f)
                : new Vector3(depth / 4f, 1f, width / 4f);
            _place_ruin_wall(warren_root, tile_rel, new Vector3(pt.X, py, pt.Y), rot_y, scl_v, Vector2.Zero, apron, false);
        }
        foreach (Variant _it12 in new GArray { -1.0f, 1.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float gp_s = VFloat(_it12);
            float gx_p = (mx + (gp_s * 6.2f));
            float gy_p = ((float)(sample_rw_h(gx_p, 320.5f)) - 0.12f);
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3(gx_p, gy_p, 320.5f), (gp_s * 0.12f), new Vector3(1.75f, 1.75f, 1.75f), new Vector2((0.03f * gp_s), (-0.04f * gp_s)), _vault_trim_mat, true, new Vector3(1.7f, 5.5f, 1.7f));
            _vault_torch(warren_root, new Vector3((mx + (gp_s * 5.2f)), (my + 3.05f), 320.5f), ((-gp_s * PI) * 0.5f), 2.1f, 16.0f);
        }
        _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3((mx - 9.4f), ((float)(sample_rw_h((mx - 9.4f), 320.5f)) - 0.25f), 320.5f), 0.08f, new Vector3(1.45f, 0.80f, 1.45f), Vector2.Zero, _vault_trim_mat, false);
        _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3((mx + 9.6f), ((float)(sample_rw_h((mx + 9.6f), 319.8f)) - 0.25f), 319.8f), -0.10f, new Vector3(1.45f, 0.80f, 1.45f), Vector2.Zero, _vault_trim_mat, false);
        foreach (Variant _it13 in new GArray { new GArray { "wall_archedwindow_open.gltf.glb", (mx - 9.8f), 320.5f, 0.08f, new Vector3(1.40f, 1.42f, 1.40f), new Vector2(0.02f, -0.04f), new Vector3(5.4f, 5.2f, 1.3f) }, new GArray { "wall_broken.gltf.glb", (mx - 14.6f), 318.8f, 0.42f, new Vector3(1.36f, 1.25f, 1.36f), new Vector2(0.04f, -0.06f), new Vector3(5.4f, 4.6f, 1.3f) }, new GArray { "wall_broken.gltf.glb", (mx - 17.2f), 324.2f, ((PI * 0.5f) + 0.14f), new Vector3(1.35f, 1.10f, 1.35f), Vector2.Zero, new Vector3(5.4f, 4.1f, 1.3f) }, new GArray { "wall_archedwindow_open.gltf.glb", (mx + 9.8f), 319.8f, -0.10f, new Vector3(1.40f, 1.44f, 1.40f), new Vector2(-0.02f, 0.04f), new Vector3(5.4f, 5.2f, 1.3f) }, new GArray { "wall_cracked.gltf.glb", (mx + 14.8f), 317.8f, -0.38f, new Vector3(1.36f, 1.28f, 1.36f), new Vector2(-0.04f, 0.05f), new Vector3(5.4f, 4.8f, 1.3f) }, new GArray { "wall_broken.gltf.glb", (mx + 17.4f), 323.5f, ((PI * 0.5f) - 0.16f), new Vector3(1.35f, 1.08f, 1.35f), Vector2.Zero, new Vector3(5.4f, 4.1f, 1.3f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray gwall = VArr(_it13);
            float gwx = VFloat(gwall[1]);
            float gwz = VFloat(gwall[2]);
            float gwy = ((float)(sample_rw_h(gwx, gwz)) - 0.22f);
            _place_ruin_wall(warren_root, str(gwall[0]), new Vector3(gwx, gwy, gwz), VFloat(gwall[3]), VVec3(gwall[4]), VVec2(gwall[5]), _vault_wall_mat, true, VVec3(gwall[6]));
        }
        float tc_y = ((float)(sample_rw_h((mx - 8.4f), 324.2f)) + 0.55f);
        _place_ruin_wall(warren_root, "column.gltf.glb", new Vector3((mx - 8.4f), tc_y, 324.2f), 0.55f, (Vector3.One * 1.75f), new Vector2(0.12f, 1.44f), _vault_trim_mat, true, new Vector3(3.2f, 1.4f, 1.4f));
        float wag_y = ((float)(sample_rw_h((mx + 10.4f), 315.2f)) - 0.06f);
        Node3D wag = _place_ruin_wall(warren_root, "res://assets/village/Prop_Wagon.gltf", new Vector3((mx + 10.4f), wag_y, 315.2f), -0.52f, (Vector3.One * 1.55f), new Vector2(0.05f, -0.08f), null, true, new Vector3(3.7f, 2.6f, 2.7f));
        _harmonize_prop_mats(wag, new Color(0.44f, 0.40f, 0.36f), 0.94f, 0.04f);
        foreach (Variant _it14 in new GArray { new GArray { "wall_corner.gltf.glb", (mx - 18.8f), 312.0f, 0.12f, new Vector3(1.36f, 1.28f, 1.36f), Vector2.Zero }, new GArray { "wall_archedwindow_gated.gltf.glb", (mx - 22.8f), 307.2f, ((PI * 0.5f) + 0.06f), new Vector3(1.36f, 1.36f, 1.36f), Vector2.Zero }, new GArray { "wall_broken.gltf.glb", (mx - 23.2f), 301.5f, ((PI * 0.5f) - 0.08f), new Vector3(1.36f, 1.20f, 1.36f), new Vector2(0.03f, -0.04f) }, new GArray { "wall_cracked.gltf.glb", (mx - 22.4f), 295.5f, ((PI * 0.5f) + 0.22f), new Vector3(1.36f, 1.26f, 1.36f), new Vector2(0.05f, 0.06f) }, new GArray { "wall_broken.gltf.glb", (mx - 18.2f), 291.5f, -0.18f, new Vector3(1.36f, 1.12f, 1.36f), new Vector2(-0.04f, 0.03f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray cw = VArr(_it14);
            float cwx = VFloat(cw[1]);
            float cwz = VFloat(cw[2]);
            float cwy = ((float)(sample_rw_h(cwx, cwz)) - 0.22f);
            _place_ruin_wall(warren_root, str(cw[0]), new Vector3(cwx, cwy, cwz), VFloat(cw[3]), VVec3(cw[4]), VVec2(cw[5]), _vault_wall_mat, true, new Vector3(5.4f, 4.9f, 1.3f));
        }
        foreach (Variant _it15 in new GArray { new GArray { "pillar.gltf.glb", (mx - 14.8f), 308.5f, 0.2f, 1.75f }, new GArray { "column.gltf.glb", (mx - 15.2f), 302.0f, 0.8f, 1.15f }, new GArray { "pillar_decorated.gltf.glb", (mx - 14.6f), 295.8f, -0.35f, 1.90f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray cp = VArr(_it15);
            float cpx = VFloat(cp[1]);
            float cpz = VFloat(cp[2]);
            float cpy = ((float)(sample_rw_h(cpx, cpz)) - 0.10f);
            _place_ruin_wall(warren_root, str(cp[0]), new Vector3(cpx, cpy, cpz), VFloat(cp[3]), (Vector3.One * VFloat(cp[4])), Vector2.Zero, _vault_trim_mat, true, new Vector3(1.5f, 4.4f, 1.5f));
        }
        _vault_torch(warren_root, new Vector3((mx - 13.9f), (my + 2.95f), 295.8f), (PI * 0.5f), 2.0f, 15.0f);
        _place_ruin_wall(warren_root, "wall_arched.gltf.glb", new Vector3((mx - 7.9f), (my - 0.15f), 281.6f), 0.20f, new Vector3(1.08f, 1.08f, 1.08f), Vector2.Zero, _vault_wall_mat, true, new Vector3(4.2f, 3.8f, 1.0f));
        _vault_box_solid(warren_root, new Vector3((mx - 10.2f), (my + 1.4f), 282.4f), new Vector3(1.2f, 3.1f, 1.6f), _vault_trim_mat, LAYER_OBSTACLES, new Vector3(0.0f, 12.0f, 0.0f));
        _vault_box_solid(warren_root, new Vector3((mx - 5.5f), (my + 1.35f), 282.0f), new Vector3(1.1f, 2.9f, 1.5f), _vault_trim_mat, LAYER_OBSTACLES, new Vector3(0.0f, -8.0f, 0.0f));
        foreach (Variant _it16 in new GArray { new GArray { new Vector3((mx - 10.6f), (my - 0.08f), 286.5f), new Vector3(1.5f, 0.85f, 2.4f), 196 }, new GArray { new Vector3((mx - 10.2f), (my - 0.08f), 291.8f), new Vector3(1.6f, 0.90f, 2.5f), 197 }, new GArray { new Vector3((mx - 7.8f), (my - 0.12f), 294.4f), new Vector3(2.8f, 0.82f, 1.4f), 198 }, new GArray { new Vector3((mx - 5.2f), (my - 0.08f), 287.2f), new Vector3(1.3f, 0.78f, 2.2f), 199 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray rock_cleft = VArr(_it16);
            CavePropFX.spawn_fractured_boulder(warren_root, VVec3(rock_cleft[0]), VVec3(rock_cleft[1]), _vault_rock_mat, VInt(rock_cleft[2]), true);
        }
        // The existing lagoon sheet fills the graded cistern. A duplicate plane
        // here used to give coplanar water a second, abrupt rectangular edge.
        var ext_wf = new MeshInstance3D
        {
            Name = "RatExtRunoffWaterfall",
            Mesh = CozyBiomesBuilder.FallMesh((t, side) => new Vector3(
                // A +Z outflow has -X as its across-vector; keep the core
                // and veil facing the sky in the same order as the springs.
                mx - 7.9f - side * (.92f + .10f * t),
                Mathf.Lerp(my + 3.65f, WorldLandmarks.RAT_SWAMP_WATER_Y - .20f, t),
                281.85f + 1.95f * t)),
            MaterialOverride = _vault_waterfall_mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        warren_root.AddChild(ext_wf);
        CavePropFX.spawn_bark_fallen_log(warren_root, new Vector3((mx - 7.8f), (my + 0.35f), 288.2f), 0.12f, 0.0f, 7.1f, 0.32f, 71, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(warren_root, new Vector3((mx - 7.8f), (my + 0.35f), 289.0f), 0.05f, 0.0f, 7.1f, 0.32f, 72, _warren_bark_mat, true);
        _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3((mx + 15.5f), ((float)(sample_rw_h((mx + 15.5f), 301.0f)) - 0.35f), 301.0f), 0.18f, new Vector3(1.3f, 0.65f, 1.3f), Vector2.Zero, _vault_trim_mat, false);
        _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3((mx + 20.5f), ((float)(sample_rw_h((mx + 20.5f), 296.0f)) - 0.35f), 296.0f), -0.25f, new Vector3(1.3f, 0.65f, 1.3f), Vector2.Zero, _vault_trim_mat, false);
        foreach (Variant _it17 in new GArray { new GArray { "wall_archedwindow_open.gltf.glb", (mx + 17.0f), 311.5f, -0.15f, new Vector3(1.40f, 1.48f, 1.40f), Vector2.Zero }, new GArray { "wall_corner.gltf.glb", (mx + 22.0f), 308.0f, -0.65f, new Vector3(1.40f, 1.45f, 1.40f), Vector2.Zero }, new GArray { "wall_archedwindow_gated.gltf.glb", (mx + 23.8f), 302.5f, ((-PI * 0.5f) + 0.12f), new Vector3(1.40f, 1.50f, 1.40f), new Vector2(-0.03f, 0.04f) }, new GArray { "wall_broken.gltf.glb", (mx + 23.4f), 296.5f, ((-PI * 0.5f) - 0.14f), new Vector3(1.36f, 1.24f, 1.36f), new Vector2(-0.06f, -0.05f) }, new GArray { "wall_cracked.gltf.glb", (mx + 19.2f), 291.2f, -2.45f, new Vector3(1.36f, 1.36f, 1.36f), Vector2.Zero }, new GArray { "wall_broken.gltf.glb", (mx + 14.2f), 289.0f, 0.22f, new Vector3(1.36f, 1.12f, 1.36f), new Vector2(0.04f, -0.05f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray ew = VArr(_it17);
            float ewx = VFloat(ew[1]);
            float ewz = VFloat(ew[2]);
            float ewy = ((float)(sample_rw_h(ewx, ewz)) - 0.22f);
            _place_ruin_wall(warren_root, str(ew[0]), new Vector3(ewx, ewy, ewz), VFloat(ew[3]), VVec3(ew[4]), VVec2(ew[5]), _vault_wall_mat, true, new Vector3(5.4f, 5.1f, 1.3f));
        }
        foreach (Variant _it18 in new GArray { new GArray { "pillar_decorated.gltf.glb", (mx + 13.8f), 305.5f, -0.25f, 1.90f }, new GArray { "column.gltf.glb", (mx + 19.6f), 303.2f, 0.45f, 2.15f }, new GArray { "column.gltf.glb", (mx + 14.5f), 295.0f, 1.10f, 1.05f }, new GArray { "pillar.gltf.glb", (mx + 20.0f), 294.5f, -0.60f, 1.65f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray ep_p = VArr(_it18);
            float epx = VFloat(ep_p[1]);
            float epz = VFloat(ep_p[2]);
            float epy = ((float)(sample_rw_h(epx, epz)) - 0.10f);
            _place_ruin_wall(warren_root, str(ep_p[0]), new Vector3(epx, epy, epz), VFloat(ep_p[3]), (Vector3.One * VFloat(ep_p[4])), Vector2.Zero, _vault_trim_mat, true, new Vector3(1.5f, 4.6f, 1.5f));
        }
        _vault_torch(warren_root, new Vector3((mx + 13.0f), (my + 3.00f), 305.5f), (-PI * 0.5f), 2.1f, 16.5f);
        CavePropFX.spawn_bark_fallen_log(warren_root, new Vector3((mx + 16.5f), (my + 1.55f), 304.2f), 0.35f, 0.58f, 5.8f, 0.26f, 211, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(warren_root, new Vector3((mx + 17.8f), (my + 1.65f), 297.2f), -0.42f, 0.65f, 6.2f, 0.24f, 212, _warren_bark_mat, true);
        Node3D wt_banner = _place_piece(warren_root, "banner_patternA_red.gltf.glb", new Vector3((mx + 16.5f), (my + 1.65f), 310.7f), (PI - 0.15f), (Vector3.One * 1.65f));
        _harmonize_prop_mats(wt_banner, new Color(0.45f, 0.40f, 0.36f), 0.94f, 0.04f);
        foreach (Variant _it19 in new GArray { -1.0f, 1.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float bp_s = VFloat(_it19);
            _vault_box_solid(warren_root, new Vector3((mx + (bp_s * 6.05f)), (my + 2.35f), 279.6f), new Vector3(2.2f, 5.4f, 2.8f), _vault_wall_mat, LAYER_OBSTACLES, new Vector3(0.0f, (bp_s * 6.0f), 0.0f));
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3((mx + (bp_s * 5.70f)), (my - 0.10f), 280.4f), (bp_s * 0.18f), (Vector3.One * 1.95f), new Vector2(0.07f, (bp_s * 0.14f)), _vault_trim_mat, true, new Vector3(1.7f, 5.5f, 1.7f));
            _place_ruin_wall(warren_root, "wall_broken.gltf.glb", new Vector3((mx + (bp_s * 9.4f)), (my - 0.15f), 280.5f), (bp_s * -0.26f), new Vector3(1.40f, 1.32f, 1.40f), new Vector2(0.03f, (bp_s * -0.05f)), _vault_wall_mat, true, new Vector3(5.4f, 4.9f, 1.3f));
            _vault_torch(warren_root, new Vector3((mx + (bp_s * 4.65f)), (my + 3.10f), 280.6f), ((-bp_s * PI) * 0.5f), 2.3f, 17.5f);
        }
        _vault_box_mesh(warren_root, new Vector3(mx, (my + 6.05f), 278.2f), new Vector3(12.6f, 1.65f, 2.8f), _vault_trim_mat, new Vector3(4.0f, 2.0f, -3.5f));
        CavePropFX.spawn_bark_fallen_log(warren_root, new Vector3(mx, (my + 5.45f), 279.2f), 0.04f, 0.0f, 6.8f, 0.34f, 181, _warren_bark_mat, false);
        foreach (Variant _it20 in new GArray { new GArray { "wall_broken.gltf.glb", (mx - 12.6f), 271.5f, 0.15f, new Vector3(1.40f, 1.38f, 1.40f) }, new GArray { "wall_archedwindow_open.gltf.glb", (mx - 5.8f), 267.5f, 0.08f, new Vector3(1.42f, 1.46f, 1.42f) }, new GArray { "wall_cracked.gltf.glb", (mx + 4.8f), 267.0f, -0.12f, new Vector3(1.42f, 1.42f, 1.42f) }, new GArray { "wall_broken.gltf.glb", (mx + 13.0f), 270.8f, -0.22f, new Vector3(1.40f, 1.38f, 1.40f) }, new GArray { "wall_corner.gltf.glb", (mx - 18.2f), 265.0f, 0.55f, new Vector3(1.40f, 1.34f, 1.40f) }, new GArray { "wall_corner.gltf.glb", (mx + 18.8f), 264.5f, -0.60f, new Vector3(1.40f, 1.34f, 1.40f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray crest_w = VArr(_it20);
            float crx = VFloat(crest_w[1]);
            float crz = VFloat(crest_w[2]);
            float cry = ((float)(sample_rw_h(crx, crz)) - 0.45f);
            _place_ruin_wall(warren_root, str(crest_w[0]), new Vector3(crx, cry, crz), VFloat(crest_w[3]), VVec3(crest_w[4]), new Vector2(0.04f, 0.03f), _vault_wall_mat, true, new Vector3(5.4f, 5.1f, 1.3f));
        }
        foreach (Variant _it21 in new GArray { new GArray { (mx - 8.8f), 265.0f, 2.15f, new Vector2(0.05f, -0.07f) }, new GArray { (mx + 9.4f), 264.5f, 2.25f, new Vector2(-0.04f, 0.08f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray crest_p = VArr(_it21);
            float cpx = VFloat(crest_p[0]);
            float cpz = VFloat(crest_p[1]);
            float cpy = ((float)(sample_rw_h(cpx, cpz)) - 0.45f);
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3(cpx, cpy, cpz), (cpx * 0.2f), (Vector3.One * VFloat(crest_p[2])), VVec2(crest_p[3]), _vault_trim_mat, true, new Vector3(1.8f, 5.8f, 1.8f));
        }
        List<GArray> ext_cliffs = new List<GArray> { new GArray { new Vector3((mx - 10.6f), (my + 3.4f), 278.4f), new Vector3(4.2f, 4.1f, 3.8f), 102 }, new GArray { new Vector3((mx - 15.6f), (my + 2.6f), 279.8f), new Vector3(4.5f, 3.4f, 3.8f), 103 }, new GArray { new Vector3((mx + 11.0f), (my + 3.8f), 278.2f), new Vector3(4.3f, 4.6f, 3.8f), 105 }, new GArray { new Vector3((mx + 15.8f), (my + 2.8f), 281.0f), new Vector3(4.2f, 3.6f, 3.8f), 106 }, new GArray { new Vector3(mx, (my + 7.2f), 276.4f), new Vector3(5.2f, 2.8f, 3.8f), 107 }, new GArray { new Vector3((mx - 5.2f), (my + 6.4f), 276.6f), new Vector3(4.2f, 3.0f, 3.6f), 108 }, new GArray { new Vector3((mx + 5.4f), (my + 6.6f), 276.6f), new Vector3(4.3f, 3.1f, 3.6f), 109 }, new GArray { new Vector3((mx - 23.0f), (my + 2.2f), 284.0f), new Vector3(3.8f, 2.8f, 3.6f), 110 }, new GArray { new Vector3((mx + 23.4f), (my + 2.2f), 285.5f), new Vector3(4.0f, 2.8f, 3.8f), 111 } };
        foreach (GArray cl in ext_cliffs)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            CavePropFX.spawn_fractured_boulder(warren_root, VVec3(cl[0]), VVec3(cl[1]), _vault_rock_mat, VInt(cl[2]), true);
        }
        foreach (Variant _it22 in new GArray { new GArray { (mx - 11.2f), 291.2f, "rubble_large.gltf.glb", _vault_rock_mat, -0.8f, new Vector3(1.35f, 1.0f, 1.35f) }, new GArray { (mx + 6.4f), 284.4f, "rubble_large.gltf.glb", _vault_rock_mat, -0.5f, new Vector3(1.35f, 1.05f, 1.35f) }, new GArray { (mx - 7.0f), 319.6f, "rubble_half.gltf.glb", _vault_trim_mat, 0.4f, new Vector3(1.35f, 1.1f, 1.35f) }, new GArray { (mx + 11.2f), 317.4f, "rubble_half.gltf.glb", _vault_trim_mat, -0.6f, new Vector3(1.35f, 1.1f, 1.35f) }, new GArray { (mx - 18.4f), 300.5f, "rubble_large.gltf.glb", _vault_trim_mat, 1.1f, new Vector3(1.25f, 0.9f, 1.25f) }, new GArray { (mx + 18.2f), 298.4f, "rubble_large.gltf.glb", _vault_trim_mat, -0.9f, new Vector3(1.25f, 0.9f, 1.25f) }, new GArray { (mx + 10.6f), 267.8f, "rubble_large.gltf.glb", _vault_rock_mat, 0.35f, new Vector3(1.5f, 1.1f, 1.5f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray rub_ruin = VArr(_it22);
            float rx_p = VFloat(rub_ruin[0]);
            float rz_p = VFloat(rub_ruin[1]);
            Node3D rp_node = _place_piece(warren_root, str(rub_ruin[2]), new Vector3(rx_p, ((float)(sample_rw_h(rx_p, rz_p)) - 0.25f), rz_p), VFloat(rub_ruin[4]), VVec3(rub_ruin[5]));
            if ((rp_node != null))
            {
                _strip_piece_colliders(rp_node);
                _apply_mat_recursive(rp_node, VObj<Material>(rub_ruin[3]));
            }
        }
        foreach (Variant _it23 in new GArray { new GArray { new Vector3((mx + 7.2f), (float)(sample_rw_h((mx + 7.2f), 314.6f)), 314.6f), "barrel_small_stack.gltf.glb", -0.45f, 1.58f }, new GArray { new Vector3((mx - 19.2f), (float)(sample_rw_h((mx - 19.2f), 303.8f)), 303.8f), "crates_stacked.gltf.glb", 0.35f, 1.60f }, new GArray { new Vector3((mx - 17.6f), (float)(sample_rw_h((mx - 17.6f), 306.4f)), 306.4f), "keg_decorated.gltf.glb", -0.65f, 1.60f }, new GArray { new Vector3((mx + 16.2f), (float)(sample_rw_h((mx + 16.2f), 307.2f)), 307.2f), "barrel_large_decorated.gltf.glb", -0.75f, 1.62f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray eb_spec = VArr(_it23);
            Vector3 ep = VVec3(eb_spec[0]);
            Node3D en = _place_piece(warren_root, str(eb_spec[1]), ep, VFloat(eb_spec[2]), (Vector3.One * VFloat(eb_spec[3])));
            _harmonize_prop_mats(en, new Color(0.45f, 0.40f, 0.35f), 0.94f, 0.04f);
            _add_box_body(warren_root, (ep + new Vector3(0.0f, 1.25f, 0.0f)), new Vector3(2.4f, 2.5f, 2.4f), LAYER_OBSTACLES);
        }
        foreach (Variant _it24 in new GArray { new GArray { "Prop_Brick1.gltf", (mx - 6.8f), 317.8f, 0.4f }, new GArray { "Prop_Brick2.gltf", (mx + 7.4f), 317.2f, -0.7f }, new GArray { "Prop_Brick1.gltf", (mx - 16.5f), 298.8f, 1.2f }, new GArray { "Prop_Brick2.gltf", (mx + 17.2f), 301.4f, -0.5f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray brk = VArr(_it24);
            float bx_b = VFloat(brk[1]);
            float bz_b = VFloat(brk[2]);
            Node3D b_node = _place_nature_scene(warren_root, ("res://assets/village/" + str(brk[0])), new Vector3(bx_b, ((float)(sample_rw_h(bx_b, bz_b)) - 0.04f), bz_b), VFloat(brk[3]), 1.15f);
            if ((b_node != null))
            {
                _apply_mat_recursive(b_node, _vault_trim_mat);
            }
        }
        foreach (Variant _it25 in new GArray { new GArray { "Prop_Vine2.gltf", new Vector3((mx - 9.0f), (my + 2.8f), 319.9f), 0.08f }, new GArray { "Prop_Vine1.gltf", new Vector3((mx + 9.0f), (my + 2.8f), 319.2f), -0.10f }, new GArray { "Prop_Vine2.gltf", new Vector3((mx - 21.4f), (my + 2.7f), 306.8f), (PI * 0.5f) }, new GArray { "Prop_Vine1.gltf", new Vector3((mx + 22.6f), (my + 2.9f), 302.4f), (-PI * 0.5f) }, new GArray { "Prop_Vine2.gltf", new Vector3((mx - 5.2f), ((float)(sample_rw_h((mx - 5.2f), 268.0f)) + 2.6f), 268.0f), 0.08f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray vine_ruin = VArr(_it25);
            _place_nature_scene(warren_root, ("res://assets/village/" + str(vine_ruin[0])), VVec3(vine_ruin[1]), VFloat(vine_ruin[2]), 1.25f);
        }
        foreach (Variant eb_i in new GArray { new Vector2(-3.8f, 288.4f), new Vector2(3.8f, 291.2f), new Vector2(-17.8f, 301.2f), new Vector2(15.2f, 301.8f), new Vector2(-4.4f, 316.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 eb = VVec2(eb_i);
            _spawn_articulated_bone(warren_root, new Vector3((mx + eb.X), ((float)(sample_rw_h((mx + eb.X), eb.Y)) + 0.08f), eb.Y), (eb.X * 0.7f), 0.88f);
        }
        foreach (Variant _it26 in new GArray { new Vector2((mx - 24.5f), 312.0f), new Vector2((mx + 25.2f), 305.0f), new Vector2((mx - 21.0f), 286.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 sn_xz = VVec2(_it26);
            float sny = (float)(sample_rw_h(sn_xz.X, sn_xz.Y));
            _place_nature_scene(warren_root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3(sn_xz.X, (sny - 0.14f), sn_xz.Y), (sn_xz.X * 0.4f), 2.05f);
        }
        CavePropFX.spawn_vine_batch(warren_root, new List<GDict> { new GDict { { "pos", new Vector3((mx - 2.2f), (my + 4.9f), 279.8f) }, { "len", 2.4f }, { "width", 1.0f }, { "rot", 0.4f } }, new GDict { { "pos", new Vector3((mx + 2.2f), (my + 4.9f), 279.8f) }, { "len", 2.2f }, { "width", 1.0f }, { "rot", 1.8f } }, new GDict { { "pos", new Vector3(mx, (my + 5.1f), 280.0f) }, { "len", 1.5f }, { "width", 0.9f }, { "rot", 2.2f } }, new GDict { { "pos", new Vector3((mx - 7.8f), (my + 3.2f), 282.0f) }, { "len", 1.9f }, { "width", 0.95f }, { "rot", 2.6f } } });
        foreach (Variant _it27 in new GArray { new Vector3((mx - 10.6f), ((float)(sample_rw_h((mx - 10.6f), 323.5f)) + 0.04f), 323.5f), new Vector3((mx + 11.2f), ((float)(sample_rw_h((mx + 11.2f), 322.8f)) + 0.04f), 322.8f), new Vector3((mx - 20.5f), ((float)(sample_rw_h((mx - 20.5f), 315.5f)) + 0.04f), 315.5f), new Vector3((mx + 20.8f), ((float)(sample_rw_h((mx + 20.8f), 313.0f)) + 0.04f), 313.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 sh_pos = VVec3(_it27);
            _place_nature_scene(warren_root, "res://assets/nature/Plant_1.gltf", sh_pos, (sh_pos.X * 0.4f), 1.30f);
        }
        List<Transform3D> rim_ferns = new List<Transform3D>();
        foreach (Variant _it28 in new GArray { new GArray { new Vector3((mx - 5.2f), (float)(sample_rw_h((mx - 5.2f), 286.6f)), 286.6f), 1.35f }, new GArray { new Vector3((mx + 5.8f), (float)(sample_rw_h((mx + 5.8f), 286.6f)), 286.6f), 1.35f }, new GArray { new Vector3((mx - 15.0f), (float)(sample_rw_h((mx - 15.0f), 311.0f)), 311.0f), 1.40f }, new GArray { new Vector3((mx + 14.8f), (float)(sample_rw_h((mx + 14.8f), 310.4f)), 310.4f), 1.40f }, new GArray { new Vector3((mx - 2.6f), (my + 5.2f), 277.6f), 1.45f }, new GArray { new Vector3((mx + 2.6f), (my + 5.2f), 277.6f), 1.45f }, new GArray { new Vector3((mx - 11.6f), (float)(sample_rw_h((mx - 11.6f), 324.2f)), 324.2f), 1.40f }, new GArray { new Vector3((mx + 11.8f), (float)(sample_rw_h((mx + 11.8f), 323.8f)), 323.8f), 1.40f }, new GArray { new Vector3((mx - 24.5f), (float)(sample_rw_h((mx - 24.5f), 298.0f)), 298.0f), 1.55f }, new GArray { new Vector3((mx + 25.0f), (float)(sample_rw_h((mx + 25.0f), 299.5f)), 299.5f), 1.55f }, new GArray { new Vector3((mx - 19.5f), (float)(sample_rw_h((mx - 19.5f), 326.0f)), 326.0f), 1.50f }, new GArray { new Vector3((mx + 19.5f), (float)(sample_rw_h((mx + 19.5f), 325.5f)), 325.5f), 1.50f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray fr = VArr(_it28);
            rim_ferns.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, ((float)(rim_ferns.Count) * 1.4f), 0.0f)).Scaled((Vector3.One * VFloat(fr[1]))), VVec3(fr[0])));
        }
        CavePropFX.spawn_gltf_batch(warren_root, "RatRimFerns", "res://assets/nature/Fern_1.gltf", rim_ferns);
        foreach (Variant _it29 in new GArray { new GArray { new Vector2((mx - 45.0f), 328.0f), new Vector3(3.6f, 2.3f, 3.2f), 1101 }, new GArray { new Vector2((mx - 46.5f), 296.0f), new Vector3(3.8f, 2.6f, 3.2f), 1102 }, new GArray { new Vector2((mx + 45.0f), 322.0f), new Vector3(3.6f, 2.4f, 3.2f), 1103 }, new GArray { new Vector2((mx + 46.5f), 292.0f), new Vector3(3.7f, 2.5f, 3.3f), 1104 }, new GArray { new Vector2((mx - 36.0f), 266.0f), new Vector3(3.8f, 2.8f, 3.4f), 1105 }, new GArray { new Vector2((mx + 37.5f), 265.0f), new Vector3(3.7f, 2.7f, 3.2f), 1106 }, new GArray { new Vector2((mx - 20.0f), 254.0f), new Vector3(3.2f, 2.1f, 2.8f), 1107 }, new GArray { new Vector2((mx + 20.5f), 253.0f), new Vector3(3.3f, 2.2f, 2.9f), 1108 }, new GArray { new Vector2((mx - 26.0f), 360.0f), new Vector3(3.0f, 1.7f, 2.8f), 1109 }, new GArray { new Vector2((mx + 27.0f), 358.0f), new Vector3(3.1f, 1.8f, 2.9f), 1110 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray out_rock = VArr(_it29);
            Vector2 or_xz = VVec2(out_rock[0]);
            Vector3 or_rad = VVec3(out_rock[1]);
            float or_y = ((float)(sample_rw_h(or_xz.X, or_xz.Y)) + (or_rad.Y * 0.25f));
            CavePropFX.spawn_fractured_boulder(warren_root, new Vector3(or_xz.X, or_y, or_xz.Y), or_rad, _vault_rock_mat, VInt(out_rock[2]), true);
        }
        foreach (Variant _it30 in new GArray { new Vector2((mx - 47.0f), 344.0f), new Vector2((mx + 48.0f), 340.0f), new Vector2((mx - 49.0f), 310.0f), new Vector2((mx + 49.0f), 306.0f), new Vector2((mx - 40.0f), 264.0f), new Vector2((mx + 41.0f), 263.0f), new Vector2((mx - 34.0f), 366.0f), new Vector2((mx + 35.0f), 364.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 perim_tree = VVec2(_it30);
            float pty = (float)(sample_rw_h(perim_tree.X, perim_tree.Y));
            _place_nature_scene(warren_root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3(perim_tree.X, (pty - 0.16f), perim_tree.Y), (perim_tree.X * 0.35f), 2.25f);
        }
        foreach (Variant _it31 in new GArray { -1.0f, 1.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float bg_s = VFloat(_it31);
            float bgx = (mx + (bg_s * 6.4f));
            float bgy = ((float)(sample_rw_h(bgx, 354.5f)) - 0.15f);
            _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3((mx + (bg_s * 8.6f)), (bgy - 0.15f), 354.5f), (bg_s * 0.12f), new Vector3(1.50f, 0.85f, 1.50f), Vector2.Zero, _vault_trim_mat, false);
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3(bgx, bgy, 354.5f), (bg_s * 0.18f), (Vector3.One * 1.95f), new Vector2((0.03f * bg_s), (-0.05f * bg_s)), _vault_trim_mat, true, new Vector3(1.8f, 5.8f, 1.8f));
            _vault_torch(warren_root, new Vector3((mx + (bg_s * 5.4f)), (bgy + 3.25f), 354.5f), ((-bg_s * PI) * 0.5f), 2.2f, 16.5f);
        }
        foreach (Variant _it32 in new GArray { new GArray { "wall_archedwindow_open.gltf.glb", (mx - 10.2f), 354.0f, 0.08f, new Vector3(1.42f, 1.46f, 1.42f), new Vector2(0.02f, -0.04f) }, new GArray { "wall_broken.gltf.glb", (mx - 15.2f), 351.2f, 0.38f, new Vector3(1.38f, 1.28f, 1.38f), new Vector2(0.04f, -0.06f) }, new GArray { "wall_corner.gltf.glb", (mx - 20.4f), 347.8f, 0.65f, new Vector3(1.38f, 1.24f, 1.38f), Vector2.Zero }, new GArray { "wall_broken.gltf.glb", (mx - 26.0f), 342.0f, (PI * 0.42f), new Vector3(1.35f, 1.15f, 1.35f), new Vector2(0.03f, 0.04f) }, new GArray { "wall_archedwindow_open.gltf.glb", (mx + 10.2f), 353.6f, -0.10f, new Vector3(1.42f, 1.46f, 1.42f), new Vector2(-0.02f, 0.04f) }, new GArray { "wall_cracked.gltf.glb", (mx + 15.4f), 350.6f, -0.36f, new Vector3(1.38f, 1.32f, 1.38f), new Vector2(-0.03f, 0.05f) }, new GArray { "wall_corner.gltf.glb", (mx + 20.8f), 346.8f, -0.72f, new Vector3(1.38f, 1.26f, 1.38f), Vector2.Zero }, new GArray { "wall_archedwindow_gated.gltf.glb", (mx + 25.8f), 340.5f, (-PI * 0.38f), new Vector3(1.35f, 1.22f, 1.35f), new Vector2(-0.04f, -0.03f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray barb_w = VArr(_it32);
            float bwx = VFloat(barb_w[1]);
            float bwz = VFloat(barb_w[2]);
            float bwy = ((float)(sample_rw_h(bwx, bwz)) - 0.28f);
            _place_ruin_wall(warren_root, str(barb_w[0]), new Vector3(bwx, bwy, bwz), VFloat(barb_w[3]), VVec3(barb_w[4]), VVec2(barb_w[5]), _vault_wall_mat, true, new Vector3(5.4f, 5.0f, 1.3f));
        }
        float bcol_y = ((float)(sample_rw_h((mx + 8.6f), 358.2f)) + 0.52f);
        _place_ruin_wall(warren_root, "column.gltf.glb", new Vector3((mx + 8.6f), bcol_y, 358.2f), -0.62f, (Vector3.One * 1.75f), new Vector2(-0.10f, 1.44f), _vault_trim_mat, true, new Vector3(3.2f, 1.4f, 1.4f));
        float bwag_y = ((float)(sample_rw_h((mx - 9.4f), 341.0f)) - 0.06f);
        Node3D bwag = _place_ruin_wall(warren_root, "res://assets/village/Prop_Wagon.gltf", new Vector3((mx - 9.4f), bwag_y, 341.0f), 0.72f, (Vector3.One * 1.55f), new Vector2(-0.06f, 0.08f), null, true, new Vector3(3.7f, 2.6f, 2.7f));
        _harmonize_prop_mats(bwag, new Color(0.44f, 0.40f, 0.36f), 0.94f, 0.04f);
        Node3D bcr = _place_piece(warren_root, "crates_stacked.gltf.glb", new Vector3((mx - 12.6f), bwag_y, 338.8f), 0.40f, (Vector3.One * 1.60f));
        _harmonize_prop_mats(bcr, new Color(0.44f, 0.40f, 0.35f), 0.94f, 0.04f);
        _add_box_body(warren_root, new Vector3((mx - 12.6f), (bwag_y + 1.25f), 338.8f), new Vector3(2.4f, 2.5f, 2.4f), LAYER_OBSTACLES);
        foreach (Variant _it33 in new GArray { (mx - 12.2f), (mx - 16.6f), (mx - 21.0f), (mx - 25.4f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float aq_x = VFloat(_it33);
            float aqy = ((float)(sample_rw_h(aq_x, 281.6f)) - 0.20f);
            _place_ruin_wall(warren_root, "wall_arched.gltf.glb", new Vector3(aq_x, aqy, 281.6f), 0.06f, new Vector3(1.38f, 1.42f, 1.38f), Vector2.Zero, _vault_wall_mat, true, new Vector3(5.6f, 5.1f, 1.3f));
        }
        foreach (Variant _it34 in new GArray { new GArray { "wall_corner.gltf.glb", (mx - 37.5f), 320.5f, 0.14f, new Vector3(1.38f, 1.28f, 1.38f), Vector2.Zero }, new GArray { "wall_archedwindow_open.gltf.glb", (mx - 38.8f), 314.5f, ((PI * 0.5f) - 0.06f), new Vector3(1.38f, 1.36f, 1.38f), new Vector2(0.03f, -0.04f) }, new GArray { "wall_broken.gltf.glb", (mx - 39.2f), 308.0f, ((PI * 0.5f) + 0.12f), new Vector3(1.38f, 1.22f, 1.38f), new Vector2(0.04f, 0.05f) }, new GArray { "wall_cracked.gltf.glb", (mx - 38.4f), 301.0f, ((PI * 0.5f) - 0.15f), new Vector3(1.38f, 1.28f, 1.38f), new Vector2(-0.04f, 0.04f) }, new GArray { "wall_broken.gltf.glb", (mx - 33.5f), 294.5f, -0.18f, new Vector3(1.38f, 1.15f, 1.38f), new Vector2(0.03f, -0.05f) }, new GArray { "wall_broken.gltf.glb", (mx - 28.0f), 323.0f, 0.24f, new Vector3(1.35f, 1.12f, 1.35f), Vector2.Zero } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray gran_w = VArr(_it34);
            float grx = VFloat(gran_w[1]);
            float grz = VFloat(gran_w[2]);
            float gry = ((float)(sample_rw_h(grx, grz)) - 0.28f);
            _place_ruin_wall(warren_root, str(gran_w[0]), new Vector3(grx, gry, grz), VFloat(gran_w[3]), VVec3(gran_w[4]), VVec2(gran_w[5]), _vault_wall_mat, true, new Vector3(5.4f, 4.9f, 1.3f));
        }
        foreach (Variant _it35 in new GArray { new GArray { "pillar.gltf.glb", (mx - 32.5f), 314.0f, 0.3f, 1.85f }, new GArray { "column.gltf.glb", (mx - 32.8f), 306.5f, -0.4f, 1.18f }, new GArray { "pillar_decorated.gltf.glb", (mx - 32.2f), 299.5f, 0.6f, 1.95f }, new GArray { "column.gltf.glb", (mx - 27.2f), 310.0f, 1.2f, 1.65f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray gp_w = VArr(_it35);
            float pxw = VFloat(gp_w[1]);
            float pzw = VFloat(gp_w[2]);
            float pyw = ((float)(sample_rw_h(pxw, pzw)) - 0.15f);
            _place_ruin_wall(warren_root, str(gp_w[0]), new Vector3(pxw, pyw, pzw), VFloat(gp_w[3]), (Vector3.One * VFloat(gp_w[4])), Vector2.Zero, _vault_trim_mat, true, new Vector3(1.6f, 4.6f, 1.6f));
        }
        _vault_torch(warren_root, new Vector3((mx - 31.6f), ((float)(sample_rw_h((mx - 32.2f), 299.5f)) + 3.05f), 299.5f), (PI * 0.5f), 2.0f, 15.0f);
        _place_ruin_wall(warren_root, "column.gltf.glb", new Vector3((mx - 29.5f), ((float)(sample_rw_h((mx - 29.5f), 303.5f)) + 0.54f), 303.5f), 0.85f, (Vector3.One * 1.75f), new Vector2(0.08f, 1.45f), _vault_trim_mat, true, new Vector3(3.2f, 1.4f, 1.4f));
        _place_nature_scene(warren_root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3((mx - 35.8f), ((float)(sample_rw_h((mx - 35.8f), 310.5f)) - 0.16f), 310.5f), 0.75f, 2.15f);
        float btx = (mx + 30.5f);
        float btz = 304.0f;
        float bty = ((float)(sample_rw_h(btx, btz)) - 0.25f);
        _place_ruin_wall(warren_root, "floor_foundation_allsides.gltf.glb", new Vector3(btx, (bty - 0.10f), btz), 0.12f, new Vector3(2.40f, 1.10f, 2.40f), Vector2.Zero, _vault_trim_mat, false);
        foreach (Variant _it36 in new GArray { new GArray { "wall_corner.gltf.glb", (btx + 3.1f), (btz + 3.1f), -0.55f, new Vector3(1.42f, 1.50f, 1.42f) }, new GArray { "wall_archedwindow_gated.gltf.glb", (btx + 4.1f), (btz - 2.2f), ((-PI * 0.5f) + 0.10f), new Vector3(1.42f, 1.50f, 1.42f) }, new GArray { "wall_broken.gltf.glb", (btx - 2.2f), (btz - 4.1f), -2.90f, new Vector3(1.38f, 1.44f, 1.38f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray bt_l = VArr(_it36);
            _place_ruin_wall(warren_root, str(bt_l[0]), new Vector3(VFloat(bt_l[1]), bty, VFloat(bt_l[2])), VFloat(bt_l[3]), VVec3(bt_l[4]), Vector2.Zero, _vault_wall_mat, true, new Vector3(5.4f, 5.2f, 1.3f));
        }
        _place_ruin_wall(warren_root, "wall_archedwindow_open.gltf.glb", new Vector3((btx + 3.9f), (bty + 4.65f), (btz - 2.0f)), ((-PI * 0.5f) + 0.10f), new Vector3(1.38f, 1.22f, 1.38f), new Vector2(-0.04f, 0.03f), _vault_wall_mat, false);
        _place_ruin_wall(warren_root, "wall_broken.gltf.glb", new Vector3((btx + 2.9f), (bty + 4.65f), (btz + 2.9f)), -0.55f, new Vector3(1.35f, 1.08f, 1.35f), Vector2.Zero, _vault_wall_mat, false);
        _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3((btx - 2.8f), bty, (btz + 2.8f)), -0.45f, (Vector3.One * 2.15f), Vector2.Zero, _vault_trim_mat, true, new Vector3(1.8f, 6.2f, 1.8f));
        _vault_torch(warren_root, new Vector3((btx - 3.3f), (bty + 3.35f), (btz + 2.8f)), (-PI * 0.5f), 2.2f, 16.5f);
        Node3D bt_ban = _place_piece(warren_root, "banner_shield_blue.gltf.glb", new Vector3((btx + 3.1f), (bty + 4.2f), (btz - 2.0f)), ((-PI * 0.5f) + 0.10f), (Vector3.One * 1.75f));
        _harmonize_prop_mats(bt_ban, new Color(0.45f, 0.42f, 0.38f), 0.94f, 0.04f);
        _place_nature_scene(warren_root, "res://assets/village/Prop_Vine2.gltf", new Vector3((btx + 3.2f), (bty + 7.2f), (btz - 2.0f)), (-PI * 0.5f), 1.70f);
        foreach (Variant _it37 in new GArray { new GArray { "wall_arched.gltf.glb", (mx + 36.2f), 314.0f, -0.35f, new Vector3(1.38f, 1.38f, 1.38f) }, new GArray { "wall_broken.gltf.glb", (mx + 37.8f), 294.0f, ((-PI * 0.5f) - 0.18f), new Vector3(1.38f, 1.24f, 1.38f) }, new GArray { "wall_cracked.gltf.glb", (mx + 31.8f), 287.5f, 0.25f, new Vector3(1.38f, 1.28f, 1.38f) }, new GArray { "wall_broken.gltf.glb", (mx + 29.0f), 321.5f, -0.28f, new Vector3(1.35f, 1.15f, 1.35f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray ab_w = VArr(_it37);
            float awx = VFloat(ab_w[1]);
            float awz = VFloat(ab_w[2]);
            float awy = ((float)(sample_rw_h(awx, awz)) - 0.28f);
            _place_ruin_wall(warren_root, str(ab_w[0]), new Vector3(awx, awy, awz), VFloat(ab_w[3]), VVec3(ab_w[4]), new Vector2(0.03f, -0.04f), _vault_wall_mat, true, new Vector3(5.4f, 4.9f, 1.3f));
        }
        _place_nature_scene(warren_root, "res://assets/nature_extra/DeadTree_1.gltf", new Vector3((mx + 35.5f), ((float)(sample_rw_h((mx + 35.5f), 309.0f)) - 0.16f), 309.0f), -0.95f, 2.20f);
        foreach (Variant _it38 in new GArray { new GArray { "wall_corner.gltf.glb", (mx - 26.0f), 266.0f, 0.35f, new Vector3(1.42f, 1.48f, 1.42f) }, new GArray { "wall_broken.gltf.glb", (mx - 33.5f), 270.0f, 0.18f, new Vector3(1.38f, 1.26f, 1.38f) }, new GArray { "wall_archedwindow_open.gltf.glb", (mx + 27.0f), 265.0f, -0.32f, new Vector3(1.42f, 1.48f, 1.42f) }, new GArray { "wall_broken.gltf.glb", (mx + 34.5f), 269.0f, -0.15f, new Vector3(1.38f, 1.26f, 1.38f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray hill_r = VArr(_it38);
            float hrx = VFloat(hill_r[1]);
            float hrz = VFloat(hill_r[2]);
            float hry = ((float)(sample_rw_h(hrx, hrz)) - 0.50f);
            _place_ruin_wall(warren_root, str(hill_r[0]), new Vector3(hrx, hry, hrz), VFloat(hill_r[3]), VVec3(hill_r[4]), new Vector2(0.04f, 0.03f), _vault_wall_mat, true, new Vector3(5.4f, 5.1f, 1.3f));
        }
        foreach (Variant _it39 in new GArray { new GArray { (mx - 24.5f), 264.5f, 2.20f }, new GArray { (mx + 25.5f), 263.5f, 2.25f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray hill_p = VArr(_it39);
            float hpx = VFloat(hill_p[0]);
            float hpz = VFloat(hill_p[1]);
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3(hpx, ((float)(sample_rw_h(hpx, hpz)) - 0.50f), hpz), (hpx * 0.15f), (Vector3.One * VFloat(hill_p[2])), new Vector2(0.04f, -0.05f), _vault_trim_mat, true, new Vector3(1.8f, 6.0f, 1.8f));
        }
        await BuildRatSwamp(warren_root, mx, my, WorldLandmarks.RAT_SWAMP_WATER_Y, Callable.From<float, float, float>((x, z) => (float)sample_rw_h(x, z)), boot);
        _warren_interior = new Node3D();
        _warren_interior.Name = "WarrenInterior";
        warren_root.AddChild(_warren_interior);
        foreach (Variant _it40 in new GArray { new GArray { "RatVaultProbe", new Vector3(mx, (vy + 5.0f), 243.5f), new Vector3(106.0f, 18.0f, 52.0f) }, new GArray { "RatSanctumProbe", new Vector3(mx, (sy + 7.0f), 196.0f), new Vector3(58.0f, 18.0f, 44.0f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray pr_spec = VArr(_it40);
            ReflectionProbe probe = new ReflectionProbe();
            probe.Name = str(pr_spec[0]);
            probe.Interior = true;
            probe.BoxProjection = false;
            probe.UpdateMode = ReflectionProbe.UpdateModeEnum.Once;
            probe.AmbientMode = ReflectionProbe.AmbientModeEnum.Color;
            probe.AmbientColor = new Color(0.28f, 0.31f, 0.36f, 1.0f);
            probe.AmbientColorEnergy = 0.34f;
            probe.Position = VVec3(pr_spec[1]);
            probe.Size = VVec3(pr_spec[2]);
            _warren_interior.AddChild(probe);
        }
        float d_len = sqrt(((20.0f * 20.0f) + (7.5f * 7.5f)));
        float d_pitch = atan2(7.5f, 20.0f);
        float d_cy = (18.25f - (0.50f * cos(d_pitch)));
        _add_box_body(_warren_interior, new Vector3((mx + 2.0f), d_cy, 268.0f), new Vector3(13.0f, 1.0f, (d_len + 2.0f)), LAYER_TERRAIN, -d_pitch, 0.0f);
        float ry_271 = WorldLandmarks.sample_rat_warren_floor(271.0f).W;
        _vault_timber_bent(_warren_interior, new Vector3((mx + 0.6f), ry_271, 271.0f), 4.35f, 5.0f, (PI * 0.5f), 271);
        _vault_torch(_warren_interior, new Vector3((mx - 3.60f), (ry_271 + 2.25f), 271.0f), (-PI * 0.5f), 1.9f, 13.5f);
        float ry_261 = WorldLandmarks.sample_rat_warren_floor(261.5f).W;
        _vault_timber_bent(_warren_interior, new Vector3((mx + 5.6f), ry_261, 261.5f), 4.25f, 5.1f, ((PI * 0.5f) + 0.28f), 261);
        _vault_torch(_warren_interior, new Vector3((mx + 9.50f), (ry_261 + 2.25f), 260.4f), ((PI * 0.5f) + 0.28f), 2.0f, 14.5f);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx - 3.6f), 16.2f, 257.5f), new Vector3(3.6f, 3.8f, 3.4f), _vault_rock_mat, 189, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 3.2f), 18.6f, 257.8f), 0.35f, 1.15f, 9.6f, 0.28f, 190, _warren_bark_mat, false);
        _place_ruin_wall(_warren_interior, "wall_broken.gltf.glb", new Vector3((mx - 4.8f), (ry_271 - 0.45f), 272.5f), ((PI * 0.5f) + 0.14f), new Vector3(1.0f, 0.92f, 1.0f), new Vector2(0.06f, -0.09f), _vault_wall_mat, false);
        _place_ruin_wall(_warren_interior, "wall_broken.gltf.glb", new Vector3((mx + 9.2f), (ry_261 - 0.45f), 263.0f), ((-PI * 0.5f) - 0.22f), new Vector3(1.0f, 0.92f, 1.0f), new Vector2(-0.05f, 0.08f), _vault_wall_mat, false);
        for (int df_i = 0; df_i < 4; df_i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float dfz = (274.5f - ((float)(df_i) * 4.2f));
            float dfx = ((mx + lerpf(0.2f, 3.6f, ((float)(df_i) / 3.0f))) + (((((df_i % 2) == 0)) ? 0.6f : -0.5f)));
            float dfy = (WorldLandmarks.sample_rat_warren_floor(dfz).W - 0.04f);
            string d_piece = ((((df_i % 2) == 0)) ? "floor_tile_small_broken_A.gltf.glb" : "floor_tile_small_broken_B.gltf.glb");
            _place_ruin_wall(_warren_interior, d_piece, new Vector3(dfx, dfy, dfz), ((float)(df_i) * 0.42f), new Vector3(1.3f, 1.0f, 1.3f), new Vector2(-d_pitch, 0.0f), _vault_floor_mat, false);
        }
        PlaneMesh main_wpm = new PlaneMesh();
        main_wpm.Size = new Vector2(36.0f, 28.0f);
        main_wpm.SubdivideWidth = 24;
        main_wpm.SubdivideDepth = 20;
        MeshInstance3D main_wmi = new MeshInstance3D();
        main_wmi.Name = "VaultSunkenBasinWater";
        main_wmi.Mesh = main_wpm;
        main_wmi.MaterialOverride = _warren_water_mat;
        main_wmi.Position = new Vector3(mx, 13.35f, 244.0f);
        main_wmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _warren_interior.AddChild(main_wmi);
        Node3D hub_grate = _place_piece(_warren_interior, "floor_tile_big_grate.gltf.glb", new Vector3((mx + 1.2f), (vy - 0.06f), 244.2f), 0.34f, Vector3.One);
        if ((hub_grate != null))
        {
            _apply_mat_recursive(hub_grate, _vault_iron_mat);
        }
        foreach (Variant _it41 in new GArray { new Vector2((mx - 4.4f), 248.0f), new Vector2((mx + 4.1f), 241.8f), new Vector2((mx - 7.8f), 241.0f), new Vector2((mx + 8.2f), 242.8f), new Vector2((mx - 6.6f), 249.8f), new Vector2((mx + 6.4f), 249.5f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 rub_xy = VVec2(_it41);
            Node3D rb = _place_piece(_warren_interior, "rubble_large.gltf.glb", new Vector3(rub_xy.X, (vy - 0.22f), rub_xy.Y), (rub_xy.X * 0.37f), new Vector3(0.84f, 0.42f, 0.84f));
            if ((rb != null))
            {
                _apply_mat_recursive(rb, _vault_rock_mat);
            }
        }
        _place_ruin_wall(_warren_interior, "floor_foundation_allsides.gltf.glb", new Vector3((mx - 9.5f), (vy - 0.85f), 249.5f), 0.42f, new Vector3(1.25f, 0.65f, 1.25f), new Vector2(0.08f, -0.07f), _vault_trim_mat, false);
        _place_ruin_wall(_warren_interior, "floor_foundation_allsides.gltf.glb", new Vector3((mx + 9.8f), (vy - 0.80f), 247.5f), -0.35f, new Vector3(1.20f, 0.65f, 1.20f), new Vector2(-0.07f, 0.06f), _vault_trim_mat, false);
        _place_ruin_wall(_warren_interior, "wall_broken.gltf.glb", new Vector3((mx - 12.8f), (vy - 0.30f), 249.0f), ((PI * 0.5f) + 0.18f), new Vector3(1.0f, 0.85f, 1.0f), new Vector2(0.05f, -0.06f), _vault_wall_mat, false);
        foreach (Variant _it42 in new GArray { new GArray { (mx - 3.2f), 232.0f, 0.5f }, new GArray { (mx + 3.0f), 231.8f, -0.4f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray dr_p = VArr(_it42);
            Node3D dr_n = _place_piece(_warren_interior, "rubble_half.gltf.glb", new Vector3(VFloat(dr_p[0]), (vy - 0.15f), VFloat(dr_p[1])), VFloat(dr_p[2]), new Vector3(1.15f, 0.85f, 1.15f));
            if ((dr_n != null))
            {
                _strip_piece_colliders(dr_n);
                _apply_mat_recursive(dr_n, _vault_trim_mat);
            }
        }
        float gx = (mx + 11.5f);
        float gy = (vy + 3.45f);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((gx - 1.4f), (vy + 1.45f), 232.2f), 0.0f, (PI * 0.5f), 5.2f, 0.22f, 515, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((gx - 1.4f), (vy + 1.45f), 235.4f), 0.0f, (PI * 0.5f), 5.2f, 0.22f, 518, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((gx - 0.6f), gy, 233.6f), 0.14f, 0.0f, 5.4f, 0.24f, 520, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((gx - 0.8f), gy, 234.3f), 0.14f, 0.0f, 5.2f, 0.22f, 530, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((gx - 0.4f), (gy - 1.15f), 232.2f), 0.0f, -0.72f, 2.8f, 0.18f, 540, _warren_bark_mat, false);
        Node3D g_crates = _place_piece(_warren_interior, "crates_stacked.gltf.glb", new Vector3((gx - 0.4f), (gy + 0.16f), 233.4f), 0.5f, (Vector3.One * 0.90f));
        _harmonize_prop_mats(g_crates, new Color(0.42f, 0.38f, 0.34f), 0.95f, 0.03f);
        _vault_torch(_warren_interior, new Vector3((gx - 1.4f), (vy + 2.85f), 235.4f), (-PI * 0.35f), 2.1f, 15.0f);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 11.8f), (vy + 0.08f), 243.4f), 0.24f, 0.0f, 4.9f, 0.24f, 501, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 12.2f), (vy + 0.08f), 241.5f), -0.18f, 0.0f, 4.8f, 0.24f, 502, _warren_bark_mat, true);
        _vault_post_torch(_warren_interior, new Vector3((mx - 4.5f), vy, 247.6f), 0.55f, 551, 2.0f, 15.5f);
        _vault_post_torch(_warren_interior, new Vector3((mx + 6.4f), vy, 240.2f), -0.85f, 552, 2.0f, 15.5f);
        PlaneMesh wf_mesh = new PlaneMesh();
        wf_mesh.Size = new Vector2(2.6f, 7.6f);
        wf_mesh.SubdivideWidth = 8;
        wf_mesh.SubdivideDepth = 16;
        MeshInstance3D wf_mi = new MeshInstance3D();
        wf_mi.Name = "RatConfluenceWaterfall_SW";
        wf_mi.Mesh = wf_mesh;
        wf_mi.MaterialOverride = _vault_waterfall_mat;
        wf_mi.Position = new Vector3((mx - 13.5f), (vy + 2.2f), 246.5f);
        wf_mi.Rotation = new Vector3(0.0f, (PI * 0.42f), 0.0f);
        wf_mi.RotateObjectLocal(Vector3.Right, ((PI * 0.5f) - 0.14f));
        wf_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _warren_interior.AddChild(wf_mi);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx - 10.2f), (basin_y - 0.15f), 246.8f), 6, 210);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx + 7.2f), (basin_y - 0.15f), 247.8f), 4, 245);
        _add_flicker_light(_warren_interior, new Vector3((mx - 9.0f), (basin_y + 1.2f), 246.5f), new Color(0.20f, 0.58f, 0.54f), 1.45f, 14.0f);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx + 8.8f), (vy + 2.6f), 255.6f), new Vector3(3.2f, 3.6f, 2.8f), _vault_rock_mat, 823, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx - 7.8f), (vy + 2.8f), 254.2f), new Vector3(3.4f, 3.8f, 2.8f), _vault_rock_mat, 839, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 6.4f), (vy + 3.2f), 254.0f), -0.45f, 0.85f, 6.4f, 0.26f, 851, _warren_bark_mat, false);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3(mx, (vy + 2.4f), 229.5f), new Vector3(3.6f, 3.4f, 3.8f), _vault_rock_mat, 861, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx - 2.6f), (vy + 1.8f), 231.0f), new Vector3(2.8f, 2.8f, 3.0f), _vault_rock_mat, 862, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx + 2.4f), (vy + 2.0f), 230.5f), new Vector3(2.8f, 3.0f, 3.0f), _vault_rock_mat, 863, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx - 0.5f), (vy + 3.2f), 223.0f), new Vector3(4.4f, 4.4f, 4.8f), _vault_rock_mat, 864, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 1.2f), (vy + 4.8f), 229.0f), 0.25f, 1.22f, 12.6f, 0.36f, 870, _warren_bark_mat, false);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 1.6f), (vy + 4.8f), 227.5f), -0.42f, 1.18f, 12.4f, 0.32f, 871, _warren_bark_mat, false);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 0.2f), (vy + 4.6f), 231.5f), 0.65f, 1.16f, 12.2f, 0.26f, 872, _warren_bark_mat, false);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx - 1.8f), (vy + 0.1f), 232.6f), 5, 875);
        _add_flicker_light(_warren_interior, new Vector3((mx - 1.6f), (vy + 2.0f), 232.5f), new Color(0.22f, 0.64f, 0.58f), 1.6f, 14.5f);
        foreach (Variant _it43 in new GArray { new GArray { new Vector3((mx - 3.6f), 23.8f, 244.5f), new Vector3(2.2f, 1.35f, 3.8f), 315 }, new GArray { new Vector3((mx + 3.6f), 23.8f, 244.5f), new Vector3(2.2f, 1.35f, 3.8f), 316 }, new GArray { new Vector3(mx, 23.8f, (244.5f - 3.6f)), new Vector3(3.8f, 1.35f, 2.2f), 317 }, new GArray { new Vector3(mx, 23.8f, (244.5f + 3.6f)), new Vector3(3.8f, 1.35f, 2.2f), 318 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray ic = VArr(_it43);
            CavePropFX.spawn_fractured_boulder(_warren_interior, VVec3(ic[0]), VVec3(ic[1]), _vault_rock_mat, VInt(ic[2]), false);
        }
        Node3D sky_grate = _place_piece(_warren_interior, "floor_tile_big_grate.gltf.glb", new Vector3(mx, 24.15f, 244.5f), 0.0f, new Vector3(1.45f, 1.0f, 1.45f));
        if ((sky_grate != null))
        {
            _apply_mat_recursive(sky_grate, _vault_iron_mat);
        }
        foreach (Variant _it44 in new GArray { -1.0f, 1.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float gr_s = VFloat(_it44);
            _vault_box_mesh(_warren_interior, new Vector3((mx + (gr_s * 3.1f)), 24.0f, 244.5f), new Vector3(0.75f, 0.85f, 6.8f), _vault_trim_mat);
            _vault_box_mesh(_warren_interior, new Vector3(mx, 24.0f, (244.5f + (gr_s * 3.1f))), new Vector3(6.8f, 0.85f, 0.75f), _vault_trim_mat);
        }
        SpotLight3D sky_spot = new SpotLight3D();
        sky_spot.Name = "RatVaultSkylightSpot";
        sky_spot.Position = new Vector3(mx, 23.75f, 244.5f);
        sky_spot.RotationDegrees = new Vector3(-90.0f, 0.0f, 0.0f);
        sky_spot.LightColor = new Color(0.72f, 0.88f, 0.98f);
        sky_spot.LightEnergy = 11.0f;
        sky_spot.SpotRange = 26.0f;
        sky_spot.SpotAngle = 30.0f;
        sky_spot.SpotAttenuation = 0.65f;
        sky_spot.ShadowEnabled = true;
        sky_spot.ShadowBias = 0.04f;
        _warren_interior.AddChild(sky_spot);
        Shader beam_shader = GD.Load<Shader>("res://terrain/cave_sunbeam.gdshader");
        if ((beam_shader != null))
        {
            ShaderMaterial bmat = new ShaderMaterial();
            bmat.Shader = beam_shader;
            bmat.SetShaderParameter("beam_color", new Color(0.68f, 0.86f, 0.98f));
            bmat.SetShaderParameter("beam_intensity", 0.13f);
            CylinderMesh bmesh = new CylinderMesh();
            bmesh.TopRadius = 1.65f;
            bmesh.BottomRadius = 4.05f;
            bmesh.Height = 9.4f;
            bmesh.RadialSegments = 24;
            bmesh.Rings = 6;
            bmesh.CapTop = false;
            bmesh.CapBottom = false;
            MeshInstance3D bmi = new MeshInstance3D();
            bmi.Name = "RatVaultSkylightBeam";
            bmi.Mesh = bmesh;
            bmi.MaterialOverride = bmat;
            bmi.Position = new Vector3(mx, (vy + 4.70f), 244.5f);
            bmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _warren_interior.AddChild(bmi);
        }
        foreach (Variant _it45 in new GArray { -1.55f, 1.55f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float gz_off = VFloat(_it45);
            CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx - 18.0f), (vy + 1.8f), (238.2f + (gz_off * 1.45f))), new Vector3(1.9f, 2.9f, 1.9f), _vault_rock_mat, (750 + (int)((gz_off * 10.0f))), true);
        }
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 18.0f), (vy + 2.5f), 238.2f), 0.14f, 0.0f, 5.0f, 0.30f, 758, _warren_bark_mat, true);
        _vault_box_solid(_warren_interior, new Vector3((mx - 18.0f), (vy + 1.55f), 238.2f), new Vector3(0.42f, 1.25f, 2.0f), _vault_iron_mat, LAYER_OBSTACLES);
        PlaneMesh west_wpm = new PlaneMesh();
        west_wpm.Size = new Vector2(30.0f, 32.0f);
        MeshInstance3D west_wmi = new MeshInstance3D();
        west_wmi.Mesh = west_wpm;
        west_wmi.MaterialOverride = _warren_water_mat;
        west_wmi.Position = new Vector3(-276.0f, 13.35f, 243.5f);
        west_wmi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _warren_interior.AddChild(west_wmi);
        Node3D dp = _place_piece(_warren_interior, "rubble_large.gltf.glb", new Vector3(-279.0f, (vy - 0.12f), 244.5f), 0.85f, new Vector3(1.4f, 0.75f, 1.4f));
        if ((dp != null))
        {
            _apply_mat_recursive(dp, _vault_rock_mat);
        }
        for (int dock_i = 0; dock_i < 3; dock_i++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float dz = (242.8f + ((float)(dock_i) * 0.62f));
            CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-278.4f, (vy - 0.04f), dz), (0.06f * (float)((dock_i - 1))), 0.0f, 3.8f, 0.20f, (710 + dock_i), _warren_bark_mat, true);
        }
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-273.5f, (vy + 0.06f), 246.5f), 0.48f, 0.0f, 5.8f, 0.28f, 701, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-278.5f, (vy + 0.06f), 239.2f), -0.35f, 0.0f, 5.2f, 0.26f, 702, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-261.0f, 17.2f, 226.5f), 0.75f, 1.16f, 10.4f, 0.24f, 718, _warren_bark_mat, false);
        _vault_post_torch(_warren_interior, new Vector3(-272.2f, vy, 240.0f), 0.45f, 725, 2.0f, 15.0f);
        _vault_post_torch(_warren_interior, new Vector3(-279.6f, vy, 246.8f), -0.75f, 726, 2.0f, 15.5f);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3(-287.6f, (vy + 1.8f), 241.0f), new Vector3(2.2f, 3.4f, 2.2f), _vault_rock_mat, 741, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3(-287.6f, (vy + 1.8f), 246.0f), new Vector3(2.2f, 3.4f, 2.2f), _vault_rock_mat, 742, true);
        CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3(-287.4f, (vy + 0.6f), 243.5f), new Vector3(1.6f, 1.3f, 2.6f), _vault_rock_mat, 743, false);
        PlaneMesh w_wf_m = new PlaneMesh();
        w_wf_m.Size = new Vector2(3.0f, 7.6f);
        MeshInstance3D w_wf_mi = new MeshInstance3D();
        w_wf_mi.Mesh = w_wf_m;
        w_wf_mi.MaterialOverride = _vault_waterfall_mat;
        w_wf_mi.Position = new Vector3(-286.6f, (vy + 2.4f), 243.5f);
        w_wf_mi.Rotation = new Vector3(0.0f, (PI * 0.5f), 0.0f);
        w_wf_mi.RotateObjectLocal(Vector3.Right, ((PI * 0.5f) - 0.14f));
        w_wf_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _warren_interior.AddChild(w_wf_mi);
        _place_ruin_wall(_warren_interior, "wall_arched.gltf.glb", new Vector3(-286.2f, (vy - 0.20f), 243.5f), (PI * 0.5f), new Vector3(1.05f, 1.02f, 1.05f), Vector2.Zero, _vault_wall_mat, false);
        CavePropFX.spawn_speleothem_cluster(_warren_interior, new List<GDict> { new GDict { { "pos", new Vector3(-285.0f, 13.35f, 238.5f) }, { "len", 3.4f }, { "rad", 0.46f }, { "ceiling", false } }, new GDict { { "pos", new Vector3(-284.5f, 13.35f, 248.0f) }, { "len", 3.2f }, { "rad", 0.44f }, { "ceiling", false } }, new GDict { { "pos", new Vector3(-275.0f, 21.8f, 240.0f) }, { "len", 2.9f }, { "rad", 0.42f }, { "ceiling", true } }, new GDict { { "pos", new Vector3(-276.0f, 21.8f, 247.0f) }, { "len", 3.1f }, { "rad", 0.44f }, { "ceiling", true } } }, _warren_spel_mat);
        Node3D w_bars = _place_piece(_warren_interior, "barrel_small_stack.gltf.glb", new Vector3(-270.4f, (vy - 0.02f), 240.4f), 0.4f, (Vector3.One * 1.58f));
        _harmonize_prop_mats(w_bars, new Color(0.42f, 0.38f, 0.34f), 0.95f, 0.03f);
        Node3D w_crates = _place_piece(_warren_interior, "crates_stacked.gltf.glb", new Vector3(-278.8f, (vy - 0.02f), 244.5f), -0.65f, (Vector3.One * 1.58f));
        _harmonize_prop_mats(w_crates, new Color(0.40f, 0.36f, 0.32f), 0.95f, 0.03f);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3(-283.5f, 13.35f, 240.5f), 6, 401);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3(-282.5f, 13.35f, 247.0f), 5, 402);
        _add_flicker_light(_warren_interior, new Vector3(-280.0f, 14.8f, 243.5f), new Color(0.22f, 0.62f, 0.58f), 1.8f, 16.0f);
        foreach (Variant _it46 in new GArray { new GArray { new Vector3(-212.5f, vy, 242.5f), 0.36f, 5.4f, 4.1f }, new GArray { new Vector3(-203.0f, vy, 241.5f), -0.34f, 5.7f, 4.4f }, new GArray { new Vector3(-207.0f, vy, 229.0f), 1.05f, 5.3f, 4.1f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray sh_spec = VArr(_it46);
            _vault_timber_bent(_warren_interior, VVec3(sh_spec[0]), VFloat(sh_spec[3]), VFloat(sh_spec[2]), VFloat(sh_spec[1]), (int)(absf((VVec3(sh_spec[0])).Z)));
        }
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-196.2f, (vy + 4.8f), 238.0f), 0.42f, 1.18f, 12.2f, 0.34f, 621, _warren_bark_mat, false);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3(-197.0f, (vy + 4.8f), 245.5f), -0.48f, 1.16f, 12.0f, 0.32f, 622, _warren_bark_mat, false);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3(-195.8f, (vy + 1.48f), 241.5f), 6, 631);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3(-204.2f, (vy - 0.05f), 247.5f), 5, 632);
        _add_flicker_light(_warren_interior, new Vector3(-196.0f, (vy + 2.8f), 241.5f), new Color(0.22f, 0.62f, 0.58f), 1.7f, 15.0f);
        _vault_post_torch(_warren_interior, new Vector3(-207.2f, vy, 232.0f), 0.65f, 635, 2.0f, 15.0f);
        _vault_post_torch(_warren_interior, new Vector3(-200.5f, vy, 245.6f), -1.10f, 636, 2.1f, 15.5f);
        foreach (Variant _it47 in new GArray { new GArray { new Vector3(-193.0f, (vy + 2.6f), 236.5f), new Vector3(3.6f, 2.8f, 3.4f), 601 }, new GArray { new Vector3(-192.5f, (vy + 2.8f), 247.5f), new Vector3(3.8f, 3.0f, 3.5f), 602 }, new GArray { new Vector3(-204.5f, (vy + 1.4f), 249.8f), new Vector3(3.2f, 2.4f, 2.8f), 604 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray eb_boulder = VArr(_it47);
            CavePropFX.spawn_fractured_boulder(_warren_interior, VVec3(eb_boulder[0]), VVec3(eb_boulder[1]), _vault_rock_mat, VInt(eb_boulder[2]), true);
        }
        _place_ruin_wall(_warren_interior, "wall_cracked.gltf.glb", new Vector3(-194.2f, (vy + 1.45f), 242.0f), (-PI * 0.5f), new Vector3(1.36f, 1.26f, 1.36f), new Vector2(-0.04f, 0.05f), _vault_wall_mat, false);
        Node3D e_shelf = _place_ruin_wall(_warren_interior, "wall_shelves.gltf.glb", new Vector3(-194.6f, (vy + 1.45f), 242.0f), (-PI * 0.5f), (Vector3.One * 1.50f), Vector2.Zero, null, false);
        _harmonize_prop_mats(e_shelf, new Color(0.42f, 0.38f, 0.34f), 0.95f, 0.03f);
        CavePropFX.spawn_speleothem_cluster(_warren_interior, new List<GDict> { new GDict { { "pos", new Vector3(-196.5f, (vy + 1.45f), 236.5f) }, { "len", 3.4f }, { "rad", 0.45f }, { "ceiling", false } }, new GDict { { "pos", new Vector3(-196.5f, (vy + 1.45f), 247.0f) }, { "len", 3.6f }, { "rad", 0.46f }, { "ceiling", false } }, new GDict { { "pos", new Vector3(-205.5f, 25.8f, 238.5f) }, { "len", 3.2f }, { "rad", 0.42f }, { "ceiling", true } }, new GDict { { "pos", new Vector3(-205.5f, 25.8f, 246.0f) }, { "len", 3.1f }, { "rad", 0.42f }, { "ceiling", true } } }, _warren_spel_mat);
        Node3D e_crates = _place_piece(_warren_interior, "crates_stacked.gltf.glb", new Vector3(-195.8f, (vy + 1.48f), 243.4f), -0.4f, (Vector3.One * 1.60f));
        _harmonize_prop_mats(e_crates, new Color(0.42f, 0.38f, 0.34f), 0.95f, 0.03f);
        Node3D e_bar = _place_piece(_warren_interior, "barrel_small_stack.gltf.glb", new Vector3(-202.2f, (vy - 0.02f), 237.2f), 0.7f, (Vector3.One * 1.58f));
        _harmonize_prop_mats(e_bar, new Color(0.42f, 0.38f, 0.34f), 0.95f, 0.03f);
        foreach (Variant _it48 in new GArray { new Vector3(-205.5f, (vy + 0.08f), 242.5f), new Vector3(-201.5f, (vy + 0.08f), 236.8f), new Vector3(-199.5f, (vy + 0.08f), 240.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 eb_spot = VVec3(_it48);
            _spawn_articulated_bone(_warren_interior, eb_spot, (eb_spot.Z * 0.4f), 0.95f);
        }
        float n_slope_len = sqrt(((29.0f * 29.0f) + (4.5f * 4.5f)));
        float n_pitch = atan2(4.5f, 29.0f);
        float n_cy = (12.25f - (0.50f * cos(n_pitch)));
        _add_box_body(_warren_interior, new Vector3(-249.0f, n_cy, 217.5f), new Vector3(9.5f, 1.0f, (n_slope_len + 2.0f)), LAYER_TERRAIN, -n_pitch, -0.15f);
        _add_box_body(_warren_interior, new Vector3(-228.5f, n_cy, 217.5f), new Vector3(9.5f, 1.0f, (n_slope_len + 2.0f)), LAYER_TERRAIN, -n_pitch, 0.15f);
        foreach (Variant _it49 in new GArray { new GArray { new Vector3(-251.5f, WorldLandmarks.sample_rat_warren_floor(223.5f).W, 223.5f), 4.0f, 5.2f, ((PI * 0.5f) - 0.35f) }, new GArray { new Vector3(-248.5f, WorldLandmarks.sample_rat_warren_floor(212.5f).W, 212.5f), 4.1f, 5.4f, ((PI * 0.5f) + 0.25f) }, new GArray { new Vector3(-226.0f, WorldLandmarks.sample_rat_warren_floor(222.0f).W, 222.0f), 4.2f, 5.4f, ((PI * 0.5f) + 0.36f) }, new GArray { new Vector3(-228.8f, WorldLandmarks.sample_rat_warren_floor(211.0f).W, 211.0f), 4.2f, 5.5f, ((PI * 0.5f) - 0.28f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray b_spec = VArr(_it49);
            _vault_timber_bent(_warren_interior, VVec3(b_spec[0]), VFloat(b_spec[1]), VFloat(b_spec[2]), VFloat(b_spec[3]), (int)((VVec3(b_spec[0])).Z));
        }
        _vault_post_torch(_warren_interior, new Vector3(-254.2f, WorldLandmarks.sample_rat_warren_floor(222.5f).W, 222.5f), (PI * 0.45f), 921, 2.0f, 14.5f);
        _vault_post_torch(_warren_interior, new Vector3(-222.6f, WorldLandmarks.sample_rat_warren_floor(221.5f).W, 221.5f), (-PI * 0.45f), 922, 2.1f, 15.0f);
        _vault_post_torch(_warren_interior, new Vector3(-225.2f, WorldLandmarks.sample_rat_warren_floor(210.5f).W, 210.5f), (-PI * 0.35f), 923, 2.0f, 14.5f);
        PlaneMesh m_pm = new PlaneMesh();
        m_pm.Size = new Vector2(11.5f, 28.0f);
        MeshInstance3D m_mi = new MeshInstance3D();
        m_mi.Mesh = m_pm;
        m_mi.MaterialOverride = _warren_water_mat;
        m_mi.Position = new Vector3((mx - 18.5f), 9.20f, 193.5f);
        m_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _warren_interior.AddChild(m_mi);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 15.5f), (sy - 0.15f), 195.0f), -0.18f, 0.0f, 6.2f, 0.28f, 560, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 16.0f), (sy - 0.14f), 192.2f), 0.22f, 0.0f, 5.8f, 0.24f, 561, _warren_bark_mat, true);
        _add_flicker_light(_warren_interior, new Vector3((mx - 17.5f), 10.8f, 193.5f), new Color(0.20f, 0.58f, 0.54f), 1.6f, 16.0f);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx - 16.2f), 9.15f, 199.0f), 5, 505);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx - 15.8f), 9.15f, 188.0f), 5, 525);
        foreach (Variant _it50 in new GArray { new GArray { (mx - 4.2f), 201.5f, 0.4f }, new GArray { (mx + 4.4f), 200.5f, -0.5f }, new GArray { (mx - 5.2f), 192.0f, -0.3f }, new GArray { (mx + 5.0f), 191.0f, 0.7f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray rub_n = VArr(_it50);
            Node3D rn = _place_piece(_warren_interior, "rubble_large.gltf.glb", new Vector3(VFloat(rub_n[0]), (sy - 0.16f), VFloat(rub_n[1])), VFloat(rub_n[2]), new Vector3(1.15f, 0.55f, 1.15f));
            if ((rn != null))
            {
                _apply_mat_recursive(rn, _vault_rock_mat);
            }
        }
        foreach (Variant _it51 in new GArray { new GArray { new Vector3((mx - 12.2f), (sy + 6.2f), 201.0f), 0.35f, 1.18f, 15.2f, 0.42f, 901 }, new GArray { new Vector3((mx + 12.6f), (sy + 6.2f), 199.5f), -0.42f, 1.16f, 15.4f, 0.44f, 902 }, new GArray { new Vector3((mx - 13.0f), (sy + 6.0f), 190.5f), 0.62f, 1.20f, 14.8f, 0.40f, 903 }, new GArray { new Vector3((mx + 12.2f), (sy + 6.2f), 188.0f), -0.55f, 1.18f, 15.0f, 0.38f, 904 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray root_arc = VArr(_it51);
            CavePropFX.spawn_bark_fallen_log(_warren_interior, VVec3(root_arc[0]), VFloat(root_arc[1]), VFloat(root_arc[2]), VFloat(root_arc[3]), VFloat(root_arc[4]), VInt(root_arc[5]), _warren_bark_mat, false);
        }
        foreach (Variant _it52 in new GArray { new GArray { new Vector3((mx - 12.0f), (sy + 1.4f), 204.5f), new Vector3(2.8f, 3.0f, 2.6f), 911 }, new GArray { new Vector3((mx + 12.6f), (sy + 1.6f), 202.0f), new Vector3(3.0f, 3.2f, 2.8f), 912 }, new GArray { new Vector3((mx + 14.2f), (sy + 1.8f), 191.5f), new Vector3(3.2f, 3.4f, 3.0f), 913 } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray perim_b = VArr(_it52);
            CavePropFX.spawn_fractured_boulder(_warren_interior, VVec3(perim_b[0]), VVec3(perim_b[1]), _vault_rock_mat, VInt(perim_b[2]), true);
        }
        _vault_post_torch(_warren_interior, new Vector3((mx - 10.6f), sy, 197.5f), 0.72f, 931, 2.1f, 16.0f);
        _vault_post_torch(_warren_interior, new Vector3((mx + 11.4f), sy, 196.0f), -0.82f, 932, 2.1f, 16.5f);
        float dais_y = (sy + 1.45f);
        foreach (Variant _it53 in new GArray { new Vector2(-4.4f, 180.6f), new Vector2(4.4f, 180.6f), new Vector2(-7.8f, 182.2f), new Vector2(7.8f, 182.2f), new Vector2(0.0f, 178.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector2 rub_off = VVec2(_it53);
            CavePropFX.spawn_fractured_boulder(_warren_interior, new Vector3((mx + rub_off.X), (dais_y + 1.2f), rub_off.Y), new Vector3(2.8f, 2.8f, 2.4f), _vault_rock_mat, (int)((absf(rub_off.Y) + rub_off.X)), true);
        }
        CavePropFX.spawn_speleothem_cluster(_warren_interior, new List<GDict> { new GDict { { "pos", new Vector3((mx - 6.8f), (dais_y - 0.2f), 180.0f) }, { "len", 5.6f }, { "rad", 0.65f }, { "ceiling", false } }, new GDict { { "pos", new Vector3((mx + 6.8f), (dais_y - 0.2f), 180.0f) }, { "len", 5.6f }, { "rad", 0.65f }, { "ceiling", false } }, new GDict { { "pos", new Vector3((mx - 3.6f), (dais_y - 0.2f), 178.8f) }, { "len", 6.4f }, { "rad", 0.72f }, { "ceiling", false } }, new GDict { { "pos", new Vector3((mx + 3.6f), (dais_y - 0.2f), 178.8f) }, { "len", 6.4f }, { "rad", 0.72f }, { "ceiling", false } }, new GDict { { "pos", new Vector3((mx - 4.0f), 23.0f, 185.0f) }, { "len", 4.2f }, { "rad", 0.52f }, { "ceiling", true } }, new GDict { { "pos", new Vector3((mx + 4.0f), 23.0f, 185.0f) }, { "len", 4.2f }, { "rad", 0.52f }, { "ceiling", true } } }, _warren_spel_mat);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx - 3.4f), (dais_y - 0.05f), 180.8f), 6, 971);
        _spawn_vault_crystal_cluster(_warren_interior, new Vector3((mx + 3.4f), (dais_y - 0.05f), 180.8f), 6, 972);
        float altar_y = (dais_y - 0.02f);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx - 0.8f), (altar_y + 0.35f), 181.2f), 0.38f, 0.22f, 5.2f, 0.28f, 981, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 1.2f), (altar_y + 0.40f), 180.9f), -0.46f, 0.25f, 4.8f, 0.26f, 982, _warren_bark_mat, true);
        CavePropFX.spawn_bark_fallen_log(_warren_interior, new Vector3((mx + 0.4f), (altar_y + 0.55f), 182.1f), 1.42f, 0.14f, 4.2f, 0.22f, 983, _warren_bark_mat, false);
        foreach (Variant _it54 in new GArray { new GArray { new Vector3((mx - 1.4f), (altar_y + 0.10f), 182.0f), 0.45f, 1.15f }, new GArray { new Vector3((mx + 1.6f), (altar_y + 0.12f), 181.8f), -0.82f, 1.25f }, new GArray { new Vector3((mx + 0.1f), (altar_y + 0.14f), 183.0f), 1.30f, 1.20f }, new GArray { new Vector3((mx - 2.6f), (altar_y + 0.10f), 182.6f), -0.35f, 1.05f }, new GArray { new Vector3((mx + 2.8f), (altar_y + 0.10f), 182.8f), 0.90f, 1.08f }, new GArray { new Vector3((mx + 0.6f), (altar_y + 0.45f), 181.2f), 2.15f, 0.95f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray nb = VArr(_it54);
            _spawn_articulated_bone(_warren_interior, VVec3(nb[0]), VFloat(nb[1]), VFloat(nb[2]));
        }
        Node3D nest_keg = _place_piece(_warren_interior, "keg_decorated.gltf.glb", new Vector3((mx - 2.4f), altar_y, 181.0f), 0.55f, (Vector3.One * 1.55f));
        _harmonize_prop_mats(nest_keg, new Color(0.40f, 0.36f, 0.32f), 0.95f, 0.03f);
        Node3D nest_bar = _place_piece(_warren_interior, "barrel_small_stack.gltf.glb", new Vector3((mx + 2.5f), altar_y, 181.1f), -0.70f, (Vector3.One * 1.55f));
        _harmonize_prop_mats(nest_bar, new Color(0.39f, 0.36f, 0.33f), 0.95f, 0.03f);
        _place_ruin_wall(_warren_interior, "wall_broken.gltf.glb", new Vector3((mx - 11.5f), (sy - 0.30f), 189.0f), ((PI * 0.5f) + 0.12f), new Vector3(1.38f, 1.28f, 1.38f), new Vector2(0.05f, -0.06f), _vault_wall_mat, false);
        _place_ruin_wall(_warren_interior, "wall_broken.gltf.glb", new Vector3((mx + 11.8f), (sy - 0.30f), 187.5f), ((-PI * 0.5f) - 0.14f), new Vector3(1.38f, 1.28f, 1.38f), new Vector2(-0.04f, 0.07f), _vault_wall_mat, false);
        _place_ruin_wall(_warren_interior, "pillar_decorated.gltf.glb", new Vector3((mx - 3.8f), (dais_y + 0.30f), 182.2f), 0.60f, (Vector3.One * 1.65f), new Vector2(0.25f, 1.32f), _vault_trim_mat, false);
        _add_flicker_light(_warren_interior, new Vector3((mx + 0.8f), (altar_y + 2.6f), 181.6f), new Color(0.95f, 0.58f, 0.24f), 2.8f, 20.0f);
        _add_flicker_light(_warren_interior, new Vector3((mx - 2.8f), (altar_y + 1.8f), 181.2f), new Color(0.20f, 0.68f, 0.62f), 2.1f, 18.0f);
        foreach (Variant _it55 in new GArray { new GArray { "barrel_small_stack.gltf.glb", new Vector3((mx - 6.8f), (sy - 0.02f), 182.8f), 0.4f, 1.58f, new Vector3(2.4f, 2.6f, 2.4f) }, new GArray { "keg_decorated.gltf.glb", new Vector3((mx + 6.6f), (sy - 0.02f), 183.0f), -0.6f, 1.58f, new Vector3(2.4f, 2.6f, 2.4f) }, new GArray { "barrel_large_decorated.gltf.glb", new Vector3((mx - 8.2f), (vy - 0.02f), 252.6f), -0.45f, 1.55f, new Vector3(2.4f, 2.6f, 2.4f) }, new GArray { "crates_stacked.gltf.glb", new Vector3((mx - 8.5f), (sy - 0.02f), 201.0f), 0.35f, 1.55f, new Vector3(2.5f, 2.7f, 2.5f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray prop_spec = VArr(_it55);
            Node3D pnode = _place_piece(_warren_interior, str(prop_spec[0]), VVec3(prop_spec[1]), VFloat(prop_spec[2]), (Vector3.One * VFloat(prop_spec[3])));
            _harmonize_prop_mats(pnode, new Color(0.40f, 0.37f, 0.34f), 0.95f, 0.03f);
            Vector3 csz = VVec3(prop_spec[4]);
            _add_box_body(_warren_interior, ((VVec3(prop_spec[1])) + new Vector3(0.0f, (csz.Y * 0.5f), 0.0f)), csz, LAYER_OBSTACLES);
        }
        foreach (Variant _it56 in new GArray { new GArray { new Vector3((mx - 2.1f), (vy + 0.09f), 234.5f), 0.5f, 0.85f }, new GArray { new Vector3((mx + 2.2f), (vy + 0.09f), 237.8f), -1.1f, 0.78f }, new GArray { new Vector3((mx - 6.8f), (vy + 0.09f), 249.6f), 1.7f, 0.82f }, new GArray { new Vector3((mx + 6.6f), (vy + 0.09f), 249.4f), -0.4f, 0.90f }, new GArray { new Vector3((mx - 5.2f), (sy + 0.09f), 196.0f), 0.9f, 0.95f }, new GArray { new Vector3((mx + 5.8f), (sy + 0.09f), 193.0f), -1.3f, 0.92f } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray rbone = VArr(_it56);
            _spawn_articulated_bone(_warren_interior, VVec3(rbone[0]), VFloat(rbone[1]), VFloat(rbone[2]));
        }
        CavePropFX.spawn_speleothem_cluster(_warren_interior, new List<GDict> { new GDict { { "pos", new Vector3((mx - 10.6f), 23.4f, 233.8f) }, { "len", 3.1f }, { "rad", 0.42f }, { "ceiling", true } }, new GDict { { "pos", new Vector3((mx + 10.6f), 23.4f, 233.8f) }, { "len", 3.0f }, { "rad", 0.40f }, { "ceiling", true } }, new GDict { { "pos", new Vector3(-278.0f, 21.4f, 238.0f) }, { "len", 3.2f }, { "rad", 0.42f }, { "ceiling", true } }, new GDict { { "pos", new Vector3(-200.0f, 21.8f, 244.0f) }, { "len", 3.2f }, { "rad", 0.42f }, { "ceiling", true } }, new GDict { { "pos", new Vector3((mx - 12.0f), 22.8f, 194.0f) }, { "len", 3.6f }, { "rad", 0.48f }, { "ceiling", true } }, new GDict { { "pos", new Vector3((mx + 12.0f), 22.8f, 194.0f) }, { "len", 3.6f }, { "rad", 0.48f }, { "ceiling", true } } }, _warren_spel_mat);
        CavePropFX.spawn_vine_batch(_warren_interior, new List<GDict> { new GDict { { "pos", new Vector3((mx - 2.6f), 23.8f, 244.5f) }, { "len", 3.2f }, { "width", 0.85f }, { "rot", 0.5f } }, new GDict { { "pos", new Vector3((mx + 2.6f), 23.8f, 244.5f) }, { "len", 3.0f }, { "width", 0.85f }, { "rot", 1.9f } }, new GDict { { "pos", new Vector3((mx - 6.8f), 22.8f, 238.5f) }, { "len", 2.5f }, { "width", 0.90f }, { "rot", 2.5f } }, new GDict { { "pos", new Vector3((mx + 6.8f), 22.8f, 238.5f) }, { "len", 2.6f }, { "width", 0.90f }, { "rot", 0.9f } }, new GDict { { "pos", new Vector3(-203.0f, 21.5f, 240.0f) }, { "len", 3.4f }, { "width", 1.0f }, { "rot", 1.2f } }, new GDict { { "pos", new Vector3(mx, 22.2f, 231.0f) }, { "len", 4.2f }, { "width", 1.1f }, { "rot", 0.8f } } });
        List<Transform3D> wmush_xfs = new List<Transform3D>();
        foreach (Variant _it57 in new GArray { new Vector3((mx - 7.8f), vy, 239.4f), new Vector3((mx + 7.8f), vy, 239.8f), new Vector3((mx - 7.2f), vy, 250.2f), new Vector3((mx + 7.2f), vy, 250.6f), new Vector3(-206.0f, vy, 237.5f), new Vector3(-202.0f, vy, 246.5f), new Vector3(-198.5f, (vy + 1.50f), 239.0f), new Vector3(-196.0f, (vy + 1.50f), 246.0f), new Vector3(-271.0f, vy, 238.5f), new Vector3((mx + 9.0f), sy, 203.0f), new Vector3((mx - 1.8f), vy, 233.2f), new Vector3((mx + 1.9f), altar_y, 182.8f), new Vector3((mx - 2.1f), altar_y, 182.4f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 m_pos = VVec3(_it57);
            Basis bm = Basis.FromEuler(new Vector3(0.0f, ((float)(wmush_xfs.Count) * 1.4f), 0.0f)).Scaled((Vector3.One * 1.30f));
            wmush_xfs.Add(new Transform3D(bm, m_pos));
        }
        CavePropFX.spawn_gltf_batch(_warren_interior, "RatMushrooms", "res://assets/nature/Mushroom_Common.gltf", wmush_xfs);
        List<Transform3D> rpeb_xfs = new List<Transform3D>();
        foreach (Variant _it58 in new GArray { new Vector3((mx - 2.2f), vy, 245.5f), new Vector3((mx + 2.4f), vy, 242.6f), new Vector3((mx - 1.5f), vy, 238.0f), new Vector3((mx + 1.8f), vy, 234.0f), new Vector3((mx - 6.4f), vy, 242.5f), new Vector3((mx + 6.4f), vy, 242.5f), new Vector3(-272.0f, vy, 244.0f), new Vector3(-204.0f, vy, 241.0f), new Vector3((mx - 4.0f), sy, 198.0f), new Vector3((mx + 4.0f), sy, 192.0f) })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 p_pos = VVec3(_it58);
            float k = (float)(rpeb_xfs.Count);
            float s = (0.50f + (0.25f * fmod((k * 0.41f), 1.0f)));
            rpeb_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, k, 0.0f)).Scaled(new Vector3(s, (s * 0.65f), s)), p_pos));
        }
        CavePropFX.spawn_gltf_batch(_warren_interior, "RatPebbles", "res://assets/nature/Pebble_Round_1.gltf", rpeb_xfs);
    }

    public void _apply_mat_recursive(Node node, Material mat)
    {
        if (((node == null) || (mat == null)))
        {
            return;
        }
        List<Node> stack = new List<Node> { node };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if ((cur is MeshInstance3D))
            {
                ((((MeshInstance3D)cur) as MeshInstance3D)).MaterialOverride = mat;
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Add(ch);
            }
        }
    }

    public void _build_rat_swamp_surroundings(Node3D warren_root, float mx, float my, float sw_y, Callable sample_rw_h) => BuildRatSwamp(warren_root, mx, my, sw_y, sample_rw_h, null).GetAwaiter().GetResult();

    private async Task BuildRatSwamp(Node3D warren_root, float mx, float my, float sw_y, Callable sample_rw_h, DesktopWorldBoot boot)
    {
        PlaneMesh swamp_sheet = new PlaneMesh();
        // Start at the entrance, not 15m up the dry descent behind it.
        // Keep the opposite shoreline fixed at baked Z 445.
        swamp_sheet.Size = new Vector2(220.0f, 165.0f);
        swamp_sheet.SubdivideWidth = 48;
        swamp_sheet.SubdivideDepth = 40;
        MeshInstance3D swamp_mi = new MeshInstance3D();
        swamp_mi.Name = "RatSwampLagoonWater";
        swamp_mi.Mesh = swamp_sheet;
        swamp_mi.MaterialOverride = _swamp_water_mat;
        swamp_mi.Position = new Vector3(mx, sw_y, 362.5f);
        swamp_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        warren_root.AddChild(swamp_mi);
        foreach (Variant _it59 in new GArray { -1.0f, 1.0f })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float br_s = VFloat(_it59);
            float bpx = (mx + (br_s * 4.8f));
            float bpy = (VFloat(sample_rw_h.Call(bpx, 372.5f)) - 0.15f);
            _place_ruin_wall(warren_root, "pillar.gltf.glb", new Vector3(bpx, bpy, 372.5f), (br_s * 0.25f), (Vector3.One * 1.15f), new Vector2((0.03f * br_s), (-0.04f * br_s)), _vault_trim_mat, true, new Vector3(1.1f, 3.0f, 1.1f));
            _vault_torch(warren_root, new Vector3((mx + (br_s * 4.35f)), (bpy + 2.05f), 372.5f), ((-br_s * PI) * 0.5f), 1.85f, 13.5f);
            _place_ruin_wall(warren_root, "wall_broken.gltf.glb", new Vector3((mx + (br_s * 5.2f)), (bpy - 0.45f), 366.5f), ((PI * 0.5f) + (br_s * 0.08f)), new Vector3(0.95f, 0.55f, 0.95f), Vector2.Zero, _vault_wall_mat, true, new Vector3(3.6f, 1.6f, 0.9f));
        }
        Color swamp_timber_color = new Color(0.36f, 0.34f, 0.28f);
        List<GArray> docks = new List<GArray> { new GArray { "res://assets/fishing/platform-planks.glb", new Vector3((mx - 12.0f), (sw_y + 0.08f), 344.2f), (PI * 0.5f), new Vector3(1.25f, 1.0f, 1.25f), new Vector3(5.0f, 0.6f, 2.6f) }, new GArray { "res://assets/fishing/structure-platform-dock.glb", new Vector3((mx - 17.5f), (sw_y + 0.08f), 344.2f), (PI * 0.5f), new Vector3(1.20f, 1.05f, 1.20f), new Vector3(6.2f, 0.8f, 2.8f) }, new GArray { "res://assets/fishing/platform-planks.glb", new Vector3((mx - 23.4f), (sw_y + 0.05f), 344.0f), ((PI * 0.5f) - 0.05f), new Vector3(1.25f, 1.0f, 1.25f), new Vector3(4.8f, 0.6f, 2.4f) }, new GArray { "res://assets/fishing/structure-platform-dock-small.glb", new Vector3((mx - 29.2f), (sw_y + 0.06f), 343.6f), 0.14f, new Vector3(1.22f, 1.05f, 1.22f), new Vector3(3.6f, 0.8f, 3.6f) }, new GArray { "res://assets/fishing/platform-planks.glb", new Vector3((mx + 12.2f), (sw_y + 0.08f), 340.0f), (-PI * 0.5f), new Vector3(1.25f, 1.0f, 1.25f), new Vector3(5.0f, 0.6f, 2.6f) }, new GArray { "res://assets/fishing/structure-platform-dock.glb", new Vector3((mx + 18.0f), (sw_y + 0.08f), 340.0f), ((-PI * 0.5f) - 0.03f), new Vector3(1.20f, 1.05f, 1.20f), new Vector3(6.2f, 0.8f, 2.8f) }, new GArray { "res://assets/fishing/structure-platform-dock-small.glb", new Vector3((mx + 24.4f), (sw_y + 0.05f), 340.6f), -0.18f, new Vector3(1.22f, 1.05f, 1.22f), new Vector3(3.6f, 0.8f, 3.6f) }, new GArray { "res://assets/fishing/platform.glb", new Vector3((mx + 30.2f), (sw_y - 0.02f), 341.4f), 0.25f, new Vector3(1.20f, 1.0f, 1.20f), new Vector3(3.2f, 0.6f, 3.2f) } };
        foreach (GArray dk in docks)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            Vector3 dk_pos = VVec3(dk[1]);
            Node3D dk_n = _place_ruin_wall(warren_root, str(dk[0]), dk_pos, VFloat(dk[2]), VVec3(dk[3]), Vector2.Zero, null, true, VVec3(dk[4]));
            _harmonize_prop_mats(dk_n, swamp_timber_color, 0.94f, 0.04f);
        }
        Node3D west_boat = _place_ruin_wall(warren_root, "res://assets/fishing/boat-row-small.glb", new Vector3((mx - 33.4f), (sw_y - 0.10f), 344.6f), 0.68f, (Vector3.One * 1.18f), new Vector2(0.08f, -0.10f), null, true, new Vector3(2.8f, 0.9f, 1.4f));
        _harmonize_prop_mats(west_boat, swamp_timber_color, 0.92f, 0.05f);
        Node3D wcrate = _place_ruin_wall(warren_root, "res://assets/fishing/crate.glb", new Vector3((mx - 29.2f), (sw_y + 0.28f), 342.8f), 0.45f, (Vector3.One * 1.05f), Vector2.Zero, null, false);
        _harmonize_prop_mats(wcrate, new Color(0.32f, 0.28f, 0.24f), 0.95f, 0.03f);
        Node3D wbar = _place_ruin_wall(warren_root, "res://assets/fishing/barrel.glb", new Vector3((mx - 30.2f), (sw_y + 0.28f), 343.6f), -0.30f, (Vector3.One * 1.05f), Vector2.Zero, null, false);
        _harmonize_prop_mats(wbar, new Color(0.32f, 0.28f, 0.24f), 0.95f, 0.03f);
        Node3D east_boat = _place_ruin_wall(warren_root, "res://assets/fishing/boat-row-large.glb", new Vector3((mx + 35.8f), (sw_y - 0.14f), 342.8f), -1.05f, (Vector3.One * 1.18f), new Vector2(-0.12f, 0.14f), null, true, new Vector3(3.4f, 1.0f, 1.6f));
        _harmonize_prop_mats(east_boat, swamp_timber_color, 0.92f, 0.05f);
        Node3D ebott = _place_ruin_wall(warren_root, "res://assets/fishing/crate-bottles.glb", new Vector3((mx + 25.0f), (sw_y + 0.26f), 340.8f), 0.72f, (Vector3.One * 1.08f), Vector2.Zero, null, false);
        _harmonize_prop_mats(ebott, new Color(0.32f, 0.28f, 0.24f), 0.95f, 0.03f);
        _vault_post_torch(warren_root, new Vector3((mx - 28.4f), (sw_y + 0.12f), 341.8f), 0.4f, 811, 1.85f, 13.5f);
        _vault_post_torch(warren_root, new Vector3((mx + 24.4f), (sw_y + 0.12f), 339.2f), -0.5f, 812, 1.85f, 13.5f);
        foreach (Variant _it60 in new GArray { new GArray { "wall_archedwindow_open.gltf.glb", (mx - 44.5f), 353.0f, 0.35f, new Vector3(1.38f, 1.42f, 1.38f), new Vector2(0.05f, -0.06f) }, new GArray { "wall_broken.gltf.glb", (mx - 49.5f), 348.0f, 0.92f, new Vector3(1.36f, 1.26f, 1.36f), new Vector2(-0.04f, 0.05f) }, new GArray { "wall_cracked.gltf.glb", (mx - 41.0f), 358.5f, -0.25f, new Vector3(1.36f, 1.24f, 1.36f), Vector2.Zero }, new GArray { "wall_arched.gltf.glb", (mx - 51.0f), 304.0f, ((PI * 0.5f) + 0.14f), new Vector3(1.38f, 1.38f, 1.38f), new Vector2(0.04f, 0.04f) }, new GArray { "wall_broken.gltf.glb", (mx - 52.5f), 314.0f, ((PI * 0.5f) - 0.18f), new Vector3(1.36f, 1.22f, 1.36f), new Vector2(-0.05f, 0.03f) }, new GArray { "wall_corner.gltf.glb", (mx - 48.0f), 294.5f, 0.32f, new Vector3(1.36f, 1.28f, 1.36f), Vector2.Zero }, new GArray { "wall_archedwindow_gated.gltf.glb", (mx + 44.5f), 351.0f, -0.42f, new Vector3(1.38f, 1.42f, 1.38f), new Vector2(-0.05f, 0.06f) }, new GArray { "wall_broken.gltf.glb", (mx + 49.5f), 345.5f, -1.05f, new Vector3(1.36f, 1.24f, 1.36f), new Vector2(0.04f, -0.04f) }, new GArray { "wall_cracked.gltf.glb", (mx + 40.5f), 357.5f, 0.28f, new Vector3(1.36f, 1.28f, 1.36f), Vector2.Zero }, new GArray { "wall_arched.gltf.glb", (mx + 50.5f), 305.0f, ((-PI * 0.5f) - 0.12f), new Vector3(1.38f, 1.38f, 1.38f), new Vector2(-0.04f, -0.04f) }, new GArray { "wall_broken.gltf.glb", (mx + 51.5f), 315.5f, ((-PI * 0.5f) + 0.22f), new Vector3(1.36f, 1.20f, 1.36f), new Vector2(0.05f, -0.03f) }, new GArray { "wall_corner.gltf.glb", (mx + 47.5f), 294.0f, -0.38f, new Vector3(1.38f, 1.30f, 1.38f), Vector2.Zero } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray sw_r = VArr(_it60);
            float srx = VFloat(sw_r[1]);
            float srz = VFloat(sw_r[2]);
            float sry = (minf(VFloat(sample_rw_h.Call(srx, srz)), (sw_y - 0.15f)) - 0.25f);
            _place_ruin_wall(warren_root, str(sw_r[0]), new Vector3(srx, sry, srz), VFloat(sw_r[3]), VVec3(sw_r[4]), VVec2(sw_r[5]), _vault_wall_mat, true, new Vector3(5.4f, 4.9f, 1.3f));
        }
        foreach (Variant _it61 in new GArray { new GArray { (mx - 42.5f), 349.5f, 1.95f, new Vector2(0.06f, -0.09f) }, new GArray { (mx - 47.0f), 309.0f, 1.90f, new Vector2(-0.05f, 0.08f) }, new GArray { (mx + 43.0f), 347.5f, 1.95f, new Vector2(-0.07f, 0.10f) }, new GArray { (mx + 46.5f), 310.0f, 1.85f, new Vector2(0.04f, -0.07f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray sw_p = VArr(_it61);
            float spx = VFloat(sw_p[0]);
            float spz = VFloat(sw_p[1]);
            float spy = (minf(VFloat(sample_rw_h.Call(spx, spz)), (sw_y - 0.10f)) - 0.20f);
            _place_ruin_wall(warren_root, "pillar_decorated.gltf.glb", new Vector3(spx, spy, spz), (spx * 0.3f), (Vector3.One * VFloat(sw_p[2])), VVec2(sw_p[3]), _vault_trim_mat, true, new Vector3(1.7f, 5.5f, 1.7f));
        }
        foreach (Variant _it62 in new GArray { new GArray { "Prop_Vine2.gltf", (mx - 44.5f), 353.0f, 0.35f }, new GArray { "Prop_Vine1.gltf", (mx - 51.0f), 304.0f, (PI * 0.5f) }, new GArray { "Prop_Vine4.gltf", (mx + 44.5f), 351.0f, -0.42f }, new GArray { "Prop_Vine2.gltf", (mx + 50.5f), 305.0f, (-PI * 0.5f) } })
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            GArray sv_w = VArr(_it62);
            float vx = VFloat(sv_w[1]);
            float vz = VFloat(sv_w[2]);
            float vy_w = (minf(VFloat(sample_rw_h.Call(vx, vz)), (sw_y - 0.15f)) + 2.45f);
            _place_nature_scene(warren_root, ("res://assets/village/" + str(sv_w[0])), new Vector3(vx, vy_w, vz), VFloat(sv_w[3]), 1.35f);
        }
        List<GArray> bog_trees = new List<GArray> { new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx - 44.0f), 333.0f, 2.35f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx + 39.0f), 332.0f, 2.45f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx - 54.0f), 336.0f, 2.50f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx + 54.0f), 334.0f, 2.40f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx - 32.0f), 368.0f, 2.25f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx + 33.0f), 366.0f, 2.30f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx - 57.0f), 290.0f, 2.40f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx + 57.0f), 289.0f, 2.40f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx - 16.0f), 368.0f, 2.10f }, new GArray { "res://assets/nature_extra/DeadTree_1.gltf", (mx + 17.0f), 366.0f, 2.15f }, new GArray { "res://assets/nature/CommonTree_1.gltf", (mx - 49.0f), 366.0f, 1.35f }, new GArray { "res://assets/nature/CommonTree_2.gltf", (mx + 51.0f), 364.0f, 1.40f }, new GArray { "res://assets/nature/CommonTree_1.gltf", (mx - 58.0f), 316.0f, 1.45f }, new GArray { "res://assets/nature/CommonTree_2.gltf", (mx + 59.0f), 318.0f, 1.40f }, new GArray { "res://assets/nature/CommonTree_1.gltf", (mx - 24.0f), 376.0f, 1.28f }, new GArray { "res://assets/nature/CommonTree_2.gltf", (mx + 25.0f), 374.0f, 1.32f } };
        foreach (GArray bt in bog_trees)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float btx = VFloat(bt[1]);
            float btz = VFloat(bt[2]);
            float bty = VFloat(sample_rw_h.Call(btx, btz));
            Node3D b_tr = _place_nature_scene(warren_root, str(bt[0]), new Vector3(btx, (bty - 0.18f), btz), ((btx * 0.43f) + (btz * 0.29f)), VFloat(bt[3]));
            if ((b_tr != null))
            {
                _add_box_body(warren_root, new Vector3(btx, (bty + 2.2f), btz), new Vector3(1.1f, 4.6f, 1.1f), LAYER_OBSTACLES);
            }
        }
        RandomNumberGenerator sw_rng = new RandomNumberGenerator();
        sw_rng.Seed = (ulong)(41771);
        List<Transform3D> lily_xfs = new List<Transform3D>();
        List<Transform3D> lotus_xfs = new List<Transform3D>();
        List<Transform3D> reed_xfs = new List<Transform3D>();
        List<Transform3D> head_xfs = new List<Transform3D>();
        List<Transform3D> bog_fern_xfs = new List<Transform3D>();
        List<Transform3D> bog_plant_xfs = new List<Transform3D>();
        List<Transform3D> bog_mush_xfs = new List<Transform3D>();
        for (int li = 0; li < 380; li++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float lx = (mx + sw_rng.RandfRange(-68.0f, 68.0f));
            float lz = sw_rng.RandfRange(287.0f, 396.0f);
            if ((absf((lx - mx)) < 9.5f))
            {
                continue;
            }
            float lh = VFloat(sample_rw_h.Call(lx, lz));
            if (((lh < (sw_y - 0.08f)) && (lily_xfs.Count < 190)))
            {
                int pads = sw_rng.RandiRange(2, 4);
                for (int p_k = 0; p_k < pads; p_k++)
                {
                    float ox = (lx + sw_rng.RandfRange(-1.1f, 1.1f));
                    float oz = (lz + sw_rng.RandfRange(-1.1f, 1.1f));
                    if ((VFloat(sample_rw_h.Call(ox, oz)) < (sw_y - 0.05f)))
                    {
                        float pscl = sw_rng.RandfRange(0.32f, 0.62f);
                        Basis pb = Basis.FromEuler(new Vector3(0.0f, (sw_rng.Randf() * TAU), 0.0f)).Scaled(new Vector3(pscl, 1.0f, (pscl * sw_rng.RandfRange(0.88f, 1.12f))));
                        lily_xfs.Add(new Transform3D(pb, new Vector3(ox, (sw_y + 0.018f), oz)));
                        if ((((p_k == 0) && (sw_rng.Randf() < 0.24f)) && (lotus_xfs.Count < 34)))
                        {
                            float fl_s = (pscl * 0.42f);
                            lotus_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, (sw_rng.Randf() * TAU), 0.0f)).Scaled((Vector3.One * fl_s)), new Vector3((ox + 0.04f), (sw_y + 0.032f), (oz - 0.04f))));
                        }
                    }
                }
            }
            else if (((lh >= (sw_y - 0.46f)) && (lh <= (sw_y + 0.28f))))
            {
                if ((reed_xfs.Count < 340))
                {
                    int stalks = sw_rng.RandiRange(3, 5);
                    for (int sk = 0; sk < stalks; sk++)
                    {
                        float rx = (lx + sw_rng.RandfRange(-0.7f, 0.7f));
                        float rz = (lz + sw_rng.RandfRange(-0.7f, 0.7f));
                        float ry = VFloat(sample_rw_h.Call(rx, rz));
                        float rh = sw_rng.RandfRange(1.15f, 2.05f);
                        float yaw = (sw_rng.Randf() * TAU);
                        float tilt_x = sw_rng.RandfRange(-0.14f, 0.14f);
                        float tilt_z = sw_rng.RandfRange(-0.14f, 0.14f);
                        Basis rb = Basis.FromEuler(new Vector3(tilt_x, yaw, tilt_z));
                        reed_xfs.Add(new Transform3D(rb.Scaled(new Vector3(1.0f, rh, 1.0f)), new Vector3(rx, (ry - 0.08f), rz)));
                        if ((((sk % 2) == 0) && (head_xfs.Count < 150)))
                        {
                            Vector3 tip_local = (rb * new Vector3(0.0f, (rh * 0.76f), 0.0f));
                            head_xfs.Add(new Transform3D(rb.Scaled(new Vector3(1.0f, clampf((rh * 0.65f), 0.85f, 1.25f), 1.0f)), (new Vector3(rx, (ry - 0.08f), rz) + tip_local)));
                        }
                    }
                }
                if (((lh > (sw_y - 0.04f)) && (bog_fern_xfs.Count < 56)))
                {
                    bog_fern_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, (sw_rng.Randf() * TAU), 0.0f)).Scaled((Vector3.One * sw_rng.RandfRange(1.25f, 1.75f))), new Vector3(lx, (lh - 0.04f), lz)));
                }
                else if ((((lh > (sw_y + 0.02f)) && (bog_plant_xfs.Count < 38)) && (sw_rng.Randf() < 0.45f)))
                {
                    bog_plant_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, (sw_rng.Randf() * TAU), 0.0f)).Scaled((Vector3.One * sw_rng.RandfRange(1.15f, 1.55f))), new Vector3(lx, (lh - 0.04f), lz)));
                }
                if ((((lh > sw_y) && (bog_mush_xfs.Count < 28)) && (sw_rng.Randf() < 0.25f)))
                {
                    bog_mush_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, (sw_rng.Randf() * TAU), 0.0f)).Scaled((Vector3.One * sw_rng.RandfRange(1.2f, 1.65f))), new Vector3((lx + 0.2f), lh, (lz - 0.2f))));
                }
            }
        }
        StandardMaterial3D lily_mat = new StandardMaterial3D();
        lily_mat.AlbedoColor = new Color(0.16f, 0.38f, 0.14f);
        lily_mat.Roughness = 0.84f;
        lily_mat.Metallic = 0.0f;
        lily_mat.SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx;
        lily_mat.MetallicSpecular = 0.05f;
        lily_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        _spawn_batched_multimesh(warren_root, "RatSwampLilyPads", _build_lily_pad_mesh(), lily_mat, lily_xfs, false);
        StandardMaterial3D lotus_mat = new StandardMaterial3D();
        lotus_mat.AlbedoColor = new Color(0.84f, 0.78f, 0.72f);
        lotus_mat.Roughness = 0.80f;
        lotus_mat.Metallic = 0.0f;
        lotus_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        _spawn_batched_multimesh(warren_root, "RatSwampLotuses", _build_lotus_mesh(), lotus_mat, lotus_xfs, false);
        CylinderMesh stalk_mesh = new CylinderMesh();
        stalk_mesh.TopRadius = 0.018f;
        stalk_mesh.BottomRadius = 0.042f;
        stalk_mesh.Height = 1.0f;
        stalk_mesh.RadialSegments = 5;
        StandardMaterial3D stalk_mat = new StandardMaterial3D();
        stalk_mat.AlbedoColor = new Color(0.20f, 0.34f, 0.12f);
        stalk_mat.Roughness = 0.88f;
        stalk_mat.MetallicSpecular = 0.04f;
        _spawn_batched_multimesh(warren_root, "RatSwampCattailStalks", stalk_mesh, stalk_mat, reed_xfs, true, new Vector3(0.0f, 0.5f, 0.0f));
        CylinderMesh head_mesh = new CylinderMesh();
        head_mesh.TopRadius = 0.048f;
        head_mesh.BottomRadius = 0.052f;
        head_mesh.Height = 0.26f;
        head_mesh.RadialSegments = 6;
        StandardMaterial3D head_mat = new StandardMaterial3D();
        head_mat.AlbedoColor = new Color(0.24f, 0.14f, 0.07f);
        head_mat.Roughness = 0.96f;
        head_mat.MetallicSpecular = 0.01f;
        _spawn_batched_multimesh(warren_root, "RatSwampCattailHeads", head_mesh, head_mat, head_xfs, true);
        if (!((bog_fern_xfs.Count == 0)))
        {
            CavePropFX.spawn_gltf_batch(warren_root, "RatSwampFerns", "res://assets/nature/Fern_1.gltf", bog_fern_xfs);
        }
        if (!((bog_plant_xfs.Count == 0)))
        {
            CavePropFX.spawn_gltf_batch(warren_root, "RatSwampPlants", "res://assets/nature/Plant_1.gltf", bog_plant_xfs);
        }
        if (!((bog_mush_xfs.Count == 0)))
        {
            CavePropFX.spawn_gltf_batch(warren_root, "RatSwampMushrooms", "res://assets/nature/Mushroom_Common.gltf", bog_mush_xfs);
        }
    }

    public void _spawn_batched_multimesh(Node3D parent, string node_name, Mesh mesh, Material mat, List<Transform3D> xforms, bool cast_shad, Vector3 local_offset = default)
    {
        if (((xforms.Count == 0) || (mesh == null)))
        {
            return;
        }
        MultiMesh mm = new MultiMesh();
        mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        mm.Mesh = mesh;
        mm.InstanceCount = xforms.Count;
        Transform3D off_xf = new Transform3D(Basis.Identity, local_offset);
        for (int i = 0; i < xforms.Count; i++)
        {
            mm.SetInstanceTransform(i, (xforms[i] * off_xf));
        }
        MultiMeshInstance3D mmi = new MultiMeshInstance3D();
        mmi.Name = node_name;
        mmi.Multimesh = mm;
        mmi.MaterialOverride = mat;
        mmi.CastShadow = (cast_shad ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        parent.AddChild(mmi);
    }

    public ArrayMesh _build_lily_pad_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int segs = 14;
        float gap = 0.42f;
        for (int i = 0; i < segs; i++)
        {
            float a0 = (gap + (((TAU - (gap * 2.0f))) * (((float)(i) / (float)(segs)))));
            float a1 = (gap + (((TAU - (gap * 2.0f))) * (((float)((i + 1)) / (float)(segs)))));
            st.SetNormal(Vector3.Up);
            st.AddVertex(new Vector3(0.0f, 0.0f, 0.0f));
            st.SetNormal(Vector3.Up);
            st.AddVertex(new Vector3(cos(a0), 0.015f, sin(a0)));
            st.SetNormal(Vector3.Up);
            st.AddVertex(new Vector3(cos(a1), 0.015f, sin(a1)));
        }
        return st.Commit();
    }

    public ArrayMesh _build_lotus_mesh()
    {
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int petals = 6;
        for (int i = 0; i < petals; i++)
        {
            float ang = ((TAU * (float)(i)) / (float)(petals));
            Vector3 dir = new Vector3(cos(ang), 0.0f, sin(ang));
            Vector3 side = (new Vector3(-dir.Z, 0.0f, dir.X) * 0.28f);
            st.SetNormal(Vector3.Up);
            st.AddVertex(new Vector3(0.0f, 0.0f, 0.0f));
            st.SetNormal(Vector3.Up);
            st.AddVertex((((dir * 0.55f) + side) + new Vector3(0.0f, 0.22f, 0.0f)));
            st.SetNormal(Vector3.Up);
            st.AddVertex((((dir * 0.55f) - side) + new Vector3(0.0f, 0.22f, 0.0f)));
        }
        return st.Commit();
    }

    public void _build_world_waystones(Node waystones_region = null)
    {
        Node3D road_root = new Node3D();
        road_root.Name = "WorldWaystones";
        AddChild(road_root);
        List<GArray> waystones = new List<GArray>();
        if (((waystones_region != null) && waystones_region.HasMethod("get_waystone_markers")))
        {
            GArray markers = VArr(waystones_region.Call("get_waystone_markers"));
            foreach (Variant _it63 in markers)
            {
                GDict m = VDict(_it63);
                waystones.Add(new GArray { m["xz"], VFloat(m["yaw"]), "Waystone" });
            }
        }
        if ((waystones.Count == 0))
        {
            waystones = new List<GArray> { new GArray { new Vector2(-84.0f, 99.0f), 0.72f, "BasinSouthFork" }, new GArray { new Vector2(-108.0f, 154.0f), 0.65f, "CentralTrailShrine" }, new GArray { new Vector2(209.0f, 193.0f), 0.58f, "RatTrailApproaching" }, new GArray { new Vector2(468.0f, 442.0f), -0.35f, "RatWarrenFork" }, new GArray { new Vector2(-326.0f, 398.0f), 0.68f, "WebwoodEdgeCairn" }, new GArray { new Vector2(-528.0f, 306.0f), -0.15f, "WesternMoorShrine" }, new GArray { new Vector2(-751.0f, 346.0f), 0.20f, "CryptRoadLantern" }, new GArray { new Vector2(147.0f, -112.0f), -0.82f, "WolfTrailFord" }, new GArray { new Vector2(163.0f, -146.0f), -0.65f, "WolfCragThreshold" } };
        }
        List<Transform3D> fern_xfs = new List<Transform3D>();
        for (int wi = 0; wi < waystones.Count; wi++)
        {
            Vector2 wz = WorldLandmarks.project_off_world_road(VVec2(waystones[wi][0]), 7.6f);
            float wy = _sample_h(wz.X, wz.Y);
            if (((wy < 7.0f) || (wy > 110.0f)))
            {
                continue;
            }
            float yaw = VFloat(waystones[wi][1]);
            Vector3 p_pos = new Vector3(wz.X, (wy - 0.12f), wz.Y);
            Node3D wp = _place_piece(road_root, "pillar_decorated.gltf.glb", p_pos, yaw, new Vector3(1.25f, 1.35f, 1.25f));
            if ((wp != null))
            {
                _apply_mat_recursive(wp, _speleothem_mat);
            }
            _add_box_body(road_root, new Vector3(wz.X, (wy + 1.55f), wz.Y), new Vector3(1.5f, 3.3f, 1.5f), LAYER_OBSTACLES);
            _place_piece(road_root, "torch_mounted.gltf.glb", (new Vector3(wz.X, (wy + 2.75f), wz.Y) + new Vector3(0.0f, 0.0f, 0.56f).Rotated(Vector3.Up, yaw)), yaw, (Vector3.One * 1.55f));
            _fire_seed_counter += 1;
            Vector3 flame_p = (new Vector3(wz.X, (wy + 3.32f), wz.Y) + new Vector3(0.0f, 0.0f, 0.92f).Rotated(Vector3.Up, yaw));
            CavePropFX.attach_torch_fire(road_root, flame_p, _fire_seed_counter, 0.56f);
            _add_flicker_light(road_root, (flame_p + new Vector3(0.0f, 0.35f, 0.0f)), new Color(1.0f, 0.68f, 0.28f), 1.9f, 13.5f);
            Vector2 rock_cand_a = (wz + (new Vector2(cos((yaw + 1.4f)), sin((yaw + 1.4f))) * 1.45f));
            Vector2 rock_cand_b = (wz - (new Vector2(cos((yaw + 1.4f)), sin((yaw + 1.4f))) * 1.45f));
            Vector2 rock_xz = ((WorldLandmarks.min_dist_to_world_road(rock_cand_a.X, rock_cand_a.Y) >= WorldLandmarks.min_dist_to_world_road(rock_cand_b.X, rock_cand_b.Y)) ? rock_cand_a : rock_cand_b);
            float rx = rock_xz.X;
            float rz = rock_xz.Y;
            CavePropFX.spawn_fractured_boulder(road_root, new Vector3(rx, (_sample_h(rx, rz) + 0.18f), rz), new Vector3(0.75f, 0.55f, 0.68f), _granite_shader_mat, (500 + wi), false);
            for (int fi = 0; fi < 2; fi++)
            {
                float fang = ((yaw + ((float)(fi) * 2.2f)) - 0.8f);
                float fx = (wz.X + (cos(fang) * 1.55f));
                float fz = (wz.Y + (sin(fang) * 1.55f));
                if ((WorldLandmarks.min_dist_to_world_road(fx, fz) >= 5.6f))
                {
                    fern_xfs.Add(new Transform3D(Basis.FromEuler(new Vector3(0.0f, fang, 0.0f)).Scaled((Vector3.One * 1.15f)), new Vector3(fx, (_sample_h(fx, fz) - 0.04f), fz)));
                }
            }
        }
        if (!((fern_xfs.Count == 0)))
        {
            CavePropFX.spawn_gltf_batch(road_root, "WaystoneFerns", "res://assets/nature/Fern_1.gltf", fern_xfs);
        }
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (Engine.IsEditorHint())
        {
            return;
        }
        _time_acc += delta;
        foreach (GDict fl in _flicker_lights)
        {
            OmniLight3D l = VObj<OmniLight3D>(fl["light"]);
            if ((l != null))
            {
                float ph = VFloat(fl["phase"]);
                l.LightEnergy = (VFloat(fl["base"]) * (((1.0f + (0.09f * sin(((_time_acc * 6.8f) + ph)))) + (0.05f * cos(((_time_acc * 12.3f) + (ph * 1.4f)))))));
            }
        }
        if ((_warren_interior == null))
        {
            return;
        }
        if (((_slime_ref == null) || !(is_instance_valid(_slime_ref))))
        {
            _slime_ref = (GetTree().GetFirstNodeInGroup("player_slime") as Node3D);
        }
        if ((_slime_ref == null))
        {
            return;
        }
        float d2 = new Vector2((_slime_ref.GlobalPosition.X - WorldLandmarks.RAT_WARREN_MOUTH.X), (_slime_ref.GlobalPosition.Z - (252.0f + WorldLandmarks.RAT_WARREN_OFFSET.Y))).LengthSquared();
        bool far = (d2 > 22500.0f);
        if ((far != _warren_culled))
        {
            _warren_culled = far;
            _warren_interior.Visible = !(far);
        }
    }
}
