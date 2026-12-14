extends SceneTree
## Exercise Play, the reparented loading overlay and the playable scene with isolated saves.
## Run with a fresh APPDATA directory named slime-load-qa-<id>. Pass -- --out=<dir>
## to save real viewport frames, --reduced / --recovery to test alternate paths,
## --small to exercise a non-16:9 resizable window, or --tour to simulate a slow resource
## request for one complete route plus wraparound.
const ROUTE := [12, 18, 16, 3, 8, 7, 5, 9, 2, 4, 1, 10, 11, 13, 14, 15, 17, 19, 20]
var failures := 0
var reduced := false
var recovery := false
var tour := false
var small := false
var out := ""
var scene_images: Array[int] = []
var previous_id := 0
var saw_fade := false
var saw_handoff := false
var retained_overlay := true
var saw_paused_photo := false
var saw_paused_switch := false
var static_motion := true
var geometry_ok := true
var started := 0
var scene_names := {}
var proofs := 0
var last_change := 0
var interval_ok := true

func _initialize() -> void:
	call_deferred("run")

func check(ok: bool, description: String) -> bool:
	print("LOAD QA ", "PASS " if ok else "FAIL ", description)
	if not ok:
		failures += 1
	return ok

func activate(button: Button) -> void:
	button.grab_focus()
	for down in [true, false]:
		var event := InputEventAction.new()
		event.action = "ui_accept"
		event.pressed = down
		root.push_input(event, true)

func check_recovery(menu: Node, play: Button, overlay: Control) -> Button:
	var original: String = menu.get("game_scene_path")
	var retry := overlay.find_child("RetryLoad", true, false) as Button
	var back := overlay.find_child("BackFromLoad", true, false) as Button
	menu.set("game_scene_path", "res://tools/__intentionally_missing_sky_dial_test_world.tscn")
	for attempt in range(2):
		activate(play)
		var deadline := Time.get_ticks_msec() + 12000
		while Time.get_ticks_msec() < deadline and not retry.is_visible_in_tree():
			await process_frame
		if not check(retry.has_focus() and back.is_visible_in_tree(), "failed resource offers Retry and Back"):
			return null
		check(not overlay.get_node("Scenery").is_processing(), "failure stops slideshow")
		if attempt == 0:
			await process_frame
			activate(back)
			check(not overlay.visible and play.has_focus(), "Back restores the title and Play focus")
			check(overlay.get_node("Scenery/Incoming").texture == null, "Back clears incoming image")
			await process_frame
	menu.set("game_scene_path", original)
	return retry

func capture(name: String) -> void:
	if out.is_empty():
		return
	var image := root.get_texture().get_image()
	if check(image != null and image.save_png(out.path_join(name + ".png")) == OK, "viewport " + name):
		proofs += 1

func observe(overlay: Control, carrier: CanvasLayer) -> void:
	var a := overlay.get_node("Scenery/Current") as TextureRect
	var b := overlay.get_node("Scenery/Incoming") as TextureRect
	var label := overlay.get_node("Center/VBox/StatusLabel") as Label
	var bar := overlay.get_node("Center/VBox/ProgressBar") as ProgressBar
	if a.texture == null:
		check(false, "missing active slide")
		return
	scene_names[label.text] = true
	var w := overlay.size.x
	var h := overlay.size.y
	var r := label.get_global_rect()
	geometry_ok = geometry_ok and a.size.is_equal_approx(overlay.size) and b.size.is_equal_approx(overlay.size)
	geometry_ok = geometry_ok and r.position.y > 0.65*h and r.end.y <= h and r.position.x >= 0 and r.end.x <= w
	geometry_ok = geometry_ok and (not bar.visible or bar.get_global_rect().end.y < h)
	static_motion = static_motion and b.texture == null and b.self_modulate.a == 0 and not a.get_parent().is_processing()
	if carrier != null:
		saw_paused_photo = saw_paused_photo or (paused and a.is_visible_in_tree())
	var alpha := b.self_modulate.a
	if not saw_fade and b.texture != null and alpha > 0.12 and alpha < 0.88:
		saw_fade = true
		capture("Slime - Crossfade")
	var texture_id := a.texture.get_instance_id()
	if texture_id == previous_id:
		return
	saw_paused_switch = saw_paused_switch or (previous_id != 0 and carrier != null and paused)
	if previous_id != 0 and Time.get_ticks_msec() - last_change < 4000:
		interval_ok = false
	last_change = Time.get_ticks_msec()
	previous_id = texture_id
	scene_images.append(hash(a.texture.get_image().get_data()))
	var number: int = ROUTE[(scene_images.size()-1) % ROUTE.size()]
	print("LOAD QA slide ", number, " +", Time.get_ticks_msec() - started, " ms, world=", carrier != null, " phase=", label.text)
	if scene_images.size() <= (2 if small else 5):
		capture("Slime - %02d - %02d" % [scene_images.size(), number])

func verify_route() -> void:
	# Load reference captures only after the world is ready, so checks do not affect live progression.
	var order_ok := true
	for i in range(scene_images.size()):
		var path := "res://main_menu/art/loading_scenery/%02d.webp" % ROUTE[i % ROUTE.size()]
		var expected := ResourceLoader.load(path, "Texture2D", ResourceLoader.CACHE_MODE_IGNORE) as Texture2D
		if expected == null or hash(expected.get_image().get_data()) != scene_images[i]:
			print("LOAD QA mismatch position ", i+1, " expected ", path)
			order_ok = false
	check(order_ok and not scene_images.is_empty(), "displayed texture pixels match curated in-game images in order")

