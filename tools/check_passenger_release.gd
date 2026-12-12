extends SceneTree
## Godot .NET --headless --fixed-fps 60 --script res://tools/check_passenger_release.gd
## Use an isolated APPDATA folder named slime-life-qa-*; never writes to a real save.
## Real Menu -> Play, F events, terrain, actors, collision space and HUD.
const TICK := 1.0 / 60.0
var player
var terrain
var eco
var bunny
var hud
var origin: Vector3
var pickup: Vector3
var home: Vector2
var normal_scale: Vector3
var checks := 0
var failed := 0

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String) -> bool:
    checks += 1
    if not ok: failed += 1
    print("RIDER ", "PASS " if ok else "FAIL ", label)
    return ok

func tick() -> void:
    eco._PhysicsProcess(TICK)

func press_f() -> void:
    var event := InputEventKey.new()
    event.physical_keycode = KEY_F
    event.keycode = KEY_F
    for down in [true, false]:
        event.pressed = down
        root.push_input(event, true)
    tick()

func run() -> void:
    if not OS.get_user_data_dir().to_lower().contains("slime-life-qa-"):
        push_error("Use an isolated slime-life-qa-* profile for the passenger regression.")
        quit(2)
        return
    if not await start_meadow():
        quit(2)
        return
    await test_blocked_cache()
    await test_ground_and_clearance()
    await test_missing_terrain()
    await test_forced_retry()
    await test_removed_during_retry()
    print("RIDER RESULT ", checks-failed, "/", checks)
    quit(1 if failed else 0)

func start_meadow() -> bool:
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var menu := current_scene
    for i in 4: await process_frame
    (menu.find_child("PlayButton",true,false) as Button).pressed.emit()
    var deadline := Time.get_ticks_msec() + 340000
    while is_instance_valid(menu) or current_scene == null or root.get_node_or_null("WorldReadinessOverlay") != null:
        if Time.get_ticks_msec() > deadline: return check(false, "Play timed out")
        await process_frame
    player = current_scene.get_node("Slime")
    terrain = current_scene.get_node("TerrainScene")
    eco = current_scene.get_node("WorldEcosystem")
    hud = get_first_node_in_group("hud")
    for i in 15: await process_frame
    for actor in eco.get_children():
        if actor.get("display_name") == "Burrow Bunny": bunny = actor
    if not check(bunny != null and bunny.can_ride, "real passenger in the live meadow"): return false
    var meadow := Vector2(-31.0,68.5)
    player.teleport_to_world(meadow,terrain.sample_surface_exact(meadow.x,meadow.y).w,false)
    for i in 12: await process_frame
    eco.set_process(false)
    eco.set_physics_process(false)
    player.set_physics_process(false)
    await physics_frame
    origin = player.model.foot
    pickup = origin + Vector3.RIGHT * (player.model.semi_a + bunny.body_radius + 0.25)
    home = bunny.home_xz
    normal_scale = bunny.scale
    return true

func ride() -> bool:
    player.dev_mode = false
    player.motor.teleport_to(origin)
    player.motor.on_ground = true
    player.motor.just_landed = false
    player.motor.velocity = Vector3.ZERO
    player.motor.vertical_vel = 0.0
    bunny.has_room_bounds = false
    bunny.home_xz = home
    bunny.global_position = pickup
    bunny.ai_state = 0
    bunny.target_slime = null
    bunny.target_actor = null
    bunny.knockback_xz = Vector2.ZERO
    bunny.vertical_vel = 0.0
    bunny.vertical_offset = 0.0
    bunny._action_lock = 0.0
    bunny._slam_grace = 0.0
    tick()
    if bunny.riding: return check(false,"previous release never completed")
    press_f()
    return check(bunny.riding and bunny.visible, "F picked up the visible bunny")

func solid(at: Vector3, size: Vector3) -> StaticBody3D:
    var body := StaticBody3D.new()
    var shape := CollisionShape3D.new()
    var block := BoxShape3D.new()
    block.size = size
    shape.shape = block
    body.collision_layer = 4
    body.collision_mask = 0
    body.add_child(shape)
    current_scene.add_child(body)
    body.global_position = at
    await physics_frame
    await physics_frame
    var query := PhysicsPointQueryParameters3D.new()
    query.position = at
    query.collision_mask = 4
    for hit in body.get_world_3d().direct_space_state.intersect_point(query):
        if hit.collider == body: return body
    check(false, "test solid missing from the physics world")
    body.queue_free()
    return null

