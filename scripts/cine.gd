class_name Cine
extends Node3D
# Camara del menu, de la entrada y del final. Si existe el video, se ve el video; si no, el juego sigue igual.

const SOSTENER = 0.7

var videos = "res://videos/%s.ogv"
var saltar = false
var se_puede_saltar = false
var sostenido = 0.0
var con_musica = false
var reloj_menu = 0.0
var dicho = ""
var playa = null
var afuera = Vector3.BACK
var ruido = FastNoiseLite.new()

@onready var isla = get_parent()
@onready var camara = $Camara
@onready var hud = $"../Hud"
@onready var terreno = $"../Terreno"
@onready var inicio = $"../Lugares/Inicio"
@onready var faro = $"../Lugares/Faro"


func _ready():
	ruido.frequency = 1.0


func _process(delta):
	if isla.estado == "menu":
		mecer_menu(delta)
	revisar_salto(delta)


func revisar_salto(delta):
	if not se_puede_saltar:
		return
	sostenido = sostenido + delta if Input.is_action_pressed("saltar") else 0.0
	hud.mostrar_salto(sostenido / SOSTENER)
	if sostenido >= SOSTENER:
		saltar = true


func empezar():
	saltar = false
	sostenido = 0.0
	se_puede_saltar = true
	camara.current = true


func soltar():
	se_puede_saltar = false
	hud.mostrar_salto(-1.0)
	isla.jugador.camara.current = true


func esperar(segundos):
	while segundos > 0.0 and not saltar:
		await get_tree().process_frame
		segundos -= get_process_delta_time()


# ---------- menu ----------

# La playa que mira a la puesta de sol, con la camara apenas moviendose.
func mecer_menu(delta):
	if playa == null:
		var sol = isla.reloj.sol.global_basis.z
		afuera = Vector3(sol.x, 0, sol.z).normalized()
		playa = terreno.punto_de_playa(atan2(afuera.z, afuera.x), 1.2)
	reloj_menu += delta
	var t = reloj_menu
	var lado = Vector3.UP.cross(afuera)
	var p = playa - afuera * (6.0 + mece(t * 0.08, 5) * 2.0) + lado * mece(t * 0.07, 3) * 9.0
	p.y = max(playa.y, terreno.altura(p.x, p.z)) + 1.7 + mece(t * 0.2, 1) * 0.2
	camara.global_position = p
	camara.global_basis = Basis.looking_at(afuera)
	camara.rotation += Vector3(-0.02 + mece(t * 0.1, 9) * 0.02, mece(t * 0.07, 7) * 0.12, mece(t * 0.12, 11) * 0.01)


func mece(t, cual):
	return clamp(ruido.get_noise_2d(t, cual * 10.0) * 2.0, -1.0, 1.0)


# ---------- tomas ----------

func mover(desde, hasta, mira_desde, mira_hasta, dura):
	var t = 0.0
	while t < dura and not saltar:
		var k = smoothstep(0.0, 1.0, t / dura)
		camara.global_position = desde.lerp(hasta, k)
		camara.look_at(mira_desde.lerp(mira_hasta, k))
		await get_tree().process_frame
		t += get_process_delta_time()


func hay_video(nombre):
	return ResourceLoader.exists(videos % nombre)


# Con "dejar" se queda quieto en el ultimo cuadro, para pasar al juego sin corte.
func video(nombre, dejar = false):
	if saltar or not hay_video(nombre):
		return false
	isla.dialogo.callar()
	hud.video.stream = load(videos % nombre)
	hud.cine.show()
	hud.video.paused = false
	hud.video.play()
	var final_del_video = hud.video.get_stream_length() - 0.1
	while hud.video.is_playing() and not saltar:
		subtitular(Textos.VIDEOS.get(nombre, []), hud.video.stream_position)
		if dejar and hud.video.stream_position >= final_del_video:
			hud.video.paused = true
			break
		await get_tree().process_frame
	subtitular([], 0.0)
	if saltar or not dejar:
		hud.cerrar_video()
	return true


# Cada frase dice cuando empieza, cuanto dura y el texto.
func subtitular(frases, t):
	var toca = ""
	for frase in frases:
		if t >= frase[0] and t < frase[0] + frase[1]:
			toca = frase[2]
	if toca == dicho:
		return
	dicho = toca
	hud.subtitulo.callar()
	isla.dialogo.estatica.stop()
	if toca:
		var partes = toca.split("|")
		hud.subtitulo.decir(partes[0], partes[1])
		if partes[0] == "Lía":
			isla.dialogo.estatica.play()


func texto_en_negro(texto, dura):
	hud.texto_negro(texto, dura)
	await esperar(dura)


func intro():
	con_musica = false
	empezar()
	await esperar(1.0)
	$Trueno.play()
	await texto_en_negro(Textos.INTRO[0], 4.0)
	await texto_en_negro(Textos.INTRO[1], 4.5)
	await video("tormenta")
	if not saltar:
		$Trueno.play()
	await texto_en_negro(Textos.INTRO[2], 4.0)
	await llegar_a_la_isla()
	await video("despertar", true)
	soltar()


func llegar_a_la_isla():
	if saltar:
		return
	con_musica = true
	isla.reloj.hora = 6.35
	hud.texto_negro("", 0.1)
	hud.aclarar(3.0)
	hud.mostrar_titulo(6.0)
	await mover(Vector3(-60, 35, 420), inicio.global_position + Vector3(-25, 14, 40), Vector3(0, 10, 0), inicio.global_position, 13.0)
	await hud.tapar(1.2)


func final():
	empezar()
	isla.luz_faro.visible = false
	if await video("final"):
		isla.dialogo.callar()
	else:
		hud.aclarar(1.5)
		isla.dialogo.interrumpir(Textos.FINAL, true)
		await rodear_el_faro()
		await hud.tapar(1.5)
	isla.luz_faro.encender()
	soltar()


func gran_marea():
	empezar()
	await video("marea")
	soltar()


func rodear_el_faro():
	var centro = faro.global_position
	var t = 0.0
	while t < 14.0 and not saltar:
		var a = t * 0.1 + 0.9
		var lejos = 26.0 + t * 1.4
		camara.global_position = centro + Vector3(cos(a) * lejos, 6.0 + t * 1.6, sin(a) * lejos)
		camara.look_at(centro + Vector3.UP * 9.0)
		if t > 3.0 and not isla.luz_faro.visible:
			isla.luz_faro.encender()
			$Trueno.play()
		await get_tree().process_frame
		t += get_process_delta_time()
	await mover(camara.global_position, Vector3(60, 130, 330), centro + Vector3.UP * 9.0, Vector3(0, 5, 0), 11.0)
