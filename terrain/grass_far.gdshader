shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_lambert_wrap, specular_disabled;

global uniform float u_wind_strength;
global uniform float u_weather_wetness;

group_uniforms GrassTexture;
uniform sampler2D grass_texture : source_color, filter_linear_mipmap;
uniform float alpha_scissor_threshold : hint_range(0.1, 0.9, 0.05) = 0.40;

group_uniforms GrassColors;
uniform vec3 grass_sun_color : source_color = vec3(0.32, 0.56, 0.20);
uniform vec3 grass_mid_color : source_color = vec3(0.23, 0.44, 0.15);
uniform vec3 grass_deep_color : source_color = vec3(0.15, 0.32, 0.11);
uniform vec3 tip_color : source_color = vec3(0.40, 0.60, 0.22);
uniform float macro_scale : hint_range(0.005, 0.2, 0.005) = 0.025;
uniform float roughness : hint_range(0.0, 1.0, 0.01) = 0.75;

group_uniforms GrassMap;
uniform float terrain_grass_height_scale = 1.0;
uniform sampler2D grass_map : hint_default_white, filter_linear;
uniform vec4 grass_map_bounds = vec4(-1200.0, -900.0, 2600.0, 3800.0);
uniform vec2 u_webwood_center = vec2(-410.0, 480.0);

varying vec3 v_ground_root;
varying float v_blade_height;
varying float v_grass_map_h;
varying vec3 v_tip;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void vertex() {
	vec3 world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec2 xz = world_pos.xz;

	// Terrain macro-color matching (exact 1:1 match with terrain ground shader)
	float macro_pat = value_noise(xz * macro_scale);
	float med_pat = value_noise(xz * 0.25 + vec2(5.2, -8.7));
	float canopy_blend = macro_pat * 0.70 + med_pat * 0.30;

	v_ground_root = mix(grass_deep_color, grass_mid_color, smoothstep(0.28, 0.58, canopy_blend));
	v_ground_root = mix(v_ground_root, grass_sun_color, smoothstep(0.52, 0.82, canopy_blend));

	float d_webwood = length(xz - u_webwood_center);
	float webwood_w = 1.0 - smoothstep(82.0, 178.0, d_webwood + (macro_pat - 0.5) * 18.0);
	vec3 webwood_moss = mix(vec3(0.010, 0.026, 0.014), vec3(0.024, 0.040, 0.034), smoothstep(0.25, 0.78, canopy_blend));
	v_ground_root = mix(v_ground_root, webwood_moss, webwood_w * 0.94);
	// Match the close material at the 32 m changeover. At distance the tip
	// colour can be interpolated, keeping the regional blends out of fragment().
	float edge_shift = (macro_pat - 0.5) * 18.0;
	float ruins_w = 1.0 - smoothstep(55.0, 152.0, length(xz - vec2(460.0, 387.0)) + edge_shift);
	float wolf_w = 1.0 - smoothstep(42.0, 122.0, length(xz - vec2(290.0, -240.0)) + edge_shift);
	vec3 ruins_moss = mix(vec3(0.014, 0.040, 0.015), vec3(0.038, 0.062, 0.020), smoothstep(0.25, 0.78, canopy_blend));
	vec3 wolf_heather = mix(vec3(0.020, 0.044, 0.016), vec3(0.056, 0.042, 0.018), smoothstep(0.28, 0.82, canopy_blend));
	v_ground_root = mix(v_ground_root, ruins_moss, ruins_w * 0.84);
	v_ground_root = mix(v_ground_root, wolf_heather, wolf_w * 0.78);

	// Keep alpine sedge cooler and oasis scrub more ochre at both grass LODs.
	vec2 alpine = xz - vec2(12.0, -760.0);
	vec2 oasis = xz - vec2(-920.0, -110.0);
	float pine_w = 1.0 - smoothstep(625.0, 3600.0, dot(alpine, alpine));
	float sand_w = 1.0 - smoothstep(625.0, 3600.0, dot(oasis, oasis));
	v_ground_root *= vec3(1.0) + pine_w * vec3(-0.18, -0.28, 0.18) + sand_w * vec3(0.28, -0.24, -0.16);

	vec2 gm_uv = clamp((xz - grass_map_bounds.xy) / grass_map_bounds.zw, vec2(0.0), vec2(1.0));
	vec3 gm = texture(grass_map, gm_uv).rgb;
	v_grass_map_h = gm.g * mix(1.0, 0.22, webwood_w) * mix(1.0, 1.15, ruins_w * (1.0 - webwood_w));
	vec3 tip = mix(tip_color, vec3(0.18, 0.27, 0.036), smoothstep(0.42, 0.94, v_grass_map_h));
	tip = mix(tip, tip * vec3(0.22, 0.34, 0.40) + vec3(0.008, 0.012, 0.016), webwood_w * 0.94);
	tip = mix(tip, tip * vec3(0.36, 0.52, 0.30) + vec3(0.010, 0.018, 0.008), ruins_w * 0.72);
	v_tip = mix(tip, tip * vec3(0.55, 0.48, 0.28) + vec3(0.016, 0.014, 0.008), wolf_w * 0.65);

	// Blade height fraction (0 at root, 1 at tip)
	float h = clamp(VERTEX.y * 1.35, 0.0, 1.0);
	v_blade_height = h;
	VERTEX.y *= mix(0.86, 1.16, gm.g) * mix(1.0, 0.58, webwood_w) * mix(1.0, 1.18, ruins_w * (1.0 - webwood_w)) * terrain_grass_height_scale;

	// Lightweight single-wave wind sway beyond 32m (zero slime push / zero matrix inverse)
    // A traveling wind front in world space. The local basis keeps individually
    // rotated blades aligned to the same breeze; roots stay pinned at h = 0.
    const vec2 wind_dir = vec2(0.85, 0.5268);
    float wind = clamp(u_wind_strength, 0.0, 1.0);
    float phase = TIME * 1.24 - dot(xz, wind_dir) * 0.33;
    float swell = 0.48 + 0.52 * smoothstep(-0.28, 0.88, sin(phase));
    float sway = h * h * (0.036 + 0.125 * wind) * swell;
    float local_scale = inversesqrt(max(dot(MODEL_MATRIX[0].xz, MODEL_MATRIX[0].xz), 0.0001));
    vec2 local_wind = vec2(dot(wind_dir, MODEL_MATRIX[0].xz), dot(wind_dir, MODEL_MATRIX[2].xz)) * local_scale;
    VERTEX.xz += local_wind * sway;

	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	vec4 tex = texture(grass_texture, UV);

	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}

	float tex_lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
	float ao = mix(0.55, 1.0, smoothstep(0.0, 0.45, v_blade_height));
	vec3 blade_base = v_ground_root * (0.85 + tex_lum * 0.35) * ao;
	vec3 blade_col = mix(blade_base, v_tip, smoothstep(0.32, 1.0, v_blade_height) * mix(0.28, 0.44, v_grass_map_h));

	ALBEDO = blade_col * mix(1.0, 0.86, u_weather_wetness);
	ROUGHNESS = roughness;
	METALLIC = 0.0;
}
