import bpy
import math
import os
import random

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Resources", "Cabina")
os.makedirs(salida, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(4)

perfil = [(60, -1), (42, 1.5), (28, 5), (17, 9.5), (9, 13.5), (3, 16), (-2, 17), (-6, 16.4), (-9, 14.2), (-10, 11.8), (-8.8, 10.2), (-7, 9.8), (-7.4, 8), (-9, 5), (-11, 2), (-14, -1)]
anchos = 70
mitad = 55.0
verts = []
caras = []
n = len(perfil)
for i in range(anchos + 1):
    x = -mitad + 2 * mitad * i / anchos
    f = 1.0 - 0.45 * (x / mitad) ** 2
    retraso = 4.0 * (x / mitad) ** 2
    for j, (y, z) in enumerate(perfil):
        ruido = math.sin(x * 0.35 + j) * 0.4 + random.uniform(-0.15, 0.15)
        verts.append((x, y * (0.8 + 0.2 * f) + retraso, z * f + (ruido if 0 < j < n - 1 else 0)))
for i in range(anchos):
    for j in range(n - 1):
        a = i * n + j
        b = a + n
        caras.append((a, b, b + 1, a + 1))
me = bpy.data.meshes.new("Ola")
me.from_pydata(verts, [], caras)
me.update()
o = bpy.data.objects.new("OlaGigante", me)
bpy.context.scene.collection.objects.link(o)
bpy.context.view_layer.objects.active = o
o.select_set(True)
agua = bpy.data.materials.new("OlaAgua")
espuma = bpy.data.materials.new("OlaEspuma")
me.materials.append(agua)
me.materials.append(espuma)
for p in me.polygons:
    j = p.index % (n - 1)
    p.material_index = 1 if 4 <= j <= 10 else 0
    p.use_smooth = True
sub = o.modifiers.new("s", "SUBSURF")
sub.levels = 1
bpy.ops.object.modifier_apply(modifier="s")
bpy.ops.object.shade_smooth()
ruta = os.path.join(salida, "ola_gigante.fbx")
bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
print("EXPORTADO", ruta)
print("LISTO")
