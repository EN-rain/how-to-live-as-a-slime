using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class VillageRegion : Node3D
{
    [Export] public VillageProfile profile;

    public VillageProfile get_profile()
    {
        if (profile == null)
        {
            profile = GD.Load<VillageProfile>("res://regions/village/village_default_profile.tres");
            if (profile == null)
                profile = new VillageProfile();
        }
        return profile;
    }
}
