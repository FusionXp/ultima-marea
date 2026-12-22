extends Node

signal cambio
signal aviso(texto)
signal fabricado(id)
signal quiere_construir(id)

const NOMBRES = {
	"rama": "Ramas", "piedra": "Piedras", "fibra": "Fibra", "madera": "Madera", "pieza_radio": "Piezas de radio",
	"hacha": "Hacha", "antorcha": "Antorcha", "fogata": "Fogata", "refugio": "Refugio elevado", "radio": "Reparar la radio",
}
const RECETAS = {
	"hacha": {"rama": 3, "piedra": 2, "fibra": 2},
	"antorcha": {"rama": 1, "fibra": 2},
	"fogata": {"rama": 4, "piedra": 4},
	"refugio": {"madera": 8, "fibra": 6, "rama": 4},
	"radio": {"pieza_radio": 3, "fibra": 1},
}
# Estas no van a la mochila: se ponen en el suelo.
const SE_CONSTRUYEN = ["fogata", "refugio"]
const LOGROS = {
	"hacha": "Fabricaste un hacha. Clic izquierdo para talar.",
	"antorcha": "Fabricaste una antorcha. Pulsa F para encenderla.",
	"fogata": "Encendiste una fogata.",
	"refugio": "Construiste un refugio elevado. Sube por la rampa.",
	"radio": "La radio vuelve a funcionar.",
}

var cosas = {}
var herramientas = []


func cantidad(id):
	return cosas.get(id, 0)


func agregar(id, cuantos):
	cosas[id] = cantidad(id) + cuantos
	cambio.emit()
	aviso.emit("+%d %s   (%d)" % [cuantos, NOMBRES[id], cantidad(id)])


func tiene(id):
	return id in herramientas


func puede_fabricar(id):
	for ingrediente in RECETAS[id]:
		if cantidad(ingrediente) < RECETAS[id][ingrediente]:
			return false
	return true


func fabricar(id):
	if tiene(id):
		aviso.emit("Ya tienes eso.")
	elif not puede_fabricar(id):
		aviso.emit("Te faltan materiales.")
	elif id in SE_CONSTRUYEN:
		quiere_construir.emit(id)
	else:
		terminar(id)


# Gasta los materiales y avisa. La fogata se puede repetir; lo demas, no.
func terminar(id):
	for ingrediente in RECETAS[id]:
		cosas[ingrediente] -= RECETAS[id][ingrediente]
	if id != "fogata":
		herramientas.append(id)
	cambio.emit()
	fabricado.emit(id)
	aviso.emit(LOGROS[id])


func vaciar():
	cosas.clear()
	herramientas.clear()
	cambio.emit()


func guardar():
	return {"cosas": cosas.duplicate(), "herramientas": herramientas.duplicate()}


func cargar(datos):
	cosas = datos.cosas.duplicate()
	herramientas = datos.herramientas.duplicate()
	cambio.emit()
