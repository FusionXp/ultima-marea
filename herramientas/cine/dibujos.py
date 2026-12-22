# Personajes y cosas que salen en varias tomas. Cada una se dibuja alrededor del cero.
from acuarela import *

NEGRO = {"tinta": 0.9}
IMPERMEABLE = {"ambar": 0.85, "siena": 0.25, "sepia": 0.22}
CAMISA = {"indigo": 0.55, "payne": 0.30}
PIEL = {"siena": 0.26, "rosa": 0.16, "sepia": 0.10}
MADERA = {"sepia": 0.75, "siena": 0.25}


# ---------------- Bigotes ----------------
def gato_cara(h, V, orejas=1.0, ojos=1.0, asusta=0.0, dado=None, sombra=0.0):
    """De frente. orejas 1 arriba, 0 pegadas. ojos 1 abiertos."""
    e = V.e
    naranja = {"siena": 0.88, "ambar": 0.12}
    for s in (-1, 1):
        alta = np.array([(-98, -34), (-118, -104), (-108, -168), (-70, -132), (-28, -84)], float)
        baja = np.array([(-96, -22), (-150, -58), (-178, -66), (-130, -88), (-52, -80)], float)
        o = (alta * orejas + baja * (1 - orejas)) * (s * -1 if s > 0 else 1, 1)
        o[:, 0] = np.abs(o[:, 0]) * s
        mo = h.forma(V(curva(o, 60)), naranja, 3.2 * e, dado=dado)
        dentro = o * (0.86, 0.80) + (s * -8, -20)
        h.lavar("rosa", h.temblar(poligono(list(map(tuple, V(curva(dentro[:-1], 40)))))) * mo, 0.34, semilla=3, tiembla=0)
    cabeza = cerrada([(-104, 14), (-104, -36), (-66, -80), (0, -92), (66, -80), (104, -36), (104, 14), (84, 60), (40, 92), (0, 100), (-40, 92), (-84, 60)])
    m = h.forma(V(cabeza), naranja, 3.6 * e, semilla=2, dado=dado)
    # hocico, barbilla y frente en papel limpio
    blanco = poligono(*[list(map(tuple, V(p))) for p in (redondo(-26, 48, 36, 30), redondo(26, 48, 36, 30), redondo(0, 78, 34, 22), cerrada([(-9, -40), (0, -74), (9, -40), (14, 20), (-14, 20)]))])
    h.quitar(h.temblar(blanco, 1.0) * m, 0.93)
    h.lavar("payne", blanco * m, 0.05 + sombra * 0.2)
    rayas = []
    for s in (-1, 1):
        rayas += [[(s * 14, -88), (s * 20, -64), (s * 17, -44)], [(s * 38, -84), (s * 42, -62), (s * 38, -46)], [(s * 60, -74), (s * 60, -58), (s * 54, -48)],
            [(s * 102, -8), (s * 82, -2), (s * 70, 4)], [(s * 101, 16), (s * 82, 18), (s * 70, 20)], [(s * 90, 44), (s * 76, 40), (s * 66, 38)]]
    im = lienzo()
    d = ImageDraw.Draw(im)
    dado = dado or np.random.default_rng(5)
    for r in rayas:
        pincel(d, V(curva(r, 24)), 11 * e, dado, 0.0)
    raya = h.temblar(a_mapa(im), 1.0)
    h.p["siena"] += raya * 0.75
    h.p["sepia"] += raya * 0.75
    lineas = []
    for s in (-1, 1):
        alto = (17 + 7 * asusta) * ojos
        ojo = [(s * 20, 2), (s * 30, -4 - alto), (s * 52, -8 - alto), (s * 72, -8), (s * 58, 4 + alto * 0.55), (s * 34, 6 + alto * 0.5)]
        if ojos > 0.15:
            mo = poligono(list(map(tuple, V(cerrada(ojo)))))
            h.quitar(mo, 1.0)
            h.lavar("ambar", mo, 0.75, semilla=4, tiembla=0.4)
            h.lavar("verde", mo, 0.30, semilla=5, tiembla=0.4)
            pupila = poligono(list(map(tuple, V(redondo(s * 46, -5, 5.5 + 12 * asusta, 17 * ojos + 4 * asusta)))))
            h.p["tinta"] += pupila * mo * 1.3
            h.quitar(poligono(list(map(tuple, V(redondo(s * 46 - 6, -13, 4.6, 4.6))))), 1.0)
        lineas.append((V(cerrada(ojo)), 4.4 * e))
    nariz = [(-13, 24), (0, 21), (13, 24), (4, 36), (-4, 36)]
    h.forma(V(cerrada(nariz)), {"rosa": 0.75, "siena": 0.2}, 2.4 * e, dado=dado)
    lineas += [(V([(0, 36), (0, 47)]), 2.6 * e), (V(curva([(0, 47), (-13, 58 - 7 * asusta), (-30, 54 + 11 * asusta)], 20)), 2.8 * e), (V(curva([(0, 47), (13, 58 - 7 * asusta), (30, 54 + 11 * asusta)], 20)), 2.8 * e)]
    h.trazos(lineas, dado, 0.02)
    bigotes = [(V(curva([(s * 40, 46 + k * 9), (s * 100, 34 + k * 17), (s * 168, 30 + k * 30 + asusta * 8)], 30)), 1.9 * e) for s in (-1, 1) for k in (0, 1, 2)]
    h.trazos(bigotes, dado, 0.0, True, 0.95, blanco=True)
    h.trazos([(p + (0, 1.6 * e), w * 0.45) for p, w in bigotes], dado, 0.25, True, 0.5)


