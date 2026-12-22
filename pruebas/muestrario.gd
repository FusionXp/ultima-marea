extends Node3D
# Pone en fila todas las piezas de la isla y les toma fotos, para revisarlas de un vistazo.

const CARPETA = "res://pruebas/capturas/"
const ARBOLES = ["palmera_alta", "palmera_curva", "palmera_media", "palmera_baja", "arbol_grande", "arbol_chico",
	"arbol_ancho", "arbol_torcido", "pachira"]
const PIEZAS = ["roca_grande", "roca_redonda", "roca_plana", "roca_musgo_1", "roca_musgo_2", "roca_musgo_3", "roca_musgo_4",
	"roca_musgo_5", "pared_1", "pared_2", "raices", "tocon", "circulo_piedras", "caja_madera", "barril", "radio",
	"caja_militar", "farol", "bidon", "boya", "salvavidas", "caracola", "letrero"]
const MATAS = ["helecho_1", "helecho_2", "acedera", "anturio", "mata_1", "mata_2"]

@onready var camara = $Camara


func _ready():
	var x = 0.0
	for n in ARBOLES:
		poner(load("res://escenas/arboles/%s.tscn" % n).instantiate(), Vector3(x, 0, -100))
		x += 9.0
	await foto("muestra_arboles", Vector3(36, 5, -62), 80)
	await foto("muestra_arboles_medio", Vector3(36, 5, -40), 45)
	await foto("muestra_arboles_lejos", Vector3(36, 5, 10), 25)
	x = 0.0
	for n in PIEZAS:
		var o = load("res://escenas/isla/piezas/%s.tscn" % n).instantiate()
		poner(o, Vector3(fmod(x, 24.0), 0, floor(x / 24.0) * 3.5))
		x += 3.0
	for n in MATAS:
		var m = MeshInstance3D.new()
		m.mesh = load("res://modelos/isla/%s.res" % n)
		poner(m, Vector3(fmod(x, 24.0), 0, floor(x / 24.0) * 3.5))
		x += 3.0
	await foto("muestra_piezas", Vector3(10.5, 7, 19), 65, -0.4)
	poner(load("res://escenas/isla/piezas/faro.tscn").instantiate(), Vector3(300, 0, 0))
	poner(load("res://escenas/isla/piezas/barco.tscn").instantiate(), Vector3(318, 1.4, 0))
	poner(load("res://escenas/isla/piezas/cueva.tscn").instantiate(), Vector3(350, 2, 0))
	await foto("muestra_grandes", Vector3(325, 9, 46), 65)
	get_tree().quit()


func poner(cosa, lugar):
	add_child(cosa)
	cosa.position = lugar


func foto(nombre, lugar, angulo, inclinada = 0.0):
	camara.position = lugar
	camara.fov = angulo
	camara.rotation = Vector3(inclinada, 0, 0)
	for i in 8:
		await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_jpg(CARPETA + nombre + ".jpg", 0.9)
