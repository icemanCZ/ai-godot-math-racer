shader_type spatial;
render_mode cull_disabled, diffuse_burley;

#include "res://Shaders/Season.gdshaderinc"

varying vec3 ground_position;

float speckle(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float ground_noise(vec2 p) {
    vec2 cell = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(speckle(cell), speckle(cell + vec2(1.0, 0.0)), u.x),
               mix(speckle(cell + vec2(0.0, 1.0)), speckle(cell + vec2(1.0, 1.0)), u.x), u.y);
}

void vertex() {
    ground_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 p = ground_position.xz;
    float patch = sin(p.x * 0.18 + sin(p.y * 0.13) * 2.0) * sin(p.y * 0.21 - p.x * 0.08);
    float close_detail = 1.0 - smoothstep(22.0, 65.0, distance(ground_position, CAMERA_POSITION_WORLD));
    float grain = ground_noise(p * 3.2) - 0.5;
    // Subtle mottling joins the meadow blades and stays quiet on distant hills.
    vec3 ground = season_tint(COLOR.rgb, 0.9, 0.25) * (0.97 + patch * 0.065 + grain * close_detail * 0.035);
    // The spring: the meadow is dotted with flowers near the camera.
    if (valley_season.x > 0.0 && close_detail > 0.0) {
        vec2 cells = p * 1.7;
        vec2 cell = floor(cells);
        float pick = season_hash(cell);
        float dot_size = length(fract(cells) - (0.3 + vec2(pick, fract(pick * 7.3)) * 0.4));
        float petal = (1.0 - smoothstep(0.07, 0.11, dot_size)) * step(0.45, pick) * season_green(COLOR.rgb);
        ground = mix(ground, spring_flower(fract(pick * 17.1)), petal * close_detail * valley_season.x);
    }
    // The autumn: fallen leaves lie in the grass, yellow, orange and red.
    if (valley_season.y + valley_season.w > 0.0 && close_detail > 0.0) {
        vec2 cells = p * 2.2;
        vec2 cell = floor(cells);
        float pick = season_hash(cell + 31.0);
        vec2 offset = fract(cells) - (0.3 + vec2(pick, fract(pick * 5.3)) * 0.4);
        float turn = pick * 6.28;
        offset = vec2(cos(turn) * offset.x - sin(turn) * offset.y, sin(turn) * offset.x + cos(turn) * offset.y);
        float leaf = (1.0 - smoothstep(0.13, 0.17, length(offset * vec2(1.0, 1.8)))) * step(0.35, pick);
        vec3 leaf_color = pick < 0.6 ? vec3(0.93, 0.62, 0.16) : pick < 0.8 ? vec3(0.82, 0.3, 0.14) : vec3(0.95, 0.8, 0.25);
        // More of them lie as the crowns go bare (w), and the thaw finds them still there until the spring grows over.
        float fallen = max(valley_season.y * (0.35 + 0.65 * min(valley_season.w / 0.85, 1.0)),
                           valley_season.w * (1.0 - valley_season.x));
        ground = mix(ground, leaf_color, leaf * close_detail * min(fallen, 1.0) * (1.0 - valley_snow));
    }
    // Rain makes the bare earth dark mud, and the snow covers everything that is not too steep.
    ground = muddied(ground, p, (1.0 - season_green(COLOR.rgb)) * 0.6 + 0.12);
    // Holes of deep mud, where the car sinks (GroundDepth): wet earth with muddy water in the deepest.
    float mud = mud_depth(p, false);
    ground = mud_hole(ground, p, mud);
    vec3 world_normal = (INV_VIEW_MATRIX * vec4(FRONT_FACING ? NORMAL : -NORMAL, 0.0)).xyz;
    // Thin snow lets the ground show through in places; deep drifts are whiter and smoother than a thin cover, with
    // soft shadows where the wind scooped them (GroundDepth.SnowField).
    float thin = valley_snow > 0.0 ? mix(0.65, 1.0, smoothstep(0.25, 0.6, snow_field(p))) : 1.0;
    float snow = snow_cover(p, world_normal.y) * thin;
    float lying = smoothstep(0.25, 0.7, world_normal.y);
    ALBEDO = snow_drift(snowed(ground, p, snow), p, snow_depth(p) * lying);
    ROUGHNESS = mix(1.0 - valley_mud * 0.3, 0.35, mud_gloss(mud) * (1.0 - snow));
    // The skirts under the edges of the coarse outland are seen from behind through the seams; lit like the ground
    // above them instead of from below, they do not show as dark lines.
    if (!FRONT_FACING) {
        NORMAL = -NORMAL;
    }
}
