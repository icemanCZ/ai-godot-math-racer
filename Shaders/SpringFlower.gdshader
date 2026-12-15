shader_type spatial;
render_mode cull_disabled, diffuse_burley;

global uniform vec2 weather_wind;
// How far the flowers have come up, 0 to 1 (Valley/YearLook.cs): each flower in its own time, first its stem and
// leaves, then its head, which opens; late in the spring they sink back and are gone.
uniform float grown = 1.0;

// A flower of the spring (Valley/SpringFlowers.cs). UV.x says the part: 1 the petals, painted in the colour of the
// instance (INSTANCE_CUSTOM), 0 the stem and the leaves, 2 the yellow heart. UV.y is the height, so the head sways in
// the wind and the foot stays.
varying float part;
varying vec3 petal;
varying float wilt;

void vertex() {
    part = UV.x;
    petal = INSTANCE_CUSTOM.rgb;
    vec3 root = MODEL_MATRIX[3].xyz;
    float pick = fract(sin(dot(root.xz, vec2(12.9898, 78.233))) * 43758.5453);
    float own = clamp(grown * 1.6 - pick * 0.6, 0.0, 1.0);
    float stem = smoothstep(0.0, 0.6, own);
    float open = smoothstep(0.45, 1.0, own);
    // The head sits at the top of the stem; the petals spread from it as the flower opens.
    VERTEX.xz *= part > 0.5 ? mix(0.15, 1.0, open) : mix(0.4, 1.0, stem);
    VERTEX.y *= mix(0.02, 1.0, stem);
    wilt = 1.0 - open;
    float sway = sin(TIME * 2.1 + root.x * 0.7 + root.z * 0.5) * 0.06 + weather_wind.x * 0.05;
    VERTEX.xz += vec2(sway, sway * 0.6 + weather_wind.y * 0.05) * UV.y * UV.y;
}

void fragment() {
    vec3 stem = vec3(0.32, 0.55, 0.2) * mix(0.8, 1.05, UV.y);
    vec3 heart = vec3(0.98, 0.78, 0.15);
    // A bud is green with a hint of its colour.
    vec3 bloom = mix(petal, mix(stem, petal, 0.35), wilt);
    vec3 color = part > 1.5 ? mix(heart, stem, wilt) : part > 0.5 ? bloom : stem;
    ALBEDO = color;
    ROUGHNESS = 0.8;
    BACKLIGHT = color * (part > 0.5 && part < 1.5 ? 0.45 : 0.2);
    EMISSION = color * 0.05;
}