def gato_agachado(h, V, dado=None, **cara):
    """Hecho bolita: lomo, patas blancas y cola enrollada, con la cara al frente."""
    e = V.e
    naranja = {"siena": 0.88, "ambar": 0.10}
    cola = curva([(150, 120), (228, 132), (258, 172), (206, 196), (110, 190), (40, 186)], 60)
    im = lienzo()
    pincel(ImageDraw.Draw(im), V(cola), 40 * e, np.random.default_rng(1), 0, False)
    mc = a_mapa(im)
    h.quitar(mc, 0.97)
    h.lavar("siena", mc, 0.95, tiembla=0)
    lomo = cerrada([(-168, 178), (-176, 90), (-128, 10), (-40, -26), (60, -20), (150, 34), (186, 110), (176, 182), (0, 196)])
    h.forma(V(lomo), naranja, 3.6 * e, semilla=1, dado=dado)
    im = lienzo()
    d = ImageDraw.Draw(im)
    g = np.random.default_rng(4)
    for x in (-150, -118, 118, 146, 168):
        s = 1 if x > 0 else -1
        pincel(d, V(curva([(x, 30 + abs(x) * 0.3), (x + s * 10, 96), (x - s * 4, 150)], 24)), 13 * e, g, 0)
    for k in range(4):
        x, y = cola[14 + k * 11]
        pincel(d, V([(x - 5, y - 17), (x, y), (x + 5, y + 17)]), 12 * e, g, 0)
    r = a_mapa(im)
    h.p["siena"] += r * 0.7
    h.p["sepia"] += r * 0.75
    borde = mc * np.clip(1.2 - borroso(mc, 2.2) * 1.15, 0, 1)
    h.tinta(np.clip(borde * 2, 0, 1), 0.8)
    pecho = cerrada([(-58, 80), (0, 70), (58, 80), (50, 150), (0, 176), (-50, 150)])
    h.forma(V(pecho), {"payne": 0.10}, 0)
    for s in (-1, 1):
        h.forma(V(redondo(s * 48, 180, 40, 21)), {"payne": 0.08}, 3.0 * e, dado=dado)
        h.trazos([(V([(s * 48 + k, 178), (s * 48 + k * 1.1, 197)]), 2.0 * e) for k in (-13, 0, 13)], dado)
    gato_cara(h, Vista(*V([(0, 22)])[0], e, math.atan2(V.n, V.c)), dado=dado, **cara)


