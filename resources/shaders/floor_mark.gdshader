// What a skill leaves on the floor (scripts/Combat/FloorMark.cs, docs/design/skill-art.md): cracks, frost, a shadow, burnt
// ground. Drawn on whole pixels of the world, whatever way the skill points.
shader_type canvas_item;
render_mode unshaded;

#include "res://resources/shaders/pixel_art.gdshaderinc"

uniform int look = 0; // FloorMark.Look
uniform float age = 0.0; // seconds
uniform float life = 1.0;
uniform float reach = 100.0; // radius, or length of the crack, in pixels
uniform float width = 50.0; // of the lane of the crack
uniform vec2 way = vec2(1.0, 0.0); // where the crack goes
uniform float side = 100.0; // of the square it is drawn on
uniform float seed = 0.0;

const vec3 VOID = vec3(0.11, 0.09, 0.11), STONE = vec3(0.49, 0.455, 0.42), STONE_DARK = vec3(0.224, 0.2, 0.22);
const vec3 E0 = vec3(0.541, 0.141, 0.063), E1 = vec3(0.816, 0.271, 0.102), E2 = vec3(0.961, 0.541, 0.165), E3 = vec3(1.0, 0.788, 0.353), E4 = vec3(1.0, 0.953, 0.722);
const vec3 F0 = vec3(0.122, 0.31, 0.612), F1 = vec3(0.247, 0.561, 0.878), F2 = vec3(0.514, 0.776, 1.0), F3 = vec3(0.804, 0.933, 1.0);

// The colour of something that glows as it cools: 1 white-hot, 0 dead.
vec3 ember(float heat) {
	return heat > 0.8 ? E4 : (heat > 0.6 ? E3 : (heat > 0.4 ? E2 : (heat > 0.22 ? E1 : (heat > 0.08 ? E0 : VOID))));
}

// A crack at distance `d` (signed: up is negative) from its middle, `w` wide each side.
vec4 crack(float d, float w, float heat) {
	float a = abs(d);
	if (a > w + 1.0 || w < 0.4) {
		return vec4(0.0);
	}
	if (a > w) { // its lit edge, below; the shaded one is ink
		return d > 0.0 ? vec4(STONE, 1.0) : vec4(INK, 1.0);
	}
	return vec4(a > w - 1.0 ? mix(INK, ember(heat - 0.35), step(0.36, heat)) : ember(heat - (a / max(w, 1.0)) * 0.3), 1.0);
}

vec4 over(vec4 below, vec4 above) {
	return above.a > 0.0 ? above : below;
}

vec4 split_ground(vec2 p) {
	vec2 q = vec2(dot(p, way), dot(p, vec2(-way.y, way.x)));
	float grown = reach * clamp(age / 0.16, 0.0, 1.0);
	if (q.x < -6.0 || q.x > grown + 2.0) {
		return vec4(0.0);
	}
	float heat = 1.05 - age / life * 1.25;
	float lean = way.x < 0.0 ? -1.0 : 1.0; // so the lit edge is the lower one on screen
	vec4 c = vec4(0.0);
	// branches first: the crack goes over them
	float step_ = 30.0;
	for (float k = floor(q.x / step_) - 1.0; k <= floor(q.x / step_) + 1.0; k += 1.0) {
		if (k < 0.0) {
			continue;
		}
		vec2 from = vec2((k + 0.3 + 0.4 * hash1(k + seed)) * step_, 0.0);
		float up = mod(k, 2.0) < 1.0 ? 1.0 : -1.0;
		vec2 d = normalize(vec2(0.75, up));
		vec2 b = q - from;
		float along = dot(b, d), long_ = width * (0.42 + 0.2 * hash1(k + seed + 7.0)) * clamp((grown - from.x) / 30.0, 0.0, 1.0);
		if (along > 0.0 && along < long_) {
			float off = dot(b, vec2(-d.y, d.x)) + zigzag(along / 7.0, seed + k * 3.0) * 2.5;
			c = over(c, crack(off * lean, 1.6 * (1.0 - along / long_) + 0.4, heat - 0.35));
		}
	}
	float middle = zigzag(q.x / 15.0, seed) * 7.0 + zigzag(q.x / 5.0, seed + 40.0) * 2.0;
	float w = (3.0 + 2.6 * hash1(floor(q.x / 9.0) + seed)) * clamp((grown - q.x) / 26.0, 0.0, 1.0) * clamp((q.x + 6.0) / 12.0, 0.0, 1.0);
	return over(c, crack((q.y - middle) * lean, w, heat));
}

