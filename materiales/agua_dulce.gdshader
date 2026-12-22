shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
// Agua del rio y del lago: corre hacia donde apunta UV.y y hace espuma en las orillas.

global uniform vec3 gato_lugar;
uniform sampler2D fondo : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D distancia : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform vec3 color_bajo : source_color = vec3(0.16, 0.36, 0.28);
uniform vec3 color_hondo : source_color = vec3(0.02, 0.09, 0.08);
uniform float corriente = 0.16;

float altura(vec2 p) {
	return texture(ruido, p * vec2(1.1, 0.8) - vec2(0.0, TIME * corriente)).r
		+ texture(ruido, p * vec2(2.3, 1.3) - vec2(TIME * 0.01, TIME * corriente * 1.5)).r * 0.6;
}

void fragment() {
	float e = 0.02;
	float h = altura(UV);
	vec3 n = normalize(vec3(h - altura(UV + vec2(e, 0.0)), mix(1.1, 3.0, smoothstep(4.0, 40.0, -VERTEX.z)), h - altura(UV + vec2(0.0, e))));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float z = texture(distancia, SCREEN_UV).r;
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0);
	float hondo = VERTEX.z - v.z / v.w;
	if (hondo < -0.02) {
		hondo = 60.0;
	}
	hondo = max(hondo, 0.0);
	vec3 debajo = textureLod(fondo, SCREEN_UV + n.xz * 0.03 * clamp(hondo, 0.0, 1.0), 0.0).rgb;
	float tapa = 1.0 - exp(-hondo * 0.9);
	vec3 agua = mix(color_bajo, color_hondo, 1.0 - exp(-hondo * 0.5));
	float borde = 1.0 - smoothstep(0.0, 0.35, hondo);
	float espuma = borde * smoothstep(0.75, 1.0, h + borde * 0.2) * min(corriente * 5.0, 1.0);
	// Alrededor de Bigotes no hay espuma de orilla.
	espuma *= smoothstep(0.3, 0.65, distance((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, gato_lugar.xz));
	ALBEDO = mix(agua * tapa * 0.5, vec3(0.8), espuma * 0.7);
	EMISSION = debajo * (1.0 - tapa) * (1.0 - espuma * 0.7);
	ALPHA = COLOR.a * smoothstep(0.0, 0.08, hondo);
	ROUGHNESS = mix(0.06, 0.6, espuma);
	SPECULAR = 0.5;
}
