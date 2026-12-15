extends SceneTree
## Starter playthrough. Use a QA project configuration with its own user:// directory.
## Script drives normal movement actions and the published map; all local tests are on foot.
var game: Node3D
var player: Node3D
var hud: Node
var eco: Node
var failures := 0
var distance := 0.0
var local_distance := 0.0
var fast_travel: Array[String] = []
var shots := ""
var capture := false
var section := ""
var previous: Vector2
var harbor_motion:Dictionary={}
const HUMAN_CHECK = preload("res://tools/humanoid_territory_checks.gd")
const ACTIONS = ["move_forward","move_back","move_left","move_right","run","jump"]

func _initialize() -> void:
    call_deferred("run")

func expect(ok:bool, msg:String) -> bool:
    print("WALK ", "PASS " if ok else "FAIL ", msg)
    if not ok: failures += 1
    return ok

func run() -> void:
    var args:=OS.get_cmdline_user_args()
    var arg:=args.find("--qa-dir")
    if arg<0 or arg+1>=args.size() or OS.get_user_data_dir().get_file()!=args[arg+1]:
        push_error("Refusing a playthrough with the normal user data directory")
        quit(2)
        return
    print("WALK fresh user folder verified")
    var img:=args.find("--out")
    if img>=0 and img+1<args.size() and DisplayServer.get_name()!="headless":
        capture=true
        shots=args[img+1]
        DirAccess.make_dir_recursive_absolute(shots)
        root.size=Vector2i(1152,648)
    if args.has("--selected-walk-faster"):
        Engine.time_scale=1.0
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    current_scene.find_child("PlayButton",true,false).pressed.emit()
    await scene_changed
    game=current_scene
    player=game.get_node("Slime")
    hud=game.get_node("HudLayer/Hud")
    eco=game.get_node("WorldEcosystem")
    await idle(60)
    var expansion := eco.get_node_or_null("TerritoryExpansion")
    if not expect(expansion!=null,"new Slime starts in actual game, with six territories"):
        quit(1)
        return
    var wildlife:=expansion.get_node("Wildlife")
    var humanoids:=expansion.get_node("Humanoids")
    var meadow:=wildlife.get_node("MeadowBurrows")
    var cove:=wildlife.get_node("TidepoolShelf")
    var howl:=wildlife.get_node("HowlcrestBorder")
    var camp:=humanoids.get_node("AlpineRoadCamp")
    var harbor:=humanoids.get_node("SlimebrookHarborWatch")
    var crypt:=humanoids.get_node("SkeletonCryptOutpost")
    var exchange:=camp.get_node("TerritoryExchanges")
    var initial_volume:=float(player.call("get_volume"))
    if args.has("--wildlife-visual-recheck"):
        await recheck_wildlife(meadow,howl,cove)
        return

    start_segment("Crystal Cave starter")
    var start := xz(player.global_position)
    await travel_to(start+Vector2(0,2.0),.55,2.5)
    expect(xz(player.global_position).distance_to(start)>1.2,"starter actually moves on original cave floor")
    await photo("00-Crystal-Cave-starter")

    await map_jump("Forest Wildlife Glade")
    start_segment("Meadow Burrows")
    await walk_route(meadow,"in")
    await photo("01-Meadow-Burrow-mouth")
    await walk_route(meadow,"exit")
    expect(discovered(meadow),"on-foot traversal triggers the single Meadow discovery")
    await photo("02-Meadow-Burrow-exit")
    await view_pocket(meadow)
    end_segment()

    await map_jump("Spawn Meadow")
    start_segment("Alpine Road Camp")
    await walk_points(PackedVector2Array([Vector2(28,-9), Vector2(57,-36), Vector2(79,-62)]),1.7)
    await walk_route(camp,"in")
    expect(use_state(exchange)==Vector3i.ZERO,"arrive at camp without consuming anything")
    await press_f()
    expect(use_state(exchange).x==1,"F picks up the herb errand")
    await photo("03-Alpine-counter")
    await walk_route(camp,"errand")
    await press_f()
    expect(use_state(exchange).x==2,"F completes the herb basket leg")
    await walk_route(camp,"errand",true)
    await press_f()
    expect(use_state(exchange).x==3,"F pays the camp reward")
    await press_f()
    expect(use_state(exchange).x==3,"camp reward cannot be repeated")
    end_segment()

    start_segment("Howlcrest Border")
    await walk_points(PackedVector2Array([Vector2(131,-102), Vector2(160,-129), Vector2(191,-148),
        Vector2(224,-166),Vector2(248,-157)]),2.0)
    await walk_route(howl,"bypass",true)
    expect(not border_chasing(),"marked bypass stays outside the new wolves' pursuit")
    await photo("04-Howlcrest-fork")
    await walk_route(howl,"in")
    expect(discovered(howl),"Howlcrest warning discovered on foot")
    await photo("05-Howlcrest-danger-line")
    await view_pocket(howl)
    var drew_wolf:=false
    for probe in [Vector2(300,-153),Vector2(302,-153)]:
        await travel_to(probe,.65,7,false,true)
        for frame in 26:
            if border_chasing(): break
            await physics_frame
        if border_chasing():
            drew_wolf=true
            break
    expect(drew_wolf,"stepping past the warning draws a real wolf pursuit")
    expect(eco.call("is_group_provoked",&"howlcrest_border"),
        "crossing the upper trail alerts only its small pack")
    await travel_to(Vector2(289,-147),1.1,9,true)
    await walk_route(howl,"bypass")
    expect(not border_chasing(),"new wolves do not pursue down marked bypass")
    end_segment()

    await map_jump("Shipwreck Cove & Tide Pools")
    start_segment("Tidepool Shelf")
    await walk_route(cove,"in")
    await photo("06-Tidepool-approach")
    await walk_route(cove,"wade")
    var motor: Object=player.get("motor")
    expect(bool(motor.get("in_water")),"Tidepool is actual playable shallow water")
    await photo("07-Tidepool-water")
    await walk_route(cove,"wade",true)
    await walk_route(cove,"shelf")
    expect(discovered(cove),"on-foot access up the ledge triggers the single shelf discovery")
    await photo("08-Tidepool-stone-ledge")
    await view_pocket(cove)
    end_segment()

    await map_jump("Slimebrook Fishing Harbor")
    start_segment("Slimebrook Harbor Watch")
    harbor_motion=HUMAN_CHECK.begin_harbor_motion(eco,harbor)
    await walk_route(harbor,"in")
    await press_f()
    expect(use_state(exchange).y==1,"F takes the harbor tally")
    await walk_route(harbor,"errand")
    await press_f()
    expect(use_state(exchange).y==2,"F checks in at the dispatch box")
    await walk_route(harbor,"errand",true)
    await press_f()
    expect(use_state(exchange).y==3,"returning pays the harbor reward")
    await press_f()
    expect(use_state(exchange).y==3,"harbor reward cannot be repeated")
    await walk_route(harbor,"pier")
    await photo("09-Harbor-pier")
    for i in 360:
        if bool(harbor_motion.get("moving",false)):
            break
        await physics_frame
        HUMAN_CHECK.observe_harbor_motion(harbor_motion)
    expect(not harbor_motion.is_empty() and bool(harbor_motion.get("moving",false)),
        "dock locals moved while the player approached and passed")
    expect(int(harbor_motion.get("throat_idle_samples",-1))==0,"courier did not idle in the player throat")
    harbor_motion={}
    end_segment()
    var growth_before_crypt:=float(player.call("get_volume"))-initial_volume
    expect(absf(growth_before_crypt-.32)<.012,
        "camp and harbor award +.32 with no damage on the safer routes: "+str(growth_before_crypt))

    await map_jump("Skeleton Crypt Entrance")
    start_segment("Skeleton Crypt Outpost")
    await walk_route(crypt,"bypass")
    expect(not eco.call("is_group_provoked",&"forecourt_spur"),"road outside crypt spur does not alert wardens")
    await photo("10-Crypt-road-bypass")
    await walk_route(crypt,"bypass",true)
    await walk_route(crypt,"in")
    var before_cache:=float(player.call("get_volume"))
    await press_f()
    expect(use_state(exchange).z==1,"walking to the cache and F opens it once")
    var after_cache:=float(player.call("get_volume"))
    expect(absf(after_cache-before_cache-.22)<.012,"the cache grants +.22 volume immediately")
    expect(eco.call("is_group_provoked",&"forecourt_spur"),"cache alerts only local spur guards")
    expect(not eco.call("is_group_provoked",&"skel_crypt"),"cache does not alert the underground pack")
    await press_f()
    expect(use_state(exchange).z==1,"cache reward cannot be repeated")
    await photo("11-Crypt-cache")
    for frame in 110:
        if float(player.call("get_volume")) < after_cache-.05: break
        await physics_frame
    var after_hit:=float(player.call("get_volume"))
    expect(after_hit < after_cache-.05 and not bool(player.get("is_dead")),
        "a real crypt warden hit reduces slime volume and is survivable: "+str(after_cache)+" -> "+str(after_hit))
    await walk_route(crypt,"in",true,true)
    expect(not bool(player.get("is_dead")),"survive by sprinting back to the road after the cache")
    end_segment()
    print("WALK SUMMARY on_foot_m=",snappedf(distance,.1)," built_in_map_uses=",fast_travel)
    await normal_exit()

