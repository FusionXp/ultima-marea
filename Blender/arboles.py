import bpy
import bmesh
import numpy as np
import os
import random

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.join(aqui, "..", "Assets", "Arboles")
os.makedirs(salida, exist_ok=True)

# objetivo de triangulos por tipo de material: (lod0, lod1)
OBJETIVO = {"hojas": (160000, 24000), "ramas": (16000, 3500), "tronco": (7000, 1500)}


def tipo_de(nombre):
    n = nombre.lower()
    if "leaves" in n or "leaf" in n:
        return "hojas"
    if "branch" in n:
        return "ramas"
    return "tronco"


def triangulos(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def islas(me):
    nv = len(me.vertices)
    ne = len(me.edges)
    aristas = np.zeros(ne * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", aristas)
    aristas = aristas.reshape(-1, 2)
    etiqueta = np.arange(nv, dtype=np.int64)
    for _ in range(200):
        a = etiqueta[aristas[:, 0]]
        b = etiqueta[aristas[:, 1]]
        m = np.minimum(a, b)
        antes = etiqueta.copy()
        np.minimum.at(etiqueta, aristas[:, 0], m)
        np.minimum.at(etiqueta, aristas[:, 1], m)
        etiqueta = etiqueta[etiqueta]
        if np.array_equal(antes, etiqueta):
            break
    return etiqueta


def reducir_hojas(o, objetivo, semilla):
    me = o.data
    tris = triangulos(o)
    if tris <= objetivo:
        return
    fraccion = objetivo / float(tris)
    etiqueta = islas(me)
    nv = len(me.vertices)
    co = np.zeros(nv * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    unicas, inverso = np.unique(etiqueta, return_inverse=True)
    rng = np.random.default_rng(semilla)
    quedar = rng.random(len(unicas)) < fraccion
    cuenta = np.bincount(inverso)
    centro = np.zeros((len(unicas), 3))
    for k in range(3):
        centro[:, k] = np.bincount(inverso, weights=co[:, k]) / np.maximum(cuenta, 1)
    escala = min(2.6, 0.9 / np.sqrt(fraccion))
    co = centro[inverso] + (co - centro[inverso]) * escala
    me.vertices.foreach_set("co", co.reshape(-1))
    np_poly = len(me.polygons)
    primero = np.zeros(np_poly, dtype=np.int64)
    inicio = np.zeros(np_poly, dtype=np.int64)
    me.polygons.foreach_get("loop_start", inicio)
    lazos = np.zeros(len(me.loops), dtype=np.int64)
    me.loops.foreach_get("vertex_index", lazos)
    primero = lazos[inicio]
    borrar = ~quedar[inverso[primero]]
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    caras = [bm.faces[i] for i in np.nonzero(borrar)[0]]
    bmesh.ops.delete(bm, geom=caras, context="FACES")
    bm.to_mesh(me)
    bm.free()
    me.update()


def reducir_solido(o, objetivo):
    tris = triangulos(o)
    if tris <= objetivo:
        return
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    m = o.modifiers.new("dec", "DECIMATE")
    m.ratio = max(0.002, objetivo / float(tris))
    m.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="dec")


def preparar(nombre):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ruta = os.path.join(aqui, "..", "Assets", "PH", nombre, nombre + ".fbx")
    bpy.ops.import_scene.fbx(filepath=ruta)
    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in mallas:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in mallas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = mallas[0]
    if len(mallas) > 1:
        bpy.ops.object.join()
    unido = bpy.context.active_object
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.separate(type="MATERIAL")
    bpy.ops.object.mode_set(mode="OBJECT")
    partes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    finales = []
    for o in partes:
        mat = o.data.materials[o.active_material_index].name if len(o.data.materials) > 0 else "x"
        for i, s in enumerate(o.material_slots):
            if s.material is not None and len([p for p in o.data.polygons if p.material_index == i]) > 0:
                mat = s.material.name
        tipo = tipo_de(mat)
        antes = triangulos(o)
        lod1 = o.copy()
        lod1.data = o.data.copy()
        bpy.context.scene.collection.objects.link(lod1)
        if tipo == "hojas":
            reducir_hojas(o, OBJETIVO[tipo][0], 1)
            reducir_hojas(lod1, OBJETIVO[tipo][1], 2)
        else:
            reducir_solido(o, OBJETIVO[tipo][0])
            reducir_solido(lod1, OBJETIVO[tipo][1])
        o.name = nombre + "_" + tipo + "_LOD0"
        lod1.name = nombre + "_" + tipo + "_LOD1"
        print(nombre, tipo, mat, antes, "->", triangulos(o), triangulos(lod1))
        finales += [o, lod1]
    bpy.ops.object.select_all(action="DESELECT")
    for o in finales:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(salida, nombre + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", object_types={"MESH"})
    print("EXPORTADO", nombre)


for n in ["island_tree_01", "island_tree_02", "island_tree_03", "tree_small_02"]:
    preparar(n)
print("LISTO")
