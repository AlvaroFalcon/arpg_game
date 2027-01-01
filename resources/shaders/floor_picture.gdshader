// What the 2D game draws on the floor (warnings, rings, auras), as a sheet lying on the 3D floor: figures, props
// and walls stand in front of it (scripts/View3D/DioramaOverlay.cs).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

#include "res://resources/shaders/on_screen.gdshaderinc"

uniform sampler2D ground : filter_linear, repeat_disable;

void vertex() {
	// Nearer along its own line of sight, so it is seen in the same place and no stone of the floor sticks out of it.
	vec4 seen = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	POSITION = PROJECTION_MATRIX * vec4(seen.xyz * (1.0 - 0.06 / length(seen.xyz)), 1.0);
}

void fragment() {
	vec4 drawn = texture(ground, UV); // its colours are already times their alpha
	ALPHA = drawn.a;
	ALBEDO = as_drawn(drawn.rgb / max(drawn.a, 0.004), 1.5, OUTPUT_IS_SRGB);
}
