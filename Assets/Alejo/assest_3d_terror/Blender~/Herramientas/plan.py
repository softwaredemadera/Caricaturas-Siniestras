# -*- coding: utf-8 -*-
"""Plan de decoración de Mapa_caricaturas -> decoracion_funeraria.json
Coordenadas de mundo de Unity. yaw: 0 = frente mira +Z (norte), 90 = +X (este), 180 = -Z, -90 = -X.
"""
import json, math
D = json.load(open('/home/claude/mapa/dims.json'))
PISO = {'P4': 0.25, 'P3': -8.75, 'P2': -16.75, 'P1': -25.25}
NOMBRE_PISO = {'P4': 'Piso4_Oficinas', 'P3': 'Piso3_Taller', 'P2': 'Piso2_Velacion', 'P1': 'Piso1_Crematorio'}
G = 0.05
items = []

def key(a):
    return {'horno': 'P_01_Horno_Crematorio', 'mesa_nec': 'P_02_Mesa_Necropsia', 'camara': 'P_03_Camara_Morgue',
            'ataud': 'P_04_Ataud_Catafalco', 'banca': 'P_05_Banca_Capilla', 'candelabro': 'P_06_Candelabro_Cirios',
            'corona': 'P_07_Corona_Funebre', 'banco': 'P_08_Banco_Carpintero', 'urna': 'P_09_Urna_Pedestal',
            'reloj': 'P_10_Reloj_Pendulo', 'escritorio': '01_Escritorio_Oficina', 'silla': '02_Silla_Ejecutiva',
            'monitor': '03_Computadora_Monitor', 'archivador': '04_Archivador_Metalico', 'dispensador': '05_Dispensador_Agua',
            'cafetera': '06_Cafetera_Oficina', 'microondas': '07_Microondas_Oficina', 'frigobar': '08_Frigobar_Oficina',
            'inodoro': '09_Inodoro_Bano', 'lavamanos': '10_Lavamanos_Mueble', 'escritorio_ind': 'Escritorio_individual',
            'mesa': 'Mesa_pequeña', 'sofa': 'Mueble_largo_ofi', 'sillon': 'Sillon_individual', 'telefono': 'Telefono',
            'biblioteca': 'biblioteca', 'compu': 'compu_01', 'libros': 'libos_pila'}[a]

def put(piso, zona, a, x, z, yaw=0, sobre=0.0, collider=None):
    """sobre = altura sobre el piso (mesa, tarima). """
    k = key(a)
    small = a in ('monitor', 'telefono', 'cafetera', 'microondas', 'compu', 'libros')
    items.append({'piso': piso, 'zona': zona, 'asset': k, 'x': round(x, 3), 'y': round(PISO[piso] + sobre, 3),
                  'z': round(z, 3), 'yaw': yaw, 'collider': (not small) if collider is None else collider,
                  'sobre': sobre})

def wall(a, side, coord, along, piso, zona, sobre=0.0, gap=G):
    """coloca con la espalda contra un muro. side: S (muro al sur, mira +Z), N, W (mira +X), E"""
    d = D[key(a)]; zmin = d['zmin']
    if side == 'S': put(piso, zona, a, along, coord - zmin + gap, 0, sobre)
    elif side == 'N': put(piso, zona, a, along, coord + zmin - gap, 180, sobre)
    elif side == 'W': put(piso, zona, a, coord - zmin + gap, along, 90, sobre)
    elif side == 'E': put(piso, zona, a, coord + zmin - gap, along, -90, sobre)