func normal_exit() -> void:
    await press_named_in_game_menu("Return to Main Menu")
    await scene_changed
    await idle(24)
    expect(current_scene.scene_file_path=="res://main_menu/main_menu.tscn","returned to real title via HUD")
    current_scene.find_child("NavButtons",true,false).find_child("QuitButton",true,false).pressed.emit()
    await idle(4)
    var modal:Control=current_scene.get_node("QuitModalOverlay")
    expect(modal.is_visible_in_tree(),"normal quit confirmation displayed")
    print("WALK FAILURES ",failures)
    modal.find_child("QuitButton",true,false).pressed.emit()

func recheck_wildlife(meadow:Node,howl:Node,cove:Node) -> void:
    await map_jump("Forest Wildlife Glade")
    start_segment("Meadow Burrows")
    await walk_route(meadow,"in")
    await photo("01-Meadow-Burrow-mouth")
    await walk_route(meadow,"exit")
    expect(discovered(meadow),"corrected burrow is still passable from mouth to far exit")
    await photo("02-Meadow-Burrow-exit")
    await view_pocket(meadow)
    end_segment()

    await map_jump("Howlcrest Wolf Territory")
    start_segment("Howlcrest Border")
    await walk_points(PackedVector2Array([Vector2(274,-199),Vector2(269,-179),
        Vector2(265,-163),Vector2(281,-146),Vector2(288,-146)]),1.45,true)
    await photo("04-Howlcrest-fork")
    await walk_route(howl,"in")
    await photo("05-Howlcrest-danger-line")
    await view_pocket(howl)
    end_segment()

    await map_jump("Shipwreck Cove & Tide Pools")
    start_segment("Tidepool Shelf")
    await walk_route(cove,"in")
    await photo("06-Tidepool-approach")
    await walk_route(cove,"wade")
    expect(bool(player.get("motor").get("in_water")),"wading still works in the live ocean")
    await photo("07-Tidepool-water")
    await walk_route(cove,"wade",true)
    await walk_route(cove,"shelf")
    expect(discovered(cove),"corrected ledge is still reachable on foot")
    var route:PackedVector2Array=cove.get_meta("territory_walk_shelf")
    var ledge:StaticBody3D=cove.get_node("ShelteredTidalPool/WalkableStoneLedge/Collision")
    var p:=route[route.size()-2].lerp(route[route.size()-1],.8)
    var q:=PhysicsRayQueryParameters3D.create(Vector3(p.x,player.global_position.y+4,p.y),
        Vector3(p.x,player.global_position.y-3,p.y),4)
    var hit:=game.get_world_3d().direct_space_state.intersect_ray(q)
    expect(hit.get("collider")==ledge,"ledge has actual collision below its visible cap")
    await photo("08-Tidepool-stone-ledge")
    await view_pocket(cove)
    end_segment()
    await normal_exit()

