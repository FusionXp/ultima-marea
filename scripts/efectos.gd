class_name Efectos

const SONIDOS = {
	"golpe": preload("res://sonidos/golpe.wav"),
	"arbol_cruje": preload("res://sonidos/arbol_cruje.wav"),
	"arbol_suelo": preload("res://sonidos/arbol_suelo.mp3"),
	"recoger": preload("res://sonidos/recoger.wav"),
	"fabricar": preload("res://sonidos/fabricar.wav"),
	"comer": preload("res://sonidos/comer.wav"),
	"beber": preload("res://sonidos/beber.wav"),
	"cofre_abrir": preload("res://sonidos/cofre_abrir.mp3"),
	"cofre_cerrar": preload("res://sonidos/cofre_cerrar.mp3"),
	"pagina": preload("res://sonidos/pagina.wav"),
	"susto": preload("res://sonidos/susto.wav"),
	"gato_dulce": preload("res://sonidos/gato_dulce.mp3"),
	"gato_atencion": preload("res://sonidos/gato_atencion.mp3"),
	"gato_hambre": preload("res://sonidos/gato_hambre.mp3"),
	"gato_miedo": preload("res://sonidos/gato_miedo.mp3"),
	"gato_ronroneo": preload("res://sonidos/gato_ronroneo.mp3"),
}


static func astillas(padre, punto, normal):
	var chispas = preload("res://escenas/astillas.tscn").instantiate()
	padre.add_child(chispas)
	chispas.global_position = punto + normal * 0.02
	chispas.process_material = chispas.process_material.duplicate()
	chispas.process_material.direction = normal + Vector3.UP * 0.5
	chispas.emitting = true
	chispas.finished.connect(chispas.queue_free)


static func sonar(padre, punto, nombre, volumen = 0.0):
	var s = AudioStreamPlayer3D.new()
	s.stream = SONIDOS[nombre]
	s.volume_db = volumen
	s.pitch_scale = randf_range(0.93, 1.07)
	padre.add_child(s)
	s.global_position = punto
	s.finished.connect(s.queue_free)
	s.play()