func run() -> void:
	if not "slime-load-qa-" in OS.get_user_data_dir().to_lower() or DisplayServer.get_name() == "headless":
		push_error("Use the native renderer and an isolated APPDATA named slime-load-qa-<id>.")
		quit(2)
		return
	for arg in OS.get_cmdline_user_args():
		if arg == "--reduced": reduced = true
		if arg == "--recovery": recovery = true
		if arg == "--tour": tour = true
		if arg == "--small": small = true
		if arg.begins_with("--out="): out = arg.trim_prefix("--out=")
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var menu := current_scene
	var settings := root.get_node("SettingsManager")
	settings.call("set_value", "accessibility", "reduce_motion", reduced, false)
	await process_frame
	if small:
		root.size = Vector2i(1074, 694)
		await process_frame
		await RenderingServer.frame_post_draw
		check(root.size == Vector2i(1074, 694), "1074 x 694 desktop window")
	var play := menu.get("play_btn") as Button
	var overlay := menu.get_node("LoadingOverlay") as Control
	var title := menu.get_node("TitleLandscape/TrailMotion") as VideoStreamPlayer
	var action := play
	if recovery:
		action = await check_recovery(menu, play, overlay)
		if action == null:
			quit(1)
			return
	check(action.is_visible_in_tree() and action.has_focus(), "production Play or Retry is visible and focused")
	check(overlay.find_children("*", "VideoStreamPlayer", true, false).is_empty(), "no movie in the loading overlay")
	started = Time.get_ticks_msec()
	activate(action)
	if not check(overlay.is_visible_in_tree(), "real menu activation shows the loading overlay"):
		quit(1)
		return
	check(title.paused or not title.is_playing(), "title movie is paused or stopped")
	var bar := overlay.get_node("Center/VBox/ProgressBar") as ProgressBar
	check(bar.indeterminate and bar.value == 0, "initial progress has no fake value")
	var waiting_for_tour := tour and not reduced
	if waiting_for_tour:
		# Only suspend the resource poller in this stress test. Neither the slideshow nor production
		# loading uses a synthetic timer or waits for a picture to complete.
		menu.set_process(false)
	var deadline := started + (295000 if tour else 205000)
	while Time.get_ticks_msec() < deadline:
		await RenderingServer.frame_post_draw
		var carrier := root.get_node_or_null("WorldReadinessOverlay") as CanvasLayer
		if not is_instance_valid(overlay):
			break
		if carrier != null:
			saw_handoff = true
			retained_overlay = retained_overlay and carrier.get_node_or_null("LoadingOverlay") == overlay
		if overlay.is_visible_in_tree():
			observe(overlay, carrier)
		if waiting_for_tour and is_instance_valid(menu):
			if scene_images.size() == ROUTE.size()+1 or Time.get_ticks_msec() > started+118000:
				check(scene_images.size() == ROUTE.size()+1, "all 19 images and first wraparound in one tour")
				waiting_for_tour = false
				menu.set_process(true)
	check(saw_handoff and retained_overlay, "same overlay is reparented to the world")
	check(saw_paused_photo, "photograph stays visible while the world is paused")
	check(geometry_ok, "full-bleed images, bottom caption and bar inside the viewport")
	check(scene_names.size() > 4, "actual changing world phases are painted")
	check(current_scene != null and current_scene.scene_file_path == "res://scenes/main.tscn" and current_scene.has_node("Slime") and not paused, "playable world reached and unpaused")
	check(root.get_node_or_null("WorldReadinessOverlay") == null and not is_instance_valid(overlay), "carrier and overlay are freed")
	if reduced:
		check(static_motion and scene_images.size() == 1, "reduced motion holds one image and schedules no fades")
	else:
		check(saw_fade and saw_paused_switch and scene_images.size() >= 2, "real crossfade and photo change after world transfer")
	check(interval_ok, "no rapid cuts after a stalled frame")
	var uncached := true
	for capture_id in ROUTE:
		var path := "res://main_menu/art/loading_scenery/%02d.webp" % capture_id
		uncached = uncached and not ResourceLoader.has_cached(path)
	check(uncached, "photos are not pinned in the Godot resource cache")
	verify_route()
	# Exit through the game's normal route instead of shutting down on the first world draw.
	await process_frame
	if current_scene != null and current_scene.has_node("HudLayer/Hud"):
		var hud := current_scene.get_node("HudLayer/Hud")
		hud.call("_on_exit_pressed")
		await scene_changed
		await process_frame
		await RenderingServer.frame_post_draw
		check(current_scene.scene_file_path == "res://main_menu/main_menu.tscn" and not current_scene.get_node("LoadingOverlay").visible, "return to the title leaves no stale loading screen")
		var restored := current_scene.get_node("TitleLandscape/TrailMotion") as VideoStreamPlayer
		check(restored.is_playing() != reduced, "title movie follows the original motion preference after returning")
	print("LOAD QA finished ", {"errors": failures, "slides": scene_images.size(), "phases": scene_names.size(), "screenshots": proofs})
	quit(1 if failures else 0)
