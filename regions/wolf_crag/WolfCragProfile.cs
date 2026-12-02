using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WolfCragProfile : Resource
{
    [ExportGroup("Layout")]
    [Export] public Vector2 crag_center = new Vector2(290.0f, -240.0f);
    [Export(PropertyHint.Range, "30.0,180.0,1.0")] public float grove_radius = 105.0f;
    [Export(PropertyHint.Range, "20.0,100.0,1.0")] public float territory_radius = 54.0f;
    [Export(PropertyHint.Range, "40.0,180.0,1.0")] public float leash_radius = 105.0f;

    [ExportGroup("Hearth Lighting & Palette")]
    [Export] public Color hearth_light_color = new Color(1.0f, 0.56f, 0.22f);
    [Export(PropertyHint.Range, "0.0,6.0,0.1")] public float hearth_light_energy = 1.9f;
    [Export(PropertyHint.Range, "4.0,32.0,0.5")] public float hearth_light_range = 14.0f;
    [Export] public Color rock_warm_tint = new Color(0.56f, 0.54f, 0.50f);
    [Export] public Color rock_cool_tint = new Color(0.36f, 0.40f, 0.45f);

    [ExportGroup("Decorative Offsets")]
    [Export] public Vector3 lookout_offset = new Vector3(13.5f, 2.4f, -14.0f);
    [Export] public Vector3 hearth_offset = new Vector3(-11.0f, 0.0f, 11.5f);
}