# ============================================================ PISO 4 · OFICINAS (y = 0.25)
P = 'P4'
# Dirección (N1)
put(P, 'Direccion', 'escritorio', -9.5, 6.8, 0)
put(P, 'Direccion', 'silla', -9.5, 7.55, 180)
put(P, 'Direccion', 'monitor', -9.85, 6.78, 0, sobre=0.75)
put(P, 'Direccion', 'telefono', -9.0, 6.62, 0, sobre=0.75)
put(P, 'Direccion', 'sillon', -10.3, 5.45, 0); put(P, 'Direccion', 'sillon', -8.7, 5.45, 0)
wall('biblioteca', 'W', -16.0, 6.5, P, 'Direccion')
wall('reloj', 'N', 9.98, -14.8, P, 'Direccion')
wall('archivador', 'W', -16.0, 3.6, P, 'Direccion'); wall('archivador', 'W', -16.0, 4.12, P, 'Direccion')
# Archivo (N2)
for z in (5.0, 5.5, 6.0, 6.5, 7.0): wall('archivador', 'W', -3.0, z, P, 'Archivo')
wall('escritorio_ind', 'N', 9.98, -0.6, P, 'Archivo')
put(P, 'Archivo', 'silla', -0.6, 9.0, 0)
put(P, 'Archivo', 'compu', -0.85, 9.74, 180, sobre=0.718)
put(P, 'Archivo', 'libros', -0.15, 9.72, 150, sobre=0.718)
# Sala de espera (N3)
wall('sofa', 'E', 7.25, 6.5, P, 'Sala_Espera')
put(P, 'Sala_Espera', 'mesa', 5.35, 6.5, 90)
put(P, 'Sala_Espera', 'cafetera', 5.35, 6.0, -90, sobre=0.934)
put(P, 'Sala_Espera', 'sillon', 3.95, 6.5, 90)
wall('dispensador', 'N', 9.98, 2.1, P, 'Sala_Espera')
put(P, 'Sala_Espera', 'urna', 2.1, 3.0, 45)
# Ventas / exhibición de ataúdes (N4)
wall('ataud', 'N', 9.98, 14.7, P, 'Ventas')
wall('candelabro', 'N', 9.98, 12.85, P, 'Ventas')
put(P, 'Ventas', 'escritorio', 10.8, 5.6, 0)
put(P, 'Ventas', 'silla', 10.8, 6.35, 180)
put(P, 'Ventas', 'monitor', 10.45, 5.58, 0, sobre=0.75)
put(P, 'Ventas', 'telefono', 11.25, 5.45, 0, sobre=0.75)
put(P, 'Ventas', 'sillon', 10.15, 4.35, 0); put(P, 'Ventas', 'sillon', 11.45, 4.35, 0)
wall('biblioteca', 'W', 7.75, 8.3, P, 'Ventas')
# Cafetería (S1)
wall('mesa', 'S', -10.0, -14.0, P, 'Cafeteria')
put(P, 'Cafeteria', 'cafetera', -14.45, -9.6, 0, sobre=0.934)
put(P, 'Cafeteria', 'microondas', -13.6, -9.6, 0, sobre=0.934)
wall('frigobar', 'W', -16.0, -8.3, P, 'Cafeteria')
wall('dispensador', 'S', -10.0, -12.3, P, 'Cafeteria')
# Baño (S2)
wall('inodoro', 'S', -10.0, -10.4, P, 'Bano'); wall('inodoro', 'S', -10.0, -9.1, P, 'Bano')
wall('lavamanos', 'E', -6.0, -8.8, P, 'Bano'); wall('lavamanos', 'E', -6.0, -7.7, P, 'Bano')
# Contabilidad (S3)
wall('escritorio_ind', 'S', -10.0, 0.1, P, 'Contabilidad')
put(P, 'Contabilidad', 'silla', 0.1, -9.0, 180)
put(P, 'Contabilidad', 'compu', -0.25, -9.78, 0, sobre=0.718)
put(P, 'Contabilidad', 'telefono', 0.55, -9.76, 0, sobre=0.718)
wall('archivador', 'W', -2.5, -8.8, P, 'Contabilidad'); wall('archivador', 'W', -2.5, -8.28, P, 'Contabilidad')
wall('biblioteca', 'E', 2.75, -6.0, P, 'Contabilidad')
# Sala de reuniones (S4)
wall('sofa', 'S', -10.0, 6.5, P, 'Reuniones')
put(P, 'Reuniones', 'mesa', 6.5, -8.2, 0)
put(P, 'Reuniones', 'sillon', 5.8, -7.0, 180); put(P, 'Reuniones', 'sillon', 7.2, -7.0, 180)
wall('reloj', 'W', 3.25, -6.0, P, 'Reuniones')
for x in (11.0, 11.52, 12.04): wall('archivador', 'S', -10.0, x, P, 'Reuniones')
wall('candelabro', 'S', -10.0, 15.3, P, 'Reuniones')

# ============================================================ PISO 3 · TALLER (y = -8.75)
P = 'P3'
wall('banco', 'N', 9.74, -13.0, P, 'Taller_Principal'); wall('banco', 'N', 9.74, -9.6, P, 'Taller_Principal')
wall('banco', 'W', -16.0, 5.2, P, 'Taller_Principal')
put(P, 'Taller_Principal', 'ataud', -11.5, 4.6, 0)
for x in (-4.6, -1.6):
    for z in (8.8, 7.5, 6.2): put(P, 'Bodega_Ataudes', 'ataud', x, z, 0)
wall('banco', 'N', 9.74, 4.6, P, 'Aditamentos'); wall('banco', 'N', 9.74, 8.0, P, 'Aditamentos')
for z in (8.8, 7.6, 6.4): wall('corona', 'E', 16.0, z, P, 'Aditamentos')
for x in (12.9, 13.9, 14.9): put(P, 'Aditamentos', 'candelabro', x, 3.6, 0)
put(P, 'Aditamentos', 'banca', 6.5, 5.3, 0)
put(P, 'Aditamentos', 'urna', 10.0, 9.35, 0); put(P, 'Aditamentos', 'urna', 10.7, 9.35, 0)
wall('banco', 'S', -10.75, -13.9, P, 'Deposito_Madera')
put(P, 'Deposito_Madera', 'urna', -15.45, -6.0, 0); put(P, 'Deposito_Madera', 'urna', -15.45, -6.75, 0)
for z in (-10.75, -9.63, -8.51): wall('banca', 'S', z, -8.6, P, 'Deposito_Bancas', gap=0.06)
for x in (-1.8, -0.75, 0.3): wall('candelabro', 'S', -10.75, x, P, 'Deposito_Candelabros')
wall('corona', 'W', -2.5, -7.0, P, 'Deposito_Candelabros')
wall('reloj', 'S', -5.5, 8.0, P, 'Hall')

# ============================================================ PISO 2 · VELACIÓN Y CAPILLAS (y = -16.75)
P = 'P2'
T_ALTA, T_MEDIA = 1.14, 0.79
# Capilla oeste (N1): altar escalonado al oeste
put(P, 'Capilla_Oeste', 'corona', -15.1, 5.25, 90, sobre=T_ALTA)
put(P, 'Capilla_Oeste', 'candelabro', -15.25, 3.0, 90, sobre=T_ALTA)
put(P, 'Capilla_Oeste', 'candelabro', -15.25, 7.5, 90, sobre=T_ALTA)
for x in (-10.9, -9.4, -7.9):
    for z in (3.4, 7.2): put(P, 'Capilla_Oeste', 'banca', x, z, -90)
# Sala de velación central (N2): tarima al norte
put(P, 'Velacion_Central', 'ataud', -3.0, 8.45, 180, sobre=T_ALTA)
put(P, 'Velacion_Central', 'candelabro', -5.6, 8.4, 180, sobre=T_ALTA)
put(P, 'Velacion_Central', 'candelabro', -0.4, 8.4, 180, sobre=T_ALTA)
put(P, 'Velacion_Central', 'corona', -5.3, 6.62, 180, sobre=T_MEDIA)
put(P, 'Velacion_Central', 'corona', -0.7, 6.62, 180, sobre=T_MEDIA)
for x in (-4.7, -1.3):
    for z in (3.9, 2.4): put(P, 'Velacion_Central', 'banca', x, z, 0)
