shader_type canvas_item;
render_mode unshaded;

// Red: sampled terrain elevation. Green: proximity to the player's surface notes.
// Below ground the shared plan contains connected floor coverage, elevation,
// water and fog. No player trace or destination list is sampled.
uniform vec2 sheet_size;
uniform vec2 grid_offset;
uniform vec2 grid_span;
uniform vec2 grid_step;
uniform float sea_level;
uniform sampler2D floor_plan : filter_linear, repeat_disable;
uniform vec2 floor_offset;
uniform vec2 floor_span;
uniform vec2 floor_step;
uniform bool has_plan;
uniform float interval;
uniform bool below;

float grain(vec2 p) {
    vec3 n = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}
float wash(vec2 p) {
    vec2 u = fract(p);
    u = u*u*(3. - 2.*u);
    vec2 g = floor(p);
    return mix(mix(grain(g), grain(g+vec2(1,0)), u.x),
               mix(grain(g+vec2(0,1)), grain(g+vec2(1)), u.x), u.y);
}
float band(float v, float width) {
    float d = abs(fract(v + .5) - .5);
    return 1. - smoothstep(width*.35, width, d);
}
// The half-metre survey determines reachability, never pen width. A
// compact C3 radial profile reconstructs continuous, sub-cell implicit
// surfaces. Pair adjacent weights in each dimension: 36 knots, 9 reads.
// Only sample geometry, not the finished paper, labels, ink or grain.
vec2 weight(vec2 t) {
    vec2 u = 1. - t*t/9.;
    u *= u;
    return u*u;
}
vec4 sample_plan(vec2 uv, out float shore) {
    vec2 cell = uv/floor_step - .5;
    vec2 q = fract(cell);
    vec2 p = 1. - q;
    vec2 a = weight(q+2.);
    vec2 b = weight(q+1.);
    vec2 c = weight(q);
    vec2 d = weight(p);
    vec2 e = weight(p+1.);
    vec2 f = weight(p+2.);
    vec2 left = a+b;
    vec2 centre = c+d;
    vec2 right = e+f;
    vec2 base = floor(cell) + .5;
    vec2 x0 = (base - 1. - a/left) * floor_step;
    vec2 x1 = (base + d/centre) * floor_step;
    vec2 x2 = (base + 2. + f/right) * floor_step;
    vec2 normaliser = 1./(left+centre+right);
    left *= normaliser;
    centre *= normaliser;
    right *= normaliser;
    vec4 tl = texture(floor_plan,x0);
    vec4 tc = texture(floor_plan,vec2(x1.x,x0.y));
    vec4 tr = texture(floor_plan,vec2(x2.x,x0.y));
    vec4 ml = texture(floor_plan,vec2(x0.x,x1.y));
    vec4 mc = texture(floor_plan,x1);
    vec4 mr = texture(floor_plan,vec2(x2.x,x1.y));
    vec4 bl = texture(floor_plan,vec2(x0.x,x2.y));
    vec4 bc = texture(floor_plan,vec2(x1.x,x2.y));
    vec4 br = texture(floor_plan,x2);
    shore = max(max(max(tl.b,tc.b),max(tr.b,ml.b)),
                max(max(mc.b,mr.b),max(bl.b,max(bc.b,br.b))));
    vec4 row0 = tl*left.x + tc*centre.x + tr*right.x;
    vec4 row1 = ml*left.x + mc*centre.x + mr*right.x;
    vec4 row2 = bl*left.x + bc*centre.x + br*right.x;
    return row0*left.y + row1*centre.y + row2*right.y;
}
// Project a signed level set into actual device pixels. The smoothstep
// thresholds below are screen-space widths, not fractions of a grid cell.
float screen_distance(float field) {
    return field / max(.001, length(vec2(dFdx(field),dFdy(field))));
}

