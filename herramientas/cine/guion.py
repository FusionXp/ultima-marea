# Las 18 tomas de los cuatro videos. Cada funcion pinta su toma en el segundo t.

from dibujos import *
from toma import pulso

AZAR = np.random.default_rng


def letrero(h, texto, x, y, alto, giro=0.0, carga=0.95, pigmento=None):
    """Texto pintado. Sin pigmento es papel limpio."""
    f = ImageFont.truetype(os.path.join(AQUI, "../../interfaz/Kalam-Regular.ttf"), int(alto))
    im = Image.new("L", (int(f.getlength(texto)) + 40, int(alto * 1.8)), 0)
    ImageDraw.Draw(im).text((20, 0), texto, font=f, fill=255)
    im = im.rotate(-math.degrees(giro), expand=True, resample=Image.BICUBIC)
    todo = Image.new("L", (AN, AL), 0)
    todo.paste(im, (int(x - im.size[0] / 2), int(y - im.size[1] / 2)))
    m = np.asarray(todo, np.float32) / 255
    if pigmento:
        h.p[pigmento] += m * carga
    else:
        h.quitar(m, carga)


def cielo_claro(h, arriba, abajo, nubes=0.5, semilla=31, horizonte=700):
    """Cielo de dia o de tarde: dos aguadas que se juntan y nubes de papel sin pintar."""
    k = np.clip(YY / horizonte, 0, 1)
    n = 0.75 * ruido(semilla, 240, caida=3.2, estira=(2.2, 0.55)) + 0.25 * ruido(semilla + 1, 50, caida=2.6, estira=(2.0, 0.7))
    nube_ = escalon(0.25, 1.15, n + 0.25) * nubes
    for p, c in arriba.items():
        h.lavar(p, (1 - k) ** 0.9 * (1 - nube_) + 0.02, c, 0.3, semilla=1, tiembla=0)
    for p, c in abajo.items():
        h.lavar(p, k ** 1.3 * (1 - 0.6 * nube_), c, 0.3, semilla=2, tiembla=0)
    return nube_


def mar_quieto(h, y0, cargas, dado, destello=None, lineas=60, hasta=AL):
    """Mar en calma hasta el horizonte: bandas que se ensanchan al acercarse."""
    m = escalon(y0 - 1.2, y0 + 1.2, YY) * (YY < hasta)
    h.quitar(m, 0.97)
    k = np.clip((YY - y0) / (AL - y0), 0, 1)
    fila = tomar(ruido(24, 60, caida=2.6, estira=(5.0, 0.8)), XX * (1 - 0.55 * k) + 300 * k, np.clip((YY - y0) / (0.35 + 1.6 * k) + 60, 0, AL - 2))
    for i, (p, c) in enumerate(cargas.items()):
        h.lavar(p, m * np.clip(0.72 + 0.34 * fila + 0.3 * k, 0.08, 2), c, 0.4, semilla=i, tiembla=0)
    if destello:
        x, ancho = destello
        g = np.exp(-((XX - x) / (ancho * (0.5 + 1.6 * k))) ** 2) * m
        h.quitar(escalon(-0.3, 0.7, fila + 0.8 * g) * g, 0.85)
    tr = []
    for _ in range(lineas):
        q = dado.random() ** 1.7
        y = y0 + 4 + q * (AL - y0)
        l = 30 + 260 * q
        x = dado.uniform(-50, AN)
        tr.append((curva([(x, y), (x + l * 0.3, y - 4 * q), (x + l * 0.7, y + 4 * q), (x + l, y)], 20), 0.9 + 1.6 * q))
    h.trazos(tr, dado, 0.45, True, 0.75)


def gaviotas(h, lugares, dado):
    tr = []
    for x, y, e, *ala in lugares:
        a = 1.0 + 1.1 * ala[0] if ala else 1.0
        tr.append((curva([(x - 22 * e, y - 5 * e * a), (x - 10 * e, y - 11 * e * (0.5 + 0.5 * a)), (x, y), (x + 10 * e, y - 12 * e * (0.5 + 0.5 * a)), (x + 22 * e, y - 4 * e * a)], 24), 2.6 * e + 0.6))
    h.trazos(tr, dado, 0.0, True)


# ==================== TORMENTA ====================
LEJOS = [
    (560, 12, 210, 40, 0.4, 0.60, 30),
    (612, 26, 380, 70, 2.0, 0.80, 60),
    (735, 52, 720, 120, 4.1, 1.00, 0),
    (890, 84, 1250, 210, 1.1, 1.30, 0),
]


def t1(t):
    """El Gaviota, diminuto, en medio de la noche."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(100 + h.d // 3)
    rayo = destello(t, (0.9, 0.9, 0.30), (1.25, 0.7, 0.35), (3.7, 1.0, 0.4))
    pintar_cielo(h, t, 0.12, 1.1)
    # un relampago dentro de las nubes, muy lejos
    h.quitar(np.clip(brillo(1480, 250, 300, 1.7) * (1 + 0.5 * ruido(13, 210, caida=3.0, estira=(2.3, 0.62))), 0, 1), 0.15 + 0.65 * rayo)
    pintar_ola(h, 0, t, dado, 0, LEJOS)
    pintar_barco(h, t, dado, 0.1, cx=700 + 9 * t, E=0.62, capas=LEJOS, giro=-0.05 + 0.05 * math.sin(1.7 * t), golpe=0.7)
    pintar_ola(h, 2, t, dado, 0, LEJOS)
    pintar_ola(h, 3, t, dado, 0, LEJOS)
    lejos = np.clip(np.hypot((XX - 690) / 1.7, YY - 560) / 520, 0, 1) ** 1.4
    h.oscurecer(lejos * (1 - 0.8 * rayo * brillo(1480, 230, 330, 1.6)), 0.72 - 0.25 * rayo)
    pintar_lluvia(h, AZAR(5000 + h.d), 0.1)
    return h.ver()


VIDRIOS = [
    [(-800, -390), (-800, 20), (-430, 20), (-430, -400)],
    [(-370, -400), (-370, 20), (370, 20), (370, -400)],
    [(430, -400), (430, 20), (800, 20), (800, -390)],
]


def destello(t, *golpes):
    """Luz del relampago. Cada golpe: cuando, fuerza y cuanto tarda en apagarse."""
    return min(1.0, max(pulso(t, *g) for g in golpes))


def llaves(t, *puntos):
    """Valor suave entre puntos (tiempo, valor)."""
    for (a, x), (b, y) in zip(puntos, puntos[1:]):
        if t < b:
            return x + (y - x) * suave(a, b, t)
    return puntos[-1][1]


def cabina_quieta(h, V):
    dado = AZAR(20 + h.v)
    hueco = poligono(*[list(map(tuple, V(v))) for v in VIDRIOS])
    pared = 1 - hueco
    h.quitar(pared, 0.98)
    h.lavar("sepia", pared, 0.62, semilla=1, tiembla=0.4)
    h.lavar("siena", pared, 0.24, semilla=2, tiembla=0.4)
    h.lavar("payne", pared, 0.35, semilla=3, tiembla=0.4)
    tr = []
    for y in list(range(-560, -400, 46)) + [70, 116]:
        tr.append((V(curva([(-1050, y), (-300, y + dado.normal(0, 2)), (300, y + dado.normal(0, 2)), (1050, y)], 60)), 1.7))
    for v in VIDRIOS:
        c = np.mean(v, 0)
        ancho = [tuple(c + (np.array(p) - c) * (1 + 26 / abs(p[0] - c[0]), 1 + 26 / abs(p[1] - c[1]))) for p in v]
        tr += [(V(v + [v[0]]), 4.2), (V(ancho + [ancho[0]]), 2.4)]
        for p in ancho:
            tr.append((V([(p[0] - np.sign(p[0] - c[0]) * 12, p[1] - np.sign(p[1] - c[1]) * 12), (p[0] - np.sign(p[0] - c[0]) * 9, p[1] - np.sign(p[1] - c[1]) * 9)]), 5))
    h.trazos(tr, dado, 0.12)
    h.forma(V([(-1100, 96), (1100, 96), (1100, 240), (-1100, 250)]), {"sepia": 0.85, "siena": 0.35, "payne": 0.25}, 4.0, semilla=5, dado=dado)
    h.forma(V([(-1100, 240), (1100, 230), (1100, 760), (-1100, 760)]), {"sepia": 0.95, "payne": 0.7}, 3.0, semilla=6, dado=dado)
    for x, r in ((-560, 46), (-440, 34)):
        h.forma(V(redondo(x, 168, r)), {"ambar": 0.30, "ocre": 0.15}, 4.0, dado=dado)
        h.trazos([(V([(x + r * 0.78 * math.cos(q), 168 + r * 0.78 * math.sin(q)), (x + r * 0.92 * math.cos(q), 168 + r * 0.92 * math.sin(q))]), 1.6) for q in np.linspace(2.4, 7.0, 9)], dado)
    h.forma(V([(520, 118), (760, 118), (760, 222), (520, 222)]), {"payne": 1.0, "hoja": 0.2}, 4.0, dado=dado)
    h.forma(V([(540, 134), (650, 134), (650, 176), (540, 176)]), {"ambar": 0.7}, 2.6, dado=dado)
    h.forma([V(redondo(690, 156, 14)), V(redondo(730, 156, 14))], {"ocre": 0.4}, 2.4, dado=dado)
    return hueco


def cabina(h, t, giro, dado, farol=0.25, quieta=True):
    """La cabina por dentro, con huecos en las ventanas. Devuelve su vista y el lugar del farol."""
    V = Vista(960, 540, 1.10, giro)
    hueco = h.calco("cabina %.3f" % giro, lambda o: cabina_quieta(o, V), quieta)
    # gotas que escurren por el vidrio
    im, fijo = lienzo(), AZAR(31)
    d = ImageDraw.Draw(im)
    for _ in range(120):
        x, y, l = fijo.uniform(-800, 800), fijo.uniform(-400, 0), fijo.uniform(20, 120)
        y = -400 + (y + 400 + 150 * t * fijo.uniform(0.4, 1.4)) % 400
        pincel(d, V(curva([(x, y), (x + 5, y + l * 0.4), (x - 3, y + l * 0.7), (x + 1, min(20, y + l))], 14)), fijo.uniform(1.2, 3.2), AZAR(int(l * 9)), 0, True)
    h.quitar(a_mapa(im) * hueco, 0.75)
    # limpiaparabrisas y agujas
    a = 0.1 + 0.8 * math.sin(t * 5.2)
    x = -260
    tr = [(V([(x, 20), (x + 330 * math.sin(a), 20 - 330 * math.cos(a))]), 5.5), (V([(x + 120 * math.sin(a), 20 - 120 * math.cos(a)), (x + 350 * math.sin(a), 20 - 350 * math.cos(a))]), 9)]
    for x, r in ((-560, 46), (-440, 34)):
        q = -1.2 + 0.5 * math.sin(t * 3.1 + x) + 0.2 * math.sin(t * 11)
        tr.append((V([(x, 168), (x + r * 0.7 * math.cos(q), 168 + r * 0.7 * math.sin(q))]), 3.0))
    h.trazos(tr, dado)
    # farol colgado
    gancho = V([(560, -560)])[0]
    F = Vista(gancho[0], gancho[1] + 40, 1.45, farol)
    h.trazos([(F([(0, -80), (0, 150)]), 3.4)], dado)
    h.forma(F([(-30, 150), (30, 150), (22, 128), (-22, 128)]), {"payne": 1.2}, 3.2, dado=dado)
    h.forma(F([(-26, 150), (26, 150), (32, 226), (-32, 226)]), {"ambar": 0.45}, 3.0, dado=dado)
    h.quitar(brillo(*F([(0, 192)])[0], 20), 1.0)
    h.forma(F([(-38, 226), (38, 226), (34, 246), (-34, 246)]), {"payne": 1.2}, 3.2, dado=dado)
    h.trazos([(F([(x, 150), (x * 1.2, 226)]), 2.0) for x in (-26, 0, 26)], dado)
    return V, F([(0, 192)])[0], hueco


def timon(h, V, r, giro, dado, grueso=30):
    e = V.e
    madera = {"siena": 0.60, "sepia": 0.55}
    for i in range(8):
        a = giro + i * math.tau / 8
        u, n = np.array([math.cos(a), math.sin(a)]), np.array([-math.sin(a), math.cos(a)])
        palo = [u * r * k + n * w for k, w in ((0.14, 9), (0.55, 13), (0.92, 9), (1.10, 9), (1.20, 15), (1.32, 12), (1.36, 0), (1.32, -12), (1.20, -15), (1.10, -9), (0.92, -9), (0.55, -13), (0.14, -9))]
        h.forma(V(palo), madera, 3.2 * e, semilla=i % 3, dado=dado)
    aro = poligono(list(map(tuple, V(redondo(0, 0, r + grueso, n=90))))) - poligono(list(map(tuple, V(redondo(0, 0, r - grueso, n=90)))))
    aro = np.clip(aro, 0, 1)
    h.quitar(aro, 0.97)
    for p, c in madera.items():
        h.lavar(p, aro, c * 1.1, semilla=4, tiembla=0)
    h.trazos([(V(redondo(0, 0, q, n=90)), w * e) for q, w in ((r + grueso, 4), (r - grueso, 4), (r + grueso * 0.35, 1.6), (r - grueso * 0.4, 1.4))], dado, 0.1)
    h.forma(V(redondo(0, 0, r * 0.20)), {"ocre": 0.6, "sepia": 0.4}, 4 * e, dado=dado)
    h.forma(V(redondo(0, 0, r * 0.09)), {"ambar": 0.6, "sepia": 0.6}, 3 * e, dado=dado)


def penumbra(h, luces, cuanto, piso=0.0):
    """Oscuridad de la cabina: solo se salva lo que alumbran las luces (x, y, radio, fuerza)."""
    m = np.ones((AL, AN), np.float32)
    for x, y, r, f in luces:
        m *= 1 - np.clip(brillo(x, y, r) * f, 0, 1)
        h.p["ambar"] += brillo(x, y, r * 0.75) * 0.30 * f
    h.oscurecer(m + piso, cuanto)


def t2(t):
    """Nico al timon, de espaldas. Lluvia en los vidrios y el farol que se mece."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(200 + h.v)
    rayo = destello(t, (2.3, 1.0, 0.22), (2.62, 0.7, 0.35))
    pintar_cielo(h, t, 0.15 + 0.55 * rayo)
    pintar_rayo(h, rayo, 1560, 470, 8)
    b = 34 * math.sin(1.25 * t)
    capas = [(470 + b * 0.6, 18, 330, 60, 0.4, 0.6, 0), (540 + b, 40, 620, 120, 2.0, 1.0, 0)]
    pintar_ola(h, 0, t, dado, 0.2, capas)
    pintar_ola(h, 1, t, dado, 0.2, capas)
    V, foco, hueco = cabina(h, t, -0.055, dado, farol=0.24 * math.sin(1.25 * t + 0.8))
    vaiven = math.sin(1.25 * t + 0.5)
    timon(h, Vista(930, 850, 1.0, 0), 330, 0.2 + 0.10 * vaiven, dado)
    nico_espalda(h, Vista(930 + 9 * vaiven, 640 + 4 * math.sin(2.3 * t), 1.15, -0.02 + 0.022 * vaiven), dado=dado, manos=((-272, 60 - 14 * vaiven), (272, 40 + 14 * vaiven)))
    penumbra(h, [(*foco, 760, 0.95), (960, 420, 620, 0.55 + 0.35 * rayo)], 0.80 - 0.25 * rayo)
    return h.ver()


