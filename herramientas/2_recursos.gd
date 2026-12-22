extends Node
# Arma los materiales y las escenas de arboles, objetos y brazos a partir de los .glb.

const ARBOLES = {
	"palmera_alta": ["palmera", "palma", "palma"],
	"palmera_curva": ["palmera", "palma", "palma"],
	"palmera_media": ["palmera", "palma", "palma"],
	"palmera_baja": ["palmera", "palma", "palma"],
	"arbol_grande": ["árbol", "arbol_grande", "arbol_grande"],
	"arbol_chico": ["árbol", "arbol_chico", "arbol_chico"],
	"arbol_ancho": ["árbol", "arbol_ancho", "arbol_ancho"],
	"arbol_torcido": ["árbol", "arbol_torcido", "arbol_torcido"],
	"pachira": ["árbol", "pachira", "pachira"],
}
# Texturas de los arboles que llegaron con la isla: tronco, hojas y ramas
const FOTOS_NUEVAS = {
	"arbol_ancho": ["island_tree_02", "island_tree_02_leaves", "island_tree_02_branches"],
	"arbol_torcido": ["island_tree_03", "island_tree_03_leaves", "island_tree_03_branches"],
	"pachira": ["pachira_aquatica_01_bark", "pachira_aquatica_01_leaves", ""],
}
const GRANDES = ["arbol_grande", "arbol_ancho"]
const COPA_CERCA = 38.0
const ARBOL_CERCA = 70.0


# Cuando la mano llega a la cosa en cada gesto
const GESTOS = {"recoger": 0.34, "comer": 0.36, "beber": 1.1, "acariciar": 0.45}


func _ready():
	if "brazos" in OS.get_cmdline_user_args():
		crear_material_coco()
		crear_brazos()
		get_tree().quit()
		return
	crear_materiales()
	crear_materiales_nuevos()
	for nombre in ARBOLES:
		await crear_arbol(nombre, ARBOLES[nombre])
	if "arboles" in OS.get_cmdline_user_args():
		get_tree().quit()
		return
	crear_recogible("rama", "rama", 1, "Recoger rama", false, Vector3(0.7, 0.12, 0.2))
	crear_recogible("piedra", "piedra", 1, "Recoger piedra", false, Vector3(0.25, 0.16, 0.25))
	crear_recogible("arbusto", "fibra", 2, "Arrancar fibra", true, Vector3(0.9, 1.0, 0.9))
	crear_recogible("planta", "fibra", 2, "Arrancar fibra", true, Vector3(0.7, 0.6, 0.7))
	crear_astillas()
	crear_antorcha()
	crear_brazos()
	get_tree().quit()


func foto(nombre):
	return load("res://texturas/%s.jpg" % nombre)


func liso(nombre, color, normal = null, orm = null):
	var m = ORMMaterial3D.new() if orm else StandardMaterial3D.new()
	m.albedo_texture = color
	m.roughness = 0.85
	if normal:
		m.normal_enabled = true
		m.normal_texture = normal
	if orm:
		m.orm_texture = orm
	m.resource_name = nombre
	guardar(m, "res://materiales/%s.tres" % nombre)
	return m


func hojas(nombre, color, normal, tinte, viento):
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/hojas.gdshader")
	m.set_shader_parameter("dibujo", color)
	m.set_shader_parameter("relieve", normal)
	m.set_shader_parameter("tinte", tinte)
	m.set_shader_parameter("viento", viento)
	guardar(m, "res://materiales/%s.tres" % nombre)


func guardar(recurso, ruta):
	var error = ResourceSaver.save(recurso, ruta)
	if error:
		print("ERROR al guardar ", ruta, " ", error)
	recurso.take_over_path(ruta)


