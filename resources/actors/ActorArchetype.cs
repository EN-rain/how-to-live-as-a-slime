using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class ActorArchetype : Resource
{
    [Export] public string archetype_name = "";
    [Export(PropertyHint.File, "*.glb,*.gltf")] public string glb_path = "";
    [Export(PropertyHint.Range, "0.05,3.0,0.01")] public float scale_factor = 0.42f;
    [Export(PropertyHint.Range, "5.0,1000.0,1.0")] public float max_hp = 95.0f;
    [Export(PropertyHint.Range, "0.0,100.0,0.5")] public float attack_damage = 14.0f;
    [Export(PropertyHint.Range, "0.5,15.0,0.1")] public float walk_speed = 3.0f;
    [Export(PropertyHint.Range, "0.5,20.0,0.1")] public float run_speed = 6.6f;
    [Export(PropertyHint.Range, "2.0,60.0,0.5")] public float aggro_radius = 21.0f;
    [Export(PropertyHint.Range, "4.0,200.0,1.0")] public float territory_radius = 42.0f;
    [Export(PropertyHint.Range, "6.0,240.0,1.0")] public float leash_radius = 105.0f;
    [Export(PropertyHint.Range, "0.2,5.0,0.05")] public float hp_bar_height = 1.30f;
    [Export(PropertyHint.Range, "0.2,3.0,0.02")] public float body_radius = 0.62f;
}
