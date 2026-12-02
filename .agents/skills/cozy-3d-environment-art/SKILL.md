---
name: cozy-3d-environment-art
description: "Cozy 3D environment composition, environmental storytelling, anti-pasted prop integration, terrain blending, and Godot 4 asset authoring rules for How to Live as a Slime. Use whenever designing or dressing landmarks, biomes, shorelines, or roadside vignettes."
---

# Cozy 3D Environment Art & World Integration

Use this skill alongside `godot-3d-world-building` and `level-design` whenever authoring or dressing 3D spaces in *How to Live as a Slime*.

## 1. Core Design Philosophy (Cozy Sandbox Identity)
- **Zero forced objectives:** Never design progression gates, locked quest doors, or "clearable" checklists. Every spot exists as an inviting, tactile physics toy, resting nook, or atmospheric landmark to wander into at the player's own pace.
- **Macro -> Meso -> Micro Layering:**
  1. **Macro (Terrain & Ground Shader):** Grade gentle landing terraces/bowls in `world_landmarks.gd`, clear grass/tree scatter via exclusions, and blend matching ground textures (wet sand, travertine, terracotta earth, moss, rutted dirt) in `terrain.gdshader` using vertex varyings ONLY (zero procedural noise in `fragment()`).
  2. **Meso (Anchors & Architecture):** Build silhouettes from real `.gltf`/`.glb` architecture, ruined masonry, watercraft, wagons, pines, and sculpted `CavePropFX.spawn_fractured_boulder` crags — NEVER bare `BoxMesh`/`CylinderMesh` greybox primitives.
  3. **Micro (Storytelling & Life):** Ground every anchor with perimeter pebbles (`Pebble_Round_1.gltf`), stepping stones (`RockPath_Round_Wide.gltf`), ferns/flowers/grasses, fallen bark logs (`CavePropFX.spawn_bark_fallen_log`), rippling `CavePropFX.make_cave_water_mat` water pools, and `CavePropFX.attach_torch_fire` flame VFX.

## 2. Anti-"Pasted Prop" Checklist
- **Match ground biomes:** Every structure or pool must sit on shaded soil/stone/sand rather than uniform raw bright-green grass.
- **Verify real asset silhouettes before bulk use:** Inspect newly referenced `.gltf`/`.glb` files visually early; never assume an asset looks organic without checking (e.g., avoid stylized block-cylinder rocks on realistic beaches or mesas).
- **Respect prop clearance footprints:** Before placing scatter foliage, trees, stones, or props around a center, run explicit distance guards against wagons, docks, arches, campfires, and paths so tree trunks never pierce wagon beds and bushes/flowers don't clip through furniture or driftwood.
- **Ground on uneven terrain:** Sink tree roots (`-0.25m` to `-0.30m`) and perimeter rocks (`-0.12m` to `-0.18m`) slightly below `sample_height()` on coarse outer grid cells; check sloped beach water levels (`+0.20m`–`+0.24m`) so pools sit cleanly above sand triangles.
- **Use feathered organic shorelines:** Subdivide pool geometry with sinusoidal radial modulation + vertex alpha edge feathering rather than sharp flat cylinders.

## 3. Slime Engine Metrics & Performance Invariants
- **Slime Clearance Rule:** Outer soft envelope `R ~ 2.0m`, rigid inner Core Sphere `R_core = 0.36m` (diameter `0.72m` at scale `1.0`). Squeeze arches, shipwreck hull gaps, and stone crevices should offer `1.2m`–`2.2m` openings for playful deformation (`< 0.72m` blocks passage).
- **Collision Contract:** Solid landmark & prop colliders belong on `LAYER_OBSTACLES (4)` inside a dedicated `StaticBody3D` or `CavePropFX` helper.
- **Lighting Budget (CPU/Forward Mobile friendly):** All local `OmniLight3D`s MUST set `shadow_enabled = false`, `distance_fade_enabled = true` (`distance_fade_begin = 48.0`, `distance_fade_length = 16.0`), and keep `PROP_VIS_END` culling enabled on scattered meshes.
