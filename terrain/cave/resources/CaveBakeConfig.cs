using Godot;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveBakeConfig : Resource
{
    [ExportGroup("SDF Noise")]
    [Export] public int seed_val = 1337;
    [Export(PropertyHint.Range, "0.005,0.25,0.001")] public float macro_frequency = 0.048f;
    [Export(PropertyHint.Range, "1,5,1")] public int macro_octaves = 2;
    [Export(PropertyHint.Range, "0.01,0.30,0.001")] public float fracture_frequency = 0.095f;
    [Export(PropertyHint.Range, "1,5,1")] public int fracture_octaves = 2;

    [ExportGroup("Voxel Grid")]
    [Export(PropertyHint.Range, "0.4,2.0,0.05")] public float voxel_size = 0.80f;
    [Export(PropertyHint.Range, "2,8,1")] public int brick_size = 4;
    [Export] public float u_min = -220.0f;
    [Export] public float u_max = 74.0f;
    [Export] public float y_min = -1.0f;
    [Export] public float y_max = 66.0f;
    [Export] public float s_min = -34.0f;
    [Export] public float s_max = 240.0f;
}
