class_name Interaccion
extends Area3D
# Zona de ayuda delante de los ojos: elige lo que esta mas cerca del centro de la vista.

signal cambio_ayuda(texto)

const LEJOS = 2.3
const ANGULO = 0.42
const MUNDO_Y_ARBOLES = 3
const HOLGURA = 0.11
const LEJOS_AGUA = 2.5

var elegido = null
var texto_actual = ""

@onready var agua = $AguaPotable
@onready var brazos = $"../Brazos"
@onready var terreno = get_tree().get_first_node_in_group("terreno")


func _physics_process(_delta):
	var nuevo = buscar()
	if nuevo != elegido:
		if is_instance_valid(elegido):
			elegido.resaltar(false)
		elegido = nuevo
		if elegido:
			elegido.resaltar(true)
	mostrar_ayuda()


func buscar():
	var mejor = null
	var nota_mejor = 999.0
	for cosa in get_overlapping_areas():
		if not cosa is Usable or cosa.agotado:
			continue
		var hacia = cosa.centro() - global_position
		var angulo = (-global_basis.z).angle_to(hacia)
		if hacia.length() > LEJOS or angulo > ANGULO or tapado(cosa):
			continue
		var nota = angulo + hacia.length() * 0.08
		if nota < nota_mejor:
			nota_mejor = nota
			mejor = cosa
	if mejor == null and mira_agua_dulce():
		return agua
	return mejor


# Avanza por la mirada hasta tocar el agua. El mar no se puede beber.
func mira_agua_dulce():
	if terreno == null:
		return false
	for i in range(2, 11):
		var p = global_position - global_basis.z * LEJOS_AGUA * i / 10.0
		if p.y < terreno.altura(p.x, p.z):
			return false
		if p.y < terreno.nivel_agua(p.x, p.z):
			return terreno.es_agua_dulce(p.x, p.z)
	return false


func tapado(cosa):
	var destino = cosa.centro() + Vector3.UP * 0.08
	var rayo = PhysicsRayQueryParameters3D.create(global_position, destino, MUNDO_Y_ARBOLES)
	return not get_world_3d().direct_space_state.intersect_ray(rayo).is_empty()


# Los troncos delgados son dificiles de apuntar: si el centro falla, prueba un poco a los lados.
func mirar_arbol(lejos):
	var toque = rayo_a_arbol(lejos, Vector3.ZERO)
	for lado in [Vector3.LEFT, Vector3.RIGHT, Vector3.DOWN, Vector3.UP]:
		for parte in [0.5, 1.0]:
			if toque.is_empty():
				toque = rayo_a_arbol(lejos, lado * HOLGURA * parte)
	return toque


func rayo_a_arbol(lejos, desvio):
	var fin = global_position + global_basis * (Vector3.FORWARD + desvio) * lejos
	var rayo = PhysicsRayQueryParameters3D.create(global_position, fin, MUNDO_Y_ARBOLES)
	var toque = get_world_3d().direct_space_state.intersect_ray(rayo)
	if toque and toque.collider is Arbol:
		return toque
	return {}


func mostrar_ayuda():
	var texto = ""
	if brazos.ocupado:
		texto = ""
	elif elegido:
		texto = elegido.texto_ayuda()
	else:
		var toque = mirar_arbol(1.9)
		if toque:
			texto = toque.collider.texto_ayuda()
	if texto != texto_actual:
		texto_actual = texto
		cambio_ayuda.emit(texto)
