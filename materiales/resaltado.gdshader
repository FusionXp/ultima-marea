shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, cull_disabled;

uniform sampler2D dibujo : source_color, hint_default_white;
uniform vec4 color : source_color = vec4(1.0, 0.85, 0.5, 1.0);

void fragment() {
	float borde = pow(1.0 - abs(dot(NORMAL, VIEW)), 2.0);
	float pulso = 0.75 + 0.25 * sin(TIME * 4.0);
	ALBEDO = color.rgb * (0.10 + borde * 0.45) * pulso;
	if (texture(dibujo, UV).a < 0.5) {
		discard;
	}
}
