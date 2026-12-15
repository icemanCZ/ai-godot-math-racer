// The season of the whole valley (Valley/YearLook.cs, docs/ARCHITECTURE.md "The year of the valley"): x the spring's
// blossom and fresh green, y the autumn's colours, z the winter's frost, w how bare the broadleaf crowns are, each from
// 0 to 1 and moving with the hour of the season; all zero is the green summer the valley always had.
global uniform vec4 valley_season;
// How deep the snow lies over the valley, 0 to 1 (Weather.Snow): it lies down in the winter and melts in the spring.
global uniform float valley_snow;
// How muddy the bare earth and the dirt roads are, 0 to 1 (Weather.Mud): after rain, most of all in the autumn.
global uniform float valley_mud;
// How far the river and the ponds have frozen over, 0 to 1 (Valley/YearLook.cs): early in the winter they freeze from
// their shallows in, and early in the spring they thaw.
global uniform float valley_ice;

const vec3 SNOW_COLOR = vec3(0.93, 0.95, 0.99);
const vec3 MUD_COLOR = vec3(0.30, 0.21, 0.13);

// How green a colour is: 0 for grey, brown, red or any colour that is not grass or leaves, 1 for a clear green.
float season_green(vec3 c) {
    return clamp((c.g - max(c.r, c.b)) * 6.0, 0.0, 1.0);
}

// A green colour in the season `season` (as valley_season); frost is how white the winter makes it, fire how orange
// the autumn (the leaves of the trees burn, the grass turns to straw).
vec3 season_tint_by(vec3 c, float frost, float fire, vec4 season) {
    float green = season_green(c);
    if (green <= 0.0 || dot(season.xyz, vec3(1.0)) <= 0.0) {
        return c;
    }
    float brightness = dot(c, vec3(0.3, 0.59, 0.11));
    vec3 spring = c * vec3(1.0, 1.12, 0.82) + vec3(0.03, 0.05, 0.0);
    vec3 autumn = mix(vec3(1.5, 1.22, 0.55), vec3(2.1, 1.1, 0.3), fire) * brightness;
    vec3 winter = mix(vec3(brightness * 1.05, brightness * 1.12, brightness * 1.22), vec3(0.82, 0.86, 0.92), frost);
    vec3 tinted = mix(c, spring, season.x * green);
    tinted = mix(tinted, autumn, season.y * green);
    return mix(tinted, winter, season.z * green);
}

