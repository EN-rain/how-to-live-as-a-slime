shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;

// The jelly transmits sunlight, but its thick belly still screens out
// skylight. Two overlapping soft lobes keep a tight core at contact and
// fade toward a translucent edge. No screen/depth texture copy on mobile.
uniform float weight : hint_range(0.0,1.0) = 1.0;
uniform vec3 tint : source_color = vec3(.065,.10,.15);

global uniform float u_time_of_day;
global uniform float u_weather_wetness;
varying vec2 away;
varying float direct;

void vertex() {
    // Follow the real sky. A broad transmitted lobe is softer than an
    // opaque shadow map, and the short foot lobe survives cloudy weather.
    float arc = (u_time_of_day-.25) * 6.2831853;
    vec3 sun = normalize(vec3(cos(arc),sin(arc),-.52));
    vec3 light = sun.y < 0.0 ? -sun : sun;
    vec3 axis = normalize(MODEL_MATRIX[0].xyz);
    vec3 back = normalize(MODEL_MATRIX[2].xyz);
    away = -vec2(dot(axis,light),dot(back,light)) * .41 / max(light.y,.66);
    direct = smoothstep(.05,.42,sun.y) * (1.0-u_weather_wetness*.75);
}

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r2 = dot(p,p);
    float core = 1.0 - smoothstep(.04,.35,r2);
    float edge = 1.0 - smoothstep(.045,.53,r2);
    vec2 q = p - away;
    float cast = (1.0 - smoothstep(.035,.39,dot(q,q))) * direct;
    ALBEDO = tint;
    ALPHA = weight * (.33 * core + .27 * edge + .27 * cast);
}
