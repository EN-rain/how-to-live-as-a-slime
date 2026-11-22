using System;
using System.Collections.Generic;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class OrbitCamera : Node3D
{
    [Export]
    public Camera3D camera;
    [Export]
    public Slime follow;
    [ExportGroup("Orbit & Feel")]
    [Export]
    public float theta = 0.45f;
    [Export]
    public float phi = 1.18f;
    [Export]
    public float radius = 5.4f;
    [Export]
    public float drag_sensitivity = 0.0055f;
    [Export]
    public bool invert_y = false;
    [Export]
    public float min_phi = 0.22f;
    [Export(PropertyHint.Range, "0.0,3.14159,0.01")]
    public float max_phi = 2.50f;
    [Export]
    public float rotation_smoothing = 18.0f;
    [ExportGroup("Zoom")]
    [Export]
    public float zoom_step = 0.5f;
    [Export]
    public float zoom_smoothing = 14.0f;
    [Export]
    public float min_radius_per_scale = 3.0f;
    [Export]
    public float max_radius_per_scale = 9.5f;
    [ExportGroup("Follow")]
    [Export]
    public float target_height_per_scale = 0.15f;
    [Export]
    public float liquid_height_drop = 0.55f;
    [Export]
    public float horizontal_follow_lerp = 16.0f;
    [Export]
    public float vertical_follow_lerp = 12.0f;
    [Export]
    public float velocity_lead_time = 0.08f;
    [Export]
    public float min_floor_clearance = 0.25f;
    [Export]
    public float floor_offset = 1.5f;
    [Export]
    public float follow_speed_threshold = -1.0f;
    [ExportGroup("Occlusion & Pitch Feel")]
    [Export(PropertyHint.Range, "0.0,0.5,0.01")]
    public float pitch_soft_limit_rad = 0.08f;
    [Export(PropertyHint.Range, "2.0,40.0,0.5")]
    public float occlusion_recovery_rate = 16.0f;
    [Export(PropertyHint.Range, "0.0,1.0,0.05")]
    public float look_up_framing_bias = 0.35f;
    public Vector3 target = Vector3.Zero;
    public float _target_theta = 0.45f;
    public float _target_phi = 1.18f;
    public float _target_radius = 5.4f;
    public float _current_occlusion_dist = 5.4f;
    private float _obstructedRadius = float.PositiveInfinity;
    private MouseButton _dragButton;
    public bool _dragging => _dragButton != MouseButton.None;
    public float _last_scale = 1.0f;
    public bool _engaged = false;
    public Vector3 _smoothed_vel = Vector3.Zero;
    public float _last_written_theta = 0.45f;
    public float _last_written_phi = 1.18f;
    public float _last_written_radius = 5.4f;
    public GDict _faded_occluders = new GDict();
    public GDict _occluder_group_cache = new GDict();

    public override void _Ready()
    {
        // _Process follows the interpolated slime each render frame. Do not interpolate
        // the rig and its Camera3D a second time on the physics clock.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _target_theta = theta;
        _target_phi = phi;
        _target_radius = radius;
        _last_written_theta = theta;
        _last_written_phi = phi;
        _last_written_radius = radius;
        _current_occlusion_dist = radius;
        if ((follow != null))
        {
            _last_scale = follow.slime_scale;
            Vector3 follow_pos = (follow.HasMethod("get_visual_position") ? follow.get_visual_position() : follow.GlobalPosition);
            target = (follow_pos + (Vector3.Up * ((target_height_per_scale * follow.slime_scale))));
            _update_camera((1.0f / 60.0f));
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMWindowFocusOut || what == NotificationWMMouseExit || what == NotificationPaused)
            _dragButton = MouseButton.None;
    }

    public bool _is_hud_menu_open()
    {
        if (!(IsInsideTree()))
        {
            return false;
        }
        Node hud = GetTree().GetFirstNodeInGroup("hud");
        return ((((hud != null) && is_instance_valid(hud)) && hud.HasMethod("is_menu_open")) && VBool(hud.Call("is_menu_open")));
    }

    public void snap_to_follow()
    {
        if (((follow == null) || !(is_instance_valid(follow))))
        {
            return;
        }
        float s = follow.slime_scale;
        Vector3 follow_pos = (follow.HasMethod("get_visual_position") ? follow.get_visual_position() : follow.GlobalPosition);
        target = new Vector3(follow_pos.X, ((follow_pos.Y + (target_height_per_scale * s)) - (((liquid_height_drop * s) * follow.liquid_amt))), follow_pos.Z);
        _smoothed_vel = Vector3.Zero;
        _dragButton = MouseButton.None;
        _engaged = true;
        _current_occlusion_dist = radius;
        _update_camera((1.0f / 60.0f));
    }

    // Releases may land on the HUD, which consumes events before _UnhandledInput.
    // Only begin an orbit over the game, but always end it on release.
    public override void _Input(InputEvent @event)
    {
        if (_dragging && @event is InputEventMouseButton button &&
            button.ButtonIndex == _dragButton && (!button.Pressed || button.Canceled))
            _dragButton = MouseButton.None;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            if (!_dragging) return;
            var held = _dragButton == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Middle;
            // Use this event's mask, not the global state from a later event in the same frame.
            if ((motion.ButtonMask & held) == 0 || !CanLook())
            {
                _dragButton = MouseButton.None;
                return;
            }
            Orbit(motion.Relative);
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event is InputEventMouseButton button)
        {
            if (!button.Pressed || button.Canceled || !CanLook()) return;
            // Godot can forward the wheel through a button even when clicks stop there.
            if (GetViewport().GuiGetHoveredControl() is { MouseFilter: Control.MouseFilterEnum.Stop })
                return;
            if (button.IsActionPressed("orbit_drag"))
            {
                _dragButton = button.ButtonIndex;
            }
            else if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                if (follow.dev_mode && button.AltPressed) return; // developer movement speed
                float steps = button.Factor > 0f ? button.Factor : 1f;
                _zoom((button.ButtonIndex == MouseButton.WheelUp ? -1f : 1f) * zoom_step * steps);
            }
            else return; // In particular, left click belongs to slime_poke.
            GetViewport().SetInputAsHandled();
            return;
        }

        // Desktop trackpad gestures and non-mouse zoom bindings.
        if (@event is InputEventPanGesture pan && CanLook())
            Orbit(pan.Delta * 12f);
        else if (@event is InputEventMagnifyGesture mag && CanLook())
            _zoom((1f - clampf(mag.Factor, 0.5f, 2f)) * 5f);
        else if (@event.IsActionPressed("zoom_in") && CanLook())
            _zoom(-zoom_step);
        else if (@event.IsActionPressed("zoom_out") && CanLook())
            _zoom(zoom_step);
    }

    private bool CanLook() => is_instance_valid(follow) && !follow.is_dead && !_is_hud_menu_open();

    private void Orbit(Vector2 delta)
    {
        _target_theta -= clampf(delta.X * drag_sensitivity, -0.35f, 0.35f);
        float pitch = clampf(delta.Y * drag_sensitivity, -0.35f, 0.35f);
        _target_phi = clampf(_target_phi + (invert_y ? pitch : -pitch), min_phi, max_phi);
    }

    private float LimitZoom(float distance, float scale)
    {
        // A new slime is only 0.36 scale. Keep the 5.4 m starting view inside
        // the zoom range, not outside a scaled-down 3.42 m maximum.
        float far = (follow.dev_mode ? 28f : max_radius_per_scale) * maxf(1f, scale);
        return clampf(distance, min_radius_per_scale * scale, far);
    }

    public void _zoom(float amount)
    {
        if (follow == null || amount == 0f) return;
        if (amount < 0f && _obstructedRadius < _target_radius)
        {
            // Zoom in from the visible boom, not an invisible point behind a wall.
            // A wall by itself must never discard the player's selected zoom.
            _target_radius = _obstructedRadius;
            radius = _last_written_radius = minf(radius, _obstructedRadius);
        }
        // Opposite wheel ticks undo each other, including fractional trackpad ticks.
        float exponent = amount * (follow.dev_mode ? 2.2f : 1.35f) / 4.2f;
        _target_radius = LimitZoom(_target_radius * exp(clampf(exponent, -8f, 8f)), follow.slime_scale);
    }

    public override void _Process(double _delta_d)
    {
        float delta = (float)_delta_d;
        if (((follow == null) || !(is_instance_valid(follow))))
        {
            return;
        }
        if ((absf((theta - _last_written_theta)) > 1e-5f))
        {
            _target_theta = theta;
        }
        if ((absf((phi - _last_written_phi)) > 1e-5f))
        {
            _target_phi = clampf(phi, min_phi, max_phi);
        }
        if ((absf((radius - _last_written_radius)) > 1e-5f))
        {
            _target_radius = radius;
        }
        if (!(_engaged))
        {
            float thr = follow_speed_threshold;
            if (((thr < 0.0f) && (follow.tuning != null)))
            {
                thr = follow.tuning.follow_speed_threshold;
            }
            if ((follow.speed01 > maxf(thr, 0.0f)))
            {
                _engaged = true;
            }
        }
        float dt = clampf(delta, 1e-4f, 0.1f);
        float s = follow.slime_scale;
        if ((absf((s - _last_scale)) > 1e-4f))
        {
            float ratio = (s / _last_scale);
            _target_radius = LimitZoom(_target_radius * ratio, s);
            radius = LimitZoom(radius * ratio, s);
            _current_occlusion_dist *= ratio;
            _last_scale = s;
        }
        if (_dragging && !CanLook()) _dragButton = MouseButton.None;
        // Smooth toward the commanded angle, never add momentum after release.
        theta = lerpf(theta, _target_theta, (1.0f - exp((-rotation_smoothing * dt))));
        phi = lerpf(phi, _target_phi, (1.0f - exp((-rotation_smoothing * dt))));
        _last_written_theta = theta;
        _last_written_phi = phi;
        radius = lerpf(radius, _target_radius, (1.0f - exp((-zoom_smoothing * dt))));
        _last_written_radius = radius;
        Vector3 follow_pos = (follow.HasMethod("get_visual_position") ? follow.get_visual_position() : follow.GlobalPosition);
        float target_look_y = ((follow_pos.Y + (target_height_per_scale * s)) - (((liquid_height_drop * s) * follow.liquid_amt)));
        Vector3 raw_vel = Vector3.Zero;
        if ((follow.motor != null))
        {
            raw_vel = new Vector3(follow.motor.velocity.X, 0.0f, follow.motor.velocity.Z);
        }
        _smoothed_vel = _smoothed_vel.Lerp(raw_vel, (1.0f - exp((-8.0f * dt))));
        if ((_engaged || follow.dev_mode))
        {
            Vector3 lead = (_smoothed_vel * velocity_lead_time);
            float goal_x = (follow_pos.X + lead.X);
            float goal_z = (follow_pos.Z + lead.Z);
            float h_dist_sq = ((((goal_x - target.X)) * ((goal_x - target.X))) + (((goal_z - target.Z)) * ((goal_z - target.Z))));
            if (((h_dist_sq > 400.0f) || (absf((target_look_y - target.Y)) > 20.0f)))
            {
                _smoothed_vel = Vector3.Zero;
                target.X = follow_pos.X;
                target.Z = follow_pos.Z;
                target.Y = target_look_y;
            }
            else
            {
                target.X = lerpf(target.X, goal_x, (1.0f - exp((-horizontal_follow_lerp * dt))));
                target.Z = lerpf(target.Z, goal_z, (1.0f - exp((-horizontal_follow_lerp * dt))));
                target.Y = lerpf(target.Y, target_look_y, (1.0f - exp((-vertical_follow_lerp * dt))));
            }
        }
        else
        {
            if ((absf((target_look_y - target.Y)) > 20.0f))
            {
                target.Y = target_look_y;
            }
            else
            {
                target.Y = lerpf(target.Y, target_look_y, (1.0f - exp((-vertical_follow_lerp * dt))));
            }
        }
        _update_camera(dt);
    }

    public void _update_camera(float dt = 0.016f)
    {
        if ((camera == null))
        {
            return;
        }
        float s = ((follow != null) ? follow.slime_scale : 1.0f);
        float pitch_start = 1.22f;
        float eff_phi = phi;
        float up_t = 0.0f;
        if ((phi > pitch_start))
        {
            eff_phi = (pitch_start + (0.42f * VFloat(tanh((((phi - pitch_start)) / 0.42f)))));
            float u_raw = clampf((((phi - pitch_start)) / maxf((max_phi - pitch_start), 0.01f)), 0.0f, 1.0f);
            up_t = ((u_raw * u_raw) * ((3.0f - (2.0f * u_raw))));
        }
        float eff_radius = (radius * lerpf(1.0f, 0.74f, up_t));
        Vector3 offset = new Vector3(((eff_radius * sin(eff_phi)) * sin(theta)), (eff_radius * cos(eff_phi)), ((eff_radius * sin(eff_phi)) * cos(theta)));
        Vector3 cam_pos = (target + offset);
        Vector3 look_target = (target + (Vector3.Up * (((up_t * s) * 3.1f))));
        _obstructedRadius = float.PositiveInfinity;
        bool noclip_cam = ((follow != null) && follow.is_dev_noclip_active());
        if (!(noclip_cam))
        {
            float follow_y = ((follow != null) ? ((follow.HasMethod("get_visual_position") ? follow.get_visual_position().Y : follow.GlobalPosition.Y)) : ((-1.2f + floor_offset)));
            float floor_y = ((follow != null) ? ((follow_y - floor_offset)) : -1.2f);
            cam_pos.Y = maxf(cam_pos.Y, (floor_y + min_floor_clearance));
            if ((IsInsideTree() && (GetWorld3D() != null)))
            {
                PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
                Vector3 to_cam = (cam_pos - target);
                float dist = to_cam.Length();
                if (((space != null) && (dist > 0.6f)))
                {
                    Vector3 dir = (to_cam / dist);
                    Vector3 ref_up = Vector3.Up;
                    if ((absf(dir.Dot(ref_up)) > 0.99f))
                    {
                        ref_up = new Vector3(sin(theta), 0.0f, cos(theta)).Normalized();
                    }
                    Vector3 cam_right = ref_up.Cross(dir).Normalized();
                    Vector3 cam_up = dir.Cross(cam_right).Normalized();
                    List<Vector3> whisker_offsets = new List<Vector3> { Vector3.Zero, (cam_right * 0.25f), (-cam_right * 0.25f), (cam_up * 0.22f), (-cam_up * 0.22f) };
                    float min_hit_dist = INF;
                    bool occluded = false;
                    GDict blocking_meshes = new GDict();
                    PhysicsRayQueryParameters3D ray = new PhysicsRayQueryParameters3D();
                    ray.CollisionMask = (uint)((1 | 4));
                    ray.CollideWithAreas = false;
                    foreach (Vector3 w_off in whisker_offsets)
                    {
                        ray.From = ((target + (dir * 0.35f)) + w_off);
                        ray.To = ((cam_pos + (dir * 0.35f)) + w_off);
                        GDict hit = space.IntersectRay(ray);
                        if (!((hit.Count == 0)))
                        {
                            if (_collect_fade_occluders(VObj<GodotObject>(hit["collider"]), VInt(hit["shape"]), blocking_meshes))
                            {
                                continue;
                            }
                            Vector3 hit_pos = VVec3(hit["position"]);
                            // A nearby cave wall takes priority over the preferred zoom minimum.
                            // Project side rays onto the boom so a lateral offset cannot add depth.
                            float hit_dist = maxf((hit_pos - target).Dot(dir) - 0.34f, camera.Near + 0.01f);
                            if ((hit_dist < min_hit_dist))
                            {
                                min_hit_dist = hit_dist;
                            }
                            occluded = true;
                        }
                    }
                    _update_occluder_fades(blocking_meshes, dt);
                    if (occluded)
                    {
                        if ((min_hit_dist < _current_occlusion_dist))
                        {
                            _current_occlusion_dist = minf(_current_occlusion_dist, min_hit_dist);
                        }
                        else
                        {
                            _current_occlusion_dist = lerpf(_current_occlusion_dist, min_hit_dist, (1.0f - exp((-5.0f * dt))));
                        }
                    }
                    else
                    {
                        _current_occlusion_dist = lerpf(_current_occlusion_dist, eff_radius, (1.0f - exp((-5.0f * dt))));
                    }
                    float safe_r = minf(dist, _current_occlusion_dist);
                    if (occluded && min_hit_dist < dist)
                        _obstructedRadius = radius * (safe_r / dist);
                    cam_pos = (target + (dir * safe_r));
                }
            }
        }
        else
        {
            _current_occlusion_dist = eff_radius;
            _update_occluder_fades(new GDict(), dt);
        }
        camera.GlobalPosition = cam_pos;
        Vector3 view_vec = (look_target - cam_pos);
        if ((view_vec.LengthSquared() > 1e-4f))
        {
            Vector3 v_norm = view_vec.Normalized();
            Vector3 up_vec = Vector3.Up;
            if ((absf(v_norm.Dot(up_vec)) > 0.99f))
            {
                up_vec = new Vector3(sin(theta), 0.0f, cos(theta)).Normalized();
            }
            camera.LookAt(look_target, up_vec);
        }
    }

    public bool _collect_fade_occluders(GodotObject collider, int shape_idx, GDict @out)
    {
        if (((collider == null) || !(is_instance_valid(collider))))
        {
            return false;
        }
        if (collider.HasMeta(new StringName("occluder_visual")))
        {
            Variant vis = collider.GetMeta(new StringName("occluder_visual"));
            if (((vis.VariantType == Variant.Type.Object && vis.AsGodotObject() is GeometryInstance3D) && is_instance_valid(((GeometryInstance3D)vis))))
            {
                @out[((GeometryInstance3D)vis)] = true;
                return true;
            }
        }
        if ((collider is CollisionObject3D))
        {
            CollisionObject3D co = (((CollisionObject3D)collider) as CollisionObject3D);
            int total_owner_shapes = 0;
            foreach (int oid in co.GetShapeOwners())
            {
                total_owner_shapes += co.ShapeOwnerGetShapeCount((uint)(oid));
            }
            if (((shape_idx < 0) || (shape_idx >= total_owner_shapes)))
            {
                return false;
            }
            uint owner_id = co.ShapeFindOwner(shape_idx);
            Node cs = (co.ShapeOwnerGetOwner(owner_id) as Node);
            if (((cs != null) && cs.HasMeta(new StringName("occluder_node"))))
            {
                string node_name = str(cs.GetMeta(new StringName("occluder_node"), ""));
                Node parent = co.GetParent();
                if ((!(string.IsNullOrEmpty(node_name)) && (parent != null)))
                {
                    string cache_key = FormatArgs("%d:%s", parent.GetInstanceId(), node_name);
                    GArray meshes = VArr(DGet(_occluder_group_cache, cache_key, new GArray()));
                    if ((meshes.Count == 0))
                    {
                        Node target_root = parent.GetNodeOrNull(node_name);
                        if ((target_root != null))
                        {
                            _gather_meshes_recursive(target_root, meshes);
                            _occluder_group_cache[cache_key] = meshes;
                        }
                    }
                    if (!((meshes.Count == 0)))
                    {
                        foreach (Variant m in meshes)
                        {
                            if (is_instance_valid(m))
                            {
                                @out[m] = true;
                            }
                        }
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public static void _gather_meshes_recursive(Node node, GArray @out)
    {
        if (((node is GeometryInstance3D) && !(((((GeometryInstance3D)node) is MultiMeshInstance3D)))))
        {
            @out.Add(((GeometryInstance3D)node));
        }
        foreach (Node ch in node.GetChildren())
        {
            _gather_meshes_recursive(ch, @out);
        }
    }

    public void _update_occluder_fades(GDict blocking_meshes, float dt)
    {
        const float TARGET_TRANSPARENCY = 0.74f;
        float fade_in_t = clampf((1.0f - exp((-14.0f * dt))), 0.0f, 1.0f);
        float fade_out_t = clampf((1.0f - exp((-10.0f * dt))), 0.0f, 1.0f);
        foreach (Variant m in new GArray(blocking_meshes.Keys))
        {
            if (!(is_instance_valid(m)))
            {
                continue;
            }
            GeometryInstance3D gi = VObj<GeometryInstance3D>(m);
            gi.Transparency = lerpf(gi.Transparency, TARGET_TRANSPARENCY, fade_in_t);
            _faded_occluders[gi] = true;
        }
        if ((_faded_occluders.Count == 0))
        {
            return;
        }
        GArray to_remove = new GArray();
        foreach (Variant m in new GArray(_faded_occluders.Keys))
        {
            if (!(is_instance_valid(m)))
            {
                to_remove.Add(m);
                continue;
            }
            if (blocking_meshes.ContainsKey(m))
            {
                continue;
            }
            GeometryInstance3D gi = VObj<GeometryInstance3D>(m);
            gi.Transparency = lerpf(gi.Transparency, 0.0f, fade_out_t);
            if ((gi.Transparency <= 0.01f))
            {
                gi.Transparency = 0.0f;
                to_remove.Add(m);
            }
        }
        foreach (Variant m in to_remove)
        {
            _faded_occluders.Remove(m);
        }
    }
}
