# Code map for agents

Start with the row that matches the task. Open the owning scene or script first, then follow its scene references, exported resources, and callers as needed. This is the source map for the Godot 4.6 C# project.

| Task | Start here |
| --- | --- |
| Startup and scene loading | [project.godot](../project.godot) starts at [main_menu.tscn](../main_menu/main_menu.tscn). [MainMenu.cs](../main_menu/MainMenu.cs) loads [main.tscn](../scenes/main.tscn). |
| Slime movement, collision, jumping, and squeezing | [SlimeMotor.cs](../scripts/SlimeMotor.cs) for movement and collision, [SlimeShapeModel.cs](../scripts/SlimeShapeModel.cs) for body shape, and [slime_tuning.tres](../resources/slime_tuning.tres) for tuning. |
| Splitting, merging, clone behavior, and slime rendering | [Slime.cs](../scripts/Slime.cs) for behavior. [slime.tscn](../scenes/slime.tscn) binds the script and [slime.gdshader](../shaders/slime.gdshader). For deformation changes, inspect [SlimeShapeModel.cs](../scripts/SlimeShapeModel.cs) too. |
| Food, props, wildlife, NPCs, and mobs | [SlimeProps.cs](../scripts/SlimeProps.cs) for props, [WorldEcosystem.cs](../scripts/WorldEcosystem.cs) for world actors, and [LivingActor.cs](../scripts/LivingActor.cs) and [actor resources](../resources/actors) for actor behavior and data. |
| Terrain, biomes, and named regions | [terrain.tscn](../terrain/terrain.tscn) and [TerrainScene.cs](../terrain/TerrainScene.cs) for terrain. Look in [regions](../regions) for a named region's scene, script, and profile where present. |
| Cave layout, baking, water, and atmosphere | [cave.tscn](../terrain/cave/cave.tscn) and [CaveSystem.cs](../terrain/CaveSystem.cs) for runtime. Start with [cave_layout.tres](../terrain/cave/cave_layout.tres) and [BakeCave.cs](../tools/BakeCave.cs) for layout and baking, and [CaveAtmosphere.cs](../scripts/CaveAtmosphere.cs) for atmosphere. |
| Camera, HUD, settings, and controls | [OrbitCamera.cs](../scripts/OrbitCamera.cs), [SlimeHud.cs](../scripts/SlimeHud.cs), [SlimeSettings.cs](../autoload/SlimeSettings.cs), and the input actions in [project.godot](../project.godot). |
| Time, weather, and ambient music | [WorldTimeWeather.cs](../scripts/WorldTimeWeather.cs), [weather profile](../resources/default_weather_profile.tres), and [AmbientBgm.cs](../scripts/AmbientBgm.cs). |

The [architecture notes](architecture) describe the GDScript version before the C# migration. Read the relevant note for design context when needed. Verify paths, symbols, and behavior against the current scenes and C# source.
