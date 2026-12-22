class_name Brazos
extends Node3D
# Manos y herramientas. Nada de lo que se ve aqui puede entrar en un tronco.

signal toco(arbol)

const MUNDO_Y_ARBOLES = 3
const MARGEN = 0.04
const RECOGER_MAXIMO = 0.13
const ALCANCE_GOLPE = 1.9
const CONTACTO = 0.36
const DISTANCIA_GOLPE = 0.76
# Puntos de la antorcha que se vigilan, medidos desde el hueso de la mano.
const PUNTOS_ANTORCHA = [
	Vector3(0, 0.52, 0), Vector3(0.05, 0.4, 0), Vector3(-0.05, 0.4, 0), Vector3(0, 0.4, 0.05),
	Vector3(0, 0.3, 0), Vector3(0, 0.15, 0), Vector3(0, -0.12, 0),
]
# Para estos gestos el jugador se agacha y no camina.
const GESTOS_QUIETOS = ["beber", "acariciar"]
const HUESOS_MANO = ["hand", "index_01", "index_02", "middle_01", "middle_02", "pinky_01", "lowerarm"]
const DEDOS = ["index_03", "middle_03", "ring_03", "pinky_03", "thumb_03"]
const PUNTA_DEDO = Vector3(0, 0.025, 0)
# Contorno del antebrazo, medido desde el codo: las ramas delgadas pasaban entre los puntos.
const ANTEBRAZO = [
	Vector3(0.035, 0.1, 0), Vector3(-0.035, 0.1, 0), Vector3(0.03, 0.15, 0), Vector3(-0.03, 0.15, 0),
	Vector3(0.03, 0.2, 0), Vector3(-0.03, 0.2, 0), Vector3(0, 0.2, 0.03), Vector3(0, 0.2, -0.03),
]

@export var materiales: Array[BaseMaterial3D]
# Donde queda el filo, visto desde la camara, en el cuadro del contacto.
@export var filo_en_contacto = Vector3(0, 0, -0.7)
# Puntos repartidos por toda el hacha, sacados de su malla.
@export var puntos_hacha: Array[Vector3]

var herramienta = ""
var rapidez = 0.0
var ritmo = 0.0
var ocupado = false
var objetivo = null
var golpeando = false
var gesto = ""
var reloj_golpe = 0.0
var blanco = {}
var balanceo = Vector2.ZERO
var retraso = 0.0
var recorte = 1.0
var empuje = Vector3.ZERO
var meta_empuje = Vector3.ZERO

@onready var camara = get_parent()
@onready var jugador = owner
@onready var esqueleto = $Modelo/Esqueleto/Skeleton3D
@onready var arbol_der = $ArbolDerecho
@onready var arbol_izq = $ArbolIzquierdo
@onready var derecha = arbol_der["parameters/playback"]
@onready var izquierda = arbol_izq["parameters/playback"]
@onready var hacha = $Modelo/Esqueleto/Skeleton3D/ManoDerecha/Hacha
@onready var antorcha = $Modelo/Esqueleto/Skeleton3D/ManoIzquierda/Antorcha
@onready var cocos = [$Modelo/Esqueleto/Skeleton3D/ManoDerecha/MedioCoco, $Modelo/Esqueleto/Skeleton3D/ManoIzquierda/MedioCoco]


func _ready():
	process_priority = 10
	soltar()


func al_fabricar(id):
	if id == "hacha":
		cambiar_a("hacha")


func cambiar_a(nueva):
	if ocupado or herramienta == nueva:
		return
	herramienta = nueva
	derecha.travel("hacha" if nueva == "hacha" else "vacia")
	izquierda.travel("antorcha" if nueva == "antorcha" else "vacia")


func alternar_antorcha():
	if not Inventario.tiene("antorcha"):
		Inventario.aviso.emit("No tienes antorcha. Fabrícala con [Tab].")
	elif herramienta != "antorcha":
		cambiar_a("antorcha")
	elif Inventario.tiene("hacha"):
		cambiar_a("hacha")
	else:
		cambiar_a("")


func golpear():
	if herramienta != "hacha" and Inventario.tiene("hacha"):
		cambiar_a("hacha")
		return
	if ocupado or derecha.get_current_node() != "hacha":
		return
	ocupado = true
	golpeando = true
	reloj_golpe = 0.0
	blanco = jugador.interaccion.mirar_arbol(ALCANCE_GOLPE)
	derecha.travel("golpe")


# La llama la animacion "golpe" en el cuadro en que el filo toca.
func contacto():
	var toque = jugador.interaccion.mirar_arbol(ALCANCE_GOLPE)
	if toque:
		toque.collider.recibir_golpe(toque.position, toque.normal, jugador.global_position)
		toco.emit(toque.collider)


func recoger(cosa):
	if ocupado or cosa == null or cosa.agotado:
		return
	if cosa.gesto == "":
		cosa.tomar(global_position)
		return
	ocupado = true
	objetivo = cosa
	gesto = cosa.gesto
	cosa.empezar()
	if herramienta == "antorcha":
		derecha.travel(gesto)
	else:
		izquierda.travel(gesto)


func pide_quieto():
	return gesto in GESTOS_QUIETOS


