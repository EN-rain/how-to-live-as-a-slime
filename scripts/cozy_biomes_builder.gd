class_name CozyBiomesBuilder
extends Node3D
## Directional, hand-authored landscape dressing for North Alpine Hot Springs
## (3-step travertine cascade), West Amber Mesa Oasis (box-canyon wadi & linear
## collapsed aqueduct), Coastal Shipwreck Cove (leeward headland & tide-wrack trail),
## and Roadside Life (road-tangent-aligned dirt pull-off laybys). Zero circular rings.

const WorldLandmarks = preload("res://scripts/world_landmarks.gd")
const CavePropFX = preload("res://scripts/cave_prop_fx.gd")

const LAYER_OBSTACLES := 4
const PROP_VIS_END := 260.0
const PROP_VIS_MARGIN := 24.0

var _collider_body: StaticBody3D = null
var _mesh_cache: Dictionary = {}
var _harmonized_mat_cache: Dictionary = {}
var _steam_wisps: Array[Dictionary] = []
var _hot_spring_center_w: Vector3 = Vector3.ZERO
var _fire_seed_counter: int = 200


func build_all(terrain: Node) -> void:
	for ch in get_children():
		remove_child(ch)
		ch.queue_free()
	_steam_wisps.clear()
	_harmonized_mat_cache.clear()
	_fire_seed_counter = 200

	_collider_body = StaticBody3D.new()
	_collider_body.name = "CozyBiomesColliders"
	_collider_body.collision_layer = LAYER_OBSTACLES
	_collider_body.collision_mask = 0
	add_child(_collider_body)

	_build_alpine_hot_springs(terrain)
	_build_mesa_oasis(terrain)
	_build_shipwreck_cove(terrain)
	_build_roadside_pois(terrain)


func _process(delta: float) -> void:
	if _steam_wisps.is_empty():
		return
	var cam := get_viewport().get_camera_3d()
	if cam == null or cam.global_position.distance_squared_to(_hot_spring_center_w) > 95.0 * 95.0:
		return
	for w: Dictionary in _steam_wisps:
		var m := w["node"] as MeshInstance3D
		if m == null:
			continue
		var t: float = fmod(float(w["phase"]) + delta * float(w["speed"]), 1.0)
		w["phase"] = t
		var base_p: Vector3 = w["base"]
		var drift_x := sin(t * TAU + float(w["sway"])) * 0.55
		var drift_z := cos(t * TAU * 0.8 + float(w["sway"])) * 0.55
		m.position = base_p + Vector3(drift_x, t * 4.4, drift_z)
		var sc := lerpf(0.55, 1.55, t)
		m.scale = Vector3(sc, sc * 0.65, sc)
		var alpha := sin(t * PI) * 0.24
		m.set_instance_shader_parameter(&"u_alpha", alpha)


# ==============================================================================
# SHARED HELPERS
# ==============================================================================

func _sample_h(terrain: Node, x: float, z: float) -> float:
	if terrain is TerrainScene:
		return (terrain as TerrainScene).sample_height(x, z)
	if terrain != null and terrain.has_method("sample_height"):
		return float(terrain.call("sample_height", x, z))
	return 22.0


func _apply_material_recursive(node: Node, mat: Material) -> void:
	if node is MeshInstance3D:
		(node as MeshInstance3D).material_override = mat
	for ch in node.get_children():
		_apply_material_recursive(ch, mat)


func _harmonize_prop_mats(node: Node, tint_mul: Color = Color(0.74, 0.69, 0.63), min_rough: float = 0.88, max_spec: float = 0.10) -> void:
	if node == null:
		return
	var stack: Array[Node] = [node]
	while not stack.is_empty():
		var cur: Node = stack.pop_back()
		if cur is MeshInstance3D:
			var mi := cur as MeshInstance3D
			var m := mi.mesh
			if m != null:
				for si in range(m.get_surface_count()):
					var src := mi.get_surface_override_material(si)
					if src == null:
						src = m.surface_get_material(si)
					if src is BaseMaterial3D:
						var cache_key := "%d|%.3f,%.3f,%.3f|%.2f|%.2f" % [src.get_instance_id(), tint_mul.r, tint_mul.g, tint_mul.b, min_rough, max_spec]
						var dup := _harmonized_mat_cache.get(cache_key) as BaseMaterial3D
						if dup == null:
							dup = src.duplicate() as BaseMaterial3D
							dup.albedo_color = Color(
								dup.albedo_color.r * tint_mul.r,
								dup.albedo_color.g * tint_mul.g,
								dup.albedo_color.b * tint_mul.b,
								dup.albedo_color.a
							)
							dup.roughness = maxf(dup.roughness, min_rough)
							dup.metallic = minf(dup.metallic, 0.12)
							dup.metallic_specular = minf(dup.metallic_specular, max_spec)
							_harmonized_mat_cache[cache_key] = dup
						mi.set_surface_override_material(si, dup)
		for ch in cur.get_children():
			stack.append(ch)


func _configure_vis_recursive(node: Node, vis_end: float = PROP_VIS_END, cast_sh: bool = true) -> void:
	if node is GeometryInstance3D:
		var gi := node as GeometryInstance3D
		gi.visibility_range_end = vis_end
		gi.visibility_range_end_margin = PROP_VIS_MARGIN if vis_end > 120.0 else 12.0
		if not cast_sh:
			gi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	for ch in node.get_children():
		_configure_vis_recursive(ch, vis_end, cast_sh)


func _is_small_ground_clutter(gltf_path: String) -> bool:
	return (
		gltf_path.ends_with("Pebble_Round_1.gltf")
		or gltf_path.ends_with("Fern_1.gltf")
		or gltf_path.ends_with("Mushroom_Common.gltf")
		or gltf_path.ends_with("Clover_1.gltf")
		or gltf_path.ends_with("Flower_3_Group.gltf")
		or gltf_path.ends_with("Grass_Wispy_Tall.gltf")
		or gltf_path.ends_with("Grass_Common_Tall.gltf")
	)


func _spawn_gltf(
	parent: Node3D,
	gltf_path: String,
	pos: Vector3,
	yaw: float,
	scale_v: Vector3,
	col_radius: float = 0.0,
	col_height: float = 0.0,
	rot_euler: Vector3 = Vector3.ZERO,
	mat_override: Material = null,
	box_col_size: Vector3 = Vector3.ZERO
) -> Node3D:
	if not _mesh_cache.has(gltf_path):
		var ps := load(gltf_path) as PackedScene
		_mesh_cache[gltf_path] = ps
	var scene_res := _mesh_cache.get(gltf_path) as PackedScene
	if scene_res == null:
		return null
	var inst := scene_res.instantiate() as Node3D
	if inst == null:
		return null
	inst.position = pos
	if rot_euler != Vector3.ZERO:
		inst.rotation = Vector3(rot_euler.x, yaw, rot_euler.z)
	else:
		inst.rotation.y = yaw
	inst.scale = scale_v
	var is_clutter := _is_small_ground_clutter(gltf_path)
	var is_flat_flagstone := (scale_v.y <= 0.30 and col_radius <= 0.0 and box_col_size == Vector3.ZERO)
	_configure_vis_recursive(inst, 95.0 if is_clutter else PROP_VIS_END, not (is_clutter or is_flat_flagstone))
	if mat_override != null:
		_apply_material_recursive(inst, mat_override)
	parent.add_child(inst)

	var basis := Basis.from_euler(inst.rotation)
	if box_col_size != Vector3.ZERO:
		var cs_b := CollisionShape3D.new()
		var bs := BoxShape3D.new()
		bs.size = box_col_size
		cs_b.shape = bs
		cs_b.transform = Transform3D(basis, pos + basis * Vector3(0.0, box_col_size.y * 0.5, 0.0))
		_collider_body.add_child(cs_b)
	elif col_radius > 0.05 and col_height > 0.05:
		var cs := CollisionShape3D.new()
		var cy := CylinderShape3D.new()
		cy.radius = col_radius
		cy.height = col_height
		cs.shape = cy
		cs.position = pos + Vector3(0.0, col_height * 0.5, 0.0)
		_collider_body.add_child(cs)
	return inst


func _add_flagstone(parent: Node3D, terrain: Node, x: float, z: float, yaw: float, scale_xz: float, rock_mat: Material) -> void:
	var sy := _sample_h(terrain, x, z)
	_spawn_gltf(
		parent,
		"res://assets/nature/Rock_Medium_1.gltf",
		Vector3(x, sy - 0.34, z),
		yaw,
		Vector3(scale_xz, 0.26, scale_xz * 0.9),
		0.0,
		0.0,
		Vector3.ZERO,
		rock_mat
	)


