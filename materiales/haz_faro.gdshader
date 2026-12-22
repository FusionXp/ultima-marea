shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
// Rayo de luz: se apaga con la distancia y en los bordes.

uniform vec3 color : source_color = vec3(1.0, 0.86, 0.58);
uniform float fuerza = 0.16;

void fragment() {
	float borde = pow(abs(dot(NORMAL, VIEW)), 2.5);
	float cerca = smoothstep(0.0, 3.0, -VERTEX.z);
	ALBEDO = color * fuerza * borde * pow(clamp(1.0 - UV.y, 0.0, 1.0), 1.8) * cerca;
}
