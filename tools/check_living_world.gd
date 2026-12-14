extends SceneTree
## Run Godot .NET --path . --script res://tools/check_living_world.gd -- --out=<dir>.
## --world --views: full native pass; --paths: native re-stream; --trunk: tree collision and native mesh checks.
## --light --light-budget --light-live: paired image and cost comparisons on Low.
## Add --crossings for both Warren traversals; --light --light-high checks full-quality shadows.
## Use a fresh APPDATA profile under slime-life-qa-* so we never edit the real atlas.
var folder := ""
var baseline := false
var player
var terrain
var eco
var props
var checks := 0
var failed := 0
var views := false

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String) -> bool:
    checks += 1
    if not ok: failed += 1
    print("LIFE ", "PASS " if ok else "FAIL ", label)
    return ok

func wait_frames(count: int) -> void:
    for i in count: await process_frame

func ground(xz: Vector2, lift := 0.) -> Vector3:
    return Vector3(xz.x, terrain.sample_surface_exact(xz.x, xz.y).w + lift, xz.y)

func go(xz: Vector2, frames := 10) -> void:
    player.teleport_to_world(xz, ground(xz).y, false)
    await wait_frames(frames)

func shot(label: String) -> void:
    if folder.is_empty() or DisplayServer.get_name() == "headless": return
    await RenderingServer.frame_post_draw
    var img := root.get_texture().get_image()
    var file_path := folder.path_join(label+".png")
    check(img.save_png(file_path)==OK, "view " + label)

func view(label: String, stand: Vector2, eye: Vector2, height: float, target: Vector2, lift: float) -> void:
    await go(stand)
    var previous := root.get_camera_3d()
    var cam := Camera3D.new()
    cam.fov = 57.
    cam.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
    current_scene.add_child(cam)
    cam.position = ground(eye, height)
    cam.look_at(ground(target, lift))
    cam.make_current()
    await wait_frames(8)
    print("LIFE area ",label, " position ",player.global_position," camera ",cam.position," target ",ground(target,lift))
    await shot(label)
    previous.make_current()
    cam.queue_free()

func survey() -> void:
    await view("spawn",Vector2(-1,2),Vector2(-4,3),2.6,Vector2(2,-5),.45)
    await view("meadow",Vector2(-41,67),Vector2(-43,65),2.35,Vector2(-35,72),1.05)
    await view("meadow-bank",Vector2(-38,69),Vector2(-39,65.8),1.45,Vector2(-35,72),.92)
    await view("ridge",Vector2(290,-148),Vector2(285,-144),2.5,Vector2(298,-153),1.3)
    await view("ridge-close",Vector2(295,-151),Vector2(292,-149),1.68,Vector2(301,-154),1.65)
    var town := Vector2(590,2200)
    await go(town+Vector2(-6.08,-10.5),94)
    await view("market",town+Vector2(-6.08,-10.5),town+Vector2(-3.6,-8.75),2.15,town+Vector2(-10.05,-11.76),1.07)
    await view("market-close",town+Vector2(-6.3,-9.1),town+Vector2(-6.5,-8.03),1.21,town+Vector2(-9.44,-11.17),.41)
    var shelved = eco.get_node("TerritoryExpansion/Wildlife/TidepoolShelf")
    var anchor: Vector3 = shelved.get_meta("territory_view_anchor")
    var n := Vector2(1060,2260).normalized()
    var cove := Vector2(anchor.x,anchor.z)-Vector2(-n.y,n.x)*22.-n*.25
    var out := cove.normalized()
    var tan_v := Vector2(-out.y,out.x)
    var tide := cove + tan_v*23. + out*3.4
    var shore := cove + tan_v*18. - out*5.
    await view("coast",shore,shore-tan_v*2.-out*3.,3.15,tide,.75)
    await view("coast-side",shore,shore+tan_v*6.-out*1.,4.85,tide,.22)

