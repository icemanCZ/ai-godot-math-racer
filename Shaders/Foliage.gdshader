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
// A number of the tree (from its root) or of the bush (from where it stands), 0 to 1: which of them blossom, and how.
varying float tree_pick;

const vec3 TWIG_COLOR = vec3(0.36, 0.27, 0.2);

void vertex() {
    leaf_position = VERTEX;
    tree_pick = season_hash(floor((tree_motion ? INSTANCE_CUSTOM.rgb : VERTEX).xz * 0.7) + 0.5);
    foliage_sway(VERTEX, NORMAL, INSTANCE_CUSTOM, MODEL_MATRIX, TIME, tree_motion);
}

void fragment() {
    vec3 p = leaf_position;
    // Each tree turns and loses its leaves in its own time (tree_pick), so the year moves through a wood rather than
    // over it at once. The autumn thins the leaves and the winter takes them all: only the branches are left.
    vec4 tree_season = valley_season;
    tree_season.y = clamp(valley_season.y * 1.5 - tree_pick * 0.5, 0.0, 1.0);
    float bare = seasonal > 0 ? clamp(valley_season.w * 1.25 - tree_pick * 0.25, 0.0, 1.0) : 0.0;
    float fallen = seasonal > 0 ? tree_season.y * 0.3 : 0.0;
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
    vec3 leaves = season_tint_by(leaf_color.rgb, conifer ? 0.15 : 0.45, 1.0, tree_season);
    // Needles stay green in the autumn.
    if (conifer) {
        leaves = mix(leaves, leaf_color.rgb, tree_season.y);
    }
    vec3 albedo = leaves * (painted_leaves ? 0.96 + patch * 0.075 + fleck * 0.14 : 1.0);
    // The spring: most broadleaf trees are thick with white or pink blossom, a few bushes are golden, and the rest
    // put out fresh leaves with a fleck of blossom here and there. Each tree opens in its own time, a few flowers first.
    if (painted_leaves && !conifer && valley_season.x > 0.0) {
        float pattern = sin(p.x * 9.0 + p.z * 4.0) * sin(p.y * 10.0 - p.z * 7.0) + patch * 0.35;
        float open = clamp(valley_season.x * 1.6 - tree_pick * 0.6, 0.0, 1.0);
        float flowering = tree_pick < 0.65 ? 1.0 : 0.2;
        float bloom = smoothstep(
            mix(1.5, mix(0.5, -0.4, flowering), open), mix(1.7, mix(0.8, 0.25, flowering), open), pattern);
        float flecks = step(1.0 - 0.38 * open, season_hash(floor(p.xz * 11.0) + floor(p.y * 11.0) * 3.1)) * flowering;
        vec3 blossom = tree_pick < 0.3 ? vec3(1.0, 0.97, 0.96)
            : tree_pick < 0.52 ? vec3(1.0, 0.68, 0.82)
            : tree_pick < 0.65 ? vec3(0.98, 0.82, 0.92)
            : vec3(1.0, 0.93, 0.95);
        if (seasonal == 0 && tree_pick > 0.82) {
            blossom = vec3(1.0, 0.84, 0.18);
            bloom = smoothstep(mix(1.5, -0.3, open), mix(1.7, 0.3, open), pattern);
        }
        blossom = mix(blossom, vec3(1.0), flecks * 0.45);
        albedo = mix(albedo, blossom, max(bloom, flecks * 0.8) * min(open * 4.0, 1.0) * season_green(leaf_color.rgb));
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
