// What a dodge or a Blink leaves behind (scripts/Dodge.cs): the outline of the body, in ink with a lit edge, that breaks up in
// patches. It stands where the body was, like any figure (figure.gdshader). Never by fading: nothing beside it has half colours.
shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled;

#include "res://resources/shaders/upright.gdshaderinc"
#include "res://resources/shaders/pixel_art.gdshaderinc"
#include "res://resources/shaders/on_screen.gdshaderinc"

uniform sampler2D art : source_color, filter_nearest, repeat_disable;
uniform float age = 0.0; // 0 whole, 1 gone
uniform vec3 rim = vec3(0.514, 0.776, 1.0);
uniform float seed = 0.0;

varying vec3 flat_uv;

void vertex() {
	float depth;
	VERTEX = facing(VERTEX, MODEL_MATRIX, VIEW_MATRIX, INV_VIEW_MATRIX, PROJECTION_MATRIX, depth);
	flat_uv = vec3(UV * depth, depth);
}

void fragment() {
	vec2 uv = flat_uv.xy / flat_uv.z, px = 1.0 / vec2(textureSize(art, 0)), p = floor(uv / px);
	if (texture(art, uv).a < 0.5 || clouds(p / 3.5 + seed) * 0.75 + dots(p) * 0.25 < age * 1.02) {
		discard;
	}
	float around = min(min(texture(art, uv + vec2(px.x, 0.0)).a, texture(art, uv - vec2(px.x, 0.0)).a),
			min(texture(art, uv + vec2(0.0, px.y)).a, texture(art, uv - vec2(0.0, px.y)).a));
	ALBEDO = as_drawn(around < 0.5 ? rim : INK, 1.5, OUTPUT_IS_SRGB);
}
