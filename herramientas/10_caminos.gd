extends Node
# Recorre la isla y guarda por donde puede caminar Bigotes.

const MITAD = Caminos.MITAD
var isla = null
var terreno = null


func _ready():
	Partida.con_menu = false
	Partida.ruta = "user://prueba.dat"
	isla = load("res://escenas/isla.tscn").instantiate()
	add_child(isla)
	terreno = isla.get_node("Terreno")
	isla.get_node("Bigotes").set_physics_process(false)
	await get_tree().create_timer(0.6).timeout
	var datos = PackedByteArray()
	for k in range(-MITAD, MITAD):
		for i in range(-MITAD, MITAD):
			datos.append(que_hay(i * Caminos.CUADRO, k * Caminos.CUADRO))
	var foto = Image.create_from_data(MITAD * 2, MITAD * 2, false, Image.FORMAT_L8, datos)
	print("caminos guardados ", ResourceSaver.save(foto, "res://modelos/isla/caminos.res"), "  cerrados ", datos.count(Caminos.CERRADO))
	get_tree().quit()


func que_hay(x, z):
	var h = terreno.altura(x, z)
	var hondo = terreno.nivel_agua(x, z) - h
	if hondo > 1.0 or terreno.pendiente(x, z) > 42.0 or hay_algo(Vector3(x, h + 0.95, z)):
		return Caminos.CERRADO
	return Caminos.AGUA if hondo > 0.05 else 0


func hay_algo(punto):
	var q = PhysicsShapeQueryParameters3D.new()
	q.shape = SphereShape3D.new()
	q.shape.radius = 0.75
	q.transform.origin = punto
	q.collision_mask = 3
	q.exclude = [terreno.get_rid()]
	return not isla.get_world_3d().direct_space_state.intersect_shape(q, 1).is_empty()