func _spawn_rock_cluster_with_scree(parent: Node3D, terrain: Node, xz: Vector2, main_scale: float, yaw: float, seed_val: int, rock_mat: Material) -> void:
	var rocks := [
		"res://assets/nature/Rock_Medium_1.gltf",
		"res://assets/nature/Rock_Medium_2.gltf",
		"res://assets/nature/Rock_Medium_3.gltf",
	]
	var y_main := _sample_h(terrain, xz.x, xz.y)
	_spawn_gltf(parent, rocks[seed_val % rocks.size()], Vector3(xz.x, y_main - 0.22 * main_scale, xz.y), yaw, Vector3.ONE * main_scale, 0.8 * main_scale, 1.2 * main_scale, Vector3.ZERO, rock_mat)
	# Nested secondary stone & pebbles so rocks sit in organic clusters instead of lonely singles
	var sat_off := Vector2(cos(yaw + 0.8), sin(yaw + 0.8)) * (1.15 * main_scale)
	var sat_xz := xz + sat_off
	_spawn_gltf(parent, rocks[(seed_val + 1) % rocks.size()], Vector3(sat_xz.x, _sample_h(terrain, sat_xz.x, sat_xz.y) - 0.16, sat_xz.y), yaw + 1.4, Vector3.ONE * (main_scale * 0.52), 0.4 * main_scale, 0.65 * main_scale, Vector3.ZERO, rock_mat)
	var peb_xz := xz + Vector2(cos(yaw - 1.1), sin(yaw - 1.1)) * (1.05 * main_scale)
	_spawn_gltf(parent, "res://assets/nature/Pebble_Round_1.gltf", Vector3(peb_xz.x, _sample_h(terrain, peb_xz.x, peb_xz.y) - 0.05, peb_xz.y), yaw - 0.6, Vector3.ONE * clampf(main_scale * 0.75, 0.75, 1.35))


func _add_point_light(parent: Node3D, pos: Vector3, col: Color, energy: float = 1.4, light_range: float = 15.0) -> OmniLight3D:
	var omni := OmniLight3D.new()
	omni.position = pos
	omni.light_color = col
	omni.light_energy = energy
	omni.omni_range = light_range
	omni.omni_attenuation = 1.35
	omni.shadow_enabled = false
	omni.distance_fade_enabled = true
	omni.distance_fade_begin = 48.0
	omni.distance_fade_length = 16.0
	parent.add_child(omni)
	return omni


## Subdivided asymmetric kidney/meandering water surface (zero circular bullseyes).
func _add_elongated_water_body(
	parent: Node3D,
	pool_name: String,
	center: Vector3,
	rx: float,
	rz: float,
	yaw: float,
	seed_val: float,
	shallow_col: Color,
	deep_col: Color,
	foam_col: Color,
	flow_speed: float = 0.34,
	impact_world: Vector3 = Vector3(0.0, -9999.0, 0.0)
) -> MeshInstance3D:
	var segs := 24
	var rings := 3
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)

	var ring_verts: Array = []
	var ring_cols: Array = []
	var ring_uvs: Array = []
	var max_r := maxf(rx, rz)
	for ri in rings + 1:
		var rf := float(ri) / float(rings)
		var row_v: Array[Vector3] = []
		var row_c: Array[Color] = []
		var row_u: Array[Vector2] = []
		for si in segs:
			var ang := float(si) * TAU / float(segs)
			var kidney := 1.0 + 0.16 * sin(ang * 2.0 + seed_val) + 0.11 * cos(ang * 3.0 - seed_val * 0.8) + 0.06 * sin(ang * 4.0 + seed_val * 1.4)
			var bend := 0.14 * rx * sin(ang + seed_val)
			var lx := cos(ang) * rx * rf * kidney + bend * rf
			var lz := sin(ang) * rz * rf * kidney
			row_v.append(Vector3(lx, 0.0, lz))
			var alpha_v := 1.0 - smoothstep_local(0.76, 1.0, rf)
			row_c.append(Color(1.0, 1.0, 1.0, alpha_v))
			row_u.append(Vector2(0.5 + 0.5 * (lx / (max_r * 1.3)), 0.5 + 0.5 * (lz / (max_r * 1.3))))
		ring_verts.append(row_v)
		ring_cols.append(row_c)
		ring_uvs.append(row_u)

	for si in segs:
		var s_next := (si + 1) % segs
		for ri in rings:
			var v00: Vector3 = ring_verts[ri][si]
			var v01: Vector3 = ring_verts[ri][s_next]
			var v10: Vector3 = ring_verts[ri + 1][si]
			var v11: Vector3 = ring_verts[ri + 1][s_next]
			var c00: Color = ring_cols[ri][si]
			var c01: Color = ring_cols[ri][s_next]
			var c10: Color = ring_cols[ri + 1][si]
			var c11: Color = ring_cols[ri + 1][s_next]
			var u00: Vector2 = ring_uvs[ri][si]
			var u01: Vector2 = ring_uvs[ri][s_next]
			var u10: Vector2 = ring_uvs[ri + 1][si]
			var u11: Vector2 = ring_uvs[ri + 1][s_next]

			st.set_normal(Vector3.UP); st.set_color(c00); st.set_uv(u00); st.add_vertex(v00)
			st.set_normal(Vector3.UP); st.set_color(c10); st.set_uv(u10); st.add_vertex(v10)
			st.set_normal(Vector3.UP); st.set_color(c11); st.set_uv(u11); st.add_vertex(v11)

			st.set_normal(Vector3.UP); st.set_color(c00); st.set_uv(u00); st.add_vertex(v00)
			st.set_normal(Vector3.UP); st.set_color(c11); st.set_uv(u11); st.add_vertex(v11)
			st.set_normal(Vector3.UP); st.set_color(c01); st.set_uv(u01); st.add_vertex(v01)

	var mi := MeshInstance3D.new()
	mi.name = pool_name
	mi.mesh = st.commit()
	mi.position = center
	mi.rotation.y = yaw
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mi.visibility_range_end = PROP_VIS_END + 60.0
	mi.visibility_range_end_margin = PROP_VIS_MARGIN
	mi.material_override = CavePropFX.make_cave_water_mat(shallow_col, deep_col, foam_col, false, impact_world, flow_speed)
	parent.add_child(mi)
	return mi


static func smoothstep_local(e0: float, e1: float, x: float) -> float:
	var t := clampf((x - e0) / maxf(e1 - e0, 0.0001), 0.0, 1.0)
	return t * t * (3.0 - 2.0 * t)


func _add_waterfall_ribbon(parent: Node3D, node_name: String, top_p: Vector3, bot_p: Vector3, width: float, mat: Material) -> void:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rows := 8
	var dir_xz := Vector2(bot_p.x - top_p.x, bot_p.z - top_p.z)
	if dir_xz.length_squared() < 0.001:
		dir_xz = Vector2(0.0, 1.0)
	dir_xz = dir_xz.normalized()
	var side_v := Vector3(-dir_xz.y, 0.0, dir_xz.x) * (width * 0.5)
	for r in rows:
		var t0 := float(r) / float(rows)
		var t1 := float(r + 1) / float(rows)
		var p0 := top_p.lerp(bot_p, t0) + Vector3(0.0, sin(t0 * PI) * 0.68, 0.0)
		var p1 := top_p.lerp(bot_p, t1) + Vector3(0.0, sin(t1 * PI) * 0.68, 0.0)
		var n := Vector3(dir_xz.x, 0.35, dir_xz.y).normalized()
		var a0 := clampf(sin(t0 * PI) * 1.15, 0.15, 1.0)
		var a1 := clampf(sin(t1 * PI) * 1.15, 0.15, 1.0)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a0)); st.set_uv(Vector2(0.0, t0)); st.add_vertex(p0 - side_v)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a1)); st.set_uv(Vector2(0.0, t1)); st.add_vertex(p1 - side_v)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a1)); st.set_uv(Vector2(1.0, t1)); st.add_vertex(p1 + side_v)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a0)); st.set_uv(Vector2(0.0, t0)); st.add_vertex(p0 - side_v)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a1)); st.set_uv(Vector2(1.0, t1)); st.add_vertex(p1 + side_v)
		st.set_normal(n); st.set_color(Color(1, 1, 1, a0)); st.set_uv(Vector2(1.0, t0)); st.add_vertex(p0 + side_v)
	var mi := MeshInstance3D.new()
	mi.name = node_name
	mi.mesh = st.commit()
	mi.material_override = mat
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mi.visibility_range_end = PROP_VIS_END
	parent.add_child(mi)


