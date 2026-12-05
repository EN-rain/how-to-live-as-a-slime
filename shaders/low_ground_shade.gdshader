shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;

// Only a receiver on the ground, not a depth pass. The custom data is
// opacity, shape, caster height (metres) and the start of the feather.
global uniform float u_time_of_day;
global uniform float u_weather_wetness;

varying vec2 surface;
varying flat vec2 travel;
varying flat vec3 edge;

void vertex() {
    float arc = (u_time_of_day - .25) * 6.2831853;
    vec3 sun = normalize(vec3(cos(arc),sin(arc),-.52));
    float day = smoothstep(.04,.38,sun.y);
    float direct = day * (1.0 - .72*u_weather_wetness);
    vec2 away = -sun.xz * INSTANCE_CUSTOM.z * direct / max(.62,sun.y);
    vec2 x = MODEL_MATRIX[0].xz;
    vec2 z = MODEL_MATRIX[2].xz;
    // Work in the local plane. Only expand the two edges facing away from
    // the sun, never the whole quad. The authors' slope already lives in Y.
    travel = vec2(dot(away,x),dot(away,z)) / max(vec2(.001),vec2(dot(x,x),dot(z,z)));
    surface = VERTEX.xz + .5 * (travel + VERTEX.xz * abs(travel));
    VERTEX.xz = surface;
    float fade = 1.0 - smoothstep(17.,24.,distance(CAMERA_POSITION_WORLD,MODEL_MATRIX[3].xyz));
    edge = vec3(INSTANCE_CUSTOM.x * fade * (.53 + direct*.47), INSTANCE_CUSTOM.y, INSTANCE_CUSTOM.w);
}

void fragment() {
    float t = clamp(dot(surface,travel)/max(.0001,dot(travel,travel)),0.,1.);
    vec2 p = abs(surface - travel*t);
    float d = mix(length(p),max(p.x,p.y),edge.y);
    float mask = 1.0 - smoothstep(edge.z,1.0,d);
    ALBEDO = vec3(.006,.013,.022);
    ALPHA = mask * edge.x * (1.0-.19*t);
}
