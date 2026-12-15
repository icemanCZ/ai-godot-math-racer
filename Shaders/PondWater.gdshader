shader_type spatial;

// The water of a pond of the zoo (Buildings/ZooPens.cs): light blue with a slow shimmer, and in the winter ice that
// grows from its rim to its middle (valley_ice, Shaders/Season.gdshaderinc), with cracks and snow on it.
#include "res://Shaders/Season.gdshaderinc"

uniform vec4 water_color : source_color = vec4(0.47, 0.78, 0.9, 1.0);
// The radius of the pond, so its rim freezes first.
uniform float radius = 1.0;

varying vec3 world_position;
varying float middle;

void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    middle = 1.0 - clamp(length(VERTEX.xz) / max(radius, 0.01), 0.0, 1.0);
}

void fragment() {
    vec2 p = world_position.xz;
    float shimmer = season_noise(p * 1.6 + vec2(TIME * 0.3, -TIME * 0.2));
    vec3 color = water_color.rgb * (0.92 + shimmer * 0.14);
    float ice = ice_cover(p * 2.0, middle);
    color = mix(color, ice_color(p * 2.0), ice);
    ALBEDO = color;
    ROUGHNESS = mix(0.2, 0.32, ice);
    SPECULAR = 0.5;
}