func _add_real_campfire(parent: Node3D, terrain: Node, center_xz: Vector2, seed_val: int, stone_mat: Material = null) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = seed_val
	var cy := _sample_h(terrain, center_xz.x, center_xz.y)
	# Organic uneven stone cluster (avoid regular 8-gon ring)
	var stone_offsets: Array[Vector2] = [
		Vector2(0.68, 0.14), Vector2(0.42, 0.58), Vector2(-0.18, 0.72), Vector2(-0.62, 0.34),
		Vector2(-0.74, -0.24), Vector2(-0.22, -0.68), Vector2(0.45, -0.56),
	]
	for si in stone_offsets.size():
		var off := stone_offsets[si] + Vector2(rng.randf_range(-0.10, 0.10), rng.randf_range(-0.10, 0.10))
		var sx := center_xz.x + off.x
		var sz := center_xz.y + off.y
		var sy := _sample_h(terrain, sx, sz) - 0.05
		var use_rock := (si % 3 == 0)
		var sc := rng.randf_range(0.24, 0.34) if use_rock else rng.randf_range(0.65, 0.98)
		_spawn_gltf(
			parent,
			"res://assets/nature/Rock_Medium_1.gltf" if use_rock else "res://assets/nature/Pebble_Round_1.gltf",
			Vector3(sx, sy, sz), rng.randf() * TAU, Vector3(sc, sc * 0.85, sc),
			0.0, 0.0, Vector3.ZERO, stone_mat if use_rock else null
		)

	var bark_mat := CavePropFX.make_bark_mat(Color(0.32, 0.22, 0.16), Vector2(1.0, 2.0))
	for li in 3:
		var sang := float(li) * 2.1 + 0.4
		var log_m := MeshInstance3D.new()
		log_m.name = "FireStick_%d" % li
		var cm := CylinderMesh.new()
		cm.top_radius = 0.06
		cm.bottom_radius = 0.08
		cm.height = 0.95
		cm.radial_segments = 8
		log_m.mesh = cm
		log_m.material_override = bark_mat
		log_m.position = Vector3(center_xz.x, cy + 0.14, center_xz.y)
		log_m.rotation = Vector3(1.18, sang, 0.18)
		log_m.visibility_range_end = PROP_VIS_END
		parent.add_child(log_m)

	_fire_seed_counter += 1
	CavePropFX.attach_torch_fire(parent, Vector3(center_xz.x, cy + 0.18, center_xz.y), _fire_seed_counter, 0.62)
	_add_point_light(parent, Vector3(center_xz.x, cy + 1.05, center_xz.y), Color(1.0, 0.66, 0.30), 1.65, 16.0)


func _add_torch_sconce(parent: Node3D, pos: Vector3, yaw: float, scale_v: Vector3 = Vector3.ONE * 1.45) -> void:
	var tr := _spawn_gltf(parent, "res://assets/dungeon/torch_lit.gltf.glb", pos, yaw, scale_v, 0.22, 1.6)
	_harmonize_prop_mats(tr, Color(0.74, 0.68, 0.60), 0.90, 0.08)
	_fire_seed_counter += 1
	var flame_p := pos + Vector3(0.0, 0.42 * scale_v.y, 0.0)
	CavePropFX.attach_torch_fire(parent, flame_p, _fire_seed_counter, 0.30)
	_add_point_light(parent, flame_p + Vector3(0.0, 0.35, 0.0), Color(1.0, 0.76, 0.42), 1.45, 16.0)


# ==============================================================================
# 1. NORTH — ALPINE HOT SPRINGS (12, -760): 3-STEP NW->SE MOUNTAIN CASCADE
# ==============================================================================

