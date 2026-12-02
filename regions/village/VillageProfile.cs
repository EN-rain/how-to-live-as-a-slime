using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class VillageProfile : Resource
{
    [ExportGroup("Village Core")]
    [Export] public Vector3 village_center = new Vector3(590.0f, 20.4f, 2200.0f);
    [Export] public float radius_x = 76.0f;
    [Export] public float radius_z = 66.0f;
    [Export(PropertyHint.Range, "0.0,4.0,0.1")] public float street_lantern_energy = 1.45f;

    [ExportGroup("Harbor")]
    [Export] public bool harbor_ropes_decorative_only = true;
    [Export(PropertyHint.Range, "0.0,4.0,0.1")] public float harbor_beacon_energy = 1.65f;
}
