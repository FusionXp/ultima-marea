extends SceneTree
# Deja escrita la configuracion del proyecto: ventana, teclas, capas y calidad.

const TECLAS = {
	"adelante": KEY_W, "atras": KEY_S, "izquierda": KEY_A, "derecha": KEY_D,
	"correr": KEY_SHIFT, "saltar": KEY_SPACE, "usar": KEY_E, "antorcha": KEY_F,
	"gato": KEY_Q, "senal": KEY_R, "fabricar": KEY_TAB, "pausa": KEY_ESCAPE,
}


func _init():
	for accion in TECLAS:
		var tecla = InputEventKey.new()
		tecla.physical_keycode = TECLAS[accion]
		poner_accion(accion, tecla)
	var clic = InputEventMouseButton.new()
	clic.button_index = MOUSE_BUTTON_LEFT
	poner_accion("golpear", clic)

	poner("application/run/main_scene", "res://escenas/isla.tscn")
	poner("display/window/size/viewport_width", 1920)
	poner("display/window/size/viewport_height", 1080)
	poner("display/window/stretch/mode", "canvas_items")
	poner("display/window/stretch/aspect", "expand")
	poner("rendering/anti_aliasing/quality/msaa_3d", 2)
	poner("rendering/lights_and_shadows/directional_shadow/size", 4096)
	poner("rendering/textures/default_filters/anisotropic_filtering_level", 3)
	poner("physics/3d/physics_engine", "Jolt Physics")
	poner("physics/common/physics_interpolation", true)
	for nombre in ["Inventario", "Calidad", "Necesidades", "Partida", "Ajustes"]:
		poner("autoload/" + nombre, "*res://scripts/%s.gd" % nombre.to_lower())
	poner("layer_names/3d_physics/layer_1", "mundo")
	poner("layer_names/3d_physics/layer_2", "arboles")
	poner("layer_names/3d_physics/layer_3", "recogibles")
	poner("layer_names/3d_physics/layer_4", "jugador")
	print("proyecto guardado ", ProjectSettings.save())
	quit()


func poner(ruta, valor):
	ProjectSettings.set_setting(ruta, valor)


func poner_accion(nombre, evento):
	ProjectSettings.set_setting("input/" + nombre, {"deadzone": 0.5, "events": [evento]})
