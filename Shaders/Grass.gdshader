shader_type spatial;
render_mode cull_disabled, world_vertex_coords, diffuse_burley;

global uniform vec2 weather_wind;
#include "res://Shaders/Season.gdshaderinc"
uniform vec3 car_position;
uniform vec3 car_forward = vec3(0.0, 0.0, -1.0);
uniform float car_speed = 0.0;
uniform float grass_time = 0.0;
// x/z position, remaining recovery, ground height. Fixed storage, including on long drives.
uniform vec4 trail[8];
// The second car of the game for two and its trail; far away while the game is for one.
uniform vec3 car2_position = vec3(1000000.0, 0.0, 1000000.0);
uniform vec3 car2_forward = vec3(0.0, 0.0, -1.0);
uniform float car2_speed = 0.0;
uniform vec4 trail2[8];
varying float tint;
varying float tip_height;
varying float meadow_tint;
// A number of the tuft from 0 to 1: which of them flower in the spring, and in which colour.
varying float flower;
// How deep the mud is round the tuft (GroundDepth): in a hole the blades sink and are brown with it.
varying float muddy;

// Darker and less yellow than the first meadow, which was bright enough to draw the eye from the road.
uniform vec4 grass_low : source_color = vec4(0.30, 0.49, 0.21, 1.0);
uniform vec4 grass_high : source_color = vec4(0.46, 0.58, 0.29, 1.0);

// How hard the body of a car at `position` facing `heading` presses the tuft at `root`, and which way it pushes it.
float body_contact(vec3 root, vec3 position, vec3 heading, out vec2 push) {
    vec2 away = root.xz - position.xz;
    vec2 forward = normalize(heading.xz);
    vec2 side = vec2(-forward.y, forward.x);
    float body_distance = length(vec2(dot(away, side) / 1.5, dot(away, forward) / 2.6));
    float contact = (1.0 - smoothstep(0.55, 1.25, body_distance)) *
        (1.0 - smoothstep(1.0, 2.8, abs(root.y - position.y)));
    push = normalize(away + side * 0.01) * contact;
    return contact;
}

// A mark of a car's trail keeps the tuft at `root` down while it recovers, if it presses harder than what came before.
void press_wake(vec3 root, vec4 mark, inout float flatten, inout vec2 push) {
    vec2 delta = root.xz - mark.xy;
    float wake = (1.0 - smoothstep(0.5, 2.1, length(delta))) * mark.z *
        (1.0 - smoothstep(1.0, 2.8, abs(root.y - mark.w)));
    if (wake > flatten) {
        flatten = wake;
        push = normalize(delta + vec2(0.01, 0.0)) * wake;
    }
}

void vertex() {
    vec3 root = MODEL_MATRIX[3].xyz;
    tint = INSTANCE_CUSTOM.r;
    meadow_tint = 0.5 + 0.5 * sin(root.x * 0.035 + sin(root.z * 0.042) * 1.8);
    tip_height = UV.y;
    flower = season_hash(root.xz * 0.731);
    float weight = UV.y * UV.y;
    float wave = sin(TIME * 1.6 - root.x * 0.21 - root.z * 0.16);
    float gust = 0.5 + 0.5 * sin(TIME * 0.63 - root.x * 0.045 + root.z * 0.031);
    vec2 wind = vec2(0.85, 0.53) * (0.08 + gust * 0.19 + wave * 0.09);
    wind += vec2(sin(TIME * 3.8 + root.z), cos(TIME * 3.1 + root.x)) * 0.025;
    wind += weather_wind * (0.31 + gust * 0.26 + wave * 0.13);
    // The grass under either car of the game for two bends: the one that presses a tuft harder wins.
    vec2 push;
    float flatten = body_contact(root, car_position, car_forward, push);
    float speed = car_speed;
    vec2 second_push;
    float second = body_contact(root, car2_position, car2_forward, second_push);
    if (second > flatten) {
        flatten = second;
        push = second_push;
        speed = car2_speed;
    }
    // Distant LODs keep wind but skip car/wake work outside the interaction area.
    if (distance(root.xz, car_position.xz) < 40.0) {
        for (int i = 0; i < 8; i++) {
            press_wake(root, trail[i], flatten, push);
        }
    }
    if (distance(root.xz, car2_position.xz) < 40.0) {
        for (int i = 0; i < 8; i++) {
            press_wake(root, trail2[i], flatten, push);
        }
    }
    // Every tuft keeps its original shape. Extra density gradually sinks into the ground
    // per root over broad distance bands, instead of replacing entire 16 m tiles.
    float view_distance = distance(root.xz, CAMERA_POSITION_WORLD.xz);
    float layer = INSTANCE_CUSTOM.g;
    float fade_start = layer < 0.25 ? 50.0 : layer < 0.75 ? 110.0 : 225.0;
    float fade_end = layer < 0.25 ? 90.0 : layer < 0.75 ? 170.0 : 270.0;
    float fade = (1.0 - smoothstep(fade_start, fade_end, view_distance)) *
        smoothstep(0.0, 0.7, grass_time - INSTANCE_CUSTOM.b);
    // The tuft is sheared to the slope of the ground (Grass.Slope): undo the turn and the scale of its X and Z axes to
    // read the slope back, and lay the blades down onto that plane instead of onto the level of the root.
    vec3 axis_x = MODEL_MATRIX[0].xyz;
    vec3 axis_z = MODEL_MATRIX[2].xyz;
    float det = axis_x.x * axis_z.z - axis_z.x * axis_x.z;
    vec2 slope = abs(det) > 1e-6
        ? vec2(axis_x.y * axis_z.z - axis_z.y * axis_x.z, axis_z.y * axis_x.x - axis_x.y * axis_z.x) / det
        : vec2(0.0);
    float base = root.y + dot(VERTEX.xz - root.xz, slope);
    // Under a thin snow the tips of the tufts stick out and in a deep drift they are gone (GroundDepth.SnowField);
    // they sink into a hole of mud.
    muddy = smoothstep(0.3, 0.6, mud_depth(root.xz, false));
    float buried = (1.0 - clamp(snow_depth(root.xz) * 1.15, 0.0, 0.95)) * (1.0 - muddy * 0.8);
    VERTEX.y = base + (VERTEX.y - base) * fade * (1.0 - flatten * 0.88) * buried;
    VERTEX.xz += (wind * (1.0 - flatten) + push * (0.48 + min(speed, 20.0) * 0.008)) * weight * fade;
}

void fragment() {
    vec3 green = season_tint(mix(grass_low.rgb, grass_high.rgb, tint * 0.55 + meadow_tint * 0.45), 0.8, 0.25);
    green *= mix(0.84, 1.05, tip_height);
    // The spring: many tufts flower at their tips, in yellow, white, pink and violet.
    float blooming = valley_season.x * step(flower, 0.3) * smoothstep(0.55, 0.75, tip_height);
    green = mix(green, spring_flower(fract(flower * 13.7)), blooming);
    // The winter: snow lies on the blades, thicker as it deepens.
    green = mix(green, SNOW_COLOR * mix(0.86, 1.0, tip_height), clamp(valley_snow * 1.3, 0.0, 1.0));
    green = mix(green, MUD_COLOR * mix(0.8, 1.1, tip_height), muddy * 0.85);
    ALBEDO = green;
    // Soft fill keeps the meadow color even on blades facing away from the sun.
    EMISSION = green * 0.06;
    ROUGHNESS = 0.95;
    BACKLIGHT = green * 0.3;
}
