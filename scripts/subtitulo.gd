extends PanelContainer

const COLORES = {"Lía": "#9fe0ff", "Radio": "#a9c9b0"}
const COLOR_NICO = "#ffd27f"

@onready var texto = $Texto


func _ready():
	hide()
	Ajustes.cambio.connect(ajustar)
	ajustar()


func ajustar():
	for cual in ["normal", "bold"]:
		texto.add_theme_font_size_override(cual + "_font_size", Ajustes.TAMANOS[Ajustes.subtitulos])


func decir(quien, frase):
	texto.text = "[center][color=%s]%s:[/color]  %s[/center]" % [COLORES.get(quien, COLOR_NICO), quien, frase]
	show()


func callar():
	hide()
