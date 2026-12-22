class_name Bigotes
extends CharacterBody3D
# El gato: sigue a Nico, pasea, caza cangrejos, se pone nervioso con la marea y guia con la Q.

const VOCES = {
	"atencion": preload("res://sonidos/gato_atencion.mp3"),
	"dulce": preload("res://sonidos/gato_dulce.mp3"),
	"hambre": preload("res://sonidos/gato_hambre.mp3"),
	"miedo": preload("res://sonidos/gato_miedo.mp3"),
	"ronroneo": preload("res://sonidos/gato_ronroneo.mp3"),
}
const PASEAR = 1.2
const OLER = 0.6
const CAZAR = 3.8
const GUIAR = 3.3
const HONDO = 0.19
const QUIETOS = ["quieto", "sentado", "lamer", "nervioso", "mimo", "llego"]

var modo = "quieto"
var falta = 2.0
var meta = Vector3.ZERO
var presa = null
var destino = null
var rapidez = 0.0
var vuelta = 0.0
var flota = false
var espera_guia = 0.0
var falta_voz = 20.0
var ruta = []
var ruta_hasta = Vector3.ZERO
var falta_ruta = 0.0
var trabado = 0.0
var esquiva = 0.0
var lado_libre = 1.0
var pared = Vector3.ZERO

@onready var cuerpo = $Modelo
@onready var voz = $Voz
@onready var terreno = get_tree().get_first_node_in_group("terreno")
@onready var jugador = get_tree().get_first_node_in_group("jugador")
@onready var caminos = get_tree().get_first_node_in_group("caminos")
@onready var marea = get_tree().get_first_node_in_group("marea")


func _ready():
	add_to_group("gato")
	falta = 4.0


func _physics_process(delta):
	falta -= delta
	espera_guia -= delta
	hablar(delta)
	if lejos_de(jugador) > 45.0 and modo != "guiar":
		aparecer_cerca()
	elif lejos_de(jugador) > 150.0:
		aparecer_cerca()
	pensar()
	avanzar(cuanto_correr(), delta)
	cuerpo.dar_pasos(rapidez, vuelta)
	cuerpo.inclinar(flota, delta)
	RenderingServer.global_shader_parameter_set("gato_lugar", global_position)
	cuerpo.mirar(jugador.camara, 1.0 if quiere_mirar() else 0.0, delta)


func lejos_de(cosa):
	return global_position.distance_to(cosa.global_position)


func nervioso():
	return marea.nerviosa()


# ---------- decidir ----------

func pensar():
	if modo == "guiar":
		seguir_guiando()
		return
	if modo == "mimo":
		if falta <= 0.0:
			quedarse("quieto", 3.0, 6.0)
		return
	if modo != "seguir" and modo != "llego" and se_queda_atras():
		empezar("seguir", 60.0)
	if modo == "seguir":
		meta = jugador.global_position
		if lejos_de(jugador) < 2.6 and not hay_que_trepar():
			quedarse("quieto", 1.5, 4.0)
	elif modo == "cazar":
		perseguir()
	elif modo in ["pasear", "oler"] and llego(0.35):
		quedarse("quieto", 1.0, 3.0)
	if falta <= 0.0:
		decidir()


func se_queda_atras():
	return lejos_de(jugador) > 9.0 or (jugador.rapidez_real() > 3.5 and lejos_de(jugador) > 4.0) or hay_que_trepar()


func empezar(cual, cuanto):
	modo = cual
	falta = cuanto
	ruta = []
	falta_ruta = 0.0
	cuerpo.pose({"quieto": "andar", "sentado": "sentado", "lamer": "lamer", "nervioso": "nervioso", "mimo": "acariciado", "llego": "sentado"}.get(cual, "andar"))


func quedarse(cual, menos, mas):
	empezar(cual, randf_range(menos, mas))


func decidir():
	if nervioso() and randf() < 0.5:
		quedarse("nervioso", 3.0, 6.0)
		return
	var suerte = randf()
	presa = buscar_cangrejo()
	if presa and suerte < 0.35 and not nervioso():
		empezar("cazar", 5.0)
	elif suerte < 0.55:
		meta = punto_cerca(jugador.global_position, 2.5, 7.0)
		empezar("pasear", randf_range(4.0, 8.0))
	elif suerte < 0.68:
		meta = punto_cerca(global_position, 0.8, 2.5)
		empezar("oler", 5.0)
	elif suerte < 0.80 or flota:
		quedarse("quieto", 3.0, 7.0)
	elif suerte < 0.93:
		quedarse("sentado", 8.0, 16.0)
	else:
		quedarse("lamer", 5.0, 9.0)


