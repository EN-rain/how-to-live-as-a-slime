extends SceneTree
## Optional authoring tool: run with Godot .NET and an actual display, not --headless.
## Godot --path . --rendering-method gl_compatibility --script res://main_menu/art/render_title_meadow.gd -- <absolute output.webp>

const PAPER := Color("#f6f3df")
const MEADOW := Color("#82ac5d")
const SEED := 413
var rng := RandomNumberGenerator.new()
var stage: Node3D
var vp: SubViewport

func _initialize() -> void:
    call_deferred("make")

func tint(color: Color, roughness := 1.0) -> StandardMaterial3D:
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = roughness
    mat.cull_mode = BaseMaterial3D.CULL_DISABLED
    return mat

func body(mesh: Mesh, mat: Material, pos: Vector3) -> MeshInstance3D:
    var item := MeshInstance3D.new()
    item.mesh = mesh
    item.material_override = mat
    item.position = pos
    stage.add_child(item)
    return item

func ring_point(i: int, y: float, scale: float) -> Vector3:
    var a := i * TAU / 44.0
    var radius := (3.24 + sin(a * 3.0 + .65) * .19 + cos(a * 5.0) * .11 + sin(a * 9.0) * .054) * scale
    return Vector3(cos(a) * radius * 1.11, y, sin(a) * radius * 0.83)

func soil_layer(upper: float, lower: float, outer: float, inner: float, colors: Array, top_color: Color) -> void:
    var top := SurfaceTool.new()
    top.begin(Mesh.PRIMITIVE_TRIANGLES)
    var skirt := SurfaceTool.new()
    skirt.begin(Mesh.PRIMITIVE_TRIANGLES)
    var soil := tint(Color.WHITE)
    soil.vertex_color_use_as_albedo = true
    for i in 44:
        var a := ring_point(i, upper, outer)
        var b := ring_point(i + 1, upper, outer)
        var c := ring_point(i + 1, lower, inner)
        var d := ring_point(i, lower, inner)
        for p in [Vector3(0, upper, 0), a, b]:
            top.set_color(top_color.lightened(rng.randf_range(0,.045)))
            top.add_vertex(p)
        var shade: Color = colors[i % colors.size()]
        for p in [a, d, c, a, c, b]:
            skirt.set_color(shade)
            skirt.add_vertex(p)
    top.generate_normals(true)
    skirt.generate_normals(true)
    body(top.commit(), soil, Vector3.ZERO)
    body(skirt.commit(), soil, Vector3.ZERO)

func prop(file: String, point: Vector3, scale_factor: float, yaw: float) -> void:
    var model := (load("res://assets/nature/%s.gltf" % file) as PackedScene).instantiate() as Node3D
    model.position = point
    model.scale *= scale_factor
    model.rotation.y = yaw
    stage.add_child(model)

func contact(point: Vector3, size: Vector2, shade: Color) -> void:
    var quad := QuadMesh.new()
    quad.size = size
    var st := ShaderMaterial.new()
    st.shader = Shader.new()
    st.shader.code = "shader_type spatial; render_mode unshaded, shadows_disabled,cull_disabled;
        uniform vec4 tint: source_color;
        void fragment(){ float r=length((UV-vec2(.5))*2.0); ALBEDO=tint.rgb;
        ALPHA=(1.0-smoothstep(0.05,0.99,r))*tint.a; }"
    st.set_shader_parameter("tint", shade)
    var inst := body(quad, st, point)
    inst.rotation.x = -PI * .5
    inst.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