func crear_materiales():
	liso("palma_tronco", foto("palma_color"), foto("palma_normal"))
	hojas("palma_hojas", load("res://texturas/hoja_palma_color.png"), null, Color(0.8, 0.86, 0.72), 0.035)
	var coco = StandardMaterial3D.new()
	coco.albedo_color = Color(0.33, 0.24, 0.12)
	guardar(coco, "res://materiales/palma_coco.tres")
	for n in ["arbol_grande", "arbol_chico"]:
		liso(n + "_tronco", foto(n + "_color"), foto(n + "_normal"), foto(n + "_orm"))
		liso(n + "_ramas", foto(n + "_ramas_color"))
		hojas(n + "_hojas", load("res://texturas/%s_hojas_color.png" % n), foto(n + "_hojas_normal"), Color(0.78, 1.0, 0.62), 0.02)
	for n in ["rama", "piedra", "hacha"]:
		liso(n, foto(n + "_color"), foto(n + "_normal"), foto(n + "_orm"))
	for n in ["arbusto", "planta", "hierba"]:
		var m = liso(n, load("res://texturas/%s_color.png" % n), foto(n + "_normal"))
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
		m.alpha_scissor_threshold = 0.4
		m.cull_mode = BaseMaterial3D.CULL_DISABLED
		m.backlight_enabled = true
		m.backlight = Color(0.25, 0.3, 0.12)
		guardar(m, "res://materiales/%s.tres" % n)
	var piel = liso("piel", foto("piel_color"))
	piel.roughness = 0.6
	guardar(piel, "res://materiales/piel.tres")
	var madera = liso("antorcha_palo", foto("rama_color"), foto("rama_normal"))
	var tela = StandardMaterial3D.new()
	tela.albedo_color = Color(0.13, 0.09, 0.06)
	guardar(tela, "res://materiales/antorcha_tela.tres")
	var fuego = StandardMaterial3D.new()
	fuego.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	fuego.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	fuego.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	fuego.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	fuego.vertex_color_use_as_albedo = true
	fuego.albedo_texture = mancha_suave()
	guardar(fuego, "res://materiales/fuego.tres")
	for n in ["piel", "hacha", "antorcha_palo", "antorcha_tela", "fuego"]:
		var m = load("res://materiales/%s.tres" % n)
		m.use_z_clip_scale = true
		guardar(m, "res://materiales/%s.tres" % n)
	var brillo = ShaderMaterial.new()
	brillo.shader = load("res://materiales/resaltado.gdshader")
	guardar(brillo, "res://materiales/resaltado.tres")


func crear_materiales_nuevos():
	for n in FOTOS_NUEVAS:
		var f = FOTOS_NUEVAS[n]
		liso(n + "_tronco", foto("isla/%s_color" % f[0]), foto("isla/%s_normal" % f[0]), foto("isla/%s_orm" % f[0]))
		hojas(n + "_hojas", load("res://texturas/isla/%s_color.png" % f[1]), foto("isla/%s_normal" % f[1]), Color(0.78, 1.0, 0.62), 0.02)
		if f[2]:
			liso(n + "_ramas", foto("isla/%s_color" % f[2]))


func mancha_suave():
	var g = Gradient.new()
	g.colors = [Color(1, 1, 1, 1), Color(1, 1, 1, 0)]
	var t = GradientTexture2D.new()
	t.gradient = g
	t.fill = GradientTexture2D.FILL_RADIAL
	t.fill_from = Vector2(0.5, 0.5)
	t.fill_to = Vector2(0.5, 0.0)
	t.width = 64
	t.height = 64
	return t


func piezas(ruta):
	var escena = load(ruta).instantiate()
	var salida = {}
	for malla in escena.find_children("*", "MeshInstance3D", true, false):
		salida[String(malla.name)] = malla.mesh
	escena.free()
	return salida


func material_de(nombre_original, familia):
	var n = nombre_original.to_lower()
	if "coco" in n:
		return load("res://materiales/palma_coco.tres")
	if "hojas" in n or "leaves" in n:
		return load("res://materiales/%s_hojas.tres" % familia)
	if "branch" in n:
		return load("res://materiales/%s_ramas.tres" % familia)
	return load("res://materiales/%s_tronco.tres" % familia)


func vestir(malla, familia):
	for i in malla.get_surface_count():
		var viejo = malla.surface_get_material(i)
		malla.surface_set_material(i, material_de(viejo.resource_name if viejo else "", familia))