func _build_alpine_hot_springs(terrain: Node) -> void:
	var root := Node3D.new()
	root.name = "AlpineHotSprings"
	add_child(root)

	var c2 := WorldLandmarks.ALPINE_HOTSPRING_CENTER
	var cy := _sample_h(terrain, c2.x, c2.y)
	_hot_spring_center_w = Vector3(c2.x, cy, c2.y)

	var rock_mat := CavePropFX.make_rock_shader_mat({
		"warm_tint": Color(0.60, 0.60, 0.56),
		"cool_tint": Color(0.36, 0.40, 0.46),
		"moss_tint": Color(0.22, 0.46, 0.18),
		"meadow_blend": 0.0,
	})

	# 3-Tier Directional Travertine Cascade (Upper NW Source -> Main Kidney Basin -> Lower SE Spillover)
	# Each water level is pegged to its stepped terrace floor (+0.44m above carved pocket floor)
	var upper_xz := c2 + Vector2(-9.2, -9.2)
	var upper_y := maxf(_sample_h(terrain, upper_xz.x, upper_xz.y) + 0.44, 75.64)
	_add_elongated_water_body(
		root, "UpperSourcePool", Vector3(upper_xz.x, upper_y, upper_xz.y),
		3.6, 2.5, -0.78, 1.2,
		Color(0.26, 0.80, 0.84), Color(0.06, 0.34, 0.42), Color(0.90, 0.98, 1.0), 0.42
	)

	var main_pool_y := maxf(cy + 0.50, 72.82)
	var main_impact := Vector3(c2.x - 3.6, main_pool_y, c2.y - 3.6)
	_add_elongated_water_body(
		root, "MainThermalPool", Vector3(c2.x, main_pool_y, c2.y),
		6.8, 4.4, -0.76, 2.4,
		Color(0.20, 0.76, 0.80), Color(0.04, 0.30, 0.38), Color(0.86, 0.96, 1.0), 0.32, main_impact
	)

	var wf_mat := CavePropFX.make_cave_water_mat(
		Color(0.26, 0.82, 0.88), Color(0.08, 0.42, 0.52), Color(0.92, 0.98, 1.0), true, main_impact, 0.92
	)
	_add_waterfall_ribbon(root, "SpringWaterfall", Vector3(upper_xz.x + 2.1, upper_y + 0.14, upper_xz.y + 2.1), main_impact, 2.2, wf_mat)

	var lower_xz := c2 + Vector2(8.6, 8.6)
	var lower_y := maxf(_sample_h(terrain, lower_xz.x, lower_xz.y) + 0.44, 70.44)
	_add_elongated_water_body(
		root, "LowerRunoffPool", Vector3(lower_xz.x, lower_y, lower_xz.y),
		4.2, 2.9, -0.72, 3.8,
		Color(0.22, 0.74, 0.78), Color(0.05, 0.32, 0.38), Color(0.84, 0.94, 0.98), 0.28
	)
	_add_waterfall_ribbon(root, "SpilloverCascade", Vector3(c2.x + 4.1, main_pool_y + 0.10, c2.y + 4.1), Vector3(lower_xz.x - 1.8, lower_y, lower_xz.y - 1.8), 1.8, wf_mat)

	# Heavy Fractured Cliff Framing on NW/W/NE ridge backdrop (SE view kept cleanly open!)
	var cliff_specs := [
		[Vector2(-15.5, -14.5), Vector3(5.2, 5.2, 4.4)],
		[Vector2(-9.0, -16.0), Vector3(4.6, 4.4, 3.8)],
		[Vector2(-16.5, -7.0), Vector3(4.2, 3.8, 3.4)],
		[Vector2(-13.5, 1.8), Vector3(3.4, 2.8, 2.9)],
		[Vector2(-2.0, -14.5), Vector3(4.0, 3.4, 3.2)],
		[Vector2(-21.0, -19.0), Vector3(5.8, 5.8, 4.8)],
		[Vector2(-24.5, -9.5), Vector3(5.0, 4.6, 4.0)],
		[Vector2(5.5, -17.5), Vector3(4.8, 4.2, 3.8)],
	]
	for ci in cliff_specs.size():
		var coff: Vector2 = cliff_specs[ci][0]
		var cr: Vector3 = cliff_specs[ci][1]
		var cx := c2.x + coff.x
		var cz := c2.y + coff.y
		CavePropFX.spawn_fractured_boulder(root, Vector3(cx, _sample_h(terrain, cx, cz) + cr.y * 0.16, cz), cr, rock_mat, 10 + ci, true)

	# Asymmetric shoreline boulder clusters flanking the water edges cleanly
	var rock_clusters := [
		[Vector2(-6.6, -4.8), 1.35, 0.4], [Vector2(-4.8, 4.2), 1.45, 1.2], [Vector2(0.4, 6.2), 1.20, 2.1],
		[Vector2(3.8, -5.8), 1.30, 2.8], [Vector2(11.8, 5.2), 1.15, 0.9], [Vector2(4.4, 11.4), 1.10, 1.7],
		[Vector2(-10.2, -12.4), 1.55, 2.4], [Vector2(-18.0, 4.5), 1.75, 0.7],
	]
	for rci in rock_clusters.size():
		_spawn_rock_cluster_with_scree(root, terrain, c2 + (rock_clusters[rci][0] as Vector2), float(rock_clusters[rci][1]), float(rock_clusters[rci][2]), 200 + rci, rock_mat)

	# Low weathered timber bath deck tucked cleanly on dry NE bank (clear of water & prop overlap!)
	var dock_xz := c2 + Vector2(9.2, -4.8)
	var dock_y := _sample_h(terrain, dock_xz.x, dock_xz.y)
	var dock_yaw := atan2(-dock_xz.x + c2.x, -dock_xz.y + c2.y)
	var dock_b := Basis(Vector3.UP, dock_yaw)
	var dock_w := Vector3(dock_xz.x, dock_y - 0.18, dock_xz.y)
	var pier := _spawn_gltf(root, "res://assets/fishing/structure-platform-dock.glb", dock_w, dock_yaw, Vector3(1.05, 0.95, 1.05), 0.0, 0.0, Vector3.ZERO, null, Vector3(5.2, 0.8, 2.4))
	_harmonize_prop_mats(pier, Color(0.72, 0.66, 0.58), 0.90, 0.08)
	var towel_cr := _spawn_gltf(root, "res://assets/dungeon/crates_stacked.gltf.glb", dock_w + dock_b * Vector3(2.8, 0.04, -1.6), dock_yaw - 0.4, Vector3.ONE * 1.12, 0.75, 1.2)
	_harmonize_prop_mats(towel_cr, Color(0.72, 0.66, 0.58), 0.90, 0.08)
	var bath_keg := _spawn_gltf(root, "res://assets/dungeon/keg_decorated.gltf.glb", dock_w + dock_b * Vector3(-2.6, 0.04, -1.9), dock_yaw + 0.5, Vector3.ONE * 1.15, 0.75, 1.2)
	_harmonize_prop_mats(bath_keg, Color(0.72, 0.66, 0.58), 0.90, 0.08)
	_add_torch_sconce(root, dock_w + dock_b * Vector3(-2.1, 0.72, 1.1), dock_yaw + 0.3)
	_add_torch_sconce(root, dock_w + dock_b * Vector3(2.1, 0.72, 1.1), dock_yaw - 0.3)

	# Winding flagstone walk from South mountain spur trail ((16, -738) -> East soaking pier)
	var path_pts: Array[Vector2] = [
		Vector2(4.2, 18.5), Vector2(6.5, 15.2), Vector2(11.0, 12.2),
		Vector2(13.2, 8.2), Vector2(12.2, 4.0), Vector2(10.0, 0.2), Vector2(8.0, -2.2),
	]
	for pi_s in path_pts.size():
		var pp := c2 + path_pts[pi_s]
		_add_flagstone(root, terrain, pp.x, pp.y, float(pi_s) * 0.55, 1.15, rock_mat)

	# Single weathered mossy overlook log facing the open SE valley panorama
	var bark_mat := CavePropFX.make_bark_mat(Color(0.78, 0.72, 0.66))
	var vista_log_xz := c2 + Vector2(1.4, 10.6)
	CavePropFX.spawn_bark_fallen_log(root, Vector3(vista_log_xz.x, _sample_h(terrain, vista_log_xz.x, vista_log_xz.y) + 0.22, vista_log_xz.y), -0.78, 0.04, 3.6, 0.34, 71, bark_mat, true)

	# Asymmetric conifer groves tucked onto NW/W/NE ridges (leaving SE view completely unobstructed)
	var pine_spots := [
		[Vector2(-19.0, 6.0), 1.15, 0], [Vector2(-23.5, 1.5), 1.40, 1], [Vector2(-26.0, -14.0), 1.35, 0],
		[Vector2(-16.0, -22.5), 1.50, 1], [Vector2(-4.0, -23.0), 1.25, 0], [Vector2(10.5, -21.0), 1.45, 1],
		[Vector2(18.0, -14.5), 1.30, 0], [Vector2(21.0, -5.5), 1.18, 1], [Vector2(-11.0, 14.5), 1.28, 0],
		[Vector2(-18.5, 13.0), 1.52, 1],
	]
	for ps in pine_spots:
		var px := c2.x + (ps[0] as Vector2).x
		var pz := c2.y + (ps[0] as Vector2).y
		var psc := float(ps[1])
		var p_model := "res://assets/nature/Pine_1.gltf" if int(ps[2]) == 0 else "res://assets/nature/Pine_2.gltf"
		_spawn_gltf(root, p_model, Vector3(px, _sample_h(terrain, px, pz) - 0.30, pz), psc * 2.1, Vector3.ONE * psc, 0.55 * psc, 4.2 * psc)

	# Damp cliff-toe ferns, wispy grass & mushrooms clustered in shaded crevices
	var alpine_flora := [
		[Vector2(-11.8, -5.0), "res://assets/nature/Fern_1.gltf", 1.25],
		[Vector2(-10.2, -2.5), "res://assets/nature/Mushroom_Common.gltf", 1.15],
		[Vector2(-7.8, 2.2), "res://assets/nature/Fern_1.gltf", 1.35],
		[Vector2(-6.4, 5.4), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.20],
		[Vector2(-2.2, -8.8), "res://assets/nature/Fern_1.gltf", 1.30],
		[Vector2(2.6, -9.2), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.25],
		[Vector2(11.4, -5.8), "res://assets/nature/Fern_1.gltf", 1.18],
		[Vector2(12.2, 6.8), "res://assets/nature/Grass_Wispy_Tall.gltf", 1.25],
		[Vector2(5.2, 13.0), "res://assets/nature/Fern_1.gltf", 1.22],
		[Vector2(-0.5, 8.8), "res://assets/nature/Mushroom_Common.gltf", 1.10],
	]
	for af in alpine_flora:
		var fx := c2.x + (af[0] as Vector2).x
		var fz := c2.y + (af[0] as Vector2).y
		_spawn_gltf(root, String(af[1]), Vector3(fx, _sample_h(terrain, fx, fz) - 0.05, fz), fx * 0.3, Vector3.ONE * float(af[2]))

	# Soft fresnel-faded steam wisps (1 shared mesh + 1 shared ShaderMaterial, zero hard polygon edges)
	var rng := RandomNumberGenerator.new()
	rng.seed = 4108
	var sm := SphereMesh.new()
	sm.radius = 0.85
	sm.height = 1.1
	sm.radial_segments = 12
	sm.rings = 6
	var w_shader := Shader.new()
	w_shader.code = """shader_type spatial;
render_mode unshaded, depth_draw_never;
instance uniform float u_alpha = 0.18;
void fragment() {
	float ndotv = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	ALBEDO = vec3(0.92, 0.98, 1.0);
	ALPHA = u_alpha * pow(ndotv, 2.4);
}
"""
	var wmat := ShaderMaterial.new()
	wmat.shader = w_shader
	var steam_centers := [upper_xz, c2, c2 + Vector2(2.0, -1.5), c2 + Vector2(-2.0, 1.5), lower_xz]
	for wi in 10:
		var sc_xz: Vector2 = steam_centers[wi % steam_centers.size()] + Vector2(rng.randf_range(-1.8, 1.8), rng.randf_range(-1.8, 1.8))
		var w_mi := MeshInstance3D.new()
		w_mi.name = "SteamWisp_%d" % wi
		w_mi.mesh = sm
		w_mi.material_override = wmat
		w_mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		w_mi.visibility_range_end = 115.0
		var base_p := Vector3(sc_xz.x, _sample_h(terrain, sc_xz.x, sc_xz.y) + 0.55, sc_xz.y)
		w_mi.position = base_p
		w_mi.set_instance_shader_parameter(&"u_alpha", 0.18)
		root.add_child(w_mi)
		_steam_wisps.append({
			"node": w_mi,
			"base": base_p,
			"phase": float(wi) / 10.0,
			"speed": rng.randf_range(0.14, 0.22),
			"sway": rng.randf() * TAU,
		})


