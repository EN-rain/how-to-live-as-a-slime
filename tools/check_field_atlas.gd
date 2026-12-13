extends SceneTree
## Godot .NET --path . --script res://tools/check_field_atlas.gd -- --out=...
## Start with an empty APPDATA containing "slime-atlas-qa-". For the second run,
## keep the same isolated APPDATA and pass --reopen after "--".
## Add --compare=before or --compare=after on reopen for a fixed view,
## max-zoom, native-resolution crops and texture/draw-call telemetry.
var failures := 0
var checks := 0
var folder := ""
var hud: Control
var player: Node3D
var atlas: Control
var sheet: TextureRect
var menu: Control
var reopen := false
var compare := ""

func _initialize() -> void:
	call_deferred("run")

func check(ok: bool, what: String) -> bool:
	checks += 1
	if not ok: failures += 1
	print("ATLAS ", "PASS " if ok else "FAIL ",what)
	return ok

func wait_draw(n := 4) -> void:
	for i in n: await process_frame

func photo(filename: String) -> void:
	if folder.is_empty() or DisplayServer.get_name()=="headless": return
	await RenderingServer.frame_post_draw
	await RenderingServer.frame_post_draw
	var image := root.get_texture().get_image()
	check(image != null and image.save_png(folder.path_join(filename+".png"))==OK, filename)