func colgar(padre, hijo, nombre, duenio):
	hijo.name = nombre
	padre.add_child(hijo)
	hijo.owner = duenio
	return hijo


func empacar(raiz, ruta):
	var e = PackedScene.new()
	e.pack(raiz)
	guardar(e, ruta)
	raiz.free()


func crear_arbol(nombre, datos):
	var p = piezas("res://modelos/arboles/%s.glb" % nombre)
	var raiz = Arbol.new()
	raiz.name = nombre.to_pascal_case()
	raiz.nombre = datos[0]
	raiz.collision_layer = 2
	raiz.collision_mask = 0
	if nombre in GRANDES:
		raiz.golpes_para_caer = 5
		raiz.madera = 4
	var modelo = colgar(raiz, Node3D.new(), "Modelo", raiz)
	for parte in ["Tronco", "Copa", "CopaLejos"]:
		if not parte in p:
			continue
		if parte == "Tronco" and datos[1] == "palma":
			p[parte] = quitar_costura(p[parte])
		vestir(p[parte], datos[1])
		guardar(p[parte], "res://modelos/arboles/%s_%s.res" % [nombre, parte.to_lower()])
		var m = colgar(modelo, MeshInstance3D.new(), parte, raiz)
		m.mesh = p[parte]
		m.visibility_range_end = ARBOL_CERCA
		if parte == "Copa" and "CopaLejos" in p:
			m.visibility_range_end = COPA_CERCA
		if parte == "CopaLejos":
			m.visibility_range_begin = COPA_CERCA
	var silueta = colgar(modelo, MeshInstance3D.new(), "Silueta", raiz)
	silueta.mesh = await retratar(nombre, p)
	silueta.visibility_range_begin = ARBOL_CERCA
	silueta.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var choque = colgar(raiz, CollisionShape3D.new(), "Choque", raiz)
	# La colision es la misma malla del tronco, asi nunca se separa de lo que se ve.
	var forma = p["Tronco"].create_trimesh_shape()
	guardar(forma, "res://modelos/arboles/%s_choque.res" % nombre)
	choque.shape = forma
	empacar(raiz, "res://escenas/arboles/%s.tscn" % nombre)
	print("arbol ", nombre, " alto ", p["Copa"].get_aabb().end.y)


# Le toma una foto de lado al arbol. De lejos se dibuja esa foto y no el modelo.
func retratar(nombre, partes):
	var caja = partes["Tronco"].get_aabb().merge(partes["Copa"].get_aabb())
	var ancho = max(-caja.position.x, caja.end.x) * 2.0
	var alto = caja.end.y
	var cuarto = SubViewport.new()
	cuarto.own_world_3d = true
	cuarto.transparent_bg = true
	cuarto.debug_draw = Viewport.DEBUG_DRAW_UNSHADED
	cuarto.msaa_3d = Viewport.MSAA_4X
	cuarto.size = Vector2i(512, 512)
	cuarto.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	add_child(cuarto)
	for parte in ["Tronco", "Copa"]:
		var m = MeshInstance3D.new()
		m.mesh = partes[parte]
		cuarto.add_child(m)
	var lado = max(ancho, alto)
	var camara = Camera3D.new()
	camara.projection = Camera3D.PROJECTION_ORTHOGONAL
	camara.size = lado
	camara.position = Vector3(0, lado * 0.5, 40)
	cuarto.add_child(camara)
	for i in 4:
		await RenderingServer.frame_post_draw
	var imagen = cuarto.get_texture().get_image()
	cuarto.queue_free()
	imagen.fix_alpha_edges()
	imagen.generate_mipmaps()
	imagen.compress(Image.COMPRESS_S3TC, Image.COMPRESS_SOURCE_SRGB)
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/silueta.gdshader")
	m.set_shader_parameter("dibujo", ImageTexture.create_from_image(imagen))
	var q = QuadMesh.new()
	q.size = Vector2(lado, lado)
	q.center_offset = Vector3(0, lado * 0.5, 0)
	q.material = m
	guardar(q, "res://modelos/arboles/%s_silueta.res" % nombre)
	return q


