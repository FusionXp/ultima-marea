shader_type spatial;

uniform sampler2D arena : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D arena_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D pasto : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D pasto_relieve : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;

varying vec3 mundo;

void vertex() {
	mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	UV = mundo.xz * 0.35;
}

void fragment() {
	float mezcla = smoothstep(0.35, 0.65, COLOR.r + (texture(arena, UV * 0.13).r - 0.6) * 0.8);
	vec3 a = mix(texture(arena, UV).rgb, texture(arena, UV * 0.27).rgb, 0.4);
	vec3 p = texture(pasto, UV).rgb;
	float mojado = 1.0 - smoothstep(0.12, 0.42, mundo.y);
	a = mix(vec3(dot(a, vec3(0.33))), a, 0.62) * vec3(1.42, 1.34, 1.16) * mix(1.0, 0.5, mojado);
	ALBEDO = mix(a, p, mezcla);
	NORMAL_MAP = mix(texture(arena_relieve, UV).rgb, texture(pasto_relieve, UV).rgb, mezcla);
	NORMAL_MAP_DEPTH = 0.8 * (1.0 - mojado * 0.7);
	ROUGHNESS = mix(0.95, 0.35, mojado);
	SPECULAR = 0.35;
}