# ==============================================================================
# 2. WEST — AMBER MESA OASIS (-920, -110): BOX-CANYON WADI & COLLAPSED AQUEDUCT
# ==============================================================================

func _build_mesa_oasis(terrain: Node) -> void:
	var root := Node3D.new()
	root.name = "AmberMesaOasis"
	add_child(root)

	var c2 := WorldLandmarks.MESA_OASIS_CENTER
	var sand_rock_mat := CavePropFX.make_rock_shader_mat({
		"warm_tint": Color(0.76, 0.44, 0.24),
		"cool_tint": Color(0.48, 0.26, 0.14),
		"moss_tint": Color(0.64, 0.48, 0.28),
		"meadow_blend": 0.0,
	})

	# Elongated Meandering SW-to-NE Wadi Pool clearly pooling inside the carved -1.65m trough
	var wadi_a := c2 + Vector2(-4.8, 2.2)
	var wadi_b := c2 + Vector2(5.2, -4.6)
	var wy_a := maxf(_sample_h(terrain, wadi_a.x, wadi_a.y) + 0.64, 45.18)
	var wy_b := maxf(_sample_h(terrain, wadi_b.x, wadi_b.y) + 0.64, 45.18)
	var wadi_yaw := atan2(0.80, -0.60)
	_add_elongated_water_body(
		root, "OasisWadiWest", Vector3(wadi_a.x, wy_a, wadi_a.y),
		7.8, 4.6, wadi_yaw, 3.1,
		Color(0.14, 0.70, 0.66), Color(0.02, 0.24, 0.30), Color(0.86, 0.96, 0.90), 0.24
	)
	_add_elongated_water_body(
		root, "OasisWadiEast", Vector3(wadi_b.x, wy_b, wadi_b.y),
		7.4, 4.3, wadi_yaw + 0.18, 4.7,
		Color(0.14, 0.70, 0.66), Color(0.02, 0.24, 0.30), Color(0.86, 0.96, 0.90), 0.24
	)

	# Continuous Overlapping NW Box-Canyon Mesa Cliff Slabs embedded deep into escarpment (no floating spheres!)
	var cliff_specs := [
		[Vector2(-25.0, -7.5), Vector3(7.5, 5.2, 6.2)],
		[Vector2(-19.0, -16.0), Vector3(8.2, 6.8, 6.4)],
		[Vector2(-11.0, -20.5), Vector3(7.8, 6.0, 5.8)],
		[Vector2(-2.0, -21.5), Vector3(8.4, 7.2, 6.2)],
		[Vector2(7.5, -19.0), Vector3(7.2, 5.6, 5.6)],
		[Vector2(15.5, -13.5), Vector3(6.4, 4.4, 5.0)],
		[Vector2(-27.0, 2.0), Vector3(5.8, 3.8, 4.8)],
		[Vector2(-14.0, -29.0), Vector3(8.0, 7.4, 6.4)],
		[Vector2(2.0, -30.5), Vector3(7.8, 7.0, 6.0)],
		[Vector2(14.5, -26.0), Vector3(6.8, 5.4, 5.4)],
	]
	for ci in cliff_specs.size():
		var coff: Vector2 = cliff_specs[ci][0]
		var cr: Vector3 = cliff_specs[ci][1]
		var cx := c2.x + coff.x
		var cz := c2.y + coff.y
		CavePropFX.spawn_fractured_boulder(root, Vector3(cx, _sample_h(terrain, cx, cz) - cr.y * 0.08, cz), cr, sand_rock_mat, 30 + ci, true)

	# SINGLE Linear Collapsed Stone Aqueduct Axis emerging from NW cliff across the wadi
	# (aligned along aq_dir so it reads as one structural ruin with 1.4-2.0m slime squeeze gaps)
	var aq_origin := c2 + Vector2(-11.5, -8.0)
	var aq_dir := Vector2(0.86, 0.51).normalized()
	var aq_yaw := atan2(aq_dir.x, aq_dir.y) + PI * 0.5
	var aq_p0 := aq_origin
	var aq_p1 := aq_origin + aq_dir * 6.4
	var aq_p2 := aq_origin + aq_dir * 12.6
	var aq_p3 := aq_origin + aq_dir * 18.8
	_spawn_gltf(root, "res://assets/dungeon/wall_arched.gltf.glb", Vector3(aq_p0.x, _sample_h(terrain, aq_p0.x, aq_p0.y) - 0.14, aq_p0.y), aq_yaw, Vector3(1.42, 1.40, 1.42), 0.0, 0.0, Vector3.ZERO, sand_rock_mat, Vector3(4.2, 3.8, 1.0))
	_spawn_gltf(root, "res://assets/dungeon/pillar_decorated.gltf.glb", Vector3(aq_p1.x, _sample_h(terrain, aq_p1.x, aq_p1.y) - 0.12, aq_p1.y), aq_yaw + 0.15, Vector3.ONE * 1.48, 0.8, 4.2, Vector3(0.05, aq_yaw + 0.15, -0.04), sand_rock_mat)
	_spawn_gltf(root, "res://assets/dungeon/rubble_large.gltf.glb", Vector3(aq_p2.x, _sample_h(terrain, aq_p2.x, aq_p2.y) - 0.10, aq_p2.y), aq_yaw - 0.25, Vector3.ONE * 1.40, 0.9, 1.3, Vector3.ZERO, sand_rock_mat)
	_spawn_gltf(root, "res://assets/dungeon/wall_broken.gltf.glb", Vector3(aq_p3.x, _sample_h(terrain, aq_p3.x, aq_p3.y) - 0.14, aq_p3.y), aq_yaw + 0.05, Vector3(1.42, 1.36, 1.42), 0.0, 0.0, Vector3.ZERO, sand_rock_mat, Vector3(4.0, 3.2, 1.0))

	# Sandstone seepage rock clusters along the wadi banks & canyon-mouth outcrops
	var bank_clusters := [
		[Vector2(-10.5, 4.8), 1.35, 0.3], [Vector2(-3.2, -3.2), 1.15, 1.5], [Vector2(2.2, 1.6), 1.10, 2.2],
		[Vector2(9.8, -8.5), 1.45, 0.8], [Vector2(12.2, -2.0), 1.20, 2.7], [Vector2(-14.0, 9.5), 1.60, 1.1],
		[Vector2(26.0, 14.0), 2.10, 0.5], [Vector2(-24.0, 20.0), 1.90, 2.4], [Vector2(34.0, -18.0), 2.20, 1.8],
	]
	for bi in bank_clusters.size():
		_spawn_rock_cluster_with_scree(root, terrain, c2 + (bank_clusters[bi][0] as Vector2), float(bank_clusters[bi][1]), float(bank_clusters[bi][2]), 300 + bi, sand_rock_mat)

	# Shaded Cliff-Bank Oasis Trees & Damp Flora (kept strictly on dry outer banks, zero trees in water!)
	var oasis_trees := [
		[Vector2(-14.5, -2.5), 1.25, 0], [Vector2(-10.5, 9.5), 1.38, 1], [Vector2(-2.0, -12.5), 1.18, 0],
		[Vector2(8.5, -12.8), 1.32, 1], [Vector2(15.5, -6.5), 1.20, 0], [Vector2(-17.5, 7.0), 1.40, 1],
		[Vector2(3.5, 6.8), 1.10, 0],
	]
	for ot in oasis_trees:
		var tx := c2.x + (ot[0] as Vector2).x
		var tz := c2.y + (ot[0] as Vector2).y
		var tsc := float(ot[1])
		var tp := "res://assets/nature/CommonTree_1.gltf" if int(ot[2]) == 0 else "res://assets/nature/CommonTree_2.gltf"
		_spawn_gltf(root, tp, Vector3(tx, _sample_h(terrain, tx, tz) - 0.24, tz), tsc * 1.9, Vector3.ONE * tsc, 0.55 * tsc, 3.6 * tsc)

	var damp_flora := [
		[Vector2(-9.6, 1.2), "res://assets/nature/Fern_1.gltf", 1.30],
		[Vector2(-8.2, 5.4), "res://assets/nature/Grass_Common_Tall.gltf", 1.25],
		[Vector2(-6.4, -4.6), "res://assets/nature/Fern_1.gltf", 1.20],
		[Vector2(-1.8, -6.4), "res://assets/nature/Clover_1.gltf", 1.15],
		[Vector2(1.6, -7.8), "res://assets/nature/Fern_1.gltf", 1.35],
		[Vector2(6.8, -8.2), "res://assets/nature/Grass_Common_Tall.gltf", 1.28],
		[Vector2(9.4, -2.2), "res://assets/nature/Flower_3_Group.gltf", 1.15],
		[Vector2(2.4, 3.2), "res://assets/nature/Clover_1.gltf", 1.20],
		[Vector2(-2.6, 5.8), "res://assets/nature/Grass_Common_Tall.gltf", 1.22],
		[Vector2(-12.8, 3.2), "res://assets/nature/Bush_Common.gltf", 1.12],
		[Vector2(10.8, -9.8), "res://assets/nature/Bush_Common.gltf", 1.15],
		[Vector2(-5.4, 9.2), "res://assets/nature/Flower_3_Group.gltf", 1.18],
	]
	for df in damp_flora:
		var fx := c2.x + (df[0] as Vector2).x
		var fz := c2.y + (df[0] as Vector2).y
		var fn := _spawn_gltf(root, String(df[1]), Vector3(fx, _sample_h(terrain, fx, fz) - 0.06, fz), fx * 0.4, Vector3.ONE * float(df[2]))
		_harmonize_prop_mats(fn, Color(0.76, 0.78, 0.66), 0.90, 0.06)

	# Canyon-Mouth Caravan Staging Post at the SE trail entrance (cleanly separated along road!)
	var camp_xz := c2 + Vector2(14.5, 12.5)
	var camp_frame := WorldLandmarks.get_closest_road_frame(camp_xz)
	var road_tang: Vector2 = camp_frame["tangent"]
	var road_perp := Vector2(-road_tang.y, road_tang.x)
	var wag_yaw := atan2(road_tang.x, road_tang.y)
	for fi_c in range(4):
		var fp := camp_xz + road_tang * (float(fi_c - 1) * 2.3) + road_perp * (0.4 * sin(float(fi_c)))
		_add_flagstone(root, terrain, fp.x, fp.y, wag_yaw + float(fi_c) * 0.4, 1.30, sand_rock_mat)
	var wag_xz := camp_xz + road_perp * 2.4
	var wagon := _spawn_gltf(root, "res://assets/village/Prop_Wagon.gltf", Vector3(wag_xz.x, _sample_h(terrain, wag_xz.x, wag_xz.y) - 0.06, wag_xz.y), wag_yaw, Vector3.ONE * 1.48, 0.0, 0.0, Vector3.ZERO, null, Vector3(3.5, 2.5, 2.6))
	_harmonize_prop_mats(wagon, Color(0.78, 0.72, 0.64), 0.88, 0.10)
	var cr_xz := camp_xz - road_tang * 4.8 + road_perp * 3.0
	var cr_stack := _spawn_gltf(root, "res://assets/dungeon/crates_stacked.gltf.glb", Vector3(cr_xz.x, _sample_h(terrain, cr_xz.x, cr_xz.y) - 0.04, cr_xz.y), wag_yaw - 0.4, Vector3.ONE * 1.42, 0.85, 1.6)
	_harmonize_prop_mats(cr_stack, Color(0.78, 0.72, 0.64), 0.88, 0.10)
	var bar_xz := camp_xz - road_tang * 2.8 + road_perp * 5.2
	var bar_dec := _spawn_gltf(root, "res://assets/dungeon/barrel_large_decorated.gltf.glb", Vector3(bar_xz.x, _sample_h(terrain, bar_xz.x, bar_xz.y) - 0.04, bar_xz.y), wag_yaw + 0.6, Vector3.ONE * 1.35, 0.8, 1.3)
	_harmonize_prop_mats(bar_dec, Color(0.78, 0.72, 0.64), 0.88, 0.10)
	var fire_xz := camp_xz + road_tang * 4.2 - road_perp * 0.8
	var log_xz := fire_xz - road_perp * 2.0
	var log_bark := CavePropFX.make_bark_mat(Color(0.84, 0.78, 0.70))
	CavePropFX.spawn_bark_fallen_log(root, Vector3(log_xz.x, _sample_h(terrain, log_xz.x, log_xz.y) + 0.22, log_xz.y), wag_yaw, 0.04, 2.8, 0.30, 42, log_bark, true)
	_add_real_campfire(root, terrain, fire_xz, 4211, sand_rock_mat)


