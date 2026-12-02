using Godot;
using GDict = Godot.Collections.Dictionary;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveChamberNode : Node3D
{
    [Export] public string chamber_id = "collapse_hall";

    private float _radius_x = 10.0f;
    [Export(PropertyHint.Range, "2.0,80.0,0.5")]
    public float radius_x { get => _radius_x; set { _radius_x = value; _refresh_gizmo(); } }

    private float _radius_z = 10.0f;
    [Export(PropertyHint.Range, "2.0,80.0,0.5")]
    public float radius_z { get => _radius_z; set { _radius_z = value; _refresh_gizmo(); } }

    private float _height = 12.0f;
    [Export(PropertyHint.Range, "2.0,60.0,0.5")]
    public float height { get => _height; set { _height = value; _refresh_gizmo(); } }

    [Export(PropertyHint.Range, "-0.5,0.5,0.01")] public float bedding_lean = 0.0f;

    private bool _show_editor_gizmo = true;
    [Export]
    public bool show_editor_gizmo { get => _show_editor_gizmo; set { _show_editor_gizmo = value; _refresh_gizmo(); } }

    private MeshInstance3D _gizmo_mesh_inst = null;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
            _refresh_gizmo();
    }

    public GDict to_chamber_dict()
    {
        return new GDict { ["c"] = Position, ["rx"] = _radius_x, ["rz"] = _radius_z, ["h"] = _height };
    }

    private void _refresh_gizmo()
    {
        if (!Engine.IsEditorHint() || !IsInsideTree()) return;
        var edited_root = GetTree().EditedSceneRoot;
        bool in_cave_view = edited_root != null && (edited_root is CaveSystem || edited_root is CaveOriginNode);
        if (!_show_editor_gizmo || !in_cave_view)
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
            mat.AlbedoColor = new Color(0.95f, 0.85f, 0.25f, 0.9f);
            _gizmo_mesh_inst.MaterialOverride = mat;
            AddChild(_gizmo_mesh_inst);
        }
        _gizmo_mesh_inst.Visible = true;
        var im = new ImmediateMesh();
        im.SurfaceBegin(Mesh.PrimitiveType.Lines);
        int segs = 24;
        for (int i = 0; i < segs; i++)
        {
            float a0 = TAU * (float)i / (float)segs;
            float a1 = TAU * (float)(i + 1) / (float)segs;
            im.SurfaceAddVertex(new Vector3(cos(a0) * _radius_x, 0.0f, sin(a0) * _radius_z));
            im.SurfaceAddVertex(new Vector3(cos(a1) * _radius_x, 0.0f, sin(a1) * _radius_z));
            im.SurfaceAddVertex(new Vector3(cos(a0) * _radius_x, sin(a0) * _height * 0.5f + _height * 0.5f, 0.0f));
            im.SurfaceAddVertex(new Vector3(cos(a1) * _radius_x, sin(a1) * _height * 0.5f + _height * 0.5f, 0.0f));
            im.SurfaceAddVertex(new Vector3(0.0f, sin(a0) * _height * 0.5f + _height * 0.5f, cos(a0) * _radius_z));
            im.SurfaceAddVertex(new Vector3(0.0f, sin(a1) * _height * 0.5f + _height * 0.5f, cos(a1) * _radius_z));
        }
        im.SurfaceEnd();
        _gizmo_mesh_inst.Mesh = im;
    }
}
