using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class QualityPresetConfig : Resource
{
    [Export] public string preset_name = "High";
    [Export(PropertyHint.Range, "0.4,1.0,0.02")] public float render_scale = 1.0f;
    [Export(PropertyHint.Range, "0,3,1")] public int msaa_idx = 1;
    [Export] public bool shadow_enabled = true;
    [Export(PropertyHint.Range, "10.0,300.0,5.0")] public float shadow_distance = 120.0f;
    [Export(PropertyHint.Range, "0.05,2.0,0.05")] public float grass_mult = 1.0f;
    [Export] public bool dof_far = false;
    [Export(PropertyHint.Range, "40.0,400.0,10.0")] public float vis_grass = 160.0f;
    [Export(PropertyHint.Range, "100.0,1200.0,25.0")] public float vis_trees = 550.0f;
    [Export(PropertyHint.Range, "100.0,1000.0,25.0")] public float vis_rocks = 450.0f;
    [Export(PropertyHint.Range, "100.0,1000.0,25.0")] public float vis_veg = 400.0f;
}
