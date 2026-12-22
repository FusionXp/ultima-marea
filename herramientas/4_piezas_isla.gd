extends Node
# Arma los materiales y las escenas de las piezas de la isla: rocas, plantas, faro, cueva y barco.

const FOTOS = "res://texturas/isla/%s.%s"
const SALIDA = "res://escenas/isla/piezas/"
const PLANTAS = ["fern_02", "shrub_sorrel_01", "anthurium_botany_01", "shrub_03", "shrub_04"]
const OTRO_NOMBRE = {
	"military_crate_m_01": "old_military_crate", "buoy": "ocean_buoy", "CascoPintado": "casco_pintado",
	"wooden_lantern_01_glass": "Vidrio",
}
const YA_HECHOS = {"rock_07": "piedra", "dead_tree_trunk": "rama"}
# color, aspereza, metal
const LISOS = {
	"Laton": [Color(0.62, 0.45, 0.22), 0.4, 0.9], "Cojin": [Color(0.18, 0.22, 0.3), 0.9, 0.0],
	"Botella": [Color(0.06, 0.2, 0.08), 0.15, 0.0], "PinturaBlanca": [Color(0.7, 0.69, 0.64), 0.65, 0.0],
	"Extintor": [Color(0.5, 0.05, 0.04), 0.5, 0.0], "Impermeable": [Color(0.8, 0.56, 0.06), 0.5, 0.0],
	"Cuerda": [Color(0.5, 0.41, 0.28), 0.95, 0.0], "Radio": [Color(0.08, 0.09, 0.08), 0.55, 0.3],
	"Red": [Color(0.22, 0.25, 0.18), 0.95, 0.0], "Pantalla": [Color(0.03, 0.06, 0.04), 0.2, 0.0],
	"Boceto": [Color(0.75, 0.7, 0.58), 0.95, 0.0], "Carta": [Color(0.72, 0.66, 0.52), 0.95, 0.0],
	"VentanaOscura": [Color(0.03, 0.035, 0.04), 0.1, 0.0], "Lampara": [Color(0.35, 0.32, 0.25), 0.3, 0.4],
}
# Como choca cada pieza: "malla" exacta, "bulto" convexo o "nada"
const CHOQUES = {
	"roca_grande": "bulto", "roca_redonda": "bulto", "roca_plana": "bulto", "roca_musgo_1": "bulto",
	"roca_musgo_2": "bulto", "roca_musgo_3": "bulto", "roca_musgo_4": "bulto", "roca_musgo_5": "bulto",
	"pared_1": "malla", "pared_2": "malla", "raices": "malla", "tronco_caido": "malla", "tocon": "bulto",
	"circulo_piedras": "malla", "caja_madera": "bulto", "barril": "bulto", "caja_militar": "bulto", "boya": "bulto",
	"salvavidas": "nada", "radio": "nada", "farol": "nada", "bidon": "bulto", "caracola": "nada",
	"letrero": "malla", "cueva": "malla", "faro": "malla", "barco": "malla", "mastil": "malla",
	"faro_lampara": "nada", "faro_lente": "nada",
}
const MATAS = ["helecho_1", "helecho_2", "acedera", "anturio", "mata_1", "mata_2"]
# Hasta donde se ve cada cosa chica, en metros
const LEJOS = {"caracola": 35.0, "farol": 60.0, "bidon": 70.0, "radio": 60.0, "salvavidas": 90.0, "caja_madera": 120.0,
	"barril": 120.0, "caja_militar": 90.0, "circulo_piedras": 120.0, "tocon": 130.0, "raices": 130.0}


func _ready():
	DirAccess.make_dir_recursive_absolute(SALIDA)
	DirAccess.make_dir_recursive_absolute("res://materiales/isla")
	for nombre in CHOQUES:
		crear_pieza(nombre)
	for nombre in MATAS:
		guardar(malla_de(nombre), "res://modelos/isla/%s.res" % nombre)
	print("piezas listas ", CHOQUES.size(), "  matas ", MATAS.size())
	get_tree().quit()