func district_views() -> void:
    var hubs=eco.get_node("TerritoryExpansion/Humanoids")
    for hub in hubs.get_children():
        var front := axis(hub.get_meta("territory_approach"))
        var middle := axis(hub.get_meta("territory_view_anchor"))
        var forward := (middle-front).normalized()
        var side := Vector2(-forward.y,forward.x)
        await view(str(hub.name),middle-forward*6.,middle-forward*11.+side*2.,3.72,middle,1.12)
        for point in hub.get_children():
            if not point.has_meta("exchange_ground"): continue
            var stop:=axis(point.get_meta("exchange_ground"))
            var point_name:=str(point.get_meta("exchange_id"))
            print("LIFE stop ",point_name," ",stop)
            await view(point_name,stop-forward*4.35,stop-forward*6.6-side*3.35,2.28,stop,1.24)
            check(not prompt().contains("exchange") and not prompt().contains("cache") and not prompt().contains("dispatch") and not prompt().contains("tally") and not prompt().contains("basket"),point_name+" hides [F] beyond player reach")
            if point_name=="HerbCounter":
                await view("counter-trade",stop-forward*2.41,stop-forward*5.8-side*4.2,2.4,stop,1.2)
                check(prompt()=="Herb exchange","unobscured trade cue at the wagon")
                # A single body owns both the interaction target and the
                # other solid fixtures. Those fixtures must still occlude it.
                var solids:=hub.get_node("SolidProps") as StaticBody3D
                var exchange:Node=hub.get_node("TerritoryExchanges")
                var wall:=CollisionShape3D.new()
                var box:=BoxShape3D.new()
                box.size=Vector3(2.2,3.2,.15)
                wall.shape=box
                solids.add_child(wall)
                wall.global_position=ground(stop-forward*1.24,.7)
                wall.rotation.y=atan2(forward.x,forward.y)
                await wait_frames(4)
                check(prompt()!="Herb exchange","wall on same body blocks trade cue")
                await tap_use()
                check(exchange.GetTradeState()==Vector3i.ZERO,"F cannot trade through a counter wall")
                wall.queue_free()
                await wait_frames(4)
                check(prompt()=="Herb exchange","open sight restores the trade cue")
    var den:=Vector2(290,-240)
    var nest: Vector2=terrain.get_webwood_center()
    var marsh:=Vector2(460,340)
    await view("den",den+Vector2(-2,7),den+Vector2(0,13),3.6,den,1.62)
    await view("den-side",den+Vector2(-2,4),den+Vector2(-7,5),4.9,den,2.15)
    await view("web",nest+Vector2(-2,5),nest+Vector2(-4,11),5,nest,1.59)
    await view("web-west",nest+Vector2(-8,4),nest+Vector2(-13,4),2.6,nest,3.15)
    await view("web-floor",nest+Vector2(5,1),nest+Vector2(10,-2),1.8,nest,.95)
    await view("web-above",nest+Vector2(-8,6),nest+Vector2(-12,16),8.4,nest,5.5)
    await view("marsh",marsh+Vector2(0,8),marsh+Vector2(1,16),4.5,marsh,1.45)
    await view("marsh-side",marsh+Vector2(-7,-2),marsh+Vector2(-13,-5),4.7,marsh,1.55)

func tap_use() -> void:
    for down in [true,false]:
        var event := InputEventKey.new()
        event.keycode = KEY_F
        event.physical_keycode = KEY_F
        event.pressed = down
        root.push_input(event, true)
        await process_frame
    await wait_frames(2)

func resident(label: String):
    for a in eco.get_children():
        if a.get("display_name") == label: return a
    return null

func axis(at: Vector3) -> Vector2:
    return Vector2(at.x,at.z)

func prompt() -> String:
    var hint := get_first_node_in_group("hud").get_node_or_null("WorldAction/Ink/Line/Action") as Label
    return hint.text if hint and hint.is_visible_in_tree() else ""

func focus(a) -> bool:
    for offset in [Vector2(0,1),Vector2(1,0),Vector2(0,-1),Vector2(-1,0)]:
        var p := axis(a.global_position)
        await go(p + offset * (player.model.semi_a + a.body_radius + .46),5)
        if prompt().contains(a.display_name): return true
    print("LIFE could not focus ",a.display_name," prompt ",prompt()," state ",a.ai_state,
          " floor ", player.motor.on_ground," player ", player.global_position," actor ",a.global_position)
    return false

func walk_to(p: Vector2, count: int, run := false) -> void:
    var cam := player.get_active_camera() as Camera3D
    if run: Input.action_press("run")
    for i in count:
        var delta := p - axis(player.global_position)
        if delta.length() < .14: break
        var d := delta.normalized()
        var forward := -axis(cam.global_basis.z).normalized().dot(d)
        var right := axis(cam.global_basis.x).normalized().dot(d)
        Input.action_press("move_forward",maxf(forward,0.))
        Input.action_press("move_back",maxf(-forward,0.))
        Input.action_press("move_left",maxf(-right,0.))
        Input.action_press("move_right",maxf(right,0.))
        await physics_frame
    for action in ["move_forward","move_back","move_left","move_right","run"]:
        Input.action_release(action)

