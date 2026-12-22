extends "res://scripts/ventana_controles.gd"
# Volumen, raton, imagen y subtitulos. Se aplican al momento y se guardan al cerrar.

const BARRAS = {"General": "general", "Musica": "musica", "Raton": "sensibilidad"}
const OPCIONES = {
	"Calidad": ["calidad", ["Baja", "Media", "Alta"]],
	"Subtitulos": ["subtitulos", ["Pequeños", "Medianos", "Grandes"]],
}

@onready var lista = $Papel/Margen/Columna/Lista


func _ready():
	super()
	for fila in BARRAS:
		lista.get_node(fila + "/Barra").value_changed.connect(mover.bind(fila))
	for fila in OPCIONES:
		lista.get_node(fila + "/Boton").pressed.connect(siguiente.bind(fila))
	lista.get_node("Pantalla/Boton").pressed.connect(cambiar_pantalla)


func abrir(desde):
	super(desde)
	mostrar()
	lista.get_node("General/Barra").grab_focus()


func cerrar():
	Ajustes.guardar()
	super()


func mover(valor, fila):
	Ajustes.poner(BARRAS[fila], valor)
	mostrar()


func siguiente(fila):
	var cual = OPCIONES[fila][0]
	Ajustes.poner(cual, (Ajustes.get(cual) + 1) % 3)
	mostrar()


func cambiar_pantalla():
	Ajustes.poner("pantalla_completa", not Ajustes.pantalla_completa)
	mostrar()


func mostrar():
	for fila in BARRAS:
		var valor = Ajustes.get(BARRAS[fila])
		lista.get_node(fila + "/Barra").set_value_no_signal(valor)
		lista.get_node(fila + "/Valor").text = "%d %%" % roundi(valor * 100.0)
	for fila in OPCIONES:
		lista.get_node(fila + "/Boton").text = OPCIONES[fila][1][Ajustes.get(OPCIONES[fila][0])]
	lista.get_node("Pantalla/Boton").text = "Completa" if Ajustes.pantalla_completa else "Ventana"
	var muestra = lista.get_node("Subtitulos/Muestra")
	muestra.add_theme_font_size_override("font_size", Ajustes.TAMANOS[Ajustes.subtitulos])
