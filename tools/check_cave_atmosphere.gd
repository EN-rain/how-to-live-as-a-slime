extends SceneTree
## Godot 4.6.2 .NET: check cave, biome and extra-cave factors along a moving camera path.

const EXPECTED := "ce3015aa4c7c15031730a45d7219344129b89cf52959c5ddc2ae305587e1181d"
const ATMOSPHERE := preload("res://scripts/CaveAtmosphere.cs")

func _initialize() -> void:
    call_deferred("run")

func run() -> void:
    var layout = load("res://tools/CaveLayout.cs")
    var cam := Camera3D.new()
    root.add_child(cam)
    cam.current = true
    var atm = ATMOSPHERE.new()
    root.add_child(atm)
    var points := PackedVector3Array()
    for x in [-175.0, 0.0, 2.0, 12.0]:
        for y in [0.0, 24.0, 47.5, 55.99, 56.0, 56.01, 110.0]:
            for z in [-15.0, 0.0, 0.1, 22.0, 56.0, 88.0]:
                points.append(layout.call("to_world", Vector3(x, y, z)))
    var values := PackedFloat32Array()
    var seen_cave := false
    for p in points:
        cam.position = p
        atm._evaluate_and_apply(1.0)
        for field in ["_last_target_cave", "_last_target_grotto", "_last_target_alpine", "_last_target_webwood", "_last_target_ruins", "_last_target_wolf", "_extra_cave_factor"]:
            values.append(atm.get(field))
        seen_cave = seen_cave or atm.get("_last_target_cave") > 0.1
    var ctx := HashingContext.new()
    ctx.start(HashingContext.HASH_SHA256)
    ctx.update(values.to_byte_array())
    var signature := ctx.finish().hex_encode()
    print("CAVE_QA samples=", points.size(), " interior_covered=", seen_cave, " hash=", signature)
    quit(0 if seen_cave and signature == EXPECTED else 1)
