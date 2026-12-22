shader_type spatial;
render_mode cull_disabled, shadows_disabled;
// Foto de un arbol que gira hacia la camara. Solo se ve de lejos.

uniform sampler2D dibujo : source_color, filter_linear_mipmap_anisotropic, repeat_disable;

void vertex() {
	vec3 centro = MODEL_MATRIX[3].xyz;
	vec3 hacia = normalize(vec3(CAMERA_POSITION_WORLD.x - centro.x, 0.0, CAMERA_POSITION_WORLD.z - centro.z) + vec3(0.0001));
	vec3 lado = cross(vec3(0.0, 1.0, 0.0), hacia);
	float escala = length(MODEL_MATRIX[1].xyz);
	vec3 mundo = centro + (lado * VERTEX.x + vec3(0.0, 1.0, 0.0) * VERTEX.y) * escala;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(mundo, 1.0)).xyz;
	vec3 n = normalize(lado * (UV.x - 0.5) * 1.6 + vec3(0.0, 1.0 - UV.y * 0.8, 0.0) + hacia * 0.5);
	NORMAL = normalize(inverse(mat3(MODEL_MATRIX)) * n);
}

void fragment() {
	vec4 c = texture(dibujo, UV);
	ALBEDO = c.rgb / max(c.a, 0.3) * 0.7;
	ALPHA = c.a;
	ALPHA_SCISSOR_THRESHOLD = 0.35;
	ROUGHNESS = 0.9;
	SPECULAR = 0.1;
	BACKLIGHT = ALBEDO * 0.4;
}
