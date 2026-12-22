extends Node
# Arma coco, cofre, fogata, refugio y cangrejo. Correr antes que 6_zonas y 7_isla.

const MODELOS = "res://modelos/supervivencia/"
const SALIDA = "res://escenas/objetos/"

var raiz = null


func _ready():
	crear_materiales()
	crear_coco()
	crear_cofre()
	crear_fogata()
	crear_refugio()
	crear_cangrejo()
	mejorar_arbusto()
	get_tree().quit()


func guardar(recurso, ruta):
	var error = ResourceSaver.save(recurso, ruta)
	if error:
		print("ERROR al guardar ", ruta, " ", error)
	recurso.take_over_path(ruta)


func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


func empezar(nodo, nombre, guion = ""):
	raiz = nodo
	raiz.name = nombre
	if guion:
		raiz.set_script(load("res://scripts/%s.gd" % guion))


func terminar(nombre):
	var e = PackedScene.new()
	e.pack(raiz)
	guardar(e, SALIDA + nombre + ".tscn")
	print("lista ", nombre)
	raiz.free()


func material(nombre, foto, color = Color.WHITE, con_orm = false):
	var m = ORMMaterial3D.new() if con_orm else StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = 0.85
	if foto:
		m.albedo_texture = load("res://texturas/%s_color.jpg" % foto)
		m.normal_enabled = true
		m.normal_texture = load("res://texturas/%s_normal.jpg" % foto)
	if con_orm:
		m.orm_texture = load("res://texturas/%s_orm.jpg" % foto)
	guardar(m, "res://materiales/%s.tres" % nombre)


func con_shader(nombre):
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/%s.gdshader" % nombre)
	guardar(m, "res://materiales/%s.tres" % nombre)


func crear_materiales():
	material("coco", "palma", Color(0.42, 0.29, 0.18))
	material("cofre", "supervivencia/cofre", Color.WHITE, true)
	material("cangrejo_rojo", "supervivencia/cangrejo")
	material("cangrejo_ojo", "", Color(0.02, 0.02, 0.02))
	material("brasa", "", Color(0.08, 0.03, 0.02))
	material("troncos", "isla/island_tree_02", Color(0.92, 0.80, 0.66))
	var claro = load("res://materiales/cangrejo_rojo.tres").duplicate()
	claro.albedo_texture = load("res://texturas/supervivencia/cangrejo_claro.jpg")
	guardar(claro, "res://materiales/cangrejo_claro.tres")
	var brasa = load("res://materiales/brasa.tres")
	brasa.emission_enabled = true
	brasa.emission = Color(1.0, 0.25, 0.04)
	brasa.emission_energy_multiplier = 1.6
	guardar(brasa, "res://materiales/brasa.tres")
	load("res://materiales/cangrejo_ojo.tres").roughness = 0.1
	con_shader("paja")
	con_shader("manta")
	var fuego = load("res://materiales/fuego.tres").duplicate()
	fuego.use_z_clip_scale = false
	fuego.billboard_keep_scale = true
	fuego.blend_mode = BaseMaterial3D.BLEND_MODE_MIX
	fuego.albedo_color = Color(2.4, 2.4, 2.4)
	guardar(fuego, "res://materiales/fuego_fogata.tres")
	var humo = fuego.duplicate()
	humo.albedo_color = Color.WHITE
	humo.shading_mode = BaseMaterial3D.SHADING_MODE_PER_VERTEX
	guardar(humo, "res://materiales/humo.tres")


func mallas(archivo):
	var escena = load(MODELOS + archivo + ".glb").instantiate()
	var salida = {}
	for m in escena.find_children("*", "MeshInstance3D", true, false):
		salida[String(m.name)] = [m.mesh, m.position]
	escena.free()
	return salida


func vestir(malla, tabla):
	for i in malla.get_surface_count():
		var n = malla.surface_get_material(i).resource_name
		for clave in tabla:
			if n.begins_with(clave):
				malla.surface_set_material(i, load("res://materiales/%s.tres" % tabla[clave]))
	return malla


func poner_malla(padre, datos, nombre, archivo, tabla):
	var m = colgar(padre, MeshInstance3D.new(), nombre)
	guardar(vestir(datos[0], tabla), MODELOS + archivo + ".res")
	m.mesh = datos[0]
	m.position = datos[1]
	return m


func caja(padre, nombre, centro, tam, giro = 0.0):
	var c = colgar(padre, CollisionShape3D.new(), nombre)
	c.shape = BoxShape3D.new()
	c.shape.size = tam
	c.position = centro
	c.rotation.x = giro
	return c


func hacer_usable(area, texto, gesto):
	area.collision_layer = 4
	area.collision_mask = 0
	area.monitoring = false
	area.texto = texto
	area.gesto = gesto


func crear_coco():
	empezar(Area3D.new(), "Coco", "coco")
	hacer_usable(raiz, "Abrir y comer coco", "comer")
	var m = poner_malla(raiz, mallas("coco").coco, "Malla", "coco", {"coco": "coco"})
	m.position.y = 0.10
	m.rotation.z = 1.2
	m.visibility_range_end = 90.0
	caja(raiz, "Choque", Vector3(0, 0.12, 0), Vector3(0.28, 0.24, 0.28))
	terminar("coco")