def gato_sentado(h, V, color=None, linea=2.4, cola=0.0, dado=None, rayas=True):
    """De espaldas."""
    color = color or {"siena": 0.85, "ambar": 0.12}
    e = V.e
    rabo = curva([(30, -8), (78, -4), (104, -34 - 20 * cola), (92, -74 - 30 * cola)], 40)
    im = lienzo()
    pincel(ImageDraw.Draw(im), V(rabo), 15 * e, np.random.default_rng(1), 0, False)
    mc = a_mapa(im)
    h.quitar(mc, 0.96)
    for p, c in color.items():
        h.lavar(p, mc, c, tiembla=0)
    cuerpo = cerrada([(-46, 0), (-56, -34), (-44, -78), (-27, -112), (0, -122), (27, -112), (44, -78), (56, -34), (46, 0), (0, 6)])
    h.forma(V(cuerpo), color, linea * e, dado=dado)
    orejas = [[(-31, -140), (-33, -180), (-7, -156)], [(31, -140), (33, -180), (7, -156)]]
    h.forma([V(o) for o in orejas], color, linea * e, dado=dado)
    h.forma(V(redondo(0, -136, 34, 28)), color, linea * e, dado=dado)
    if rayas:
        im = lienzo()
        d = ImageDraw.Draw(im)
        g = np.random.default_rng(8)
        for y in (-100, -78, -56, -34):
            for s in (-1, 1):
                pincel(d, V(curva([(s * 5, y - 5), (s * 22, y), (s * 40, y + 10)], 16)), 6.5 * e, g, 0)
        for x in (-12, 0, 12):
            pincel(d, V([(x, -160), (x, -146)]), 5 * e, g, 0)
        r = a_mapa(im)
        h.p["siena"] += r * 0.6
        h.p["sepia"] += r * 0.7


# ---------------- Nico ----------------
def pelo(h, V, puntos, dado=None, carga=1.0):
    e = V.e
    m = h.temblar(poligono(list(map(tuple, V(cerrada(puntos))))), 1.6)
    h.quitar(m, 0.97)
    h.lavar("tinta", m, carga * 0.75, borde=0.4, tiembla=0)
    h.lavar("indigo", m, 0.35, tiembla=0)
    return m


def nico_espalda(h, V, ropa=IMPERMEABLE, dado=None, manos=((-262, 100), (262, 100)), gorro=True):
    """De espaldas y de pie, del pecho para arriba, con los brazos abiertos hacia el timon."""
    e = V.e
    dado = dado or np.random.default_rng(3)
    for s, (mx, my) in zip((-1, 1), manos):
        brazo = [(s * 118, -20), (s * 196, 36), (s * 226, 120), (mx - s * 26, my + 42), (mx + s * 4, my + 4), (mx - s * 34, my - 26), (s * 196, 74), (s * 150, 170)]
        h.forma(V(cerrada(brazo)), ropa, 3.4 * e, semilla=2, dado=dado)
        h.forma(V(redondo(mx, my - 4, 25, 21)), PIEL, 2.8 * e, dado=dado)
        h.trazos([(V([(mx - 12 + k * 9, my - 20), (mx - 13 + k * 9, my + 2)]), 1.8 * e) for k in range(4)], dado)
    tronco = cerrada([(-60, -72), (-126, -44), (-158, 30), (-166, 200), (-176, 460), (176, 460), (166, 200), (158, 30), (126, -44), (60, -72), (0, -58)])
    h.forma(V(tronco), ropa, 3.8 * e, dado=dado)
    pliegues = [(V(curva([(-96, -20), (-70, 90), (-92, 240), (-80, 400)], 40)), 2.4 * e), (V(curva([(88, -10), (66, 120), (84, 260), (70, 420)], 40)), 2.4 * e), (V(curva([(0, -20), (4, 160), (-3, 420)], 40)), 1.8 * e), (V(curva([(-120, 10), (-60, 34), (10, 26)], 30)), 2.0 * e)]
    h.trazos(pliegues, dado, 0.35, True)
    h.lavar("sepia", poligono(list(map(tuple, V(cerrada([(-166, 20), (-90, 60), (-112, 440), (-180, 460)]))))), 0.30, semilla=4)
    if gorro:
        capucha = cerrada([(-94, -52), (-70, -96), (0, -86), (70, -96), (94, -52), (56, -14), (0, 2), (-56, -14)])
        h.forma(V(capucha), ropa, 3.4 * e, semilla=3, dado=dado)
        h.trazos([(V(curva([(-70, -46), (0, -26), (70, -46)], 30)), 2.6 * e)], dado, 0.2, True)
    else:
        h.forma(V([(-26, -110), (26, -110), (34, -56), (-34, -56)]), PIEL, 0)
    h.forma([V(redondo(-73, -168, 13, 21)), V(redondo(73, -168, 13, 21))], PIEL, 2.4 * e, dado=dado)
    mata = [(-70, -120), (-80, -176), (-64, -232), (-18, -262), (34, -258), (72, -224), (80, -170), (68, -118), (40, -92), (22, -104), (4, -86), (-16, -104), (-36, -90)]
    pelo(h, V, mata, dado)
    brillos = [(V(curva([(-46 + 26 * k, -236 + abs(k - 2) * 8), (-54 + 28 * k, -180), (-46 + 24 * k, -124)], 24)), 2.6 * e) for k in range(5)]
    h.trazos(brillos, dado, 0.3, True, 0.42, blanco=True)


