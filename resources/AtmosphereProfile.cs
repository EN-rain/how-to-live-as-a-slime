using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class AtmosphereProfile : Resource
{
    [ExportGroup("Interior Ambient & Fog")]
    [Export] public Color hall_ambient_color = new Color(0.30f, 0.30f, 0.32f, 1.0f);
    [Export] public Color grotto_ambient_color = new Color(0.16f, 0.23f, 0.33f, 1.0f);
    [Export] public Color hall_fog_color = new Color(0.15f, 0.16f, 0.19f, 1.0f);
    [Export] public Color grotto_fog_color = new Color(0.06f, 0.12f, 0.19f, 1.0f);

    [ExportGroup("Exterior Regional Tints")]
    [Export] public Color alpine_fog_color = new Color(0.84f, 0.90f, 0.97f, 1.0f);
    [Export] public Color webwood_ambient_tint = new Color(0.25f, 0.39f, 0.43f, 1.0f);
    [Export] public Color webwood_fog_tint = new Color(0.24f, 0.37f, 0.41f, 1.0f);
    [Export] public Color ruins_ambient_tint = new Color(0.42f, 0.53f, 0.45f, 1.0f);
    [Export] public Color wolf_ambient_tint = new Color(0.62f, 0.72f, 0.84f, 1.0f);
    [Export] public Color wolf_fog_tint = new Color(0.54f, 0.63f, 0.72f, 1.0f);

    [ExportGroup("Blend Distances")]
    [Export] public Vector2 webwood_fade_range = new Vector2(75.0f, 165.0f);
    [Export] public Vector2 ruins_fade_range = new Vector2(68.0f, 156.0f);
    [Export] public Vector2 wolf_fade_range = new Vector2(48.0f, 124.0f);
}
