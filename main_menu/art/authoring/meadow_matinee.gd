# Authoring-only render of the Meadow Path menu loop. Run from a built Godot .NET checkout.
# Use a fresh scratch profile for the title -> Play path; never load or modify a player save.
# PowerShell (from the project root, with $Godot and $FFmpeg set to their executable paths):
# $work = Join-Path $env:TEMP ('slime-matinee-' + [guid]::NewGuid().ToString('N'))
# $old = $env:APPDATA; $env:APPDATA = Join-Path $work 'profile'
# New-Item -ItemType Directory -Force -Path $env:APPDATA | Out-Null
# try {
#   $script = (Resolve-Path .\main_menu\art\authoring\meadow_matinee.gd).Path
#   & $Godot --path . --windowed --resolution 1280x720 --fixed-fps 30 --disable-vsync --audio-driver Dummy --script $script -- $work | Out-Host
# } finally { $env:APPDATA = $old }
# .\main_menu\art\authoring\encode_matinee.ps1 -Capture $work -Ffmpeg $FFmpeg
# Check the .ogv and .webp in $work\rendered before copying them into main_menu/art.
# This folder is deliberately excluded from game imports. No live 3D cost on the menu.
extends SceneTree

# Offline title capture. Uses the real game's native meshes and shaders, not live gameplay.
const EYE := Vector3(-13.13787, 27.32996, -42.72441)
const AIM := Vector3(-16.0, 23.44448, -28.0)
var cam: Camera3D
var world: Node3D
var terrain: Node3D
var d: String
var bodies: Array[MeshInstance3D] = []
var heading: Vector3
var right: Vector3
var start := Vector3(-18.05,0,-32.40)

func _initialize() -> void:
    call_deferred("run")

func run() -> void:
    var args := OS.get_cmdline_user_args()
    if args.is_empty() or not "slime-matinee-" in OS.get_user_data_dir().to_lower():
        quit(9)
        return
    d = args[0]
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    root.mode = Window.MODE_WINDOWED
    root.size = Vector2i(1280, 720)
    root.content_scale_size = Vector2i.ZERO
    for i in 9: await process_frame
    current_scene.find_child("PlayButton",true,false).pressed.emit()
    await scene_changed
    while root.has_node("WorldReadinessOverlay"): await process_frame
    world = current_scene
    var source := world.get_node("Slime") as Node3D
    terrain = world.get_node("TerrainScene")
    var sky := world.get_node("WorldTimeWeather")
    world.get_node("HudLayer").hide()
    var rig := world.get_node("CameraRig")
    rig.set_process(false)
    rig.set_physics_process(false)
    rig.set_process_input(false)
    cam = Camera3D.new()
    cam.near = 0.15
    cam.far = 6200.0
    world.add_child(cam)
    cam.global_position = EYE
    cam.look_at(AIM)
    cam.fov = 53.0
    cam.make_current()
    root.size = Vector2i(1280, 720)
    root.scaling_3d_scale = 1.0
    sky.set("paused_time",true)
    sky.call("set_time_of_day",.696)
    sky.call("set_weather_state",0,999.0)
    heading = (AIM-EYE).slide(Vector3.UP).normalized()
    right = cam.global_basis.x
    source.call("teleport_to_world",Vector2(start.x,start.z),height(start),false)
    for i in 30: await process_frame
    source.hide()
    # Duplicate only the high-detail visual child, never the simulation / collider.
    var prefab := load("res://scenes/slime.tscn").instantiate() as Node3D
    var original := prefab.get_node("Body") as MeshInstance3D
    var mesh := original.mesh.duplicate() as SphereMesh
    mesh.radial_segments = 56
    mesh.rings = 38
    for j in 4:
        var b := MeshInstance3D.new()
        b.mesh = mesh
        b.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        b.layers = 3
        b.extra_cull_margin = 4.0
        b.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
        var mat := original.material_override.duplicate() as ShaderMaterial
        mat.set_shader_parameter("uEyeSize", Vector2(.117,.185))
        mat.set_shader_parameter("uEyeElevation",.19)
        mat.set_shader_parameter("uEyeSeparation",.33)
        mat.set_shader_parameter("uOpacity",.65)
        mat.set_shader_parameter("uRefractionStrength",.19)
        mat.set_shader_parameter("uDayShallow",Color(["83e9ff","ffd379","ff96ba","89ffb3"][j]))
        mat.set_shader_parameter("uDayDeep",Color(["238eea","f18721","e24e83","21bf83"][j]))
        mat.set_shader_parameter("uRimDay",Color(["c6faff","fff7d3","ffdaee","dbffed"][j]))
        mat.set_shader_parameter("uOutlineDay",Color(["16609b","ba6218","b63178","13866f"][j]))
        b.material_override = mat
        world.add_child(b)
        bodies.append(b)
    prefab.free()
    print("MATINEE READY ",world.scene_file_path," ",root.size," ",cam.global_position," ",cam.fov," center ",start," floor ",height(start)," current camera ",root.get_camera_3d()==cam)
    await shoot()
    quit(0)

