using System.Collections.Generic;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveTunnelNode : Path3D
{
    [Export] public string tunnel_id = "twilight_passage";
    [Export] public bool is_crawlway = false;
    [Export] public bool is_ledge_route = false;
    [Export] public bool is_stream_path = false;
    [Export(PropertyHint.Range, "-0.5,0.5,0.01")] public float bedding_lean = 0.0f;
    [Export] public float default_width = 11.0f;
    [Export] public float default_height = 8.0f;
    [Export] public float[] widths = System.Array.Empty<float>();
    [Export] public float[] heights = System.Array.Empty<float>();

    private bool _show_editor_gizmo = true;
    [Export] public bool show_editor_gizmo { get => _show_editor_gizmo; set { _show_editor_gizmo = value; _refresh_gizmo(); } }

    private MeshInstance3D _gizmo_mesh_inst = null;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            CurveChanged += _refresh_gizmo;
            _refresh_gizmo();
        }
    }

    public GArray to_tunnel_nodes()
    {
        var @out = new GArray();
        if (Curve == null) return @out;
        int cnt = Curve.PointCount;
        for (int i = 0; i < cnt; i++)
        {
            var local_p = Position + Curve.GetPointPosition(i);
            float w = (widths != null && i < widths.Length) ? widths[i] : default_width;
            float h = (heights != null && i < heights.Length) ? heights[i] : default_height;
            @out.Add(new GDict { ["p"] = local_p, ["w"] = w, ["h"] = h });
        }
        return @out;
    }

    public Godot.Collections.Array<Vector3> to_point_array()
    {
        var @out = new Godot.Collections.Array<Vector3>();
        if (Curve == null) return @out;
        for (int i = 0; i < Curve.PointCount; i++)
            @out.Add(Position + Curve.GetPointPosition(i));
        return @out;
    }

    public void set_from_tunnel_nodes(GArray nodes, float lean = 0.0f)
    {
        bedding_lean = lean;
        var c = new Curve3D();
        var ws = new List<float>();
        var hs = new List<float>();
        foreach (var n in nodes)
        {
            var d = VDict(n);
            c.AddPoint(DVec3(d, "p"));
            ws.Add(DFloat(d, "w", default_width));
            hs.Add(DFloat(d, "h", default_height));
        }
        Curve = c;
        widths = ws.ToArray();
        heights = hs.ToArray();
        _refresh_gizmo();
    }

    public void set_from_points(GArray pts, float lean = 0.0f)
    {
        bedding_lean = lean;
        var c = new Curve3D();
        foreach (var p in pts)
            c.AddPoint(VVec3(p));
        Curve = c;
        _refresh_gizmo();
    }

    public void set_from_points(Godot.Collections.Array<Vector3> pts, float lean = 0.0f)
    {
        bedding_lean = lean;
        var c = new Curve3D();
        foreach (var p in pts)
            c.AddPoint(p);
        Curve = c;
        _refresh_gizmo();
    }

    private void _refresh_gizmo()
    {
        if (!Engine.IsEditorHint() || !IsInsideTree()) return;
        var edited_root = GetTree().EditedSceneRoot;
        bool in_cave_view = edited_root != null && (edited_root is CaveSystem || edited_root is CaveOriginNode);
        if (!_show_editor_gizmo || !in_cave_view || Curve == null || Curve.PointCount < 2)
        {
            if (_gizmo_mesh_inst != null) _gizmo_mesh_inst.Visible = false;
            return;
        }
        if (_gizmo_mesh_inst == null)
        {
            _gizmo_mesh_inst = new MeshInstance3D();
            _gizmo_mesh_inst.Name = "_EditorGizmo";
            _gizmo_mesh_inst.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            var mat = new StandardMaterial3D();
            mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            mat.AlbedoColor = !is_crawlway ? new Color(0.25f, 0.90f, 1.0f, 0.9f) : new Color(1.0f, 0.55f, 0.2f, 0.9f);
            _gizmo_mesh_inst.MaterialOverride = mat;
            AddChild(_gizmo_mesh_inst);
        }
        _gizmo_mesh_inst.Visible = true;
        var im = new ImmediateMesh();
        im.SurfaceBegin(Mesh.PrimitiveType.Lines);
        for (int i = 0; i < Curve.PointCount - 1; i++)
        {
            var a = Curve.GetPointPosition(i);
            var b = Curve.GetPointPosition(i + 1);
            float wa = (widths != null && i < widths.Length) ? widths[i] : default_width;
            float ha = (heights != null && i < heights.Length) ? heights[i] : default_height;
            float wb = (widths != null && i + 1 < widths.Length) ? widths[i + 1] : default_width;
            float hb = (heights != null && i + 1 < heights.Length) ? heights[i + 1] : default_height;
            var dir = b - a;
            dir.Y = 0.0f;
            var side = Vector3.Right;
            if (dir.LengthSquared() > 1e-4f)
                side = dir.Normalized().Cross(Vector3.Up).Normalized();
            im.SurfaceAddVertex(a);
            im.SurfaceAddVertex(b);
            im.SurfaceAddVertex(a + new Vector3(0, ha, 0));
            im.SurfaceAddVertex(b + new Vector3(0, hb, 0));
            im.SurfaceAddVertex(a + side * (wa * 0.5f));
            im.SurfaceAddVertex(b + side * (wb * 0.5f));
            im.SurfaceAddVertex(a - side * (wa * 0.5f));
            im.SurfaceAddVertex(b - side * (wb * 0.5f));
        }
        im.SurfaceEnd();
        _gizmo_mesh_inst.Mesh = im;
    }
}
