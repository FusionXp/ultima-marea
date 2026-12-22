# Recorta la cara de Bigotes del video "despertar" y hace el icono del juego.
# python hacer_icono.py cuadro.jpg
import os
import sys

from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
DESTINO = os.path.join(AQUI, "../interfaz/")
LADO = 1000

cuadro = Image.open(sys.argv[1]).convert("RGB")
x, y = int(sys.argv[2]), int(sys.argv[3])
cara = cuadro.crop((x, y, x + LADO, y + LADO)).resize((1024, 1024), Image.LANCZOS)
mascara = Image.new("L", (1024, 1024), 0)
ImageDraw.Draw(mascara).rounded_rectangle((0, 0, 1023, 1023), 200, fill=255)
cara.putalpha(mascara)
cara.resize((256, 256), Image.LANCZOS).save(DESTINO + "icono_juego.png")
cara.save(DESTINO + "icono_juego.ico", sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])