# ==============================================================================
# 3. COAST — SHIPWRECK COVE: LEEWARD HEADLAND, WRECKAGE TRAIL & SHELTERED CAMP
# ==============================================================================

func _build_shipwreck_cove(terrain: Node) -> void:
	var root := Node3D.new()
	root.name = "ShipwreckCove"
	add_child(root)

	var theta := atan2(2260.0, 1060.0)
	var r_shore := 2480.0
	if terrain != null and terrain.has_method("_find_shoreline_radius"):
		r_shore = float(terrain.call("_find_shoreline_radius", theta)) - 6.0
	var cove_xz := Vector2(cos(theta), sin(theta)) * r_shore
	WorldLandmarks.shipwreck_cove_xz = cove_xz

	var tang := Vector2(-sin(theta), cos(theta)) # Along-beach (+ = east/SE surf flank, - = NW headland)
	var outw := Vector2(cos(theta), sin(theta))  # Seaward (+ = surf, - = inland bluff)

	var coast_rock_mat := CavePropFX.make_rock_shader_mat({
		"warm_tint": Color(0.54, 0.54, 0.52),
		"cool_tint": Color(0.30, 0.34, 0.40),
		"moss_tint": Color(0.20, 0.42, 0.22),
		"meadow_blend": 0.0,
	})

	# Asymmetric NW Basalt Sea-Stack Headland (only on NW flank, opening cleanly SE along the beach)
	var prom_specs := [
		[-19.5, -13.5, Vector3(5.4, 5.2, 4.4)],
		[-14.0, -9.0, Vector3(4.6, 4.2, 3.8)],
		[-16.5, -2.5, Vector3(3.8, 3.4, 3.2)],
		[-12.0, 3.0, Vector3(3.2, 2.4, 2.8)],
		[-25.0, -10.5, Vector3(4.8, 4.4, 4.0)],
		[-27.5, -3.5, Vector3(3.8, 3.0, 3.2)],
		[-8.5, -14.5, Vector3(4.2, 3.6, 3.4)],
	]
	for pi in prom_specs.size():
		var pxz := cove_xz + tang * float(prom_specs[pi][0]) + outw * float(prom_specs[pi][1])
		var cr: Vector3 = prom_specs[pi][2]
		CavePropFX.spawn_fractured_boulder(root, Vector3(pxz.x, _sample_h(terrain, pxz.x, pxz.y) + cr.y * 0.24, pxz.y), cr, coast_rock_mat, 160 + pi, true)

	# 2 Interconnected Wave-Cut Basalt Tide Pools seated cleanly inside level 0.08m shoreline pockets
	var tide_a := cove_xz - tang * 11.2 + outw * 2.4
	var tide_b := cove_xz - tang * 6.8 + outw * 3.8
	var ty_a := clampf(_sample_h(terrain, tide_a.x, tide_a.y) + 0.18, 0.24, 0.36)
	var ty_b := clampf(_sample_h(terrain, tide_b.x, tide_b.y) + 0.18, 0.24, 0.36)
	_add_elongated_water_body(
		root, "TidePool_0", Vector3(tide_a.x, ty_a, tide_a.y),
		3.6, 2.3, theta + 0.35, 2.3,
		Color(0.14, 0.68, 0.78), Color(0.03, 0.24, 0.36), Color(0.86, 0.96, 1.0), 0.26
	)
	_add_elongated_water_body(
		root, "TidePool_1", Vector3(tide_b.x, ty_b, tide_b.y),
		2.8, 1.9, theta - 0.45, 4.1,
		Color(0.14, 0.68, 0.78), Color(0.03, 0.24, 0.36), Color(0.86, 0.96, 1.0), 0.26
	)
	var shelf_clusters := [
		[-15.2, 1.0, 1.25, 0.4], [-10.0, 6.0, 1.10, 1.6], [-4.4, 0.6, 0.95, 2.5],
		[-2.4, 6.4, 1.05, 0.9], [-16.5, 5.8, 1.35, 2.1],
	]
	for si in shelf_clusters.size():
		var sc: Array = shelf_clusters[si]
		var sxz := cove_xz + tang * float(sc[0]) + outw * float(sc[1])
		_spawn_rock_cluster_with_scree(root, terrain, sxz, float(sc[2]), float(sc[3]), 500 + si, coast_rock_mat)

	# Outer Reef Stones + Heeled Wrecked Rowboat cleanly grounded on wet sand + Tide-Wrack Debris Line
	var reef_xz := cove_xz + tang * 6.2 + outw * 3.6
	_spawn_rock_cluster_with_scree(root, terrain, reef_xz, 1.45, 0.8, 520, coast_rock_mat)

	var hull_xz := cove_xz + tang * 2.2 + outw * 0.9
	var hull_y := maxf(_sample_h(terrain, hull_xz.x, hull_xz.y), 0.35)
	var yaw := theta + 0.85
	var ship_wood := CavePropFX.make_bark_mat(Color(0.58, 0.48, 0.38), Vector2(2.0, 2.0))
	var main_boat := _spawn_gltf(root, "res://assets/fishing/boat-row-large.glb", Vector3(hull_xz.x, hull_y + 0.52, hull_xz.y), yaw, Vector3.ONE * 1.90, 0.0, 0.0, Vector3(0.03, yaw, -0.14), null, Vector3(4.8, 1.4, 2.2))
	_harmonize_prop_mats(main_boat, Color(0.72, 0.66, 0.58), 0.90, 0.06)

	# Broken jetty planks & weathered skiff along diagonal wrack path toward NW shelter
	var dock_xz := cove_xz - tang * 1.8 - outw * 2.0
	var dock_n := _spawn_gltf(root, "res://assets/fishing/structure-platform-dock.glb", Vector3(dock_xz.x, maxf(_sample_h(terrain, dock_xz.x, dock_xz.y), 0.24) - 0.24, dock_xz.y), theta + 0.22, Vector3(1.25, 1.05, 1.25), 0.0, 0.0, Vector3(0.06, theta + 0.22, -0.05), null, Vector3(6.2, 0.8, 2.8))
	_harmonize_prop_mats(dock_n, Color(0.68, 0.62, 0.56), 0.92, 0.06)

	var skiff_xz := cove_xz + tang * 8.4 - outw * 2.4
	var skiff := _spawn_gltf(root, "res://assets/fishing/boat-row-small.glb", Vector3(skiff_xz.x, _sample_h(terrain, skiff_xz.x, skiff_xz.y) + 0.18, skiff_xz.y), yaw + 1.1, Vector3.ONE * 1.45, 0.0, 0.0, Vector3(0.10, yaw + 1.1, -0.22), null, Vector3(3.0, 1.0, 1.5))
	_harmonize_prop_mats(skiff, Color(0.72, 0.66, 0.58), 0.90, 0.06)
	var pad_xz := cove_xz + tang * 4.8 - outw * 2.4
	_spawn_gltf(root, "res://assets/fishing/tool-paddle.glb", Vector3(pad_xz.x, _sample_h(terrain, pad_xz.x, pad_xz.y) + 0.14, pad_xz.y), yaw - 0.5, Vector3.ONE * 1.5, 0.0, 0.0, Vector3(1.42, yaw - 0.5, 0.15), ship_wood)

	# Washed-up cargo clustered along tide-wrack diagonal
	var cargo_specs := [
		["res://assets/fishing/crate.glb", tang * 0.8 - outw * 4.6, 0.4, 1.25, 0.75, 1.1],
		["res://assets/fishing/crate-bottles.glb", tang * 2.1 - outw * 5.2, -0.6, 1.22, 0.70, 1.0],
		["res://assets/fishing/barrel.glb", -tang * 4.5 - outw * 6.8, 1.1, 1.25, 0.65, 1.1],
		["res://assets/fishing/chest.glb", -tang * 6.4 - outw * 8.2, 0.75, 1.20, 0.70, 0.9],
	]
	for cs in cargo_specs:
		var rel: Vector2 = cs[1]
		var cx := cove_xz.x + rel.x
		var cz := cove_xz.y + rel.y
		var cn := _spawn_gltf(root, String(cs[0]), Vector3(cx, _sample_h(terrain, cx, cz) - 0.04, cz), float(cs[2]), Vector3.ONE * float(cs[3]), float(cs[4]), float(cs[5]))
		_harmonize_prop_mats(cn, Color(0.66, 0.60, 0.54), 0.92, 0.06)

	# Leeward Castaway Camp tucked in the shelter of the NW headland base
	var camp_xz := cove_xz - tang * 10.2 - outw * 8.4
	var drift_bark := CavePropFX.make_bark_mat(Color(0.62, 0.58, 0.52))
	var seat_xz := camp_xz - outw * 1.9 + tang * 1.2
	CavePropFX.spawn_bark_fallen_log(root, Vector3(seat_xz.x, _sample_h(terrain, seat_xz.x, seat_xz.y) + 0.18, seat_xz.y), theta + 0.45, 0.05, 3.2, 0.30, 53, drift_bark, true)
	var windbreak_xz := camp_xz - tang * 2.8 - outw * 1.6
	CavePropFX.spawn_bark_fallen_log(root, Vector3(windbreak_xz.x, _sample_h(terrain, windbreak_xz.x, windbreak_xz.y) + 0.22, windbreak_xz.y), theta - 0.75, 0.08, 3.8, 0.34, 54, drift_bark, true)
	_add_real_campfire(root, terrain, camp_xz, 4303, coast_rock_mat)

	# Upper-beach dune grass & pebble taper extending organically along +/- 45m coastline
	var rng := RandomNumberGenerator.new()
	rng.seed = 4309
	for gi in 28:
		var t_pos := lerpf(-42.0, 46.0, float(gi) / 27.0) + rng.randf_range(-2.2, 2.2)
		var o_pos := rng.randf_range(-17.0, -7.2)
		var gx := cove_xz.x + tang.x * t_pos + outw.x * o_pos
		var gz := cove_xz.y + tang.y * t_pos + outw.y * o_pos
		var g_asset := "res://assets/nature/Grass_Wispy_Tall.gltf" if gi % 3 != 0 else "res://assets/nature/Pebble_Round_1.gltf"
		_spawn_gltf(root, g_asset, Vector3(gx, _sample_h(terrain, gx, gz) - 0.06, gz), rng.randf() * TAU, Vector3.ONE * rng.randf_range(0.95, 1.45))


