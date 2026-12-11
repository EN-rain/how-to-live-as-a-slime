shader_type spatial;
render_mode skip_vertex_transform, blend_mix, depth_draw_opaque, cull_disabled, diffuse_lambert_wrap, specular_disabled;

global uniform float u_wind_strength;
global uniform float u_weather_wetness;

// One mipmapped projection per mesh, baked from the original alpha-cutout leaves and bark.
uniform sampler2DArray tree_textures : source_color, filter_linear_mipmap, repeat_disable;
uniform float alpha_scissor : hint_range(0.1, 0.9) = 0.32;
uniform float wind_amp : hint_range(0.0, 0.4) = 0.06;
uniform vec2 u_webwood_center = vec2(-410.0, 480.0);

varying vec2 v_uv;
varying float v_webwood_w;
varying vec3 v_right_view;
varying vec3 v_up_view;
varying vec3 v_fwd_view;
varying flat float v_arch;

void vertex() {
	vec3 tree_origin = MODEL_MATRIX[3].xyz;
	float sx = max(length(MODEL_MATRIX[0].xyz), 0.01);
	float sy = max(length(MODEL_MATRIX[1].xyz), 0.01);
	vec3 up_w = normalize(MODEL_MATRIX[1].xyz);

	// INSTANCE_CUSTOM encodes (archetype_idx, half_w, min_y, max_y) for merged multi-species batches
	v_arch = INSTANCE_CUSTOM.x;
	float half_w = max(INSTANCE_CUSTOM.y, 1.0);
	float min_y = INSTANCE_CUSTOM.z;
	float max_y = max(INSTANCE_CUSTOM.w, min_y + 1.0);
	float quad_x = VERTEX.x * half_w;
	float quad_y = mix(min_y, max_y, VERTEX.y);

	vec3 cam_pos = INV_VIEW_MATRIX[3].xyz;
	vec3 to_cam = cam_pos - tree_origin;
	to_cam -= up_w * dot(to_cam, up_w);
	float len_sq = dot(to_cam, to_cam);
	vec3 fwd_w = (len_sq > 1e-6) ? (to_cam * inversesqrt(len_sq)) : vec3(0.0, 0.0, 1.0);
	vec3 right_w = normalize(cross(up_w, fwd_w));

	// Gentle distant wind sway anchored at the roots (UV.y = 1 at bottom, 0 at top)
	float h_mask = clamp(1.0 - UV.y, 0.0, 1.0);
	h_mask *= h_mask;
    const vec2 wind_dir = vec2(0.85, 0.5268);
    float wind = clamp(u_wind_strength, 0.0, 1.0);
    float phase = TIME * 1.24 - dot(tree_origin.xz, wind_dir) * 0.33;
    float gust = 0.48 + 0.52 * smoothstep(-0.28, 0.88, sin(phase));
    float sway = wind_amp * (0.39 + 1.97 * wind) * h_mask * sy * gust * dot(wind_dir, right_w.xz);

	vec3 world_pos = tree_origin + right_w * (quad_x * sx + sway) + up_w * (quad_y * sy);
	VERTEX = (VIEW_MATRIX * vec4(world_pos, 1.0)).xyz;

	mat3 vrot = mat3(VIEW_MATRIX);
	v_right_view = normalize(vrot * right_w);
	v_up_view = normalize(vrot * up_w);
	v_fwd_view = normalize(vrot * fwd_w);
	NORMAL = v_fwd_view;

	// Mirror using the tree's fixed yaw, never the camera angle.
	v_uv = vec2(MODEL_MATRIX[2].x < 0.0 ? 1.0 - UV.x : UV.x, UV.y);
	v_webwood_w = 1.0 - smoothstep(95.0, 180.0, length(tree_origin.xz - u_webwood_center));
}

void fragment() {
	// Coverage belongs to the whole tree, not a repeating leaf sprite. Continuous
	// UVs also keep mip selection stable across the entire camera-facing quad.
	vec4 tree = texture(tree_textures, vec3(v_uv, v_arch));
	ALPHA = tree.a;
	ALPHA_SCISSOR_THRESHOLD = alpha_scissor;

	// Give the crown a soft volume while keeping the lighting live as the sun moves.
	float y_up = 1.0 - UV.y;
	vec2 rel = vec2((UV.x - 0.5) * 2.2, (y_up - 0.65) * 2.5);
	float z_n = sqrt(max(1.0 - dot(rel, rel), 0.08));
	vec3 sph_n = normalize(v_right_view * rel.x + v_up_view * (rel.y * 0.7 + 0.32) + v_fwd_view * z_n);
	NORMAL = normalize(mix(sph_n, v_up_view, 0.38));

	vec3 base_col = tree.rgb * mix(0.76, 1.06, smoothstep(0.0, 0.94, y_up));
	vec3 canopy_col = base_col * vec3(0.28, 0.40, 0.44);
	ALBEDO = mix(base_col, canopy_col, v_webwood_w * 0.92) * mix(1.0, 0.88, u_weather_wetness);
	ROUGHNESS = mix(0.88, 0.55, u_weather_wetness);
	METALLIC = 0.0;
}
