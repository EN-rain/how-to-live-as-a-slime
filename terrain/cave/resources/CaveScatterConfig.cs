using Godot;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveScatterConfig : Resource
{
    [ExportGroup("Prop Counts & Densities")]
    [Export(PropertyHint.Range, "0,1000,10")] public int pebble_count = 380;
    [Export(PropertyHint.Range, "0.0,2.5,0.05")] public float speleothem_density = 1.0f;
    [Export(PropertyHint.Range, "0.0,2.5,0.05")] public float crystal_density = 1.0f;
    [Export(PropertyHint.Range, "0.0,2.5,0.05")] public float fern_density = 1.0f;
    [Export(PropertyHint.Range, "0,40,1")] public int boulder_count = 14;

    [ExportGroup("Scale & Clearance")]
    [Export(PropertyHint.Range, "0.2,2.0,0.05")] public float min_crystal_scale = 0.65f;
    [Export(PropertyHint.Range, "0.5,4.0,0.05")] public float max_crystal_scale = 1.65f;
    [Export(PropertyHint.Range, "1.0,15.0,0.5")] public float spawn_exclusion_radius = 5.5f;
}
