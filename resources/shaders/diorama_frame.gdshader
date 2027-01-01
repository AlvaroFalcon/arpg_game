// The last touch of the diorama view (scripts/View3D/Diorama.cs): darker corners, warm in the lights
// and cool in the shadows. A rectangle over the world and under the interface.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen : hint_screen_texture, filter_nearest, repeat_disable;
uniform float vignette = 0.55;
uniform vec3 shadows : source_color = vec3(0.46, 0.48, 0.58);
uniform vec3 lights : source_color = vec3(0.56, 0.52, 0.46);

void fragment() {
	vec3 c = texture(screen, SCREEN_UV).rgb;
	float l = dot(c, vec3(0.3, 0.59, 0.11));
	c *= mix(shadows, lights, smoothstep(0.05, 0.7, l)) * 2.0;
	vec2 d = (SCREEN_UV - 0.5) * vec2(1.15, 1.0);
	c *= 1.0 - vignette * smoothstep(0.28, 0.85, length(d));
	COLOR = vec4(c, 1.0);
}
