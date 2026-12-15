extends RefCounted
## Run through check_living_world.gd -- --light --out=<dir> with an isolated profile.
## --light-budget compares the prior 16m sun map, the grounded Low layer and Off.
## --light-live adds the same controlled camera path with active NPCs and streaming.
## --light-repeat adds counterbalanced, warmed blocks and raw measured frame data.
var qa
var sun:DirectionalLight3D
var clock
var world:WorldEnvironment
var settings
var camera:Camera3D
var original:Camera3D
var viewport:Window
var town := Vector2(590,2200)
var marsh := Vector2(460,340)

func position_camera(stand:Vector2,eye:Vector2,height:float,target:Vector2,lift:float,frames:=12) -> void:
	if qa.terrain._grass_center.distance_to(stand)>55.:
		await qa.recenter(stand)
		await qa.wait_frames(maxi(0,frames-10))
	else:
		await qa.go(stand,frames)
	camera.position = qa.ground(eye,height)
	camera.look_at(qa.ground(target,lift))
	camera.make_current()
	await qa.wait_frames(12)

func conditions(hour:float, weather:int=0) -> void:
	clock.set_time_mode("day")
	clock.set_time_of_day(hour / 24.)
	clock.set_weather_state(weather, 120.)
	clock.weather_wetness = 0. if weather == 0 else .92
	clock._apply_lighting_and_globals(true)
	await qa.wait_frames(8)

func sample(label:String,count:=8) -> void:
	var elapsed := []
	for i in count:
		var start := Time.get_ticks_usec()
		await RenderingServer.frame_post_draw
		elapsed.append((Time.get_ticks_usec()-start)*.001)
	elapsed.sort()
	var env := world.environment
	var view := viewport.get_viewport_rid()
	var visible := RenderingServer.VIEWPORT_RENDER_INFO_TYPE_VISIBLE
	var shadow := RenderingServer.VIEWPORT_RENDER_INFO_TYPE_SHADOW
	var draws := RenderingServer.VIEWPORT_RENDER_INFO_DRAW_CALLS_IN_FRAME
	var tris := RenderingServer.VIEWPORT_RENDER_INFO_PRIMITIVES_IN_FRAME
	print("LIFE light ",label," ", settings.get_quality_preset_name(-1), " scale=",viewport.scaling_3d_scale,
		" ",clock.get_hour_minute_string()," ",clock.get_weather_label(),
		" enabled=",sun.shadow_enabled," dist=",sun.directional_shadow_max_distance,
		" mode=",sun.directional_shadow_mode, " energy=",sun.light_energy, " direction=",sun.global_basis.z,
		" opacity=",sun.shadow_opacity, " ambient=",env.ambient_light_energy," sky=",env.ambient_light_sky_contribution,
		" exposure=", env.tonemap_exposure," dt_ms=",elapsed[elapsed.size()/2],
		" draws=",RenderingServer.viewport_get_render_info(view,visible,draws),
		" prim=",RenderingServer.viewport_get_render_info(view,visible,tris),
		" shadow_draws=",RenderingServer.viewport_get_render_info(view,shadow,draws),
		" shadow_prim=",RenderingServer.viewport_get_render_info(view,shadow,tris))
	qa.check(qa.player.global_position.is_finite() and is_instance_valid(camera),"finite view "+label)
	await qa.shot(label)

func audit_meshes() -> void:
	var village:Node3D=qa.terrain.get_node("Village")
	var paving:=village.get_node("CobblestoneNetwork/PlazaInnerCobble") as MeshInstance3D
	var colors=paving.mesh.surface_get_arrays(0)[Mesh.ARRAY_COLOR]
	var painted:=0
	if colors!=null:
		for color in colors:
			if color.r<.845:painted+=1
	qa.check(painted>40, "baked stall, wagon and bench contact shading: %d vertices"%painted)
	var count:=0
	var casting:=0
	var unlit:=0
	var masked:=0
	var glow:=0
	for node in village.find_children("*","MeshInstance3D",true,false):
		var mesh:=node as MeshInstance3D
		if not mesh.mesh or mesh.mesh.get_surface_count()==0: continue
		var material:=mesh.get_active_material(0) as BaseMaterial3D
		var where := mesh.global_transform * mesh.get_aabb()
		count+=1
		casting+=int(mesh.cast_shadow!=0)
		if material != null:
			unlit+=int(material.shading_mode==0)
			masked+=int(material.disable_receive_shadows)
			glow+=int(material.emission_enabled)
		if not where.grow(3.).has_point(qa.player.global_position): continue
		print("LIFE near ",mesh.name," ",where," cast=",mesh.cast_shadow," mat=", material.resource_name if material else "custom",
			" shading=", material.shading_mode if material else -1," glow=",material.emission_enabled if material else false,
			" receive=",not material.disable_receive_shadows if material else true)
	print("LIFE village total=",count," cast=",casting," unlit=",unlit," masked=",masked," glow=",glow)
	qa.check(count>0 and casting>0 and masked<count, "village has lit geometry")

