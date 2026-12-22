# Ramas, piedras, arbusto, hierba y hacha. Separa los conjuntos en piezas sueltas.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy
from mathutils import Vector

ORIGEN = ORIGINAL + "Assets/"
SALIDA = RAIZ + "modelos/objetos/"

OBJETOS = [
    # nombre, archivo, pieza, escala, caras, apoyar en el suelo
    ("rama", "PH/dead_tree_trunk/dead_tree_trunk.fbx", "dead_tree_trunk", 0.24, 1200, True),
    ("piedra", "PH/rock_07/rock_07.fbx", "rock_07_LOD3", 0.75, 1854, True),
    ("arbusto", "PH/shrub_02/shrub_02.fbx", "shrub_02_b_LOD0", 0.8, 5300, False),
    ("planta", "PH/calathea_orbifolia_01/calathea_orbifolia_01.fbx", "calathea_orbifolia_01_a", 1.6, 5900, False),
    ("hierba_1", "PH/grass_medium_01/grass_medium_01.fbx", "grass_medium_01_mid_b_LOD0", 2.0, 900, False),
    ("hierba_2", "PH/grass_medium_01/grass_medium_01.fbx", "grass_medium_01_tall_a_LOD0", 2.0, 400, False),
    ("hacha", "Props/hacha.fbx", "Hacha", 1.3, 5300, False),
]


def convertir(nombre, archivo, pieza, escala, caras, apoyar):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ORIGEN + archivo)
    obj = bpy.data.objects[pieza]
    obj.parent = None
    for o in list(bpy.data.objects):
        if o != obj:
            bpy.data.objects.remove(o)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    c = [Vector(v) for v in obj.bound_box]
    medio = sum(c, Vector()) / 8
    bajo = min(v.z for v in c) if apoyar else 0
    if nombre == "hacha":
        medio = Vector()
    for v in obj.data.vertices:
        v.co = Vector((v.co.x - medio.x, v.co.y - medio.y, v.co.z - bajo)) * escala
    obj.data.calc_loop_triangles()
    total = len(obj.data.loop_triangles)
    if total > caras:
        m = obj.modifiers.new("Reducir", "DECIMATE")
        m.ratio = caras / total
        bpy.ops.object.modifier_apply(modifier=m.name)
    obj.name = nombre
    obj.data.name = nombre
    obj.data.calc_loop_triangles()
    print("  ", nombre, len(obj.data.loop_triangles), [round(x, 2) for x in obj.dimensions])
    bpy.ops.export_scene.gltf(filepath=SALIDA + nombre + ".glb", export_format="GLB", export_image_format="NONE",
                              export_animations=False, export_tangents=True)


for o in OBJETOS:
    convertir(*o)
