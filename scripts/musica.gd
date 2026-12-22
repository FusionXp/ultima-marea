extends Node
# Cambia de cancion segun el momento, mezclando una con otra. De dia y de noche descansa entre vueltas.

const CANCIONES = {
	"menu": preload("res://sonidos/musica/menu.ogg"),
	"dia": preload("res://sonidos/musica/dia.ogg"),
	"noche": preload("res://sonidos/musica/noche.ogg"),
	"marea": preload("res://sonidos/musica/marea.ogg"),
	"final": preload("res://sonidos/musica/final.ogg"),
}
const VUELTAS = 4
const DESCANSO = 50.0
const VOLUMEN = 0.4

var suena = ""
var descanso = 0.0
var vueltas = 0

@onready var actual = $A
@onready var otra = $B
@onready var isla = get_parent()
@onready var marea = $"../Marea"
@onready var reloj = $"../Reloj"


func _ready():
	actual.finished.connect(al_terminar.bind(actual))
	otra.finished.connect(al_terminar.bind(otra))


func que_toca():
	if isla.estado == "intro":
		return "menu" if isla.cine.con_musica else ""
	if isla.estado != "jugando":
		return isla.estado
	if marea.hay_peligro():
		return "marea"
	return "noche" if reloj.es_de_noche() else "dia"


func _process(delta):
	if que_toca() != suena:
		cambiar_a(que_toca())
	subir(actual, VOLUMEN if suena else 0.0, delta)
	subir(otra, 0.0, delta)
	if descanso > 0.0:
		descanso -= delta
		if descanso <= 0.0:
			actual.play()


func subir(voz, meta, delta):
	voz.volume_linear = move_toward(voz.volume_linear, meta, delta * 0.2)
	if voz.volume_linear <= 0.0 and voz == otra:
		voz.stop()


func cambiar_a(cual):
	suena = cual
	vueltas = 0
	descanso = 0.0
	var vieja = actual
	actual = otra
	otra = vieja
	actual.volume_linear = 0.0
	if cual:
		actual.stream = CANCIONES[cual]
		actual.play()


func al_terminar(voz):
	if voz != actual or suena == "":
		return
	vueltas += 1
	if suena in ["dia", "noche"] and vueltas % VUELTAS == 0:
		descanso = DESCANSO
	else:
		actual.play()
