extends Node3D
# Une las piezas de la isla: menu, entrada, partida, dormir, morir y final.

@onready var jugador = $Jugador
@onready var hud = $Hud
@onready var reloj = $Reloj
@onready var marea = $Marea
@onready var historia = $Historia
@onready var cine = $Cine
@onready var dialogo = $Dialogo
@onready var luz_faro = $LuzFaro
@onready var clima = $Clima

# menu, intro, jugando o final
var estado = "menu"
var ocupado = false


func _ready():
	add_to_group("isla")
	jugador.interaccion.cambio_ayuda.connect(hud.mostrar_ayuda)
	Necesidades.murio.connect(morir)
	Calidad.aplicar()
	Partida.empezar_de_nuevo()
	if Partida.con_menu:
		ir_al_menu()
	else:
		empezar()


func _exit_tree():
	Necesidades.activo = false


func ir_al_menu():
	estado = "menu"
	detener(true)
	jugador.hide()
	reloj.hora = 17.7
	clima.automatico = false
	clima.poner_ya("despejado")
	cine.camara.current = true
	hud.abrir_menu()


func empezar():
	estado = "jugando"
	jugador.show()
	jugador.camara.current = true
	clima.automatico = not marea.hay_peligro()
	hud.empezar_a_jugar()
	detener(false)


func nueva_partida():
	estado = "intro"
	await hud.tapar(1.0)
	hud.cerrar_menu()
	await cine.intro()
	pasar_al_juego()


func pasar_al_juego():
	reloj.hora = 7.0
	Necesidades.hambre = 70.0
	Necesidades.sed = 55.0
	$Bigotes.poner_en(Vector3(-9.0, 1.9, 211.5))
	empezar()
	historia.empezar()
	hud.texto_negro("", 0.1)
	if hud.cine.visible:
		hud.quitar_video(1.2)
	else:
		hud.aclarar(2.5)


func continuar():
	await hud.tapar(0.6)
	hud.cerrar_menu()
	Partida.cargar()
	empezar()
	await hud.aclarar(1.0)


func terminar():
	estado = "final"
	detener(true)
	hud.terminar_de_jugar()
	await hud.tapar(1.5)
	jugador.hide()
	clima.automatico = false
	clima.poner_ya("despejado")
	reloj.saltar_a(reloj.dia, 18.05)
	await cine.final()
	hud.abrir_final(reloj.dia)


# El video de la ola. Si falta, el juego sigue sin pausa.
func ver_la_marea():
	if ocupado or not cine.hay_video("marea"):
		return
	detener(true)
	hud.cerrar_todo()
	await hud.tapar(0.4)
	await cine.gran_marea()
	detener(false)
	await hud.aclarar(0.8)


func intentar_dormir():
	if ocupado:
		return
	if marea.hay_peligro() or marea.paso(3, 16.0):
		Inventario.aviso.emit("No puedes dormir. Algo va a pasar esta noche.")
	elif not reloj.es_de_noche() and reloj.hora < 17.0:
		Inventario.aviso.emit("Todavía es de día. Solo puedes dormir al atardecer o de noche.")
	else:
		dormir()


func dormir():
	detener(true)
	await hud.oscurecer(1.2, "Duermes mientras el mar respira...", 2.5)
	reloj.saltar_a(reloj.dia + (1 if reloj.hora >= 12.0 else 0), 6.2)
	Necesidades.calor = 100.0
	Necesidades.hambre = max(0.0, Necesidades.hambre - 15.0)
	Necesidades.sed = max(0.0, Necesidades.sed - 20.0)
	Necesidades.curar(30.0)
	Partida.guardar()
	await hud.aclarar(1.5)
	Inventario.aviso.emit("Amanece el día %d." % reloj.dia)
	Inventario.aviso.emit("Partida guardada.")
	detener(false)


func morir():
	detener(true)
	hud.cerrar_todo()
	await hud.oscurecer(1.5, "Todo se vuelve negro...", 3.0)
	jugador.teletransportar(lugar_seguro())
	$Bigotes.aparecer_cerca()
	Necesidades.vida = 60.0
	Necesidades.hambre = max(Necesidades.hambre, 50.0)
	Necesidades.sed = max(Necesidades.sed, 50.0)
	Necesidades.calor = 80.0
	await hud.aclarar(1.5)
	Inventario.aviso.emit("Despiertas con el cuerpo adolorido.")
	detener(false)


func detener(si):
	ocupado = si
	jugador.puede_moverse = not si
	Necesidades.activo = not si
	reloj.corre = not si


func lugar_seguro():
	var refugio = get_tree().get_first_node_in_group("refugio")
	if refugio:
		return refugio.lugar_arriba()
	if $Agua/Mar.nivel > 1.0:
		return $Lugares/Campamento.global_position + Vector3(3, 0.6, 3)
	return $Lugares/Inicio.global_position + Vector3.UP * 0.3
