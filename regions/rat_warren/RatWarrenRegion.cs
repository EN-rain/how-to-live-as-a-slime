using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

[Tool]
[GlobalClass]
public partial class RatWarrenRegion : Node3D
{
    [Export] public RatWarrenProfile profile;

    private bool _preview_in_editor = true;
    [Export]
    public bool preview_in_editor
    {
        get => _preview_in_editor;
        set
        {
            _preview_in_editor = value;
            if (IsInsideTree() && Engine.IsEditorHint())
                _sync_editor_preview();
        }
    }

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
            _sync_editor_preview();
        else
            clear_editor_preview();
    }

    public void clear_editor_preview()
    {
        var prev = GetNodeOrNull("RatWarrenEditorPreview");
        if (prev != null)
            prev.QueueFree();
    }

    private void _sync_editor_preview()
    {
        clear_editor_preview();
        if (!_preview_in_editor) return;
        var prev = new Node3D();
        prev.Name = "RatWarrenEditorPreview";
        prev.Position = new Vector3(WorldLandmarks.RAT_WARREN_OFFSET.X, 0.0f, WorldLandmarks.RAT_WARREN_OFFSET.Y);
        AddChild(prev);
        var mat = CavePropFX.make_rock_shader_mat(new GDict
        {
            ["warm_tint"] = new Color(0.32f, 0.31f, 0.30f),
            ["cool_tint"] = new Color(0.18f, 0.21f, 0.26f),
            ["moss_tint"] = new Color(0.17f, 0.25f, 0.14f),
            ["floor_warm_tint"] = new Color(0.30f, 0.28f, 0.24f),
            ["floor_cool_tint"] = new Color(0.17f, 0.18f, 0.20f),
            ["noise_scale"] = 0.14f,
            ["macro_scale"] = 0.032f,
            ["roughness"] = 0.96f,
            ["cutout_radius"] = 8.2f,
            ["entrance_pos"] = new Vector3(WorldLandmarks.RAT_WARREN_BAKED.X, WorldLandmarks.RAT_FORECOURT_Y + 0.5f, 282.0f),
            ["entrance_glow"] = new Vector3(WorldLandmarks.RAT_WARREN_BAKED.X, WorldLandmarks.RAT_FORECOURT_Y + 2.5f, 280.0f),
            ["hub_glow"] = new Vector3(WorldLandmarks.RAT_WARREN_BAKED.X, 13.5f, 244.5f),
            ["ambient_floor"] = 0.22f,
        });
        var rock_tex = GD.Load<Texture2D>("res://assets/nature/Rocks_Diffuse.png");
        if (rock_tex != null)
        {
            mat.SetShaderParameter("rock_texture", rock_tex);
            mat.SetShaderParameter("floor_texture", rock_tex);
        }
        CavePropFX.mount_baked_cavern(prev, "res://terrain/cave/rat_warren", mat, false);
    }

    public RatWarrenProfile get_profile()
    {
        if (profile == null)
        {
            profile = GD.Load<RatWarrenProfile>("res://regions/rat_warren/rat_warren_default_profile.tres");
            if (profile == null)
                profile = new RatWarrenProfile();
        }
        return profile;
    }
}
