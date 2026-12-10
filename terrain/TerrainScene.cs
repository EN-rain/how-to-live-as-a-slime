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
public partial class TerrainScene : Node3D
{
    private PackedScene __backing_webwood_scene;
    [ExportGroup("Regions")]
    [Export]
    public PackedScene webwood_scene { get => __backing_webwood_scene ??= GD.Load<PackedScene>("res://regions/webwood/webwood_region.tscn"); set => __backing_webwood_scene = value; }
    [Export]
    public WebwoodProfile webwood_profile_override = null;
    private PackedScene __backing_wolf_crag_scene;
    [Export]
    public PackedScene wolf_crag_scene { get => __backing_wolf_crag_scene ??= GD.Load<PackedScene>("res://regions/wolf_crag/wolf_crag_region.tscn"); set => __backing_wolf_crag_scene = value; }
    private PackedScene __backing_waystones_scene;
    [Export]
    public PackedScene waystones_scene { get => __backing_waystones_scene ??= GD.Load<PackedScene>("res://regions/waystones/waystones_region.tscn"); set => __backing_waystones_scene = value; }
    private PackedScene __backing_rat_warren_scene;
    [Export]
    public PackedScene rat_warren_scene { get => __backing_rat_warren_scene ??= GD.Load<PackedScene>("res://regions/rat_warren/rat_warren_region.tscn"); set => __backing_rat_warren_scene = value; }
    private PackedScene __backing_skeleton_crypt_scene;
    [Export]
    public PackedScene skeleton_crypt_scene { get => __backing_skeleton_crypt_scene ??= GD.Load<PackedScene>("res://regions/skeleton_crypt/skeleton_crypt_region.tscn"); set => __backing_skeleton_crypt_scene = value; }
    private PackedScene __backing_village_scene;
    [Export]
    public PackedScene village_scene { get => __backing_village_scene ??= GD.Load<PackedScene>("res://regions/village/village_region.tscn"); set => __backing_village_scene = value; }
    private RegionalScatterProfile __backing_regional_scatter;
    [Export]
    public RegionalScatterProfile regional_scatter { get => __backing_regional_scatter ??= GD.Load<RegionalScatterProfile>("res://terrain/resources/default_regional_scatter.tres"); set => __backing_regional_scatter = value; }
    public GDict _webwood_layout = new GDict();
    private float __prop_terrain_size = 7200.0f;
    [ExportGroup("Continent & Terrain")]
    [Export]
    public float terrain_size
    {
        get => __prop_terrain_size;
        set
        {
            float v = value;
            __prop_terrain_size = maxf(v, 100.0f);
            _cached_grid_coords = Array.Empty<float>();
            _rebuild_if_ready();
        }
    }
    private int __prop_terrain_subdivisions = 192;
    [Export]
    public int terrain_subdivisions
    {
        get => __prop_terrain_subdivisions;
        set
        {
            int v = value;
            __prop_terrain_subdivisions = clampi(v, 24, 256);
            _cached_grid_coords = Array.Empty<float>();
            _rebuild_if_ready();
        }
    }
    private float __prop_continent_radius = 2600.0f;
    [Export]
    public float continent_radius
    {
        get => __prop_continent_radius;
        set
        {
            float v = value;
            __prop_continent_radius = maxf(v, 100.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_flat_center_radius = 45.0f;
    [Export]
    public float flat_center_radius
    {
        get => __prop_flat_center_radius;
        set
        {
            float v = value;
            __prop_flat_center_radius = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_sea_level = 0.0f;
    [Export]
    public float sea_level
    {
        get => __prop_sea_level;
        set
        {
            float v = value;
            __prop_sea_level = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_terrain_seed = 1337;
    [Export]
    public int terrain_seed
    {
        get => __prop_terrain_seed;
        set
        {
            int v = value;
            __prop_terrain_seed = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_valley_floor_height = 22.0f;
    [ExportGroup("Heights & Biomes")]
    [Export]
    public float valley_floor_height
    {
        get => __prop_valley_floor_height;
        set
        {
            float v = value;
            __prop_valley_floor_height = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_seabed_depth = -22.0f;
    [Export]
    public float seabed_depth
    {
        get => __prop_seabed_depth;
        set
        {
            float v = value;
            __prop_seabed_depth = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_mountain_height_multiplier = 1.0f;
    [Export(PropertyHint.Range, "0.0,3.0,0.05")]
    public float mountain_height_multiplier
    {
        get => __prop_mountain_height_multiplier;
        set
        {
            float v = value;
            __prop_mountain_height_multiplier = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_mesa_height_multiplier = 1.0f;
    [Export(PropertyHint.Range, "0.0,3.0,0.05")]
    public float mesa_height_multiplier
    {
        get => __prop_mesa_height_multiplier;
        set
        {
            float v = value;
            __prop_mesa_height_multiplier = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_hills_height_multiplier = 1.0f;
    [Export(PropertyHint.Range, "0.0,3.0,0.05")]
    public float hills_height_multiplier
    {
        get => __prop_hills_height_multiplier;
        set
        {
            float v = value;
            __prop_hills_height_multiplier = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_ocean_outer_radius = 14000.0f;
    [ExportGroup("Ocean & Water")]
    [Export]
    public float ocean_outer_radius
    {
        get => __prop_ocean_outer_radius;
        set
        {
            float v = value;
            __prop_ocean_outer_radius = maxf(v, 1000.0f);
            _rebuild_if_ready();
        }
    }
    private int __prop_water_rings = 28;
    [Export]
    public int water_rings
    {
        get => __prop_water_rings;
        set
        {
            int v = value;
            __prop_water_rings = clampi(v, 4, 128);
            _rebuild_if_ready();
        }
    }
    private int __prop_water_segments = 192;
    [Export]
    public int water_segments
    {
        get => __prop_water_segments;
        set
        {
            int v = value;
            __prop_water_segments = clampi(v, 16, 256);
            _rebuild_if_ready();
        }
    }
    private int __prop_grass_count = 24000;
    [ExportGroup("Grass Placement & Visuals")]
    [Export]
    public int grass_count
    {
        get => __prop_grass_count;
        set
        {
            int v = value;
            __prop_grass_count = clampi(v, 0, 250000);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_grass_normal_y = 0.50f;
    [Export]
    public float min_grass_normal_y
    {
        get => __prop_min_grass_normal_y;
        set
        {
            float v = value;
            __prop_min_grass_normal_y = clampf(v, 0.0f, 1.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_spawn_radius = 220.0f;
    [Export]
    public float grass_spawn_radius
    {
        get => __prop_grass_spawn_radius;
        set
        {
            float v = value;
            __prop_grass_spawn_radius = maxf(v, 10.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_visibility_end = 220.0f;
    [Export]
    public float grass_visibility_end
    {
        get => __prop_grass_visibility_end;
        set
        {
            float v = value;
            __prop_grass_visibility_end = maxf(v, 10.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_visibility_margin = 40.0f;
    [Export]
    public float grass_visibility_margin
    {
        get => __prop_grass_visibility_margin;
        set
        {
            float v = value;
            __prop_grass_visibility_margin = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_spacing = 0.82f;
    [Export]
    public float grass_spacing
    {
        get => __prop_grass_spacing;
        set
        {
            float v = value;
            __prop_grass_spacing = clampf(v, 0.25f, 3.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_scale_y_min = 1.15f;
    [Export]
    public float grass_scale_y_min
    {
        get => __prop_grass_scale_y_min;
        set
        {
            float v = value;
            __prop_grass_scale_y_min = maxf(v, 0.1f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_scale_y_max = 1.65f;
    [Export]
    public float grass_scale_y_max
    {
        get => __prop_grass_scale_y_max;
        set
        {
            float v = value;
            __prop_grass_scale_y_max = maxf(v, 0.1f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_scale_xz_min = 1.10f;
    [Export]
    public float grass_scale_xz_min
    {
        get => __prop_grass_scale_xz_min;
        set
        {
            float v = value;
            __prop_grass_scale_xz_min = maxf(v, 0.1f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_scale_xz_max = 1.50f;
    [Export]
    public float grass_scale_xz_max
    {
        get => __prop_grass_scale_xz_max;
        set
        {
            float v = value;
            __prop_grass_scale_xz_max = maxf(v, 0.1f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_blade_base_half_w = 0.22f;
    [Export]
    public float grass_blade_base_half_w
    {
        get => __prop_grass_blade_base_half_w;
        set
        {
            float v = value;
            __prop_grass_blade_base_half_w = maxf(v, 0.01f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_clearing_threshold = 0.40f;
    [ExportGroup("Grass Clustering & Clearings")]
    [Export(PropertyHint.Range, "0.1,0.6,0.01")]
    public float grass_clearing_threshold
    {
        get => __prop_grass_clearing_threshold;
        set
        {
            float v = value;
            __prop_grass_clearing_threshold = clampf(v, 0.05f, 0.8f);
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_slope_gravity_blend = 0.18f;
    [Export(PropertyHint.Range, "0.0,0.6,0.02")]
    public float grass_slope_gravity_blend
    {
        get => __prop_grass_slope_gravity_blend;
        set
        {
            float v = value;
            __prop_grass_slope_gravity_blend = clampf(v, 0.0f, 1.0f);
            _rebuild_if_ready();
        }
    }
    private Texture2D __prop_grass_map_override = null;
    [ExportGroup("Grass Map (Terrain Mask)")]
    [Export]
    public Texture2D grass_map_override
    {
        get => __prop_grass_map_override;
        set
        {
            Texture2D v = value;
            __prop_grass_map_override = v;
            _grass_map_image = null;
            _grass_map_tex = null;
            _grass_map_rgba = new List<byte>();
            _rebuild_if_ready();
        }
    }
    [Export]
    public Rect2 grass_map_bounds = new Rect2(-1200.0f, -900.0f, 2600.0f, 3800.0f);
    private float __prop_grass_height_map_min = 0.36f;
    [Export(PropertyHint.Range, "0.15,1.0,0.02")]
    public float grass_height_map_min
    {
        get => __prop_grass_height_map_min;
        set
        {
            float v = value;
            __prop_grass_height_map_min = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_grass_height_map_max = 1.65f;
    [Export(PropertyHint.Range, "1.0,3.5,0.05")]
    public float grass_height_map_max
    {
        get => __prop_grass_height_map_max;
        set
        {
            float v = value;
            __prop_grass_height_map_max = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_collision_stride = 1;
    [ExportGroup("Collision")]
    [Export]
    public int collision_stride
    {
        get => __prop_collision_stride;
        set
        {
            int v = value;
            __prop_collision_stride = clampi(v, 1, 8);
            _rebuild_if_ready();
        }
    }
    private bool __prop_enable_trees = true;
    [ExportGroup("Trees & Woodlands")]
    [Export]
    public bool enable_trees
    {
        get => __prop_enable_trees;
        set
        {
            bool v = value;
            __prop_enable_trees = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_tree_seed = 42;
    [Export]
    public int tree_seed
    {
        get => __prop_tree_seed;
        set
        {
            int v = value;
            __prop_tree_seed = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_tree_count = 340;
    [Export(PropertyHint.Range, "0,600,10")]
    public int tree_count
    {
        get => __prop_tree_count;
        set
        {
            int v = value;
            __prop_tree_count = clampi(v, 0, 1200);
            _rebuild_if_ready();
        }
    }
    private float __prop_tree_spawn_radius = 280.0f;
    [Export]
    public float tree_spawn_radius
    {
        get => __prop_tree_spawn_radius;
        set
        {
            float v = value;
            __prop_tree_spawn_radius = maxf(v, 20.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_tree_clearing_radius = 32.0f;
    [Export]
    public float tree_clearing_radius
    {
        get => __prop_tree_clearing_radius;
        set
        {
            float v = value;
            __prop_tree_clearing_radius = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_tree_spacing = 10.5f;
    [Export]
    public float min_tree_spacing
    {
        get => __prop_min_tree_spacing;
        set
        {
            float v = value;
            __prop_min_tree_spacing = maxf(v, 2.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_tree_normal_y = 0.78f;
    [Export]
    public float min_tree_normal_y
    {
        get => __prop_min_tree_normal_y;
        set
        {
            float v = value;
            __prop_min_tree_normal_y = clampf(v, 0.0f, 1.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_tree_min_height = 6.0f;
    [Export]
    public float tree_min_height
    {
        get => __prop_tree_min_height;
        set
        {
            float v = value;
            __prop_tree_min_height = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_tree_max_height = 95.0f;
    [Export]
    public float tree_max_height
    {
        get => __prop_tree_max_height;
        set
        {
            float v = value;
            __prop_tree_max_height = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_enable_rocks = true;
    [ExportGroup("Rocks & Stones")]
    [Export]
    public bool enable_rocks
    {
        get => __prop_enable_rocks;
        set
        {
            bool v = value;
            __prop_enable_rocks = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_rock_seed = 101;
    [Export]
    public int rock_seed
    {
        get => __prop_rock_seed;
        set
        {
            int v = value;
            __prop_rock_seed = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_rock_count = 120;
    [Export(PropertyHint.Range, "0,500,10")]
    public int rock_count
    {
        get => __prop_rock_count;
        set
        {
            int v = value;
            __prop_rock_count = clampi(v, 0, 800);
            _rebuild_if_ready();
        }
    }
    private float __prop_rock_spawn_radius = 290.0f;
    [Export]
    public float rock_spawn_radius
    {
        get => __prop_rock_spawn_radius;
        set
        {
            float v = value;
            __prop_rock_spawn_radius = maxf(v, 10.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_rock_clearing_radius = 8.0f;
    [Export]
    public float rock_clearing_radius
    {
        get => __prop_rock_clearing_radius;
        set
        {
            float v = value;
            __prop_rock_clearing_radius = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_rock_spacing = 9.0f;
    [Export]
    public float min_rock_spacing
    {
        get => __prop_min_rock_spacing;
        set
        {
            float v = value;
            __prop_min_rock_spacing = maxf(v, 1.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_rock_normal_y = 0.42f;
    [Export]
    public float min_rock_normal_y
    {
        get => __prop_min_rock_normal_y;
        set
        {
            float v = value;
            __prop_min_rock_normal_y = clampf(v, 0.0f, 1.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_rock_min_height = 1.5f;
    [Export]
    public float rock_min_height
    {
        get => __prop_rock_min_height;
        set
        {
            float v = value;
            __prop_rock_min_height = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_rock_max_height = 135.0f;
    [Export]
    public float rock_max_height
    {
        get => __prop_rock_max_height;
        set
        {
            float v = value;
            __prop_rock_max_height = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_enable_vegetation = true;
    [ExportGroup("Vegetation & Wildflowers")]
    [Export]
    public bool enable_vegetation
    {
        get => __prop_enable_vegetation;
        set
        {
            bool v = value;
            __prop_enable_vegetation = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_vegetation_seed = 202;
    [Export]
    public int vegetation_seed
    {
        get => __prop_vegetation_seed;
        set
        {
            int v = value;
            __prop_vegetation_seed = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_vegetation_count = 350;
    [Export(PropertyHint.Range, "0,1000,20")]
    public int vegetation_count
    {
        get => __prop_vegetation_count;
        set
        {
            int v = value;
            __prop_vegetation_count = clampi(v, 0, 1500);
            _rebuild_if_ready();
        }
    }
    private float __prop_vegetation_spawn_radius = 270.0f;
    [Export]
    public float vegetation_spawn_radius
    {
        get => __prop_vegetation_spawn_radius;
        set
        {
            float v = value;
            __prop_vegetation_spawn_radius = maxf(v, 10.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_vegetation_clearing_radius = 5.0f;
    [Export]
    public float vegetation_clearing_radius
    {
        get => __prop_vegetation_clearing_radius;
        set
        {
            float v = value;
            __prop_vegetation_clearing_radius = maxf(v, 0.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_vegetation_spacing = 3.2f;
    [Export]
    public float min_vegetation_spacing
    {
        get => __prop_min_vegetation_spacing;
        set
        {
            float v = value;
            __prop_min_vegetation_spacing = maxf(v, 0.5f);
            _rebuild_if_ready();
        }
    }
    private float __prop_min_vegetation_normal_y = 0.80f;
    [Export]
    public float min_vegetation_normal_y
    {
        get => __prop_min_vegetation_normal_y;
        set
        {
            float v = value;
            __prop_min_vegetation_normal_y = clampf(v, 0.0f, 1.0f);
            _rebuild_if_ready();
        }
    }
    private float __prop_vegetation_min_height = 4.0f;
    [Export]
    public float vegetation_min_height
    {
        get => __prop_vegetation_min_height;
        set
        {
            float v = value;
            __prop_vegetation_min_height = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_vegetation_max_height = 95.0f;
    [Export]
    public float vegetation_max_height
    {
        get => __prop_vegetation_max_height;
        set
        {
            float v = value;
            __prop_vegetation_max_height = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_preview_grass_in_editor = false;
    [ExportGroup("Editor Preview")]
    [Export]
    public bool preview_grass_in_editor
    {
        get => __prop_preview_grass_in_editor;
        set
        {
            bool v = value;
            __prop_preview_grass_in_editor = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_editor_grass_count = 4000;
    [Export(PropertyHint.Range, "0,8000,100")]
    public int editor_grass_count
    {
        get => __prop_editor_grass_count;
        set
        {
            int v = value;
            __prop_editor_grass_count = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_preview_trees_in_editor = false;
    [Export]
    public bool preview_trees_in_editor
    {
        get => __prop_preview_trees_in_editor;
        set
        {
            bool v = value;
            __prop_preview_trees_in_editor = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_editor_tree_count = 40;
    [Export(PropertyHint.Range, "0,100,10")]
    public int editor_tree_count
    {
        get => __prop_editor_tree_count;
        set
        {
            int v = value;
            __prop_editor_tree_count = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_preview_rocks_in_editor = false;
    [Export]
    public bool preview_rocks_in_editor
    {
        get => __prop_preview_rocks_in_editor;
        set
        {
            bool v = value;
            __prop_preview_rocks_in_editor = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_editor_rock_count = 25;
    [Export(PropertyHint.Range, "0,100,5")]
    public int editor_rock_count
    {
        get => __prop_editor_rock_count;
        set
        {
            int v = value;
            __prop_editor_rock_count = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_preview_vegetation_in_editor = false;
    [Export]
    public bool preview_vegetation_in_editor
    {
        get => __prop_preview_vegetation_in_editor;
        set
        {
            bool v = value;
            __prop_preview_vegetation_in_editor = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_editor_vegetation_count = 40;
    [Export(PropertyHint.Range, "0,100,10")]
    public int editor_vegetation_count
    {
        get => __prop_editor_vegetation_count;
        set
        {
            int v = value;
            __prop_editor_vegetation_count = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_editor_subdivisions = 48;
    [Export(PropertyHint.Range, "24,128,8")]
    public int editor_subdivisions
    {
        get => __prop_editor_subdivisions;
        set
        {
            int v = value;
            __prop_editor_subdivisions = clampi(v, 24, 256);
            _cached_grid_coords = Array.Empty<float>();
            _rebuild_if_ready();
        }
    }
    private bool __prop_enable_mountain_fog = true;
    [ExportGroup("Mountain Mist & Fog")]
    [Export]
    public bool enable_mountain_fog
    {
        get => __prop_enable_mountain_fog;
        set
        {
            bool v = value;
            __prop_enable_mountain_fog = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_mountain_fog_min_height = 108.0f;
    [Export(PropertyHint.Range, "70.0,220.0,2.0")]
    public float mountain_fog_min_height
    {
        get => __prop_mountain_fog_min_height;
        set
        {
            float v = value;
            __prop_mountain_fog_min_height = v;
            _rebuild_if_ready();
        }
    }
    private int __prop_mountain_fog_count = 160;
    [Export(PropertyHint.Range, "0,320,10")]
    public int mountain_fog_count
    {
        get => __prop_mountain_fog_count;
        set
        {
            int v = value;
            __prop_mountain_fog_count = v;
            _rebuild_if_ready();
        }
    }
    private float __prop_mountain_fog_opacity = 0.34f;
    [Export(PropertyHint.Range, "0.05,0.85,0.02")]
    public float mountain_fog_opacity
    {
        get => __prop_mountain_fog_opacity;
        set
        {
            float v = value;
            __prop_mountain_fog_opacity = v;
            _rebuild_if_ready();
        }
    }
    private Color __prop_mountain_fog_color = new Color(0.90f, 0.94f, 0.99f, 1.0f);
    [Export]
    public Color mountain_fog_color
    {
        get => __prop_mountain_fog_color;
        set
        {
            Color v = value;
            __prop_mountain_fog_color = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_enable_cave = true;
    [ExportGroup("Colossal World Cave")]
    [Export]
    public bool enable_cave
    {
        get => __prop_enable_cave;
        set
        {
            bool v = value;
            __prop_enable_cave = v;
            _rebuild_if_ready();
        }
    }
    private bool __prop_preview_cave_in_editor = false;
    [Export]
    public bool preview_cave_in_editor
    {
        get => __prop_preview_cave_in_editor;
        set
        {
            bool v = value;
            __prop_preview_cave_in_editor = v;
            _rebuild_if_ready();
        }
    }
    public FastNoiseLite _noise;
    public float[] _cached_grid_coords = Array.Empty<float>();
    public float[] _cached_grid_heights = Array.Empty<float>();
    public int _cached_grid_heights_n = -1;
    public bool _built_once = false;
    public bool _rebuild_pending = false;

    public override void _Ready()
    {
        SetProcess(!(Engine.IsEditorHint()));
        if (!(Engine.IsEditorHint()))
        {
            int authored_base = grass_count;
            if (!(HasMeta("authored_grass_count")))
            {
                SetMeta("authored_grass_count", authored_base);
            }
            SlimeSettings settings = SlimeSettings.get_or_create();
            if ((settings != null))
            {
                int q_idx = clampi(VInt(settings.get_value("graphics", "quality_preset", 0)), 0, (SlimeSettings.QUALITY_PRESETS.Count - 1));
                GDict preset = SlimeSettings.QUALITY_PRESETS[q_idx];
                float g_mult = VFloat(settings.get_value("graphics", "grass_density", preset["grass_mult"]));
                grass_count = clampi((int)(round(((float)(authored_base) * g_mult))), 0, 250000);
                _active_grass_vis_end = clampf(((float)(DFloat(preset, "vis_grass", 160.0f)) * 0.56f), 28.0f, 95.0f);
            }
            if ((GetParent() != null))
            {
                Node3D slime_node = (GetParent().GetNodeOrNull("Slime") as Node3D);
                if ((slime_node != null))
                {
                    _grass_center = new Vector2(slime_node.Position.X, slime_node.Position.Z);
                }
            }
        }
        _built_once = true;
        rebuild();
    }

    public void _rebuild_if_ready()
    {
        if (((!(IsInsideTree()) || !(IsNodeReady())) || !(_built_once)))
        {
            return;
        }
        if (!(_rebuild_pending))
        {
            _rebuild_pending = true;
            CallDeferred("_deferred_rebuild");
        }
    }

    public void _deferred_rebuild()
    {
        if (!(_rebuild_pending))
        {
            return;
        }
        _rebuild_pending = false;
        rebuild();
    }

    public WebwoodRegion get_webwood_region()
    {
        WebwoodRegion reg = (GetNodeOrNull("WebwoodRegion") as WebwoodRegion);
        if (((reg == null) && (webwood_scene != null)))
        {
            reg = (webwood_scene.Instantiate() as WebwoodRegion);
            if ((reg != null))
            {
                reg.Name = "WebwoodRegion";
                AddChild(reg);
            }
        }
        if (((reg != null) && (webwood_profile_override != null)))
        {
            reg.Set("profile", webwood_profile_override);
        }
        return reg;
    }

    public GDict get_webwood_layout()
    {
        WebwoodRegion reg = get_webwood_region();
        if ((reg != null))
        {
            return reg.get_effective_layout();
        }
        return new GDict();
    }

    private static readonly Variant WebwoodCenterKey = Variant.From("center");

    public Vector2 get_webwood_center()
    {
        // This is reached for every land height sample. Query the live dictionary
        // once: no per-query native key allocation, and no stale managed cache.
        if (_webwood_layout.TryGetValue(WebwoodCenterKey, out Variant center))
            return VVec2(center, WorldLandmarks.SPIDER_FOREST_CENTER);
        if (_webwood_layout.Count != 0)
            return WorldLandmarks.SPIDER_FOREST_CENTER;
        WebwoodRegion reg = (GetNodeOrNull("WebwoodRegion") as WebwoodRegion);
        if ((reg != null))
        {
            return DVec2(reg.get_effective_layout(), "center", WorldLandmarks.SPIDER_FOREST_CENTER);
        }
        return WorldLandmarks.SPIDER_FOREST_CENTER;
    }

    public void _apply_webwood_shader_uniforms(ShaderMaterial mat, GDict layout)
    {
        if (((mat == null) || (layout.Count == 0)))
        {
            return;
        }
        mat.SetShaderParameter("u_webwood_center", DVec2(layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER));
        mat.SetShaderParameter("u_webwood_trail_start", DVec2(layout, "trail_start", WorldLandmarks.SPIDER_TRAIL_START));
        mat.SetShaderParameter("u_webwood_trail_bend", DVec2(layout, "trail_bend", WorldLandmarks.SPIDER_TRAIL_BEND));
    }
    public bool _android_build_in_progress = false;
    public int _android_build_gen = 0;
    public float AndroidBuildProgress = 0.0f;
    public string AndroidBuildStatus = "Building terrain...";
    private float _regionCullAccum = 0.0f;
    private readonly Dictionary<ulong, Vector2> _regionCenterCache = new();
    private readonly Dictionary<ulong, List<GpuParticles3D>> _regionParticlesCache = new();
    private bool _androidPerfApplied = false;

    public void rebuild()
    {
        var boot = DesktopWorldBoot.For(this);
        if (boot != null && boot.ClaimTerrain())
        {
            RebuildDesktopWorld(boot);
            return;
        }
        RebuildTerrain(null).GetAwaiter().GetResult();
    }

    private async void RebuildDesktopWorld(DesktopWorldBoot boot)
    {
        try
        {
            await RebuildTerrain(boot);
            boot.MarkTerrainReady();
        }
        catch (Exception error)
        {
            boot.Fail(error);
        }
    }

    private async Task RebuildTerrain(DesktopWorldBoot boot)
    {
        if (boot != null) await boot.PaintPhase("Preparing terrain…");
        _android_build_gen += 1;
        _android_build_in_progress = false;
        _setup_noise();
        _webwood_layout = get_webwood_layout();
        MeshInstance3D terrain_node = (GetNodeOrNull("Terrain") as MeshInstance3D);
        MultiMeshInstance3D grass_node = (GetNodeOrNull("Grass") as MultiMeshInstance3D);
        MultiMeshInstance3D wispy_node = (GetNodeOrNull("GrassWispy") as MultiMeshInstance3D);
        MultiMeshInstance3D distant_node = (GetNodeOrNull("GrassDistant") as MultiMeshInstance3D);
        if ((terrain_node != null))
        {
            _apply_webwood_shader_uniforms((terrain_node.MaterialOverride as ShaderMaterial), _webwood_layout);
            if ((terrain_node.MaterialOverride is ShaderMaterial))
            {
                ShaderMaterial tmat = (terrain_node.MaterialOverride as ShaderMaterial);
                tmat.SetShaderParameter("sea_level", sea_level);
                Texture2D rtex = (GD.Load("res://assets/nature/Rocks_Diffuse.png") as Texture2D);
                if ((rtex != null))
                {
                    tmat.SetShaderParameter("detail_rock_tex", rtex);
                }
                _sync_trail_map_to_material(tmat);
            }
        }
        if ((grass_node != null))
        {
            _apply_webwood_shader_uniforms((grass_node.MaterialOverride as ShaderMaterial), _webwood_layout);
        }
        if ((wispy_node != null))
        {
            _apply_webwood_shader_uniforms((wispy_node.MaterialOverride as ShaderMaterial), _webwood_layout);
        }
        if ((distant_node != null))
        {
            _apply_webwood_shader_uniforms((distant_node.MaterialOverride as ShaderMaterial), _webwood_layout);
        }
        MeshInstance3D water_node = (GetNodeOrNull("Water") as MeshInstance3D);
        Node3D trees_node = (GetNodeOrNull("Trees") as Node3D);
        Node3D rocks_node = (GetNodeOrNull("Rocks") as Node3D);
        Node3D veg_node = (GetNodeOrNull("Vegetation") as Node3D);
        if (!(Engine.IsEditorHint()))
        {
            float theta_sw = atan2(2260.0f, 1060.0f);
            float r_sw = (_find_shoreline_radius(theta_sw) - 6.0f);
            WorldLandmarks.shipwreck_cove_xz = (new Vector2(cos(theta_sw), sin(theta_sw)) * r_sw);
            WorldLandmarks.roadside_poi_spots.Clear();
            Vector2 web_c_init = get_webwood_center();
            foreach (Vector2 cand in WorldLandmarks.get_roadside_turnout_candidates())
            {
                GDict fr = WorldLandmarks.get_closest_road_frame(cand, web_c_init);
                WorldLandmarks.roadside_poi_spots.Add(((VVec2(fr["point"])) + ((VVec2(fr["normal"])) * 5.6f)));
            }
        }
        if ((terrain_node != null))
        {
            if (boot != null) await boot.PaintPhase("Shaping the land and collisions…");
            terrain_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            await BuildTerrainMesh(terrain_node, boot);
            if (!(Engine.IsEditorHint()))
            {
                _build_terrain_occluder();
            }
        }
        _cached_grass_data.Clear();
        _cached_regional_grass_data.Clear();
        _cached_grass_count = -1;
        if ((!(Engine.IsEditorHint()) && (_active_grass_vis_end <= 0.0f)))
        {
            SlimeSettings settings_r = SlimeSettings.get_or_create();
            if ((settings_r != null))
            {
                int q_idx_r = clampi(VInt(settings_r.get_value("graphics", "quality_preset", 0)), 0, (SlimeSettings.QUALITY_PRESETS.Count - 1));
                float raw_vis_grass_r = (((OS.GetName() == "Android") && (q_idx_r == 0)) ? 42.0f : (float)(DFloat(SlimeSettings.QUALITY_PRESETS[q_idx_r], "vis_grass", 160.0f)));
                _active_grass_vis_end = clampf((raw_vis_grass_r * 0.56f), 22.0f, 95.0f);
            }
        }
        if ((!(Engine.IsEditorHint()) && (OS.GetName() == "Android")))
        {
            _build_cave();
            _regionCenterCache.Clear();
            _regionParticlesCache.Clear();
            AndroidBuildProgress = 0.25f;
            AndroidBuildStatus = "Building biomes & ocean...";
            _android_build_in_progress = true;
            _finish_android_rebuild(_android_build_gen, water_node, grass_node, wispy_node, trees_node, rocks_node, veg_node);
            return;
        }
        if (boot != null) await boot.PaintPhase("Building biomes and water…");
        await BuildCozyBiomes(boot);
        VillageBuilder.ensure_dock_layout(this);
        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        if ((water_node != null))
        {
            _build_water_mesh(water_node);
        }
        if (boot != null) await boot.PaintPhase("Scattering grass…");
        if ((grass_node != null))
        {
            grass_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (boot != null) await BuildGrassMultimesh(grass_node, true, boot);
            else _build_grass_multimesh(grass_node);
        }
        if (boot != null) await boot.PaintPhase("Growing the meadows…");
        if ((wispy_node != null))
        {
            wispy_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _build_grass_wispy_multimesh(wispy_node);
        }
        if (boot != null) await boot.PaintPhase("Planting forests…");
        if ((trees_node != null))
        {
            _build_trees(trees_node);
        }
        if (boot != null) await boot.PaintPhase("Placing rocks and flora…");
        if ((rocks_node != null))
        {
            _build_rocks(rocks_node);
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
        }
        if ((veg_node != null))
        {
            _build_vegetation(veg_node);
        }
        _build_mountain_fog();
        if (boot != null) await BuildCave(boot);
        else _build_cave();
        if (boot != null) await boot.PaintPhase("Assembling Slimebrook village…");
        if (boot != null) await BuildVillage(boot);
        else _build_village();
        if (boot != null) await boot.PaintPhase("Placing world landmarks…");
        if (boot != null) await BuildLandmarks(boot);
        else _build_landmarks();
        _regionCenterCache.Clear();
        _regionParticlesCache.Clear();
        _update_region_distance_culling(true);
    }

    public async void _finish_android_rebuild(int build_gen, MeshInstance3D water_node, MultiMeshInstance3D grass_node, MultiMeshInstance3D wispy_node, Node3D trees_node, Node3D rocks_node, Node3D veg_node)
    {
        AndroidBuildProgress = 0.34f;
        AndroidBuildStatus = "Building biomes & ocean...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        _build_cozy_biomes();
        VillageBuilder.ensure_dock_layout(this);
        if (is_instance_valid(water_node))
        {
            _build_water_mesh(water_node);
        }
        AndroidBuildProgress = 0.46f;
        AndroidBuildStatus = "Growing grass...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        if (is_instance_valid(grass_node))
        {
            grass_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _build_grass_multimesh(grass_node);
        }
        AndroidBuildProgress = 0.56f;
        AndroidBuildStatus = "Growing meadow grass...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        if (is_instance_valid(wispy_node))
        {
            wispy_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _build_grass_wispy_multimesh(wispy_node);
        }
        AndroidBuildProgress = 0.66f;
        AndroidBuildStatus = "Planting forests...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        if (is_instance_valid(trees_node))
        {
            _build_trees(trees_node);
        }
        AndroidBuildProgress = 0.74f;
        AndroidBuildStatus = "Placing rocks...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        if (is_instance_valid(rocks_node))
        {
            _build_rocks(rocks_node);
        }
        AndroidBuildProgress = 0.80f;
        AndroidBuildStatus = "Placing flora...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        if (is_instance_valid(veg_node))
        {
            _build_vegetation(veg_node);
        }
        AndroidBuildProgress = 0.86f;
        AndroidBuildStatus = "Building atmosphere...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        _build_mountain_fog();
        AndroidBuildProgress = 0.90f;
        AndroidBuildStatus = "Building village...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        _build_village();
        AndroidBuildProgress = 0.95f;
        AndroidBuildStatus = "Building landmarks...";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        _build_landmarks();
        _regionCenterCache.Clear();
        _regionParticlesCache.Clear();
        _apply_android_performance_pass();
        _update_region_distance_culling(true);
        AndroidBuildProgress = 0.98f;
        AndroidBuildStatus = "Warming up shaders...";
        await _warmup_android_shaders();
        if ((!(IsInsideTree()) || (build_gen != _android_build_gen)))
        {
            return;
        }
        AndroidBuildProgress = 1.0f;
        AndroidBuildStatus = "Ready!";
        _android_build_in_progress = false;
    }

    private async Task _warmup_android_shaders()
    {
        if (!IsInsideTree() || DisplayServer.GetName() == "headless")
        {
            return;
        }
        List<Material> mats = new List<Material>();
        void collectMat(Material m)
        {
            if (m != null && !mats.Contains(m))
            {
                mats.Add(m);
            }
        }
        MeshInstance3D terrainMi = GetNodeOrNull("Terrain") as MeshInstance3D;
        if (terrainMi != null)
        {
            collectMat(terrainMi.MaterialOverride);
            if (terrainMi.Mesh != null && terrainMi.Mesh.GetSurfaceCount() > 0)
            {
                collectMat(terrainMi.GetActiveMaterial(0));
            }
        }
        MeshInstance3D waterMi = GetNodeOrNull("Water") as MeshInstance3D;
        if (waterMi != null)
        {
            collectMat(waterMi.MaterialOverride);
            if (waterMi.Mesh != null && waterMi.Mesh.GetSurfaceCount() > 0)
            {
                collectMat(waterMi.GetActiveMaterial(0));
            }
        }
        Node playerSlime = GetTree().GetFirstNodeInGroup("player_slime");
        if (playerSlime != null)
        {
            MeshInstance3D bodyMi = playerSlime.GetNodeOrNull("Body") as MeshInstance3D;
            if (bodyMi != null)
            {
                collectMat(bodyMi.MaterialOverride);
            }
        }
        string[] extraShaders = new string[]
        {
            "res://terrain/terrain.gdshader",
            "res://terrain/water.gdshader",
            "res://terrain/cave_water.gdshader",
            "res://terrain/cave_rock.gdshader",
            "res://shaders/slime.gdshader",
            "res://shaders/actor_matte.gdshader",
            "res://terrain/tree_impostor.gdshader"
        };
        foreach (string shPath in extraShaders)
        {
            if (ResourceLoader.Exists(shPath))
            {
                Shader sh = GD.Load<Shader>(shPath);
                if (sh != null)
                {
                    mats.Add(new ShaderMaterial { Shader = sh });
                }
            }
        }
        if (mats.Count == 0)
        {
            return;
        }
        SubViewport vp = new SubViewport
        {
            Name = "_ShaderWarmupVP",
            Size = new Vector2I(32, 32),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        Camera3D cam = new Camera3D { Position = new Vector3(0.0f, 0.0f, 2.5f) };
        DirectionalLight3D light = new DirectionalLight3D { RotationDegrees = new Vector3(-45.0f, 30.0f, 0.0f) };
        vp.AddChild(cam);
        vp.AddChild(light);
        QuadMesh quad = new QuadMesh { Size = new Vector2(0.4f, 0.4f) };
        for (int i = 0; i < mats.Count; i++)
        {
            MeshInstance3D card = new MeshInstance3D
            {
                Mesh = quad,
                MaterialOverride = mats[i],
                Position = new Vector3(((i % 4) - 1.5f) * 0.25f, ((i / 4) - 1.0f) * 0.25f, 0.0f)
            };
            vp.AddChild(card);
        }
        AddChild(vp);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (IsInstanceValid(vp) && IsInsideTree())
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if (IsInstanceValid(vp))
        {
            vp.QueueFree();
        }
    }

    public void _build_village()
    {
        BuildVillage(null).GetAwaiter().GetResult();
    }

    private async Task BuildVillage(DesktopWorldBoot boot)
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        Node v_reg = _ensure_region_node("VillageRegion", village_scene);
        if (boot != null) await VillageBuilder.BuildVillagePhased(this, v_reg, boot);
        else VillageBuilder.build_village(this, v_reg);
    }

    public Node _ensure_region_node(string node_name, PackedScene scene_res)
    {
        Node n = GetNodeOrNull(node_name);
        if (((n == null) && (scene_res != null)))
        {
            n = scene_res.Instantiate();
            if ((n != null))
            {
                n.Name = node_name;
                AddChild(n);
            }
        }
        return n;
    }

    public void _build_cozy_biomes() => BuildCozyBiomes(null).GetAwaiter().GetResult();

    private async Task BuildCozyBiomes(DesktopWorldBoot boot)
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        CozyBiomesBuilder cozy_b = (GetNodeOrNull("CozyBiomes") as CozyBiomesBuilder);
        if ((cozy_b == null))
        {
            cozy_b = new CozyBiomesBuilder();
            cozy_b.Name = "CozyBiomes";
            AddChild(cozy_b);
        }
        await cozy_b.BuildAllPhased(this, boot);
    }

    public void _build_landmarks()
    {
        BuildLandmarks(null).GetAwaiter().GetResult();
    }

    private async Task BuildLandmarks(DesktopWorldBoot boot)
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        if (boot != null) await boot.PaintPhase("Preparing the ancient crypt…");
        Node crypt_reg = _ensure_region_node("SkeletonCryptRegion", skeleton_crypt_scene);
        DungeonCaveBuilder skel_cave = (GetNodeOrNull("SkeletonDungeonCave") as DungeonCaveBuilder);
        if (((skel_cave == null) && (crypt_reg != null)))
        {
            skel_cave = (crypt_reg.GetNodeOrNull("SkeletonDungeonCave") as DungeonCaveBuilder);
        }
        if ((skel_cave == null))
        {
            skel_cave = new DungeonCaveBuilder();
            skel_cave.Set("crypt_region", crypt_reg);
            if ((crypt_reg != null))
            {
                crypt_reg.AddChild(skel_cave);
            }
            else
            {
                AddChild(skel_cave);
            }
        }
        else
        {
            skel_cave.Set("crypt_region", crypt_reg);
        }
        if (boot != null) await boot.PaintPhase("Preparing the crags and waystones…");
        Node wolf_reg = _ensure_region_node("WolfCragRegion", wolf_crag_scene);
        Node waystones_reg = _ensure_region_node("WaystonesRegion", waystones_scene);
        Node rat_reg = _ensure_region_node("RatWarrenRegion", rat_warren_scene);
        TerritoryBuilder terr_b = (GetNodeOrNull("BeastTerritories") as TerritoryBuilder);
        if ((terr_b == null))
        {
            terr_b = new TerritoryBuilder();
            terr_b.Name = "BeastTerritories";
            AddChild(terr_b);
            if (boot != null)
                await terr_b.SetupTerritoriesPhased(this, _spider_forest_trees, get_webwood_region(), wolf_reg, waystones_reg, rat_reg, boot);
            else
                terr_b.setup_territories(this, _spider_forest_trees, get_webwood_region(), wolf_reg, waystones_reg, rat_reg);
        }
    }

    public void _build_cave()
    {
        BuildCave(null).GetAwaiter().GetResult();
    }

    private async Task BuildCave(DesktopWorldBoot boot)
    {
        CaveSystem cave_node = (GetNodeOrNull("Cave") as CaveSystem);
        if (!(enable_cave))
        {
            if ((cave_node != null))
            {
                cave_node._clear_generated_children();
            }
            return;
        }
        if ((Engine.IsEditorHint() && !(preview_cave_in_editor)))
        {
            if ((cave_node != null))
            {
                cave_node._clear_generated_children();
            }
            return;
        }
        if ((cave_node == null))
        {
            cave_node = new CaveSystem();
            cave_node.Name = "Cave";
            AddChild(cave_node);
        }
        if (boot != null) await cave_node.RebuildCavePhased(this, terrain_seed, true, boot);
        else cave_node.rebuild_cave(this, terrain_seed, !(Engine.IsEditorHint()));
    }

    public void _setup_noise()
    {
        _cached_grid_heights = Array.Empty<float>();
        _cached_grid_heights_n = -1;
        _noise = new FastNoiseLite();
        _noise.Seed = terrain_seed;
        _noise.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        _noise.Frequency = 1.0f;
        _noise.FractalType = FastNoiseLite.FractalTypeEnum.Fbm;
        _noise.FractalOctaves = 3;
        _noise.FractalLacunarity = 2.0f;
        _noise.FractalGain = 0.48f;
    }

    public float _smooth_ridge(float n)
    {
        return (1.0f - sqrt(((n * n) + 0.025f)));
    }

    public float _sculpted_peak(float x, float z, float px, float pz, float radius, float height, float ridge_angle)
    {
        float dx = (x - px);
        float bound = (radius * 1.55f);
        if (((dx > bound) || (dx < -bound)))
        {
            return 0.0f;
        }
        float dz = (z - pz);
        if (((dz > bound) || (dz < -bound)))
        {
            return 0.0f;
        }
        float d2 = ((dx * dx) + (dz * dz));
        float r2 = (radius * radius);
        if ((d2 >= (r2 * 2.4f)))
        {
            return 0.0f;
        }
        float ca = cos(ridge_angle);
        float sa = sin(ridge_angle);
        float rx = ((dx * ca) - (dz * sa));
        float rz = ((dx * sa) + (dz * ca));
        float ellip_d2 = ((((rx * rx)) / ((r2 * 1.35f))) + (((rz * rz)) / ((r2 * 0.65f))));
        if ((ellip_d2 >= 2.2f))
        {
            return 0.0f;
        }
        float base_falloff = exp((-ellip_d2 * 1.45f));
        float ridge_spine = _smooth_ridge(_noise.GetNoise2D(((rx * 0.0035f) + (px * 0.01f)), ((rz * 0.0055f) + (pz * 0.01f))));
        float sub_ridge = _smooth_ridge(_noise.GetNoise2D(((x * 0.006f) - 30.0f), ((z * 0.006f) + 40.0f)));
        float sculpt = clampf(((0.55f + (0.42f * ridge_spine)) + (0.18f * sub_ridge)), 0.0f, 1.25f);
        return ((height * base_falloff) * sculpt);
    }

    public float sample_height(float x, float z)
    {
        if ((_noise == null))
        {
            _setup_noise();
        }
        float dist_sq = ((x * x) + (z * z));
        float max_outer_r = (continent_radius + 950.0f);
        if ((dist_sq > (max_outer_r * max_outer_r)))
        {
            return seabed_depth;
        }
        float dist = sqrt(dist_sq);
        float eff_dist = dist;
        float interior_mask = 1.0f;
        if ((dist > 1100.0f))
        {
            float warp_macro = (_noise.GetNoise2D(((x * 0.00055f) + 120.0f), ((z * 0.00055f) - 180.0f)) * 480.0f);
            float warp_bays = (_noise.GetNoise2D(((x * 0.0014f) - 250.0f), ((z * 0.0014f) + 210.0f)) * 160.0f);
            eff_dist = ((dist + warp_macro) + warp_bays);
            if ((eff_dist >= (continent_radius + 185.0f)))
            {
                return (seabed_depth + (_noise.GetNoise2D(((x * 0.003f) - 200.0f), ((z * 0.003f) + 200.0f)) * 3.0f));
            }
            interior_mask = smoothstep((continent_radius - 160.0f), (continent_radius - 820.0f), eff_dist);
        }
        float valley_floor = valley_floor_height;
        float inner_gentle = (_noise.GetNoise2D(((x * 0.010f) + 15.0f), ((z * 0.010f) - 12.0f)) * 1.2f);
        float meadow_hills = 0.0f;
        if ((dist > 26.0f))
        {
            float fg_blend = smoothstep(26.0f, 105.0f, dist);
            float hill_n1 = ((_noise.GetNoise2D(((x * 0.0052f) + 40.0f), ((z * 0.0052f) - 30.0f)) * 0.5f) + 0.5f);
            float hill_n2 = ((_noise.GetNoise2D(((x * 0.0105f) - 70.0f), ((z * 0.0105f) + 85.0f)) * 0.5f) + 0.5f);
            meadow_hills = (((((hill_n1 * 18.0f) + (hill_n2 * 6.5f))) * fg_blend) * hills_height_multiplier);
        }
        float highland_features = 0.0f;
        if ((interior_mask > 0.001f))
        {
            if ((z < 40.0f))
            {
                float p1 = _sculpted_peak(x, z, -310.0f, -520.0f, 360.0f, 142.0f, 0.45f);
                float p2 = _sculpted_peak(x, z, 340.0f, -550.0f, 380.0f, 155.0f, -0.42f);
                float p3 = _sculpted_peak(x, z, 20.0f, -1120.0f, 520.0f, 188.0f, 0.12f);
                float p4 = _sculpted_peak(x, z, -820.0f, -920.0f, 540.0f, 168.0f, 0.65f);
                float p5 = _sculpted_peak(x, z, 860.0f, -940.0f, 550.0f, 162.0f, -0.60f);
                float p6 = _sculpted_peak(x, z, -1350.0f, -450.0f, 480.0f, 130.0f, 0.95f);
                float p7 = _sculpted_peak(x, z, 1380.0f, -380.0f, 490.0f, 125.0f, -0.85f);
                highland_features += ((((((((p1 + p2) + p3) + p4) + p5) + p6) + p7)) * mountain_height_multiplier);
                if ((z < -280.0f))
                {
                    float north_bias = smoothstep(-280.0f, -850.0f, z);
                    float valley_carve = clampf(((_noise.GetNoise2D(((x * 0.0016f) - 40.0f), ((z * 0.0016f) + 90.0f)) * 1.15f) + 0.20f), 0.0f, 1.0f);
                    if ((valley_carve > 0.001f))
                    {
                        float r1 = _smooth_ridge(_noise.GetNoise2D(((x * 0.0022f) + 80.0f), ((z * 0.0022f) - 120.0f)));
                        highland_features += ((((pow(clampf(r1, 0.0f, 1.0f), 2.5f) * 95.0f) * north_bias) * valley_carve) * mountain_height_multiplier);
                    }
                }
            }
            if (((x < -120.0f) && (z > -500.0f)))
            {
                float west_bias = (smoothstep(-120.0f, -480.0f, x) * smoothstep(-500.0f, 900.0f, z));
                float mesa_env = clampf(((_noise.GetNoise2D(((x * 0.0015f) + 150.0f), ((z * 0.0015f) - 70.0f)) * 1.35f) + 0.25f), 0.0f, 1.0f);
                float mesa_raw = (mesa_env * 3.2f);
                float mesa_floor = floorf(mesa_raw);
                float mesa_tier = mesa_floor + smoothstep(0.15f, 0.85f, mesa_raw - mesa_floor);
                highland_features += (((mesa_tier * 28.0f) * west_bias) * mesa_height_multiplier);
            }
            if ((x > 100.0f))
            {
                float east_bias = smoothstep(100.0f, 480.0f, x);
                float downs_wave = (((_noise.GetNoise2D(((x * 0.0024f) - 110.0f), ((z * 0.0018f) + 110.0f)) * 0.5f) + 0.5f));
                float east_ridge = 0.0f;
                if ((z > -100.0f))
                {
                    east_ridge = ((pow(_smooth_ridge(_noise.GetNoise2D(((x * 0.0018f) + 200.0f), ((z * 0.0018f) - 140.0f))), 2.2f) * 48.0f) * smoothstep(-100.0f, 800.0f, z));
                }
                highland_features += (((((downs_wave * 36.0f) + east_ridge)) * east_bias) * hills_height_multiplier);
            }
            if (((z > 200.0f) && (x > -600.0f)))
            {
                float south_bias = (smoothstep(200.0f, 700.0f, z) * smoothstep(-600.0f, 600.0f, x));
                highland_features += (((pow(_smooth_ridge(_noise.GetNoise2D(((x * 0.0020f) - 60.0f), ((z * 0.0020f) + 180.0f))), 2.0f) * 52.0f) * south_bias) * hills_height_multiplier);
            }
            highland_features *= interior_mask;
        }
        float land_h = maxf((((valley_floor + inner_gentle) + (meadow_hills * ((0.35f + (0.65f * interior_mask))))) + highland_features), 20.0f);
        if (enable_cave)
        {
            land_h = CaveSystem.apply_overworld_mountain_and_plaza(x, z, land_h, _noise);
        }
        land_h = WorldLandmarks.apply_landmark_terrain_grading(x, z, land_h, get_webwood_center());
        float coast_inner = (continent_radius - 295.0f);
        float base_h = land_h;
        if ((eff_dist > coast_inner))
        {
            float coast_outer = (continent_radius + 205.0f);
            float cf = clampf((((coast_outer - eff_dist)) / ((coast_outer - coast_inner))), 0.0f, 1.0f);
            float dev = (cf - 0.42f);
            float cf_shelf = clampf((cf - ((0.50f * dev) * exp((-((dev * dev)) / 0.0361f)))), 0.0f, 1.0f);
            float smooth_f = ((cf_shelf * cf_shelf) * ((3.0f - (2.0f * cf_shelf))));
            float sea_bed = (seabed_depth + (_noise.GetNoise2D(((x * 0.003f) - 200.0f), ((z * 0.003f) + 200.0f)) * 3.0f));
            base_h = maxf(lerpf(sea_bed, land_h, smooth_f), sea_bed);
            float dune_mask = (smoothstep(0.6f, 2.0f, base_h) * ((1.0f - smoothstep(4.8f, 7.6f, base_h))));
            if ((dune_mask > 0.001f))
            {
                float dock_clear = smoothstep(14.0f, 36.0f, new Vector2((x - 655.0f), (z - 2430.0f)).Length());
                float dune_n = ((_noise.GetNoise2D(((x * 0.024f) + 310.0f), ((z * 0.024f) - 270.0f)) * 0.5f) + 0.5f);
                base_h += (((dune_n * 0.90f) * dune_mask) * dock_clear);
            }
        }
        float vdx = (x - 590.0f);
        float vdz = (z - 2200.0f);
        if (((absf(vdx) < 136.0f) && (absf(vdz) < 124.0f)))
        {
            float vn = sqrt(((((vdx * vdx)) / ((110.0f * 110.0f))) + (((vdz * vdz)) / ((98.0f * 98.0f)))));
            if ((vn < 1.25f))
            {
                float v_flat = (1.0f - smoothstep(0.75f, 1.25f, vn));
                float terrace_h = (20.0f + (((1.0f - clampf(vn, 0.0f, 1.0f))) * 0.45f));
                base_h = lerpf(base_h, terrace_h, (v_flat * 0.92f));
            }
        }
        return base_h;
    }

    public float sample_coast_distance(float x, float z)
    {
        float dist = new Vector2(x, z).Length();
        float eff_dist = dist;
        if ((dist > 1100.0f))
        {
            float warp_macro = (_noise.GetNoise2D(((x * 0.00055f) + 120.0f), ((z * 0.00055f) - 180.0f)) * 480.0f);
            float warp_bays = (_noise.GetNoise2D(((x * 0.0014f) - 250.0f), ((z * 0.0014f) + 210.0f)) * 160.0f);
            eff_dist = ((dist + warp_macro) + warp_bays);
        }
        return (eff_dist - ((continent_radius + 180.0f)));
    }

    public Vector3 sample_normal(float x, float z)
    {
        float eps = 4.0f;
        float hL = sample_height((x - eps), z);
        float hR = sample_height((x + eps), z);
        float hD = sample_height(x, (z - eps));
        float hU = sample_height(x, (z + eps));
        return new Vector3((hL - hR), (2.0f * eps), (hD - hU)).Normalized();
    }

    public float _grid_to_world(float u, float half)
    {
        float au = absf(u);
        float warped = ((0.27f * au) + ((0.73f * au) * au));
        return ((signf(u) * warped) * half);
    }

    public int _get_active_subdivisions()
    {
        if (Engine.IsEditorHint())
        {
            return editor_subdivisions;
        }
        if ((OS.GetName() == "Android"))
        {
            return mini(terrain_subdivisions, 128);
        }
        return terrain_subdivisions;
    }

    public void _ensure_grid_coords()
    {
        int n = _get_active_subdivisions();
        int row_count = (n + 1);
        if ((_cached_grid_coords.Length == row_count))
        {
            return;
        }
        float half = (terrain_size * 0.5f);
        ResizeArray(ref _cached_grid_coords, row_count);
        for (int i = 0; i < row_count; i++)
        {
            float u = (((((float)(i) / (float)(n))) * 2.0f) - 1.0f);
            _cached_grid_coords[i] = _grid_to_world(u, half);
        }
    }

    public int _find_grid_index(float val)
    {
        int n = _get_active_subdivisions();
        if ((val <= _cached_grid_coords[0]))
        {
            return 0;
        }
        if ((val >= _cached_grid_coords[n]))
        {
            return (n - 1);
        }
        int lo = 0;
        int hi = n;
        while (((lo + 1) < hi))
        {
            int mid = (((lo + hi)) >> 1);
            if ((_cached_grid_coords[mid] <= val))
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }
        return lo;
    }
    public const float CAVE_SUBDIV_X_MIN = -140.0f;
    public const float CAVE_SUBDIV_X_MAX = 5.0f;
    public const float CAVE_SUBDIV_Z_MIN = -120.0f;
    public const float CAVE_SUBDIV_Z_MAX = -30.0f;

    public int _get_cave_cell_subdiv(int n)
    {
        if ((n < 96))
        {
            return 1;
        }
        if ((OS.GetName() == "Android"))
        {
            return 4;
        }
        return 8;
    }

    public bool _is_cave_subdiv_cell(int ix, int iz, int n)
    {
        if ((n < 96))
        {
            return false;
        }
        if (((((ix < 0) || (iz < 0)) || (ix >= n)) || (iz >= n)))
        {
            return false;
        }
        float x0 = _cached_grid_coords[ix];
        float x1 = _cached_grid_coords[(ix + 1)];
        float z0 = _cached_grid_coords[iz];
        float z1 = _cached_grid_coords[(iz + 1)];
        bool in_cave_box = ((((enable_cave && (x1 > CAVE_SUBDIV_X_MIN)) && (x0 < CAVE_SUBDIV_X_MAX)) && (z1 > CAVE_SUBDIV_Z_MIN)) && (z0 < CAVE_SUBDIV_Z_MAX));
        bool in_village_box = ((((x1 > 455.0f) && (x0 < 735.0f)) && (z1 > 2075.0f)) && (z0 < 2520.0f));
        bool in_landmark_box = WorldLandmarks.is_in_extra_subdiv_box(x0, x1, z0, z1);
        return ((in_cave_box || in_village_box) || in_landmark_box);
    }

    public bool _is_quad_in_any_cutout(Vector3 v00, Vector3 v10, Vector3 v01, Vector3 v11)
    {
        if ((enable_cave && CaveSystem.is_quad_in_portal_cutout(v00, v10, v01, v11)))
        {
            return true;
        }
        return WorldLandmarks.is_quad_in_extra_cutout(v00, v10, v01, v11);
    }

    public float _sample_cave_subdiv_vertex_y(int ix, int iz, int sx, int sz, int sub, int n, float x0, float x1, float z0, float z1)
    {
        float tx = ((float)(sx) / (float)(sub));
        float tz = ((float)(sz) / (float)(sub));
        if (((sx == 0) && !(_is_cave_subdiv_cell((ix - 1), iz, n))))
        {
            return lerpf(sample_height(x0, z0), sample_height(x0, z1), tz);
        }
        if (((sx == sub) && !(_is_cave_subdiv_cell((ix + 1), iz, n))))
        {
            return lerpf(sample_height(x1, z0), sample_height(x1, z1), tz);
        }
        if (((sz == 0) && !(_is_cave_subdiv_cell(ix, (iz - 1), n))))
        {
            return lerpf(sample_height(x0, z0), sample_height(x1, z0), tx);
        }
        if (((sz == sub) && !(_is_cave_subdiv_cell(ix, (iz + 1), n))))
        {
            return lerpf(sample_height(x0, z1), sample_height(x1, z1), tx);
        }
        float vx = lerpf(x0, x1, tx);
        float vz = lerpf(z0, z1, tz);
        return sample_height(vx, vz);
    }

    public bool is_point_in_cave_cutout(float x, float z)
    {
        if (!(enable_cave))
        {
            return false;
        }
        if (((((x < CAVE_SUBDIV_X_MIN) || (x > CAVE_SUBDIV_X_MAX)) || (z < CAVE_SUBDIV_Z_MIN)) || (z > CAVE_SUBDIV_Z_MAX)))
        {
            return false;
        }
        _ensure_grid_coords();
        int n = _get_active_subdivisions();
        int ix = _find_grid_index(x);
        int iz = _find_grid_index(z);
        float x0 = _cached_grid_coords[ix];
        float x1 = _cached_grid_coords[(ix + 1)];
        float z0 = _cached_grid_coords[iz];
        float z1 = _cached_grid_coords[(iz + 1)];
        int sub = (_is_cave_subdiv_cell(ix, iz, n) ? _get_cave_cell_subdiv(n) : 1);
        float u_cell = clampf((((x - x0)) / maxf((x1 - x0), 1e-6f)), 0.0f, 1.0f);
        float v_cell = clampf((((z - z0)) / maxf((z1 - z0), 1e-6f)), 0.0f, 1.0f);
        int sx = clampi((int)(floor((u_cell * (float)(sub)))), 0, (sub - 1));
        int sz = clampi((int)(floor((v_cell * (float)(sub)))), 0, (sub - 1));
        float sx0 = lerpf(x0, x1, ((float)(sx) / (float)(sub)));
        float sx1 = lerpf(x0, x1, ((float)((sx + 1)) / (float)(sub)));
        float sz0 = lerpf(z0, z1, ((float)(sz) / (float)(sub)));
        float sz1 = lerpf(z0, z1, ((float)((sz + 1)) / (float)(sub)));
        Vector3 v00 = new Vector3(sx0, sample_height(sx0, sz0), sz0);
        Vector3 v10 = new Vector3(sx1, sample_height(sx1, sz0), sz0);
        Vector3 v01 = new Vector3(sx0, sample_height(sx0, sz1), sz1);
        Vector3 v11 = new Vector3(sx1, sample_height(sx1, sz1), sz1);
        return CaveSystem.is_quad_in_portal_cutout(v00, v10, v01, v11);
    }

    public Vector4 sample_surface_exact(float x, float z)
    {
        _ensure_grid_coords();
        int n = _get_active_subdivisions();
        int ix = _find_grid_index(x);
        int iz = _find_grid_index(z);
        float x0 = _cached_grid_coords[ix];
        float x1 = _cached_grid_coords[(ix + 1)];
        float z0 = _cached_grid_coords[iz];
        float z1 = _cached_grid_coords[(iz + 1)];
        float y00 = default;
        float y10 = default;
        float y01 = default;
        float y11 = default;
        float dx = default;
        float dz = default;
        float u = default;
        float v = default;
        if (_is_cave_subdiv_cell(ix, iz, n))
        {
            int sub = _get_cave_cell_subdiv(n);
            float u_cell = clampf((((x - x0)) / maxf((x1 - x0), 1e-6f)), 0.0f, 1.0f);
            float v_cell = clampf((((z - z0)) / maxf((z1 - z0), 1e-6f)), 0.0f, 1.0f);
            int sx = clampi((int)(floor((u_cell * (float)(sub)))), 0, (sub - 1));
            int sz = clampi((int)(floor((v_cell * (float)(sub)))), 0, (sub - 1));
            float sx0 = lerpf(x0, x1, ((float)(sx) / (float)(sub)));
            float sx1 = lerpf(x0, x1, ((float)((sx + 1)) / (float)(sub)));
            float sz0 = lerpf(z0, z1, ((float)(sz) / (float)(sub)));
            float sz1 = lerpf(z0, z1, ((float)((sz + 1)) / (float)(sub)));
            dx = (sx1 - sx0);
            dz = (sz1 - sz0);
            u = clampf((((x - sx0)) / maxf(dx, 1e-6f)), 0.0f, 1.0f);
            v = clampf((((z - sz0)) / maxf(dz, 1e-6f)), 0.0f, 1.0f);
            y00 = _sample_cave_subdiv_vertex_y(ix, iz, sx, sz, sub, n, x0, x1, z0, z1);
            y10 = _sample_cave_subdiv_vertex_y(ix, iz, (sx + 1), sz, sub, n, x0, x1, z0, z1);
            y01 = _sample_cave_subdiv_vertex_y(ix, iz, sx, (sz + 1), sub, n, x0, x1, z0, z1);
            y11 = _sample_cave_subdiv_vertex_y(ix, iz, (sx + 1), (sz + 1), sub, n, x0, x1, z0, z1);
        }
        else
        {
            dx = (x1 - x0);
            dz = (z1 - z0);
            u = clampf((((x - x0)) / maxf(dx, 1e-6f)), 0.0f, 1.0f);
            v = clampf((((z - z0)) / maxf(dz, 1e-6f)), 0.0f, 1.0f);
            int row_c = (n + 1);
            if (((_cached_grid_heights_n == n) && (_cached_grid_heights.Length == (row_c * row_c))))
            {
                int r0 = (iz * row_c);
                int r1 = (r0 + row_c);
                y00 = _cached_grid_heights[(r0 + ix)];
                y10 = _cached_grid_heights[((r0 + ix) + 1)];
                y01 = _cached_grid_heights[(r1 + ix)];
                y11 = _cached_grid_heights[((r1 + ix) + 1)];
            }
            else
            {
                y00 = sample_height(x0, z0);
                y10 = sample_height(x1, z0);
                y01 = sample_height(x0, z1);
                y11 = sample_height(x1, z1);
            }
        }
        float h = 0.0f;
        Vector3 norm = Vector3.Up;
        if (((u + v) <= 1.0f))
        {
            h = ((y00 + (u * ((y10 - y00)))) + (v * ((y01 - y00))));
            float nx = (-dz * ((y10 - y00)));
            float ny = (dz * dx);
            float nz = (-dx * ((y01 - y00)));
            norm = new Vector3(nx, ny, nz).Normalized();
        }
        else
        {
            h = ((y11 + (((1.0f - u)) * ((y01 - y11)))) + (((1.0f - v)) * ((y10 - y11))));
            float nx = (dz * ((y01 - y11)));
            float ny = (dx * dz);
            float nz = (-dx * ((y11 - y10)));
            norm = new Vector3(nx, ny, nz).Normalized();
        }
        return new Vector4(norm.X, norm.Y, norm.Z, h);
    }

    public Vector4 sample_support_floor(float x, float z, float actor_foot_y)
    {
        Vector4 over_surf = sample_surface_exact(x, z);
        if (WorldLandmarks.is_in_extra_cave(x, z, actor_foot_y, over_surf.W))
        {
            Vector4 ec_surf = WorldLandmarks.sample_extra_cave_floor(x, z, actor_foot_y, over_surf.W);
            return new Vector4(ec_surf.X, ec_surf.Y, ec_surf.Z, (ec_surf.W - 0.30f));
        }
        if (enable_cave)
        {
            if (CaveSystem.is_subterranean_or_cutout(x, z, actor_foot_y, over_surf.W))
            {
                Vector4 c_surf = CaveSystem.sample_sdf_floor_below(x, z, actor_foot_y, over_surf.W);
                return new Vector4(c_surf.X, c_surf.Y, c_surf.Z, (c_surf.W - 0.30f));
            }
            if ((actor_foot_y < (over_surf.W - 2.5f)))
            {
                Vector4 c_surf = CaveSystem.sample_sdf_floor_below(x, z, actor_foot_y, over_surf.W);
                if (((c_surf.W > -50.0f) && (c_surf.W <= (actor_foot_y + 1.0f))))
                {
                    return new Vector4(c_surf.X, c_surf.Y, c_surf.Z, (c_surf.W - 0.30f));
                }
                return new Vector4(0.0f, 1.0f, 0.0f, (actor_foot_y - 0.30f));
            }
        }
        return over_surf;
    }

    public float sample_spawn_floor_y(float x, float z, float est_foot_y)
    {
        float over_h = sample_height(x, z);
        if (WorldLandmarks.is_in_extra_cave(x, z, est_foot_y, over_h))
        {
            return WorldLandmarks.sample_extra_cave_floor(x, z, est_foot_y, over_h).W;
        }
        if (enable_cave)
        {
            if (CaveSystem.is_subterranean_or_cutout(x, z, est_foot_y, over_h))
            {
                return CaveSystem.sample_sdf_floor_below(x, z, est_foot_y, over_h).W;
            }
            if ((est_foot_y < (over_h - 2.5f)))
            {
                return CaveSystem.sample_sdf_floor_below(x, z, est_foot_y, over_h).W;
            }
        }
        return over_h;
    }

    public string _build_terrain_mesh_cache_sig(int n)
    {
        string lm_md5 = FileAccess.GetMd5("res://scripts/WorldLandmarks.cs").Left(8);
        return FormatArgs("tm_v13|%s|%d|%.1f|%d|%.1f|%.1f|%.1f|%.1f|%.2f|%.2f|%.2f|%d|%s|%s|%s|%s", lm_md5, terrain_seed, terrain_size, n, continent_radius, flat_center_radius, valley_floor_height, seabed_depth, mountain_height_multiplier, hills_height_multiplier, mesa_height_multiplier, collision_stride, str(enable_cave), str(DVec2(_webwood_layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER)), str(WorldLandmarks.RAT_WARREN_MOUTH), str(WorldLandmarks.SKEL_CAVE_MOUTH));
    }

    public float _sample_cutout_tuck(float vx, float vz, float vy)
    {
        if (((((enable_cave && (vx >= CAVE_SUBDIV_X_MIN)) && (vx <= CAVE_SUBDIV_X_MAX)) && (vz >= CAVE_SUBDIV_Z_MIN)) && (vz <= CAVE_SUBDIV_Z_MAX)))
        {
            Vector3 cl_v = CaveLayout.to_local(new Vector3(vx, 0.0f, vz));
            float patch_t = minf(CaveSDF.eval_sky_patch_t(cl_v.X, cl_v.Z), CaveSDF.eval_mouth_patch_t(cl_v.X, cl_v.Z));
            if ((patch_t < 0.70f))
            {
                float tuck_w = clampf((((0.70f - patch_t)) / 0.06f), 0.0f, 1.0f);
                tuck_w = ((tuck_w * tuck_w) * ((3.0f - (2.0f * tuck_w))));
                return (vy - (tuck_w * 0.65f));
            }
        }
        return vy;
    }

    public void _build_terrain_mesh(MeshInstance3D terrain_node) =>
        BuildTerrainMesh(terrain_node, null).GetAwaiter().GetResult();

    private async Task BuildTerrainMesh(MeshInstance3D terrain_node, DesktopWorldBoot boot)
    {
        int n = _get_active_subdivisions();
        float half = (terrain_size * 0.5f);
        _ensure_grid_coords();
        string tcache_path = "";
        if (!(Engine.IsEditorHint()))
        {
            tcache_path = Format("user://cache/terrain_mesh_%s.res", _build_terrain_mesh_cache_sig(n).Md5Text());
            if (ResourceLoader.Exists(tcache_path))
            {
                ArrayMesh cached_pack = (GD.Load(tcache_path) as ArrayMesh);
                if (((cached_pack != null) && (VInt(cached_pack.GetMeta("grid_n", -1)) == n)))
                {
                    List<float> c_heights = VFloatList(cached_pack.GetMeta("heights", Array.Empty<float>()));
                    GArray c_coords = VArr(cached_pack.GetMeta("chunk_coords", new GArray()));
                    GArray c_aabbs = VArr(cached_pack.GetMeta("chunk_aabbs", new GArray()));
                    ConcavePolygonShape3D c_col = VObj<ConcavePolygonShape3D>(cached_pack.GetMeta("col_shape", default(Variant)));
                    if ((((c_heights.Count == (((n + 1)) * ((n + 1)))) && (c_coords.Count == cached_pack.GetSurfaceCount())) && (c_aabbs.Count == cached_pack.GetSurfaceCount())))
                    {
                        _cached_grid_heights = c_heights.ToArray();
                        _cached_grid_heights_n = n;
                        Node old_c = terrain_node.GetNodeOrNull("TerrainChunks");
                        if ((old_c != null))
                        {
                            terrain_node.RemoveChild(old_c);
                            old_c.Free();
                        }
                        Node3D cr = new Node3D();
                        cr.Name = "TerrainChunks";
                        terrain_node.AddChild(cr);
                        Material m_ov = terrain_node.MaterialOverride;
                        GeometryInstance3D.ShadowCastingSetting sh_m = terrain_node.CastShadow;
                        GeometryInstance3D.GIModeEnum gi_m = terrain_node.GIMode;
                        for (int si = 0; si < cached_pack.GetSurfaceCount(); si++)
                        {
                            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                            ArrayMesh cm = new ArrayMesh();
                            cm.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, cached_pack.SurfaceGetArrays(si));
                            Vector2I coord = VVec2I(c_coords[si]);
                            MeshInstance3D cmi = new MeshInstance3D();
                            cmi.Name = FormatArgs("TerrainChunk_%d_%d", coord.X, coord.Y);
                            cmi.Mesh = cm;
                            cmi.MaterialOverride = m_ov;
                            cmi.CastShadow = sh_m;
                            cmi.GIMode = gi_m;
                            cmi.CustomAabb = VAabb(c_aabbs[si]);
                            cr.AddChild(cmi);
                        }
                        terrain_node.Mesh = null;
                        terrain_node.CustomAabb = new Aabb();
                        CollisionShape3D csn = (terrain_node.GetNodeOrNull("StaticBody3D/CollisionShape3D") as CollisionShape3D);
                        StaticBody3D sb = (terrain_node.GetNodeOrNull("StaticBody3D") as StaticBody3D);
                        if ((sb != null))
                        {
                            sb.CollisionLayer = (uint)(1);
                            sb.CollisionMask = (uint)(0);
                            Node old_sc = sb.GetNodeOrNull("CutoutSkirtCollider");
                            if ((old_sc != null))
                            {
                                old_sc.QueueFree();
                            }
                        }
                        if ((csn != null))
                        {
                            if ((c_col != null))
                            {
                                csn.Disabled = false;
                                csn.Shape = c_col;
                            }
                            else if (Engine.IsEditorHint())
                            {
                                if (((csn.Shape == null) || (csn.Shape is ConcavePolygonShape3D)))
                                {
                                    BoxShape3D ph = new BoxShape3D();
                                    ph.Size = new Vector3(terrain_size, 1.0f, terrain_size);
                                    csn.Shape = ph;
                                }
                                csn.Disabled = true;
                            }
                            else
                            {
                                csn.Shape = null;
                            }
                        }
                        return;
                    }
                }
            }
        }
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        int row_count = (n + 1);
        ResizeList(verts, (row_count * row_count));
        ResizeList(normals, (row_count * row_count));
        ResizeList(uvs, (row_count * row_count));
        _ensure_grid_coords();
        float[] grid_coords = _cached_grid_coords;
        float inv_n = (1.0f / (float)(n));
        var heights = new List<float>();
        ResizeList(heights, (row_count * row_count));
        int idx = 0;
        for (int iz = 0; iz < row_count; iz++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float v_coord = ((float)(iz) * inv_n);
            float z = grid_coords[iz];
            for (int ix = 0; ix < row_count; ix++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                float u_coord = ((float)(ix) * inv_n);
                float x = grid_coords[ix];
                float h_val = sample_height(x, z);
                heights[idx] = h_val;
                verts[idx] = new Vector3(x, h_val, z);
                uvs[idx] = new Vector2(u_coord, v_coord);
                idx += 1;
            }
        }
        _cached_grid_heights = heights.ToArray();
        _cached_grid_heights_n = n;
        for (int iz = 0; iz < row_count; iz++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            int r_cur = (iz * row_count);
            int r_prev = (maxi((iz - 1), 0) * row_count);
            int r_next = (mini((iz + 1), n) * row_count);
            for (int ix = 0; ix < row_count; ix++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                int ix_prev = maxi((ix - 1), 0);
                int ix_next = mini((ix + 1), n);
                Vector3 dx = (verts[(r_cur + ix_next)] - verts[(r_cur + ix_prev)]);
                Vector3 dz = (verts[(r_next + ix)] - verts[(r_prev + ix)]);
                normals[(r_cur + ix)] = dz.Cross(dx).Normalized();
            }
        }
        Node old_chunks = terrain_node.GetNodeOrNull("TerrainChunks");
        if ((old_chunks != null))
        {
            terrain_node.RemoveChild(old_chunks);
            old_chunks.Free();
        }
        Node3D chunks_root = new Node3D();
        chunks_root.Name = "TerrainChunks";
        terrain_node.AddChild(chunks_root);
        bool cut_cave_portal = (n >= 96);
        int sub = _get_cave_cell_subdiv(n);
        int grid_chunks = 8;
        int cell_step = maxi(1, (int)(ceil(((float)(n) / (float)(grid_chunks)))));
        var vmap_local = new List<int>();
        ResizeList(vmap_local, verts.Count);
        var vmap_stamp = new List<int>();
        ResizeList(vmap_stamp, verts.Count);
        int cur_stamp = 0;
        Material mat_ov = terrain_node.MaterialOverride;
        GeometryInstance3D.ShadowCastingSetting shadow_mode = terrain_node.CastShadow;
        GeometryInstance3D.GIModeEnum gi = terrain_node.GIMode;
        ArrayMesh cache_pack = (!(Engine.IsEditorHint()) ? new ArrayMesh() : null);
        List<Vector2I> cache_coords = new List<Vector2I>();
        List<Aabb> cache_aabbs = new List<Aabb>();
        for (int cz = 0; cz < grid_chunks; cz++)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            int iz0 = (cz * cell_step);
            if ((iz0 >= n))
            {
                break;
            }
            int iz1 = mini((iz0 + cell_step), n);
            for (int cx = 0; cx < grid_chunks; cx++)
            {
                if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                int ix0 = (cx * cell_step);
                if ((ix0 >= n))
                {
                    break;
                }
                int ix1 = mini((ix0 + cell_step), n);
                cur_stamp += 1;
                var c_verts = new List<Vector3>();
                var c_normals = new List<Vector3>();
                var c_uvs = new List<Vector2>();
                var c_indices = new List<int>();
                Vector3 min_pt = new Vector3(INF, INF, INF);
                Vector3 max_pt = new Vector3(-INF, -INF, -INF);
                for (int iz = iz0; iz < iz1; iz++)
                {
                    int r0 = (iz * row_count);
                    int r1 = (((iz + 1)) * row_count);
                    float z0 = grid_coords[iz];
                    float z1 = grid_coords[(iz + 1)];
                    float v0_uv = ((float)(iz) * inv_n);
                    float v1_uv = ((float)((iz + 1)) * inv_n);
                    for (int ix = ix0; ix < ix1; ix++)
                    {
                        if (_is_cave_subdiv_cell(ix, iz, n))
                        {
                            float x0 = grid_coords[ix];
                            float x1 = grid_coords[(ix + 1)];
                            float u0_uv = ((float)(ix) * inv_n);
                            float u1_uv = ((float)((ix + 1)) * inv_n);
                            int base_v = c_verts.Count;
                            int s_row = (sub + 1);
                            Vector3 n00 = normals[(r0 + ix)];
                            Vector3 n10 = normals[((r0 + ix) + 1)];
                            Vector3 n01 = normals[(r1 + ix)];
                            Vector3 n11 = normals[((r1 + ix) + 1)];
                            float step_x = (((x1 - x0)) / (float)(sub));
                            float step_z = (((z1 - z0)) / (float)(sub));
                            bool edge_l = _is_cave_subdiv_cell((ix - 1), iz, n);
                            bool edge_r = _is_cave_subdiv_cell((ix + 1), iz, n);
                            bool edge_u = _is_cave_subdiv_cell(ix, (iz - 1), n);
                            bool edge_d = _is_cave_subdiv_cell(ix, (iz + 1), n);
                            for (int sz = 0; sz < s_row; sz++)
                            {
                                float tz = ((float)(sz) / (float)(sub));
                                float vz = lerpf(z0, z1, tz);
                                float v_uv = lerpf(v0_uv, v1_uv, tz);
                                Vector3 n_left = n00.Lerp(n01, tz);
                                Vector3 n_right = n10.Lerp(n11, tz);
                                bool on_z_seam = ((((sz == 0) && !(edge_u))) || (((sz == sub) && !(edge_d))));
                                for (int sx = 0; sx < s_row; sx++)
                                {
                                    float tx = ((float)(sx) / (float)(sub));
                                    float vx = lerpf(x0, x1, tx);
                                    float u_uv = lerpf(u0_uv, u1_uv, tx);
                                    float vy = _sample_cave_subdiv_vertex_y(ix, iz, sx, sz, sub, n, x0, x1, z0, z1);
                                    bool on_x_seam = ((((sx == 0) && !(edge_l))) || (((sx == sub) && !(edge_r))));
                                    Vector3 nrm = n_left.Lerp(n_right, tx).Normalized();
                                    if ((!(on_x_seam) && !(on_z_seam)))
                                    {
                                        vy = _sample_cutout_tuck(vx, vz, vy);
                                        float hL = _sample_cutout_tuck((vx - step_x), vz, sample_height((vx - step_x), vz));
                                        float hR = _sample_cutout_tuck((vx + step_x), vz, sample_height((vx + step_x), vz));
                                        float hD = _sample_cutout_tuck(vx, (vz - step_z), sample_height(vx, (vz - step_z)));
                                        float hU = _sample_cutout_tuck(vx, (vz + step_z), sample_height(vx, (vz + step_z)));
                                        nrm = new Vector3((((hL - hR)) * ((2.0f * step_z))), ((4.0f * step_x) * step_z), (((hD - hU)) * ((2.0f * step_x)))).Normalized();
                                    }
                                    Vector3 vp = new Vector3(vx, vy, vz);
                                    c_verts.Add(vp);
                                    c_normals.Add(nrm);
                                    c_uvs.Add(new Vector2(u_uv, v_uv));
                                    min_pt.X = minf(min_pt.X, vp.X);
                                    min_pt.Y = minf(min_pt.Y, vp.Y);
                                    min_pt.Z = minf(min_pt.Z, vp.Z);
                                    max_pt.X = maxf(max_pt.X, vp.X);
                                    max_pt.Y = maxf(max_pt.Y, vp.Y);
                                    max_pt.Z = maxf(max_pt.Z, vp.Z);
                                }
                            }
                            var cut_flags = new List<byte>();
                            ResizeList(cut_flags, (sub * sub));
                            if (cut_cave_portal)
                            {
                                for (int sz = 0; sz < sub; sz++)
                                {
                                    int sr0 = (base_v + (sz * s_row));
                                    int sr1 = (base_v + (((sz + 1)) * s_row));
                                    for (int sx = 0; sx < sub; sx++)
                                    {
                                        int si00 = (sr0 + sx);
                                        int si10 = (si00 + 1);
                                        int si01 = (sr1 + sx);
                                        int si11 = (si01 + 1);
                                        if (_is_quad_in_any_cutout(c_verts[si00], c_verts[si10], c_verts[si01], c_verts[si11]))
                                        {
                                            cut_flags[((sz * sub) + sx)] = (byte)(1);
                                        }
                                    }
                                }
                            }
                            for (int sz = 0; sz < sub; sz++)
                            {
                                int sr0 = (base_v + (sz * s_row));
                                int sr1 = (base_v + (((sz + 1)) * s_row));
                                for (int sx = 0; sx < sub; sx++)
                                {
                                    if ((cut_flags[((sz * sub) + sx)] != 0))
                                    {
                                        continue;
                                    }
                                    int si00 = (sr0 + sx);
                                    int si10 = (si00 + 1);
                                    int si01 = (sr1 + sx);
                                    int si11 = (si01 + 1);
                                    c_indices.Add(si00);
                                    c_indices.Add(si10);
                                    c_indices.Add(si01);
                                    c_indices.Add(si10);
                                    c_indices.Add(si11);
                                    c_indices.Add(si01);
                                }
                            }
                            continue;
                        }
                        int g00 = (r0 + ix);
                        int g10 = (g00 + 1);
                        int g01 = (r1 + ix);
                        int g11 = (g01 + 1);
                        if ((cut_cave_portal && _is_quad_in_any_cutout(verts[g00], verts[g10], verts[g01], verts[g11])))
                        {
                            continue;
                        }
                        int l00 = default;
                        if ((vmap_stamp[g00] == cur_stamp))
                        {
                            l00 = vmap_local[g00];
                        }
                        else
                        {
                            l00 = c_verts.Count;
                            Vector3 vp00 = verts[g00];
                            c_verts.Add(vp00);
                            c_normals.Add(normals[g00]);
                            c_uvs.Add(uvs[g00]);
                            vmap_stamp[g00] = cur_stamp;
                            vmap_local[g00] = l00;
                            min_pt.X = minf(min_pt.X, vp00.X);
                            min_pt.Y = minf(min_pt.Y, vp00.Y);
                            min_pt.Z = minf(min_pt.Z, vp00.Z);
                            max_pt.X = maxf(max_pt.X, vp00.X);
                            max_pt.Y = maxf(max_pt.Y, vp00.Y);
                            max_pt.Z = maxf(max_pt.Z, vp00.Z);
                        }
                        int l10 = default;
                        if ((vmap_stamp[g10] == cur_stamp))
                        {
                            l10 = vmap_local[g10];
                        }
                        else
                        {
                            l10 = c_verts.Count;
                            Vector3 vp10 = verts[g10];
                            c_verts.Add(vp10);
                            c_normals.Add(normals[g10]);
                            c_uvs.Add(uvs[g10]);
                            vmap_stamp[g10] = cur_stamp;
                            vmap_local[g10] = l10;
                            min_pt.X = minf(min_pt.X, vp10.X);
                            min_pt.Y = minf(min_pt.Y, vp10.Y);
                            min_pt.Z = minf(min_pt.Z, vp10.Z);
                            max_pt.X = maxf(max_pt.X, vp10.X);
                            max_pt.Y = maxf(max_pt.Y, vp10.Y);
                            max_pt.Z = maxf(max_pt.Z, vp10.Z);
                        }
                        int l01 = default;
                        if ((vmap_stamp[g01] == cur_stamp))
                        {
                            l01 = vmap_local[g01];
                        }
                        else
                        {
                            l01 = c_verts.Count;
                            Vector3 vp01 = verts[g01];
                            c_verts.Add(vp01);
                            c_normals.Add(normals[g01]);
                            c_uvs.Add(uvs[g01]);
                            vmap_stamp[g01] = cur_stamp;
                            vmap_local[g01] = l01;
                            min_pt.X = minf(min_pt.X, vp01.X);
                            min_pt.Y = minf(min_pt.Y, vp01.Y);
                            min_pt.Z = minf(min_pt.Z, vp01.Z);
                            max_pt.X = maxf(max_pt.X, vp01.X);
                            max_pt.Y = maxf(max_pt.Y, vp01.Y);
                            max_pt.Z = maxf(max_pt.Z, vp01.Z);
                        }
                        int l11 = default;
                        if ((vmap_stamp[g11] == cur_stamp))
                        {
                            l11 = vmap_local[g11];
                        }
                        else
                        {
                            l11 = c_verts.Count;
                            Vector3 vp11 = verts[g11];
                            c_verts.Add(vp11);
                            c_normals.Add(normals[g11]);
                            c_uvs.Add(uvs[g11]);
                            vmap_stamp[g11] = cur_stamp;
                            vmap_local[g11] = l11;
                            min_pt.X = minf(min_pt.X, vp11.X);
                            min_pt.Y = minf(min_pt.Y, vp11.Y);
                            min_pt.Z = minf(min_pt.Z, vp11.Z);
                            max_pt.X = maxf(max_pt.X, vp11.X);
                            max_pt.Y = maxf(max_pt.Y, vp11.Y);
                            max_pt.Z = maxf(max_pt.Z, vp11.Z);
                        }
                        c_indices.Add(l00);
                        c_indices.Add(l10);
                        c_indices.Add(l01);
                        c_indices.Add(l10);
                        c_indices.Add(l11);
                        c_indices.Add(l01);
                    }
                }
                if ((c_indices.Count == 0))
                {
                    continue;
                }
                GArray c_arrays = new GArray();
                c_arrays.Resize((int)(Mesh.ArrayType.Max));
                c_arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(c_verts.ToArray());
                c_arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(c_normals.ToArray());
                c_arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(c_uvs.ToArray());
                c_arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(c_indices.ToArray());
                ArrayMesh c_mesh = new ArrayMesh();
                c_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, c_arrays);
                Aabb chunk_aabb = c_mesh.GetAabb().Grow(0.5f);
                MeshInstance3D chunk_mi = new MeshInstance3D();
                chunk_mi.Name = FormatArgs("TerrainChunk_%d_%d", cx, cz);
                chunk_mi.Mesh = c_mesh;
                chunk_mi.MaterialOverride = mat_ov;
                chunk_mi.CastShadow = shadow_mode;
                chunk_mi.GIMode = gi;
                chunk_mi.CustomAabb = chunk_aabb;
                chunks_root.AddChild(chunk_mi);
                if ((cache_pack != null))
                {
                    cache_pack.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, c_arrays);
                    cache_coords.Add(new Vector2I(cx, cz));
                    cache_aabbs.Add(chunk_aabb);
                }
            }
        }
        terrain_node.Mesh = null;
        terrain_node.CustomAabb = new Aabb();
        CollisionShape3D col_shape_node = (terrain_node.GetNodeOrNull("StaticBody3D/CollisionShape3D") as CollisionShape3D);
        StaticBody3D static_body = (terrain_node.GetNodeOrNull("StaticBody3D") as StaticBody3D);
        if ((static_body != null))
        {
            static_body.CollisionLayer = (uint)(1);
            static_body.CollisionMask = (uint)(0);
        }
        if ((static_body != null))
        {
            static_body.CollisionLayer = (uint)(1);
            static_body.CollisionMask = (uint)(0);
            Node old_skirt_col = static_body.GetNodeOrNull("CutoutSkirtCollider");
            if ((old_skirt_col != null))
            {
                old_skirt_col.QueueFree();
            }
        }
        ConcavePolygonShape3D built_col = null;
        if ((!(Engine.IsEditorHint()) && (((col_shape_node != null) || (cache_pack != null)))))
        {
            built_col = _build_low_mem_collision_shape(verts.ToArray(), row_count, n);
        }
        if ((col_shape_node != null))
        {
            if (Engine.IsEditorHint())
            {
                if (((col_shape_node.Shape == null) || (col_shape_node.Shape is ConcavePolygonShape3D)))
                {
                    BoxShape3D ph = new BoxShape3D();
                    ph.Size = new Vector3(terrain_size, 1.0f, terrain_size);
                    col_shape_node.Shape = ph;
                }
                col_shape_node.Disabled = true;
            }
            else
            {
                col_shape_node.Disabled = false;
                col_shape_node.Shape = built_col;
            }
        }
        if ((((cache_pack != null) && !(string.IsNullOrEmpty(tcache_path))) && (cache_pack.GetSurfaceCount() > 0)))
        {
            string dir_abs = ProjectSettings.GlobalizePath(tcache_path.GetBaseDir());
            DirAccess.MakeDirRecursiveAbsolute(dir_abs);
            if (DirAccess.DirExistsAbsolute(dir_abs))
            {
                cache_pack.SetMeta("grid_n", n);
                cache_pack.SetMeta("heights", Variant.From(heights.ToArray()));
                cache_pack.SetMeta("chunk_coords", ToGArray(cache_coords));
                cache_pack.SetMeta("chunk_aabbs", ToGArray(cache_aabbs));
                cache_pack.SetMeta("col_shape", built_col);
                int save_flags = ((OS.GetName() == "Android") ? 0 : (int)(ResourceSaver.SaverFlags.Compress));
                ResourceSaver.Save(cache_pack, tcache_path, (ResourceSaver.SaverFlags)(save_flags));
            }
        }
    }

    public ConcavePolygonShape3D _build_low_mem_collision_shape(Vector3[] verts, int row_count, int n)
    {
        int stride = collision_stride;
        var faces = new List<Vector3>();
        float cull_floor = (seabed_depth - 15.0f);
        int sub = _get_cave_cell_subdiv(n);
        for (int iz = 0; iz < n; iz += stride)
        {
            for (int ix = 0; ix < n; ix += stride)
            {
                bool has_cave_subdiv = false;
                for (int ciz = iz; ciz < mini((iz + stride), n); ciz++)
                {
                    for (int cix = ix; cix < mini((ix + stride), n); cix++)
                    {
                        if (_is_cave_subdiv_cell(cix, ciz, n))
                        {
                            has_cave_subdiv = true;
                            break;
                        }
                    }
                    if (has_cave_subdiv)
                    {
                        break;
                    }
                }
                if (has_cave_subdiv)
                {
                    for (int ciz = iz; ciz < mini((iz + stride), n); ciz++)
                    {
                        float z0 = _cached_grid_coords[ciz];
                        float z1 = _cached_grid_coords[(ciz + 1)];
                        for (int cix = ix; cix < mini((ix + stride), n); cix++)
                        {
                            float x0 = _cached_grid_coords[cix];
                            float x1 = _cached_grid_coords[(cix + 1)];
                            if (_is_cave_subdiv_cell(cix, ciz, n))
                            {
                                for (int sz = 0; sz < sub; sz++)
                                {
                                    float sz0 = lerpf(z0, z1, ((float)(sz) / (float)(sub)));
                                    float sz1 = lerpf(z0, z1, ((float)((sz + 1)) / (float)(sub)));
                                    for (int sx = 0; sx < sub; sx++)
                                    {
                                        float sx0 = lerpf(x0, x1, ((float)(sx) / (float)(sub)));
                                        float sx1 = lerpf(x0, x1, ((float)((sx + 1)) / (float)(sub)));
                                        Vector3 sv00 = new Vector3(sx0, _sample_cave_subdiv_vertex_y(cix, ciz, sx, sz, sub, n, x0, x1, z0, z1), sz0);
                                        Vector3 sv10 = new Vector3(sx1, _sample_cave_subdiv_vertex_y(cix, ciz, (sx + 1), sz, sub, n, x0, x1, z0, z1), sz0);
                                        Vector3 sv01 = new Vector3(sx0, _sample_cave_subdiv_vertex_y(cix, ciz, sx, (sz + 1), sub, n, x0, x1, z0, z1), sz1);
                                        Vector3 sv11 = new Vector3(sx1, _sample_cave_subdiv_vertex_y(cix, ciz, (sx + 1), (sz + 1), sub, n, x0, x1, z0, z1), sz1);
                                        if (((n >= 96) && _is_quad_in_any_cutout(sv00, sv10, sv01, sv11)))
                                        {
                                            continue;
                                        }
                                        faces.Add(sv00);
                                        faces.Add(sv01);
                                        faces.Add(sv10);
                                        faces.Add(sv10);
                                        faces.Add(sv01);
                                        faces.Add(sv11);
                                    }
                                }
                            }
                            else
                            {
                                Vector3 cv00 = verts[((ciz * row_count) + cix)];
                                Vector3 cv10 = verts[(((ciz * row_count) + cix) + 1)];
                                Vector3 cv01 = verts[((((ciz + 1)) * row_count) + cix)];
                                Vector3 cv11 = verts[(((((ciz + 1)) * row_count) + cix) + 1)];
                                if (((n >= 96) && _is_quad_in_any_cutout(cv00, cv10, cv01, cv11)))
                                {
                                    continue;
                                }
                                faces.Add(cv00);
                                faces.Add(cv01);
                                faces.Add(cv10);
                                faces.Add(cv10);
                                faces.Add(cv01);
                                faces.Add(cv11);
                            }
                        }
                    }
                    continue;
                }
                int r0 = (iz * row_count);
                int r1 = (((iz + stride)) * row_count);
                Vector3 v00 = verts[(r0 + ix)];
                Vector3 v10 = verts[((r0 + ix) + stride)];
                Vector3 v01 = verts[(r1 + ix)];
                Vector3 v11 = verts[((r1 + ix) + stride)];
                if (((((v00.Y < cull_floor) && (v10.Y < cull_floor)) && (v01.Y < cull_floor)) && (v11.Y < cull_floor)))
                {
                    continue;
                }
                if (((n >= 96) && _is_quad_in_any_cutout(v00, v10, v01, v11)))
                {
                    continue;
                }
                faces.Add(v00);
                faces.Add(v01);
                faces.Add(v10);
                faces.Add(v10);
                faces.Add(v01);
                faces.Add(v11);
            }
        }
        ConcavePolygonShape3D shape = new ConcavePolygonShape3D();
        shape.BackfaceCollision = true;
        shape.SetFaces(faces.ToArray());
        return shape;
    }

    public float _find_shoreline_radius(float theta)
    {
        float ct = cos(theta);
        float st = sin(theta);
        float r_lo = (continent_radius - 850.0f);
        float r_hi = (continent_radius + 850.0f);
        for (int _iter = 0; _iter < 10; _iter++)
        {
            float r_mid = (0.5f * ((r_lo + r_hi)));
            float h = sample_height((ct * r_mid), (st * r_mid));
            if ((h > (sea_level + 0.15f)))
            {
                r_lo = r_mid;
            }
            else
            {
                r_hi = r_mid;
            }
        }
        return r_lo;
    }

    public void _build_water_mesh(MeshInstance3D water_node)
    {
        bool is_mob_rt = ((OS.GetName() == "Android"));
        int rings = (Engine.IsEditorHint() ? 16 : ((is_mob_rt ? 20 : maxi(water_rings, 32))));
        int segments = (Engine.IsEditorHint() ? 64 : ((is_mob_rt ? 96 : maxi(water_segments, 192))));
        float r_out = ocean_outer_radius;
        float r_in = maxf(1480.0f, (continent_radius - 1120.0f));
        float r_coast_end = maxf((r_in + 600.0f), (continent_radius + 650.0f));
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        int row_count = (segments + 1);
        ResizeList(verts, (((rings + 1)) * row_count));
        ResizeList(normals, (((rings + 1)) * row_count));
        ResizeList(uvs, (((rings + 1)) * row_count));
        ResizeList(indices, ((rings * segments) * 6));
        var cos_tab = new List<float>();
        var sin_tab = new List<float>();
        ResizeList(cos_tab, row_count);
        ResizeList(sin_tab, row_count);
        for (int iseg = 0; iseg < segments; iseg++)
        {
            float theta = ((((float)(iseg) / (float)(segments))) * TAU);
            cos_tab[iseg] = cos(theta);
            sin_tab[iseg] = sin(theta);
        }
        cos_tab[segments] = cos_tab[0];
        sin_tab[segments] = sin_tab[0];
        Vector3 up_norm = Vector3.Up;
        int idx = 0;
        for (int ir = 0; ir < (rings + 1); ir++)
        {
            float t = ((float)(ir) / (float)(rings));
            float r = default;
            if ((t <= 0.55f))
            {
                r = lerpf(r_in, r_coast_end, (t / 0.55f));
            }
            else
            {
                float u = (((t - 0.55f)) / 0.45f);
                r = lerpf(r_coast_end, r_out, (u * u));
            }
            for (int iseg = 0; iseg < row_count; iseg++)
            {
                float x = (cos_tab[iseg] * r);
                float z = (sin_tab[iseg] * r);
                verts[idx] = new Vector3(x, sea_level, z);
                normals[idx] = up_norm;
                uvs[idx] = new Vector2((x * 0.005f), (z * 0.005f));
                idx += 1;
            }
        }
        int coast_split_ring = clampi((int)(round(((float)(rings) * 0.55f))), 1, (rings - 1));
        var near_indices = new List<int>();
        var far_indices = new List<int>();
        ResizeList(near_indices, ((coast_split_ring * segments) * 6));
        ResizeList(far_indices, ((((rings - coast_split_ring)) * segments) * 6));
        int nii = 0;
        int fii = 0;
        for (int ir = 0; ir < rings; ir++)
        {
            int r0 = (ir * row_count);
            int r1 = (((ir + 1)) * row_count);
            bool is_far = (ir >= coast_split_ring);
            for (int iseg = 0; iseg < segments; iseg++)
            {
                int i00 = (r0 + iseg);
                int i10 = (i00 + 1);
                int i01 = (r1 + iseg);
                int i11 = (i01 + 1);
                if (is_far)
                {
                    far_indices[fii] = i00;
                    far_indices[(fii + 1)] = i01;
                    far_indices[(fii + 2)] = i10;
                    far_indices[(fii + 3)] = i10;
                    far_indices[(fii + 4)] = i01;
                    far_indices[(fii + 5)] = i11;
                    fii += 6;
                }
                else
                {
                    near_indices[nii] = i00;
                    near_indices[(nii + 1)] = i01;
                    near_indices[(nii + 2)] = i10;
                    near_indices[(nii + 3)] = i10;
                    near_indices[(nii + 4)] = i01;
                    near_indices[(nii + 5)] = i11;
                    nii += 6;
                }
            }
        }
        GArray near_arr = new GArray();
        near_arr.Resize((int)(Mesh.ArrayType.Max));
        near_arr[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        near_arr[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        near_arr[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        near_arr[(int)(Mesh.ArrayType.Index)] = Variant.From(near_indices.ToArray());
        ArrayMesh near_mesh = new ArrayMesh();
        near_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, near_arr);
        water_node.Mesh = near_mesh;
        water_node.Position = Vector3.Zero;
        water_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        water_node.CustomAabb = new Aabb(new Vector3(-r_coast_end, -30.0f, -r_coast_end), new Vector3((r_coast_end * 2.0f), 60.0f, (r_coast_end * 2.0f)));
        GArray far_arr = new GArray();
        far_arr.Resize((int)(Mesh.ArrayType.Max));
        far_arr[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        far_arr[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        far_arr[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        far_arr[(int)(Mesh.ArrayType.Index)] = Variant.From(far_indices.ToArray());
        ArrayMesh far_mesh = new ArrayMesh();
        far_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, far_arr);
        MeshInstance3D far_node = (GetNodeOrNull("WaterFar") as MeshInstance3D);
        if ((far_node == null))
        {
            far_node = new MeshInstance3D();
            far_node.Name = "WaterFar";
            AddChild(far_node);
        }
        far_node.Mesh = far_mesh;
        far_node.Position = Vector3.Zero;
        far_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        far_node.CustomAabb = new Aabb(new Vector3(-r_out, -30.0f, -r_out), new Vector3((r_out * 2.0f), 60.0f, (r_out * 2.0f)));
        Shader far_shader = (GD.Load("res://terrain/water_far.gdshader") as Shader);
        if ((far_shader != null))
        {
            ShaderMaterial far_mat = (far_node.MaterialOverride as ShaderMaterial);
            if (((far_mat == null) || (far_mat.Shader != far_shader)))
            {
                far_mat = new ShaderMaterial();
                far_mat.Shader = far_shader;
            }
            ShaderMaterial near_mat = (water_node.MaterialOverride as ShaderMaterial);
            if ((near_mat != null))
            {
                foreach (Variant pname in new GArray { new StringName("deep_color"), new StringName("wave_speed"), new StringName("roughness_val") })
                {
                    Variant pval = near_mat.GetShaderParameter(new StringName(VStr(pname)));
                    if ((pval.VariantType != Variant.Type.Nil))
                    {
                        far_mat.SetShaderParameter(new StringName(VStr(pname)), pval);
                    }
                }
            }
            far_node.MaterialOverride = far_mat;
        }
    }

    public ArrayMesh _make_grass_tuft_mesh()
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        int blade_count = 8;
        float base_half_w = grass_blade_base_half_w;
        GArray heights = new GArray { 0.92f, 0.68f, 0.96f, 0.74f, 0.88f, 0.64f, 0.94f, 0.78f };
        GArray leans = new GArray { 0.24f, 0.28f, 0.16f, 0.26f, 0.22f, 0.27f, 0.15f, 0.25f };
        GArray offsets = new GArray { new Vector3(0.00f, 0.0f, 0.04f), new Vector3(0.06f, 0.0f, -0.03f), new Vector3(-0.06f, 0.0f, -0.04f), new Vector3(0.03f, 0.0f, 0.06f), new Vector3(-0.04f, 0.0f, 0.03f), new Vector3(0.05f, 0.0f, 0.02f), new Vector3(-0.02f, 0.0f, -0.06f), new Vector3(0.02f, 0.0f, -0.05f) };
        GArray angles = new GArray { 0.08f, 0.85f, 1.64f, 2.42f, 3.21f, 3.99f, 4.78f, 5.56f };
        for (int b = 0; b < blade_count; b++)
        {
            Basis rot = new Basis(Vector3.Up, VFloat(angles[b]));
            Vector3 offset = VVec3(offsets[b]);
            float h = VFloat(heights[b]);
            float lean = VFloat(leans[b]);
            int base_vert = verts.Count;
            Vector3 up_norm = Vector3.Up;
            verts.Add((offset + (rot * new Vector3(-base_half_w, 0.0f, 0.0f))));
            verts.Add((offset + (rot * new Vector3(base_half_w, 0.0f, 0.0f))));
            verts.Add((offset + (rot * new Vector3(0.0f, h, lean))));
            normals.Add(up_norm);
            normals.Add(up_norm);
            normals.Add(up_norm);
            uvs.Add(new Vector2(0.0f, 0.0f));
            uvs.Add(new Vector2(1.0f, 0.0f));
            uvs.Add(new Vector2(0.5f, 1.0f));
            indices.Add((base_vert + 0));
            indices.Add((base_vert + 1));
            indices.Add((base_vert + 2));
        }
        GArray arrays = new GArray();
        arrays.Resize((int)(Mesh.ArrayType.Max));
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(indices.ToArray());
        ArrayMesh mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    public Vector4 _sample_valley_grass_surface(float x, float z)
    {
        return sample_surface_exact(x, z);
    }

    public float sample_grass_density(float x, float z)
    {
        if ((_noise == null))
        {
            _setup_noise();
        }
        float macro = ((_noise.GetNoise2D(((x * 0.022f) + 45.0f), ((z * 0.022f) - 60.0f)) * 0.5f) + 0.5f);
        float clump = ((_noise.GetNoise2D(((x * 0.065f) - 30.0f), ((z * 0.065f) + 80.0f)) * 0.5f) + 0.5f);
        float base_density = ((0.72f + (macro * 0.16f)) + (clump * 0.12f));
        float path_val = absf(_noise.GetNoise2D(((x * 0.014f) + 15.0f), ((z * 0.014f) - 25.0f)));
        float path_factor = smoothstep(0.015f, 0.070f, path_val);
        float glade_val = ((_noise.GetNoise2D(((x * 0.018f) - 85.0f), ((z * 0.018f) + 110.0f)) * 0.5f) + 0.5f);
        float glade_factor = smoothstep(0.16f, 0.36f, glade_val);
        return clampf(((base_density * path_factor) * glade_factor), 0.0f, 1.0f);
    }
    public Mesh _cached_grass_mesh = null;
    public Mesh _cached_wispy_grass_mesh = null;
    public static GDict _cached_grass_data = new GDict();
    public static int _cached_grass_count = -1;
    public static Vector2 _cached_grass_center = new Vector2(INF, INF);
    public Vector2 _grass_center = Vector2.Zero;
    public Node3D _player_ref = null;
    public ShaderMaterial _grass_mat = null;
    public Image _grass_map_image = null;
    public Texture2D _grass_map_tex = null;
    public List<byte> _grass_map_rgba = new List<byte>();
    public int _grass_map_w = 0;
    public int _grass_map_h = 0;

    public void _build_terrain_occluder()
    {
        OccluderInstance3D occ_inst = (GetNodeOrNull("TerrainOccluder") as OccluderInstance3D);
        if ((occ_inst == null))
        {
            occ_inst = new OccluderInstance3D();
            occ_inst.Name = "TerrainOccluder";
            AddChild(occ_inst);
        }
        const int OCC_N = 48;
        float half = (terrain_size * 0.5f);
        float step = (terrain_size / (float)(OCC_N));
        int row = (OCC_N + 1);
        var verts = new List<Vector3>();
        ResizeList(verts, (row * row));
        for (int iz = 0; iz < row; iz++)
        {
            float vz = (-half + ((float)(iz) * step));
            for (int ix = 0; ix < row; ix++)
            {
                float vx = (-half + ((float)(ix) * step));
                float hs = (step * 0.5f);
                float vy = (minf(minf(sample_height(vx, vz), sample_height((vx - hs), vz)), minf(sample_height((vx + hs), vz), minf(sample_height(vx, (vz - hs)), sample_height(vx, (vz + hs))))) - 8.0f);
                verts[((iz * row) + ix)] = new Vector3(vx, vy, vz);
            }
        }
        var indices = new List<int>();
        ResizeList(indices, ((OCC_N * OCC_N) * 6));
        int ii = 0;
        for (int iz = 0; iz < OCC_N; iz++)
        {
            float z0 = (-half + ((float)(iz) * step));
            float z1 = (z0 + step);
            for (int ix = 0; ix < OCC_N; ix++)
            {
                float x0 = (-half + ((float)(ix) * step));
                float x1 = (x0 + step);
                if ((enable_cave && ((((is_point_in_cave_cutout(x0, z0) || is_point_in_cave_cutout(x1, z0)) || is_point_in_cave_cutout(x0, z1)) || is_point_in_cave_cutout(x1, z1)))))
                {
                    continue;
                }
                int i00 = ((iz * row) + ix);
                int i10 = (i00 + 1);
                int i01 = (i00 + row);
                int i11 = (i01 + 1);
                indices[ii] = i00;
                indices[(ii + 1)] = i10;
                indices[(ii + 2)] = i01;
                indices[(ii + 3)] = i10;
                indices[(ii + 4)] = i11;
                indices[(ii + 5)] = i01;
                ii += 6;
            }
        }
        ResizeList(indices, ii);
        ArrayOccluder3D arr_occ = new ArrayOccluder3D();
        arr_occ.SetArrays(verts.ToArray(), indices.ToArray());
        occ_inst.Occluder = arr_occ;
    }
    public ImageTexture _trail_map_tex = null;
    public string _trail_map_sig = "";

    public static float _seg_dist_2d(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = (b - a);
        float h = clampf((((p - a)).Dot(ab) / maxf(ab.LengthSquared(), 1e-6f)), 0.0f, 1.0f);
        return p.DistanceTo((a + (ab * h)));
    }

    public void _sync_trail_map_to_material(ShaderMaterial tmat)
    {
        if ((tmat == null))
        {
            return;
        }
        Vector2 w_c = DVec2(_webwood_layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER);
        Vector2 w_s = DVec2(_webwood_layout, "trail_start", WorldLandmarks.SPIDER_TRAIL_START);
        Vector2 w_b = DVec2(_webwood_layout, "trail_bend", WorldLandmarks.SPIDER_TRAIL_BEND);
        int tres = ((OS.GetName() == "Android") ? 256 : 512);
        string sig = FormatArgs("tm_road_v3|%d|%d|%.1f,%.1f|%.1f,%.1f|%.1f,%.1f", tres, terrain_seed, w_c.X, w_c.Y, w_s.X, w_s.Y, w_b.X, w_b.Y);
        if (((_trail_map_tex == null) || (_trail_map_sig != sig)))
        {
            _trail_map_sig = sig;
            string tcache_path = "";
            var loaded_rg = new List<byte>();
            if (!(Engine.IsEditorHint()))
            {
                tcache_path = Format("user://cache/trail_map_%s.dat", sig.Md5Text().Left(12));
                if (FileAccess.FileExists(tcache_path))
                {
                    FileAccess f_in = FileAccess.Open(tcache_path, FileAccess.ModeFlags.Read);
                    if ((f_in != null))
                    {
                        Variant d = f_in.GetVar(false);
                        f_in.Close();
                        if ((((d.VariantType == Variant.Type.Dictionary) && (str(DGet(VDict(d), "sig", "")) == sig)) && (VInt(DGet(VDict(d), "res", 0)) == tres)))
                        {
                            Variant cached_rg = DGet(VDict(d), "rg", Array.Empty<byte>());
                            if (((cached_rg.VariantType == Variant.Type.PackedByteArray) && ((cached_rg.AsByteArray()).Length == ((tres * tres) * 2))))
                            {
                                loaded_rg = VByteList(cached_rg);
                            }
                        }
                    }
                }
            }
            if ((loaded_rg.Count == 0))
            {
                List<GArray> segs = new List<GArray>(WorldLandmarks.get_world_road_segments(w_c));
                foreach (Vector2 cand in WorldLandmarks.get_roadside_turnout_candidates())
                {
                    GDict fr = WorldLandmarks.get_closest_road_frame(cand, w_c);
                    Vector2 r_pt = VVec2(fr["point"]);
                    Vector2 r_tang = VVec2(fr["tangent"]);
                    Vector2 r_nrm = VVec2(fr["normal"]);
                    segs.Add(new GArray { ((r_pt + (r_nrm * 2.0f)) - (r_tang * 2.5f)), ((r_pt + (r_nrm * 5.2f)) - (r_tang * 0.8f)) });
                    segs.Add(new GArray { ((r_pt + (r_nrm * 5.2f)) - (r_tang * 0.8f)), ((r_pt + (r_nrm * 5.2f)) + (r_tang * 2.2f)) });
                    segs.Add(new GArray { ((r_pt + (r_nrm * 5.2f)) + (r_tang * 2.2f)), ((r_pt + (r_nrm * 2.0f)) + (r_tang * 4.2f)) });
                }
                FastNoiseLite n_macro = new FastNoiseLite();
                n_macro.Seed = (terrain_seed + 313);
                n_macro.Frequency = 0.025f;
                FastNoiseLite n_med = new FastNoiseLite();
                n_med.Seed = (terrain_seed + 617);
                n_med.Frequency = 0.25f;
                float bx = grass_map_bounds.Position.X;
                float bz = grass_map_bounds.Position.Y;
                float bw = grass_map_bounds.Size.X;
                float bh = grass_map_bounds.Size.Y;
                float inv_bw = (1.0f / maxf(bw, 1.0f));
                float inv_bh = (1.0f / maxf(bh, 1.0f));
                float step_wx = (bw / (float)((tres - 1)));
                float step_wz = (bh / (float)((tres - 1)));
                int total = (tres * tres);
                var d2_buf = new List<float>();
                ResizeList(d2_buf, total);
                FillList(d2_buf, 1e12f);
                foreach (GArray s in segs)
                {
                    Vector2 a = VVec2(s[0]);
                    Vector2 b = VVec2(s[1]);
                    Vector2 ab = (b - a);
                    float l2 = ab.LengthSquared();
                    float min_wx = (minf(a.X, b.X) - 9.0f);
                    float max_wx = (maxf(a.X, b.X) + 9.0f);
                    float min_wz = (minf(a.Y, b.Y) - 9.0f);
                    float max_wz = (maxf(a.Y, b.Y) + 9.0f);
                    int px0 = clampi((int)(floor((((((min_wx - bx)) * inv_bw)) * (float)((tres - 1))))), 0, (tres - 1));
                    int px1 = clampi((int)(ceil((((((max_wx - bx)) * inv_bw)) * (float)((tres - 1))))), 0, (tres - 1));
                    int py0 = clampi((int)(floor((((((min_wz - bz)) * inv_bh)) * (float)((tres - 1))))), 0, (tres - 1));
                    int py1 = clampi((int)(ceil((((((max_wz - bz)) * inv_bh)) * (float)((tres - 1))))), 0, (tres - 1));
                    float inv_l2 = (1.0f / maxf(l2, 1e-6f));
                    for (int py = py0; py < (py1 + 1); py++)
                    {
                        float wz = (bz + ((float)(py) * step_wz));
                        int row_off = (py * tres);
                        for (int px = px0; px < (px1 + 1); px++)
                        {
                            float wx = (bx + ((float)(px) * step_wx));
                            Vector2 p = new Vector2(wx, wz);
                            float d2 = default;
                            if ((l2 <= 1e-6f))
                            {
                                d2 = p.DistanceSquaredTo(a);
                            }
                            else
                            {
                                float t = clampf((((p - a)).Dot(ab) * inv_l2), 0.0f, 1.0f);
                                d2 = p.DistanceSquaredTo((a + (ab * t)));
                            }
                            int idx = (row_off + px);
                            if ((d2 < d2_buf[idx]))
                            {
                                d2_buf[idx] = d2;
                            }
                        }
                    }
                }
                ResizeList(loaded_rg, (total * 2));
                for (int py = 0; py < tres; py++)
                {
                    float wz = (bz + ((float)(py) * step_wz));
                    int row_off = (py * tres);
                    for (int px = 0; px < tres; px++)
                    {
                        int idx = (row_off + px);
                        int o = (idx * 2);
                        float d2 = d2_buf[idx];
                        if ((d2 < 72.25f))
                        {
                            float wx = (bx + ((float)(px) * step_wx));
                            float d_path = sqrt(d2);
                            float wobble = ((n_macro.GetNoise2D(wx, wz) * 4.0f) + (n_med.GetNoise2D(wx, wz) * 1.6f));
                            float pd = (d_path + (wobble * 0.14f));
                            float tmask = (1.0f - smoothstep(2.2f, 4.4f, pd));
                            float rcore = (1.0f - smoothstep(0.6f, 2.2f, pd));
                            loaded_rg[o] = (byte)((int)(round((clampf(tmask, 0.0f, 1.0f) * 255.0f))));
                            loaded_rg[(o + 1)] = (byte)((int)(round((clampf(rcore, 0.0f, 1.0f) * 255.0f))));
                        }
                        else
                        {
                            loaded_rg[o] = (byte)(0);
                            loaded_rg[(o + 1)] = (byte)(0);
                        }
                    }
                }
                if ((!(Engine.IsEditorHint()) && !(string.IsNullOrEmpty(tcache_path))))
                {
                    string dir_abs = ProjectSettings.GlobalizePath(tcache_path.GetBaseDir());
                    DirAccess.MakeDirRecursiveAbsolute(dir_abs);
                    if (DirAccess.DirExistsAbsolute(dir_abs))
                    {
                        FileAccess f_out = FileAccess.Open(tcache_path, FileAccess.ModeFlags.Write);
                        if ((f_out != null))
                        {
                            f_out.StoreVar(new GDict { { "sig", sig }, { "res", tres }, { "rg", Variant.From(loaded_rg.ToArray()) } }, false);
                            f_out.Close();
                        }
                    }
                }
            }
            Image img = Image.CreateFromData(tres, tres, false, Image.Format.Rg8, loaded_rg.ToArray());
            _trail_map_tex = ImageTexture.CreateFromImage(img);
        }
        tmat.SetShaderParameter(new StringName("u_trail_map"), _trail_map_tex);
        tmat.SetShaderParameter(new StringName("u_trail_map_bounds"), new Vector4(grass_map_bounds.Position.X, grass_map_bounds.Position.Y, grass_map_bounds.Size.X, grass_map_bounds.Size.Y));
        tmat.SetShaderParameter(new StringName("u_has_trail_map"), 1.0f);
    }

    public bool _is_grass_static_excluded(float x, float z)
    {
        if ((enable_cave && ((CaveSystem.is_in_portal_scatter_exclusion(x, z, true) || is_point_in_cave_cutout(x, z)))))
        {
            return true;
        }
        if (VillageBuilder.is_in_village_exclusion(x, z, true))
        {
            return true;
        }
        if (WorldLandmarks.is_in_landmark_exclusion(x, z, true))
        {
            return true;
        }
        return false;
    }

    public void _ensure_grass_map()
    {
        if (((_grass_map_tex != null) && !((_grass_map_rgba.Count == 0))))
        {
            return;
        }
        if ((grass_map_override != null))
        {
            _grass_map_tex = grass_map_override;
            Image img = grass_map_override.GetImage();
            if ((img != null))
            {
                _grass_map_image = (img.Duplicate() as Image);
                _grass_map_image.Convert(Image.Format.Rgba8);
                _grass_map_w = _grass_map_image.GetWidth();
                _grass_map_h = _grass_map_image.GetHeight();
                _grass_map_rgba = new List<byte>(_grass_map_image.GetData());
                return;
            }
        }
        int res = ((OS.GetName() == "Android") ? 256 : 512);
        string lm_md5 = FileAccess.GetMd5("res://scripts/WorldLandmarks.cs").Left(8);
        string vb_md5 = FileAccess.GetMd5("res://terrain/VillageBuilder.cs").Left(8);
        string gm_sig = FormatArgs("gm_v1|%d|%d|%s|%s|%s|%s|%s", res, terrain_seed, str(grass_map_bounds), str(enable_cave), str(_webwood_layout), lm_md5, vb_md5);
        string gm_cache_path = "";
        if (!(Engine.IsEditorHint()))
        {
            gm_cache_path = Format("user://cache/grass_map_%s.dat", gm_sig.Md5Text().Left(12));
            if (FileAccess.FileExists(gm_cache_path))
            {
                FileAccess f_in = FileAccess.Open(gm_cache_path, FileAccess.ModeFlags.Read);
                if ((f_in != null))
                {
                    Variant d = f_in.GetVar(false);
                    f_in.Close();
                    if ((((d.VariantType == Variant.Type.Dictionary) && (str(DGet(VDict(d), "sig", "")) == gm_sig)) && (VInt(DGet(VDict(d), "res", 0)) == res)))
                    {
                        Variant cached_rgba = DGet(VDict(d), "rgba", Array.Empty<byte>());
                        if (((cached_rgba.VariantType == Variant.Type.PackedByteArray) && ((cached_rgba.AsByteArray()).Length == ((res * res) * 4))))
                        {
                            _grass_map_w = res;
                            _grass_map_h = res;
                            _grass_map_rgba = VByteList(cached_rgba);
                            _grass_map_image = Image.CreateFromData(res, res, false, Image.Format.Rgba8, _grass_map_rgba.ToArray());
                            _grass_map_tex = ImageTexture.CreateFromImage(_grass_map_image);
                            return;
                        }
                    }
                }
            }
        }
        FastNoiseLite n_d = new FastNoiseLite();
        n_d.Seed = (terrain_seed + 401);
        n_d.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        n_d.FractalOctaves = 3;
        n_d.Frequency = 0.15f;
        FastNoiseLite n_h = new FastNoiseLite();
        n_h.Seed = (terrain_seed + 709);
        n_h.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        n_h.FractalOctaves = 3;
        n_h.Frequency = 0.11f;
        FastNoiseLite n_hd = new FastNoiseLite();
        n_hd.Seed = (terrain_seed + 911);
        n_hd.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        n_hd.FractalOctaves = 2;
        n_hd.Frequency = 0.26f;
        Image img_d = n_d.GetImage(res, res, false, false, false);
        Image img_h = n_h.GetImage(res, res, false, false, false);
        Image img_hd = n_hd.GetImage(res, res, false, false, false);
        img_d.Convert(Image.Format.L8);
        img_h.Convert(Image.Format.L8);
        img_hd.Convert(Image.Format.L8);
        Byte[] db = img_d.GetData();
        Byte[] hb = img_h.GetData();
        Byte[] hdb = img_hd.GetData();
        int total = (res * res);
        var rgba = new List<byte>();
        ResizeList(rgba, (total * 4));
        for (int i = 0; i < total; i++)
        {
            float d_raw = ((float)(db[i]) / 255.0f);
            float h_raw = (((float)(hb[i]) / 255.0f) + (((((float)(hdb[i]) / 255.0f) - 0.5f)) * 0.34f));
            float dens = clampf((0.45f + (smoothstep(0.20f, 0.78f, d_raw) * 0.55f)), 0.0f, 1.0f);
            float h_val = clampf(smoothstep(0.24f, 0.76f, clampf(h_raw, 0.0f, 1.0f)), 0.0f, 1.0f);
            float t_val = clampf(((h_val * 0.74f) + (dens * 0.26f)), 0.0f, 1.0f);
            int o = (i * 4);
            rgba[o] = (byte)((int)(round((dens * 255.0f))));
            rgba[(o + 1)] = (byte)((int)(round((h_val * 255.0f))));
            rgba[(o + 2)] = (byte)((int)(round((t_val * 255.0f))));
            rgba[(o + 3)] = (byte)(255);
        }
        float bx = grass_map_bounds.Position.X;
        float bz = grass_map_bounds.Position.Y;
        float bw = grass_map_bounds.Size.X;
        float bh = grass_map_bounds.Size.Y;
        float inv_res = (1.0f / (float)((res - 1)));
        var ex_grid = new List<byte>();
        ResizeList(ex_grid, total);
        for (int py = 0; py < res; py++)
        {
            float wz = (bz + (((float)(py) * inv_res) * bh));
            int row_off = (py * res);
            for (int px = 0; px < res; px++)
            {
                float wx = (bx + (((float)(px) * inv_res) * bw));
                ex_grid[(row_off + px)] = (_is_grass_static_excluded(wx, wz) ? (byte)(1) : (byte)(0));
            }
        }
        int step_px = maxi(1, (int)(round(((10.0f * (float)((res - 1))) / maxf(bw, 1.0f)))));
        int step_py = maxi(1, (int)(round(((10.0f * (float)((res - 1))) / maxf(bh, 1.0f)))));
        for (int py = 0; py < res; py++)
        {
            int row_off = (py * res);
            int u_row = (maxi(0, (py - step_py)) * res);
            int d_row = (mini((res - 1), (py + step_py)) * res);
            for (int px = 0; px < res; px++)
            {
                int idx = (row_off + px);
                bool c_ex = (ex_grid[idx] != 0);
                int pr = mini((res - 1), (px + step_px));
                int pl = maxi(0, (px - step_px));
                bool e_r = (ex_grid[(row_off + pr)] != 0);
                bool e_l = (ex_grid[(row_off + pl)] != 0);
                bool e_d = (ex_grid[(d_row + px)] != 0);
                bool e_u = (ex_grid[(u_row + px)] != 0);
                bool n_ex = (((e_r || e_l) || e_d) || e_u);
                bool n_cl = ((((!(e_r)) || (!(e_l))) || (!(e_d))) || (!(e_u)));
                int alpha_v = 128;
                if ((c_ex && !(n_cl)))
                {
                    alpha_v = 0;
                }
                else if ((!(c_ex) && !(n_ex)))
                {
                    alpha_v = 255;
                }
                rgba[((idx * 4) + 3)] = (byte)(alpha_v);
            }
        }
        _grass_map_w = res;
        _grass_map_h = res;
        _grass_map_rgba = rgba;
        _grass_map_image = Image.CreateFromData(res, res, false, Image.Format.Rgba8, rgba.ToArray());
        _grass_map_tex = ImageTexture.CreateFromImage(_grass_map_image);
        if ((!(Engine.IsEditorHint()) && !(string.IsNullOrEmpty(gm_cache_path))))
        {
            string dir_abs = ProjectSettings.GlobalizePath(gm_cache_path.GetBaseDir());
            DirAccess.MakeDirRecursiveAbsolute(dir_abs);
            if (DirAccess.DirExistsAbsolute(dir_abs))
            {
                FileAccess f_out = FileAccess.Open(gm_cache_path, FileAccess.ModeFlags.Write);
                if ((f_out != null))
                {
                    f_out.StoreVar(new GDict { { "sig", gm_sig }, { "res", res }, { "rgba", Variant.From(rgba.ToArray()) } }, false);
                    f_out.Close();
                }
            }
        }
    }

    public Texture2D get_grass_map_texture()
    {
        _ensure_grass_map();
        return _grass_map_tex;
    }

    public Vector3 sample_grass_map(float x, float z)
    {
        _ensure_grass_map();
        if ((((_grass_map_rgba.Count == 0) || (_grass_map_w <= 1)) || (_grass_map_h <= 1)))
        {
            return new Vector3(1.0f, 1.0f, 0.35f);
        }
        float u = clampf((((x - grass_map_bounds.Position.X)) / maxf(1.0f, grass_map_bounds.Size.X)), 0.0f, 1.0f);
        float v = clampf((((z - grass_map_bounds.Position.Y)) / maxf(1.0f, grass_map_bounds.Size.Y)), 0.0f, 1.0f);
        float fx = (u * (float)((_grass_map_w - 1)));
        float fy = (v * (float)((_grass_map_h - 1)));
        int x0 = (int)(floor(fx));
        int y0 = (int)(floor(fy));
        int x1 = mini((x0 + 1), (_grass_map_w - 1));
        int y1 = mini((y0 + 1), (_grass_map_h - 1));
        float tx = (fx - (float)(x0));
        float ty = (fy - (float)(y0));
        int i00 = ((((y0 * _grass_map_w) + x0)) * 4);
        int i10 = ((((y0 * _grass_map_w) + x1)) * 4);
        int i01 = ((((y1 * _grass_map_w) + x0)) * 4);
        int i11 = ((((y1 * _grass_map_w) + x1)) * 4);
        float inv255 = (1.0f / 255.0f);
        float r0 = lerpf((float)(_grass_map_rgba[i00]), (float)(_grass_map_rgba[i10]), tx);
        float r1 = lerpf((float)(_grass_map_rgba[i01]), (float)(_grass_map_rgba[i11]), tx);
        float dens = (lerpf(r0, r1, ty) * inv255);
        float g0 = lerpf((float)(_grass_map_rgba[(i00 + 1)]), (float)(_grass_map_rgba[(i10 + 1)]), tx);
        float g1 = lerpf((float)(_grass_map_rgba[(i01 + 1)]), (float)(_grass_map_rgba[(i11 + 1)]), tx);
        float h_norm = (lerpf(g0, g1, ty) * inv255);
        float b0 = lerpf((float)(_grass_map_rgba[(i00 + 2)]), (float)(_grass_map_rgba[(i10 + 2)]), tx);
        float b1 = lerpf((float)(_grass_map_rgba[(i01 + 2)]), (float)(_grass_map_rgba[(i11 + 2)]), tx);
        float type_bias = (lerpf(b0, b1, ty) * inv255);
        return new Vector3(dens, lerpf(grass_height_map_min, grass_height_map_max, h_norm), type_bias);
    }

    public void paint_grass_map(Vector2 world_xz, float radius, float density, float height_norm, float type_bias, float opacity = 1.0f)
    {
        _ensure_grass_map();
        if ((((_grass_map_image == null) || (_grass_map_w <= 1)) || (_grass_map_h <= 1)))
        {
            return;
        }
        Vector2 uv = new Vector2((((world_xz.X - grass_map_bounds.Position.X)) / maxf(1.0f, grass_map_bounds.Size.X)), (((world_xz.Y - grass_map_bounds.Position.Y)) / maxf(1.0f, grass_map_bounds.Size.Y)));
        int rx = (int)(ceil((((radius / maxf(1.0f, grass_map_bounds.Size.X))) * (float)(_grass_map_w))));
        int ry = (int)(ceil((((radius / maxf(1.0f, grass_map_bounds.Size.Y))) * (float)(_grass_map_h))));
        int cx = (int)(round((uv.X * (float)((_grass_map_w - 1)))));
        int cy = (int)(round((uv.Y * (float)((_grass_map_h - 1)))));
        float rad_sq = (radius * radius);
        float dens_c = clampf(density, 0.0f, 1.0f);
        float h_c = clampf(height_norm, 0.0f, 1.0f);
        float t_c = clampf(type_bias, 0.0f, 1.0f);
        float op = clampf(opacity, 0.0f, 1.0f);
        for (int py = maxi(0, (cy - ry)); py < mini(_grass_map_h, ((cy + ry) + 1)); py++)
        {
            float wz = (grass_map_bounds.Position.Y + ((((float)(py) / (float)((_grass_map_h - 1)))) * grass_map_bounds.Size.Y));
            for (int px = maxi(0, (cx - rx)); px < mini(_grass_map_w, ((cx + rx) + 1)); px++)
            {
                float wx = (grass_map_bounds.Position.X + ((((float)(px) / (float)((_grass_map_w - 1)))) * grass_map_bounds.Size.X));
                float d_sq = new Vector2((wx - world_xz.X), (wz - world_xz.Y)).LengthSquared();
                if ((d_sq > rad_sq))
                {
                    continue;
                }
                float falloff = (((1.0f - smoothstep(0.35f, 1.0f, (sqrt(d_sq) / maxf(0.01f, radius))))) * op);
                int o = ((((py * _grass_map_w) + px)) * 4);
                float cr = ((float)(_grass_map_rgba[o]) / 255.0f);
                float cg = ((float)(_grass_map_rgba[(o + 1)]) / 255.0f);
                float cb = ((float)(_grass_map_rgba[(o + 2)]) / 255.0f);
                _grass_map_rgba[o] = (byte)((int)(round((lerpf(cr, dens_c, falloff) * 255.0f))));
                _grass_map_rgba[(o + 1)] = (byte)((int)(round((lerpf(cg, h_c, falloff) * 255.0f))));
                _grass_map_rgba[(o + 2)] = (byte)((int)(round((lerpf(cb, t_c, falloff) * 255.0f))));
            }
        }
        _grass_map_image = Image.CreateFromData(_grass_map_w, _grass_map_h, false, Image.Format.Rgba8, _grass_map_rgba.ToArray());
        if ((_grass_map_tex is ImageTexture))
        {
            ((((ImageTexture)_grass_map_tex) as ImageTexture)).Update(_grass_map_image);
        }
        else
        {
            _grass_map_tex = ImageTexture.CreateFromImage(_grass_map_image);
        }
        _sync_grass_map_to_materials();
    }

    public void _sync_grass_map_to_materials()
    {
        _ensure_grass_map();
        Vector4 bounds_v = new Vector4(grass_map_bounds.Position.X, grass_map_bounds.Position.Y, grass_map_bounds.Size.X, grass_map_bounds.Size.Y);
        foreach (Variant _it1 in new GArray { _grass_mat, _grass_far_mat, _grass_wispy_mat, _grass_wispy_far_mat })
        {
            ShaderMaterial gm = VObj<ShaderMaterial>(_it1);
            if ((gm != null))
            {
                gm.SetShaderParameter(new StringName("grass_map"), _grass_map_tex);
                gm.SetShaderParameter(new StringName("grass_map_bounds"), bounds_v);
            }
        }
    }

    public Mesh _get_grass_mesh()
    {
        if ((_cached_grass_mesh == null))
        {
            PackedScene sc = GD.Load<PackedScene>("res://assets/nature/Grass_Common_Tall.gltf");
            if ((sc == null))
            {
                sc = GD.Load<PackedScene>("res://assets/nature/Grass_Common_Short.gltf");
            }
            if ((sc != null))
            {
                Node inst = sc.Instantiate();
                foreach (Node c in inst.GetChildren())
                {
                    if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                    {
                        _cached_grass_mesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                        break;
                    }
                }
                inst.Free();
            }
        }
        if ((_cached_grass_mesh != null))
        {
            return _cached_grass_mesh;
        }
        return _make_grass_tuft_mesh();
    }

    public Mesh _get_wispy_grass_mesh()
    {
        if ((_cached_wispy_grass_mesh == null))
        {
            PackedScene sc = GD.Load<PackedScene>("res://assets/nature/Grass_Wispy_Tall.gltf");
            if ((sc == null))
            {
                sc = GD.Load<PackedScene>("res://assets/nature/Grass_Wispy_Short.gltf");
            }
            if ((sc != null))
            {
                Node inst = sc.Instantiate();
                foreach (Node c in inst.GetChildren())
                {
                    if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                    {
                        _cached_wispy_grass_mesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                        break;
                    }
                }
                inst.Free();
            }
        }
        if ((_cached_wispy_grass_mesh != null))
        {
            return _cached_wispy_grass_mesh;
        }
        return _get_grass_mesh();
    }
    public const string GRASS_CACHE_PREFIX = "user://cache/grass_";

    public string _grass_cache_path(int target_total, string cache_sig)
    {
        return FormatArgs("%s%d_%s.dat", GRASS_CACHE_PREFIX, target_total, cache_sig.Md5Text().Left(12));
    }
    public static GDict _cached_regional_grass_data = new GDict();
    public static string _cached_regional_grass_sig = "";
    public float _active_grass_vis_end = -1.0f;

    public float _get_effective_grass_vis_end()
    {
        return ((_active_grass_vis_end > 0.0f) ? _active_grass_vis_end : grass_visibility_end);
    }

    public float _compute_dynamic_grass_radius(int raw_cap)
    {
        float spawn_r = grass_spawn_radius;
        if (Engine.IsEditorHint())
        {
            spawn_r = minf(spawn_r, 18.0f);
        }
        return minf(spawn_r, (sqrt((((maxf((float)(raw_cap), 400.0f) * grass_spacing) * grass_spacing) / PI)) * 1.18f));
    }

    public string _build_regional_grass_cache_sig()
    {
        RegionalScatterProfile rs = ((regional_scatter != null) ? regional_scatter : new RegionalScatterProfile());
        string lm_md5 = FileAccess.GetMd5("res://scripts/WorldLandmarks.cs").Left(8);
        string vb_md5 = FileAccess.GetMd5("res://terrain/VillageBuilder.cs").Left(8);
        return FormatArgs("reg_v6|%s|%s|%d|%.1f|%d|%.1f|%s|%.3f|%.3f|%.3f|%.3f|%.3f|%.3f|%s|%.1f,%d,%.1f,%d,%.1f,%d,%.1f,%d", lm_md5, vb_md5, terrain_seed, terrain_size, terrain_subdivisions, continent_radius, str(enable_cave), grass_spacing, grass_clearing_threshold, min_grass_normal_y, grass_slope_gravity_blend, grass_height_map_min, grass_height_map_max, str(_webwood_layout), rs.wolf_grass_radius, rs.wolf_grass_count, rs.rat_grass_radius, rs.rat_grass_count, rs.skel_grass_radius, rs.skel_grass_count, rs.village_grass_radius, rs.village_grass_count);
    }

    public string _build_grass_cache_sig(Vector2 center, int target_total)
    {
        RegionalScatterProfile rs = ((regional_scatter != null) ? regional_scatter : new RegionalScatterProfile());
        string lm_md5 = FileAccess.GetMd5("res://scripts/WorldLandmarks.cs").Left(8);
        string vb_md5 = FileAccess.GetMd5("res://terrain/VillageBuilder.cs").Left(8);
        return FormatArgs("v3_road_clear|%s|%s|%d|%.1f|%d|%.1f|%s|%.1f,%.1f|%d|%.1f|%.3f|%.3f|%.3f|%.3f|%.3f|%.3f|%s|%.1f,%d,%.1f,%d,%.1f,%d,%.1f,%d", lm_md5, vb_md5, terrain_seed, terrain_size, terrain_subdivisions, continent_radius, str(enable_cave), center.X, center.Y, target_total, grass_spawn_radius, grass_spacing, grass_clearing_threshold, min_grass_normal_y, grass_slope_gravity_blend, grass_height_map_min, grass_height_map_max, str(_webwood_layout), rs.wolf_grass_radius, rs.wolf_grass_count, rs.rat_grass_radius, rs.rat_grass_count, rs.skel_grass_radius, rs.skel_grass_count, rs.village_grass_radius, rs.village_grass_count);
    }

    public GArray _get_regional_pass_defs()
    {
        GArray pass_defs = new GArray();
        if (Engine.IsEditorHint())
        {
            return pass_defs;
        }
        if (enable_cave)
        {
            Vector2 mouth_c = new Vector2(CaveLayout.ORIGIN.X, CaveLayout.ORIGIN.Z);
            Vector3 sky_w = CaveLayout.to_world(VVec3(CaveLayout.SKYLIGHT["c"]));
            Vector2 sky_c = new Vector2(sky_w.X, sky_w.Z);
            pass_defs.Add(new GArray { mouth_c, 72.0f, 8000, -1.0f });
            pass_defs.Add(new GArray { sky_c, 64.0f, 5600, -1.0f });
        }
        pass_defs.Add(new GArray { new Vector2(0.0f, 10.0f), 58.0f, 5800, -1.0f });
        Vector2 web_c = DVec2(_webwood_layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER);
        float web_gr_r = (float)(DFloat(_webwood_layout, "grass_radius", 145.0f));
        int web_gr_n = (int)(DInt(_webwood_layout, "grass_count", 14500));
        pass_defs.Add(new GArray { web_c, web_gr_r, web_gr_n, -1.0f });
        RegionalScatterProfile rs = ((regional_scatter != null) ? regional_scatter : new RegionalScatterProfile());
        pass_defs.Add(new GArray { WorldLandmarks.WOLF_CRAG_CENTER, rs.wolf_grass_radius, rs.wolf_grass_count, -1.0f });
        pass_defs.Add(new GArray { new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f)), rs.rat_grass_radius, rs.rat_grass_count, -1.0f });
        pass_defs.Add(new GArray { WorldLandmarks.SKEL_CAVE_MOUTH, rs.skel_grass_radius, rs.skel_grass_count, -1.0f });
        pass_defs.Add(new GArray { new Vector2(590.0f, 2200.0f), (rs.village_grass_radius * 1.35f), rs.village_grass_count, -1.0f });
        pass_defs.Add(new GArray { (WorldLandmarks.ALPINE_HOTSPRING_CENTER + new Vector2(-8.0f, 6.0f)), 46.0f, 6200, -1.0f });
        pass_defs.Add(new GArray { (WorldLandmarks.ALPINE_HOTSPRING_CENTER + new Vector2(20.0f, 14.0f)), 34.0f, 3200, -1.0f });
        pass_defs.Add(new GArray { (WorldLandmarks.MESA_OASIS_CENTER + new Vector2(-5.0f, 2.0f)), 20.0f, 1400, -1.0f });
        pass_defs.Add(new GArray { (WorldLandmarks.MESA_OASIS_CENTER + new Vector2(6.0f, -5.0f)), 19.0f, 1200, -1.0f });
        foreach (Vector2 r_spot in WorldLandmarks.roadside_poi_spots)
        {
            pass_defs.Add(new GArray { r_spot, 18.0f, 750, -1.0f });
        }
        if ((OS.GetName() == "Android"))
        {
            foreach (Variant p in pass_defs)
            {
                VArr(p)[2] = maxi(150, (int)(round((VFloat(VArr(p)[2]) * 0.28f))));
            }
        }
        return pass_defs;
    }

    public GDict _build_grass_pass_transforms(GArray pass_defs, int seed_offset, Vector2 skip_center = default, float skip_radius = -1.0f)
    {
        return BuildGrassPass(pass_defs, seed_offset, skip_center, skip_radius, null).GetAwaiter().GetResult();
    }

    private async Task<GDict> BuildGrassPass(GArray pass_defs, int seed_offset, Vector2 skip_center, float skip_radius, DesktopWorldBoot boot)
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)((terrain_seed + seed_offset));
        List<Transform3D> common_xforms = new List<Transform3D>();
        List<Transform3D> wispy_xforms = new List<Transform3D>();
        float spacing = grass_spacing;
        for (int pass_i = 0; pass_i < pass_defs.Count; pass_i++)
        {
            Vector2 pc = VVec2(VArr(pass_defs[pass_i])[0]);
            int raw_cap = VInt(VArr(pass_defs[pass_i])[2]);
            float pass_r = VFloat(VArr(pass_defs[pass_i])[1]);
            if (((raw_cap <= 0) || (pass_r <= 0.0f)))
            {
                continue;
            }
            int max_rings = (int)(ceil((pass_r / spacing)));
            int pass_cap = ((common_xforms.Count + wispy_xforms.Count) + raw_cap);
            for (int ring = 0; ring < (max_rings + 1); ring++)
            {
                if ((((common_xforms.Count + wispy_xforms.Count)) >= pass_cap))
                {
                    break;
                }
                float r_dist = ((float)(ring) * spacing);
                float outer_keep = 1.0f;
                float feather_start = (pass_r * 0.62f);
                if ((r_dist > feather_start))
                {
                    outer_keep = clampf((1.0f - smoothstep(feather_start, pass_r, r_dist)), 0.0f, 1.0f);
                }
                int count = ((ring == 0) ? 1 : (int)(round((TAU * (float)(ring)))));
                float angle_step = (TAU / (float)(count));
                float ring_phase = (rng.Randf() * TAU);
                for (int i = 0; i < count; i++)
                {
                    if (boot != null && (i & 63) == 0 && boot.ShouldYield) await boot.DrawAndYield();
                    if ((((common_xforms.Count + wispy_xforms.Count)) >= pass_cap))
                    {
                        break;
                    }
                    if (((outer_keep < 0.999f) && (rng.Randf() > outer_keep)))
                    {
                        continue;
                    }
                    float angle = (((float)(i) * angle_step) + ring_phase);
                    float r_jitter = (r_dist + rng.RandfRange((-0.25f * spacing), (0.25f * spacing)));
                    float a_jitter = (angle + (rng.RandfRange(-0.15f, 0.15f) * angle_step));
                    float x = ((r_jitter * cos(a_jitter)) + pc.X);
                    float z = ((r_jitter * sin(a_jitter)) + pc.Y);
                    if (((skip_radius > 0.0f) && (new Vector2(x, z).DistanceTo(skip_center) <= skip_radius)))
                    {
                        continue;
                    }
                    if (((!((_grass_map_rgba.Count == 0)) && (_grass_map_w > 1)) && (_grass_map_h > 1)))
                    {
                        float gu = clampf((((x - grass_map_bounds.Position.X)) / maxf(1.0f, grass_map_bounds.Size.X)), 0.0f, 1.0f);
                        float gv = clampf((((z - grass_map_bounds.Position.Y)) / maxf(1.0f, grass_map_bounds.Size.Y)), 0.0f, 1.0f);
                        int gpx = clampi((int)(round((gu * (float)((_grass_map_w - 1))))), 0, (_grass_map_w - 1));
                        int gpy = clampi((int)(round((gv * (float)((_grass_map_h - 1))))), 0, (_grass_map_h - 1));
                        byte excl_a = _grass_map_rgba[(((((gpy * _grass_map_w) + gpx)) * 4) + 3)];
                        if ((excl_a == 0))
                        {
                            continue;
                        }
                        if (((excl_a < 255) && _is_grass_static_excluded(x, z)))
                        {
                            continue;
                        }
                    }
                    else if (_is_grass_static_excluded(x, z))
                    {
                        continue;
                    }
                    Vector3 gm = sample_grass_map(x, z);
                    float density = clampf((sample_grass_density(x, z) * lerpf(0.76f, 1.12f, gm.X)), 0.0f, 1.0f);
                    if ((density < grass_clearing_threshold))
                    {
                        continue;
                    }
                    Vector4 surf = sample_surface_exact(x, z);
                    float y = surf.W;
                    Vector3 n = new Vector3(surf.X, surf.Y, surf.Z);
                    if ((n.Y < (min_grass_normal_y - 0.10f)))
                    {
                        continue;
                    }
                    if (((n.Y < min_grass_normal_y) && (rng.Randf() > smoothstep((min_grass_normal_y - 0.10f), min_grass_normal_y, n.Y))))
                    {
                        continue;
                    }
                    if (((y < 5.8f) || (y > 95.0f)))
                    {
                        continue;
                    }
                    if (((((z > WorldLandmarks.RAT_WARREN_MOUTH.Y) && (z < (WorldLandmarks.RAT_WARREN_MOUTH.Y + 141.0f))) && (absf((x - WorldLandmarks.RAT_WARREN_MOUTH.X)) < 95.0f)) && (y < (WorldLandmarks.RAT_SWAMP_WATER_Y - 0.04f))))
                    {
                        continue;
                    }
                    bool is_wispy = (rng.Randf() < lerpf(0.18f, 0.72f, gm.Z));
                    Vector3 up_vec = (((Vector3.Up * ((1.0f - grass_slope_gravity_blend))) + (n * grass_slope_gravity_blend))).Normalized();
                    float yaw = (rng.Randf() * TAU);
                    Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
                    Vector3 right = up_vec.Cross(fwd).Normalized();
                    fwd = right.Cross(up_vec).Normalized();
                    float height_norm = clampf((((gm.Y - grass_height_map_min)) / maxf(0.01f, (grass_height_map_max - grass_height_map_min))), 0.0f, 1.0f);
                    float sxz = (lerpf(0.78f, 1.32f, height_norm) * rng.RandfRange(0.86f, 1.14f));
                    float sy = (gm.Y * rng.RandfRange(0.84f, 1.16f));
                    Basis basis = new Basis((right * sxz), (up_vec * sy), (fwd * sxz));
                    Vector3 root_pos = new Vector3(x, (y - 0.03f), z);
                    Transform3D xf = new Transform3D(basis, root_pos);
                    if (is_wispy)
                    {
                        wispy_xforms.Add(xf);
                    }
                    else
                    {
                        common_xforms.Add(xf);
                    }
                }
            }
        }
        return new GDict { { "common", ToGArray(common_xforms) }, { "wispy", ToGArray(wispy_xforms) } };
    }

    public GDict build_dynamic_grass_data(Vector2 center = default)
    {
        return BuildDynamicGrass(center, null).GetAwaiter().GetResult();
    }

    private async Task<GDict> BuildDynamicGrass(Vector2 center, DesktopWorldBoot boot)
    {
        int target_total = (Engine.IsEditorHint() ? editor_grass_count : grass_count);
        if ((target_total <= 0))
        {
            return new GDict { { "common", new GArray() }, { "wispy", new GArray() } };
        }
        float pass_r = _compute_dynamic_grass_radius(target_total);
        return await BuildGrassPass(new GArray { new GArray { center, pass_r, target_total, 0.0f } }, 77, default, -1, boot);
    }

    public GDict build_regional_grass_data()
    {
        return BuildRegionalGrass(null).GetAwaiter().GetResult();
    }

    private async Task<GDict> BuildRegionalGrass(DesktopWorldBoot boot)
    {
        GDict empty_res = new GDict { { "common", new GArray() }, { "wispy", new GArray() } };
        if ((Engine.IsEditorHint() || (grass_count <= 0)))
        {
            return empty_res;
        }
        string reg_sig = _build_regional_grass_cache_sig();
        if ((!((_cached_regional_grass_data.Count == 0)) && (_cached_regional_grass_sig == reg_sig)))
        {
            return _cached_regional_grass_data;
        }
        string reg_path = FormatArgs("%sreg_%s.dat", GRASS_CACHE_PREFIX, reg_sig.Md5Text().Left(12));
        if (FileAccess.FileExists(reg_path))
        {
            FileAccess f_in = FileAccess.Open(reg_path, FileAccess.ModeFlags.Read);
            if ((f_in != null))
            {
                Variant d = f_in.GetVar(false);
                f_in.Close();
                if (((d.VariantType == Variant.Type.Dictionary) && (str(DGet(VDict(d), "sig", "")) == reg_sig)))
                {
                    List<Transform3D> c_typed = new List<Transform3D>();
                    List<Transform3D> w_typed = new List<Transform3D>();
                    AssignList(c_typed, DGet(VDict(d), "common", new GArray()));
                    AssignList(w_typed, DGet(VDict(d), "wispy", new GArray()));
                    GDict loaded_res = new GDict { { "common", ToGArray(c_typed) }, { "wispy", ToGArray(w_typed) } };
                    _cached_regional_grass_data = loaded_res;
                    _cached_regional_grass_sig = reg_sig;
                    return loaded_res;
                }
            }
        }
        GDict reg_res = await BuildGrassPass(_get_regional_pass_defs(), 177, default, -1, boot);
        _cached_regional_grass_data = reg_res;
        _cached_regional_grass_sig = reg_sig;
        string dir_abs = ProjectSettings.GlobalizePath(reg_path.GetBaseDir());
        DirAccess.MakeDirRecursiveAbsolute(dir_abs);
        if (DirAccess.DirExistsAbsolute(dir_abs))
        {
            FileAccess f_out = FileAccess.Open(reg_path, FileAccess.ModeFlags.Write);
            if ((f_out != null))
            {
                f_out.StoreVar(new GDict { { "sig", reg_sig }, { "common", reg_res["common"] }, { "wispy", reg_res["wispy"] } }, false);
                f_out.Close();
            }
        }
        return reg_res;
    }

    public GDict build_grass_data(Vector2 center = default, bool store_in_cache = true)
    {
        bool is_ed = Engine.IsEditorHint();
        int target_total = (is_ed ? editor_grass_count : grass_count);
        if (((((store_in_cache && !(is_ed)) && !((_cached_grass_data.Count == 0))) && (_cached_grass_count == target_total)) && (_cached_grass_center == center)))
        {
            return _cached_grass_data;
        }
        GDict dyn = build_dynamic_grass_data(center);
        List<Transform3D> common_xforms = new List<Transform3D>();
        List<Transform3D> wispy_xforms = new List<Transform3D>();
        common_xforms.AddRange(GArrayToList<Transform3D>(DArr(dyn, "common")));
        wispy_xforms.AddRange(GArrayToList<Transform3D>(DArr(dyn, "wispy")));
        if ((!(is_ed) && (target_total > 0)))
        {
            GDict reg = build_regional_grass_data();
            common_xforms.AddRange(GArrayToList<Transform3D>(DArr(reg, "common")));
            wispy_xforms.AddRange(GArrayToList<Transform3D>(DArr(reg, "wispy")));
        }
        GDict res = new GDict { { "common", ToGArray(common_xforms) }, { "wispy", ToGArray(wispy_xforms) } };
        if ((store_in_cache && !(is_ed)))
        {
            _cached_grass_data = res;
            _cached_grass_count = target_total;
            _cached_grass_center = center;
        }
        return res;
    }

    public List<Transform3D> build_grass_transforms()
    {
        GDict data = build_grass_data(_grass_center);
        List<Transform3D> xforms = new List<Transform3D>();
        List<Transform3D> common_arr = GArrayToList<Transform3D>(VArr(DGet(data, "common", ToGArray(new List<Transform3D>()))));
        List<Transform3D> wispy_arr = GArrayToList<Transform3D>(VArr(DGet(data, "wispy", ToGArray(new List<Transform3D>()))));
        xforms.AddRange(common_arr);
        xforms.AddRange(wispy_arr);
        return xforms;
    }

    public void _build_chunked_multimeshes(Node3D parent_node, Mesh mesh, GArray transforms, float vis_end, float vis_margin, GeometryInstance3D.ShadowCastingSetting cast_shadow, Material material = null, float chunk_size = 48.0f, float aabb_grow_margin = 2.0f, string chunk_prefix = "Chunk_", float vis_begin = 0.0f, float vis_begin_margin = 0.0f, GArray custom_data = null)
    {
        custom_data ??= new GArray();
        foreach (Node child in parent_node.GetChildren())
        {
            if (child.Name.ToString().StartsWith(chunk_prefix))
            {
                parent_node.RemoveChild(child);
                child.QueueFree();
            }
        }
        if ((parent_node is MultiMeshInstance3D))
        {
            MultiMesh empty_mm = new MultiMesh();
            empty_mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
            empty_mm.InstanceCount = 0;
            ((((MultiMeshInstance3D)parent_node) as MultiMeshInstance3D)).Multimesh = empty_mm;
        }
        if (((transforms.Count == 0) || (mesh == null)))
        {
            return;
        }
        bool has_custom = (!((custom_data.Count == 0)) && (custom_data.Count == transforms.Count));
        GDict chunk_map = new GDict();
        GDict custom_map = new GDict();
        for (int idx_t = 0; idx_t < transforms.Count; idx_t++)
        {
            Transform3D xf = VTransform3D(transforms[idx_t]);
            Vector3 p = xf.Origin;
            Vector2I key = new Vector2I((int)(floor((p.X / chunk_size))), (int)(floor((p.Z / chunk_size))));
            GArray arr = VArr(DGet(chunk_map, key, new GArray()));
            arr.Add(xf);
            chunk_map[key] = arr;
            if (has_custom)
            {
                GArray carr = VArr(DGet(custom_map, key, new GArray()));
                carr.Add(custom_data[idx_t]);
                custom_map[key] = carr;
            }
        }
        foreach (Variant _it2 in new GArray(chunk_map.Keys))
        {
            Vector2I key = VVec2I(_it2);
            GArray chunk_xforms = VArr(chunk_map[key]);
            if ((chunk_xforms.Count == 0))
            {
                continue;
            }
            Vector3 min_pt = new Vector3(INF, INF, INF);
            Vector3 max_pt = new Vector3(-INF, -INF, -INF);
            for (int i = 0; i < chunk_xforms.Count; i++)
            {
                Vector3 o = (VTransform3D(chunk_xforms[i])).Origin;
                min_pt.X = minf(min_pt.X, o.X);
                min_pt.Y = minf(min_pt.Y, o.Y);
                min_pt.Z = minf(min_pt.Z, o.Z);
                max_pt.X = maxf(max_pt.X, o.X);
                max_pt.Y = maxf(max_pt.Y, o.Y);
                max_pt.Z = maxf(max_pt.Z, o.Z);
            }
            Aabb tight_aabb = new Aabb(min_pt, (max_pt - min_pt)).Grow(aabb_grow_margin);
            Vector3 center = tight_aabb.GetCenter();
            float half_diag = (tight_aabb.Size.Length() * 0.5f);
            MultiMesh mm = new MultiMesh();
            mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
            if (has_custom)
            {
                mm.UseCustomData = true;
            }
            mm.Mesh = mesh;
            mm.InstanceCount = chunk_xforms.Count;
            GArray chunk_custom = (has_custom ? VArr(DGet(custom_map, key, new GArray())) : new GArray());
            for (int i = 0; i < chunk_xforms.Count; i++)
            {
                Transform3D xf = VTransform3D(chunk_xforms[i]);
                xf.Origin -= center;
                mm.SetInstanceTransform(i, xf);
                if (has_custom)
                {
                    mm.SetInstanceCustomData(i, VColor(chunk_custom[i]));
                }
            }
            MultiMeshInstance3D chunk_inst = new MultiMeshInstance3D();
            chunk_inst.Name = FormatArgs("%s%d_%d", chunk_prefix, key.X, key.Y);
            chunk_inst.Position = center;
            chunk_inst.Multimesh = mm;
            if ((material != null))
            {
                chunk_inst.MaterialOverride = material;
            }
            chunk_inst.CastShadow = cast_shadow;
            chunk_inst.SetMeta("half_diag", half_diag);
            if ((vis_begin > 0.0f))
            {
                chunk_inst.VisibilityRangeBegin = vis_begin;
                chunk_inst.VisibilityRangeBeginMargin = vis_begin_margin;
            }
            else
            {
                chunk_inst.VisibilityRangeBegin = 0.0f;
                chunk_inst.VisibilityRangeBeginMargin = 0.0f;
            }
            if ((vis_end > 0.0f))
            {
                chunk_inst.VisibilityRangeEnd = (vis_end + half_diag);
                chunk_inst.VisibilityRangeEndMargin = vis_margin;
            }
            else
            {
                chunk_inst.VisibilityRangeEnd = 0.0f;
                chunk_inst.VisibilityRangeEndMargin = 0.0f;
            }
            chunk_inst.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
            tight_aabb.Position -= center;
            chunk_inst.CustomAabb = tight_aabb;
            parent_node.AddChild(chunk_inst);
        }
    }
    public Mesh _cached_grass_lod_mesh = null;
    public Mesh _cached_wispy_grass_lod_mesh = null;

    public ArrayMesh _make_grass_lod_mesh(bool wispy)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        int blade_count = 8;
        GArray heights = (!(wispy) ? new GArray { 1.56f, 1.24f, 1.72f, 1.32f, 1.62f, 1.18f, 1.76f, 1.38f } : new GArray { 1.46f, 1.16f, 1.58f, 1.22f, 1.48f, 1.10f, 1.54f, 1.26f });
        GArray leans = (!(wispy) ? new GArray { 0.28f, 0.36f, 0.22f, 0.34f, 0.30f, 0.38f, 0.24f, 0.32f } : new GArray { 0.46f, 0.58f, 0.38f, 0.54f, 0.44f, 0.62f, 0.40f, 0.52f });
        GArray rads = (!(wispy) ? new GArray { 0.16f, 0.22f, 0.14f, 0.24f, 0.18f, 0.20f, 0.12f, 0.22f } : new GArray { 0.22f, 0.30f, 0.18f, 0.32f, 0.24f, 0.28f, 0.18f, 0.30f });
        GArray angles = new GArray { 0.12f, 0.91f, 1.68f, 2.47f, 3.24f, 4.03f, 4.81f, 5.59f };
        float u0 = (wispy ? 0.024f : 0.185f);
        float u1 = (wispy ? 0.034f : 0.197f);
        float um = (((u0 + u1)) * 0.5f);
        float w0 = (!(wispy) ? 0.072f : 0.068f);
        float w1 = (w0 * 0.56f);
        for (int b = 0; b < blade_count; b++)
        {
            float ang = VFloat(angles[b]);
            Basis rot = new Basis(Vector3.Up, ang);
            Vector3 off = (rot * new Vector3(0.0f, 0.0f, VFloat(rads[b])));
            float h = VFloat(heights[b]);
            float lean = VFloat(leans[b]);
            int bv = verts.Count;
            verts.Add((off + (rot * new Vector3(-w0, 0.0f, 0.0f))));
            verts.Add((off + (rot * new Vector3(w0, 0.0f, 0.0f))));
            verts.Add((off + (rot * new Vector3(-w1, (h * 0.54f), (lean * 0.42f)))));
            verts.Add((off + (rot * new Vector3(w1, (h * 0.54f), (lean * 0.42f)))));
            verts.Add((off + (rot * new Vector3(0.0f, h, lean))));
            for (int _ni = 0; _ni < 5; _ni++)
            {
                normals.Add(Vector3.Up);
            }
            uvs.Add(new Vector2(u0, 0.96f));
            uvs.Add(new Vector2(u1, 0.96f));
            uvs.Add(new Vector2(u0, 0.48f));
            uvs.Add(new Vector2(u1, 0.48f));
            uvs.Add(new Vector2(um, 0.04f));
            indices.Add((bv + 0));
            indices.Add((bv + 1));
            indices.Add((bv + 2));
            indices.Add((bv + 1));
            indices.Add((bv + 3));
            indices.Add((bv + 2));
            indices.Add((bv + 2));
            indices.Add((bv + 3));
            indices.Add((bv + 4));
        }
        GArray arrays = new GArray();
        arrays.Resize((int)(Mesh.ArrayType.Max));
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(indices.ToArray());
        ArrayMesh m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return m;
    }

    public Mesh _get_grass_lod_mesh()
    {
        if ((_cached_grass_lod_mesh == null))
        {
            _cached_grass_lod_mesh = _make_grass_lod_mesh(false);
        }
        return _cached_grass_lod_mesh;
    }

    public Mesh _get_wispy_grass_lod_mesh()
    {
        if ((_cached_wispy_grass_lod_mesh == null))
        {
            _cached_wispy_grass_lod_mesh = _make_grass_lod_mesh(true);
        }
        return _cached_wispy_grass_lod_mesh;
    }

    public void _build_grass_multimesh(MultiMeshInstance3D grass_node, bool rebuild_regional = true)
    {
        BuildGrassMultimesh(grass_node, rebuild_regional, null).GetAwaiter().GetResult();
    }

    private async Task BuildGrassMultimesh(MultiMeshInstance3D grass_node, bool rebuild_regional, DesktopWorldBoot boot)
    {
        if ((Engine.IsEditorHint() && !(preview_grass_in_editor)))
        {
            grass_node.Multimesh = null;
            return;
        }
        if ((_grass_mat == null))
        {
            _grass_mat = (grass_node.MaterialOverride as ShaderMaterial);
        }
        _sync_grass_map_to_materials();
        float eff_vis = _get_effective_grass_vis_end();
        if (rebuild_regional)
        {
            GDict reg_data = await BuildRegionalGrass(boot);
            List<Transform3D> reg_xforms = GArrayToList<Transform3D>(VArr(DGet(reg_data, "common", ToGArray(new List<Transform3D>()))));
            _build_chunked_multimeshes(grass_node, _get_grass_mesh(), ToGArray(reg_xforms), eff_vis, grass_visibility_margin, GeometryInstance3D.ShadowCastingSetting.Off, _grass_mat, 32.0f, 2.0f, "RegChunk_");
        }
        if ((((_cached_grass_data.Count == 0) || (_cached_grass_count != grass_count)) || (_cached_grass_center != _grass_center)))
        {
            _cached_grass_data = await BuildDynamicGrass(_grass_center, boot);
            _cached_grass_count = grass_count;
            _cached_grass_center = _grass_center;
        }
        List<Transform3D> common_xforms = GArrayToList<Transform3D>(VArr(DGet(_cached_grass_data, "common", ToGArray(new List<Transform3D>()))));
        _build_chunked_multimeshes(grass_node, _get_grass_mesh(), ToGArray(common_xforms), eff_vis, grass_visibility_margin, GeometryInstance3D.ShadowCastingSetting.Off, _grass_mat, 32.0f, 2.0f, "Chunk_");
    }

    public void _build_grass_wispy_multimesh(MultiMeshInstance3D wispy_node, bool rebuild_regional = true)
    {
        if ((Engine.IsEditorHint() && !(preview_grass_in_editor)))
        {
            wispy_node.Multimesh = null;
            return;
        }
        ShaderMaterial mat = (wispy_node.MaterialOverride as ShaderMaterial);
        if ((mat == null))
        {
            mat = _grass_mat;
        }
        else
        {
            _grass_wispy_mat = mat;
        }
        _sync_grass_map_to_materials();
        float eff_vis = _get_effective_grass_vis_end();
        if (rebuild_regional)
        {
            GDict reg_data = build_regional_grass_data();
            List<Transform3D> reg_xforms = GArrayToList<Transform3D>(VArr(DGet(reg_data, "wispy", ToGArray(new List<Transform3D>()))));
            _build_chunked_multimeshes(wispy_node, _get_wispy_grass_mesh(), ToGArray(reg_xforms), eff_vis, grass_visibility_margin, GeometryInstance3D.ShadowCastingSetting.Off, mat, 32.0f, 2.0f, "RegChunk_");
        }
        if ((((_cached_grass_data.Count == 0) || (_cached_grass_count != grass_count)) || (_cached_grass_center != _grass_center)))
        {
            _cached_grass_data = build_dynamic_grass_data(_grass_center);
            _cached_grass_count = grass_count;
            _cached_grass_center = _grass_center;
        }
        List<Transform3D> wispy_xforms = GArrayToList<Transform3D>(VArr(DGet(_cached_grass_data, "wispy", ToGArray(new List<Transform3D>()))));
        _build_chunked_multimeshes(wispy_node, _get_wispy_grass_mesh(), ToGArray(wispy_xforms), eff_vis, grass_visibility_margin, GeometryInstance3D.ShadowCastingSetting.Off, mat, 32.0f, 2.0f, "Chunk_");
    }
    public ShaderMaterial _grass_wispy_mat = null;
    public ShaderMaterial _grass_far_mat = null;
    public ShaderMaterial _grass_wispy_far_mat = null;
    public Shader _grass_far_shader = null;
    public Vector3 _last_grass_lod_cam_pos = new Vector3(1e9f, 1e9f, 1e9f);
    public Node3D _grass_holder_ref = null;
    public Node3D _grass_wispy_holder_ref = null;
    public List<MultiMeshInstance3D> _tree_chunks_arr = new List<MultiMeshInstance3D>();
    public Vector3 _last_tree_shadow_cam = new Vector3(1e9f, 1e9f, 1e9f);
    public int _grass_worker_task_id = -1;
    public Vector2 _grass_worker_center = Vector2.Zero;
    public GDict _grass_worker_res = new GDict();

    public override void _ExitTree()
    {
        if ((_grass_worker_task_id >= 0))
        {
            WorkerThreadPool.WaitForTaskCompletion(_grass_worker_task_id);
            _grass_worker_task_id = -1;
        }
    }

    public void _collect_tree_chunks(Node3D trees_node)
    {
        _tree_chunks_arr.Clear();
        _last_tree_shadow_cam = new Vector3(1e9f, 1e9f, 1e9f);
        if ((trees_node == null))
        {
            return;
        }
        foreach (Node ch in trees_node.GetChildren())
        {
            foreach (Node sub in ch.GetChildren())
            {
                if (((sub is MultiMeshInstance3D) && ((MultiMeshInstance3D)sub).Name.ToString().StartsWith("Chunk_")))
                {
                    _tree_chunks_arr.Add((((MultiMeshInstance3D)sub) as MultiMeshInstance3D));
                }
            }
        }
    }

    public void _update_tree_shadow_cull(Vector3 cam_pos)
    {
        if ((_tree_chunks_arr.Count == 0))
        {
            return;
        }
        if ((cam_pos.DistanceSquaredTo(_last_tree_shadow_cam) < 64.0f))
        {
            return;
        }
        _last_tree_shadow_cam = cam_pos;
        const float TREE_SHADOW_DIST = 54.0f;
        foreach (MultiMeshInstance3D tmi in _tree_chunks_arr)
        {
            if (((tmi == null) || !(is_instance_valid(tmi))))
            {
                continue;
            }
            float hd = VFloat(tmi.GetMeta("half_diag", 20.0f));
            float r_max = (TREE_SHADOW_DIST + hd);
            bool want_sh = (tmi.Position.DistanceSquaredTo(cam_pos) <= (r_max * r_max));
            GeometryInstance3D.ShadowCastingSetting target_sh = (want_sh ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
            if ((tmi.CastShadow != target_sh))
            {
                tmi.CastShadow = target_sh;
            }
        }
    }

    public void _grass_recenter_worker(Vector2 target_c)
    {
        _grass_worker_res = build_dynamic_grass_data(target_c);
    }
    public float _grass_recenter_cooldown = 0.0f;

    public void _ensure_grass_far_materials()
    {
        if ((_grass_far_shader == null))
        {
            _grass_far_shader = (GD.Load("res://terrain/grass_far.gdshader") as Shader);
        }
        if ((_grass_far_shader == null))
        {
            return;
        }
        if (((_grass_mat != null) && (_grass_far_mat == null)))
        {
            _grass_far_mat = (_grass_mat.Duplicate() as ShaderMaterial);
            _grass_far_mat.Shader = _grass_far_shader;
        }
        if ((((_grass_wispy_mat != null) && (_grass_wispy_mat != _grass_mat)) && (_grass_wispy_far_mat == null)))
        {
            _grass_wispy_far_mat = (_grass_wispy_mat.Duplicate() as ShaderMaterial);
            _grass_wispy_far_mat.Shader = _grass_far_shader;
        }
        else if ((_grass_wispy_mat == _grass_mat))
        {
            _grass_wispy_far_mat = _grass_far_mat;
        }
        _sync_grass_map_to_materials();
    }

    public void _update_grass_chunk_lod(Node3D holder, ShaderMaterial near_mat, ShaderMaterial far_mat, Mesh near_mesh, Mesh far_mesh, Vector3 cam_pos)
    {
        if ((((holder == null) || (near_mat == null)) || (far_mat == null)))
        {
            return;
        }
        foreach (Node ch in holder.GetChildren())
        {
            MultiMeshInstance3D mmi = (ch as MultiMeshInstance3D);
            if ((mmi == null))
            {
                continue;
            }
            Vector3 center = (mmi.Position + mmi.CustomAabb.GetCenter());
            float d_sq = cam_pos.DistanceSquaredTo(center);
            ShaderMaterial target_mat = ((d_sq > 1024.0f) ? far_mat : near_mat);
            if ((mmi.MaterialOverride != target_mat))
            {
                mmi.MaterialOverride = target_mat;
            }
            if ((((near_mesh != null) && (far_mesh != null)) && (mmi.Multimesh != null)))
            {
                Mesh target_mesh = ((d_sq > 2304.0f) ? far_mesh : near_mesh);
                if ((mmi.Multimesh.Mesh != target_mesh))
                {
                    mmi.Multimesh.Mesh = target_mesh;
                }
            }
        }
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (Engine.IsEditorHint())
        {
            return;
        }
        if (!_android_build_in_progress)
        {
            _regionCullAccum += delta;
            if (_regionCullAccum >= 0.4f)
            {
                _regionCullAccum = 0.0f;
                _update_region_distance_culling(false);
            }
        }
        if ((_grass_holder_ref == null))
        {
            _grass_holder_ref = (GetNodeOrNull("Grass") as Node3D);
        }
        if ((_grass_wispy_holder_ref == null))
        {
            _grass_wispy_holder_ref = (GetNodeOrNull("GrassWispy") as Node3D);
        }
        if (((_grass_holder_ref != null) && !(_grass_holder_ref.Visible)))
        {
            return;
        }
        if (((_player_ref == null) || !(is_instance_valid(_player_ref))))
        {
            _player_ref = (GetTree().GetFirstNodeInGroup("player") as Node3D);
            if (((_player_ref == null) && (GetParent() != null)))
            {
                _player_ref = (GetParent().GetNodeOrNull("Slime") as Node3D);
            }
        }
        if ((_player_ref != null))
        {
            Vector3 p_pos = _player_ref.GlobalPosition;
            if ((_grass_mat == null))
            {
                MultiMeshInstance3D grass_node = (_grass_holder_ref as MultiMeshInstance3D);
                if ((grass_node != null))
                {
                    _grass_mat = (grass_node.MaterialOverride as ShaderMaterial);
                }
            }
            if ((_grass_wispy_mat == null))
            {
                MultiMeshInstance3D wn_ref = (_grass_wispy_holder_ref as MultiMeshInstance3D);
                if ((wn_ref != null))
                {
                    _grass_wispy_mat = (wn_ref.MaterialOverride as ShaderMaterial);
                }
            }
            _ensure_grass_far_materials();
            Viewport vp = GetViewport();
            Camera3D cam = ((vp != null) ? vp.GetCamera3D() : null);
            Vector3 lod_pos = ((cam != null) ? cam.GlobalPosition : p_pos);
            if ((lod_pos.DistanceSquaredTo(_last_grass_lod_cam_pos) > 16.0f))
            {
                _last_grass_lod_cam_pos = lod_pos;
                _update_grass_chunk_lod(_grass_holder_ref, _grass_mat, _grass_far_mat, _get_grass_mesh(), _get_grass_lod_mesh(), lod_pos);
                _update_grass_chunk_lod(_grass_wispy_holder_ref, ((_grass_wispy_mat != null) ? _grass_wispy_mat : _grass_mat), ((_grass_wispy_far_mat != null) ? _grass_wispy_far_mat : _grass_far_mat), _get_wispy_grass_mesh(), _get_wispy_grass_lod_mesh(), lod_pos);
                _update_tree_shadow_cull(lod_pos);
            }
            float dyn_r = _compute_dynamic_grass_radius(grass_count);
            float trigger_dist = clampf((dyn_r * 0.36f), 18.0f, 48.0f);
            float urgent_dist = clampf((dyn_r * 0.58f), 30.0f, 72.0f);
            if (((_grass_worker_task_id >= 0) && WorkerThreadPool.IsTaskCompleted(_grass_worker_task_id)))
            {
                WorkerThreadPool.WaitForTaskCompletion(_grass_worker_task_id);
                _grass_worker_task_id = -1;
                if (!((_grass_worker_res.Count == 0)))
                {
                    _grass_center = _grass_worker_center;
                    _cached_grass_data = _grass_worker_res;
                    _cached_grass_count = grass_count;
                    _cached_grass_center = _grass_worker_center;
                    _grass_worker_res = new GDict();
                    MultiMeshInstance3D gn_a = (_grass_holder_ref as MultiMeshInstance3D);
                    MultiMeshInstance3D wn_a = (_grass_wispy_holder_ref as MultiMeshInstance3D);
                    if ((gn_a != null))
                    {
                        _build_grass_multimesh(gn_a, false);
                    }
                    if ((wn_a != null))
                    {
                        _build_grass_wispy_multimesh(wn_a, false);
                    }
                    _last_grass_lod_cam_pos = new Vector3(1e9f, 1e9f, 1e9f);
                    if ((new Vector2(p_pos.X, p_pos.Z).DistanceTo(_grass_center) > trigger_dist))
                    {
                        _grass_recenter_cooldown = 0.0f;
                    }
                }
            }
            _grass_recenter_cooldown = maxf(0.0f, (_grass_recenter_cooldown - delta));
            Vector2 p_xz = new Vector2(p_pos.X, p_pos.Z);
            float jump_dist = p_xz.DistanceTo(_grass_center);
            if (((((_grass_worker_task_id < 0) && (grass_count > 0)) && ((((jump_dist > urgent_dist)) || (((_grass_recenter_cooldown <= 0.0f) && (jump_dist > trigger_dist)))))) && (p_pos.Y > 5.0f)))
            {
                _ensure_grid_coords();
                _ensure_grass_map();
                _grass_recenter_cooldown = 0.25f;
                _grass_worker_center = p_xz;
                _grass_worker_res = new GDict();
                _grass_worker_task_id = (int)(WorkerThreadPool.AddTask(Callable.From(() => _grass_recenter_worker(p_xz)), false, "GrassRecenter"));
            }
        }
    }

    private void _apply_android_performance_pass()
    {
        if (Engine.IsEditorHint() || OS.GetName() != "Android")
        {
            return;
        }
        var stack = new Stack<Node>();
        stack.Push(this);
        while (stack.Count > 0)
        {
            Node cur = stack.Pop();
            if (cur is Light3D l)
            {
                l.ShadowEnabled = false;
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Push(ch);
            }
        }
        Viewport vp = GetViewport();
        Camera3D cam = vp?.GetCamera3D();
        if (cam != null)
        {
            cam.Far = minf(cam.Far, 900.0f);
        }
        SlimeSettings st = SlimeSettings.get_or_create();
        st?._apply_terrain_visibility_ranges(this, st.get_quality_preset());
        _androidPerfApplied = true;
    }

    private Vector2 _compute_node_xz_center(Node3D node)
    {
        ulong iid = node.GetInstanceId();
        if (_regionCenterCache.TryGetValue(iid, out Vector2 cached))
        {
            return cached;
        }
        Vector2 center;
        string nname = node.Name.ToString();
        if (nname == "AlpineHotSprings")
        {
            center = WorldLandmarks.ALPINE_HOTSPRING_CENTER;
        }
        else if (nname == "AmberMesaOasis")
        {
            center = WorldLandmarks.MESA_OASIS_CENTER;
        }
        else if (nname == "ShipwreckCove" && WorldLandmarks.shipwreck_cove_xz.LengthSquared() > 1.0f)
        {
            center = WorldLandmarks.shipwreck_cove_xz;
        }
        else
        {
            Vector2 sumXz = Vector2.Zero;
            int count = 0;
            var q = new Queue<(Node n, int depth)>();
            q.Enqueue((node, 0));
            while (q.Count > 0 && count < 24)
            {
                var (cur, depth) = q.Dequeue();
                if (cur != node && cur is Node3D c3d)
                {
                    Vector3 gp = c3d.GlobalPosition;
                    var xz = new Vector2(gp.X, gp.Z);
                    if (xz.LengthSquared() > 1.0f)
                    {
                        sumXz += xz;
                        count += 1;
                    }
                }
                if (depth < 3)
                {
                    foreach (Node ch in cur.GetChildren())
                    {
                        q.Enqueue((ch, depth + 1));
                    }
                }
            }
            if (count > 0)
            {
                center = sumXz / (float)count;
            }
            else
            {
                Vector3 ngp = node.GlobalPosition;
                center = new Vector2(ngp.X, ngp.Z);
            }
        }
        _regionCenterCache[iid] = center;
        return center;
    }

    private static void _toggle_region_hysteresis(Node node, Vector2 pXz, Vector2 centerXz, float showR, bool force)
    {
        if (node is not Node3D n3)
        {
            return;
        }
        float dist = pXz.DistanceTo(centerXz);
        if (force)
        {
            n3.Visible = (dist <= showR);
        }
        else if (n3.Visible)
        {
            if (dist > showR + 40.0f)
            {
                n3.Visible = false;
            }
        }
        else if (dist <= showR)
        {
            n3.Visible = true;
        }
    }

    private List<GpuParticles3D> _get_region_particles(Node node)
    {
        ulong iid = node.GetInstanceId();
        if (_regionParticlesCache.TryGetValue(iid, out List<GpuParticles3D> list))
        {
            return list;
        }
        list = new List<GpuParticles3D>();
        var stack = new Stack<Node>();
        stack.Push(node);
        while (stack.Count > 0)
        {
            Node cur = stack.Pop();
            if (cur is GpuParticles3D gp && !gp.OneShot)
            {
                list.Add(gp);
            }
            foreach (Node ch in cur.GetChildren())
            {
                stack.Push(ch);
            }
        }
        _regionParticlesCache[iid] = list;
        return list;
    }

    private void _toggle_region_particles_hysteresis(Node node, Vector2 pXz, Vector2 centerXz, float showR, bool force)
    {
        List<GpuParticles3D> list = _get_region_particles(node);
        if (list.Count == 0)
        {
            return;
        }
        float dist = pXz.DistanceTo(centerXz);
        bool firstEmit = list[0].Emitting;
        bool want = force ? (dist <= showR) : (firstEmit ? (dist <= showR + 40.0f) : (dist <= showR));
        if (!force && want == firstEmit)
        {
            return;
        }
        for (int i = 0; i < list.Count; i++)
        {
            if (is_instance_valid(list[i]))
            {
                list[i].Emitting = want;
            }
        }
    }

    private void _update_region_distance_culling(bool force = false)
    {
        if (Engine.IsEditorHint())
        {
            return;
        }
        bool isAndroid = (OS.GetName() == "Android");
        Vector2 pXz = new Vector2(-101.71f, -84.55f);
        if (_player_ref != null && is_instance_valid(_player_ref))
        {
            pXz = new Vector2(_player_ref.GlobalPosition.X, _player_ref.GlobalPosition.Z);
        }
        else if (GetParent() != null)
        {
            Node3D sl = GetParent().GetNodeOrNull<Node3D>("Slime");
            if (sl != null)
            {
                pXz = new Vector2(sl.GlobalPosition.X, sl.GlobalPosition.Z);
            }
        }

        // Underground regions: 100% invisible from far away on both Desktop & Android
        Node skelN = GetNodeOrNull("SkeletonCryptRegion");
        if (skelN != null) _toggle_region_hysteresis(skelN, pXz, WorldLandmarks.SKEL_CAVE_MOUTH, 300.0f, force);
        Node ratN = GetNodeOrNull("RatWarrenRegion");
        if (ratN != null) _toggle_region_hysteresis(ratN, pXz, WorldLandmarks.RAT_WARREN_MOUTH, 300.0f, force);
        Node caveN = GetNodeOrNull("Cave");
        if (caveN != null) _toggle_region_hysteresis(caveN, pXz, new Vector2(-100.0f, -85.0f), 420.0f, force);

        // Above-ground regions: full subtree cull on Android; only gate distant particles on Desktop to keep silhouettes intact
        Node villageN = GetNodeOrNull("Village");
        Node villageReg = GetNodeOrNull("VillageRegion");
        if (isAndroid)
        {
            if (villageN != null) _toggle_region_hysteresis(villageN, pXz, new Vector2(600.0f, 2260.0f), 420.0f, force);
            if (villageReg != null) _toggle_region_hysteresis(villageReg, pXz, new Vector2(600.0f, 2260.0f), 420.0f, force);
        }
        else
        {
            if (villageN != null) _toggle_region_particles_hysteresis(villageN, pXz, new Vector2(600.0f, 2260.0f), 360.0f, force);
        }

        Node cozyN = GetNodeOrNull("CozyBiomes");
        if (cozyN != null)
        {
            foreach (Node ch in cozyN.GetChildren())
            {
                if (ch is Node3D ch3d && ch.Name != "CozyBiomesColliders")
                {
                    Vector2 c = _compute_node_xz_center(ch3d);
                    if (isAndroid) _toggle_region_hysteresis(ch3d, pXz, c, 360.0f, force);
                    else _toggle_region_particles_hysteresis(ch3d, pXz, c, 360.0f, force);
                }
            }
        }

        Node beastN = GetNodeOrNull("BeastTerritories");
        if (beastN != null)
        {
            foreach (Node ch in beastN.GetChildren())
            {
                if (ch is Node3D ch3d)
                {
                    Vector2 c = _compute_node_xz_center(ch3d);
                    if (isAndroid) _toggle_region_hysteresis(ch3d, pXz, c, 360.0f, force);
                    else _toggle_region_particles_hysteresis(ch3d, pXz, c, 360.0f, force);
                }
            }
        }
    }
    public static readonly GArray TREE_ASSET_PATHS = new GArray { "res://assets/nature/CommonTree_1.gltf", "res://assets/nature/CommonTree_2.gltf", "res://assets/nature/Pine_1.gltf", "res://assets/nature/Pine_2.gltf", "res://assets/nature_extra/BirchTree_1.gltf", "res://assets/nature_extra/BirchTree_3.gltf", "res://assets/nature_extra/MapleTree_1.gltf", "res://assets/nature_extra/MapleTree_2.gltf", "res://assets/nature_extra/DeadTree_1.gltf" };
    public static readonly GArray TREE_NODE_NAMES = new GArray { "CommonTree1", "CommonTree2", "Pine1", "Pine2", "BirchTree1", "BirchTree3", "MapleTree1", "MapleTree2", "DeadTree1" };
    public static readonly GArray TREE_IMPOSTOR_STYLES = new GArray { 0, 0, 1, 1, 2, 2, 3, 3, 4 };
    public static readonly GArray TREE_BARK_TEX_PATHS = new GArray { "res://assets/nature/Bark_NormalTree.png", "res://assets/nature/Bark_NormalTree.png", "res://assets/nature/Bark_NormalTree.png", "res://assets/nature/Bark_NormalTree.png", "res://assets/nature_extra/BirchTree_Bark.jpg", "res://assets/nature_extra/BirchTree_Bark.jpg", "res://assets/nature_extra/MapleTree_Bark.jpg", "res://assets/nature_extra/MapleTree_Bark.jpg", "res://assets/nature_extra/NormalTree_Bark.jpg" };
    public static readonly GArray TREE_LEAF_TEX_PATHS = new GArray { "res://assets/nature/Leaves_NormalTree_C.png", "res://assets/nature/Leaves_NormalTree_C.png", "res://assets/nature/Leaf_Pine_C.png", "res://assets/nature/Leaf_Pine_C.png", "res://assets/nature_extra/BirchTree_Leaves.png", "res://assets/nature_extra/BirchTree_Leaves.png", "res://assets/nature_extra/MapleTree_Leaves.png", "res://assets/nature_extra/MapleTree_Leaves.png", "" };
    public List<Mesh> _cached_tree_meshes = new List<Mesh>();
    public Mesh _cached_merged_tree_impostor_mesh = null;
    public List<Vector3> _cached_tree_impostor_dims = new List<Vector3>();
    public Shader _tree_impostor_shader = null;
    public GDict _tree_eat_grid = new GDict();
    public bool _tree_eat_grid_built = false;
    public Rid _tree_trunk_body_rid = new Rid();

    public StandardMaterial3D _make_tree_bark_mat(string albedo_path, string normal_path = "")
    {
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.AlbedoTexture = (GD.Load(albedo_path) as Texture2D);
        if (!(string.IsNullOrEmpty(normal_path)))
        {
            Texture2D norm_tex = (GD.Load(normal_path) as Texture2D);
            if ((norm_tex != null))
            {
                mat.NormalEnabled = true;
                mat.NormalTexture = norm_tex;
                mat.NormalScale = 0.65f;
            }
        }
        mat.Metallic = 0.0f;
        mat.MetallicSpecular = 0.08f;
        mat.Roughness = 0.90f;
        mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
        mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        return mat;
    }

    public ShaderMaterial _make_tree_leaf_mat(string albedo_path, float alpha_scissor = 0.42f)
    {
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = GD.Load<Shader>("res://terrain/tree_foliage.gdshader");
        mat.SetShaderParameter("leaf_texture", (GD.Load(albedo_path) as Texture2D));
        mat.SetShaderParameter("alpha_scissor", alpha_scissor);
        mat.SetShaderParameter("u_webwood_center", get_webwood_center());
        return mat;
    }

    public Mesh _get_tree_mesh(int archetype)
    {
        if ((_cached_tree_meshes.Count == 0))
        {
            StandardMaterial3D bark_mat = _make_tree_bark_mat("res://assets/nature/Bark_NormalTree.png", "res://assets/nature/Bark_NormalTree_Normal.png");
            StandardMaterial3D birch_bark_mat = _make_tree_bark_mat("res://assets/nature_extra/BirchTree_Bark.jpg", "res://assets/nature_extra/BirchTree_Bark_Normal.png");
            StandardMaterial3D maple_bark_mat = _make_tree_bark_mat("res://assets/nature_extra/MapleTree_Bark.jpg", "res://assets/nature_extra/MapleTree_Bark_Normal.png");
            StandardMaterial3D dead_bark_mat = _make_tree_bark_mat("res://assets/nature_extra/NormalTree_Bark.jpg", "res://assets/nature_extra/NormalTree_Bark_Normal.png");
            ShaderMaterial broadleaf_mat = _make_tree_leaf_mat("res://assets/nature/Leaves_NormalTree_C.png", 0.44f);
            ShaderMaterial pine_mat = _make_tree_leaf_mat("res://assets/nature/Leaf_Pine_C.png", 0.44f);
            ShaderMaterial birch_leaf_mat = _make_tree_leaf_mat("res://assets/nature_extra/BirchTree_Leaves.png", 0.38f);
            ShaderMaterial maple_leaf_mat = _make_tree_leaf_mat("res://assets/nature_extra/MapleTree_Leaves.png", 0.40f);
            GArray bark_mats = new GArray { bark_mat, bark_mat, bark_mat, bark_mat, birch_bark_mat, birch_bark_mat, maple_bark_mat, maple_bark_mat, dead_bark_mat };
            GArray leaf_mats = new GArray { broadleaf_mat, broadleaf_mat, pine_mat, pine_mat, birch_leaf_mat, birch_leaf_mat, maple_leaf_mat, maple_leaf_mat, default(Variant) };
            for (int i = 0; i < TREE_ASSET_PATHS.Count; i++)
            {
                string path = VStr(TREE_ASSET_PATHS[i]);
                PackedScene sc = GD.Load<PackedScene>(path);
                if ((sc != null))
                {
                    Node inst = sc.Instantiate();
                    Mesh found_mesh = null;
                    foreach (Node c in inst.GetChildren())
                    {
                        if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                        {
                            found_mesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                            break;
                        }
                    }
                    inst.Free();
                    if ((found_mesh != null))
                    {
                        found_mesh.SurfaceSetMaterial(0, VObj<Material>(bark_mats[i]));
                        if (((found_mesh.GetSurfaceCount() > 1) && (leaf_mats[i].VariantType != Variant.Type.Nil)))
                        {
                            found_mesh.SurfaceSetMaterial(1, VObj<Material>(leaf_mats[i]));
                        }
                    }
                    _cached_tree_meshes.Add(found_mesh);
                }
                else
                {
                    _cached_tree_meshes.Add(null);
                }
            }
        }
        if (((archetype >= 0) && (archetype < _cached_tree_meshes.Count)))
        {
            return _cached_tree_meshes[archetype];
        }
        return null;
    }

    public Texture2DArray _build_tex_array(GArray paths, Color fallback_color)
    {
        int tex_sz = ((OS.GetName() == "Android") ? 128 : 256);
        List<Image> imgs = new List<Image>();
        GDict seen = new GDict();
        Image fallback_img = null;
        foreach (Variant p in paths)
        {
            Image img = null;
            string path_s = str(p);
            if (!(string.IsNullOrEmpty(path_s)))
            {
                if (seen.ContainsKey(path_s))
                {
                    img = VObj<Image>(seen[path_s]);
                }
                else
                {
                    Texture2D tex = (GD.Load(path_s) as Texture2D);
                    if ((tex != null))
                    {
                        img = tex.GetImage();
                        if ((img != null))
                        {
                            img = (img.Duplicate() as Image);
                            if (img.IsCompressed())
                            {
                                if ((img.Decompress() != Error.Ok))
                                {
                                    img = null;
                                }
                            }
                            if ((img != null))
                            {
                                if (((img.GetWidth() != tex_sz) || (img.GetHeight() != tex_sz)))
                                {
                                    img.Resize(tex_sz, tex_sz, Image.Interpolation.Bilinear);
                                }
                                img.Convert(Image.Format.Rgba8);
                                img.GenerateMipmaps();
                            }
                        }
                    }
                    if ((img != null))
                    {
                        seen[path_s] = img;
                    }
                }
            }
            if ((img == null))
            {
                if ((fallback_img == null))
                {
                    fallback_img = Image.Create(tex_sz, tex_sz, true, Image.Format.Rgba8);
                    fallback_img.Fill(fallback_color);
                    fallback_img.GenerateMipmaps();
                }
                img = fallback_img;
            }
            imgs.Add(img);
        }
        Texture2DArray arr_tex = new Texture2DArray();
        if ((arr_tex.CreateFromImages(ToGodotTypedArray(imgs)) == Error.Ok))
        {
            return arr_tex;
        }
        return null;
    }

    public void _ensure_tree_impostor_assets()
    {
        if (((_cached_merged_tree_impostor_mesh != null) && !((_cached_tree_impostor_dims.Count == 0))))
        {
            return;
        }
        if ((_tree_impostor_shader == null))
        {
            _tree_impostor_shader = (GD.Load("res://terrain/tree_impostor.gdshader") as Shader);
        }
        _cached_tree_impostor_dims.Clear();
        float max_hw = 1.4f;
        float max_h = 4.0f;
        for (int i = 0; i < TREE_ASSET_PATHS.Count; i++)
        {
            Mesh m3d = _get_tree_mesh(i);
            float half_w = 3.2f;
            float min_y = 0.0f;
            float max_y = 9.0f;
            if ((m3d != null))
            {
                Aabb aabb = m3d.GetAabb();
                half_w = maxf(maxf(absf(aabb.Position.X), absf(aabb.End.X)), maxf(absf(aabb.Position.Z), absf(aabb.End.Z)));
                half_w = maxf((half_w * 1.05f), 1.4f);
                min_y = minf(aabb.Position.Y, 0.0f);
                max_y = maxf(aabb.End.Y, 4.0f);
            }
            max_hw = maxf(max_hw, half_w);
            max_h = maxf(max_h, max_y);
            _cached_tree_impostor_dims.Add(new Vector3(half_w, min_y, max_y));
        }
        if ((_tree_impostor_shader == null))
        {
            return;
        }
        var verts = new Vector3[]
        {
            new Vector3(-1.0f, 0.0f, 0.0f),
            new Vector3(1.0f, 0.0f, 0.0f),
            new Vector3(1.0f, 1.0f, 0.0f),
            new Vector3(-1.0f, 1.0f, 0.0f),
        };
        var normals = new Vector3[] { Vector3.Back, Vector3.Back, Vector3.Back, Vector3.Back };
        var uvs = new Vector2[]
        {
            new Vector2(0.0f, 1.0f),
            new Vector2(1.0f, 1.0f),
            new Vector2(1.0f, 0.0f),
            new Vector2(0.0f, 0.0f),
        };
        var indices = new int[] { 0, 1, 2, 0, 2, 3 };
        GArray arrays = new GArray();
        arrays.Resize((int)(Mesh.ArrayType.Max));
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts);
        arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals);
        arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs);
        arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(indices);
        ArrayMesh imp_mesh = new ArrayMesh();
        imp_mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        imp_mesh.CustomAabb = new Aabb(new Vector3(-max_hw, -0.5f, -max_hw), new Vector3((max_hw * 2.0f), (max_h + 1.0f), (max_hw * 2.0f)));
        ShaderMaterial mat = new ShaderMaterial();
        mat.Shader = _tree_impostor_shader;
        mat.SetShaderParameter(new StringName("u_webwood_center"), get_webwood_center());
        Texture2DArray bark_arr = _build_tex_array(TREE_BARK_TEX_PATHS, new Color(0.36f, 0.28f, 0.22f, 1.0f));
        if ((bark_arr != null))
        {
            mat.SetShaderParameter(new StringName("bark_textures"), bark_arr);
        }
        Texture2DArray leaf_arr = _build_tex_array(VArr(TREE_LEAF_TEX_PATHS.slice(0, 8)), new Color(0.28f, 0.48f, 0.22f, 0.0f));
        if ((leaf_arr != null))
        {
            mat.SetShaderParameter(new StringName("leaf_textures"), leaf_arr);
        }
        imp_mesh.SurfaceSetMaterial(0, mat);
        _cached_merged_tree_impostor_mesh = imp_mesh;
    }

    public Mesh _get_merged_tree_impostor_mesh()
    {
        _ensure_tree_impostor_assets();
        return _cached_merged_tree_impostor_mesh;
    }

    public Vector3 _get_tree_impostor_dims(int archetype)
    {
        _ensure_tree_impostor_assets();
        if (((archetype >= 0) && (archetype < _cached_tree_impostor_dims.Count)))
        {
            return _cached_tree_impostor_dims[archetype];
        }
        return new Vector3(3.2f, 0.0f, 9.0f);
    }
    public List<GDict> _cached_tree_data = new List<GDict>();
    public List<GDict> _spider_forest_trees = new List<GDict>();

    public List<GDict> get_spider_forest_trees()
    {
        return _spider_forest_trees;
    }

    public bool _try_place_tree(float jx, float jz, float spacing, float min_norm_y, int archetype, RandomNumberGenerator rng, List<Vector3> placed_positions, List<GDict> placed_trees, bool ignore_spawn_radius = false, float min_h_override = -1e9f)
    {
        if (!(ignore_spawn_radius))
        {
            float dist = sqrt(((jx * jx) + (jz * jz)));
            if (((dist < tree_clearing_radius) || (dist > tree_spawn_radius)))
            {
                return false;
            }
        }
        if ((enable_cave && ((CaveSystem.is_in_portal_scatter_exclusion(jx, jz, false) || is_point_in_cave_cutout(jx, jz)))))
        {
            return false;
        }
        if (VillageBuilder.is_in_village_exclusion(jx, jz, false))
        {
            return false;
        }
        if (WorldLandmarks.is_in_landmark_exclusion(jx, jz, false))
        {
            return false;
        }
        Vector4 surf = sample_surface_exact(jx, jz);
        float y = surf.W;
        Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
        float eff_min_h = maxf(tree_min_height, min_h_override);
        if (((y < eff_min_h) || (y > tree_max_height)))
        {
            return false;
        }
        if ((normal.Y < min_norm_y))
        {
            return false;
        }
        Vector3 candidate_pos = new Vector3(jx, (y - 0.15f), jz);
        float spacing_sq = (spacing * spacing);
        foreach (Vector3 pos in placed_positions)
        {
            float dx = (pos.X - jx);
            float dz = (pos.Z - jz);
            if (((((dx * dx) + (dz * dz))) < spacing_sq))
            {
                return false;
            }
        }
        float yaw = (rng.Randf() * TAU);
        float scale_y = rng.RandfRange(2.2f, 3.4f);
        float scale_xz = (scale_y * rng.RandfRange(0.92f, 1.08f));
        Vector3 up = (((Vector3.Up * 0.85f) + (normal * 0.15f))).Normalized();
        Vector3 forward = new Vector3(sin(yaw), 0.0f, cos(yaw));
        Vector3 right = up.Cross(forward).Normalized();
        forward = right.Cross(up).Normalized();
        Basis basis = new Basis((right * scale_xz), (up * scale_y), (forward * scale_xz));
        placed_positions.Add(candidate_pos);
        placed_trees.Add(new GDict { { "transform", new Transform3D(basis, candidate_pos) }, { "archetype", archetype }, { "position", candidate_pos }, { "scale_y", scale_y }, { "scale_xz", scale_xz } });
        return true;
    }

    public int _pick_forest_archetype(float y, float jz, RandomNumberGenerator rng, bool allow_dead)
    {
        if ((allow_dead && (rng.Randf() < 0.08f)))
        {
            return 8;
        }
        float r = rng.Randf();
        if (((y > 42.0f) || (jz < -65.0f)))
        {
            if ((r < 0.45f))
            {
                return ((rng.Randf() < 0.60f) ? 2 : 3);
            }
            else if ((r < 0.78f))
            {
                return ((rng.Randf() < 0.55f) ? 4 : 5);
            }
            else
            {
                return ((rng.Randf() < 0.50f) ? 6 : 7);
            }
        }
        else
        {
            if ((r < 0.36f))
            {
                return ((rng.Randf() < 0.60f) ? 0 : 1);
            }
            else if ((r < 0.68f))
            {
                return ((rng.Randf() < 0.55f) ? 4 : 5);
            }
            else if ((r < 0.92f))
            {
                return ((rng.Randf() < 0.50f) ? 6 : 7);
            }
            else
            {
                return ((rng.Randf() < 0.60f) ? 2 : 3);
            }
        }
    }

    public List<GDict> build_tree_data()
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(tree_seed);
        int target_count = (Engine.IsEditorHint() ? editor_tree_count : tree_count);
        if ((!(enable_trees) || (target_count <= 0)))
        {
            _cached_tree_data = new List<GDict>();
            return new List<GDict>();
        }
        string tcache_sig = "";
        string tcache_path = "";
        if (!(Engine.IsEditorHint()))
        {
            tcache_sig = FormatArgs("tr_v3|%d|%d|%d|%.1f|%.1f|%.1f|%s|%s", terrain_seed, tree_seed, target_count, tree_clearing_radius, tree_spawn_radius, tree_min_height, str(enable_cave), str(_webwood_layout));
            tcache_path = Format("user://cache/trees_%s.dat", tcache_sig.Md5Text().Left(12));
            if (FileAccess.FileExists(tcache_path))
            {
                FileAccess f_in = FileAccess.Open(tcache_path, FileAccess.ModeFlags.Read);
                if ((f_in != null))
                {
                    Variant d = f_in.GetVar(false);
                    f_in.Close();
                    if (((d.VariantType == Variant.Type.Dictionary) && (str(DGet(VDict(d), "sig", "")) == tcache_sig)))
                    {
                        List<GDict> typed_t = new List<GDict>();
                        AssignList(typed_t, DGet(VDict(d), "trees", new GArray()));
                        List<GDict> typed_s = new List<GDict>();
                        AssignList(typed_s, DGet(VDict(d), "spider", new GArray()));
                        _cached_tree_data = typed_t;
                        _spider_forest_trees = typed_s;
                        return typed_t;
                    }
                }
            }
        }
        List<GDict> placed_trees = new List<GDict>();
        List<Vector3> placed_positions = new List<Vector3>();
        if (enable_cave)
        {
            float cave_cx = CaveLayout.ORIGIN.X;
            float cave_cz = CaveLayout.ORIGIN.Z;
            float cave_cell = 10.5f;
            float cave_radius = 112.0f;
            int cave_grid_r = (int)(ceil((cave_radius / cave_cell)));
            List<Vector2> cave_candidates = new List<Vector2>();
            for (int gx = -cave_grid_r; gx < (cave_grid_r + 1); gx++)
            {
                for (int gz = -cave_grid_r; gz < (cave_grid_r + 1); gz++)
                {
                    float cx = ((float)(gx) * cave_cell);
                    float cz = ((float)(gz) * cave_cell);
                    float d = sqrt(((cx * cx) + (cz * cz)));
                    if (((d < 14.0f) || (d > cave_radius)))
                    {
                        continue;
                    }
                    cave_candidates.Add(new Vector2((cave_cx + cx), (cave_cz + cz)));
                }
            }
            for (int i = (cave_candidates.Count - 1); i > 0; i += -1)
            {
                int j = rng.RandiRange(0, i);
                Vector2 tmp = cave_candidates[i];
                cave_candidates[i] = cave_candidates[j];
                cave_candidates[j] = tmp;
            }
            int cave_forest_cap = (int)(((float)(target_count) * 0.58f));
            foreach (Vector2 cell_base in cave_candidates)
            {
                if ((placed_trees.Count >= cave_forest_cap))
                {
                    break;
                }
                float jx = (cell_base.X + rng.RandfRange((-cave_cell * 0.40f), (cave_cell * 0.40f)));
                float jz = (cell_base.Y + rng.RandfRange((-cave_cell * 0.40f), (cave_cell * 0.40f)));
                float surf_y = sample_height(jx, jz);
                int arch = _pick_forest_archetype(surf_y, jz, rng, true);
                _try_place_tree(jx, jz, 9.2f, min_tree_normal_y, arch, rng, placed_positions, placed_trees);
            }
        }
        float cell_size = 18.0f;
        int grid_radius = (int)(ceil((tree_spawn_radius / cell_size)));
        List<Vector2> candidates = new List<Vector2>();
        for (int gx = -grid_radius; gx < (grid_radius + 1); gx++)
        {
            for (int gz = -grid_radius; gz < (grid_radius + 1); gz++)
            {
                float cx = ((float)(gx) * cell_size);
                float cz = ((float)(gz) * cell_size);
                float d = sqrt(((cx * cx) + (cz * cz)));
                if (((d > tree_spawn_radius) || (d < tree_clearing_radius)))
                {
                    continue;
                }
                candidates.Add(new Vector2(cx, cz));
            }
        }
        for (int i = (candidates.Count - 1); i > 0; i += -1)
        {
            int j = rng.RandiRange(0, i);
            Vector2 tmp = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = tmp;
        }
        foreach (Vector2 cell_base in candidates)
        {
            if ((placed_trees.Count >= target_count))
            {
                break;
            }
            float jx = (cell_base.X + rng.RandfRange((-cell_size * 0.40f), (cell_size * 0.40f)));
            float jz = (cell_base.Y + rng.RandfRange((-cell_size * 0.40f), (cell_size * 0.40f)));
            float wood_macro = ((_noise.GetNoise2D(((jx * 0.012f) + 120.0f), ((jz * 0.012f) - 90.0f)) * 0.5f) + 0.5f);
            float wood_detail = ((_noise.GetNoise2D(((jx * 0.028f) - 40.0f), ((jz * 0.028f) + 65.0f)) * 0.5f) + 0.5f);
            float glade_path = absf(_noise.GetNoise2D(((jx * 0.016f) + 20.0f), ((jz * 0.016f) - 30.0f)));
            float woodland_density = ((((wood_macro * 0.65f) + (wood_detail * 0.35f))) * smoothstep(0.05f, 0.15f, glade_path));
            if ((woodland_density < 0.32f))
            {
                continue;
            }
            float surf_y = sample_height(jx, jz);
            int arch = _pick_forest_archetype(surf_y, jz, rng, false);
            _try_place_tree(jx, jz, min_tree_spacing, 0.866f, arch, rng, placed_positions, placed_trees);
        }
        RandomNumberGenerator coast_rng = new RandomNumberGenerator();
        coast_rng.Seed = (ulong)((tree_seed + 409));
        Vector2 vc = new Vector2(VillageBuilder.VILLAGE_CENTER.X, VillageBuilder.VILLAGE_CENTER.Z);
        float coast_cell = 13.5f;
        float coast_r = 285.0f;
        int coast_grid = (int)(ceil((coast_r / coast_cell)));
        List<Vector2> coast_candidates = new List<Vector2>();
        for (int gx = -coast_grid; gx < (coast_grid + 1); gx++)
        {
            for (int gz = -coast_grid; gz < (coast_grid + 1); gz++)
            {
                Vector2 off = new Vector2(((float)(gx) * coast_cell), ((float)(gz) * coast_cell));
                float d = off.Length();
                if (((d < 110.0f) || (d > coast_r)))
                {
                    continue;
                }
                coast_candidates.Add((vc + off));
            }
        }
        for (int i = (coast_candidates.Count - 1); i > 0; i += -1)
        {
            int j = coast_rng.RandiRange(0, i);
            Vector2 tmp = coast_candidates[i];
            coast_candidates[i] = coast_candidates[j];
            coast_candidates[j] = tmp;
        }
        int coast_trees_added = 0;
        foreach (Vector2 cell_base in coast_candidates)
        {
            if ((coast_trees_added >= 210))
            {
                break;
            }
            float jx = (cell_base.X + coast_rng.RandfRange((-coast_cell * 0.42f), (coast_cell * 0.42f)));
            float jz = (cell_base.Y + coast_rng.RandfRange((-coast_cell * 0.42f), (coast_cell * 0.42f)));
            float wood_n = ((_noise.GetNoise2D(((jx * 0.011f) - 65.0f), ((jz * 0.011f) + 140.0f)) * 0.5f) + 0.5f);
            if ((wood_n < 0.22f))
            {
                continue;
            }
            float surf_y = sample_height(jx, jz);
            int arch = _pick_forest_archetype(surf_y, jz, coast_rng, false);
            if (_try_place_tree(jx, jz, 9.2f, 0.84f, arch, coast_rng, placed_positions, placed_trees, true, 6.8f))
            {
                coast_trees_added += 1;
            }
        }
        _spider_forest_trees = new List<GDict>();
        RandomNumberGenerator sp_rng = new RandomNumberGenerator();
        sp_rng.Seed = (ulong)((tree_seed + 811));
        Vector2 sp_c = DVec2(_webwood_layout, "center", WorldLandmarks.SPIDER_FOREST_CENTER);
        float sp_f_rad = (float)(DFloat(_webwood_layout, "forest_radius", WorldLandmarks.SPIDER_FOREST_RADIUS));
        float sp_cell = (float)(DFloat(_webwood_layout, "tree_grid_spacing", 8.6f));
        float sp_min_r = (float)(DFloat(_webwood_layout, "tree_min_radius", 10.0f));
        float sp_glade_r = (float)(DFloat(_webwood_layout, "tree_glade_clearance", 11.0f));
        float sp_trail_r = (float)(DFloat(_webwood_layout, "tree_trail_clearance", 3.8f));
        GArray sp_snags = VArr(DGet(_webwood_layout, "snag_offsets", Variant.From(WorldLandmarks.SPIDER_NEST_SNAGS.ToArray())));
        int sp_grid = (int)(ceil((sp_f_rad / sp_cell)));
        List<Vector2> sp_cells = new List<Vector2>();
        for (int gx = -sp_grid; gx < (sp_grid + 1); gx++)
        {
            for (int gz = -sp_grid; gz < (sp_grid + 1); gz++)
            {
                Vector2 off = new Vector2(((float)(gx) * sp_cell), ((float)(gz) * sp_cell));
                float d = off.Length();
                if (((d < sp_min_r) || (d > sp_f_rad)))
                {
                    continue;
                }
                sp_cells.Add((sp_c + off));
            }
        }
        for (int i = (sp_cells.Count - 1); i > 0; i += -1)
        {
            int j = sp_rng.RandiRange(0, i);
            Vector2 tmp = sp_cells[i];
            sp_cells[i] = sp_cells[j];
            sp_cells[j] = tmp;
        }
        Vector2 sp_road_a = DVec2(_webwood_layout, "trail_start", WorldLandmarks.SPIDER_TRAIL_START);
        Vector2 sp_road_b = DVec2(_webwood_layout, "trail_bend", WorldLandmarks.SPIDER_TRAIL_BEND);
        int sp_added = 0;
        foreach (Vector2 cell_base in sp_cells)
        {
            if ((sp_added >= 460))
            {
                break;
            }
            float jx = (cell_base.X + sp_rng.RandfRange((-sp_cell * 0.42f), (sp_cell * 0.42f)));
            float jz = (cell_base.Y + sp_rng.RandfRange((-sp_cell * 0.42f), (sp_cell * 0.42f)));
            Vector2 jv = new Vector2(jx, jz);
            if (((jv.DistanceTo(Geometry2D.GetClosestPointToSegment(jv, sp_road_a, sp_road_b)) < sp_trail_r) || (jv.DistanceTo(Geometry2D.GetClosestPointToSegment(jv, sp_road_b, sp_c)) < sp_trail_r)))
            {
                continue;
            }
            float d_glade = jv.DistanceTo(sp_c);
            if ((d_glade < sp_glade_r))
            {
                continue;
            }
            if (((d_glade < 20.0f) && sp_snags.any((Variant off) => { return (jv.DistanceSquaredTo((sp_c + VVec2(off))) < 12.25f); })))
            {
                continue;
            }
            float tree_probability = ((d_glade > 118.0f) ? 0.38f : (((d_glade > 72.0f) ? 0.76f : 0.97f)));
            if ((sp_rng.Randf() > tree_probability))
            {
                continue;
            }
            float r_pick = sp_rng.Randf();
            int arch = ((r_pick < 0.34f) ? 8 : (((r_pick < 0.68f) ? 2 : (((r_pick < 0.92f) ? 3 : (((d_glade > 44.0f) ? 1 : 2)))))));
            float min_spacing = ((d_glade > 112.0f) ? 8.0f : (((d_glade > 68.0f) ? 6.8f : 5.8f)));
            if (_try_place_tree(jx, jz, min_spacing, 0.77f, arch, sp_rng, placed_positions, placed_trees, true, 6.4f))
            {
                sp_added += 1;
                GDict rec = placed_trees[(placed_trees.Count - 1)];
                if ((d_glade <= 152.0f))
                {
                    _spider_forest_trees.Add(rec);
                }
            }
        }
        RegionalScatterProfile rs_tree = ((regional_scatter != null) ? regional_scatter : new RegionalScatterProfile());
        RandomNumberGenerator wf_rng = new RandomNumberGenerator();
        wf_rng.Seed = (ulong)((tree_seed + 929));
        Vector2 wf_c = WorldLandmarks.WOLF_CRAG_CENTER;
        float wf_cell = maxf(rs_tree.wolf_tree_spacing, 4.0f);
        int wf_grid = (int)(ceil((rs_tree.wolf_tree_radius / wf_cell)));
        List<Vector2> wf_cells = new List<Vector2>();
        for (int gx = -wf_grid; gx < (wf_grid + 1); gx++)
        {
            for (int gz = -wf_grid; gz < (wf_grid + 1); gz++)
            {
                Vector2 off = new Vector2(((float)(gx) * wf_cell), ((float)(gz) * wf_cell));
                float d = off.Length();
                if (((d < 15.0f) || (d > WorldLandmarks.WOLF_GROVE_RADIUS)))
                {
                    continue;
                }
                wf_cells.Add((wf_c + off));
            }
        }
        for (int i = (wf_cells.Count - 1); i > 0; i += -1)
        {
            int j = wf_rng.RandiRange(0, i);
            Vector2 tmp = wf_cells[i];
            wf_cells[i] = wf_cells[j];
            wf_cells[j] = tmp;
        }
        int wf_added = 0;
        foreach (Vector2 cell_base in wf_cells)
        {
            if ((wf_added >= 115))
            {
                break;
            }
            float jx = (cell_base.X + wf_rng.RandfRange((-wf_cell * 0.40f), (wf_cell * 0.40f)));
            float jz = (cell_base.Y + wf_rng.RandfRange((-wf_cell * 0.40f), (wf_cell * 0.40f)));
            float surf_y = sample_height(jx, jz);
            float r_w = wf_rng.Randf();
            int arch = ((r_w < 0.52f) ? 2 : (((r_w < 0.80f) ? 3 : (((r_w < 0.90f) ? 8 : (((r_w < 0.96f) ? 4 : 6)))))));
            if (_try_place_tree(jx, jz, 8.8f, 0.78f, arch, wf_rng, placed_positions, placed_trees, true, 8.0f))
            {
                wf_added += 1;
            }
        }
        RandomNumberGenerator cont_rng = new RandomNumberGenerator();
        cont_rng.Seed = (ulong)((tree_seed + 1103));
        Vector2 rat_ruins_hub = new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f));
        Vector2 sw_bluff_hub = (WorldLandmarks.shipwreck_cove_xz - (new Vector2(cos(atan2(2260.0f, 1060.0f)), sin(atan2(2260.0f, 1060.0f))) * 46.0f));
        GArray biome_hubs = new GArray { new GArray { WorldLandmarks.SKEL_CAVE_MOUTH, 28.0f, 145.0f, 14.5f, 58, -1e9f }, new GArray { rat_ruins_hub, 56.0f, 162.0f, 12.5f, 92, -1e9f }, new GArray { new Vector2(-520.0f, 315.0f), 12.0f, 110.0f, 18.0f, 36, -1e9f }, new GArray { WorldLandmarks.ALPINE_HOTSPRING_CENTER, 20.0f, 185.0f, 11.0f, 145, 22.0f }, new GArray { WorldLandmarks.MESA_OASIS_CENTER, 21.0f, 155.0f, 15.0f, 56, 22.0f }, new GArray { sw_bluff_hub, 22.0f, 145.0f, 14.0f, 56, 6.5f } };
        foreach (Variant hub in biome_hubs)
        {
            Vector2 hc = VVec2(VArr(hub)[0]);
            float r_min = VFloat(VArr(hub)[1]);
            float r_max = VFloat(VArr(hub)[2]);
            float h_cell = VFloat(VArr(hub)[3]);
            int h_cap = VInt(VArr(hub)[4]);
            float h_floor = VFloat(VArr(hub)[5]);
            int h_grid = (int)(ceil((r_max / h_cell)));
            List<Vector2> h_cells = new List<Vector2>();
            for (int gx = -h_grid; gx < (h_grid + 1); gx++)
            {
                for (int gz = -h_grid; gz < (h_grid + 1); gz++)
                {
                    Vector2 off = new Vector2(((float)(gx) * h_cell), ((float)(gz) * h_cell));
                    float d = off.Length();
                    if (((d < r_min) || (d > r_max)))
                    {
                        continue;
                    }
                    h_cells.Add((hc + off));
                }
            }
            for (int i = (h_cells.Count - 1); i > 0; i += -1)
            {
                int j = cont_rng.RandiRange(0, i);
                Vector2 tmp = h_cells[i];
                h_cells[i] = h_cells[j];
                h_cells[j] = tmp;
            }
            int added_h = 0;
            foreach (Vector2 cell_base in h_cells)
            {
                if ((added_h >= h_cap))
                {
                    break;
                }
                float jx = (cell_base.X + cont_rng.RandfRange((-h_cell * 0.42f), (h_cell * 0.42f)));
                float jz = (cell_base.Y + cont_rng.RandfRange((-h_cell * 0.42f), (h_cell * 0.42f)));
                if ((((hc == WorldLandmarks.SKEL_CAVE_MOUTH) && (absf((jx - hc.X)) < 18.0f)) && (jz > 322.0f)))
                {
                    continue;
                }
                if (((((hc == rat_ruins_hub) && (absf((jx - hc.X)) < 16.0f)) && (jz > 409.0f)) && (jz < 525.0f)))
                {
                    continue;
                }
                if ((hc == WorldLandmarks.ALPINE_HOTSPRING_CENTER))
                {
                    Vector2 rel_h = new Vector2((jx - hc.X), (jz - hc.Y));
                    if (((rel_h.Dot(new Vector2(0.7071f, 0.7071f)) > 6.0f) && (absf(rel_h.Dot(new Vector2(-0.7071f, 0.7071f))) < 20.0f)))
                    {
                        continue;
                    }
                }
                if ((hc == WorldLandmarks.MESA_OASIS_CENTER))
                {
                    Vector2 rel_m = new Vector2((jx - hc.X), (jz - hc.Y));
                    if ((((rel_m.X > 6.0f) && (rel_m.Y > 4.0f)) && (absf((rel_m.X - rel_m.Y)) < 22.0f)))
                    {
                        continue;
                    }
                }
                float surf_y = sample_height(jx, jz);
                if (((hc == rat_ruins_hub) && (surf_y < (WorldLandmarks.RAT_SWAMP_WATER_Y - 0.28f))))
                {
                    continue;
                }
                if (((h_floor > -1e8f) && (surf_y < h_floor)))
                {
                    continue;
                }
                float grove_n = ((_noise.GetNoise2D(((jx * 0.015f) + 75.0f), ((jz * 0.015f) - 40.0f)) * 0.5f) + 0.5f);
                float min_grove = ((hc == rat_ruins_hub) ? 0.26f : (((hc == WorldLandmarks.ALPINE_HOTSPRING_CENTER) ? 0.22f : (((hc == WorldLandmarks.MESA_OASIS_CENTER) ? 0.30f : 0.30f)))));
                if ((grove_n < min_grove))
                {
                    continue;
                }
                float r_p = cont_rng.Randf();
                int arch = ((r_p < 0.45f) ? 2 : (((r_p < 0.72f) ? 3 : (((r_p < 0.85f) ? 8 : (((r_p < 0.94f) ? 1 : 4)))))));
                if ((hc == rat_ruins_hub))
                {
                    arch = ((r_p < 0.40f) ? 8 : (((r_p < 0.68f) ? 0 : (((r_p < 0.88f) ? 1 : (((r_p < 0.95f) ? 4 : 6)))))));
                }
                else if ((hc == WorldLandmarks.MESA_OASIS_CENTER))
                {
                    arch = ((r_p < 0.36f) ? 8 : (((r_p < 0.70f) ? 0 : 1)));
                }
                else if ((hc == sw_bluff_hub))
                {
                    arch = ((r_p < 0.42f) ? 0 : (((r_p < 0.72f) ? 1 : 2)));
                }
                float norm_req = ((hc == WorldLandmarks.ALPINE_HOTSPRING_CENTER) ? 0.66f : (((hc == WorldLandmarks.MESA_OASIS_CENTER) ? 0.72f : 0.78f)));
                if (_try_place_tree(jx, jz, ((hc == WorldLandmarks.ALPINE_HOTSPRING_CENTER) ? 9.0f : 10.5f), norm_req, arch, cont_rng, placed_positions, placed_trees, true, h_floor))
                {
                    added_h += 1;
                }
            }
        }
        _cached_tree_data = placed_trees;
        if ((!(Engine.IsEditorHint()) && !(string.IsNullOrEmpty(tcache_path))))
        {
            string dir_abs = ProjectSettings.GlobalizePath(tcache_path.GetBaseDir());
            DirAccess.MakeDirRecursiveAbsolute(dir_abs);
            if (DirAccess.DirExistsAbsolute(dir_abs))
            {
                FileAccess f_out = FileAccess.Open(tcache_path, FileAccess.ModeFlags.Write);
                if ((f_out != null))
                {
                    f_out.StoreVar(new GDict { { "sig", tcache_sig }, { "trees", ToGArray(placed_trees) }, { "spider", ToGArray(_spider_forest_trees) } }, false);
                    f_out.Close();
                }
            }
        }
        return placed_trees;
    }

    public void _build_trees(Node3D trees_node)
    {
        List<MultiMeshInstance3D> mm_nodes = new List<MultiMeshInstance3D>();
        foreach (Variant node_name in TREE_NODE_NAMES)
        {
            MultiMeshInstance3D mm_node = (trees_node.GetNodeOrNull(new NodePath(VStr(node_name))) as MultiMeshInstance3D);
            if ((mm_node == null))
            {
                mm_node = new MultiMeshInstance3D();
                mm_node.Name = new StringName(VStr(node_name));
                trees_node.AddChild(mm_node);
            }
            mm_nodes.Add(mm_node);
        }
        if ((Engine.IsEditorHint() && !(preview_trees_in_editor)))
        {
            foreach (MultiMeshInstance3D n in mm_nodes)
            {
                n.Multimesh = null;
            }
            Node existing_tc = trees_node.GetNodeOrNull("TrunkColliders");
            if ((existing_tc != null))
            {
                existing_tc.QueueFree();
            }
            return;
        }
        StaticBody3D colliders_node = (trees_node.GetNodeOrNull("TrunkColliders") as StaticBody3D);
        if ((colliders_node == null))
        {
            colliders_node = new StaticBody3D();
            colliders_node.Name = "TrunkColliders";
            colliders_node.CollisionLayer = (uint)(4);
            colliders_node.CollisionMask = (uint)(0);
            CollisionShape3D ph_cs = new CollisionShape3D();
            BoxShape3D ph_box = new BoxShape3D();
            ph_box.Size = new Vector3(0.01f, 0.01f, 0.01f);
            ph_cs.Shape = ph_box;
            ph_cs.Disabled = true;
            colliders_node.AddChild(ph_cs);
            trees_node.AddChild(colliders_node);
        }
        else
        {
            colliders_node.CollisionLayer = (uint)(4);
        }
        List<GDict> tree_data = build_tree_data();
        List<GArray> grouped_xforms = new List<GArray>();
        for (int _i = 0; _i < TREE_ASSET_PATHS.Count; _i++)
        {
            grouped_xforms.Add(new GArray());
        }
        foreach (GDict t in tree_data)
        {
            int arch = VInt(t["archetype"]);
            if (((arch >= 0) && (arch < grouped_xforms.Count)))
            {
                grouped_xforms[arch].Add(t["transform"]);
            }
        }
        float vis_3d = 115.0f;
        float vis_impostor = 420.0f;
        if (!(Engine.IsEditorHint()))
        {
            SlimeSettings settings_t = SlimeSettings.get_or_create();
            if ((settings_t != null))
            {
                int q_idx_t = clampi(VInt(settings_t.get_value("graphics", "quality_preset", 0)), 0, (SlimeSettings.QUALITY_PRESETS.Count - 1));
                GDict preset_t = SlimeSettings.QUALITY_PRESETS[q_idx_t];
                vis_3d = (float)(DFloat(preset_t, "vis_trees_3d", 115.0f));
                vis_impostor = (float)(DFloat(preset_t, "vis_trees", 420.0f));
            }
        }
        for (int a = 0; a < TREE_ASSET_PATHS.Count; a++)
        {
            MultiMeshInstance3D node = mm_nodes[a];
            Mesh mesh = _get_tree_mesh(a);
            foreach (Node ch in node.GetChildren())
            {
                if (ch.Name.ToString().StartsWith("ImpostorChunk_"))
                {
                    node.RemoveChild(ch);
                    ch.QueueFree();
                }
            }
            _build_chunked_multimeshes(node, mesh, grouped_xforms[a], vis_3d, 10.0f, GeometryInstance3D.ShadowCastingSetting.On, null, 72.0f, 12.0f, "Chunk_", 0.0f, 0.0f);
        }
        MultiMeshInstance3D imp_holder = (trees_node.GetNodeOrNull("ImpostorForest") as MultiMeshInstance3D);
        if ((imp_holder == null))
        {
            imp_holder = new MultiMeshInstance3D();
            imp_holder.Name = "ImpostorForest";
            trees_node.AddChild(imp_holder);
        }
        Mesh imp_mesh = _get_merged_tree_impostor_mesh();
        if ((imp_mesh != null))
        {
            List<Transform3D> all_imp_xforms = new List<Transform3D>();
            List<Color> all_imp_custom = new List<Color>();
            foreach (GDict t in tree_data)
            {
                int arch = VInt(t["archetype"]);
                if (((arch < 0) || (arch >= TREE_ASSET_PATHS.Count)))
                {
                    continue;
                }
                Vector3 dims = _get_tree_impostor_dims(arch);
                all_imp_xforms.Add(VTransform3D(t["transform"]));
                all_imp_custom.Add(new Color((float)(arch), dims.X, dims.Y, dims.Z));
            }
            _build_chunked_multimeshes(imp_holder, imp_mesh, ToGArray(all_imp_xforms), vis_impostor, 25.0f, GeometryInstance3D.ShadowCastingSetting.Off, null, 72.0f, 12.0f, "ImpostorChunk_", vis_3d, 10.0f, ToGArray(all_imp_custom));
        }
        _collect_tree_chunks(trees_node);
        _update_tree_shadow_cull(new Vector3(_grass_center.X, 22.0f, _grass_center.Y));
        if ((colliders_node != null))
        {
            Rid body_rid = colliders_node.GetRid();
            int base_shape_idx = 0;
            foreach (Node c in colliders_node.GetChildren())
            {
                if ((c is CollisionShape3D))
                {
                    base_shape_idx += 1;
                }
            }
            if ((base_shape_idx == 0))
            {
                PhysicsServer3D.BodyClearShapes(body_rid);
            }
            _tree_collider_shapes.Clear();
            _tree_trunk_body_rid = body_rid;
            if (!(Engine.IsEditorHint()))
            {
                for (int t_idx = 0; t_idx < tree_data.Count; t_idx++)
                {
                    GDict t = tree_data[t_idx];
                    float sy = VFloat(t["scale_y"]);
                    float sxz = VFloat(t["scale_xz"]);
                    Vector3 pos = VVec3(t["position"]);
                    t["shape_idx"] = (base_shape_idx + (t_idx * 2));
                    CylinderShape3D cyl_base = new CylinderShape3D();
                    cyl_base.Radius = (0.90f * sxz);
                    cyl_base.Height = (1.6f * sy);
                    _tree_collider_shapes.Add(cyl_base);
                    PhysicsServer3D.BodyAddShape(body_rid, cyl_base.GetRid(), new Transform3D(Basis.Identity, (pos + new Vector3(0.0f, (0.8f * sy), 0.0f))));
                    CylinderShape3D cyl_trunk = new CylinderShape3D();
                    cyl_trunk.Radius = (0.60f * sxz);
                    cyl_trunk.Height = (6.5f * sy);
                    _tree_collider_shapes.Add(cyl_trunk);
                    PhysicsServer3D.BodyAddShape(body_rid, cyl_trunk.GetRid(), new Transform3D(Basis.Identity, (pos + new Vector3(0.0f, (3.25f * sy), 0.0f))));
                }
            }
        }
    }

    public void _ensure_tree_eat_grid()
    {
        if (_tree_eat_grid_built)
        {
            return;
        }
        _tree_eat_grid_built = true;
        _tree_eat_grid.Clear();
        for (int i = 0; i < _cached_tree_data.Count; i++)
        {
            GDict t = _cached_tree_data[i];
            Vector3 pos = VVec3(t["position"]);
            Vector2I cell = new Vector2I((int)(floor((pos.X / 32.0f))), (int)(floor((pos.Z / 32.0f))));
            if (!(_tree_eat_grid.ContainsKey(cell)))
            {
                _tree_eat_grid[cell] = new GArray();
            }
            (VArr(_tree_eat_grid[cell])).Add(i);
        }
    }

    public void _hide_tree_multimesh_instance(Vector3 tree_pos, int arch)
    {
        Node trees_node = GetNodeOrNull("Trees");
        if ((trees_node == null))
        {
            return;
        }
        if (((arch < 0) || (arch >= TREE_NODE_NAMES.Count)))
        {
            return;
        }
        Node type_node = trees_node.GetNodeOrNull(new NodePath(VStr(TREE_NODE_NAMES[arch])));
        if ((type_node == null))
        {
            return;
        }
        Transform3D zero_xf = new Transform3D(Basis.Identity.Scaled(Vector3.Zero), new Vector3(0.0f, -9999.0f, 0.0f));
        foreach (Node ch in type_node.GetChildren())
        {
            if (((ch is MultiMeshInstance3D) && ((MultiMeshInstance3D)ch).Name.ToString().StartsWith("Chunk_")))
            {
                MultiMeshInstance3D mmi = (((MultiMeshInstance3D)ch) as MultiMeshInstance3D);
                MultiMesh mm = mmi.Multimesh;
                if ((mm == null))
                {
                    continue;
                }
                for (int idx = 0; idx < mm.InstanceCount; idx++)
                {
                    Transform3D xf = mm.GetInstanceTransform(idx);
                    Vector3 world_o = (mmi.Position + xf.Origin);
                    if (((absf((world_o.X - tree_pos.X)) < 0.08f) && (absf((world_o.Z - tree_pos.Z)) < 0.08f)))
                    {
                        mm.SetInstanceTransform(idx, zero_xf);
                        break;
                    }
                }
            }
        }
        Node imp_holder = trees_node.GetNodeOrNull("ImpostorForest");
        if ((imp_holder != null))
        {
            foreach (Node ch in imp_holder.GetChildren())
            {
                if (((ch is MultiMeshInstance3D) && ((MultiMeshInstance3D)ch).Name.ToString().StartsWith("ImpostorChunk_")))
                {
                    MultiMeshInstance3D mmi = (((MultiMeshInstance3D)ch) as MultiMeshInstance3D);
                    MultiMesh mm = mmi.Multimesh;
                    if ((mm == null))
                    {
                        continue;
                    }
                    for (int idx = 0; idx < mm.InstanceCount; idx++)
                    {
                        Transform3D xf = mm.GetInstanceTransform(idx);
                        Vector3 world_o = (mmi.Position + xf.Origin);
                        if (((absf((world_o.X - tree_pos.X)) < 0.08f) && (absf((world_o.Z - tree_pos.Z)) < 0.08f)))
                        {
                            mm.SetInstanceTransform(idx, zero_xf);
                            return;
                        }
                    }
                }
            }
        }
    }

    public int try_eat_nearby_trees(Node3D slime, Node props_sys)
    {
        if (((slime == null) || !(is_instance_valid(slime))))
        {
            return 0;
        }
        float sl_scale = VFloat(slime.Get("slime_scale"));
        if ((sl_scale < 1.65f))
        {
            return 0;
        }
        _ensure_tree_eat_grid();
        Vector3 sp = slime.GlobalPosition;
        float sl_vol = VFloat(slime.Call("get_volume"));
        float sl_h = (2.55f * sl_scale);
        float vis_r = ((2.0f * sl_scale) * 1.15f);
        float reach = (vis_r + 1.4f);
        Vector2I c0 = new Vector2I((int)(floor((sp.X / 32.0f))), (int)(floor((sp.Z / 32.0f))));
        int span = ((int)(ceil((reach / 32.0f))) + 1);
        int eaten_now = 0;
        for (int dx = -span; dx < (span + 1); dx++)
        {
            for (int dz = -span; dz < (span + 1); dz++)
            {
                Variant bucket = DGet(_tree_eat_grid, new Vector2I((c0.X + dx), (c0.Y + dz)));
                if ((bucket.VariantType == Variant.Type.Nil))
                {
                    continue;
                }
                foreach (Variant ti in (VArr(bucket)))
                {
                    GDict t = _cached_tree_data[VInt(ti)];
                    if (DBool(t, "eaten", false))
                    {
                        continue;
                    }
                    Vector3 tpos = VVec3(t["position"]);
                    if ((new Vector2((tpos.X - sp.X), (tpos.Z - sp.Z)).Length() > reach))
                    {
                        continue;
                    }
                    float sy = VFloat(t["scale_y"]);
                    float sxz = VFloat(t["scale_xz"]);
                    float tree_vol = (((14.0f * sxz) * sxz) * sy);
                    if (((sl_vol < (tree_vol / 0.85f)) || (sl_h < (2.6f * sy))))
                    {
                        continue;
                    }
                    t["eaten"] = true;
                    if ((VBool(_tree_trunk_body_rid.is_valid()) && t.ContainsKey("shape_idx")))
                    {
                        int sidx = VInt(t["shape_idx"]);
                        PhysicsServer3D.BodySetShapeDisabled(_tree_trunk_body_rid, sidx, true);
                        PhysicsServer3D.BodySetShapeDisabled(_tree_trunk_body_rid, (sidx + 1), true);
                    }
                    int arch = VInt(t["archetype"]);
                    _hide_tree_multimesh_instance(tpos, arch);
                    if (((props_sys != null) && props_sys.HasMethod("spawn_transient_eat_visual")))
                    {
                        props_sys.Call("spawn_transient_eat_visual", _get_tree_mesh(arch), t["transform"], slime);
                    }
                    if (((props_sys != null) && props_sys.HasMethod("record_external_eat")))
                    {
                        props_sys.Call("record_external_eat", 1);
                    }
                    if (slime.HasMethod("add_volume"))
                    {
                        slime.Call("add_volume", tree_vol);
                    }
                    eaten_now += 1;
                }
            }
        }
        return eaten_now;
    }
    public static readonly GArray ROCK_ASSET_PATHS = new GArray { "res://assets/nature/Rock_Medium_1.gltf", "res://assets/nature/Rock_Medium_2.gltf" };
    public List<Mesh> _cached_rock_meshes = new List<Mesh>();
    public List<ConvexPolygonShape3D> _cached_rock_convex_shapes = new List<ConvexPolygonShape3D>();
    public List<Shape3D> _tree_collider_shapes = new List<Shape3D>();
    public List<Shape3D> _rock_collider_shapes = new List<Shape3D>();

    public ConvexPolygonShape3D _get_rock_convex_shape(int archetype)
    {
        if ((_cached_rock_convex_shapes.Count == 0))
        {
            for (int i = 0; i < ROCK_ASSET_PATHS.Count; i++)
            {
                Mesh m = _get_rock_mesh(i);
                if ((m != null))
                {
                    ConvexPolygonShape3D conv = m.CreateConvexShape(true, true);
                    _cached_rock_convex_shapes.Add(conv);
                }
                else
                {
                    _cached_rock_convex_shapes.Add(null);
                }
            }
        }
        if (((archetype >= 0) && (archetype < _cached_rock_convex_shapes.Count)))
        {
            return _cached_rock_convex_shapes[archetype];
        }
        return null;
    }

    public Mesh _get_rock_mesh(int archetype)
    {
        if ((_cached_rock_meshes.Count == 0))
        {
            Texture2D rock_tex = GD.Load<Texture2D>("res://assets/nature/Rocks_Diffuse.png");
            StandardMaterial3D rock_mat = new StandardMaterial3D();
            rock_mat.AlbedoTexture = rock_tex;
            rock_mat.Roughness = 0.94f;
            rock_mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
            rock_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
            for (int i = 0; i < ROCK_ASSET_PATHS.Count; i++)
            {
                string path = VStr(ROCK_ASSET_PATHS[i]);
                PackedScene sc = GD.Load<PackedScene>(path);
                if ((sc != null))
                {
                    Node inst = sc.Instantiate();
                    Mesh found_mesh = null;
                    foreach (Node c in inst.GetChildren())
                    {
                        if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                        {
                            found_mesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                            break;
                        }
                    }
                    inst.Free();
                    if ((found_mesh != null))
                    {
                        found_mesh.SurfaceSetMaterial(0, rock_mat);
                    }
                    _cached_rock_meshes.Add(found_mesh);
                }
                else
                {
                    _cached_rock_meshes.Add(null);
                }
            }
        }
        if (((archetype >= 0) && (archetype < _cached_rock_meshes.Count)))
        {
            return _cached_rock_meshes[archetype];
        }
        return null;
    }

    public List<GDict> build_rock_data()
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(rock_seed);
        int target_count = (Engine.IsEditorHint() ? editor_rock_count : rock_count);
        if ((!(enable_rocks) || (target_count <= 0)))
        {
            return new List<GDict>();
        }
        string rcache_sig = "";
        string rcache_path = "";
        if (!(Engine.IsEditorHint()))
        {
            rcache_sig = FormatArgs("rk_v1|%d|%d|%d|%.1f|%s|%s", terrain_seed, rock_seed, target_count, rock_spawn_radius, str(enable_cave), str(_webwood_layout));
            rcache_path = Format("user://cache/rocks_%s.dat", rcache_sig.Md5Text().Left(12));
            if (FileAccess.FileExists(rcache_path))
            {
                FileAccess f_in = FileAccess.Open(rcache_path, FileAccess.ModeFlags.Read);
                if ((f_in != null))
                {
                    Variant d = f_in.GetVar(false);
                    f_in.Close();
                    if (((d.VariantType == Variant.Type.Dictionary) && (str(DGet(VDict(d), "sig", "")) == rcache_sig)))
                    {
                        List<GDict> typed_r = new List<GDict>();
                        AssignList(typed_r, DGet(VDict(d), "rocks", new GArray()));
                        return typed_r;
                    }
                }
            }
        }
        List<GDict> tree_data = (!((_cached_tree_data.Count == 0)) ? _cached_tree_data : build_tree_data());
        List<Vector3> tree_positions = new List<Vector3>();
        foreach (GDict t in tree_data)
        {
            tree_positions.Add(VVec3(t["position"]));
        }
        List<GDict> placed_rocks = new List<GDict>();
        float cell_size = 12.0f;
        int grid_radius = (int)(ceil((rock_spawn_radius / cell_size)));
        List<Vector2I> candidate_cells = new List<Vector2I>();
        for (int gx = -grid_radius; gx < (grid_radius + 1); gx++)
        {
            for (int gz = -grid_radius; gz < (grid_radius + 1); gz++)
            {
                float d = new Vector2((gx * cell_size), (gz * cell_size)).Length();
                if (((d > rock_spawn_radius) || (d < rock_clearing_radius)))
                {
                    continue;
                }
                candidate_cells.Add(new Vector2I(gx, gz));
            }
        }
        for (int i = (candidate_cells.Count - 1); i > 0; i += -1)
        {
            int j = rng.RandiRange(0, i);
            Vector2I tmp = candidate_cells[i];
            candidate_cells[i] = candidate_cells[j];
            candidate_cells[j] = tmp;
        }
        foreach (Vector2I cell in candidate_cells)
        {
            if ((placed_rocks.Count >= target_count))
            {
                break;
            }
            float ox = rng.RandfRange((-cell_size * 0.45f), (cell_size * 0.45f));
            float oz = rng.RandfRange((-cell_size * 0.45f), (cell_size * 0.45f));
            float x = ((cell.X * cell_size) + ox);
            float z = ((cell.Y * cell_size) + oz);
            float dist = new Vector2(x, z).Length();
            if (((dist < rock_clearing_radius) || (dist > rock_spawn_radius)))
            {
                continue;
            }
            if ((enable_cave && ((CaveSystem.is_in_portal_scatter_exclusion(x, z, false) || is_point_in_cave_cutout(x, z)))))
            {
                continue;
            }
            if (VillageBuilder.is_in_village_exclusion(x, z, false))
            {
                continue;
            }
            if (WorldLandmarks.is_in_landmark_exclusion(x, z, false))
            {
                continue;
            }
            Vector4 surf = sample_surface_exact(x, z);
            float y = surf.W;
            Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
            if (((y < rock_min_height) || (y > rock_max_height)))
            {
                continue;
            }
            if ((normal.Y < min_rock_normal_y))
            {
                continue;
            }
            float ridge_val = (1.0f - absf(_noise.GetNoise2D(((x * 0.015f) + 40.0f), ((z * 0.015f) - 70.0f))));
            bool is_steep = (normal.Y <= 0.94f);
            bool is_ridge = (ridge_val >= 0.62f);
            if (!(((is_steep || is_ridge))))
            {
                continue;
            }
            bool collides_with_tree = false;
            foreach (Vector3 tp in tree_positions)
            {
                float tdx = (tp.X - x);
                float tdz = (tp.Z - z);
                if (((((tdx * tdx) + (tdz * tdz))) < 30.25f))
                {
                    collides_with_tree = true;
                    break;
                }
            }
            if (collides_with_tree)
            {
                continue;
            }
            bool too_close = false;
            foreach (GDict rk in placed_rocks)
            {
                float dx = (VVec3(rk["position"]).X - x);
                float dz = (VVec3(rk["position"]).Z - z);
                if (((((dx * dx) + (dz * dz))) < ((min_rock_spacing * min_rock_spacing))))
                {
                    too_close = true;
                    break;
                }
            }
            if (too_close)
            {
                continue;
            }
            int archetype = rng.RandiRange(0, 1);
            float scale_factor = rng.RandfRange(1.5f, 3.2f);
            float sxz = scale_factor;
            float sy = (scale_factor * rng.RandfRange(0.85f, 1.2f));
            float yaw = rng.RandfRange(0.0f, TAU);
            float pitch = rng.RandfRange(-0.12f, 0.12f);
            float roll = rng.RandfRange(-0.12f, 0.12f);
            Vector3 pos = new Vector3(x, (y - (0.18f * sy)), z);
            Vector3 up = (((Vector3.Up * 0.60f) + (normal * 0.40f))).Normalized();
            Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
            Vector3 right = up.Cross(fwd).Normalized();
            fwd = right.Cross(up).Normalized();
            Basis basis = new Basis((right * sxz), (up * sy), (fwd * sxz));
            basis = basis.Rotated(right, pitch).Rotated(fwd, roll);
            Transform3D t = new Transform3D(basis, pos);
            placed_rocks.Add(new GDict { { "archetype", archetype }, { "position", pos }, { "scale_xz", sxz }, { "scale_y", sy }, { "transform", t } });
        }
        RandomNumberGenerator coast_rock_rng = new RandomNumberGenerator();
        coast_rock_rng.Seed = (ulong)((rock_seed + 733));
        Vector2 vc_r = new Vector2(VillageBuilder.VILLAGE_CENTER.X, VillageBuilder.VILLAGE_CENTER.Z);
        float cr_cell = 11.5f;
        float cr_max = 295.0f;
        int cr_grid = (int)(ceil((cr_max / cr_cell)));
        List<Vector2> cr_cells = new List<Vector2>();
        for (int gx = -cr_grid; gx < (cr_grid + 1); gx++)
        {
            for (int gz = -cr_grid; gz < (cr_grid + 1); gz++)
            {
                Vector2 off = new Vector2(((float)(gx) * cr_cell), ((float)(gz) * cr_cell));
                float d = off.Length();
                if (((d < 110.0f) || (d > cr_max)))
                {
                    continue;
                }
                cr_cells.Add((vc_r + off));
            }
        }
        for (int i = (cr_cells.Count - 1); i > 0; i += -1)
        {
            int j = coast_rock_rng.RandiRange(0, i);
            Vector2 tmp = cr_cells[i];
            cr_cells[i] = cr_cells[j];
            cr_cells[j] = tmp;
        }
        int coast_rocks_added = 0;
        foreach (Vector2 cell_w in cr_cells)
        {
            if ((coast_rocks_added >= 130))
            {
                break;
            }
            float x = (cell_w.X + coast_rock_rng.RandfRange((-cr_cell * 0.45f), (cr_cell * 0.45f)));
            float z = (cell_w.Y + coast_rock_rng.RandfRange((-cr_cell * 0.45f), (cr_cell * 0.45f)));
            if (VillageBuilder.is_in_village_exclusion(x, z, false))
            {
                continue;
            }
            if (WorldLandmarks.is_in_landmark_exclusion(x, z, false))
            {
                continue;
            }
            Vector4 surf = sample_surface_exact(x, z);
            float y = surf.W;
            Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
            if ((((y < -0.5f) || (y > 55.0f)) || (normal.Y < 0.45f)))
            {
                continue;
            }
            bool is_shore_boulder = ((y < 8.5f) && (coast_rock_rng.Randf() < 0.65f));
            bool is_hill_outcrop = ((y >= 8.5f) && (((normal.Y <= 0.94f) || (((1.0f - absf(_noise.GetNoise2D(((x * 0.014f) + 30.0f), ((z * 0.014f) - 50.0f))))) >= 0.62f))));
            if (!(((is_shore_boulder || is_hill_outcrop))))
            {
                continue;
            }
            bool hits_tree = false;
            foreach (Vector3 tp in tree_positions)
            {
                float tdx = (tp.X - x);
                float tdz = (tp.Z - z);
                if ((((tdx * tdx) + (tdz * tdz)) < 30.25f))
                {
                    hits_tree = true;
                    break;
                }
            }
            if (hits_tree)
            {
                continue;
            }
            bool too_close = false;
            foreach (GDict rk in placed_rocks)
            {
                float dx = (VVec3(rk["position"]).X - x);
                float dz = (VVec3(rk["position"]).Z - z);
                if ((((dx * dx) + (dz * dz)) < 144.0f))
                {
                    too_close = true;
                    break;
                }
            }
            if (too_close)
            {
                continue;
            }
            int archetype = coast_rock_rng.RandiRange(0, 1);
            float scale_factor = ((y < 6.0f) ? coast_rock_rng.RandfRange(1.6f, 3.6f) : coast_rock_rng.RandfRange(1.4f, 2.8f));
            float sxz = scale_factor;
            float sy = (scale_factor * coast_rock_rng.RandfRange(0.75f, 1.15f));
            float yaw = coast_rock_rng.RandfRange(0.0f, TAU);
            float pitch = coast_rock_rng.RandfRange(-0.14f, 0.14f);
            float roll = coast_rock_rng.RandfRange(-0.14f, 0.14f);
            Vector3 pos = new Vector3(x, (y - (0.24f * sy)), z);
            Vector3 up = (((Vector3.Up * 0.65f) + (normal * 0.35f))).Normalized();
            Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
            Vector3 right = up.Cross(fwd).Normalized();
            fwd = right.Cross(up).Normalized();
            Basis basis = new Basis((right * sxz), (up * sy), (fwd * sxz)).Rotated(right, pitch).Rotated(fwd, roll);
            placed_rocks.Add(new GDict { { "archetype", archetype }, { "position", pos }, { "scale_xz", sxz }, { "scale_y", sy }, { "transform", new Transform3D(basis, pos) } });
            coast_rocks_added += 1;
        }
        RandomNumberGenerator high_rock_rng = new RandomNumberGenerator();
        high_rock_rng.Seed = (ulong)((rock_seed + 977));
        GArray rock_hubs = new GArray { new GArray { WorldLandmarks.WOLF_CRAG_CENTER, 22.0f, 125.0f, 13.0f, 56 }, new GArray { new Vector2(WorldLandmarks.RAT_WARREN_MOUTH.X, (WorldLandmarks.RAT_WARREN_MOUTH.Y + 44.0f)), 56.0f, 150.0f, 14.5f, 38 }, new GArray { WorldLandmarks.SPIDER_FOREST_CENTER, 24.0f, 158.0f, 16.0f, 42 }, new GArray { WorldLandmarks.SKEL_CAVE_MOUTH, 30.0f, 120.0f, 16.0f, 28 } };
        foreach (Variant rhub in rock_hubs)
        {
            Vector2 hc = VVec2(VArr(rhub)[0]);
            float r_min = VFloat(VArr(rhub)[1]);
            float r_max = VFloat(VArr(rhub)[2]);
            float r_cell = VFloat(VArr(rhub)[3]);
            int r_cap = VInt(VArr(rhub)[4]);
            int r_grid = (int)(ceil((r_max / r_cell)));
            List<Vector2> cells_h = new List<Vector2>();
            for (int gx = -r_grid; gx < (r_grid + 1); gx++)
            {
                for (int gz = -r_grid; gz < (r_grid + 1); gz++)
                {
                    Vector2 off = new Vector2(((float)(gx) * r_cell), ((float)(gz) * r_cell));
                    float d = off.Length();
                    if (((d < r_min) || (d > r_max)))
                    {
                        continue;
                    }
                    cells_h.Add((hc + off));
                }
            }
            for (int i = (cells_h.Count - 1); i > 0; i += -1)
            {
                int j = high_rock_rng.RandiRange(0, i);
                Vector2 tmp = cells_h[i];
                cells_h[i] = cells_h[j];
                cells_h[j] = tmp;
            }
            int added_r = 0;
            foreach (Vector2 cell_w in cells_h)
            {
                if ((added_r >= r_cap))
                {
                    break;
                }
                float x = (cell_w.X + high_rock_rng.RandfRange((-r_cell * 0.42f), (r_cell * 0.42f)));
                float z = (cell_w.Y + high_rock_rng.RandfRange((-r_cell * 0.42f), (r_cell * 0.42f)));
                if (WorldLandmarks.is_in_landmark_exclusion(x, z, false))
                {
                    continue;
                }
                Vector4 surf = sample_surface_exact(x, z);
                float y = surf.W;
                Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
                if ((((y < 6.0f) || (y > 135.0f)) || (normal.Y < 0.44f)))
                {
                    continue;
                }
                float ridge_n = (1.0f - absf(_noise.GetNoise2D(((x * 0.015f) + 40.0f), ((z * 0.015f) - 70.0f))));
                if (((normal.Y > 0.94f) && (ridge_n < 0.56f)))
                {
                    continue;
                }
                bool hits_tree = false;
                foreach (Vector3 tp in tree_positions)
                {
                    float tdx = (tp.X - x);
                    float tdz = (tp.Z - z);
                    if ((((tdx * tdx) + (tdz * tdz)) < 30.25f))
                    {
                        hits_tree = true;
                        break;
                    }
                }
                if (hits_tree)
                {
                    continue;
                }
                bool too_close = false;
                foreach (GDict rk in placed_rocks)
                {
                    float dx = (VVec3(rk["position"]).X - x);
                    float dz = (VVec3(rk["position"]).Z - z);
                    if ((((dx * dx) + (dz * dz)) < 100.0f))
                    {
                        too_close = true;
                        break;
                    }
                }
                if (too_close)
                {
                    continue;
                }
                int archetype = high_rock_rng.RandiRange(0, 1);
                float scale_factor = high_rock_rng.RandfRange(1.6f, 3.2f);
                float sxz = scale_factor;
                float sy = (scale_factor * high_rock_rng.RandfRange(0.75f, 1.18f));
                float yaw = high_rock_rng.RandfRange(0.0f, TAU);
                Vector3 pos = new Vector3(x, (y - (0.24f * sy)), z);
                Vector3 up = (((Vector3.Up * 0.65f) + (normal * 0.35f))).Normalized();
                Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
                Vector3 right = up.Cross(fwd).Normalized();
                fwd = right.Cross(up).Normalized();
                Basis basis = new Basis((right * sxz), (up * sy), (fwd * sxz));
                placed_rocks.Add(new GDict { { "archetype", archetype }, { "position", pos }, { "scale_xz", sxz }, { "scale_y", sy }, { "transform", new Transform3D(basis, pos) } });
                added_r += 1;
            }
        }
        if ((!(Engine.IsEditorHint()) && !(string.IsNullOrEmpty(rcache_path))))
        {
            string dir_abs = ProjectSettings.GlobalizePath(rcache_path.GetBaseDir());
            DirAccess.MakeDirRecursiveAbsolute(dir_abs);
            if (DirAccess.DirExistsAbsolute(dir_abs))
            {
                FileAccess f_out = FileAccess.Open(rcache_path, FileAccess.ModeFlags.Write);
                if ((f_out != null))
                {
                    f_out.StoreVar(new GDict { { "sig", rcache_sig }, { "rocks", ToGArray(placed_rocks) } }, false);
                    f_out.Close();
                }
            }
        }
        return placed_rocks;
    }

    public void _build_rocks(Node3D rocks_node)
    {
        MultiMeshInstance3D rock1_node = (rocks_node.GetNodeOrNull("Rock1") as MultiMeshInstance3D);
        MultiMeshInstance3D rock2_node = (rocks_node.GetNodeOrNull("Rock2") as MultiMeshInstance3D);
        StaticBody3D colliders_node = (rocks_node.GetNodeOrNull("RockColliders") as StaticBody3D);
        if ((rock1_node == null))
        {
            rock1_node = new MultiMeshInstance3D();
            rock1_node.Name = "Rock1";
            rocks_node.AddChild(rock1_node);
        }
        if ((rock2_node == null))
        {
            rock2_node = new MultiMeshInstance3D();
            rock2_node.Name = "Rock2";
            rocks_node.AddChild(rock2_node);
        }
        if ((Engine.IsEditorHint() && !(preview_rocks_in_editor)))
        {
            if ((rock1_node != null))
            {
                rock1_node.Multimesh = null;
            }
            if ((rock2_node != null))
            {
                rock2_node.Multimesh = null;
            }
            if ((colliders_node != null))
            {
                colliders_node.QueueFree();
            }
            return;
        }
        if ((colliders_node == null))
        {
            colliders_node = new StaticBody3D();
            colliders_node.Name = "RockColliders";
            colliders_node.CollisionLayer = (uint)(4);
            colliders_node.CollisionMask = (uint)(0);
            CollisionShape3D ph_cs = new CollisionShape3D();
            BoxShape3D ph_box = new BoxShape3D();
            ph_box.Size = new Vector3(0.01f, 0.01f, 0.01f);
            ph_cs.Shape = ph_box;
            ph_cs.Disabled = true;
            colliders_node.AddChild(ph_cs);
            rocks_node.AddChild(colliders_node);
        }
        else
        {
            colliders_node.CollisionLayer = (uint)(4);
        }
        List<GDict> rock_data = build_rock_data();
        List<GArray> grouped_xforms = new List<GArray> { new GArray(), new GArray() };
        foreach (GDict r in rock_data)
        {
            int arch = VInt(r["archetype"]);
            if (((arch >= 0) && (arch < 2)))
            {
                grouped_xforms[arch].Add(r["transform"]);
            }
        }
        GArray mm_nodes = new GArray { rock1_node, rock2_node };
        for (int a = 0; a < 2; a++)
        {
            MultiMeshInstance3D node = VObj<MultiMeshInstance3D>(mm_nodes[a]);
            if ((node == null))
            {
                continue;
            }
            Mesh mesh = _get_rock_mesh(a);
            _build_chunked_multimeshes(node, mesh, grouped_xforms[a], 115.0f, 20.0f, GeometryInstance3D.ShadowCastingSetting.On, null, 112.0f, 6.0f);
        }
        if ((colliders_node != null))
        {
            Rid body_rid = colliders_node.GetRid();
            PhysicsServer3D.BodyClearShapes(body_rid);
            _rock_collider_shapes.Clear();
            if (!(Engine.IsEditorHint()))
            {
                foreach (GDict r in rock_data)
                {
                    ConvexPolygonShape3D conv_shape = _get_rock_convex_shape(VInt(r["archetype"]));
                    if ((conv_shape != null))
                    {
                        _rock_collider_shapes.Add(conv_shape);
                        PhysicsServer3D.BodyAddShape(body_rid, conv_shape.GetRid(), VTransform3D(r["transform"]));
                    }
                    else
                    {
                        CylinderShape3D cyl = new CylinderShape3D();
                        float sy = VFloat(r["scale_y"]);
                        float sxz = VFloat(r["scale_xz"]);
                        cyl.Radius = (1.75f * sxz);
                        cyl.Height = (2.2f * sy);
                        _rock_collider_shapes.Add(cyl);
                        PhysicsServer3D.BodyAddShape(body_rid, cyl.GetRid(), new Transform3D(Basis.Identity, (VVec3(r["position"]) + new Vector3(0.0f, (1.1f * sy), 0.0f))));
                    }
                }
            }
        }
    }
    public static readonly GArray VEGETATION_ASSET_PATHS = new GArray { "res://assets/nature/Bush_Common.gltf", "res://assets/nature/Plant_1.gltf", "res://assets/nature/Flower_3_Group.gltf" };
    public List<Mesh> _cached_vegetation_meshes = new List<Mesh>();

    public Mesh _get_vegetation_mesh(int archetype)
    {
        if ((_cached_vegetation_meshes.Count == 0))
        {
            Texture2D bush_tex = GD.Load<Texture2D>("res://assets/nature/Leaves_TwistedTree_C.png");
            Texture2D leaves_tex = GD.Load<Texture2D>("res://assets/nature/Leaves.png");
            Texture2D flowers_tex = GD.Load<Texture2D>("res://assets/nature/Flowers.png");
            StandardMaterial3D bush_mat = new StandardMaterial3D();
            bush_mat.AlbedoTexture = bush_tex;
            bush_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
            bush_mat.AlphaScissorThreshold = 0.45f;
            bush_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            bush_mat.Roughness = 0.85f;
            bush_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
            StandardMaterial3D leaves_mat = new StandardMaterial3D();
            leaves_mat.AlbedoTexture = leaves_tex;
            leaves_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
            leaves_mat.AlphaScissorThreshold = 0.45f;
            leaves_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            leaves_mat.Roughness = 0.85f;
            leaves_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
            StandardMaterial3D flowers_mat = new StandardMaterial3D();
            flowers_mat.AlbedoTexture = flowers_tex;
            flowers_mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
            flowers_mat.AlphaScissorThreshold = 0.45f;
            flowers_mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            flowers_mat.Roughness = 0.80f;
            flowers_mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
            for (int i = 0; i < VEGETATION_ASSET_PATHS.Count; i++)
            {
                string path = VStr(VEGETATION_ASSET_PATHS[i]);
                PackedScene sc = GD.Load<PackedScene>(path);
                if ((sc != null))
                {
                    Node inst = sc.Instantiate();
                    Mesh found_mesh = null;
                    foreach (Node c in inst.GetChildren())
                    {
                        if (((c is MeshInstance3D) && (((MeshInstance3D)c).Mesh != null)))
                        {
                            found_mesh = (((MeshInstance3D)c).Mesh.Duplicate() as Mesh);
                            break;
                        }
                    }
                    inst.Free();
                    if ((found_mesh != null))
                    {
                        if ((i == 0))
                        {
                            found_mesh.SurfaceSetMaterial(0, bush_mat);
                        }
                        else if ((i == 1))
                        {
                            found_mesh.SurfaceSetMaterial(0, leaves_mat);
                        }
                        else if ((i == 2))
                        {
                            found_mesh.SurfaceSetMaterial(0, leaves_mat);
                            if ((found_mesh.GetSurfaceCount() > 1))
                            {
                                found_mesh.SurfaceSetMaterial(1, flowers_mat);
                            }
                        }
                    }
                    _cached_vegetation_meshes.Add(found_mesh);
                }
                else
                {
                    _cached_vegetation_meshes.Add(null);
                }
            }
        }
        if (((archetype >= 0) && (archetype < _cached_vegetation_meshes.Count)))
        {
            return _cached_vegetation_meshes[archetype];
        }
        return null;
    }

    public List<GDict> build_vegetation_data()
    {
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)(vegetation_seed);
        int target_count = (Engine.IsEditorHint() ? editor_vegetation_count : vegetation_count);
        if ((!(enable_vegetation) || (target_count <= 0)))
        {
            return new List<GDict>();
        }
        List<GDict> tree_data = (!((_cached_tree_data.Count == 0)) ? _cached_tree_data : build_tree_data());
        List<Vector3> tree_positions = new List<Vector3>();
        foreach (GDict t in tree_data)
        {
            tree_positions.Add(VVec3(t["position"]));
        }
        List<GDict> placed_veg = new List<GDict>();
        float cell_size = 6.5f;
        int grid_radius = (int)(ceil((vegetation_spawn_radius / cell_size)));
        List<Vector2I> candidate_cells = new List<Vector2I>();
        for (int gx = -grid_radius; gx < (grid_radius + 1); gx++)
        {
            for (int gz = -grid_radius; gz < (grid_radius + 1); gz++)
            {
                float d = new Vector2((gx * cell_size), (gz * cell_size)).Length();
                if (((d > vegetation_spawn_radius) || (d < vegetation_clearing_radius)))
                {
                    continue;
                }
                candidate_cells.Add(new Vector2I(gx, gz));
            }
        }
        for (int i = (candidate_cells.Count - 1); i > 0; i += -1)
        {
            int j = rng.RandiRange(0, i);
            Vector2I tmp = candidate_cells[i];
            candidate_cells[i] = candidate_cells[j];
            candidate_cells[j] = tmp;
        }
        foreach (Vector2I cell in candidate_cells)
        {
            if ((placed_veg.Count >= target_count))
            {
                break;
            }
            float ox = rng.RandfRange((-cell_size * 0.45f), (cell_size * 0.45f));
            float oz = rng.RandfRange((-cell_size * 0.45f), (cell_size * 0.45f));
            float x = ((cell.X * cell_size) + ox);
            float z = ((cell.Y * cell_size) + oz);
            float dist = new Vector2(x, z).Length();
            if (((dist < vegetation_clearing_radius) || (dist > vegetation_spawn_radius)))
            {
                continue;
            }
            if ((enable_cave && CaveSystem.is_in_portal_scatter_exclusion(x, z, false)))
            {
                continue;
            }
            if (VillageBuilder.is_in_village_exclusion(x, z, false))
            {
                continue;
            }
            if (WorldLandmarks.is_in_landmark_exclusion(x, z, false))
            {
                continue;
            }
            Vector4 surf = sample_surface_exact(x, z);
            float y = surf.W;
            Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
            if (((y < vegetation_min_height) || (y > 75.0f)))
            {
                continue;
            }
            if ((normal.Y < 0.866f))
            {
                continue;
            }
            bool collides_with_tree = false;
            foreach (Vector3 tp in tree_positions)
            {
                float tdx = (tp.X - x);
                float tdz = (tp.Z - z);
                if (((((tdx * tdx) + (tdz * tdz))) < 7.84f))
                {
                    collides_with_tree = true;
                    break;
                }
            }
            if (collides_with_tree)
            {
                continue;
            }
            bool too_close = false;
            foreach (GDict v in placed_veg)
            {
                float dx = (VVec3(v["position"]).X - x);
                float dz = (VVec3(v["position"]).Z - z);
                if (((((dx * dx) + (dz * dz))) < ((min_vegetation_spacing * min_vegetation_spacing))))
                {
                    too_close = true;
                    break;
                }
            }
            if (too_close)
            {
                continue;
            }
            float pick = rng.Randf();
            int archetype = 0;
            float scale_val = 1.0f;
            if ((pick < 0.40f))
            {
                archetype = 0;
                scale_val = rng.RandfRange(1.2f, 2.4f);
            }
            else if ((pick < 0.70f))
            {
                archetype = 1;
                scale_val = rng.RandfRange(0.9f, 1.7f);
            }
            else
            {
                archetype = 2;
                scale_val = rng.RandfRange(1.1f, 2.2f);
            }
            float yaw = rng.RandfRange(0.0f, TAU);
            Vector3 pos = new Vector3(x, (y - 0.12f), z);
            Vector3 up = (((Vector3.Up * 0.80f) + (normal * 0.20f))).Normalized();
            Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
            Vector3 right = up.Cross(fwd).Normalized();
            fwd = right.Cross(up).Normalized();
            Basis basis = new Basis((right * scale_val), (up * scale_val), (fwd * scale_val));
            Transform3D t = new Transform3D(basis, pos);
            placed_veg.Add(new GDict { { "archetype", archetype }, { "position", pos }, { "scale", scale_val }, { "transform", t } });
        }
        RandomNumberGenerator coast_veg_rng = new RandomNumberGenerator();
        coast_veg_rng.Seed = (ulong)((vegetation_seed + 521));
        Vector2 vc_v = new Vector2(VillageBuilder.VILLAGE_CENTER.X, VillageBuilder.VILLAGE_CENTER.Z);
        float cv_cell = 6.5f;
        float cv_max = 285.0f;
        int cv_grid = (int)(ceil((cv_max / cv_cell)));
        List<Vector2> cv_cells = new List<Vector2>();
        for (int gx = -cv_grid; gx < (cv_grid + 1); gx++)
        {
            for (int gz = -cv_grid; gz < (cv_grid + 1); gz++)
            {
                Vector2 off = new Vector2(((float)(gx) * cv_cell), ((float)(gz) * cv_cell));
                float d = off.Length();
                if (((d < 108.0f) || (d > cv_max)))
                {
                    continue;
                }
                cv_cells.Add((vc_v + off));
            }
        }
        for (int i = (cv_cells.Count - 1); i > 0; i += -1)
        {
            int j = coast_veg_rng.RandiRange(0, i);
            Vector2 tmp = cv_cells[i];
            cv_cells[i] = cv_cells[j];
            cv_cells[j] = tmp;
        }
        int coast_veg_added = 0;
        foreach (Vector2 cell_w in cv_cells)
        {
            if ((coast_veg_added >= 380))
            {
                break;
            }
            float x = (cell_w.X + coast_veg_rng.RandfRange((-cv_cell * 0.45f), (cv_cell * 0.45f)));
            float z = (cell_w.Y + coast_veg_rng.RandfRange((-cv_cell * 0.45f), (cv_cell * 0.45f)));
            if (VillageBuilder.is_in_village_exclusion(x, z, false))
            {
                continue;
            }
            if (WorldLandmarks.is_in_landmark_exclusion(x, z, false))
            {
                continue;
            }
            Vector4 surf = sample_surface_exact(x, z);
            float y = surf.W;
            Vector3 normal = new Vector3(surf.X, surf.Y, surf.Z);
            if ((((y < 5.6f) || (y > 55.0f)) || (normal.Y < 0.84f)))
            {
                continue;
            }
            bool hits_tree = false;
            foreach (Vector3 tp in tree_positions)
            {
                float tdx = (tp.X - x);
                float tdz = (tp.Z - z);
                if ((((tdx * tdx) + (tdz * tdz)) < 7.84f))
                {
                    hits_tree = true;
                    break;
                }
            }
            if (hits_tree)
            {
                continue;
            }
            bool too_close = false;
            foreach (GDict v in placed_veg)
            {
                float dx = (VVec3(v["position"]).X - x);
                float dz = (VVec3(v["position"]).Z - z);
                if ((((dx * dx) + (dz * dz)) < 16.0f))
                {
                    too_close = true;
                    break;
                }
            }
            if (too_close)
            {
                continue;
            }
            float pick = coast_veg_rng.Randf();
            int archetype = ((pick < 0.48f) ? 0 : (((pick < 0.78f) ? 1 : 2)));
            float scale_val = ((archetype == 0) ? coast_veg_rng.RandfRange(1.2f, 2.3f) : coast_veg_rng.RandfRange(1.0f, 2.0f));
            float yaw = coast_veg_rng.RandfRange(0.0f, TAU);
            Vector3 pos = new Vector3(x, (y - 0.12f), z);
            Vector3 up = (((Vector3.Up * 0.80f) + (normal * 0.20f))).Normalized();
            Vector3 fwd = new Vector3(sin(yaw), 0.0f, cos(yaw));
            Vector3 right = up.Cross(fwd).Normalized();
            fwd = right.Cross(up).Normalized();
            Basis basis = new Basis((right * scale_val), (up * scale_val), (fwd * scale_val));
            placed_veg.Add(new GDict { { "archetype", archetype }, { "position", pos }, { "scale", scale_val }, { "transform", new Transform3D(basis, pos) } });
            coast_veg_added += 1;
        }
        return placed_veg;
    }

    public void _build_vegetation(Node3D veg_node)
    {
        MultiMeshInstance3D bush_node = (veg_node.GetNodeOrNull("Bush") as MultiMeshInstance3D);
        MultiMeshInstance3D plant_node = (veg_node.GetNodeOrNull("Plant") as MultiMeshInstance3D);
        MultiMeshInstance3D flower_node = (veg_node.GetNodeOrNull("Flowers") as MultiMeshInstance3D);
        if ((bush_node == null))
        {
            bush_node = new MultiMeshInstance3D();
            bush_node.Name = "Bush";
            veg_node.AddChild(bush_node);
        }
        if ((plant_node == null))
        {
            plant_node = new MultiMeshInstance3D();
            plant_node.Name = "Plant";
            veg_node.AddChild(plant_node);
        }
        if ((flower_node == null))
        {
            flower_node = new MultiMeshInstance3D();
            flower_node.Name = "Flowers";
            veg_node.AddChild(flower_node);
        }
        if ((Engine.IsEditorHint() && !(preview_vegetation_in_editor)))
        {
            if ((bush_node != null))
            {
                bush_node.Multimesh = null;
            }
            if ((plant_node != null))
            {
                plant_node.Multimesh = null;
            }
            if ((flower_node != null))
            {
                flower_node.Multimesh = null;
            }
            return;
        }
        List<GDict> veg_data = build_vegetation_data();
        List<GArray> grouped_xforms = new List<GArray> { new GArray(), new GArray(), new GArray() };
        foreach (GDict v in veg_data)
        {
            int arch = VInt(v["archetype"]);
            if (((arch >= 0) && (arch < 3)))
            {
                grouped_xforms[arch].Add(v["transform"]);
            }
        }
        GArray mm_nodes = new GArray { bush_node, plant_node, flower_node };
        GArray vis_ranges = new GArray { 75.0f, 75.0f, 65.0f };
        GArray shadows_cfg = new GArray { (int)(GeometryInstance3D.ShadowCastingSetting.On), (int)(GeometryInstance3D.ShadowCastingSetting.Off), (int)(GeometryInstance3D.ShadowCastingSetting.Off) };
        for (int a = 0; a < 3; a++)
        {
            MultiMeshInstance3D node = VObj<MultiMeshInstance3D>(mm_nodes[a]);
            if ((node == null))
            {
                continue;
            }
            Mesh mesh = _get_vegetation_mesh(a);
            _build_chunked_multimeshes(node, mesh, grouped_xforms[a], VFloat(vis_ranges[a]), 12.0f, (GeometryInstance3D.ShadowCastingSetting)VInt(shadows_cfg[a]), null, 112.0f, 3.5f);
        }
        StaticBody3D veg_colliders = (veg_node.GetNodeOrNull("VegetationColliders") as StaticBody3D);
        if ((veg_colliders != null))
        {
            veg_colliders.QueueFree();
        }
    }

    public ArrayMesh _make_mountain_fog_mesh()
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        GArray sheet_rots = new GArray { Basis.Identity, new Basis(new Vector3(1.0f, 0.0f, 0.25f).Normalized(), 0.28f), new Basis(new Vector3(-0.35f, 0.0f, 1.0f).Normalized(), -0.24f) };
        GArray y_offsets = new GArray { 0.0f, 0.14f, -0.14f };
        for (int s_i = 0; s_i < sheet_rots.Count; s_i++)
        {
            Basis rot = VBasis(sheet_rots[s_i]);
            float y_off = VFloat(y_offsets[s_i]);
            int base_idx = verts.Count;
            GArray corners = new GArray { new Vector3(-0.5f, 0.0f, -0.5f), new Vector3(0.5f, 0.0f, -0.5f), new Vector3(0.5f, 0.0f, 0.5f), new Vector3(-0.5f, 0.0f, 0.5f) };
            GArray corner_uvs = new GArray { new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.0f), new Vector2(1.0f, 1.0f), new Vector2(0.0f, 1.0f) };
            Vector3 nrm = ((rot * Vector3.Up)).Normalized();
            for (int c_i = 0; c_i < 4; c_i++)
            {
                verts.Add(((rot * VVec3(corners[c_i])) + new Vector3(0.0f, y_off, 0.0f)));
                normals.Add(nrm);
                uvs.Add(VVec2(corner_uvs[c_i]));
            }
            indices.AddRange(new int[] { base_idx, (base_idx + 1), (base_idx + 2), base_idx, (base_idx + 2), (base_idx + 3) });
        }
        GArray arr = new GArray();
        arr.Resize((int)(Mesh.ArrayType.Max));
        arr[(int)(Mesh.ArrayType.Vertex)] = Variant.From(verts.ToArray());
        arr[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        arr[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        arr[(int)(Mesh.ArrayType.Index)] = Variant.From(indices.ToArray());
        ArrayMesh mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return mesh;
    }

    public void _build_mountain_fog()
    {
        MultiMeshInstance3D fog_node = (GetNodeOrNull("MountainFog") as MultiMeshInstance3D);
        if ((!(enable_mountain_fog) || (mountain_fog_count <= 0)))
        {
            if ((fog_node != null))
            {
                fog_node.Multimesh = null;
                fog_node.Visible = false;
            }
            return;
        }
        if ((fog_node == null))
        {
            fog_node = new MultiMeshInstance3D();
            fog_node.Name = "MountainFog";
            AddChild(fog_node);
        }
        fog_node.Visible = true;
        fog_node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        fog_node.GIMode = GeometryInstance3D.GIModeEnum.Disabled;
        RandomNumberGenerator rng = new RandomNumberGenerator();
        rng.Seed = (ulong)((terrain_seed ^ 0x4D464F47));
        List<Vector3> candidates = new List<Vector3>();
        float scan_half = 1800.0f;
        float scan_step = 90.0f;
        float gx = -scan_half;
        while ((gx <= scan_half))
        {
            float gz = -scan_half;
            while ((gz <= scan_half))
            {
                float h = sample_height(gx, gz);
                if ((h >= mountain_fog_min_height))
                {
                    candidates.Add(new Vector3(gx, h, gz));
                }
                gz += scan_step;
            }
            gx += scan_step;
        }
        List<Transform3D> xforms = new List<Transform3D>();
        if (!((candidates.Count == 0)))
        {
            for (int i = (candidates.Count - 1); i > 0; i += -1)
            {
                int j = rng.RandiRange(0, i);
                Vector3 tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }
            int pass_idx = 0;
            while (((xforms.Count < mountain_fog_count) && (pass_idx < 4)))
            {
                foreach (Vector3 c in candidates)
                {
                    if ((xforms.Count >= mountain_fog_count))
                    {
                        break;
                    }
                    float px = (c.X + rng.RandfRange(-52.0f, 52.0f));
                    float pz = (c.Z + rng.RandfRange(-52.0f, 52.0f));
                    if ((enable_cave && is_point_in_cave_cutout(px, pz)))
                    {
                        continue;
                    }
                    float py = sample_height(px, pz);
                    if ((py < mountain_fog_min_height))
                    {
                        continue;
                    }
                    float alt_factor = clampf((((py - mountain_fog_min_height)) / 70.0f), 0.0f, 1.0f);
                    float fog_y = ((py + lerpf(2.5f, 16.0f, rng.Randf())) + (alt_factor * 6.0f));
                    float yaw = (rng.Randf() * TAU);
                    float sxz = (rng.RandfRange(85.0f, 165.0f) * lerpf(0.85f, 1.20f, alt_factor));
                    float sy = rng.RandfRange(12.0f, 26.0f);
                    Basis basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(sxz, sy, sxz));
                    xforms.Add(new Transform3D(basis, new Vector3(px, fog_y, pz)));
                }
                pass_idx += 1;
            }
        }
        MultiMesh mm = new MultiMesh();
        mm.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        mm.Mesh = _make_mountain_fog_mesh();
        mm.InstanceCount = xforms.Count;
        for (int i = 0; i < xforms.Count; i++)
        {
            mm.SetInstanceTransform(i, xforms[i]);
        }
        Shader fog_shader = (GD.Load("res://shaders/mountain_fog.gdshader") as Shader);
        if ((fog_shader != null))
        {
            ShaderMaterial mat = new ShaderMaterial();
            mat.Shader = fog_shader;
            mat.SetShaderParameter("fog_color", new Vector3(mountain_fog_color.R, mountain_fog_color.G, mountain_fog_color.B));
            mat.SetShaderParameter("fog_opacity", mountain_fog_opacity);
            mat.SetShaderParameter("far_fade_dist", 2600.0f);
            mm.Mesh.SurfaceSetMaterial(0, mat);
        }
        fog_node.Multimesh = mm;
        fog_node.CustomAabb = new Aabb(new Vector3(-2500.0f, -50.0f, -2500.0f), new Vector3(5000.0f, 550.0f, 5000.0f));
        fog_node.VisibilityRangeBegin = 0.0f;
        fog_node.VisibilityRangeEnd = 2800.0f;
        fog_node.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
    }
}
