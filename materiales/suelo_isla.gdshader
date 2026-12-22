shader_type spatial;
// Mezcla arena, pasto, tierra y roca segun una foto que cubre toda la isla.

uniform sampler2D mezcla : filter_linear, repeat_disable;
uniform sampler2D arena : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D arena_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D pasto : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D pasto_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tierra : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tierra_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D roca : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D roca_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
global uniform float lluvia_mojado;
global uniform float nivel_mar;

varying vec3 mundo;
varying vec3 recta;

void vertex() {
	mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	recta = NORMAL;
	TANGENT = normalize(vec3(1.0, 0.0, 0.0) - NORMAL * NORMAL.x);
	BINORMAL = -cross(NORMAL, TANGENT);
}

vec3 de_lado(sampler2D foto, vec3 p, vec3 peso) {
	return texture(foto, p.zy).rgb * peso.x + texture(foto, p.xz).rgb * peso.y + texture(foto, p.xy).rgb * peso.z;
}

void fragment() {
	vec3 capas = texture(mezcla, (mundo.xz + 340.5) / 681.0).rgb;
	vec2 cerca = mundo.xz;
	float lejos = smoothstep(12.0, 70.0, -VERTEX.z);
	vec3 a = mix(texture(arena, cerca * 0.35).rgb, texture(arena, cerca * 0.09).rgb, 0.35 + 0.3 * lejos);
	vec3 p = mix(texture(pasto, cerca * 0.3).rgb, texture(pasto, cerca * 0.07).rgb, 0.25 + 0.5 * lejos);
	p = mix(p, vec3(dot(p, vec3(0.3, 0.6, 0.1))) * vec3(0.62, 0.92, 0.27), 0.75) * mix(0.62, 0.52, lejos);
	vec3 t = mix(texture(tierra, cerca * 0.25).rgb, texture(tierra, cerca * 0.06).rgb, 0.25 + 0.5 * lejos);
	vec3 peso = pow(abs(normalize(recta)), vec3(6.0));
	peso /= peso.x + peso.y + peso.z;
	vec3 r = mix(de_lado(roca, mundo * 0.2, peso), de_lado(roca, mundo * 0.05, peso), 0.3 + 0.4 * lejos);

	vec4 w = vec4(max(1.0 - capas.r - capas.g - capas.b, 0.0), capas);
	w *= vec4(a.r, p.g * 1.4, t.r * 1.3, r.r * 1.5) + 0.25;
	w = pow(w, vec4(3.0));
	w /= w.x + w.y + w.z + w.w;

	float orilla = 1.0 - smoothstep(nivel_mar + 0.1, nivel_mar + 0.45, mundo.y);
	float mojado = max(orilla, lluvia_mojado * 0.8);
	a = mix(vec3(dot(a, vec3(0.33))), a, 0.62) * vec3(1.42, 1.34, 1.16);
	ALBEDO = (a * w.x + p * w.y + t * w.z * vec3(0.72, 0.80, 0.80) + r * w.w * vec3(1.0, 0.97, 0.92)) * mix(1.0, 0.5, mojado);
	NORMAL_MAP = texture(arena_relieve, cerca * 0.35).rgb * w.x + texture(pasto_relieve, cerca * 0.3).rgb * w.y
		+ texture(tierra_relieve, cerca * 0.25).rgb * w.z + texture(roca_relieve, mundo.xz * 0.2).rgb * w.w;
	NORMAL_MAP_DEPTH = 0.9 * (1.0 - orilla * 0.7) * (1.0 - lejos * 0.6);
	ROUGHNESS = mix(0.95, 0.4, mojado);
	SPECULAR = 0.3;
}