# Gran sala de velación (N3): tarima al este
put(P, 'Velacion_Este', 'ataud', 15.0, 5.75, -90, sobre=1.04)
put(P, 'Velacion_Este', 'candelabro', 15.0, 3.3, -90, sobre=1.04)
put(P, 'Velacion_Este', 'candelabro', 15.0, 8.2, -90, sobre=1.04)
put(P, 'Velacion_Este', 'corona', 13.05, 4.3, -90, sobre=0.68)
put(P, 'Velacion_Este', 'corona', 13.05, 7.2, -90, sobre=0.68)
for x in (11.0, 9.6, 8.2, 6.8):
    for z in (4.1, 7.5): put(P, 'Velacion_Este', 'banca', x, z, 90)
wall('sofa', 'W', 1.51, 7.6, P, 'Velacion_Este')
put(P, 'Velacion_Este', 'sillon', 2.55, 4.3, 90)
put(P, 'Velacion_Este', 'urna', 2.1, 2.85, 0)
# Capilla pequeña (S1)
wall('urna', 'S', -10.74, -13.86, P, 'Capilla_Sur')
wall('candelabro', 'S', -10.74, -15.2, P, 'Capilla_Sur'); wall('candelabro', 'S', -10.74, -12.5, P, 'Capilla_Sur')
put(P, 'Capilla_Sur', 'banca', -13.86, -8.3, 180); put(P, 'Capilla_Sur', 'banca', -13.86, -6.9, 180)
# Sala de familias (S2)
wall('sofa', 'S', -10.74, -8.6, P, 'Sala_Familias')
put(P, 'Sala_Familias', 'mesa', -8.6, -8.9, 0)
put(P, 'Sala_Familias', 'cafetera', -8.35, -8.9, 0, sobre=0.934)
put(P, 'Sala_Familias', 'sillon', -9.5, -7.55, 180); put(P, 'Sala_Familias', 'sillon', -7.7, -7.55, 180)
wall('dispensador', 'S', -10.74, -6.45, P, 'Sala_Familias')
# Sala de flores (S3)
for x in (-1.75, -0.65, 0.45): wall('corona', 'S', -10.74, x, P, 'Sala_Flores')
put(P, 'Sala_Flores', 'mesa', -0.75, -6.4, 90)
# Memorial del pasillo
wall('urna', 'S', -6.0, 8.0, P, 'Memorial', gap=0.1)
wall('candelabro', 'S', -6.0, 6.8, P, 'Memorial'); wall('candelabro', 'S', -6.0, 9.2, P, 'Memorial')

# ============================================================ PISO 1 · CREMATORIO Y MORGUE (y = -25.25)
P = 'P1'
wall('horno', 'N', 9.25, 7.65, P, 'Crematorio')
wall('horno', 'W', 1.51, 7.9, P, 'Crematorio')
put(P, 'Crematorio', 'mesa_nec', 7.65, 4.6, 0)
put(P, 'Crematorio', 'urna', 4.9, 8.95, 0); put(P, 'Crematorio', 'urna', 5.6, 8.95, 0)
for x in (-4.4, -1.5): wall('camara', 'N', 9.25, x, P, 'Morgue')
put(P, 'Morgue', 'mesa_nec', -3.0, 4.2, 0)
put(P, 'Necropsias', 'mesa_nec', -12.0, 6.9, 0); put(P, 'Necropsias', 'mesa_nec', -12.0, 3.9, 0)
wall('lavamanos', 'W', -16.0, 8.4, P, 'Necropsias')
wall('archivador', 'W', -16.0, 4.0, P, 'Necropsias'); wall('archivador', 'W', -16.0, 4.52, P, 'Necropsias')
put(P, 'Necropsias', 'mesa', -9.2, 5.4, 90)
wall('escritorio_ind', 'S', -10.74, -13.9, P, 'Consultorio')
put(P, 'Consultorio', 'silla', -13.9, -9.75, 180)
put(P, 'Consultorio', 'compu', -14.3, -10.5, 0, sobre=0.718)
put(P, 'Consultorio', 'telefono', -13.4, -10.48, 0, sobre=0.718)
wall('archivador', 'W', -15.98, -8.0, P, 'Consultorio'); wall('archivador', 'W', -15.98, -7.48, P, 'Consultorio')
wall('reloj', 'E', -11.74, -6.0, P, 'Consultorio')
put(P, 'Necropsia_2', 'mesa_nec', -8.6, -7.4, 0)
wall('lavamanos', 'S', -10.74, -10.5, P, 'Necropsia_2')
wall('archivador', 'S', -10.74, -6.5, P, 'Necropsia_2')
wall('camara', 'S', -10.74, -0.75, P, 'Camara_Fria')
wall('horno', 'E', 16.01, -1.9, P, 'Crematorio_2'); wall('horno', 'E', 16.01, -4.6, P, 'Crematorio_2')
put(P, 'Crematorio_2', 'urna', 11.4, -6.1, 0); put(P, 'Crematorio_2', 'urna', 12.1, -6.1, 0)
wall('candelabro', 'S', -6.0, 8.0, P, 'Pasillo')

# ============================================================ LUCES (puntuales cálidas, sin sombras)
luces = []
def luz(piso, x, z, inten=2.2, rango=7.5, parpadeo=False, fuego=False):
    luces.append({'piso': piso, 'x': x, 'y': round(PISO[piso] + (2.9 if piso != 'P4' else 2.6), 2), 'z': z,
                  'intensidad': inten, 'rango': rango, 'parpadeo': parpadeo, 'fuego': fuego})
