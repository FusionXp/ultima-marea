shader_type spatial;

// Ojo de gato: iris verde, pupila que se abre de noche y parpado que baja al pestanear.
uniform float cerrado = 0.0;
uniform float noche = 0.0;
uniform vec3 borde : source_color = vec3(0.20, 0.30, 0.05);
uniform vec3 centro : source_color = vec3(0.62, 0.66, 0.16);
uniform vec3 parpado : source_color = vec3(0.62, 0.34, 0.14);
varying vec3 hacia;

// CUSTOM0: a la derecha, arriba y hacia donde mira el ojo.
void vertex() {
	hacia = CUSTOM0.xyz;
}

void fragment() {
	vec3 d = normalize(hacia);
	float r = length(d.xy);
	float hebra = 0.85 + 0.15 * sin(atan(d.y, d.x) * 46.0) * smoothstep(0.1, 0.5, r);
	vec3 iris = mix(centro, borde, smoothstep(0.15, 0.72, r)) * hebra;
	float ancho = mix(0.10, 0.44, noche);
	float pupila = length(d.xy / vec2(ancho, 0.52));
	vec3 c = mix(vec3(0.004), iris, smoothstep(0.88, 1.06, pupila));
	c = mix(c, vec3(0.02, 0.012, 0.008), smoothstep(0.74, 0.84, r));
	float baja = step(mix(1.1, -1.1, cerrado), d.y);
	ALBEDO = mix(c, parpado, baja);
	ROUGHNESS = mix(0.06, 0.8, baja);
	SPECULAR = mix(0.7, 0.2, baja);
	EMISSION = c * 0.10 * (1.0 - baja);
}
