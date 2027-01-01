// A voxel model that stands on the floor (scripts/View3D/VoxelActor.cs): shown leaning back, but taking up the
// place it would have upright. Colours travel per vertex, as the sprite's own sRGB bytes.
shader_type spatial;
render_mode skip_vertex_transform, specular_disabled;

#include "res://resources/shaders/upright.gdshaderinc"

// 1 for what shines by itself (flames, crystals).
uniform float shines = 0.0;

varying vec3 leaning_normal;

void vertex() {
	vec3 size = upright_size(MODEL_MATRIX);
	leaning_normal = normalize(mat3(VIEW_MATRIX) * (mat3(MODEL_MATRIX) * NORMAL));
	NORMAL = normalize(mat3(VIEW_MATRIX) * (NORMAL * size));
	if (for_a_light(INV_VIEW_MATRIX)) {
		VERTEX = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz + VERTEX * size, 1.0)).xyz;
	} else {
		VERTEX = leaning(VERTEX, MODEL_MATRIX, VIEW_MATRIX, PROJECTION_MATRIX);
	}
	if (!OUTPUT_IS_SRGB) { // the compatibility renderer wants them as they are
		COLOR.rgb = mix(pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
	}
}

void fragment() {
	ALBEDO = COLOR.rgb * (1.0 - shines);
	EMISSION = COLOR.rgb * shines;
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += max(dot(leaning_normal, LIGHT), 0.0) * ATTENUATION * LIGHT_COLOR / PI;
}
