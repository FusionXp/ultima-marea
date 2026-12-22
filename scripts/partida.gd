extends Node
# Guarda y carga la partida en un solo archivo.

signal guardada

const VERSION = 1
# Nodos de la isla que saben guardar y cargar lo suyo.
const PARTES = ["Reloj", "Clima", "Marea", "Puestos", "Jugador", "Bigotes", "Historia"]

var ruta = "user://partida.dat"
# Las pruebas lo apagan para empezar jugando.
var con_menu = true
# Cosas de la isla que ya no estan: se recuerdan por su ruta en la escena.
var quitados = []


func isla():
	return get_tree().get_first_node_in_group("isla")


func hay():
	return not leer().is_empty()


func leer():
	if not FileAccess.file_exists(ruta):
		return {}
	# Los primeros 4 bytes son el sello: si no coincide, el archivo esta roto.
	var todo = FileAccess.get_file_as_bytes(ruta)
	if todo.size() < 8 or todo.decode_u32(0) != hash(todo.slice(4)):
		return {}
	var datos = bytes_to_var(todo.slice(4))
	if datos is Dictionary and datos.get("version") == VERSION:
		return datos
	return {}


# Las cosas que se crean jugando estan en Puestos y se guardan aparte.
func anotar(nodo):
	if isla() and nodo.get_parent().name != "Puestos":
		quitados.append(String(isla().get_path_to(nodo)))


func guardar():
	var datos = {"version": VERSION, "quitados": quitados, "gastados": gastados(), "cofres": cofres()}
	datos.necesidades = Necesidades.guardar()
	datos.inventario = Inventario.guardar()
	for parte in PARTES:
		datos[parte] = isla().get_node(parte).guardar()
	# Se escribe aparte y luego se cambia, por si el juego se cierra a la mitad.
	var archivo = FileAccess.open(ruta + ".nueva", FileAccess.WRITE)
	if archivo == null:
		Inventario.aviso.emit("No se pudo guardar la partida.")
		return false
	var bytes = var_to_bytes(datos)
	archivo.store_32(hash(bytes))
	archivo.store_buffer(bytes)
	archivo.close()
	DirAccess.rename_absolute(ruta + ".nueva", ruta)
	guardada.emit()
	return true


func gastados():
	var lista = []
	for mata in get_tree().get_nodes_in_group("arbustos"):
		if mata.agotado:
			lista.append(String(isla().get_path_to(mata)))
	return lista


func cofres():
	var lista = {}
	for cofre in get_tree().get_nodes_in_group("cofres"):
		if cofre.get_parent().name != "Puestos":
			lista[String(isla().get_path_to(cofre))] = cofre.cantidad
	return lista


func cargar():
	var datos = leer()
	if datos.is_empty():
		return false
	quitados = datos.quitados.duplicate()
	for cual in quitados:
		quitar(cual)
	for cual in datos.gastados:
		if isla().has_node(cual):
			isla().get_node(cual).gastar()
	for cual in datos.cofres:
		if isla().has_node(cual):
			isla().get_node(cual).cantidad = datos.cofres[cual]
	Necesidades.cargar(datos.necesidades)
	Inventario.cargar(datos.inventario)
	for parte in PARTES:
		if datos.has(parte):
			isla().get_node(parte).cargar(datos[parte])
	return true


func quitar(cual):
	if isla().has_node(cual):
		isla().get_node(cual).queue_free()


func empezar_de_nuevo():
	quitados = []
	Necesidades.reiniciar()
	Inventario.vaciar()
