using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class RegionalScatterProfile : Resource
{
    [ExportGroup("Regional Grass Passes")]
    [Export(PropertyHint.Range, "20.0,220.0,1.0")] public float wolf_grass_radius = 125.0f;
    [Export(PropertyHint.Range, "0,30000,100")] public int wolf_grass_count = 14000;
    [Export(PropertyHint.Range, "20.0,220.0,1.0")] public float rat_grass_radius = 162.0f;
    [Export(PropertyHint.Range, "0,30000,100")] public int rat_grass_count = 19500;
    [Export(PropertyHint.Range, "20.0,160.0,1.0")] public float skel_grass_radius = 74.0f;
    [Export(PropertyHint.Range, "0,20000,100")] public int skel_grass_count = 8200;
    [Export(PropertyHint.Range, "20.0,180.0,1.0")] public float village_grass_radius = 96.0f;
    [Export(PropertyHint.Range, "0,20000,100")] public int village_grass_count = 6800;

    [ExportGroup("Regional Tree Passes")]
    [Export(PropertyHint.Range, "40.0,180.0,1.0")] public float wolf_tree_radius = 105.0f;
    [Export(PropertyHint.Range, "6.0,24.0,0.5")] public float wolf_tree_spacing = 11.5f;
}
