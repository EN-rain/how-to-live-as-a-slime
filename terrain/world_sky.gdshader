shader_type sky;

global uniform float u_time_of_day;
global uniform float u_weather_wetness;
global uniform float u_wind_strength;

float hash21(vec2 p) {
	p = fract(p * vec2(234.34, 435.345));
	p += dot(p, p + 34.23);
	return fract(p.x * p.y);
}

float noise2(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
		mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
		u.y
	);
}

vec3 lighting_sky(vec3 eye_dir) {
	vec3 dir = normalize(eye_dir);
	float up = clamp(dir.y, -1.0, 1.0);
	float horizon = pow(1.0 - clamp(abs(up), 0.0, 1.0), 3.2);

	// Orbital sun vector across the sky dome (0.25 = 06:00 sunrise, 0.50 = noon, 0.75 = sunset)
	float sun_angle = (u_time_of_day - 0.25) * 6.2831853;
	vec3 sun_dir = normalize(vec3(cos(sun_angle), sin(sun_angle), -0.52));
	vec3 moon_dir = -sun_dir;

	float sun_elev = sun_dir.y;
	float day_w = smoothstep(-0.08, 0.20, sun_elev);
	float twilight = smoothstep(-0.22, -0.02, sun_elev) * (1.0 - smoothstep(0.04, 0.26, sun_elev));
	float overcast = clamp(u_weather_wetness, 0.0, 1.0);

	// Zenith & Horizon Palette Keyframes (linear color space)
	vec3 night_top = vec3(0.008, 0.015, 0.045);
	vec3 night_hor = vec3(0.018, 0.032, 0.075);
	vec3 dawn_top  = vec3(0.20, 0.32, 0.62);
	vec3 dawn_hor  = vec3(0.95, 0.56, 0.36);
	vec3 day_top   = vec3(0.32, 0.60, 0.88);
	vec3 day_hor   = vec3(0.72, 0.84, 0.93);

	vec3 sky_top = mix(night_top, day_top, day_w);
	sky_top = mix(sky_top, dawn_top, twilight * 0.78);
	vec3 sky_hor = mix(night_hor, day_hor, day_w);
	sky_hor = mix(sky_hor, dawn_hor, twilight * 0.90);

	// Directional sunset/sunrise glow band around solar azimuth
	float sun_align = max(dot(normalize(vec3(dir.x, 0.0, dir.z)), normalize(vec3(sun_dir.x, 0.0, sun_dir.z) + vec3(1e-4))), 0.0);
	sky_hor += vec3(0.45, 0.22, 0.08) * (twilight * pow(sun_align, 3.0) * (1.0 - overcast * 0.75));

	// Darken & desaturate gracefully under overcast storm rain
	vec3 storm_top = mix(vec3(0.04, 0.055, 0.09), vec3(0.30, 0.35, 0.42), day_w);
	vec3 storm_hor = mix(vec3(0.06, 0.08, 0.12), vec3(0.44, 0.49, 0.56), day_w);
	sky_top = mix(sky_top, storm_top, overcast * 0.82);
	sky_hor = mix(sky_hor, storm_hor, overcast * 0.85);

	vec3 col = mix(sky_top, sky_hor, horizon);
	if (up < 0.0) {
		vec3 ground_col = mix(vec3(0.03, 0.04, 0.07), vec3(0.22, 0.26, 0.30), day_w);
		col = mix(sky_hor, ground_col, smoothstep(0.0, -0.25, up));
	}

	// Lightweight single-layer drifting clouds
	if (up > 0.01) {
		vec2 cloud_uv = dir.xz / (up + 0.18) * 1.45 + vec2(TIME * (0.012 + u_wind_strength * 0.035), TIME * 0.006);
		float cl_n = 0.65 * noise2(cloud_uv) + 0.35 * noise2(cloud_uv * 2.3 + vec2(4.1, -2.7));
		float cl_mask = smoothstep(mix(0.62, 0.30, overcast), mix(0.86, 0.68, overcast), cl_n) * smoothstep(0.01, 0.16, up);
		vec3 cl_day = mix(vec3(0.98, 0.99, 1.0), vec3(0.46, 0.50, 0.58), overcast * 0.85);
		cl_day = mix(cl_day, vec3(1.0, 0.74, 0.52), twilight * 0.65);
		vec3 cl_night = vec3(0.11, 0.15, 0.25);
		vec3 cl_col = mix(cl_night, cl_day, day_w);
		col = mix(col, cl_col, cl_mask * mix(0.55, 0.82, overcast));

		// Crisp pinpoint night starfield masked by daylight & storm clouds
		float star_vis = (1.0 - day_w) * (1.0 - overcast * 0.90) * smoothstep(0.06, 0.32, up);
		if (star_vis > 0.01) {
			vec2 s_uv = dir.xz / (up + 0.35) * 125.0;
			vec2 s_cell = floor(s_uv);
			vec2 s_f = fract(s_uv) - vec2(0.5);
			float s_rnd = hash21(s_cell);
			if (s_rnd > 0.962) {
				vec2 jitter = vec2(hash21(s_cell + 13.7), hash21(s_cell + 47.3)) * 0.55 - 0.275;
				float d = length(s_f - jitter);
				float dot_star = smoothstep(0.11, 0.015, d);
				float twinkle = 0.68 + 0.32 * sin(TIME * (1.8 + s_rnd * 4.0) + s_rnd * 40.0);
				col += vec3(0.84, 0.91, 1.0) * (dot_star * star_vis * twinkle * ((s_rnd - 0.962) / 0.038) * 1.15);
			}
		}
	}

	// Sun & Moon Discs (attenuated by rain clouds and horizon fade)
	float clear_sky = 1.0 - overcast * 0.88;
	float sun_dot = clamp(dot(dir, sun_dir), 0.0, 1.0);
	if (sun_dir.y > -0.05) {
		float disc = smoothstep(0.9988, 0.99945, sun_dot);
		float halo = pow(sun_dot, 36.0) * 0.45 + pow(sun_dot, 8.0) * 0.12;
		vec3 sun_col = mix(vec3(1.0, 0.58, 0.24), vec3(1.0, 0.96, 0.86), smoothstep(0.0, 0.30, sun_dir.y));
		col += sun_col * ((disc * 2.2 + halo) * clear_sky * smoothstep(-0.05, 0.06, sun_dir.y));
	}

	float moon_dot = clamp(dot(dir, moon_dir), 0.0, 1.0);
	if (moon_dir.y > -0.04) {
		float m_disc = smoothstep(0.99915, 0.99955, moon_dot);
		float m_halo = pow(moon_dot, 52.0) * 0.22;
		col += vec3(0.76, 0.86, 1.0) * ((m_disc * 1.15 + m_halo) * clear_sky * smoothstep(-0.04, 0.08, moon_dir.y));
	}

	return col;
}


