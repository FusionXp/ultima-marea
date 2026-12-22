extends "res://pruebas/prueba_historia.gd"
# Pone cada video dentro del juego y revisa subtitulos, salto, tirones y vuelta al juego.
# -- tormenta | despertar | marea | final | saltar | falta | nueva

var frases = []
var peor = 0.0
var cuadros = 0
var midiendo = false
var antes = 0
var tirones = []


func _process(_delta):
	var ahora = Time.get_ticks_usec()
	if midiendo and hud.video.is_playing():
		cuadros += 1
		var tardo = (ahora - antes) / 1000000.0
		if tardo > 0.034:
			tirones.append("%.1f s: %d ms" % [hud.video.stream_position, roundi(tardo * 1000)])
		peor = max(peor, tardo)
	antes = ahora
	if hud and hud.subtitulo.visible:
		var texto = hud.subtitulo.texto.get_parsed_text()
		if frases.is_empty() or frases[-1] != texto:
			frases.append(texto)


func revisar_frases(nombre):
	var bien = frases.size() == Textos.VIDEOS[nombre].size()
	for i in min(frases.size(), Textos.VIDEOS[nombre].size()):
		bien = bien and Textos.VIDEOS[nombre][i][2].split("|")[1] in frases[i]
	comprobar("subtitulos de " + nombre, bien, frases)
	print("video ", nombre, " largo ", hud.video.get_stream_length() if hud.video.stream else 0.0, " peor cuadro ", roundi(peor * 1000), " ms  tirones ", tirones)


# Saca fotos del video en esos segundos.
func mirar(nombre, tiempos):
	midiendo = true
	for t in tiempos:
		await hasta_que(func(): return hud.video.stream_position >= t or not hud.cine.visible, 60)
		if hud.cine.visible:
			await foto("v_%s_%02d" % [nombre, roundi(t)])
	await hasta_que(func(): return not hud.video.is_playing() or hud.video.paused, 60)
	midiendo = false


func revisar_tormenta():
	isla.estado = "intro"
	hud.ver_juego(false)
	await hud.tapar(0.2)
	isla.cine.empezar()
	isla.cine.video("tormenta")
	await get_tree().process_frame
	comprobar("se ve el video", hud.cine.is_visible_in_tree() and hud.cine.get_index() > hud.negro.get_index())
	await mirar("tormenta", [2.5, 12.0, 16.0, 20.0, 25.0, 30.0, 34.0, 38.0, 44.0])
	revisar_frases("tormenta")
	comprobar("se cierra solo", not hud.cine.visible)


func revisar_despertar():
	isla.estado = "intro"
	hud.ver_juego(false)
	await hud.tapar(0.2)
	isla.cine.empezar()
	isla.cine.video("despertar", true)
	await mirar("despertar", [2.4, 6.0, 11.0, 15.0])
	await esperar(0.1)
	revisar_frases("despertar")
	comprobar("se queda el ultimo cuadro", hud.cine.visible)
	await foto("v_ultimo")
	isla.cine.soltar()
	isla.pasar_al_juego()
	await esperar(0.5)
	await foto("v_mezcla")
	await esperar(1.2)
	await foto("v_juego")
	comprobar("queda el juego", not hud.cine.visible and not hud.negro.visible and isla.estado == "jugando" and j.puede_moverse)


func revisar_marea():
	Inventario.herramientas = ["hacha", "radio", "refugio"]
	historia.paso = 7
	isla.marea.etapa = "retirada"
	reloj.saltar_a(3, 18.6)
	comprobar("empieza la ola", await hasta_que(func(): return hud.cine.visible, 5))
	comprobar("Nico espera", not j.puede_moverse and not Necesidades.activo)
	await mirar("marea", [1.5, 4.6, 6.0])
	comprobar("vuelve al juego", await hasta_que(func(): return j.puede_moverse and not hud.negro.visible, 5))
	comprobar("Lia avisa", await hasta_que(func(): return "Ya viene" in hud.subtitulo.texto.text, 3))
	print("marea peor ", roundi(peor * 1000), " ms  tirones ", tirones)
	comprobar("el agua sube", isla.marea.etapa == "sube")
	await foto("v_tras_marea")


func revisar_final():
	reloj.saltar_a(4, 11.0)
	historia.paso = 8
	await ir_a(historia.faro.global_position + Vector3(0, 0, 13))
	comprobar("empieza el final", await hasta_que(func(): return hud.cine.visible, 6))
	frases.clear()
	isla.dialogo.decir(["Nico|Esto no debe salir durante el video."])
	await mirar("final", [2.0, 8.5, 12.0, 18.0])
	revisar_frases("final")
	comprobar("panel final", await hasta_que(func(): return hud.final.visible and hud.final.modulate.a > 0.95, 8))
	comprobar("faro encendido", isla.luz_faro.visible)
	await foto("v_panel")


func revisar_saltar():
	isla.nueva_partida()
	comprobar("llega al video", await hasta_que(func(): return hud.cine.visible, 15))
	await esperar(1.5)
	await foto("v_salto")
	Input.action_press("saltar")
	comprobar("se salta", await hasta_que(func(): return isla.estado == "jugando", 3))
	Input.action_release("saltar")
	await esperar(3.0)
	comprobar("queda el juego", not hud.cine.visible and not hud.negro.visible and j.puede_moverse)
	comprobar("video apagado", not hud.video.is_playing())


func revisar_nueva():
	isla.nueva_partida()
	comprobar("llega a jugar", await hasta_que(func(): return isla.estado == "jugando", 130))
	await esperar(2.0)
	comprobar("todas las frases de los videos", Textos.VIDEOS.tormenta.all(func(f): return frases.any(func(x): return f[2].split("|")[1] in x)))
	comprobar("queda el juego", not hud.cine.visible and not hud.negro.visible and j.puede_moverse)
	await foto("v_nueva")


# Sin ningun video, la partida nueva y la marea siguen igual.
func revisar_falta():
	isla.cine.videos = "res://no_hay/%s.ogv"
	isla.nueva_partida()
	comprobar("llega a jugar sin videos", await hasta_que(func(): return isla.estado == "jugando", 70))
	await esperar(3.0)
	comprobar("queda el juego", not hud.cine.visible and not hud.negro.visible and j.puede_moverse)
	isla.marea.etapa = "retirada"
	reloj.saltar_a(3, 18.6)
	comprobar("sube sin video", await hasta_que(func(): return isla.marea.etapa == "sube", 5))
	await esperar(0.5)
	comprobar("nadie se detiene", j.puede_moverse and not hud.cine.visible)
