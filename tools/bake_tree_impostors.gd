# Rebuild after replacing a tree model, its textures, or TREE_ASSET_PATHS order.
# Run with Godot .NET and a real graphics driver:
#   godot --path . --script res://tools/bake_tree_impostors.gd
extends SceneTree

const OUTPUT := "res://terrain/textures/tree_impostors.res"
const SIZE := 256

func _initialize():
	bake.call_deferred()

func bake():
	if DisplayServer.get_name() == "headless":
		push_error("Baking the tree atlas requires a rendering device.")
		quit(1)
		return

	var terrain := load("res://terrain/TerrainScene.cs").new() as Node
	var vp := SubViewport.new()
	vp.size = Vector2i.ONE * (SIZE * 3)
	vp.transparent_bg = true
	vp.own_world_3d = true
	vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	root.add_child(vp)

	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	vp.add_child(camera)
	var tree := MeshInstance3D.new()
	tree.lod_bias = 128.0
	vp.add_child(tree)
	var layers: Array[Image] = []
	for i in terrain.call("_tree_archetype_count"):
		var mesh: Mesh = terrain.call("_get_tree_mesh", i)
		if not mesh:
			push_error("Missing tree mesh %d" % i)
			quit(1)
			return
		var dims: Vector3 = terrain.call("_get_tree_impostor_dims", i)
		var height := dims.z - dims.y
		camera.size = height
		camera.position = Vector3(0, (dims.y + dims.z) * 0.5, 20)
		# Match the non-square quad that the runtime builds from INSTANCE_CUSTOM.
		tree.scale = Vector3(height / (2.0 * dims.x), 1, 1)
		tree.mesh = mesh
		# Capture only albedo and coverage. The live shader handles wind and lighting.
		for surface in mesh.get_surface_count():
			var src := mesh.surface_get_material(surface)
			var flat := StandardMaterial3D.new()
			flat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			if src is ShaderMaterial:
				flat.cull_mode = BaseMaterial3D.CULL_DISABLED
				flat.albedo_texture = src.get_shader_parameter("leaf_texture")
				flat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
				flat.alpha_scissor_threshold = src.get_shader_parameter("alpha_scissor")
			else:
				flat.albedo_texture = src.albedo_texture
			tree.set_surface_override_material(surface, flat)
		await RenderingServer.frame_post_draw
		await RenderingServer.frame_post_draw
		var layer := vp.get_texture().get_image()
		layer.convert(Image.FORMAT_RGBA8)
		if layer.get_used_rect().size.y < vp.size.y * 0.75:
			push_error("Empty or incomplete tree projection %d" % i)
			quit(1)
			return
		layer.fix_alpha_edges()
		layer.resize(SIZE, SIZE, Image.INTERPOLATE_LANCZOS)
		layer.fix_alpha_edges()
		layer.generate_mipmaps()
		layers.append(layer)

	var atlas := Texture2DArray.new()
	var status := atlas.create_from_images(layers)
	if status == OK:
		status = ResourceSaver.save(atlas, OUTPUT, ResourceSaver.FLAG_COMPRESS)
	print("Saved %d tree silhouettes: %s (%s)" % [layers.size(), OUTPUT, error_string(status)])
	terrain.free()
	quit(status)
