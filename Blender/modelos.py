import bpy
import bmesh
import math
import random
import os

raiz = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Modelos")
os.makedirs(raiz, exist_ok=True)


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(nombre):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
    return m


def poner_mat(o, nombre):
    o.data.materials.clear()
    o.data.materials.append(mat(nombre))


def suavizar(o, niveles=2):
    bpy.context.view_layer.objects.active = o
    m = o.modifiers.new("sub", "SUBSURF")
    m.levels = niveles
    m.render_levels = niveles
    bpy.ops.object.modifier_apply(modifier="sub")
    for p in o.data.polygons:
        p.use_smooth = True


def esfera(nombre, pos, escala, material, segmentos=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segmentos, ring_count=segmentos // 2, radius=1, location=pos)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = escala
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    poner_mat(o, material)
    return o


def caja(nombre, pos, escala, material):
    bpy.ops.mesh.primitive_cube_add(size=2, location=pos)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = escala
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    poner_mat(o, material)
    return o


def cilindro(nombre, pos, radio, alto, material, rot=(0, 0, 0), lados=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=alto, location=pos, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    poner_mat(o, material)
    return o


def unir(objetos, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = nombre
    return o


def exportar(nombre):
    bpy.ops.object.select_all(action="SELECT")
    ruta = os.path.join(raiz, nombre + ".fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
    print("EXPORTADO", ruta)


def casco_barco():
    largo = 11.0
    secciones = 24
    verts = []
    caras = []
    perfil = 9
    for i in range(secciones + 1):
        t = i / secciones
        y = -largo / 2 + t * largo
        ancho = 1.9 * math.sin(math.pi * min(1.0, 0.15 + t * 0.95)) ** 0.6
        if t > 0.8:
            ancho = ancho * (1 - (t - 0.8) * 3.2)
        ancho = max(ancho, 0.05)
        alto_borda = 1.3 + 0.5 * max(0, t - 0.6) ** 2 * 4
        fondo = -1.1 + 0.6 * abs(t - 0.45) ** 2
        for j in range(perfil + 1):
            a = j / perfil
            ang = math.pi * a
            x = -math.cos(ang) * ancho
            z = fondo + (alto_borda - fondo) * (1 - math.sin(ang) ** 1.5) if False else fondo * math.sin(ang) + alto_borda * (1 - math.sin(ang))
            verts.append((x, -y, z))
    for i in range(secciones):
        for j in range(perfil):
            a = i * (perfil + 1) + j
            b = a + perfil + 1
            caras.append((a, b, b + 1, a + 1))
    m = bpy.data.meshes.new("Casco")
    m.from_pydata(verts, [], caras)
    m.update()
    o = bpy.data.objects.new("Casco", m)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    solid = o.modifiers.new("s", "SOLIDIFY")
    solid.thickness = 0.08
    bpy.ops.object.modifier_apply(modifier="s")
    poner_mat(o, "Casco")
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def barco():
    limpiar()
    partes = [casco_barco()]
    partes.append(caja("Cubierta", (0, 0.3, 1.0), (1.75, 4.9, 0.06), "Madera"))
    partes.append(caja("Franja", (0, 0, 1.05), (1.92, 5.2, 0.05), "Franja"))
    partes.append(caja("Cabina", (0, 1.2, 2.0), (1.1, 1.5, 0.95), "Cabina"))
    partes.append(caja("Techo", (0, 1.15, 3.0), (1.25, 1.75, 0.08), "Franja"))
    for x in [-1.12, 1.12]:
        for y in [0.7, 1.7]:
            partes.append(caja("Ventana", (x, y, 2.3), (0.03, 0.35, 0.3), "Ventana"))
    partes.append(caja("VentanaFrente", (0, -0.32, 2.3), (0.8, 0.03, 0.3), "Ventana"))
    partes.append(cilindro("Mastil", (0, 1.4, 5.0), 0.07, 4.2, "Metal"))
    partes.append(cilindro("Antena", (0.5, 1.8, 3.8), 0.02, 1.6, "Metal"))
    partes.append(esfera("Faro", (0, 1.4, 7.15), (0.16, 0.16, 0.16), "Ventana", 12))
    partes.append(cilindro("Grua", (0, 3.3, 2.2), 0.06, 2.6, "Metal", rot=(0.6, 0, 0)))
    bpy.ops.mesh.primitive_torus_add(major_radius=0.3, minor_radius=0.07, location=(1.13, -1.5, 1.6), rotation=(0, math.pi / 2, 0))
    s = bpy.context.active_object
    poner_mat(s, "Salvavidas")
    partes.append(s)
    for i in range(4):
        partes.append(caja("Caja", (random.uniform(-0.8, 0.8), 3.2 + i * 0.4, 1.3), (0.3, 0.25, 0.25), "Madera"))
    unir(partes, "Gaviota")
    exportar("gaviota")


def gato():
    limpiar()
    raiz_g = bpy.data.objects.new("Gato", None)
    bpy.context.scene.collection.objects.link(raiz_g)

    cuerpo = esfera("Cuerpo", (0, 0, 0), (0.15, 0.27, 0.14), "Gato_Naranja", 20)
    pecho = esfera("Pecho", (0, -0.15, -0.03), (0.11, 0.12, 0.11), "Gato_Blanco", 14)
    cuerpo = unir([cuerpo, pecho], "Cuerpo")
    suavizar(cuerpo, 1)
    cuerpo.location = (0, 0, 0.26)
    cuerpo.parent = raiz_g

    craneo = esfera("Cabeza", (0, 0, 0), (0.12, 0.11, 0.1), "Gato_Naranja", 20)
    mejillas = esfera("Mejillas", (0, -0.06, -0.035), (0.1, 0.06, 0.055), "Gato_Naranja", 14)
    hocico = esfera("Hocico", (0, -0.1, -0.04), (0.05, 0.04, 0.035), "Gato_Blanco", 12)
    nariz = esfera("Nariz", (0, -0.135, -0.02), (0.014, 0.01, 0.01), "Gato_Nariz", 8)
    piezas = [craneo, mejillas, hocico, nariz]
    for lado in [-1, 1]:
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.045, depth=0.08, location=(lado * 0.065, 0.0, 0.1), rotation=(0.2, lado * 0.25, 0))
        oreja = bpy.context.active_object
        poner_mat(oreja, "Gato_Naranja")
        piezas.append(oreja)
        ojo = esfera("Ojo", (lado * 0.045, -0.09, 0.02), (0.022, 0.012, 0.022), "Gato_Ojo", 10)
        piezas.append(ojo)
        for k in range(3):
            bpy.ops.mesh.primitive_cylinder_add(vertices=4, radius=0.0012, depth=0.12, location=(lado * 0.07, -0.125, -0.035 + k * 0.012), rotation=(0, math.pi / 2, lado * (0.15 - k * 0.12)))
            b = bpy.context.active_object
            poner_mat(b, "Gato_Blanco")
            piezas.append(b)
    cabeza = unir(piezas, "Cabeza")
    cabeza.location = (0, -0.28, 0.4)
    cabeza.parent = raiz_g

    puntos = []
    for i in range(10):
        t = i / 9
        puntos.append((0, t * 0.12, t * 0.32 - 0.1 * t * t + 0.04 * math.sin(t * 3)))
    piezas = []
    for i in range(len(puntos) - 1):
        a = puntos[i]
        b = puntos[i + 1]
        medio = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2)
        largo = math.dist(a, b)
        ang = math.atan2(b[1] - a[1], b[2] - a[2])
        r = 0.028 * (1 - i / 12)
        piezas.append(cilindro("Cola", medio, r, largo * 1.15, "Gato_Naranja", rot=(-ang, 0, 0), lados=10))
    cola = unir(piezas, "Cola")
    for p in cola.data.polygons:
        p.use_smooth = True
    cola.location = (0, 0.25, 0.3)
    cola.parent = raiz_g

    lugares = [(-0.08, -0.17), (0.08, -0.17), (-0.08, 0.17), (0.08, 0.17)]
    for i, l in enumerate(lugares):
        pierna = cilindro("Pierna", (0, 0, -0.11), 0.032, 0.22, "Gato_Naranja", lados=10)
        pie = esfera("Pie", (0, -0.01, -0.22), (0.038, 0.045, 0.025), "Gato_Blanco", 10)
        pata = unir([pierna, pie], "Pata" + str(i))
        for p in pata.data.polygons:
            p.use_smooth = True
        pata.location = (l[0], l[1], 0.24)
        pata.parent = raiz_g

    bpy.ops.object.select_all(action="SELECT")
    ruta = os.path.join(raiz, "gato.fbx")
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", object_types={"EMPTY", "MESH"})
    print("EXPORTADO", ruta)


def hojas_en(verts, caras, uvs, centro, radio, cantidad):
    for i in range(cantidad):
        d = [random.gauss(0, 1) for k in range(3)]
        l = math.sqrt(sum(x * x for x in d)) or 1
        d = [x / l for x in d]
        d[2] = abs(d[2]) * 0.6 + 0.1
        p = [centro[k] + d[k] * radio * random.uniform(0.5, 1.0) for k in range(3)]
        tam = random.uniform(0.35, 0.6)
        a = random.uniform(0, math.pi * 2)
        ux = [math.cos(a), math.sin(a), 0]
        uy = [-math.sin(a) * 0.7, math.cos(a) * 0.7, random.uniform(-0.6, 0.2)]
        n0 = len(verts)
        for sx, sy in [(-0.5, 0), (0.5, 0), (0.5, 1), (-0.5, 1)]:
            verts.append([p[k] + ux[k] * sx * tam * 0.6 + uy[k] * sy * tam for k in range(3)])
            uvs.append([sx + 0.5, sy])
        caras.append([n0, n0 + 1, n0 + 2, n0 + 3])


def arbol(nombre, alto, semilla):
    limpiar()
    random.seed(semilla)
    verts = []
    caras = []
    uvs = []
    mats = []
    lados = 10
    tramos = 14
    curva = random.uniform(-0.6, 0.6)
    eje = []
    for i in range(tramos + 1):
        t = i / tramos
        eje.append((curva * t * t, curva * 0.5 * t * t, t * alto))
    for i, c in enumerate(eje):
        t = i / tramos
        r = 0.18 + 0.22 * (1 - t) + 0.35 * max(0, 1 - t * 8) ** 2
        for j in range(lados + 1):
            a = j / lados * math.pi * 2
            raiz_aleta = 1 + 0.6 * max(0, 1 - t * 6) * abs(math.sin(a * 2.5))
            verts.append([c[0] + math.cos(a) * r * raiz_aleta, c[1] + math.sin(a) * r * raiz_aleta, c[2]])
            uvs.append([j / lados * 2, t * alto / 2])
    for i in range(tramos):
        for j in range(lados):
            a = i * (lados + 1) + j
            b = a + lados + 1
            caras.append([a, a + 1, b + 1, b])
            mats.append(0)

    puntas = [eje[-1]]
    n_ramas = random.randint(5, 7)
    for r in range(n_ramas):
        t = random.uniform(0.55, 0.92)
        base = eje[int(t * tramos)]
        ang = r / n_ramas * math.pi * 2 + random.uniform(-0.3, 0.3)
        largo = random.uniform(2.5, 4.5)
        sube = random.uniform(0.5, 1.0)
        fin = [base[0] + math.cos(ang) * largo, base[1] + math.sin(ang) * largo, base[2] + largo * sube]
        n0 = len(verts)
        rr = 0.12
        for k, p in enumerate([base, fin]):
            rad = rr if k == 0 else rr * 0.35
            for j in range(7):
                a = j / 6 * math.pi * 2
                verts.append([p[0] + math.cos(a) * rad * -math.sin(ang), p[1] + math.cos(a) * rad * math.cos(ang), p[2] + math.sin(a) * rad])
                uvs.append([j / 6, k * 2])
        for j in range(6):
            caras.append([n0 + j, n0 + j + 1, n0 + 7 + j + 1, n0 + 7 + j])
            mats.append(0)
        puntas.append(fin)
        medio = [(base[k] + fin[k]) / 2 for k in range(3)]
        puntas.append([medio[0], medio[1], medio[2] + 0.6])

    for p in puntas:
        n_antes = len(caras)
        hojas_en(verts, caras, uvs, p, random.uniform(1.4, 2.2), 70)
        for k in range(len(caras) - n_antes):
            mats.append(1)

    malla = bpy.data.meshes.new(nombre)
    malla.from_pydata(verts, [], caras)
    malla.update()
    capa = malla.uv_layers.new(name="UV")
    for poly in malla.polygons:
        for li in poly.loop_indices:
            capa.data[li].uv = uvs[malla.loops[li].vertex_index]
    malla.materials.append(mat("Arbol_Tronco"))
    malla.materials.append(mat("Arbol_Hojas"))
    for i, poly in enumerate(malla.polygons):
        poly.material_index = mats[i]
        poly.use_smooth = True
    o = bpy.data.objects.new(nombre, malla)
    bpy.context.scene.collection.objects.link(o)
    exportar(nombre)


random.seed(5)
barco()
gato()
arbol("arbol_selva_1", 12.0, 3)
arbol("arbol_selva_2", 9.5, 8)
arbol("arbol_selva_3", 14.0, 15)
print("LISTO")