for p in ('P1', 'P2', 'P3'):
    for (x, z) in ((-11.6, 5.4), (-2.9, 5.4), (5.5, 5.8), (11.5, 5.8), (-13.9, -7.2), (-8.6, -7.2), (-0.7, -7.2), (-8.0, -0.6), (4.0, -0.6), (8.0, -3.0)):
        luz(p, x, z, parpadeo=(p == 'P2' and abs(z) > 3), fuego=False)
luz('P1', 7.65, 6.2, 3.5, 6, True, True); luz('P1', 3.9, 7.9, 3.5, 6, True, True); luz('P1', 13.0, -3.2, 3.5, 7, True, True)
luz('P2', -14.6, 5.25, 2.5, 6, True); luz('P2', 14.2, 5.75, 2.5, 6, True)
for (x, z) in ((-9.5, 5.5), (-0.5, -6.5), (12.0, 6.0), (-13.5, -7.0)): luz('P4', x, z, 1.4, 7)

# ============================================================ PISOS / ALFOMBRAS superpuestos (quads)
overlays = []
def ov(piso, x0, z0, x1, z1, mat, eje='x'):
    overlays.append({'piso': piso, 'x0': x0, 'z0': z0, 'x1': x1, 'z1': z1, 'y': round(PISO[piso] + 0.006, 3), 'material': mat, 'eje': eje})
# alfombras de pasillo central en capillas y velación
ov('P2', -12.15, 4.85, -7.3, 5.75, 'Alfombra', 'x')
ov('P2', -3.45, 1.35, -2.55, 5.4, 'Alfombra', 'z')
ov('P2', 1.6, 5.45, 12.7, 6.15, 'Alfombra', 'x')
ov('P2', -14.4, -7.4, -13.3, -4.1, 'Alfombra', 'z')
# damero clínico en morgue y necropsias del piso 1
for r in ((-15.98, 1.35, -7.27, 9.25), (-6.73, 1.35, 0.99, 9.25), (-15.96, -10.72, -11.76, -4.11),
          (-11.22, -10.72, -6.02, -3.61), (-2.48, -10.72, 0.99, -3.76)):
    ov('P1', *r, 'Damero')
# alfombra en la dirección (piso 4)
ov('P4', -11.6, 4.6, -7.4, 8.6, 'Alfombra', 'x')

zonas_muro = [
    {'piso': 'P1', 'x0': 1.4, 'z0': 1.6, 'x1': 16.6, 'z1': 9.6, 'material': 'Ladrillo'},
    {'piso': 'P1', 'x0': 10.7, 'z0': -9.7, 'x1': 16.6, 'z1': 1.8, 'material': 'Ladrillo'},
    {'piso': 'P1', 'x0': 5.5, 'z0': -6.6, 'x1': 10.9, 'z1': -0.4, 'material': 'Ladrillo'},
]
config = {
    'pisos': [{'id': k, 'nombre': NOMBRE_PISO[k], 'y': v} for k, v in PISO.items()],
    'materialPiso': {'P1': 'PiedraHollin', 'P2': 'TablonOscuro', 'P3': 'TablasRusticas', 'P4': 'BaldosaBeige'},
    'materialMuro': {'P1': 'AzulejoManchado', 'P2': 'TapizFriso', 'P3': 'TablonCrudo', 'P4': 'YesoFriso'},
}
out = {'items': items, 'luces': luces, 'alfombras': overlays, 'zonasMuro': zonas_muro,
       'pisos': config['pisos'],
       'materialPiso': [{'piso': k, 'material': v} for k, v in config['materialPiso'].items()],
       'materialMuro': [{'piso': k, 'material': v} for k, v in config['materialMuro'].items()]}
json.dump(out, open('/home/claude/mapa/decoracion_funeraria.json', 'w'), indent=1, ensure_ascii=False)
print(len(items), 'objetos', len(luces), 'luces', len(overlays), 'alfombras')

