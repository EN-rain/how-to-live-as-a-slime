using Godot;

namespace HowToLiveAsASlime;

public partial class Slime
{
    private MeshInstance3D _contactShade;
    private ShaderMaterial _shadeMaterial;
    private float _shadeWeight;

    private void BuildContactShade()
    {
        var shader = GD.Load<Shader>("res://shaders/gel_contact.gdshader");
        if (shader == null) return;
        _shadeMaterial = new ShaderMaterial { Shader = shader };
        _contactShade = new MeshInstance3D
        {
            Name = "GelContact",
            Mesh = new PlaneMesh { Size = Vector2.One * 2f },
            MaterialOverride = _shadeMaterial,
            PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false
        };
        AddChild(_contactShade);
    }

    // Reuse the motor's real support plane rather than querying physics
    // again from _Process. Move on the interpolated foot, not the last tick.
    private void DrawContactShade(Vector3 foot, float size)
    {
        if (_contactShade == null || motor == null || model == null) return;
        Vector3 up = motor.ground_normal;
        bool valid = motor.has_real_support && !motor.in_water && !(dev_mode && dev_fly) && up.IsFinite() && up.Y > .45f && body.Visible;
        float radius = Mathf.Max(.04f,model.rest_max_radius * size * model.spread);
        float lift = Mathf.Max(0f, foot.Y - motor.support_y);
        float fade = 1f - Mathf.SmoothStep(.03f, 1.1f + radius * 2f, lift);
        float weight = valid ? fade : 0f;
        if (Mathf.Abs(weight - _shadeWeight) > .008f)
        {
            _shadeWeight = weight;
            _shadeMaterial.SetShaderParameter("weight",weight);
        }
        if (weight < .01f)
        {
            if (_contactShade.Visible) _contactShade.Visible=false;
            return;
        }
        if (!_contactShade.Visible) _contactShade.Visible=true;
        Vector3 side = up.Cross(Vector3.Back).Normalized();
        float extent = radius * (2.06f + .36f * spread_x + .24f * (1f - weight));
        var basis = new Basis(side * extent, up, side.Cross(up) * extent);
        // Covers decorative stone courses sitting up to 6 cm above the
        // terrain collision. Retain that gap when traversing an incline.
        Vector3 rel = foot - VillageBuilder.VILLAGE_CENTER;
        float raised = Mathf.Abs(rel.X) < VillageBuilder.VILLAGE_RADIUS_X &&
            Mathf.Abs(rel.Z) < VillageBuilder.VILLAGE_RADIUS_Z ? .081f : .056f;
        float support = motor.support_y + ((GlobalPosition.X - foot.X) * up.X +
            (GlobalPosition.Z - foot.Z) * up.Z) / up.Y;
        var anchor = new Vector3(foot.X, support + raised, foot.Z);
        _contactShade.GlobalTransform = new Transform3D(basis,anchor);
    }
}