/* Visible sky art. Keep this separate from the legacy IBL pass: adding texture
   to the silhouette of the clouds should not repaint the existing 3D lighting. */
vec3 painted_background(vec3 dir) {
    float y = clamp(dir.y, -1.0, 1.0);
    float u = max(y, 0.0);
    float a = (u_time_of_day - 0.25) * 6.2831853;
    vec3 sun = normalize(vec3(cos(a), sin(a), -0.52));
    float e = sun.y;
    float day = smoothstep(-0.09, 0.23, e);
    float late = 1.0 - smoothstep(0.06, 0.42, abs(e));
    float rain = clamp(u_weather_wetness, 0.0, 1.0);
    float clear = 1.0 - 0.83 * rain;

    // Sea-blue above, an ivory layer at the tree line, and a warm sun-facing shoulder.
    float air = pow(u, 0.29);
    vec3 horizon = mix(vec3(0.015, 0.027, 0.064), vec3(0.61, 0.77, 0.875), day);
    vec3 zenith = mix(vec3(0.007, 0.013, 0.043), vec3(0.105, 0.365, 0.625), day);
    float sun_az = clamp(dot(dir.xz, sun.xz) * inversesqrt(max(dot(sun.xz, sun.xz), 0.0001)), 0.0, 1.0);
    horizon = mix(horizon, vec3(0.97, 0.54, 0.39), late * (0.23 + 0.39 * sun_az) * clear);
    zenith = mix(zenith, vec3(0.18, 0.25, 0.50), 0.40 * late * clear);
    horizon = mix(horizon, mix(vec3(0.036, 0.06, 0.12), vec3(0.50, 0.59, 0.66), day), rain * 0.80);
    zenith = mix(zenith, mix(vec3(0.026, 0.033, 0.080), vec3(0.27, 0.35, 0.47), day), rain * 0.76);
    vec3 col = mix(horizon, zenith, air);

    if (y < 0.0) {
        // Match lower-hemisphere color continuously at the true horizon.
        return mix(horizon, mix(vec3(0.03, 0.04, 0.07), vec3(0.22, 0.26, 0.30), day), smoothstep(0.0, 0.25, -y));
    }

    float cover = 0.0;
    float sun_dot = clamp(dot(dir, sun), 0.0, 1.0);
    if (u > 0.006) {
        // Cloud density lives in two uneven elevation bands, instead of a scatter
        // of isolated soft circles. Sampling the horizontal direction avoids an
        // azimuth seam, and the offset cross-section is different at every heading.
        vec2 flow = vec2(0.85, 0.5268) * (0.0024 + 0.007 * clamp(u_wind_strength, 0.0, 1.0)) * TIME;
        vec2 az = dir.xz * inversesqrt(max(dot(dir.xz, dir.xz), 0.001));
        float shape = noise2(az * 2.25 + vec2(8.34, 4.21) + flow);
        float cut = noise2(az * 4.30 + vec2(15.62, -2.56) + flow * 1.38);
        float edge_detail = noise2(az * 7.4 + vec2(u * 10.0, -u * 7.3) - vec2(3.8, 5.4) + flow * 1.64);
        float base_elev = 0.052 + shape * 0.114;
        float lift = max(u - base_elev, 0.0);
        float lower_falloff = mix(0.032, 0.063, shape);
        float upper_falloff = mix(0.028, 0.107, cut);
        float vertical = (u < base_elev)
            ? smoothstep(base_elev - lower_falloff, base_elev, u)
            : (1.0 - smoothstep(0.0, upper_falloff, lift));
        float openings = smoothstep(mix(0.34, 0.11, rain), mix(0.69, 0.61, rain),
            edge_detail * 0.18 + cut * 0.64 + shape * 0.18);
        float bank = pow(vertical, 1.25) * openings;
        float softer_edge = smoothstep(0.04, 0.79, bank);
        float horizon_haze = smoothstep(0.008, 0.072, u);
        cover = softer_edge * horizon_haze;
        float top_light = smoothstep(base_elev - 0.03, base_elev + 0.07, u);
        float form = clamp(0.27 + 0.64 * top_light + 0.15 * edge_detail, 0.0, 1.0);
        vec3 belly = mix(vec3(0.030, 0.048, 0.088), vec3(0.59, 0.70, 0.80), day);
        vec3 crown = mix(vec3(0.085, 0.127, 0.198), vec3(0.991, 0.97, 0.90), day);
        crown = mix(crown, vec3(1.0, 0.78, 0.62), (0.32 + 0.37 * pow(sun_dot, 7.0)) * late * day * clear);
        crown = mix(crown, vec3(0.56, 0.63, 0.73), 0.58 * rain * day);
        belly *= 1.0 - 0.19 * rain;
        col = mix(col, mix(belly, crown, form), cover * 0.90);

        // One thin, irregular ice veil high above the lower weather band.
        if (u > 0.27 && u < 0.72 && rain < 0.82) {
            float high_center = 0.40 + shape * 0.09;
            float high_edge = noise2(az * 3.7 + vec2(u * 15.5, 7.8 - u * 18.3) - flow);
            float high_sheet = 1.0 - smoothstep(0.035, 0.14, abs(u - high_center));
            float wisp = high_sheet * smoothstep(0.55, 0.89, high_edge) * (1.0 - cover);
            col = mix(col, crown, wisp * day * clear * 0.27);
        }

        float visible = (1.0 - day) * clear * smoothstep(0.10, 0.23, u) * (1.0 - cover);
        if (visible > 0.01) {
            vec2 st = dir.xz / (u + 0.38) * 115.0;
            vec2 grid = floor(st);
            float r = hash21(grid);
            if (r > 0.966) {
                vec2 jump = (vec2(hash21(grid + 13.7), hash21(grid + 47.3)) - 0.5) * 0.56;
                float tip = 1.0 - smoothstep(0.012, 0.105, length(fract(st) - 0.5 - jump));
                float twinkle = 0.83 + 0.17 * sin(TIME * (1.2 + r * 2.0) + r * 40.0);
                col += vec3(0.79, 0.87, 1.0) * visible * tip * twinkle * mix(0.43, 1.0, (r - 0.966) / 0.034);
            }
        }
    }

    float open_sky = clear * (1.0 - cover * 0.91);
    if (e > -0.05) {
        float solar = smoothstep(0.99930, 0.99972, sun_dot) * 1.85;
        float halo = pow(sun_dot, 36.0) * 0.31 + pow(sun_dot, 8.0) * 0.06;
        vec3 gold = mix(vec3(1.0, 0.54, 0.25), vec3(1.0, 0.96, 0.85), smoothstep(0.0, 0.30, e));
        col += gold * (solar + halo) * open_sky * smoothstep(-0.05, 0.06, e);
    } else {
        float moon_dot = clamp(dot(dir, -sun), 0.0, 1.0);
        float moon = smoothstep(0.99940, 0.99967, moon_dot) * 1.06 + pow(moon_dot, 54.0) * 0.11;
        col += vec3(0.76, 0.86, 1.0) * moon * open_sky * smoothstep(-0.03, 0.07, -e);
    }
    return col;
}

void sky() {
    if (AT_CUBEMAP_PASS) {
        COLOR = lighting_sky(EYEDIR);
    } else {
        COLOR = painted_background(normalize(EYEDIR));
    }
}
