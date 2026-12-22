extends Node
# Vida, hambre, sed y calor. Los numeros son los del juego original.

signal murio
signal cambio
signal comio

const HAMBRE = 0.1
const SED = 0.14
const FRIO = 0.45
const LEJOS_FUEGO = 7.0

var vida = 100.0
var hambre = 100.0
var sed = 100.0
var calor = 100.0
var activo = false
var en_refugio = false
var espera_hambre = 0.0
var espera_sed = 0.0
var espera_aviso = 0.0


func reiniciar():
	vida = 100.0
	hambre = 100.0
	sed = 100.0
	calor = 100.0


func _physics_process(delta):
	if not activo:
		return
	gastar_comida(delta)
	cambiar_calor(delta)
	cambiar_vida(delta)
	avisar(delta)
	if vida <= 0.0:
		activo = false
		murio.emit()


func gastar_comida(delta):
	espera_hambre -= delta
	espera_sed -= delta
	if espera_hambre <= 0.0:
		hambre = max(0.0, hambre - HAMBRE * delta)
	if espera_sed <= 0.0:
		sed = max(0.0, sed - SED * delta)


func cambiar_calor(delta):
	var cuanto = 2.0
	if en_refugio or hay_fuego_cerca():
		cuanto = 6.0
	elif hace_frio():
		cuanto = -FRIO
	calor = clamp(calor + cuanto * delta, 0.0, 100.0)


func hace_frio():
	var reloj = get_tree().get_first_node_in_group("reloj")
	var jugador = get_tree().get_first_node_in_group("jugador")
	return (reloj and reloj.es_de_noche()) or (jugador and jugador.en_agua())


func hay_fuego_cerca():
	var jugador = get_tree().get_first_node_in_group("jugador")
	for fuego in get_tree().get_nodes_in_group("fogata"):
		if jugador and fuego.global_position.distance_to(jugador.global_position) < LEJOS_FUEGO:
			return true
	return false


func cambiar_vida(delta):
	var dolor = 0.0
	if hambre <= 0.0:
		dolor += 0.8
	if sed <= 0.0:
		dolor += 1.2
	if calor <= 0.0:
		dolor += 0.8
	if dolor > 0.0:
		vida -= dolor * delta
	elif hambre > 40.0 and sed > 40.0 and calor > 30.0:
		vida += 0.6 * delta
	vida = clamp(vida, 0.0, 100.0)


func avisar(delta):
	espera_aviso -= delta
	if espera_aviso > 0.0:
		return
	var texto = ""
	if sed < 20.0:
		texto = "Tienes mucha sed. Bebe agua o come cocos."
	elif hambre < 20.0:
		texto = "Tienes hambre. Busca cocos o bayas."
	elif calor < 25.0:
		texto = "Tienes frío. Haz una fogata o ve a tu refugio."
	if texto:
		espera_aviso = 30.0
		Inventario.aviso.emit(texto)


func comer(cuanto):
	hambre = min(100.0, hambre + cuanto)
	espera_hambre = 20.0
	cambio.emit()
	comio.emit()


func beber(cuanto):
	sed = min(100.0, sed + cuanto)
	espera_sed = 20.0
	cambio.emit()
	comio.emit()


func danar(cuanto):
	vida = max(0.0, vida - cuanto)
	cambio.emit()


func curar(cuanto):
	vida = min(100.0, vida + cuanto)
	cambio.emit()


func guardar():
	return {"vida": vida, "hambre": hambre, "sed": sed, "calor": calor}


func cargar(datos):
	for cual in datos:
		set(cual, datos[cual])
	cambio.emit()