# Capture actual shadow primitives, viewport GPU and CPU times as well as
# whole-frame deltas. Repeat in both directions, warming after each change.
func compare_low(label:String) -> void:
	var view := viewport.get_viewport_rid()
	var cloud=qa.eco.get_node_or_null("LowGroundShadows") as MultiMeshInstance3D
	if not qa.check(cloud!=null and cloud.visible and !sun.shadow_enabled,"Low layer without sun-depth pass"):return
	var was_paused:bool=qa.paused
	var live := label.ends_with("-live")
	var moving := label.ends_with("-walk") or live
	qa.paused=not live
	var origin := camera.global_transform
	RenderingServer.viewport_set_measure_render_time(view,true)
	var repeat := OS.get_cmdline_user_args().has("--light-repeat") and label!="stall-budget"
	var sequence := ["new","off","off","new"]
	if repeat:
		sequence.append_array(["off","new","new","off","new","off","off","new"])
	if not moving:
		sequence.push_front("old")
		sequence.append("old")
	for i in sequence.size():
		var mode:String=sequence[i]
		# Exercise the game's actual shadow toggle, including covered market
		# meshes and indoor spotlights. Only the legacy reference reenables
		# the old 16 m sunlight manually, on the exact same frozen geometry.
		settings.set_value("graphics","shadow_quality",1 if mode=="new" else 0,false)
		if live:await conditions(10.+39./60.)
		if mode=="old":sun.shadow_enabled=true
		qa.check(sun.shadow_enabled==(mode=="old") and cloud.visible==(mode=="new"),label+" setting "+mode)
		var size:=int(ProjectSettings.get_setting("rendering/lights_and_shadows/directional_shadow/size",1024)) if sun.shadow_enabled else 0
		camera.global_transform=origin
		await qa.wait_frames(12)
		var elapsed:=[]
		var cpu:=[]
		var gpu:=[]
		var frames := (41 if moving else 33) if repeat else (73 if moving else 45)
		for frame in frames:
			if moving:
				var t := float(frame)/(frames-1)
				# Exact same out-and-back path in every pass.
				camera.global_position=origin.origin + origin.basis.x * sin(TAU*t)*1.15 - origin.basis.z*(1.-cos(TAU*t))*.85
			var start:=Time.get_ticks_usec()
			await RenderingServer.frame_post_draw
			elapsed.append((Time.get_ticks_usec()-start)*.001)
			cpu.append(RenderingServer.viewport_get_measured_render_time_cpu(view))
			gpu.append(RenderingServer.viewport_get_measured_render_time_gpu(view))
		if repeat:
			print("LIFE timing ",label," ",mode," ",JSON.stringify([elapsed,gpu,cpu]))
		elapsed.sort()
		cpu.sort()
		gpu.sort()
		var kind:=RenderingServer.VIEWPORT_RENDER_INFO_TYPE_SHADOW
		var shadow_prims:=RenderingServer.viewport_get_render_info(view,kind,RenderingServer.VIEWPORT_RENDER_INFO_PRIMITIVES_IN_FRAME)
		var shadow_draws:=RenderingServer.viewport_get_render_info(view,kind,RenderingServer.VIEWPORT_RENDER_INFO_DRAW_CALLS_IN_FRAME)
		if mode!="old":qa.check(shadow_prims==0 and shadow_draws==0,label+" no shadow re-render "+mode)
		var mid := floori(frames*.5)
		var tail := ceili(frames*.95)-1
		print("LIFE budget ",label," ",mode," atlas=",size," radius=",sun.directional_shadow_max_distance,
			" draws=",shadow_draws," prim=",shadow_prims,
			" gpu=",snapped(gpu[mid],.001),"/",snapped(gpu[tail],.001),
			" cpu=",snapped(cpu[mid],.001),"/",snapped(cpu[tail],.001),
			" frame=",snapped(elapsed[mid],.001),"/",snapped(elapsed[tail],.001),
			" visible_draws=",RenderingServer.viewport_get_render_info(view,RenderingServer.VIEWPORT_RENDER_INFO_TYPE_VISIBLE,RenderingServer.VIEWPORT_RENDER_INFO_DRAW_CALLS_IN_FRAME),
			" visible_prim=",RenderingServer.viewport_get_render_info(view,RenderingServer.VIEWPORT_RENDER_INFO_TYPE_VISIBLE,RenderingServer.VIEWPORT_RENDER_INFO_PRIMITIVES_IN_FRAME),
			" stamps=",cloud.multimesh.visible_instance_count if cloud.visible else 0)
		if not moving and i<3:await qa.shot(label+"-"+mode)
	RenderingServer.viewport_set_measure_render_time(view,false)
	settings.set_value("graphics","shadow_quality",1,false)
	camera.global_transform=origin
	await qa.wait_frames(5)
	qa.paused=was_paused

