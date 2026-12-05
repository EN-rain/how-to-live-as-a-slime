shader_type spatial;
render_mode blend_mix, cull_back, depth_draw_never, diffuse_lambert, specular_disabled;

// The frame, spokes and radial threads are true geometry. Thinning the
// strands nearest the camera keeps a close-zoom turn through a net readable.
void fragment() {
    float depth = -VERTEX.z;
    float visibility = smoothstep(0.65, 4.8, depth) * (1.0-smoothstep(20.0, 68.0, depth));
    float sheen = 1.0-abs(dot(NORMAL, VIEW));
    ALBEDO = mix(vec3(.30,.47,.48),vec3(.64,.76,.79),sheen);
    ROUGHNESS = .80;
    EMISSION = vec3(.016,.033,.042)*sheen;
    ALPHA = (.53+.21*sheen)*visibility;
}