func punto_cerca(centro, menos, mas):
	for i in 12:
		var lado = Vector2.from_angle(randf() * TAU) * randf_range(menos, mas)
		var p = centro + Vector3(lado.x, 0, lado.y)
		if centro.y > terreno.altura(centro.x, centro.z) + 1.0:
			return p.lerp(centro, 0.75)
		p.y = terreno.altura(p.x, p.z)
		if terreno.nivel_agua(p.x, p.z) < p.y and terreno.pendiente(p.x, p.z) < 35.0:
			return p
	return centro


func buscar_cangrejo():
	for c in get_tree().get_nodes_in_group("cangrejos"):
		if lejos_de(c) < 8.0 and abs(c.global_position.y - global_position.y) < 1.5:
			return c
	return null


func perseguir():
	meta = presa.global_position
	if lejos_de(presa) < 1.0:
		cuerpo.saltar()
		rapidez = min(rapidez, 2.0)
		quedarse("quieto", 2.0, 4.0)


# ---------- guiar con la Q ----------

func guiar():
	if modo == "guiar" or modo == "mimo":
		return
	if espera_guia > 0.0:
		Inventario.aviso.emit("Bigotes te mira y se lame una pata. Ya te mostró algo hace poco.")
		quedarse("lamer", 3.0, 4.0)
		return
	espera_guia = 12.0
	destino = lo_mas_cercano()
	if destino == null:
		Inventario.aviso.emit("Bigotes olfatea el aire... y se sienta. No hay nada cerca.")
		empezar("sentado", 6.0)
		return
	maullar("atencion")
	Inventario.aviso.emit("Bigotes levanta las orejas y echa a andar. Síguelo.")
	empezar("guiar", 90.0)


func lo_mas_cercano():
	var mejor = null
	var cerca = 170.0
	for cosa in cosas_por_encontrar():
		var d = lejos_de(cosa)
		if d > 3.0 and d < cerca:
			cerca = d
			mejor = cosa
	return mejor


func cosas_por_encontrar():
	var lista = []
	for cofre in get_tree().get_nodes_in_group("cofres"):
		if cofre.cantidad > 0:
			lista.append(cofre)
	for secreto in get_tree().get_nodes_in_group("secretos"):
		if not secreto.visto:
			lista.append(secreto)
	for diario in get_tree().get_nodes_in_group("diarios"):
		if not diario.leido():
			lista.append(diario)
	return lista


func seguir_guiando():
	if not is_instance_valid(destino) or falta <= 0.0:
		quedarse("quieto", 2.0, 4.0)
		return
	meta = destino.global_position
	if lejos_de(destino) < 2.2:
		maullar("dulce")
		Inventario.aviso.emit("Bigotes se sienta y maúlla. Encontró algo.")
		empezar("llego", 10.0)


func esperando():
	return modo == "guiar" and lejos_de(jugador) > 9.0


# ---------- mimos ----------

func dejarse_acariciar():
	empezar("mimo", 3.4)
	rapidez = 0.0
	var frente = Basis(Vector3.UP, jugador.giro)
	var mano = 1.0 if jugador.brazos.herramienta == "antorcha" else -1.0
	var p = jugador.global_position + frente * Vector3(mano * 0.04, 0, -0.43)
	p.y = global_position.y
	var t = create_tween().set_parallel().set_trans(Tween.TRANS_SINE).set_process_mode(Tween.TWEEN_PROCESS_PHYSICS)
	t.tween_property(self, "global_position", p, 0.4)
	t.tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, jugador.giro + mano * 1.2), 0.4)


func ronronear():
	maullar("ronroneo")
	Necesidades.curar(5.0)
	cuerpo.cerrar_ojos(2.4)
	Inventario.aviso.emit("Bigotes ronronea. Te sientes un poco mejor.")


# ---------- voz y mirada ----------

func hablar(delta):
	falta_voz -= delta
	if falta_voz > 0.0:
		return
	if esperando():
		maullar("atencion")
		falta_voz = 4.0
	elif nervioso():
		maullar("miedo")
		falta_voz = randf_range(4.0, 9.0)
	else:
		maullar(["dulce", "hambre"].pick_random())
		falta_voz = randf_range(35.0, 80.0)