func crear_cofre():
	empezar(Area3D.new(), "Cofre", "cofre")
	hacer_usable(raiz, "Abrir cofre", "recoger")
	var piezas = mallas("cofre")
	for n in ["Cuerpo", "Tapa"]:
		poner_malla(raiz, piezas[n], n, "cofre_" + n.to_lower(), {"treasure": "cofre"})
	caja(raiz, "Choque", Vector3(0, 0.35, 0), Vector3(1.0, 0.7, 0.6))
	var cuerpo = colgar(raiz, StaticBody3D.new(), "Cuerpo2")
	cuerpo.collision_mask = 0
	caja(cuerpo, "Forma", Vector3(0, 0.2, 0), Vector3(0.94, 0.40, 0.5))
	terminar("cofre")


func crear_fogata():
	empezar(Area3D.new(), "Fogata", "fogata")
	hacer_usable(raiz, "Calentarte junto al fuego", "")
	colgar(raiz, load("res://escenas/isla/piezas/circulo_piedras.tscn").instantiate(), "Piedras")
	var alto = raiz.get_node("Piedras/Malla").mesh.get_aabb().size.y
	raiz.get_node("Piedras").scale = Vector3.ONE * 0.30 / alto
	raiz.get_node("Piedras").position.y = -0.05
	var palo = CylinderMesh.new()
	palo.top_radius = 0.035
	palo.bottom_radius = 0.05
	palo.height = 0.62
	palo.radial_segments = 9
	palo.material = load("res://materiales/antorcha_palo.tres").duplicate()
	palo.material.use_z_clip_scale = false
	palo.material.albedo_color = Color(0.55, 0.48, 0.42)
	for i in 5:
		var p = colgar(raiz, MeshInstance3D.new(), "Palo")
		p.mesh = palo
		var a = TAU * i / 5.0
		p.basis = Basis(Vector3.UP, a) * Basis(Vector3.RIGHT, 0.85)
		p.position = Vector3(sin(a), 0, cos(a)) * -0.17 + Vector3.UP * 0.22
	var brasas = colgar(raiz, MeshInstance3D.new(), "Brasas")
	brasas.mesh = SphereMesh.new()
	brasas.mesh.radius = 0.26
	brasas.mesh.height = 0.14
	brasas.mesh.material = load("res://materiales/brasa.tres")
	brasas.position.y = 0.05
	caja(raiz, "Choque", Vector3(0, 0.4, 0), Vector3(1.0, 0.8, 1.0))
	chispas("Llama", 40, 0.6, Vector3(0, 0.14, 0), 0.15, Vector2(0.6, 1.5), Vector2(0.30, 0.55), "fuego_fogata", [Color(1, 0.62, 0.16, 0.0), Color(1, 0.42, 0.07, 0.55), Color(0.85, 0.16, 0.02, 0.4), Color(0.25, 0.03, 0.0, 0)], 0.3)
	chispas("Chispas", 10, 1.6, Vector3(0, 0.35, 0), 0.12, Vector2(0.8, 1.8), Vector2(0.03, 0.06), "fuego_fogata", [Color(1, 0.7, 0.3, 1), Color(1, 0.4, 0.1, 1), Color(1, 0.2, 0.0, 0)], 1.0)
	chispas("Humo", 14, 4.0, Vector3(0, 0.95, 0), 0.12, Vector2(0.5, 0.9), Vector2(0.5, 0.9), "humo", [Color(0.35, 0.34, 0.33, 0), Color(0.4, 0.39, 0.38, 0.10), Color(0.5, 0.5, 0.5, 0)], 2.4)
	var luz = colgar(raiz, OmniLight3D.new(), "Luz")
	luz.position.y = 0.75
	luz.light_color = Color(1, 0.58, 0.25)
	luz.light_energy = 2.6
	luz.omni_range = 11.0
	luz.shadow_enabled = true
	luz.distance_fade_enabled = true
	luz.distance_fade_begin = 60.0
	var voz = colgar(raiz, AudioStreamPlayer3D.new(), "Voz")
	voz.stream = load("res://sonidos/fuego.wav")
	voz.max_distance = 18.0
	voz.volume_db = -4.0
	voz.autoplay = true
	terminar("fogata")


