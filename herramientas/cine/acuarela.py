# Tinta y acuarela: papel, pigmentos, pincel y mar. Lo usan todas las tomas.
# Cada dibujo se guarda como capas de pigmento sobre papel.
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from toma import suave

AN, AL = 1920, 1080
SS = 2
AQUI = os.path.dirname(os.path.abspath(__file__))
LETRA = ImageFont.truetype(os.path.join(AQUI, "../../interfaz/Kalam-Regular.ttf"), 44)

# cuanto absorbe cada pigmento del rojo, verde y azul
PIGMENTO = {
    "indigo": (1.55, 1.02, 0.52),
    "payne": (1.40, 1.22, 0.98),
    "verde": (1.45, 0.42, 0.55),
    "rojo": (0.22, 1.60, 1.55),
    "ambar": (0.02, 0.34, 1.35),
    "sepia": (0.75, 1.05, 1.40),
    "siena": (0.06, 0.72, 1.55),
    "ocre": (0.10, 0.30, 0.78),
    "violeta": (0.78, 1.20, 0.50),
    "turquesa": (1.35, 0.26, 0.22),
    "rosa": (0.04, 0.85, 0.55),
    "hoja": (1.05, 0.34, 1.30),
    "tinta": (2.7, 2.6, 2.35),
}
NOMBRES = list(PIGMENTO)
ABSORBE = np.array([PIGMENTO[n] for n in NOMBRES], np.float32)
YY, XX = np.mgrid[0:AL, 0:AN].astype(np.float32)


# ---------------- ruido y papel ----------------
def nube(semilla, tam, caida=1.9, estira=(1, 1)):
    """Ruido suave que se repite, con manchas de hasta `tam` pixeles."""
    r = np.fft.rfft2(np.random.default_rng(semilla).normal(size=(AL, AN)))
    fy = np.fft.fftfreq(AL)[:, None] * tam * estira[1]
    fx = np.fft.rfftfreq(AN)[None] * tam * estira[0]
    n = np.fft.irfft2(r / (1 + fx ** 2 + fy ** 2) ** (caida / 2), s=(AL, AN))
    return ((n - n.mean()) / n.std()).astype(np.float32)


GUARDADO = {}


def ruido(*clave, **mas):
    k = (clave, tuple(sorted(mas.items())))
    if k not in GUARDADO:
        GUARDADO[k] = nube(*clave, **mas)
    return GUARDADO[k]


TODO = (slice(0, AL), slice(0, AN))


def caja(m, margen=0):
    """La parte de la imagen donde hay algo, en multiplos de 8."""
    y = np.flatnonzero(m.any(1))
    if len(y) == 0:
        return None
    x = np.flatnonzero(m[y[0]:y[-1] + 1].any(0))
    y0, y1 = max(0, y[0] - margen) // 8 * 8, min(AL, (y[-1] + margen) // 8 * 8 + 8)
    x0, x1 = max(0, x[0] - margen) // 8 * 8, min(AN, (x[-1] + margen) // 8 * 8 + 8)
    return slice(y0, y1), slice(x0, x1)