vec4 broken_ground(vec2 p) {
	float r = length(p), a = atan(p.y, p.x);
	float grown = reach * clamp(age / 0.12, 0.0, 1.0);
	vec4 c = vec4(0.0);
	const float N = 9.0;
	float sector = 6.2831853 / N;
	// rings of the slab that sank, in pieces
	for (float k = 0.0; k < 2.0; k += 1.0) {
		float at = reach * (0.42 + 0.34 * k) + zigzag(a / sector * 2.0, seed + k * 20.0) * 5.0;
		if (at < grown && hash1(floor((a + 3.2) / sector) + seed + k * 9.0) > 0.35) {
			c = over(c, crack(r - at, 1.0, 0.0));
		}
	}
	for (float i = 0.0; i < N; i += 1.0) {
		float way_ = (i + 0.5 * hash1(i + seed)) * sector;
		vec2 d = vec2(cos(way_), sin(way_));
		float along = dot(p, d), long_ = min(grown, reach * (0.72 + 0.28 * hash1(i + seed + 5.0)));
		if (along > 0.0 && along < long_) {
			float off = dot(p, vec2(-d.y, d.x)) + zigzag(along / 9.0, seed + i * 5.0) * min(along * 0.3, 5.0);
			c = over(c, crack(d.x < 0.0 ? -off : off, 4.6 * (1.0 - along / long_) + 0.5, 0.0));
		}
	}
	// where the blow fell
	float hole = reach * 0.17 + zigzag(a * 2.2, seed + 3.0) * 4.0;
	if (r < hole) {
		c = vec4(clouds(p / 4.0 + seed) > 0.55 ? STONE_DARK : (r > hole - 1.5 ? INK : VOID), 1.0);
	}
	// the dust it blows outwards
	float wave = age / 0.32;
	if (wave < 1.0) {
		float front = reach * (1.0 - (1.0 - wave) * (1.0 - wave));
		float back = r - (front - 16.0 * (1.0 - wave) - 5.0);
		if (r < front && back > 0.0 && clouds(p / 5.0 + seed) * 0.6 + back / 22.0 > 0.35 + 0.6 * wave) {
			c = vec4(front - r < 3.0 ? vec3(0.847, 0.769, 0.612) : (front - r < 8.0 ? vec3(0.682, 0.584, 0.455) : vec3(0.522, 0.439, 0.345)), 1.0);
		}
	}
	return c;
}

vec4 frost(vec2 p) {
	float r = length(p), a = atan(p.y, p.x);
	float wave = 1.0 - pow(1.0 - clamp(age / 0.2, 0.0, 1.0), 2.0);
	// needles of ice around the edge
	float edge = reach * wave * (1.0 - 0.13 * abs(zigzag(a * 9.0, seed)) - 0.05 * hash1(floor(a * 30.0)));
	if (r > edge) {
		return vec4(0.0);
	}
	float ferns = abs(zigzag(a * 14.0 + zigzag(r / 9.0, seed) * 0.8, seed + 3.0)) * 0.55 + clouds(p / 6.0 + seed) * 0.6;
	float rim = edge - r;
	if (rim < 2.0) {
		return vec4(vec3(1.0), 1.0);
	}
	if (rim < 3.0 + 6.0 * ferns) {
		return vec4(F3, 0.9);
	}
	float inside = smoothstep(0.0, 0.85, r / max(edge, 1.0));
	// Mostly a thin film the floor shows through, and white only along the veins.
	return ferns > 0.98 - 0.16 * inside ? vec4(F3, 0.8) : (ferns > 0.78 - 0.14 * inside ? vec4(F2, 0.6) : (ferns > 0.5 - 0.1 * inside ? vec4(F1, 0.45) : vec4(F0, 0.38)));
}

// Before something heavy falls: its shadow, and the ring it will fill, closing in as it comes.
vec4 falling(vec2 p) {
	float r = length(p), a = atan(p.y, p.x), t = clamp(age / life, 0.0, 1.0);
	if (abs(r - reach + 1.5) < 1.5 && fract(a / 6.2831853 * 14.0 + age * 0.4) < 0.72) {
		return vec4(abs(r - reach + 1.5) < 0.6 ? E3 : E2, 1.0);
	}
	float closing = mix(reach, reach * 0.3, t);
	if (abs(r - closing) < 1.0) {
		return vec4(E3, 1.0);
	}
	float dark = reach * mix(0.22, 0.62, t * t);
	if (r < dark && 1.35 * (1.0 - r / dark) + 0.15 > dots(p)) {
		return vec4(INK, 0.75);
	}
	return vec4(0.0); // no tint inside: a filled circle is what a boss's warning looks like
}

vec4 burnt(vec2 p) {
	float r = length(p), a = atan(p.y, p.x), t = age / life;
	float edge = reach * (0.84 + 0.16 * zigzag(a * 5.0, seed));
	float black = 1.0 - r / edge;
	if (black <= 0.0) {
		return vec4(0.0);
	}
	float heat = 1.1 - t * 1.5 - 0.35 * r / reach;
	float veins = abs(clouds(p / 9.0 + seed) - 0.5) + 0.35 * abs(clouds(p / 4.0 + seed + 9.0) - 0.5);
	if (veins < 0.055 && heat > 0.05) {
		return vec4(ember(heat - veins * 4.0), 1.0);
	}
	if (black * 2.6 + 0.1 < dots(p)) {
		return vec4(0.0);
	}
	return vec4(clouds(p / 3.0 + seed) > 0.62 ? STONE_DARK : (clouds(p / 5.0) > 0.45 ? VOID : INK), 0.92);
}

void fragment() {
	vec2 p = floor((UV - 0.5) * side) + 0.5;
	vec4 c = look == 0 ? split_ground(p) : (look == 1 ? broken_ground(p) : (look == 2 ? frost(p) : (look == 3 ? falling(p) : burnt(p))));
	// It goes in patches, never by fading: the pictures beside it have no half colours.
	float gone = clamp((age / life - 0.7) / 0.3, 0.0, 1.0);
	if (look != 3 && gone > 0.0 && clouds(p / 7.0 + seed + 5.0) * 0.7 + dots(p) * 0.3 < gone * 1.02) {
		c.a = 0.0;
	}
	COLOR = c;
}