func chispas(nombre, cuantas, vida, lugar, radio, rapidez, tam, mat, colores, crece):
	var c = colgar(raiz, GPUParticles3D.new(), nombre)
	c.amount = cuantas
	c.lifetime = vida
	c.position = lugar
	c.preprocess = vida
	c.visibility_aabb = AABB(Vector3(-1.5, -0.5, -1.5), Vector3(3, 6, 3))
	c.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var p = ParticleProcessMaterial.new()
	p.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
	p.emission_sphere_radius = radio
	p.direction = Vector3.UP
	p.spread = 10.0
	p.initial_velocity_min = rapidez.x
	p.initial_velocity_max = rapidez.y
	p.gravity = Vector3(0, 0.2, 0)
	p.scale_min = tam.x
	p.scale_max = tam.y
	p.turbulence_enabled = nombre != "Llama"
	p.turbulence_noise_strength = 0.4
	var g = Gradient.new()
	g.colors = colores
	g.offsets = range(colores.size()).map(func(i): return float(i) / (colores.size() - 1))
	p.color_ramp = GradientTexture1D.new()
	p.color_ramp.gradient = g
	var curva = Curve.new()
	curva.max_value = 3.0
	curva.add_point(Vector2(0, 1.0))
	curva.add_point(Vector2(1, crece))
	p.scale_curve = CurveTexture.new()
	p.scale_curve.curve = curva
	c.process_material = p
	c.draw_pass_1 = QuadMesh.new()
	c.draw_pass_1.size = Vector2.ONE
	c.draw_pass_1.material = load("res://materiales/%s.tres" % mat)


func crear_refugio():
	empezar(Node3D.new(), "Refugio", "refugio")
	var piezas = mallas("refugio")
	var trajes = {"Tablas": "isla/weathered_planks", "Troncos": "troncos", "Cuerda": "isla/Cuerda", "Paja": "paja", "Manta": "manta"}
	for n in trajes:
		poner_malla(raiz, piezas[n], n, "refugio_" + n.to_lower(), {n.to_lower(): trajes[n]})
	var alto = 5.5
	var cuerpo = colgar(raiz, StaticBody3D.new(), "Cuerpo")
	caja(cuerpo, "Piso", Vector3(0, alto - 0.14, 0), Vector3(4.4, 0.28, 4.4))
	var arriba = Vector3(0, alto, 2.15)
	var pie = Vector3(0, 0.03, 9.35)
	var baja = (pie - arriba).normalized()
	var fin = pie + baja * 3.2
	var angulo = atan2(-baja.y, baja.z)
	var normal = Vector3(0, cos(angulo), sin(angulo))
	caja(cuerpo, "Rampa", (arriba + fin) * 0.5 - normal * 0.055, Vector3(1.56, 0.2, arriba.distance_to(fin)), angulo)
	for x in [-1.95, 1.95]:
		for z in [-1.95, 1.95]:
			caja(cuerpo, "Poste", Vector3(x, (alto + 0.2) / 2.0, z), Vector3(0.3, alto + 4.6, 0.3))
		caja(cuerpo, "Baranda", Vector3(x, alto + 0.6, 0), Vector3(0.12, 1.2, 4.0))
		caja(cuerpo, "Baranda", Vector3(x * 0.72, alto + 0.6, 1.95), Vector3(1.1, 1.2, 0.12))
	caja(cuerpo, "Baranda", Vector3(0, alto + 0.6, -1.95), Vector3(4.0, 1.2, 0.12))
	var zona = colgar(raiz, Area3D.new(), "Arriba")
	zona.collision_layer = 0
	zona.collision_mask = 8
	caja(zona, "Forma", Vector3(0, alto + 1.2, 0), Vector3(4.2, 2.6, 4.2))
	var cama = colgar(raiz, Area3D.new(), "Cama")
	cama.set_script(load("res://scripts/cama.gd"))
	hacer_usable(cama, "Dormir hasta el amanecer", "")
	caja(cama, "Choque", Vector3(1.05, alto + 0.3, -0.5), Vector3(1.0, 0.5, 1.8))
	var farol = colgar(raiz, load("res://escenas/isla/piezas/farol.tscn").instantiate(), "Farol")
	var tam = farol.get_node("Malla").mesh.get_aabb().size.y
	farol.scale = Vector3.ONE * 0.34 / tam
	farol.position = Vector3(-1.6, alto + 0.02, -1.6)
	var luz = colgar(raiz, OmniLight3D.new(), "Luz")
	luz.position = Vector3(-1.45, alto + 0.55, -1.45)
	luz.light_color = Color(1, 0.72, 0.42)
	luz.light_energy = 1.5
	luz.omni_range = 8.0
	luz.shadow_enabled = true
	luz.distance_fade_enabled = true
	luz.distance_fade_begin = 60.0
	terminar("refugio")


func crear_cangrejo():
	empezar(Node3D.new(), "Cangrejo", "cangrejo")
	var piezas = mallas("cangrejo")
	for n in piezas:
		var m = poner_malla(raiz, piezas[n], n, "cangrejo_" + n.to_lower(), {"CangrejoRojo": "cangrejo_rojo", "CangrejoClaro": "cangrejo_claro", "CangrejoOjo": "cangrejo_ojo"})
		m.visibility_range_end = 40.0
		m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if n == "Cuerpo" else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	terminar("cangrejo")


# El arbusto ahora tambien da bayas, como en el juego original.
func mejorar_arbusto():
	raiz = load(SALIDA + "arbusto.tscn").instantiate()
	raiz.texto = "Arrancar fibra y bayas"
	raiz.alimento = 8.0
	terminar("arbusto")