def bajo_el_banco(h):
    dado = AZAR(300 + h.v)
    todo = np.ones((AL, AN), np.float32)
    h.lavar("sepia", todo, 0.80, semilla=1)
    h.lavar("payne", todo, 0.55, semilla=2)
    h.forma([(-20, 790), (1940, 760), (1940, 1100), (-20, 1100)], {"sepia": 0.55, "siena": 0.30}, 3, semilla=3, dado=dado)
    h.trazos([([(960 + (x - 960) * 0.62, 776), (960 + (x - 960) * 1.5, 1100)], 2.4) for x in range(-300, 2300, 170)], dado, 0.15)
    h.trazos([(curva([(-10, y), (600, y - 7), (1300, y - 12), (1930, y - 20)], 50), 2.2) for y in (430, 520, 610, 700)], dado, 0.3)
    h.forma(cerrada([(120, 985), (420, 930), (900, 965), (1130, 1010), (820, 1060), (330, 1055)]), {"indigo": 0.55, "verde": 0.15}, 2.0, dado=dado)
    for x in (250, 1610):
        h.forma([(x - 46, 330), (x + 46, 330), (x + 40, 860), (x - 40, 862)], {"sepia": 0.85, "siena": 0.35}, 4, semilla=x % 5, dado=dado)
        h.trazos([(curva([(x + q, 350), (x + q + 5, 600), (x + q - 2, 850)], 30), 1.6) for q in (-20, 4, 24)], dado, 0.4, True)
    h.forma([(60, 250), (1850, 215), (1850, 335), (60, 372)], {"siena": 0.45, "sepia": 0.70}, 4.6, semilla=4, dado=dado)
    h.trazos([(curva([(70, y + 32), (700, y + 20 + dado.normal(0, 3)), (1300, y + 10), (1845, y)], 60), 1.7) for y in (240, 262, 290, 312)], dado, 0.35, True)