func guardar(recurso, ruta):
	var error = ResourceSaver.save(recurso, ruta)
	if error:
		print("ERROR al guardar ", ruta, " ", error)
	recurso.take_over_path(ruta)


func foto(nombre, tipo = "jpg"):
	var ruta = FOTOS % [nombre, tipo]
	return load(ruta) if ResourceLoader.exists(ruta) else null


func material_de(original):
	if original in YA_HECHOS:
		return load("res://materiales/%s.tres" % YA_HECHOS[original])
	var nombre = OTRO_NOMBRE.get(original, original)
	var ruta = "res://materiales/isla/%s.tres" % nombre
	if ResourceLoader.exists(ruta):
		return load(ruta)
	var m = crear_material(nombre)
	m.resource_name = nombre
	guardar(m, ruta)
	return m


func crear_material(nombre):
	var orm = foto(nombre + "_orm")
	var m = ORMMaterial3D.new() if orm else StandardMaterial3D.new()
	m.roughness = 0.9
	if nombre in LISOS:
		m.albedo_color = LISOS[nombre][0]
		m.roughness = LISOS[nombre][1]
		m.metallic = LISOS[nombre][2]
	elif nombre in ["Lente", "Vidrio"]:
		m.albedo_color = Color(0.7, 0.85, 0.9, 0.18)
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		m.roughness = 0.05
		m.cull_mode = BaseMaterial3D.CULL_DISABLED
	elif nombre == "Letrero":
		m.albedo_texture = foto("letrero_alcyone", "png")
	elif nombre == "Nombre":
		m.albedo_texture = foto("nombre_gaviota", "png")
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
	elif nombre in PLANTAS:
		m = de_planta(nombre)
	else:
		m.albedo_texture = foto(nombre + "_color")
		m.normal_enabled = true
		m.normal_texture = foto(nombre + "_normal")
		if orm:
			m.orm_texture = orm
		if nombre == "cliff_side":
			m.albedo_color = Color(0.62, 0.72, 0.80)
		if m.albedo_texture == null:
			print("SIN TEXTURA ", nombre)
	return m


func de_planta(nombre):
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/hojas.gdshader")
	m.set_shader_parameter("dibujo", foto(nombre + "_color", "png"))
	m.set_shader_parameter("relieve", foto(nombre + "_normal"))
	m.set_shader_parameter("tinte", Color(1, 1, 1))
	m.set_shader_parameter("viento", 0.12)
	return m


func malla_de(nombre):
	var escena = load("res://modelos/isla/%s.glb" % nombre).instantiate()
	var malla = escena.find_children("*", "MeshInstance3D", true, false)[0].mesh
	escena.free()
	for i in malla.get_surface_count():
		var viejo = malla.surface_get_material(i)
		malla.surface_set_material(i, material_de(viejo.resource_name if viejo else "SinNombre"))
	return malla


func colgar(padre, hijo, nombre, duenio):
	hijo.name = nombre
	padre.add_child(hijo)
	hijo.owner = duenio
	return hijo


func crear_pieza(nombre):
	var malla = malla_de(nombre)
	guardar(malla, "res://modelos/isla/%s.res" % nombre)
	var como = CHOQUES[nombre]
	var raiz = Node3D.new() if como == "nada" else StaticBody3D.new()
	raiz.name = nombre.to_pascal_case()
	var m = colgar(raiz, MeshInstance3D.new(), "Malla", raiz)
	m.mesh = malla
	if nombre in LEJOS:
		m.visibility_range_end = LEJOS[nombre]
	if como != "nada":
		raiz.collision_layer = 1
		raiz.collision_mask = 0
		var forma = malla.create_convex_shape(true, true) if como == "bulto" else malla.create_trimesh_shape()
		if como == "malla":
			forma.backface_collision = true
		guardar(forma, "res://modelos/isla/%s_choque.res" % nombre)
		colgar(raiz, CollisionShape3D.new(), "Choque", raiz).shape = forma
	var e = PackedScene.new()
	e.pack(raiz)
	guardar(e, SALIDA + nombre + ".tscn")
	raiz.free()
