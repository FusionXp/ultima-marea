shader_type sky;

uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform vec3 arriba : source_color = vec3(0.12, 0.32, 0.68);
uniform vec3 horizonte : source_color = vec3(0.68, 0.82, 0.92);

void sky() {
	float alto = max(EYEDIR.y, 0.0);
	vec3 c = mix(horizonte, arriba, pow(alto, 0.45));
	float cerca = max(dot(EYEDIR, LIGHT0_DIRECTION), 0.0);
	c += LIGHT0_COLOR * (pow(cerca, 900.0) * 12.0 + pow(cerca, 8.0) * 0.10);
	if (EYEDIR.y > 0.02) {
		vec2 p = EYEDIR.xz / (EYEDIR.y + 0.12) * 0.18;
		float n = texture(ruido, p + TIME * 0.0012).r * 0.6 + texture(ruido, p * 2.7 - TIME * 0.0008).r * 0.4;
		float nube = smoothstep(0.52, 0.78, n) * smoothstep(0.02, 0.22, EYEDIR.y);
		c = mix(c, vec3(1.0, 0.98, 0.95) * (0.85 + 0.3 * pow(cerca, 3.0)), nube * 0.8);
	}
	COLOR = c;
}