# =====================================================================================
# SEGUNDA TANDA: lámparas colgantes, apliques de pasillo/escaleras, plantas y cuadros
# =====================================================================================
import random
from shapely.geometry import Polygon, box as sbox, Point
random.seed(21)
B = json.load(open('/home/claude/mapa/boxes.json'))
TECHO = {'P1': -21.25, 'P2': -12.75, 'P3': -4.25, 'P4': 4.25}
# zonas con techo encima (para colgar lámparas)
CUBIERTO = {
 'P1': [(-16.5, -11.25, 1.5, 10.25), (1.5, 1.75, 16.5, 9.75), (1.5, -6.5, 10.63, 2.13), (10.5, -1.67, 16.5, 1.75)],
 'P2': [(-16.5, -11.25, 1.5, 10.25), (1.5, 1.75, 16.5, 9.75), (1.5, -6.5, 10.63, 2.13), (10.35, -1.25, 15.94, 2.18)],
 'P3': [(-16.5, -11.25, 1.5, 10.25), (1.5, 2.25, 16.5, 10.25), (1.5, -5.25, 10.62, 2.62), (10.68, -0.75, 16.08, 2.67)],
 'P4': [(-17.5, -11.25, 17.0, 11.5)],
}
CUARTOS = {
 'P1': [('Necropsias', -16, 1.31, -7.25, 9.25, 1), ('Morgue', -6.75, 1.31, 1.01, 9.25, 1), ('Crematorio', 1.51, 2.25, 13.25, 9.25, 2),
        ('Consultorio', -15.98, -10.74, -11.74, -4.09, 1), ('Necropsia_2', -11.24, -10.74, -6, -3.59, 1), ('Camara_Fria', -2.5, -10.74, 1.01, -3.74, 1),
        ('Crematorio_2', 10.85, -1.6, 16.0, 1.75, 1), ('Hall', 5.66, -6, 10.35, -0.58, 1), ('Pasillo', -16, -3.3, 10.3, 1.3, 3)],
 'P2': [('Capilla_Oeste', -16, 1.31, -7.25, 9.25, 1), ('Velacion_Central', -6.75, 1.31, 1.01, 9.25, 1), ('Velacion_Este', 1.51, 2.25, 16, 9.25, 2),
        ('Capilla_Sur', -15.98, -10.74, -11.74, -4.09, 1), ('Sala_Familias', -11.24, -10.74, -6, -3.59, 1), ('Sala_Flores', -2.5, -10.74, 1.01, -3.74, 1),
        ('Memorial', 5.66, -6, 10.35, -0.58, 1), ('Pasillo', -16, -3.3, 10.3, 1.3, 3), ('Llegada_Escalera', 10.85, -1.2, 15.9, 1.75, 1)],
 'P3': [('Taller_Principal', -16, 1.81, -7.25, 9.74, 1), ('Bodega_Ataudes', -6.75, 1.81, 1.01, 9.74, 1), ('Aditamentos', 1.51, 2.75, 16, 9.74, 2),
        ('Deposito_Madera', -16, -10.75, -11.75, -3.6, 1), ('Deposito_Bancas', -11.25, -10.75, -6, -3.1, 1), ('Deposito_Candelabros', -2.5, -10.75, 1.01, -3.49, 1),
        ('Hall', 5.66, -5.5, 10.35, -0.08, 1), ('Pasillo', -16, -3.1, 10.3, 1.8, 3), ('Llegada_Escalera', 10.85, -0.7, 16, 2.25, 1)],
 'P4': [('Direccion', -16, 2.0, -3.5, 9.98, 2), ('Archivo', -3, 4.25, 1, 9.98, 1), ('Sala_Espera', 1.5, 2.2, 7.25, 9.98, 1), ('Ventas', 7.75, 3.0, 16, 9.98, 2),
        ('Cafeteria', -16, -10, -11.75, -3.35, 1), ('Bano', -11.25, -10, -6, -2.85, 1), ('Contabilidad', -2.5, -10, 2.75, -3, 1),
        ('Reuniones', 3.25, -10, 10.32, -3, 2), ('Pasillo', -16, -2.8, 10.3, 2.0, 3), ('Llegada_Escalera', 10.82, 0.6, 16, 2.5, 1)],
}

def cubierto(p, x, z): return any(a <= x <= c and b <= z <= d for a, b, c, d in CUBIERTO[p])

def alto_item(it):
    return it['sobre'] + D[it['asset']]['h'] if D[it['asset']]['h'] > 0 else 0
def foot(it):
    d = D[it['asset']]; t = math.radians(it['yaw']); c, s = math.cos(t), math.sin(t)
    return Polygon([(it['x'] + lx * c + lz * s, it['z'] - lx * s + lz * c) for lx, lz in ((-d['hx'], d['zmin']), (d['hx'], d['zmin']), (d['hx'], d['zmax']), (-d['hx'], d['zmax']))])

# ----------------------------------------------------------- lámparas colgantes (una o más por cuarto)
for p, cuartos in CUARTOS.items():
    for (n, x0, z0, x1, z1, k) in cuartos:
        if n == 'Pasillo':
            xs = [x0 + (x1 - x0) * (i + 0.5) / k for i in range(k)]; pts = [(x, (z0 + z1) / 2) for x in xs]
        elif k == 2:
            if x1 - x0 > z1 - z0: pts = [(x0 + (x1 - x0) * .27, (z0 + z1) / 2), (x0 + (x1 - x0) * .73, (z0 + z1) / 2)]
            else: pts = [((x0 + x1) / 2, z0 + (z1 - z0) * .3), ((x0 + x1) / 2, z0 + (z1 - z0) * .7)]
        else:
            pts = [((x0 + x1) / 2, (z0 + z1) / 2)]
        for (x, z) in pts:
            for intento in range(6):
                choca = any(it['piso'] == p and alto_item(it) > 2.3 and foot(it).distance(Point(x, z)) < 0.9 for it in items)
                if not choca and cubierto(p, x, z): break
                x += 0.9 * (1 if intento % 2 == 0 else -2)
            else:
                continue
            items.append({'piso': p, 'zona': n, 'asset': 'P_11_Lampara_Colgante', 'x': round(x, 2), 'y': TECHO[p], 'z': round(z, 2),
                          'yaw': random.choice([0, 30, 60, 90]), 'collider': False, 'sobre': 0, 'fijo': True})

# ----------------------------------------------------------- muros: candidatos para apliques y cuadros
VIDRIOS = [b for b in B if (b['max'][0] - b['min'][0] < .06 or b['max'][2] - b['min'][2] < .06) and b['max'][1] - b['min'][1] < 3.5]
def muros_piso(p):
    y0 = PISO[p]; r = []
    for b in B:
        lo, hi = b['min'], b['max']
        if hi[1] < y0 + 2.6 or lo[1] > y0 + 0.5: continue
        if hi[1] - lo[1] < 2.0: continue
        if b in VIDRIOS: continue
        if b['path'].split('/')[0].startswith(('Pisos', 'Techos', 'Tarimas', 'Hornos')) or 'Stairs' in b['path']: continue
        r.append(b)
    return r
