# Busca defectos del .ogv: compara cada cuadro con el master por bloques de 16x16.
# python comparar.py tormenta_a
import os
import subprocess
import sys

import numpy as np

VIDEOS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../videos")
AN, AL = 960, 544


def abrir(ruta):
    orden = ["ffmpeg", "-v", "error", "-i", ruta, "-vf", f"scale={AN}:{AL}:flags=area,format=gray", "-f", "rawvideo", "-"]
    return subprocess.Popen(orden, stdout=subprocess.PIPE)


def comparar(nombre):
    a = abrir(os.path.join(VIDEOS, "master", nombre + ".mp4"))
    b = abrir(os.path.join(VIDEOS, nombre + ".ogv"))
    peores = []
    while True:
        x, y = a.stdout.read(AN * AL), b.stdout.read(AN * AL)
        if len(x) < AN * AL or len(y) < AN * AL:
            break
        x = np.frombuffer(x, np.uint8).reshape(AL, AN).astype(np.float32)
        y = np.frombuffer(y, np.uint8).reshape(AL, AN).astype(np.float32)
        bloques = np.abs(x - y).reshape(AL // 16, 16, AN // 16, 16).mean((1, 3))
        peores.append((float(bloques.max()), float(bloques.mean()), len(peores)))
    print(nombre, len(peores), "cuadros; restos:", len(x), len(y))
    print("diferencia media %.2f de 255" % np.mean([p[1] for p in peores]))
    for peor, media, cuadro in sorted(peores, reverse=True)[:5]:
        print("cuadro %d: peor bloque %.1f, media %.2f" % (cuadro, peor, media))


comparar(sys.argv[1])