func log_contacts(label:String) -> void:
	var cloud=qa.eco.get_node_or_null("LowGroundShadows") as MultiMeshInstance3D
	if settings.get_value("graphics","quality_preset",-1)!=0:
		qa.check(sun.shadow_enabled and (!cloud or !cloud.visible),"higher preset retains sun map, no duplicate layer")
	elif qa.check(cloud!=null and !sun.shadow_enabled and cloud.visible,"Low: one contact layer in "+label):
		var count:int=cloud.multimesh.visible_instance_count
		print("LIFE contact ",label," visible ",count," triangles ",count*2)
		qa.check(count>0 and count<=cloud.multimesh.instance_count,"active stamps in "+label)

func compare_canopy(base:ArrayMesh,covered:ArrayMesh) -> void:
	if not qa.check(base.get_surface_count()==covered.get_surface_count(),"canopy keeps original batch count"):return
	var changed:=0
	var preserved:=true
	for i in base.get_surface_count():
		var previous:=base.surface_get_arrays(i)
		var current:=covered.surface_get_arrays(i)
		for attr in [Mesh.ARRAY_VERTEX,Mesh.ARRAY_TEX_UV,Mesh.ARRAY_INDEX]:
			if previous[attr]!=current[attr]:preserved=false
		# Re-encoding a mesh can quantize an octahedral normal by one unit.
		var normals=previous[Mesh.ARRAY_NORMAL]
		var painted=current[Mesh.ARRAY_NORMAL]
		if normals!=painted:
			if normals==null or painted==null or normals.size()!=painted.size():preserved=false
			else:
				for j in normals.size():
					if normals[j].distance_squared_to(painted[j])>1e-7:preserved=false
		var mat:=base.surface_get_material(i) as StandardMaterial3D
		if mat and mat.emission_enabled and mat!=covered.surface_get_material(i):preserved=false
		if current[Mesh.ARRAY_COLOR]!=null and previous[Mesh.ARRAY_COLOR]!=current[Mesh.ARRAY_COLOR]:
			for color in current[Mesh.ARRAY_COLOR]:
				if color.r<.83:changed+=1
	qa.check(preserved,"market shading leaves vertex positions, normals, UVs, indices and lanterns intact")
	qa.check(changed>32,"under-awning occlusion on %d vertices"%changed)

func check_skylights(enabled:bool) -> void:
	var spots=qa.get_nodes_in_group("cave_sky_shadow_keys")
	var names:=[]
	for spot in spots:
		names.append(str(spot.name))
		qa.check(spot.shadow_enabled==enabled,"%s casts: %s"%[spot.name,enabled])
	qa.check("RatVaultSkylightSpot" in names and "SkylightKeySpot" in names,"both cave skylights respond to preset")