func harvest(key: String, offset: Vector2) -> void:
    var item := props.get_node_or_null("Generated/"+key) as MeshInstance3D
    if not check(item != null, key+" loose item registered"): return
    var p := axis(item.global_position)
    var portion: float = item.get_meta("forage_mass")
    await go(p+offset,8)
    var start: float = player.get_volume()
    var before: int = props.eaten
    await walk_to(p,55)
    var dist := p.distance_to(axis(player.global_position))
    check(props.eaten == before+1, key+" walked to one item, count delta "+str(props.eaten-before)+" distance "+str(dist))
    await wait_frames(52)
    var gain: float = player.get_volume() - start
    check(absf(portion-gain)<.0005,key+" gains exact portion "+str(gain))
    check(not is_instance_valid(item),key+" swallowed mesh removed")

func meet() -> void:
    var bunny = resident("Burrow Bunny")
    if not check(bunny!=null and bunny.can_ride,"a small wild bunny can ride"): return
    var volume: float = player.get_volume()
    var hp: float = bunny.hp
    var body_size: Vector3 = bunny.scale
    if check(await focus(bunny),"social prompt: "+prompt()):
        var previous := root.get_camera_3d()
        var cam := Camera3D.new()
        cam.fov=44
        cam.physics_interpolation_mode=Node.PHYSICS_INTERPOLATION_MODE_OFF
        current_scene.add_child(cam)
        cam.position=player.global_position+Vector3(3.9,1.13,-.68)
        cam.look_at(player.global_position.lerp(bunny.global_position,.4) + Vector3.UP*.23)
        cam.make_current()
        await wait_frames(10)
        await shot("first-meeting")
        await tap_use()
        await wait_frames(12)
        check(bunny.riding and bunny.global_position.distance_to(player.global_position)<.6,
            "F scoops an alert wild animal")
        var action_row := get_first_node_in_group("hud").get_node("WorldAction") as Control
        check(prompt() == "Set down Burrow Bunny" and action_row.get_global_rect().position.y > root.size.y*.65,
                "one reachable set-down action, clear of the atlas and sky clock")
        await shot("riding")
        previous.make_current()
        cam.queue_free()
        await walk_to(axis(player.global_position)+Vector2(.53,.58),16)
        await wait_frames(3)
        check(bunny.riding and bunny.global_position.distance_to(player.global_position)<.6,
            "passenger follows moving jelly")
        await tap_use()
        await wait_frames(22)
        var span := axis(bunny.global_position).distance_to(axis(player.global_position))
        check(not bunny.riding and span>=player.model.semi_a and bunny.scale.is_equal_approx(body_size),
            "F lets go, clear of body, scale restored: "+str(span))
        check(is_equal_approx(hp,bunny.hp) and is_equal_approx(volume,player.get_volume()),"no damage or mass from carrying")
        if await focus(bunny):
            await tap_use()
            var on_board: bool = bunny.riding
            var old := axis(bunny.global_position)
            await go(Vector2(0,10))
            print("LIFE release ",on_board," ",bunny.riding," old ",old," new ",bunny.global_position)
            check(on_board and not bunny.riding and old.distance_to(axis(bunny.global_position))<5,
                "a teleport leaves a companion in its home meadow")
    var stag = resident("Meadow Stag")
    if check(stag!=null and await focus(stag),"meet stag: "+prompt()):
        await tap_use()
        check(not stag.riding and stag.greeting_time>0 and stag.hp==stag.max_hp,"F greets instead of scooping a stag")
    var local = null
    var town := Vector2(590,2200)
    var bench := town+Vector2(-4.8,-4.8)*1.4
    await go(bench,12)
    var at_bench := axis(player.global_position).distance_to(bench)
    check(at_bench>.81 and at_bench<4.1 and player.motor.core_span_clear(player.model.foot,player.slime_scale,5),
        "surface arrival next to, not inside, a real bench: "+str(at_bench))
    await view("bench",bench,bench+Vector2(3.1,3.9),2.55,bench,.68)
    await go(town,12)
    for a in eco.get_children():
        if a.get("faction")!=1 or a.get("role") not in [0,1,2,3]: continue
        if axis(a.global_position).distance_to(town)>36: continue
        if await focus(a):
            local=a
            break
    if check(local!=null,"village greeting: "+prompt()):
        await shot("in-town")
        await tap_use()
        check(not local.riding and local.greeting_time>0 and local.hp==local.max_hp,
            "greeting does not damage or absorb the villager")
    var station = eco.get_node("TerritoryExpansion/Humanoids/AlpineRoadCamp/TerritoryExchanges")
    var event_start: float = player.get_volume()
    for id in ["HerbCounter","HerbBasket","HerbCounter","HerbCounter"]:
        var label = station.get_parent().find_child(id+"Prompt",true,false)
        var location: Vector3 = label.get_meta("exchange_ground")
        await go(axis(location)+Vector2(.35,.76),8)
        check(prompt() in ["Herb exchange","Pick up mint","Trade mint","Herb basket"], "station takes priority: "+id+" "+prompt())
        await tap_use()
    check(station.GetTradeState().x==3 and absf(player.get_volume()-event_start-.14)<.0005,
        "real F trade pays one pear even on repeat: "+str(station.GetTradeState()))
    await wait_frames(15)
    if bunny!=null and await focus(bunny):
        var rest: Vector3 = bunny._model_root.scale
        var health: float = player.get_volume()
        bunny.apply_damage(bunny.hp+1,Vector2.ZERO,player,true)
        eco._on_slime_defeated_actor(bunny)
        await wait_frames(8)
        check(bunny._model_root.scale.length()<rest.length()*.95, "defeated target draws into the jelly")
        await wait_frames(12)
        check(not bunny._model_root.visible and absf(player.get_volume()-health-.45)<.0005,"defeated target pays once and hides")
        bunny._respawn_timer = .01
        await wait_frames(5)
        check(bunny.is_alive() and bunny._model_root.visible and rest.is_equal_approx(bunny._model_root.scale),
            "respawn restores the model, no repeated reward")

