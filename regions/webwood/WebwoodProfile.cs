using Godot;
using GDict = Godot.Collections.Dictionary;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WebwoodProfile : Resource
{
    [ExportGroup("Layout")]
    [Export] public Vector2 forest_center = new Vector2(-410.0f, 480.0f);
    [Export] public Vector2 trail_start = new Vector2(-335.0f, 390.0f);
    [Export] public Vector2 trail_bend = new Vector2(-396.0f, 468.0f);
    [Export(PropertyHint.Range, "40.0,300.0,1.0")] public float forest_radius = 165.0f;
    [Export(PropertyHint.Range, "30.0,260.0,1.0")] public float territory_radius = 125.0f;
    [Export(PropertyHint.Range, "40.0,300.0,1.0")] public float leash_radius = 158.0f;

    [Export] public Godot.Collections.Array<Vector2> nest_snag_offsets = new Godot.Collections.Array<Vector2>
    {
        new Vector2(-12.0f, -6.0f),
        new Vector2(2.0f, -13.0f),
        new Vector2(12.0f, 2.0f),
        new Vector2(5.0f, 13.0f),
        new Vector2(-8.0f, 9.0f),
    };

    [Export] public Godot.Collections.Array<Vector2> nest_satellite_offsets = new Godot.Collections.Array<Vector2>
    {
        new Vector2(48.0f, -75.0f),
        new Vector2(-88.0f, -14.0f),
        new Vector2(-6.0f, 86.0f),
        new Vector2(82.0f, 34.0f),
    };

    [ExportGroup("Art & Silk")]
    [Export] public Color canopy_color = new Color(0.77f, 0.86f, 0.91f, 0.80f);
    [Export] public Color veil_color = new Color(0.75f, 0.84f, 0.89f, 0.74f);
    [Export] public Color shroud_color = new Color(0.76f, 0.84f, 0.89f, 0.82f);
    [Export(PropertyHint.Range, "0.0,0.25,0.005")] public float canopy_sway_amp = 0.020f;
    [Export(PropertyHint.Range, "0.3,1.5,0.02")] public float shroud_height_scale = 0.88f;
    [Export(PropertyHint.Range, "6.0,40.0,0.5")] public float silk_neighbor_range = 23.0f;
    [Export(PropertyHint.Range, "0,16,1")] public int cocoon_count = 8;

    [Export] public Godot.Collections.Array<Vector4> ground_web_patches = new Godot.Collections.Array<Vector4>
    {
        new Vector4(0.0f, 0.0f, 9.6f, 0.4f),
        new Vector4(-7.8f, -5.4f, 7.4f, 1.3f),
        new Vector4(10.2f, -1.8f, 6.8f, 2.2f),
        new Vector4(-6.0f, 7.8f, 7.2f, 3.1f),
        new Vector4(7.2f, 6.8f, 6.6f, 4.0f),
        new Vector4(-14.5f, 1.5f, 6.4f, 5.2f),
        new Vector4(14.0f, 11.5f, 6.2f, 6.1f),
        new Vector4(-2.0f, -13.5f, 6.5f, 7.0f),
        new Vector4(19.5f, -12.0f, 5.8f, 7.8f),
        new Vector4(-21.0f, -14.0f, 5.8f, 8.4f),
        new Vector4(-22.0f, 16.0f, 6.0f, 9.2f),
    };

    [ExportGroup("Tree & Grass Scatter")]
    [Export(PropertyHint.Range, "4.0,32.0,0.2")] public float tree_grid_spacing = 8.6f;
    [Export(PropertyHint.Range, "4.0,30.0,0.5")] public float tree_min_radius = 10.0f;
    [Export(PropertyHint.Range, "6.0,40.0,0.5")] public float tree_glade_clearance = 11.0f;
    [Export(PropertyHint.Range, "2.0,16.0,0.2")] public float tree_trail_clearance = 3.8f;
    [Export(PropertyHint.Range, "30.0,240.0,1.0")] public float grass_radius = 145.0f;
    [Export(PropertyHint.Range, "0,30000,100")] public int grass_count = 14500;

    public GDict validated()
    {
        float r_forest = maxf(forest_radius, 30.0f);
        return new GDict
        {
            ["center"] = forest_center,
            ["trail_start"] = trail_start,
            ["trail_bend"] = trail_bend,
            ["forest_radius"] = r_forest,
            ["territory_radius"] = clampf(territory_radius, 20.0f, r_forest),
            ["leash_radius"] = maxf(leash_radius, 30.0f),
            ["snag_offsets"] = nest_snag_offsets,
            ["satellite_offsets"] = nest_satellite_offsets,
            ["canopy_color"] = canopy_color,
            ["veil_color"] = veil_color,
            ["shroud_color"] = shroud_color,
            ["canopy_sway_amp"] = clampf(canopy_sway_amp, 0.0f, 0.25f),
            ["shroud_height_scale"] = clampf(shroud_height_scale, 0.3f, 1.5f),
            ["silk_neighbor_range"] = maxf(silk_neighbor_range, 4.0f),
            ["cocoon_count"] = clampi(cocoon_count, 0, 16),
            ["ground_web_patches"] = ground_web_patches,
            ["tree_grid_spacing"] = maxf(tree_grid_spacing, 6.0f),
            ["tree_min_radius"] = maxf(tree_min_radius, 4.0f),
            ["tree_glade_clearance"] = maxf(tree_glade_clearance, 8.0f),
            ["tree_trail_clearance"] = maxf(tree_trail_clearance, 2.0f),
            ["grass_radius"] = maxf(grass_radius, 20.0f),
            ["grass_count"] = maxi(grass_count, 0),
        };
    }
}