func use_state(e:Node) -> Vector3i:
    return e.call("GetTradeState")

func xz(p:Vector3) -> Vector2:
    return Vector2(p.x,p.z)

func discovered(pocket:Node) -> bool:
    return bool(pocket.get_node("Discovery").get_meta("discovered",false))

func border_chasing() -> bool:
    for a in eco.get_children():
        if str(a.get_meta("expansion_pocket",""))=="HowlcrestBorder" and (a.get("target_slime")==player):
            return true
    return false

func map_jump(label:String) -> void:
    stop_move()
    hud.call("open_menu","teleport")
    await idle(5)
    var applied := false
    for candidate in hud.find_children("*","Button",true,false):
        if candidate.is_visible_in_tree() and (str(candidate.text)==label
            or str(candidate.text).begins_with(label+"\n")):
            candidate.pressed.emit()
            applied=true
            break
    if not expect(applied,"built-in Teleport Map button: "+label):
        hud.call("close_menu")
        return
    fast_travel.append(label)
    await idle(24)
    previous=xz(player.global_position)

func start_segment(name:String) -> void:
    section=name
    previous=xz(player.global_position)
    local_distance=0.0
    print("WALK START ",section," ",previous)

func end_segment() -> void:
    print("WALK FOOT ",section," ",snappedf(local_distance,.01)," m ")

