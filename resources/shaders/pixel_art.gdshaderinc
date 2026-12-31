// What the effects drawn in a shader share, so that they look like the sprites beside them: whole pixels of the world, the
// palette's own colours (tools/art/sculpt/palette.json) and hard edges, with dithering where one thing thins out into another.

const vec3 INK = vec3(0.075, 0.043, 0.051); // the sprites' outline, 130b0d

float hash1(float n) {
	return fract(sin(n * 12.9898) * 43758.5453);
}

float hash2(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

// Smooth noise, 0 to 1.
float clouds(vec2 p) {
	vec2 i = floor(p), f = p - i;
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash2(i), hash2(i + vec2(1.0, 0.0)), f.x), mix(hash2(i + vec2(0.0, 1.0)), hash2(i + vec2(1.0, 1.0)), f.x), f.y);
}

// A broken line: -1 to 1, with a corner at each whole t.
float zigzag(float t, float seed) {
	float i = floor(t);
	return mix(hash1(i + seed), hash1(i + 1.0 + seed), t - i) * 2.0 - 1.0;
}

// The 4x4 pattern of dots a painter thins a colour with: 0 to 1.
float dots(vec2 p) {
	vec2 c = mod(p, 4.0);
	vec2 h = floor(c / 2.0), l = mod(c, 2.0);
	float low = mod(l.x * 2.0 + l.y * 3.0, 4.0), high = mod(h.x * 2.0 + h.y * 3.0, 4.0);
	return (low * 4.0 + high + 0.5) / 16.0;
}
