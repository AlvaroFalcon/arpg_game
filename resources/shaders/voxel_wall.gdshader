// A wall of the tilesets, one flat colour per surface, that opens a window over the player behind it.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;

#include "res://resources/shaders/player_window.gdshaderinc"

uniform vec4 albedo : source_color = vec4(1.0);

void fragment() {
	ALBEDO = albedo.rgb;
	ROUGHNESS = 1.0;
	if (hides_player(VERTEX, FRAGCOORD.xy, VIEW_MATRIX, INV_VIEW_MATRIX, PROJECTION_MATRIX)) {
		discard;
	}
}
