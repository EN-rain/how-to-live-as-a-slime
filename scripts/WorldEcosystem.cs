using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WorldEcosystem : Node3D
{
    [ExportGroup("Wildlife Habitat Weight-Paint")]
    [Export]
    public Texture2D wildlife_weight_mask_override = null;
    private ActorArchetype __backing_wolf_alpha_archetype;
    [ExportGroup("Actor Archetypes")]
    [Export]
    public ActorArchetype wolf_alpha_archetype { get => __backing_wolf_alpha_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/wolf_alpha.tres"); set => __backing_wolf_alpha_archetype = value; }
    private ActorArchetype __backing_wolf_timber_archetype;
    [Export]
    public ActorArchetype wolf_timber_archetype { get => __backing_wolf_timber_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/wolf_timber.tres"); set => __backing_wolf_timber_archetype = value; }
    private ActorArchetype __backing_spider_broodmother_archetype;
    [Export]
    public ActorArchetype spider_broodmother_archetype { get => __backing_spider_broodmother_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/spider_broodmother.tres"); set => __backing_spider_broodmother_archetype = value; }
    private ActorArchetype __backing_spider_weaver_archetype;
    [Export]
    public ActorArchetype spider_weaver_archetype { get => __backing_spider_weaver_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/spider_weaver.tres"); set => __backing_spider_weaver_archetype = value; }
    private ActorArchetype __backing_spider_spiderling_archetype;
    [Export]
    public ActorArchetype spider_spiderling_archetype { get => __backing_spider_spiderling_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/spider_spiderling.tres"); set => __backing_spider_spiderling_archetype = value; }
    private ActorArchetype __backing_rat_king_archetype;
    [Export]
    public ActorArchetype rat_king_archetype { get => __backing_rat_king_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/rat_king.tres"); set => __backing_rat_king_archetype = value; }
    private ActorArchetype __backing_rat_sewer_archetype;
    [Export]
    public ActorArchetype rat_sewer_archetype { get => __backing_rat_sewer_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/rat_sewer.tres"); set => __backing_rat_sewer_archetype = value; }
    private ActorArchetype __backing_skeleton_warrior_archetype;
    [Export]
    public ActorArchetype skeleton_warrior_archetype { get => __backing_skeleton_warrior_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/skeleton_warrior.tres"); set => __backing_skeleton_warrior_archetype = value; }
    private ActorArchetype __backing_skeleton_overlord_archetype;
    [Export]
    public ActorArchetype skeleton_overlord_archetype { get => __backing_skeleton_overlord_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/skeleton_overlord.tres"); set => __backing_skeleton_overlord_archetype = value; }
    private ActorArchetype __backing_villager_citizen_archetype;
    [Export]
    public ActorArchetype villager_citizen_archetype { get => __backing_villager_citizen_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/villager_citizen.tres"); set => __backing_villager_citizen_archetype = value; }
    private ActorArchetype __backing_wildlife_critter_archetype;
    [Export]
    public ActorArchetype wildlife_critter_archetype { get => __backing_wildlife_critter_archetype ??= GD.Load<ActorArchetype>("res://resources/actors/wildlife_critter.tres"); set => __backing_wildlife_critter_archetype = value; }
    public const float SPATIAL_CELL_SIZE = 6.0f;
    public const int PROJ_POOL_SIZE = 16;
    public const int MAX_HP_BARS = 48;
    public VillageNavGraph nav_graph = new VillageNavGraph();
    public List<LivingActor> actors = new List<LivingActor>();
    public List<LivingActor> _village_actors = new List<LivingActor>();
    public List<LivingActor> _hostile_actors = new List<LivingActor>();
    public Slime player_slime = null;
    public TerrainScene _terrain = null;
    public Node _village_root = null;
    public WorldTimeWeather _time_weather = null;
    public CaveAtmosphere _cave_atm = null;
    public bool _dock_cache_done = false;
    public bool _has_dock = false;
    public Vector2 _dock_shore_xy = Vector2.Zero;
    public Vector2 _dock_fwd = Vector2.Up;
    public Vector2 _dock_right = Vector2.Right;
    private Resource __backing__actor_shader;
    public Resource _actor_shader { get => __backing__actor_shader ??= GD.Load<Resource>("res://shaders/actor_matte.gdshader"); set => __backing__actor_shader = value; }
    public GDict _mat_cache = new GDict();
    public GDict _normalized_mesh_cache = new GDict();
    public GDict _model_y_bounds_cache = new GDict();
    private readonly Dictionary<string, PackedScene> _equipmentScenes = new();
    public StandardMaterial3D _mat_glow_eye;
    private readonly Dictionary<long, List<LivingActor>> _spatialGrid = new(128);
    public float _village_provoked_timer = 0.0f;
    private readonly Dictionary<StringName, float> _groupProvokedTimers = new();
    private readonly List<StringName> _expiredPacksScratch = new(16);
    public float _slime_bounce_cd = 0.0f;
    public int _frame_counter = 0;
    public ActorModelLibrary model_library = new ActorModelLibrary();
    private sealed class ProjectileEntry
    {
        public Node3D Node;
        public Node3D Arrow;
        public MeshInstance3D Bolt;
        public bool Active;
        public Vector3 Vel;
        public float Life;
        public float Dmg;
        public LivingActor.Faction Faction;
        public LivingActor Shooter;
        public StringName ShooterPack = new StringName("");
        public bool IsSpell;
    }
    private readonly List<ProjectileEntry> _projectiles = new(PROJ_POOL_SIZE);
    private static readonly StringName SN_EMPTY = new StringName("");
    private static long PackCell(int cx, int cz) => ((long)cx << 32) | (uint)cz;
    public int _active_projectile_count = 0;
    public MultiMeshInstance3D _hp_bar_mm = null;
    public QuadMesh _hp_bar_im_quad = null;

    public override void _Ready()
    {
        AddToGroup("world_ecosystem");
        _build_shared_eye_mat();
        _build_projectile_pool();
        _build_hp_bar_multimesh();
        CallDeferred("_initialize_ecosystem");
    }

    public async void _initialize_ecosystem()
    {
        var desktopBoot = DesktopWorldBoot.For(this);
        if (desktopBoot != null && !await desktopBoot.TerrainReady) return;
        Node root = GetParent();
        if ((root != null))
        {
            player_slime = (root.GetNodeOrNull("Slime") as Slime);
            _terrain = root.GetNodeOrNull("TerrainScene") as TerrainScene;
            _time_weather = (root.GetNodeOrNull("WorldTimeWeather") as WorldTimeWeather);
            while ((is_instance_valid(_terrain) && _terrain._android_build_in_progress))
            {
                if (!(IsInsideTree()))
                {
                    return;
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            if (!(IsInsideTree()))
            {
                return;
            }
            if (is_instance_valid(_terrain))
            {
                _village_root = _terrain.GetNodeOrNull("Village");
                Node cs = _terrain.GetNodeOrNull("CaveSystem");
                if ((cs != null))
                {
                    _cave_atm = cs.GetNodeOrNull("CaveAtmosphere") as CaveAtmosphere;
                }
            }
        }
        if (desktopBoot == null)
        {
            nav_graph.build(_village_root);
            _scan_model_library();
            _spawn_all_populations();
            _register_territory_expansion();
            return;
        }
        try
        {
            await desktopBoot.PaintPhase("Connecting paths and local routes…");
            nav_graph.build(_village_root);
            _scan_model_library();
            await desktopBoot.PaintPhase("Placing wildlife and villagers…");
            await SpawnAllPopulations(desktopBoot);
            await desktopBoot.PaintPhase("Opening up the nearby territories…");
            _register_territory_expansion();
            desktopBoot.MarkPopulated();
        }
        catch (Exception error)
        {
            desktopBoot.Fail(error);
        }
    }

    // The QA-only switch gives the same build an unmodified-world baseline.
    private void _register_territory_expansion()
    {
        if (!is_instance_valid(_terrain) ||
            Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-territory-expansion") >= 0)
            return;

        var expansion = new Node3D { Name = "TerritoryExpansion" };
        AddChild(expansion);
        var wildlife = new Node3D { Name = "Wildlife" };
        var humanoids = new Node3D { Name = "Humanoids" };
        expansion.AddChild(wildlife);
        expansion.AddChild(humanoids);
        WildlifeTerritories.Add(this, _terrain, wildlife);
        RegisterHumanoidTerritories(humanoids);
    }

    partial void RegisterHumanoidTerritories(Node3D root);

    public void _scan_model_library()
    {
        model_library.build();
        print(Format("[WorldEcosystem] actor models auto-detected: %s", str(model_library.category_counts())));
        foreach (string note in model_library.scan_notes())
        {
            push_warning(("[WorldEcosystem] model library: " + note));
        }
    }

    public void _build_shared_eye_mat()
    {
        _mat_glow_eye = new StandardMaterial3D();
        _mat_glow_eye.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        _mat_glow_eye.AlbedoColor = new Color(0.55f, 0.96f, 1.0f);
        _mat_glow_eye.EmissionEnabled = true;
        _mat_glow_eye.Emission = new Color(0.45f, 0.92f, 1.0f);
        _mat_glow_eye.EmissionEnergyMultiplier = 2.0f;
    }

    public void _build_projectile_pool()
    {
        PackedScene arrow_scene = (GD.Load("res://assets/npcs/arrow.gltf") as PackedScene);
        SphereMesh bolt_mesh = new SphereMesh();
        bolt_mesh.Radius = 0.16f;
        bolt_mesh.Height = 0.32f;
        bolt_mesh.RadialSegments = 8;
        bolt_mesh.Rings = 4;
        StandardMaterial3D bolt_mat = new StandardMaterial3D();
        bolt_mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        bolt_mat.AlbedoColor = new Color(1.0f, 0.48f, 0.92f);
        bolt_mat.EmissionEnabled = true;
        bolt_mat.Emission = new Color(0.95f, 0.32f, 1.0f);
        bolt_mat.EmissionEnergyMultiplier = 2.4f;
        for (int i = 0; i < PROJ_POOL_SIZE; i++)
        {
            Node3D holder = new Node3D();
            holder.Visible = false;
            holder.Name = Format("Proj_%d", i);
            Node3D arrow_vis = null;
            if ((arrow_scene != null))
            {
                arrow_vis = (arrow_scene.Instantiate() as Node3D);
                _normalize_node_materials(arrow_vis);
                arrow_vis.Rotation = arrow_vis.Rotation with { X = (PI * 0.5f) };
                holder.AddChild(arrow_vis);
            }
            MeshInstance3D bolt_vis = new MeshInstance3D();
            bolt_vis.Mesh = bolt_mesh;
            bolt_vis.MaterialOverride = bolt_mat;
            bolt_vis.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            bolt_vis.Visible = false;
            holder.AddChild(bolt_vis);
            AddChild(holder);
            _projectiles.Add(new ProjectileEntry
            {
                Node = holder,
                Arrow = arrow_vis,
                Bolt = bolt_vis,
                Active = false,
                Vel = Vector3.Zero,
                Life = 0.0f,
                Dmg = 14.0f,
                Faction = LivingActor.Faction.HOSTILE,
                Shooter = null,
                IsSpell = false,
            });
        }
    }

    public void _build_hp_bar_multimesh()
    {
        _hp_bar_mm = new MultiMeshInstance3D();
        _hp_bar_mm.Name = "ActorHPBars";
        _hp_bar_mm.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        QuadMesh q = new QuadMesh();
        q.Size = new Vector2(1.15f, 0.14f);
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        mat.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        mat.BillboardKeepScale = true;
        mat.VertexColorUseAsAlbedo = true;
        mat.NoDepthTest = false;
        q.Material = mat;
        _hp_bar_im_quad = q;
        MultiMesh mm = new MultiMesh();
        mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        mm.UseColors = true;
        mm.InstanceCount = MAX_HP_BARS;
        mm.VisibleInstanceCount = 0;
        mm.Mesh = q;
        _hp_bar_mm.Multimesh = mm;
        AddChild(_hp_bar_mm);
    }

    public void _spawn_all_populations() => SpawnAllPopulations(null).GetAwaiter().GetResult();

    private async Task SpawnAllPopulations(DesktopWorldBoot boot)
    {
        Vector2 vc = new Vector2(VillageBuilder.VILLAGE_CENTER.X, VillageBuilder.VILLAGE_CENTER.Z);
        List<Vector2> guard_posts = nav_graph.get_guard_posts();
        List<GDict> stalls = nav_graph.get_stall_spots();
        List<GDict> socials = nav_graph.get_social_spots();
        List<Vector2> fisher_route = nav_graph.get_fisherman_route();
        List<Vector2> paddocks = nav_graph.get_paddock_spots();
        List<Vector2> gate_outs = nav_graph.get_gate_approaches();
        for (int i = 0; i < 8; i++)
        {
            bool is_ranged = (((i == 1) || (i == 3)));
            string glb = (is_ranged ? "res://assets/npcs/Rogue.glb" : "res://assets/npcs/Knight.glb");
            int post_idx = (is_ranged ? i : ((4 + i)));
            Vector2 start_xz = (!((guard_posts.Count == 0)) ? guard_posts[(post_idx % guard_posts.Count)] : vc);
            List<Vector2> patrol = new List<Vector2>();
            if (!((guard_posts.Count == 0)))
            {
                for (int step = 0; step < 4; step++)
                {
                    patrol.Add(guard_posts[(((post_idx + step)) % guard_posts.Count)]);
                }
            }
            _spawn_actor(new GDict { { "name", (is_ranged ? "Crossbow Guard" : "Town Guard") }, { "category", "npc" }, { "glb", glb }, { "scale", 1.30f }, { "faction", (int)(LivingActor.Faction.VILLAGE) }, { "role", (int)(LivingActor.RoleKind.GUARD) }, { "attack_kind", (int)((is_ranged ? LivingActor.AttackKind.RANGED_BOW : LivingActor.AttackKind.MELEE)) }, { "pos_xz", start_xz }, { "patrol", Variant.From(patrol.ToArray()) }, { "hp", 145.0f }, { "walk_spd", 2.9f }, { "run_spd", 5.9f }, { "range", (is_ranged ? 14.0f : 2.5f) }, { "aggro", 24.0f }, { "dmg", (!(is_ranged) ? 18.0f : 14.0f) }, { "cd", (is_ranged ? 1.35f : 1.10f) }, { "hp_h", 3.25f }, { "rad", 0.85f }, { "eq_r", (is_ranged ? "res://assets/npcs/crossbow_1handed.gltf" : "res://assets/npcs/sword_1handed.gltf") }, { "eq_l", (is_ranged ? "" : "res://assets/npcs/shield_badge.gltf") } });
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        float fallback_yaw = (PI * 0.5f);
        GArray villager_defs = new GArray { new GDict { { "name", "Market Merchant" }, { "glb", "res://assets/npcs/Rogue_Hooded.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((stalls.Count > 0) ? VVec2(stalls[0]["pos"]) : (vc + (new Vector2(-10.4f, -8.6f) * 1.4f))) }, { "yaw", ((stalls.Count > 0) ? VFloat(stalls[0]["yaw"]) : fallback_yaw) }, { "work", "Cheer" }, { "start_work", true } }, new GDict { { "name", "Produce Vendor" }, { "glb", "res://assets/npcs/Rogue.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((stalls.Count > 1) ? VVec2(stalls[1]["pos"]) : (vc + (new Vector2(-10.4f, -4.6f) * 1.4f))) }, { "yaw", ((stalls.Count > 1) ? VFloat(stalls[1]["yaw"]) : fallback_yaw) }, { "work", "Interact" }, { "start_work", true } }, new GDict { { "name", "Tea & Herb Seller" }, { "glb", "res://assets/npcs/Mage.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "res://assets/npcs/mug_full.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((stalls.Count > 2) ? VVec2(stalls[2]["pos"]) : (vc + (new Vector2(-10.4f, 4.6f) * 1.4f))) }, { "yaw", ((stalls.Count > 2) ? VFloat(stalls[2]["yaw"]) : fallback_yaw) }, { "work", "Use_Item" }, { "start_work", true } }, new GDict { { "name", "Bakery Keeper" }, { "glb", "res://assets/npcs/Barbarian.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((stalls.Count > 3) ? VVec2(stalls[3]["pos"]) : (vc + (new Vector2(10.4f, -4.6f) * 1.4f))) }, { "yaw", ((stalls.Count > 3) ? VFloat(stalls[3]["yaw"]) : -fallback_yaw) }, { "work", "Cheer" }, { "start_work", true } }, new GDict { { "name", "Spice & Barrel Trader" }, { "glb", "res://assets/npcs/Rogue_Hooded.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((stalls.Count > 4) ? VVec2(stalls[4]["pos"]) : (vc + (new Vector2(10.4f, 4.6f) * 1.4f))) }, { "yaw", ((stalls.Count > 4) ? VFloat(stalls[4]["yaw"]) : -fallback_yaw) }, { "work", "Interact" }, { "start_work", true } }, new GDict { { "name", "Market Shopper" }, { "glb", "res://assets/npcs/Barbarian.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((socials.Count > 0) ? VVec2(socials[0]["pos"]) : (vc + (new Vector2(-6.3f, -8.6f) * 1.4f))) }, { "yaw", ((socials.Count > 0) ? VFloat(socials[0]["yaw"]) : -fallback_yaw) }, { "work", "Interact" }, { "start_work", true } }, new GDict { { "name", "Town Browser" }, { "glb", "res://assets/npcs/Rogue.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((socials.Count > 3) ? VVec2(socials[3]["pos"]) : (vc + (new Vector2(6.3f, -8.6f) * 1.4f))) }, { "yaw", ((socials.Count > 3) ? VFloat(socials[3]["yaw"]) : fallback_yaw) }, { "work", "Use_Item" }, { "start_work", true } }, new GDict { { "name", "Well Gossip" }, { "glb", "res://assets/npcs/Rogue_Hooded.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((socials.Count > 6) ? VVec2(socials[6]["pos"]) : (vc + (new Vector2(-2.8f, 2.8f) * 1.4f))) }, { "yaw", ((socials.Count > 6) ? VFloat(socials[6]["yaw"]) : -0.8f) }, { "work", "Cheer" }, { "start_work", true } }, new GDict { { "name", "Villager Guest" }, { "glb", "res://assets/npcs/Mage.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((socials.Count > 7) ? VVec2(socials[7]["pos"]) : (vc + (new Vector2(2.8f, -2.8f) * 1.4f))) }, { "yaw", ((socials.Count > 7) ? VFloat(socials[7]["yaw"]) : 2.3f) }, { "work", "Interact" }, { "start_work", true } }, new GDict { { "name", "Innkeeper" }, { "glb", "res://assets/npcs/Barbarian.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "eq_r", "res://assets/npcs/mug_full.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (vc + (new Vector2(-15.2f, -7.8f) * 1.4f)) }, { "yaw", fallback_yaw }, { "work", "Cheer" }, { "start_work", true } }, new GDict { { "name", "Inn Patron" }, { "glb", "res://assets/npcs/Rogue.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "res://assets/npcs/mug_full.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((socials.Count > 9) ? VVec2(socials[9]["pos"]) : (vc + (new Vector2(-13.1f, -9.8f) * 1.4f))) }, { "yaw", ((socials.Count > 9) ? VFloat(socials[9]["yaw"]) : -fallback_yaw) }, { "work", "Sit_Chair_Idle" }, { "start_work", true } }, new GDict { { "name", "Village Blacksmith" }, { "glb", "res://assets/npcs/Barbarian.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "res://assets/npcs/axe_1handed.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (vc + (new Vector2(6.9f, 14.5f) * 1.4f)) }, { "yaw", -fallback_yaw }, { "work", "Interact" }, { "start_work", true } }, new GDict { { "name", "Town Apothecary" }, { "glb", "res://assets/npcs/Mage.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "res://assets/npcs/staff.gltf" }, { "eq_l", "res://assets/npcs/spellbook_open.gltf" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", ((socials.Count > 4) ? VVec2(socials[4]["pos"]) : (vc + (new Vector2(6.3f, -4.6f) * 1.4f))) }, { "yaw", ((socials.Count > 4) ? VFloat(socials[4]["yaw"]) : fallback_yaw) }, { "work", "Use_Item" }, { "start_work", true } }, new GDict { { "name", "Court Scholar" }, { "glb", "res://assets/npcs/Mage.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "eq_r", "res://assets/npcs/spellbook_open.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", ((socials.Count > 12) ? VVec2(socials[12]["pos"]) : (vc + (new Vector2(-5.2f, -13.8f) * 1.4f))) }, { "yaw", ((socials.Count > 12) ? VFloat(socials[12]["yaw"]) : 0.2f) }, { "work", "Use_Item" }, { "start_work", true } }, new GDict { { "name", "Harbor Fisherman" }, { "glb", "res://assets/npcs/Rogue.glb" }, { "role", (int)(LivingActor.RoleKind.FISHERMAN) }, { "eq_r", "" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (!((fisher_route.Count == 0)) ? fisher_route[(fisher_route.Count - 1)] : (vc + new Vector2(80, 120))) }, { "patrol", Variant.From(fisher_route.ToArray()) } } };
        foreach (Variant vd in villager_defs)
        {
            GDict v_cfg = new GDict { { "name", VDict(vd)["name"] }, { "category", "npc" }, { "glb", VDict(vd)["glb"] }, { "scale", 1.30f }, { "faction", (int)(LivingActor.Faction.VILLAGE) }, { "role", VDict(vd)["role"] }, { "attack_kind", VDict(vd)["kind"] }, { "pos_xz", VDict(vd)["pos"] }, { "patrol", DGet(VDict(vd), "patrol", new GArray()) }, { "hp", 95.0f }, { "walk_spd", 2.45f }, { "run_spd", 4.9f }, { "range", (((LivingActor.AttackKind)VInt(VDict(vd)["kind"]) == LivingActor.AttackKind.RANGED_SPELL) ? 12.0f : 2.35f) }, { "aggro", 15.0f }, { "dmg", 12.0f }, { "cd", 1.35f }, { "hp_h", 3.25f }, { "rad", 0.85f }, { "eq_r", VDict(vd)["eq_r"] }, { "eq_l", VDict(vd)["eq_l"] }, { "work", DGet(VDict(vd), "work", "Interact") }, { "start_work", DGet(VDict(vd), "start_work", false) } };
            if (VDict(vd).ContainsKey("yaw"))
            {
                v_cfg["yaw"] = VDict(vd)["yaw"];
            }
            _spawn_actor(v_cfg);
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        GArray livestock = new GArray { new GDict { { "name", "Village Cow" }, { "glb", "res://assets/animals/Cow.glb" }, { "scale", 0.64f }, { "role", (int)(LivingActor.RoleKind.ANIMAL) }, { "pos", ((paddocks.Count > 0) ? paddocks[0] : (vc + (new Vector2(-44, 68) * 1.4f))) }, { "h", 2.6f }, { "rad", 1.05f } }, new GDict { { "name", "Spotted Cow" }, { "glb", "res://assets/animals/Cow.glb" }, { "scale", 0.62f }, { "role", (int)(LivingActor.RoleKind.ANIMAL) }, { "pos", ((paddocks.Count > 1) ? paddocks[1] : (vc + (new Vector2(44, 68) * 1.4f))) }, { "h", 2.55f }, { "rad", 1.05f } }, new GDict { { "name", "Chestnut Horse" }, { "glb", "res://assets/animals/Horse.glb" }, { "scale", 0.70f }, { "role", (int)(LivingActor.RoleKind.ANIMAL) }, { "pos", ((paddocks.Count > 2) ? paddocks[2] : (vc + (new Vector2(-78, -28) * 1.4f))) }, { "h", 3.0f }, { "rad", 1.05f } }, new GDict { { "name", "White Horse" }, { "glb", "res://assets/animals/Horse_White.glb" }, { "scale", 0.70f }, { "role", (int)(LivingActor.RoleKind.ANIMAL) }, { "pos", ((paddocks.Count > 3) ? paddocks[3] : (vc + (new Vector2(78, -28) * 1.4f))) }, { "h", 3.0f }, { "rad", 1.05f } }, new GDict { { "name", "Plaza Pup" }, { "glb", "res://assets/animals/ShibaInu.glb" }, { "scale", 0.46f }, { "role", (int)(LivingActor.RoleKind.DOG) }, { "pos", (vc + (new Vector2(-2.6f, 5.6f) * 1.4f)) }, { "h", 1.75f }, { "rad", 0.75f } }, new GDict { { "name", "Inn Hound" }, { "glb", "res://assets/animals/ShibaInu.glb" }, { "scale", 0.48f }, { "role", (int)(LivingActor.RoleKind.DOG) }, { "pos", (vc + (new Vector2(-12.6f, -4.0f) * 1.4f)) }, { "h", 1.80f }, { "rad", 0.75f } }, new GDict { { "name", "Gatehouse Hound" }, { "glb", "res://assets/animals/ShibaInu.glb" }, { "scale", 0.48f }, { "role", (int)(LivingActor.RoleKind.DOG) }, { "pos", (vc + (new Vector2(3.5f, 48.0f) * 1.4f)) }, { "h", 1.80f }, { "rad", 0.75f } } };
        foreach (Variant a in livestock)
        {
            bool is_dog = ((LivingActor.RoleKind)VInt(VDict(a)["role"]) == LivingActor.RoleKind.DOG);
            _spawn_actor(new GDict { { "name", VDict(a)["name"] }, { "category", "animal" }, { "glb", VDict(a)["glb"] }, { "scale", VDict(a)["scale"] }, { "faction", (int)((is_dog ? LivingActor.Faction.VILLAGE : LivingActor.Faction.NEUTRAL)) }, { "role", VDict(a)["role"] }, { "attack_kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos_xz", VDict(a)["pos"] }, { "hp", (is_dog ? 80.0f : 65.0f) }, { "walk_spd", 2.2f }, { "run_spd", 6.4f }, { "range", 2.1f }, { "aggro", (is_dog ? 15.0f : 0.0f) }, { "dmg", 10.0f }, { "cd", 1.0f }, { "hp_h", DGet(VDict(a), "h", 2.2f) }, { "rad", DGet(VDict(a), "rad", 0.90f) } });
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        Vector2 dock_shore_xz = (_has_dock ? _dock_shore_xy : new Vector2(656.6f, 2448.0f));
        if (((!(_has_dock) && (_village_root != null)) && _village_root.HasMeta("dock_shore_xy")))
        {
            Variant dv = _village_root.GetMeta("dock_shore_xy");
            if ((dv.VariantType == Variant.Type.Vector2))
            {
                dock_shore_xz = VVec2(dv);
            }
        }
        WildlifeHabitatMap habitat_map = new WildlifeHabitatMap();
        habitat_map.build_from_terrain(_terrain, vc, dock_shore_xz, wildlife_weight_mask_override);
        if (boot != null) await boot.PaintPhase("Finding habitats for wildlife.");
        List<GDict> wild_specs = await habitat_map.GenerateWildlifeSpawns(boot);
        if (boot != null) await boot.PaintPhase("Placing wildlife in their habitats.");
        foreach (GDict wa in wild_specs)
        {
            GDict w_cfg = new GDict { { "name", wa["name"] }, { "category", "animal" }, { "glb", wa["glb"] }, { "scale", (float)(DFloat(wa, "scale", 1.0f)) }, { "faction", (int)(LivingActor.Faction.NEUTRAL) }, { "role", (int)(LivingActor.RoleKind.ANIMAL) }, { "attack_kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos_xz", wa["pos"] }, { "tc", DGet(wa, "tc", wa["pos"]) }, { "tr", (float)(DFloat(wa, "tr", 38.0f)) }, { "hp", (float)(DFloat(wa, "hp", 55.0f)) }, { "walk_spd", (float)(DFloat(wa, "walk_spd", 2.6f)) }, { "run_spd", (float)(DFloat(wa, "run_spd", 7.2f)) }, { "range", 1.6f }, { "aggro", 0.0f }, { "dmg", 0.0f }, { "cd", 1.5f }, { "hp_h", (float)(DFloat(wa, "hp_h", DFloat(wa, "h", 1.4f))) }, { "rad", (float)(DFloat(wa, "rad", 0.55f)) } };
            if (wa.ContainsKey("target_height"))
            {
                w_cfg["target_height"] = VFloat(wa["target_height"]);
            }
            if (wa.ContainsKey("gait"))
            {
                w_cfg["gait"] = str(wa["gait"]);
            }
            _spawn_actor(w_cfg);
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        Vector2 rw_shift = (WorldLandmarks.RAT_WARREN_MOUTH - new Vector2(-235.0f, 415.0f));
        GArray beast_specs = new GArray { new GDict { { "name", "Alpha Dire Wolf" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.98f }, { "pos", new Vector2(290.0f, -244.0f) }, { "tc", new Vector2(290.0f, -240.0f) }, { "tr", 34.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 185.0f }, { "dmg", 20.0f }, { "h", 2.85f }, { "rad", 1.05f } }, new GDict { { "name", "Timber Wolf" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.76f }, { "pos", new Vector2(278.0f, -234.0f) }, { "tc", new Vector2(290.0f, -240.0f) }, { "tr", 42.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 95.0f }, { "dmg", 14.0f }, { "h", 2.25f }, { "rad", 0.90f } }, new GDict { { "name", "Timber Wolf" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.74f }, { "pos", new Vector2(302.0f, -236.0f) }, { "tc", new Vector2(290.0f, -240.0f) }, { "tr", 42.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 95.0f }, { "dmg", 14.0f }, { "h", 2.20f }, { "rad", 0.90f } }, new GDict { { "name", "Timber Wolf" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.78f }, { "pos", new Vector2(292.0f, -220.0f) }, { "tc", new Vector2(290.0f, -240.0f) }, { "tr", 46.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 95.0f }, { "dmg", 14.0f }, { "h", 2.30f }, { "rad", 0.90f } }, new GDict { { "name", "Crag Ridge Stalker" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.76f }, { "pos", new Vector2(270.0f, -226.0f) }, { "tc", new Vector2(280.0f, -230.0f) }, { "tr", 44.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 100.0f }, { "dmg", 15.0f }, { "h", 2.25f }, { "rad", 0.90f } }, new GDict { { "name", "Howlcrest Sentinel" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.78f }, { "pos", new Vector2(312.0f, -234.0f) }, { "tc", new Vector2(304.0f, -236.0f) }, { "tr", 44.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 100.0f }, { "dmg", 15.0f }, { "h", 2.30f }, { "rad", 0.90f } }, new GDict { { "name", "Pine Gorge Hunter" }, { "glb", "res://assets/mobs/Wolf.glb" }, { "scale", 0.74f }, { "pos", new Vector2(296.0f, -210.0f) }, { "tc", new Vector2(290.0f, -222.0f) }, { "tr", 48.0f }, { "lr", 105.0f }, { "pack", new StringName("wolf_pack") }, { "hp", 92.0f }, { "dmg", 14.0f }, { "h", 2.20f }, { "rad", 0.90f } }, new GDict { { "name", "Broodmother Spider" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 1.18f }, { "pos", new Vector2(-410.0f, 480.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 42.0f }, { "lr", 152.0f }, { "pack", new StringName("spider_brood") }, { "hp", 240.0f }, { "dmg", 22.0f }, { "h", 3.00f }, { "rad", 1.30f }, { "aggro", 26.0f }, { "run_spd", 7.0f } }, new GDict { { "name", "Broodguard Weaver" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.88f }, { "pos", new Vector2(-426.0f, 466.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 54.0f }, { "lr", 152.0f }, { "pack", new StringName("spider_brood") }, { "hp", 115.0f }, { "dmg", 15.0f }, { "h", 2.25f }, { "rad", 1.00f }, { "aggro", 24.0f }, { "run_spd", 7.2f } }, new GDict { { "name", "Broodguard Weaver" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.84f }, { "pos", new Vector2(-394.0f, 496.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 54.0f }, { "lr", 152.0f }, { "pack", new StringName("spider_brood") }, { "hp", 110.0f }, { "dmg", 15.0f }, { "h", 2.20f }, { "rad", 1.00f }, { "aggro", 24.0f }, { "run_spd", 7.2f } }, new GDict { { "name", "Broodguard Weaver" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.86f }, { "pos", new Vector2(-424.0f, 494.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 54.0f }, { "lr", 152.0f }, { "pack", new StringName("spider_brood") }, { "hp", 112.0f }, { "dmg", 15.0f }, { "h", 2.20f }, { "rad", 1.00f }, { "aggro", 24.0f }, { "run_spd", 7.2f } }, new GDict { { "name", "Broodguard Weaver" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.84f }, { "pos", new Vector2(-396.0f, 464.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 54.0f }, { "lr", 152.0f }, { "pack", new StringName("spider_brood") }, { "hp", 110.0f }, { "dmg", 15.0f }, { "h", 2.20f }, { "rad", 1.00f }, { "aggro", 24.0f }, { "run_spd", 7.2f } }, new GDict { { "name", "Webwood Spider" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.74f }, { "pos", new Vector2(-394.0f, 474.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 78.0f }, { "lr", 155.0f }, { "pack", new StringName("spider_brood") }, { "hp", 86.0f }, { "dmg", 13.0f }, { "h", 2.00f }, { "rad", 0.92f }, { "run_spd", 7.4f } }, new GDict { { "name", "Webwood Spider" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.72f }, { "pos", new Vector2(-426.0f, 488.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 78.0f }, { "lr", 155.0f }, { "pack", new StringName("spider_brood") }, { "hp", 84.0f }, { "dmg", 13.0f }, { "h", 1.95f }, { "rad", 0.92f }, { "run_spd", 7.4f } }, new GDict { { "name", "Webwood Spider" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.70f }, { "pos", new Vector2(-412.0f, 460.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 78.0f }, { "lr", 155.0f }, { "pack", new StringName("spider_brood") }, { "hp", 84.0f }, { "dmg", 13.0f }, { "h", 1.95f }, { "rad", 0.92f }, { "run_spd", 7.4f } }, new GDict { { "name", "Webwood Spider" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", 0.70f }, { "pos", new Vector2(-408.0f, 502.0f) }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 78.0f }, { "lr", 155.0f }, { "pack", new StringName("spider_brood") }, { "hp", 84.0f }, { "dmg", 13.0f }, { "h", 1.95f }, { "rad", 0.92f }, { "run_spd", 7.4f } }, new GDict { { "name", "Ruin Courtyard Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.00f }, { "pos", (new Vector2(-241.0f, 434.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 436.0f) + rw_shift) }, { "tr", 16.0f }, { "lr", 32.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 56.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Cloister Scavenger Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.02f }, { "pos", (new Vector2(-252.0f, 434.0f) + rw_shift) }, { "tc", (new Vector2(-252.0f, 434.0f) + rw_shift) }, { "tr", 12.0f }, { "lr", 26.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Watchtower Ruin Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.02f }, { "pos", (new Vector2(-218.0f, 431.0f) + rw_shift) }, { "tc", (new Vector2(-220.0f, 433.0f) + rw_shift) }, { "tr", 14.0f }, { "lr", 28.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Gatehouse Gnawer Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.98f }, { "pos", (new Vector2(-231.0f, 450.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 448.0f) + rw_shift) }, { "tr", 15.0f }, { "lr", 30.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 54.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Barbican Sentry Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.06f }, { "pos", (new Vector2(-236.0f, 486.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 486.0f) + rw_shift) }, { "tr", 14.0f }, { "lr", 28.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 60.0f }, { "dmg", 12.0f }, { "h", 1.60f }, { "rad", 0.80f } }, new GDict { { "name", "Granary Ruin Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.00f }, { "pos", (new Vector2(-264.0f, 442.0f) + rw_shift) }, { "tc", (new Vector2(-264.0f, 442.0f) + rw_shift) }, { "tr", 12.0f }, { "lr", 26.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Belfry Scavenger Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.02f }, { "pos", (new Vector2(-206.0f, 441.0f) + rw_shift) }, { "tc", (new Vector2(-206.0f, 441.0f) + rw_shift) }, { "tr", 12.0f }, { "lr", 26.0f }, { "pack", new StringName("rat_swarm") }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Plague Rat King" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.65f }, { "pos", (new Vector2(-235.0f, 320.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 323.0f) + rw_shift) }, { "tr", 15.0f }, { "lr", 26.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-257.0f, 313.0f) + rw_shift) }, { "bmax", (new Vector2(-213.0f, 349.0f) + rw_shift) }, { "hp", 185.0f }, { "dmg", 18.0f }, { "h", 2.40f }, { "rad", 1.15f } }, new GDict { { "name", "Sanctum Gnaw-Guard" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.10f }, { "pos", (new Vector2(-243.5f, 327.5f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 329.0f) + rw_shift) }, { "tr", 15.0f }, { "lr", 24.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-257.0f, 313.0f) + rw_shift) }, { "bmax", (new Vector2(-213.0f, 349.0f) + rw_shift) }, { "hp", 72.0f }, { "dmg", 13.0f }, { "h", 1.68f }, { "rad", 0.84f } }, new GDict { { "name", "Sanctum Gnaw-Guard" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.08f }, { "pos", (new Vector2(-226.5f, 328.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 329.0f) + rw_shift) }, { "tr", 15.0f }, { "lr", 24.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-257.0f, 313.0f) + rw_shift) }, { "bmax", (new Vector2(-213.0f, 349.0f) + rw_shift) }, { "hp", 72.0f }, { "dmg", 13.0f }, { "h", 1.68f }, { "rad", 0.84f } }, new GDict { { "name", "Sewer Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.96f }, { "pos", (new Vector2(-243.0f, 375.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 378.0f) + rw_shift) }, { "tr", 13.0f }, { "lr", 22.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-251.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-219.0f, 391.0f) + rw_shift) }, { "hp", 50.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Sewer Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.94f }, { "pos", (new Vector2(-227.0f, 376.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 378.0f) + rw_shift) }, { "tr", 13.0f }, { "lr", 22.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-251.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-219.0f, 391.0f) + rw_shift) }, { "hp", 50.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Sewer Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.00f }, { "pos", (new Vector2(-241.0f, 385.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 378.0f) + rw_shift) }, { "tr", 13.0f }, { "lr", 22.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-251.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-219.0f, 391.0f) + rw_shift) }, { "hp", 50.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Sewer Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.95f }, { "pos", (new Vector2(-228.0f, 387.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 378.0f) + rw_shift) }, { "tr", 13.0f }, { "lr", 22.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-251.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-219.0f, 391.0f) + rw_shift) }, { "hp", 50.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Burrow Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.98f }, { "pos", (new Vector2(-235.0f, 368.0f) + rw_shift) }, { "tc", (new Vector2(-235.0f, 378.0f) + rw_shift) }, { "tr", 13.0f }, { "lr", 22.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-251.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-219.0f, 391.0f) + rw_shift) }, { "hp", 50.0f }, { "dmg", 10.0f }, { "h", 1.50f }, { "rad", 0.78f } }, new GDict { { "name", "Cistern Bilge Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.00f }, { "pos", (new Vector2(-267.0f, 376.0f) + rw_shift) }, { "tc", (new Vector2(-270.0f, 378.0f) + rw_shift) }, { "tr", 11.0f }, { "lr", 18.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-283.0f, 365.0f) + rw_shift) }, { "bmax", (new Vector2(-257.0f, 390.0f) + rw_shift) }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Cistern Bilge Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.96f }, { "pos", (new Vector2(-273.0f, 382.0f) + rw_shift) }, { "tc", (new Vector2(-270.0f, 378.0f) + rw_shift) }, { "tr", 11.0f }, { "lr", 18.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-283.0f, 365.0f) + rw_shift) }, { "bmax", (new Vector2(-257.0f, 390.0f) + rw_shift) }, { "hp", 58.0f }, { "dmg", 11.0f }, { "h", 1.55f }, { "rad", 0.78f } }, new GDict { { "name", "Nest Scavenger Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.02f }, { "pos", (new Vector2(-199.0f, 374.0f) + rw_shift) }, { "tc", (new Vector2(-198.0f, 377.0f) + rw_shift) }, { "tr", 12.0f }, { "lr", 18.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-211.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-185.0f, 390.0f) + rw_shift) }, { "hp", 60.0f }, { "dmg", 11.0f }, { "h", 1.58f }, { "rad", 0.78f } }, new GDict { { "name", "Nest Scavenger Rat" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 0.98f }, { "pos", (new Vector2(-195.0f, 383.0f) + rw_shift) }, { "tc", (new Vector2(-198.0f, 377.0f) + rw_shift) }, { "tr", 12.0f }, { "lr", 18.0f }, { "pack", new StringName("rat_swarm") }, { "sub", 2 }, { "bmin", (new Vector2(-211.0f, 364.0f) + rw_shift) }, { "bmax", (new Vector2(-185.0f, 390.0f) + rw_shift) }, { "hp", 60.0f }, { "dmg", 11.0f }, { "h", 1.58f }, { "rad", 0.78f } } };
        for (int i = 0; i < 10; i++)
        {
            float ang = ((((float)(i) * TAU) / 10.0f) + 0.31f);
            float r = (6.5f + ((float)((i % 3)) * 4.5f));
            Vector2 pos = (new Vector2(-412.0f, 481.0f) + (new Vector2(cos(ang), sin(ang)) * r));
            beast_specs.Add(new GDict { { "name", "Brood Spiderling" }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", (0.40f + ((float)((i % 3)) * 0.02f)) }, { "pos", pos }, { "tc", new Vector2(-410.0f, 480.0f) }, { "tr", 28.0f }, { "lr", 115.0f }, { "pack", new StringName("spider_brood") }, { "hp", 36.0f }, { "dmg", 7.5f }, { "h", 1.25f }, { "rad", 0.68f }, { "aggro", 22.0f }, { "run_spd", 8.4f } });
        }
        GArray trail_spiders = new GArray { new GDict { { "name", "Webwood Ambush Spider" }, { "pos", new Vector2(-362.0f, 418.0f) }, { "scale", 0.76f }, { "hp", 94.0f }, { "dmg", 14.0f }, { "h", 2.05f }, { "rad", 0.94f }, { "spd", 7.5f } }, new GDict { { "name", "Webwood Skitterer" }, { "pos", new Vector2(-355.0f, 428.0f) }, { "scale", 0.54f }, { "hp", 54.0f }, { "dmg", 10.0f }, { "h", 1.55f }, { "rad", 0.76f }, { "spd", 8.1f } }, new GDict { { "name", "Brood Spiderling" }, { "pos", new Vector2(-374.0f, 434.0f) }, { "scale", 0.42f }, { "hp", 36.0f }, { "dmg", 7.5f }, { "h", 1.25f }, { "rad", 0.68f }, { "spd", 8.5f } }, new GDict { { "name", "Webwood Ambush Spider" }, { "pos", new Vector2(-382.0f, 446.0f) }, { "scale", 0.78f }, { "hp", 96.0f }, { "dmg", 14.0f }, { "h", 2.10f }, { "rad", 0.96f }, { "spd", 7.5f } }, new GDict { { "name", "Webwood Skitterer" }, { "pos", new Vector2(-376.0f, 456.0f) }, { "scale", 0.56f }, { "hp", 58.0f }, { "dmg", 10.5f }, { "h", 1.60f }, { "rad", 0.78f }, { "spd", 8.0f } }, new GDict { { "name", "Brood Spiderling" }, { "pos", new Vector2(-390.0f, 450.0f) }, { "scale", 0.44f }, { "hp", 38.0f }, { "dmg", 8.0f }, { "h", 1.30f }, { "rad", 0.70f }, { "spd", 8.4f } } };
        foreach (Variant ts in trail_spiders)
        {
            beast_specs.Add(new GDict { { "name", VDict(ts)["name"] }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", VDict(ts)["scale"] }, { "pos", VDict(ts)["pos"] }, { "tc", VDict(ts)["pos"] }, { "tr", 32.0f }, { "lr", 75.0f }, { "pack", new StringName("spider_brood") }, { "hp", VDict(ts)["hp"] }, { "dmg", VDict(ts)["dmg"] }, { "h", VDict(ts)["h"] }, { "rad", VDict(ts)["rad"] }, { "aggro", 24.0f }, { "run_spd", VDict(ts)["spd"] } });
        }
        GArray outer_nests = new GArray { new Vector2(-362.0f, 405.0f), new Vector2(-498.0f, 466.0f), new Vector2(-416.0f, 566.0f), new Vector2(-328.0f, 514.0f) };
        GArray nest_roles = new GArray { new GDict { { "name", "Webwood Ambush Spider" }, { "scale", 0.78f }, { "hp", 96.0f }, { "dmg", 14.0f }, { "h", 2.10f }, { "rad", 0.96f }, { "spd", 7.4f }, { "off", new Vector2(0.0f, 0.0f) } }, new GDict { { "name", "Webwood Stalker" }, { "scale", 0.66f }, { "hp", 78.0f }, { "dmg", 13.0f }, { "h", 1.85f }, { "rad", 0.88f }, { "spd", 7.6f }, { "off", new Vector2(10.0f, 7.0f) } }, new GDict { { "name", "Webwood Stalker" }, { "scale", 0.64f }, { "hp", 76.0f }, { "dmg", 12.0f }, { "h", 1.80f }, { "rad", 0.86f }, { "spd", 7.6f }, { "off", new Vector2(-9.0f, 9.0f) } }, new GDict { { "name", "Brood Spiderling" }, { "scale", 0.44f }, { "hp", 38.0f }, { "dmg", 8.0f }, { "h", 1.30f }, { "rad", 0.70f }, { "spd", 8.4f }, { "off", new Vector2(6.0f, -8.0f) } }, new GDict { { "name", "Brood Spiderling" }, { "scale", 0.40f }, { "hp", 34.0f }, { "dmg", 7.0f }, { "h", 1.22f }, { "rad", 0.68f }, { "spd", 8.5f }, { "off", new Vector2(-7.0f, -7.0f) } } };
        foreach (Variant nc in outer_nests)
        {
            foreach (Variant nr in nest_roles)
            {
                beast_specs.Add(new GDict { { "name", VDict(nr)["name"] }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", VDict(nr)["scale"] }, { "pos", (VVec2(nc) + VVec2(VDict(nr)["off"])) }, { "tc", nc }, { "tr", 46.0f }, { "lr", 82.0f }, { "pack", new StringName("spider_brood") }, { "hp", VDict(nr)["hp"] }, { "dmg", VDict(nr)["dmg"] }, { "h", VDict(nr)["h"] }, { "rad", VDict(nr)["rad"] }, { "aggro", 24.0f }, { "run_spd", VDict(nr)["spd"] } });
            }
        }
        GArray glade_packs = new GArray { new Vector2(-454.0f, 436.0f), new Vector2(-460.0f, 524.0f), new Vector2(-366.0f, 536.0f), new Vector2(-364.0f, 444.0f) };
        GArray glade_roles = new GArray { new GDict { { "name", "Webwood Weaver" }, { "scale", 0.74f }, { "hp", 92.0f }, { "dmg", 14.0f }, { "h", 2.00f }, { "rad", 0.92f }, { "spd", 7.4f }, { "off", new Vector2(0.0f, 0.0f) } }, new GDict { { "name", "Webwood Stalker" }, { "scale", 0.64f }, { "hp", 76.0f }, { "dmg", 12.0f }, { "h", 1.80f }, { "rad", 0.86f }, { "spd", 7.6f }, { "off", new Vector2(9.0f, -6.0f) } }, new GDict { { "name", "Webwood Skitterer" }, { "scale", 0.54f }, { "hp", 54.0f }, { "dmg", 10.0f }, { "h", 1.55f }, { "rad", 0.76f }, { "spd", 8.1f }, { "off", new Vector2(-8.0f, 6.0f) } }, new GDict { { "name", "Brood Spiderling" }, { "scale", 0.42f }, { "hp", 36.0f }, { "dmg", 7.5f }, { "h", 1.25f }, { "rad", 0.68f }, { "spd", 8.4f }, { "off", new Vector2(5.0f, 8.0f) } } };
        foreach (Variant gc in glade_packs)
        {
            foreach (Variant gr in glade_roles)
            {
                beast_specs.Add(new GDict { { "name", VDict(gr)["name"] }, { "glb", "res://assets/mobs/Spider.glb" }, { "scale", VDict(gr)["scale"] }, { "pos", (VVec2(gc) + VVec2(VDict(gr)["off"])) }, { "tc", gc }, { "tr", 42.0f }, { "lr", 96.0f }, { "pack", new StringName("spider_brood") }, { "hp", VDict(gr)["hp"] }, { "dmg", VDict(gr)["dmg"] }, { "h", VDict(gr)["h"] }, { "rad", VDict(gr)["rad"] }, { "aggro", 22.0f }, { "run_spd", VDict(gr)["spd"] } });
            }
        }
        Vector2 webwood_delta = Vector2.Zero;
        if (((_terrain != null) && _terrain.HasMethod("get_webwood_center")))
        {
            webwood_delta = (VVec2(_terrain.Call("get_webwood_center")) - WorldLandmarks.SPIDER_FOREST_CENTER);
        }
        GDict arch_map = new GDict { { "Alpha Dire Wolf", wolf_alpha_archetype }, { "Timber Wolf", wolf_timber_archetype }, { "Broodmother Spider", spider_broodmother_archetype }, { "Webwood Weaver", spider_weaver_archetype }, { "Brood Spiderling", spider_spiderling_archetype }, { "Plague Rat King", rat_king_archetype }, { "Sewer Rat", rat_sewer_archetype } };
        foreach (Variant bm in beast_specs)
        {
            ActorArchetype arch = VObj<ActorArchetype>(DGet(arch_map, VDict(bm)["name"], default));
            Vector2 b_pos = VVec2(VDict(bm)["pos"]);
            Vector2 b_tc = VVec2(VDict(bm)["tc"]);
            if (((new StringName(VStr(VDict(bm)["pack"])) == new StringName("spider_brood")) && !(webwood_delta.IsZeroApprox())))
            {
                b_pos += webwood_delta;
                b_tc += webwood_delta;
            }
            GDict b_cfg = new GDict { { "name", VDict(bm)["name"] }, { "category", "mob" }, { "glb", ((((arch != null) && !(string.IsNullOrEmpty(arch.glb_path)))) ? arch.glb_path : VStr(VDict(bm)["glb"])) }, { "scale", ((arch != null) ? arch.scale_factor : VFloat(VDict(bm)["scale"])) }, { "faction", (int)(LivingActor.Faction.HOSTILE) }, { "role", (int)(LivingActor.RoleKind.BEAST) }, { "attack_kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos_xz", b_pos }, { "tc", b_tc }, { "tr", VDict(bm)["tr"] }, { "lr", VDict(bm)["lr"] }, { "pack", VDict(bm)["pack"] }, { "sub", DGet(VDict(bm), "sub", 0) }, { "hp", ((arch != null) ? arch.max_hp : VFloat(VDict(bm)["hp"])) }, { "walk_spd", ((arch != null) ? arch.walk_speed : DFloat(VDict(bm), "walk_spd", 3.0f)) }, { "run_spd", ((arch != null) ? arch.run_speed : DFloat(VDict(bm), "run_spd", 6.6f)) }, { "range", 2.4f }, { "aggro", ((arch != null) ? arch.aggro_radius : DFloat(VDict(bm), "aggro", 21.0f)) }, { "dmg", ((arch != null) ? arch.attack_damage : VFloat(VDict(bm)["dmg"])) }, { "cd", 1.15f }, { "hp_h", ((arch != null) ? arch.hp_bar_height : VFloat(VDict(bm)["h"])) }, { "rad", ((arch != null) ? arch.body_radius : DFloat(VDict(bm), "rad", 0.90f)) } };
            if (VDict(bm).ContainsKey("bmin"))
            {
                b_cfg["bmin"] = VDict(bm)["bmin"];
                b_cfg["bmax"] = VDict(bm)["bmax"];
            }
            _spawn_actor(b_cfg);
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        GArray skeleton_specs = new GArray { new GDict { { "name", "Skeleton Warrior" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((gate_outs.Count > 0) ? ((gate_outs[0] + new Vector2(-22, -26))) : (vc + new Vector2(-22, -134))) }, { "pack", new StringName("skel_raiders") }, { "night_only", false } }, new GDict { { "name", "Skeleton Minion" }, { "glb", "res://assets/mobs/Skeleton_Minion.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Axe.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((gate_outs.Count > 2) ? ((gate_outs[2] + new Vector2(-24, 16))) : (vc + new Vector2(-142, 16))) }, { "pack", new StringName("skel_raiders") }, { "night_only", false } }, new GDict { { "name", "Skeleton Marksman" }, { "glb", "res://assets/mobs/Skeleton_Rogue.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Crossbow.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_BOW) }, { "pos", ((gate_outs.Count > 3) ? ((gate_outs[3] + new Vector2(24, -18))) : (vc + new Vector2(142, -18))) }, { "pack", new StringName("skel_raiders") }, { "night_only", false } }, new GDict { { "name", "Skeleton Necromancer" }, { "glb", "res://assets/mobs/Skeleton_Mage.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Staff.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", ((gate_outs.Count > 0) ? ((gate_outs[0] + new Vector2(24, -30))) : (vc + new Vector2(24, -140))) }, { "pack", new StringName("skel_raiders") }, { "night_only", true } }, new GDict { { "name", "Skeleton Raider" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((gate_outs.Count > 2) ? ((gate_outs[2] + new Vector2(-28, -20))) : (vc + new Vector2(-146, -20))) }, { "pack", new StringName("skel_raiders") }, { "night_only", true } }, new GDict { { "name", "Skeleton Skirmisher" }, { "glb", "res://assets/mobs/Skeleton_Minion.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Axe.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", ((gate_outs.Count > 3) ? ((gate_outs[3] + new Vector2(26, 22))) : (vc + new Vector2(146, 22))) }, { "pack", new StringName("skel_raiders") }, { "night_only", true } }, new GDict { { "name", "Crypt Gate Warrior" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", new Vector2(-828.5f, 336.0f) }, { "tc", new Vector2(-820.0f, 342.0f) }, { "tr", 12.0f }, { "lr", 36.0f }, { "pack", new StringName("skel_gate") }, { "night_only", false }, { "hp", 115.0f } }, new GDict { { "name", "Crypt Gate Scout" }, { "glb", "res://assets/mobs/Skeleton_Rogue.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Crossbow.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_BOW) }, { "pos", new Vector2(-811.5f, 337.0f) }, { "tc", new Vector2(-820.0f, 342.0f) }, { "tr", 12.0f }, { "lr", 36.0f }, { "pack", new StringName("skel_gate") }, { "night_only", false }, { "hp", 90.0f } }, new GDict { { "name", "Crypt Gate Minion" }, { "glb", "res://assets/mobs/Skeleton_Minion.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Axe.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", new Vector2(-820.0f, 345.0f) }, { "tc", new Vector2(-820.0f, 342.0f) }, { "tr", 12.0f }, { "lr", 36.0f }, { "pack", new StringName("skel_gate") }, { "night_only", false }, { "hp", 85.0f } } };
        List<GDict> skel_rooms = WorldLandmarks.skel_dungeon_rooms;
        if ((skel_rooms.Count == 0))
        {
            skeleton_specs.AddRange(new GArray { new GDict { { "name", "Atrium Bone Guard" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", new Vector2(-824.0f, 282.0f) }, { "tc", new Vector2(-820.0f, 280.0f) }, { "tr", 8.5f }, { "lr", 18.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", new Vector2(-830.0f, 270.0f) }, { "bmax", new Vector2(-810.0f, 290.0f) }, { "night_only", false }, { "hp", 125.0f } }, new GDict { { "name", "Skeleton Overlord" }, { "glb", "res://assets/mobs/Skeleton_Mage.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Staff.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", new Vector2(-820.0f, 184.0f) }, { "tc", new Vector2(-820.0f, 184.0f) }, { "tr", 10.0f }, { "lr", 18.0f }, { "pack", new StringName("skel_boss") }, { "sub", 1 }, { "bmin", new Vector2(-832.0f, 172.0f) }, { "bmax", new Vector2(-808.0f, 196.0f) }, { "night_only", false }, { "hp", 340.0f }, { "dmg", 22.0f }, { "scale", 1.68f }, { "hp_h", 4.55f }, { "rad", 1.10f } } });
        }
        else
        {
            foreach (GDict rm in skel_rooms)
            {
                string theme = str(DStr(rm, "theme", "nave"));
                Vector2 rc = VVec2(rm["center"]);
                Vector2 rh = VVec2(rm["half"]);
                Vector2 bmin = ((rc - rh) + new Vector2(2.5f, 2.5f));
                Vector2 bmax = ((rc + rh) - new Vector2(2.5f, 2.5f));
                float patrol_r = (minf(rh.X, rh.Y) - 2.8f);
                string _m1 = theme;
                if (_m1 == "vestibule")
                {
                    skeleton_specs.Add(new GDict { { "name", "Vestibule Bone Guard" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (rc + new Vector2(-4.2f, 2.8f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 18.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 125.0f } });
                    skeleton_specs.Add(new GDict { { "name", "Vestibule Marksman" }, { "glb", "res://assets/mobs/Skeleton_Rogue.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Crossbow.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_BOW) }, { "pos", (rc + new Vector2(4.4f, -2.5f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 18.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 95.0f } });
                }
                else if (_m1 == "sanctum")
                {
                    skeleton_specs.Add(new GDict { { "name", "Skeleton Overlord" }, { "glb", "res://assets/mobs/Skeleton_Mage.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Staff.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", rc }, { "tc", rc }, { "tr", patrol_r }, { "lr", 20.0f }, { "pack", new StringName("skel_boss") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 340.0f }, { "dmg", 22.0f }, { "scale", 1.68f }, { "hp_h", 4.55f }, { "rad", 1.10f } });
                    skeleton_specs.Add(new GDict { { "name", "Overlord Honor Guard" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (rc + new Vector2(-5.5f, 3.2f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 20.0f }, { "pack", new StringName("skel_boss") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 145.0f }, { "dmg", 18.0f } });
                    skeleton_specs.Add(new GDict { { "name", "Overlord Honor Guard" }, { "glb", "res://assets/mobs/Skeleton_Warrior.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "res://assets/mobs/Skeleton_Shield_Large_A.gltf" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (rc + new Vector2(5.5f, 3.2f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 20.0f }, { "pack", new StringName("skel_boss") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 145.0f }, { "dmg", 18.0f } });
                }
                else if (_m1 == "cistern")
                {
                    Vector2 edge_pos = (rc + new Vector2(0.0f, (rh.Y - 2.8f)));
                    skeleton_specs.Add(new GDict { { "name", "Cistern Necro-Acolyte" }, { "glb", "res://assets/mobs/Skeleton_Mage.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Staff.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_SPELL) }, { "pos", edge_pos }, { "tc", edge_pos }, { "tr", 4.0f }, { "lr", 15.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", new Vector2(bmin.X, (bmax.Y - 3.2f)) }, { "bmax", bmax }, { "night_only", false }, { "hp", 110.0f } });
                }
                else if (_m1 == "ossuary")
                {
                    skeleton_specs.Add(new GDict { { "name", "Ossuary Stalker" }, { "glb", "res://assets/mobs/Skeleton_Rogue.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Blade.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (rc + new Vector2(-3.0f, 2.0f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 16.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 110.0f } });
                    _spawn_actor(new GDict { { "name", "Crypt Rat" }, { "category", "mob" }, { "glb", "res://assets/mobs/Rat.glb" }, { "scale", 1.00f }, { "faction", (int)(LivingActor.Faction.HOSTILE) }, { "role", (int)(LivingActor.RoleKind.BEAST) }, { "attack_kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos_xz", (rc + new Vector2(3.0f, -2.2f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 16.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "hp", 55.0f }, { "walk_spd", 2.9f }, { "run_spd", 6.4f }, { "range", 2.2f }, { "aggro", 20.0f }, { "dmg", 10.0f }, { "cd", 1.1f }, { "hp_h", 1.55f }, { "rad", 0.78f } });
                }
                else if (_m1 == "spike_gallery")
                {
                    skeleton_specs.Add(new GDict { { "name", "Trap-Hall Marksman" }, { "glb", "res://assets/mobs/Skeleton_Rogue.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Crossbow.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.RANGED_BOW) }, { "pos", (rc + new Vector2(4.5f, 4.0f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 16.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 100.0f } });
                }
                else if (_m1 == "squeeze_vault")
                {
                }
                else
                {
                    skeleton_specs.Add(new GDict { { "name", "Catacomb Sentinel" }, { "glb", "res://assets/mobs/Skeleton_Minion.glb" }, { "eq_r", "res://assets/mobs/Skeleton_Axe.gltf" }, { "eq_l", "" }, { "kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos", (rc + new Vector2(2.0f, -2.0f)) }, { "tc", rc }, { "tr", patrol_r }, { "lr", 16.0f }, { "pack", new StringName("skel_crypt") }, { "sub", 1 }, { "bmin", bmin }, { "bmax", bmax }, { "night_only", false }, { "hp", 105.0f } });
                }
            }
        }
        foreach (Variant sm in skeleton_specs)
        {
            GDict s_cfg = new GDict { { "name", VDict(sm)["name"] }, { "category", "mob" }, { "glb", VDict(sm)["glb"] }, { "scale", DGet(VDict(sm), "scale", 1.28f) }, { "faction", (int)(LivingActor.Faction.HOSTILE) }, { "role", (int)(LivingActor.RoleKind.RAIDER) }, { "attack_kind", VDict(sm)["kind"] }, { "pos_xz", VDict(sm)["pos"] }, { "tc", DGet(VDict(sm), "tc", VDict(sm)["pos"]) }, { "tr", DGet(VDict(sm), "tr", 0.0f) }, { "lr", DGet(VDict(sm), "lr", 0.0f) }, { "pack", DGet(VDict(sm), "pack", new StringName("")) }, { "sub", DGet(VDict(sm), "sub", 0) }, { "hp", DGet(VDict(sm), "hp", 95.0f) }, { "walk_spd", 2.8f }, { "run_spd", 5.5f }, { "range", (((LivingActor.AttackKind)VInt(VDict(sm)["kind"]) != LivingActor.AttackKind.MELEE) ? 14.0f : 2.6f) }, { "aggro", 26.0f }, { "dmg", DGet(VDict(sm), "dmg", 14.0f) }, { "cd", 1.35f }, { "hp_h", DGet(VDict(sm), "hp_h", 3.50f) }, { "rad", DGet(VDict(sm), "rad", 0.85f) }, { "eq_r", VDict(sm)["eq_r"] }, { "eq_l", VDict(sm)["eq_l"] }, { "night_only", VDict(sm)["night_only"] } };
            if (VDict(sm).ContainsKey("bmin"))
            {
                s_cfg["bmin"] = VDict(sm)["bmin"];
                s_cfg["bmax"] = VDict(sm)["bmax"];
            }
            _spawn_actor(s_cfg);
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        await SpawnRoadsideTravelers(boot);
    }

    public void _spawn_roadside_travelers() => SpawnRoadsideTravelers(null).GetAwaiter().GetResult();

    private async Task SpawnRoadsideTravelers(DesktopWorldBoot boot)
    {
        GArray traveler_defs = new GArray { new GDict { { "name", "Wandering Peddler" }, { "glb", "res://assets/npcs/Rogue.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "pos", new Vector2(-55.0f, 82.0f) }, { "patrol", new GArray { new Vector2(-55.0f, 82.0f), new Vector2(-135.0f, 175.0f), new Vector2(-210.0f, 248.0f), new Vector2(-135.0f, 175.0f) } } }, new GDict { { "name", "Trail Pilgrim" }, { "glb", "res://assets/npcs/Mage.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "pos", new Vector2(88.0f, 74.0f) }, { "patrol", new GArray { new Vector2(88.0f, 74.0f), new Vector2(185.0f, 158.0f), new Vector2(285.0f, 300.0f), new Vector2(185.0f, 158.0f) } } }, new GDict { { "name", "Foothill Herbalist" }, { "glb", "res://assets/npcs/Barbarian.glb" }, { "role", (int)(LivingActor.RoleKind.ARTISAN) }, { "pos", new Vector2(78.0f, -64.0f) }, { "patrol", new GArray { new Vector2(78.0f, -64.0f), new Vector2(142.0f, -118.0f), new Vector2(198.0f, -160.0f), new Vector2(142.0f, -118.0f) } } }, new GDict { { "name", "Coastal Courier" }, { "glb", "res://assets/npcs/Knight.glb" }, { "role", (int)(LivingActor.RoleKind.MERCHANT) }, { "pos", new Vector2(560.0f, 2060.0f) }, { "patrol", new GArray { new Vector2(560.0f, 2060.0f), new Vector2(590.0f, 2140.0f), new Vector2(640.0f, 2320.0f), new Vector2(590.0f, 2140.0f) } } } };
        foreach (Variant _it2 in traveler_defs)
        {
            GDict td = VDict(_it2);
            List<Vector2> pts = new List<Vector2>();
            AssignList(pts, td["patrol"]);
            _spawn_actor(new GDict { { "name", str(td["name"]) }, { "category", "npc" }, { "glb", str(td["glb"]) }, { "scale", 1.24f }, { "faction", (int)(LivingActor.Faction.NEUTRAL) }, { "role", td["role"] }, { "attack_kind", (int)(LivingActor.AttackKind.MELEE) }, { "pos_xz", VVec2(td["pos"]) }, { "patrol", Variant.From(pts.ToArray()) }, { "hp", 120.0f }, { "walk_spd", 2.4f }, { "run_spd", 4.8f }, { "range", 2.0f }, { "aggro", 0.0f }, { "dmg", 0.0f }, { "cd", 1.5f }, { "hp_h", 3.0f }, { "rad", 0.75f } });
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
    }

    public LivingActor _spawn_actor(GDict cfg)
    {
        string category = str(DStr(cfg, "category", "npc"));
        string model_path = _resolve_model_path(cfg);
        if (string.IsNullOrEmpty(model_path))
        {
            push_warning(FormatArgs("[WorldEcosystem] no actor model available for category '%s' (%s)", category, str(DStr(cfg, "name", "Actor"))));
            return null;
        }
        PackedScene ps = _load_actor_scene(model_path);
        if ((ps == null))
        {
            for (int _attempt = 0; _attempt < 3; _attempt++)
            {
                string alt = model_library.pick(category, model_path);
                if (string.IsNullOrEmpty(alt))
                {
                    break;
                }
                model_path = alt;
                ps = _load_actor_scene(alt);
                if ((ps != null))
                {
                    break;
                }
            }
        }
        if ((ps == null))
        {
            push_warning(Format("[WorldEcosystem] could not load any model for '%s'", str(DStr(cfg, "name", "Actor"))));
            return null;
        }
        Node3D model_root = (ps.Instantiate() as Node3D);
        if ((model_root == null))
        {
            return null;
        }
        float s_val = (float)(DFloat(cfg, "scale", 1.0f));
        bool is_small = false;
        if (cfg.ContainsKey("target_height"))
        {
            float target_h = VFloat(cfg["target_height"]);
            is_small = (target_h <= 0.75f);
            Vector2 bounds = default;
            if (_model_y_bounds_cache.ContainsKey(model_path))
            {
                bounds = VVec2(_model_y_bounds_cache[model_path]);
            }
            else
            {
                bounds = _measure_local_y_bounds(model_root);
                _model_y_bounds_cache[model_path] = bounds;
            }
            float raw_h = (bounds.Y - bounds.X);
            if ((raw_h > 0.001f))
            {
                s_val = (target_h / raw_h);
                model_root.Position = model_root.Position with { Y = (-bounds.X * s_val) };
            }
        }
        model_root.Scale = (Vector3.One * s_val);
        List<MeshInstance3D> meshes = new List<MeshInstance3D>();
        _normalize_node_materials(model_root, meshes, (is_small ? 95.0f : 165.0f), (is_small ? 10.0f : 16.0f));
        AnimationPlayer anim = _find_anim_player(model_root);
        Skeleton3D skel = _find_skeleton(model_root);
        string eq_r = str(DStr(cfg, "eq_r", ""));
        string eq_l = str(DStr(cfg, "eq_l", ""));
        Node3D muzzle = null;
        if ((skel != null))
        {
            if (!(string.IsNullOrEmpty(eq_r)))
            {
                muzzle = _attach_equipment(skel, "handslot.r", eq_r);
            }
            if (!(string.IsNullOrEmpty(eq_l)))
            {
                _attach_equipment(skel, "handslot.l", eq_l);
            }
        }
        LivingActor actor = new LivingActor();
        actor.actor_idx = actors.Count;
        actor.display_name = str(DStr(cfg, "name", "Actor"));
        actor.category = category;
        actor.model_path = model_path;
        actor.visual_scale = s_val;
        actor.equip_r = eq_r;
        actor.equip_l = eq_l;
        actor.faction = (LivingActor.Faction)VInt(DGet(cfg, "faction", (int)LivingActor.Faction.NEUTRAL));
        actor.role = (LivingActor.RoleKind)VInt(DGet(cfg, "role", (int)LivingActor.RoleKind.ARTISAN));
        actor.attack_kind = (LivingActor.AttackKind)VInt(DGet(cfg, "attack_kind", (int)LivingActor.AttackKind.MELEE));
        actor.is_night_raider = DBool(cfg, "night_only", false);
        Vector2 pxz = DVec2(cfg, "pos_xz", Vector2.Zero);
        actor.home_xz = pxz;
        actor.territory_center = DVec2(cfg, "tc", pxz);
        actor.territory_radius = (float)(DFloat(cfg, "tr", 0.0f));
        actor.leash_radius = (float)(DFloat(cfg, "lr", 0.0f));
        actor.pack_id = new StringName(VStr(DGet(cfg, "pack", new StringName(""))));
        actor.subterranean_kind = (int)(DInt(cfg, "sub", 0));
        if ((cfg.ContainsKey("bmin") && cfg.ContainsKey("bmax")))
        {
            actor.has_room_bounds = true;
            actor.room_min_xz = VVec2(cfg["bmin"]);
            actor.room_max_xz = VVec2(cfg["bmax"]);
        }
        List<Vector2> patrol_arr = new List<Vector2>();
        foreach (Variant pt_v in VArr(DGet(cfg, "patrol", new GArray())))
        {
            patrol_arr.Add(VVec2(pt_v));
        }
        actor.patrol_points = patrol_arr;
        actor.max_hp = (float)(DFloat(cfg, "hp", 100.0f));
        actor.hp = actor.max_hp;
        actor.move_speed = (float)(DFloat(cfg, "walk_spd", 2.6f));
        actor.run_speed = (float)(DFloat(cfg, "run_spd", 5.5f));
        actor.attack_range = (float)(DFloat(cfg, "range", 2.0f));
        actor.aggro_range = (float)(DFloat(cfg, "aggro", 20.0f));
        actor.attack_damage = (float)(DFloat(cfg, "dmg", 14.0f));
        actor.attack_cooldown = (float)(DFloat(cfg, "cd", 1.25f));
        actor.hp_bar_height = (float)(DFloat(cfg, "hp_h", 2.35f));
        actor.body_radius = (float)(DFloat(cfg, "rad", 0.55f));
        actor.is_small_critter = is_small;
        if (cfg.ContainsKey("gait"))
        {
            actor.proc_gait = str(cfg["gait"]);
        }
        if (cfg.ContainsKey("work"))
        {
            actor.work_anim_hint = str(cfg["work"]);
        }
        if (cfg.ContainsKey("yaw"))
        {
            float yw = VFloat(cfg["yaw"]);
            actor.initial_facing_yaw = yw;
            actor.has_initial_facing = true;
            actor.facing_hint_yaw = yw;
            actor.has_facing_hint = true;
            actor.Rotation = actor.Rotation with { Y = yw };
        }
        if (DBool(cfg, "start_work", false))
        {
            actor.ai_state = LivingActor.AIState.SCHEDULE_WORK;
            actor._state_timer = randf_range(5.0f, 9.5f);
        }
        float gy = sample_ground_y(pxz.X, pxz.Y, (actor.role == LivingActor.RoleKind.FISHERMAN), actor.subterranean_kind);
        actor.Position = new Vector3(pxz.X, gy, pxz.Y);
        AddChild(actor);
        actor.setup_visuals(model_root, anim, meshes, muzzle);
        if (actor.is_night_raider)
        {
            bool night_now = ((_time_weather != null) && _time_weather.is_night);
            if (!(night_now))
            {
                actor.Visible = false;
                actor.ai_state = LivingActor.AIState.DEAD;
                actor._respawn_timer = 2.0f;
            }
        }
        actors.Add(actor);
        if ((actor.faction == LivingActor.Faction.VILLAGE))
        {
            _village_actors.Add(actor);
        }
        else if ((actor.faction == LivingActor.Faction.HOSTILE))
        {
            _hostile_actors.Add(actor);
        }
        return actor;
    }

    public string _resolve_model_path(GDict cfg)
    {
        string want = str(DStr(cfg, "glb", ""));
        if (string.IsNullOrEmpty(want))
        {
            return model_library.pick(str(DStr(cfg, "category", "npc")));
        }
        if ((model_library.is_known(want) || ResourceLoader.Exists(want)))
        {
            return want;
        }
        string replacement = model_library.pick(str(DStr(cfg, "category", "npc")), want);
        if (!(string.IsNullOrEmpty(replacement)))
        {
            push_warning(FormatArgs("[WorldEcosystem] missing model %s -> using %s", want, replacement));
        }
        else
        {
            push_warning(Format("[WorldEcosystem] missing model %s and no replacement in its category", want));
        }
        return replacement;
    }

    public PackedScene _load_actor_scene(string path)
    {
        PackedScene ps = (model_library.scene(path) as PackedScene);
        if (((ps == null) && !(string.IsNullOrEmpty(path))))
        {
            ps = (GD.Load(path) as PackedScene);
        }
        return ps;
    }

    public string[] _free_model_paths(string category)
    {
        GDict used = new GDict();
        foreach (LivingActor a in actors)
        {
            if (((((a != null) && is_instance_valid(a)) && (a.category == category)) && !(string.IsNullOrEmpty(a.model_path))))
            {
                used[a.model_path] = true;
            }
        }
        var @out = new List<string>();
        foreach (string p in model_library.pool(category))
        {
            if (!(used.ContainsKey(p)))
            {
                @out.Add(p);
            }
        }
        return @out.ToArray();
    }

    public bool reroll_actor_model(LivingActor actor)
    {
        if ((((actor == null) || !(is_instance_valid(actor))) || string.IsNullOrEmpty(actor.category)))
        {
            return false;
        }
        string next_path = "";
        List<string> family = new List<string>(model_library.family_members(actor.model_path));
        if ((family.Count == 0))
        {
            family = new List<string>(model_library.pool(actor.category));
        }
        string[] free_all = _free_model_paths(actor.category);
        var free_family = new List<string>();
        foreach (string p in family)
        {
            if ((Array.IndexOf(free_all, p) >= 0))
            {
                free_family.Add(p);
            }
        }
        next_path = model_library.pick(actor.category, actor.model_path, free_family.ToArray(), actor._rng);
        if (string.IsNullOrEmpty(next_path))
        {
            next_path = model_library.pick(actor.category, actor.model_path, family.ToArray(), actor._rng);
        }
        if ((string.IsNullOrEmpty(next_path) || (next_path == actor.model_path)))
        {
            return false;
        }
        PackedScene ps = _load_actor_scene(next_path);
        if ((ps == null))
        {
            return false;
        }
        Node3D model_root = (ps.Instantiate() as Node3D);
        if ((model_root == null))
        {
            return false;
        }
        model_root.Scale = (Vector3.One * actor.visual_scale);
        List<MeshInstance3D> meshes = new List<MeshInstance3D>();
        _normalize_node_materials(model_root, meshes);
        AnimationPlayer anim = _find_anim_player(model_root);
        Skeleton3D skel = _find_skeleton(model_root);
        Node3D muzzle = null;
        if ((skel != null))
        {
            if (!(string.IsNullOrEmpty(actor.equip_r)))
            {
                muzzle = _attach_equipment(skel, "handslot.r", actor.equip_r);
            }
            if (!(string.IsNullOrEmpty(actor.equip_l)))
            {
                _attach_equipment(skel, "handslot.l", actor.equip_l);
            }
        }
        actor.install_visuals(model_root, anim, meshes, muzzle);
        actor.model_path = next_path;
        return true;
    }

    public Vector2 _measure_local_y_bounds(Node3D root_node)
    {
        float min_y = INF;
        float max_y = -INF;
        GArray stack = new GArray { new GArray { root_node, Transform3D.Identity } };
        while (!((stack.Count == 0)))
        {
            GArray pair = VArr(PopBack(stack));
            Node cur = VObj<Node>(pair[0]);
            Transform3D xf = VTransform3D(pair[1]);
            if ((cur is MeshInstance3D))
            {
                MeshInstance3D mi = (((MeshInstance3D)cur) as MeshInstance3D);
                if ((mi.Mesh != null))
                {
                    Aabb ab = mi.Mesh.GetAabb();
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 pt = (xf * ab.GetEndpoint(i));
                        min_y = minf(min_y, pt.Y);
                        max_y = maxf(max_y, pt.Y);
                    }
                }
            }
            foreach (Node ch in cur.GetChildren())
            {
                Transform3D next_xf = (((ch is Node3D)) ? (xf * ((ch as Node3D)).Transform) : xf);
                stack.Add(new GArray { ch, next_xf });
            }
        }
        if ((min_y == INF))
        {
            return new Vector2(0.0f, 1.0f);
        }
        return new Vector2(min_y, max_y);
    }

    public void _normalize_node_materials(Node node, List<MeshInstance3D> out_meshes = null, float vis_end = 165.0f, float vis_margin = 16.0f)
    {
        out_meshes ??= new List<MeshInstance3D>();
        if ((node is MeshInstance3D))
        {
            MeshInstance3D mi = (((MeshInstance3D)node) as MeshInstance3D);
            if ((mi.Mesh != null))
            {
                int src_id = (int)(mi.Mesh.GetInstanceId());
                Mesh shared_mesh = VObj<Mesh>(DGet(_normalized_mesh_cache, src_id, default));
                if ((shared_mesh == null))
                {
                    shared_mesh = (mi.Mesh.Duplicate() as Mesh);
                    for (int si = 0; si < shared_mesh.GetSurfaceCount(); si++)
                    {
                        Material sm = shared_mesh.SurfaceGetMaterial(si);
                        shared_mesh.SurfaceSetMaterial(si, _to_actor_matte(sm));
                    }
                    _normalized_mesh_cache[src_id] = shared_mesh;
                }
                mi.Mesh = shared_mesh;
            }
            if ((vis_end > 0.0f))
            {
                mi.VisibilityRangeEnd = vis_end;
                mi.VisibilityRangeEndMargin = vis_margin;
                mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
            }
            out_meshes.Add(mi);
        }
        foreach (Node ch in node.GetChildren())
        {
            _normalize_node_materials(ch, out_meshes, vis_end, vis_margin);
        }
    }

    public Material _to_actor_matte(Material src)
    {
        if ((src == null))
        {
            return null;
        }
        string mname = src.ResourceName.ToLower();
        if (mname.Contains("glow"))
        {
            return _mat_glow_eye;
        }
        Texture2D tex = null;
        Color col = Colors.White;
        if ((src is BaseMaterial3D))
        {
            BaseMaterial3D bm = (((BaseMaterial3D)src) as BaseMaterial3D);
            tex = bm.AlbedoTexture;
            col = bm.AlbedoColor;
        }
        string key = FormatArgs("%s::%s", ((tex != null) ? tex.ResourcePath : "notex"), col.ToHtml());
        if (_mat_cache.ContainsKey(key))
        {
            return VObj<Material>(_mat_cache[key]);
        }
        ShaderMaterial sm = new ShaderMaterial();
        sm.Shader = (_actor_shader as Shader);
        sm.SetShaderParameter("albedo_color", col);
        if ((tex != null))
        {
            sm.SetShaderParameter("use_tex", true);
            sm.SetShaderParameter("albedo_tex", tex);
        }
        else
        {
            sm.SetShaderParameter("use_tex", false);
        }
        _mat_cache[key] = sm;
        return sm;
    }

    public AnimationPlayer _find_anim_player(Node n)
    {
        if ((n is AnimationPlayer))
        {
            return (((AnimationPlayer)n) as AnimationPlayer);
        }
        foreach (Node ch in n.GetChildren())
        {
            AnimationPlayer found = _find_anim_player(ch);
            if ((found != null))
            {
                return found;
            }
        }
        return null;
    }

    public Skeleton3D _find_skeleton(Node n)
    {
        if ((n is Skeleton3D))
        {
            return (((Skeleton3D)n) as Skeleton3D);
        }
        foreach (Node ch in n.GetChildren())
        {
            Skeleton3D found = _find_skeleton(ch);
            if ((found != null))
            {
                return found;
            }
        }
        return null;
    }

    public Node3D _attach_equipment(Skeleton3D skel, string bone_name, string res_path)
    {
        if ((skel.FindBone(bone_name) < 0))
        {
            return null;
        }
        // Instantiate from the imported scene rather than duplicating a detached,
        // cached native Node. Per-mesh material normalization still shares resources.
        Node3D equipment = InstantiateEquipment(res_path);
        if (equipment == null)
            return null;
        var attachment = new BoneAttachment3D { BoneName = bone_name };
        skel.AddChild(attachment);
        attachment.AddChild(equipment);
        return attachment;
    }

    private Node3D InstantiateEquipment(string path)
    {
        if (!_equipmentScenes.TryGetValue(path, out PackedScene scene))
        {
            scene = GD.Load<PackedScene>(path);
            if (scene == null)
                return null;
            _equipmentScenes[path] = scene;
        }
        Node instance = scene.Instantiate();
        if (instance is not Node3D equipment)
        {
            instance.Free();
            return null;
        }
        _normalize_node_materials(equipment, null, 85.0f, 10.0f);
        return equipment;
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if ((actors.Count == 0))
        {
            return;
        }
        float dt = minf(delta, 0.05f);
        _frame_counter += 1;
        _village_provoked_timer = maxf(0.0f, (_village_provoked_timer - dt));
        if (_groupProvokedTimers.Count > 0)
        {
            _expiredPacksScratch.Clear();
            foreach (KeyValuePair<StringName, float> kv in _groupProvokedTimers)
            {
                if ((kv.Value - dt) <= 0.0f)
                {
                    _expiredPacksScratch.Add(kv.Key);
                }
            }
            foreach (StringName pk in _expiredPacksScratch)
            {
                _groupProvokedTimers.Remove(pk);
            }
            if (_groupProvokedTimers.Count > 0)
            {
                _expiredPacksScratch.Clear();
                foreach (StringName pk in _groupProvokedTimers.Keys)
                {
                    _expiredPacksScratch.Add(pk);
                }
                for (int i = 0; i < _expiredPacksScratch.Count; i++)
                {
                    StringName pk = _expiredPacksScratch[i];
                    _groupProvokedTimers[pk] -= dt;
                }
            }
        }
        float rain_val = ((_time_weather != null) ? _time_weather.rain_intensity : 0.0f);
        bool night_val = ((_time_weather != null) ? _time_weather.is_night : false);
        bool provoked = (_village_provoked_timer > 0.0f);
        Viewport vp = GetViewport();
        Camera3D cam = ((vp != null) ? vp.GetCamera3D() : null);
        Vector3 cam_pos = ((cam != null) ? cam.GlobalPosition : ((((player_slime != null) && is_instance_valid(player_slime)) ? player_slime.GlobalPosition : Vector3.Zero)));
        bool cave_hidden = false;
        bool in_extra_cave = false;
        if (_cave_atm != null && is_instance_valid(_cave_atm))
        {
            in_extra_cave = _cave_atm._in_extra_cave;
            if ((_cave_atm._cave_factor > 0.72f) && !in_extra_cave)
            {
                cave_hidden = true;
            }
        }
        if ((Visible == cave_hidden))
        {
            Visible = !(cave_hidden);
        }
        if ((!(cave_hidden) || ((((_frame_counter & 7)) == 0))))
        {
            foreach (List<LivingActor> b in _spatialGrid.Values)
            {
                b.Clear();
            }
            foreach (LivingActor act in actors)
            {
                if ((!(is_instance_valid(act)) || !(act.is_alive())))
                {
                    continue;
                }
                if ((((cam_pos.DistanceSquaredTo(act.GlobalPosition) > 32400.0f) && (act.ai_state != LivingActor.AIState.CHASE)) && (act.ai_state != LivingActor.AIState.ATTACK)))
                {
                    continue;
                }
                Vector2I c = _cell_of(new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z));
                long key = PackCell(c.X, c.Y);
                if (!_spatialGrid.TryGetValue(key, out List<LivingActor> bucket))
                {
                    bucket = new List<LivingActor>(8);
                    _spatialGrid[key] = bucket;
                }
                bucket.Add(act);
            }
        }
        bool any_hp_bar = false;
        foreach (LivingActor act in actors)
        {
            if (!(is_instance_valid(act)))
            {
                continue;
            }
            if ((act.is_alive() && (((act._combat_show_timer > 0.0f) || (act.hp < (act.max_hp * 0.99f))))))
            {
                any_hp_bar = true;
            }
            float d_sq = cam_pos.DistanceSquaredTo(act.GlobalPosition);
            bool in_combat = (((act.ai_state == LivingActor.AIState.CHASE) || (act.ai_state == LivingActor.AIState.ATTACK)) || (act.ai_state == LivingActor.AIState.FLEE));
            if (((d_sq > 28900.0f) && !(in_combat)))
            {
                act._ai_accum_dt += dt;
                if ((((((act.actor_idx + _frame_counter)) % 30)) == 0))
                {
                    float d_dt = minf(act._ai_accum_dt, 0.5f);
                    act._ai_accum_dt = 0.0f;
                    act.step_ai(d_dt, this, rain_val, night_val, provoked);
                }
                if (act._shadows_on)
                {
                    act.step_animation_lod(dt, d_sq, _frame_counter, true);
                }
                continue;
            }
            bool act_hidden = (cave_hidden || (((in_extra_cave && (act.subterranean_kind == 0)) && (d_sq > 1225.0f))));
            bool high_rate = (((!(act_hidden) && (d_sq < 4624.0f))) || in_combat);
            if (high_rate)
            {
                float step_dt = (dt + act._ai_accum_dt);
                act._ai_accum_dt = 0.0f;
                act.step_ai(step_dt, this, rain_val, night_val, provoked);
            }
            else if ((d_sq > 7225.0f))
            {
                act._ai_accum_dt += dt;
                if ((act._ai_accum_dt >= 0.25f))
                {
                    float step_dt = minf(act._ai_accum_dt, 0.35f);
                    act._ai_accum_dt = 0.0f;
                    act.step_ai(step_dt, this, rain_val, night_val, provoked);
                }
            }
            else
            {
                act._ai_accum_dt += dt;
                int mod_n = (((cave_hidden && (act.subterranean_kind == 0))) ? 12 : 6);
                if ((((((act.actor_idx + _frame_counter)) % mod_n)) == 0))
                {
                    float step_dt = act._ai_accum_dt;
                    act._ai_accum_dt = 0.0f;
                    act.step_ai(step_dt, this, rain_val, night_val, provoked);
                }
            }
            act.step_animation_lod(dt, d_sq, _frame_counter, act_hidden);
        }
        if ((_active_projectile_count > 0))
        {
            _step_projectiles(dt);
        }
        _update_hp_bars(cam_pos, cave_hidden, any_hp_bar);
    }

    public override void _PhysicsProcess(double _delta_d)
    {
        float delta = (float)_delta_d;
        if ((actors.Count == 0))
        {
            return;
        }
        float dt = minf(delta, 0.05f);
        _slime_bounce_cd = maxf(0.0f, (_slime_bounce_cd - dt));
        bool cave_hidden = false;
        bool in_extra_cave = false;
        if (_cave_atm != null && is_instance_valid(_cave_atm))
        {
            in_extra_cave = _cave_atm._in_extra_cave;
            if ((_cave_atm._cave_factor > 0.72f) && !in_extra_cave)
            {
                cave_hidden = true;
            }
        }
        if ((!(cave_hidden) || in_extra_cave))
        {
            _check_slime_body_slam();
            _resolve_slime_actor_overlap(dt);
        }
    }

    public Vector2I _cell_of(Vector2 pos_xz)
    {
        return new Vector2I((int)(floor((pos_xz.X / SPATIAL_CELL_SIZE))), (int)(floor((pos_xz.Y / SPATIAL_CELL_SIZE))));
    }

    public LivingActor find_nearest_enemy_in_radius(Vector2 pos_xz, int target_faction, float radius)
    {
        LivingActor best = null;
        float best_sq = (radius * radius);
        if ((radius <= 18.0f))
        {
            int span = (int)(ceil((radius / SPATIAL_CELL_SIZE)));
            Vector2I @base = _cell_of(pos_xz);
            for (int dx = -span; dx < (span + 1); dx++)
            {
                for (int dz = -span; dz < (span + 1); dz++)
                {
                    if (!_spatialGrid.TryGetValue(PackCell(@base.X + dx, @base.Y + dz), out List<LivingActor> bucket) || bucket.Count == 0)
                    {
                        continue;
                    }
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        LivingActor act = bucket[i];
                        if (((((act == null) || !(is_instance_valid(act))) || ((int)act.faction != target_faction)) || !(act.is_alive())))
                        {
                            continue;
                        }
                        float dsq = pos_xz.DistanceSquaredTo(new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z));
                        if ((dsq < best_sq))
                        {
                            best_sq = dsq;
                            best = act;
                        }
                    }
                }
            }
            return best;
        }
        List<LivingActor> pool = ((target_faction == (int)LivingActor.Faction.VILLAGE) ? _village_actors : (((target_faction == (int)LivingActor.Faction.HOSTILE) ? _hostile_actors : actors)));
        foreach (LivingActor act in pool)
        {
            if (((!(is_instance_valid(act)) || ((int)act.faction != target_faction)) || !(act.is_alive())))
            {
                continue;
            }
            Vector2 axz = new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z);
            float dsq = pos_xz.DistanceSquaredTo(axz);
            if ((dsq < best_sq))
            {
                best_sq = dsq;
                best = act;
            }
        }
        return best;
    }

    public Vector2 compute_separation(LivingActor self_actor, Vector2 pos_xz)
    {
        Vector2 push = Vector2.Zero;
        Vector2I @base = _cell_of(pos_xz);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!_spatialGrid.TryGetValue(PackCell(@base.X + dx, @base.Y + dz), out List<LivingActor> bucket) || bucket.Count == 0)
                {
                    continue;
                }
                for (int i = 0; i < bucket.Count; i++)
                {
                    LivingActor other = bucket[i];
                    if (((((other == null) || (other == self_actor)) || !(is_instance_valid(other))) || !(other.is_alive())))
                    {
                        continue;
                    }
                    Vector2 oxz = new Vector2(other.GlobalPosition.X, other.GlobalPosition.Z);
                    Vector2 dvec = (pos_xz - oxz);
                    float min_d = (self_actor.body_radius + other.body_radius);
                    float dsq = dvec.LengthSquared();
                    if ((dsq < (min_d * min_d)))
                    {
                        if ((dsq > 0.0001f))
                        {
                            float d = sqrt(dsq);
                            push += (((dvec / d)) * ((((min_d - d)) / min_d)));
                        }
                        else
                        {
                            push += new Vector2(0.5f, 0.5f);
                        }
                    }
                }
            }
        }
        return push;
    }

    public void _resolve_slime_actor_overlap(float dt)
    {
        if (((((player_slime == null) || !(is_instance_valid(player_slime))) || player_slime.is_dead) || (player_slime.motor == null)))
        {
            return;
        }
        Vector3 sl_pos = player_slime.GlobalPosition;
        Vector2 sl_xz = new Vector2(sl_pos.X, sl_pos.Z);
        float sl_rad = (0.92f * player_slime.slime_scale);
        Vector2I @base = _cell_of(sl_xz);
        Vector2 slime_push_xz = Vector2.Zero;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!_spatialGrid.TryGetValue(PackCell(@base.X + dx, @base.Y + dz), out List<LivingActor> bucket) || bucket.Count == 0)
                {
                    continue;
                }
                for (int i = 0; i < bucket.Count; i++)
                {
                    LivingActor act = bucket[i];
                    if ((((act == null) || !(is_instance_valid(act))) || !(act.is_alive())))
                    {
                        continue;
                    }
                    if ((absf(((act.GlobalPosition.Y + 0.8f) - sl_pos.Y)) > (2.4f * player_slime.slime_scale)))
                    {
                        continue;
                    }
                    Vector2 axz = new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z);
                    Vector2 dvec = (axz - sl_xz);
                    float min_d = (sl_rad + act.body_radius);
                    float dsq = dvec.LengthSquared();
                    if ((dsq < (min_d * min_d)))
                    {
                        float dist = ((dsq > 0.0004f) ? sqrt(dsq) : 0.02f);
                        Vector2 n_xz = ((dsq > 0.0004f) ? (dvec / dist) : new Vector2(1.0f, 0.0f));
                        float pen_ratio = clampf((((min_d - dist)) / maxf(min_d, 0.1f)), 0.0f, 1.0f);
                        act.knockback_xz = ((act.knockback_xz + (n_xz * (((14.0f * pen_ratio) * dt))))).LimitLength(12.0f);
                        slime_push_xz -= (n_xz * ((5.5f * pen_ratio)));
                    }
                }
            }
        }
        if ((slime_push_xz.LengthSquared() > 0.0001f))
        {
            Vector2 clamped_push = slime_push_xz.LimitLength(4.0f);
            player_slime.motor.velocity = player_slime.motor.velocity with { X = player_slime.motor.velocity.X + (((clamped_push.X * dt) * 8.0f)) };
            player_slime.motor.velocity = player_slime.motor.velocity with { Z = player_slime.motor.velocity.Z + (((clamped_push.Y * dt) * 8.0f)) };
        }
    }

    public void _check_slime_body_slam()
    {
        if (((((player_slime == null) || !(is_instance_valid(player_slime))) || player_slime.is_dead) || (player_slime.motor == null)))
        {
            return;
        }
        Vector3 sl_pos = player_slime.GlobalPosition;
        Vector2 sl_xz = new Vector2(sl_pos.X, sl_pos.Z);
        Vector3 sl_vel = player_slime.motor.velocity;
        float horiz_spd = new Vector2(sl_vel.X, sl_vel.Z).Length();
        float vert_spd = player_slime.motor.vertical_vel;
        bool is_slamming = (((horiz_spd > 5.8f)) || ((vert_spd < -3.2f)));
        if (!(is_slamming))
        {
            return;
        }
        float slam_rad = (1.45f * player_slime.slime_scale);
        Vector2I @base = _cell_of(sl_xz);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!_spatialGrid.TryGetValue(PackCell(@base.X + dx, @base.Y + dz), out List<LivingActor> bucket) || bucket.Count == 0)
                {
                    continue;
                }
                for (int i = 0; i < bucket.Count; i++)
                {
                    LivingActor act = bucket[i];
                    if (((((act == null) || !(is_instance_valid(act))) || !(act.is_alive())) || (act._slam_grace > 0.0f)))
                    {
                        continue;
                    }
                    if ((absf(((act.GlobalPosition.Y + 0.8f) - sl_pos.Y)) > (2.6f * player_slime.slime_scale)))
                    {
                        continue;
                    }
                    Vector2 axz = new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z);
                    float reach = (slam_rad + act.body_radius);
                    if ((sl_xz.DistanceSquaredTo(axz) <= (reach * reach)))
                    {
                        act._slam_grace = 0.55f;
                        Vector2 push_dir = ((sl_xz.DistanceSquaredTo(axz) > 0.001f) ? ((axz - sl_xz)).Normalized() : new Vector2(1.0f, 0.0f));
                        float dmg = ((((22.0f + (horiz_spd * 2.4f)) + (maxf(-vert_spd, 0.0f) * 1.8f))) * player_slime.slime_scale);
                        act.vertical_vel = clampf(maxf(act.vertical_vel, 4.4f), -30.0f, 14.0f);
                        act.apply_damage(dmg, (push_dir * 8.5f), player_slime, true);
                        if ((act.faction == LivingActor.Faction.VILLAGE))
                        {
                            provoke_village(32.0f);
                        }
                        if ((_slime_bounce_cd <= 0.0f))
                        {
                            _slime_bounce_cd = 0.28f;
                            player_slime.motor.vertical_vel = clampf(maxf(player_slime.motor.vertical_vel, 4.6f), -24.0f, 14.0f);
                            player_slime.trigger_poke(new Vector3(0.0f, -0.3f, 0.0f), new Vector3((-push_dir.X * 0.4f), -0.6f, (-push_dir.Y * 0.4f)));
                        }
                    }
                }
            }
        }
    }

    public void provoke_village(float duration = 32.0f)
    {
        _village_provoked_timer = maxf(_village_provoked_timer, duration);
    }

    public void provoke_group(StringName pack_id, float duration = 36.0f)
    {
        if (pack_id == null || pack_id.IsEmpty)
        {
            return;
        }
        float cur = _groupProvokedTimers.TryGetValue(pack_id, out float existing) ? existing : 0.0f;
        _groupProvokedTimers[pack_id] = maxf(cur, duration);
    }

    public bool is_group_provoked(StringName pack_id)
    {
        if (pack_id == null || pack_id.IsEmpty)
        {
            return false;
        }
        return _groupProvokedTimers.TryGetValue(pack_id, out float rem) && rem > 0.0f;
    }

    public void clear_all_slime_aggro()
    {
        _village_provoked_timer = 0.0f;
        _groupProvokedTimers.Clear();
        foreach (LivingActor act in actors)
        {
            if (!(is_instance_valid(act)))
            {
                continue;
            }
            if ((act.target_slime != null))
            {
                act.target_slime = null;
                if (((act.target_actor == null) && (((act.ai_state == LivingActor.AIState.CHASE) || (act.ai_state == LivingActor.AIState.ATTACK)))))
                {
                    act.ai_state = LivingActor.AIState.SCHEDULE_IDLE;
                    act._state_timer = 1.0f;
                }
            }
        }
    }

    public void damage_player_slime(Slime slime, Vector3 impulse, float volume_loss, string attacker_name)
    {
        if ((((slime == null) || !(is_instance_valid(slime))) || slime.is_dead))
        {
            return;
        }
        // Mono's dynamic Call requires all four arguments even though C# has a default.
        slime.apply_combat_hit(volume_loss, impulse, attacker_name);
    }

    public void _on_slime_defeated_actor(LivingActor act)
    {
        if ((((player_slime != null) && is_instance_valid(player_slime)) && !(player_slime.is_dead)))
        {
            player_slime.add_volume(0.45f);
            Node hud = GetTree().GetFirstNodeInGroup("hud");
            if (((hud != null) && hud.HasMethod("show_toast")))
            {
                hud.Call("show_toast", Format("Defeated %s (+Mass)", act.display_name), new Color(0.56f, 0.98f, 0.68f), 2.2f);
            }
        }
    }

    public void spawn_projectile(LivingActor shooter, Vector3 origin, Vector3 dir, bool is_spell, float dmg)
    {
        if (((!(is_finite(origin.X)) || !(is_finite(origin.Y))) || !(is_finite(origin.Z))))
        {
            return;
        }
        Vector3 d = ((dir.LengthSquared() > 0.0001f) ? dir.Normalized() : Vector3.Forward);
        if (((!(is_finite(d.X)) || !(is_finite(d.Y))) || !(is_finite(d.Z))))
        {
            d = Vector3.Forward;
        }
        foreach (ProjectileEntry p in _projectiles)
        {
            if (!p.Active)
            {
                Node3D node = p.Node;
                node.Visible = true;
                node.GlobalPosition = origin;
                if ((absf(d.Y) < 0.96f))
                {
                    node.LookAt((origin + d), Vector3.Up);
                }
                p.Active = true;
                _active_projectile_count += 1;
                p.Vel = (d * ((is_spell ? 20.0f : 26.0f)));
                p.Life = 2.4f;
                p.Dmg = dmg;
                p.Faction = (is_instance_valid(shooter) ? shooter.faction : LivingActor.Faction.HOSTILE);
                p.Shooter = shooter;
                p.ShooterPack = (is_instance_valid(shooter) ? shooter.pack_id : SN_EMPTY);
                p.IsSpell = is_spell;
                if ((p.Arrow != null))
                {
                    p.Arrow.Visible = !(is_spell);
                }
                p.Bolt.Visible = is_spell;
                return;
            }
        }
    }

    public void _step_projectiles(float dt)
    {
        Slime sl = player_slime;
        bool sl_valid = (((sl != null) && is_instance_valid(sl)) && !(sl.is_dead));
        Vector3 sl_pos = (sl_valid ? (sl.GlobalPosition + new Vector3(0.0f, (0.65f * sl.slime_scale), 0.0f)) : Vector3.Zero);
        float sl_rad = (sl_valid ? (1.1f * sl.slime_scale) : 1.0f);
        int active_left = 0;
        foreach (ProjectileEntry p in _projectiles)
        {
            if (!p.Active)
            {
                continue;
            }
            p.Life -= dt;
            if ((p.Life <= 0.0f))
            {
                p.Active = false;
                p.Node.Visible = false;
                continue;
            }
            Node3D node = p.Node;
            Vector3 vel = p.Vel;
            if (!p.IsSpell)
            {
                vel.Y -= (5.2f * dt);
                p.Vel = vel;
            }
            Vector3 next_pos = (node.GlobalPosition + (vel * dt));
            if ((vel.LengthSquared() > 0.01f))
            {
                Vector3 vel_dir = vel.Normalized();
                if ((absf(vel_dir.Y) < 0.96f))
                {
                    node.LookAt(next_pos, Vector3.Up);
                }
            }
            node.GlobalPosition = next_pos;
            LivingActor.Faction sf = p.Faction;
            StringName shooter_pk = p.ShooterPack;
            bool can_hit_slime = false;
            if (sl_valid)
            {
                if ((sf == LivingActor.Faction.VILLAGE))
                {
                    can_hit_slime = (_village_provoked_timer > 0.0f);
                }
                else if ((sf == LivingActor.Faction.HOSTILE))
                {
                    can_hit_slime = (shooter_pk != null && !shooter_pk.IsEmpty && is_group_provoked(shooter_pk));
                }
            }
            if (can_hit_slime)
            {
                if ((next_pos.DistanceSquaredTo(sl_pos) <= (sl_rad * sl_rad)))
                {
                    Vector2 xz_v = new Vector2(vel.X, vel.Z);
                    Vector2 d_xz = ((xz_v.LengthSquared() > 0.0001f) ? xz_v.Normalized() : Vector2.Right);
                    damage_player_slime(sl, new Vector3((d_xz.X * 4.5f), 1.8f, (d_xz.Y * 4.5f)), (p.Dmg * 0.038f), "an enemy archer");
                    p.Active = false;
                    node.Visible = false;
                    continue;
                }
            }
            LivingActor.Faction enemy_f = ((sf == LivingActor.Faction.HOSTILE) ? LivingActor.Faction.VILLAGE : LivingActor.Faction.HOSTILE);
            LivingActor hit = find_nearest_enemy_in_radius(new Vector2(next_pos.X, next_pos.Z), (int)(enemy_f), 1.05f);
            if ((((hit != null) && is_instance_valid(hit)) && (absf((next_pos.Y - ((hit.GlobalPosition.Y + 1.0f)))) < 1.25f)))
            {
                Vector2 xz_v2 = new Vector2(vel.X, vel.Z);
                Vector2 push = ((((xz_v2.LengthSquared() > 0.0001f) ? xz_v2.Normalized() : Vector2.Right)) * 3.8f);
                Node shooter_node = (p.Shooter != null && is_instance_valid(p.Shooter)) ? p.Shooter : null;
                hit.apply_damage(p.Dmg, push, shooter_node, false);
                p.Active = false;
                node.Visible = false;
                continue;
            }
            if ((next_pos.Y <= sample_ground_y(next_pos.X, next_pos.Z, false)))
            {
                p.Active = false;
                node.Visible = false;
                continue;
            }
            active_left += 1;
        }
        _active_projectile_count = active_left;
    }

    public void _update_hp_bars(Vector3 cam_pos, bool cave_hidden, bool any_hp_bar = true)
    {
        if (((_hp_bar_mm == null) || (_hp_bar_mm.Multimesh == null)))
        {
            return;
        }
        MultiMesh mm = _hp_bar_mm.Multimesh;
        if ((cave_hidden || !(any_hp_bar)))
        {
            if ((mm.VisibleInstanceCount != 0))
            {
                mm.VisibleInstanceCount = 0;
            }
            return;
        }
        int count = 0;
        foreach (LivingActor act in actors)
        {
            if (!(act.is_alive()))
            {
                continue;
            }
            if (((act.hp >= (act.max_hp * 0.99f)) && (act._combat_show_timer <= 0.0f)))
            {
                continue;
            }
            if ((cam_pos.DistanceSquaredTo(act.GlobalPosition) > 784.0f))
            {
                continue;
            }
            float frac = clampf((act.hp / maxf(act.max_hp, 1.0f)), 0.02f, 1.0f);
            Vector3 bar_pos = (act.GlobalPosition + new Vector3(0.0f, act.hp_bar_height, 0.0f));
            Transform3D xf = new Transform3D(new Basis().Scaled(new Vector3(frac, 1.0f, 1.0f)), bar_pos);
            mm.SetInstanceTransform(count, xf);
            Color col = ((act.faction == LivingActor.Faction.VILLAGE) ? new Color(0.28f, 0.90f, 0.42f) : new Color(0.95f, 0.28f, 0.28f));
            mm.SetInstanceColor(count, col);
            count += 1;
            if ((count >= MAX_HP_BARS))
            {
                break;
            }
        }
        mm.VisibleInstanceCount = count;
    }

    public void rally_pack(LivingActor caller, LivingActor enemy_actor, Slime enemy_slime)
    {
        if ((((caller == null) || !(is_instance_valid(caller))) || string.IsNullOrEmpty(caller.pack_id.ToString())))
        {
            return;
        }
        bool has_slime = (((enemy_slime != null) && is_instance_valid(enemy_slime)) && !(enemy_slime.is_dead));
        bool has_actor = (((enemy_actor != null) && is_instance_valid(enemy_actor)) && enemy_actor.is_alive());
        if ((!(has_slime) && !(has_actor)))
        {
            return;
        }
        Vector2 c_pos = new Vector2(caller.GlobalPosition.X, caller.GlobalPosition.Z);
        foreach (LivingActor act in _hostile_actors)
        {
            if ((((((act == null) || !(is_instance_valid(act))) || (act == caller)) || !(act.is_alive())) || (act.pack_id != caller.pack_id)))
            {
                continue;
            }
            if ((act.subterranean_kind != caller.subterranean_kind))
            {
                continue;
            }
            if ((c_pos.DistanceSquaredTo(new Vector2(act.GlobalPosition.X, act.GlobalPosition.Z)) <= 1764.0f))
            {
                if (((act.target_slime == null) && (act.target_actor == null)))
                {
                    act.target_actor = (has_actor ? enemy_actor : null);
                    act.target_slime = (has_slime ? enemy_slime : null);
                    act.ai_state = LivingActor.AIState.CHASE;
                }
            }
        }
    }

    public float sample_ground_y(float x, float z, bool support_dock, int subterranean_kind = 0)
    {
        if ((subterranean_kind == 1))
        {
            return WorldLandmarks.sample_skeleton_cave_floor(x, z).W;
        }
        if ((subterranean_kind == 2))
        {
            return WorldLandmarks.sample_rat_warren_floor(z, x).W;
        }
        float ty = 0.0f;
        if (_terrain != null)
        {
            ty = _terrain.sample_height(x, z);
        }
        if (support_dock)
        {
            if ((!(_dock_cache_done) && (_village_root != null)))
            {
                _dock_cache_done = true;
                if (_village_root.HasMeta("dock_shore_xy"))
                {
                    _has_dock = true;
                    _dock_shore_xy = VVec2(_village_root.GetMeta("dock_shore_xy"));
                    float dyaw = VFloat(_village_root.GetMeta("dock_yaw", 0.0f));
                    _dock_fwd = new Vector2(sin(dyaw), cos(dyaw));
                    _dock_right = new Vector2(_dock_fwd.Y, -_dock_fwd.X);
                }
            }
            if (_has_dock)
            {
                Vector2 rel = (new Vector2(x, z) - _dock_shore_xy);
                float along = rel.Dot(_dock_fwd);
                float across = absf(rel.Dot(_dock_right));
                if ((((along > -10.8f) && (along < 21.6f)) && (across < 4.5f)))
                {
                    float deck_y = ((along < -3.5f) ? 1.73f : 1.65f);
                    ty = maxf(ty, deck_y);
                }
            }
        }
        return ty;
    }

    public GDict get_ecosystem_stats()
    {
        int alive_n = 0;
        int npcs = 0;
        int animals = 0;
        int mobs = 0;
        int fighting = 0;
        foreach (LivingActor act in actors)
        {
            if (act.is_alive())
            {
                alive_n += 1;
                string _m3 = act.category;
                if (_m3 == "npc")
                {
                    npcs += 1;
                }
                else if (_m3 == "animal")
                {
                    animals += 1;
                }
                else if (_m3 == "mob")
                {
                    mobs += 1;
                }
                if (((act.ai_state == LivingActor.AIState.CHASE) || (act.ai_state == LivingActor.AIState.ATTACK)))
                {
                    fighting += 1;
                }
            }
        }
        return new GDict { { "total_alive", alive_n }, { "npcs", npcs }, { "animals", animals }, { "mobs", mobs }, { "fighting", fighting }, { "provoked", (_village_provoked_timer > 0.0f) } };
    }
}