func crear_recogible(nombre, tipo, cantidad, texto, se_queda, zona):
	var malla = piezas("res://modelos/objetos/%s.glb" % nombre)[nombre]
	malla.surface_set_material(0, load("res://materiales/%s.tres" % nombre))
	guardar(malla, "res://modelos/objetos/%s.res" % nombre)
	var raiz = Recogible.new()
	raiz.name = nombre.to_pascal_case()
	raiz.tipo = tipo
	raiz.cantidad = cantidad
	raiz.texto = texto
	raiz.se_queda = se_queda
	raiz.collision_layer = 4
	raiz.collision_mask = 0
	raiz.monitoring = false
	colgar(raiz, MeshInstance3D.new(), "Malla", raiz).mesh = malla
	var c = colgar(raiz, CollisionShape3D.new(), "Choque", raiz)
	c.shape = BoxShape3D.new()
	c.shape.size = zona
	c.position.y = zona.y * 0.5
	empacar(raiz, "res://escenas/objetos/%s.tscn" % nombre)
	print("objeto ", nombre, " ", malla.get_aabb().size)


func crear_astillas():
	var p = GPUParticles3D.new()
	p.name = "Astillas"
	p.amount = 18
	p.lifetime = 0.9
	p.one_shot = true
	p.explosiveness = 0.95
	p.emitting = false
	var m = ParticleProcessMaterial.new()
	m.spread = 40.0
	m.initial_velocity_min = 1.2
	m.initial_velocity_max = 3.2
	m.angular_velocity_min = -500.0
	m.angular_velocity_max = 500.0
	m.particle_flag_rotate_y = true
	m.gravity = Vector3(0, -9.8, 0)
	m.scale_min = 0.4
	m.scale_max = 1.3
	p.process_material = m
	var caja = BoxMesh.new()
	caja.size = Vector3(0.035, 0.008, 0.014)
	var color = StandardMaterial3D.new()
	color.albedo_color = Color(0.74, 0.56, 0.35)
	caja.material = color
	p.draw_pass_1 = caja
	empacar(p, "res://escenas/astillas.tscn")


func crear_antorcha():
	var raiz = Node3D.new()
	raiz.name = "Antorcha"
	raiz.add_to_group("antorcha", true)
	var palo = colgar(raiz, MeshInstance3D.new(), "Palo", raiz)
	palo.mesh = cilindro(0.013, 0.016, 0.52, "antorcha_palo")
	palo.position.y = 0.14
	var tela = colgar(raiz, MeshInstance3D.new(), "Tela", raiz)
	tela.mesh = cilindro(0.030, 0.022, 0.11, "antorcha_tela")
	tela.position.y = 0.38
	for m in [palo, tela]:
		m.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var llama = colgar(raiz, GPUParticles3D.new(), "Llama", raiz)
	llama.position.y = 0.41
	llama.amount = 26
	llama.lifetime = 0.45
	llama.local_coords = true
	llama.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var p = ParticleProcessMaterial.new()
	p.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
	p.emission_sphere_radius = 0.018
	p.direction = Vector3.UP
	p.spread = 8.0
	p.initial_velocity_min = 0.15
	p.initial_velocity_max = 0.35
	p.gravity = Vector3(0, 0.3, 0)
	var g = Gradient.new()
	g.colors = [Color(1, 0.75, 0.3, 0.7), Color(1, 0.35, 0.08, 0.45), Color(0.5, 0.08, 0.02, 0)]
	g.offsets = [0.0, 0.45, 1.0]
	var rampa = GradientTexture1D.new()
	rampa.gradient = g
	p.color_ramp = rampa
	llama.process_material = p
	var q = QuadMesh.new()
	q.size = Vector2(0.075, 0.09)
	q.material = load("res://materiales/fuego.tres")
	llama.draw_pass_1 = q
	var luz = colgar(raiz, OmniLight3D.new(), "Luz", raiz)
	luz.position = Vector3(0, 0.5, 0)
	luz.light_color = Color(1, 0.65, 0.3)
	luz.light_energy = 2.5
	luz.omni_range = 14.0
	luz.shadow_enabled = true
	empacar(raiz, "res://escenas/antorcha.tscn")


