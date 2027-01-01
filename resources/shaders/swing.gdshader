// The stroke of a blow (scripts/Combat/SlashEffect.cs, docs/design/skill-art.md): a sheet that lies in the air at the height of
// the hands, so it passes in front of who it hits and behind who gives it. On whole pixels of the world, in the palette's colours.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

#include "res://resources/shaders/pixel_art.gdshaderinc"
#include "res://resources/shaders/on_screen.gdshaderinc"

uniform int look = 0; // 0 a cut, 1 a stab, 2 a thrust of lightning, 3 the light Blink leaves behind
uniform float age = 0.0; // 0 to 1
uniform float reach = 100.0;
uniform float half_arc = 1.3; // radians
uniform float turn = 1.0; // which way the cut goes round
uniform vec2 way = vec2(1.0, 0.0);
uniform float side = 220.0;
uniform float seed = 0.0;
uniform vec3 ramp[5]; // from dark to light

vec4 cut(vec2 q) {
	float r = length(q), u = atan(q.y, q.x) * turn / half_arc; // -1 where it starts, 1 where it ends
	float head = mix(-1.0, 1.06, 1.0 - pow(1.0 - clamp(age / 0.42, 0.0, 1.0), 2.0));
	float tail = mix(-1.05, 1.0, pow(clamp((age - 0.18) / 0.82, 0.0, 1.0), 1.4));
	if (u < tail || u > head) {
		return vec4(0.0);
	}
	float along = (u - tail) / max(head - tail, 0.01); // 1 at the blade
	float body = sin(3.1416 * clamp(u * 0.5 + 0.5, 0.0, 1.0));
	float outer = reach * (0.94 + 0.06 * body);
	float thick = reach * 0.36 * pow(body, 0.7) * (0.35 + 0.65 * along) * (1.0 - 0.45 * age);
	float v = (outer - r) / max(thick, 1.0); // 0 at the edge that cuts, 1 inside
	if (v < 0.0 || v > 1.0) {
		return vec4(0.0);
	}
	// Bristles: bands of the stroke that give out before the others.
	float bristle = hash1(floor(r / 2.0) + seed) * 0.75 + hash1(floor(r / 5.0) + seed + 9.0) * 0.45;
	if (v > 0.22 && along < bristle * (0.35 + 0.75 * v)) {
		return vec4(0.0);
	}
	float px = outer - r;
	if (px < 1.0) {
		return vec4(ramp[2], 1.0);
	}
	float light = 1.0 - v * 1.05 + (along - 0.5) * 0.45 - 0.3 * age;
	return light > 0.72 ? vec4(ramp[4], 1.0) : (light > 0.48 ? vec4(ramp[3], 1.0) : (light > 0.2 ? vec4(ramp[2], 0.95) : (light > -0.05 ? vec4(ramp[1], 0.8) : vec4(ramp[0], 0.6))));
}

vec4 stab(vec2 q) {
	float head = reach * (1.0 - pow(1.0 - clamp(age / 0.35, 0.0, 1.0), 2.0));
	float tail = reach * mix(0.12, 0.96, pow(clamp((age - 0.15) / 0.85, 0.0, 1.0), 1.2));
	if (q.x < tail || q.x > head) {
		return vec4(0.0);
	}
	float along = (q.x - tail) / max(head - tail, 1.0);
	float w = reach * 0.11 * pow(along, 0.8) * min(1.0, (head - q.x) / (reach * 0.16)) + 0.6;
	float d = abs(q.y) / w;
	if (d > 1.0) { // loose lines of air beside it
		float line = floor(abs(q.y) / 2.0);
		bool air = abs(q.y) < reach * 0.16 && mod(floor(abs(q.y)), 4.0) < 1.0 && hash1(line + seed) > 0.4 && along > 0.25 + 0.4 * hash1(line + seed + 3.0) && along < 0.8;
		return air ? vec4(ramp[2], 0.8) : vec4(0.0);
	}
	return d < 0.4 ? vec4(ramp[4], 1.0) : (d < 0.75 ? vec4(ramp[3], 1.0) : vec4(ramp[1], 1.0));
}

vec4 lightning(vec2 q) {
	float beat = floor(age * 5.0) + seed; // it breaks anew five times
	float head = reach * clamp(age / 0.2, 0.0, 1.0), tail = reach * clamp((age - 0.55) / 0.45, 0.0, 1.0);
	vec4 c = vec4(0.0);
	for (float k = 0.0; k < 4.0; k += 1.0) {
		// the thrust itself, and three forks that open to the sides of the arc
		float a = k < 1.0 ? 0.0 : (k - 2.0) * half_arc * 0.62 + (hash1(beat + k) - 0.5) * 0.3;
		vec2 d = vec2(cos(a), sin(a));
		float along = dot(q, d), long_ = k < 1.0 ? head : head * (0.7 + 0.25 * hash1(beat + k * 3.0));
		if (along < max(tail, k < 1.0 ? 4.0 : reach * 0.2) || along > long_) {
			continue;
		}
		float bend = zigzag(along / 11.0, beat + k * 13.0) * 7.0 + zigzag(along / 4.0, beat + k * 17.0) * 2.0;
		float off = abs(dot(q, vec2(-d.y, d.x)) - bend * min(1.0, along / 20.0));
		float w = k < 1.0 ? 1.6 + 1.6 * (1.0 - along / reach) : 0.9;
		if (off < w) {
			c = vec4(k < 1.0 ? vec3(1.0) : ramp[4], 1.0);
		} else if (off < w + (k < 1.0 ? 2.0 : 1.0) && (c.a == 0.0)) {
			c = vec4(k < 1.0 ? (off < w + 1.0 ? ramp[3] : ramp[1]) : vec3(0.514, 0.776, 1.0), 1.0);
		}
	}
	return c;
}

// From where somebody vanished to where they come out: it is all there at once, and goes from its beginning.
vec4 streak(vec2 q) {
	float tail = (reach + 20.0) * pow(age, 1.5) - 20.0, along = q.x / reach;
	if (q.x < 0.0 || q.x > reach) {
		return vec4(0.0);
	}
	float row = floor(q.y), left = 1.0 - smoothstep(0.0, 34.0, tail + 34.0 * hash1(row + seed) - q.x);
	float w = (1.2 + 5.2 * along) * min(1.0, (reach - q.x) / 12.0 + 0.2) * (1.0 - 0.5 * age);
	float d = abs(q.y - zigzag(q.x / 38.0, seed) * 2.0) / max(w, 0.8);
	if (d < 1.0 && left > 0.5) {
		return vec4(d < 0.35 ? ramp[4] : (d < 0.65 ? ramp[3] : (d < 0.85 ? ramp[2] : ramp[1])), 1.0);
	}
	// loose lines beside it
	float line = hash1(row * 3.0 + seed + 5.0);
	bool air = abs(q.y) < 11.0 && line > 0.55 && along > line - 0.45 + 0.6 * age && along < 1.15 * line && mod(floor(q.x / 2.0) + row, 5.0) > 0.0;
	return air ? vec4(along > 0.6 ? ramp[2] : ramp[1], 1.0) : vec4(0.0);
}

void fragment() {
	vec2 p = floor((UV - 0.5) * side) + 0.5;
	vec2 q = vec2(dot(p, way), dot(p, vec2(-way.y, way.x)));
	vec4 c = look == 0 ? cut(q) : (look == 1 ? stab(q) : (look == 2 ? lightning(q) : streak(q)));
	if (c.a == 0.0) {
		discard;
	}
	ALPHA = c.a;
	ALBEDO = as_drawn(c.rgb, 1.5, OUTPUT_IS_SRGB);
}
