using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WolfCragRegion : Node3D
{
    [Export] public WolfCragProfile profile;

    public WolfCragProfile get_profile()
    {
        if (profile == null)
        {
            profile = GD.Load<WolfCragProfile>("res://regions/wolf_crag/wolf_crag_default_profile.tres");
            if (profile == null)
                profile = new WolfCragProfile();
        }
        return profile;
    }

    public GDict get_effective_settings()
    {
        var p = get_profile();
        var d = new GDict
        {
            ["crag_center"] = p.crag_center,
            ["grove_radius"] = p.grove_radius,
            ["hearth_light_color"] = p.hearth_light_color,
            ["hearth_light_energy"] = p.hearth_light_energy,
            ["hearth_light_range"] = p.hearth_light_range,
            ["lookout_offset"] = p.lookout_offset,
            ["hearth_offset"] = p.hearth_offset,
        };
        var lm = GetNodeOrNull<Marker3D>("LookoutMarker");
        if (lm != null) d["lookout_offset"] = lm.Position;
        var hm = GetNodeOrNull<Marker3D>("HearthMarker");
        if (hm != null) d["hearth_offset"] = hm.Position;
        return d;
    }
}
