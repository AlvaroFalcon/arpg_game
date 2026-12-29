// The see-through window around the player, shared by everything tall enough to hide them (HD-2D view,
// docs/design/art-pipeline.md -> "Voxels"): walls, cave rock and the town's houses. Only what is actually
// between the camera and the player AND overlaps their silhouette on screen fades, with a screen-door
// dither, so you can always see yourself and what you are fighting. Both tests run in view space, where
// view x/y is screen position (brought to the player's distance when the camera has perspective) and view z
// is depth. (The first version faded any wall near the player on the camera's side, so a wall you were
// merely standing next to turned to noise.)

// The player's feet, in world space: a global uniform ([shader_globals] in project.godot) that VoxelStage
// sets once per frame for every wall, rock and house.
global uniform vec3 player_pos;
// Silhouette ellipse around the player's chest, in metres on screen.
uniform vec2 fade_radii = vec2(1.1, 1.5);
uniform float chest_height = 0.75;

bool hides_player(vec3 vertex, vec2 pixel, mat4 view, mat4 projection) {
	vec3 player_view = (view * vec4(player_pos + vec3(0.0, chest_height, 0.0), 1.0)).xyz;
	// In front of the player (closer to the camera), with a margin so the wall
	// the player is leaning against isn't counted.
	if (vertex.z <= player_view.z + 0.35) {
		return false;
	}
	// With a perspective camera, where it is seen at the player's distance.
	vec2 seen = projection[3][3] == 0.0 ? vertex.xy * (player_view.z / vertex.z) : vertex.xy;
	float dist = length((seen - player_view.xy) / fade_radii);
	float noise = fract(sin(dot(floor(pixel / 2.0), vec2(12.9898, 78.233))) * 43758.5453);
	return noise < (1.0 - smoothstep(0.55, 1.0, dist)) * 0.85;
}
