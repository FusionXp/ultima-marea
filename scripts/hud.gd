class_name Hud
extends CanvasLayer
# Todo lo que se ve encima del juego. Cada ventana es una escena aparte.

const OBJETIVO_VISIBLE = 14.0

var falta_objetivo = 0.0
var isla = null
var fundido = null

@onready var ayuda = $Ayuda
@onready var avisos = $Avisos
@onready var punto = $Punto
@onready var estado = $Estado
@onready var objetivo = $Objetivo
@onready var hora = $Hora
@onready var senal = $Senal
@onready var subtitulo = $Subtitulo
@onready var cine = $Cine
@onready var video = $Cine/Caja/Video
@onready var negro = $Negro
@onready var titulo = $TituloCine
@onready var salto = $Salto
@onready var panel = $Fabricar
@onready var ventana_cofre = $Cofre
@onready var diario = $Diario
@onready var pausa = $Pausa
@onready var menu = $Menu
@onready var final = $Final
@onready var confirmar = $Confirmar


func _ready():
	add_to_group("hud")
	Inventario.aviso.connect(avisar)
	Inventario.quiere_construir.connect(func(_id): panel.cerrar())
	for ventana in [panel, ventana_cofre, diario, pausa]:
		ventana.cerrado.connect(volver_a_jugar)
	pausa.pide_menu.connect(preguntar_salida)
	menu.pide_nueva.connect(preguntar_nueva)
	ayuda.text = ""
	objetivo.modulate.a = 0.0
	hora.modulate.a = 0.0
	estado.visible = get_tree().get_first_node_in_group("marea") != null
	conectar_historia()


func conectar_historia():
	var padre = get_parent()
	if not padre.has_node("Historia"):
		return
	isla = padre
	padre.get_node("Historia").objetivo.connect(poner_objetivo)
	padre.get_node("Dialogo").linea.connect(subtitulo.decir)
	padre.get_node("Dialogo").callado.connect(subtitulo.callar)
	padre.get_node("Senal").cambio.connect(mostrar_senal)


func _process(delta):
	falta_objetivo -= delta
	acomodar()
	var tapado = [diario, confirmar, $Ajustes, $Controles].any(func(v): return v.visible)
	var se_ve = (falta_objetivo > 0.0 or panel.visible or pausa.visible) and not tapado
	objetivo.modulate.a = move_toward(objetivo.modulate.a, 1.0 if se_ve else 0.0, delta * 2.5)
	hora.modulate.a = objetivo.modulate.a
	if isla and se_ve:
		hora.text = isla.reloj.texto() + ("\nGRAN MAREA" if isla.marea.hay_peligro() else "")


# Con una ventana abierta los textos se hacen a un lado y la conversacion espera.
func acomodar():
	var al_lado = panel.visible or ventana_cofre.visible
	var abierta = al_lado or diario.visible or pausa.visible
	avisos.offset_left = -440.0 if al_lado else -848.0
	objetivo.offset_right = 460.0 if al_lado else 900.0
	avisos.modulate.a = 0.0 if diario.visible or pausa.visible else 1.0
	subtitulo.modulate.a = 0.0 if abierta else 1.0
	if isla:
		isla.dialogo.set_process(not abierta and not cine.visible)


func jugador():
	return get_tree().get_first_node_in_group("jugador")


# ---------- textos del juego ----------

func mostrar_ayuda(texto):
	ayuda.text = texto
	punto.modulate.a = 1.0 if texto else 0.45


func avisar(texto):
	var linea = Label.new()
	linea.text = texto
	linea.theme_type_variation = "Aviso"
	linea.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	linea.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	avisos.add_child(linea)
	if avisos.get_child_count() > 5:
		avisos.get_child(0).free()
	var t = linea.create_tween()
	t.tween_interval(4.0 + texto.length() * 0.03)
	t.tween_property(linea, "modulate:a", 0.0, 0.8)
	t.tween_callback(linea.queue_free)


func poner_objetivo(texto, pista):
	objetivo.visible = texto != "" and objetivo_permitido()
	$Objetivo/Texto.text = texto
	$Objetivo/Pista.text = pista
	$Objetivo/Pista.visible = pista != ""
	falta_objetivo = OBJETIVO_VISIBLE


func objetivo_permitido():
	return isla == null or isla.estado == "jugando"


func mostrar_senal(fuerza):
	senal.visible = fuerza >= 0.0
	var barras = roundi(max(fuerza, 0.0) * 10.0)
	senal.text = "[center]CANAL 7   [b]%s[color=#5d7466]%s[/color][/b]   %d%%[/center]" % ["|".repeat(barras), "|".repeat(10 - barras), roundi(fuerza * 100.0)]


# ---------- ventanas ----------

func hay_ventana():
	return [panel, ventana_cofre, diario, pausa, menu, final, confirmar, negro].any(func(v): return v.visible)