func cilindro(arriba, abajo, alto, material):
	var c = CylinderMesh.new()
	c.top_radius = arriba
	c.bottom_radius = abajo
	c.height = alto
	c.radial_segments = 14
	c.material = load("res://materiales/%s.tres" % material)
	return c


# ---------------- brazos ----------------
func crear_brazos():
	var original = load("res://modelos/brazos/brazos.glb").instantiate()
	var raiz = Node3D.new()
	raiz.name = "Brazos"
	raiz.set_script(load("res://scripts/brazos.gd"))
	var modelo = colgar(raiz, Node3D.new(), "Modelo", raiz)
	var esq_original = original.find_children("*", "Skeleton3D", true, false)[0]
	var esq_nodo = colgar(modelo, Node3D.new(), "Esqueleto", raiz)
	var esqueleto = colgar(esq_nodo, esq_original.duplicate(0), "Skeleton3D", raiz)
	for h in esqueleto.get_children():
		h.free()
	var malla_o = esq_original.find_children("*", "MeshInstance3D", true, false)[0]
	malla_o.mesh.surface_set_material(0, load("res://materiales/piel.tres"))
	guardar(malla_o.mesh, "res://modelos/brazos/brazos_malla.res")
	var malla = colgar(esqueleto, MeshInstance3D.new(), "Malla", raiz)
	malla.mesh = malla_o.mesh
	malla.skin = malla_o.skin
	malla.skeleton = NodePath("..")
	malla.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	malla.extra_cull_margin = 2.0

	var jugador_o = original.find_children("*", "AnimationPlayer", true, false)[0]
	# Cada brazo tiene su propia biblioteca, para que un arbol no pise los huesos del otro.
	var libreria = poner_animaciones(raiz, jugador_o, "der", "AnimacionesDerecha")
	poner_animaciones(raiz, jugador_o, "izq", "AnimacionesIzquierda")

	var mano_d = poner_mano(raiz, esqueleto, "ManoDerecha", "herramienta_r")
	var hacha_malla = piezas("res://modelos/objetos/hacha.glb")["hacha"]
	hacha_malla.surface_set_material(0, load("res://materiales/hacha.tres"))
	guardar(hacha_malla, "res://modelos/objetos/hacha.res")
	var hacha = colgar(mano_d, MeshInstance3D.new(), "Hacha", raiz)
	hacha.mesh = hacha_malla
	hacha.position.y = -0.085
	hacha.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var mano_i = poner_mano(raiz, esqueleto, "ManoIzquierda", "herramienta_l")
	colgar(mano_i, load("res://escenas/antorcha.tscn").instantiate(), "Antorcha", raiz)

	poner_coco(mano_d, -1.0, raiz)
	poner_coco(mano_i, 1.0, raiz)

	poner_arbol(raiz, "ArbolDerecho", "der", "hacha", "sacar", "guardar", ["golpe"] + GESTOS.keys())
	poner_arbol(raiz, "ArbolIzquierdo", "izq", "antorcha", "sacar_antorcha", "guardar_antorcha", GESTOS.keys())

	var lista: Array[BaseMaterial3D] = []
	for n in ["piel", "hacha", "antorcha_palo", "antorcha_tela", "fuego", "coco_mano", "coco_dentro"]:
		lista.append(load("res://materiales/%s.tres" % n))
	raiz.materiales = lista
	raiz.filo_en_contacto = medir_filo(esqueleto, libreria.get_animation("der_golpe"))
	raiz.puntos_hacha = repartir_puntos(hacha_malla, Vector3(0, -0.085, 0), 22)
	print("filo en el contacto ", raiz.filo_en_contacto)
	original.free()
	empacar(raiz, "res://escenas/brazos.tscn")