def t3(t):
    """Bigotes escondido debajo del banco."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(310 + h.v)
    h.calco("banco", bajo_el_banco)
    luz = 430 + 150 * math.sin(1.25 * t)
    h.quitar(brillo(luz, 985, 90, 2.6) * escalon(930, 965, YY), 0.7)
    h.p["ambar"] += brillo(luz, 985, 120, 2.4) * 0.5
    rayo = destello(t, (2.7, 1.0, 0.25), (3.0, 0.7, 0.4))
    susto = suave(2.75, 2.95, t)
    tiembla = AZAR(h.d).normal(0, 0.8 + 1.4 * susto, 2)
    ojos = llaves(t, (0, 1), (1.45, 1), (1.55, 0.05), (1.62, 0.05), (1.75, 1), (2.75, 1), (2.85, 1.12), (9, 1.12))
    gato_agachado(h, Vista(1010 + tiembla[0], 600 + 12 * susto + tiembla[1] * 0.5, 1.42, 0.02 - 0.03 * susto), dado, orejas=0.14 * (1 - susto), ojos=ojos, asusta=0.70 + 0.30 * susto)
    # la taza de lata rueda de un lado a otro
    rueda = math.sin(1.25 * t - 0.6)
    T = Vista(560 + 130 * rueda, 900 + 8 * rueda, 1.0, 1.3 + 2.4 * rueda)
    h.forma(T([(-38, -48), (38, -48), (34, 44), (-34, 44)]), {"payne": 0.45, "turquesa": 0.25}, 3.6, dado=dado)
    h.forma(T(redondo(0, -48, 38, 12)), {"payne": 1.0}, 3.0, dado=dado)
    h.trazos([(T(curva([(36, -28), (66, -20), (64, 18), (35, 24)], 20)), 6)], dado)
    penumbra(h, [(luz, 620, 560, 0.75), (1010, 660, 400, 0.95)], 1.0 - 0.3 * rayo)
    return h.ver()


def radio_quieta(h, R):
    dado = AZAR(400 + h.v)
    todo = np.ones((AL, AN), np.float32)
    h.lavar("sepia", todo, 0.62, semilla=1)
    h.lavar("siena", todo, 0.28, semilla=2)
    h.trazos([(curva([(-10, y), (700, y + 5), (1300, y - 3), (1930, y + 4)], 60), 2.4) for y in range(70, 800, 118)], dado, 0.2)
    M = Vista(330, 330, 1.0, -0.06)
    h.forma(M([(-210, -190), (210, -190), (204, 190), (-206, 196)]), {"ocre": 0.28}, 2.6, dado=dado)
    h.forma(M(cerrada([(-70, -40), (-10, -80), (70, -50), (90, 20), (20, 70), (-60, 40)])), {"ocre": 0.4, "hoja": 0.2}, 2.4, dado=dado)
    for q in (22, 46):
        h.trazos([(M(cerrada([(-70 - q, -40), (-10, -80 - q), (70 + q, -50 - q * 0.5), (90 + q, 20), (20, 70 + q), (-60 - q, 40 + q * 0.5)])), 1.2)], dado, 0.4)
    h.trazos([(M([(a, b), (a + 30, b + 30)]), 5) for a, b in ((44, -150), (118, 100))] + [(M([(a + 30, b), (a, b + 30)]), 5) for a, b in ((44, -150), (118, 100))], dado, 0)
    h.forma(M(redondo(0, -178, 9)), {"rojo": 1.2}, 2, dado=dado)
    h.forma([(-20, 716), (1940, 702), (1940, 800), (-20, 816)], {"siena": 0.5, "sepia": 0.8}, 4.4, semilla=4, dado=dado)
    h.forma([(-20, 810), (1940, 796), (1940, 1100), (-20, 1100)], {"sepia": 1.0, "payne": 0.7}, 0, semilla=5)
    caja_ = [(-430, -250), (-404, -276), (404, -276), (430, -250), (430, 232), (410, 256), (-410, 256), (-430, 232)]
    h.forma(R(caja_), {"payne": 0.85, "hoja": 0.45}, 5.5, semilla=6, dado=dado)
    h.trazos([(R([(-404, -246), (404, -246), (404, 226), (-404, 226), (-404, -246)]), 2.2)], dado, 0.2)
    h.forma(R([(-70, -206), (372, -206), (372, -30), (-70, -30)]), {"ambar": 0.42}, 4.6, semilla=2, dado=dado)
    h.trazos([(R([(-40 + k * 19.5, -110), (-40 + k * 19.5, -110 - (34 if k % 5 == 0 else 17))]), 2.2) for k in range(21)] + [(R([(-44, -106), (352, -106)]), 2.4)], dado, 0.05)
    for k, n in enumerate("13579"):
        letrero(h, n, *R([(-40 + k * 97.5, -172)])[0], 40, 0.015, 1.4, "tinta")
    h.forma(R(redondo(-250, -80, 142)), {"payne": 1.1}, 4.6, dado=dado)
    for k in range(-5, 6):
        a = math.sqrt(max(0, 126 ** 2 - (k * 23) ** 2))
        h.trazos([(R([(-250 - a, -80 + k * 23), (-250 + a, -80 + k * 23)]), 7)], dado, 0.0, True, 0.80, blanco=True)
    for x in (30, 160, 290):
        h.forma(R(redondo(x, 88, 48)), {"ocre": 0.45, "sepia": 0.4}, 4.4, dado=dado)
        q = -1.2 + x * 0.01
        h.trazos([(R([(x + 10 * math.cos(q), 88 + 10 * math.sin(q)), (x + 42 * math.cos(q), 88 + 42 * math.sin(q))]), 6)], dado, 0)
    letrero(h, "EL GAVIOTA", *R([(160, 190)])[0], 42, 0.015, 0.8)


def t4(t):
    """La radio: una voz entre la estatica. Al final se queda sin luz."""
    h = Hoja(int(t * 15 + 0.01))
    dado, azar = AZAR(410 + h.v), AZAR(4000 + h.d)
    R = Vista(1010, 425, 1.12, 0.015)
    h.calco("radio", lambda o: radio_quieta(o, R))
    voz = suave(0.3, 0.6, t) * (1 - suave(3.6, 4.0, t))
    falla = suave(4.4, 5.2, t)
    lento = AZAR(4900 + h.d // 3)
    luz = 1 - 0.10 * voz * lento.random() - 0.55 * falla * (lento.random() > 0.6)
    luz *= 1 - 0.93 * suave(7.7, 7.9, t)
    aguja = -40 + 390 * np.clip(0.70 - 0.25 * falla * suave(5, 8, t) + (0.012 + 0.05 * voz + 0.10 * falla) * azar.normal(), 0.02, 0.98)
    palo = R([(aguja, -196), (aguja, -40)])
    h.trazos([(palo, 5)], dado, 0)
    h.p["rojo"] += h.temblar(a_mapa_linea(palo, 5), 0.35) * 1.2
    piloto = R([(-250, 130)])[0]
    h.forma(R(redondo(-250, 130, 17)), {"rojo": 1.0}, 3, dado=dado)
    h.quitar(brillo(*piloto, 9), 0.9 * luz)
    # microfono que cuelga del cordon
    G = Vista(*R([(-330, 236)])[0], 0.92, 0.30 * math.sin(1.25 * t + 0.6) + 0.04 * math.sin(3.7 * t))
    s = np.linspace(0, 1, 300)
    h.trazos([(G(np.stack([15 * np.cos(s * 2 * math.pi * 17), s * 250 + 9 * np.sin(s * 2 * math.pi * 17)], -1)), 4.6)], dado, 0)
    h.forma(G(cerrada([(-36, 256), (0, 244), (36, 256), (46, 320), (30, 392), (-30, 392), (-46, 320)])), {"payne": 0.75, "hoja": 0.2}, 4.4, dado=dado)
    h.trazos([(G([(-24, y), (24, y)]), 4) for y in (282, 298, 314, 330)], dado, 0, True, 0.6, blanco=True)
    # el agua escurre por la pared, cada vez mas
    fijo, gotas = AZAR(44), []
    for i in range(int(18 + 40 * suave(2, 8, t))):
        x, l, y, v = fijo.uniform(100, 1850), fijo.uniform(40, 170), fijo.uniform(0, 1100), fijo.uniform(90, 300)
        y = (y + v * t) % 1250 - 170
        gotas.append((curva([(x, y), (x + 4, y + l * 0.5), (x, y + l)], 14), fijo.uniform(2, 4.5)))
    h.trazos(gotas, dado, 0, True, 0.6, blanco=True)
    foco = R([(150, -118)])[0]
    penumbra(h, [(*foco, 560, luz), (*piloto, 130, 0.6 * luz), (640, 640, 620, 0.80 * (0.35 + 0.65 * luz)), (330, 300, 420, 0.45)], 0.90 + 0.35 * (1 - luz))
    return h.ver()


def a_mapa_linea(p, ancho):
    im = lienzo()
    pincel(ImageDraw.Draw(im), p, ancho, AZAR(1), 0, False)
    return a_mapa(im)


PAPELES = [(420, 300, -0.5, 1.0), (1330, 360, 0.7, 1.15), (610, 820, 0.3, 0.8), (1530, 640, -0.9, 0.95), (1120, 180, 1.3, 0.7), (240, 620, 0.9, 0.9)]


def t5(t):
    """El barco se acuesta: el timon gira solo."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(500 + h.v)
    pintar_cielo(h, t, 0.2 + 0.5 * destello(t, (2.4, 1, 0.3)))
    giro = llaves(t, (0, 0.05), (1.2, 0.36), (9, 0.36))
    sube = 200 * (1 - suave(0, 1.2, t))
    capas = [(300 + sube, 40, 620, 120, 2.0, 1.0, -260), (420 + sube, 40, 620, 120, 0.7, 1.2, -260)]
    pintar_ola(h, 0, t, dado, 0.15, capas)
    pintar_ola(h, 1, t, dado, 0.15, capas)
    V, foco, hueco = cabina(h, t, giro, dado, farol=-0.10 + 0.5 * math.sin(4.5 * t) * math.exp(-0.7 * t), quieta=t > 1.2)
    timon(h, Vista(930, 690 + 160 * (1 - suave(0, 1.2, t)), 1.22, 0), 300, 0.4 - 3.4 * (t - 0.4 * (1 - math.exp(-2.5 * t))), dado, 32)
    im = lienzo()
    d = ImageDraw.Draw(im)
    for k in range(16):
        a, r = dado.uniform(0, 6.28), dado.uniform(300, 520)
        pincel(d, Vista(930, 690)(redondo(0, 0, r, n=30, desde=a, hasta=a + dado.uniform(0.4, 1.0))), dado.uniform(2, 6), dado, 0.3)
    h.quitar(a_mapa(im), 0.55 * suave(0.4, 1.2, t))
    # papeles y taza por el aire
    vuela = t - 1.0
    for i, (x, y, g, e) in enumerate(PAPELES):
        P = Vista(x + (170 + 40 * (i % 3)) * vuela, y + 60 * vuela * (i % 2) - 90 * math.sin(1.6 * vuela + i) + 420 * max(0, -vuela) ** 1.5, e, g + (1.1 - 0.5 * (i % 3)) * vuela)
        onda = 12 * math.sin(6 * t + i)
        h.forma(P(curva([(-90, -60), (0, -74 + onda), (90, -56), (84, 0), (92, 62), (0, 50 + onda), (-86, 66), (-96, 0), (-90, -60)], 60)), {"ocre": 0.16}, 2.8, dado=dado)
        h.trazos([(P(curva([(-66, q), (0, q - 8 + onda), (60, q + 2)], 16)), 1.8) for q in (-34, -14, 6, 26)], dado, 0.4, True, 0.7)
    T = Vista(1560 + 330 * vuela, 330 + 80 * vuela + 160 * vuela ** 2, 1.15, 2.2 + 4 * vuela)
    h.forma(T([(-38, -48), (38, -48), (34, 44), (-34, 44)]), {"payne": 0.45, "turquesa": 0.25}, 3.6, dado=dado)
    h.trazos([(T(curva([(36, -28), (66, -20), (64, 18), (35, 24)], 20)), 6)], dado)
    # el agua entra por abajo a la derecha
    falta = 520 * (1 - suave(0.5, 2.0, t)) - 150 * suave(2.0, 4.0, t)
    x = np.linspace(-20, 1960, 120)
    agua = np.stack([x, 1190 - 0.30 * x - 0.00006 * x ** 2 + falta + 22 * np.sin(x / 95 + 6 * t) + 14 * np.sin(x / 41 - 9 * t)], -1)
    m = poligono(list(map(tuple, agua)) + [(1960, 1100), (-20, 1100)])
    h.quitar(m, 0.95)
    h.lavar("indigo", m * np.clip(0.7 + 0.4 * ruido(21, 60, caida=2.8), 0.1, 2), 0.95, semilla=3)
    h.lavar("verde", m, 0.35, semilla=4)
    espuma(h, agua, 26, dado, 230)
    penumbra(h, [(*foco, 640, 0.95), (930, 690, 460, 0.55)], 0.85)
    return h.ver()


