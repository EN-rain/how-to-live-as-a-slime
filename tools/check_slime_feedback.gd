extends SceneTree
## Run after the .NET build, with temporary APPDATA or XDG_DATA_HOME:
## godot --headless --path . --script res://tools/check_slime_feedback.gd
## Drives the real motor into a static wall and reads the production material.

const STEP := 1.0 / 60.0
const SLIME := preload("res://scenes/slime.tscn")
var player
var material: ShaderMaterial
var fails := 0
var proof_dir := OS.get_environment("SLIME_FEEDBACK_PROOF")

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String) -> void:
    if not ok: fails += 1
    print("FEEDBACK ", "PASS " if ok else "FAIL ", label)

func solid(parent: Node, at: Vector3, size: Vector3) -> void:
    var body := StaticBody3D.new()
    body.position = at
    body.collision_layer = 4
    body.collision_mask = 0
    var shape := BoxShape3D.new()
    shape.size = size
    var collider := CollisionShape3D.new()
    collider.shape = shape
    body.add_child(collider)
    parent.add_child(body)

func paint(at: float) -> Vector3:
    # Evaluate the regular body render callback at one exact interpolated time.
    player._time = at + (1.0 - Engine.get_physics_interpolation_fraction()) / Engine.physics_ticks_per_second
    player._process(0.0)
    return material.get_shader_parameter("uSideDent")

func setup_proof(stage: Node3D) -> void:
    # Optional close-ups are a render fixture, not screenshots of the live world.
    root.size = Vector2i(800, 600)
    var camera := Camera3D.new()
    stage.add_child(camera)
    camera.fov = 34.0
    camera.position = Vector3(1.1, 1.75, 4.2)
    camera.look_at(Vector3(-0.22, 0.85, 0), Vector3.UP)
    camera.current = true
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color(0.20, 0.27, 0.31)
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color(0.8, 0.91, 1.0)
    env.ambient_light_energy = 0.9
    var sky := WorldEnvironment.new()
    sky.environment = env
    stage.add_child(sky)
    var light := DirectionalLight3D.new()
    light.rotation_degrees = Vector3(-48, -25, 0)
    stage.add_child(light)
    var floor_mesh := MeshInstance3D.new()
    var ground := BoxMesh.new()
    ground.size = Vector3(30, 1, 30)
    var ground_mat := StandardMaterial3D.new()
    ground_mat.albedo_color = Color(0.42, 0.38, 0.33)
    floor_mesh.mesh = ground
    floor_mesh.material_override = ground_mat
    floor_mesh.position.y = -0.52
    stage.add_child(floor_mesh)

func photo(at: float, label: String) -> void:
    # Pin interpolation to the current physical location before sampling.
    player._prev_global_pos = player.global_position
    paint(at)
    for i in 2: await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    check(image != null and image.save_png(proof_dir.path_join(label + ".png")) == OK,
        "native fixture frame: " + label)

func run() -> void:
    var stage := Node3D.new()
    root.add_child(stage)
    var photos := not proof_dir.is_empty() and DisplayServer.get_name() != "headless"
    if photos: setup_proof(stage)
    solid(stage, Vector3(0, -0.5, 0), Vector3(30, 1, 30))
    solid(stage, Vector3(0.25, 3, 0), Vector3(0.5, 6, 20))
    await physics_frame
    await physics_frame
    player = SLIME.instantiate()
    player.start_scale = 0.65
    player.position.x = -2.5
    stage.add_child(player)
    player.set_physics_process(false)
    player.set_process(false)
    player._refresh_exclusions()
    material = player.body.material_override
    player._time = 1.0
    player.motor.velocity = Vector3(9, 0, 0)
    player.motor.move_horizontal(Vector3(4, 0, 0))
    check(player.motor.impact_speed > 8.9, "head-on contact measured by the production motor")
    check(player.motor.strongest_impact_normal.dot(Vector3.LEFT) > 0.95, "normal faces out of the actual wall")
    player._update_presentation(STEP)
    var pos: Vector3 = player.global_position
    var volume: float = player.get_volume()
    var start := paint(1.0)
    var peak := paint(1.055)
    var lid: float = material.get_shader_parameter("uBlink")
    var tail := paint(1.19)
    var clear := paint(1.34)
    check(start.z < 0.01 and peak.z > 0.85 and tail.z > 0 and tail.z < peak.z and clear.is_zero_approx(),
        "one inward pulse rises, settles, and completely clears")
    check(peak.x < -0.95 and lid < 0.85 and lid > 0.55, "struck cheek and eyes react together")
    check(player.global_position.is_equal_approx(pos) and is_equal_approx(volume, player.get_volume()),
        "render response does not change collision position or volume")
    if photos:
        await photo(1.0, "1-rest")
        await photo(1.055, "2-hit")
        await photo(1.34, "3-settled")

    # Recontact while held, even with exaggerated inward velocity. A timer-only
    # debounce would fire repeatedly here. Each step includes a real sweep.
    for i in range(1, 36):
        player._time = 1.0 + i * STEP
        player.motor.velocity = Vector3(9, 0, 0)
        player.motor.move_horizontal(Vector3(0.20, 0, 0))
        player._update_presentation(STEP)
    check(paint(1.60).is_zero_approx(), "no repeated thumping while held against one wall")

    # Release, then slide quickly along the wall with only a slow normal speed.
    player.motor.velocity = Vector3.LEFT
    player.motor.move_horizontal(Vector3(-0.16, 0, 0))
    player._time = 2.0
    player.motor.velocity = Vector3(0.5, 0, 8.0)
    player.motor.move_horizontal(Vector3(0.4, 0, 0.6))
    player._update_presentation(STEP)
    check(player.motor.impact_speed > 0.0 and player.motor.impact_speed < 1.0 and paint(2.06).is_zero_approx(),
        "fast tangential grazing does not count as a hard bump")
    var openings := []
    for at in [3.82, 3.875, 3.92, 3.965, 4.02]:
        paint(at)
        openings.append(float(material.get_shader_parameter("uBlink")))
    check(is_equal_approx(openings[0], 1.0) and openings[1] > openings[2] and openings[1] < 1.0 and
        openings[2] <= 0.13 and openings[3] > openings[2] and openings[3] < 1.0 and is_equal_approx(openings[4], 1.0),
        "idle eyes ease closed and reopen through intermediate frames: " + str(openings))
    print("FEEDBACK RESULT failures=", fails)
    quit(0 if fails == 0 else 1)
