using Godot;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveWaterConfig : Resource
{
    [ExportGroup("Grotto Pool")]
    [Export] public float pool_water_y = 17.35f;
    [Export] public Color pool_shallow_color = new Color(0.14f, 0.72f, 0.78f, 1.0f);
    [Export] public Color pool_deep_color = new Color(0.04f, 0.24f, 0.44f, 1.0f);

    [ExportGroup("Underground Lake")]
    [Export] public float lake_water_y = 6.40f;
    [Export] public Color lake_shallow_color = new Color(0.10f, 0.48f, 0.55f, 1.0f);
    [Export] public Color lake_deep_color = new Color(0.02f, 0.08f, 0.18f, 1.0f);

    [ExportGroup("Outflow Stream")]
    [Export(PropertyHint.Range, "0.1,5.0,0.05")] public float stream_flow_speed = 1.45f;
}