// A green colour in the season of the valley.
vec3 season_tint(vec3 c, float frost, float fire) {
    return season_tint_by(c, frost, fire, valley_season);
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

// The depth of the snow and of the mud (Valley/GroundDepth.cs works out the same numbers for the car, with the same
// integer hash, so the car sinks where a drift or a hole of mud is drawn).
float depth_hash(ivec2 c) {
    uint h = uint(c.x) * 1597334677u ^ uint(c.y) * 3812015801u;
    h ^= h >> 16u;
    h *= 2146121005u;
    h ^= h >> 15u;
    h *= 2221713035u;
    h ^= h >> 16u;
    return float(h) * (1.0 / 4294967296.0);
}

float depth_noise(vec2 p) {
    vec2 cell = floor(p);
    vec2 f = p - cell;
    vec2 u = f * f * (3.0 - 2.0 * f);
    ivec2 c = ivec2(cell);
    return mix(mix(depth_hash(c), depth_hash(c + ivec2(1, 0)), u.x),
               mix(depth_hash(c + ivec2(0, 1)), depth_hash(c + ivec2(1, 1)), u.x), u.y);
}

// How much of the valley's snow lies at p: a quarter in a thin place, all of it in a drift (GroundDepth.SnowField).
float snow_field(vec2 p) {
    float n = depth_noise(p / 23.0) * 0.7 + depth_noise(p / 6.5 + vec2(17.0, -11.0)) * 0.3;
    return 0.25 + 0.75 * smoothstep(0.3, 0.75, n);
}

// Where the mud gathers: 0 on firm ground, 1 in the middle of a hole (GroundDepth.MudField).
float mud_field(vec2 p) {
    float n = depth_noise(p / 10.0 + vec2(41.0, 7.0)) * 0.75 + depth_noise(p / 4.0 + vec2(-9.0, 23.0)) * 0.25;
    return smoothstep(0.55, 0.85, n);
}

// How deep the snow lies on the open ground at p, 0 to 1 (GroundDepth.Under).
float snow_depth(vec2 p) {
    return valley_snow <= 0.0 ? 0.0 : valley_snow * snow_field(p);
}

// How deep the mud is at p, on the open ground or on a road (GroundDepth.Under).
float mud_depth(vec2 p, bool road) {
    if (valley_mud <= 0.0) {
        return 0.0;
    }
    float field = mud_field(p);
    return valley_mud * (road ? 0.3 + 0.7 * field : 0.15 + 0.85 * field);
}

// A hole of deep mud over a colour of the ground: dark wet earth, with muddy water in the middle of the deepest.
vec3 mud_hole(vec3 c, vec2 p, float depth) {
    float hole = smoothstep(0.45, 0.65, depth);
    if (hole <= 0.0) {
        return c;
    }
    float clods = season_noise(p * 2.7) * 0.5 + season_noise(p * 9.0) * 0.5;
    vec3 earth = MUD_COLOR * (0.7 + clods * 0.35);
    float pool = smoothstep(0.75, 0.9, depth + (clods - 0.5) * 0.15);
    earth = mix(earth, vec3(0.34, 0.3, 0.24), pool * 0.85);
    return mix(c, earth, hole * 0.92);
}

// How glossy a hole of mud of this depth is: wet earth shines, its water most.
float mud_gloss(float depth) {
    return smoothstep(0.45, 0.9, depth);
}

// Deep snow on the open ground: whiter and smoother than a thin cover, with soft blue shadows where the wind has
// scooped the drifts (the side that faces away from the sun of the afternoon).
vec3 snow_drift(vec3 c, vec2 p, float depth) {
    float deep = smoothstep(0.3, 0.7, depth);
    if (deep <= 0.0) {
        return c;
    }
    float e = 0.8;
    vec2 slope = vec2(snow_field(p + vec2(e, 0.0)) - snow_field(p - vec2(e, 0.0)),
        snow_field(p + vec2(0.0, e)) - snow_field(p - vec2(0.0, e)));
    float ripple = sin(dot(p, vec2(0.83, 0.56)) * 2.2 + season_noise(p * 0.4) * 6.0) * 0.5 + 0.5;
    float shade = clamp(dot(slope, vec2(0.6, 0.8)) * 14.0 + (ripple - 0.5) * 0.35, -1.0, 1.0);
    vec3 white = SNOW_COLOR * (1.0 + max(shade, 0.0) * 0.05);
    white = mix(white, vec3(0.72, 0.8, 0.94), max(-shade, 0.0) * 0.55);
    return mix(c, white, deep);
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

// How much of still or slow water at p is ice, for a water `depth` from 0 (the shallows by the bank) to 1 (the deep
// middle): the shallows freeze first and thaw last, in ragged floes.
float ice_cover(vec2 p, float depth) {
    if (valley_ice <= 0.0) {
        return 0.0;
    }
    return smoothstep(0.0, 0.08, valley_ice * 1.3 - depth * 0.8 - season_noise(p * 0.4) * 0.3);
}

// The colour of the ice at p: clear and dark in patches, milky elsewhere, with white cracks, and the snow lying on it.
vec3 ice_color(vec2 p) {
    float patches = season_noise(p * 0.35) * 0.6 + season_noise(p * 1.3 + vec2(5.0, 2.0)) * 0.4;
    vec3 c = mix(vec3(0.3, 0.5, 0.64), vec3(0.6, 0.77, 0.87), smoothstep(0.3, 0.75, patches));
    float crack = 1.0 - smoothstep(0.0, 0.03, abs(season_noise(p * 0.7 + vec2(13.0, 3.0)) - 0.5));
    crack = max(crack, 1.0 - smoothstep(0.0, 0.02, abs(season_noise(p * 1.9 - vec2(4.0, 9.0)) - 0.5)) * 0.6);
    c = mix(c, vec3(0.9, 0.95, 1.0), crack * 0.8);
    // The wind sweeps the ice: the snow lies on it only in drifts, so the frozen river stays blue in the white valley.
    float dusting = smoothstep(0.55, 0.8, season_noise(p * 0.45 + vec2(7.0, 1.0))) * smoothstep(0.1, 0.8, valley_snow) * 0.85;
    return mix(c, SNOW_COLOR, dusting);
}
