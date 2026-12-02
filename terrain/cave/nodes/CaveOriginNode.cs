using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveOriginNode : Node3D
{
    [Export] public string layout_output_path = "res://terrain/cave/cave_layout.tres";
    [ExportToolButton("Populate Nodes from CaveLayout")] public Callable btn_populate => Callable.From(populate_from_constants);
    [ExportToolButton("Export Layout to cave_layout.tres")] public Callable btn_export => Callable.From(export_layout_resource);

    public void populate_from_constants()
    {
        foreach (var c in GetChildren())
            c.QueueFree();

        Node owner_node = (Engine.IsEditorHint() && GetTree() != null) ? GetTree().EditedSceneRoot : this;

        var leans = new GDict
        {
            ["twilight_passage"] = -0.22f,
            ["hall_throat"] = 0.18f,
            ["stream_grotto"] = -0.20f,
            ["deep_descent"] = -0.16f,
            ["lake_tunnel"] = 0.14f,
            ["door_tunnel"] = -0.12f,
        };
        foreach (var tnameVar in CaveLayout.TUNNELS.Keys)
        {
            string tname = VStr(tnameVar);
            var tn = new CaveTunnelNode();
            tn.Name = "Tunnel_" + tname;
            tn.tunnel_id = tname;
            tn.is_crawlway = tname == "split_crawlway";
            AddChild(tn);
            if (owner_node != null) tn.Owner = owner_node;
            tn.set_from_tunnel_nodes(VArr(CaveLayout.TUNNELS[tname]), DFloat(leans, tname, 0.04f));
        }

        var ledge_tn = new CaveTunnelNode();
        ledge_tn.Name = "Path_LedgeRoute";
        ledge_tn.tunnel_id = "ledge_route";
        ledge_tn.is_ledge_route = true;
        ledge_tn.default_width = CaveLayout.LEDGE_WIDTH;
        ledge_tn.default_height = CaveLayout.LEDGE_HEADROOM;
        AddChild(ledge_tn);
        if (owner_node != null) ledge_tn.Owner = owner_node;
        ledge_tn.set_from_points(CaveLayout.LEDGE_ROUTE);

        var stream_tn = new CaveTunnelNode();
        stream_tn.Name = "Path_Stream";
        stream_tn.tunnel_id = "stream_ctrl";
        stream_tn.is_stream_path = true;
        AddChild(stream_tn);
        if (owner_node != null) stream_tn.Owner = owner_node;
        stream_tn.set_from_points(ToGArray(CaveLayout.STREAM_CTRL));

        var ch_leans = new GDict
        {
            ["breakdown_fork"] = -0.15f,
            ["collapse_hall"] = 0.14f,
            ["geode_pocket"] = -0.10f,
            ["abyssal_atrium"] = 0.08f,
            ["underground_lake"] = -0.12f,
            ["vault_sanctum"] = 0.0f,
        };
        foreach (var cnameVar in CaveLayout.CHAMBERS.Keys)
        {
            string cname = VStr(cnameVar);
            var ch = VDict(CaveLayout.CHAMBERS[cname]);
            var cn = new CaveChamberNode();
            cn.Name = "Chamber_" + cname;
            cn.chamber_id = cname;
            cn.Position = DVec3(ch, "c");
            cn.radius_x = DFloat(ch, "rx");
            cn.radius_z = DFloat(ch, "rz");
            cn.height = DFloat(ch, "h");
            cn.bedding_lean = DFloat(ch_leans, cname, 0.0f);
            AddChild(cn);
            if (owner_node != null) cn.Owner = owner_node;
        }

        var spawn_m = new Marker3D();
        spawn_m.Name = "SpawnMarker";
        spawn_m.Position = CaveLayout.SPAWN;
        AddChild(spawn_m);
        if (owner_node != null) spawn_m.Owner = owner_node;

        var look_m = new Marker3D();
        look_m.Name = "SpawnLookAtMarker";
        look_m.Position = CaveLayout.SPAWN_LOOK_AT;
        AddChild(look_m);
        if (owner_node != null) look_m.Owner = owner_node;
    }

    public CaveLayoutData collect_layout_data()
    {
        var data = CaveLayout.build_default_layout_data();
        var t_dict = new GDict();
        var t_leans = new GDict();
        var c_dict = new GDict();
        var c_leans = new GDict();
        var alc_arr = new GArray();
        var pil_arr = new GArray();

        foreach (var child in GetChildren())
        {
            if (child is CaveTunnelNode tn)
            {
                if (tn.is_ledge_route)
                {
                    data.ledge_route = tn.to_point_array();
                    data.ledge_width = tn.default_width;
                    data.ledge_headroom = tn.default_height;
                }
                else if (tn.is_stream_path)
                {
                    data.stream_ctrl = tn.to_point_array();
                }
                else
                {
                    t_dict[tn.tunnel_id] = tn.to_tunnel_nodes();
                    t_leans[tn.tunnel_id] = tn.bedding_lean;
                }
            }
            else if (child is CaveChamberNode cn)
            {
                c_dict[cn.chamber_id] = cn.to_chamber_dict();
                c_leans[cn.chamber_id] = cn.bedding_lean;
            }
            else if (child is CaveFeatureNode fn)
            {
                switch (fn.feature_type)
                {
                    case CaveFeatureNode.FeatureType.POOL:
                        data.pool = new GDict { ["c"] = fn.Position, ["rx"] = fn.radius_x, ["rz"] = fn.radius_z, ["water_y"] = fn.water_y };
                        break;
                    case CaveFeatureNode.FeatureType.SKYLIGHT:
                        data.skylight = new GDict { ["c"] = fn.Position, ["r"] = fn.radius_x };
                        break;
                    case CaveFeatureNode.FeatureType.MOUND:
                        data.mound = new GDict { ["c"] = fn.Position, ["r"] = fn.radius_x, ["rise"] = fn.rise };
                        break;
                    case CaveFeatureNode.FeatureType.RUBBLE_CREST:
                        data.rubble_crest = new GDict { ["c"] = fn.Position, ["r"] = fn.radius_x, ["rise"] = fn.rise };
                        break;
                    case CaveFeatureNode.FeatureType.WATERFALL:
                        data.waterfall = fn.Position;
                        break;
                    case CaveFeatureNode.FeatureType.UNDERGROUND_LAKE:
                        data.underground_lake = new GDict { ["c"] = fn.Position, ["rx"] = fn.radius_x, ["rz"] = fn.radius_z, ["water_y"] = fn.water_y };
                        break;
                    case CaveFeatureNode.FeatureType.LAKE_ABYSS_PIT:
                        data.lake_abyss_pit = new GDict { ["c"] = fn.Position, ["rx"] = fn.radius_x, ["rz"] = fn.radius_z, ["yaw"] = fn.yaw };
                        break;
                    case CaveFeatureNode.FeatureType.ALCOVE:
                        alc_arr.Add(new GDict { ["c"] = fn.Position, ["rx"] = fn.radius_x, ["ry"] = fn.radius_y, ["rz"] = fn.radius_z });
                        break;
                    case CaveFeatureNode.FeatureType.PILLAR:
                        pil_arr.Add(new GDict { ["u"] = fn.Position.X, ["s"] = fn.Position.Z, ["y0"] = fn.Position.Y, ["y1"] = fn.top_y, ["r_bot"] = fn.radius_x, ["r_top"] = fn.radius_top });
                        break;
                }
            }
            else if (child is Marker3D m)
            {
                if (m.Name == "SpawnMarker") data.spawn = m.Position;
                else if (m.Name == "SpawnLookAtMarker") data.spawn_look_at = m.Position;
            }
        }

        if (t_dict.Count > 0) { data.tunnels = t_dict; data.tunnel_leans = t_leans; }
        if (c_dict.Count > 0) { data.chambers = c_dict; data.chamber_leans = c_leans; }
        if (alc_arr.Count > 0) data.alcoves = alc_arr;
        if (pil_arr.Count > 0) data.pillars = pil_arr;
        return data;
    }

    public void export_layout_resource()
    {
        var data = collect_layout_data();
        var err = ResourceSaver.Save(data, layout_output_path);
        if (err == Error.Ok)
            print($"[CaveOriginNode] Saved CaveLayoutData to {layout_output_path}");
        else
            push_error($"[CaveOriginNode] Failed to save CaveLayoutData: {err}");
    }
}
