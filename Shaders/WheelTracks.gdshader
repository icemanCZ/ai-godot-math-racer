shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

uniform float track_time = 0.0;
varying float born;
// What the segment is (WheelTracks.Mark): from 0 to 1 a plain tyre mark, as dark as the ground was muddy; from 1 to 2 a
// rut in the snow and from -1 to -2 a rut in the mud, the deeper the further from 0.
varying float kind;

void vertex() {
    born = UV2.x;
    kind = UV2.y;
}

void fragment() {
    float age = track_time - born;
    float edge = smoothstep(0.0, 0.15, UV.x) * smoothstep(0.0, 0.15, 1.0 - UV.x);
    float tread = mix(0.65, 1.0, step(0.35, fract(UV.y * 7.0 + abs(UV.x - 0.5) * 0.8)));
    float side = abs(UV.x - 0.5) * 2.0;
    float rut_shape = 1.0 - smoothstep(0.9, 1.0, side);
    if (kind >= 1.0) {
        // A rut in the snow: a blue-grey groove, darker as it is deeper, with bright banks of pushed snow along its
        // sides that are wider in a deep drift. It stays four minutes.
        float depth = kind - 1.0;
        float bank = smoothstep(mix(0.6, 0.45, depth), mix(0.85, 0.75, depth), side);
        vec3 groove = mix(vec3(0.66, 0.72, 0.84), vec3(0.5, 0.58, 0.74), depth) * mix(0.92, 1.0, tread);
        // One wall of the groove in the light, the other in its shadow.
        groove *= mix(0.9, 1.06, smoothstep(0.1, 0.9, UV.x));
        ALBEDO = mix(groove, vec3(0.98, 0.99, 1.0), bank);
        ALPHA = rut_shape * 0.92 * (1.0 - smoothstep(170.0, 240.0, age));
    } else if (kind <= -1.0) {
        // A rut in the mud: a dark wet groove with water standing in the tread, between banks of churned brown mud.
        // It stays two and a half minutes.
        float depth = -kind - 1.0;
        float bank = smoothstep(mix(0.6, 0.45, depth), mix(0.85, 0.75, depth), side);
        vec3 groove = mix(vec3(0.2, 0.14, 0.09), vec3(0.13, 0.1, 0.08), depth) * mix(0.8, 1.0, tread);
        float water = (1.0 - tread) * depth * (1.0 - bank);
        groove = mix(groove, vec3(0.25, 0.24, 0.22), water);
        ALBEDO = mix(groove, vec3(0.36, 0.25, 0.15), bank);
        ALPHA = rut_shape * mix(0.82, 0.95, depth) * (1.0 - smoothstep(110.0, 150.0, age));
    } else {
        // A plain tyre mark, darker on muddy ground. It stays twenty-five seconds.
        float mud = clamp(kind, 0.0, 1.0);
        ALBEDO = mix(vec3(0.19, 0.14, 0.09), vec3(0.15, 0.09, 0.05), mud);
        ALPHA = edge * tread * mix(0.42, 0.66, mud) * (1.0 - smoothstep(18.0, 25.0, age));
    }
}
