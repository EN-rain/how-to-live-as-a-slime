extends SceneTree
## Godot .NET: --headless --path . --script res://tools/check_area_titles.gd
## The real field HUD, with no terrain or gameplay scene: drive its 10 Hz samples
## and display clock separately so even short boundary oscillations are repeatable.

var failures := 0
var checks := 0
var hud: Control

func _initialize() -> void:
    call_deferred("run")

func check(ok: bool, label: String) -> void:
    checks += 1
    if not ok:
        failures += 1
        push_error(label)

func sample(area: String, count: int = 1) -> void:
    for i in count:
        hud.call("ObserveArea", area, 0.1)

func advance(seconds: float) -> void:
    hud.call("AdvanceAreaTitle", seconds)

func press_destination(prefix: String) -> bool:
    hud.call("open_menu", "teleport")
    for button in hud.find_children("*", "Button", true, false):
        if button.is_visible_in_tree() and str(button.text).begins_with(prefix):
            button.pressed.emit()
            return not hud.call("is_menu_open")
    return false

func check_crest(sign: Control, place: Label, area: String, art: String) -> void:
    sample(area, 12)
    advance(0.25)
    await process_frame
    var icon := sign.find_child("BiomeIllustration", true, false) as TextureRect
    var brush := sign.find_child("SignBrush", true, false) as TextureRect
    check(sign.visible and place.text == area and icon.texture != null
        and icon.texture.resource_path == "res://assets/ui/sky_dial/" + art + ".png",
        "correct location illustration: " + area)
    check(brush.texture.resource_path.ends_with("/zone-brush.png")
        and brush.self_modulate == Color.WHITE and icon.self_modulate == Color.WHITE,
        "original painted brush and tint: " + area)
    var bounds := icon.get_global_rect()
    var font := place.get_theme_font("font")
    var line_height := font.get_height(place.get_theme_font_size("font_size"))
    var text_top := place.get_global_rect().get_center().y - line_height * 0.5
    check(absf(bounds.get_center().x - sign.get_global_rect().get_center().x) <= 1.1
        and bounds.end.y <= text_top + 1.1
        and not sign.get_global_rect().intersects(sign.get_node("../SkyCrescent").get_global_rect())
        and not sign.get_global_rect().intersects(sign.get_node("../PocketMap").get_global_rect()),
        "crest centered above type and clear of neighboring controls: " + area)

func check_teleport_titles(player: Node3D, sign: Control, place: Label) -> void:
    # Exercise the real button, teleport and menu-close handlers without a
    # running simulation. Drive the first location sample separately below.
    player.process_mode = Node.PROCESS_MODE_DISABLED
    root.add_child(player)
    var harbor := "Slimebrook Fishing Harbor"
    var crypt := "Skeleton Catacombs · Entry Vestibule"
    hud.call("ConfigureAreaTitles", true, false)
    sample(harbor, 12)
    advance(0.25)
    var leaving := sign.visible and place.text == harbor
    var arrived := press_destination("Skeleton Catacombs Interior")
    check(leaving and arrived and not sign.visible
        and player.global_position.z > 285.0 and player.global_position.z < 290.0,
        "teleport clears the old sign before drawing the arrival aisle")
    sample(crypt)
    check(sign.visible and place.text == crypt and sign.modulate.a == 0,
        "first actual zone sample starts the new title, not the button caption")
    sample("Amber Mesa Oasis", 3)
    check(place.text == crypt, "walk-in dwell still applies after teleport")
    hud.call("ConfigureAreaTitles", true, true)
    arrived = press_destination(harbor)
    sample(harbor)
    check(arrived and sign.visible and place.text == harbor and sign.modulate.a == 1,
        "rapid return by teleport honors reduced motion")
    arrived = press_destination(harbor)
    sample(harbor, 12)
    check(arrived and not sign.visible, "same-area teleport does not replay a title")
    hud.call("ConfigureAreaTitles", false, false)
    arrived = press_destination("Amber Mesa Oasis")
    sample("Amber Mesa Oasis")
    check(arrived and not sign.visible and place.text == "Amber Mesa Oasis",
        "teleport tracks the new area even with signs disabled")

func check_seeded_arrivals(player: Node3D) -> void:
    # Generate layout data only. Build each menu afterwards, as desktop boot
    # does, so its button captures this seed's actual vestibule marker.
    var builder: Node3D = load("res://scripts/DungeonCaveBuilder.cs").new()
    for layout_seed in [1, 73, 202612]:
        var layout: Dictionary = builder.call("_generate_dungeon_layout", layout_seed)
        var vestibule: Dictionary = {}
        for room in layout["rooms"]:
            if room["theme"] == "vestibule":
                vestibule = room
                break
        if vestibule.is_empty():
            check(false, "missing vestibule for seed %d" % layout_seed)
            continue
        hud = load("res://scripts/SlimeHud.cs").new()
        hud.set("slime", player)
        root.add_child(hud)
        var arrived := press_destination("Skeleton Catacombs Interior")
        var pos := player.global_position
        var offset: Vector2 = Vector2(pos.x, pos.z) - vestibule["center"]
        var inbound: Vector2 = vestibule["entry_dir"]
        var half: Vector2 = vestibule["half"]
        var depth := -offset.dot(inbound)
        check(arrived and depth > 4.0 and depth < half.y - 1.0
            and absf(offset.cross(inbound)) < 0.1 and absf(pos.y - vestibule["floor_y"]) < 1.0,
            "spawn clear of altar and centered on entry aisle for seed %d" % layout_seed)
        hud.free()
    builder.free()

