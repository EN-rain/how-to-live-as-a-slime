// Both the terrain lip and the baked warren ramp use this world-space
// surface. Keep the sediment aligned as the ground passes below the arch.
// This touches albedo and the shading normal only, never vertex positions.
uniform vec2 sluice_origin = vec2(460.0, 340.0);

float sluice_mask(vec3 wp) {
    vec2 p = wp.xz - sluice_origin;
    float sides = 1.0 - smoothstep(4.1, 5.75, abs(p.x));
    float length_mask = smoothstep(-11.0, -6.5, p.y) * (1.0 - smoothstep(12.0, 17.5, p.y));
    return sides * length_mask * (1.0 - smoothstep(22.7,24.3,wp.y));
}

void sluice_finish(vec3 wp, vec3 view_pos, sampler2D bedrock, sampler2D sediment,
                   float blend, inout vec3 color, inout vec3 n, inout float rough) {
    vec2 p = wp.xz - sluice_origin;
    // Two projections of the same bedrock and sediment used in Crystal
    // Cave. Run slightly oblique to the keystone to break up straight seams.
    vec2 shelf = mat2(vec2(.985,.172), vec2(-.172,.985)) * p;
    shelf.y += (wp.y - 22.0) * .32;
    vec3 grain = texture(bedrock, shelf * .255).rgb;
    vec3 shale = texture(sediment, mat2(vec2(.669,-.743),vec2(.743,.669)) * shelf * .46).rgb;
    float strata = dot(grain, vec3(.30,.55,.15));
    float chips = dot(shale, vec3(.30,.55,.15));
    float damp = smoothstep(.08,.45, chips);
    // Sheared, irregular shale beds toward the vault. Larger, flatter
    // ledges toward the old green masonry. Side ribs weather faster.
    float bank = smoothstep(1.6,3.55,abs(p.x));
    float fractures = max(bank,1.0 - smoothstep(-3.0,2.6,p.y));
    vec2 bed = shelf * vec2(.60,1.06);
    bed += vec2(strata-.22,chips-.24) * mix(vec2(.24,.18),vec2(.57,.39),fractures);
    bed.x += floor(bed.y) * .47 + .13*bed.y;
    bed.y += smoothstep(-4.0,4.0,p.x)*.28 + .13*sin(shelf.x*1.7);
    vec2 face = floor(bed);
    vec2 lip = .5 - abs(fract(bed)-.5);
    float rim = min(lip.x*1.55, lip.y);
    float joint = smoothstep(.007,.034, rim);
    float bevel = smoothstep(.014,.078, rim);
    float step_color = fract(dot(face,vec2(.731,.483)));
    float flecks = clamp((strata-.17)*1.7 + (chips-.18)*.95, -.25,.49);
    vec3 slate = mix(vec3(.044,.060,.061), vec3(.117,.137,.129),step_color);
    slate *= (1.0+flecks) * mix(.80,1.0,bevel);
    slate = mix(slate,vec3(.025,.043,.043),damp*.26);
    vec3 stone = mix(vec3(.017,.025,.023),slate,joint);
    float entrance = smoothstep(-4.,.5,p.y) * (1.0 - smoothstep(.75,4.2,p.y));
    float wall = smoothstep(.85,3.55,abs(p.x));
    stone *= (1.0 - entrance * (.22 + .32 * wall));
    // The outer courses sit just above this same terrain. Their narrow
    // gaps should reveal dark bedding, not bright blue slate or bare soil.
    float grout = smoothstep(1.48,3.28,p.y+(strata-.2)*.55);
    vec3 earth = mix(vec3(.009,.013,.010),vec3(.026,.039,.024),clamp(strata*2.4,0.0,1.0));
    float oxidized = smoothstep(.25,3.0,p.y);
    stone *= mix(vec3(.79,.83,.78), vec3(.72,.73,.57),oxidized);
    stone = mix(stone,earth,grout*.94);
    color = mix(color,stone,blend);
    rough = mix(rough,mix(.81,.56,damp),blend);

    float h = (.0045 * joint + .0065 * bevel + strata*.015 + chips*.012);
    vec3 dx = dFdx(view_pos);
    vec3 dy = dFdy(view_pos);
    vec3 t = cross(dy,n);
    vec3 b = cross(n,dx);
    float det = dot(dx,t);
    vec3 grad = (dFdx(h)*t + dFdy(h)*b) * sign(det) / max(abs(det),0.0000001);
    n = normalize(n - blend * grad * min(1.,.30/max(length(grad),.001)));
}
