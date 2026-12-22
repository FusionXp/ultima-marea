class_name Caminos
extends Node
# Mapa de por donde se puede caminar, en cuadros de 2 metros. Lo dibuja herramientas/10_caminos.gd.

const CUADRO = 2.0
const MITAD = 125
const AGUA = 1
const CERRADO = 2

var mapa = AStarGrid2D.new()


func _ready():
	add_to_group("caminos")
	mapa.region = Rect2i(-MITAD, -MITAD, MITAD * 2, MITAD * 2)
	mapa.cell_size = Vector2(CUADRO, CUADRO)
	mapa.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	mapa.update()
	if ResourceLoader.exists("res://modelos/isla/caminos.res"):
		leer(load("res://modelos/isla/caminos.res").get_data())


func leer(datos):
	for i in datos.size():
		var cuadro = Vector2i(i % (MITAD * 2) - MITAD, i / (MITAD * 2) - MITAD)
		if datos[i] == CERRADO:
			mapa.set_point_solid(cuadro)
		elif datos[i] == AGUA:
			mapa.set_point_weight_scale(cuadro, 6.0)


func cuadro_libre(p):
	var c = Vector2i(roundi(p.x / CUADRO), roundi(p.z / CUADRO)).clampi(-MITAD + 7, MITAD - 8)
	for r in 7:
		for i in range(-r, r + 1):
			for k in range(-r, r + 1):
				if not mapa.is_point_solid(c + Vector2i(i, k)):
					return c + Vector2i(i, k)
	return c


func ruta(desde, hasta):
	return mapa.get_point_path(cuadro_libre(desde), cuadro_libre(hasta), true)
