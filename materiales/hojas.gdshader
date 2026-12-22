shader_type spatial;
render_mode cull_disabled, diffuse_burley;

uniform sampler2D dibujo : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D relieve : hint_normal, filter_linear_mipmap_anisotropic;
uniform vec4 tinte : source_color = vec4(1.0);
uniform float fuerza_relieve = 0.6;
uniform float corte = 0.4;
uniform float viento = 0.03;
uniform float desaparece = 0.0;
uniform float hacia_arriba = 0.0;
global uniform float fuerza_viento;
global uniform float lluvia_mojado;

void vertex() {
	vec3 mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float peso = clamp(VERTEX.y * 0.25, 0.0, 2.0);
	float onda = sin(TIME * 1.3 + mundo.x * 0.35 + mundo.z * 0.25) + 0.4 * sin(TIME * 3.7 + mundo.x * 1.7 + mundo.y);
	if (desaparece > 0.0) {
		float lejos = distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD);
		VERTEX *= 1.0 - smoothstep(desaparece * 0.65, desaparece, lejos);
	}
	NORMAL = normalize(mix(NORMAL, vec3(0.0, 1.0, 0.0), hacia_arriba));
	VERTEX.x += onda * viento * peso * fuerza_viento;
	VERTEX.z += onda * viento * peso * 0.6 * fuerza_viento;
}

void fragment() {
	vec4 c = texture(dibujo, UV);
	ALBEDO = c.rgb * tinte.rgb * (1.0 - lluvia_mojado * 0.25);
	ALPHA = c.a;
	ALPHA_SCISSOR_THRESHOLD = corte;
	NORMAL_MAP = texture(relieve, UV).rgb;
	NORMAL_MAP_DEPTH = fuerza_relieve;
	if (hacia_arriba > 0.0 && !FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	ROUGHNESS = 0.75 - lluvia_mojado * 0.25;
	SPECULAR = 0.3 - hacia_arriba * 0.25;
	BACKLIGHT = ALBEDO * 0.55;
}