# Isolate velocity and direction, not the production contact method. Freeze
# only actor roaming and player input, then run real physics at fixed offsets.
func impact_tests() -> void:
    var doe = resident("Meadow Doe")
    if not check(doe != null and doe.is_alive(),"live animal for contact directions"): return
    await go(axis(doe.global_position)+Vector2(0,2.3),9)
    eco.set_process(false)
    player.set_physics_process(false)
    await physics_frame
    var hp: float = doe.hp
    var origin: Vector3 = doe.global_position
    var offset := maxf(.45, player.model.semi_a + doe.body_radius - .23)
    player.motor.teleport_to(origin+Vector3.BACK*offset+Vector3.UP*.016)
    doe._slam_grace=0.
    player.motor.velocity = Vector3.BACK*9.5
    await physics_frame
    check(doe.hp==hp and player.motor.velocity.z>=9.49,"moving away is not a hit")
    player.motor.velocity = Vector3.RIGHT*9.5
    await physics_frame
    check(doe.hp==hp and absf(player.motor.velocity.x-9.5)<.025,"glancing pass preserves diagonal speed")
    player.motor.velocity = Vector3.FORWARD*2.9
    await physics_frame
    check(doe.hp==hp and player.motor.velocity.z>-2.899 and player.motor.velocity.z<0 and doe.greeting_time>0,
        "gentle touch cushions forward speed, elicits greeting, no injury")
    var wall:=StaticBody3D.new()
    var collision:=CollisionShape3D.new()
    var slab:=BoxShape3D.new()
    slab.size=Vector3(1.6,2.8,.075)
    collision.shape=slab
    wall.collision_layer=4
    wall.collision_mask=0
    wall.add_child(collision)
    current_scene.add_child(wall)
    wall.global_position=origin+Vector3.BACK*offset*.5+Vector3.UP*.75
    await physics_frame
    player.motor.velocity = Vector3.FORWARD*9.5
    await physics_frame
    check(doe.hp==hp,"a wall blocks a sprint hit")
    wall.queue_free()
    player.motor.velocity=Vector3.ZERO
    await physics_frame
    await process_frame
    await physics_frame
    player.motor.velocity = Vector3.FORWARD*9.5
    await physics_frame
    var hit_hp: float = doe.hp
    check(hit_hp<hp and player.motor.vertical_vel>0,"head-on contact rebounds, damage "+str(hp-hit_hp))
    await physics_frame
    check(doe.hp==hit_hp,"single hit per encounter grace period")
    player.set_physics_process(true)
    eco.set_process(true)

