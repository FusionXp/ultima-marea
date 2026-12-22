shader_type spatial;
render_mode cull_disabled;

uniform vec3 clara : source_color = vec3(0.42, 0.32, 0.17);
uniform vec3 oscura : source_color = vec3(0.16, 0.11, 0.06);
global uniform float lluvia_mojado;

// UV.x cambia en cada hoja y UV.y va de la raiz a la punta.
void fragment() {
	float hebra = fract(sin(UV.x * 431.7) * 917.3);
	vec3 c = mix(oscura, clara, 0.25 + hebra * 0.75);
	c *= mix(0.55, 1.1, UV.y);
	ALBEDO = c * mix(1.0, 0.6, lluvia_mojado);
	ROUGHNESS = mix(0.95, 0.6, lluvia_mojado);
	BACKLIGHT = c * 0.25;
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
}