def candidatos(p):
    ms = muros_piso(p); polys = [sbox(b['min'][0], b['min'][2], b['max'][0], b['max'][2]) for b in ms]
    out = []
    for b in ms:
        lo, hi = b['min'], b['max']
        caras = [((lo[0], None), (-1, 0), 'z'), ((hi[0], None), (1, 0), 'z'), ((None, lo[2]), (0, -1), 'x'), ((None, hi[2]), (0, 1), 'x')]
        for (fx, fz), (nx, nz), eje in caras:
            a0, a1 = (lo[2], hi[2]) if eje == 'z' else (lo[0], hi[0])
            L = a1 - a0
            if L < 1.0: continue
            t = a0 + 0.5
            while t <= a1 - 0.5:
                px, pz = (fx, t) if eje == 'z' else (t, fz)
                probe = Point(px + nx * 0.35, pz + nz * 0.35)
                if not any(q.contains(probe) for q in polys):
                    out.append({'x': px, 'z': pz, 'nx': nx, 'nz': nz, 'eje': eje})
                t += 0.5
    return out
def cuarto_de(p, x, z):
    for (n, x0, z0, x1, z1, k) in CUARTOS[p]:
        if x0 - 0.05 <= x <= x1 + 0.05 and z0 - 0.05 <= z <= z1 + 0.05: return n
    return None
def ventana_cerca(p, c, yc, half_w, half_h):
    for v in VIDRIOS:
        lo, hi = v['min'], v['max']
        if hi[1] < yc - half_h or lo[1] > yc + half_h: continue
        if c['eje'] == 'z':
            if abs(lo[0] - c['x']) > 1.2 and abs(hi[0] - c['x']) > 1.2: continue
            if lo[2] - half_w < c['z'] < hi[2] + half_w: return True
        else:
            if abs(lo[2] - c['z']) > 1.2 and abs(hi[2] - c['z']) > 1.2: continue
            if lo[0] - half_w < c['x'] < hi[0] + half_w: return True
    return False
LIBRE = {  # escaleras, puertas, ascensor, spawn
 'P4': [(10.68, -6.1, 16.11, 0.6), (-6, -3.4, -2.5, -1.6)],
 'P3': [(4.89, -10.85, 10.6, -6.0), (10.58, -6.94, 16.01, 0.23), (1.5, -6.0, 4.9, -3.6), (9.2, -0.6, 11.3, 2.3), (-6, -3.4, -2.5, -1.6)],
 'P2': [(5.06, -11.05, 10.63, -6.44), (10.85, -6.55, 16.28, -0.58), (1.5, -6.5, 4.9, -4.0), (9.2, -0.6, 11.9, 2.3), (-6, -3.4, -2.5, -1.6)],
 'P1': [(4.98, -10.82, 10.55, -6.62), (1.5, -6.5, 4.9, -4.0), (-6, -3.4, -2.5, -1.6), (2.5, -2.6, 4.0, -1.0)],
}
def en_libre(p, poly): return any(poly.intersects(sbox(*r)) for r in LIBRE[p])
def yaw_de(nx, nz): return round(math.degrees(math.atan2(nx, nz)))

# ----------------------------------------------------------- apliques (pasillos, halls y escaleras)
ESCALERA_APLIQUES = {  # (x, z, yaw) en descansos / llegadas de escalera
 'P1': [(3.2, -10.74, 0), (1.51, -8.6, 90)],
 'P2': [(3.2, -10.74, 0), (1.51, -8.6, 90), (13.4, 1.75, 180)],
 'P3': [(3.2, -10.75, 0), (1.51, -8.6, 90), (13.4, 2.25, 180)],
 'P4': [(13.4, 2.5, 180)],
}
for p in PISO:
    puestos = []
    for (x, z, yw) in ESCALERA_APLIQUES[p]:
        items.append({'piso': p, 'zona': 'Escaleras', 'asset': 'P_12_Lampara_Pasillo', 'x': x, 'y': round(PISO[p] + 2.25, 3), 'z': z, 'yaw': yw, 'collider': False, 'sobre': 2.25, 'fijo': True})
        puestos.append((x, z))
    cs = [c for c in candidatos(p) if cuarto_de(p, c['x'] + c['nx'] * .4, c['z'] + c['nz'] * .4) in ('Pasillo', 'Hall', 'Memorial')]
    random.shuffle(cs)
    n = 0
    for c in cs:
        if n >= 7: break
        if any(math.hypot(c['x'] - a, c['z'] - b) < 4.5 for a, b in puestos): continue
        if ventana_cerca(p, c, PISO[p] + 2.25, 0.4, 0.3): continue
        pg = Point(c['x'] + c['nx'] * .2, c['z'] + c['nz'] * .2).buffer(0.25)
        if en_libre(p, pg): continue
        if any(it['piso'] == p and alto_item(it) > 1.9 and foot(it).distance(pg) < 0.3 for it in items): continue
        items.append({'piso': p, 'zona': 'Pasillo', 'asset': 'P_12_Lampara_Pasillo', 'x': round(c['x'], 3), 'y': round(PISO[p] + 2.25, 3), 'z': round(c['z'], 3),
                      'yaw': yaw_de(c['nx'], c['nz']), 'collider': False, 'sobre': 2.25, 'fijo': True})
        puestos.append((c['x'], c['z'])); n += 1