func maullar(cual):
	voz.stream = VOCES[cual]
	voz.pitch_scale = randf_range(0.95, 1.08)
	voz.play()


func quiere_mirar():
	if esperando():
		return true
	return modo in ["quieto", "sentado", "mimo", "llego"] and lejos_de(jugador) < 6.0 and jugador_al_frente()


func jugador_al_frente():
	var hacia = jugador.global_position - global_position
	return (-global_basis.z).angle_to(hacia) < 1.9


# ---------- moverse ----------

func cuanto_correr():
	var v = 0.0
	match modo:
		"seguir":
			v = 2.2
			if lejos_de(jugador) > 12.0:
				v = 7.5
			elif lejos_de(jugador) > 6.0:
				v = 4.5
		"pasear":
			v = PASEAR
		"oler":
			v = OLER
		"cazar":
			v = CAZAR
		"guiar":
			v = 0.0 if esperando() else GUIAR
	if nervioso():
		v *= 1.2
	return min(v, 1.1) if flota else v


func llego(cuanto):
	return Vector2(meta.x - global_position.x, meta.z - global_position.z).length() < cuanto


func avanzar(quiere, delta):
	if modo == "mimo":
		vuelta = 0.0
		return
	var hacia = proximo_paso(delta) - global_position
	hacia.y = 0
	if not hay_que_trepar():
		hacia = bordear(hacia, delta)
	var desvio = 0.0
	if quiere > 0.0 and hacia.length() > 0.05:
		desvio = angle_difference(rotation.y, atan2(-hacia.x, -hacia.z))
		quiere *= clamp(cos(desvio), 0.12, 1.0)
	elif esperando():
		desvio = angle_difference(rotation.y, atan2(global_position.x - jugador.global_position.x, global_position.z - jugador.global_position.z))
	vuelta = lerp(vuelta, clamp(desvio * 6.0, -5.0, 5.0), 1.0 - exp(-10.0 * delta))
	rotation.y += vuelta * delta
	rapidez = move_toward(rapidez, quiere, (5.0 if quiere > rapidez else 7.0) * delta)
	var antes = global_position
	mover_cuerpo(delta)
	revisar_trabado(antes, quiere, delta)


func mover_cuerpo(delta):
	var v = -global_basis.z * rapidez
	var agua = terreno.nivel_agua(global_position.x, global_position.z)
	flota = agua - global_position.y > HONDO
	if flota:
		velocity = Vector3(v.x, (agua - HONDO - global_position.y) * 5.0, v.z)
	else:
		velocity = Vector3(v.x, velocity.y - 18.0 * delta, v.z)
		if is_on_floor():
			velocity.y = -0.5
	move_and_slide()
	rapidez = min(rapidez, Vector2(velocity.x, velocity.z).length() + 0.3)
	if global_position.y < terreno.altura(global_position.x, global_position.z) - 0.6:
		global_position.y = terreno.altura(global_position.x, global_position.z) + 0.1


# Si algo le tapa el paso usa el mapa de caminos; si no, va derecho.
func proximo_paso(delta):
	var hasta = trepar() if hay_que_trepar() else meta
	falta_ruta -= delta
	if falta_ruta <= 0.0 or hasta.distance_to(ruta_hasta) > 3.0:
		falta_ruta = 1.0
		ruta_hasta = hasta
		ruta = [] if camino_libre(hasta) else Array(caminos.ruta(global_position, hasta)).slice(1)
	while not ruta.is_empty() and Vector2(global_position.x, global_position.z).distance_to(ruta[0]) < 1.1:
		ruta.pop_front()
	return Vector3(ruta[0].x, 0, ruta[0].y) if not ruta.is_empty() else hasta


func camino_libre(hasta):
	var d = global_position.distance_to(hasta)
	if d < 2.5 or hay_que_trepar() and d < 14.0:
		return true
	if d > 14.0:
		return false
	for lado in [-0.15, 0.15]:
		var corre = global_basis.x * lado + Vector3.UP * 0.3
		var rayo = PhysicsRayQueryParameters3D.create(global_position + corre, hasta + corre, 3)
		if not get_world_3d().direct_space_state.intersect_ray(rayo).is_empty():
			return false
	return true


