extends SceneTree
## Uses production entry scene and controls. Run only with fresh isolated APPDATA.
var fails := 0
var output := ""
var hud: Control
var player: Node3D
var sky: Node
var boot_begin := -1
var paints := 0
var previous_paint := -1
var largest_paint_gap := 0
var stage_picture_saved := false
var saw_boot_carrier := false

func on_boot_draw() -> void:
	if boot_begin < 0: return
	var now := Time.get_ticks_msec()
	if previous_paint >= 0: largest_paint_gap = maxi(largest_paint_gap, now - previous_paint)
	previous_paint = now
	paints += 1
	var carrier := root.get_node_or_null("WorldReadinessOverlay") as CanvasLayer
	if carrier == null: return
	saw_boot_carrier = true
	if stage_picture_saved or output.is_empty() or not carrier.visible: return
	var label := carrier.get_node_or_null("LoadingOverlay/Center/VBox/StatusLabel") as Label
	if label == null or not ("land" in label.text or "crystal cave shell" in label.text or "meadows" in label.text): return
	var frame := root.get_texture().get_image()
	stage_picture_saved = frame != null and frame.save_png(output.path_join("Slime - Sky Dial real terrain loading.png")) == OK
	check(stage_picture_saved, "native proof during real terrain work: " + label.text)

func _initialize() -> void:
	call_deferred("run")

func check(ok: bool, description: String) -> bool:
	print("SKY DIAL ", "PASS " if ok else "FAIL ", description)
	if not ok: fails += 1
	return ok

func settle(frames := 4) -> void:
	for i in frames: await process_frame

func until(predicate: Callable, sec := 4.0) -> bool:
	var end := Time.get_ticks_msec() + int(sec * 1000)
	while Time.get_ticks_msec() < end:
		if predicate.call(): return true
		await process_frame
	return bool(predicate.call())

func photo(name: String) -> void:
	if output.is_empty() or DisplayServer.get_name() == "headless": return
	for i in 3: await RenderingServer.frame_post_draw
	var picture := root.get_texture().get_image()
	check(picture != null and picture.save_png(output.path_join(name + ".png")) == OK, "native capture: " + name)

func button_with(root_node: Node, text: String) -> Button:
	for candidate in root_node.find_children("*", "Button", true, false):
		if candidate.is_visible_in_tree() and (candidate.text == text or candidate.text.begins_with(text + "\n")):
			return candidate
	return null

func tap(key: Key) -> void:
	var event := InputEventKey.new()
	event.keycode = key
	event.physical_keycode = key
	event.pressed = true
	Input.parse_input_event(event)
	await process_frame
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	await process_frame

func palette_panel(control: PanelContainer) -> bool:
	var skin := control.get_theme_stylebox("panel") as StyleBoxTexture
	return skin != null and skin.texture.resource_path.ends_with("sky_dial/notebook.png")

func single_settings_row(sheet: PanelContainer) -> bool:
	var tabs := sheet.find_child("TabBar", true, false) as GridContainer
	var strip := sheet.find_child("SettingsSingleRowTabs", true, false) as ScrollContainer
	if tabs == null or strip == null or tabs.get_child_count() != 6 or tabs.columns != 6: return false
	var row_y: float = tabs.get_child(0).get_global_rect().position.y
	for tab in tabs.get_children():
		var rect: Rect2 = tab.get_global_rect()
		if absf(rect.position.y - row_y) > 1 or not strip.get_global_rect().grow(1).encloses(rect): return false
	return true

func production_mesh_stamp(path: String) -> Array:
	var actor := current_scene.get_node_or_null(path) as MeshInstance3D
	if actor == null or actor.mesh == null or actor.mesh.get_surface_count() == 0: return []
	var arrays := actor.mesh.surface_get_arrays(0)
	return [hash(arrays[Mesh.ARRAY_VERTEX]), hash(arrays[Mesh.ARRAY_INDEX]), actor.mesh.get_surface_count()]

func grass_instances() -> int:
	var count := 0
	for child in current_scene.get_node("TerrainScene/Grass").find_children("*", "MultiMeshInstance3D", true, false):
		if child.multimesh != null: count += child.multimesh.instance_count
	return count

