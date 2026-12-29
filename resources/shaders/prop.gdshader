// A voxel model that stands on the floor (scripts/View3D/VoxelActor.cs): shown leaning back, but taking up the
// place it would have upright. Colours travel per vertex, as the sprite's own sRGB bytes.
shader_type spatial;
render_mode skip_vertex_transform, specular_disabled;

#include "res://resources/shaders/upright.gdshaderinc"

// 1 for what shines by itself (flames, crystals).
uniform float shines = 0.0;
// A tint over it: hit flashes, the editor's highlight. Alpha is how much.
instance uniform vec4 tint : source_color = vec4(0.0);

varying vec3 leaning_normal;

void vertex() {
	vec3 feet = MODEL_MATRIX[3].xyz;
	// The model upright: its own axes with the size (and the mirroring) of the leaning one.
	vec3 size = vec3(MODEL_MATRIX[0].x, length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	vec3 standing = feet + VERTEX * size;
	leaning_normal = normalize(mat3(VIEW_MATRIX) * (mat3(MODEL_MATRIX) * NORMAL));
	NORMAL = normalize(mat3(VIEW_MATRIX) * (NORMAL * size));
	if (for_a_light(INV_VIEW_MATRIX)) {
		VERTEX = (VIEW_MATRIX * vec4(standing, 1.0)).xyz;
	} else {
		VERTEX = at_depth((VIEW_MATRIX * MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, standing.z + FORWARD, VIEW_MATRIX, PROJECTION_MATRIX);
	}
	COLOR.rgb = mix(pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
}

void fragment() {
	ALBEDO = COLOR.rgb * (1.0 - tint.a) * (1.0 - shines);
	EMISSION = COLOR.rgb * (1.0 - tint.a) * shines + tint.rgb * tint.a;
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += max(dot(leaning_normal, LIGHT), 0.0) * ATTENUATION * LIGHT_COLOR / PI;
}
