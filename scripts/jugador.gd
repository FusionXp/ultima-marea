class_name Jugador
extends CharacterBody3D

const CAMINAR = 4.3
const SENSIBILIDAD = 0.0018
const CORRER = 7.0
const SALTO = 5.5
const GRAVEDAD = 18.0
const ALTURA_OJOS = 1.62
const HONDO_NADAR = 1.15
const LIMITE = 262.0
const AGACHADO = 0.72
const AGACHADO_GATO = 0.93
const PASOS = {
	"arena": [preload("res://sonidos/paso_1.mp3"), preload("res://sonidos/paso_2.mp3")],
	"pasto": [preload("res://sonidos/paso_pasto.mp3"), preload("res://sonidos/paso_pasto2.mp3")],
	"agua": [preload("res://sonidos/salpicadura.mp3")],
}

var giro = 0.0
var mirada = 0.0
var puede_moverse = true
var camino = 0.0
var vaiven = 0.0
var avance_golpe = Vector3.ZERO
var terreno = null
var hundido = -99.0
var bajo_agua = false
var estaba_en_agua = false
var agachado = 0.0

@onready var cabeza = $Cabeza
@onready var camara = $Cabeza/Camara
@onready var brazos = $Cabeza/Camara/Brazos
@onready var interaccion = $Cabeza/Camara/Interaccion
@onready var pasos = $Pasos
@onready var vista_agua = $VistaAgua
@onready var marea = get_tree().get_first_node_in_group("marea")


func _ready():
	add_to_group("jugador")
	giro = rotation.y
	rotation.y = 0
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	Inventario.fabricado.connect(brazos.al_fabricar)
	terreno = get_tree().get_first_node_in_group("terreno")


func _unhandled_input(evento):
	if not puede_moverse:
		return
	if evento is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		mirar(evento.relative)
	elif evento.is_action_pressed("golpear"):
		brazos.golpear()
	elif evento.is_action_pressed("usar"):
		brazos.recoger(interaccion.elegido)
	elif evento.is_action_pressed("antorcha"):
		brazos.alternar_antorcha()
	elif evento.is_action_pressed("gato"):
		get_tree().call_group("gato", "guiar")
	elif evento.is_action_pressed("senal"):
		get_tree().call_group("senal", "alternar")


func mirar(movimiento):
	var cuanto = SENSIBILIDAD * Ajustes.sensibilidad
	giro -= movimiento.x * cuanto
	mirada = clamp(mirada - movimiento.y * cuanto, -1.48, 1.48)
	brazos.balancear(movimiento)


func _physics_process(delta):
	medir_agua()
	var rapidez = CORRER if esta_corriendo() else CAMINAR
	if en_agua():
		rapidez *= 0.55
	var meta = leer_direccion() * rapidez + avance_golpe + corriente_del_borde()
	if marea:
		meta += marea.arrastre(self, delta)
	var agarre = 12.0 if is_on_floor() else 3.0
	velocity.x = lerp(velocity.x, meta.x, 1.0 - exp(-agarre * delta))
	velocity.z = lerp(velocity.z, meta.z, 1.0 - exp(-agarre * delta))
	if nadando():
		flotar(delta)
	elif not is_on_floor():
		velocity.y -= GRAVEDAD * delta
	elif puede_moverse and Input.is_action_just_pressed("saltar"):
		velocity.y = SALTO
	move_and_slide()
	sonar_pasos(delta)


func teletransportar(lugar):
	global_position = lugar
	velocity = Vector3.ZERO
	reset_physics_interpolation()


func guardar():
	return {"lugar": global_position, "giro": giro, "mirada": mirada, "herramienta": brazos.herramienta}


func cargar(datos):
	teletransportar(datos.lugar + Vector3.UP * 0.05)
	giro = datos.giro
	mirada = datos.mirada
	brazos.cambiar_a(datos.herramienta)


func medir_agua():
	if terreno == null:
		return
	var p = global_position
	hundido = terreno.nivel_agua(p.x, p.z) - p.y
	if en_agua() and not estaba_en_agua:
		sonar("agua", 0.8)
	estaba_en_agua = en_agua()


func en_agua():
	return hundido > 0.3


func nadando():
	return hundido > HONDO_NADAR


func flotar(delta):
	var meta = (hundido - HONDO_NADAR) * 2.5
	if puede_moverse and Input.is_action_pressed("saltar"):
		meta = 2.0
	velocity.y = lerp(velocity.y, meta, 1.0 - exp(-4.0 * delta))


# Mar adentro la corriente empuja de vuelta a la isla.
func corriente_del_borde():
	var plano = Vector3(global_position.x, 0, global_position.z)
	return -plano.normalized() * clamp(plano.length() - LIMITE, 0.0, 9.0)


func leer_direccion():
	if not puede_moverse or brazos.pide_quieto():
		return Vector3.ZERO
	var teclas = Input.get_vector("izquierda", "derecha", "adelante", "atras")
	return Basis(Vector3.UP, giro) * Vector3(teclas.x, 0, teclas.y)


func esta_corriendo():
	return puede_moverse and Input.is_action_pressed("correr")


func rapidez_real():
	return Vector2(velocity.x, velocity.z).length()


func _process(delta):
	var rapidez = rapidez_real() if is_on_floor() else 0.0
	mirar_bajo_agua()
	mover_camara(rapidez, delta)
	brazos.rapidez = rapidez


func mover_camara(rapidez, delta):
	vaiven += delta * rapidez * 1.45
	var fuerza = clamp(rapidez / CORRER, 0.0, 1.0)
	var pies = get_global_transform_interpolated().origin
	var baja = 0.0
	if brazos.gesto == "acariciar":
		baja = AGACHADO_GATO
		mirada = lerp(mirada, -0.42, 1.0 - exp(-6.0 * delta))
	elif brazos.pide_quieto():
		baja = AGACHADO
	agachado = lerp(agachado, baja, 1.0 - exp(-6.0 * delta))
	cabeza.global_position = pies + Vector3.UP * (ALTURA_OJOS - agachado + sin(vaiven * 2.0) * 0.022 * fuerza + mecer())
	cabeza.rotation = Vector3(mirada, giro, cos(vaiven) * 0.004 * fuerza)
	var angulo = 77.0 if rapidez > CAMINAR + 1.0 else 70.0
	camara.fov = lerp(camara.fov, angulo, 1.0 - exp(-6.0 * delta))


func mecer():
	return sin(Time.get_ticks_msec() * 0.002) * 0.06 - 0.12 if nadando() else 0.0


func mirar_bajo_agua():
	if terreno:
		var p = camara.global_position
		bajo_agua = p.y < terreno.nivel_agua(p.x, p.z) - 0.02
	vista_agua.visible = bajo_agua


func sonar(cual, tono = 1.0):
	pasos.stream = PASOS[cual].pick_random()
	pasos.volume_db = -9.0 if cual == "agua" else 3.0
	pasos.pitch_scale = randf_range(0.85, 1.05) * tono
	pasos.play()


func que_piso():
	if en_agua():
		return "agua"
	return "pasto" if terreno and global_position.y > 3.2 else "arena"


func sonar_pasos(delta):
	if not is_on_floor() and not nadando():
		return
	camino += rapidez_real() * delta
	if camino > (2.8 if esta_corriendo() else 2.2):
		camino = 0.0
		sonar(que_piso())
