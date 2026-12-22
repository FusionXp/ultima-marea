shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;

global uniform vec3 gato_lugar;
uniform sampler2D fondo : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D distancia : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform vec3 color_bajo : source_color = vec3(0.10, 0.52, 0.52);
uniform vec3 color_hondo : source_color = vec3(0.015, 0.12, 0.2);

global uniform float bravo_mar;

varying vec3 mundo;

float ola(vec2 p) {
	return sin(p.x * 0.35 + TIME * 0.9) * 0.05 + sin(p.y * 0.5 - TIME * 1.1 + p.x * 0.1) * 0.05;
}

void vertex() {
	mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.y += ola(mundo.xz) * (1.0 + bravo_mar * 2.0) * (1.0 - smoothstep(200.0, 330.0, length(VERTEX.xz)));
}

float altura(vec2 p) {
	return texture(ruido, p * 0.06 + TIME * 0.012).r + texture(ruido, p * 0.13 - TIME * 0.017).r * 0.6;
}

void fragment() {
	float e = 0.12;
	float h = altura(mundo.xz);
	vec3 n = normalize(vec3(h - altura(mundo.xz + vec2(e, 0.0)), 0.55 / (1.0 + bravo_mar), h - altura(mundo.xz + vec2(0.0, e))));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float z = texture(distancia, SCREEN_UV).r;
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0);
	float hondo = VERTEX.z - v.z / v.w;
	if (hondo < -0.02) {
		hondo = 60.0;
	}
	hondo = max(hondo, 0.0);
	vec2 uv = SCREEN_UV + n.xz * 0.025 * clamp(hondo, 0.0, 1.0);
	vec3 debajo = textureLod(fondo, uv, 0.0).rgb;
	float tapa = 1.0 - exp(-hondo * 0.55);
	vec3 agua = mix(color_bajo, color_hondo, 1.0 - exp(-hondo * 0.16));
	float borde = 1.0 - smoothstep(0.0, 0.55 + 0.25 * sin(TIME * 0.8 + mundo.x * 0.2), hondo);
	float espuma = borde * smoothstep(0.45, 0.75, texture(ruido, mundo.xz * 0.35 + TIME * 0.03).r + borde * 0.35);
	// Alrededor de Bigotes no hay espuma de orilla.
	espuma *= smoothstep(0.3, 0.65, distance((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, gato_lugar.xz));
	ALBEDO = mix(agua * tapa * 0.6, vec3(0.9), espuma);
	EMISSION = debajo * (1.0 - tapa) * (1.0 - espuma);
	ROUGHNESS = mix(0.08, 0.7, espuma);
	SPECULAR = 0.5;
	METALLIC = 0.0;
}
