extends VBoxContainer
# Barras de vida, hambre, sed y calor. Cada una aparece solo cuando hace falta.

const CUALES = {"Vida": "vida", "Hambre": "hambre", "Sed": "sed", "Calor": "calor"}
const BAJO = 60.0
const MUY_BAJO = 25.0

var siempre = false
var mostrar = 6.0


func _ready():
	Necesidades.cambio.connect(func(): mostrar = 5.0)


func _process(delta):
	mostrar -= delta
	for nombre in CUALES:
		var fila = get_node(nombre)
		var valor = Necesidades.get(CUALES[nombre])
		fila.get_node("Barra").value = valor
		var meta = 1.0 if siempre or mostrar > 0.0 or valor < BAJO else 0.0
		if valor < MUY_BAJO:
			meta = 0.7 + sin(Time.get_ticks_msec() * 0.006) * 0.3
		fila.modulate.a = move_toward(fila.modulate.a, meta, delta * 3.0)
