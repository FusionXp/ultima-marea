extends HBoxContainer

var id = "hacha"


func _ready():
	$Icono.texture = load("res://interfaz/icono_%s.png" % id)
	$Textos/Nombre.text = Inventario.NOMBRES[id]
	$Hacer.pressed.connect(hacer)


func hacer():
	Inventario.fabricar(id)


func actualizar():
	var partes = []
	for cosa in Inventario.RECETAS[id]:
		partes.append("%s %d/%d" % [Inventario.NOMBRES[cosa], Inventario.cantidad(cosa), Inventario.RECETAS[id][cosa]])
	$Textos/Faltan.text = "    ".join(partes)
	$Hacer.disabled = Inventario.tiene(id) or not Inventario.puede_fabricar(id)
	$Hacer.text = "Ya lo tienes" if Inventario.tiene(id) else "Fabricar"
