# Pinta los cuadros de un video o de una toma.
# python rendir.py carpeta tormenta             todo el video, en varios procesos
# python rendir.py carpeta tormenta t5 0 2      una toma, del segundo 0 al 2
# python rendir.py --fotos carpeta t5:1.2 ...   cuadros sueltos en chico
import os
import subprocess
import sys
import time

VIDEOS = {
    "tormenta": [("t1", 5), ("t2", 5), ("t3", 4.5), ("t4", 8.5), ("t5", 4), ("t6", 5), ("t7", 4), ("t8", 5), ("t9", 5)],
    "despertar": [("d1", 4), ("d2", 5), ("d3", 4), ("d4", 4)],
    "marea": [("m1", 3), ("m2", 4)],
    "final": [("f1", 5), ("f2", 5), ("f3", 9.5)],
}
DURA = {n: d for v in VIDEOS.values() for n, d in v}
# tomas que empiezan o terminan lavadas por el agua
ENTRA = {"t2", "t3", "t4", "d2", "d3", "f2", "f3"}
SALE = {"t1", "t2", "t3", "d1", "d2", "f1", "f2"}
LAVADO = 0.36
PROCESOS = 9


def camara(n, t):
    """Acercamiento, centro, giro en grados y sacudida."""
    from guion import llaves, math, suave
    k = suave(0, DURA[n], t)
    tiembla = lambda f: (f * math.sin(31 * t) + f * math.sin(47 * t + 1), f * math.sin(37 * t + 2))
    mar = 0.9 * math.sin(1.25 * t)
    fijas = {
        "t1": (1.03 + 0.13 * k, 740, 560, 0.5 * mar, (0, 0)),
        "t2": (1.07 + 0.03 * k, 960, 520, 1.2 * mar, (0, 5 * math.sin(2.1 * t))),
        "t3": (1.07 + 0.12 * k, 1010, 660, 1.0 * mar, tiembla(1.5 * suave(2.7, 2.8, t) * (1 - suave(3, 3.6, t)))),
        "t4": (1.05 + 0.02 * k, 1000, 600, 1.1 * mar, tiembla(3 * suave(4.4, 5.2, t))),
        "t5": (1.08, 960, 560, 0.8 * math.sin(5 * t), tiembla(6 * suave(0.2, 1.2, t))),
        "t6": (1.03 + 0.04 * k, 900, 560, 0.4 * mar, tiembla(1.5)),
        "t7": (1.03 + 0.14 * k, 905, 610, 0.3 * mar, (0, 0)),
        "t8": (1.09 + 0.06 * k, 960, 470, 1.0 * mar, tiembla(2 + 9 * suave(3.2, 4.6, t))),
        "t9": (1.04 + 0.14 * k, 830, 760, 0, tiembla(4 * (1 - suave(2.5, 4, t)))),
        "d1": (1.10, 960, 540, 1.2 * math.sin(0.9 * t), (14 * math.sin(0.8 * t), 10 * math.sin(1.1 * t))),
        "d2": (1.04, 1000, 540, 0.5 * math.sin(0.9 * t), (0, 0)),
        "d3": (1.09 - 0.06 * k, 900, 640, 0, (0, 0)),
        "m1": (1.04 + 0.10 * k, 840, 480, 0, tiembla(2.5 * k)),
        "m2": (1.05, 960, 600, 0, tiembla(2.5 + 9 * suave(1.6, 3, t) * (1 - suave(3.3, 3.9, t)))),
        "f1": (1.03 + 0.09 * k, 1240, 420, 0, (0, 0)),
        "f2": (1.03 + 0.12 * k, 960, 520, 0, (0, 0)),
        "f3": (llaves(t, (0, 1.42), (8.2, 1.02), (10, 1.02)), 1070, 330, 0, (0, 0)),
    }
    return fijas.get(n)


