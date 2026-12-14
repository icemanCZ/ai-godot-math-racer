// The season of the whole valley, chosen with a full calendar of the wheel of the year (docs/SEASONS_PLAN.md):
// x spring, y autumn, z winter, each from 0 to 1; all zero is the green summer the valley always had.
global uniform vec4 valley_season;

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
