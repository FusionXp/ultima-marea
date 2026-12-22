# Crea mp3 en silencio para los sonidos que faltan, así el proyecto abre sin errores.
# python herramientas/sonidos_vacios.py
import os

CARPETA = os.path.join(os.path.dirname(__file__), "..", "sonidos")
CUADRO = bytes([0xFF, 0xFB, 0x90, 0x00]) + bytes(413)

for archivo in os.listdir(CARPETA):
    if archivo.endswith(".mp3.import"):
        ruta = os.path.join(CARPETA, archivo[:-7])
        if not os.path.exists(ruta):
            with open(ruta, "wb") as mp3:
                mp3.write(CUADRO * 40)
            print("silencio:", archivo[:-7])
