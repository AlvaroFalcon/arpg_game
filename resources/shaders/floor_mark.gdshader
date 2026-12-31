// What a skill leaves on the floor (scripts/Combat/FloorMark.cs, docs/design/skill-art.md): cracks, frost, a shadow, burnt
// ground, oil, blood. Drawn on whole pixels of the world, whatever way the skill points.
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
const vec3 O0 = vec3(0.271, 0.157, 0.106), O1 = vec3(0.612, 0.353, 0.071), O2 = vec3(0.878, 0.604, 0.141), O3 = vec3(1.0, 0.812, 0.31), O4 = vec3(1.0, 0.941, 0.627);
const vec3 B0 = vec3(0.173, 0.039, 0.063), B1 = vec3(0.353, 0.071, 0.094), B2 = vec3(0.557, 0.141, 0.133), B3 = vec3(0.737, 0.29, 0.235);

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

// A pool of oil that spreads: dark, with a lit rim and glints that drift over it.
vec4 oil(vec2 p) {
	float r = length(p);
	vec2 d = p / max(r, 0.01);
	float grown = 1.0 - pow(1.0 - clamp(age / 0.22, 0.0, 1.0), 2.0);
	float lobes = min(0.24 * reach, 26.0); // a big pool is not more ragged: its edge says how far it reaches
	float edge = grown * (reach - lobes * (1.0 - smoothstep(0.25, 0.7, clouds(d * max(2.6, reach / 36.0) + seed))));
	float rim = edge - r;
	// drops it leaves around it
	vec2 cell = floor(p / 13.0);
	vec2 mid = (cell + 0.5 + 0.5 * (vec2(hash2(cell + seed), hash2(cell + seed + 9.0)) - 0.5)) * 13.0;
	float bead = 1.0 + 2.6 * hash2(cell + seed + 4.0) - length(p - mid);
	if (rim < 1.0 && bead > 0.0 && length(mid) < reach * grown - 4.0) {
		rim = bead + 0.6;
	}
	if (rim < 0.0) {
		return vec4(0.0);
	}
	if (rim < 1.0) {
		return vec4(INK, 1.0);
	}
	if (rim < 2.2) {
		return vec4(p.y + p.x * 0.4 > 0.0 ? O2 : O1, 1.0);
	}
	// Glints are short: the light catches the crest of a ripple here and there, not all along it.
	float ripple = clouds(vec2(p.x / 21.0 + p.y / 40.0, p.y / 9.0) + seed + age * 0.4);
	float crest = abs(ripple - 0.7), lit = clouds(p / 13.0 + seed + 31.0);
	if (crest < 0.035 && lit > 0.56) {
		return vec4(crest < 0.014 && lit > 0.66 ? O4 : O3, 1.0);
	}
	if (crest < 0.07 && lit > 0.42) {
		return vec4(O2, 1.0);
	}
	float deep = ripple + 0.35 * clouds(p / 26.0 + seed + 7.0) + 0.25 * smoothstep(12.0, 2.0, rim);
	return deep > 0.62 ? vec4(O1, 0.95) : (deep > 0.5 && dots(p) < (deep - 0.5) / 0.12 ? vec4(O1, 0.95) : vec4(O0, 0.92));
}

// A front of fire that runs outwards and burns out where it stops.
vec4 fire_wave(vec2 p) {
	float r = length(p), a = atan(p.y, p.x);
	float run = clamp(age / 0.2, 0.0, 1.0);
	float front = reach * (1.0 - (1.0 - run) * (1.0 - run));
	float left = 1.0 - clamp((age - 0.2) / 0.3, 0.0, 1.0); // of the fire, once it has stopped
	// The front is made of tongues: only their tips touch the edge.
	float licks = clouds(vec2(cos(a), sin(a)) * reach / 11.0 + seed + age * 5.0);
	float back = front - front / reach * (min(0.2 * reach, 22.0) * licks * licks + min(0.05 * reach, 5.0) * hash1(floor(a * reach / 5.0) + seed)) - r;
	if (back < 0.0 || left <= 0.0 || clouds(p / 6.0 + seed + 3.0) > 0.25 + left) {
		return vec4(0.0);
	}
	float deep = (0.34 * reach * (1.0 - 0.5 * run) + 6.0) * left; // how far behind the front it still burns
	float tongues = clouds(vec2(a * reach / 9.0, r / 9.0 + age * 14.0) + seed) * 0.7 + clouds(p / 4.0 + seed) * 0.3;
	float heat = 0.98 - back / deep * (0.5 + tongues) - 0.22 * tongues - (1.0 - left) * 0.35;
	if (heat < 0.1) {
		return vec4(0.0);
	}
	return vec4(ember(heat), 1.0);
}