func walk_route(pocket:Node,key:String,reverse:=false,sprint:=false) -> void:
    var route:PackedVector2Array=pocket.get_meta("territory_walk_"+key,PackedVector2Array())
    if not expect(route.size()>=2,str(pocket.name)+" has "+key+" waypoints"):
        return
    if reverse:
        route=route.duplicate()
        route.reverse()
    await walk_points(route,.65,sprint)

func walk_points(points:PackedVector2Array, tolerance:float,sprint:=false) -> void:
    for i in points.size():
        var goal:Vector2=points[i]
        var ok:=await travel_to(goal,tolerance if i==points.size()-1 else maxf(tolerance,1.05),12,sprint)
        if not expect(ok,section+" reached "+str(goal)+" from user input; actual "+str(xz(player.global_position))):
            return

func travel_to(goal:Vector2,tolerance:float,seconds:float,force_run:=false,abort_on_chase:=false) -> bool:
    var start:=xz(player.global_position)
    var last:=start
    var since:=0
    var force_side:=0
    var jump_left:=0
    for i in int(seconds*60.0):
        await physics_frame
        if not harbor_motion.is_empty(): HUMAN_CHECK.observe_harbor_motion(harbor_motion)
        if bool(player.get("is_dead")):
            stop_move()
            return false
        if abort_on_chase and border_chasing():
            stop_move()
            return true
        var now:=xz(player.global_position)
        var walked:=now.distance_to(previous)
        if walked<2.0: distance+=walked;local_distance+=walked
        previous=now
        var delta:=goal-now
        if delta.length()<=tolerance:
            stop_move()
            await idle(5)
            return true
        if i%36==35:
            if now.distance_to(last)<.43:
                since+=1
                force_side=36
                if since%3==2: jump_left=15
            else: since=0
            last=now
        var aim:=delta.normalized()
        if force_side>0:
            aim=aim.rotated((1.20 if since%2==1 else -1.20))
            force_side-=1
        motion(aim,force_run or delta.length()>17,clampf(delta.length()*.6,.25,1))
        if jump_left>1:
            Input.action_press("jump");jump_left-=1
        elif jump_left==1:
            Input.action_release("jump");jump_left=0
    stop_move()
    return xz(player.global_position).distance_to(goal)<tolerance

