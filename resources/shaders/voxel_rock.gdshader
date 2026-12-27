// Cave rock (docs/design/art-pipeline.md -> "Cave walls"): the colour comes from
// world space, so one continuous wall mesh shows no seam per tile. Drawn like the floors:
// on the art's pixel grid (32 per metre), in the five tones of the theme's wall, as boulders
// with a dark joint, a lit edge up and to the left and a shaded one down and to the right.
// The top is a tone darker than the floor, so the open ground stands out. Dithers away in
// front of the player like voxel_wall.gdshader (same test, same uniforms driven by VoxelStage).
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;

uniform vec4 ramp[5] : source_color;
global uniform vec3 player_pos;
uniform vec2 fade_radii = vec2(1.1, 1.5);
uniform float chest_height = 0.75;

varying vec3 world_pos;
varying vec3 world_normal;

float hash(vec3 p) {
	return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

const float PIXELS = 32.0;

vec2 hash2(vec2 p) {
	return vec2(hash(vec3(p, 1.0)), hash(vec3(p, 7.0)));
}

// Boulders: how far this point is from the joint around its own (x), and a number of its own (y).
vec2 boulder(vec2 p) {
	vec2 cell = floor(p);
	float near = 9.0;
	float next = 9.0;
	float id = 0.0;
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 c = cell + vec2(float(x), float(y));
			float d = distance(p, c + 0.15 + 0.7 * hash2(c));
			if (d < near) {
				next = near;
				near = d;
				id = hash(vec3(c, 3.0));
			} else if (d < next) {
				next = d;
			}
		}
	}
	return vec2(next - near, id);
}

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	// Snap to the pixel grid (nudged inwards so faces on a grid line don't flicker).
	vec3 q = (floor((world_pos - world_normal * 0.01) * PIXELS) + 0.5) / PIXELS;
	bool top = world_normal.y > 0.6;
	// On a side the boulders are stacked: wider than tall. (x + z) follows any wall around its corners.
	vec2 face = top ? q.xz : vec2(q.x + q.z, -q.y * 1.5);
	float size = top ? 1.15 : 1.5;
	float joint = 0.055;
	vec2 here = boulder(face * size);
	float tone = top ? 1.0 : 2.0;
	tone += here.y > 0.66 ? 1.0 : 0.0;
	vec2 lit = vec2(2.0 / PIXELS) * size;
	if (here.x < joint) {
		tone = 0.0;
	} else if (boulder(face * size - lit).x < joint) {
		tone += 1.0;
	} else if (boulder(face * size + lit).x < joint) {
		tone -= 1.0;
	}
	float speck = hash(q * PIXELS);
	tone += speck > 0.975 ? 1.0 : (speck < 0.025 ? -1.0 : 0.0);
	ALBEDO = ramp[int(clamp(tone, 0.0, 4.0))].rgb;
	ROUGHNESS = 1.0;

	vec3 player_view = (VIEW_MATRIX * vec4(player_pos + vec3(0.0, chest_height, 0.0), 1.0)).xyz;
	if (VERTEX.z > player_view.z + 0.35) {
		float dist = length((VERTEX.xy - player_view.xy) / fade_radii);
		if (dist < 1.0) {
			float t = 1.0 - smoothstep(0.55, 1.0, dist);
			float noise = fract(sin(dot(floor(FRAGCOORD.xy / 2.0), vec2(12.9898, 78.233))) * 43758.5453);
			if (noise < t * 0.85) {
				discard;
			}
		}
	}
}
