shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_lambert_wrap;

global uniform float u_wind_strength;
global uniform float u_weather_wetness;

uniform sampler2D leaf_texture : source_color, filter_linear_mipmap;
uniform float alpha_scissor : hint_range(0.1, 0.9) = 0.42;
uniform vec3 leaf_tint : source_color = vec3(1.0, 1.0, 1.0);
uniform float wind_amp : hint_range(0.0, 0.4) = 0.075;
uniform vec2 u_webwood_center = vec2(-410.0, 480.0);

varying vec3 v_sky_up_view;
varying float v_webwood_w;

void vertex() {
	vec3 world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    // Shared wind-front direction with grass; keep trunks and branch bases fixed.
    const vec2 wind_dir = vec2(0.85, 0.5268);
    float wind = clamp(u_wind_strength, 0.0, 1.0);
    float h_mask = clamp((VERTEX.y - 1.2) * 0.28, 0.0, 1.0);
    float phase = TIME * 1.24 - dot(MODEL_MATRIX[3].xz, wind_dir) * 0.33;
    float gust = 0.48 + 0.52 * smoothstep(-0.28, 0.88, sin(phase));
    float ripple = sin(TIME * 2.79 + dot(world_pos.xz, wind_dir) * 0.42 + world_pos.y * 0.24);
    float sway = wind_amp * h_mask * ((0.41 + 2.06 * wind) * gust + ripple * (0.22 + 0.25 * wind));
    float local_scale = inversesqrt(max(dot(MODEL_MATRIX[0].xz, MODEL_MATRIX[0].xz), 0.0001));
    vec2 local_wind = vec2(dot(wind_dir, MODEL_MATRIX[0].xz), dot(wind_dir, MODEL_MATRIX[2].xz)) * local_scale;
    VERTEX.xz += local_wind * sway;
	v_sky_up_view = VIEW_MATRIX[1].xyz;
	v_webwood_w = 1.0 - smoothstep(95.0, 180.0, length(world_pos.xz - u_webwood_center));
}

void fragment() {
	vec4 tex = texture(leaf_texture, UV);
	ALPHA = tex.a;
	ALPHA_SCISSOR_THRESHOLD = alpha_scissor;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	// Soften harsh leaf-card normals toward sky up for Ghibli canopy volume shading
	NORMAL = normalize(mix(NORMAL, v_sky_up_view, 0.36));

	vec3 base_col = tex.rgb * leaf_tint;
	vec3 canopy_col = base_col * vec3(0.28, 0.40, 0.44);
	ALBEDO = mix(base_col, canopy_col, v_webwood_w * 0.92) * mix(1.0, 0.88, u_weather_wetness);
	ROUGHNESS = mix(0.85, 0.50, u_weather_wetness);
	SPECULAR = mix(0.06, 0.20, u_weather_wetness);
	METALLIC = 0.0;
}