func run() -> void:
    hud = load("res://scripts/SlimeHud.cs").new()
    var player = load("res://scripts/Slime.cs").new()
    hud.set("slime", player)
    root.add_child(hud)
    hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    hud.call("ConfigureAreaTitles", true, false)
    await process_frame
    var dial := hud.get_node("SkyDialHud") as Control
    var sign := dial.get_node("PaintedLocationSign") as Control
    var place := sign.find_child("PlaceName", true, false) as Label
    var cave := "Crystal Cave Interior"
    var field := "Spawn Meadow & Forest"
    check(not dial.has_node("CornerKeyHints") and not dial.has_node("MovementKeys") and not dial.has_node("JumpKey"), "no key controls")
    check(not sign.visible, "no placeholder")
    sample(cave)
    check(sign.visible and place.text == cave, "first entry appears")
    advance(0.10)
    check(sign.modulate.a > 0 and sign.modulate.a < 1, "partial fade in")
    advance(0.18)
    check(sign.modulate.a == 1, "opaque hold")
    advance(2.3)
    check(sign.modulate.a > 0 and sign.modulate.a < 1, "partial fade out")
    advance(0.5)
    check(not sign.visible, "entry fully disappears")
    sample(cave, 100)
    check(not sign.visible, "no repeat while staying")

    var stable := true
    for i in 100:
        sample(field if i % 5 != 0 else cave)
        advance(0.1)
        stable = stable and place.text == cave and not sign.visible
    check(stable, "alternating border samples must not retrigger titles")
    sample(field, 6)
    check(sign.visible and place.text == field, "stable new region")
    sample(cave, 7)
    check(place.text == field, "quick turn back suppressed")
    sample(cave, 6)
    check(place.text == cave, "real re-entry")
    hud.call("ConfigureAreaTitles", false, false)
    sample(field, 12)
    check(not sign.visible and place.text == field, "disable only the pop-up")
    hud.call("ConfigureAreaTitles", true, true)
    for area in ["Skeleton Catacombs · Barrow Descent", "Rat Warren · King's Deep Brood Hollow",
                 "Sunken Swamp Ruins · Rat Territory", "Shipwreck Cove & Tide Pools",
                 "Amber Mesa Oasis", "Slimebrook Fishing Harbor", cave]:
        sample(area, 12)
        advance(0.08)
        await process_frame
        check(sign.visible and place.text == area and sign.modulate.a == 1, "reduced motion: " + area)
        var width := place.get_theme_font("font").get_string_size(area, HORIZONTAL_ALIGNMENT_CENTER, -1, place.get_theme_font_size("font_size")).x
        check(absf(place.get_global_rect().get_center().x - dial.get_global_rect().get_center().x) <= 1.1
            and width <= place.size.x + 0.1
            and not sign.get_global_rect().intersects(dial.get_node("SkyCrescent").get_global_rect())
            and not sign.get_global_rect().intersects(dial.get_node("PocketMap").get_global_rect()), "centered, no overlap: " + area)
        advance(3.03)
        check(not sign.visible, "clears on reduced motion: " + area)
    # Exercise the same controls across changes, not just freshly built signs.
    await check_crest(sign, place, "Skeleton Crypt Entrance", "catacombs")
    await check_crest(sign, place, "Skeleton Catacombs · Entry Vestibule", "catacombs")
    await check_crest(sign, place, cave, "waterfall")
    await check_crest(sign, place, "Skeleton Catacombs · Barrow Descent", "catacombs")
    await check_crest(sign, place, "Crystal Cave Entrance", "crystal")
    await check_crest(sign, place, "Rat Warren · West Sump & Cistern", "crystal")
    await check_crest(sign, place, field, "meadow")
    check_teleport_titles(player, sign, place)
    hud.free()
    check_seeded_arrivals(player)
    # This isolated test creates one resting pose. Release its shared hull
    # after removing the only body, before the headless physics server exits.
    var model = player.get("model")
    var pose: Dictionary = model.call("_cache_entry", model.scale, model.liquid,
        model.height_ratio, model.squeeze, model.axis)
    player.free()
    pose["raw"] = null
    await process_frame
    print("AREA TITLES ", checks - failures, "/", checks, " checks passed.")
    quit(1 if failures else 0)