func edge_evidence() -> void:
	# Keep both edge proofs on the same isolated survey and camera. Motion
	# and UI input stay paused throughout; crops are native framebuffer pixels.
	var mat:=sheet.material as ShaderMaterial
	var chart:Texture2D=mat.get_shader_parameter("floor_plan")
	for i in 2:
		var tag:=compare+"-"+("native" if i==0 else "zoom")
		if i:
			for j in 3:
				for pressed in [true,false]:
					var mouse := InputEventMouseButton.new()
					mouse.position=Vector2(640,127)
					mouse.button_index=MOUSE_BUTTON_WHEEL_UP
					mouse.pressed=pressed
					root.push_input(mouse,true)
					await process_frame
		await wait_draw(5)
		await photo(tag)
		if "--save-map-fixture" in OS.get_cmdline_user_args():
			# Capture the exact device's inputs for isolated contour regression tests.
			var sheet_fields:={}
			for key in ["floor_offset","floor_span","floor_step","sheet_size","grid_offset","grid_span","grid_step","sea_level","interval","below","has_plan"]:
				sheet_fields[key]=mat.get_shader_parameter(key)
			var states:=FileAccess.open(folder.path_join(tag+".state"),FileAccess.WRITE)
			states.store_var(sheet_fields)
			states.store_var(sheet.get_global_rect())
			states.store_var(root.content_scale_size)
			states.store_var(root.get_visible_rect().size)
			states.close()
			chart.get_image().save_png(folder.path_join(tag+"-data.png"))
			sheet.texture.get_image().save_png(folder.path_join(tag+"-ground.png"))
		var img:=root.get_texture().get_image()
		var crop:=Rect2i(411,18,463,300)
		check(img.get_region(crop).save_png(folder.path_join(tag+"-crop.png"))==OK,tag+" unscaled crop")
		print("ATLAS EDGE ",tag," pose ",player.global_position," screen ",img.get_size()," sheet ",sheet.get_global_rect()," texture ",chart.get_size()," offset ",mat.get_shader_parameter("floor_offset")," span ",mat.get_shader_parameter("floor_span")," draw calls ",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
	await click_control(menu.get_node("MapCard/Chart/MapTools").get_child(2))

func tap(key: Key) -> void:
	for pressed in [true,false]:
		var e := InputEventKey.new()
		e.physical_keycode = key
		e.keycode = key
		e.pressed = pressed
		root.push_input(e,true)
		await process_frame
	await wait_draw()

func button(text: String) -> Button:
	for b in menu.find_children("*","Button",true,false):
		if b.is_visible_in_tree() and b.text.get_slice("\n",0)==text: return b
	return null

func only_window(name_wanted: String) -> bool:
	var active: Array = []
	for c in menu.get_children():
		if c.is_visible_in_tree(): active.append(str(c.name))
	var modal := not name_wanted.is_empty()
	return active == ([name_wanted] if modal else []) and hud.call("is_menu_open") == modal and hud.get_node("SettingsIconButton").visible != modal

func click_control(target: Control) -> void:
	if not check(target != null and target.is_visible_in_tree(), "button available: " + (str(target.name) if target else "missing")):
		return
	var pos:=target.get_global_rect().get_center()
	var hover:=InputEventMouseMotion.new()
	hover.position=pos
	root.push_input(hover,true)
	for down in [true,false]:
		var click:=InputEventMouseButton.new()
		click.position=pos
		click.button_index=MOUSE_BUTTON_LEFT
		click.pressed=down
		click.button_mask=MOUSE_BUTTON_MASK_LEFT if down else 0
		root.push_input(click,true)
		await process_frame
	await wait_draw()

func inspect_floor(room: String) -> void:
	var mat:=sheet.material as ShaderMaterial
	var texture:=mat.get_shader_parameter("floor_plan") as Texture2D
	if not check(below() and mat.get_shader_parameter("has_plan") and is_instance_valid(texture),room+" surveyed floor bound"): return
	var img:=texture.get_image()
	var samples:=img.get_data()
	var area:=0
	var broad:=0
	var w:=img.get_width()
	var h:=img.get_height()
	for i in range(0,samples.size(),4):
		if samples[i]==0 or samples[i+3]<128: continue
		area+=1
		if i>16*w and i<samples.size()-16*w and samples[i-16*w]>0 and samples[i+16*w]>0 and samples[i-16]>0 and samples[i+16]>0:
			broad+=1
	print("ATLAS FLOOR ",room," square metres ",area*.25," wide interior ",broad*.25," grid ",img.get_size())
	check(area>240 and broad>120 and area<w*h*.65,room+" reveals a filled footprint, not a trace or the whole site")
	if room=="Catacombs":
		var ofs:Vector2=mat.get_shader_parameter("floor_offset")
		var span:Vector2=mat.get_shader_parameter("floor_span")
		var here:=Vector2i(((ofs+span*.5)*Vector2(img.get_size())).floor())
		check(img.get_pixel(here.x,here.y+30).a>.45 and img.get_pixel(here.x+14,here.y+30).a<.15,"barrow ramp joins vestibule without widening to room")
	var pocket:=hud.get_node("SkyDialHud/PocketMap/PocketSurvey/SurveySheet") as TextureRect
	check(pocket.material.get_shader_parameter("floor_plan")==texture,room+" and mini-map share identical geometry")

func names_on_paper() -> Array[String]:
	var names: Array[String]=[]
	var rects: Array[Rect2]=[]
	var clear:=true
	for mark in sheet.find_children("AreaName*", "Label", true, false):
		if not mark.is_visible_in_tree(): continue
		var bounds:Rect2=mark.get_global_rect()
		clear = clear and sheet.get_global_rect().encloses(bounds)
		for previous in rects:
			if previous.intersects(bounds): clear=false
		for control in menu.get_node("MapCard").find_children("*","Button",true,false):
			if control.is_visible_in_tree() and control.get_global_rect().intersects(bounds): clear=false
		rects.append(bounds)
		names.append(mark.text)
	check(clear,"area names inside paper, clear of controls and each other")
	print("ATLAS TITLES ",names)
	return names

func check_windows() -> void:
	check(only_window("MapCard") and button("Settings")==null and button("Dev")==null, "independent map, not a shared tab")
	await click_control(button("Close"))
	check(only_window(""),"direct Map Close returns to play")
	await click_control(hud.get_node("SettingsIconButton"))
	check(only_window("SettingsCard") and button("Dev")==null and button("Map")==null and button("Spawn Meadow")==null and menu.get_node("SettingsCard").find_children("*","HSlider",true,false).size()==3,"direct gear opens only settings")
	await photo("settings")
	await tap(KEY_J)
	check(only_window("MapCard") and button("Back")!=null, "J from settings overlays only the atlas")
	await tap(KEY_J)
	check(only_window("SettingsCard"),"second J returns to Settings without resuming")
	await tap(KEY_ESCAPE)
	check(only_window(""),"Esc exits direct settings")
	await tap(KEY_ESCAPE)
	check(only_window("PauseCard") and button("Dev")!=null, "Esc opens launcher with dedicated Dev entry")
	await photo("launcher")
	await click_control(button("Dev"))
	check(only_window("DevCard") and button("Spawn Meadow")!=null and button("Map")==null and button("Settings")==null and not atlas.is_visible_in_tree(),"Dev opens independently")
	await photo("dev")
	var dev := button("Dev Mode (F4)")
	var fly := button("Fly (V)")
	var noclip := button("Noclip (N)")
	var speed: float=player.get("dev_speed")
	if check(dev!=null and fly!=null and noclip!=null, "developer controls present"):
		await click_control(dev)
		check(player.get("dev_mode")==true,"Dev Mode toggles on")
		var previous_fly: bool=player.get("dev_fly")
		var previous_clip: bool=player.get("dev_noclip")
		await click_control(fly)
		await click_control(noclip)
		check(player.get("dev_fly")!=previous_fly and player.get("dev_noclip")!=previous_clip,"flight and noclip toggle independently")
		await click_control(fly)
		await click_control(noclip)
		await click_control(button("Speed +"))
		check(player.get("dev_speed")>speed,"developer speed adjusts")
		await click_control(button("Speed -"))
		await click_control(dev)
		check(not player.get("dev_mode") and player.get("dev_speed")==speed and player.get("dev_fly")==previous_fly and player.get("dev_noclip")==previous_clip,"restored original developer state")
	var cam := current_scene.get_node("CameraRig")
	var before := Vector3(cam.get("_target_theta"),cam.get("_target_phi"),cam.get("_target_radius"))
	var pos:=Vector2(28,260)
	for down in [true,false]:
		var mouse:=InputEventMouseButton.new()
		mouse.button_index=MOUSE_BUTTON_RIGHT
		mouse.position=pos
		mouse.pressed=down
		mouse.button_mask=MOUSE_BUTTON_MASK_RIGHT if down else 0
		root.push_input(mouse,true)
		if down:
			var motion:=InputEventMouseMotion.new()
			motion.position=pos+Vector2(22,20)
			motion.relative=Vector2(22,20)
			motion.button_mask=MOUSE_BUTTON_MASK_RIGHT
			root.push_input(motion,true)
		mouse=mouse.duplicate()
		mouse.button_index=MOUSE_BUTTON_WHEEL_UP
		mouse.button_mask=0
		root.push_input(mouse,true)
	await wait_draw()
	check(before==Vector3(cam.get("_target_theta"),cam.get("_target_phi"),cam.get("_target_radius")),"Dev blocks camera drag and zoom")
	await tap(KEY_J)
	check(only_window("MapCard"),"J while in Dev shows no other panel")
	await tap(KEY_ESCAPE)
	check(only_window("DevCard"),"Esc returns to Dev, not gameplay")
	await click_control(button("Back"))
	check(only_window("PauseCard"),"Back returns to pause launcher")
	await click_control(button("Settings"))
	check(only_window("SettingsCard"),"launcher Settings is independent")
	await tap(KEY_ESCAPE)
	check(only_window("PauseCard"),"Esc from launcher Settings goes back one level")
	await click_control(button("Map"))
	check(only_window("MapCard"),"Map from pause launcher")
	root.size=Vector2i(800,450)
	await wait_draw(7)
	check(root.get_visible_rect().grow(1).encloses(menu.get_node("MapCard").get_global_rect()) and sheet.size.y>150,"800x450 atlas fits")
	check("Spawn Meadow & Forest" in names_on_paper(),"compact map names the meadow")
	await photo("compact")
	await tap(KEY_ESCAPE)
	await click_control(button("Dev"))
	check(only_window("DevCard") and root.get_visible_rect().grow(1).encloses(menu.get_node("DevCard").get_global_rect()),"800x450 Dev panel fits")
	await photo("compact-dev")
	await click_control(button("Back"))
	await click_control(button("Resume Game"))
	check(only_window("") and not paused and Input.mouse_mode==Input.MOUSE_MODE_VISIBLE,"Resume restores game and cursor")
	root.size=Vector2i(1280,720)
	await wait_draw(5)

func counts() -> Array:
	for filename in DirAccess.get_files_at("user://"):
		if filename.begins_with("field-notes-") and filename.ends_with(".bin"):
			var file := FileAccess.open("user://"+filename,FileAccess.READ)
			file.seek(12)
			var rows := []
			for stride in [4,12,12,12]:
				var n := file.get_32()
				rows.append(n)
				file.seek(file.get_position()+stride*n)
			file.close()
			return rows
	return [-1,-1,-1,-1]

func report() -> void:
	print("ATLAS PLAYER ",player.global_position," SAVED [surface,crystal,warren,crypt] ",counts(),
		" VIEW ",root.get_visible_rect()," MENU ",menu.get_node("MapCard").get_global_rect()," SHEET ",sheet.get_global_rect())

func below() -> bool:
	return sheet.material.get_shader_parameter("below") == true

func run_leg(action: String,frames: int) -> void:
	Input.action_press("run")
	Input.action_press(action)
	for i in frames: await physics_frame
	Input.action_release(action)
	Input.action_release("run")
	await wait_draw(2)

func go(xz: Vector2, floor_y:=NAN, under:=false) -> void:
	hud.call("close_menu")
	player.call("teleport_to_world",xz,floor_y,under)
	await wait_draw(4)
	await tap(KEY_J)
	report()

func run() -> void:
	if not OS.get_user_data_dir().to_lower().contains("slime-atlas-qa-"):
		push_error("Refusing to run without a separate atlas profile.")
		quit(2)
		return
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--out="): folder=arg.trim_prefix("--out=")
		if arg=="--reopen": reopen=true
		if arg.begins_with("--compare="): compare=arg.trim_prefix("--compare=").validate_filename()
	if not folder.is_empty(): DirAccess.make_dir_recursive_absolute(folder)
	var before := counts()
	print("ATLAS profile: ",OS.get_user_data_dir()," before ",before)
	if not check((reopen and before[0]>0) or (not reopen and before[0]==-1),"expected isolated profile"):
		quit(2)
		return
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	root.mode=Window.MODE_WINDOWED
	root.size=Vector2i(1280,720)
	await wait_draw()
	var main := current_scene
	(main.find_child("PlayButton",true,false) as Button).pressed.emit()
	var deadline := Time.get_ticks_msec()+410000
	while is_instance_valid(main) or current_scene==null or root.get_node_or_null("WorldReadinessOverlay")!=null:
		if Time.get_ticks_msec()>deadline:
			push_error("Play timeout")
			quit(2)
			return
		await process_frame
	hud=current_scene.get_node("HudLayer/Hud")
	player=current_scene.get_node("Slime")
	menu=hud.find_child("FieldWindows",true,false)
	atlas=menu.find_child("FieldAtlas",true,false)
	sheet=atlas.find_child("SurveySheet",true,false)
	await wait_draw(5)
	check(not paused and not atlas.is_visible_in_tree(),"Play entered normally, atlas closed")
	check(InputMap.action_get_events("merge_clones")[0].physical_keycode==KEY_M,"merge is still M")
	await tap(KEY_J)
	check(atlas.is_visible_in_tree() and only_window("MapCard"),"J opens the Map panel")
	check(button("Spawn Meadow")==null and button("Speed +")==null,"no Dev controls or teleport targets in Map")
	check(below(),"fresh Play starts inside Crystal Cave")
	check(sheet.get_global_rect().size.x > menu.get_node("MapCard").size.x*.94 and sheet.get_global_rect().size.y > menu.get_node("MapCard").size.y*.92 and menu.get_node("MapCard").find_child("Header",true,false)==null, "map occupies the frame with no sidebar or header")
	check(sheet.get_global_rect().grow(-10).encloses(menu.get_node("MapCard/Chart/Dismiss").get_global_rect()),"Close is inset within the map border")
	check(menu.get_node("MapCard").get_theme_stylebox("panel") is StyleBoxEmpty and sheet.get_global_rect()==menu.get_node("MapCard").get_global_rect(),"map has no frame or gutter")
	inspect_floor("Crystal Cave")
	var start_names := names_on_paper()
	check("Crystal Cave" in start_names and "Spawn Meadow & Forest" not in start_names and "Rat Warren" not in start_names, "only the current cave appears on the chart")
	if not reopen:
		check("Collapse Hall" in start_names and "Geode Pocket" not in start_names and "Underground Lake" not in start_names and "Vault Sanctum" not in start_names, "only the chamber visited at spawn appears")
	report()
	var first := counts()
	if reopen:
		check(first[0]==before[0] and first[1]>=before[1] and first[2]==before[2],"surface, crystal and warren survive a full restart")
		await photo("reopened")
		if not compare.is_empty(): await edge_evidence()
	else:
		check(first[0]==0 and first[1] in [1,2] and first[2]==0 and first[3]==0,"no unsolicited surface or undiscovered tunnels")
	await tap(KEY_J)
	check(not hud.call("is_menu_open"),"J returns to game")
	var pocket:=hud.get_node("SkyDialHud/PocketMap") as Button
	if DisplayServer.get_name() != "headless":
		var rig:=current_scene.get_node("CameraRig") as Node3D
		var measurements:=[]
		var snapshots:=[]
		paused=true
		for toggle in [true,false,true]:
			pocket.visible=toggle
			for i in 8: await RenderingServer.frame_post_draw
			measurements.append(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
			snapshots.append(rig.global_position)
		paused=false
		print("ATLAS frozen map on/off/on ",measurements," camera ",snapshots)
		check(absf(measurements[0]-measurements[1])<30 and absf(measurements[2]-measurements[1])<30 and snapshots[0]==snapshots[2],"limited pocket draw cost at same camera")
	check(pocket.is_visible_in_tree() and pocket.get_global_rect().position.x<50,"pocket chart is at top left")
	await photo("pocket")
	for down in [true,false]:
		var click:=InputEventMouseButton.new()
		click.position=pocket.get_global_rect().get_center()
		click.button_index=MOUSE_BUTTON_LEFT
		click.pressed=down
		click.button_mask=MOUSE_BUTTON_MASK_LEFT if down else 0
		root.push_input(click,true)
		await process_frame
	await wait_draw()
	check(atlas.is_visible_in_tree(),"click on pocket survey opens full Map")
	hud.call("close_menu")
	await wait_draw()
	if not reopen:
		await run_leg("move_forward",94)
		await run_leg("move_right",52)
		await run_leg("move_forward",64)
		await tap(KEY_J)
		report()
		check(below() and counts()[1]>first[1],"physical movement discovers connected crystal floor")
		await photo("first-walk")
	await go(Vector2(0,10))
	check(not below() and counts()[0]>0,"back outside with no active cave ink")
	check(not sheet.material.get_shader_parameter("has_plan") and button("Cave")==null and button("Surface")==null,"no cave layer or control on the surface")
	var surface := counts()
	if not reopen:
		await tap(KEY_J)
		await run_leg("move_left",119)
		await run_leg("move_back",76)
		await tap(KEY_J)
		check(counts()[0]>surface[0] and counts()[1]==surface[1],"surface widens without adding underground paths")
	var surface_names := names_on_paper()
	check("Spawn Meadow & Forest" in surface_names and "Crystal Cave" not in surface_names and "Collapse Hall" not in surface_names, "surface name with cave rooms hidden")
	if not reopen: check(surface_names.size()==1,"no nearby unexplored locations labeled")
	await photo("surface")
	var cam := current_scene.get_node("CameraRig")
	var radius:float=cam.get("_target_radius")
	var old:Vector2=sheet.material.get_shader_parameter("grid_span")
	for pressed in [true,false]:
		var mouse := InputEventMouseButton.new()
		mouse.position=sheet.get_global_rect().get_center()
		mouse.button_index=MOUSE_BUTTON_WHEEL_UP
		mouse.pressed=pressed
		root.push_input(mouse,true)
		await process_frame
	check(old!=sheet.material.get_shader_parameter("grid_span") and radius==cam.get("_target_radius"),"mouse wheel zooms atlas, not camera")
	var offset:Vector2=sheet.material.get_shader_parameter("grid_offset")
	var mouse_pos:=sheet.get_global_rect().get_center()
	for pressed in [true,false]:
		var click:=InputEventMouseButton.new()
		click.position=mouse_pos
		click.button_index=MOUSE_BUTTON_LEFT
		click.pressed=pressed
		click.button_mask=MOUSE_BUTTON_MASK_LEFT if pressed else 0
		root.push_input(click,true)
		if pressed:
			var drag:=InputEventMouseMotion.new()
			drag.relative=Vector2(33,16)
			drag.position=mouse_pos+drag.relative
			drag.button_mask=MOUSE_BUTTON_MASK_LEFT
			root.push_input(drag,true)
		await process_frame
	check(offset!=sheet.material.get_shader_parameter("grid_offset"),"left drag pans the atlas")
	button("Recenter").pressed.emit()
	await wait_draw()
	check(old==sheet.material.get_shader_parameter("grid_span"),"recenter restores default zoom")
	await check_windows()
	# On the surface above the warren, then physically inside the same X/Z.
	await go(Vector2(460,315))
	check(not below(),"standing above a warren is still outdoors")
	var before_warren:=counts()
	await go(Vector2(460,315),14.5,true)
	check(below() and counts()[2]>0 and before_warren[0]==counts()[0],"descending into warren dims exact same surveyed surface")
	await tap(KEY_J)
	await run_leg("move_forward",82)
	await run_leg("move_right",47)
	await run_leg("move_back",56)
	await tap(KEY_J)
	report()
	check(below() and counts()[2]>1,"second cave records its own real footsteps")
	inspect_floor("Rat Warren")
	var warren_names := names_on_paper()
	check("Rat Warren" in warren_names and "Crystal Cave" not in warren_names and "Sunken Swamp Ruins" not in warren_names, "only surveyed warren names")
	await photo("warren")
	await go(Vector2(-820,280),14.0,true)
	check(below() and counts()[3]>0,"catacombs get a third page")
	inspect_floor("Catacombs")
	check("Skeleton Catacombs" in names_on_paper(),"the active crypt has the right title")
	await photo("crypt")
	await go(Vector2(-76,-67))
	check(not below(),"surface above crystal mountain is not a tunnel")
	var ridge_names := names_on_paper()
	check("Crystal Cave Skylight Hill" in ridge_names and "Collapse Hall" not in ridge_names, "known surface areas are labeled independently")
	await photo("ridge")
	var zoom_out:=menu.get_node_or_null("MapCard/Chart/MapTools/ZoomOut") as Button
	var old_span:Vector2=sheet.material.get_shader_parameter("grid_span")
	if check(is_instance_valid(zoom_out) and zoom_out.is_visible_in_tree(),"zoom-out control ready"):
		await click_control(zoom_out)
		for i in 5:
			zoom_out.pressed.emit()
			await process_frame
		await wait_draw()
		var new_span:Vector2=sheet.material.get_shader_parameter("grid_span")
		check(old_span!=new_span,"button zoom changes scale")
	var broad_names := names_on_paper()
	check("Crystal Cave" not in broad_names and "Collapse Hall" not in broad_names and "Rat Warren" not in broad_names, "zoom-out never exposes tunnels")
	await photo("wide")
	await tap(KEY_ESCAPE)
	await tap(KEY_ESCAPE)
	await click_control(button("Dev"))
	var cave:=button("Crystal Cave Interior")
	if check(cave!=null,"Dev exposes crystal teleport"):
		cave.pressed.emit()
		await wait_draw(5)
		await tap(KEY_J)
		report()
		check(only_window("MapCard") and below() and player.global_position.z<0,"Dev cave destination is in transformed cave coordinates")
		check("Crystal Cave" in names_on_paper(),"back in Crystal Cave")
		await photo("crystal")
		await click_control(button("Surface"))
		check(not below() and not sheet.material.get_shader_parameter("has_plan") and "Crystal Cave" not in names_on_paper(),"layer toggle shows only discovered ground")
		await photo("surface-over-cave")
		await click_control(button("Cave"))
		check(below() and "Crystal Cave" in names_on_paper(),"switch back to the current cave")
		root.size=Vector2i(800,450)
		await wait_draw(7)
		check("Crystal Cave" in names_on_paper(),"compact cave map legible")
		await photo("compact-crystal")
	await tap(KEY_ESCAPE)
	check(only_window(""),"Escape exits map after teleport without resurrecting the launcher")
	# Let world streaming triggered by the last test teleport settle before quit.
	await wait_draw(120)
	if DisplayServer.get_name()!="headless": await RenderingServer.frame_post_draw
	print("ATLAS RESULT ",checks-failures,"/",checks," checks passed.")
	quit(0 if failures==0 else 1)
