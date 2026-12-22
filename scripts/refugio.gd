class_name Refugio
extends Node3D
# Refugio elevado. Arriba no hace frio y se puede dormir.

const ALTO = 5.5


func _ready():
	add_to_group("refugio")
	$Arriba.body_entered.connect(al_entrar.bind(true))
	$Arriba.body_exited.connect(al_entrar.bind(false))
	tree_exiting.connect(func(): Necesidades.en_refugio = false)


func al_entrar(cuerpo, dentro):
	if cuerpo is Jugador:
		Necesidades.en_refugio = dentro


func lugar_arriba():
	return to_global(Vector3(-0.9, ALTO + 0.3, 0.6))


# Alto de la rampa en ese punto. Sigue bajando bajo tierra para llegar al suelo en las cuestas.
func alto_rampa(z):
	return min(ALTO, ALTO * (1.0 - (z - 2.15) / 7.2))


# Donde la rampa toca el suelo.
func pie_de_rampa():
	var terreno = get_tree().get_first_node_in_group("terreno")
	var z = 5.0
	while z < 11.8:
		var p = to_global(Vector3(0, alto_rampa(z), z))
		if terreno.altura(p.x, p.z) > p.y:
			break
		z += 0.2
	var pie = to_global(Vector3(0, 0, z + 0.4))
	pie.y = terreno.altura(pie.x, pie.z) + 0.05
	return pie


func final_de_rampa():
	return to_global(Vector3(0, ALTO + 0.3, 1.2))
