shader_type sky;
// Cielo de dia, atardecer y noche con nubes, luna y estrellas. Los valores los pone el Reloj y el Clima.

uniform sampler2D ruido : repeat_enable, filter_linear_mipmap;
uniform float luz = 1.0;
uniform float tarde = 0.0;
uniform float nublado = 0.35;
uniform float relampago = 0.0;
uniform vec3 hacia_sol = vec3(0.0, 1.0, 0.0);
uniform vec3 hacia_luna = vec3(0.0, -1.0, 0.0);

float azar(vec3 p) {
	p = fract(p * 0.3183099 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float estrella(vec3 d) {
	vec3 p = d * 170.0;
	vec3 celda = floor(p);
	float brillo = step(0.9965, azar(celda));
	float lejos = length(fract(p) - 0.5);
	return brillo * smoothstep(0.42, 0.05, lejos) * (0.4 + 0.6 * azar(celda + 7.0)) * (0.8 + 0.2 * sin(TIME * 3.0 + celda.x));
}

void sky() {
	float alto = max(EYEDIR.y, 0.0);
	float cerca = max(dot(EYEDIR, hacia_sol), 0.0);
	float lado_sol = 0.5 + 0.5 * dot(normalize(EYEDIR.xz + 0.0001), normalize(hacia_sol.xz + 0.0001));
	vec3 dia = mix(vec3(0.62, 0.76, 0.88), vec3(0.10, 0.27, 0.60), pow(alto, 0.45));
	vec3 noche = mix(vec3(0.020, 0.032, 0.060), vec3(0.004, 0.008, 0.022), pow(alto, 0.5));
	vec3 ocaso = mix(vec3(1.0, 0.42, 0.14), vec3(0.16, 0.16, 0.36), pow(alto, 0.38));
	vec3 c = mix(noche, dia, luz);
	c = mix(c, ocaso * mix(0.30, 1.0, lado_sol) * mix(0.25, 1.0, luz), tarde * 0.85);
	c += (estrella(EYEDIR) * 1.2) * (1.0 - luz) * smoothstep(0.0, 0.2, EYEDIR.y);

	float disco = smoothstep(0.99989, 0.99994, dot(EYEDIR, hacia_sol));
	vec3 tono_sol = mix(vec3(1.0, 0.95, 0.85), vec3(1.0, 0.5, 0.2), tarde);
	c += tono_sol * (disco * 14.0 + pow(cerca, 700.0) * 2.0 + pow(cerca, 9.0) * 0.14) * smoothstep(-0.12, 0.02, hacia_sol.y);
	float luna = dot(EYEDIR, hacia_luna);
	vec3 cara = normalize(cross(hacia_luna, vec3(0.0, 1.0, 0.1)));
	float manchas = texture(ruido, vec2(dot(EYEDIR, cara), EYEDIR.y) * 4.0).r;
	c += vec3(0.85, 0.9, 1.0) * (smoothstep(0.99965, 0.99975, luna) * (0.45 + manchas) + pow(max(luna, 0.0), 400.0) * 0.05) * (1.0 - luz);

	float gris = smoothstep(0.55, 1.0, nublado);
	c = mix(c, vec3(0.36, 0.40, 0.44) * mix(0.05, 1.0, luz), gris * 0.96);
	if (EYEDIR.y > 0.0) {
		vec2 p = EYEDIR.xz / (EYEDIR.y + 0.12) * 0.18;
		float n = texture(ruido, p + TIME * 0.0012).r * 0.6 + texture(ruido, p * 2.7 - TIME * 0.0008).r * 0.4;
		float n2 = texture(ruido, p + TIME * 0.0012 + hacia_sol.xz * 0.02).r;
		float corte = mix(0.70, 0.12, nublado);
		float nube = smoothstep(corte, corte + 0.24, n) * smoothstep(0.0, mix(0.2, 0.05, nublado), EYEDIR.y);
		vec3 blanco = mix(vec3(0.022, 0.027, 0.04), vec3(0.95, 0.95, 0.96), luz);
		blanco = mix(blanco, vec3(1.0, 0.45, 0.25) * mix(0.35, 1.1, lado_sol) * mix(0.3, 1.0, luz), tarde * 0.8);
		blanco *= mix(1.0, 0.36, gris) * (0.8 + 1.5 * (n - n2) * (1.0 - gris * 0.65));
		c = mix(c, blanco, nube * mix(0.8, 0.97, nublado));
	}
	c += vec3(0.7, 0.8, 1.0) * relampago * (0.25 + 0.75 * texture(ruido, EYEDIR.xz * 0.3).r) * 1.6;
	COLOR = c;
}
