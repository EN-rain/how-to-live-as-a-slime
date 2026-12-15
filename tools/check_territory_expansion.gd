extends SceneTree
## Run the actual menu and world. -- --capture-territories --out <directory> writes
## ground/overhead screenshots on a non-headless renderer. Use -- --profile-territories
## for the paired frame-time check, adding --no-territory-expansion on the control run.
var args := OS.get_cmdline_user_args()
var capture := "--capture-territories" in args
var profile := "--profile-territories" in args
var baseline := "--no-territory-expansion" in args
var only_wildlife := "--wildlife-only" in args
var only_humanoids := "--humanoids-only" in args
var failures := 0
var game: Node3D
var terrain: Node3D
var player: Node3D
var camera: Camera3D
var output := "user://territory-qa"

func _initialize() -> void:
    call_deferred("run")

func verify(ok: bool, message: String) -> void:
    print("TERR ", "PASS " if ok else "FAIL ", message)
    if not ok:
        failures += 1

func run() -> void:
    var out_arg := args.find("--out")
    if out_arg >= 0 and out_arg + 1 < args.size():
        output = args[out_arg + 1]
    if OS.has_feature("headless") and capture:
        push_error("Capture needs an actual renderer.")
        quit(2)
        return
    var start := Time.get_ticks_usec()
    var err := change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    if err != OK:
        quit(1)
        return
    await scene_changed
    current_scene.find_child("PlayButton",true,false).pressed.emit()
    await scene_changed
    if current_scene.scene_file_path != "res://scenes/main.tscn":
        quit(1)
        return
    game = current_scene
    terrain = game.get_node("TerrainScene")
    player = game.get_node("Slime")
    # The main scene enters before the world is populated on an async Play.
    while root.get_node_or_null("WorldReadinessOverlay") != null:
        if Time.get_ticks_usec()-start > 300_000_000:
            push_error("World never became ready")
            quit(1)
            return
        await process_frame
    await frames(30)
    var world := game.get_node("WorldEcosystem")
    print("TERR LOAD us=", Time.get_ticks_usec()-start, " base=", baseline,
        " population=", world.call("get_ecosystem_stats"))
    if profile:
        await run_profile()
        quit(0)
        return
    if baseline:
        verify(not world.has_node("TerritoryExpansion"), "control has no expansion nodes")
        quit(int(failures != 0))
        return
    var expansion := world.get_node_or_null("TerritoryExpansion")
    if expansion == null:
        quit(1)
        return
    var folders := []
    if not only_humanoids:
        folders.append(expansion.get_node("Wildlife"))
    if not only_wildlife:
        folders.append(expansion.get_node("Humanoids"))
    var required_counts := {"MeadowBurrows": 5, "TidepoolShelf": 5, "HowlcrestBorder": 2}
    if capture:
        DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(output))
        game.get_node("HudLayer").hide()
        make_camera()
    for folder in folders:
        verify(folder.get_child_count()==3,str(folder.name)+" has three spatial pockets")
        for pocket in folder.get_children():
            var key := str(pocket.name)
            if not pocket.has_meta("territory_view_anchor") or not pocket.has_meta("territory_approach"):
                verify(false,key+" missing QA anchors")
                continue
            var center:Vector3 = pocket.get_meta("territory_view_anchor")
            var approach:Vector3 = pocket.get_meta("territory_approach")
            var radius:float = pocket.get_meta("territory_view_radius",16.0)
            print("TERR ANCHOR ",key," ",center," entrance ",approach)
            if required_counts.has(key):
                verify_wildlife(world,key,required_counts[key])
            if capture:
                await take_views(key,center,approach,radius)
    if capture and "--wolf-west" in args:
        await wolf_west(expansion.get_node("Wildlife/HowlcrestBorder"))
    if not capture:
        if not only_humanoids:
            await check_discoveries(expansion.get_node("Wildlife"))
        if not only_wildlife:
            failures += await preload("res://tools/humanoid_territory_checks.gd").run(self,world, expansion.get_node("Humanoids"),player)
    if not capture:
        await return_to_menu()
    print("TERR FAILURES ", failures)
    quit(int(failures!=0))

func verify_wildlife(world: Node, name: String, required: int) -> void:
    var actors := world.get_children().filter(func(n):
        return n is Node3D and str(n.get_meta("expansion_pocket",""))==name)
    verify(actors.size()==required,"%s has %s of %s named actors" % [name,actors.size(),required])
    for i in actors.size():
        var a := actors[i] as Node3D
        var p := a.global_position
        var height := floor_y(p.x,p.z)
        verify(absf(p.y-height) <= .80, str(a.get("display_name"))+": near real baked terrain")
        for j in range(i):
            var q: Vector3 = actors[j].global_position
            verify(Vector2(p.x-q.x,p.z-q.z).length()>=.7, name+": no stacked pair")
        if name=="TidepoolShelf":
            verify(height>.4, str(a.get("display_name"))+": dry shoreline")
        if name=="HowlcrestBorder":
            verify(float(a.get("leash_radius"))<=9.0 and bool(a.get("has_room_bounds")),
                str(a.get("display_name"))+": pursuit and patrol bounded")

func check_discoveries(wildlife: Node) -> void:
    for pocket in wildlife.get_children():
        var area:=pocket.get_node_or_null("Discovery") as Node3D
        if area==null:
            verify(false,str(pocket.name)+" discovery exists")
            continue
        var target := area.global_position
        player.call("teleport_to_world",Vector2(target.x,target.z),NAN,false)
        for i in 23:
            await physics_frame
        verify(bool(area.get_meta("discovered",false)) and area.get_node("Proximity").is_stopped(),
            str(pocket.name)+" discovery triggers and disarms once")

