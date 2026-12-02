using Godot;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WeatherProfile : Resource
{
    [ExportGroup("State Durations (Seconds)")]
    [Export] public Vector2 clear_duration_range = new Vector2(95.0f, 165.0f);
    [Export] public Vector2 cloudy_duration_range = new Vector2(35.0f, 55.0f);
    [Export] public Vector2 light_rain_duration_range = new Vector2(40.0f, 75.0f);
    [Export] public Vector2 heavy_rain_duration_range = new Vector2(30.0f, 55.0f);
    [Export] public Vector2 clearing_duration_range = new Vector2(25.0f, 40.0f);

    [ExportGroup("Transitions")]
    [Export(PropertyHint.Range, "0.0,1.0,0.05")] public float cloudy_to_rain_chance = 0.65f;
    [Export(PropertyHint.Range, "0.0,1.0,0.05")] public float light_to_heavy_chance = 0.45f;
}
