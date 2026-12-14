shader_type spatial;
render_mode world_vertex_coords, diffuse_burley, specular_schlick_ggx;

#include "res://Shaders/FoliageSway.gdshaderinc"
#include "res://Shaders/Season.gdshaderinc"

uniform vec4 leaf_color : source_color = vec4(0.3, 0.6, 0.3, 1.0);
uniform bool tree_motion = false;
uniform bool painted_leaves = true;
// Needles, which do not blossom in the spring and keep green in the winter.
uniform bool conifer = false;
// What the year does to this part of a broadleaf tree (Vegetation.SeasonalPart): 0 nothing (bark, needles, bushes),
// 1 a crown, which thins in the autumn and is bare branches in the winter, 2 its small leaves, fruit and blossom,
// which fall in the autumn and are gone in the winter.
uniform int seasonal = 0;
varying vec3 leaf_position;

const vec3 TWIG_COLOR = vec3(0.36, 0.27, 0.2);

void vertex() {
    leaf_position = VERTEX;
    foliage_sway(VERTEX, NORMAL, INSTANCE_CUSTOM, MODEL_MATRIX, TIME, tree_motion);
}

void fragment() {
    vec3 p = leaf_position;
    // The autumn thins the leaves and the winter takes them all: only the branches of a crown are left.
    float bare = seasonal > 0 ? valley_season.z : 0.0;
    float fallen = seasonal > 0 ? valley_season.y * 0.3 : 0.0;
    float twig = 0.0;
    if (seasonal == 2 && season_hash(floor(p.xz * 4.0) + floor(p.y * 4.0) * 7.1) < bare * 1.02 + fallen) {
        discard;
    }
    if (seasonal == 1 && (bare > 0.0 || fallen > 0.0)) {
        // A lattice of thin bent branches through the crown, which is all of it that stays in the winter.
        float branches = min(
            abs(sin(p.x * 4.6 + p.y * 2.2 + sin(p.z * 3.7) * 1.6)),
            abs(sin(p.z * 4.6 - p.y * 1.9 + sin(p.x * 3.3) * 1.6)));
        branches = min(branches, abs(sin(p.y * 3.4 + p.x * 1.3 - p.z * 0.9)));
        if (branches > mix(2.0, 0.2, bare) || season_noise(p.xz * 3.0 + p.y * 2.1) < fallen) {
            discard;
        }
        twig = smoothstep(0.3, 0.8, bare);
    }
    // Broad painted patches and small leaf-shaped flecks, with no external texture.
    float patch = sin(p.x * 5.5 + sin(p.y * 4.0)) * sin(p.z * 5.0 - p.y * 3.0);
    float fleck = smoothstep(0.66, 0.94, sin(p.x * 23.0 + p.z * 9.0) * sin(p.y * 25.0 - p.z * 17.0));
    vec3 leaves = season_tint(leaf_color.rgb, conifer ? 0.15 : 0.45, 1.0);
    // Needles stay green in the autumn.
    if (conifer) {
        leaves = mix(leaves, leaf_color.rgb, valley_season.y);
    }
    vec3 albedo = leaves * (painted_leaves ? 0.96 + patch * 0.075 + fleck * 0.14 : 1.0);
    // The spring: the crowns of the broadleaf trees are thick with pink and white blossom.
    if (painted_leaves && !conifer && valley_season.x > 0.0) {
        float bloom = smoothstep(0.2, 0.62, sin(p.x * 9.0 + p.z * 4.0) * sin(p.y * 10.0 - p.z * 7.0) + patch * 0.35);
        vec3 blossom = mix(vec3(1.0, 0.72, 0.84), vec3(1.0, 0.96, 0.97), step(0.5, fract(p.x * 1.7 + p.y * 2.3)));
        albedo = mix(albedo, blossom, bloom * valley_season.x * season_green(leaf_color.rgb));
    }
    albedo = mix(albedo, TWIG_COLOR * (0.85 + patch * 0.15), twig);
    // The winter: snow lies on the tops of the crowns, of the needles and of the bare branches.
    vec3 world_normal = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
    albedo = snowed(albedo, p.xz, snow_cover(p.xz * 3.0, world_normal.y) * (painted_leaves ? 1.0 : 0.8));
    ALBEDO = albedo;
    ROUGHNESS = 0.91;
    // Soft transmission makes backlit leaves warm instead of metallic.
    BACKLIGHT = painted_leaves ? albedo * 0.18 * (1.0 - twig) : vec3(0.0);
}