# Si toca un tronco o una piedra, camina pegado al borde hasta pasarlo.
func bordear(hacia, delta):
	esquiva -= delta
	for i in get_slide_collision_count():
		var n = get_slide_collision(i).get_normal()
		if n.y < 0.65 and hacia.dot(n) < 0.0:
			n.y = 0
			pared = n.normalized()
			if esquiva <= 0.0:
				lado_libre = 1.0 if hacia.dot(pared.cross(Vector3.UP)) > 0.0 else -1.0
			esquiva = 0.35
	if esquiva <= 0.0:
		return hacia
	return pared.cross(Vector3.UP) * lado_libre + pared * 0.4


func revisar_trabado(antes, quiere, delta):
	var avance = Vector2(global_position.x - antes.x, global_position.z - antes.z).length()
	trabado = trabado + delta if quiere > 0.3 and avance < quiere * delta * 0.25 else 0.0
	if trabado < 1.2:
		return
	trabado = 0.0
	if modo in ["seguir", "guiar"]:
		dar_un_rodeo()
	else:
		quedarse("quieto", 1.0, 2.0)


func dar_un_rodeo():
	lado_libre = -lado_libre
	esquiva = 0.8
	rotation.y += [1.4, -1.4].pick_random()
	falta_ruta = 1.0
	var p = global_position - global_basis.z * 1.5
	ruta = [Vector2(p.x, p.z)] + Array(caminos.ruta(p, ruta_hasta)).slice(1)


# ---------- refugio ----------

func refugio():
	return get_tree().get_first_node_in_group("refugio")


func hay_que_trepar():
	var r = refugio()
	if r == null:
		return false
	var p = r.to_local(global_position)
	var del_suelo = global_position.y - terreno.altura(global_position.x, global_position.z)
	var alto = del_suelo > 0.5 and abs(p.x) < 2.3 and p.z > -2.3 and p.z < 9.5
	return (Necesidades.en_refugio and (p.y < 5.2 or p.z > 1.9)) or (alto and not Necesidades.en_refugio)


# Sube o baja por el centro de la rampa. Si esta debajo del refugio, primero lo rodea.
func trepar():
	var r = refugio()
	var p = r.to_local(global_position)
	var pie = r.to_local(r.pie_de_rampa())
	if abs(p.x) < 0.65 and p.z > 1.0 and p.z < pie.z + 0.6 and p.y > r.alto_rampa(p.z) - 0.3:
		return r.final_de_rampa() if Necesidades.en_refugio else r.pie_de_rampa()
	if not Necesidades.en_refugio:
		return r.final_de_rampa()
	if p.z > pie.z - 0.4:
		return r.pie_de_rampa()
	if abs(p.x) < 2.3:
		return r.to_global(Vector3(3.0 if p.x > 0.0 else -3.0, 0, p.z))
	return r.to_global(Vector3(p.x, 0, pie.z + 1.0))


# ---------- aparecer y guardar ----------

func aparecer_cerca():
	var p = jugador.global_position + Vector3(0.8, 0.0, 0.8)
	for i in 20:
		var lado = Vector2.from_angle(jugador.giro + randf_range(-1.2, 1.2) - PI / 2.0) * randf_range(2.0, 4.0)
		var q = jugador.global_position + Vector3(lado.x, 0, -lado.y)
		q.y = terreno.altura(q.x, q.z)
		if not Necesidades.en_refugio and abs(q.y - jugador.global_position.y) < 1.2 and terreno.nivel_agua(q.x, q.z) < q.y:
			p = q
			break
	poner_en(p + Vector3.UP * 0.1)
	quedarse("quieto", 1.0, 3.0)


func poner_en(p):
	global_position = p
	velocity = Vector3.ZERO
	rapidez = 0.0
	reset_physics_interpolation()


func guardar():
	var vistos = []
	for secreto in get_tree().get_nodes_in_group("secretos"):
		if secreto.visto:
			vistos.append(String(secreto.name))
	return {"lugar": global_position, "giro": rotation.y, "vistos": vistos}


func cargar(datos):
	poner_en(datos.lugar + Vector3.UP * 0.05)
	rotation.y = datos.giro
	for secreto in get_tree().get_nodes_in_group("secretos"):
		secreto.visto = String(secreto.name) in datos.vistos
