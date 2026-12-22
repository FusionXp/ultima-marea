extends Node
# Arma escenas/bigotes.tscn: malla con capas de pelo, ojos, huesos, animaciones, choque y voz.

const CARPETA = "res://modelos/gato/"
const CAPAS = 14
const CICLOS = ["quieto", "sentado", "lamer", "nervioso", "acariciado", "caminar", "trote", "correr"]
const OJO = Vector3(0.0223, 0.3049, -0.2651)
const MIRA_OJO = Vector3(0.36, 0.12, -0.92)
const NARIZ = Vector3(0, 0.2925, -0.2945)

var raiz = CharacterBody3D.new()


func _ready():
	raiz.name = "Bigotes"
	raiz.set_script(load("res://scripts/bigotes.gd"))
	raiz.collision_layer = 0
	raiz.collision_mask = 3
	raiz.floor_max_angle = deg_to_rad(50.0)
	raiz.floor_snap_length = 0.35
	poner_choque()
	var modelo = poner_modelo()
	poner_mirada(modelo)
	poner_arbol()
	poner_caricia()
	var voz = colgar(raiz, AudioStreamPlayer3D.new(), "Voz")
	voz.position = Vector3(0, 0.3, -0.25)
	voz.max_distance = 45.0
	voz.unit_size = 4.0
	var e = PackedScene.new()
	e.pack(raiz)
	print("gato guardado ", ResourceSaver.save(e, "res://escenas/bigotes.tscn"))
	raiz.free()
	get_tree().quit()


func colgar(padre, hijo, nombre):
	hijo.name = nombre
	padre.add_child(hijo, true)
	hijo.owner = raiz
	return hijo


func guardar(recurso, ruta):
	ResourceSaver.save(recurso, ruta)
	recurso.take_over_path(ruta)
	return recurso


func poner_choque():
	var c = colgar(raiz, CollisionShape3D.new(), "Choque")
	c.shape = SphereShape3D.new()
	c.shape.radius = 0.14
	c.position.y = 0.14


func poner_modelo():
	var escena = load(CARPETA + "gato.glb").instantiate()
	escena.scene_file_path = ""
	escena.set_script(load("res://scripts/gato_cuerpo.gd"))
	colgar(raiz, escena, "Modelo")
	for hijo in escena.find_children("*", "", true, false):
		hijo.owner = raiz
	var huesos = escena.find_children("*", "Skeleton3D", true, false)[0]
	vestir_cuerpo(huesos)
	vestir_ojos(huesos)
	var hebras = huesos.get_node("Hebras")
	var blanco = StandardMaterial3D.new()
	blanco.albedo_color = Color(0.92, 0.90, 0.86)
	blanco.roughness = 0.5
	hebras.material_override = guardar(blanco, "res://materiales/gato_hebras.tres")
	hebras.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hebras.visibility_range_end = 12.0
	return escena


# ---------- pelo ----------

func vestir_cuerpo(huesos):
	var cuerpo = huesos.get_node("Gato")
	var piel = ShaderMaterial.new()
	piel.shader = load("res://materiales/gato_piel.gdshader")
	guardar(piel, "res://materiales/gato_piel.tres")
	var pelo = ShaderMaterial.new()
	pelo.shader = load("res://materiales/gato_pelo.gdshader")
	# Se dibuja antes que el agua, para que el agua lo tape al nadar.
	pelo.render_priority = -10
	guardar(pelo, "res://materiales/gato_pelo.tres")
	var malla = guardar(malla_con_pelo(cuerpo.mesh), CARPETA + "gato_malla.res")
	cuerpo.mesh = malla
	cuerpo.material_override = piel
	for i in range(1, CAPAS + 1):
		var capa = colgar(huesos, MeshInstance3D.new(), "Pelo%02d" % i)
		capa.mesh = malla
		capa.skin = cuerpo.skin
		capa.skeleton = NodePath("..")
		capa.material_override = pelo
		capa.set_instance_shader_parameter("capa", float(i) / CAPAS)
		capa.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		capa.visibility_range_end = 8.0 if i % 2 else 22.0
		capa.add_to_group("pelo", true)


