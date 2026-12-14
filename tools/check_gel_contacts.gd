extends SceneTree
## Run with Godot .NET --headless --path . --script res://tools/check_gel_contacts.gd.
## Real controller, motor, props and physics; no menu, profile writes, or world bake.
const SLIME := preload("res://scenes/slime.tscn")
const PROPS := preload("res://scripts/SlimeProps.cs")
var world: Node3D
var player: Node3D
var props: Node3D
var failures := 0
var checks := 0
const DT := 1.0/60.0

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, what: String) -> void:
    checks += 1
    if not ok: failures += 1
    print("LIFE ", "PASS " if ok else "FAIL ", what)

func box(at: Vector3, dimensions: Vector3) -> StaticBody3D:
    var body := StaticBody3D.new()
    body.collision_layer = 4
    body.collision_mask = 0
    body.position = at
    var collider := CollisionShape3D.new()
    collider.shape = BoxShape3D.new()
    collider.shape.size = dimensions
    body.add_child(collider)
    world.add_child(body)
    return body

func food(at: Vector3, radius: float, volume: float):
    var m := MeshInstance3D.new()
    m.mesh = BoxMesh.new()
    m.mesh.size = Vector3.ONE * radius * 2.0
    m.position = at
    world.add_child(m)
    return props.register_external_prop(m, null, 0, Vector3.ONE * radius, radius, 4, volume, true, &"snacks", false, true, true)

func step_gel(dt: float, ticks: int) -> void:
    for i in ticks:
        player._time += dt
        player._update_presentation(dt)
        props.step(dt)

func spring_at(hz: int) -> Vector2:
    player.splat_x = 0
    player.spread_x = 0
    player.splat_v = 0
    player.spread_v = 0
    player.motor.on_ground = false
    player.motor.vertical_vel = 12
    step_gel(1.0/hz, hz / 5)
    return Vector2(player.splat_x, player.spread_x)

func place(z: float) -> void:
    player.motor.teleport_to(Vector3(0,.02,z))
    player.pre_move_velocity = Vector3.ZERO
    player.motor.just_landed = false
    player._refresh_exclusions()

func push(v: float, ticks: int) -> void:
    for i in ticks:
        player.pre_move_velocity = Vector3.RIGHT * v
        player.motor.velocity = player.pre_move_velocity
        props.step(DT)

func run() -> void:
    world = Node3D.new()
    root.add_child(world)
    box(Vector3(0,-.5,25), Vector3(25,1,70))
    var barrier := box(Vector3(.285,1.25,10), Vector3(.065,2.5,4))
    props = PROPS.new()
    props.name = "Ecosystem"
    props.enable_test_structures = false
    props.enable_food_cubes = false
    world.add_child(props)
    props.set_physics_process(false)
    player = SLIME.instantiate()
    player.start_scale = .36
    world.add_child(player)
    player.set_physics_process(false)
    player.set_process(false)
    for i in 3: await physics_frame
    place(0)
    var at30 := spring_at(30)
    var at60 := spring_at(60)
    var at120 := spring_at(120)
    check(at60.x < -.15 and at60.y < -.04, "airborne stretch survives the prop pass: " + str(at60))
    check(at30.distance_to(at60)<.015 and at120.distance_to(at60)<.015,
        "30/60/120 Hz agree: " + str([at30,at60,at120]))
    player.motor.just_landed = true
    player.motor.on_ground = true
    player.motor.vertical_vel = 0
    player.motor.landing_impact_speed = 11
    step_gel(DT,1)
    player.motor.just_landed = false
    step_gel(DT,6)
    check(player.splat_x > .12 and player.spread_x > .04, "impact rebounds into both axes: " + str(Vector2(player.splat_x, player.spread_x)))
    step_gel(DT,60)
    check(abs(player.splat_x) < .003 and abs(player.spread_x) < .003, "gel settles without drift")
    player.motor.velocity = Vector3(3,0,4)
    var before := player.global_position
    var volume: float = player.get_volume()
    var bite = food(Vector3(.54,.15,10),.13,.07)
    var large = food(Vector3(.8,.5,20),.50,2.0)
    var shelf = food(Vector3(.45,1.5,30),.14,.08)
    var tie = food(Vector3(.78,.28,40),.28,.18)
    var skim = food(Vector3(1.2,.14,50),.13,.085)
    for i in 3: await physics_frame
    place(10)
    push(3,75)
    check(bite.state == 0 and props.eaten==0, "thin wall blocks a bite despite overlapping soft silhouette")
    barrier.queue_free()
    await process_frame
    for i in 3: await physics_frame
    push(-3,30)
    check(bite.state==0 and props.eaten==0, "moving away never eats")
    player.dev_mode = true
    push(3,30)
    player.dev_mode = false
    check(bite.state==0 and props.eaten==0, "dev camera never consumes")
    push(3,10)
    check(bite.state==1 and props.eaten==1 and bite.body.collision_layer==0, "a real push takes one bite and disables only its collision")
    check(player.get_volume() > volume and player.get_volume() < volume+.0699, "mass transfers gradually")
    check(bite.mesh.scale.x < .98 and bite.mesh.scale.x > .12, "bite shrinks visibly rather than popping")
    props.devour(bite,player)
    push(0,185)
    check(props.eaten==1 and bite.state==2 and abs(player.get_volume()-volume-.07)<.0001, "no duplicate payout, exact mass after digestion")
    place(20)
    push(3,100)
    check(large.state==0 and large.body.collision_layer==4 and props.eaten==1, "oversized prop stays solid")
    place(30)
    push(3,100)
    check(shelf.state==0 and props.eaten==1, "overhead object cannot be absorbed")
    place(40)
    push(2,4)
    check(tie.state==0 and tie.engulf_front>0 and tie.engulf_front<1, "large bite offers resistance before engulf")
    push(-2,60)
    check(tie.state==0 and tie.engulf_front<.001, "pressure unwinds on release")
    push(2,80)
    check(tie.state==1 and props.eaten==2, "sustained pressure engulfs a larger portion")
    push(0,160)
    place(50)
    for i in 10:
        player.pre_move_velocity = Vector3.RIGHT*10.0
        player.motor.velocity = player.pre_move_velocity
        player.motor.move_horizontal(Vector3.RIGHT*10.0*DT)
        player.motor.update_support()
        player.motor.move_vertical(DT,player.target_scale)
        props.step(DT)
        player._refresh_exclusions()
    check(skim.state==1 and props.eaten==3, "running across a small portion catches it at speed")
    check(player.global_position.is_finite() and player.global_position.distance_to(before)>40,"finite movement through all contact cases")
    push(0,200)
    check(abs(player.get_volume()-volume-.335)<.0004, "three portions conserve mass after full settle")
    print("LIFE RESULT ",checks-failures,"/",checks)
    world.queue_free()
    await process_frame
    quit(0 if failures==0 else 1)
