import bpy
import bmesh
import math
import os
import random

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Resources", "Fauna")
os.makedirs(salida, exist_ok=True)
random.seed(11)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(nombre, color):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
        m.diffuse_color = color
    return m


def poner(o, m):
    o.data.materials.clear()
    o.data.materials.append(m)
    for p in o.data.polygons:
        p.use_smooth = True


def esfera(nombre, pos, escala, m, seg=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=1, location=pos)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = escala
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    poner(o, m)
    return o


def cono(nombre, pos, r1, r2, alto, m, rot):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=r1, radius2=r2, depth=alto, location=pos, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    poner(o, m)
    return o


def cilindro(nombre, a, b, r, m):
    import mathutils
    va = mathutils.Vector(a)
    vb = mathutils.Vector(b)
    d = vb - va
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=r, depth=d.length, location=(va + vb) / 2)
    o = bpy.context.active_object
    o.name = nombre
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = d.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    poner(o, m)
    return o


def unir(lista, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in lista:
        o.select_set(True)
    bpy.context.view_layer.objects.active = lista[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = nombre
    return o


def origen(o, pos):
    bpy.context.scene.cursor.location = pos
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = (0, 0, 0)


def exportar(nombre):
    bpy.ops.object.select_all(action="SELECT")
    ruta = os.path.join(salida, nombre + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"MESH", "EMPTY"})
    print("EXPORTADO", ruta)


def ala(nombre, lado, blanco, gris, negro):
    verts = []
    caras = []
    puntos = [(0.0, 0.07), (0.15, 0.09), (0.3, 0.07), (0.45, 0.03), (0.58, -0.02), (0.66, -0.07)]
    atras = [(0.0, -0.08), (0.15, -0.1), (0.3, -0.11), (0.45, -0.1), (0.58, -0.09), (0.66, -0.08)]
    for i in range(len(puntos)):
        x = puntos[i][0] * lado
        z = 0.03 * math.sin(i / 5 * math.pi)
        verts.append((x, puntos[i][1], z))
        verts.append((x, atras[i][1], z - 0.005))
    for i in range(len(puntos) - 1):
        a = i * 2
        caras.append((a, a + 2, a + 3, a + 1) if lado > 0 else (a, a + 1, a + 3, a + 2))
    me = bpy.data.meshes.new(nombre)
    me.from_pydata(verts, [], caras)
    me.update()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(gris)
    o.data.materials.append(negro)
    for p in o.data.polygons:
        p.material_index = 1 if p.index >= 3 else 0
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    s = o.modifiers.new("s", "SOLIDIFY")
    s.thickness = 0.012
    bpy.ops.object.modifier_apply(modifier="s")
    o.location = (0.05 * lado, 0.03, 0.03)
    return o


def gaviota():
    limpiar()
    blanco = mat("GaviotaBlanco", (0.95, 0.95, 0.93, 1))
    gris = mat("GaviotaGris", (0.62, 0.66, 0.7, 1))
    negro = mat("GaviotaNegro", (0.05, 0.05, 0.05, 1))
    pico = mat("GaviotaPico", (0.95, 0.75, 0.15, 1))
    raiz = bpy.data.objects.new("Gaviota", None)
    bpy.context.scene.collection.objects.link(raiz)
    piezas = [esfera("Cuerpo", (0, 0, 0), (0.075, 0.2, 0.075), blanco, 20)]
    piezas.append(esfera("Lomo", (0, -0.02, 0.025), (0.065, 0.16, 0.05), gris, 16))
    piezas.append(esfera("Cabeza", (0, 0.2, 0.05), (0.05, 0.06, 0.05), blanco, 16))
    piezas.append(cono("Pico", (0, 0.275, 0.04), 0.014, 0.003, 0.07, pico, (-math.pi / 2, 0, 0)))
    piezas.append(cono("Cola", (0, -0.22, 0.01), 0.05, 0.01, 0.12, gris, (math.pi / 2, 0, 0)))
    for lado in [-1, 1]:
        piezas.append(esfera("Ojo", (lado * 0.038, 0.225, 0.065), (0.008, 0.008, 0.008), negro, 8))
    cuerpo = unir(piezas, "Cuerpo")
    cuerpo.parent = raiz
    for lado, nombre in [(-1, "AlaI"), (1, "AlaD")]:
        a = ala(nombre, lado, blanco, gris, negro)
        a.parent = raiz
    for lado in [-1, 1]:
        p = cilindro("Pata", (lado * 0.025, -0.02, -0.06), (lado * 0.03, -0.03, -0.14), 0.006, pico)
        p.parent = raiz
    exportar("gaviota")


def cangrejo():
    limpiar()
    rojo = mat("CangrejoRojo", (0.78, 0.27, 0.08, 1))
    claro = mat("CangrejoClaro", (0.95, 0.65, 0.4, 1))
    negro = mat("CangrejoOjo", (0.02, 0.02, 0.02, 1))
    raiz = bpy.data.objects.new("Cangrejo", None)
    bpy.context.scene.collection.objects.link(raiz)
    caparazon = esfera("Caparazon", (0, 0, 0.06), (0.11, 0.08, 0.035), rojo, 24)
    panza = esfera("Panza", (0, 0, 0.045), (0.1, 0.07, 0.02), claro, 16)
    piezas = [caparazon, panza]
    for lado in [-1, 1]:
        piezas.append(cilindro("Tallo", (lado * 0.03, 0.06, 0.08), (lado * 0.035, 0.075, 0.115), 0.005, rojo))
        piezas.append(esfera("Ojo", (lado * 0.035, 0.075, 0.12), (0.011, 0.011, 0.011), negro, 8))
    cuerpo = unir(piezas, "Cuerpo")
    cuerpo.parent = raiz
    for lado, nombre in [(-1, "PinzaI"), (1, "PinzaD")]:
        brazo = cilindro("Brazo", (lado * 0.08, 0.04, 0.05), (lado * 0.12, 0.11, 0.06), 0.012, rojo)
        mano = esfera("Mano", (lado * 0.125, 0.14, 0.06), (0.028, 0.04, 0.02), rojo, 12)
        dedo = cono("Dedo", (lado * 0.115, 0.185, 0.06), 0.01, 0.002, 0.05, claro, (-math.pi / 2, 0, 0))
        p = unir([brazo, mano, dedo], nombre)
        origen(p, (lado * 0.08, 0.04, 0.05))
        p.parent = raiz
    for k in range(4):
        for lado in [-1, 1]:
            y = 0.03 - k * 0.025
            a = (lado * 0.09, y, 0.05)
            b = (lado * 0.16, y - 0.01, 0.07)
            c = (lado * 0.2, y - 0.02, 0.0)
            s1 = cilindro("Seg", a, b, 0.007, rojo)
            s2 = cilindro("Seg", b, c, 0.006, rojo)
            pata = unir([s1, s2], "Pata%d" % (k * 2 + (0 if lado < 0 else 1)))
            origen(pata, a)
            pata.parent = raiz
    exportar("cangrejo")


def cueva():
    limpiar()
    roca = mat("cliff_side", (0.45, 0.42, 0.38, 1))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=1, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = "Cueva"
    o.scale = (14, 11, 8)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    tex = bpy.data.textures.new("ruido", "VORONOI")
    tex.noise_scale = 4.0
    d = o.modifiers.new("d", "DISPLACE")
    d.texture = tex
    d.strength = 2.2
    d.texture_coords = "GLOBAL"
    bpy.ops.object.modifier_apply(modifier="d")
    tex2 = bpy.data.textures.new("ruido2", "CLOUDS")
    tex2.noise_scale = 1.2
    d = o.modifiers.new("d2", "DISPLACE")
    d.texture = tex2
    d.strength = 0.7
    d.texture_coords = "GLOBAL"
    bpy.ops.object.modifier_apply(modifier="d2")
    poner(o, roca)

    cortes = []
    for i in range(6):
        t = i / 5
        y = -16 + t * 17
        x = math.sin(t * 2.2) * 2.0
        r = 2.4 + (2.4 if i == 5 else 0) + random.uniform(-0.2, 0.3)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=r, location=(x, y, 1.9 + (0.8 if i == 5 else 0)))
        c = bpy.context.active_object
        c.scale = (1.0, 1.4, 0.9)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        poner(c, roca)
        cortes.append(c)
    tubo = unir(cortes, "Tubo")
    rem = tubo.modifiers.new("r", "REMESH")
    rem.mode = "VOXEL"
    rem.voxel_size = 0.35
    bpy.context.view_layer.objects.active = tubo
    bpy.ops.object.modifier_apply(modifier="r")
    b = o.modifiers.new("b", "BOOLEAN")
    b.operation = "DIFFERENCE"
    b.object = tubo
    b.solver = "EXACT"
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier="b")
    bpy.data.objects.remove(tubo, do_unlink=True)

    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co
            if ax == 0:
                u, v = p.y, p.z
            elif ax == 1:
                u, v = p.x, p.z
            else:
                u, v = p.x, p.y
            l[uv].uv = (u / 5.0, v / 5.0)
    bm.to_mesh(o.data)
    bm.free()
    for p in o.data.polygons:
        p.use_smooth = False
    e = bpy.data.objects.new("PuntoDentro", None)
    e.location = (math.sin(2.2) * 2.0, 1.0, 1.0)
    bpy.context.scene.collection.objects.link(e)
    e2 = bpy.data.objects.new("PuntoEntrada", None)
    e2.location = (0, -12.0, 0.5)
    bpy.context.scene.collection.objects.link(e2)
    exportar("cueva")


gaviota()
cangrejo()
cueva()
print("LISTO")
