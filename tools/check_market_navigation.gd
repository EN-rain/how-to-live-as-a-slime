extends SceneTree
## Run after check_living_world has primed the isolated, disposable village bake.
const TOWN := Vector2(590.,2200.)
var failures := 0

func _initialize() -> void:
    call_deferred("run")

func good(ok: bool, what: String) -> void:
    if not ok:
        failures += 1
        print("TOWN FAIL ",what)

func run() -> void:
    if not OS.get_user_data_dir().to_lower().contains("slime-life-qa-"):
        quit(2)
        return
    var saved := load("user://cache/village_baked.scn") as PackedScene
    var scene := saved.instantiate()
    root.add_child(scene)
    var nav=load("res://scripts/VillageNavGraph.cs").new()
    nav.build(scene)
    var solid: Array = []
    for s in scene.get_node("VillageColliders").get_children():
        if s is not CollisionShape3D or s.disabled or s.shape==null: continue
        var p:Vector3=s.global_position
        var c:=Vector2(p.x,p.z)
        if maxf(absf(p.x-TOWN.x),absf(p.z-TOWN.y))>22: continue
        var box: Vector2
        var cy:=false
        if s.shape is BoxShape3D:
            box = Vector2(s.shape.size.x,s.shape.size.z)*.5
        elif s.shape is CylinderShape3D:
            box=Vector2.ONE*s.shape.radius
            cy=true
        else:
            continue
        var f:Vector3=s.global_transform.basis.x
        solid.append([c,Vector2(f.x,f.z),box,cy])
    good(solid.size()>25,"fixture has actual market stalls, well, benches, wagons and lamps")
    var samples := 0
    var routes := 0
    var corners := 0
    var closest := INF
    for from_xz in [Vector2(0,-19),Vector2(0,19),Vector2(-20,0),Vector2(20,0),Vector2(-15,-12),Vector2(15,-12)]:
        for to_xz in [Vector2(-14.56,-12.04),Vector2(14.56,-12.04),Vector2(-14.56,12.04),Vector2(14.56,12.04),
            Vector2(0,19),Vector2(0,-19),Vector2(20,0),Vector2(-20,0),Vector2(-8.82,-12.04),Vector2(8.82,12.04)]:
            if from_xz.distance_to(to_xz)<.7: continue
            var prev:Vector2=TOWN+from_xz
            var path:PackedVector2Array=nav.compute_path_2d(prev,TOWN+to_xz)
            routes+=1
            corners+=path.size()
            good(not path.is_empty() and path[-1].distance_to(TOWN+to_xz)<.45,"reaches "+str(to_xz)+" from "+str(from_xz))
            for waypoint in path:
                var steps:=maxi(1,ceili(prev.distance_to(waypoint)/.115))
                for n in steps:
                    var point:=prev.lerp(waypoint,(n+1.)/steps)
                    samples+=1
                    for part in solid:
                        var delta:Vector2=point-part[0]
                        if delta.length_squared()>16.: continue
                        var across:Vector2=part[1]
                        var half:Vector2=part[2]
                        var span:=delta.length()-half.x if part[3] else (Vector2(delta.dot(across),delta.dot(across.orthogonal())).abs()-half).max(Vector2.ZERO).length()
                        closest=minf(closest,span)
                        if span<.55:
                            good(false,"collision from "+str(from_xz)+" to "+str(to_xz)+" at "+str(point-TOWN)+" solid "+str(part[0]-TOWN))
                            break
                prev=waypoint
    print("LIFE market ",routes," routes, ",corners," waypoints, ",samples," samples, nearest ",closest," m, ",failures," failures")
    scene.queue_free()
    await process_frame
    quit(1 if failures else 0)
