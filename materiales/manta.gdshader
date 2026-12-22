shader_type spatial;
render_mode cull_disabled;

uniform vec3 fondo : source_color = vec3(0.46, 0.40, 0.31);
uniform vec3 raya : source_color = vec3(0.16, 0.27, 0.32);

void fragment() {
	float franja = smoothstep(0.42, 0.45, abs(fract(UV.y * 1.5) - 0.5)) + smoothstep(0.05, 0.02, abs(abs(fract(UV.y * 1.5) - 0.5) - 0.34));
	float tejido = 0.82 + 0.18 * sin(UV.x * 420.0) * sin(UV.y * 420.0);
	ALBEDO = mix(fondo, raya, clamp(franja, 0.0, 1.0)) * tejido;
	ROUGHNESS = 1.0;
}
