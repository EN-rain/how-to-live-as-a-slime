extends "res://tools/check_living_world.gd"
## Run with the same isolated profile as check_living_world.gd and --fixed-fps 60.
## Reuses its Menu -> Play, residents, terrain and HUD. No production test hooks.
## Calls the actual physics callback manually so each input/physics race is deterministic.
const TICK := 1.0 / 60.0
var bunny
var stag
var origin: Vector3
var pickup: Vector3

func fixture(ok: bool, label: String) -> bool:
    if not ok:
        push_error("CONTACT FIXTURE: " + label + "; HUD=" + prompt())
        quit(2)
    return ok

func step_contact() -> void:
    eco._PhysicsProcess(TICK)

func press_f() -> void:
    var event := InputEventKey.new()
    event.keycode = KEY_F
    event.physical_keycode = KEY_F
    for down in [true, false]:
        event.pressed = down
        root.push_input(event, true)

func clear_scene() -> void:
    eco.clear_all_slime_aggro()
    player.dev_mode = false
    player.motor.teleport_to(origin)
    player.motor.on_ground = true
    player.motor.just_landed = false
    player.motor.velocity = Vector3.ZERO
    player.motor.vertical_vel = 0.0
    for actor in [bunny, stag]:
        actor.global_position = origin + Vector3.LEFT * 4.5
        actor.ai_state = 0
        actor.greeting_time = 0.0
        actor.knockback_xz = Vector2.ZERO
        actor.vertical_vel = 0.0
        actor.vertical_offset = 0.0
        actor._action_lock = 0.0
        actor._slam_grace = 0.0
    step_contact()

func offer_bunny() -> bool:
    clear_scene()
    bunny.global_position = pickup
    step_contact()
    return fixture(prompt() == "Scoop Burrow Bunny", "the live bunny must be selectable")

func ride_bunny() -> bool:
    if not offer_bunny(): return false
    press_f()
    step_contact()
    return fixture(bunny.riding and prompt() == "Set down Burrow Bunny", "F must pick up the bunny")

func changed_target() -> void:
    if not offer_bunny(): return
    # A second resident is nearby. The displayed target starts another action
    # between input and the queued contact tick; neither user nor actor teleports.
    stag.global_position = origin + Vector3.RIGHT * (player.model.semi_a + stag.body_radius + 0.4)
    step_contact()
    if not fixture(prompt() == "Scoop Burrow Bunny", "bunny still owns the prompt"): return
    press_f()
    bunny._action_lock = 0.22
    step_contact()
    var greeted: bool = stag.greeting_time > 0.0
    step_contact()
    if not fixture(prompt() == "Nuzzle Meadow Stag", "new actor must be in sight"): return
    check(not greeted and not bunny.riding,
        "C1 F for a now-busy bunny must not greet its replacement; stag greeted=" + str(greeted))

func interrupted_action() -> void:
    if not offer_bunny(): return
    press_f()
    player.dev_mode = true
    step_contact()
    var cleared := prompt().is_empty()
    player.dev_mode = false
    step_contact()
    check(cleared and not bunny.riding and prompt() == "Scoop Burrow Bunny",
        "C2 leaving gameplay cancels pending F rather than replaying it")

func coincident_actor() -> void:
    clear_scene()
    stag.global_position = origin
    var hp: float = stag.hp
    step_contact()
    var separation: Vector2 = stag.knockback_xz
    check(separation.is_finite() and separation.length() > 0.0 and separation.length() <= 10.0
        and player.motor.velocity.is_finite() and stag.hp == hp,
        "C3 exact center overlap at rest separates without NaN or damage; impulse=" + str(separation))

func blocked_fallback() -> void:
    if not ride_bunny(): return
    var wall := StaticBody3D.new()
    var shape := CollisionShape3D.new()
    var block := BoxShape3D.new()
    block.size = Vector3(0.36, 1.0, 0.36)
    shape.shape = block
    wall.collision_layer = 4
    wall.collision_mask = 0
    wall.add_child(shape)
    current_scene.add_child(wall)
    wall.global_position = pickup + Vector3.UP * 0.4
    await physics_frame
    await physics_frame
    var probe := PhysicsPointQueryParameters3D.new()
    probe.position = wall.global_position
    probe.collision_mask = 4
    var found := false
    for hit in wall.get_world_3d().direct_space_state.intersect_point(probe):
        if hit.collider == wall: found = true
    if not fixture(found, "fallback obstacle must exist in physics space"): return
    player.motor.teleport_to(origin + Vector3.UP * 0.8)
    player.motor.on_ground = false
    press_f()
    step_contact()
    var embedded: bool = not bunny.riding and bunny.global_position.is_equal_approx(pickup)
    check(not embedded, "C4 airborne set-down must not embed a rider in newly blocked ground; embedded=" + str(embedded))
    wall.queue_free()
    await physics_frame

func removed_rider() -> void:
    if not ride_bunny(): return
    bunny.queue_free()
    await process_frame
    await process_frame
    if not fixture(not is_instance_valid(bunny), "queued rider must actually be freed"): return
    step_contact()
    check(not prompt().begins_with("Set down "), "C5 removing a carried actor clears its action; HUD=" + prompt())

func play_checks() -> void:
    bunny = resident("Burrow Bunny")
    stag = resident("Meadow Stag")
    if not fixture(bunny != null and stag != null, "required residents"): return
    await go(Vector2(-31.0, 68.5), 12)
    eco.set_process(false)
    eco.set_physics_process(false)
    player.set_physics_process(false)
    await physics_frame
    origin = player.model.foot
    pickup = origin + Vector3.RIGHT * (player.model.semi_a + bunny.body_radius + 0.25)
    changed_target()
    interrupted_action()
    coincident_actor()
    await blocked_fallback()
    await removed_rider()
