# Hace fotos de los brazos en un momento de cada animacion.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy, sys, math
from mathutils import Vector, Matrix
P = RAIZ
args = sys.argv[sys.argv.index("--") + 1:]
salida = args[0]
bpy.ops.wm.open_mainfile(filepath=P + "herramientas/blender/brazos.blend")
rig, malla = bpy.data.objects["Esqueleto"], bpy.data.objects["Brazos"]
mat = bpy.data.materials.new("vista")
malla.data.materials.clear()
malla.data.materials.append(mat)
mat.use_nodes = True
nt = mat.node_tree
bsdf = [n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"][0]
im = nt.nodes.new("ShaderNodeTexImage")
im.image = bpy.data.images.load(ORIGINAL + "Assets/Resources/Personaje/Nico/nico_piel.png")
nt.links.new(im.outputs[0], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.55
bpy.ops.import_scene.gltf(filepath=P + "modelos/objetos/hacha.glb")
hacha = [o for o in bpy.context.selected_objects if o.type == "MESH"][0]
hacha.parent = None
m2 = bpy.data.materials.new("h"); m2.use_nodes = True
im2 = m2.node_tree.nodes.new("ShaderNodeTexImage"); im2.image = bpy.data.images.load(P + "texturas/hacha_color.jpg")
m2.node_tree.links.new(im2.outputs[0], [n for n in m2.node_tree.nodes if n.type == "BSDF_PRINCIPLED"][0].inputs["Base Color"])
hacha.data.materials.clear(); hacha.data.materials.append(m2)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"
sc.render.resolution_x, sc.render.resolution_y = 800, 450
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.45, 0.55, 0.65, 1)
s = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); s.data.energy = 3; s.rotation_euler = (0.7, 0.3, 0.4)
sc.collection.objects.link(s)
c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(c); sc.camera = c
c.data.sensor_fit = "VERTICAL"; c.data.angle = math.radians(70); c.data.clip_start = 0.02
AGARRE = 0.085
for i, a in enumerate(args[1:]):
    accion, t, vista = a.split("@")
    rig.animation_data.action = bpy.data.actions[accion]
    lado = "r" if accion.startswith("der") else "l"
    sc.frame_set(int(float(t) * 60))
    bpy.context.view_layer.update()
    pb = rig.pose.bones["herramienta_" + lado]
    hacha.hide_render = "hacha" not in accion and "golpe" not in accion and "sacar" not in accion and "antorcha" not in accion
    # mango (Z del hacha) sobre Y del hueso, filo (-Y) sobre Z del hueso
    giro = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0))).to_4x4()
    hacha.matrix_world = pb.matrix @ giro @ Matrix.Translation((0, 0, -AGARRE))
    if vista == "ojo":
        c.matrix_world = Matrix.Rotation(math.pi / 2, 4, "X"); c.data.angle = math.radians(70)
    else:
        g = pb.head
        x, y, z = {"palma": (-0.32, 0.02, 0.05), "dorso": (0.3, 0.1, 0.1), "frente": (-0.08, 0.34, 0.05), "arriba": (0, 0.05, 0.36), "abajo": (-0.2, 0.15, -0.25)}[vista]
        if lado == "l": x = -x
        p = g + Vector((x, y, z))
        c.matrix_world = Matrix.Translation(p) @ (g - p).to_track_quat("-Z", "Y").to_matrix().to_4x4(); c.data.angle = math.radians(42)
    sc.render.filepath = "%s/b%02d.png" % (salida, i)
    bpy.ops.render.render(write_still=True)
