extends SceneTree
## Actual Godot 3D physics regression fixture. No gameplay saves are read.
## godot --headless --path . --script res://tools/check_slime_collision.gd
const SHAPE := preload("res://scripts/SlimeShapeModel.cs")
const MOTOR := preload("res://scripts/SlimeMotor.cs")
const TUNING := preload("res://scripts/SlimeTuning.cs")
const ACTUAL_SLIME := preload("res://scenes/slime.tscn")
const PROPS := preload("res://scripts/SlimeProps.cs")
const TERRAIN := 1
const PROXY := 2
const OBSTACLE := 4

var world: Node3D
var slime: Node3D
var model
var motor
var tuning
var radius: float
var top_offset: float
var failures := 0
var checks := 0

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String, detail := "") -> void:
    checks += 1
    if not ok: failures += 1
    print("COLLISION ", "PASS " if ok else "FAIL ", label, " ", detail)

func fixture_box(p: Vector3, s: Vector3, layer: int, kind := "static", angle := 0.0) -> CollisionObject3D:
    var body: CollisionObject3D
    match kind:
        "trigger":
            body = Area3D.new()
        "moving":
            var platform := AnimatableBody3D.new()
            platform.sync_to_physics = false
            body = platform
        "rigid":
            var rigid := RigidBody3D.new()
            rigid.freeze = true
            body = rigid
        _:
            body = StaticBody3D.new()
    body.collision_layer = layer
    body.collision_mask = 0
    body.position = p
    body.rotation.z = angle
    var box := BoxShape3D.new()
    box.size = s
    var collider := CollisionShape3D.new()
    collider.shape = box
    body.add_child(collider)
    world.add_child(body)
    return body

func fixture_mesh(faces: PackedVector3Array, layer: int) -> void:
    var body := StaticBody3D.new()
    body.collision_layer = layer
    body.collision_mask = 0
    var shape := ConcavePolygonShape3D.new()
    shape.backface_collision = true
    shape.set_faces(faces)
    var collider := CollisionShape3D.new()
    collider.shape = shape
    body.add_child(collider)
    world.add_child(body)

func begin(z: float, y := 0.02, x := 0.0) -> void:
    motor = MOTOR.new()
    model = SHAPE.new()
    model.configure(tuning)
    model.resolve(1.0, 0.0, 1.0, 1.0, Vector3.RIGHT)
    slime.position = Vector3(x, y + model.get("rest_half_height"), z)
    motor.setup(slime, model, tuning)
    motor.set("on_ground", true)
    motor._sync_foot()
    motor.update_support()

func foot() -> Vector3:
    return model.get("foot")

func walk(distance: float, ticks: int) -> float:
    var max_y := foot().y
    for i in ticks:
        motor.move_horizontal(Vector3(distance / ticks, 0.0, 0.0))
        motor.update_support()
        motor.move_vertical(1.0 / 60.0, 1.0)
        motor.recover_overlap()
        max_y = maxf(max_y, foot().y)
    return max_y

