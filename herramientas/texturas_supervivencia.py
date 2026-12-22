# Texturas del cofre y del cangrejo, achicadas.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

from PIL import Image

ORIGEN = ORIGINAL + "Assets/"
SALIDA = RAIZ + "texturas/supervivencia/"
LISTA = {
    "PH/treasure_chest/treasure_chest_diff.jpg": "cofre_color", "PH/treasure_chest/treasure_chest_nor.jpg": "cofre_normal",
    "PH/treasure_chest/treasure_chest_arm.jpg": "cofre_orm", "Resources/Fauna/Texturas/caparazon.png": "cangrejo_color",
    "Resources/Fauna/Texturas/caparazon_nor.png": "cangrejo_normal", "Resources/Fauna/Texturas/cangrejo_claro.png": "cangrejo_claro",
}
for origen, nombre in LISTA.items():
    foto = Image.open(ORIGEN + origen).convert("RGB")
    foto.thumbnail((1024, 1024) if "cofre" in nombre else (512, 512), Image.LANCZOS)
    foto.save(SALIDA + nombre + ".jpg", quality=90)
    with open(SALIDA + nombre + ".jpg.import", "w") as f:
        f.write('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\nmipmaps/generate=true\n')