func play_checks() -> void:
    var available := 0
    for obj in props.get_node("Generated").get_children():
        if obj.has_meta("forage"): available += 1
    check(available == 15, "forage present: "+str(available))
    var hole := Vector2(-34.8,72.3)
    var trail := (hole-Vector2(-52,57)).normalized()
    await go(hole-trail*4.1,12)
    await walk_to(hole+trail*4.1,198)
    var remaining := axis(player.global_position).distance_to(hole+trail*4.1)
    check(remaining < .4 and player.motor.on_ground, "walk right through the real burrow: "+str(remaining))
    await meet()
    await harvest("GladeApple",Vector2(0,1.65))
    await harvest("OrchardWindfallFar",Vector2(1.5,0))
    await impact_tests()

func grass_snapshot(where: String, old: Dictionary) -> Dictionary:
    var route := PackedVector2Array([Vector2(288,-146),Vector2(293,-150),Vector2(299,-153),Vector2(304,-157)])
    var running := {}
    var reg_count := 0
    var nearby := 0
    var trimmed := 0
    var reg_bad := 0
    var bad := 0
    var tall := 0
    var changed := 0
    for holder in [terrain.get_node("Grass"),terrain.get_node("GrassWispy")]:
        for batch in holder.get_children():
            if not batch is MultiMeshInstance3D or not batch.multimesh: continue
            var live: bool = str(batch.name).begins_with("Chunk_")
            var mm: MultiMesh = batch.multimesh
            if axis(batch.position).distance_to(route[2])>52.: continue
            var data:=mm.buffer
            var stride:=12+int(mm.use_colors)*4+int(mm.use_custom_data)*4
            var hit:=false
            for i in range(0, data.size(), stride):
                var p:Vector2 = axis(batch.position)+Vector2(data[i+3],data[i+11])
                if p.distance_squared_to(route[2])>21.*21.: continue
                var nearest := INF
                for j in range(1,route.size()):
                    nearest=minf(nearest,p.distance_to(Geometry2D.get_closest_point_to_segment(p,route[j-1],route[j])))
                var scale_y := Vector3(data[i+1],data[i+5],data[i+9]).length()
                if nearest<1.30 or p.distance_to(Vector2(310,-158)) < 4.1:
                    if live:
                        hit=true
                        trimmed+=1
                        if scale_y>.19: bad+=1
                    else:
                        reg_count+=1
                        if scale_y>.19: reg_bad+=1
                elif live and nearest>5.:
                    nearby+=1
                    if scale_y>.52: tall+=1
            if hit:
                running[batch.get_instance_id()] = mm.get_instance_id()
                if old.has(batch.get_instance_id()) and old[batch.get_instance_id()]!=mm.get_instance_id(): changed+=1
    print("LIFE blades ", where, " moving ",trimmed, " bad ",bad, " reg ",reg_count," bad ", reg_bad," uncut ", tall," / ",nearby," reused ",changed)
    check(trimmed>0 and bad==0,where + " path in moving grass")
    if reg_count>0: check(reg_bad==0,where + " path in regional grass")
    check(tall>10,where + " high blades outside trail")
    if not old.is_empty(): check(changed>0,where + " groomed replacement on retained cell")
    return running

func recenter(target:Vector2) -> void:
    await go(target,8)
    # A fixed-fps process loop can run hundreds of virtual ticks before a
    # high-density, multi-kilometre teleport has finished on the CPU worker.
    var start:=Time.get_ticks_msec()
    while Time.get_ticks_msec() - start < 30000:
        if terrain._grass_worker_task_id==-1 and terrain._grass_center.distance_to(target)<8.: break
        await process_frame
    await wait_frames(2)
    print("LIFE streamed ",target," ",Time.get_ticks_msec()-start," ms, worker ",terrain._grass_worker_task_id)
    check(terrain._grass_center.distance_to(target)<8., "scattered near "+str(target)+" at "+str(terrain._grass_center))