func floor_y(x: float, z: float) -> float:
    return terrain.call("sample_surface_exact",x,z).w

func make_camera() -> void:
    if is_instance_valid(camera):
        return
    camera = Camera3D.new()
    camera.fov=62.0
    camera.near=.09
    camera.far=2500
    game.add_child(camera)
    camera.physics_interpolation_mode=Node.PHYSICS_INTERPOLATION_MODE_OFF
    camera.make_current()

func frames(count: int) -> void:
    for i in count:
        await process_frame

func terrain_point(x: float,z: float,lift: float) -> Vector3:
    return Vector3(x, floor_y(x,z)+lift,z)

func stand_to_view(pos:Vector3, center:Vector3) -> void:
    camera.position=pos
    camera.look_at(center,Vector3.UP)
    camera.make_current()
    camera.reset_physics_interpolation()

func read_frame() -> Image:
    await frames(10)
    await RenderingServer.frame_post_draw
    return root.get_texture().get_image()

func render_file(name: String) -> void:
    var img := await read_frame()
    write_image(name, img)

func write_image(name: String, img: Image) -> void:
    verify(img.save_png(output.path_join(name+".png"))==OK,"real screenshot "+name)

func largely_occluded(img:Image) -> bool:
    var buckets := {}
    var n := 0
    for y in range(12,88,6):
        for x in range(15,85,6):
            var c := img.get_pixel(img.get_width()*x/100, img.get_height()*y/100)
            var k := Vector3i(int(c.r*12),int(c.g*12),int(c.b*12))
            buckets[k] = int(buckets.get(k,0))+1
            n += 1
    for key in buckets:
        if buckets[key] > n*.64:
            return true
    return false

func take_views(name: String, center: Vector3, approach: Vector3, radius: float) -> void:
    player.call("teleport_to_world",Vector2(approach.x,approach.z),NAN,false)
    await frames(18)
    for v in [["North",Vector2(0,-1)],["East",Vector2(1,0)],["South",Vector2(0,1)],["West",Vector2(-1,0)]]:
        var bearing: Vector2 = v[1]
        var side := Vector2(-bearing.y,bearing.x)
        var p:Vector2 = Vector2(center.x,center.z)+bearing*radius
        var look := center+Vector3(0,.65,0)
        stand_to_view(Vector3(p.x,maxf(floor_y(p.x,p.y)+4.4,center.y+4.5),p.y),look)
        var img := await read_frame()
        for offset in [Vector2(5,6),Vector2(-6,9),Vector2(0,14)]:
            if not largely_occluded(img):
                break
            var alt:Vector2=p+side*offset.x
            stand_to_view(Vector3(alt.x,maxf(floor_y(alt.x,alt.y)+offset.y,center.y+offset.y),alt.y),look)
            img = await read_frame()
        print("TERR ANGLE ",name," ",v[0]," from ",camera.position)
        write_image(name+"-"+v[0],img)
    stand_to_view(terrain_point(approach.x,approach.z,1.8),center+Vector3(0,.8,0))
    await render_file(name+"-Approach")
    stand_to_view(center+Vector3(radius*.56,radius*1.36,radius*.63),center)
    await render_file(name+"-Overview")

func run_profile() -> void:
    make_camera()
    DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
    root.size = Vector2i(1152,648)
    print("TERR PROFILE viewport=",root.size)
    Engine.max_fps=0
    var outward:=Vector2(1060,2260).normalized()
    var cove:=outward*(float(terrain.call("_find_shoreline_radius",atan2(2260,1060)))-6.0)
    var shore:=cove+Vector2(-outward.y,outward.x)*15-outward*5
    for site in [["Meadow",Vector2(-34,70)],["Cove",shore]]:
        var pt:Vector2=site[1]
        var origin:=terrain_point(pt.x,pt.y,0)
        player.call("teleport_to_world",pt,NAN,false)
        stand_to_view(origin+Vector3(8,7,12),origin)
        await frames(75)
        var ts: Array[int] = []
        for i in 180:
            var start:=Time.get_ticks_usec()
            await process_frame
            ts.append(Time.get_ticks_usec()-start)
        ts.sort()
        print("TERR FRAME ",site[0]," disabled=",baseline," samples=",ts.size(),
            " median_us=",ts[ts.size()/2]," p95_us=",ts[int(ts.size()*.95)])


func wolf_west(pocket: Node3D) -> void:
    var center:Vector3 = pocket.get_meta("territory_view_anchor")
    for i in 5:
        var options := [Vector3(-14,8,6),Vector3(-12,5,10),Vector3(-9,5,-8),Vector3(-19,12,10),Vector3(-19,17,-11)]
        stand_to_view(center+options[i],center+Vector3(0,.75,0))
        await render_file("Howlcrest-West-Option"+str(i+1))


func return_to_menu() -> void:
    var hud:=game.get_node("HudLayer/Hud")
    hud.call("open_menu","notebook")
    await process_frame
    for item in hud.find_children("*","Button",true,false):
        if item.text=="Return to Main Menu":
            item.pressed.emit()
            await scene_changed
            await frames(15)
            verify(current_scene.scene_file_path=="res://main_menu/main_menu.tscn",
                "normal Return to Main Menu unloads world")
            return
    verify(false,"could not find Return to Main Menu")
