shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform float track_time = 0.0;
// The ground the wheels go over (WheelTracks.Snow and Mud): 1 in deep snow, where the tyres leave ruts, and 1 in mud.
uniform float snow = 0.0;
uniform float mud = 0.0;
// When a mark begins to fade and when it is gone, in seconds: ruts in the snow stay longest.
uniform float fade_start = 18.0;
uniform float fade_end = 25.0;
varying float born;

void vertex() {
    born = UV2.x;
}

void fragment() {
    float edge = smoothstep(0.0, 0.15, UV.x) * smoothstep(0.0, 0.15, 1.0 - UV.x);
    float tread = mix(0.65, 1.0, step(0.35, fract(UV.y * 7.0 + abs(UV.x - 0.5) * 0.8)));
    float fade = 1.0 - smoothstep(fade_start, fade_end, track_time - born);
    vec3 tyre = mix(vec3(0.19, 0.14, 0.09), vec3(0.15, 0.09, 0.05), mud);
    float tyre_strength = mix(0.42, 0.66, mud);
    // A rut in the snow: a blue-grey groove with bright banks of pushed snow along its sides.
    float side = abs(UV.x - 0.5) * 2.0;
    float bank = smoothstep(0.6, 0.85, side);
    vec3 rut = mix(vec3(0.55, 0.62, 0.74) * mix(0.9, 1.0, tread), vec3(0.98, 0.99, 1.0), bank);
    float rut_shape = 1.0 - smoothstep(0.9, 1.0, side);
    ALBEDO = mix(tyre, rut, snow);
    ALPHA = mix(edge * tread * tyre_strength, rut_shape * 0.9, snow) * fade;
}