func find_stamp(cloud:MultiMeshInstance3D,p:Vector2) -> bool:
	var mm:=cloud.multimesh
	for i in mm.visible_instance_count:
		var pos:=mm.get_instance_transform(i).origin
		if Vector2(pos.x,pos.z).distance_to(p)<.025:return true
	return false

func check_harvest(cloud:MultiMeshInstance3D) -> void:
	var key:="OrchardWindfallFar"
	var fruit=qa.props.get_node_or_null("Generated/"+key) as MeshInstance3D
	if not qa.check(fruit!=null,"fallen apple in plaza"):return
	var p:=Vector2(fruit.global_position.x,fruit.global_position.z)
	qa.check(find_stamp(cloud,p),"loose apple has a contact")
	original.make_current()
	await qa.harvest(key,Vector2(1.5,0.))
	qa.check(!find_stamp(cloud,p),"no ghost after the apple is absorbed")
	camera.make_current()

func vault_view() -> void:
	# Spot position is authored in the offset Warren scene. Compare the
	# actual skylight with and without a depth map, not a hardcoded fill.
	var key=qa.current_scene.find_child("RatVaultSkylightSpot",true,false) as SpotLight3D
	if not qa.check(key!=null and key.visible and key.light_energy>0.,"Warren keeps its skylight"):return
	var before:=camera.global_transform
	var depth:bool=key.shadow_enabled
	qa.paused=true
	camera.position=key.global_position+Vector3(1.4,-6.18,11.68)
	camera.look_at(key.global_position+Vector3(0.,-9.5,0.))
	await qa.wait_frames(8)
	await sample("vault-key")
	if !depth:
		key.shadow_enabled=true
		await qa.wait_frames(7)
		await qa.shot("vault-old-map")
	key.shadow_enabled=depth
	camera.global_transform=before
	qa.paused=false
	await qa.wait_frames(5)

func unload() -> void:
	var hud=qa.current_scene.get_node("HudLayer/Hud")
	hud.call("open_menu","notebook")
	await qa.process_frame
	for item in hud.find_children("*","Button",true,false):
		if item.text=="Return to Main Menu":
			item.pressed.emit()
			await qa.scene_changed
			await qa.wait_frames(15)
			qa.check(qa.current_scene.scene_file_path=="res://main_menu/main_menu.tscn","return to menu unloads world")
			return
	qa.check(false,"return to menu available")

