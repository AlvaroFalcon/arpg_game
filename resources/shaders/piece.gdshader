// Loose pieces of a skill's effect (scripts/View3D/FxPieces.cs), many in one MultiMesh: each a frame of its sheet, standing
// like a flat figure (figure.gdshader). INSTANCE_CUSTOM: the frame, and 1 if it is mirrored.
shader_type spatial;
render_mode skip_vertex_transform, cull_disabled, specular_disabled;

#include "res://resources/shaders/upright.gdshaderinc"
#include "res://resources/shaders/on_screen.gdshaderinc"

uniform sampler2D art : source_color, filter_nearest, repeat_disable;
uniform float frames = 1.0;
uniform float shines = 0.0; // 1 for fire: its own colours, whatever the light

varying vec3 flat_uv;

void vertex() {
	vec3 feet = MODEL_MATRIX[3].xyz;
	float depth = 1.0;
	if (for_a_light(INV_VIEW_MATRIX)) {
		VERTEX = (VIEW_MATRIX * vec4(feet + vec3(VERTEX.xy, 0.0), 1.0)).xyz;
	} else {
		VERTEX = at_depth((VIEW_MATRIX * vec4(feet, 1.0)).xyz + vec3(VERTEX.xy, 0.0), feet.z + FORWARD, VIEW_MATRIX, PROJECTION_MATRIX);
		depth = PROJECTION_MATRIX[3][3] == 0.0 ? VERTEX.z : 1.0;
	}
	NORMAL = VIEW_MATRIX[2].xyz;
	vec2 uv = vec2((INSTANCE_CUSTOM.x + mix(UV.x, 1.0 - UV.x, INSTANCE_CUSTOM.y)) / frames, UV.y);
	flat_uv = vec3(uv * depth, depth);
}

void fragment() {
	vec4 texel = texture(art, flat_uv.xy / flat_uv.z);
	if (texel.a < 0.5) {
		discard;
	}
	ALBEDO = texel.rgb * (1.0 - shines);
	EMISSION = (OUTPUT_IS_SRGB ? texel.rgb : before_film(texel.rgb, 1.3)) * shines;
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += max(LIGHT.z, 0.0) * ATTENUATION * LIGHT_COLOR / PI;
}