vec4 scorch(vec2 p) {
	vec4 ground = length(p) < reach * clamp(age / 0.2, 0.0, 1.0) * 0.8 || age > 0.25 ? burnt(p) : vec4(0.0);
	return over(ground, fire_wave(p));
}

// Thrown out from the middle: streaks that end in a drop, never a filled disc (that is a boss's warning).
vec4 blood(vec2 p) {
	float r = length(p);
	float grown = reach * (1.0 - pow(1.0 - clamp(age / 0.16, 0.0, 1.0), 2.0));
	float n = clamp(floor(reach / 6.5), 9.0, 22.0), sector = 6.2831853 / n;
	float best = -9.0;
	for (float i = 0.0; i < n; i += 1.0) {
		float way_ = (i + 0.75 * hash1(i + seed)) * sector;
		vec2 d = vec2(cos(way_), sin(way_));
		float long_ = min(reach * (i < n * 0.5 ? 0.98 : 0.5 + 0.4 * hash1(i + seed + 3.0)), grown);
		float along = dot(p, d), off = abs(dot(p, vec2(-d.y, d.x)));
		float u = along / long_, thick = 2.6 + 2.6 * hash1(i + seed + 8.0);
		float bulb = thick - length(vec2(along - long_ + thick, off));
		best = max(best, bulb);
		if (u > 0.0 && u < 1.0 && hash1(floor(along / 11.0) + i * 7.0 + seed) > 0.35 * u) {
			best = max(best, thick * (1.25 - u) * (0.6 + 0.5 * clouds(vec2(along / 5.0, i * 9.0) + seed)) - off);
		}
	}
	best = max(best, min(grown, reach * 0.2) * (0.35 + 1.0 * clouds(p / 8.0 + seed)) - r);
	if (best < 0.0) {
		return vec4(0.0);
	}
	float wet = clouds(vec2(p.x / 6.0, p.y / 4.0) + seed + 2.0);
	return vec4(best < 0.8 ? B0 : (best < 1.7 || wet < 0.35 ? B1 : (best > 2.4 && wet > 0.74 ? B3 : B2)), 1.0);
}

// Bolts from the middle to the edge, broken anew fifteen times a second like Spark's.
vec4 bolts(vec2 p) {
	float beat = floor(age / 0.066), left = 1.0 - age / life;
	vec4 c = vec4(0.0);
	float n = clamp(floor(reach / 7.0), 6.0, 14.0);
	for (float i = 0.0; i < n; i += 1.0) {
		float way_ = (i + 0.8 * hash1(i + seed + beat * 3.0)) * 6.2831853 / n;
		vec2 d = vec2(cos(way_), sin(way_));
		float long_ = reach * (i < 3.0 ? 1.0 : 0.55 + 0.4 * hash1(i + beat + seed)), along = dot(p, d);
		if (along < 0.0 || along > long_) {
			continue;
		}
		float off = abs(dot(p, vec2(-d.y, d.x)) + zigzag(along / 7.0, seed + i * 5.0 + beat * 11.0) * min(along * 0.4, 5.0));
		float w = 2.4 * left * (1.0 - 0.7 * along / long_);
		if (off < w + 1.0) {
			c = off < w * 0.4 ? vec4(vec3(1.0), 1.0) : (off < w ? vec4(O4, 1.0) : (c.a > 0.0 ? c : vec4(i < 3.0 ? O2 : F2, 1.0)));
		}
	}
	return c;
}

vec4 mark(vec2 p) {
	switch (look) {
		case 0: return split_ground(p);
		case 1: return broken_ground(p);
		case 2: return frost(p);
		case 3: return falling(p);
		case 4: return burnt(p);
		case 5: return oil(p);
		case 6: return fire_wave(p);
		case 7: return scorch(p);
		case 8: return blood(p);
		default: return bolts(p);
	}
}

void fragment() {
	vec2 p = floor((UV - 0.5) * side) + 0.5;
	vec4 c = mark(p);
	// It goes in patches, never by fading: the pictures beside it have no half colours.
	float gone = clamp((age / life - 0.7) / 0.3, 0.0, 1.0);
	if (look != 3 && gone > 0.0 && clouds(p / 7.0 + seed + 5.0) * 0.7 + dots(p) * 0.3 < gone * 1.02) {
		c.a = 0.0;
	}
	COLOR = c;
}
