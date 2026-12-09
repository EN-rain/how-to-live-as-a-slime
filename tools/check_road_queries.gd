extends SceneTree
## Regression and headless microbenchmark for the authored roads.
## Godot .NET 4.6.2: godot --headless --path . --script res://tools/check_road_queries.gd
## Add -- --mask to verify all 512 x 512 foliage-exclusion samples as well.
## Digests were recorded before the managed-geometry optimization on Windows x64.
const QUERY_HASH := "eedc232647776ef785364f3974f26d8e0821fc5ec011966450327810bf69bdb6"
const MASK_HASH := "a0f88e8069e7110ce30578bd53d31bc4814099fee9a1c2aa7fd487cc92a3fbe6"
const CENTERS := [Vector2.ZERO, Vector2(-410,480), Vector2(-90.125,140.25), Vector2(-396,468)]

func _initialize():
    call_deferred("run")

func digest(bytes: PackedByteArray) -> String:
    var ctx := HashingContext.new()
    ctx.start(HashingContext.HASH_SHA256)
    ctx.update(bytes)
    return ctx.finish().hex_encode()

func run():
    var roads = load("res://scripts/WorldLandmarks.cs")
    var points := PackedVector2Array()
    for i in 4096:
        points.append(Vector2(-939.5 + ((i*69073)%13831)*0.1, -764.75 + ((i*12763)%12443)*0.1))
    var cases := [Vector2.ZERO, Vector2(-396,468), Vector2(-410,480), Vector2(-6,-17), Vector2(-940,-765), Vector2(480,505), Vector2(481,506), Vector2(-941,-766)]
    for i in 128:
        cases.append(points[(i*31)%4096])
    var output := PackedFloat32Array()
    for center in CENTERS:
        for point in cases:
            output.append(roads.call("min_dist_to_world_road",point.x,point.y,center))
            var frame=roads.call("get_closest_road_frame",point,center)
            for key in ["point","normal","tangent"]:
                output.append(frame[key].x)
                output.append(frame[key].y)
            output.append(frame.dist)
            for clearance in [0.0,7.5,30.0]:
                var p=roads.call("project_off_world_road",point,clearance,center)
                output.append(p.x)
                output.append(p.y)
    var query_hash := digest(output.to_byte_array())
    var elapsed: Array[int] = []
    for rep in 6:
        var t=Time.get_ticks_usec()
        for i in points.size():
            var point=points[i]
            roads.call("min_dist_to_world_road",point.x,point.y,CENTERS[i%4])
        if rep>0:
            elapsed.append(Time.get_ticks_usec()-t)
    elapsed.sort()
    print("Road query parity: ", query_hash == QUERY_HASH, "; 4096 calls, median of five: ", elapsed[2], " us; digest: ", query_hash)
    var ok := query_hash == QUERY_HASH
    if "--mask" in OS.get_cmdline_user_args():
        ok = check_mask() and ok
    quit(0 if ok else 1)

func check_mask() -> bool:
    # Off-tree: query the real terrain placement rules, without building a world.
    var terrain=load("res://terrain/TerrainScene.cs").new()
    var bounds: Rect2=terrain.grass_map_bounds
    const N=512
    var xs := PackedFloat32Array()
    var zs := PackedFloat32Array()
    for i in N:
        var f=i/float(N-1)
        xs.append(bounds.position.x+f*bounds.size.x)
        zs.append(bounds.position.y+f*bounds.size.y)
    var mask := PackedByteArray()
    mask.resize(N*N)
    var elapsed: Array[int] = []
    for rep in 3:
        var start=Time.get_ticks_usec()
        for z in N:
            for x in N:
                mask[z*N+x]=int(terrain.call("_is_grass_static_excluded",xs[x],zs[z]))
        elapsed.append(Time.get_ticks_usec()-start)
    terrain.free()
    elapsed.sort()
    var mask_hash := digest(mask)
    print("Grass mask parity: ", mask_hash == MASK_HASH, "; 512x512 scan, median of three: ", elapsed[1], " us; digest: ", mask_hash)
    return mask_hash == MASK_HASH