def difuminar(m, sigma):
    """Desenfoque. Si es grande, se hace en chico."""
    f = 4 if sigma >= 5 else 1
    orilla = int(3 * sigma) // 8 * 8 + 8
    m = np.pad(m, orilla, mode="edge")
    alto, ancho = m.shape
    if f > 1:
        m = m.reshape(alto // f, f, ancho // f, f).mean((1, 3))
    fy = np.fft.fftfreq(m.shape[0])[:, None].astype(np.float32)
    fx = np.fft.rfftfreq(m.shape[1])[None].astype(np.float32)
    g = np.exp(-2 * (math.pi * sigma / f) ** 2 * (fx ** 2 + fy ** 2))
    r = np.fft.irfft2(np.fft.rfft2(m) * g, s=m.shape).astype(np.float32)
    if f > 1:
        r = np.asarray(Image.fromarray(r).resize((ancho, alto), Image.BICUBIC))
    return r[orilla:-orilla, orilla:-orilla]


def borroso(m, sigma):
    r = np.zeros((AL, AN), np.float32)
    c = caja(m, int(4 * sigma) + 4)
    if c:
        r[c] = difuminar(m[c], sigma)
    return r


def tomar(m, x, y):
    x = np.clip(x, 0, AN - 1.001)
    y = np.clip(y, 0, AL - 1.001)
    xi, yi = x.astype(np.int32), y.astype(np.int32)
    fx, fy = x - xi, y - yi
    i = yi * AN + xi
    p = m.ravel()
    a = p.take(i)
    b = p.take(i + AN)
    a += (p.take(i + 1) - a) * fx
    b += (p.take(i + AN + 1) - b) * fx
    return (a + (b - a) * fy).astype(np.float32)


def escalon(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


GRANO = 0.65 * ruido(1, 5, caida=1.6) + 0.35 * ruido(2, 2.2, caida=1.0)
FIBRA = ruido(3, 60, caida=1.4)
PAPEL = np.array([0.955, 0.925, 0.855], np.float32) * (1 + 0.012 * GRANO + 0.012 * FIBRA)[..., None]


# ---------------- trazos ----------------
def lienzo():
    return Image.new("L", (AN * SS, AL * SS), 0)


def a_mapa(im):
    return np.asarray(im.reduce(SS), np.float32) / 255


def poligono(*formas):
    r = np.zeros((AL, AN), np.float32)
    todos = np.concatenate([np.asarray(p, float).reshape(-1, 2) for p in formas])
    x0, y0 = np.clip(np.floor(todos.min(0)) - 1, 0, (AN, AL)).astype(int)
    x1, y1 = np.clip(np.ceil(todos.max(0)) + 2, 0, (AN, AL)).astype(int)
    if x1 <= x0 or y1 <= y0:
        return r
    im = Image.new("L", (int(x1 - x0) * SS, int(y1 - y0) * SS), 0)
    d = ImageDraw.Draw(im)
    for p in formas:
        d.polygon([((x - x0) * SS, (y - y0) * SS) for x, y in p], fill=255)
    r[y0:y1, x0:x1] = a_mapa(im)
    return r


def curva(puntos, n=160):
    """Curva suave que pasa por los puntos."""
    p = np.array(puntos, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    s = np.linspace(0, len(p) - 3 - 1e-6, n)
    i = s.astype(int)
    f = (s - i)[:, None]
    a, b, c, d = p[i], p[i + 1], p[i + 2], p[i + 3]
    return 0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3)


def pincel(d, puntos, grueso, dado, seco=0.0, afila=True):
    """Linea de tinta: engorda y adelgaza, y si va seca se corta."""
    p = np.array(puntos, float)
    n = len(p)
    if n < 2:
        return
    s = np.linspace(0, 1, n)
    f = dado.uniform(0, 6.3, 3)
    ancho = grueso * (0.72 + 0.30 * np.sin(s * 7 + f[0]) + 0.18 * np.sin(s * 19 + f[1]))
    if afila:
        ancho *= np.clip(np.sin(s * math.pi) * 2.2, 0.12, 1)
    corta = np.sin(s * 31 + f[2]) + np.sin(s * 13 + f[0]) * 0.8
    for i in range(n - 1):
        if seco and corta[i] > 1.75 - seco * 2:
            continue
        r = max(0.35, ancho[i]) * SS / 2
        x0, y0, x1, y1 = p[i][0] * SS, p[i][1] * SS, p[i + 1][0] * SS, p[i + 1][1] * SS
        d.line((x0, y0, x1, y1), fill=255, width=max(1, int(round(2 * r))))
        d.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill=255)


# ---------------- la hoja ----------------
class Tarro(dict):
    """Los pigmentos. Cada uno se crea cuando se usa por primera vez."""
    def __missing__(self, n):
        self[n] = np.zeros((AL, AN), np.float32)
        return self[n]


CALCOS = {}


class Hoja:
    def __init__(self, dibujo):
        self.p = Tarro()
        self.k = None
        self.d = dibujo
        self.v = dibujo // 3 % 4          # el temblor de la mano: cuatro versiones que se repiten
        self.tx = 3.4 * ruido(40 + self.v, 60, caida=3.6) + 0.8 * ruido(50 + self.v, 12, caida=3.0)
        self.ty = 3.4 * ruido(60 + self.v, 60, caida=3.6) + 0.8 * ruido(70 + self.v, 12, caida=3.0)

    def calco(self, nombre, pintar, guardar=True):
        """Pinta lo que no se mueve en una hoja aparte y la guarda para los demas dibujos."""
        clave = (nombre, self.v)
        listo = CALCOS.get(clave)
        if listo is None:
            o = Hoja(self.d)
            o.k = np.ones((AL, AN), np.float32)
            algo = pintar(o)
            listo = (o.k.astype(np.float16), {n: m.astype(np.float16) for n, m in o.p.items()}, algo)
            if guardar:
                CALCOS[clave] = listo
        k, capas, algo = listo
        k = k.astype(np.float32)
        for n in self.p:
            self.p[n] *= k
        if self.k is not None:
            self.k *= k
        for n, m in capas.items():
            self.p[n] += m
        return algo

    def temblar(self, m, cuanto=1.0):
        r = np.zeros((AL, AN), np.float32)
        c = caja(m, int(16 * cuanto) + 2)
        if c:
            r[c] = tomar(m, XX[c] + self.tx[c] * cuanto, YY[c] + self.ty[c] * cuanto)
        return r

    def quitar(self, m, cuanto=1.0):
        """Reserva: deja ver el papel."""
        c = caja(m)
        if not c:
            return
        k = 1 - np.clip(m[c], 0, 1) * np.float32(cuanto)
        for n in self.p:
            self.p[n][c] *= k
        if self.k is not None:
            self.k[c] *= k

    def lavar(self, pigmento, m, carga, borde=0.8, semilla=0, grano=0.16, mancha=0.30, tiembla=1.6):
        """Aguada: el pigmento se junta en el borde y en los valles del papel."""
        if tiembla:
            m = self.temblar(m, tiembla)
        c = caja(m)
        if not c:
            return
        filo = np.clip(m[c] - borroso(m, 5.5)[c], 0, 1) * 1.6
        ancho = np.clip(m[c] - borroso(m, 26)[c], 0, 1) * 0.5
        agua = 1 + mancha * 0.7 * ruido(80 + semilla, 200, caida=3.2)[c] + mancha * 0.40 * ruido(90 + semilla, 40, caida=2.6)[c]
        dens = carga * m[c] * np.clip(agua, 0.25, 2.2) * (1 + borde * 2 * (filo + ancho))
        self.p[pigmento][c] += np.maximum(dens * (1 + grano * GRANO[c]), 0)

    def tinta(self, m, carga=1.0, seco=0.25, tiembla=0.8):
        m = self.temblar(m, tiembla)
        c = caja(m)
        if c:
            hueco = np.clip(1 - seco * np.clip(GRANO[c] - 0.4, 0, 2), 0.1, 1)
            self.p["tinta"][c] += m[c] * carga * hueco

    def ver(self):
        img = np.empty((AL, AN, 3), np.float32)
        for c in range(3):
            total = np.zeros((AL, AN), np.float32)
            for n, m in self.p.items():
                total += m * np.float32(PIGMENTO[n][c])
            img[..., c] = PAPEL[..., c] * np.exp(-total)
        return img

    def forma(self, puntos, cargas, linea=3.0, semilla=0, borde=0.8, tiembla=0.5, quita=0.97, dado=None, seco=0.06, afila=False):
        """Pinta una figura: limpia el papel, pone las aguadas y la contornea con tinta."""
        lista = [puntos] if np.ndim(puntos[0]) == 1 else puntos
        lista = [list(map(tuple, p)) for p in lista]
        m = poligono(*lista)
        t = self.temblar(m, tiembla)
        self.quitar(t, quita)
        for i, (pigmento, carga) in enumerate(cargas.items()):
            self.lavar(pigmento, t, carga, borde, semilla + i, tiembla=0)
        if linea:
            self.trazos([(p + [p[0]], linea) for p in lista], dado, seco, afila)
        return m

    def trazos(self, lista, dado=None, seco=0.1, afila=False, carga=1.0, tiembla=0.35, blanco=False):
        """Lineas de tinta. En blanco, son lineas de papel limpio."""
        dado = dado or np.random.default_rng(700 + self.d // 3)
        im = lienzo()
        d = ImageDraw.Draw(im)
        for p, ancho in lista:
            pincel(d, p, ancho, dado, seco, afila)
        m = a_mapa(im)
        if blanco:
            self.quitar(self.temblar(m, tiembla), carga)
        else:
            self.tinta(m, carga, 0.2, tiembla)

    def oscurecer(self, m, cuanto):
        """Sombra de noche con pinceladas grandes."""
        trazo = np.clip(1 + 0.25 * ruido(18, 110, caida=2.8, estira=(1.6, 0.8)), 0.3, 1.8) * (1 + 0.10 * GRANO)
        self.p["indigo"] += m * cuanto * 0.85 * trazo
        self.p["payne"] += m * cuanto * 0.75 * trazo

    def terminar(self, con_borde=1.0):
        return enmarcar(self.ver(), con_borde)


ORILLA = np.minimum(np.minimum(XX, AN - XX), np.minimum(YY, AL - YY)) + 7 * ruido(19, 90, caida=3.4) + 1.6 * ruido(16, 16, caida=2.8)
VINETA = (1.02 - 0.10 * ((XX / AN - 0.5) ** 2 + (YY / AL - 0.5) ** 2))[..., None]


def enmarcar(img, con_borde=1.0):
    """Papel con la orilla irregular sin pintar."""
    m = escalon(20, 32, ORILLA + 60 * (1 - con_borde))[..., None]
    return np.clip((PAPEL * (1 - m) + img * m) * VINETA, 0, 1)


class Vista:
    """Mueve, agranda, gira o voltea un dibujo hecho alrededor del cero."""
    def __init__(self, x, y, escala=1.0, giro=0.0, espejo=1):
        self.x, self.y, self.e, self.s = x, y, escala, espejo
        self.c, self.n = math.cos(giro), math.sin(giro)

    def __call__(self, puntos):
        p = np.array(puntos, float) * self.e
        px = p[..., 0] * self.s
        return np.stack([self.x + px * self.c - p[..., 1] * self.n, self.y + px * self.n + p[..., 1] * self.c], -1)


def redondo(x, y, rx, ry=None, n=40, desde=0.0, hasta=math.tau):
    a = np.linspace(desde, hasta, n)
    return np.stack([x + rx * np.cos(a), y + (ry or rx) * np.sin(a)], -1)


def cerrada(puntos, n=160):
    """Curva suave cerrada."""
    p = list(puntos)
    return curva(p[-1:] + p + p[:2], n * (len(p) + 2) // len(p))[n // len(p): n // len(p) + n + 1]


def brillo(x, y, radio, aplasta=1.0):
    fx = np.exp(-((XX[0] - x) / radio) ** 2)
    fy = np.exp(-((YY[:, 0] - y) * aplasta / radio) ** 2)
    return (fy[:, None] * fx[None]).astype(np.float32)


# ---------------- mar ----------------
CAPAS = [
    # base, alto, largo, velocidad, fase, carga, cuanto sube al centro
    (742, 20, 330, 60, 0.4, 0.55, 62),
    (800, 34, 520, 95, 2.0, 0.75, 62),
    (905, 48, 720, 150, 4.1, 0.95, 0),
    (1020, 58, 980, 230, 1.1, 1.25, 0),
]


def ola(capa, t, n=420, capas=CAPAS):
    base, alto, largo, vel, fase, _, loma = capas[capa]
    x = np.linspace(-160, AN + 160, n)
    k = math.tau / largo
    f = k * (x + vel * t) + fase
    y = np.cos(f) + 0.34 * np.cos(2.3 * f + 1.7) + 0.16 * np.cos(4.1 * f + t * 1.5)
    dx = np.sin(f) * 0.62 / k * 0.75 + np.sin(2.3 * f + 1.7) * 0.10 / k
    sube = loma * escalon(500, 1500, x)
    return np.stack([x + dx, base - alto * y - sube], -1)


def altura(capa, x, t, capas=CAPAS):
    p = ola(capa, t, capas=capas)
    orden = np.argsort(p[:, 0])
    return float(np.interp(x, p[orden, 0], p[orden, 1]))


def pintar_ola(h, capa, t, dado, luz, capas=CAPAS):
    p = ola(capa, t, capas=capas)
    carga = capas[capa][5]
    m = poligono(list(map(tuple, p)) + [(AN + 200, AL + 40), (-200, AL + 40)])
    h.quitar(m, 0.97)
    lomo = np.interp(XX[0], np.sort(p[:, 0]), p[np.argsort(p[:, 0]), 1])[None]
    hondo = np.clip((YY - lomo) / (150 + 50 * capa), 0, 1)
    rizo = tomar(ruido(20 + capa, 46, caida=2.9, estira=(1.5, 0.75)), (XX + capas[capa][3] * t) % (AN - 2), np.clip(YY - lomo + 300, 0, AL - 2))
    fuerza = m * (0.30 + 0.75 * hondo) * np.clip(1 + 0.42 * rizo, 0.2, 2)
    # espuma: papel sin pintar bajo las crestas
    espuma = escalon(0.25, 1.0, rizo * 0.8 + 1.25 - np.clip(YY - lomo, 0, 400) / (18 + 9 * capa)) * m
    fuerza *= 1 - 0.93 * espuma
    h.lavar("indigo", fuerza, carga * (1.05 - 0.25 * luz), semilla=capa)
    h.lavar("verde", fuerza * (1 - hondo) * m, 0.34, semilla=capa + 4)
    h.lavar("payne", fuerza * hondo, carga * 0.55, semilla=capa + 2)
    im = lienzo()
    d = ImageDraw.Draw(im)
    pincel(d, p, 3.0 + capa * 1.0, dado, 0.12, False)
    n = len(p)
    for i in range(16 + capa * 5):
        a = dado.integers(0, n - 60)
        largo = dado.integers(24, 58)
        baja = dado.uniform(10, 95 + 25 * capa)
        q = p[a:a + largo].copy()
        s = np.linspace(-1, 1, largo)
        q[:, 1] = q[:, 1] * 0.75 + capas[capa][0] * 0.25 + baja + 7 * s ** 2
        pincel(d, q, dado.uniform(1.0, 2.3 + capa * 0.4), dado, 0.45)
    h.tinta(a_mapa(im), 0.95)


# ---------------- la ola gigante ----------------
def forma_gigante(t):
    crece = 0.84 + 0.20 * suave(0, 5, t) + 0.035 * t / 5
    cae = suave(1.5, 5.0, t)
    def e(p):
        return [(1180 + (x - 1180) * (0.90 + 0.10 * crece) - 60 * cae, 900 + (y - 900) * crece) for x, y in p]
    punta = (1000 - 40 * cae, 318 + 46 * cae)
    dentro = curva(e([(560, 842), (840, 800), (1060, 715), (1200, 590), (1262, 450), (1232, 340), (1130, 286), (1050, 292), punta]))
    fuera = curva(e([(2060, 900), (2010, 620), (1900, 400), (1730, 232), (1540, 140), (1350, 116), (1170, 152), (1062, 228), punta]))
    return dentro, fuera


def garras(borde, t, v):
    """Espuma del labio: racimos de circulos y dedos que cuelgan."""
    dado = np.random.default_rng(300 + v)
    fijo = np.random.default_rng(12)
    c = []
    n = len(borde)
    for i in range(46, n, 2):
        s = i / n
        gordo = 10 + 30 * suave(0.3, 0.95, s)
        x, y = borde[i]
        for _ in range(3):
            r = gordo * fijo.uniform(0.45, 1.05)
            c.append((x + fijo.normal(0, gordo * 0.45), y + fijo.normal(-gordo * 0.1, gordo * 0.42), r * (1 + 0.05 * dado.normal())))
        if i % 6 == 0 and s > 0.42:
            a = math.radians(118 + 42 * fijo.uniform(-1, 1) - 25 * s)
            giro = fijo.uniform(0.10, 0.24)
            r, px, py = gordo * 0.62, x, y
            for k in range(int(5 + 8 * fijo.random() * s)):
                px += math.cos(a) * r * 1.15
                py += math.sin(a) * r * 1.15
                a += giro
                r *= 0.84
                c.append((px, py + 3 * math.sin(t * 3 + i), r))
    im = lienzo()
    d = ImageDraw.Draw(im)
    for x, y, r in c:
        d.ellipse(((x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS), fill=255)
    return a_mapa(im), c


def pintar_gigante(h, t, dado, luz, v):
    dentro, fuera = forma_gigante(t)
    cuerpo = poligono(list(map(tuple, dentro)) + list(map(tuple, fuera[::-1])) + [(2100, 1100), (500, 1100)], [(500, 842), (2100, 842), (2100, 1100), (500, 1100)])
    h.quitar(cuerpo, 0.97)
    n = 13
    bandas = lienzo()
    d = ImageDraw.Draw(bandas)
    lineas = []
    for i in range(n + 1):
        k = (i / n) ** 1.25
        lineas.append(dentro * (1 - k) + fuera * k)
    for i in range(0, n, 2):
        q = list(map(tuple, lineas[i])) + list(map(tuple, lineas[i + 1][::-1]))
        d.polygon([(x * SS, y * SS) for x, y in q], fill=255)
    bandas = a_mapa(bandas)
    alto = np.clip((900 - YY) / 780, 0, 1)
    h.lavar("indigo", cuerpo, 0.42 + 0.18 * (1 - luz), semilla=1, mancha=0.45)
    h.lavar("verde", cuerpo * alto ** 1.4, 0.55, semilla=3, mancha=0.5)
    h.lavar("indigo", bandas * cuerpo, 0.95, semilla=5, borde=1.0, tiembla=2.6)
    h.lavar("payne", cuerpo * np.clip(1 - alto * 1.5, 0, 1), 0.75, semilla=2)
    sombra = poligono(list(map(tuple, dentro[60:])) + list(map(tuple, (dentro * 0.72 + fuera * 0.28)[60:][::-1])))
    h.lavar("payne", sombra, 0.62, semilla=6, borde=0.5)
    im = lienzo()
    d = ImageDraw.Draw(im)
    pincel(d, fuera[:120], 5.0, dado, 0.05, False)
    pincel(d, dentro, 5.5, dado, 0.05)
    # las lineas de agua suben por la cara de la ola
    for i in range(1, n):
        for _ in range(3):
            a = int((dado.random() * 160 + t * 34) % 130)
            pincel(d, lineas[i][a:a + dado.integers(24, 60)] + dado.normal(0, 3, 2), dado.uniform(1.2, 3.4), dado, 0.35)
    h.tinta(a_mapa(im), 0.95)
    esp, circulos = garras(fuera, t, v)
    esp = h.temblar(esp, 1.4)
    h.quitar(esp, 0.985)
    h.lavar("indigo", esp * np.clip(esp - borroso(esp, 11) + 0.10, 0, 1), 0.42, semilla=4, tiembla=0)
    filo = np.clip((borroso(esp, 1.2) - borroso(esp, 3.0)) * 5.0, 0, 1) + np.clip((borroso(esp, 3.0) - borroso(esp, 1.2)) * 4.0, 0, 1)
    h.tinta(np.clip(filo, 0, 1), 1.0)
    im = lienzo()
    d = ImageDraw.Draw(im)
    for x, y, r in circulos[::7]:
        if r > 12:
            a = dado.uniform(0, 6.28)
            arco = [(x + r * 0.55 * math.cos(a + s), y + r * 0.55 * math.sin(a + s)) for s in np.linspace(0, 2.0, 9)]
            pincel(d, arco, 1.5, dado, 0.1)
    h.tinta(a_mapa(im), 0.7)
    return fuera


# ---------------- barco ----------------
def pintar_barco(h, t, dado, luz, cx=None, E=1.12, capa=1, capas=CAPAS, giro=0.0, golpe=1.0):
    cx = cx or 545 + 10 * t
    k = E / 1.12
    y0 = sum(altura(capa, cx + d * k, t, capas) for d in (-120, -60, 0, 60, 120)) / 5
    sube = altura(capa, cx - 150 * k, t, capas) - altura(capa, cx + 150 * k, t, capas)
    a = -math.atan2(sube, 300 * k) * 0.9 - 0.17 + 0.03 * math.sin(t * 2.3) + giro
    y0 += 2
    ca, sa = math.cos(a), math.sin(a)

    def g(p):
        return [(cx + E * (x * ca - y * sa), y0 + E * (x * sa + y * ca)) for x, y in p]

    borda = curva([(-212, -52), (-140, -40), (-30, -36), (90, -52), (180, -82), (242, -118)], 50)
    roda = curva([(242, -118), (222, -70), (190, -14), (150, 34)], 20)
    quilla = curva([(150, 34), (20, 48), (-120, 46), (-190, 34)], 24)
    popa = curva([(-190, 34), (-206, -8), (-212, -52)], 10)
    casco = np.vstack([borda, roda, quilla, popa])
    franja = np.vstack([borda + (0, 10), (borda + (0, 23))[::-1]])
    cabina = [(-82, -38), (-82, -128), (58, -132), (74, -52)]
    techo = [(-100, -128), (-98, -141), (82, -146), (88, -133)]
    ventanas = [[(-68, -112), (-68, -74), (-38, -74), (-38, -113)], [(-26, -114), (-26, -74), (6, -75), (6, -115)], [(18, -115), (18, -76), (54, -78), (49, -116)]]
    puerta = [(-70, -66), (-70, -40), (-44, -40), (-44, -66)]
    todo = poligono(g(casco), g(cabina), g(techo))
    # halo de las lamparas: aguada ambar sobre papel limpio
    foco = g([(-96, -306)])[0]
    centro = g([(-8, -96)])[0]
    halo = 0.95 * np.exp(-((XX - centro[0]) ** 2 + ((YY - centro[1]) * 1.15) ** 2) / (175.0 * k) ** 2) + 0.8 * np.exp(-((XX - foco[0]) ** 2 + (YY - foco[1]) ** 2) / (92.0 * k) ** 2)
    halo *= np.clip(1 + 0.16 * ruido(33, 60, caida=3), 0, 2)
    h.quitar(halo, 0.80)
    h.lavar("ambar", np.clip(halo, 0, 1), 0.62, semilla=2, borde=0.2, tiembla=0.5)
    h.quitar(todo, 0.96)
    mc = poligono(g(casco))
    h.lavar("indigo", mc, 1.15, semilla=3, tiembla=0.5)
    h.lavar("payne", mc * escalon(y0 - 40 * k, y0 + 60 * k, YY), 0.8, semilla=1, tiembla=0.5)
    h.quitar(poligono(g(franja)), 0.9)
    h.lavar("rojo", poligono(g(franja)), 1.05, semilla=2, tiembla=0.5)
    h.lavar("sepia", poligono(g(cabina)), 0.20, semilla=1, tiembla=0.5)
    h.lavar("payne", poligono(g([(-82, -38), (-82, -128), (-40, -129), (-46, -38)])), 0.26, semilla=5, tiembla=0.5)
    h.lavar("rojo", poligono(g(techo)), 0.95, semilla=6, tiembla=0.5)
    mv = poligono(*[g(v) for v in ventanas])
    h.quitar(mv, 0.95)
    h.lavar("ambar", mv, 0.85, semilla=7, borde=0.7, tiembla=0.5)
    h.lavar("sepia", poligono(g(puerta)), 0.7, semilla=3, tiembla=0.5)
    aro = g([(40, -58)])[0]
    ring = np.clip(1 - np.abs(np.hypot(XX - aro[0], YY - aro[1]) - 13 * k) / (5.5 * k), 0, 1)
    h.quitar(ring, 0.9)
    h.lavar("rojo", ring, 0.62, tiembla=0.6)
    h.lavar("ambar", ring, 0.75, tiembla=0.6)
    carga = [[(-188, -46), (-188, -78), (-150, -76), (-150, -42)], [(-146, -42), (-146, -66), (-116, -65), (-116, -40)]]
    h.lavar("sepia", poligono(*[g(c) for c in carga]), 0.75, semilla=2, tiembla=0.5)
    # Nico: una sombra en la ventana
    nico = poligono(g(curva([(-20, -74), (-18, -92), (-12, -97), (-13, -106), (-5, -108), (-1, -101), (-4, -96), (3, -90), (5, -75)], 40)))
    h.p["tinta"] += nico * 0.72
    im = lienzo()
    d = ImageDraw.Draw(im)
    L = lambda p, w, seco=0.05: pincel(d, g(p), w * max(k, 0.42), dado, seco, False)
    cerrar = lambda p: list(map(tuple, p)) + [tuple(p[0])]
    L(borda, 4.2)
    L(roda, 4.6)
    L(quilla, 3.4, 0.2)
    L(popa, 4.2)
    L(borda + (0, 24), 1.7, 0.3)
    L(curva([(-200, 4), (-60, 14), (80, 6), (188, -22)], 40), 1.3, 0.5)
    L(cerrar(cabina), 3.0)
    L(cerrar(techo), 3.0)
    for v in ventanas:
        L(cerrar(v), 2.3)
    L(cerrar(puerta), 1.8)
    for c in carga:
        L(cerrar(c), 2.0)
    L([(-92, -40), (-94, -150), (-96, -298)], 4.4)
    L([(-94, -170), (-206, -214)], 3.0)
    for p in ([(-96, -296), (-206, -214)], [(-96, -298), (240, -120)], [(-96, -298), (-210, -54)], [(-96, -230), (-206, -214)]):
        L(np.linspace(p[0], p[1], 30), 1.2, 0.12)
    L([(30, -146), (26, -214)], 1.5)
    L([(48, -146), (46, -190)], 1.2)
    baranda = curva([(100, -92), (160, -112), (236, -154)], 24)
    L(baranda, 1.8)
    for i in (0, 8, 16, 23):
        x, y = baranda[i]
        L([(x, y), (x + 2, y + 37)], 1.5)
    for x in (-150, -40, 70):
        L([(x + 9 * math.cos(q), 2 + 12 * math.sin(q)) for q in np.linspace(0, 6.4, 18)], 4.4)
    for r in (8.5, 17.5):
        L([(40 + r / 1.12 * math.cos(q), -58 + r / 1.12 * math.sin(q)) for q in np.linspace(0, 6.4, 24)], 1.4)
    h.tinta(a_mapa(im), 1.0, 0.25, 0.35)
    # luz del mastil: papel puro
    h.quitar(np.exp(-((XX - foco[0]) ** 2 + (YY - foco[1]) ** 2) / (9.0 * k + 1.5) ** 2), 1.0)
    # el agua que rompe en la proa
    proa = g([(214, 10)])[0]
    fuerza = golpe * (0.45 + 0.55 * max(math.exp(-((t - 0.8) / 0.4) ** 2), math.exp(-((t - 3.1) / 0.5) ** 2)))
    im = lienzo()
    d = ImageDraw.Draw(im)
    for i in range(int(230 * fuerza)):
        q = dado.uniform(-2.7, -0.35)
        r = abs(dado.normal(0, 78 * fuerza)) + 6
        w = k * dado.uniform(1.5, 11) * (1 - min(r / 300, 0.8))
        x, y = proa[0] + k * math.cos(q) * r * 1.15, proa[1] + k * (math.sin(q) * r * 0.95 + r * r * 0.0016)
        d.ellipse(((x - w) * SS, (y - w) * SS, (x + w) * SS, (y + w) * SS), fill=255)
    esp = h.temblar(a_mapa(im), 1.2)
    h.quitar(esp, 0.95)
    h.tinta(np.clip((borroso(esp, 2.0) - borroso(esp, 1.0)) * 2.4, 0, 1), 0.7)
    # nombre pintado en la proa, en blanco
    texto = Image.new("L", (420, 90), 0)
    ImageDraw.Draw(texto).text((6, 6), "EL GAVIOTA", font=LETRA, fill=255)
    texto = texto.resize((int(420 * 0.62 * k), int(90 * 0.62 * k)), Image.LANCZOS).rotate(-math.degrees(a) + 9, expand=True, resample=Image.BICUBIC)
    lugar = g([(14, -24)])[0]
    hoja = Image.new("L", (AN, AL), 0)
    hoja.paste(texto, (int(lugar[0] - 28 * k), int(lugar[1] - texto.size[1] * 0.60)))
    h.quitar(np.asarray(hoja, np.float32) / 255, 0.95)
    return centro


# ---------------- cielo, rayo y lluvia ----------------
def pintar_cielo(h, t, luz, carga=1.0):
    """Noche de tormenta: aguadas anchas que se estiran con el viento."""
    dx = 70 * ruido(11, 330, caida=4.4) + 26 * t
    dy = 34 * ruido(12, 330, caida=4.4)
    n = tomar(ruido(13, 210, caida=3.0, estira=(2.3, 0.62)), (XX + dx + 200) % (AN - 2), np.clip(YY + dy, 0, AL - 2))
    fino = tomar(ruido(14, 60, caida=2.6, estira=(3.0, 0.7)), (XX + 40 * t) % (AN - 2), YY)
    m = np.clip(0.62 + 0.30 * n + 0.09 * fino, 0.05, 1.7)
    corte = escalon(-0.04, 0.05, n - 0.15) * (1 - escalon(0.05, 0.5, n - 0.15))
    noche = (1 - 0.86 * luz) * carga
    h.lavar("indigo", m, 1.05 * noche + 0.05, semilla=1, tiembla=0, borde=0.3)
    h.lavar("payne", m * escalon(1.2, 0.0, YY / AL), 1.15 * noche + 0.06, semilla=2, tiembla=0, borde=0.3)
    h.p["indigo"] += corte * 0.16 * (0.4 + 0.6 * noche)


def quebrar(a, b, desvio, nivel, dado):
    if nivel == 0:
        return [a, b]
    m = ((a[0] + b[0]) / 2 + dado.normal(0, desvio), (a[1] + b[1]) / 2 + dado.normal(0, desvio * 0.4))
    return quebrar(a, m, desvio * 0.55, nivel - 1, dado)[:-1] + quebrar(m, b, desvio * 0.55, nivel - 1, dado)


def pintar_rayo(h, luz, x=905, hasta=640, semilla=21):
    if luz < 0.12:
        return
    dado = np.random.default_rng(semilla)
    im = lienzo()
    d = ImageDraw.Draw(im)
    tronco = quebrar((x, -20), (x - 63, hasta), 62, 6, dado)
    pincel(d, tronco, 11, dado, 0, False)
    for i in (9, 17, 26, 35, 44):
        a = tronco[i]
        s = dado.choice([-1, 1])
        pincel(d, quebrar(a, (a[0] + s * dado.uniform(90, 230), a[1] + dado.uniform(70, 200)), 24, 5, dado), 5, dado, 0)
    m = h.temblar(a_mapa(im), 0.8)
    h.p["indigo"] += np.clip(borroso(m, 20) * 2.2, 0, 1) * 0.55 * luz
    h.p["payne"] += np.clip(borroso(m, 6) * 1.6, 0, 1) * 0.55 * luz
    h.quitar(m, 1.0)


def pintar_lluvia(h, dado, luz, cuanta=1.0, inclina=0.30, donde=None):
    for blanca, cuantas, gordo in ((True, int(330 * cuanta), 1.7), (False, int(210 * cuanta), 1.3)):
        im = lienzo()
        d = ImageDraw.Draw(im)
        for _ in range(cuantas):
            x, y = dado.uniform(-100, AN + 300), dado.uniform(-120, AL)
            l = dado.uniform(40, 170)
            a = inclina + dado.normal(0, 0.03)
            w = gordo * dado.uniform(0.5, 1.5)
            d.line((x * SS, y * SS, (x - math.sin(a) * l) * SS, (y + math.cos(a) * l) * SS), fill=int(dado.uniform(90, 255)), width=max(1, int(w * SS * 0.8)))
        m = a_mapa(im) * np.clip(1 - 0.35 * np.clip(GRANO, 0, 2), 0.2, 1) * (1 if donde is None else donde)
        if blanca:
            h.quitar(m, 0.62 - 0.25 * luz)
        else:
            h.p["tinta"] += m * (0.20 + 0.25 * luz)


def salpicar(h, dado, borde):
    """Gotas de papel limpio que saltan de la cresta, como sacudir el pincel."""
    im = lienzo()
    d = ImageDraw.Draw(im)
    fijo = np.random.default_rng(77)
    for _ in range(420):
        i = fijo.integers(50, len(borde))
        x = borde[i][0] + fijo.normal(-40, 95) + dado.normal(0, 9)
        y = borde[i][1] + fijo.normal(-26, 60) + dado.normal(0, 9)
        r = fijo.gamma(1.4, 1.7) + 0.7
        d.ellipse(((x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS), fill=255)
    h.quitar(a_mapa(im), 0.95)
