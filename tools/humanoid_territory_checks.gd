extends RefCounted

# Exercise posted routes and actual F input in a disposable session launched from the real Play button.
static func run(tree: SceneTree, world: Node, folder: Node, player: Node3D) -> int:
	var problems: Array[String] = []
	var camp := folder.get_node_or_null("AlpineRoadCamp")
	var pier := folder.get_node_or_null("SlimebrookHarborWatch")
	var crypt := folder.get_node_or_null("SkeletonCryptOutpost")
	if camp == null or pier == null or crypt == null:
		print("HUMAN FAIL: missing territory"); return 1
	var exchange := camp.get_node_or_null("TerritoryExchanges")
	if exchange == null:
		print("HUMAN FAIL: missing exchanges"); return 1
	var stops := {}
	for pocket in [camp, pier, crypt]:
		for p in pocket.get_children():
			if p.has_meta("exchange_id"):
				stops[str(p.get_meta("exchange_id"))] = p.get_meta("exchange_ground")
	if stops.size() != 5:
		print("HUMAN FAIL: expected five handoffs"); return 1
	var names := {}
	for actor in world.get_children():
		if actor.has_method("is_alive"):
			names[str(actor.get("display_name"))] = actor
	for name in ["Wandering Peddler","Foothill Herbalist","Harbor Fisherman","Coastal Courier","Spur Marksman","Spur Warden"]:
		if not names.has(name):
			problems.append("missing "+name)
	for name in ["Spur Marksman","Spur Warden"]:
		if not names.has(name): continue
		var a: Node = names[name]
		if a.get("leash_radius") > 8.0 or not a.get("has_room_bounds"):
			problems.append(name+" unbounded")
	if bool(exchange.call("UseAt",Vector3(100000,10,100000))):
		problems.append("out-of-range interaction")
	var start_volume := float(player.call("get_volume"))
	# No input at the dock box before taking the slip should change state or pay a reward.
	var sequence := [["DispatchBox",Vector3i(0,0,0)],["HerbCounter",Vector3i(1,0,0)],
		["HerbBasket",Vector3i(2,0,0)],["HerbCounter",Vector3i(3,0,0)],["HerbCounter",Vector3i(3,0,0)],
		["WatchTally",Vector3i(3,1,0)],["DispatchBox",Vector3i(3,2,0)],["WatchTally",Vector3i(3,3,0)],
		["WatchTally",Vector3i(3,3,0)],["CryptCache",Vector3i(3,3,1)],["CryptCache",Vector3i(3,3,1)]]
	var previous := ""
	for step in sequence:
		var p: Vector3 = stops[step[0]]
		# Teleport clears all aggro, so repeated F presses must actually happen in place.
		if previous != str(step[0]): player.call("teleport_to_world",Vector2(p.x,p.z),NAN,false)
		previous=str(step[0])
		await tree.physics_frame
		var event := InputEventKey.new()
		event.physical_keycode=KEY_F; event.keycode=KEY_F
		event.pressed=true; tree.root.push_input(event,true)
		event.pressed=false; tree.root.push_input(event,true)
		var actual: Vector3i=exchange.call("GetTradeState")
		if actual!=step[1]:
			problems.append(str(step[0])+": "+str(actual)+" expected "+str(step[1])+" at "+str(player.global_position))
	var delta := float(player.call("get_volume"))-start_volume
	if absf(delta-.54)>.009: problems.append("finite rewards: expected .54 volume, got "+str(delta))
	if not world.call("is_group_provoked",&"forecourt_spur"):
		problems.append("cache did not alert its two wardens")
	if world.call("is_group_provoked",&"skel_crypt"): problems.append("remote underground pack was alerted")
	for failure in problems: print("HUMAN FAIL ",failure)
	if problems.is_empty(): print("HUMAN PASS: five stations, four original NPCs, bounded wardens, actual F input, optional sequence, finite rewards and local alert.")
	return problems.size()

# Allows the courier AI's initial work pause to expire while the player actually crosses through the harbor.
static func begin_harbor_motion(world: Node, pocket: Node3D) -> Dictionary:
	for actor in world.get_children():
		if actor.has_meta("harbor_work_bay"):
			var p: Vector3=actor.global_position
			return {"npc":actor,"start":Vector2(p.x,p.z),
				"throat":pocket.get_meta("harbor_throat"),"moving":false,
				"walk_m":0.0,"throat_idle_samples":0,"samples":0,"last":Vector2(p.x,p.z)}
	return {}

static func observe_harbor_motion(probe: Dictionary) -> void:
	if probe.is_empty(): return
	var courier: Node3D=probe.npc
	var point:=Vector2(courier.global_position.x,courier.global_position.z)
	var endpoints: PackedVector2Array=probe.throat
	var in_throat:=point.distance_to(Geometry2D.get_closest_point_to_segment(point,endpoints[0],endpoints[1]))<1.85
	var motion:=point.distance_to(probe.last)
	probe.last=point
	probe.samples+=1
	probe.walk_m+=motion
	probe.moving=probe.moving or (point.distance_to(probe.start)>3.0 and int(courier.get("ai_state"))==1)
	if in_throat and int(courier.get("ai_state"))==2: probe.throat_idle_samples+=1