func crear_material_coco():
	for par in [["coco_mano", Color(0.42, 0.29, 0.18)], ["coco_dentro", Color(0.93, 0.91, 0.84)]]:
		var m = StandardMaterial3D.new()
		m.albedo_color = par[1]
		m.roughness = 0.9 if par[0] == "coco_mano" else 0.45
		if par[0] == "coco_mano":
			m.albedo_texture = foto("palma_color")
			m.normal_enabled = true
			m.normal_texture = foto("palma_normal")
		m.use_z_clip_scale = true
		guardar(m, "res://materiales/%s.tres" % par[0])


# Medio coco que solo se ve al comer. El lado dice hacia donde queda la palma.
func poner_coco(mano, lado, raiz):
	var malla = piezas("res://modelos/supervivencia/medio_coco.glb")["medio_coco"]
	for i in malla.get_surface_count():
		var n = "coco_dentro" if "dentro" in malla.surface_get_material(i).resource_name else "coco_mano"
		malla.surface_set_material(i, load("res://materiales/%s.tres" % n))
	guardar(malla, "res://modelos/supervivencia/medio_coco.res")
	var coco = colgar(mano, MeshInstance3D.new(), "MedioCoco", raiz)
	coco.mesh = malla
	coco.position = Vector3(-0.076 * lado, 0, 0.015)
	coco.rotation.z = PI / 2.0 * lado
	coco.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	coco.visible = false


func poner_animaciones(raiz, origen, lado, nombre):
	var libreria = limpiar_animaciones(origen, lado)
	guardar(libreria, "res://modelos/brazos/animaciones_%s.res" % lado)
	var reproductor = colgar(raiz, AnimationPlayer.new(), nombre, raiz)
	reproductor.root_node = NodePath("../Modelo")
	reproductor.add_animation_library("", libreria)
	return libreria


func limpiar_animaciones(origen, lado):
	var libreria = AnimationLibrary.new()
	for nombre in origen.get_animation_list():
		if not nombre.begins_with(lado):
			continue
		var a = origen.get_animation(nombre).duplicate(true)
		var fin = "_r" if nombre.begins_with("der") else "_l"
		for i in range(a.get_track_count() - 1, -1, -1):
			var hueso = String(a.track_get_path(i).get_concatenated_subnames())
			if not hueso.ends_with(fin):
				a.remove_track(i)
			else:
				a.track_set_path(i, NodePath("Esqueleto/Skeleton3D:" + hueso))
		if nombre.ends_with("quieto") or nombre.ends_with("caminar") or nombre.ends_with("correr"):
			a.loop_mode = Animation.LOOP_LINEAR
		if nombre.ends_with("golpe"):
			avisar(a, 0.36, "contacto")
			avisar(a, a.length - 0.2, "terminar")
		for gesto in GESTOS:
			if nombre.ends_with(gesto):
				avisar(a, GESTOS[gesto], "tomar")
				avisar(a, a.length - 0.15, "terminar")
		if nombre.ends_with("comer"):
			avisar(a, 2.1, "soltar")
		libreria.add_animation(nombre, a)
	return libreria


func avisar(animacion, tiempo, metodo):
	var pista = animacion.add_track(Animation.TYPE_METHOD)
	animacion.track_set_path(pista, NodePath(".."))
	animacion.track_insert_key(pista, tiempo, {"method": metodo, "args": []})


func poner_mano(raiz, esqueleto, nombre, hueso):
	var m = colgar(esqueleto, BoneAttachment3D.new(), nombre, raiz)
	m.bone_name = hueso
	return m


