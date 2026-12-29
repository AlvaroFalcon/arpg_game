// A flat figure (scripts/View3D/VoxelActor.cs): its picture faces the camera exactly, so no pixel is bent, and
// it takes up the place of someone standing upright.
shader_type spatial;
render_mode skip_vertex_transform, cull_disabled, specular_disabled;

#include "res://resources/shaders/upright.gdshaderinc"

uniform sampler2D art : source_color, filter_nearest, repeat_disable;

// The picture's coordinates times the depth, and the depth: dividing them undoes the perspective that the
// graphics card would give the picture for its uneven depth.
varying vec3 flat_uv;

void vertex() {
	vec3 feet = MODEL_MATRIX[3].xyz;
	vec2 at = VERTEX.xy * length(MODEL_MATRIX[0].xyz);
	float depth = 1.0;
	if (for_a_light(INV_VIEW_MATRIX)) {
		VERTEX = (VIEW_MATRIX * vec4(feet + vec3(at, 0.0), 1.0)).xyz;
	} else {
		VERTEX = at_depth((VIEW_MATRIX * vec4(feet, 1.0)).xyz + vec3(at, 0.0), feet.z + FORWARD, VIEW_MATRIX, PROJECTION_MATRIX);
		depth = PROJECTION_MATRIX[3][3] == 0.0 ? VERTEX.z : 1.0;
	}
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
