extends "res://pruebas/prueba_supervivencia.gd"
# Graba lo que sale por los parlantes en varios lugares, para medir el volumen.   -- lugares | cosas
# Los .wav quedan en pruebas/capturas/sonido y se miden con ffmpeg.

const GRABADO = "res://pruebas/capturas/sonido/"

var grabadora = AudioEffectRecord.new()


func revisar_lugares():
	preparar()
	await grabar("playa_dia", Vector3(-7, 0, 213), 10.0, "despejado")
	await grabar("selva_dia", Vector3(-60, 0, 150), 10.0, "despejado")
	await grabar("rio_dia", Vector3(-150, 0, -36), 10.0, "despejado")
	await grabar("selva_noche", Vector3(-60, 0, 150), 23.0, "despejado")
	await grabar("rio_noche", Vector3(-150, 0, -36), 23.0, "despejado")
	await grabar("tormenta", Vector3(-7, 0, 213), 14.0, "tormenta")


func revisar_cosas():
	preparar()
	await grabar("caminar", Vector3(-7, 0, 213), 10.0, "despejado", func(): Input.action_press("adelante"))
	Input.action_release("adelante")
	for voz in isla.get_node("Sonidos").get_children():
		voz.stop()
	await grabar("solo_pasos", Vector3(-7, 0, 213), 10.0, "despejado", func(): Input.action_press("adelante"))
	Input.action_release("adelante")
	for nombre in ["golpe", "arbol_suelo", "gato_miedo", "gato_dulce"]:
		await grabar("solo_" + nombre, Vector3(-7, 0, 213), 10.0, "despejado", func():
			Efectos.sonar(isla, j.global_position + Vector3(0, 1.2, -1.5), nombre, 2.0))
	Ajustes.musica = 0.7
	Ajustes.aplicar()
	await grabar("solo_musica", Vector3(-7, 0, 213), 10.0, "despejado")


func preparar():
	comprobar("hay limitador", AudioServer.get_bus_effect_count(0) == 1)
	DirAccess.make_dir_recursive_absolute(GRABADO)
	Ajustes.ruta = "user://prueba_ajustes.cfg"
	Ajustes.general = 0.9
	Ajustes.musica = 0.0
	Ajustes.aplicar()
	AudioServer.add_bus_effect(0, grabadora)
	isla.get_node("Bigotes").process_mode = Node.PROCESS_MODE_DISABLED


func grabar(nombre, p, hora, clima, hacer = null):
	reloj.saltar_a(1, hora)
	isla.get_node("Clima").poner_ya(clima)
	j.teletransportar(Vector3(p.x, terreno.altura(p.x, p.z) + 0.1, p.z))
	await esperar(3.5)
	grabadora.set_recording_active(true)
	if hacer:
		hacer.call()
	await esperar(4.0)
	grabadora.set_recording_active(false)
	grabadora.get_recording().save_to_wav(GRABADO + nombre + ".wav")
