using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class SlimeTuning : Resource
{
    [ExportGroup("Movement")]
    [Export] public float walk_speed = 3.0f;
    [Export] public float run_speed = 10.0f;
    [Export] public float liquid_speed = 2.2f;
    [Export] public float velocity_response = 8.0f;
    [Export] public float arena_radius = 4200.0f;
    [Export] public float max_step_fraction = 0.3f;
    [Export] public float gravity = 22.0f;
    [Export] public float climb_reach = 0.40f;
    [Export] public float liquid_climb_reach = 0.30f;
    [Export] public int slide_iterations = 4;
    [Export] public int recovery_iterations = 6;
    [Export] public bool use_analytic_slime_collision = true;

    [ExportGroup("Solver Quality")]
    [Export(PropertyHint.Range, "2,32,1")] public int max_probe_steps = 12;
    [Export(PropertyHint.Range, "1,8,1")] public int min_probe_steps = 2;
    [Export(PropertyHint.Range, "1,16,1")] public int max_move_substeps = 6;

    [ExportGroup("Size")]
    [Export] public float start_scale = 0.36f;
    [Export] public float scale_response = 3.5f;
    [Export] public float reference_radius = 1.6f;
    [Export] public float melt = 0.28f;
    [Export] public float volume_radius = 1.6f;

    [ExportGroup("World")]
    [Export] public float floor_y = -45.0f;

    [ExportGroup("Shape and Traversal")]
    [Export(PropertyHint.Range, "0.05,1.0,0.01")] public float liquid_height_ratio = 0.22f;
    [Export] public float liquid_spread_ratio = 2.13f;
    [Export(PropertyHint.Range, "0.05,1.0,0.01")] public float min_normal_squeeze = 0.18f;
    [Export(PropertyHint.Range, "0.05,1.0,0.01")] public float min_liquid_squeeze = 0.12f;
    [Export(PropertyHint.Range, "0.02,1.0,0.01")] public float min_liquid_height_ratio = 0.22f;
    [Export] public bool allow_normal_vertical_compression = true;
    [Export] public float skin = 0.02f;
    [Export] public bool use_passage_fsm = true;
    [Export] public float squeeze_elongation = 0.0f;
    [Export] public float squeeze_height_gain = 0.0f;
    [Export] public float squeeze_in_rate = 36.0f;
    [Export] public float squeeze_out_rate = 8.0f;
    [Export] public float liquid_blend_rate = 2.8f;

    [ExportGroup("Crawl and lean")]
    [Export] public float crawl_rate = 2.6f;
    [Export] public float speed_for_full_crawl = 3.0f;
    [Export] public float lean_gain = 0.35f;
    [Export] public float lean_stiffness = 60.0f;
    [Export] public float lean_damping = 7.0f;
    [Export] public float ripple_base = 0.12f;
    [Export] public float ripple_per_speed = 0.45f;

    [ExportGroup("Poke")]
    [Export] public float poke_strength = 0.55f;
    [Export] public float poke_downward = 0.25f;

    [ExportGroup("Eyes")]
    [Export] public float facing_response = 8.0f;
    [Export] public float moving_threshold = 0.3f;
    [Export] public float blink_period = 4.0f;
    [Export] public float blink_start = 3.85f;
    [Export] public float blink_closed_amount = 0.12f;
    [Export] public float start_facing = 0.45f;

    [ExportGroup("Consumption")]
    [Export] public float devour_duration = 1.6f;
    [Export] public float eat_time = 0.8f;
    [Export] public float eat_linger = 2.0f;
    [Export] public float edible_volume_ratio = 0.98f;

    [ExportGroup("Fission and Merge")]
    [Export] public float fission_duration = 0.58f;
    [Export] public float bud_duration = 0.58f;
    [Export] public float merge_duration = 0.42f;
    [Export] public float min_split_scale = 0.20f;
    [Export] public bool use_coupled_split = true;
    [Export] public float merge_range_factor = 2.5f;

    [ExportGroup("AI")]
    [Export] public float follow_distance = 3.2f;
    [Export] public float follower_catch_up_distance = 8.0f;
    [Export] public float follower_stuck_time = 3.0f;
    [Export] public float roamer_stuck_time = 2.5f;
    [Export] public float roamer_recover_time = 2.5f;
    [Export] public float breadcrumb_interval = 0.1f;
    [Export] public int breadcrumb_limit = 120;

    [ExportGroup("Jump")]
    [Export] public float jump_min_height = 1.8f;
    [Export] public float jump_max_height = 4.0f;
    [Export] public float jump_charge_time = 0.50f;
    [Export] public float jump_charge_move_mult = 0.55f;
    [Export] public float jump_coyote_time = 0.12f;
    [Export] public float jump_buffer_time = 0.12f;
    [Export] public float jump_water_min_height = 1.4f;
    [Export] public float jump_water_max_height = 2.8f;
    [Export] public float jump_forward_min_speed = 8.0f;
    [Export] public float jump_forward_max_speed = 15.0f;
    [Export(PropertyHint.Range, "0.05,1.0,0.05")] public float jump_air_control = 0.35f;

    [ExportGroup("Camera")]
    [Export] public float follow_speed_threshold = 0.01f;

    [ExportGroup("Hazards & Ocean")]
    [Export(PropertyHint.Range, "0.1,1.0,0.02")] public float sticky_web_speed_mult = 0.56f;
    [Export(PropertyHint.Range, "10.0,300.0,5.0")] public float ocean_warning_distance = 80.0f;
    [Export(PropertyHint.Range, "20.0,400.0,5.0")] public float ocean_lethal_distance = 130.0f;
    [Export(PropertyHint.Range, "0.12,0.60,0.01")] public float lethal_scale_threshold = 0.15f;

    public float get_validated_ocean_lethal_distance()
    {
        return maxf(ocean_lethal_distance, ocean_warning_distance + 10.0f);
    }

    public float volume_per_scale_cubed()
    {
        return (4.0f / 3.0f) * PI * pow(volume_radius, 3.0f);
    }

    public void validate()
    {
        reference_radius = maxf(reference_radius, 0.1f);
        volume_radius = maxf(volume_radius, 0.1f);
        arena_radius = maxf(arena_radius, 1.0f);
        max_step_fraction = clampf(max_step_fraction, 0.05f, 1.0f);
        slide_iterations = maxi(slide_iterations, 1);
        recovery_iterations = maxi(recovery_iterations, 1);
        gravity = maxf(gravity, 0.0f);
        jump_min_height = maxf(jump_min_height, 0.1f);
        jump_max_height = maxf(jump_max_height, jump_min_height);
        jump_charge_time = maxf(jump_charge_time, 0.05f);
        jump_charge_move_mult = clampf(jump_charge_move_mult, 0.0f, 1.0f);
        jump_coyote_time = maxf(jump_coyote_time, 0.0f);
        jump_buffer_time = maxf(jump_buffer_time, 0.0f);
        jump_forward_min_speed = maxf(jump_forward_min_speed, 0.0f);
        jump_forward_max_speed = maxf(jump_forward_max_speed, jump_forward_min_speed);
        jump_air_control = clampf(jump_air_control, 0.05f, 1.0f);
        scale_response = maxf(scale_response, 0.1f);
        velocity_response = maxf(velocity_response, 0.1f);
        climb_reach = maxf(climb_reach, 0.0f);
        liquid_climb_reach = maxf(liquid_climb_reach, 0.0f);
        skin = clampf(skin, 0.0f, 0.25f);
        melt = clampf(melt, 0.0f, 1.5f);
        liquid_height_ratio = clampf(liquid_height_ratio, 0.02f, 1.0f);
        liquid_spread_ratio = maxf(liquid_spread_ratio, 0.2f);
        min_liquid_squeeze = clampf(min_liquid_squeeze, 0.05f, 1.0f);
        min_normal_squeeze = clampf(min_normal_squeeze, min_liquid_squeeze, 1.0f);
        min_liquid_height_ratio = clampf(min_liquid_height_ratio, 0.02f, minf(1.0f, liquid_height_ratio));
        fission_duration = maxf(fission_duration, 0.1f);
        bud_duration = maxf(bud_duration, 0.1f);
        merge_duration = maxf(merge_duration, 0.05f);
        min_split_scale = clampf(min_split_scale, 0.05f, 0.99f);
        max_probe_steps = clampi(max_probe_steps, 2, 64);
        min_probe_steps = clampi(min_probe_steps, 1, max_probe_steps);
        max_move_substeps = clampi(max_move_substeps, 1, 32);
    }
}