func check_hud(size_name: String) -> void:
	var overlay := hud.get_node("SkyDialHud") as Control
	var location := overlay.get_node("PaintedLocationSign") as Control
	var place := location.find_child("PlaceName", true, false) as Label
	var clock := overlay.get_node("SkyTime") as Label
	var weather := overlay.get_node("SkyWeather") as Label
	var pocket := overlay.get_node("PocketMap") as Button
	var gear := hud.get_node("SettingsIconButton") as Button
	var viewport_rect := root.get_visible_rect()
	var center_keep_clear := Rect2(viewport_rect.size * Vector2(.25, .26), viewport_rect.size * Vector2(.5, .52))
	for c in [location, place, clock, weather, pocket, gear, overlay.get_node("SkyCrescent")]:
		check(viewport_rect.encloses(c.get_global_rect()) and not c.get_global_rect().intersects(center_keep_clear),
			size_name + " fits and leaves center clear: " + c.name)
	for label in [place, clock, weather]:
		var label_size: Vector2 = label.get_theme_font("font").get_string_size(label.text, HORIZONTAL_ALIGNMENT_LEFT, -1, label.get_theme_font_size("font_size"))
		check(label_size.x <= label.size.x + .1, size_name + " no clipped live text: " + label.text)
	check(not overlay.has_node("PaintedJumpHint") and not overlay.has_node("CornerKeyHints"),
		size_name + " movement and jump key chips have been removed")
	check(absf(place.get_global_rect().get_center().x - viewport_rect.get_center().x) <= 1.0
		and location.position.y > 0 and location.get_global_rect().end.y < viewport_rect.size.y * .22
		and not location.get_global_rect().intersects(pocket.get_global_rect())
		and not location.get_global_rect().intersects(overlay.get_node("SkyCrescent").get_global_rect()),
		size_name + " area title centered at top, clear of both atlas and clock")
	var toast := hud.find_child("WorldToast", true, false) as Control
	if toast != null and toast.is_visible_in_tree():
		check(not toast.get_global_rect().intersects(pocket.get_global_rect()), size_name + " atlas stays clear of world notices")

