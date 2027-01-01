// A flat figure (scripts/View3D/VoxelActor.cs): its picture faces the camera exactly, so no pixel is bent, and
// it takes up the place of someone standing upright.
shader_type spatial;
render_mode skip_vertex_transform, cull_disabled, specular_disabled;

#include "res://resources/shaders/upright.gdshaderinc"

uniform sampler2D art : source_color, filter_nearest, repeat_disable;

// The picture's coordinates times the depth, and the depth (see facing()).
varying vec3 flat_uv;

void vertex() {
	float depth;
	VERTEX = facing(VERTEX, MODEL_MATRIX, VIEW_MATRIX, INV_VIEW_MATRIX, PROJECTION_MATRIX, depth);
	NORMAL = VIEW_MATRIX[2].xyz;
	flat_uv = vec3(UV * depth, depth);
	// Tints come as they are seen on screen; the light needs them linear.
	if (!OUTPUT_IS_SRGB) { // the compatibility renderer wants them as they are
		COLOR.rgb = mix(pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
	}
}

void fragment() {
	vec4 texel = texture(art, flat_uv.xy / flat_uv.z) * COLOR;
	if (texel.a < 0.5) {
		discard;
	}
	ALBEDO = texel.rgb;
	ROUGHNESS = 1.0;
}

void light() {
	// Lit as what it is, a picture that faces the camera, and not as an upright board.
	DIFFUSE_LIGHT += max(LIGHT.z, 0.0) * ATTENUATION * LIGHT_COLOR / PI;
}