func run(tree) -> void:
	qa=tree
	var flags:=OS.get_cmdline_user_args()
	viewport=qa.root
	clock=qa.current_scene.get_node("WorldTimeWeather")
	sun=qa.current_scene.get_node("Sun")
	world=qa.current_scene.get_node("WorldEnvironment")
	settings=qa.root.get_node("SettingsManager")
	if not qa.check(DisplayServer.get_name()!="headless", "lighting needs a renderer"):return
	original=viewport.get_camera_3d()
	camera=Camera3D.new()
	camera.fov=57.
	camera.physics_interpolation_mode=Node.PHYSICS_INTERPOLATION_MODE_OFF
	qa.current_scene.add_child(camera)
	# Re-instancing imported village assets belongs to the separate --world test.
	await conditions(10.+39./60.)
	await position_camera(town+Vector2(-6.08,-10.5),town+Vector2(-3.6,-8.75),2.15,town+Vector2(-10.05,-11.76),1.07,105)
	audit_meshes()
	await sample("market",24)
	var quality:int=settings.get_value("graphics","shadow_quality",-1)
	qa.check(quality>0, "selected preset has shadows")
	log_contacts("market")
	check_skylights(sun.shadow_enabled)
	var stall=qa.terrain.get_node("Village/MarketStalls_Batched").get_child(0) as MeshInstance3D
	var market_mesh:Mesh=stall.mesh
	var shade:MeshInstance3D=qa.player.get_node_or_null("GelContact")
	if qa.check(shade!=null and shade.visible,"gel contact visible on market cobble"):
		print("LIFE support ",qa.player.global_position," shade ",shade.global_position," width ",shade.global_basis.x.length())
	var clear_shadow:=sun.shadow_opacity
	var clear_sun:=sun.global_basis.z
	qa.paused=true
	await qa.wait_frames(3)
	await qa.shot("market-lit")
	if flags.has("--light-budget"):await compare_low("stall-budget")
	var was_on:=sun.shadow_enabled
	var ground=qa.eco.get_node_or_null("LowGroundShadows") as MultiMeshInstance3D
	var shown:bool=ground!=null and ground.visible
	settings.set_value("graphics","shadow_quality",0,false)
	await qa.wait_frames(4)
	await qa.shot("market-unshadowed")
	qa.check((market_mesh!=stall.mesh)==shown,"only Low uses the shaded stall variant")
	if shown:compare_canopy(stall.mesh,market_mesh)
	settings.set_value("graphics","shadow_quality",quality,false)
	qa.check(market_mesh==stall.mesh,"restoring the preset reuses its original stall mesh")
	qa.paused=false
	await conditions(15.5)
	qa.check(clear_sun.dot(sun.global_basis.z)<.8,"sun moves with the clock")
	await sample("afternoon")
	await conditions(10.+39./60.,3)
	await sample("rain")
	qa.check(sun.shadow_opacity < clear_shadow and sun.light_energy>0.0,"rain softens direct shadow")
	await conditions(22.)
	await sample("night")
	qa.check(sun.light_energy<.5 and sun.light_energy>0.,"night uses moonlight")
	await conditions(10.+39./60.)
	await position_camera(town+Vector2(-6.3,-9.1),town+Vector2(-6.5,-8.03),1.21,town+Vector2(-9.44,-11.17),.41)
	await sample("market-close")
	await position_camera(town+Vector2(-6.08,-10.5),town+Vector2(-1.05,-6.5),3.75,town+Vector2(-8.70,-10.95),.85)
	await sample("market-wide")
	if flags.has("--light-budget"):
		await compare_low("market-budget")
		await compare_low("market-walk")
		if flags.has("--light-live"):await compare_low("market-live")
	qa.paused=true
	var contact:MeshInstance3D=qa.player.get_node("GelContact")
	contact.visible=false
	await qa.wait_frames(3)
	await qa.shot("gel-off")
	contact.visible=true
	await qa.wait_frames(3)
	await qa.shot("gel-on")
	qa.paused=false
	if shown and flags.has("--light-harvest"):await check_harvest(ground)
	await position_camera(Vector2(-41,67),Vector2(-43,65),2.35,Vector2(-35,72),1.05,55)
	await sample("meadow",20)
	log_contacts("meadow")
	await position_camera(marsh+Vector2(0,8),marsh+Vector2(1,16),4.5,marsh,1.45,45)
	await sample("marsh-threshold")
	log_contacts("Warren")
	if flags.has("--light-budget"):
		await compare_low("warren-budget")
		await compare_low("warren-walk")
		if flags.has("--light-live"):await compare_low("warren-live")
	await position_camera(marsh+Vector2(0,2),marsh+Vector2(.3,6),2.7,marsh+Vector2(0,-5),-.55)
	await sample("marsh-floor")
	if flags.has("--light-vault"):await vault_view()
	original.make_current()
	camera.queue_free()
	if "--crossings" in flags:await qa.crossings()
	settings.set_value("graphics","shadow_quality",0,false)
	await qa.wait_frames(3)
	qa.check(!sun.shadow_enabled and (!ground or !ground.visible),"manual Off disables map and contact layer")
	check_skylights(false)
	if shown:
		settings.set_value("graphics","shadow_quality",2,false)
		await qa.wait_frames(5)
		qa.check(sun.shadow_enabled and !ground.visible and sun.directional_shadow_max_distance==120. and sun.directional_shadow_mode==1,"High shadow override retains the two cascades")
		check_skylights(true)
	settings.set_value("graphics","shadow_quality",quality,false)
	await qa.wait_frames(4)
	qa.check(sun.shadow_enabled==was_on and (!ground or ground.visible==shown),"restore original preset shadows")
	check_skylights(was_on)
	var deadline := Time.get_ticks_msec()+30000
	while qa.terrain._grass_worker_task_id!=-1 and Time.get_ticks_msec()<deadline:
		await qa.process_frame
	qa.check(qa.terrain._grass_worker_task_id==-1,"all pending grass updates have landed")
	await qa.wait_frames(8)
	await unload()
	qa=null
