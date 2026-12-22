shader_type canvas_item;
// Lo que ve el jugador con la cabeza bajo el agua: ondas, borroso y color verde azul.

uniform sampler2D pantalla : hint_screen_texture, filter_linear_mipmap;

void fragment() {
	vec2 p = SCREEN_UV + vec2(sin(SCREEN_UV.y * 14.0 + TIME * 1.7), cos(SCREEN_UV.x * 12.0 + TIME * 1.4)) * 0.004;
	vec3 c = textureLod(pantalla, p, 1.6).rgb;
	float brillo = dot(c, vec3(0.3, 0.6, 0.1));
	float orilla = smoothstep(0.35, 0.95, length(SCREEN_UV - 0.5) * 1.3);
	COLOR = vec4(mix(c * vec3(0.35, 0.75, 0.78), vec3(0.02, 0.24, 0.28) * (0.25 + brillo), 0.45 + orilla * 0.35), 1.0);
}
