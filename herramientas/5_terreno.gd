extends Node
# Crea el suelo de la isla en trozos, su choque, el mar, el rio y el lago.

const LADO = 681
const MITAD = 340
const TROZO = 68
const CARPETA = "res://herramientas/isla/"
const MALLAS = "res://modelos/isla/terreno/"
const LAGO = Vector3(-79.75, 6.574, -21.75)

var alturas = PackedFloat32Array()
var raiz = null
var puestos = 0


func _ready():
	DirAccess.make_dir_recursive_absolute(MALLAS)
	alturas = leer("final_alturas")
	crear_suelo()
	crear_agua()
	get_tree().quit()


func leer(nombre):
	return FileAccess.get_file_as_bytes(CARPETA + nombre + ".f32").to_float32_array()


func guardar(recurso, ruta):
	var error = ResourceSaver.save(recurso, ruta)
	if error:
		print("ERROR al guardar ", ruta, " ", error)
	recurso.take_over_path(ruta)
	return recurso


func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


func empacar(ruta):
	var e = PackedScene.new()
	e.pack(raiz)
	guardar(e, ruta)
	raiz.free()


func dato(i, j):
	return alturas[clampi(j, 0, LADO - 1) * LADO + clampi(i, 0, LADO - 1)]


func crear_suelo():
	raiz = StaticBody3D.new()
	raiz.name = "Terreno"
	raiz.set_script(load("res://scripts/terreno.gd"))
	raiz.collision_layer = 1
	raiz.collision_mask = 0
	var forma = HeightMapShape3D.new()
	forma.map_width = LADO
	forma.map_depth = LADO
	forma.map_data = alturas
	guardar(forma, "res://modelos/isla/terreno_choque.res")
	raiz.forma = forma
	var agua = Image.create_from_data(LADO, LADO, false, Image.FORMAT_RF, leer("final_agua").to_byte_array())
	raiz.agua_dulce = guardar(agua, "res://modelos/isla/agua_dulce.res")
	colgar(raiz, CollisionShape3D.new(), "Choque").shape = forma
	var trozos = colgar(raiz, Node3D.new(), "Trozos")
	var material = material_suelo()
	for a in 10:
		for b in 10:
			if centro_de(a, b).length() < 330:
				var m = colgar(trozos, MeshInstance3D.new(), "Trozo_%d_%d" % [a, b])
				m.mesh = crear_trozo(a, b, material)
				m.position = Vector3(a * TROZO - MITAD, 0, b * TROZO - MITAD)
				puestos += 1
	empacar("res://escenas/isla/terreno.tscn")
	print("trozos de suelo ", puestos)


func centro_de(a, b):
	return Vector2((a + 0.5) * TROZO - MITAD, (b + 0.5) * TROZO - MITAD)


func crear_trozo(a, b, material):
	var datos = []
	datos.resize(Mesh.ARRAY_MAX)
	var puntos = PackedVector3Array()
	var normales = PackedVector3Array()
	var orden = PackedInt32Array()
	for j in TROZO + 1:
		for i in TROZO + 1:
			var x = a * TROZO + i
			var z = b * TROZO + j
			puntos.append(Vector3(i, dato(x, z), j))
			normales.append(Vector3(dato(x - 1, z) - dato(x + 1, z), 2, dato(x, z - 1) - dato(x, z + 1)).normalized())
	for j in TROZO:
		for i in TROZO:
			var q = j * (TROZO + 1) + i
			orden.append_array([q, q + 1, q + TROZO + 1, q + 1, q + TROZO + 2, q + TROZO + 1])
	datos[Mesh.ARRAY_VERTEX] = puntos
	datos[Mesh.ARRAY_NORMAL] = normales
	datos[Mesh.ARRAY_INDEX] = orden
	var im = ImporterMesh.new()
	im.add_surface(Mesh.PRIMITIVE_TRIANGLES, datos)
	im.generate_lods(60, 0, [])
	var malla = im.get_mesh()
	malla.surface_set_material(0, material)
	return guardar(malla, MALLAS + "t_%d_%d.res" % [a, b])


func material_suelo():
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/suelo_isla.gdshader")
	m.set_shader_parameter("mezcla", load("res://texturas/isla/mezcla_suelo.png"))
	for n in ["arena", "pasto"]:
		m.set_shader_parameter(n, load("res://texturas/%s_color.jpg" % n))
		m.set_shader_parameter(n + "_relieve", load("res://texturas/%s_normal.jpg" % n))
	for n in ["tierra", "roca"]:
		m.set_shader_parameter(n, load("res://texturas/isla/%s_color.jpg" % n))
		m.set_shader_parameter(n + "_relieve", load("res://texturas/isla/%s_normal.jpg" % n))
	return guardar(m, "res://materiales/isla/suelo.tres")


