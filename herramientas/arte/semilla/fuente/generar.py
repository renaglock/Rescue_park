"""Genera la semilla de sprites en herramientas/arte/semilla/ y una vista previa armada como escena."""
import json
import os
import random
import shutil
import sys

sys.path.insert(0, os.path.dirname(__file__))
from base import *
import personajes as P
import animales as A
import tiles as TL
import objetos as O
import efectos as E

OUT = sys.argv[1]
for d in ['personajes', 'animales', 'tiles', 'objetos', 'efectos', 'fuente']:
    os.makedirs(os.path.join(OUT, d), exist_ok=True)

manifest = []


def save(canvas, rel, fw, fh, names, pivot='abajo al centro', notes=''):
    canvas.image().save(os.path.join(OUT, rel))
    manifest.append({'archivo': rel, 'ancho_cuadro': fw, 'alto_cuadro': fh,
                     'columnas': canvas.w // fw, 'cuadros': names, 'pivote': pivot, 'notas': notes})


# Personajes
frames = [f'{d}_{a}' for d in P.DIRS for a in ['quieto0', 'quieto1', 'camina0', 'camina1', 'camina2', 'camina3']]
full, layers = P.build(P.JUGADOR)
save(full, 'personajes/jugador.png', 16, 24, frames, notes='"lado" mira a la derecha; la izquierda es el espejo.')
for lay, sh in layers.items():
    save(sh, f'personajes/jugador_{lay}.png', 16, 24, frames, notes='Capa del personaje; se apilan cuerpo, ropa y pelo.')
for k, pal in enumerate(P.VISITANTES, 1):
    v, _ = P.build(pal)
    save(v, f'personajes/visitante_{k}.png', 16, 24, frames)

# Animales
cop = A.copito()
save(cop, 'animales/copito.png', 16, 16,
     ['frente_quieto0', 'frente_quieto1', 'frente_come0', 'frente_come1', 'frente_feliz0', 'frente_feliz1',
      'lado_salta0', 'lado_salta1', 'lado_salta2', 'lado_salta3', '', ''],
     notes='"lado" mira a la derecha. En feliz0 y en el salto, el cuerpo ya va levantado: la sombra queda en el suelo.')
save(A.otros(), 'animales/erizo_tortuga.png', 16, 16, ['erizo', 'tortuga'], notes='Un cuadro cada uno, del mockup.')

# Tiles
save(TL.ground_set(), 'tiles/suelo.png', 16, 16,
     ['pasto0', 'pasto1', 'pasto2', 'pasto3', 'pasto_flores0', 'pasto_flores1', 'pasto_gastado', 'tierra'],
     pivot='centro', notes='Los bordes son del mismo verde: cualquier tile de pasto calza con cualquier otro.')
blob_names = [f'mascara_{m}' for m in TL.BLOB]
save(TL.path_set(), 'tiles/camino.png', 16, 16, blob_names, pivot='centro', notes='Conjunto blob de 47; ver tiles/blob.json.')
save(TL.path_centers(), 'tiles/camino_centro.png', 16, 16, ['variante1', 'variante2', 'variante3'], pivot='centro',
     notes='Para la mascara 255 (camino por todos lados), al azar.')
for f, sh in enumerate(TL.water_sets()):
    save(sh, f'tiles/agua_{f}.png', 16, 16, blob_names, pivot='centro', notes=f'Cuadro {f} de 3 de la animacion.')
    save(TL.water_centers(f), f'tiles/agua_centro_{f}.png', 16, 16, ['variante1', 'variante2', 'variante3', 'variante4'],
         pivot='centro', notes='Para la mascara 255, al azar, en el mismo cuadro de animacion.')
with open(os.path.join(OUT, 'tiles/blob.json'), 'w', encoding='utf-8') as fh:
    json.dump({'bits': {'N': 1, 'NE': 2, 'E': 4, 'SE': 8, 'S': 16, 'SO': 32, 'O': 64, 'NO': 128},
               'regla': 'Una diagonal solo cuenta si sus dos lados cuentan. Calcula la mascara de la casilla, '
                        'limpia las diagonales que no cuentan y busca su posicion en "orden".',
               'orden': TL.BLOB}, fh, ensure_ascii=False, indent=1)
save(O.fence_set(), 'tiles/cerca.png', 16, 16, [f'conexiones_{i}' for i in range(16)], pivot='centro',
     notes='Indice de 4 bits: N=1, E=2, S=4, O=8 (hacia donde sigue la cerca).')

# Objetos
save(O.objetos(), 'objetos/objetos.png', 16, 16,
     ['comedero_lleno', 'comedero_vacio', 'bebedero_lleno', 'bebedero_vacio', 'cama_de_paja', 'arbusto_bayas',
      'arbusto', 'tierra_blanda', 'roca_para_asolearse', 'basurero', 'cartel', 'flores_amarillas', 'flores_rosadas',
      'flores_blancas', 'flores_lilas', 'puerta_horizontal_cerrada', 'puerta_horizontal_abierta',
      'puerta_vertical_cerrada', 'puerta_vertical_abierta'])
save(sheet([O.tree(False), O.tree(True)], 2), 'objetos/arbol.png', 32, 32, ['arbol', 'arbol_frutal'])
save(sheet([O.bench()], 1), 'objetos/banca.png', 32, 16, ['banca'], notes='Ocupa 2x1 casillas.')
save(sheet([O.lamp(False), O.lamp(True)], 2), 'objetos/farol.png', 16, 32, ['apagado', 'encendido'])

# Efectos
save(E.efectos(), 'efectos/iconos.png', 16, 16,
     ['corazon', 'nota', 'gota', 'burbuja_corazon', 'zzz', 'moneda', 'sol', 'luna'], pivot='centro')
save(E.chicos(), 'efectos/polvo_brillo.png', 8, 8, ['polvo0', 'polvo1', 'polvo2', 'brillo0', 'brillo1'], pivot='centro')
sh = Canvas(48, 8)
sh.paste(E.shadow(16, 8, 5.6, 1.8), 0, 0)
sh.paste(E.shadow(32, 8, 11.5, 2.6), 16, 0)
sh.image().save(os.path.join(OUT, 'efectos/sombras.png'))
manifest.append({'archivo': 'efectos/sombras.png', 'cuadros': [{'nombre': 'sombra_chica', 'x': 0, 'ancho': 16, 'alto': 8},
                {'nombre': 'sombra_grande', 'x': 16, 'ancho': 32, 'alto': 8}], 'pivote': 'centro',
                 'notas': 'Pixeles opacos: la transparencia la pone el SpriteRenderer (por ejemplo, alfa 0,35).'})

with open(os.path.join(OUT, 'semilla.json'), 'w', encoding='utf-8') as fh:
    json.dump(manifest, fh, ensure_ascii=False, indent=1)


for f in ['base.py', 'personajes.py', 'animales.py', 'tiles.py', 'objetos.py', 'efectos.py', 'generar.py', 'paleta.py', 'vista_previa.py']:
    shutil.copy(os.path.join(os.path.dirname(__file__), f), os.path.join(OUT, 'fuente', f))
