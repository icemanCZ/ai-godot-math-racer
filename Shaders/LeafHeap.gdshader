shader_type spatial;
render_mode diffuse_burley, cull_back;

// A heap of fallen leaves (Valley/LeafHeaps.cs): a low mound made lumpy and covered in two layers of small leaves of
// yellow, orange, red and brown, painted from where they lie in the valley, so no two heaps look the same.
#include "res://Shaders/Season.gdshaderinc"

// How big the heaps are, 0 to 1 (Valley/YearLook.cs): each heap grows in its own time as the leaves fall, and after
// the thaw it sinks away. The snow lies on them as on the meadow ground.
uniform float grown = 1.0;

varying vec3 world_position;
varying float under_snow;

void vertex() {
    vec3 root = MODEL_MATRIX[3].xyz;
    float pick = season_hash(floor(root.xz * 3.0));
    float own = clamp(grown * 1.5 - pick * 0.5, 0.0, 1.0);
    VERTEX.y *= own;
    VERTEX.xz *= mix(0.45, 1.0, own);
    vec3 p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    // Lumps of leaves over the round mound, none at its rim, which lies on the ground.
    float lump = season_noise(p.xz * 2.4) * 0.5 + season_noise(p.xz * 6.0) * 0.25;
    VERTEX += NORMAL * lump * 0.22 * smoothstep(0.0, 0.35, VERTEX.y) * own;
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    under_snow = valley_snow <= 0.0 ? 0.0 : smoothstep(0.1, 0.45, valley_snow) * smoothstep(-0.2, 0.5, NORMAL.y);
}

// One layer of leaves over the grid `q`: the colour of the leaf at this point, and how much of it is leaf.
vec3 leaf_layer(vec2 q, float seed, out float cover) {
    vec2 cell = floor(q);
    float pick = season_hash(cell + seed);
    vec2 offset = fract(q) - 0.5 + (vec2(pick, fract(pick * 7.1)) - 0.5) * 0.3;
    float turn = pick * 6.28;
    offset = vec2(cos(turn) * offset.x - sin(turn) * offset.y, sin(turn) * offset.x + cos(turn) * offset.y);
    cover = 1.0 - smoothstep(0.36, 0.44, length(offset * vec2(1.0, 1.8)));
    vec3 color = pick < 0.3 ? vec3(0.98, 0.66, 0.16)
        : pick < 0.5 ? vec3(0.93, 0.4, 0.12)
        : pick < 0.72 ? vec3(1.0, 0.84, 0.28)
        : pick < 0.88 ? vec3(0.8, 0.22, 0.12)
        : vec3(0.7, 0.42, 0.18);
    color *= 0.88 + season_hash(cell + seed + 7.0) * 0.2;
    // A vein down the middle of the leaf.
    return color * (1.0 - (1.0 - smoothstep(0.0, 0.04, abs(offset.y))) * 0.22);
}

void fragment() {
    vec2 q = world_position.xz * 4.5 + vec2(world_position.y * 2.0);
    vec3 color = vec3(0.55, 0.33, 0.14) * (0.8 + season_noise(q * 0.7) * 0.3);
    float under;
    vec3 below = leaf_layer(q, 0.0, under);
    color = mix(color, below, under);
    float over;
    vec2 turned = vec2(q.x * 0.76 - q.y * 0.64, q.x * 0.64 + q.y * 0.76) + vec2(0.5);
    vec3 above = leaf_layer(turned, 13.0, over);
    color = mix(color * 0.85, above, over);
    // Rain makes them dark and glossy.
    color *= 1.0 - valley_mud * 0.2;
    // Under the snow a heap is a white hump.
    color = mix(color, SNOW_COLOR * (0.92 + season_noise(q * 0.5) * 0.08), under_snow);
    ALBEDO = color;
    ROUGHNESS = mix(mix(0.9, 0.55, valley_mud), 0.8, under_snow);
    BACKLIGHT = color * 0.15;
}