func malla_con_pelo(original):
	var a = original.surface_get_arrays(0)
	var puntos = a[Mesh.ARRAY_VERTEX]
	var normales = a[Mesh.ARRAY_NORMAL]
	var tangentes = PackedFloat32Array()
	var reposo = PackedFloat32Array()
	var colores = PackedColorArray()
	for i in puntos.size():
		var p = puntos[i]
		var n = normales[i]
		var peine = hacia_donde(p)
		peine = (peine - n * peine.dot(n))
		peine = peine.normalized() if peine.length() > 0.05 else n.cross(Vector3.RIGHT).normalized()
		tangentes.append_array([peine.x, peine.y, peine.z, 1.0])
		var rosado = sin_pelo(p, n)
		reposo.append_array([p.x, p.y, p.z, largo_del_pelo(p) * (1.0 - rosado)])
		var ojo = Vector3(OJO.x * sign(p.x), OJO.y, OJO.z)
		colores.append(Color(rosado, smoothstep(0.0150, 0.0132, p.distance_to(ojo)), 0))
	var b = []
	b.resize(Mesh.ARRAY_MAX)
	for cual in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_INDEX, Mesh.ARRAY_BONES, Mesh.ARRAY_WEIGHTS]:
		b[cual] = a[cual]
	b[Mesh.ARRAY_TANGENT] = tangentes
	b[Mesh.ARRAY_CUSTOM0] = reposo
	b[Mesh.ARRAY_COLOR] = colores
	var m = ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, b, [], {}, Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
	return m


func es_oreja(p):
	return p.y > 0.332 and abs(p.x) > 0.012


# Hacia donde esta peinado el pelo. El gato mira a -Z.
func hacia_donde(p):
	if es_oreja(p):
		return Vector3(0, 1, 0)
	if p.z < -0.185 and p.y > 0.24:
		return (p - NARIZ).normalized() + Vector3(0, 0.15, 0.35)
	if p.y < 0.145 and p.z < 0.21:
		return Vector3(0, -1, 0.3)
	if p.z > 0.22:
		return Vector3(0, 0, 1)
	return Vector3(0, -0.45, 1.0)


func largo_del_pelo(p):
	var largo = 0.013
	largo = lerp(largo, 0.019, smoothstep(0.21, 0.27, p.z))
	largo = lerp(largo, 0.019, smoothstep(-0.10, -0.15, p.z) * smoothstep(0.27, 0.24, p.y))
	var pata = smoothstep(0.155, 0.11, p.y) * smoothstep(0.24, 0.21, p.z)
	largo = lerp(largo, lerp(0.0028, 0.009, clamp((p.y - 0.02) / 0.10, 0.0, 1.0)), pata)
	var cara = smoothstep(-0.18, -0.215, p.z) * smoothstep(0.245, 0.265, p.y)
	var de_cara = 0.0065
	de_cara = lerp(de_cara, 0.012, smoothstep(0.028, 0.040, abs(p.x)) * smoothstep(0.315, 0.300, p.y))
	de_cara = lerp(de_cara, 0.0022, smoothstep(-0.248, -0.268, p.z))
	largo = lerp(largo, de_cara, cara)
	if es_oreja(p):
		largo = 0.0026
	var ojo = Vector3(OJO.x * sign(p.x), OJO.y, OJO.z)
	return largo * smoothstep(0.0135, 0.021, p.distance_to(ojo))


# Nariz, dentro de las orejas y almohadillas.
func sin_pelo(p, n):
	var nariz = smoothstep(0.0082, 0.0062, p.distance_to(NARIZ))
	var dentro = 0.0
	if es_oreja(p) and p.y > 0.338:
		dentro = smoothstep(0.35, 0.75, -n.z) * 0.65
	var planta = smoothstep(0.75, 0.95, -n.y) * smoothstep(0.006, 0.003, p.y)
	return max(nariz, dentro, planta)


func vestir_ojos(huesos):
	var m = ShaderMaterial.new()
	m.shader = load("res://materiales/gato_ojo.gdshader")
	m.set_shader_parameter("cerrado", 0.0)
	m.set_shader_parameter("noche", 0.0)
	guardar(m, "res://materiales/gato_ojo.tres")
	for lado in [1.0, -1.0]:
		var ojo = huesos.get_node("Ojo_d" if lado > 0.0 else "Ojo_i")
		var frente = Vector3(MIRA_OJO.x * lado, MIRA_OJO.y, MIRA_OJO.z).normalized()
		var derecha = frente.cross(Vector3.UP).normalized()
		var arriba = derecha.cross(frente)
		var a = ojo.mesh.surface_get_arrays(0)
		var datos = PackedFloat32Array()
		var c = Vector3(OJO.x * lado, OJO.y, OJO.z)
		for p in a[Mesh.ARRAY_VERTEX]:
			var d = (p - c).normalized()
			datos.append_array([d.dot(derecha), d.dot(arriba), d.dot(frente), 0.0])
		a[Mesh.ARRAY_CUSTOM0] = datos
		a[Mesh.ARRAY_TEX_UV] = null
		a[Mesh.ARRAY_TANGENT] = null
		var malla = ArrayMesh.new()
		malla.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT)
		ojo.mesh = guardar(malla, CARPETA + "gato_%s.res" % ojo.name.to_lower())
		ojo.material_override = m