func height(p: Vector3) -> float:
    return terrain.call("sample_height",p.x,p.z)

func ground(x: float,z: float) -> Vector3:
    var p := start + right*x + heading*z
    p.y = height(p)
    return p

func put(j: int, foot: Vector3, radius: float, stretch: float=1.0, look: float=0.0, blink: float=1.0, lean: float=0.0) -> float:
    var b := bodies[j]
    b.visible = radius > .005
    if not b.visible: return 0.0
    var flat := radius/sqrt(stretch)
    var sy := radius*stretch
    var h := 1.277*sy
    var to_eye := EYE - foot
    b.global_position = foot + Vector3.UP*h
    b.basis = Basis.from_scale(Vector3(flat,sy,flat))
    var material := b.material_override as ShaderMaterial
    material.set_shader_parameter("uFacing",atan2(to_eye.x,to_eye.z)+look)
    material.set_shader_parameter("uBlink",maxf(.042,blink))
    material.set_shader_parameter("uLean",right*lean)
    return 2.0*h

# "The last drop": two droplets hop onto the blue, the tiny one needs a run-up.
# The tower leans past the balance point; one very late landing closes the loop.
const RATE := 30
const LOOP := 324
const OVERLAP := 18
const RELEASE := 6.7666667
const BASE := 0.89
const CHILD := [0.0, .525, .385, .285]
const LEAVE := [0.0, .33, .46, .62]
const OUT := [0.0, .97, 1.10, 1.32]
const JUMP := [0.0, 1.78, 2.58, 4.23]
const LAND := [0.0, 2.45, 3.32, 5.11]
const HOME := [0.0, 8.15, 8.42, 9.06]
const PERCH := [0.0, 3.18, -2.87, 5.34]
const DEPTH := [0.0, -.62, -.95, -.95]
const SCATTER := [0.0, -2.98, 3.10, 5.25]
const HIT := [0.0, 7.37, 7.61, 7.85]
var shadows: Array[MeshInstance3D] = []
var tracker: FileAccess

