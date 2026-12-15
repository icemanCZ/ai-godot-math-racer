shader_type spatial;
render_mode world_vertex_coords, unshaded, cull_front, shadows_disabled;

// The soft dark outline of trees and bushes (Vegetation, Art.Outline's look): drawn as the overlay of the plants'
// MultiMesh, it sways with them in the wind (FoliageSway) and is pushed out along the normals, seen only from behind.
// It thins out in the distance, so a far hillside of trees does not turn dark. The crown of a broadleaf tree loses it
// in the winter, when only its bare branches are left (Foliage's `seasonal`).
#include "res://Shaders/FoliageSway.gdshaderinc"
#include "res://Shaders/Season.gdshaderinc"

uniform bool tree_motion = false;
uniform bool seasonal = false;
uniform vec4 outline_color : source_color = vec4(0.17, 0.22, 0.14, 1.0);
uniform float thickness = 0.035;

void vertex() {
    foliage_sway(VERTEX, NORMAL, INSTANCE_CUSTOM, MODEL_MATRIX, TIME, tree_motion);
    float distance_to_camera = distance(VERTEX, CAMERA_POSITION_WORLD);
    float fade = 1.0 - smoothstep(35.0, 110.0, distance_to_camera);
    // Bare in the late autumn and the winter (valley_season.w): the outline shrinks into the crown and is gone.
    float bare = seasonal ? smoothstep(0.35, 0.75, valley_season.w) : 0.0;
    VERTEX += normalize(NORMAL) * thickness * fade * (1.0 - bare) - normalize(NORMAL) * bare * 0.5;
}

void fragment() {
    if (seasonal && valley_season.w > 0.75) {
        discard;
    }
    ALBEDO = outline_color.rgb;
}