func make() -> void:
    rng.seed = SEED
    vp = SubViewport.new()
    vp.size = Vector2i(1320, 1056)
    vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    vp.own_world_3d = true
    vp.msaa_3d = Viewport.MSAA_4X
    root.add_child(vp)
    stage = Node3D.new()
    vp.add_child(stage)

    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = PAPER
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("#ebf2df")
    env.ambient_light_energy = .74
    var world := WorldEnvironment.new()
    world.environment = env
    stage.add_child(world)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-53, -32, 0)
    sun.light_color = Color("#fff2c5")
    sun.light_energy = 1.12
    sun.shadow_enabled = true
    stage.add_child(sun)

    # Sculpt a small patch of dirt around the game's actual mossy foliage and rocks.
    soil_layer(-.16, -.69, 1.0, .92, [Color("#a27644"), Color("#95663c"), Color("#b57d46"), Color("#ad7541")], MEADOW)
    soil_layer(0, -.18, 1.012, 1.0, [Color("#769247"), Color("#819e55"), Color("#708f41")], MEADOW)
    contact(Vector3(0,-.711,.04), Vector2(9.7, 6.25), Color("#75604c65"))
    contact(Vector3(.22,.028,.13), Vector2(3.6,2.6), Color("#234c3e88"))

    prop("Rock_Medium_1", Vector3(-2.20,-.04,-.86), 1.0, -.3)
    prop("Rock_Medium_2", Vector3(1.88,-.15,-1.30), .72, 1.6)
    prop("Pebble_Round_1", Vector3(1.69,-.02,1.40), .86, .7)
    prop("Pebble_Round_1", Vector3(.64,-.02,2.02), .55, .3)
    prop("Rock_Medium_2", Vector3(2.7,-.07,.54), .38, .4)
    prop("Fern_1", Vector3(-1.90,0,.57), 1.12, .75)
    prop("Fern_1", Vector3(1.83,0,-.20), .78, -.7)
    prop("Flower_3_Group", Vector3(2.06,-.03,.86), .82, .46)
    prop("Flower_4_Group", Vector3(-1.40,-.03,1.52), .75, .70)
    prop("Flower_3_Group", Vector3(-.92,-.03,-1.63), 1.08, -.3)
    prop("Mushroom_Common", Vector3(2.1,-.035,1.11), .72, .5)
    prop("Mushroom_Common", Vector3(2.31,-.04,.93), .48, .3)
    prop("Mushroom_Common", Vector3(-2.19,-.02,-.16), .52, .21)
    for i in 22:
        var a := (i + rng.randf()*.45)*TAU/22.0
        var d := rng.randf_range(1.73,2.98)
        prop("Grass_Common_Short" if i%3==1 else "Clover_1", Vector3(cos(a)*d, 0, sin(a)*d*.72), rng.randf_range(.45,1.05), a)

    # The real game slime material: remove only its physics script for this authoring shot.
    var from := (load("res://scenes/slime.tscn") as PackedScene).instantiate()
    var source := from.get_node("Body") as MeshInstance3D
    var mesh := (source.mesh as SphereMesh).duplicate() as SphereMesh
    mesh.radial_segments = 96
    mesh.rings = 64
    var jelly := source.material_override.duplicate() as ShaderMaterial
    jelly.set_shader_parameter("uFacing", .36)
    jelly.set_shader_parameter("uEyeElevation", .21)
    jelly.set_shader_parameter("uMelt", .36)
    jelly.set_shader_parameter("uOpacity", .69)
    var slime := body(mesh, jelly, Vector3(.03,1.475,.05))
    slime.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
    from.free()

    var cam := Camera3D.new()
    cam.projection = Camera3D.PROJECTION_ORTHOGONAL
    cam.size = 8.0
    cam.position = Vector3(4.8,4.8,9.8)
    stage.add_child(cam)
    cam.look_at(Vector3(0,.77,0))
    cam.make_current()
    RenderingServer.set_default_clear_color(PAPER)
    for frame in 16:
        await process_frame
    await RenderingServer.frame_post_draw
    var args := OS.get_cmdline_user_args()
    var path := args[0] if not args.is_empty() else "user://meadow.webp"
    var shot := vp.get_texture().get_image()
    print("Meadow render: ", shot.get_size(), " background ", shot.get_pixel(10,10).to_html(), " -> ", path)
    var err := shot.save_webp(path, true)
    quit(0 if err==OK else 1)
