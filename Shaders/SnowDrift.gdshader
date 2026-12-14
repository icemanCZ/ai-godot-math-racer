shader_type spatial;
render_mode diffuse_burley;

#include "res://Shaders/Season.gdshaderinc"

// A bank of snow beside a road (Valley/SnowDrifts.cs): a flattened mound that rises with the snow of the valley and
// sinks into the ground as it melts.
varying vec3 drift_position;

void vertex() {
    float rise = clamp(valley_snow * 1.15, 0.0, 1.0);
    // A little lumpy, so the banks do not look turned on a lathe.
    vec3 root = MODEL_MATRIX[3].xyz;
    float lump = season_noise(root.xz * 0.7 + VERTEX.xz * 1.8) * 0.25;
    VERTEX.y = (VERTEX.y * (1.0 + lump) - 0.05) * rise;
    drift_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float sparkle = season_noise(drift_position.xz * 6.0 + drift_position.y * 3.0);
    vec3 world_normal = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    // The sides in shade turn a little blue, as snow does.
    ALBEDO = mix(vec3(0.8, 0.86, 0.96), SNOW_COLOR, smoothstep(-0.2, 0.8, world_normal.y)) * (0.96 + sparkle * 0.05);
    ROUGHNESS = 0.85;
    SPECULAR = 0.25;
}
