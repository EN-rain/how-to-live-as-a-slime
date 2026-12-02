using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class RatWarrenProfile : Resource
{
    [ExportGroup("Swamp & Atmosphere")]
    [Export] public Color swamp_water_color = new Color(0.14f, 0.28f, 0.16f, 0.88f);
    [Export(PropertyHint.Range, "0.0,4.0,0.1")] public float brazier_light_energy = 1.45f;
    [Export] public Color brazier_light_color = new Color(0.95f, 0.62f, 0.28f);
    [Export] public Color spore_glow_color = new Color(0.32f, 0.86f, 0.56f);

    [ExportGroup("Dressing Density")]
    [Export(PropertyHint.Range, "0.0,2.0,0.05")] public float ruin_vegetation_scale = 1.0f;
}
