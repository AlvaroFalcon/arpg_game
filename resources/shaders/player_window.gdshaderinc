// The see-through window around the player, shared by everything tall enough to hide them (HD-2D view,
// docs/design/art-pipeline.md -> "Voxels"): walls, cave rock and the town's houses. Only what is actually
// between the camera and the player AND overlaps their silhouette on screen opens, clean in the middle and with
// a regular dither around it, so you can always see yourself and what you are fighting. In front of the player
// means south of their feet: figures count as standing upright there (figure.gdshader). Comparing distances to the camera
// instead turned the top of any wall behind the player to noise, because it is nearer than their chest.
// The overlap is tested in view space, where x/y is the screen position (brought to the player's distance
// when the camera has perspective).

#include "res://resources/shaders/upright.gdshaderinc"

// The player's feet, in world space: a global uniform ([shader_globals] in project.godot) that VoxelStage
// sets once per frame for every wall, rock and house.
global uniform vec3 player_pos;
// How open the window is, 0 to 1: VoxelStage opens it only while a wall stands right in front of the player.
global uniform float player_window;
// Silhouette ellipse around the middle of the player's figure, in metres on screen.
uniform vec2 fade_radii = vec2(1.1, 1.3);
uniform float middle = 0.62;

// The pixels of a 4×4 square in the order they go, from 0 to 1.
float ordered(vec2 pixel) {
	vec2 a = floor(pixel), b = floor(pixel * 0.5);
	return fract(a.x * 0.5 + a.y * a.y * 0.75) + fract(b.x * 0.5 + b.y * b.y * 0.75) * 0.25;
}

bool hides_player(vec3 vertex, vec2 pixel, mat4 view, mat4 inv_view, mat4 projection) {
	// The window is for the eyes: for a light, the wall is whole and so is its shadow.
	if (player_window < 0.02 || for_a_light(inv_view) || (inv_view * vec4(vertex, 1.0)).z <= player_pos.z + 0.15) {
		return false;
	}
	vec3 player_view = (view * vec4(player_pos, 1.0)).xyz + vec3(0.0, middle, 0.0);
	// With a perspective camera, where it is seen at the player's distance.
	vec2 seen = projection[3][3] == 0.0 ? vertex.xy * (player_view.z / vertex.z) : vertex.xy;
	float dist = length((seen - player_view.xy) / (fade_radii * player_window));
	return ordered(floor(pixel / 2.0)) < 1.0 - smoothstep(0.55, 1.0, dist);
}
