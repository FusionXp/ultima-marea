extends Control

signal cerrado

const FILA = preload("res://escenas/receta.tscn")

@onready var lista = $Papel/Margen/Columna/Lista
@onready var mochila = $Papel/Margen/Columna/Mochila


func _ready():
	hide()
	Inventario.cambio.connect(actualizar)
	for id in Inventario.RECETAS:
		var fila = FILA.instantiate()
		fila.id = id
		lista.add_child(fila)


func abrir():
	show()
	actualizar()


func cerrar():
	hide()
	cerrado.emit()


func actualizar():
	var partes = []
	for id in Inventario.cosas:
		if Inventario.cantidad(id) > 0:
			partes.append("%s %d" % [Inventario.NOMBRES[id], Inventario.cantidad(id)])
	mochila.text = "Mochila vacía" if partes.is_empty() else "Mochila:  " + "   ".join(partes)
	for fila in lista.get_children():
		fila.actualizar()
