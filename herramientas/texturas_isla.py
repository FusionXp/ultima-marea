# Copia y achica las texturas de la isla. El nombre es el del material en el modelo original.
import os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..")).replace("\\", "/") + "/"
# Copia del proyecto de Unity, al lado de este.
ORIGINAL = RAIZ + "../UltimaMarea/"

import os
from PIL import Image

ORIGEN = ORIGINAL + "Assets/"
SALIDA = RAIZ + "texturas/isla/"

ROCAS = ["boulder_01", "rock_09", "rock_moss_set_01", "rock_moss_set_02", "rock_face_01", "rock_face_02", "root_cluster_01",
         "island_tree_02", "island_tree_03", "tree_stump_01", "stone_fire_pit", "wooden_crate_02", "old_military_crate",
         "vintage_radio_transceiver", "wooden_lantern_01", "metal_jerrycan", "ocean_buoy", "lifebuoy", "lambis_shell"]
HOJAS = ["fern_02", "shrub_sorrel_01", "anthurium_botany_01", "shrub_03", "shrub_04"]
FARO = ["concrete_moss", "concrete_floor_damaged_01", "rusty_painted_metal", "red_plaster_weathered",
        "white_plaster_rough_01", "rustic_stone_wall", "metal_grate_rusty", "river_small_rocks", "weathered_planks"]
CABINA = ["cliff_side", "dark_wooden_planks", "old_planks_02", "rusty_metal_02", "wood_floor_deck", "worn_planks"]
CHICAS = ["wooden_lantern_01", "metal_jerrycan", "lifebuoy", "lambis_shell", "shrub_sorrel_01", "wooden_crate_02"]


def guardar(imagen, nombre, lado):
    imagen.thumbnail((lado, lado), Image.LANCZOS)
    imagen.save(SALIDA + nombre, quality=90)


def buscar(base, finales):
    for f in finales:
        if os.path.exists(base + f):
            return Image.open(base + f)
    raise FileNotFoundError(base)


def tres(base, nombre, lado):
    guardar(buscar(base, ["_diff.jpg", "_diff.png"]).convert("RGB"), nombre + "_color.jpg", lado)
    guardar(buscar(base, ["_nor.jpg", "_nor_gl.jpg"]).convert("RGB"), nombre + "_normal.jpg", lado)
    guardar(buscar(base, ["_arm.jpg"]).convert("RGB"), nombre + "_orm.jpg", min(lado, 1024))


def con_hoja(base, nombre, lado):
    color = buscar(base, ["_diff.jpg"]).convert("RGB")
    alfa = buscar(base, ["_alpha.png"]).convert("L").resize(color.size)
    color.putalpha(alfa)
    guardar(color, nombre + "_color.png", lado)
    guardar(buscar(base, ["_nor.jpg"]).convert("RGB"), nombre + "_normal.jpg", lado)


os.makedirs(SALIDA, exist_ok=True)
for n in ROCAS:
    tres(ORIGEN + "PH/%s/%s" % (n, n), n, 512 if n in CHICAS else 1024)
for n in HOJAS:
    con_hoja(ORIGEN + "PH/%s/%s" % (n, n), n, 512 if n in CHICAS else 1024)
for n in ["island_tree_02", "island_tree_03"]:
    con_hoja(ORIGEN + "PH/%s/%s_leaves" % (n, n), n + "_leaves", 1024)
    guardar(Image.open(ORIGEN + "PH/%s/%s_branches_diff.jpg" % (n, n)), n + "_branches_color.jpg", 512)
con_hoja(ORIGEN + "PH/pachira_aquatica_01/pachira_aquatica_01_leaves", "pachira_aquatica_01_leaves", 1024)
tres(ORIGEN + "PH/pachira_aquatica_01/pachira_aquatica_01_bark", "pachira_aquatica_01_bark", 1024)
tres(ORIGEN + "PH/vintage_radio_transceiver/vintage_radio_transceiver_accessories", "vintage_radio_transceiver_accessories", 1024)
tres(ORIGEN + "PH/wooden_barrels_01/wooden_barrels_01_barrel01", "wooden_barrels_01_barrel01", 1024)
for n in FARO:
    tres(ORIGEN + "Resources/Faro/Texturas/" + n, n, 1024)
for n in CABINA:
    tres(ORIGEN + "Resources/Cabina/Texturas/" + n, n, 1024)
for n in ["tierra", "roca"]:
    guardar(Image.open(ORIGEN + "Resources/Texturas/%s_diff.jpg" % n), n + "_color.jpg", 2048)
    guardar(Image.open(ORIGEN + "Resources/Texturas/%s_nor.jpg" % n), n + "_normal.jpg", 2048)
guardar(Image.open(ORIGEN + "Resources/Cabina/Texturas/casco_pintado.png").convert("RGB"), "casco_pintado_color.jpg", 1024)
guardar(Image.open(ORIGEN + "Resources/Cabina/Texturas/casco_pintado_nor.png").convert("RGB"), "casco_pintado_normal.jpg", 1024)
guardar(Image.open(ORIGEN + "Resources/Cabina/Texturas/nombre_gaviota.png"), "nombre_gaviota.png", 1024)
guardar(Image.open(ORIGEN + "Resources/Faro/Texturas/letrero_alcyone.png"), "letrero_alcyone.png", 1024)
print(len(os.listdir(SALIDA)), "texturas")

# Godot las importa comprimidas para la tarjeta de video desde el primer momento
for n in os.listdir(SALIDA):
    if not n.endswith(".import") and not os.path.exists(SALIDA + n + ".import"):
        with open(SALIDA + n + ".import", "w") as f:
            f.write('[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\nmipmaps/generate=true\n')
