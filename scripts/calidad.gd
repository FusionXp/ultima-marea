extends Node
# Tres calidades de imagen. Se eligen en los ajustes.

signal cambio(nivel)

const HIERBA = preload("res://materiales/isla/hierba.tres")
const NOMBRES = ["baja", "media", "alta"]

var nivel = 2


func poner(cual):
	nivel = cual
	aplicar()
	cambio.emit(nivel)


func aplicar():
	var vista = get_viewport()
	vista.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR if nivel == 0 else Viewport.SCALING_3D_MODE_BILINEAR
	vista.scaling_3d_scale = [0.67, 1.0, 1.0][nivel]
	vista.msaa_3d = [Viewport.MSAA_DISABLED, Viewport.MSAA_2X, Viewport.MSAA_4X][nivel]
	vista.screen_space_aa = Viewport.SCREEN_SPACE_AA_FXAA if nivel == 0 else Viewport.SCREEN_SPACE_AA_DISABLED
	vista.mesh_lod_threshold = [4.0, 1.5, 1.0][nivel]
	RenderingServer.directional_shadow_atlas_set_size([1024, 2048, 4096][nivel], true)
	for mundo in get_tree().get_nodes_in_group("ambiente"):
		mundo.environment.ssao_enabled = nivel > 0
		mundo.environment.glow_enabled = nivel > 0
		mundo.environment.volumetric_fog_enabled = nivel == 2
	for luz in get_tree().get_nodes_in_group("luz_cielo"):
		luz.directional_shadow_max_distance = [35.0, 60.0, 90.0][nivel]
		luz.directional_shadow_mode = [0, 1, 2][nivel]
	HIERBA.set_shader_parameter("desaparece", [22.0, 38.0, 52.0][nivel])
	for mata in get_tree().get_nodes_in_group("hierba"):
		mata.visibility_range_end = [38.0, 54.0, 69.0][nivel]
		mata.multimesh.visible_instance_count = int(mata.multimesh.instance_count * [0.4, 0.75, 1.0][nivel])
	var capas = get_tree().get_nodes_in_group("pelo")
	for i in capas.size():
		capas[i].visible = nivel > 0 or i % 2 == 1