# La llaman los gestos en el cuadro en que la mano llega a la cosa.
func tomar():
	if is_instance_valid(objetivo):
		var mano = "herramienta_r" if herramienta == "antorcha" else "herramienta_l"
		objetivo.tomar(punto_hueso(mano, Vector3.ZERO))
	objetivo = null
	if gesto == "comer":
		cocos[0 if herramienta == "antorcha" else 1].visible = true


# La mano sale de la vista y deja la cascara.
func soltar():
	for coco in cocos:
		coco.visible = false


# La llaman las animaciones al terminar.
func terminar():
	ocupado = false
	gesto = ""
	golpeando = false


func balancear(movimiento):
	balanceo -= movimiento * 0.00012
	balanceo = balanceo.limit_length(0.03)


# Va despues de la camara y de las animaciones, para medir la pose de este mismo cuadro.
func _process(delta):
	ritmo = lerp(ritmo, rapidez, 1.0 - exp(-7.0 * delta))
	arbol_der["parameters/vacia/blend_position"] = ritmo
	arbol_der["parameters/hacha/blend_position"] = ritmo
	arbol_izq["parameters/vacia/blend_position"] = ritmo
	arbol_izq["parameters/antorcha/blend_position"] = ritmo
	hacha.visible = derecha.get_current_node() in ["hacha", "sacar", "guardar", "golpe"]
	antorcha.visible = izquierda.get_current_node() in ["antorcha", "sacar_antorcha", "guardar_antorcha"]
	acompanar_golpe(delta)
	balanceo = balanceo.lerp(Vector2.ZERO, 1.0 - exp(-8.0 * delta))
	position = Vector3(balanceo.x, -balanceo.y, retraso) + empuje
	no_atravesar(delta)


func acompanar_golpe(delta):
	jugador.avance_golpe = Vector3.ZERO
	if not golpeando or blanco.is_empty():
		empuje = empuje.lerp(Vector3.ZERO, 1.0 - exp(-12.0 * delta))
		return
	reloj_golpe += delta
	var lejos = camara.global_position.distance_to(blanco.position)
	if reloj_golpe < CONTACTO and lejos > DISTANCIA_GOLPE:
		var hacia = blanco.position - jugador.global_position
		hacia.y = 0
		jugador.avance_golpe = hacia.normalized() * (lejos - DISTANCIA_GOLPE) / 0.14
	var fuerza = smoothstep(0.12, CONTACTO, reloj_golpe) * (1.0 - smoothstep(0.45, 0.75, reloj_golpe))
	if reloj_golpe <= CONTACTO + 0.07:
		var meta = camara.global_transform.affine_inverse() * blanco.position - filo_en_contacto
		meta_empuje = Vector3(clamp(meta.x, -0.12, 0.12), clamp(meta.y, -0.12, 0.12), clamp(meta.z, -0.10, 0.12))
	empuje = meta_empuje * fuerza


func punto_hueso(nombre, desde_hueso):
	var hueso = esqueleto.find_bone(nombre)
	return esqueleto.global_transform * (esqueleto.get_bone_global_pose(hueso) * desde_hueso)


func puntos_visibles():
	var puntos = []
	for lado in ["_r", "_l"]:
		for hueso in HUESOS_MANO:
			puntos.append(punto_hueso(hueso + lado, Vector3.ZERO))
		for dedo in DEDOS:
			puntos.append(punto_hueso(dedo + lado, PUNTA_DEDO))
		for p in ANTEBRAZO:
			puntos.append(punto_hueso("lowerarm" + lado, p))
	if hacha.visible:
		for p in puntos_hacha:
			puntos.append(punto_hueso("herramienta_r", p))
	if antorcha.visible:
		for p in PUNTOS_ANTORCHA:
			puntos.append(punto_hueso("herramienta_l", p))
	return puntos


# Primero la mano se recoge un poco. Lo que falte lo cubre z_clip_scale del material.
func no_atravesar(delta):
	var medida = medir()
	var meta = 0.0
	if not golpeando:
		meta = clamp(retraso + medida.sobra, 0.0, RECOGER_MAXIMO)
	retraso = lerp(retraso, meta, 1.0 - exp(-14.0 * delta))
	if medida.parte < recorte:
		recorte = medida.parte
	else:
		recorte = lerp(recorte, medida.parte, 1.0 - exp(-10.0 * delta))
	for m in materiales:
		m.z_clip_scale = recorte


# Compara lo lejos que llega cada punto con el espacio libre que hay hasta el tronco.
func medir():
	var espacio = get_world_3d().direct_space_state
	var ojo = camara.global_position
	var parte = 1.0
	var sobra = -RECOGER_MAXIMO
	for punto in puntos_visibles():
		var largo = ojo.distance_to(punto)
		var fin = ojo + (punto - ojo) * (1.0 + (RECOGER_MAXIMO + MARGEN) / largo)
		var rayo = PhysicsRayQueryParameters3D.create(ojo, fin, MUNDO_Y_ARBOLES)
		var toque = espacio.intersect_ray(rayo)
		if toque:
			var libre = ojo.distance_to(toque.position) - MARGEN
			parte = min(parte, libre / largo)
			sobra = max(sobra, largo - libre)
	return {"parte": clamp(parte, 0.3, 1.0), "sobra": sobra}
