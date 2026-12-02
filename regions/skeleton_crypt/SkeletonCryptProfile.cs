using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SkeletonCryptProfile : Resource
{
    [ExportGroup("Torch & Sanctum Lighting")]
    [Export] public Color torch_color = new Color(1.0f, 0.62f, 0.26f);
    [Export(PropertyHint.Range, "0.0,5.0,0.1")] public float torch_energy = 1.65f;
    [Export] public Color abyss_water_color = new Color(0.05f, 0.24f, 0.28f);
    [Export(PropertyHint.Range, "0.5,4.0,0.1")] public float spike_cycle_speed = 1.0f;

    [ExportGroup("Procedural Dungeon")]
    [Export] public bool randomize_dungeon_seed = true;
    [Export] public int fixed_dungeon_seed = 0;
}