# ---------- huesos y animaciones ----------

func poner_mirada(modelo):
	var huesos = modelo.find_children("*", "Skeleton3D", true, false)[0]
	var mirada = colgar(huesos, LookAtModifier3D.new(), "Mirada")
	mirada.bone_name = "cabeza"
	mirada.forward_axis = SkeletonModifier3D.BONE_AXIS_PLUS_Y
	mirada.primary_rotation_axis = Vector3.AXIS_Z
	mirada.use_secondary_rotation = true
	mirada.use_angle_limitation = true
	mirada.symmetry_limitation = true
	mirada.primary_limit_angle = deg_to_rad(130.0)
	mirada.secondary_limit_angle = deg_to_rad(80.0)
	mirada.duration = 0.35
	mirada.influence = 0.0


func poner_arbol():
	var actor = raiz.get_node("Modelo").find_children("*", "AnimationPlayer", true, false)[0]
	actor.name = "Actor"
	var lista = AnimationLibrary.new()
	for n in actor.get_animation_list():
		var a = actor.get_animation(n).duplicate()
		a.loop_mode = Animation.LOOP_LINEAR if n in CICLOS else Animation.LOOP_NONE
		lista.add_animation(n, a)
	for n in actor.get_animation_library_list():
		actor.remove_animation_library(n)
	actor.add_animation_library("", guardar(lista, CARPETA + "animaciones.res"))
	var t = AnimationNodeBlendTree.new()
	var pasos = AnimationNodeBlendSpace1D.new()
	pasos.min_space = 1.0
	pasos.max_space = 3.0
	pasos.sync = true
	for par in [["caminar", 1.0], ["trote", 2.0], ["correr", 3.0]]:
		pasos.add_blend_point(animacion(par[0]), par[1], -1, par[0])
	t.add_node("pasos", pasos)
	t.add_node("ritmo", AnimationNodeTimeScale.new())
	t.add_node("quieto", animacion("quieto"))
	t.add_node("mueve", AnimationNodeBlend2.new())
	t.connect_node("ritmo", 0, "pasos")
	t.connect_node("mueve", 0, "quieto")
	t.connect_node("mueve", 1, "ritmo")
	var pose = AnimationNodeTransition.new()
	pose.xfade_time = 0.4
	for n in ["andar", "sentado", "lamer", "nervioso", "acariciado"]:
		pose.add_input(n)
	t.add_node("pose", pose)
	t.connect_node("pose", 0, "mueve")
	for i in 4:
		var n = ["sentado", "lamer", "nervioso", "acariciado"][i]
		t.add_node(n, animacion(n))
		t.connect_node("pose", i + 1, n)
	var salto = AnimationNodeOneShot.new()
	salto.fadein_time = 0.12
	salto.fadeout_time = 0.2
	t.add_node("salto", salto)
	t.add_node("atacar", animacion("atacar"))
	t.connect_node("salto", 0, "pose")
	t.connect_node("salto", 1, "atacar")
	t.connect_node("output", 0, "salto")
	var arbol = colgar(raiz, AnimationTree.new(), "Animacion")
	arbol.tree_root = guardar(t, CARPETA + "arbol.tres")
	arbol.anim_player = arbol.get_path_to(actor)
	arbol.active = true


func animacion(nombre):
	var n = AnimationNodeAnimation.new()
	n.animation = nombre
	return n


func poner_caricia():
	var zona = colgar(raiz, Area3D.new(), "Caricia")
	zona.set_script(load("res://scripts/caricia.gd"))
	zona.collision_layer = 4
	zona.collision_mask = 0
	zona.monitoring = false
	zona.texto = "Acariciar a Bigotes"
	zona.gesto = "acariciar"
	var c = colgar(zona, CollisionShape3D.new(), "Choque")
	c.shape = SphereShape3D.new()
	c.shape.radius = 0.30
	c.position.y = 0.24
