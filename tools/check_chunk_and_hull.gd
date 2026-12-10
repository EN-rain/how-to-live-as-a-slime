extends SceneTree
## Regression + microbenchmark; Godot 4.6.2 .NET. No saved-game input.
## godot --headless --path . --script res://tools/check_chunk_and_hull.gd
## Reference digests captured on Windows x64 before changing either implementation.
const CHUNKS_HASH := "0b0d5f206ea1cc511b53c8e441baad2ce404bcd7cd1b453f65f953fa75cbbfef"
const HULL_HASH := "6576834d615697da60c419659e9444e9c5587c046bc8f7969ca6d9df79e93c7d"
const MOBILE_BUFFER_HASH := "8f123b13d66c2776fce013f3cfa0aef4953ec223b586cbe70c35b4b86f12778b"
const INSTANCES := 8192
const RUNS := 5
const SHAPE := preload("res://scripts/SlimeShapeModel.cs")
const TERRAIN := preload("res://terrain/TerrainScene.cs")
const TUNING := preload("res://resources/slime_tuning.tres")

func _initialize() -> void:
    call_deferred("run")

func digest(value: Variant) -> String:
    var ctx := HashingContext.new()
    ctx.start(HashingContext.HASH_SHA256)
    ctx.update(var_to_bytes(value))
    return ctx.finish().hex_encode()

func run() -> void:
    var xs := []
    var colors := []
    for i in INSTANCES:
        var p := Vector3(((i * 11) % 409) - 204, ((i * 19) % 31) * 0.25, ((i * 7) % 337) - 168)
        var b := Basis(Vector3.UP, float(i % 25) * 0.2).scaled(Vector3(0.75, 1.5, 2.0))
        xs.append(Transform3D(b, p))
        colors.append(Color((i % 4) * 0.25, 1, 0.5, 1))
    var terrain = TERRAIN.new()
    var mesh := BoxMesh.new()
    var material := StandardMaterial3D.new()
    var timings := []
    var output := []
    var buffers := []
    var real_renderer := DisplayServer.get_name() != "headless"
    for run_idx in RUNS + 1:
        var holder := Node3D.new()
        var start := Time.get_ticks_usec()
        terrain._build_chunked_multimeshes(holder, mesh, xs, 102.0, 7.0, GeometryInstance3D.SHADOW_CASTING_SETTING_ON, material, 48.0, 2.0, "QA_", 12.0, 3.0, colors)
        if run_idx > 0: timings.append(Time.get_ticks_usec() - start)
        if run_idx == 0:
            for chunk: MultiMeshInstance3D in holder.get_children():
                var mm := chunk.multimesh
                output.append([str(chunk.name), chunk.position, chunk.custom_aabb, chunk.get_meta("half_diag"), chunk.visibility_range_begin, chunk.visibility_range_begin_margin, chunk.visibility_range_end, chunk.visibility_range_end_margin, chunk.cast_shadow, chunk.material_override == material, mm.mesh == mesh, mm.use_custom_data, mm.instance_count])
                if real_renderer:
                    for i in mm.instance_count:
                        buffers.append([mm.get_instance_transform(i), mm.get_instance_custom_data(i)])
        holder.free()
    timings.sort()
    var model = SHAPE.new()
    model.configure(TUNING)
    var reference := []
    for scale_value in [0.125, 0.5, 1.0, 1.3, 2.2]:
        reference.append(model.baked_points(scale_value, 0.25, 0.8, 0.7, Vector3.RIGHT))
        for variant in [0, 1, 2]:
            reference.append(model.cached_shape(scale_value, 0.25, 0.8, 0.7, Vector3.RIGHT, variant).points)
    for i in 65: reference.append(model.rest_radius_at(i / 17.0))
    var profile_times := []
    for run_idx in RUNS + 1:
        var start := Time.get_ticks_usec()
        for i in 32: model.configure(TUNING)
        if run_idx > 0: profile_times.append(Time.get_ticks_usec() - start)
    profile_times.sort()
    var chunks := digest(output)
    var hull := digest(reference)
    print("CHUNK_QA instances=", INSTANCES, " chunks=", output.size(), " median_us=", timings[RUNS >> 1], " hash=", chunks)
    print("SHAPE_QA profiles=32 median_us=", profile_times[RUNS >> 1], " hash=", hull)
    var ok := chunks == CHUNKS_HASH and hull == HULL_HASH
    if real_renderer:
        var buffer_hash := digest(buffers)
        print("BUFFER_QA count=", buffers.size(), " hash=", buffer_hash)
        ok = ok and buffers.size() == INSTANCES
        # Compatibility can use a different precision for custom data.
        if RenderingServer.get_current_rendering_method() == "mobile":
            ok = ok and buffer_hash == MOBILE_BUFFER_HASH
    var probe := Node3D.new()
    var unrelated := Node3D.new()
    unrelated.name = "Keep"
    probe.add_child(unrelated)
    terrain._build_chunked_multimeshes(probe, mesh, [Transform3D.IDENTITY], 0.0, 0.0, GeometryInstance3D.SHADOW_CASTING_SETTING_OFF, null, 48.0, 2.0, "Chunk_", 0.0, 0.0, [])
    var plain := probe.get_node_or_null("Chunk_0_0") as MultiMeshInstance3D
    ok = ok and plain != null and not plain.multimesh.use_custom_data and plain.multimesh.instance_count == 1
    terrain._build_chunked_multimeshes(probe, mesh, [], 0.0, 0.0, GeometryInstance3D.SHADOW_CASTING_SETTING_OFF, null, 48.0, 2.0, "Chunk_", 0.0, 0.0, [])
    ok = ok and probe.get_child_count() == 1 and probe.get_child(0) == unrelated
    probe.free()
    terrain.free()
    print("Chunk and hull parity: ", ok)
    quit(0 if ok else 1)
