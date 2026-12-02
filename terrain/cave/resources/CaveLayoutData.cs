using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveLayoutData : Resource
{
    [Export] public Vector3 origin = new Vector3(-24.0f, 27.2f, -52.0f);
    [Export] public Vector2 fwd_xz = new Vector2(-0.425105f, -0.905144f);
    [Export] public Vector2 right_xz = new Vector2(0.905144f, -0.425105f);
    [Export] public float mountain_surface_over_hall = 56.5f;

    [Export] public GDict tunnels = new GDict();
    [Export] public GDict tunnel_leans = new GDict();
    [Export] public GDict chambers = new GDict();
    [Export] public GDict chamber_leans = new GDict();
    [Export] public GArray alcoves = new GArray();
    [Export] public GArray pillars = new GArray();
    [Export] public Godot.Collections.Array<Vector3> ledge_route = new Godot.Collections.Array<Vector3>();
    [Export] public float ledge_width = 8.6f;
    [Export] public float ledge_headroom = 7.2f;
    [Export] public Godot.Collections.Array<Vector3> stream_ctrl = new Godot.Collections.Array<Vector3>();

    [Export] public GDict mound = new GDict();
    [Export] public GDict rubble_crest = new GDict();
    [Export] public GDict pool = new GDict();
    [Export] public GDict skylight = new GDict();
    [Export] public Vector3 waterfall = Vector3.Zero;
    [Export] public GDict underground_lake = new GDict();
    [Export] public GDict lake_abyss_pit = new GDict();
    [Export] public GDict ancient_door = new GDict();
    [Export] public Vector3 spawn = new Vector3(-56.5f, 21.4f, 62.5f);
    [Export] public Vector3 spawn_look_at = new Vector3(-48.0f, 18.5f, 87.5f);
}