def figura(alto=1.0, brazos=0.0):
    """Persona de pie de espaldas, solo la silueta. Mide 180 de alto, con los pies en el cero."""
    s = []
    s.append(redondo(0, -163, 12.5, 16))
    s.append(cerrada([(-7, -150), (-26, -140), (-29, -104), (-23, -82), (-22, -40), (-18, -2), (-5, -2), (-3, -44), (0, -74), (3, -44), (5, -2), (18, -2), (22, -40), (23, -82), (29, -104), (26, -140), (7, -150)]))
    for l in (-1, 1):
        s.append(cerrada([(l * 23, -138), (l * (33 + brazos * 8), -110), (l * (35 + brazos * 16), -76), (l * (30 + brazos * 16), -74), (l * 24, -106)]))
    return s


# ---------------- palmera ----------------
def hoja_palma(V, largo, cae, dado):
    """Devuelve las tiras de una hoja y su nervio."""
    n = 26
    s = np.linspace(0, 1, n)
    x = largo * (s - 0.16 * s ** 3)
    y = -largo * 0.34 * np.sin(s * 2.0) * (1 - cae * 0.5) + cae * largo * 0.62 * s ** 2.2
    eje = np.stack([x, y], -1)
    dir_ = np.gradient(eje, axis=0)
    dir_ /= np.linalg.norm(dir_, axis=1)[:, None]
    nor = np.stack([-dir_[:, 1], dir_[:, 0]], -1)
    tiras = []
    for lado in (-1, 1):
        for i in range(2, n - 1):
            l = largo * 0.30 * math.sin(math.pi * min(1, s[i] * 0.9 + 0.12)) * dado.uniform(0.8, 1.1)
            punta = eje[i] + dir_[i] * l * 0.75 + nor[i] * lado * l * 0.62 + (0, l * 0.30)
            w = dir_[i] * largo * 0.014
            tiras.append(V(np.array([eje[i] - w, (eje[i] + punta) / 2 + nor[i] * lado * 3 - w, punta, eje[i] + w])))
    return tiras, V(eje)


