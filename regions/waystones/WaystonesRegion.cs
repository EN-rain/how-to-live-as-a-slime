using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WaystonesRegion : Node3D
{
    public Godot.Collections.Array<GDict> get_waystone_markers()
    {
        var @out = new Godot.Collections.Array<GDict>();
        foreach (var ch in GetChildren())
        {
            if (ch is Marker3D m)
            {
                @out.Add(new GDict
                {
                    ["xz"] = new Vector2(m.Position.X, m.Position.Z),
                    ["yaw"] = m.Rotation.Y,
                });
            }
        }
        return @out;
    }
}
