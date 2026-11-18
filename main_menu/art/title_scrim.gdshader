shader_type canvas_item;
render_mode unshaded;

uniform bool compact = false;
uniform bool strong_contrast = false;

void fragment() {
	vec2 p = UV;
	float side = 1.0 - smoothstep(0.13, 0.56, p.x);
	float compact_fade = 1.0 - smoothstep(0.20, 0.87, abs(p.y - .48));
	float shade = compact ? max(.36, compact_fade * .75) : max(.025, side * .89);
	if (strong_contrast) shade = max(shade, compact ? .76 : side * .97);
	COLOR = vec4(0.049, 0.095, 0.080, shade);
}

