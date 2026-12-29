// What the 2D game draws on the floor (warnings, rings, slashes), laid on the diorama view's floor: for
// each point of the screen, the floor point the camera sees there, looked up in a picture of the 2D world
// taken from straight above (scripts/View3D/DioramaOverlay.cs). The same sums as Diorama.Lens.ToWorld.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform sampler2D ground : filter_linear, repeat_disable;
uniform vec2 screen_size = vec2(1280.0, 720.0);
uniform float distance_px = 1000.0;
uniform float zoom = 1.0;
uniform float floor_px = 4.0;
uniform vec2 pitch = vec2(0.8, 0.6); // sine, cosine
uniform vec4 region = vec4(0.0, 0.0, 1.0, 1.0); // of the picture, from the middle of the screen

void fragment() {
	vec2 s = (UV - 0.5) * screen_size / (distance_px * zoom);
	float south = (floor_px * pitch.y + s.y * (distance_px - floor_px * pitch.x)) / (pitch.x + s.y * pitch.y);
	float east = s.x * (distance_px - floor_px * pitch.x - south * pitch.y);
	COLOR = texture(ground, (vec2(east, south) - region.xy) / region.zw);
}