func textura_ruido():
	var f = FastNoiseLite.new()
	f.frequency = 0.012
	f.fractal_octaves = 5
	var t = NoiseTexture2D.new()
	t.noise = f
	t.seamless = true
	t.width = 512
	t.height = 512
	t.generate_mipmaps = true
	return guardar(t, "res://materiales/isla/ruido.tres")


func crear_agua():
	raiz = Node3D.new()
	raiz.name = "Agua"
	var ruido = textura_ruido()
	var mar = ShaderMaterial.new()
	mar.shader = load("res://materiales/mar.gdshader")
	mar.set_shader_parameter("ruido", ruido)
	mar.render_priority = -1
	guardar(mar, "res://materiales/isla/mar.tres")
	var nodo = colgar(raiz, MeshInstance3D.new(), "Mar")
	nodo.set_script(load("res://scripts/mar.gd"))
	nodo.mesh = malla_mar(mar)
	nodo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	poner_agua("Rio", malla_rio(), ruido, 0.16)
	poner_agua("Lago", malla_lago(), ruido, 0.012)
	empacar("res://escenas/isla/agua.tscn")


func poner_agua(nombre, malla, ruido, corriente):
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/agua_dulce.gdshader")
	m.set_shader_parameter("ruido", ruido)
	m.set_shader_parameter("corriente", corriente)
	malla.surface_set_material(0, guardar(m, "res://materiales/isla/agua_%s.tres" % nombre.to_lower()))
	var nodo = colgar(raiz, MeshInstance3D.new(), nombre)
	nodo.mesh = guardar(malla, "res://modelos/isla/agua_%s.res" % nombre.to_lower())
	nodo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


# Cuadricula fina cerca de la isla y un marco enorme hasta el horizonte.
func malla_mar(material):
	var plano = PlaneMesh.new()
	plano.size = Vector2(700, 700)
	plano.subdivide_width = 175
	plano.subdivide_depth = 175
	var s = SurfaceTool.new()
	s.append_from(plano, 0, Transform3D())
	for lado in 4:
		var marco = PlaneMesh.new()
		marco.size = Vector2(2350, 3050)
		var giro = Transform3D(Basis(Vector3.UP, lado * PI / 2), Vector3.ZERO)
		s.append_from(marco, 0, giro * Transform3D(Basis(), Vector3(1525, 0, -1175)))
	s.set_material(material)
	return guardar(s.commit(), "res://modelos/isla/agua_mar.res")


func malla_rio():
	var puntos = JSON.parse_string(FileAccess.get_file_as_string(CARPETA + "rio.json"))
	var s = SurfaceTool.new()
	s.begin(Mesh.PRIMITIVE_TRIANGLES)
	var largo = 0.0
	for n in puntos.size():
		var p = puntos[n]
		var centro = Vector3(p[0], p[1], p[2])
		if n > 0:
			largo += centro.distance_to(Vector3(puntos[n - 1][0], puntos[n - 1][1], puntos[n - 1][2]))
		var lado = Vector3(-p[4], 0, p[3]).normalized()
		for k in 5:
			var x = (k - 2) * 3.6
			s.set_normal(Vector3.UP)
			s.set_color(Color(1, 1, 1, clamp((puntos.size() - 1 - n) / 8.0, 0.0, 1.0)))
			s.set_uv(Vector2(x, largo) / 8.0)
			s.add_vertex(centro + lado * x)
	for n in puntos.size() - 1:
		for k in 4:
			var q = n * 5 + k
			for i in [q, q + 5, q + 1, q + 1, q + 5, q + 6]:
				s.add_index(i)
	return s.commit()


func malla_lago():
	var radios = JSON.parse_string(FileAccess.get_file_as_string(CARPETA + "lugares_unity.json"))["radios_lago"]
	var s = SurfaceTool.new()
	s.begin(Mesh.PRIMITIVE_TRIANGLES)
	s.set_normal(Vector3.UP)
	s.set_color(Color.WHITE)
	s.set_uv(Vector2.ZERO)
	s.add_vertex(LAGO)
	for i in 64:
		var a = TAU * i / 64.0
		var p = Vector3(cos(a), 0, -sin(a)) * (radios[i] + 0.9) * 1.45
		s.set_uv(Vector2(p.x, p.z) / 8.0)
		s.add_vertex(LAGO + p)
	for i in 64:
		for k in [0, 1 + (i + 1) % 64, 1 + i]:
			s.add_index(k)
	return s.commit()