# ==============================================================================
# 4. ROADSIDE LIFE — 6 TANGENT-ALIGNED TRAIL TURNOUT LAYBYS
# ==============================================================================

func _build_roadside_pois(terrain: Node) -> void:
	var root := Node3D.new()
	root.name = "RoadsidePOIs"
	add_child(root)

	WorldLandmarks.roadside_poi_spots.clear()
	var web_c := WorldLandmarks.SPIDER_FOREST_CENTER
	if terrain != null and terrain.has_method("get_webwood_center"):
		web_c = terrain.call("get_webwood_center") as Vector2

	var candidates := WorldLandmarks.get_roadside_turnout_candidates()
	var shrine_rock_mat := CavePropFX.make_rock_shader_mat({
		"warm_tint": Color(0.62, 0.62, 0.58),
		"cool_tint": Color(0.38, 0.42, 0.48),
		"moss_tint": Color(0.22, 0.50, 0.20),
	})
	var bark_mat := CavePropFX.make_bark_mat(Color(0.84, 0.78, 0.70))

	for idx in candidates.size():
		var frame := WorldLandmarks.get_closest_road_frame(candidates[idx], web_c)
		var r_pt: Vector2 = frame["point"]
		var tang: Vector2 = frame["tangent"]
		var nrm: Vector2 = frame["normal"]
		var road_yaw := atan2(tang.x, tang.y)

		var layby_c := r_pt + nrm * 5.6
		WorldLandmarks.roadside_poi_spots.append(layby_c)
		var poi := Node3D.new()
		poi.name = "RoadsidePOI_%d" % idx
		root.add_child(poi)

		var archetype := idx % 3
		if archetype == 0:
			# Wayfarer Dirt-Pullout Camp: backing boulder + shade tree -> parallel sitting log -> campfire -> crates
			var tree_p := r_pt + nrm * 8.4 + tang * 1.6
			_spawn_gltf(poi, "res://assets/nature/CommonTree_2.gltf", Vector3(tree_p.x, _sample_h(terrain, tree_p.x, tree_p.y) - 0.24, tree_p.y), road_yaw + 0.5, Vector3.ONE * 1.24, 0.6, 3.6)
			_spawn_rock_cluster_with_scree(poi, terrain, r_pt + nrm * 7.6 - tang * 1.8, 1.15, road_yaw + 1.1, 600 + idx, shrine_rock_mat)
			var log_p := r_pt + nrm * 5.8
			CavePropFX.spawn_bark_fallen_log(poi, Vector3(log_p.x, _sample_h(terrain, log_p.x, log_p.y) + 0.22, log_p.y), road_yaw, 0.04, 2.9, 0.30, 60 + idx, bark_mat, true)
			var fire_p := r_pt + nrm * 4.0 - tang * 0.4
			_add_real_campfire(poi, terrain, fire_p, 4400 + idx, shrine_rock_mat)
			var pack_p := r_pt + nrm * 6.2 + tang * 2.5
			var cr_n := _spawn_gltf(poi, "res://assets/dungeon/crates_stacked.gltf.glb", Vector3(pack_p.x, _sample_h(terrain, pack_p.x, pack_p.y) - 0.04, pack_p.y), road_yaw - 0.3, Vector3.ONE * 1.38, 0.85, 1.5)
			_harmonize_prop_mats(cr_n, Color(0.76, 0.70, 0.62), 0.88, 0.10)
			for fsi: float in [-1.4, 0.2, 1.9]:
				var fp: Vector2 = r_pt + nrm * 4.4 + tang * fsi
				_add_flagstone(poi, terrain, fp.x, fp.y, road_yaw + fsi * 0.3, 1.05, shrine_rock_mat)
			for gf: Vector2 in [nrm * 7.8 + tang * 3.4, nrm * 6.8 - tang * 3.2, nrm * 8.8 - tang * 0.5]:
				var gp: Vector2 = r_pt + gf
				var fn := _spawn_gltf(poi, "res://assets/nature/Fern_1.gltf", Vector3(gp.x, _sample_h(terrain, gp.x, gp.y) - 0.05, gp.y), gp.x, Vector3.ONE * 1.15)
				_harmonize_prop_mats(fn, Color(0.76, 0.78, 0.66), 0.90, 0.06)

		elif archetype == 1:
			# Trader Turnout Layby: wagon parked PARALLEL to road tangent + unloaded cargo clearly separated
			var wag_p := r_pt + nrm * 5.0
			var wag_n := _spawn_gltf(poi, "res://assets/village/Prop_Wagon.gltf", Vector3(wag_p.x, _sample_h(terrain, wag_p.x, wag_p.y) + 0.02, wag_p.y), road_yaw, Vector3.ONE * 1.48, 0.0, 0.0, Vector3.ZERO, null, Vector3(3.5, 2.5, 2.6))
			_harmonize_prop_mats(wag_n, Color(0.76, 0.70, 0.62), 0.88, 0.10)
			var fn_p := r_pt + nrm * 4.2 + tang * 4.6
			var fn_n := _spawn_gltf(poi, "res://assets/village/Prop_WoodenFence_Single.gltf", Vector3(fn_p.x, _sample_h(terrain, fn_p.x, fn_p.y) - 0.04, fn_p.y), road_yaw + PI * 0.5, Vector3.ONE * 1.38, 0.0, 0.0, Vector3.ZERO, null, Vector3(2.4, 1.2, 0.4))
			_harmonize_prop_mats(fn_n, Color(0.76, 0.70, 0.62), 0.88, 0.10)
			var cr_p := r_pt + nrm * 7.2 - tang * 5.6
			var c_n := _spawn_gltf(poi, "res://assets/dungeon/crates_stacked.gltf.glb", Vector3(cr_p.x, _sample_h(terrain, cr_p.x, cr_p.y) - 0.04, cr_p.y), road_yaw - 0.4, Vector3.ONE * 1.35, 0.85, 1.5)
			_harmonize_prop_mats(c_n, Color(0.76, 0.70, 0.62), 0.88, 0.10)
			var bar_p := r_pt + nrm * 8.2 - tang * 3.2
			var b_n := _spawn_gltf(poi, "res://assets/dungeon/barrel_large_decorated.gltf.glb", Vector3(bar_p.x, _sample_h(terrain, bar_p.x, bar_p.y) - 0.04, bar_p.y), road_yaw + 0.7, Vector3.ONE * 1.32, 0.75, 1.3)
			_harmonize_prop_mats(b_n, Color(0.76, 0.70, 0.62), 0.88, 0.10)
			var trc_p := r_pt + nrm * 3.6 + tang * 2.6
			var trc_y := _sample_h(terrain, trc_p.x, trc_p.y)
			_add_flagstone(poi, terrain, trc_p.x, trc_p.y, road_yaw, 0.95, shrine_rock_mat)
			_add_torch_sconce(poi, Vector3(trc_p.x, trc_y + 0.02, trc_p.y), road_yaw)
			var tree_p := r_pt + nrm * 8.8 - tang * 2.2
			_spawn_gltf(poi, "res://assets/nature/CommonTree_1.gltf", Vector3(tree_p.x, _sample_h(terrain, tree_p.x, tree_p.y) - 0.24, tree_p.y), road_yaw + 1.2, Vector3.ONE * 1.24, 0.6, 3.6)
			_spawn_rock_cluster_with_scree(poi, terrain, r_pt + nrm * 9.0 - tang * 0.2, 0.75, road_yaw + 0.5, 620 + idx, shrine_rock_mat)

		else:
			# Wayside Milestone Shrine: mossy stone pillar facing road bend + backing boulder & step flagstones
			var pil_p := r_pt + nrm * 5.2
			var pil_y := _sample_h(terrain, pil_p.x, pil_p.y)
			_spawn_gltf(poi, "res://assets/dungeon/pillar_decorated.gltf.glb", Vector3(pil_p.x, pil_y - 0.08, pil_p.y), road_yaw, Vector3.ONE * 1.35, 0.75, 4.0, Vector3(0.06, road_yaw, -0.05), shrine_rock_mat)
			_spawn_rock_cluster_with_scree(poi, terrain, r_pt + nrm * 6.8 + tang * 1.6, 1.15, road_yaw + 0.8, 640 + idx, shrine_rock_mat)
			var rb_p := r_pt + nrm * 5.6 - tang * 1.7
			_spawn_gltf(poi, "res://assets/dungeon/rubble_half.gltf.glb", Vector3(rb_p.x, _sample_h(terrain, rb_p.x, rb_p.y) - 0.05, rb_p.y), road_yaw + 1.1, Vector3.ONE * 1.25, 0.7, 0.9, Vector3.ZERO, shrine_rock_mat)
			_spawn_gltf(poi, "res://assets/village/Prop_Vine1.gltf", Vector3(pil_p.x - tang.x * 0.5, pil_y + 0.1, pil_p.y - tang.y * 0.5), road_yaw, Vector3.ONE * 1.3)
			var cd_p := r_pt + nrm * 4.4 + tang * 1.0
			var cd_y := _sample_h(terrain, cd_p.x, cd_p.y)
			_spawn_gltf(poi, "res://assets/dungeon/candle_triple.gltf.glb", Vector3(cd_p.x, cd_y + 0.02, cd_p.y), road_yaw + 0.4, Vector3.ONE * 1.55)
			_add_point_light(poi, Vector3(cd_p.x, cd_y + 0.85, cd_p.y), Color(1.0, 0.82, 0.48), 1.25, 13.0)
			for fsi: float in [-1.2, 0.0, 1.2]:
				var fp: Vector2 = r_pt + nrm * 3.6 + tang * fsi
				_add_flagstone(poi, terrain, fp.x, fp.y, road_yaw + fsi * 0.4, 0.95, shrine_rock_mat)
			for gf: Vector2 in [nrm * 6.6 - tang * 2.4, nrm * 7.2 + tang * 0.2]:
				var gp: Vector2 = r_pt + gf
				var fn := _spawn_gltf(poi, "res://assets/nature/Fern_1.gltf", Vector3(gp.x, _sample_h(terrain, gp.x, gp.y) - 0.05, gp.y), gp.y, Vector3.ONE * 1.18)
				_harmonize_prop_mats(fn, Color(0.76, 0.78, 0.66), 0.90, 0.06)
