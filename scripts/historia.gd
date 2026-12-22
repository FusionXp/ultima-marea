class_name Historia
extends Node
# Los 9 objetivos, en orden, y lo que pasa en la historia. Los textos estan en textos.gd.

signal objetivo(texto, pista)
signal cumplido

const FIN = 9
const CERCA_BARCO = 16.0
const CERCA_FARO = 14.0

var paso = 0
var comio = false
var vio_barco = false
var hablo_despues = false
var encontro_senal = false
var final_hecho = false
var leidos = []
var mojados = []
var mostrado = ""
var consejos = []
var espera_consejo = 0.0

@onready var isla = get_parent()
@onready var jugador = $"../Jugador"
@onready var marea = $"../Marea"
@onready var mar = $"../Agua/Mar"
@onready var dialogo = $"../Dialogo"
@onready var hud = $"../Hud"
@onready var barco = $"../Lugares/Barco"
@onready var faro = $"../Lugares/Faro"


func _ready():
	Necesidades.comio.connect(func(): comio = true)
	Inventario.fabricado.connect(al_fabricar)
	marea.cambio.connect(al_cambiar_marea)


func empezar():
	dialogo.decir(Textos.INICIO)
	consejos = Textos.CONSEJOS.duplicate()
	espera_consejo = consejos[0][0]


func _process(delta):
	if isla.estado != "jugando":
		return
	dar_consejos(delta)
	mirar_lugares()
	hablar_tras_la_marea()
	avanzar()
	mostrar_objetivo()


func dar_consejos(delta):
	if consejos.is_empty():
		return
	espera_consejo -= delta
	if espera_consejo <= 0.0:
		Inventario.aviso.emit(consejos.pop_front()[1])
		if not consejos.is_empty():
			espera_consejo = consejos[0][0]


func mirar_lugares():
	if not vio_barco and lejos_de(barco) < CERCA_BARCO:
		vio_barco = true
		dialogo.decir(Textos.BARCO)
	if paso == 8 and not final_hecho and lejos_de(faro) < CERCA_FARO:
		final_hecho = true
		isla.terminar()


func lejos_de(lugar):
	var d = lugar.global_position - jugador.global_position
	return Vector2(d.x, d.z).length()


# ---------- objetivos ----------

func esta_cumplido(cual):
	match cual:
		0: return comio
		1: return vio_barco
		2: return 0 in leidos
		3: return Inventario.tiene("hacha")
		4: return Inventario.cantidad("pieza_radio") >= 3 or Inventario.tiene("radio")
		5: return Inventario.tiene("radio")
		6: return Inventario.tiene("refugio")
		7: return marea.etapa == "pasada"
	return false


func avanzar():
	var antes = paso
	while paso < FIN and esta_cumplido(paso):
		paso += 1
	if paso != antes:
		cumplido.emit()
		Inventario.aviso.emit("Objetivo completado")
		if Partida.guardar():
			Inventario.aviso.emit("Partida guardada.")


# Solo la usa la tecla de prueba F8.
func saltar_objetivo():
	paso = min(paso + 1, 8)
	Inventario.aviso.emit("Prueba: objetivo saltado")


func texto_objetivo():
	if paso == 7 and marea.hay_peligro():
		return Textos.EN_LA_MAREA
	if paso == 4:
		return [Textos.OBJETIVOS[4][0] % Inventario.cantidad("pieza_radio"), Textos.OBJETIVOS[4][1]]
	return Textos.OBJETIVOS[paso] if paso < FIN else ["", ""]


func mostrar_objetivo():
	var ahora = texto_objetivo()
	if ahora[0] != mostrado:
		mostrado = ahora[0]
		objetivo.emit(ahora[0], ahora[1])


# ---------- radio y marea ----------

func al_fabricar(id):
	if id == "radio":
		hud.cerrar_todo()
		dialogo.decir(Textos.RADIO, true)


func al_cambiar_marea(etapa):
	if isla.estado != "jugando":
		return
	if etapa == "retirada":
		dialogo.decir(Textos.MAR_SE_VA)
	elif etapa == "sube":
		await isla.ver_la_marea()
		if Inventario.tiene("radio"):
			dialogo.interrumpir(Textos.YA_VIENE, true)
	elif etapa == "baja":
		mojar_diarios()


func hablar_tras_la_marea():
	if not hablo_despues and marea.etapa == "pasada" and Inventario.tiene("radio") and not dialogo.hablando():
		hablo_despues = true
		dialogo.decir(Textos.DESPUES, true)


func encontrar_senal():
	if not encontro_senal:
		encontro_senal = true
		dialogo.decir(Textos.SENAL)


# ---------- diarios ----------

func leer(numero):
	if not numero in leidos:
		leidos.append(numero)
	var mojado = numero in mojados
	var texto = borrar(Textos.DIARIOS[numero], numero) if mojado else Textos.DIARIOS[numero]
	hud.abrir_diario(Textos.TITULOS[numero] + ("  (mojado)" if mojado else ""), texto)


# La semilla hace que siempre se borren las mismas palabras.
func borrar(texto, semilla):
	var dado = RandomNumberGenerator.new()
	dado.seed = semilla * 77 + 5
	var salida = []
	for palabra in texto.split(" "):
		if dado.randf() < 0.55 and not "\n" in palabra:
			palabra = "[color=#9a8f7a]" + "~".repeat(max(2, palabra.length())) + "[/color]"
		salida.append(palabra)
	return " ".join(salida) + "\n\n[i]" + Textos.MOJADO + "[/i]"


func mojar_diarios():
	var cuantos = 0
	for diario in get_tree().get_nodes_in_group("diarios"):
		if not diario.numero in leidos and not diario.numero in mojados and diario.global_position.y < mar.nivel + 1.5:
			mojados.append(diario.numero)
			cuantos += 1
	if cuantos > 0:
		Inventario.aviso.emit("La marea alcanzó %d página(s) que no leíste. Lo que toca el agua, se olvida." % cuantos)


# ---------- guardar ----------

func guardar():
	return {"paso": paso, "comio": comio, "vio_barco": vio_barco, "hablo_despues": hablo_despues,
		"encontro_senal": encontro_senal, "leidos": leidos.duplicate(), "mojados": mojados.duplicate()}


func cargar(datos):
	for cual in datos:
		set(cual, datos[cual])
	mostrado = ""
