# Saca de los FBX originales cada arbol con dos piezas: Tronco y Copa.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "../..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import bpy, os, sys
from mathutils import Vector

ORIGEN = ORIGINAL + "Assets/"
SALIDA = RAIZ + "modelos/arboles/"

ARBOLES = [
    # nombre, archivo, alto final en metros
    ("palmera_alta", "Resources/Palmeras/palmera_alta.fbx", 9.5),
    ("palmera_curva", "Resources/Palmeras/palmera_curva.fbx", 7.5),
    ("palmera_media", "Resources/Palmeras/palmera_media.fbx", 6.2),
    ("palmera_baja", "Resources/Palmeras/palmera_baja.fbx", 4.4),
    ("arbol_grande", "Arboles/island_tree_01.fbx", 8.5),
    ("arbol_chico", "Arboles/tree_small_02.fbx", 6.0),
    ("arbol_ancho", "Arboles/island_tree_02.fbx", 9.0),
    ("arbol_torcido", "Arboles/island_tree_03.fbx", 6.0),
    ("pachira", "PH/pachira_aquatica_01/pachira_aquatica_01.fbx", 4.6),
]


def limites(objetos):
    p = [o.matrix_world @ Vector(c) for o in objetos for c in o.bound_box]
    return min(v.z for v in p), max(v.z for v in p)


def solo_materiales(obj, nombre, palabras, quedarse):
    copia = obj.copy()
    copia.data = obj.data.copy()
    copia.name = nombre
    bpy.context.collection.objects.link(copia)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(copia.data)
    mats = [m.name.lower() for m in copia.data.materials]
    borrar = [f for f in bm.faces if any(p in mats[f.material_index] for p in palabras) != quedarse]
    bmesh.ops.delete(bm, geom=borrar, context="FACES")
    bm.to_mesh(copia.data)
    bm.free()
    return copia


def unir(objetos, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos) > 1:
        bpy.ops.object.join()
    objetos[0].name = nombre
    objetos[0].data.name = nombre
    return objetos[0]


def limpiar_materiales(obj):
    usados = sorted({p.material_index for p in obj.data.polygons})
    mats = [obj.data.materials[i] for i in usados]
    nuevo = {v: i for i, v in enumerate(usados)}
    indices = [nuevo[p.material_index] for p in obj.data.polygons]
    obj.data.materials.clear()
    for m in mats:
        obj.data.materials.append(m)
    obj.data.polygons.foreach_set("material_index", indices)


def hojas_simples(obj, agrandar, una_de=1):
    """Cambia cada hoja (24 caras) por un solo rectangulo con la misma foto. De lejos basta una de cada tantas."""
    m = obj.data
    padre = list(range(len(m.vertices)))

    def raiz(a):
        while padre[a] != a:
            padre[a] = padre[padre[a]]
            a = padre[a]
        return a

    for e in m.edges:
        padre[raiz(e.vertices[0])] = raiz(e.vertices[1])
    uv = {}
    for l in m.loops:
        uv[l.vertex_index] = m.uv_layers[0].data[l.index].uv.copy()
    grupos = {}
    for i in uv:
        grupos.setdefault(raiz(i), []).append(i)
    puntos, uvs, caras = [], [], []
    for g in list(grupos.values())[::una_de]:
        us, vs = [uv[i].x for i in g], [uv[i].y for i in g]
        esquinas = [(min(us), min(vs)), (max(us), min(vs)), (max(us), max(vs)), (min(us), max(vs))]
        elegidos = [min(g, key=lambda i: (uv[i].x - a) ** 2 + (uv[i].y - b) ** 2) for a, b in esquinas]
        medio = sum((m.vertices[i].co for i in elegidos), Vector()) / 4
        n = len(puntos)
        for i in elegidos:
            puntos.append(medio + (m.vertices[i].co - medio) * agrandar)
            uvs.append(uv[i])
        caras.append((n, n + 1, n + 2, n + 3))
    nueva = bpy.data.meshes.new("hojas")
    nueva.from_pydata(puntos, [], caras)
    capa = nueva.uv_layers.new(name=m.uv_layers[0].name)
    for l in nueva.loops:
        capa.data[l.index].uv = uvs[l.vertex_index]
    nueva.materials.append(m.materials[0])
    nueva.shade_smooth()
    obj.data = nueva


def quedarse_con(*utiles):
    for o in list(bpy.data.objects):
        if o not in utiles:
            bpy.data.objects.remove(o)


def convertir(nombre, archivo, alto):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ORIGEN + archivo)
    mallas = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in mallas:
        o.parent = None
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    abajo, arriba = limites(mallas)
    escala = alto / (arriba - abajo)

    lejos = None
    if "palmera" in nombre:
        tronco = solo_materiales(mallas[0], "Tronco", ["tronco"], True)
        copa = solo_materiales(mallas[0], "Copa", ["tronco"], False)
        bpy.data.objects.remove(mallas[0])
        capas = tronco.data.uv_layers
        print("   capas uv", [u.name for u in capas])
    elif nombre == "pachira":
        tronco = bpy.data.objects["pachira_aquatica_01_bark_d"]
        copa = bpy.data.objects["pachira_aquatica_01_leaves_d"]
        tronco.name, copa.name = "Tronco", "Copa"
        lejos = copa.copy()
        lejos.data = copa.data.copy()
        lejos.name = "CopaLejos"
        bpy.context.collection.objects.link(lejos)
        for o, parte in ((copa, 0.35), (lejos, 0.08)):
            m = o.modifiers.new("Reducir", "DECIMATE")
            m.ratio = parte
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.modifier_apply(modifier=m.name)
        quedarse_con(tronco, copa, lejos)
        abajo, arriba = limites([tronco, copa])
        escala = alto / (arriba - abajo)
    else:
        por = {o.name: o for o in mallas}
        base = archivo.split("/")[-1][:-4]
        tronco = unir([por[base + "_tronco_LOD0"]], "Tronco")
        lejos = por[base + "_hojas_LOD0"].copy()
        lejos.name = "CopaLejos"
        bpy.context.collection.objects.link(lejos)
        hojas_simples(por[base + "_hojas_LOD0"], 1.35)
        hojas_simples(lejos, 2.1, 3)
        copa = unir([por[base + "_ramas_LOD0"], por[base + "_hojas_LOD0"]], "Copa")
        quedarse_con(tronco, copa, lejos)

    zona = [v.co for v in tronco.data.vertices if abajo + 0.3 / escala < v.co.z < abajo + 0.9 / escala]
    centro = sum(zona, Vector()) / len(zona)
    partes = [o for o in (tronco, copa, lejos) if o]
    for o in partes:
        for v in o.data.vertices:
            v.co = Vector(((v.co.x - centro.x) * escala, (v.co.y - centro.y) * escala, (v.co.z - abajo) * escala - 0.12))
        limpiar_materiales(o)

    for o in partes:
        o.data.calc_loop_triangles()
        print("  ", nombre, o.name, len(o.data.loop_triangles), [m.name for m in o.data.materials])
    os.makedirs(SALIDA, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=SALIDA + nombre + ".glb", export_format="GLB", export_image_format="NONE",
                              export_animations=False, export_tangents=True)


pedidos = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for a in ARBOLES:
    if not pedidos or a[0] in pedidos:
        convertir(*a)
