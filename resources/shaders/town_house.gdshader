// The town's houses (scripts/View3D/TownHouses.cs): pixel art at 32 pixels to the metre on every face. What the
// art marks as lit (alpha 0: window panes, lanterns) shines by itself. Opens a window over the player behind it.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;

#include "res://resources/shaders/player_window.gdshaderinc"

uniform sampler2D art : source_color, filter_nearest_mipmap_anisotropic, repeat_enable;
uniform float shine = 1.1;

void fragment() {
	vec4 texel = texture(art, UV);
	ALBEDO = texel.rgb;
	EMISSION = texel.rgb * (1.0 - texel.a) * shine;
	ROUGHNESS = 1.0;
	if (hides_player(VERTEX, FRAGCOORD.xy, VIEW_MATRIX, INV_VIEW_MATRIX, PROJECTION_MATRIX)) {
		discard;
	}
}