func paths_test() -> void:
    if not check(DisplayServer.get_name()!="headless","grass readback requires native renderer"): return
    var center:=Vector2(299,-153)
    var radius:float=terrain._compute_dynamic_grass_radius(terrain.grass_count)
    var distance:=clampf(radius*.35,13.5,29.)
    print("LIFE grass radius ",radius," shift ",distance)
    await recenter(center+Vector2(distance,0))
    var old:=grass_snapshot("east",{})
    await recenter(center-Vector2(distance,0))
    grass_snapshot("west",old)

func tree_instance(point:Vector3,far:bool) -> int:
    var found := 0
    for group in terrain.get_node("Trees").get_children():
        if group is not MultiMeshInstance3D or (group.name == &"ImpostorForest") != far: continue
        for node in group.get_children():
            if node is not MultiMeshInstance3D or node.multimesh == null: continue
            var mm:MultiMesh = node.multimesh
            if axis(node.global_position).distance_to(axis(point)) > 112.: continue
            for i in mm.instance_count:
                var foot:Vector3 = node.global_transform * mm.get_instance_transform(i).origin
                if foot.distance_squared_to(point)<.1: found += 1
    return found

func strikes_tree(point:Vector3, trunk:Node3D, height:float) -> bool:
    var root_pt:=point+Vector3.UP*height
    var sight:=PhysicsRayQueryParameters3D.create(root_pt+Vector3(3.45,0,0),root_pt,4)
    var hit:=trunk.get_world_3d().direct_space_state.intersect_ray(sight)
    return not hit.is_empty() and hit.collider==trunk

func tree_test() -> void:
    var trees := terrain.get_node("Trees/TrunkColliders") as StaticBody3D
    var rid:=trees.get_rid()
    var start:=trees.get_child_count()
    var tree:=Vector3.ZERO
    var sy:=0.
    var sx:=0.
    var score:=INF
    for i in range(start,PhysicsServer3D.body_get_shape_count(rid)-1,2):
        var base:=PhysicsServer3D.body_get_shape_transform(rid,i).origin
        var crown:=PhysicsServer3D.body_get_shape_transform(rid,i+1).origin
        var size:Dictionary=PhysicsServer3D.shape_get_data(PhysicsServer3D.body_get_shape(rid,i))
        var h:float=(crown.y-base.y)/2.45
        var w:float=size.radius/.90
        var spot := base - Vector3.UP*.8*h
        if spot.y<5. or axis(spot).length()<14. or h<2. or h>2.52 or w>2.43 or axis(spot).length()>score: continue
        if terrain.sample_surface_exact(spot.x,spot.z).y<.97: continue
        score=axis(spot).length()
        tree=spot
        sy=h
        sx=w
    if not check(sy>.0,"nearby live tree "+str(tree)+" width "+str(sx)+" height "+str(sy)): return
    var target:=axis(tree)
    var direction:=(-target).normalized()
    var v:float=player.get_volume()
    await go(target+direction*3.5,9)
    var native:=DisplayServer.get_name()!="headless"
    if native:
        var close_count:=tree_instance(tree,false)
        var far_count:=tree_instance(tree,true)
        check(close_count==1 and far_count==1, "one bark mesh, one distant tree: "+str(close_count)+" / "+str(far_count))
    else:
        print("LIFE SKIP tree meshes: run native to read back MultiMesh transforms")
    check(strikes_tree(tree,trees,.77*sy) and strikes_tree(tree,trees,2.6*sy), "both trunk colliders exist")
    await walk_to(target,36)
    check(is_equal_approx(player.get_volume(),v) and strikes_tree(tree,trees,.77*sy), "small slime touches but cannot swallow a tree")
    var portion:=14.*sx*sx*sy
    var big:=maxf(maxf(2.42,sy*1.05),pow(portion*1.35/player.tuning.volume_per_scale_cubed(),1./3.))
    await go(target+direction*(big*2.15+sx+1.25),6)
    player.set_volume(player.tuning.volume_per_scale_cubed()*big*big*big)
    for i in 172: await physics_frame
    var before:float = player.get_volume()
    var count:int = props.eaten
    print("LIFE giant ",player.slime_scale," radius ",player.model.semi_a," full height ",player.model.full_height," fruit ",portion," at ",player.global_position)
    check(strikes_tree(tree,trees,.77*sy) and (not native or tree_instance(tree,true)==1),"no tree absorbed while resting")
    await walk_to(target,270)
    await wait_frames(4)
    print("LIFE giant now ",player.global_position," mass delta ",player.get_volume()-before," count ",props.eaten-count)
    check(props.eaten==count+1 and absf(player.get_volume()-before-portion)<.001,"a giant pressing in receives one tree portion")
    if native: check(tree_instance(tree,false)==0 and tree_instance(tree,true)==0,"both render distances lose the swallowed trunk")
    check(not strikes_tree(tree,trees,.77*sy) and not strikes_tree(tree,trees,2.6*sy),"both swallowed trunk collisions are gone")
    await walk_to(target-direction*1.9,38)
    await wait_frames(24)
    check((axis(player.global_position)-target).dot(direction)<-.7 and props.eaten==count+1,"walk through without a second award")