def mover(img, c):
    import math
    import numpy as np
    from PIL import Image
    if c is None:
        return img
    zoom, cx, cy, giro, (dx, dy) = c
    a = math.radians(giro)
    co, se = math.cos(a) / zoom, math.sin(a) / zoom
    # nada de salirse del dibujo
    mx, my = 960 / zoom * math.cos(a) + 540 / zoom * abs(math.sin(a)), 540 / zoom * math.cos(a) + 960 / zoom * abs(math.sin(a))
    px = min(max(cx + dx, mx), 1920 - mx) if mx < 960 else 960
    py = min(max(cy + dy, my), 1080 - my) if my < 540 else 540
    im = Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8))
    im = im.transform((1920, 1080), Image.AFFINE, (co, se, px - 960 * co - 540 * se, -se, co, py + 960 * se - 540 * co), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255


def telon(n, t):
    """Negro al empezar y al terminar cada video."""
    from guion import suave
    f = 1.0
    if n in ("t1", "m1", "f1"):
        f *= suave(0, 0.6, t)
    if n == "d1":
        f *= suave(0.45, 1.0, t)
    if n in ("t9", "m2", "f3"):
        f *= 1 - suave(DURA[n] - 0.5, DURA[n] - 0.06, t)
    return f


def dibujo(n, t):
    from guion import TOMAS, agua
    img = TOMAS[n](t)
    q = 0.0
    if n in ENTRA:
        q = max(q, 0.92 * (1 - t / LAVADO))
    if n in SALE:
        q = max(q, 0.92 * (1 - (DURA[n] - t - 1 / 15) / LAVADO))
    return agua(img, min(q, 0.95)) if q > 0.02 else img


def cuadro(n, img, t):
    from guion import enmarcar
    if n != "d4":
        img = enmarcar(mover(img, camara(n, t)))
    return img * telon(n, t)


def guardar(img, ruta, ancho=1920):
    import numpy as np
    from PIL import Image
    im = Image.fromarray((img * 255 + 0.5).clip(0, 255).astype(np.uint8))
    if ancho != 1920:
        im = im.resize((ancho, ancho * 9 // 16), Image.LANCZOS)
    im.save(ruta, quality=97, subsampling=0)


def rendir_toma(carpeta, video, n, desde, hasta):
    inicio = 0
    for otra, dura in VIDEOS[video]:
        if otra == n:
            break
        inicio += int(dura * 30)
    img, ultimo = None, -1
    for f in range(int(desde * 30), int(min(hasta, DURA[n]) * 30)):
        ruta = os.path.join(carpeta, video, "%04d.jpg" % (inicio + f))
        if f // 2 != ultimo:
            img, ultimo = dibujo(n, f // 2 / 15), f // 2
        guardar(cuadro(n, img, f / 30), ruta)


def repartir(carpeta, video):
    """Parte las tomas en pedazos y los pinta varios a la vez."""
    os.makedirs(os.path.join(carpeta, video), exist_ok=True)
    pedazos = []
    for n, dura in VIDEOS[video]:
        a = 0
        while a < dura:
            pedazos.append((n, a, a + 2))
            a += 2
    en_marcha, hechos, total = [], 0, len(pedazos)
    while pedazos or en_marcha:
        while pedazos and len(en_marcha) < PROCESOS:
            n, a, b = pedazos.pop(0)
            en_marcha.append((subprocess.Popen([sys.executable, __file__, carpeta, video, n, str(a), str(b)], env={**os.environ, "OMP_NUM_THREADS": "1"}), n, a))
        time.sleep(0.5)
        for p, n, a in list(en_marcha):
            if p.poll() is not None:
                en_marcha.remove((p, n, a))
                hechos += 1
                print("%d/%d %s %s %s" % (hechos, total, n, a, "bien" if p.returncode == 0 else "FALLO"), flush=True)


if __name__ == "__main__":
    if sys.argv[1] == "--fotos":
        os.makedirs(sys.argv[2], exist_ok=True)
        for q in sys.argv[3:]:
            n, t = q.split(":")
            t = int(float(t) * 15 + 0.01) / 15
            guardar(cuadro(n, dibujo(n, t), t), os.path.join(sys.argv[2], "%s_%05.2f.jpg" % (n, float(q.split(":")[1]))), 960)
            print("lista", q, flush=True)
    elif len(sys.argv) == 3:
        repartir(sys.argv[1], sys.argv[2])
    else:
        rendir_toma(sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4]), float(sys.argv[5]))