void fragment() {
    vec2 p = UV * sheet_size;
    float fiber = grain(floor(p*1.65));
    float cloud = wash(p*.027) * .55 + wash(p*.11)*.31 + wash(p*.38)*.14;
    float bleeding = (cloud-.5) * 4. + (fiber-.5)*.55;
    // Unframed paper; grain, folds and pigment continue to the outer edge.
    vec3 paper = vec3(.936,.855,.684);
    float fold = band(UV.x * 3., .013) + band(UV.y * 2., .012);
    paper -= .035*fold + smoothstep(.987,1.,fiber)*.035;
    paper += (cloud-.5)*.081 + (fiber-.5)*.048;
    vec2 g = grid_offset + UV * grid_span;
    vec3 survey = texture(TEXTURE, g).rgb;
    float coverage = survey.g + bleeding*.035;
    float height = survey.r * 255. - 30.;
    float e = texture(TEXTURE,g+vec2(grid_step.x,0)).r;
    float w = texture(TEXTURE,g-vec2(grid_step.x,0)).r;
    float s = texture(TEXTURE,g+vec2(0,grid_step.y)).r;
    float n = texture(TEXTURE,g-vec2(0,grid_step.y)).r;
    vec2 slope = vec2(e-w,s-n)*255.;
    float light = clamp(dot(slope,vec2(.055,.077)), -.16, .13);
    float shore = height - sea_level;
    vec3 low = mix(vec3(.866,.803,.514), vec3(.563,.698,.448), smoothstep(2.,18.,shore));
    vec3 grove = mix(low, vec3(.296,.555,.421), smoothstep(21.,48.,shore));
    vec3 land = mix(grove,vec3(.757,.576,.367),smoothstep(49.,95.,shore));
    land = mix(land, vec3(.94,.886,.726),smoothstep(89.,143.,shore));
    vec3 water = mix(vec3(.308,.52,.564), vec3(.497,.715,.665), smoothstep(-16.,.25,shore));
    float waves = band((p.y+sin(p.x*.18)*1.4+bleeding*.44)/8.,.099);
    water += waves * .092;
    vec3 ink = mix(water, land, smoothstep(-.4,.4,shore));
    float hatch = band((p.x*.7 + p.y + bleeding*.7)/6.5, .135);
    ink += light + (cloud-.5)*.137 - hatch * smoothstep(1.,8.,length(slope))*.099;
    float h = (height+.12*bleeding)/interval;
    float width = clamp(fwidth(h)*.92, .012, .22);
    float fine = band(h, width);
    float thick = band(h/4., width*.53);
    ink = mix(ink,vec3(.137,.276,.251), .34*fine+.23*thick);
    float mask = smoothstep(.458,.533,coverage);
    float pen = (1.-smoothstep(.009,.028,abs(coverage-.495)))*.66;
    vec3 hue = mix(paper, ink, .92*mask);
    hue = mix(hue,vec3(.345,.336,.181),pen);
    if (below) {
        // The old survey remains discernible under a cool wash, never redrawn
        // as a shortcut between the cave and unvisited ground overhead.
        vec3 shade = mix(vec3(.091,.158,.192),vec3(.132,.223,.235),cloud);
        hue = mix(shade,hue, .072+mask*.25) + (fiber-.5)*.036;
    }
    if (below && has_plan) {
        vec2 uv = floor_offset + UV*floor_span;
        float near_water;
        vec4 sample_data = sample_plan(uv,near_water);
        float occupied = max(.001,sample_data.r);
        float h_m = sample_data.g*51./occupied;
        float depth = smoothstep(1.,25.,h_m);
        // Pin the zero set to very thin stamped features: a one-cell wall
        // or walkway must not disappear just because it has little area.
        float centre_sample = texture(floor_plan,uv).r;
        float deviation = abs(centre_sample-sample_data.r);
        float pin = .24*smoothstep(.38,.62,deviation)*(1.-smoothstep(.62,.78,deviation));
        float footprint = mix(sample_data.r,centre_sample,pin*(1.-smoothstep(.001,.04,near_water)));
        float rock_edge = screen_distance(footprint-.49);
        float lake_edge = screen_distance(sample_data.b-.45);
        float cover = smoothstep(-.82,.82,rock_edge);
        float wet = smoothstep(-.82,.82,lake_edge);
        float wall = 1.-smoothstep(1.12,2.72,rock_edge);
        float rim = smoothstep(-2.18,-.27,rock_edge);
        // Preserve the water's own blue edge rather than drawing a second
        // bright wall on top of the shoreline.
        // At steep banks there can be an unwalkable lip between the
        // submerged floor and the land. Resolve it as a dark bank only
        // where the footprint contains both, not a row of golden islands.
        float shore_edge = smoothstep(.003,.18,near_water);
        float bank = smoothstep(.001,.032,sample_data.b)*smoothstep(.001,.032,occupied-sample_data.b);
        wall *= 1. - shore_edge;
        rim *= 1. - shore_edge;
        float cell_px = clamp(floor_step.y*sheet_size.y/floor_span.y,.4,14.);
        vec2 tilt = vec2(dFdx(h_m),dFdy(h_m))*cell_px;
        float fall = clamp(dot(tilt,vec2(.22,.30)),-.20,.15)*smoothstep(.7,1.,occupied);
        vec3 rock = mix(vec3(.22,.385,.414),vec3(.48,.61,.56),depth);
        float strata = band((h_m+bleeding*.040)*.50,.044);
        rock += fall + (cloud-.5)*.103 - .065*strata*smoothstep(.65,.92,occupied);
        rock = mix(rock,vec3(.15,.52,.61)+.075*waves,wet);
        float facets = band((p.y+p.x*.62+bleeding*.5)/5.6,.16);
        rock = mix(rock,vec3(.22,.43,.38),facets*wall*.6);
        rock = mix(rock,vec3(.90,.83,.61),wall*.94);
        float fog = clamp(sample_data.a/occupied,0.,1.);
        float reveal = smoothstep(.03,.96,fog+.11*bleeding);
        hue = mix(hue,vec3(.035,.12,.135),rim*.81*smoothstep(.15,.75,fog));
        vec3 bank_ink = mix(vec3(.10,.25,.26),vec3(.17,.33,.32),cloud);
        rock = mix(rock,bank_ink,bank*(1.-smoothstep(.38,.87,occupied))*(1.-wet));
        hue = mix(hue,rock,max(cover,bank)*reveal);
    }
    COLOR = vec4(hue,1.);
}