def espuma(h, linea, gordo, dado, cuantas):
    im = lienzo()
    d = ImageDraw.Draw(im)
    for _ in range(cuantas):
        x, y = linea[dado.integers(0, len(linea))]
        r = gordo * dado.uniform(0.15, 0.8)
        x, y = x + dado.normal(0, gordo * 0.7), y + dado.normal(-gordo * 0.25, gordo * 0.5)
        d.ellipse(((x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS), fill=255)
    e = h.temblar(a_mapa(im), 1.3)
    h.quitar(e, 0.96)
    h.lavar("indigo", e * np.clip(e - borroso(e, 9) + 0.1, 0, 1), 0.35, tiembla=0)
    h.tinta(np.clip((borroso(e, 2.2) - borroso(e, 1.1)) * 3.2, 0, 1), 0.85)
    return e


def t6(t):
    """El relampago descubre la ola gigante."""
    h = Hoja(int(t * 15 + 0.01))
    v = h.d // 3
    dado, lluvia = AZAR(600 + v), AZAR(5000 + h.d)
    rayo = destello(t, (0.95, 0.55, 0.06), (1.10, 1.0, 0.75), (1.9, 0.6, 0.3), (3.3, 0.95, 0.45))
    luz = 0.12 + 0.73 * rayo
    tt = 0.35 + 0.62 * t
    pintar_cielo(h, t, luz)
    if rayo > 0.3:
        pintar_rayo(h, luz, *((905, 640, 21) if t < 3 else (700, 560, 5)))
    cresta = pintar_gigante(h, tt, dado, luz, v)
    salpicar(h, lluvia, cresta)
    capas = [CAPAS[0], (812, 30, 520, 95, 2.0, 0.75, 62), CAPAS[2], CAPAS[3]]
    pintar_ola(h, 0, tt, dado, luz, capas)
    centro = pintar_barco(h, tt, dado, luz, cx=470 + 8 * t, E=0.80, capas=capas, giro=-0.05, golpe=0.8)
    pintar_ola(h, 2, tt, dado, luz, capas)
    pintar_ola(h, 3, tt, dado, luz, capas)
    pintar_lluvia(h, lluvia, luz)
    negro = (1.35 if t < 1 else 0.55) * (1 - rayo)
    h.oscurecer((1 - 0.85 * brillo(*centro, 210)) * (0.75 + 0.25 * escalon(300, 1300, XX)), negro)
    return h.ver()


def nico_perfil(h):
    dado = AZAR(700 + h.v)
    N = Vista(830, 590, 1.42, 0.0)
    e = N.e
    hombro = cerrada([(-120, 150), (-260, 210), (-350, 330), (-380, 520), (330, 520), (280, 330), (180, 226), (70, 170), (-20, 190)])
    h.forma(N(hombro), IMPERMEABLE, 5, semilla=2, dado=dado)
    h.trazos([(N(curva([(-210, 230), (-150, 330), (-170, 480)], 30)), 3), (N(curva([(150, 230), (120, 340), (150, 480)], 30)), 3)], dado, 0.3, True)
    # cuello y cara de perfil, mirando a la derecha
    cuello = [(-74, 60), (70, 96), (84, 200), (-40, 240), (-110, 190)]
    h.forma(N(curva(cuello + cuello[:1], 60)), {**PIEL, "payne": 0.35}, 0, semilla=1)
    perfil = [(-70, -120), (0, -160), (62, -150), (94, -112), (101, -78), (97, -56), (102, -46), (120, -20), (137, 4), (134, 14), (115, 19), (109, 29), (115, 38), (114, 46), (107, 51), (112, 58), (108, 68), (105, 79), (109, 96), (101, 115), (76, 126), (40, 118), (-6, 96), (-54, 62), (-84, 10)]
    cara = N(curva(perfil, 220))
    mc = h.forma(cara, PIEL, 0, semilla=3, borde=0.5)
    sombra = poligono(list(map(tuple, N(cerrada([(-84, -110), (-10, -120), (18, -40), (22, 20), (-4, 60), (52, 112), (20, 122), (-60, 80), (-100, 20)])))))
    h.lavar("payne", h.temblar(borroso(sombra, 7), 1) * mc, 0.42, semilla=2, borde=0.2)
    h.lavar("siena", h.temblar(borroso(sombra, 7), 1) * mc, 0.30, semilla=4, borde=0.2)
    h.lavar("rosa", brillo(*N([(60, 26)])[0], 44 * e) * mc, 0.22, tiembla=0)
    h.trazos([(cara[36:], 4.6)], dado, 0.03)
    # ojo abierto, ceja y oreja
    ojo = [(62, -48), (76, -60), (92, -58), (95, -48), (84, -38), (68, -40)]
    mo = poligono(list(map(tuple, N(cerrada(ojo)))))
    h.quitar(mo, 0.9)
    h.p["tinta"] += poligono(list(map(tuple, N(redondo(87, -49, 6.2, 9.0))))) * mo * 1.4
    h.quitar(poligono(list(map(tuple, N(redondo(89, -53, 1.9, 1.9))))), 1.0)
    h.trazos([(N(curva([(56, -45), (70, -60), (86, -63), (97, -54)], 20)), 5.2), (N(curva([(66, -39), (80, -36), (92, -42)], 14)), 2.4), (N(curva([(58, -66), (76, -76), (94, -73)], 14)), 2.0)], dado, 0)
    h.trazos([(N(curva([(48, -84), (70, -97), (90, -94), (99, -84)], 20)), 10.5)], dado, 0.05, True)
    h.trazos([(N(curva([(107, 51), (96, 52), (85, 57)], 14)), 3.0), (N(curva([(116, 16), (107, 12), (106, 4)], 12)), 2.6), (N(curva([(66, 116), (50, 88), (36, 66)], 14)), 2.0)], dado, 0.1, True)
    oreja = cerrada([(-22, -52), (-2, -66), (16, -52), (14, -24), (2, 2), (-12, 4), (-18, -20)])
    h.forma(N(oreja), {**PIEL, "payne": 0.22}, 3.6, dado=dado)
    h.trazos([(N(curva([(-10, -46), (4, -50), (8, -34), (-2, -16)], 16)), 2.2)], dado, 0.1, True)
    # la cicatriz: baja del pomulo hacia la boca
    cic = N(curva([(38, -14), (50, 6), (58, 28), (72, 44)], 30))
    h.p["rojo"] += h.temblar(a_mapa_linea(cic, 11), 0.35) * 0.40
    h.trazos([(cic, 5.0)], dado, 0, True, 0.95, blanco=True)
    h.p["rojo"] += h.temblar(a_mapa_linea(cic, 3.0), 0.35) * 0.55
    h.trazos([(N([(x - 8, y + 4), (x + 8, y - 4)]), 2.4) for x, y in ((44, -4), (54, 16), (64, 36))], dado, 0, True, 0.75)
    # pelo negro empapado
    mata = [(-112, 60), (-132, 0), (-138, -80), (-104, -160), (-40, -206), (36, -206), (92, -174), (112, -128), (100, -112), (84, -134), (72, -104), (50, -128), (34, -92), (14, -112), (12, -62), (-10, -70), (-20, -20), (-30, 6), (-52, 40), (-78, 74)]
    pelo(h, N, mata, dado)
    h.trazos([(N(curva(p, 24)), 3.4) for p in ([(-96, 20), (-108, -60), (-70, -150)], [(-66, 30), (-78, -50), (-36, -160)], [(-30, -50), (-26, -110), (10, -180)], [(20, -120), (40, -160), (70, -170)])], dado, 0.25, True, 0.5, blanco=True)
    h.trazos([(N(curva(p, 16)), 5) for p in ([(84, -134), (94, -112), (90, -94)], [(50, -128), (58, -104), (52, -88)], [(-78, 74), (-84, 92), (-96, 100)])], dado, 0, True)
    capucha = cerrada([(-150, 96), (-128, 60), (-70, 92), (10, 150), (80, 178), (96, 214), (20, 246), (-90, 226), (-170, 170)])
    h.forma(N(capucha), IMPERMEABLE, 4.6, semilla=3, dado=dado)
    h.oscurecer(escalon(1180, 260, XX + 0.25 * (YY - 500)) * (0.55 + 0.45 * escalon(300, 1000, YY)), 0.75)


def marco_ventana(h):
    dado = AZAR(730 + h.v)
    marco = 1 - poligono([(150, 90), (1770, 90), (1770, 1000), (150, 1000)])
    marco = h.temblar(marco, 0.35)
    h.quitar(marco, 0.98)
    h.lavar("payne", marco, 0.28, semilla=1, tiembla=0)
    h.lavar("ocre", marco, 0.18, semilla=2, tiembla=0)
    h.oscurecer(marco * escalon(1500, 200, XX), 0.55)
    h.trazos([([(150, 90), (1770, 90), (1770, 1000), (150, 1000), (150, 90)], 6), ([(112, 54), (1808, 54), (1808, 1036), (112, 1036), (112, 54)], 2.6)] + [(redondo(x, y, 9), 3) for x in (84, 1836) for y in (150, 540, 930)], dado, 0.08)


def t7(t):
    """Nico la ve venir. Toma quieta: se le nota la cicatriz."""
    h = Hoja(int(t * 15 + 0.01))
    pintar_cielo(h, t, 0.95)
    h.quitar(brillo(1500, 420, 640), 0.55)
    h.calco("nico", nico_perfil)
    rayo = max(0.30, destello(t, (0.35, 0.6, 0.08), (0.50, 1.0, 5.0), (2.4, 1.0, 6.0)))
    # el agua en el vidrio
    im, fijo = lienzo(), AZAR(71)
    d = ImageDraw.Draw(im)
    for _ in range(150):
        x, l = fijo.uniform(120, 1800), fijo.uniform(30, 210)
        y = (fijo.uniform(0, 1080) + 130 * t * fijo.uniform(0.1, 1.5) ** 2) % 1080
        w, a, b = fijo.uniform(1.5, 4.5), fijo.normal(0, 7), fijo.normal(0, 7)
        pincel(d, curva([(x, y - l), (x + a, y - l * 0.6), (x + b, y - l * 0.3), (x, y)], 16), w, AZAR(int(l * 7)), 0.1)
        d.ellipse(((x - w * 1.5) * SS, (y - w) * SS, (x + w * 1.5) * SS, (y + w * 2.6) * SS), fill=255)
    gotas = a_mapa(im) * (1 - 0.85 * brillo(915, 590, 213))
    h.quitar(gotas, 0.6)
    h.tinta(np.clip(borroso(gotas, 1.6) - gotas, 0, 1) * 0.5, 0.6)
    h.calco("marco", marco_ventana)
    h.oscurecer(np.ones((AL, AN), np.float32), 0.9 * (1 - rayo))
    return h.ver()


def t8(t):
    """La ola llena los vidrios. Bigotes se agarra a Nico."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(800 + h.v)
    todo = np.ones((AL, AN), np.float32)
    k = np.clip(1 - YY / 640, 0, 1)
    h.lavar("indigo", todo, 0.34, semilla=1)
    h.lavar("verde", todo * k, 0.55, semilla=2)
    # la pared de agua: franjas que suben y espuma arriba
    bandas = []
    for i in range(-2, 28, 2):
        x = -200 + i * 90
        f = lambda s, w: (x + w + (x + w - 960) * (0.35 + 0.10 * t) * s ** 2 + 26 * math.sin(s * 5 + i + 3.2 * t), 660 - 640 * s)
        bandas.append([f(s, 0) for s in np.linspace(0, 1, 24)] + [f(s, 74) for s in np.linspace(1, 0, 24)])
    h.lavar("indigo", poligono(*bandas), 1.05, semilla=4, borde=1.0, tiembla=2.6)
    h.trazos([(np.array(p[:24]), 3.4) for p in bandas] + [(np.array(p[24:]), 2.6) for p in bandas], dado, 0.3)
    h.oscurecer(todo * escalon(380, 700, YY), 0.35)
    baja = llaves(t, (0, -70), (1.2, 0), (3.2, 60), (4.9, 620), (9, 620))
    x = np.linspace(0, AN, 90)
    labio = np.stack([x, 145 + baja + 26 * np.sin(x / 105 + 2 * t) + 12 * np.sin(x / 47 - 3 * t)], -1)
    h.quitar(poligono(list(map(tuple, labio)) + [(AN, -10), (0, -10)]), 0.9)
    espuma(h, labio, 62, dado, 420)
    golpe = suave(3.4, 4.6, t)
    V, foco, hueco = cabina(h, t, 0.075, dado, farol=-0.30 + 0.25 * math.sin(3.3 * t))
    timon(h, Vista(930, 850, 1.0, 0), 330, 0.55 + 0.05 * math.sin(9 * t), dado)
    N = Vista(930 + 6 * math.sin(5 * t), 640 + 26 * golpe, 1.15, 0.035 + 0.02 * math.sin(2.2 * t))
    nico_espalda(h, N, dado=dado, manos=((-268, 90), (276, 30)))
    # Bigotes trepa hasta el hombro
    trepa = suave(0.35, 1.15, t)
    lugar = N([(150 + 60 * (1 - trepa), -128 + 330 * (1 - trepa) - 26 * math.sin(math.pi * trepa))])[0]
    tiembla = AZAR(h.d).normal(0, 1.0, 2)
    gato_agachado(h, Vista(*(lugar + tiembla), 0.62, 0.22 - 0.5 * (1 - trepa)), dado, orejas=0.25 * (1 - trepa), ojos=1.0, asusta=1.0)
    penumbra(h, [(*foco, 640, 0.85), (900, 230, 900, 0.95), (*lugar, 230, 0.8)], 0.80)
    return h.ver()


def correr(img, corre):
    """La pintura mojada escurre hacia abajo. Se hace a la mitad del tamano."""
    chica = np.stack([-np.log(np.clip(img[..., c] / PAPEL[..., c], 0.02, 1)).reshape(AL // 2, 2, AN // 2, 2).mean((1, 3)) for c in range(3)], -1)
    y, x = np.mgrid[0:AL // 2, 0:AN // 2].astype(np.float32)
    corre = corre[::2, ::2] / 2
    lado = 4.5 * ruido(17, 50, caida=3)[::2, ::2] * np.minimum(corre / 20, 1)
    azar = AZAR(3).random(y.shape).astype(np.float32) / 10
    suma = np.zeros_like(chica)
    for i in range(10):
        s = i / 10 + azar
        yi = np.clip(y - corre * s, 0, AL // 2 - 1).astype(np.int32)
        xi = np.clip(x + lado * s, 0, AN // 2 - 1).astype(np.int32)
        suma += chica[yi, xi]
    return np.stack([np.asarray(Image.fromarray(suma[..., c] / 10).resize((AN, AL), Image.BICUBIC)) for c in range(3)], -1)


def agua(img, cuanto, luz=None):
    """El agua se lleva el recuerdo: 0 seco, 1 papel limpio. La luz es lo ultimo que se va."""
    if cuanto <= 0:
        return img
    dado = AZAR(9)
    forma_ = 0.15 * ruido(15, 80, caida=4.2) + 0.012 * ruido(26, 16, caida=3.2)
    campo = np.full((AL, AN), -9.0, np.float32)
    for i in range(26):
        x, y = dado.uniform(0, AN), dado.uniform(0, AL)
        r = 620 * suave(0.45 * (i / 26), 0.45 * (i / 26) + 0.8, cuanto)
        if r > 1:
            campo = np.maximum(campo, 1 - np.hypot(XX - x, YY - y) / r + forma_ * min(1, r / 120))
    campo += 1.3 * suave(0.6, 1.0, cuanto)
    if luz is not None:
        campo -= 1.2 * brillo(*luz, 130) * (1 - suave(0.8, 1.0, cuanto))
    mojado = escalon(0.0, 0.12, campo)[..., None]
    marea = (escalon(-0.03, 0.012, campo) * (1 - escalon(0.012, 0.06, campo)))[..., None]
    dens = -np.log(np.clip(img / PAPEL, 0.02, 1))
    movida = correr(img, mojado[..., 0] * (20 + 100 * cuanto))
    queda = 0.16 * (1 - suave(0.7, 1.0, cuanto))
    dens = dens * (1 - mojado) + movida * mojado * queda + marea * (0.10 + 0.35 * movida)
    return PAPEL * np.exp(-dens)


def t9(t):
    """La ola cae. La lampara del barco es lo ultimo que se apaga."""
    h = Hoja(int(t * 15 + 0.01))
    v = h.d // 3
    dado, lluvia = AZAR(900 + v), AZAR(5000 + h.d)
    tt = 3.2 + 1.0 * t
    pintar_cielo(h, t, 0.10, 1.1)
    cresta = pintar_gigante(h, min(tt, 5.6), dado, 0.0, v)
    salpicar(h, lluvia, cresta)
    pintar_ola(h, 0, tt, dado, 0)
    luces = pintar_barco(h, tt, dado, 0, cx=820, E=0.72, giro=-0.04 - 0.10 * t, golpe=1.0)
    pintar_ola(h, 2, tt, dado, 0)
    pintar_ola(h, 3, tt, dado, 0)
    pintar_lluvia(h, lluvia, 0)
    # tinta que avanza desde los bordes y borra todo menos la luz
    d = np.minimum(np.hypot((XX - luces[0]) / 1.5, YY - luces[1]) / 470, np.hypot((XX - 1230) / 1.5, YY - 330) / 430 + 1.6 * suave(1.2, 3.0, t))
    frente = d + 0.16 * ruido(15, 80, caida=4.2) + 0.03 * ruido(26, 16, caida=3.2)
    tope = llaves(t, (0, 2.6), (1.0, 0.75), (2.8, 0.40), (3.9, 0.10), (4.5, -0.9), (9, -0.9))
    negro = escalon(tope, tope + 0.6, frente)
    img = h.ver()
    corrida = PAPEL * np.exp(-correr(img, np.clip(frente - tope + 0.3, 0, 1) * 90))
    n = negro[..., None]
    img = img * (1 - n) + corrida * n
    filo = escalon(tope - 0.05, tope + 0.03, frente) * (1 - escalon(tope + 0.03, tope + 0.17, frente))
    tinte = negro * (1.35 + 0.35 * escalon(tope + 0.35, tope + 0.95, frente)) * (1 + 0.05 * GRANO)
    return img * np.exp(-tinte[..., None] * np.array(PIGMENTO["tinta"], np.float32) - 0.5 * filo[..., None] * np.array(PIGMENTO["indigo"], np.float32))


# ==================== DESPERTAR ====================
def claros(h, dado):
    cielo_claro(h, {"turquesa": 0.42, "indigo": 0.16}, {"turquesa": 0.22, "ocre": 0.05}, 0.9, horizonte=1080)


def palmas_arriba(h):
    claros(h, AZAR(40))
    h.quitar(brillo(1180, 330, 190), 1.0)
    h.p["ambar"] += brillo(1180, 330, 330) * 0.16
    for x, y, g, e in ((250, 1180, 0.55, 1.75), (1720, 1200, -0.50, 1.85), (1980, 420, -1.35, 1.35)):
        palmera(h, Vista(x, y, e, g), 520, 30, AZAR(int(x)), {"hoja": 0.8, "verde": 0.3}, linea=2.2, hojas=10)


def d1(t):
    """Parpadeos: palmeras contra el cielo, todo borroso."""
    h = Hoja(int(t * 15 + 0.01))
    h.calco("palmas", palmas_arriba)
    img = h.ver()
    # ojos que todavia no enfocan
    lejos = llaves(t, (0, 34), (2.0, 24), (3.0, 13), (4.0, 7))
    img = np.stack([0.2 * difuminar(img[..., c], 5) + 0.8 * difuminar(img[..., c], lejos) for c in range(3)], -1)
    abre = llaves(t, (0, 0), (0.6, 0), (1.0, 0.24), (1.25, 0.18), (1.5, 0), (1.8, 0), (2.2, 0.52), (2.6, 0.44), (2.78, 0), (2.92, 0), (3.4, 0.80), (4.0, 1.5))
    lado = 900 * max(0, abre - 0.6)
    arriba = curva([(-60, 560 - lado), (300, 560 - 420 * abre - lado * 0.4), (960, 560 - 640 * abre), (1620, 560 - 430 * abre - lado * 0.4), (1980, 560 - lado)], 120)
    abajo = curva([(-60, 560 + lado), (320, 560 + 300 * abre + lado * 0.4), (960, 560 + 430 * abre), (1600, 560 + 300 * abre + lado * 0.4), (1980, 560 + lado)], 120)
    p = Hoja(h.d)
    ojo = poligono(list(map(tuple, arriba)) + list(map(tuple, abajo[::-1]))) if abre > 0.01 else np.zeros((AL, AN), np.float32)
    claro = np.clip(borroso(ojo, 20) * 0.6 + borroso(ojo, 60) * 0.4, 0, 1)
    im, dado = lienzo(), AZAR(41)
    d = ImageDraw.Draw(im)
    for i in range(6, 114, 3):
        x, y = arriba[i]
        k = (i - 60) / 60
        pincel(d, curva([(x, y - 14), (x + 26 * k, y + 26), (x + 62 * k, y + 54 + dado.uniform(-10, 16))], 14), 7.5, dado, 0, True)
    p.p["tinta"] += borroso(a_mapa(im), 5) * 0.8
    p.p["tinta"] += (1 - claro) ** 1.3 * 2.0 * (1 + 0.06 * GRANO)
    p.p["rojo"] += (1 - claro) * claro * 0.9
    return img * p.ver() / PAPEL


def cielo_del_gato(h):
    claros(h, AZAR(140))
    for x, y, g, e in ((120, 1180, 0.50, 1.6), (1990, 760, -0.95, 1.5)):
        palmera(h, Vista(x, y, e, g), 520, 30, AZAR(int(x)), {"hoja": 0.72, "verde": 0.28}, linea=2.4, hojas=10)
    for n in list(h.p):
        h.p[n] = borroso(h.p[n], 6)


def d2(t):
    """Bigotes se asoma a la cara de Nico."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(150 + h.v)
    h.calco("cielo gato", cielo_del_gato)
    entra = suave(0.25, 1.15, t)
    giro = llaves(t, (0, -0.05), (1.15, -0.13), (2.1, -0.13), (2.6, 0.12), (3.9, 0.12), (4.4, -0.02), (9, -0.02))
    ojos = llaves(t, (0, 0.85), (1.6, 0.85), (1.72, 0.05), (1.8, 0.05), (1.95, 0.9), (3.2, 0.9), (3.5, 0.35), (3.8, 0.35), (4.1, 0.9), (9, 0.9))
    orejas = llaves(t, (0, 0.8), (1.2, 1), (2.9, 1), (3.0, 0.8), (3.15, 1), (9, 1))
    G = Vista(1010 + 30 * giro * 5, 560 + 760 * (1 - entra) + 5 * math.sin(2.4 * t), 3.25 + 0.06 * t, giro)
    B = Vista(1010, 560 + 760 * (1 - entra), 3.35, -0.10 + giro * 0.2)
    h.forma(B(cerrada([(-120, 40), (-150, 150), (-160, 300), (150, 300), (140, 150), (116, 40), (0, 0)])), {"siena": 0.80, "ambar": 0.12, "sepia": 0.15}, 10, dado=dado)
    h.forma(B(cerrada([(-62, 60), (0, 50), (62, 60), (70, 170), (40, 300), (-44, 300), (-72, 170)])), {"payne": 0.10}, 5, dado=dado)
    gato_cara(h, G, orejas=orejas, ojos=ojos, asusta=0.25, dado=dado)
    return h.ver()


ARENA = {"ocre": 0.42, "sepia": 0.10}


def playa(h, y0, dado, agua=False):
    m = escalon(y0 - 2, y0 + 2, YY + 7 * ruido(27, 200, caida=3.5))
    h.quitar(m, 0.98)
    k = np.clip((YY - y0) / (AL - y0), 0, 1)
    n = ruido(28, 60, caida=2.6, estira=(3.0, 0.8))
    h.lavar("ocre", m * np.clip(0.8 + 0.25 * n, 0.2, 2), 0.42, semilla=1, tiembla=0)
    h.lavar("siena", m * k, 0.12, semilla=2, tiembla=0)
    h.lavar("violeta", m * escalon(0.2, 1.2, n) * (0.4 + k), 0.22, semilla=3, tiembla=0)
    im = lienzo()
    d = ImageDraw.Draw(im)
    for _ in range(700):
        q = dado.random() ** 0.6
        x, y, r = dado.uniform(0, AN), y0 + 12 + q * (AL - y0), dado.uniform(0.5, 1.0 + 1.6 * q)
        d.ellipse(((x - r * 1.4) * SS, (y - r) * SS, (x + r * 1.4) * SS, (y + r) * SS), fill=int(dado.uniform(60, 220)))
    h.tinta(a_mapa(im), 0.5)


def selva_lejos(h, y0, dado, alto=170):
    """Copas borrosas detras de la playa."""
    for i, (a, c) in enumerate(((1.0, {"verde": 0.35, "indigo": 0.12}), (0.62, {"hoja": 0.55, "verde": 0.25}), (0.34, {"hoja": 0.85, "indigo": 0.22}))):
        x = np.linspace(-60, AN + 60, 260)
        g = AZAR(60 + i)
        y = y0 - alto * a * (0.72 + 0.2 * np.sin(x / 170 + i * 2) + 0.10 * np.sin(x / 61 + i)) + g.normal(0, 7 * a + 2, 260)
        h.forma(list(zip(x, y)) + [(AN + 60, y0 + 10), (-60, y0 + 10)], c, 1.8 if i else 0, semilla=i, dado=dado, seco=0.35)


def playa_restos(h):
    dado = AZAR(240 + h.v)
    cielo_claro(h, {"turquesa": 0.40, "indigo": 0.10}, {"ambar": 0.22, "rosa": 0.10}, 0.8, horizonte=520)
    h.quitar(brillo(1290, 330, 90), 1.0)
    h.p["ambar"] += brillo(1290, 330, 260) * 0.22
    selva_lejos(h, 560, dado, 210)
    playa(h, 556, dado)
    for x, y, e, tu, s in ((1560, 640, 0.95, 90, 1), (1745, 612, 0.70, 60, -1), (420, 604, 0.68, 70, 1), (150, 650, 0.98, 80, 1), (900, 588, 0.42, 50, -1)):
        palmera(h, Vista(x, y, e, 0, s), 560, tu, AZAR(int(x)), linea=2.6, hojas=11)
        h.lavar("violeta", poligono(list(map(tuple, redondo(x - 90 * e, y + 10, 130 * e, 11 * e)))), 0.45)
    # tablas, soga y un cajon del Gaviota
    for x, y, g, l in ((250, 890, -0.22, 330), (420, 960, 0.12, 260), (1500, 820, 0.30, 240), (1640, 905, -0.12, 330)):
        P = Vista(x, y, 1, g)
        h.forma(P([(-l / 2, -17), (l / 2 - 20, -15), (l / 2, -2), (l / 2 - 8, 17), (-l / 2 + 10, 16), (-l / 2 - 12, 3)]), {"indigo": 0.65, "payne": 0.35} if l > 300 else {"sepia": 0.6, "siena": 0.2}, 3.2, dado=dado)
        h.trazos([(P([(-l / 2 + 14, q), (l / 2 - 22, q + 1)]), 1.4) for q in (-6, 5)], dado, 0.5)
        h.lavar("violeta", poligono(list(map(tuple, P([(-l / 2, 17), (l / 2, 18), (l / 2 - 16, 32), (-l / 2 - 10, 30)])))), 0.5)
    letrero(h, "GAVIOTA", 1640, 903, 34, -0.12, 0.85)
    aro = Vista(1330, 905, 1, -0.1)
    ring = np.clip(poligono(list(map(tuple, aro(redondo(0, 0, 78, 40))))) - poligono(list(map(tuple, aro(redondo(0, -3, 42, 18))))), 0, 1)
    h.quitar(ring, 0.97)
    gajos = poligono(*[list(map(tuple, aro(np.vstack([redondo(0, 0, 84, 44, 8, a, a + 0.75), redondo(0, -3, 36, 15, 8, a + 0.75, a)])))) for a in np.arange(0, 6.2, 1.57)])
    h.lavar("rojo", ring * gajos, 0.95)
    h.trazos([(aro(redondo(0, 0, 78, 40)), 3.2), (aro(redondo(0, -3, 42, 18)), 2.8)], dado)


def d3(t):
    """Nico se incorpora. Restos del barco en la arena."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(250 + h.v)
    h.calco("restos", playa_restos)
    alza = llaves(t, (0, 0.50), (0.3, 0.50), (1.5, 1.0), (9, 1.0)) + 0.008 * math.sin(2.6 * t)
    mira = llaves(t, (0, 0), (1.9, 0), (2.6, 14), (9, 14))
    W = Vista(860, 960, 1.18)

    def N(p):
        p = np.array(p, float)
        k = np.clip(-p[..., 1] / 240, 0, 1)
        return W(np.stack([p[..., 0] + 26 * (1 - alza) * k, p[..., 1] * (1 - (1 - alza) * (0.35 + 0.65 * k))], -1))

    def cabeza(p):
        p = np.array(p, float)
        cuello = N([(0, -250)])[0]
        return np.stack([cuello[0] + 1.18 * (p[..., 0] + mira * (-p[..., 1] - 250) / 110), cuello[1] + 1.18 * (p[..., 1] + 250) * (0.86 + 0.14 * alza)], -1)
    cabeza.e = N.e = 1.18
    h.lavar("violeta", poligono(list(map(tuple, W(redondo(-70, 6, 230, 28))))), 0.65)
    for s in (-1, 1):
        h.forma(N(cerrada([(s * 40, -20), (s * 120, -66), (s * 172, -40), (s * 176, 2), (s * 110, 14), (s * 40, 12)])), {"sepia": 0.55, "indigo": 0.35}, 3.6, semilla=s + 2, dado=dado)
    for s in (-1, 1):
        h.forma(N(cerrada([(s * 74, -206), (s * 112, -168), (s * 134, -90), (s * 150, -10), (s * 128, -2), (s * 104, -84), (s * 78, -140)])), PIEL, 3.2, dado=dado)
        h.forma(N(cerrada([(s * 70, -222), (s * 112, -190), (s * 124, -140), (s * 92, -128), (s * 70, -160)])), CAMISA, 3.2, dado=dado)
    h.forma(N(cerrada([(-34, -244), (-88, -222), (-92, -120), (-82, 2), (82, 2), (92, -120), (88, -222), (34, -244), (0, -236)])), CAMISA, 3.8, dado=dado)
    h.trazos([(N(curva([(4, -226), (-6, -120), (2, -10)], 24)), 2.0), (N(curva([(-70, -60), (-30, -46), (-10, -20)], 20)), 2.2), (N(curva([(72, -80), (34, -60), (16, -30)], 20)), 2.2)], dado, 0.3, True)
    h.forma(N([(-20, -270), (20, -270), (28, -234), (-28, -234)]), PIEL, 0)
    h.forma([cabeza(redondo(-46, -304, 9, 14)), cabeza(redondo(46, -304, 9, 14))], PIEL, 2.4, dado=dado)
    pelo(h, cabeza, [(-44, -274), (-52, -316), (-38, -356), (-8, -372), (26, -368), (50, -342), (50, -304), (42, -272), (22, -256), (4, -264), (-22, -256)], dado)
    h.trazos([(cabeza(curva([(-30 + 16 * k, -356), (-34 + 17 * k, -316), (-28 + 15 * k, -280)], 14)), 2.2) for k in range(5)], dado, 0.3, True, 0.45, blanco=True)
    G = Vista(1120, 968, 1.02)
    h.lavar("violeta", poligono(list(map(tuple, G(redondo(-50, 2, 120, 15))))), 0.6)
    gato_sentado(h, G, linea=3.2, dado=dado, cola=0.5 + 0.9 * math.sin(2.6 * t))
    return h.ver()


def acuarela_de_foto(img, dado):
    """Pasa una foto del juego a tinta y pigmento."""
    f = img.astype(np.float32) / 255
    liso = np.stack([borroso(f[..., c], 2.2) for c in range(3)], -1)
    ancho = np.stack([borroso(f[..., c], 9) for c in range(3)], -1)
    gris = liso.mean(-1)
    plano = np.where((np.abs(gris - ancho.mean(-1)) < 0.05)[..., None], ancho, liso)
    plano = np.clip(plano, 0, 1) ** 0.72 * np.array([1.09, 1.02, 0.90])
    medio = plano.mean(-1, keepdims=True)
    plano = np.clip(medio + (plano - medio) * 1.45 + 0.04, 0.02, 1)
    escalones = np.round(plano * 9) / 9
    plano = 0.80 * plano + 0.20 * np.stack([borroso(escalones[..., c], 1.4) for c in range(3)], -1)
    dens = np.clip(-np.log(plano / PAPEL), 0, 4)
    filo = np.clip(borroso(gris, 5) - gris, 0, 1) * 1.6
    agua = np.clip(1 + 0.08 * ruido(80, 200, caida=3.2) + 0.08 * ruido(90, 40, caida=2.6), 0.4, 2)
    dens = dens * (agua * (1 + 0.14 * GRANO) * (1 + filo))[..., None]
    linea = np.clip((borroso(gris, 3.2) - borroso(gris, 1.1)) * 9 - 0.16, 0, 1)
    dens += (linea * np.clip(1 - 0.3 * np.clip(GRANO, 0, 2), 0.2, 1))[..., None] * ABSORBE[NOMBRES.index("tinta")] * 0.55
    return PAPEL * np.exp(-dens)


def d4(t):
    """La vista de Nico: la acuarela se vuelve el juego."""
    real = suave(1.1, 3.3, t) * 1.5
    if "d4" not in CALCOS:
        foto = np.asarray(Image.open(os.path.join(AQUI, "inicio_juego.png")).convert("RGB").resize((AN, AL), Image.LANCZOS))
        CALCOS["d4"] = foto.astype(np.float32) / 255, acuarela_de_foto(foto, None).astype(np.float32)
    foto, pintada = CALCOS["d4"]
    h = Hoja(int(t * 15 + 0.01))
    pintada = np.stack([tomar(pintada[..., c].copy(), XX + h.tx * 0.5, YY + h.ty * 0.5) for c in range(3)], -1)
    campo = XX / AN * 0.55 + YY / AL * 0.25 + 0.10 * ruido(15, 80, caida=4.2) + 0.012 * ruido(26, 16, caida=3.2)
    borde = real * 1.15 - 0.45
    m = escalon(0.0, 0.10, borde - campo)[..., None]
    filo = np.exp(-((campo - borde) / 0.02) ** 2)[..., None]
    img = (pintada * (1 - m) + foto * m) * (1 - 0.30 * filo * np.array([1.0, 0.7, 0.4], np.float32))
    b = escalon(20, 32, ORILLA)[..., None] * (1 - m) + m
    return np.clip(PAPEL * (1 - b) + img * b, 0, 1)


# ==================== GRAN MAREA ====================
def fondo_seco(h):
    dado = AZAR(50 + h.v)
    cielo_claro(h, {"indigo": 0.75, "violeta": 0.55}, {"siena": 0.42, "rosa": 0.38}, 0.6, 33, 430)
    y0 = 430
    m = escalon(y0 - 1, y0 + 1, YY)
    h.quitar(m, 0.98)
    k = np.clip((YY - y0) / (AL - y0), 0, 1)
    n = tomar(ruido(29, 70, caida=2.6, estira=(4.5, 0.8)), XX * (1 - 0.5 * k) + 300 * k, np.clip((YY - y0) / (0.3 + 1.5 * k), 0, AL - 2))
    seco = m * np.clip(0.85 + 0.35 * n, 0.1, 2)
    h.lavar("sepia", seco, 0.62, semilla=1, tiembla=0)
    h.lavar("violeta", seco * (0.4 + k), 0.50, semilla=2, tiembla=0)
    # charcos que guardan el color del cielo
    ch = m * escalon(0.55, 0.75, n + 0.25 * (1 - k))
    h.quitar(ch, 0.92)
    h.lavar("siena", ch, 0.20, semilla=3, tiembla=0, borde=1.2)
    h.lavar("rosa", ch, 0.26, semilla=4, tiembla=0)
    dado2 = AZAR(52)
    h.trazos([(curva([(x, y), (x + l * 0.4, y - 4), (x + l, y + 2)], 20), 1 + 2 * q) for x, y, l, q in ((dado2.uniform(0, AN), y0 + 20 + q * 600, 60 + 300 * q, q) for q in dado2.random(70) ** 1.6)], dado, 0.4, True, 0.8)
    # lancha volcada
    B = Vista(1370, 720, 1.25, 0.20)
    h.lavar("indigo", poligono(list(map(tuple, B(redondo(10, 46, 210, 20))))), 0.7)
    h.forma(B(np.vstack([curva([(-190, -30), (-80, 10), (60, 10), (200, -40)], 30), curva([(200, -40), (150, 40), (-20, 58), (-150, 36), (-190, -30)], 40)])), {"turquesa": 0.55, "indigo": 0.35}, 4.2, dado=dado)
    h.forma(B(np.vstack([curva([(-190, -30), (-80, -44), (70, -50), (200, -40)], 30), curva([(200, -40), (60, 10), (-80, 10), (-190, -30)], 30)])), {"sepia": 0.9, "payne": 0.4}, 3.4, dado=dado)
    h.trazos([(B([(-70, -44), (-60, 9)]), 7), (B([(50, -48), (56, 10)]), 7), (B(curva([(-150, 36), (-260, 70), (-330, 50)], 24)), 3)], dado)
    # peces y estrella
    for x, y, g, e in ((420, 800, 0.25, 1.0), (620, 900, -0.4, 1.25), (980, 840, 0.1, 0.8), (1700, 940, 0.5, 1.2)):
        P = Vista(x, y, e, g)
        h.lavar("indigo", poligono(list(map(tuple, P(redondo(4, 22, 74, 9))))), 0.5)
        h.forma([P(cerrada([(-62, 0), (-20, -23), (34, -17), (62, 0), (34, 17), (-20, 23)])), P([(-56, 0), (-96, -25), (-84, 0), (-96, 25)])], {"payne": 0.30, "turquesa": 0.18}, 3.0, dado=dado)
        h.trazos([(P(redondo(42, -4, 3.4)), 3), (P(curva([(24, -15), (18, 0), (24, 15)], 12)), 2)], dado)
    E = Vista(270, 960, 1.2, 0.3)
    h.forma(E([(math.cos(a) * r, math.sin(a) * r) for a, r in ((i * math.pi / 5, 56 if i % 2 == 0 else 21) for i in range(10))]), {"siena": 0.8, "rojo": 0.35}, 3.2, dado=dado)


def m1(t):
    """El mar se fue: el fondo quedo seco hasta el horizonte."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(56 + h.v)
    h.calco("seco", fondo_seco)
    # una raya blanca en el horizonte: ya viene
    alta = 3 + 26 * (t / 3) ** 2.2
    x = np.linspace(-20, AN + 20, 160)
    cresta = np.stack([x, 430 - alta * (1 + 0.16 * np.sin(x / 90 + 2 * t) + 0.10 * np.sin(x / 37 - 3 * t))], -1)
    m = poligono(list(map(tuple, cresta)) + [(AN + 20, 434), (-20, 434)])
    h.quitar(m, 0.97)
    h.p["indigo"] += m * escalon(430 - alta * 0.55, 430, YY) * 1.1
    h.p["verde"] += m * escalon(430 - alta * 0.6, 430, YY) * 0.4
    h.trazos([(cresta, 1.2 + alta * 0.05)], dado, 0.3)
    F = Vista(800, 650, 0.92)
    h.p["indigo"] += h.temblar(poligono(list(map(tuple, F([(-20, 0), (20, 0), (60, 170), (-10, 170)])))), 1) * 0.35
    h.forma([F(p) for p in figura()], {"tinta": 0.75, "indigo": 0.5}, 0)
    gato_sentado(h, Vista(884, 652, 0.36), {"tinta": 0.7, "siena": 0.5}, 2, dado=dado, rayas=False, cola=math.sin(7 * t))
    # las aves huyen tierra adentro
    fijo, aves = AZAR(53), []
    for i in range(30):
        x, y, e = fijo.uniform(300, 1620), fijo.uniform(110, 390), fijo.uniform(0.4, 1.6)
        k = 1 + 0.35 * t * e
        aves.append((960 + (x - 960) * k, 420 + (y - 420) * k - 20 * t, e * k, math.sin(13 * t + i * 1.7)))
    gaviotas(h, aves, dado)
    h.oscurecer(escalon(0.35, 1.0, np.hypot((XX - 960) / 1100, (YY - 480) / 640)), 0.45)
    return h.ver()


def orilla_oscura(h):
    dado = AZAR(62 + h.v)
    negro = {"tinta": 0.85, "indigo": 0.6}
    for px, py, e, tu, s in ((250, 1010, 0.62, 90, 1), (430, 960, 0.45, 60, -1), (1590, 1000, 0.62, 80, -1), (1760, 960, 0.46, 70, 1)):
        palmera(h, Vista(px, py, e, 0, s), 520, tu, AZAR(px), negro, negro, 2.4, 10)
    h.forma([Vista(960, 1010, 0.62)(p) for p in figura()], negro, 0)
    gato_sentado(h, Vista(1012, 1012, 0.25), negro, 2, dado=dado, rayas=False)


def m2(t):
    """Vuelve como una pared. Dentro del agua hay gente."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(60 + h.v)
    h.calco("cielo pared", lambda o: cielo_claro(o, {"indigo": 1.0, "violeta": 0.7}, {"siena": 0.5, "violeta": 0.4}, 0.5, 33, 420))
    alto = llaves(t, (0, 540), (1.6, 240), (3.0, 60), (9, 60))
    x = np.linspace(-40, AN + 40, 220)
    filo = alto + 50 * np.sin(x / 300 + 0.6 + 0.5 * t) + 26 * np.sin(x / 120 + 1.0 + 1.6 * t) + 9 * np.sin(x / 41 - 3 * t)
    lomo = np.stack([x, filo], -1)
    pared = poligono(list(map(tuple, lomo)) + [(AN + 40, 880), (-40, 880)])
    h.quitar(pared, 0.98)
    top = np.interp(XX[0], x, filo)[None].astype(np.float32)
    k = np.clip((YY - top) / (880 - top), 0, 1)
    h.lavar("indigo", pared, 0.70, semilla=1, mancha=0.45)
    h.lavar("verde", pared * (1 - k) ** 1.2, 0.95, semilla=2, mancha=0.5)
    h.lavar("payne", pared * k ** 1.5, 0.95, semilla=3)
    franjas = []
    for i in range(0, 34, 2):
        bx = -160 + i * 66
        f = lambda s, w: (bx + w + (bx + w - 960) * 0.10 * (1 - s) + 22 * math.sin(s * 6 + i * 1.3 - 3.4 * t), 880 - s * (880 - alto))
        franjas.append([f(s, 0) for s in np.linspace(0, 1, 26)] + [f(s, 44) for s in np.linspace(1, 0, 26)])
    h.lavar("indigo", poligono(*franjas) * pared, 0.75, semilla=5, borde=1.0, tiembla=2.6)
    h.trazos([(np.array(p[:26])[dado.integers(0, 6):], dado.uniform(1.6, 3.4)) for p in franjas], dado, 0.4)
    # los ahogados: sombras de pie dentro de la pared
    fijo, gente = AZAR(66), []
    for i in range(15):
        px = 90 + i * 126 + fijo.normal(0, 26) + 12 * math.sin(1.1 * t + i)
        V = Vista(px, 830 - fijo.uniform(0, 200) + (alto - 240) * 0.55, fijo.uniform(1.0, 1.7) * (0.92 + 0.05 * t), fijo.normal(0, 0.05) + 0.03 * math.sin(1.4 * t + i))
        gente += [list(map(tuple, V(p))) for p in figura(brazos=0.5 + 0.4 * math.sin(1.7 * t + i))]
    g = h.temblar(borroso(poligono(*gente), 2.2), 0.7) * pared
    ve = suave(0.5, 1.5, t)
    h.quitar(np.clip(borroso(g, 16) - g, 0, 1) * pared, 0.35 * ve)
    h.p["tinta"] += g * 0.55 * ve
    h.p["indigo"] += g * 0.5 * ve
    espuma(h, lomo + (0, 6), 40, dado, 900)
    dedos = []
    for _ in range(90):
        q = fijo.integers(0, 220)
        a, l = lomo[q], fijo.uniform(40, 170) * (0.7 + 0.3 * math.sin(3 * t + q))
        dedos.append((curva([a, (a[0] + 8, a[1] + l * 0.5), (a[0] - 4, a[1] + l)], 14), fijo.uniform(3, 10)))
    h.trazos(dedos, dado, 0.1, True, 0.7, blanco=True)
    m = escalon(866, 872, YY + 8 * ruido(27, 200, caida=3.5))
    h.quitar(m, 0.98)
    h.lavar("sepia", m, 0.75, semilla=1, tiembla=0)
    h.lavar("violeta", m, 0.60, semilla=2, tiembla=0)
    espuma(h, np.stack([x, 868 + 9 * np.sin(x / 90 + 3 * t)], -1), 30, dado, 620)
    h.calco("orilla", orilla_oscura)
    h.oscurecer(escalon(0.45, 1.05, np.hypot((XX - 960) / 1150, (YY - 520) / 700)), 0.5)
    # la cresta cae encima de todo
    cae = llaves(t, (0, -200), (2.2, -200), (3.25, 1250), (9, 1250))
    if cae > -150:
        labio = np.stack([x, cae + 90 * np.sin(x / 260 + 1) + 40 * np.sin(x / 90 + 4 * t)], -1)
        tela = poligono(list(map(tuple, labio)) + [(AN + 40, -20), (-40, -20)])
        h.quitar(tela, 0.93)
        h.lavar("indigo", tela * np.clip(0.4 + 0.5 * ruido(21, 60, caida=2.8), 0, 2), 0.22, semilla=3)
        espuma(h, labio, 90, dado, 520)
    img = h.ver()
    negro = suave(3.15, 3.9, t)
    if negro > 0:
        n = escalon(0, 0.55, negro * 2.6 - 1.4 + 0.13 * ruido(12, 330, caida=4.4) + 0.03 * ruido(15, 80, caida=4.2) + 0.9 * YY / AL)
        img = img * np.exp(-2.9 * n * (1 + 0.05 * GRANO))[..., None]
    return img


# ==================== FINAL ====================
def loma(h, puntos, cargas, dado, semilla=1):
    p = curva(puntos, 120)
    p[:, 1] += AZAR(semilla).normal(0, 2.4, 120)
    m = h.forma(list(map(tuple, p)) + [(AN + 60, AL + 40), (-60, AL + 40)], cargas, 3.0, semilla=semilla, dado=dado, seco=0.3)
    pasto = []
    g = AZAR(semilla + 9)
    for _ in range(260):
        x = g.uniform(0, AN)
        y = np.interp(x, p[:, 0], p[:, 1]) + g.random() ** 1.5 * 260
        l = 12 + 20 * (y / AL)
        pasto.append((curva([(x, y), (x + g.normal(0, 4), y - l * 0.6), (x + g.normal(2, 9), y - l)], 8), 2.0))
    h.trazos(pasto, dado, 0.1, True, 0.7)
    return m


def tarde_del_faro(h):
    dado = AZAR(70 + h.v)
    cielo_claro(h, {"indigo": 0.95, "violeta": 0.50}, {"siena": 0.55, "rosa": 0.45, "ambar": 0.10}, 0.45, 35, 680)
    estrellas(h, 60, 330)
    mar_quieto(h, 690, {"indigo": 0.80, "violeta": 0.40, "rosa": 0.10}, dado, (420, 120), 50)
    loma(h, [(-60, 980), (250, 905), (620, 800), (1000, 730), (1330, 716), (1600, 760), (1980, 880)], {"indigo": 0.75, "hoja": 0.65, "sepia": 0.3}, dado)
    faro(h, Vista(1290, 742, 1.12), 0.0, dado, sombra=0.25)
    camino = curva([(700, 1090), (860, 960), (900, 890), (1060, 830), (1170, 770), (1250, 742)], 40)
    ancho = np.linspace(100, 12, 40)[:, None]
    pc = np.vstack([camino - ancho * (1, 0.1), (camino + ancho * (1, 0.1))[::-1]])
    h.forma(list(map(tuple, pc)), {"sepia": 0.55, "violeta": 0.35, "ocre": 0.2}, 1.8, dado=dado)
    F = Vista(812, 962, 1.02)
    h.forma([F(p) for p in figura()], {"tinta": 0.80, "indigo": 0.55}, 0)


def f1(t):
    """El faro apagado, al caer la tarde."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(76 + h.v)
    h.calco("tarde", tarde_del_faro)
    gato_sentado(h, Vista(914, 968, 0.46), {"siena": 0.75, "sepia": 0.45, "payne": 0.5}, 2.6, dado=dado, cola=0.4 + math.sin(2.0 * t))
    aves = [(1150 + 55 * i + 60 * t, 300 + 26 * (i % 3) - 9 * t, 0.6 + 0.12 * (i % 3), math.sin(8 * t + 2 * i)) for i in range(5)]
    gaviotas(h, aves, dado)
    h.oscurecer(escalon(0.5, 1.15, np.hypot((XX - 1100) / 1150, (YY - 480) / 700)), 0.40)
    h.oscurecer(np.ones((AL, AN), np.float32), 0.35 * suave(0.5, 5, t))
    return h.ver()


def estrellas(h, cuantas, hasta):
    g = AZAR(77)
    im = lienzo()
    d = ImageDraw.Draw(im)
    for _ in range(cuantas):
        x, y, r = g.uniform(30, AN - 30), g.uniform(30, hasta), g.uniform(1.0, 3.2)
        d.ellipse(((x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS), fill=255)
    h.quitar(a_mapa(im), 0.95)


def lente_quieta(h):
    dado = AZAR(80 + h.v)
    cielo_claro(h, {"indigo": 1.05, "violeta": 0.55}, {"violeta": 0.4, "siena": 0.4, "rosa": 0.3}, 0.4, 35, 900)
    mar_quieto(h, 800, {"indigo": 0.95, "violeta": 0.4}, dado, None, 30)
    L = Vista(960, 520, 1.0)
    # montura de bronce y prismas de vidrio
    h.forma(L(np.array(LENTE) * (1.09, 1.07)), {"ocre": 0.7, "sepia": 0.55}, 6, semilla=4, dado=dado)
    h.forma(L(LENTE), {"turquesa": 0.22, "payne": 0.20}, 5, dado=dado)
    dentro = poligono(list(map(tuple, L(LENTE))))
    h.trazos([(L(redondo(x, y, 7)), 3) for x, y in ((-262, -300), (262, -300), (-262, 296), (262, 296), (0, -386), (0, 380), (-296, 0), (296, 0))], dado)
    for i, r in enumerate((250, 205, 160, 115, 72)):
        aro = np.clip(poligono(list(map(tuple, L(redondo(0, 0, r * 0.98, r * 1.16, 70))))) - poligono(list(map(tuple, L(redondo(0, 0, (r - 23) * 0.98, (r - 23) * 1.16, 70))))), 0, 1)
        h.lavar("verde", aro * dentro, 0.36, semilla=i, tiembla=0.6)
        h.lavar("payne", aro * dentro * escalon(900, 1160, XX), 0.28, semilla=i, tiembla=0.6)
        h.trazos([(L(redondo(0, 0, r * 0.98, r * 1.16, 80)), 3.0), (L(redondo(0, 0, (r - 23) * 0.98, (r - 23) * 1.16, 80)), 1.7)], dado, 0.12)
    for y in (-344, -326, -308, 308, 326, 344):
        w = 150 if abs(y) > 330 else 205
        h.trazos([(L(curva([(-w, y), (0, y - 14 * np.sign(-y)), (w, y)], 30)), 2.2)], dado, 0.1)
    h.trazos([(L([(x, y), (x + 60, y - 96)]), 7) for x, y in ((-214, -196), (-196, -170), (120, 250))], dado, 0.0, True, 0.5, blanco=True)


LENTE = cerrada([(-220, -330), (0, -372), (220, -330), (270, -160), (282, 0), (270, 160), (220, 330), (0, 368), (-220, 330), (-270, 160), (-282, 0), (-270, -160)])


def linterna(h):
    dado = AZAR(86 + h.v)
    cx = 960
    h.forma([(cx - 250, 890), (cx + 250, 890), (cx + 300, 1100), (cx - 300, 1100)], {"payne": 1.1, "rojo": 0.3}, 5, dado=dado)
    h.forma([(cx - 290, 890), (cx + 290, 890), (cx + 290, 930), (cx - 290, 930)], {"ocre": 0.6, "sepia": 0.5}, 4.6, dado=dado)
    for x, w in ((110, 26), (560, 20), (1360, 20), (1810, 26)):
        h.forma([(x - w, -20), (x + w, -20), (x + w, 1100), (x - w, 1100)], {"payne": 1.2, "rojo": 0.55}, 5, semilla=x % 4, dado=dado)
        h.trazos([(redondo(x, y, 6), 2.6) for y in range(130, 1080, 150)], dado, 0, False, 0.6, blanco=True)
    for y, w in ((150, 13), (840, 15)):
        for a, b in ((-20, 540), (1380, 1940)):
            h.forma([(a, y - w), (b, y - w), (b, y + w), (a, y + w)], {"payne": 1.2, "rojo": 0.5}, 4, dado=dado)
    h.forma([(-20, -20), (1940, -20), (1940, 62), (1500, 84), (960, 96), (420, 84), (-20, 62)], {"rojo": 0.9, "payne": 0.8}, 5, dado=dado)


def f2(t):
    """La lampara se prende sola. No hay nadie adentro."""
    h = Hoja(int(t * 15 + 0.01))
    dado = AZAR(84 + h.v)
    cx, cy = 960, 520
    h.calco("lente", lente_quieta)
    L = llaves(t, (0, 0), (1.0, 0), (1.08, 0.35), (1.25, 0.05), (1.4, 0.05), (1.5, 0.6), (1.7, 0.25), (3.0, 1.0), (9, 1.0))
    if L > 0:
        # la luz nace en el centro y mancha el papel mojado
        r = 0.35 + 0.65 * L
        luz = np.clip(1.25 * brillo(cx, cy, 200 * r, 0.85) + 0.75 * brillo(cx, cy, 470 * r) + 0.10 * ruido(33, 60, caida=3) * brillo(cx, cy, 460 * r), 0, 1)
        h.quitar(luz, 0.90 * min(1, 1.6 * L))
        h.lavar("ambar", np.clip(brillo(cx, cy, 520 * r) - brillo(cx, cy, 170 * r, 0.85), 0, 1), 0.85 * L, semilla=2, borde=0.2, tiembla=0, mancha=0.5)
        h.lavar("siena", np.clip(brillo(cx, cy, 620 * r) - brillo(cx, cy, 330 * r), 0, 1), 0.42 * L, semilla=3, borde=0.2, tiembla=0, mancha=0.6)
        h.quitar(brillo(cx, cy, 92 * r, 0.8), L)
        rayos = []
        for i in range(30):
            a = i * math.tau / 30 + 0.1 + 0.35 * t
            r0, r1 = (120 + 16 * (i % 2)) * r, (330 + 160 * ((i * 7) % 5) / 5) * r
            rayos.append(([(cx + r0 * math.cos(a), cy + r0 * 1.1 * math.sin(a)), (cx + r1 * math.cos(a), cy + r1 * math.sin(a))], 3.2))
        h.trazos(rayos, dado, 0.2, True, 0.75 * L, blanco=True)
        V = Vista(cx, cy)
        h.trazos([(V(redondo(0, 0, q * 0.98, q * 1.16, 80)), 2.4) for q in (250, 205, 160, 115)], dado, 0.2, False, 0.8)
    h.calco("linterna", linterna)
    h.p["ambar"] += brillo(cx, cy, 720) * 0.22 * L
    h.oscurecer(1 - np.clip(brillo(cx, cy, 300 + 460 * L) * 1.15, 0, 1) * (0.25 + 0.75 * L), 0.95 - 0.20 * L)
    return h.ver()


def isla_de_noche(h):
    dado = AZAR(90 + h.v)
    cielo_claro(h, {"indigo": 1.35, "payne": 0.5, "violeta": 0.35}, {"indigo": 0.75, "violeta": 0.65, "rosa": 0.22}, 0.35, 35, 420)
    estrellas(h, 170, 330)
    mar_quieto(h, 400, {"indigo": 1.15, "payne": 0.35, "verde": 0.18}, dado, None, 110)
    # la isla, vista desde lo alto
    costa = cerrada([(360, 700), (470, 610), (690, 560), (900, 505), (1090, 488), (1290, 520), (1480, 590), (1600, 680), (1530, 775), (1330, 838), (1040, 868), (720, 850), (480, 792)], 260)
    ola_ = costa.copy()
    ola_[:, 0] = 980 + (ola_[:, 0] - 980) * 1.035
    ola_[:, 1] = 690 + (ola_[:, 1] - 690) * 1.06 + 4
    h.forma(list(map(tuple, ola_)), {"turquesa": 0.50, "indigo": 0.05}, 0)
    h.forma(list(map(tuple, costa)), {"ocre": 0.42, "violeta": 0.12}, 3.2, dado=dado)
    espuma(h, ola_[:260], 7, dado, 330)
    monte = curva([(440, 742), (520, 662), (640, 628), (760, 590), (850, 560), (930, 480), (1010, 424), (1080, 410), (1150, 428), (1210, 500), (1300, 560), (1420, 600), (1540, 700)], 90)
    pie = curva([(1540, 706), (1420, 780), (1100, 812), (760, 800), (540, 770), (440, 742)], 60)
    tierra = np.vstack([monte, pie])
    m = h.forma(list(map(tuple, tierra)), {"indigo": 0.75, "hoja": 0.85, "payne": 0.2}, 3.4, dado=dado)
    g = AZAR(91)
    copas = []
    for _ in range(420):
        x = g.uniform(470, 1520)
        ya = np.interp(x, monte[:, 0], monte[:, 1])
        y = ya + 30 + g.random() * (795 - ya - 36)
        if m[int(min(AL - 1, y)), int(x)] > 0.9 and abs(x - 1080) + abs(y - 430) > 130:
            r = 7 + 11 * (y - 400) / 400
            copas.append((redondo(x, y, r, r * 0.8, 14, math.pi * 0.9, math.pi * 2.15) + g.normal(0, 1.2, (14, 2)), 2.2))
    h.trazos(copas, dado, 0.15, True, 0.9)
    faro(h, Vista(1076, 424, 0.50), 1.0, dado, 4.2)
    return ola_


FARO = np.array([1076, 424]) + 0.5 * np.array([0, -483])


def gente_en_la_orilla(h, ola_):
    g, gente = AZAR(95), []
    for i in range(26):
        q = int(g.integers(120, 250)) if i % 3 else int(g.integers(0, 260))
        x, y = ola_[q]
        V = Vista(x + g.normal(0, 12), y + g.uniform(4, 26), 0.22 + 0.17 * (y - 480) / 400)
        gente += [list(map(tuple, V(p))) for p in figura()]
    mg = poligono(*gente)
    h.p["tinta"] += mg * 1.3
    h.quitar(np.clip(np.roll(mg, 2, 0) - mg, 0, 1), 0.35)


def f3(t):
    """La camara se aleja: la isla sola, con el faro encendido."""
    h = Hoja(int(t * 15 + 0.01))
    ola_ = h.calco("isla", isla_de_noche)
    lx, ly = FARO
    h.oscurecer(np.clip(np.hypot((XX - lx) / 900, (YY - ly) / 620), 0, 1) ** 1.2, 0.42)
    # dos rayos de papel limpio que giran en la noche
    a = 0.35 + 0.80 * t
    for s in (1, -1):
        u = np.array([math.cos(a), 0.30 * math.sin(a)]) * s
        largo = np.linalg.norm(u)
        u = u / largo
        n = np.array([-u[1], u[0]])
        ancho = 90 + 85 / (0.3 + largo)
        mr = borroso(poligono([tuple(q) for q in (FARO + n * 4, FARO + u * 1700 + n * ancho, FARO + u * 1700 - n * ancho, FARO - n * 4)]), 7)
        d = np.abs((XX - lx) * u[0] + (YY - ly) * u[1])
        mr = mr * np.exp(-d / (150 + 640 * largo)) * np.clip(1 + 0.18 * ruido(33, 60, caida=3), 0, 1.5)
        h.quitar(np.clip(mr * 1.25, 0, 1), 0.88)
        h.p["ambar"] += mr * 0.42
    frente = max(0.0, math.sin(a) ** 2) ** 6
    h.quitar(np.clip(brillo(lx, ly, 74 + 60 * frente) * 1.2, 0, 1), 0.9)
    h.p["ambar"] += brillo(lx, ly, 120 + 70 * frente) * 0.42
    h.quitar(brillo(lx, ly, 20 + 14 * frente), 1.0)
    # en toda la orilla hay gente parada, mirando el faro
    h.calco("gente", lambda o: gente_en_la_orilla(o, ola_))
    return agua(h.ver(), suave(7.0, 8.9, t) if t > 7 else 0, FARO)





TOMAS = {f.__name__: f for f in (t1, t2, t3, t4, t5, t6, t7, t8, t9, d1, d2, d3, d4, m1, m2, f1, f2, f3)}

