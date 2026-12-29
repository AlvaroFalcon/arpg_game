// A tint over a voxel model that stands (hit flashes, the editor's highlight), as the material overlay of the
// tinted one: the same place as prop.gdshader gives it. Not a per-instance uniform in that shader, because the
// compatibility renderer of Godot 4.1 has none and drew every prop white.
shader_type spatial;
render_mode skip_vertex_transform, unshaded, blend_mix;

#include "res://resources/shaders/upright.gdshaderinc"

// Alpha is how much.
uniform vec4 tint : source_color = vec4(0.0);

void vertex() {
	VERTEX = leaning(VERTEX, MODEL_MATRIX, VIEW_MATRIX, PROJECTION_MATRIX);
}

void fragment() {
	ALBEDO = tint.rgb;
	ALPHA = tint.a;
}
