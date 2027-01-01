// Everything that stands on the floor leans back in the picture, so that faces read from a camera that looks
// down (scripts/View3D/VoxelActor.cs). Its depth does not: each point is as far as it would be on someone
// standing upright, along its own line of sight. It is seen in the same place, and a head never goes into the
// wall behind it (docs/design/art-pipeline.md -> "Standing in front of a wall").

// How far in front of its feet (metres) a thing counts as standing: the eaves of a house someone is leaning
// against reach 0.4, and the player's feet stay 0.375 away from any wall.
const float FORWARD = 0.1;

// Where the camera is: a global uniform that VoxelStage sets once per frame.
global uniform vec3 camera_pos;

// Whether it is a light asking what shadow to throw, and not the camera.
bool for_a_light(mat4 inv_view) {
	return distance(inv_view[3].xyz, camera_pos) > 0.5;
}

// Where `seen` (view space) ends up when it is slid along its line of sight to the depth `z` of the world.
vec3 at_depth(vec3 seen, float z, mat4 view, mat4 projection) {
	vec3 south = view[2].xyz;
	float to = z + view[3].x * south.x + view[3].y * south.y + view[3].z * south.z;
	return projection[3][3] == 0.0 ? seen * (to / dot(south, seen)) : seen + vec3(0.0, 0.0, (to - dot(south, seen)) / south.z);
}

// A point of a picture that faces the camera exactly and takes up the place of someone standing upright (view space). The
// picture's coordinates have to be multiplied by `depth` here and divided by it in the fragment: that undoes the perspective
// that the graphics card would give the picture for its uneven depth.
vec3 facing(vec3 point, mat4 model, mat4 view, mat4 inv_view, mat4 projection, out float depth) {
	vec3 feet = model[3].xyz;
	vec2 at = point.xy * length(model[0].xyz);
	depth = 1.0;
	if (for_a_light(inv_view)) {
		return (view * vec4(feet + vec3(at, 0.0), 1.0)).xyz;
	}
	vec3 seen = at_depth((view * vec4(feet, 1.0)).xyz + vec3(at, 0.0), feet.z + FORWARD, view, projection);
	depth = projection[3][3] == 0.0 ? seen.z : 1.0;
	return seen;
}

// The size of a voxel model without its lean (and with its mirroring).
vec3 upright_size(mat4 model) {
	return vec3(model[0].x, length(model[1].xyz), length(model[2].xyz));
}

// A point of a voxel model, in view space: seen leaning back, as far as it would be upright.
vec3 leaning(vec3 point, mat4 model, mat4 view, mat4 projection) {
	return at_depth((view * model * vec4(point, 1.0)).xyz, model[3].z + point.z * upright_size(model).z + FORWARD, view, projection);
}