func make_shadows() -> void:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;
uniform float strength = 0.65;
void fragment(){
    float radius = length(UV * 2.0 - 1.0);
    float value = 1.0 - smoothstep(0.10, 1.0, radius);
    ALBEDO = vec3(.006,.018,.024);
    ALPHA = value * strength;
}
"""
    for j in 4:
        var node := MeshInstance3D.new()
        var plane := PlaneMesh.new()
        plane.size = Vector2(2.0,2.0)
        node.mesh = plane
        node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        node.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
        var mat := ShaderMaterial.new()
        mat.shader = shader
        mat.render_priority = -4
        node.material_override = mat
        world.add_child(node)
        shadows.append(node)

func shadow(j: int, foot: Vector3, size: float, sy: float) -> void:
    var pic := shadows[j]
    var p := foot
    p.y = height(foot)
    var gap := maxf(0.,foot.y-p.y)
    pic.visible = size > .02 and gap < 2.4
    if not pic.visible: return
    var v := Vector3(.33,0,0)
    var w := Vector3(0,0,.33)
    var normal := Vector3(height(p-v)-height(p+v),.66,height(p-w)-height(p+w)).normalized()
    var rad := 2.77*size/sqrt(sy)*(1.0-.10*gap)
    var axis := Vector3.FORWARD.cross(normal).normalized()
    pic.basis = Basis(axis,normal,axis.cross(normal)).scaled_local(Vector3(rad,1.,rad))
    pic.position = p + Vector3.UP*.042
    pic.material_override.set_shader_parameter("strength",.83*exp(-1.05*gap))

func pulse(t: float, at: float, width: float) -> float:
    var u := (t-at)/width
    return exp(-u*u)

func phase(t: float, a: float,b: float) -> float:
    return clampf((t-a)/(b-a),0.,1.)

func arch(u: float) -> float:
    return 4.0*u*(1.0-u)

func bob(t:float, at:float, duration:float) -> float:
    return arch(phase(t,at,at+duration))

func spring(t:float, at:float) -> float:
    var x := t-at
    if x <= 0.0: return 0.0
    return -sin(21.0*x)*exp(-6.7*x)*1.54

func pip(t: float, j: int) -> float:
    return smoothstep(LEAVE[j]-.02,LEAVE[j]+.19,t)*(1.0-smoothstep(HOME[j]+.29,HOME[j]+.51,t))

func animate(t: float) -> void:
    var rolled := 0.0
    for j in range(1,4):
        rolled += pow(CHILD[j]*pip(t,j),3.0)
    var size := pow(BASE*BASE*BASE-rolled,1.0/3.0)
    var blow := pulse(t,.236,.114)
    var springup := pulse(t,.433,.094)
    var scrunch := pulse(t,6.594,.132)
    var fling := pulse(t,6.797,.075)
    var motion := smoothstep(2.14,3.70,t)*(1.0-smoothstep(6.42,6.75,t))
    var wobble := (.42*sin(5.0*(t-3.43))+.24*sin(7.72*(t-3.02)))*motion
    var wobble2 := sin((t-4.16)*4.6)*motion
    var lean := .98*wobble+.75*pulse(t,6.21,.21)-.11*spring(t,RELEASE)
    var bow := 1.0-.325*blow+.222*springup-.412*scrunch+.32*fling+.025*sin(TAU*t/2.70)
    var blink := 1.-.965*blow-.96*scrunch-.96*pulse(t,1.25,.066)-.96*pulse(t,5.64,.056)-.96*pulse(t,9.91,.055)
    var look := .36*pulse(t,1.46,.33)-.38*pulse(t,2.59,.21)+.48*pulse(t,4.13,.63)
    var eye_up := .18+.25*motion
    bow += .16*spring(t,.87)+.32*spring(t,7.19)
    for j in range(1,4):
        bow += .18*spring(t,LAND[j])+.16*spring(t,HOME[j]+.42)
        blink -= .87*pulse(t,LAND[j]+.052,.056)+.7*pulse(t,HOME[j]+.44,.047)
    var foot := ground(.12*wobble,0)
    foot.y += .24*bob(t,.39,.48)+.28*bob(t,6.76,.43)
    var head := put(0,foot,size,bow,look,blink,lean)
    var top := foot+Vector3.UP*head*.932+right*(lean*size*.30)
    (bodies[0].material_override as ShaderMaterial).set_shader_parameter("uEyeElevation",eye_up)
    shadow(0,foot,size,bow)
    var active := 1
    for j in range(1,4):
        var r: float = CHILD[j]*pip(t,j)
        if r>.04: active+=1
        var side := signf(PERCH[j])
        var prep := pulse(t,JUMP[j]-.071,.075)
        var incoming := phase(t,LEAVE[j],OUT[j])
        var jump := phase(t,JUMP[j],LAND[j])
        var release := phase(t,RELEASE,HIT[j])
        var home := phase(t,HOME[j],HOME[j]+.49)
        var x: float = PERCH[j]
        var anticipation := 0.
        var hopeless := 0.
        if j==3:
            # He hesitates and tries twice, then takes a determined run-up.
            x -= .39*smoothstep(2.10,2.47,t)+.59*smoothstep(3.42,3.72,t)+1.53*smoothstep(3.93,4.37,t)
            hopeless = .38*bob(t,2.10,.37)+.81*bob(t,3.42,.30)
            anticipation = .42*spring(t,2.47)+.34*spring(t,3.72)-.22*pulse(t,3.38,.053)
        var stage := ground(x, DEPTH[j])
        var child_sy := 1.0+.034*sin(TAU*t*.96+j)+.24*spring(t,OUT[j])-.31*prep+.28*spring(t,LAND[j])+.26*spring(t,HIT[j])+anticipation
        child_sy += .154*pulse(t,JUMP[j]+.089,.067)-.187*scrunch+.17*fling
        var base := foot+Vector3.UP*.61+right*(side*.23)
        var at := base.lerp(stage,incoming)
        at.y += (1.87-.19*j)*arch(incoming)+.24*bob(t,OUT[j],.26)+hopeless
        var dest := top+right*(.070*wobble2*j+.023*sin(t*5.6+j))
        at = at.lerp(dest,jump)
        at.y += (1.29+.15*j)*arch(jump)
        var match_look := -side*.51*(1.0-jump)+.13*sin(4.79*t+j)*jump+.23*pulse(t,4.15,.58)*jump
        var dip := 1.0-.94*prep-.92*pulse(t,LAND[j]+.062,.046)-.94*pulse(t,HIT[j]+.048,.064)-.97*pulse(t,5.30+.16*j,.061)
        if t>=RELEASE:
            # Each catches a different amount of spring. The third lags one beat behind.
            var landed := ground(SCATTER[j], DEPTH[j])
            # The initial pile is squashed as a unit at liftoff, separate after that.
            var launch: Vector3 = ground(0,0)+Vector3.UP*[0.0,2.09,3.43,4.46][j]
            at = launch.lerp(landed,release)
            at.y += (1.55+.18*j)*arch(release)+.64*bob(t,HIT[j],.324)+.17*bob(t,HIT[j]+.324,.184)
            at = at.lerp(foot+Vector3.UP*.49,home)
            at.y += (1.19-.12*j)*arch(home)
            match_look = side*lerpf(-.30,.57,smoothstep(.44,1.0,release))
            child_sy += .20*spring(t,HIT[j]+.324)-.206*pulse(t,HOME[j]-.070,.058)
        var lean_j := -.45*side*arch(jump)+.47*wobble*jump+.55*side*arch(release)
        child_sy = clampf(child_sy,.53,1.41)
        var rise := put(j,at,r,child_sy,match_look,dip,lean_j)
        shadow(j,at,r,child_sy)
        top = dest+Vector3.UP*rise*.927+right*(lean_j*r*.33)
    RenderingServer.global_shader_parameter_set("u_wind_strength",.47+.18*pulse(t,2.59,.80)+.34*pulse(t,6.97,.71))
    if tracker: tracker.store_line("%.4f,%d,%.3f,%.3f,%.3f,%.3f"%[t,active,size,bow,blink,wobble])

func shoot() -> void:
    make_shadows()
    tracker = FileAccess.open(d.path_join("beats.csv"),FileAccess.WRITE)
    tracker.store_line("t,actors,hero_size,stretch,blink,wobble")
    animate(0.)
    for i in 5: await RenderingServer.frame_post_draw
    var folder := d.path_join("takes")
    DirAccess.make_dir_recursive_absolute(folder)
    for i in range(-OVERLAP,LOOP):
        var t := fposmod(i/float(RATE),LOOP/float(RATE))
        animate(t)
        await RenderingServer.frame_post_draw
        var img := root.get_texture().get_image()
        var path := folder.path_join("%04d.jpg"%(i+OVERLAP))
        if img.get_size()!=Vector2i(1280,720) or img.save_jpg(path,.985)!=OK:
            push_error("MATINEE capture failed: "+path)
            quit(1)
            return
        if i%30==0: print("MATINEE captured ",i," t ",t)
    tracker.close()
    print("MATINEE complete ",LOOP," frames with ",OVERLAP," handles.")