func run() -> void:
    world = Node3D.new()
    root.add_child(world)
    slime = Node3D.new()
    world.add_child(slime)
    tuning = TUNING.new()
    model = SHAPE.new()
    model.configure(tuning)
    model.resolve(1.0, 0.0, 1.0, 1.0, Vector3.RIGHT)
    radius = model.core_sphere_radius()
    top_offset = model.get("rest_half_height") + radius

    fixture_box(Vector3(0, -0.5, 0), Vector3(20, 1, 6), TERRAIN)
    fixture_box(Vector3(0, -0.5, 140), Vector3(20, 1, 269), TERRAIN)
    var wall := fixture_box(Vector3(2.02, 1.4, 0), Vector3(0.04, 4, 5), OBSTACLE)
    fixture_box(Vector3(2.02, 1.4, 20), Vector3(0.04, 4, 5), TERRAIN)
    fixture_box(Vector3(2.02, (top_offset + 0.02) * 0.5, 30), Vector3(0.04, 0.04, 5), OBSTACLE)
    fixture_box(Vector3(2.02, 1.4, 40), Vector3(0.04, 4, 5), OBSTACLE, "trigger")
    var rot := fixture_box(Vector3(2.5, 1.4, 50), Vector3(0.25, 4, 4.0), OBSTACLE, "rigid")
    rot.rotation.y = 0.38
    var moving := fixture_box(Vector3(2.02, 1.4, 61.0), Vector3(0.04, 4, 1.0), OBSTACLE, "moving")
    moving.position.z = 60
    fixture_box(Vector3(2.02, 1.4, 70), Vector3(0.04, 4, 5), PROXY)
    fixture_box(Vector3(2.02, 1.4, 80), Vector3(0.04, 4, 5), OBSTACLE)
    fixture_box(Vector3(0, 1.4, 82.02), Vector3(5, 4, 0.04), OBSTACLE)
    fixture_box(Vector3(3.5, 0.1, 90), Vector3(3, 0.2, 4), OBSTACLE)
    fixture_box(Vector3(3.5, 0.1, 100), Vector3(3, 0.2, 4), OBSTACLE)
    fixture_box(Vector3(3.5, top_offset + 0.19, 100), Vector3(4, 0.18, 4), TERRAIN)
    fixture_box(Vector3(3.5, 0.3, 110), Vector3(3, 0.6, 4), OBSTACLE)
    fixture_box(Vector3(3.5, 0.40, 120), Vector3(3, 0.14, 4), TERRAIN, "static", 0.22)
    fixture_box(Vector3(0, top_offset + 0.22, 130), Vector3(4, 0.2, 4), TERRAIN)
    fixture_box(Vector3(0, 0.8, 140), Vector3(4, 0.4, 4), OBSTACLE)
    for side: float in [-1.0, 1.0]:
        fixture_box(Vector3(3, 1.4, 150 + side * (radius + 0.05 + 0.5)), Vector3(2, 4, 1), OBSTACLE)
        fixture_box(Vector3(3, 1.4, 160 + side * (radius - 0.05 + 0.5)), Vector3(2, 4, 1), OBSTACLE)

    fixture_mesh(PackedVector3Array([
        Vector3(2, 0, 168), Vector3(2, 4, 168), Vector3(2, 4, 172),
        Vector3(2, 0, 168), Vector3(2, 4, 172), Vector3(2, 0, 172),
    ]), TERRAIN)
    fixture_mesh(PackedVector3Array([
        Vector3(-3, 0.12, 178), Vector3(-3, 0.12, 182), Vector3(2, 0.12, 178),
        Vector3(2, 0.12, 178), Vector3(-3, 0.12, 182), Vector3(2, 0.12, 182),
        Vector3(2, 0.12, 178), Vector3(2, 0.12, 182), Vector3(7, 0.12, 178),
        Vector3(7, 0.12, 178), Vector3(2, 0.12, 182), Vector3(7, 0.12, 182),
    ]), TERRAIN)
    var excluded := fixture_box(Vector3(2.02, 1.4, 190), Vector3(0.04, 4, 5), OBSTACLE)
    fixture_box(Vector3(2.02, 1.4, 200), Vector3(0.04, 4, 5), OBSTACLE)
    fixture_box(Vector3(2.02, 0.82, 210), Vector3(0.04, 0.06, 5), OBSTACLE)
    fixture_box(Vector3(0, -0.5, 280), Vector3(20, 1, 72), TERRAIN)
    for i in 4: await physics_frame

    begin(0)
    motor.set("velocity", Vector3(12, 0, 0))
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.02 and foot().x > 1.2, "high-speed thin prop wall", str(foot()))
    var impact_normal = motor.get("strongest_impact_normal")
    check(motor.get("impact_speed") > 11.0 and impact_normal is Vector3 and impact_normal.x < -0.9, "impact normal and speed")
    check(motor.has_method("has_contact_body") and motor.has_contact_body(wall), "contact points to actual prop collider")
    motor.move_horizontal(Vector3(-1, 0, 0))
    check(foot().x < 1.0, "back away after contact", str(foot()))
    begin(0)
    motor.move_horizontal(Vector3(4, 0, 1.8))
    check(foot().x <= 2.0 - radius + 0.03 and foot().z > 1.1, "diagonal wall glide", str(foot()))

    begin(20)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.02, "terrain layer wall", str(foot()))
    begin(30)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.02, "thin bar between former sphere centers", str(foot()))
    begin(40)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x >= 7.95, "areas remain pass-through", str(foot()))
    begin(50)
    motor.move_horizontal(Vector3(2.8, 0, 0))
    check(foot().x < 2.7 and motor.has_method("has_contact_body") and motor.has_contact_body(rot), "rotated rigid prop", str(foot()))
    begin(60)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.02 and motor.has_method("has_contact_body") and motor.has_contact_body(moving), "moving solid at new transform", str(foot()))
    begin(70)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x >= 7.95, "analytic slimes avoid double-solving proxy", str(foot()))
    tuning.set("use_analytic_slime_collision", false)
    begin(70)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.02, "legacy mode respects slime proxy", str(foot()))
    tuning.set("use_analytic_slime_collision", true)
    begin(80)
    motor.move_horizontal(Vector3(5, 0, 5))
    check(foot().x <= 2.0 - radius + 0.03 and foot().z <= 82.0 - radius + 0.03, "two-wall corner", str(foot()))

    begin(90)
    var peak := walk(3.3, 42)
    check(foot().x >= 2.7 and peak >= 0.2, "low step climbs and settles", "%s peak=%s" % [foot(), peak])
    var grounded_on = motor.get("ground_body")
    check(grounded_on is CollisionObject3D and grounded_on.collision_layer == OBSTACLE, "solid prop reports support body")
    begin(100)
    peak = walk(3.3, 42)
    check(foot().x <= 2.0 - radius + 0.06 and peak < 0.12, "low ceiling prevents stepping through", "%s peak=%s" % [foot(), peak])
    begin(110)
    walk(3.3, 42)
    check(foot().x < 2.0 - radius + 0.08, "high step remains solid", str(foot()))
    begin(120)
    peak = walk(3.3, 42)
    check(foot().x >= 2.7 and peak > 0.35, "walkable ramp", "%s peak=%s" % [foot(), peak])

    begin(130)
    motor.set("on_ground", false)
    motor.set("vertical_vel", 13.0)
    peak = foot().y
    var false_landing := false
    for i in 6:
        motor.update_support()
        motor.move_vertical(1.0 / 60.0, 1.0)
        peak = maxf(peak, foot().y)
        if i == 0: false_landing = motor.get("just_landed")
    check(peak <= 0.135 and not false_landing, "terrain ceiling stops jump without a false landing", str(peak))
    begin(140, 5.0)
    motor.set("on_ground", false)
    motor.set("vertical_vel", -24.0)
    var landed := false
    var bottom := foot().y
    for i in 24:
        motor.update_support()
        motor.move_vertical(1.0 / 60.0, 1.0)
        landed = landed or motor.get("just_landed")
        bottom = minf(bottom, foot().y)
    check(landed and bottom >= 0.98 and foot().y < 1.07, "fast fall lands on platform", "%s bottom=%s" % [foot(), bottom])
    begin(150)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x > 7.95, "squeeze through opening wider than core", str(foot()))
    begin(160)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x < 2.0, "opening narrower than core blocks", str(foot()))
    begin(170)
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x <= 2.0 - radius + 0.035, "concave two-triangle wall seam", str(foot()))
    begin(180, 0.14)
    walk(5.0, 55)
    check(foot().x > 4.95 and absf(foot().y - 0.14) < 0.035, "traverse joined concave floor triangles", str(foot()))
    begin(190)
    var query = motor.get("_query_params_excluded")
    var exclusions: Array[RID] = [excluded.get_rid()]
    query.exclude = exclusions
    motor.move_horizontal(Vector3(8, 0, 0))
    check(foot().x >= 7.95, "eligible prop RID exclusion still honored", str(foot()))
    begin(200, 0.02, 1.78)
    motor.recover_overlap()
    if motor.has_method("core_span_clear"):
        check(motor.core_span_clear(foot(), 1.0, TERRAIN | OBSTACLE), "resolve tolerable initial overlap", str(foot()))
    else:
        check(foot().x < 1.78, "resolve tolerable initial overlap", str(foot()))
    begin(200)
    if motor.has_method("core_path_clear"):
        check(not motor.core_path_clear(Vector3(3.6, 0.02, 200)), "short merge path cannot cross wall")
        check(motor.core_path_clear(Vector3(1.0, 0.02, 200)), "unobstructed merge path")
    check(not motor.spawn_is_clear(Vector3(2.02, 0.02, 200), 0.36), "split rejects blocked spawn")
    check(motor.spawn_is_clear(Vector3(0.0, 0.02, 200), 0.36), "split accepts clear spawn")
    var push_fraction: float = motor.apply_slime_separation(Vector3(5, 0, 0), Vector3.RIGHT)
    check(push_fraction < 0.5 and foot().x <= 2.0 - radius + 0.03, "slime separation cannot push through wall", str(foot()))
    begin(210)
    var clear_growth: bool = not motor.has_method("core_span_clear") or motor.core_span_clear(Vector3(1.67, 0.02, 210), 0.5, TERRAIN | OBSTACLE)
    check(clear_growth, "current smaller core fits at ledge")
    if motor.has_method("core_span_clear"):
        check(not motor.core_span_clear(Vector3(1.67, 0.02, 210), 1.25, TERRAIN | OBSTACLE), "growth is blocked at intermediate core height")

    await check_real_clone_merge()
    print("COLLISION_SUMMARY ", checks - failures, "/", checks, " checks passed")
    quit(0 if failures == 0 else 1)


