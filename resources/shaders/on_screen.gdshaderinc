// Colours for what shines by itself (effects, marks on the floor), so that they reach the screen as the palette has them. The
// stage's picture goes through a film curve (VoxelStage.DioramaLook: ACES, exposure 1.25, white 4), which would wash them out;
// this is that curve backwards (the engine's own numbers, servers/rendering/renderer_rd/shaders/effects/tonemap.glsl).

vec3 to_linear(vec3 srgb) {
	return mix(pow((srgb + 0.055) / 1.055, vec3(2.4)), srgb / 12.92, lessThan(srgb, vec3(0.04045)));
}

// What has to leave the shader for `c` (linear) to be seen. `most` caps the light: above about 1 a colour blooms over what is around it.
vec3 before_film(vec3 c, float most) {
	vec3 y = min(c * mat3(vec3(0.61541, 0.29782, 0.04381), vec3(0.05672, 0.89142, 0.00890), vec3(0.00571, 0.06118, 0.89016)), vec3(0.98));
	vec3 a = 1.0 - y * 0.983729;
	vec3 b = 0.0245786 - y * 0.432951;
	vec3 x = (sqrt(b * b + 4.0 * a * (0.000090537 + y * 0.238081)) - b) / (2.0 * a);
	x = x * mat3(vec3(0.78433, -0.30035, -0.03954), vec3(-0.06535, 0.51567, -0.00588), vec3(-0.01615, -0.07219, 0.53279));
	return clamp(x, vec3(0.0), vec3(most));
}

// The same for an sRGB colour. The compatibility renderer (`as_is`) has no film curve.
vec3 as_drawn(vec3 srgb, float most, bool as_is) {
	return as_is ? srgb : before_film(to_linear(srgb), most);
}