func poner_arbol(raiz, nombre, lado, cosa, sacar, guardar_, acciones):
	var maquina = AnimationNodeStateMachine.new()
	mezcla_de_paso(maquina, lado, "vacia", Vector2(0, 0))
	mezcla_de_paso(maquina, lado, cosa, Vector2(400, 0))
	clip(maquina, lado, sacar, Vector2(200, -120))
	clip(maquina, lado, guardar_, Vector2(200, 120))
	unir(maquina, "Start", "vacia", 0.0, true)
	unir(maquina, "vacia", sacar, 0.10, false)
	unir(maquina, sacar, cosa, 0.12, true, true)
	unir(maquina, cosa, guardar_, 0.10, false)
	unir(maquina, guardar_, "vacia", 0.12, true, true)
	for a in acciones:
		var base = cosa if a == "golpe" else "vacia"
		clip(maquina, lado, a, Vector2(600, 0) if a == "golpe" else Vector2(-200, 0))
		unir(maquina, base, a, 0.07, false)
		unir(maquina, a, base, 0.14, true, true)
	var arbol = colgar(raiz, AnimationTree.new(), nombre, raiz)
	arbol.tree_root = maquina
	arbol.anim_player = NodePath("../AnimacionesDerecha" if lado == "der" else "../AnimacionesIzquierda")
	arbol.active = true


func mezcla_de_paso(maquina, lado, nombre, lugar):
	var b = AnimationNodeBlendSpace1D.new()
	b.min_space = 0.0
	b.max_space = 7.0
	b.sync = true
	for par in [["quieto", 0.0], ["caminar", 4.3], ["correr", 7.0]]:
		var n = AnimationNodeAnimation.new()
		n.animation = "%s_%s_%s" % [lado, nombre, par[0]]
		b.add_blend_point(n, par[1], -1, par[0])
	maquina.add_node(nombre, b, lugar)


func clip(maquina, lado, nombre, lugar):
	var n = AnimationNodeAnimation.new()
	n.animation = "%s_%s" % [lado, nombre]
	maquina.add_node(nombre, n, lugar)


func unir(maquina, desde, hasta, mezcla, solo, al_final = false):
	var t = AnimationNodeStateMachineTransition.new()
	t.xfade_time = mezcla
	if solo:
		t.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_AUTO
	if al_final:
		t.switch_mode = AnimationNodeStateMachineTransition.SWITCH_MODE_AT_END
	maquina.add_transition(desde, hasta, t)


# Elige siempre el vertice mas lejano de los ya elegidos: asi cubren toda la pieza.
func repartir_puntos(malla, mover, cuantos):
	var vertices = malla.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var elegidos: Array[Vector3] = [vertices[0]]
	while elegidos.size() < cuantos:
		var mejor = vertices[0]
		var lejos = 0.0
		for v in vertices:
			var cerca = 99.0
			for e in elegidos:
				cerca = min(cerca, v.distance_squared_to(e))
			if cerca > lejos:
				lejos = cerca
				mejor = v
		elegidos.append(mejor)
	for i in cuantos:
		elegidos[i] += mover
	return elegidos


# El tronco de la palmera trae una costura: ahi las normales no coinciden y la luz se corta.
func quitar_costura(malla):
	var datos = malla.surface_get_arrays(0)
	var v = datos[Mesh.ARRAY_VERTEX]
	var normales = datos[Mesh.ARRAY_NORMAL]
	var nuevas = PackedVector3Array()
	for i in v.size():
		var suma = Vector3.ZERO
		for j in v.size():
			if v[i].distance_to(v[j]) < 0.02:
				suma += normales[j]
		nuevas.append(suma.normalized())
	datos[Mesh.ARRAY_NORMAL] = nuevas
	datos[Mesh.ARRAY_TANGENT] = null
	var cruda = ArrayMesh.new()
	cruda.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, datos)
	var s = SurfaceTool.new()
	s.create_from(cruda, 0)
	s.generate_tangents()
	s.set_material(malla.surface_get_material(0))
	return s.commit()


func medir_filo(esqueleto, animacion):
	for i in animacion.get_track_count():
		if animacion.track_get_type(i) == Animation.TYPE_ROTATION_3D:
			var hueso = esqueleto.find_bone(String(animacion.track_get_path(i).get_concatenated_subnames()))
			esqueleto.set_bone_pose_rotation(hueso, animacion.rotation_track_interpolate(i, 0.36))
	var filo = Vector3(0, 0.262, 0.068)
	var h = esqueleto.find_bone("herramienta_r")
	while h >= 0:
		filo = esqueleto.get_bone_pose(h) * filo
		h = esqueleto.get_bone_parent(h)
	esqueleto.reset_bone_poses()
	return filo
