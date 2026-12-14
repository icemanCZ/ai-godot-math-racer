// The season of the whole valley (Valley/Year.cs, docs/ARCHITECTURE.md "The year of the valley"):
// x spring, y autumn, z winter, each from 0 to 1; all zero is the green summer the valley always had.
global uniform vec4 valley_season;
// How deep the snow lies over the valley, 0 to 1 (Weather.Snow): it lies down in the winter and melts in the spring.
global uniform float valley_snow;
// How muddy the bare earth and the dirt roads are, 0 to 1 (Weather.Mud): after rain, most of all in the autumn.
global uniform float valley_mud;

const vec3 SNOW_COLOR = vec3(0.93, 0.95, 0.99);
const vec3 MUD_COLOR = vec3(0.30, 0.21, 0.13);

// How green a colour is: 0 for grey, brown, red or any colour that is not grass or leaves, 1 for a clear green.
float season_green(vec3 c) {
    return clamp((c.g - max(c.r, c.b)) * 6.0, 0.0, 1.0);
}

// A green colour in the season of the valley; frost is how white the winter makes it, fire how orange the autumn
// (the leaves of the trees burn, the grass turns to straw).
vec3 season_tint(vec3 c, float frost, float fire) {
    float green = season_green(c);
    if (green <= 0.0 || dot(valley_season.xyz, vec3(1.0)) <= 0.0) {
        return c;
    }
    float brightness = dot(c, vec3(0.3, 0.59, 0.11));
    vec3 spring = c * vec3(1.0, 1.12, 0.82) + vec3(0.03, 0.05, 0.0);
    vec3 autumn = mix(vec3(1.5, 1.22, 0.55), vec3(2.1, 1.1, 0.3), fire) * brightness;
    vec3 winter = mix(vec3(brightness * 1.05, brightness * 1.12, brightness * 1.22), vec3(0.82, 0.86, 0.92), frost);
    vec3 tinted = mix(c, spring, valley_season.x * green);
    tinted = mix(tinted, autumn, valley_season.y * green);
    return mix(tinted, winter, valley_season.z * green);
}

float season_hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float season_noise(vec2 p) {
    vec2 cell = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(season_hash(cell), season_hash(cell + vec2(1.0, 0.0)), u.x),
               mix(season_hash(cell + vec2(0.0, 1.0)), season_hash(cell + vec2(1.0, 1.0)), u.x), u.y);
}

// How much of a surface at world point p is under snow: `up` is the y of its world normal, so a wall stays bare and
// a roof or the ground is white. A thin cover lies in patches that grow together as it deepens.
float snow_cover(vec2 p, float up) {
    if (valley_snow <= 0.0) {
        return 0.0;
    }
    float drifts = season_noise(p * 0.35) * 0.65 + season_noise(p * 2.3) * 0.35;
    float lying = smoothstep(0.25, 0.7, up);
    return lying * clamp((valley_snow * 1.45 - drifts * 0.55) * 3.0, 0.0, 1.0);
}

// A colour under `cover` of snow, with a soft sparkle of its grains.
vec3 snowed(vec3 c, vec2 p, float cover) {
    if (cover <= 0.0) {
        return c;
    }
    vec3 white = SNOW_COLOR * (0.95 + season_noise(p * 5.0) * 0.06);
    return mix(c, white, cover);
}

// Wet dark earth over a colour of the ground or a dirt road: `soak` is how much this surface takes the mud.
vec3 muddied(vec3 c, vec2 p, float soak) {
    if (valley_mud <= 0.0) {
        return c;
    }
    float patches = smoothstep(0.25, 0.75, season_noise(p * 0.6) * 0.7 + season_noise(p * 3.1) * 0.3);
    float amount = clamp(valley_mud * soak * (0.55 + patches * 0.6), 0.0, 1.0);
    return mix(c, MUD_COLOR * (0.85 + patches * 0.25), amount * 0.8);
}

// A flower of the spring for a hash from 0 to 1: dandelions, daisies, pink and violet ones.
vec3 spring_flower(float pick) {
    return pick < 0.3 ? vec3(1.0, 0.84, 0.16)
        : pick < 0.55 ? vec3(0.98, 0.97, 0.93)
        : pick < 0.8 ? vec3(0.98, 0.52, 0.72)
        : vec3(0.66, 0.5, 0.95);
}