func check_village_cache() -> void:
    var saved := load("user://cache/village_baked.scn") as PackedScene
    var live := terrain.get_node_or_null("Village") as Node3D
    if not check(saved != null and live != null, "village bake available"): return
    var state := saved.get_state()
    var linked := 0
    for n in state.get_node_count():
        if state.get_node_instance(n) != null: linked += 1
    if not check(linked == 0, "post-batch village does not reinstantiate imported scenes"): return
    var meshes := live.find_children("*","MeshInstance3D",true,false).size()
    var shapes := live.get_node("VillageColliders").get_child_count()
    var lights := live.find_children("*","OmniLight3D",true,false).size()
    var before := Node.get_orphan_node_ids().size()
    for iteration in 2:
        var replica := saved.instantiate() as Node3D
        check(replica.find_children("*","MeshInstance3D",true,false).size() == meshes and
            replica.get_node("VillageColliders").get_child_count() == shapes and
            replica.find_children("*","OmniLight3D",true,false).size() == lights,
            "warm snapshot matches %d meshes, %d solids and %d lights" % [meshes, shapes, lights])
        replica.free()
        if not check(Node.get_orphan_node_ids().size() == before,
            "no orphaned fishing props after unload "+str(iteration+1)): return

func crossings() -> void:
    var den:=Vector2(290,-240)
    var marsh:=Vector2(460,340)
    await view("den",den+Vector2(-2,7),den+Vector2(0,13),3.6,den,1.62)
    await view("den-side",den+Vector2(-2,4),den+Vector2(-7,5),4.9,den,2.15)
    await view("marsh",marsh+Vector2(0,8),marsh+Vector2(1,16),4.5,marsh,1.45)
    await view("marsh-side",marsh+Vector2(-7,-2),marsh+Vector2(-13,-5),4.7,marsh,1.55)
    await view("marsh-front",marsh+Vector2(0,23),marsh+Vector2(-4,32),6.2,marsh,2.35)
    await go(marsh+Vector2(0,13),8)
    var peak:float=player.global_position.y
    for mark in [4.,0.,-6.,-12.]:
        var destination:Vector2 = marsh + Vector2(0,mark)
        await walk_to(destination,155,true)
        await wait_frames(3)
        print("LIFE approach ",mark," foot ", player.global_position," goal ", destination, " volume ", player.get_volume())
        check(axis(player.global_position).distance_to(destination)<1.2, "warren mouth walk "+str(mark))
    check(player.global_position.y < peak - 1.7 and player.global_position.y>13., "descended into rat vault")
    await shot("marsh-descent")
    await walk_to(marsh+Vector2(0,7),245,true)
    await shot("marsh-exit")
    check(player.global_position.z>345., "warren exit unblocked")
    await go(den+Vector2(0,10))
    await walk_to(den+Vector2(0,-2),202,true)
    print("LIFE wolf den ",player.global_position)
    check(player.global_position.z < den.y+1.2,"wolf approach passable")

