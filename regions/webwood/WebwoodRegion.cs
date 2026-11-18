using Godot;
using GDict = Godot.Collections.Dictionary;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WebwoodRegion : Node3D
{
    [Export] public WebwoodProfile profile;

    public Godot.Collections.Array<GDict> sticky_web_zones = new Godot.Collections.Array<GDict>();

    public WebwoodProfile get_profile()
    {
        if (profile == null)
        {
            profile = GD.Load<WebwoodProfile>("res://regions/webwood/webwood_default_profile.tres");
            if (profile == null)
                profile = new WebwoodProfile();
        }
        return profile;
    }

    public GDict get_effective_layout()
    {
        var p = get_profile();
        var layout = p.validated();
        Vector2 center = DVec2(layout, "center");

        var ts_m = GetNodeOrNull<Marker3D>("TrailStartMarker");
        if (ts_m != null)
            layout["trail_start"] = center + new Vector2(ts_m.Position.X, ts_m.Position.Z);

        var tb_m = GetNodeOrNull<Marker3D>("TrailBendMarker");
        if (tb_m != null)
            layout["trail_bend"] = center + new Vector2(tb_m.Position.X, tb_m.Position.Z);

        var snags_root = GetNodeOrNull("Snags");
        if (snags_root != null && snags_root.GetChildCount() > 0)
        {
            var snags = new Godot.Collections.Array<Vector2>();
            foreach (var ch in snags_root.GetChildren())
            {
                if (ch is Marker3D m)
                    snags.Add(new Vector2(m.Position.X, m.Position.Z));
            }
            if (snags.Count >= 5)
                layout["snag_offsets"] = snags;
        }

        var sat_root = GetNodeOrNull("Satellites");
        if (sat_root != null && sat_root.GetChildCount() > 0)
        {
            var sats = new Godot.Collections.Array<Vector2>();
            foreach (var ch in sat_root.GetChildren())
            {
                if (ch is Marker3D m)
                    sats.Add(center + new Vector2(m.Position.X, m.Position.Z));
            }
            if (sats.Count > 0)
                layout["satellites"] = sats;
        }

        if (!layout.ContainsKey("satellites"))
        {
            var sats = new Godot.Collections.Array<Vector2>();
            foreach (var offVar in DArr(layout, "satellite_offsets"))
                sats.Add(center + VVec2(offVar));
            layout["satellites"] = sats;
        }

        return layout;
    }

    public void sync_markers_from_profile()
    {
        var p = get_profile();
        var c = p.forest_center;
        var ts_m = GetNodeOrNull<Marker3D>("TrailStartMarker");
        if (ts_m != null)
            ts_m.Position = new Vector3(p.trail_start.X - c.X, 0.0f, p.trail_start.Y - c.Y);
        var tb_m = GetNodeOrNull<Marker3D>("TrailBendMarker");
        if (tb_m != null)
            tb_m.Position = new Vector3(p.trail_bend.X - c.X, 0.0f, p.trail_bend.Y - c.Y);
    }

    public bool is_in_sticky_web(Vector3 pos)
    {
        if (sticky_web_zones.Count == 0) return false;
        // The bounds do not depend on trail, nest or satellite markers. Read
        // the live profile without rebuilding their arrays on every ground tick.
        var p = get_profile();
        Vector2 center = p.forest_center;
        float f_rad = maxf(p.forest_radius, 30.0f);
        if (absf(pos.X - center.X) > f_rad || absf(pos.Z - center.Y) > f_rad)
            return false;
        var pxz = new Vector2(pos.X, pos.Z);
        foreach (var z in sticky_web_zones)
        {
            Vector2 zxz = DVec2(z, "xz");
            float r = DFloat(z, "radius");
            if (pxz.DistanceSquaredTo(zxz) <= r * r)
                return true;
        }
        return false;
    }
}
