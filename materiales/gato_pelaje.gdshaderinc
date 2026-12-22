// Capas de pelo: cada una se separa un poco mas de la piel y solo deja pasar las hebras.
instance uniform float capa = 0.0;
global uniform float lluvia_mojado;
uniform vec3 naranja : source_color = vec3(0.70, 0.46, 0.25);
uniform vec3 oscuro : source_color = vec3(0.47, 0.25, 0.115);
uniform vec3 crema : source_color = vec3(0.80, 0.75, 0.68);
uniform vec3 rosa : source_color = vec3(0.74, 0.50, 0.44);
uniform float hebras = 620.0;

varying vec3 reposo;
varying float largo;
varying float piel;
varying float ojera;

float azar(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float nube(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = mix(mix(azar(i), azar(i + vec3(1, 0, 0)), f.x), mix(azar(i + vec3(0, 1, 0)), azar(i + vec3(1, 1, 0)), f.x), f.y);
	float b = mix(mix(azar(i + vec3(0, 0, 1)), azar(i + vec3(1, 0, 1)), f.x), mix(azar(i + vec3(0, 1, 1)), azar(i + vec3(1, 1, 1)), f.x), f.y);
	return mix(a, b, f.z);
}

// CUSTOM0: posicion en reposo y largo del pelo. La tangente dice hacia donde esta peinado.
void vertex() {
	reposo = CUSTOM0.xyz;
	largo = CUSTOM0.w;
	piel = COLOR.r;
	ojera = COLOR.g;
	float sale = capa * largo * mix(1.0, 0.7, lluvia_mojado);
	VERTEX += NORMAL * sale * 0.80 + TANGENT * sale * (0.35 + capa * 0.65);
}

vec3 pelaje(vec3 p) {
	float ruido = nube(p * 24.0) - 0.5;
	float medio = nube(p * 9.0 + 4.0) - 0.5;
	// rayas del cuerpo, que se tuercen un poco
	float cuerpo = sin(p.z * 172.0 + abs(p.x) * 40.0 + p.y * 42.0 + ruido * 5.5);
	// anillos de la cola y las patas
	float cola = sin(p.z * 155.0 + ruido * 1.2);
	float pata = sin(p.y * 210.0 + p.z * 40.0 + ruido * 2.0);
	float es_cola = smoothstep(0.235, 0.26, p.z);
	float es_pata = smoothstep(0.150, 0.110, p.y) * (1.0 - es_cola);
	float raya = mix(mix(cuerpo, cola, es_cola), pata, es_pata);
	// linea del lomo y marcas de la frente
	float lomo = smoothstep(0.013, 0.004, abs(p.x) + ruido * 0.006) * smoothstep(0.235, 0.25, p.y) * smoothstep(-0.17, -0.12, p.z);
	float cabeza = smoothstep(-0.185, -0.205, p.z) * smoothstep(0.250, 0.262, p.y);
	float frente = sin(abs(p.x) * 390.0 + 1.9 + ruido * 1.6) * smoothstep(0.318, 0.328, p.y);
	float mejilla = sin(p.y * 330.0 - abs(p.x) * 160.0 + ruido) * smoothstep(0.020, 0.034, abs(p.x)) * smoothstep(0.322, 0.312, p.y);
	raya = mix(raya, max(frente, mejilla), cabeza);
	raya = max(raya, lomo * 2.0 - 1.0);
	float marca = smoothstep(-0.05, 0.85, raya + medio * 1.5);
	vec3 c = mix(naranja, oscuro, marca * mix(0.80, 0.6, cabeza));
	c *= 0.9 + medio * 0.35;
	// blanco: hocico, pecho, barriga, manos y punta de la cola
	float hocico = smoothstep(0.034, 0.022, length((p - vec3(0.0, 0.284, -0.285)) * vec3(0.85, 1.15, 0.62)) + ruido * 0.006);
	float pecho = smoothstep(0.055, 0.030, abs(p.x) + ruido * 0.03) * smoothstep(-0.105, -0.135, p.z) * smoothstep(0.255, 0.225, p.y) * smoothstep(0.10, 0.13, p.y);
	float barriga = smoothstep(0.168, 0.152, p.y + ruido * 0.02) * smoothstep(0.052, 0.036, abs(p.x)) * smoothstep(0.125, 0.140, p.y) * smoothstep(0.09, 0.05, p.z);
	float guante = smoothstep(0.048, 0.036, p.y + ruido * 0.02);
	float punta = smoothstep(0.462, 0.476, p.z + ruido * 0.02);
	float blanco = max(max(max(hocico, pecho), max(barriga, guante)), punta);
	return mix(c, crema, blanco);
}

void fragment() {
	vec3 celda = reposo * hebras;
	vec3 cual = floor(celda);
	float alto = azar(cual);
	vec3 centro = vec3(0.5) + (vec3(azar(cual + 7.0), azar(cual + 13.0), azar(cual + 29.0)) - 0.5) * 0.45;
	float lejos = length(fract(celda) - centro);
	// De lejos las hebras son mas chicas que un pixel: se vuelve parejo.
	float junto = smoothstep(0.55, 1.6, length(fwidth(celda)));
#ifdef CON_PELO
	if (capa > 0.0) {
		float hebra = smoothstep(0.62, 0.50, lejos + capa * 0.42) * step(capa, 0.35 + alto * 0.70);
		float parejo = 1.0 - capa * 0.92;
		ALPHA = mix(hebra, parejo * parejo, junto);
		if (largo < 0.0006) {
			discard;
		}
	}
#endif
	vec3 c = pelaje(reposo);
	c *= mix(0.42, 1.12, capa) * (0.86 + alto * 0.28 * (1.0 - junto));
	c = mix(c, rosa * 0.75, piel);
	c = mix(c, vec3(0.05, 0.03, 0.02), ojera);
	ALBEDO = c * mix(1.0, 0.55, lluvia_mojado * (1.0 - piel));
	ROUGHNESS = mix(0.85, 0.45, lluvia_mojado);
	SPECULAR = 0.25;
	RIM = 0.25 * capa;
	RIM_TINT = 0.7;
	BACKLIGHT = c * 0.18;
}