# ----------------------------------------------------------- cuadros
D.update({f'P_15_Cuadro_{i:02d}': D['P_15_Cuadro'] for i in range(1, 7)})
NO_CUADROS = {'Bano', 'Llegada_Escalera', 'Camara_Fria'}
for p in PISO:
    cs = [c for c in candidatos(p)]
    random.shuffle(cs)
    puestos, por_cuarto, n = [], {}, 0
    orden = list(range(1, 7)); random.shuffle(orden)
    for c in cs:
        if n >= 8: break
        cu = cuarto_de(p, c['x'] + c['nx'] * .4, c['z'] + c['nz'] * .4)
        if cu is None or cu in NO_CUADROS or por_cuarto.get(cu, 0) >= 2: continue
        if any(math.hypot(c['x'] - a, c['z'] - b) < 3.0 for a, b in puestos): continue
        if ventana_cerca(p, c, PISO[p] + 1.7, 0.55, 0.65): continue
        frente = Polygon([(c['x'] + c['nz'] * .5, c['z'] - c['nx'] * .5), (c['x'] - c['nz'] * .5, c['z'] + c['nx'] * .5),
                          (c['x'] - c['nz'] * .5 + c['nx'] * .7, c['z'] + c['nx'] * .5 + c['nz'] * .7), (c['x'] + c['nz'] * .5 + c['nx'] * .7, c['z'] - c['nx'] * .5 + c['nz'] * .7)])
        if any(it['piso'] == p and alto_item(it) > 1.1 and foot(it).intersects(frente) for it in items if it['asset'] not in ('P_11_Lampara_Colgante',)): continue
        if any(it['piso'] == p and it['asset'] == 'P_12_Lampara_Pasillo' and math.hypot(it['x'] - c['x'], it['z'] - c['z']) < 1.2 for it in items): continue
        if en_libre(p, frente): continue
        num = orden[n % 6]
        items.append({'piso': p, 'zona': cu, 'asset': f'P_15_Cuadro_{num:02d}', 'x': round(c['x'], 3), 'y': round(PISO[p] + 1.65, 3), 'z': round(c['z'], 3),
                      'yaw': yaw_de(c['nx'], c['nz']), 'collider': False, 'sobre': 1.65, 'fijo': True})
        puestos.append((c['x'], c['z'])); por_cuarto[cu] = por_cuarto.get(cu, 0) + 1; n += 1
D.update({f'P_15_Cuadro_{i:02d}': D['P_15_Cuadro'] for i in range(1, 7)})

# ----------------------------------------------------------- plantas (pasillos, salas y escaleras)
PLANTAS_ESCALERA = {'P1': [(2.2, -10.05)], 'P2': [(2.2, -10.05), (15.35, 1.15)], 'P3': [(2.2, -10.05), (15.35, 1.6)], 'P4': [(15.3, 1.85)]}
for p in PISO:
    k = 0
    for (x, z) in PLANTAS_ESCALERA[p]:
        items.append({'piso': p, 'zona': 'Escaleras', 'asset': 'P_13_Planta_Marchita', 'x': x, 'y': PISO[p], 'z': z,
                      'yaw': random.randint(0, 359), 'collider': True, 'sobre': 0}); k += 1
    cs = candidatos(p); random.shuffle(cs)
    puestos = list(PLANTAS_ESCALERA[p]); n = 0
    for c in cs:
        if n >= 5: break
        cu = cuarto_de(p, c['x'] + c['nx'] * .5, c['z'] + c['nz'] * .5)
        if cu not in ('Pasillo', 'Hall', 'Memorial', 'Sala_Espera', 'Ventas', 'Direccion', 'Capilla_Oeste', 'Velacion_Este', 'Sala_Familias', 'Reuniones', 'Crematorio'): continue
        x, z = c['x'] + c['nx'] * .7, c['z'] + c['nz'] * .7
        pg = Point(x, z).buffer(0.62)
        if any(sbox(b['min'][0], b['min'][2], b['max'][0], b['max'][2]).intersects(pg) for b in muros_piso(p)): continue
        if any(math.hypot(x - a, z - b) < 4.0 for a, b in puestos): continue
        if en_libre(p, pg): continue
        if any(it['piso'] == p and not it.get('fijo') and foot(it).distance(pg) < 0.15 for it in items): continue
        if any(b['path'].startswith('Tarimas') and b['max'][1] > PISO[p] and b['min'][1] < PISO[p] + 2 and
               sbox(b['min'][0], b['min'][2], b['max'][0], b['max'][2]).distance(pg) < 0.3 for b in B): continue
        a = 'P_13_Planta_Marchita' if (n + k) % 2 == 0 else 'P_14_Planta_Helecho'
        items.append({'piso': p, 'zona': cu, 'asset': a, 'x': round(x, 3), 'y': PISO[p], 'z': round(z, 3), 'yaw': random.randint(0, 359), 'collider': True, 'sobre': 0})
        puestos.append((x, z)); n += 1

# ----------------------------------------------------------- luces: las lámparas traen su luz; quedan fuego y velas
luces[:] = [l for l in luces if l['fuego'] or l['parpadeo']]
for l in luces:
    l['intensidad'] = 16.0 if l['fuego'] else 7.0
    l['rango'] = 9.0 if l['fuego'] else 6.5

for it in items: it.setdefault('fijo', False)
out['items'] = items; out['luces'] = luces
json.dump(out, open('/home/claude/mapa/decoracion_funeraria.json', 'w'), indent=1, ensure_ascii=False)
import collections
print('TOTAL', len(items), 'luces sueltas', len(luces))
print(collections.Counter((i['piso'], i['asset']) for i in items if i['asset'][2:4] in ('11', '12', '13', '14', '15')))

# =====================================================================================
# TECHO ESTILIZADO DEL PISO 4 (ProBuilder) — muros del piso 4: X[-17.015,16.495] Z[-10.75,10.983], tope y=4.25
# =====================================================================================
def caja(n, x0, y0, z0, x1, y1, z1, lados, arriba=None, abajo=None, frente=''):
    return {'nombre': n, 'tipo': 'caja', 'x0': x0, 'y0': y0, 'z0': z0, 'x1': x1, 'y1': y1, 'z1': z1, 'alto': 0,
            'lados': lados, 'arriba': arriba or lados, 'abajo': abajo or lados, 'frente': frente}
def aguas(n, x0, z0, x1, z1, y, h, mat='Pizarra', abajo='Techo'):
    return {'nombre': n, 'tipo': 'cuatroAguas', 'x0': x0, 'y0': y, 'z0': z0, 'x1': x1, 'y1': y + h, 'z1': z1, 'alto': h,
            'lados': mat, 'arriba': mat, 'abajo': abajo, 'frente': ''}
