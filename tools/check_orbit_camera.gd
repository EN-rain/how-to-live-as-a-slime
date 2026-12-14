extends SceneTree
## Godot .NET: --headless --fixed-fps 60 --path . --script res://tools/check_orbit_camera.gd
## Use real viewport routing; a drag can begin and end within the same frame.

class MenuStub extends Node:
    var opened := false
    func is_menu_open() -> bool:
        return opened

var failures := 0
var checks := 0

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String) -> void:
    checks += 1
    if not ok:
        failures += 1
        push_error(label)

func button(index: MouseButton, down: bool, mask: int = 0, alt := false, amount := 1.0) -> void:
    var e := InputEventMouseButton.new()
    e.position = Vector2(200, 200)
    e.button_index = index
    e.button_mask = mask
    e.pressed = down
    e.alt_pressed = alt
    e.factor = amount
    root.push_input(e, true)

func move_mouse(mask: int) -> void:
    var e := InputEventMouseMotion.new()
    e.position = Vector2(212, 207)
    e.relative = Vector2(12, 7)
    e.button_mask = mask
    root.push_input(e, true)

func wheel(index: MouseButton, alt := false, amount := 1.0) -> void:
    button(index, true, 0, alt, amount)
    button(index, false, 0, alt, amount)

func run() -> void:
    var menu := MenuStub.new()
    root.add_child(menu)
    menu.add_to_group("hud")
    # Keep the follow target off-tree so no gameplay world or save is needed.
    var slime = load("res://scripts/Slime.cs").new()
    slime.slime_scale = slime.start_scale
    var rig = load("res://scripts/OrbitCamera.cs").new()
    rig.camera = Camera3D.new()
    rig.add_child(rig.camera)
    rig.follow = slime
    root.add_child(rig)
    await process_frame
    check(not rig.camera.is_physics_interpolated(), "manual camera must not be interpolated twice")
    var start := Vector2(rig._target_theta, rig._target_phi)
    move_mouse(0)
    button(MOUSE_BUTTON_LEFT, true, MOUSE_BUTTON_MASK_LEFT)
    move_mouse(MOUSE_BUTTON_MASK_LEFT)
    button(MOUSE_BUTTON_LEFT, false)
    check(start == Vector2(rig._target_theta, rig._target_phi), "idle and poke must not rotate")
    for key in [MOUSE_BUTTON_RIGHT, MOUSE_BUTTON_MIDDLE]:
        var mask := 1 << (int(key) - 1)
        var before := Vector2(rig._target_theta, rig._target_phi)
        button(key, true, mask)
        move_mouse(mask)
        button(key, false)
        var after := Vector2(rig._target_theta, rig._target_phi)
        check(after.x < before.x and after.y < before.y, "both drag axes: %d" % key)
        move_mouse(mask)
        await process_frame
        check(after == Vector2(rig._target_theta, rig._target_phi), "released drag must not coast")

    var yaw: float = rig._target_theta
    button(MOUSE_BUTTON_RIGHT, true, MOUSE_BUTTON_MASK_RIGHT)
    move_mouse(MOUSE_BUTTON_MASK_LEFT)
    move_mouse(MOUSE_BUTTON_MASK_RIGHT)
    button(MOUSE_BUTTON_RIGHT, false)
    check(rig._target_theta == yaw, "another held button must not prolong a drag")
    button(MOUSE_BUTTON_RIGHT, true, MOUSE_BUTTON_MASK_RIGHT)
    rig.notification(Node.NOTIFICATION_WM_WINDOW_FOCUS_OUT)
    move_mouse(MOUSE_BUTTON_MASK_RIGHT)
    button(MOUSE_BUTTON_RIGHT, false)
    check(rig._target_theta == yaw, "focus loss must end drag")

    var distance: float = rig._target_radius
    menu.opened = true
    button(MOUSE_BUTTON_RIGHT, true, MOUSE_BUTTON_MASK_RIGHT)
    move_mouse(MOUSE_BUTTON_MASK_RIGHT)
    button(MOUSE_BUTTON_RIGHT, false)
    wheel(MOUSE_BUTTON_WHEEL_UP)
    menu.opened = false
    check(rig._target_theta == yaw and rig._target_radius == distance, "menu must block input")
    slime.dev_mode = true
    wheel(MOUSE_BUTTON_WHEEL_UP, true)
    slime.dev_mode = false
    check(rig._target_radius == distance, "preserve developer Alt+wheel")
    wheel(MOUSE_BUTTON_WHEEL_DOWN)
    check(rig._target_radius > distance, "first tick can zoom out from the real spawn scale")
    wheel(MOUSE_BUTTON_WHEEL_UP)
    check(is_equal_approx(rig._target_radius, distance), "opposite wheel ticks restore spawn framing")
    wheel(MOUSE_BUTTON_WHEEL_UP)
    var closer: float = rig._target_radius
    var initial_eye: float = rig.target.distance_to(rig.camera.global_position)
    for i in 12: await process_frame
    var nearer_eye: float = rig.target.distance_to(rig.camera.global_position)
    check(nearer_eye < initial_eye, "smoothed camera actually moves closer")
    wheel(MOUSE_BUTTON_WHEEL_DOWN)
    for i in 12: await process_frame
    var farther_eye: float = rig.target.distance_to(rig.camera.global_position)
    check(farther_eye > nearer_eye, "smoothed camera actually moves farther away")
    print("CAMERA physical boom = ", initial_eye, " -> ", nearer_eye, " -> ", farther_eye)
    check(closer < distance and is_equal_approx(rig._target_radius, distance), "zoom out immediately after zooming in")
    wheel(MOUSE_BUTTON_WHEEL_UP, false, 0.5)
    var near: float = rig._target_radius
    wheel(MOUSE_BUTTON_WHEEL_DOWN)
    check(near < distance and rig._target_radius > distance, "wheel direction and fractional steps")
    for i in 36: wheel(MOUSE_BUTTON_WHEEL_UP)
    check(is_equal_approx(rig._target_radius, rig.min_radius_per_scale * slime.slime_scale), "minimum radius")
    for i in 36: wheel(MOUSE_BUTTON_WHEEL_DOWN)
    check(is_equal_approx(rig._target_radius, rig.max_radius_per_scale), "maximum radius")

    # Zoom must not push the camera through the same collision layer used by caves.
    var wall := StaticBody3D.new()
    var surface := CollisionShape3D.new()
    var rock := SphereShape3D.new()
    rock.radius = 0.65
    surface.shape = rock
    wall.add_child(surface)
    wall.collision_layer = 1
    var direction: Vector3 = rig.target.direction_to(rig.camera.global_position)
    wall.position = rig.target + direction * 3.4
    root.add_child(wall)
    await physics_frame
    await physics_frame
    rig._update_camera(0.016)
    var close: float = rig.target.distance_to(rig.camera.global_position)
    check(close < 2.8, "terrain between target and eye must limit zoom")
    var chosen: float = rig._target_radius
    check(is_equal_approx(chosen, rig.max_radius_per_scale), "obstruction retains requested radius")
    wheel(MOUSE_BUTTON_WHEEL_UP)
    check(rig._target_radius < close, "inward tick starts at visible distance under obstruction")
    for i in 36: wheel(MOUSE_BUTTON_WHEEL_DOWN)
    rig.radius = chosen
    rig._update_camera(0.016)
    check(rig.target.distance_to(rig.camera.global_position) < 2.8, "outward zoom must not pass through wall")
    wall.position = rig.target + direction * 1.45
    await physics_frame
    await physics_frame
    rig._update_camera(0.016)
    check(rig.target.distance_to(rig.camera.global_position) < 0.8, "tight wall closer than the old minimum must stop the eye")
    wall.free()
    await physics_frame
    for i in 8: rig._update_camera(0.05)
    check(rig.target.distance_to(rig.camera.global_position) > close + 1.0, "recover after obstruction clears")
    rig.free()
    slime.free()
    menu.free()
    print("CAMERA ", checks - failures, "/", checks, " passed")
    quit(0 if failures == 0 else 1)
