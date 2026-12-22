shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled, fog_disabled;
// Silueta de una persona empapada. Gira sobre sus pies para dar siempre la cara a la camara.

instance uniform float alfa = 0.0;
uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform vec3 color : source_color = vec3(0.006, 0.014, 0.018);

void vertex() {
	vec3 pies = MODEL_MATRIX[3].xyz;
	vec3 hacia = normalize(vec3(CAMERA_POSITION_WORLD.x - pies.x, 0.0, CAMERA_POSITION_WORLD.z - pies.z));
	vec3 lado = cross(vec3(0.0, 1.0, 0.0), hacia);
	vec3 p = pies + lado * VERTEX.x + vec3(0.0, VERTEX.y, 0.0);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(p, 1.0);
}

float palo(vec2 p, vec2 a, vec2 b, float r1, float r2) {
	vec2 ab = b - a;
	float k = clamp(dot(p - a, ab) / dot(ab, ab), 0.0, 1.0);
	return length(p - a - ab * k) - mix(r1, r2, k);
}

float unir(float a, float b, float k) {
	float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);
	return mix(b, a, h) - k * h * (1.0 - h);
}

void fragment() {
	vec2 p = vec2((UV.x - 0.5) * 1.2, (1.0 - UV.y) * 2.0);
	p.x += sin(TIME * 0.6 + p.y * 2.0) * 0.012 * p.y;
	float d = length((p - vec2(0.03, 1.63)) * vec2(1.15, 1.0)) - 0.115;
	d = unir(d, palo(p, vec2(0.02, 1.5), vec2(0.0, 1.38), 0.05, 0.07), 0.05);
	d = unir(d, palo(p, vec2(-0.13, 1.36), vec2(0.13, 1.35), 0.07, 0.07), 0.06);
	d = unir(d, palo(p, vec2(0.0, 1.3), vec2(0.0, 0.85), 0.15, 0.12), 0.08);
	d = unir(d, palo(p, vec2(-0.2, 1.34), vec2(-0.25, 0.72), 0.052, 0.036), 0.04);
	d = unir(d, palo(p, vec2(0.2, 1.33), vec2(0.23, 0.70), 0.052, 0.036), 0.04);
	d = unir(d, palo(p, vec2(-0.075, 0.86), vec2(-0.09, 0.05), 0.09, 0.05), 0.05);
	d = unir(d, palo(p, vec2(0.075, 0.86), vec2(0.085, 0.05), 0.09, 0.05), 0.05);
	float gotas = texture(ruido, vec2(p.x * 1.4, p.y * 0.35 + TIME * 0.05)).r;
	float cuerpo = smoothstep(0.03, -0.03, d + (gotas - 0.5) * 0.06);
	ALBEDO = color * (0.6 + gotas);
	ALPHA = cuerpo * alfa * 0.9 * smoothstep(0.0, 0.35, p.y + gotas * 0.2);
}
