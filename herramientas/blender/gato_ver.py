import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"

import bpy, sys, os, math
sys.path.insert(0, RAIZ + "herramientas/blender")
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
import gato_malla as g
o = g.crear_malla(); g.crear_ojos(); g.crear_bigotes()
print("@@ caras", len(o.data.polygons), "puntos", len(o.data.vertices))
for ojo in ("Ojo_d", "Ojo_i"):
    m = bpy.data.materials.new("o"); m.diffuse_color = (0.2, 0.4, 0.05, 1); bpy.data.objects[ojo].data.materials.append(m)
m = bpy.data.materials.new("p"); m.diffuse_color = (0.8, 0.5, 0.3, 1); o.data.materials.append(m)
s = bpy.context.scene
s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "STUDIO"; s.display.shading.color_type = "MATERIAL"; s.display.shading.show_cavity = True
s.render.resolution_x, s.render.resolution_y = 900, 600
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.clip_start = 0.01
for n, p, a, l in (("lado", (1.5, -0.08, 0.3), (0, -0.09, 0.2), 60), ("frente", (0.22, 0.75, 0.36), (0, 0.22, 0.31), 95), ("tres", (0.75, 0.95, 0.5), (0, 0.0, 0.2), 50), ("atras", (0.6, -1.1, 0.5), (0, -0.05, 0.2), 50)):
    cam.location = p; cam.data.lens = l
    cam.rotation_euler = (Vector(a) - Vector(p)).to_track_quat("-Z", "Y").to_euler()
    s.render.filepath = RAIZ + "pruebas/capturas/fase4/g_%s.jpg" % n
    s.render.image_settings.file_format = "JPEG"
    bpy.ops.render.render(write_still=True)