def palmera(h, V, alto=520, tuerce=60, dado=None, colores=None, tronco=None, linea=2.6, hojas=11):
    dado = dado or np.random.default_rng(2)
    colores = colores or {"hoja": 0.75, "verde": 0.25}
    tronco = tronco or {"sepia": 0.42, "ocre": 0.25}
    s = np.linspace(0, 1, 30)
    cx, cy = tuerce * s ** 1.8, -alto * s
    w = 20 - 9 * s
    w[0:3] += (9, 5, 2)
    izq, der = np.stack([cx - w, cy], -1), np.stack([cx + w, cy], -1)
    copa = (cx[-1], cy[-1])
    centro = V([copa])[0]
    orden = list(range(hojas))
    dado.shuffle(orden)
    ang = np.linspace(-0.05, 1.05, hojas)

    def ramo(cuales, carga):
        tiras, nervios = [], []
        for k in cuales:
            lado = 1 if ang[k] > 0.5 else -1
            q = abs(ang[k] - 0.5) * 2
            giro = lado * V.s * (-1.0 + 1.15 * q) + math.atan2(V.n, V.c)
            f, e = hoja_palma(Vista(*centro, V.e, giro, lado * V.s), alto * dado.uniform(0.40, 0.50), 0.35 + 0.65 * q, dado)
            tiras += f
            nervios.append((e, linea * V.e))
        h.forma(tiras, {p: c * carga for p, c in colores.items()}, 0, borde=0.5, tiembla=0.4, quita=0.9)
        finas = [(f[[0, 2]], linea * 0.36 * V.e) for f in tiras[::2]] if linea * V.e > 1.6 else []
        h.trazos(nervios + finas, dado, 0.12, True, 0.9)

    n = hojas // 4
    ramo(orden[:n], 1.25)
    ramo(orden[n:2 * n], 1.1)
    h.forma(V(np.vstack([izq, der[::-1]])), tronco, linea * V.e, dado=dado)
    h.trazos([(V(curva([izq[i], (cx[i], cy[i] + 5), der[i]], 10)), linea * 0.6 * V.e) for i in range(2, 29)], dado, 0.35, True)
    ramo(orden[2 * n:3 * n], 0.95)
    ramo(orden[3 * n:], 0.8)
    h.forma([V(redondo(copa[0] + q, copa[1] + 14 + abs(q) * 0.2, 11, 12)) for q in (-15, 4, 19)], {"sepia": 0.95}, linea * 0.8 * V.e, dado=dado)


# ---------------- faro ----------------
def faro(h, V, luz=0.0, dado=None, linea=2.6, sombra=0.0):
    """Torre de ladrillo con franjas. La base esta en el cero y mide unos 560."""
    e = V.e
    a = lambda y: 62 - 24 * (y / 430)
    franjas = [(0, 95), (95, 185), (185, 270), (270, 350), (350, 430)]
    h.forma(V([(-74, 6), (74, 6), (70, -16), (-70, -16)]), {"sepia": 0.6, "payne": 0.3}, linea * e, dado=dado)
    for i, (y0, y1) in enumerate(franjas):
        color = {"ocre": 0.35, "sepia": 0.22} if i % 2 == 0 else {"rojo": 0.75, "siena": 0.35}
        h.forma(V([(-a(y0), -y0 - 12), (a(y0), -y0 - 12), (a(y1), -y1 - 12), (-a(y1), -y1 - 12)]), color, linea * 0.7 * e, semilla=i, dado=dado)
    h.lavar("payne", poligono(list(map(tuple, V([(-62, -12), (-8, -12), (-6, -442), (-38, -442)])))), 0.40 + sombra, semilla=3, tiembla=0.5, borde=0.3)
    h.forma(V([(-20, -12), (-20, -52), (0, -66), (20, -52), (20, -12)]), {"sepia": 0.9, "tinta": 0.3}, linea * 0.8 * e, dado=dado)
    h.forma([V([(-9, y), (9, y), (9, y - 28), (-9, y - 28)]) for y in (-210, -340)], {"payne": 1.2}, linea * 0.7 * e, dado=dado)
    h.forma(V([(-58, -440), (58, -440), (64, -454), (-64, -454)]), {"payne": 0.9, "rojo": 0.4}, linea * e, dado=dado)
    vidrio = h.forma(V([(-34, -454), (34, -454), (34, -512), (-34, -512)]), {"payne": 0.55 * (1 - luz)} if luz < 0.5 else {"ambar": 0.35}, linea * e, dado=dado)
    h.trazos([(V([(x, -454), (x, -512)]), linea * 0.7 * e) for x in (-17, 0, 17)] + [(V([(-34, -482), (34, -482)]), linea * 0.5 * e)], dado)
    h.trazos([(V([(-66, -482), (66, -482)]), linea * 0.6 * e), (V([(-66, -468), (66, -468)]), linea * 0.4 * e)] + [(V([(x, -454), (x, -482)]), linea * 0.5 * e) for x in range(-66, 67, 22)], dado)
    h.forma(V(np.vstack([[(-44, -512)], curva([(-44, -512), (-26, -540), (0, -556), (26, -540), (44, -512)], 24)])), {"rojo": 0.95, "payne": 0.45}, linea * e, dado=dado)
    h.trazos([(V([(0, -556), (0, -596)]), linea * 0.8 * e)], dado)
    return V([(0, -483)])[0]