techo = [
    caja('Losa_Cornisa', -17.55, 4.25, -11.3, 17.03, 4.62, 11.53, 'Crema', 'Pizarra', 'Techo'),
    caja('Moldura_Oeste', -17.17, 3.85, -10.9, -17.015, 4.25, 11.13, 'Pal_MaderaOscura'),
    caja('Moldura_Este', 16.495, 3.85, -10.9, 16.65, 4.25, 11.13, 'Pal_MaderaOscura'),
    caja('Moldura_Sur', -17.17, 3.85, -10.9, 16.65, 4.25, -10.75, 'Pal_MaderaOscura'),
    caja('Moldura_Norte', -17.17, 3.85, 10.983, 16.65, 4.25, 11.13, 'Pal_MaderaOscura'),
    aguas('Tejado_Ala_Oeste', -17.35, -11.1, -3.95, 11.33, 4.62, 3.0),
    aguas('Tejado_Ala_Este', 3.95, -11.1, 16.83, 11.33, 4.62, 3.0),
    caja('Cumbrera_Oeste', -10.75, 7.55, -4.4, -10.55, 7.72, 4.63, 'Pal_Negro'),
    caja('Cumbrera_Este', 10.29, 7.55, -4.4, 10.49, 7.72, 4.63, 'Pal_Negro'),
    caja('Torre_Central', -3.9, 4.62, -11.05, 3.9, 7.8, 11.28, 'Crema', 'Pizarra', 'Techo'),
    caja('Torre_Cornisa', -4.3, 7.8, -11.45, 4.3, 8.15, 11.68, 'Pal_MaderaOscura', 'Pizarra'),
    aguas('Torre_Tejado', -4.1, -11.25, 4.1, 11.48, 8.15, 1.3),
    caja('Letrero_Sur', -3.1, 5.3, -11.17, 3.1, 7.15, -11.05, 'Pal_MaderaOscura', frente='S'),
    caja('Letrero_Norte', -3.1, 5.3, 11.28, 3.1, 7.15, 11.4, 'Pal_MaderaOscura', frente='N'),
    caja('Pilastra_SO', -17.3, -0.3, -11.05, -16.6, 4.25, -10.35, 'Crema'),
    caja('Pilastra_NO', -17.3, -0.3, 10.58, -16.6, 4.25, 11.28, 'Crema'),
    caja('Pilastra_SE', 16.2, -0.3, -11.05, 16.9, 4.25, -10.35, 'Crema'),
    caja('Pilastra_NE', 16.2, -0.3, 10.58, 16.9, 4.25, 11.28, 'Crema'),
    caja('Chimenea', 11.6, 5.0, 3.5, 12.5, 9.0, 4.4, 'LadrilloHollin', 'Pal_Negro'),
    caja('Chimenea_Tapa', 11.45, 9.0, 3.35, 12.65, 9.25, 4.55, 'Pal_Negro'),
]
# luces exteriores que iluminan los letreros
for z, s in ((-11.9, 'S'), (12.15, 'N')):
    luces.append({'piso': 'P4', 'x': 0.0, 'y': 7.6, 'z': z, 'intensidad': 9.0, 'rango': 6.0, 'parpadeo': False, 'fuego': False})
out['techo'] = techo; out['luces'] = luces
json.dump(out, open('/home/claude/mapa/decoracion_funeraria.json', 'w'), indent=1, ensure_ascii=False)
print('techo', len(techo), 'piezas')

# =====================================================================================
# ESCALERAS: peldaños <= 21 cm (stepOffset 0.3), arranque al ras del piso y llegada exacta al descanso/losa
# =====================================================================================
escaleras = [
    {'nombre': 'Stairs (5)', 'eje': 'x', 'desde': 4.98, 'hasta': 10.55, 'a0': -10.83, 'a1': -6.62, 'y0': -25.25, 'y1': -21.0, 'peldanos': 21},
    {'nombre': 'Stairs (4)', 'eje': 'z', 'desde': -6.55, 'hasta': -0.72, 'a0': 10.85, 'a1': 16.28, 'y0': -21.0, 'y1': -16.75, 'peldanos': 21},
    {'nombre': 'Stairs (3)', 'eje': 'x', 'desde': 5.06, 'hasta': 10.13, 'a0': -11.06, 'a1': -6.44, 'y0': -16.75, 'y1': -12.99, 'peldanos': 19},
    {'nombre': 'Stairs (2)', 'eje': 'z', 'desde': -6.94, 'hasta': 0.26, 'a0': 10.58, 'a1': 16.01, 'y0': -13.0, 'y1': -8.75, 'peldanos': 21},
    {'nombre': 'Stairs (1)', 'eje': 'x', 'desde': 4.89, 'hasta': 10.23, 'a0': -10.85, 'a1': -6.0, 'y0': -8.75, 'y1': -3.99, 'peldanos': 23},
    {'nombre': 'Stairs', 'eje': 'z', 'desde': -6.1, 'hasta': 0.0, 'a0': 10.68, 'a1': 16.11, 'y0': -3.99, 'y1': 0.25, 'peldanos': 21},
]
for e in escaleras:
    L = e['hasta'] - e['desde']; H = e['y1'] - e['y0']
    e['_r'] = round(H / e['peldanos'], 3); e['_t'] = round(L / e['peldanos'], 3); e['_grados'] = round(math.degrees(math.atan2(H, L)), 1)
    print('escalera', e['nombre'], 'contrahuella', e['_r'], 'huella', e['_t'], 'pendiente', e['_grados'])
out['escaleras'] = [{k: v for k, v in e.items() if not k.startswith('_')} for e in escaleras]
json.dump(out, open('/home/claude/mapa/decoracion_funeraria.json', 'w'), indent=1, ensure_ascii=False)
