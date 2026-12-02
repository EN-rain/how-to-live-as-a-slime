using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class CaveFeatureNode : Node3D
{
    public enum FeatureType
    {
        POOL,
        SKYLIGHT,
        MOUND,
        RUBBLE_CREST,
        WATERFALL,
        UNDERGROUND_LAKE,
        LAKE_ABYSS_PIT,
        ALCOVE,
        PILLAR,
    }

    private FeatureType _feature_type = FeatureType.ALCOVE;
    [Export] public FeatureType feature_type { get => _feature_type; set { _feature_type = value; _refresh_gizmo(); } }

    private float _radius_x = 6.0f;
    [Export] public float radius_x { get => _radius_x; set { _radius_x = value; _refresh_gizmo(); } }

    private float _radius_y = 4.0f;
    [Export] public float radius_y { get => _radius_y; set { _radius_y = value; _refresh_gizmo(); } }

    private float _radius_z = 6.0f;
    [Export] public float radius_z { get => _radius_z; set { _radius_z = value; _refresh_gizmo(); } }

    [Export] public float radius_top = 2.0f;
    [Export] public float water_y = 17.35f;
    [Export] public float rise = 2.0f;
    [Export] public float yaw = 0.0f;
    [Export] public float top_y = 30.0f;

    private bool _show_editor_gizmo = true;
    [Export] public bool show_editor_gizmo { get => _show_editor_gizmo; set { _show_editor_gizmo = value; _refresh_gizmo(); } }

    private MeshInstance3D _gizmo_mesh_inst = null;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
            _refresh_gizmo();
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
            mat.AlbedoColor = new Color(0.45f, 0.95f, 0.55f, 0.9f);
            _gizmo_mesh_inst.MaterialOverride = mat;
            AddChild(_gizmo_mesh_inst);
        }
        _gizmo_mesh_inst.Visible = true;
        var im = new ImmediateMesh();
        im.SurfaceBegin(Mesh.PrimitiveType.Lines);
        int segs = 16;
        for (int i = 0; i < segs; i++)
        {
            float a0 = TAU * (float)i / (float)segs;
            float a1 = TAU * (float)(i + 1) / (float)segs;
            im.SurfaceAddVertex(new Vector3(cos(a0) * _radius_x, 0.0f, sin(a0) * _radius_z));
            im.SurfaceAddVertex(new Vector3(cos(a1) * _radius_x, 0.0f, sin(a1) * _radius_z));
        }
        im.SurfaceEnd();
        _gizmo_mesh_inst.Mesh = im;
    }
}