func unblock(body: StaticBody3D) -> void:
    body.queue_free()
    await physics_frame
    await physics_frame

func safe_at_pickup() -> bool:
    var ground: float = terrain.sample_surface_exact(pickup.x,pickup.z).w
    var expected := Vector3(pickup.x,ground,pickup.z)
    return not bunny.riding and bunny.visible and bunny.global_position.distance_to(expected) < .005 \
        and bunny.scale.is_equal_approx(normal_scale)

func test_blocked_cache() -> void:
    if not ride(): return
    var wall := await solid(pickup + Vector3.UP*.4, Vector3(.36,1.,.36))
    if wall == null: return
    player.motor.teleport_to(origin+Vector3.UP*.8)
    player.motor.on_ground = false
    press_f()
    check(bunny.riding and bunny.visible,"blocked cached point keeps the passenger aboard")
    check(hud._toast_line.text.contains("clear ground") and hud._toast_pill.visible and
        hud._toast_timer > 0. and hud._toast_timer <= 3., "clear-ground message is temporary")
    await unblock(wall)
    tick()
    check(bunny.riding,"clearing an obstacle does not replay a rejected F")
    if bunny.riding: press_f()
    check(safe_at_pickup(),"new F rechecks the clear cached point and snaps to actual ground")

func test_ground_and_clearance() -> void:
    if not ride(): return
    var wall := await solid(origin + Vector3.UP*.4, Vector3(5.,1.,5.))
    if wall == null: return
    press_f()
    check(bunny.riding and bunny.visible,"all eight ground directions and cache blocked: stay aboard")
    await unblock(wall)
    if bunny.riding: press_f()
    var point: Vector3 = bunny.global_position
    var ground: float = terrain.sample_surface_exact(point.x,point.z).w
    check(not bunny.riding and point.distance_to(origin)>player.model.semi_a and absf(ground-point.y)<.005,
        "normal ground release lands clear of the slime")

func test_missing_terrain() -> void:
    if not ride(): return
    eco._terrain = null
    press_f()
    check(bunny.riding, "no terrain sample does not authorize a cached landing")
    eco._terrain = terrain
    if bunny.riding: press_f()
    check(not bunny.riding, "a fresh request succeeds after terrain returns")
    await physics_frame

func force_blocked_return() -> StaticBody3D:
    if not ride(): return null
    # Only the obstructed pickup patch is in bounds, so a legal alternate
    # return cannot mask the retry case. No test hooks in production code.
    bunny.home_xz = Vector2(pickup.x,pickup.z)
    bunny.has_room_bounds = true
    bunny.room_min_xz = bunny.home_xz - Vector2(.08,.08)
    bunny.room_max_xz = bunny.home_xz + Vector2(.08,.08)
    var wall := await solid(pickup + Vector3.UP*.4,Vector3(.5,1.,.5))
    if wall == null: return null
    player.dev_mode = true
    for frame in 4:
        await physics_frame
        tick()
    check(bunny.riding and not bunny.visible, "forced exit holds the rider out of the blocked world")
    return wall

func test_forced_retry() -> void:
    var wall := await force_blocked_return()
    if wall == null: return
    await unblock(wall)
    for frame in 90:
        await physics_frame
        tick()
        if not bunny.riding: break
    check(safe_at_pickup(), "forced return retries without input and restores model size and visibility")
    player.dev_mode = false

func test_removed_during_retry() -> void:
    var wall := await force_blocked_return()
    if wall == null: return
    bunny.queue_free()
    await process_frame
    await process_frame
    await unblock(wall)
    player.dev_mode = false
    for frame in 32:
        await physics_frame
        tick()
    var hint := hud.get_node_or_null("WorldAction/Ink/Line/Action") as Label
    var stuck := hint != null and hint.is_visible_in_tree() and hint.text.begins_with("Set down ")
    check(not is_instance_valid(bunny) and not stuck, "deletion during a pending return leaves no rider action")