func _input(evento):
	if [ventana_cofre, diario, pausa, menu, final, confirmar, negro, cine].any(func(v): return v.visible) or not objetivo_permitido():
		return
	if evento.is_action_pressed("fabricar"):
		if panel.visible:
			panel.cerrar()
		else:
			abrir_panel()
		get_viewport().set_input_as_handled()
	elif evento.is_action_pressed("pausa"):
		if panel.visible:
			panel.cerrar()
		else:
			abrir_pausa()
			get_viewport().set_input_as_handled()
	elif evento is InputEventMouseButton and evento.pressed and not panel.visible:
		if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
			get_viewport().set_input_as_handled()


func parar_jugador():
	jugador().puede_moverse = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func abrir_panel():
	parar_jugador()
	estado.siempre = true
	panel.abrir()


func abrir_cofre(cofre):
	parar_jugador()
	ventana_cofre.abrir(cofre)


# Mientras lees o estas en pausa, la isla espera.
func abrir_diario(cual, texto):
	parar_jugador()
	get_tree().paused = true
	diario.abrir(cual, texto)


func abrir_pausa():
	parar_jugador()
	get_tree().paused = true
	estado.siempre = true
	pausa.abrir()


func volver_a_jugar():
	if hay_ventana():
		return
	get_tree().paused = false
	estado.siempre = false
	jugador().puede_moverse = isla == null or not isla.ocupado
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func cerrar_todo():
	for ventana in [panel, ventana_cofre, diario, pausa]:
		if ventana.visible:
			ventana.cerrar()


# ---------- menu y final ----------

func ver_juego(si):
	for cosa in [punto, ayuda, avisos, objetivo, hora, estado]:
		cosa.visible = si
	senal.visible = false


func abrir_menu():
	ver_juego(false)
	menu.abrir()
	Input.set_deferred("mouse_mode", Input.MOUSE_MODE_VISIBLE)


func cerrar_menu():
	menu.hide()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func empezar_a_jugar():
	ver_juego(true)
	Input.set_deferred("mouse_mode", Input.MOUSE_MODE_CAPTURED)


func terminar_de_jugar():
	cerrar_todo()
	ver_juego(false)


func abrir_final(dias):
	final.abrir(dias)
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func preguntar_nueva():
	if not Partida.hay():
		isla.nueva_partida()
	elif await confirmar.preguntar("Ya hay una partida guardada. Si empiezas otra, se perderá.", "Empezar de nuevo"):
		isla.nueva_partida()


func preguntar_salida():
	if await confirmar.preguntar("Perderás lo que hiciste desde la última vez que se guardó.", "Ir al menú"):
		volver_al_menu()


func volver_al_menu():
	get_tree().paused = false
	get_tree().change_scene_to_file("res://escenas/isla.tscn")


# ---------- pantalla negra ----------

func tapar(tarda):
	$Negro/Texto.text = ""
	if not negro.visible:
		negro.modulate.a = 0.0
	negro.show()
	await fundir(1.0, tarda)


func oscurecer(tarda, frase, espera):
	await tapar(tarda)
	$Negro/Texto.modulate.a = 1.0
	$Negro/Texto.text = frase
	await get_tree().create_timer(espera).timeout


func aclarar(tarda):
	$Negro/Texto.text = ""
	await fundir(0.0, tarda)
	negro.hide()


# El ultimo cuadro del video se vuelve transparente y debajo ya esta el juego.
func quitar_video(tarda):
	negro.hide()
	cine.color.a = 0.0
	var t = create_tween()
	t.tween_property(cine, "modulate:a", 0.0, tarda)
	await t.finished
	cerrar_video()


func cerrar_video():
	video.stop()
	cine.hide()
	cine.color.a = 1.0
	cine.modulate.a = 1.0


# Solo hay un fundido a la vez: el nuevo quita al anterior.
func fundir(hasta, tarda):
	if fundido:
		fundido.kill()
	fundido = create_tween()
	fundido.tween_property(negro, "modulate:a", hasta, tarda)
	await fundido.finished


# Aparece y se va durante ese tiempo.
func texto_negro(texto, dura):
	var letras = $Negro/Texto
	letras.text = texto
	letras.modulate.a = 0.0
	var t = letras.create_tween()
	t.tween_property(letras, "modulate:a", 1.0, dura * 0.22)
	t.tween_interval(dura * 0.5)
	t.tween_property(letras, "modulate:a", 0.0, dura * 0.22)


func mostrar_titulo(dura):
	titulo.show()
	titulo.modulate.a = 0.0
	var t = titulo.create_tween()
	t.tween_interval(1.5)
	t.tween_property(titulo, "modulate:a", 1.0, 1.8)
	t.tween_interval(dura - 1.5)
	t.tween_property(titulo, "modulate:a", 0.0, 1.8)
	t.tween_callback(titulo.hide)


# Menos de cero la esconde.
func mostrar_salto(parte):
	salto.visible = parte >= 0.0
	$Salto/Barra.value = parte * 100.0
	if parte < 0.0:
		titulo.hide()
