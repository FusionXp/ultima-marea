class_name GatoCuerpo
extends Node3D
# Cuerpo de Bigotes: pasos a la medida de su velocidad, inclinacion, mirada y ojos.

# Metros que avanza en una vuelta completa de cada paso.
const ZANCADAS = [0.347, 0.536, 1.47]
const TROTA = 1.5
const CORRE = 2.5
const LARGO = 0.15

var cabeceo = 0.0
var lado = 0.0
var altura = 0.0
var pestaneo = 3.0

@onready var ojos = find_child("Ojo_d").material_override
@onready var gato = get_parent()
@onready var arbol = $"../Animacion"
@onready var mirada = find_children("*", "LookAtModifier3D", true, false)[0]
@onready var reloj = get_tree().get_first_node_in_group("reloj")


func _ready():
	pose("andar")


func _process(delta):
	pestaneo -= delta
	if pestaneo <= 0.0:
		pestaneo = randf_range(2.0, 6.0)
		cerrar_ojos(0.16)
	if reloj:
		ojos.set_shader_parameter("noche", 1.0 - reloj.luz())


func cerrar_ojos(tarda):
	var t = create_tween()
	t.tween_property(ojos, "shader_parameter/cerrado", 1.0, tarda * 0.4)
	t.tween_property(ojos, "shader_parameter/cerrado", 0.0, tarda * 0.6)


func pose(cual):
	if arbol["parameters/pose/current_state"] != cual:
		arbol["parameters/pose/transition_request"] = cual


func saltar():
	arbol["parameters/salto/request"] = AnimationNodeOneShot.ONE_SHOT_REQUEST_FIRE


# La vuelta de las patas dura lo que tarda el cuerpo en avanzar una zancada: asi no resbalan.
func dar_pasos(rapidez, vuelta):
	var v = max(rapidez, abs(vuelta) * 0.12)
	# Cambia de paso en poco margen: mezclar dos pasos distintos haria resbalar las patas.
	var k = clamp((v - TROTA) / 0.3, 0.0, 1.0) + clamp((v - CORRE) / 0.4, 0.0, 1.0)
	var paso = int(min(k, 1.0))
	var zancada = lerp(ZANCADAS[paso], ZANCADAS[paso + 1], k - paso)
	arbol["parameters/pasos/blend_position"] = 1.0 + k
	arbol["parameters/ritmo/scale"] = v / zancada
	arbol["parameters/mueve/blend_amount"] = smoothstep(0.04, 0.25, v)


func mirar(cosa, fuerza, delta):
	if cosa:
		mirada.target_node = mirada.get_path_to(cosa)
	mirada.influence = move_toward(mirada.influence, fuerza, delta * 2.0)


func suelo_en(adelante, costado):
	var p = gato.global_position + gato.global_basis * Vector3(costado, 0, -adelante)
	var rayo = PhysicsRayQueryParameters3D.create(p + Vector3.UP * 0.35, p + Vector3.DOWN * 0.45, 3)
	var toque = get_world_3d().direct_space_state.intersect_ray(rayo)
	return toque.position.y if toque else gato.global_position.y


# Se acomoda poco a poco a la forma del suelo, para no temblar con cada piedra.
func inclinar(flota, delta):
	var frente = gato.global_position.y
	var atras = frente
	var derecha = frente
	var izquierda = frente
	if not flota:
		frente = suelo_en(LARGO, 0.0)
		atras = suelo_en(-LARGO, 0.0)
		derecha = suelo_en(0.0, 0.07)
		izquierda = suelo_en(0.0, -0.07)
	var k = 1.0 - exp(-9.0 * delta)
	cabeceo = lerp(cabeceo, clamp(atan2(frente - atras, LARGO * 2.0), -0.8, 0.8), k)
	lado = lerp(lado, clamp(atan2(derecha - izquierda, 0.14), -0.4, 0.4) * 0.7, k)
	altura = lerp(altura, clamp((frente + atras) / 2.0 - gato.global_position.y, -0.12, 0.12), k)
	position.y = altura
	basis = Basis(Vector3.RIGHT, cabeceo) * Basis(Vector3.BACK, lado)
