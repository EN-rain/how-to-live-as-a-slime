extends SceneTree
## Headless preset/override matrix. Always use an isolated profile. Exercise
## the real settings manager, including lights added after scene activation.
var examined:=0
var errors:=[]

func _initialize() -> void:
	call_deferred("test")

func check(ok:bool,which:String) -> void:
	examined+=1
	if not ok:errors.append(which)

func test() -> void:
	if not OS.get_user_data_dir().to_lower().contains("slime-life-qa-"):
		push_error("Use an isolated profile under slime-life-qa-*.")
		quit(2)
		return
	var config=root.get_node("SettingsManager")
	var scene:=Node3D.new()
	var sun:=DirectionalLight3D.new()
	sun.name="Sun"
	var inside:=SpotLight3D.new()
	inside.name="SkylightKeySpot"
	inside.shadow_enabled=true
	var extra:=SpotLight3D.new()
	extra.name="UnrelatedSpot"
	extra.shadow_enabled=true
	scene.add_child(sun)
	scene.add_child(inside)
	scene.add_child(extra)
	root.add_child(scene)
	current_scene=scene
	config.set_quality_preset(0,false)
	var vault:=SpotLight3D.new()
	vault.name="RatVaultSkylightSpot"
	vault.shadow_enabled=true
	scene.add_child(vault)
	check(!vault.shadow_enabled and !inside.shadow_enabled and !sun.shadow_enabled,"preloaded and late-added skylights on Low")
	for preset in [0,1,2,3,0]:
		config.set_quality_preset(preset,false)
		for manual in [-1,0,1,2,3]:
			if manual>=0:config.set_value("graphics","shadow_quality",manual,false)
			var enabled:bool=(preset>0 if manual==-1 else (manual>0 and not (preset==0 and manual==1)))
			check(extra.shadow_enabled,"unrelated spotlight")
			check(inside.shadow_enabled==enabled and vault.shadow_enabled==enabled,"skylights %d %d"%[preset,manual])
			check(sun.shadow_enabled==enabled,"sun %d %d"%[preset,manual])
			if manual<0 and preset==2:
				check(sun.directional_shadow_max_distance==120. and sun.directional_shadow_mode==1,"High range and split")
	print("SHADOW POLICY RESULT ",examined-errors.size(),"/",examined," errors ",errors)
	quit(1 if errors else 0)
