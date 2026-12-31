// Ethereal Blades (scripts/Combat/OrbitBlades.cs, docs/design/skill-art.md): curved blades that go round at the height of the
// hands, and the line each leaves in the air. Drawn on whole pixels of the world, so they turn without their pixels turning.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

#include "res://resources/shaders/pixel_art.gdshaderinc"
#include "res://resources/shaders/on_screen.gdshaderinc"

uniform float blades = 3.0; // how many
uniform float reach = 78.0; // radius of the circle they follow, in pixels
uniform float angle = 0.0; // of the first one's middle
uniform float turn = 1.0; // which way they go round
uniform float size = 34.0; // length of a blade
uniform float drawn = 1.0; // 0 to 1: they come out point first
uniform float gone = 0.0; // 0 to 1: they break up
uniform float side = 220.0;
uniform float seed = 0.0;

const vec3 STEEL[5] = { vec3(0.329, 0.353, 0.439), vec3(0.518, 0.557, 0.635), vec3(0.722, 0.761, 0.8), vec3(0.902, 0.922, 0.918), vec3(1.0) };
const vec3 EDGE = vec3(0.122, 0.31, 0.612), TRAIL[3] = { vec3(0.784, 0.984, 0.949), vec3(0.498, 0.914, 0.918), vec3(0.247, 0.561, 0.878) };

// `back`: pixels behind the point of the blade, along the circle; `off`: outside (+) or inside (-) the circle.
vec4 blade(float back, float off, vec2 out_) {
	float whole = size * drawn, t = back / max(whole, 1.0);
	float wide = size * 0.3 * pow(max(sin(3.1416 * pow(clamp(t, 0.0, 1.0), 0.8)), 0.0), 0.85);
	wide += size * 0.13 * (1.0 - smoothstep(0.03, 0.07, abs(t - 0.7))); // a barb on the inside
	float from_out = size * 0.13 * sin(3.1416 * clamp(t, 0.0, 1.0)) + 1.0 - off, from_in = wide - from_out;
	float deep = min(min(from_out, from_in), min(back, whole - back) + 0.5);
	if (deep < -1.0 || wide < 0.6 && deep < 0.0) {
		return vec4(0.0);
	}
	if (deep < 0.0) {
		return vec4(EDGE, 1.0);
	}
	if (from_out < 1.2) {
		return vec4(STEEL[4], 1.0); // the edge that cuts
	}
	float v = from_out / max(wide, 1.0), lit = dot(out_, vec2(-0.55, -0.83));
	float light = v < 0.5 ? 0.62 + 0.3 * lit : 0.42 - 0.32 * lit;
	if (abs(v - 0.5) < 0.09 && wide > 6.0) {
		light = 0.1; // the groove
	}
	return vec4(STEEL[int(clamp(light * 4.6, 0.0, 3.0))], 1.0);
}

vec4 trail(float back, float off, float k, float long_) {
	float t = (back - size * 0.55) / long_, row = floor(off + 0.5);
	if (t < 0.0 || t > 1.0 || abs(off) > size * 0.17 * (1.1 - t)) {
		return vec4(0.0);
	}
	float line = hash1(row * 7.0 + k * 3.0 + seed);
	if (line < 0.42 || t > line || hash1(floor(back / 4.0) + row * 13.0 + k + floor(angle * turn * reach / 4.0)) < t * 0.75) {
		return vec4(0.0);
	}
	return vec4(TRAIL[t < 0.25 ? 0 : (t < 0.6 ? 1 : 2)], 1.0);
}

void fragment() {
	vec2 p = floor((UV - 0.5) * side) + 0.5;
	float r = length(p), sector = 6.2831853 / blades;
	float behind = mod((angle - atan(p.y, p.x)) * turn + size * 0.5 / reach, 6.2831853);
	float k = floor(behind / sector), back = (behind - k * sector) * reach;
	vec4 c = blade(back, r - reach, p / max(r, 0.01));
	if (c.a == 0.0) {
		c = trail(back, r - reach, k, min(sector * reach - size * 0.6, size * 2.2) * drawn);
	}
	if (c.a == 0.0 || clouds(p / 5.0 + seed) * 0.6 + dots(p) * 0.4 < gone * 1.02) {
		discard;
	}
	ALBEDO = as_drawn(c.rgb, 1.5, OUTPUT_IS_SRGB);
}
