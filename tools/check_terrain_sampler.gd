extends SceneTree
## Windows x64/Godot 4.6.2 reference outputs captured before the query optimization.
## Run: godot --headless --path . --script res://tools/check_terrain_sampler.gd
const HEIGHT_HASH := "B3F3FF6143E49CB7DC8E0E864D9DE945C7ED5074C32ACF94503B2C2462385E5A"
const FALLBACK_HASH := "7DB175794F2CA88165D64239F6BE5927DF291ACC776ECB30D345A53A1A7B98FA"

func _initialize() -> void:
    call_deferred("run")

func run() -> void:
    var terrain = load("res://terrain/TerrainScene.cs").new()
    var checker = load("res://tools/CheckTerrainSampler.cs")
    var result: Dictionary = checker.call("run_checks", terrain)
    print("SAMPLEQA ", JSON.stringify(result))
    var ok: bool = result["signature"] == HEIGHT_HASH and result["fallbacks"] == FALLBACK_HASH
    print("Terrain sampling parity: ", ok)
    terrain.free()
    quit(0 if ok else 1)
