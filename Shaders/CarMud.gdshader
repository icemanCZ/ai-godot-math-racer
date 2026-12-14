shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, world_vertex_coords;

// Mud on a car (Vehicles/CarMud.cs), drawn over its coachwork as a pass after the car's outline. It climbs from the
// wheels: the bottom of the car first, then higher and in splashes as the car gets dirtier, and most at the back,
// where the wheels throw it. `car_inverse` takes a point of the world into the car's own frame (its front is -Z).
uniform float dirt = 0.0;
uniform mat4 car_inverse;
varying vec3 car_local;

float mud_hash(vec3 p) {
    return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

float mud_noise(vec3 p) {
    vec3 cell = floor(p);
    vec3 f = fract(p);
    vec3 u = f * f * (3.0 - 2.0 * f);
    float a = mix(mix(mud_hash(cell), mud_hash(cell + vec3(1.0, 0.0, 0.0)), u.x),
                  mix(mud_hash(cell + vec3(0.0, 1.0, 0.0)), mud_hash(cell + vec3(1.0, 1.0, 0.0)), u.x), u.y);
    float b = mix(mix(mud_hash(cell + vec3(0.0, 0.0, 1.0)), mud_hash(cell + vec3(1.0, 0.0, 1.0)), u.x),
                  mix(mud_hash(cell + vec3(0.0, 1.0, 1.0)), mud_hash(cell + vec3(1.0)), u.x), u.y);
    return mix(a, b, u.z);
}

void vertex() {
    // A hair over the paint, so the mud never flickers with it.
    VERTEX += NORMAL * 0.004;
    car_local = (car_inverse * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec3 q = car_local;
    float splash = mud_noise(q * 6.0) * 0.6 + mud_noise(q * 17.0) * 0.4;
    float reach = 0.45 + dirt * 0.8;
    float low = 1.0 - smoothstep(reach - 0.3, reach + 0.1, q.y + (splash - 0.5) * 0.55);
    float spots = smoothstep(0.0, 0.06, mud_noise(q * 9.0 + 3.0) - (1.0 - dirt * 0.4));
    float back = smoothstep(0.4, 1.5, q.z) * dirt * 0.45;
    float amount = clamp(max(low * (0.35 + dirt), spots) + back, 0.0, 1.0) * smoothstep(0.0, 0.12, dirt);
    ALBEDO = mix(vec3(0.38, 0.27, 0.16), vec3(0.2, 0.13, 0.08), splash);
    ALPHA = amount * 0.94;
    ROUGHNESS = 0.95;
}
