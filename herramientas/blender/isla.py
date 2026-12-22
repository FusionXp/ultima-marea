# Rocas, plantas, faro, cueva, barco y objetos de la isla: de FBX a .glb livianos.
# blender -b --factory-startup -P isla.py -- [nombres]
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy
import os
import sys
from mathutils import Vector

ORIGEN = ORIGINAL + "Assets/"
SALIDA = RAIZ + "modelos/isla/"
R1, R2 = "PH/rock_moss_set_01/rock_moss_set_01.fbx", "PH/rock_moss_set_02/rock_moss_set_02.fbx"
FARO, BARCO = "Resources/Faro/faro.fbx", "Resources/Cabina/gaviota_cabina.fbx"
CAJA = "PH/old_military_crate/old_military_crate.fbx"

# nombre: archivo, piezas (por como empieza el nombre), alto en metros (0 = como viene), caras
SUELTOS = {
    "roca_grande": ("PH/boulder_01/boulder_01.fbx", ["boulder_01_LOD1"], 1, 7000),
    "roca_redonda": ("PH/rock_07/rock_07.fbx", ["rock_07_LOD2"], 1, 3700),
    "roca_plana": ("PH/rock_09/rock_09.fbx", ["rock_09_LOD2"], 1, 3000),
    "roca_musgo_1": (R1, ["rock_moss_set_01_rock01"], 1, 3500),
    "roca_musgo_2": (R1, ["rock_moss_set_01_rock04"], 1, 3500),
    "roca_musgo_3": (R1, ["rock_moss_set_01_rock05"], 1, 3500),
    "roca_musgo_4": (R2, ["rock_moss_set_02_rock11"], 1, 3500),
    "roca_musgo_5": (R2, ["rock_moss_set_02_rock13"], 1, 3500),
    "pared_1": ("PH/rock_face_01/rock_face_01.fbx", ["rock_face_01"], 1, 9000),
    "pared_2": ("PH/rock_face_02/rock_face_02.fbx", ["rock_face_02"], 1, 9000),
    "raices": ("PH/root_cluster_01/root_cluster_01.fbx", ["root_cluster_01"], 1, 9000),
    "helecho_1": ("PH/fern_02/fern_02.fbx", ["fern_02_b"], 1, 9999),
    "helecho_2": ("PH/fern_02/fern_02.fbx", ["fern_02_c"], 1, 9999),
    "acedera": ("PH/shrub_sorrel_01/shrub_sorrel_01.fbx", ["*1"], 1, 2500),
    "anturio": ("PH/anthurium_botany_01/anthurium_botany_01.fbx", ["anthurium_botany_01_c"], 1, 4500),
    "mata_1": ("PH/shrub_03/shrub_03.fbx", ["shrub_03_a"], 1, 2400),
    "mata_2": ("PH/shrub_04/shrub_04.fbx", ["shrub_04_c"], 1, 4000),
    "tronco_caido": ("PH/dead_tree_trunk/dead_tree_trunk.fbx", ["dead_tree_trunk"], 1, 7000),
    "tocon": ("PH/tree_stump_01/tree_stump_01.fbx", ["tree_stump_01"], 1, 5000),
    "caracola": ("PH/lambis_shell/lambis_shell.fbx", ["lambis_shell"], 1, 1200),
    "circulo_piedras": ("PH/stone_fire_pit/stone_fire_pit.fbx", ["stone_fire_pit"], 0, 3900),
    "caja_madera": ("PH/wooden_crate_02/wooden_crate_02.fbx", ["wooden_crate_02"], 0, 3000),
    "barril": ("PH/wooden_barrels_01/wooden_barrels_01.fbx", ["wooden_barrels_01_barrel01"], 0, 4000),
    "radio": ("PH/vintage_radio_transceiver/vintage_radio_transceiver.fbx", ["vintage_radio_transceiver"], 0, 30000),
    "caja_militar": (CAJA, ["old_military_crate_a", "old_military_crate_lid_a", "old_military_crate_latch_a", "old_military_crate_loop_a"], 0, 5000),
    "farol": ("PH/wooden_lantern_01/wooden_lantern_01.fbx", ["wooden_lantern_01"], 0, 5000),
    "bidon": ("PH/metal_jerrycan/metal_jerrycan.fbx", ["*1"], 0, 3000),
    "boya": ("PH/ocean_buoy/ocean_buoy.fbx", ["ocean_buoy"], 0, 5000),
    "salvavidas": ("PH/lifebuoy/lifebuoy.fbx", ["lifebuoy"], 0, 3000),
    "letrero": ("Resources/Faro/letrero.fbx", ["*"], -1, 9999),
    "cueva": ("Resources/Fauna/cueva.fbx", ["Cueva"], -1, 99999),
    "faro": (FARO, ["*", "-Lampara", "-Lente", "-AroLente", "-Vidrio"], -1, 99999),
    "faro_lampara": (FARO, ["Lampara"], -1, 9999),
    "faro_lente": (FARO, ["Lente", "Vidrio"], -1, 9999),
    "barco": (BARCO, ["*", "-Vidrio", "-Charco", "-Obenque", "-LuzNav", "-FarolLlama", "-Prop_", "-Pared_", "-Techo_", "-Mastil", "-Llama"], -1, 99999),
    "mastil": (BARCO, ["Mastil"], -1, 9999),
}


def elegir(mallas, filtros):
    si = [f for f in filtros if not f.startswith("-")]
    no = [f[1:] for f in filtros if f.startswith("-")]
    if si == ["*1"]:
        return [max(mallas, key=lambda o: o.dimensions.x * o.dimensions.y * o.dimensions.z)]
    return [o for o in mallas if any(f == "*" or o.name.startswith(f) for f in si) and not any(o.name.startswith(f) for f in no)]


def unir(objetos, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.data = o.data.copy()
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objetos) > 1:
        bpy.ops.object.join()
    objetos[0].name = nombre
    objetos[0].data.name = nombre
    return objetos[0]


def contar(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def convertir(nombre):
    archivo, filtros, alto, caras = SUELTOS[nombre]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ORIGEN + archivo)
    elegidos = elegir([o for o in bpy.data.objects if o.type == "MESH"], filtros)
    o = unir(elegidos, nombre)
    total = contar(o)
    if total > caras:
        m = o.modifiers.new("Reducir", "DECIMATE")
        m.ratio = caras / total
        bpy.ops.object.modifier_apply(modifier=m.name)
    if alto >= 0:
        c = [Vector(v) for v in o.bound_box]
        medio = sum(c, Vector()) / 8
        bajo = min(v.z for v in c)
        escala = alto / o.dimensions.z if alto else 1
        for v in o.data.vertices:
            v.co = Vector((v.co.x - medio.x, v.co.y - medio.y, v.co.z - bajo)) * escala
    for otro in list(bpy.data.objects):
        if otro != o:
            bpy.data.objects.remove(otro)
    bpy.context.view_layer.update()
    print("@@", nombre, len(elegidos), "piezas", total, "->", contar(o), [round(x, 2) for x in o.dimensions], [m.name for m in o.data.materials if m])
    bpy.ops.export_scene.gltf(filepath=SALIDA + nombre + ".glb", export_format="GLB", export_image_format="NONE",
                              export_animations=False, export_tangents=True)


os.makedirs(SALIDA, exist_ok=True)
pedidos = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for n in pedidos or SUELTOS:
    convertir(n)