func watch_water() -> void:
    if not check(DisplayServer.get_name()!="headless","horizon test requires a native renderer"): return
    var port:=eco.get_node("TerritoryExpansion/Humanoids/SlimebrookHarborWatch") as Node3D
    var stop:=Vector2.ZERO
    for point in port.get_children():
        if point.get_meta("exchange_id","")=="WatchTally":
            stop=axis(point.get_meta("exchange_ground"))
    var front:=axis(port.get_meta("territory_approach"))
    var middle:=axis(port.get_meta("territory_view_anchor"))
    var forward:Vector2=(middle-front).normalized()
    var side:=Vector2(-forward.y,forward.x)
    await go(stop-forward*4.35)
    var previous:=root.get_camera_3d()
    var cam:=Camera3D.new()
    cam.fov=57.
    cam.physics_interpolation_mode=Node.PHYSICS_INTERPOLATION_MODE_OFF
    current_scene.add_child(cam)
    cam.position=ground(stop-forward*6.6-side*3.35,2.28)
    cam.look_at(ground(stop,1.24))
    cam.make_current()
    await wait_frames(6)
    var dark:=0
    # Probe just the empty band of distant ocean clear of the pier and HUD.
    # The test camera and these source coordinates are for a 16:9 viewport.
    for j in 12:
        await RenderingServer.frame_post_draw
        var img:=root.get_texture().get_image()
        var w:=img.get_width()/1280.
        var h:=img.get_height()/720.
        for y in range(ceili(144*h),floori(164*h)):
            for x in range(ceili(875*w),floori(1180*w)):
                if img.get_pixel(x,y).v<.115: dark+=1
        await wait_frames(2)
    check(dark==0,"horizon streak pixels over 12 frames: "+str(dark))
    previous.make_current()
    cam.queue_free()

func run() -> void:
    if not OS.get_user_data_dir().to_lower().contains("slime-life-qa-"):
        push_error("Use an isolated profile under slime-life-qa-*.")
        quit(2)
        return
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--out="): folder=arg.trim_prefix("--out=")
        if arg == "--baseline": baseline=true
        if arg == "--views": views=true
    if not folder.is_empty():
        folder=folder.path_join("before-views" if baseline else "after-views")
        DirAccess.make_dir_recursive_absolute(folder)
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    root.mode=Window.MODE_WINDOWED
    root.size=Vector2i(1280,720)
    await wait_frames(4)
    if "--light-high" in OS.get_cmdline_user_args():
        root.get_node("SettingsManager").set_quality_preset(2,false)
    var main := current_scene
    (main.find_child("PlayButton",true,false) as Button).pressed.emit()
    var deadline := Time.get_ticks_msec()+340000
    while is_instance_valid(main) or current_scene == null or root.get_node_or_null("WorldReadinessOverlay") != null:
        if Time.get_ticks_msec() > deadline:
            push_error("Play timeout")
            quit(2)
            return
        await process_frame
    player=current_scene.get_node("Slime")
    terrain=current_scene.get_node("TerrainScene")
    eco=current_scene.get_node("WorldEcosystem")
    props=current_scene.get_node("Ecosystem")
    await wait_frames(15)
    check(not paused and current_scene.scene_file_path=="res://scenes/main.tscn", "real Play opens world")
    print("LIFE spawn ",player.global_position," scale ",player.slime_scale)
    for actor in eco.get_children():
        if actor.get("display_name") in ["Meadow Stag","Meadow Fawn","Burrow Bunny","Burrow Cottontail"]:
            print("LIFE resident ",actor.display_name," position ", actor.global_position, " type ", actor.role," ride ",actor.can_ride)
    var flags:=OS.get_cmdline_user_args()
    if flags.has("--light"):
        var lighting := preload("res://tools/lighting_checks.gd").new()
        await lighting.run(self)
        lighting = null
        await process_frame
        await RenderingServer.frame_post_draw
        await process_frame
        print("LIFE RESULT ",checks-failed,"/",checks)
        call_deferred("quit", 1 if failed else 0)
        return
    if flags.has("--paths"): await paths_test()
    if flags.has("--horizon"): await watch_water()
    if flags.has("--crossings"): await crossings()
    if flags.has("--trunk"): await tree_test()
    if flags.has("--paths") or flags.has("--crossings") or flags.has("--trunk") or flags.has("--horizon"):
        print("LIFE RESULT ",checks-failed,"/",checks)
        quit(1 if failed else 0)
        return
    if "--barter" in OS.get_cmdline_user_args():
        var result := await preload("res://tools/humanoid_territory_checks.gd").run(self,eco,eco.get_node("TerritoryExpansion/Humanoids"),player)
        check(result==0,"all five stations give finite rewards and one local alert")
        print("LIFE RESULT ",checks-failed,"/",checks)
        quit(1 if failed else 0)
        return
    if "--world" in OS.get_cmdline_user_args():
        check_village_cache()
        await district_views()
    if baseline or views: await survey()
    if not baseline: await play_checks()
    await wait_frames(45)
    print("LIFE RESULT ", checks-failed,"/",checks)
    quit(1 if failed else 0)