func motion(world_direction:Vector2,sprint:bool,strength:float) -> void:
    var cam:=root.get_camera_3d()
    var fwd:=xz(-cam.global_transform.basis.z).normalized()
    var right:=xz(cam.global_transform.basis.x).normalized()
    var forward:=world_direction.dot(fwd)*strength
    var lateral:=world_direction.dot(right)*strength
    action("move_forward",maxf(forward,0))
    action("move_back",maxf(-forward,0))
    action("move_right",maxf(lateral,0))
    action("move_left",maxf(-lateral,0))
    action("run",1.0 if sprint else 0.0)

func action(name:String,value:float) -> void:
    if value>.015:
        Input.action_press(name,value)
    elif Input.is_action_pressed(name):
        Input.action_release(name)

func stop_move() -> void:
    for a in ACTIONS: Input.action_release(a)

func press_f() -> void:
    stop_move()
    await idle(5)
    var event:=InputEventKey.new()
    event.physical_keycode=KEY_F
    event.keycode=KEY_F
    event.pressed=true
    root.push_input(event,true)
    event.pressed=false
    root.push_input(event,true)

func idle(count:int) -> void:
    for i in count: await physics_frame

func photo(name:String) -> void:
    if not capture: return
    await RenderingServer.frame_post_draw
    var code:=root.get_texture().get_image().save_png(shots.path_join(name+".png"))
    expect(code==OK,"real walking camera "+name)

func press_named_in_game_menu(name:String) -> void:
    hud.call("open_menu","notebook")
    await idle(4)
    for b in hud.find_children("*","Button",true,false):
        if b.text==name:
            b.pressed.emit()
            return
    expect(false,"missing game menu: "+name)



func view_pocket(pocket:Node) -> void:
    if not capture: return
    var previous_camera:=root.get_camera_3d()
    var cam:=Camera3D.new()
    cam.fov=60.0
    cam.physics_interpolation_mode=Node.PHYSICS_INTERPOLATION_MODE_OFF
    game.add_child(cam)
    cam.make_current()
    var target:Vector3=pocket.get_meta("territory_view_anchor")
    var approach:Vector3=pocket.get_meta("territory_approach")
    var r:float=pocket.get_meta("territory_view_radius",14)
    var terrain:=game.get_node("TerrainScene")
    var draw_target:=target+Vector3(0,.75,0)
    var views := [["Entry",approach+Vector3(0,2.8,0)],["North",target+Vector3(0,8,-r)],
            ["East",target+Vector3(r,7,0)],["South",target+Vector3(0,7,r)],
            ["West",target+Vector3(-r,12,0)],["Overview",target+Vector3(r*.55,r*1.25,r*.55)]]
    if pocket.name==&"HowlcrestBorder":
        # Frame between the trunks from the same four bearings; no scenery omitted.
        views=[["Entry",approach+Vector3(-2,2.8,2)],["North",target+Vector3(0,13,-8)],
                ["East",target+Vector3(15,9,0)],["South",target+Vector3(0,7,15)],
                ["West",target+Vector3(-9,4,4)],["Overview",target+Vector3(3,39,5)]]
    for side in views:
        var loc:Vector3=side[1]
        var y:Vector4=terrain.call("sample_surface_exact",loc.x,loc.z)
        loc.y=maxf(loc.y,y.w+2.9)
        cam.position=loc
        cam.look_at(draw_target,Vector3.UP)
        for frame in 5: await process_frame
        await photo(str(pocket.name)+"-inspection-"+str(side[0]))
    previous_camera.make_current()
    cam.queue_free()