func run() -> void:
	if not OS.get_user_data_dir().to_lower().contains("slime-sky-qa-"):
		push_error("Refused to run against the standard user data directory")
		quit(2)
		return
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--out="): output = arg.trim_prefix("--out=")
	if not output.is_empty(): DirAccess.make_dir_recursive_absolute(output)
	print("SKY DIAL isolated profile active: ", OS.get_user_data_dir())
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	root.mode = Window.MODE_WINDOWED
	root.size = Vector2i(1280, 720)
	await settle()
	var menu := current_scene
	var guide_button := menu.find_child("GuideButton", true, false) as Button
	var guide := menu.find_child("GuideCard", true, false) as PanelContainer
	var settings_button := menu.find_child("SettingsButton", true, false) as Button
	var title_settings := menu.find_child("SettingsCard", true, false) as PanelContainer
	var credits_button := menu.find_child("CreditsButton", true, false) as Button
	guide_button.pressed.emit()
	await settle()
	check(guide.is_visible_in_tree() and palette_panel(guide) and root.get_visible_rect().encloses(guide.get_global_rect()), "real Start → How to Play styled and fully visible")
	check(root.gui_get_focus_owner() == guide.find_child("CloseGuideButton", true, false), "guide keeps existing close-button focus")
	(guide.find_child("CloseGuideButton", true, false) as Button).pressed.emit()
	settings_button.pressed.emit()
	await settle()
	var settings_frame := title_settings.get_theme_stylebox("panel") as StyleBoxTexture
	check(title_settings.is_visible_in_tree() and settings_frame != null and settings_frame.get_texture_margin(SIDE_LEFT) == 30.0 and settings_frame.get_texture_margin(SIDE_RIGHT) == 48.0, "title Settings has a refined hand-painted notebook frame and remains interactive")
	var form := title_settings.get_node("VBox/Scroll/Pages/DisplayTab") as Control
	var sample := form.find_child("UiScaleSlider", true, false) as HSlider
	var opts := form.find_child("WinModeOpt", true, false) as OptionButton
	var close_settings := title_settings.find_child("CloseSettingsButton", true, false) as Button
	check(title_settings.size.x <= 780 and sample.size.x <= 250 and absf(opts.position.x - sample.position.x) <= 1.5
		and close_settings.get_parent().name == "BottomRow" and close_settings.has_focus(),
		"desktop Settings is compact with aligned controls, a measured slider and focused footer Close")
	check(single_settings_row(title_settings), "native width shows all six Settings tabs on one row")
	await photo("Slime - Sky Dial title settings")
	var settings := root.get_node("SettingsManager")
	var tabs := title_settings.find_child("TabBar", true, false) as GridContainer
	var pages := title_settings.get_node("VBox/Scroll/Pages") as VBoxContainer
	var section := title_settings.get_node("VBox/SettingsActiveSection") as Label
	for i in tabs.get_child_count():
		var tab := tabs.get_child(i) as Button
		tab.pressed.emit()
		await settle(1)
		check(section.text == tab.text and (pages.get_child(i) as Control).visible, "desktop Settings retains " + tab.text)
	(tabs.get_child(2) as Button).pressed.emit()
	var master := (pages.get_child(2) as Control).find_child("MasterSlider", true, false) as HSlider
	master.value = 60
	check(is_equal_approx(float(settings.call("get_value", "audio", "master_volume", 0)), 60.0), "existing title Audio control modifies the real setting at its 5-point step")
	(title_settings.find_child("ResetTabButton", true, false) as Button).pressed.emit()
	check(is_equal_approx(float(settings.call("get_value", "audio", "master_volume", 0)), 85.0), "Reset Current Tab restores the actual audio default")
	(tabs.get_child(0) as Button).pressed.emit()
	root.size = Vector2i(1024, 640)
	settings.call("set_value", "accessibility", "text_scale", 1.25, false)
	await settle(6)
	check(root.get_visible_rect().encloses(title_settings.get_global_rect())
		and single_settings_row(title_settings)
		and close_settings.is_visible_in_tree(), "1024x640 at 125 percent keeps all six readable tabs on one line and Close visible")
	await photo("Slime - Sky Dial compact settings at 125 percent")
	root.size = Vector2i(660, 520)
	await settle(5)
	var tab_strip := title_settings.find_child("SettingsSingleRowTabs", true, false) as ScrollContainer
	var final_tab := tabs.get_child(5) as Button
	final_tab.grab_focus()
	await settle(5)
	var tab_view := tab_strip.get_global_rect()
	var last_rect := final_tab.get_global_rect()
	var overflow := tabs.size.x > tab_strip.size.x + .5
	print("SKY DIAL compact tabs actual viewport: ", root.size, " logical: ", root.get_visible_rect().size,
		" strip: ", tab_strip.size, " six tabs: ", tabs.size, " scroll: ", tab_strip.scroll_horizontal)
	check(tabs.columns == 6 and final_tab.has_focus() and tab_view.grow(1).encloses(last_rect)
		and (not overflow or tab_strip.scroll_horizontal > 0),
		"very narrow Settings keeps a single tab line and reveals keyboard-focused Gameplay when it overflows")
	settings.call("set_value", "accessibility", "text_scale", 1.0, false)
	root.size = Vector2i(1280, 720)
	close_settings.pressed.emit()
	credits_button.pressed.emit()
	await settle()
	var credits := menu.find_child("CreditsCard", true, false) as PanelContainer
	check(credits.is_visible_in_tree() and palette_panel(credits), "existing Credits shares the paint scheme")
	(credits.find_child("CloseCreditsButton", true, false) as Button).pressed.emit()
	(menu.get_node("MainMargin/MainLayout/LeftMenu/NavButtons/Footer/QuitButton") as Button).pressed.emit()
	await settle()
	var quit_card := menu.get_node("QuitModalOverlay/Center/Card") as PanelContainer
	check(quit_card.is_visible_in_tree() and palette_panel(quit_card), "quit confirmation opens with themed card")
	(quit_card.find_child("CancelButton", true, false) as Button).pressed.emit()
	var production_game: String = menu.get("game_scene_path")
	menu.set("game_scene_path", "res://tools/__intentionally_missing_sky_dial_test_world.tscn")
	(menu.find_child("PlayButton", true, false) as Button).pressed.emit()
	await settle()
	var back := menu.find_child("BackFromLoad", true, false) as Button
	var retry_load := menu.find_child("RetryLoad", true, false) as Button
	if check(await until(func(): return back != null and retry_load != null and retry_load.has_focus() and back.is_visible_in_tree(), 8.0), "asset failure presents usable Retry and Back instead of hanging"):
		back.pressed.emit()
	check(not menu.get_node("LoadingOverlay").is_visible_in_tree(), "Back restores the title instead of retrying automatically")
	(menu.find_child("PlayButton", true, false) as Button).pressed.emit()
	check(await until(func(): return retry_load != null and retry_load.is_visible_in_tree()), "same failed scene can be requested again without stale in-flight state")
	menu.set("game_scene_path", production_game)
	boot_begin = Time.get_ticks_msec()
	if DisplayServer.get_name() != "headless": RenderingServer.frame_post_draw.connect(on_boot_draw)
	if retry_load != null: retry_load.pressed.emit()
	check(menu.get_node("LoadingOverlay/SkyDialLoadPaper").is_visible_in_tree(), "real Play shows the restored loader before transition")
	var startup_bar := menu.get_node("LoadingOverlay/Center/VBox/ProgressBar") as ProgressBar
	check(startup_bar.value == 0 and startup_bar.indeterminate, "loader begins with no artificial completion value")
	var load_started := boot_begin
	var next_trace := load_started + 5000
	while is_instance_valid(menu):
		await process_frame
		var now := Time.get_ticks_msec()
		if now >= next_trace:
			next_trace = now + 10000
			var progress: Array = []
			print("SKY DIAL loader status ", ResourceLoader.load_threaded_get_status("res://scenes/main.tscn", progress), " progress ", progress)
		if now - load_started > 110000:
			check(false, "production Play transition did not finish")
			quit(1)
			return
	if current_scene == null: await scene_changed
	check(await until(func(): return root.get_node_or_null("WorldReadinessOverlay") == null, 185), "no loader remains after the real scene becomes ready")
	var first_input_ready := Time.get_ticks_msec()
	print("SKY DIAL BOOT_METRICS", {"ready_ms": first_input_ready - boot_begin, "painted_frames": paints,
		"max_frame_gap_ms": largest_paint_gap, "saw_carrier": saw_boot_carrier,
		"sync_control": "--qa-sync-desktop-world" in OS.get_cmdline_user_args()})
	boot_begin = -1
	if RenderingServer.frame_post_draw.is_connected(on_boot_draw): RenderingServer.frame_post_draw.disconnect(on_boot_draw)
	check(not paused, "simulation is made available before the HUD is revealed")
	hud = current_scene.get_node("HudLayer/Hud") as Control
	player = current_scene.get_node("Slime") as Node3D
	sky = current_scene.get_node("WorldTimeWeather")
	var initial := Vector2(player.global_position.x, player.global_position.z)
	var began_move := Time.get_ticks_msec()
	Input.action_press("move_forward")
	var observed := await until(func(): return Vector2(player.global_position.x, player.global_position.z).distance_to(initial) >= .04, 3)
	Input.action_release("move_forward")
	check(observed, "the first actual movement action after readiness moves the Slime")
	print("SKY DIAL INPUT_METRICS", {"accepted_after_button_ms": Time.get_ticks_msec() - began_move,
		"first_test_input_sent_after_ready_ms": began_move - first_input_ready})
	var terrain := current_scene.get_node("TerrainScene")
	print("SKY DIAL WORLD_GEOMETRY", {"terrain_heights":[terrain.call("sample_height", 0.0, 10.0), terrain.call("sample_height", -62.0, 54.0), terrain.call("sample_height", 590.0, 2200.0)],
		"cave":production_mesh_stamp("TerrainScene/Cave/CaveShell"),
		"grass_instances":grass_instances(), "village_children":terrain.get_node("Village").get_child_count(),
		"nearby_territories": current_scene.get_node("WorldEcosystem/TerritoryExpansion").get_child_count()})
	var dial := hud.get_node_or_null("SkyDialHud") as Control
	if not check(dial != null and hud.get_node_or_null("MobileControls") == null, "desktop HUD installed without touch-only controls"):
		quit(1)
		return
	var place := dial.find_child("PlaceName", true, false) as Label
	var clock := dial.get_node("SkyTime") as Label
	var weather := dial.get_node("SkyWeather") as Label
	var sun := dial.get_node("ClearDaySun") as TextureRect
	var sign := dial.get_node("PaintedLocationSign") as Control
	check(await until(func(): return "Crystal Cave" in place.text and not clock.text.is_empty() and sign.is_visible_in_tree() and sign.modulate.a > .9, 12), "fresh Play announces the cave with a live clock")
	check((dial.find_child("BiomeIllustration", true, false) as TextureRect).texture.resource_path.ends_with("waterfall.png"), "Crystal Cave matches the approved waterfall sign")
	check_hud("1280×720 cave")
	await photo("Slime - Sky Dial crystal cave")
	check(await until(func(): return not sign.visible, 12), "cave title clears after entry")
	settings.call("set_action_primary_key", "jump", KEY_B)
	check(settings.call("get_action_primary_label", "jump") == "B" and not dial.has_node("CornerKeyHints"), "jump rebind works without reviving keyboard indicators")
	settings.call("set_action_primary_key", "jump", KEY_SPACE)
	settings.call("set_action_primary_key", "move_forward", KEY_I)
	check(settings.call("get_action_primary_label", "move_forward") == "I" and not dial.has_node("CornerKeyHints"), "movement rebind works without a HUD key chip")
	settings.call("set_action_primary_key", "move_forward", KEY_W)
	await settle(5)
	check(not sign.visible, "staying in one area does not repeat its title")
	(hud.get_node("SettingsIconButton") as Button).pressed.emit()
	await settle()
	var notebook := hud.find_child("SettingsCard", true, false) as PanelContainer
	check(notebook.is_visible_in_tree() and palette_panel(notebook) and root.get_visible_rect().encloses(notebook.get_global_rect()), "real gear opens an unclipped in-game Settings notebook")
	check(button_with(notebook, "Cloudy") == null and button_with(notebook, "Dynamic") == null
		and button_with(notebook, "Reset Mobile Layout") == null and notebook.find_children("*", "HSlider", true, false).size() == 3,
		"desktop notebook has three settings sliders, no manual sky overrides or mobile layout")
	check(button_with(notebook, "Spawn Meadow") == null, "teleport is isolated from normal Settings")
	# Exercise the live sky without restoring a manual override in Settings.
	sky.call("set_weather_state", 1, 10.0)
	check(await until(func(): return weather.text == "Cloudy" and not sun.visible), "live weather text and dial follow changes")
	sky.call("set_weather_state", 0, 10.0)
	await photo("Slime - Sky Dial field notebook settings")
	await tap(KEY_ESCAPE)
	check(not notebook.is_visible_in_tree(), "Escape closes in-game Settings")
	await tap(KEY_ESCAPE)
	var dev_button := button_with(hud, "Dev")
	if dev_button != null: dev_button.pressed.emit()
	await settle()
	var meadow := button_with(hud, "Spawn Meadow")
	if check(meadow != null, "the Dev panel offers Spawn Meadow"):
		meadow.pressed.emit()
		check(await until(func(): return "Meadow" in place.text and sign.is_visible_in_tree() and sign.modulate.a > .9 and not hud.call("is_menu_open"), 12), "teleport changes area text and closes the notebook")
	root.size = Vector2i(1440, 900)
	await settle(10)
	check_hud("1440×900 surface")
	check((dial.find_child("BiomeIllustration", true, false) as TextureRect).texture.resource_path.ends_with("meadow.png"), "surface sign swaps to the illustrated meadow")
	await photo("Slime - Sky Dial meadow")
	root.size = Vector2i(960, 540)
	await settle(6)
	hud.call("show_toast", "Test notice", Color.WHITE, 1.5)
	check_hud("960×540 compact HUD")
	root.size = Vector2i(1440, 900)
	player.call("trigger_death", "Slipped into deep water")
	await settle()
	var death := hud.find_child("DeathCard", true, false) as PanelContainer
	var retry := death.find_child("BtnRetry", true, false) as Button
	check(death.is_visible_in_tree() and palette_panel(death) and root.gui_get_focus_owner() == retry, "actual death flow uses the matching panel and retains Retry focus")
	retry.pressed.emit()
	check(await until(func(): return not death.is_visible_in_tree() and not bool(player.get("is_dead"))), "Retry revives the actual Slime and restores HUD")
	print("SKY DIAL failures=", fails)
	quit(1 if fails else 0)