func check_real_clone_merge() -> void:
    var ecosystem := PROPS.new()
    ecosystem.name = "Ecosystem"
    ecosystem.set("enable_test_structures", false)
    ecosystem.set("enable_food_cubes", false)
    world.add_child(ecosystem)
    ecosystem.set_physics_process(false)
    var divider := fixture_box(Vector3(0, 1.0, 270), Vector3(0.08, 3, 5), TERRAIN)
    var leader := ACTUAL_SLIME.instantiate() as Node3D
    var clone := ACTUAL_SLIME.instantiate() as Node3D
    leader.position = Vector3(-0.5, 0.5, 270)
    clone.position = Vector3(0.5, 0.5, 270)
    clone.set("role", 1)
    world.add_child(leader)
    world.add_child(clone)
    leader.set_physics_process(false)
    clone.set_physics_process(false)
    for i in 3: await physics_frame
    leader.get("motor").teleport_to(Vector3(-0.5, 0.02, 270))
    clone.get("motor").teleport_to(Vector3(0.5, 0.02, 270))
    leader.call("merge_nearby_clones")
    check(not clone.get("is_merging"), "production merge command rejects a nearby clone across wall")

    # Reset the request explicitly for the negative-control run too.
    if clone.get("is_merging"): clone.call("_cancel_merge")
    divider.queue_free()
    await process_frame
    for i in 3: await physics_frame
    leader.call("merge_nearby_clones")
    check(clone.get("is_merging"), "production merge command accepts same-space clone")
    leader.queue_free()
    clone.queue_free()
    ecosystem.queue_free()
