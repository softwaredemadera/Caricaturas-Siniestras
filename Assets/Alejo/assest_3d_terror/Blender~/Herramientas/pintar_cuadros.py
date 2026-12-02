# -*- coding: utf-8 -*-
"""Cuadros del gato reportero (estilo rubber-hose años 30, paleta sepia). 600x800 -> PNG."""
import os, math, random, subprocess
import numpy as np
from PIL import Image, ImageFilter

OUT = "/home/claude/cuadros/out"; os.makedirs(OUT, exist_ok=True)
W, H = 600, 800
HUESO, CREMA, OCRE, OCRE_OSC, MAD, MARRON, NEGRO = "#F0C48A", "#F6DFB8", "#BE9A70", "#9A7650", "#4E3D31", "#372920", "#13100D"
GLOW = "#FFE7B0"

# ------------------------------------------------------------------ el gato
def ojo(x, y, dx=0, dy=0, rx=9, ry=15, susto=False):
    s = f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="#FFF6E6" stroke="{NEGRO}" stroke-width="2.5"/>'
    pr, pry = (rx * 0.62, ry * 0.62) if not susto else (rx * 0.35, ry * 0.35)
    px, py = x + dx, y + dy + ry * 0.15
    s += f'<ellipse cx="{px}" cy="{py}" rx="{pr}" ry="{pry}" fill="{NEGRO}"/>'
    if not susto:  # corte de pastel
        s += f'<path d="M{px},{py} L{px + pr * 0.9},{py - pry * 0.55} L{px + pr * 0.2},{py - pry * 0.95} Z" fill="#FFF6E6"/>'
    else:
        s += f'<circle cx="{px - pr * 0.3}" cy="{py - pry * 0.3}" r="{pr * 0.3}" fill="#FFF6E6"/>'
    return s

def cabeza(expr="sonrisa", mira=(0, 0), gorra=True, fantasma=False):
    body = CREMA if fantasma else NEGRO
    st = f' stroke="{NEGRO}" stroke-width="3"' if fantasma else ''
    s = ''
    # orejas
    s += f'<path d="M-40,-176 L-50,-224 Q-32,-208 -14,-192 Z" fill="{body}"{st}/>'
    s += f'<path d="M40,-176 L50,-224 Q32,-208 14,-192 Z" fill="{body}"{st}/>'
    s += f'<path d="M-40,-184 L-45,-212 Q-34,-202 -24,-192 Z" fill="{OCRE_OSC}"/>' if not fantasma else ''
    s += f'<path d="M40,-184 L45,-212 Q34,-202 24,-192 Z" fill="{OCRE_OSC}"/>' if not fantasma else ''
    s += f'<ellipse cx="0" cy="-160" rx="46" ry="40" fill="{body}"{st}/>'
    # máscara de la cara
    s += (f'<path d="M-38,-158 Q-38,-124 0,-118 Q38,-124 38,-158 Q32,-174 19,-168 Q7,-178 0,-166 '
          f'Q-7,-178 -19,-168 Q-32,-174 -38,-158 Z" fill="{CREMA if not fantasma else "#FFF2DA"}" stroke="{NEGRO}" stroke-width="2"/>')
    susto = expr in ("susto", "terror")
    s += ojo(-13, -170, mira[0], mira[1], susto=susto) + ojo(13, -170, mira[0], mira[1], susto=susto)
    s += f'<ellipse cx="0" cy="-150" rx="6" ry="4.5" fill="{NEGRO}"/>'
    if expr == "sonrisa":
        s += f'<path d="M-24,-146 Q0,-124 24,-146" fill="none" stroke="{NEGRO}" stroke-width="3.5" stroke-linecap="round"/>'
        s += f'<path d="M-26,-149 Q-24,-145 -21,-143 M26,-149 Q24,-145 21,-143" stroke="{NEGRO}" stroke-width="3" fill="none" stroke-linecap="round"/>'
    elif expr == "nervioso":
        s += f'<path d="M-18,-138 Q-9,-144 0,-138 Q9,-132 18,-138" fill="none" stroke="{NEGRO}" stroke-width="3.5" stroke-linecap="round"/>'
        s += f'<path d="M44,-186 Q50,-176 46,-170 Q40,-176 44,-186 Z" fill="#DDEBF0" stroke="{NEGRO}" stroke-width="1.5"/>'   # gota de sudor
    elif expr in ("susto", "terror"):
        s += f'<ellipse cx="0" cy="-136" rx="10" ry="12" fill="{NEGRO}"/><ellipse cx="0" cy="-131" rx="6" ry="5" fill="#B25A44" opacity="0.7"/>'
        s += f'<path d="M44,-190 Q51,-178 46,-171 Q39,-178 44,-190 Z" fill="#DDEBF0" stroke="{NEGRO}" stroke-width="1.5"/>'
        s += f'<path d="M-46,-196 Q-51,-184 -47,-177 Q-41,-184 -46,-196 Z" fill="#DDEBF0" stroke="{NEGRO}" stroke-width="1.5"/>'
    elif expr == "espeluznante":
        s += f'<path d="M-26,-148 Q0,-118 26,-148 Q0,-134 -26,-148 Z" fill="{NEGRO}"/>'
        for i in range(-2, 3):
            s += f'<path d="M{i * 9 - 3},-142 L{i * 9},-136 L{i * 9 + 3},-142 Z" fill="#FFF6E6"/>'
    if gorra:
        s += (f'<path d="M-46,-178 Q-44,-216 0,-218 Q44,-216 48,-180 Q0,-194 -46,-178 Z" fill="{OCRE}" stroke="{NEGRO}" stroke-width="3"/>'
              f'<path d="M-30,-205 Q0,-212 32,-204 M-38,-192 Q0,-202 40,-192" stroke="{OCRE_OSC}" stroke-width="2.5" fill="none"/>'
              f'<path d="M10,-186 Q52,-194 66,-182 Q44,-174 10,-180 Z" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="3"/>'
              f'<circle cx="0" cy="-217" r="5" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="2"/>')
    return s

def guante(x, y, r=11, abierto=False):
    s = f'<circle cx="{x}" cy="{y}" r="{r}" fill="#FFF6E6" stroke="{NEGRO}" stroke-width="2.5"/>'
    s += f'<path d="M{x - r * 0.4},{y - r * 0.2} Q{x},{y - r * 0.5} {x + r * 0.4},{y - r * 0.2}" stroke="{NEGRO}" stroke-width="1.5" fill="none"/>'
    if abierto:
        for a in (-50, -15, 20):
            ax, ay = x + math.cos(math.radians(a - 90)) * r * 1.2, y + math.sin(math.radians(a - 90)) * r * 1.2
            s += f'<ellipse cx="{ax}" cy="{ay}" rx="4" ry="6" fill="#FFF6E6" stroke="{NEGRO}" stroke-width="2" transform="rotate({a} {ax} {ay})"/>'
    return s

def manguera(p0, c, p1, w=10, col=NEGRO):
    return f'<path d="M{p0[0]},{p0[1]} Q{c[0]},{c[1]} {p1[0]},{p1[1]}" stroke="{col}" stroke-width="{w}" fill="none" stroke-linecap="round"/>'

def camara(x, y, s=1.0, rot=0):
    g = (f'<g transform="translate({x},{y}) rotate({rot}) scale({s})">'
         f'<rect x="-24" y="-16" width="48" height="32" rx="4" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/>'
         f'<circle cx="-12" cy="-30" r="13" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="3"/><circle cx="-12" cy="-30" r="4" fill="{NEGRO}"/>'
         f'<circle cx="14" cy="-30" r="13" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="3"/><circle cx="14" cy="-30" r="4" fill="{NEGRO}"/>'
         f'<rect x="24" y="-9" width="22" height="18" fill="{MARRON}" stroke="{NEGRO}" stroke-width="3"/>'
         f'<circle cx="48" cy="0" r="9" fill="{NEGRO}"/><circle cx="48" cy="0" r="4" fill="#8B9AA0"/>'
         f'<rect x="-16" y="-8" width="20" height="6" fill="{OCRE}"/></g>')
    return g

def linterna(x, y, s=1.0):
    return (f'<g transform="translate({x},{y}) scale({s})">'
            f'<circle cx="0" cy="18" r="70" fill="{GLOW}" opacity="0.25"/><circle cx="0" cy="18" r="40" fill="{GLOW}" opacity="0.35"/>'
            f'<path d="M-6,-10 Q0,-26 6,-10" stroke="{NEGRO}" stroke-width="3" fill="none"/>'
            f'<rect x="-14" y="-8" width="28" height="6" fill="{MARRON}" stroke="{NEGRO}" stroke-width="2"/>'
            f'<rect x="-11" y="-2" width="22" height="34" fill="{GLOW}" stroke="{NEGRO}" stroke-width="3"/>'
            f'<path d="M0,26 Q-7,16 0,4 Q7,16 0,26 Z" fill="#F5A040"/>'
            f'<rect x="-15" y="32" width="30" height="7" fill="{MARRON}" stroke="{NEGRO}" stroke-width="2"/></g>')

def gato(x, y, s=1.0, flip=False, expr="sonrisa", mira=(0, 0), brazos="camara", piernas="parado", fantasma=False, cola=True):
    """Dibujo del gato reportero; (x,y) = punto entre los pies."""
    fx = -1 if flip else 1
    g = f'<g transform="translate({x},{y}) scale({s * fx},{s})">'
    body = CREMA if fantasma else NEGRO
    if cola and not fantasma:
        g += manguera((18, -66), (78, -60), (70, -118), 8)
        g += f'<circle cx="70" cy="-122" r="5" fill="{NEGRO}"/>'
    # piernas
    if fantasma:
        g += (f'<path d="M-26,-60 Q-30,-20 -14,10 Q-6,-6 2,14 Q10,-4 20,12 Q34,-20 26,-60 Z" fill="{CREMA}" stroke="{NEGRO}" stroke-width="3" opacity="0.9"/>')
    elif piernas == "parado":
        g += manguera((-10, -62), (-14, -36), (-16, -8), 13) + manguera((10, -62), (14, -36), (16, -8), 13)
        g += f'<ellipse cx="-24" cy="-4" rx="19" ry="10" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/><ellipse cx="24" cy="-4" rx="19" ry="10" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/>'
        g += f'<ellipse cx="-28" cy="-8" rx="7" ry="3" fill="{OCRE_OSC}"/><ellipse cx="20" cy="-8" rx="7" ry="3" fill="{OCRE_OSC}"/>'
    elif piernas == "puntillas":
        g += manguera((-10, -62), (-30, -40), (-26, -16), 13) + manguera((10, -62), (30, -30), (34, -10), 13)
        g += f'<ellipse cx="-34" cy="-12" rx="18" ry="9" fill="{MAD}" stroke="{NEGRO}" stroke-width="3" transform="rotate(-20 -34 -12)"/>'
        g += f'<ellipse cx="42" cy="-6" rx="18" ry="9" fill="{MAD}" stroke="{NEGRO}" stroke-width="3" transform="rotate(15 42 -6)"/>'
    # torso + chaleco
    g += f'<ellipse cx="0" cy="-90" rx="27" ry="35" fill="{body}"' + (f' stroke="{NEGRO}" stroke-width="3"' if fantasma else '') + '/>'
    if not fantasma:
        g += (f'<path d="M-22,-118 Q-30,-90 -25,-62 L25,-62 Q30,-90 22,-118 L6,-112 L0,-84 L-6,-112 Z" fill="{OCRE}" stroke="{NEGRO}" stroke-width="2.5"/>'
              f'<circle cx="-9" cy="-88" r="2.6" fill="{MARRON}"/><circle cx="-10" cy="-76" r="2.6" fill="{MARRON}"/>'
              f'<path d="M-25,-64 L25,-64" stroke="{MARRON}" stroke-width="3"/>')
    # brazos
    frente = ''
    if brazos == "camara":
        g += manguera((-20, -106), (-46, -84), (-14, -78), 10, body) + manguera((20, -106), (44, -92), (24, -84), 10, body)
        g += camara(6, -86, 0.8)
        g += guante(-14, -80, 10) + guante(26, -84, 10)
    elif brazos == "linterna":
        g += manguera((20, -106), (52, -120), (54, -150), 10, body) + manguera((-20, -106), (-40, -80), (-30, -62), 10, body)
        g += linterna(54, -146, 0.9) + guante(54, -154, 10) + guante(-30, -62, 10)
    elif brazos == "manos_arriba":
        g += manguera((-20, -106), (-56, -120), (-56, -168), 10, body) + manguera((20, -106), (56, -120), (56, -168), 10, body)
        frente = guante(-56, -172, 11, True) + guante(56, -172, 11, True)
    elif brazos == "camara_arriba":
        g += manguera((-20, -106), (-48, -126), (-30, -136), 10, body) + manguera((20, -106), (52, -124), (44, -138), 10, body)
        frente = camara(14, -132, 0.85, -6) + guante(-30, -132, 10) + guante(46, -136, 10)
    elif brazos == "busto":
        pass
    # moño
    g += (f'<path d="M0,-118 L-22,-130 L-22,-106 Z" fill="{OCRE}" stroke="{NEGRO}" stroke-width="2.5"/>'
          f'<path d="M0,-118 L22,-130 L22,-106 Z" fill="{OCRE}" stroke="{NEGRO}" stroke-width="2.5"/>'
          f'<path d="M-17,-126 L-17,-110 M-11,-123 L-11,-113 M17,-126 L17,-110 M11,-123 L11,-113" stroke="{OCRE_OSC}" stroke-width="2.5"/>'
          f'<circle cx="0" cy="-118" r="6" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="2"/>')
    g += cabeza(expr, mira, gorra=True, fantasma=fantasma)
    return g + frente + '</g>'

# ------------------------------------------------------------------ escenografía
def lapida(x, y, w=70, h=90, txt="R.I.P.", rot=0):
    return (f'<g transform="translate({x},{y}) rotate({rot})">'
            f'<path d="M{-w / 2},0 L{-w / 2},{-h + w / 2} A{w / 2},{w / 2} 0 0 1 {w / 2},{-h + w / 2} L{w / 2},0 Z" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="3"/>'
            f'<path d="M{-w / 2 + 6},-6 L{-w / 2 + 6},{-h + w / 2 + 4}" stroke="{OCRE}" stroke-width="3"/>'
            f'<text x="0" y="{-h * 0.42}" font-family="DejaVu Serif" font-weight="bold" font-size="{w * 0.22}" text-anchor="middle" fill="{MARRON}">{txt}</text>'
            f'<path d="M{-w * 0.15},{-h * 0.3} L{-w * 0.05},{-h * 0.18} L{-w * 0.2},{-h * 0.08}" stroke="{MARRON}" stroke-width="2" fill="none"/></g>')

def cruz(x, y, h=80):
    return (f'<g transform="translate({x},{y})"><rect x="-6" y="{-h}" width="12" height="{h}" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/>'
            f'<rect x="-22" y="{-h * 0.78}" width="44" height="11" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/></g>')

def arbol(x, y, s=1.0):
    return (f'<g transform="translate({x},{y}) scale({s})" fill="none" stroke="{NEGRO}" stroke-linecap="round">'
            f'<path d="M0,0 Q-6,-80 4,-160 Q8,-200 -10,-240" stroke-width="22"/>'
            f'<path d="M2,-120 Q40,-150 70,-150 Q90,-160 96,-190" stroke-width="10"/>'
            f'<path d="M-2,-170 Q-50,-190 -80,-230 M-60,-205 Q-90,-200 -110,-215" stroke-width="8"/>'
            f'<path d="M-8,-230 Q10,-270 40,-280 M60,-150 Q80,-130 104,-134" stroke-width="6"/></g>')

def murcielago(x, y, s=1.0):
    return (f'<path transform="translate({x},{y}) scale({s})" d="M0,0 Q-10,-12 -26,-10 Q-20,-4 -24,4 Q-14,0 -10,8 Q-4,2 0,6 Q4,2 10,8 Q14,0 24,4 Q20,-4 26,-10 Q10,-12 0,0 Z" fill="{NEGRO}"/>'
            f'<circle cx="{x - 3 * s}" cy="{y - 1 * s}" r="{1.3 * s}" fill="{GLOW}"/><circle cx="{x + 3 * s}" cy="{y - 1 * s}" r="{1.3 * s}" fill="{GLOW}"/>')

def luna(x, y, r=70):
    return (f'<circle cx="{x}" cy="{y}" r="{r * 1.6}" fill="{GLOW}" opacity="0.12"/>'
            f'<circle cx="{x}" cy="{y}" r="{r}" fill="{HUESO}"/><circle cx="{x + r * 0.45}" cy="{y - r * 0.2}" r="{r * 0.9}" fill="#2a2019"/>')

def ataud_parado(x, y, s=1.0, abierto=True):
    p = "M0,-300 L50,-300 L80,-210 L55,0 L-55,0 L-80,-210 L-50,-300 Z"
    g = f'<g transform="translate({x},{y}) scale({s})"><path d="{p}" fill="{MAD}" stroke="{NEGRO}" stroke-width="5"/>'
    g += f'<path d="M0,-290 L44,-290 L70,-210 L48,-10 L-48,-10 L-70,-210 L-44,-290 Z" fill="{NEGRO}"/>'
    g += '<ellipse cx="-14" cy="-220" rx="9" ry="12" fill="#FFE7B0"/><ellipse cx="14" cy="-220" rx="9" ry="12" fill="#FFE7B0"/>'
    g += '<ellipse cx="-12" cy="-217" rx="3.5" ry="5" fill="#13100D"/><ellipse cx="16" cy="-217" rx="3.5" ry="5" fill="#13100D"/>'
    if abierto:  # tapa abierta hacia un lado
        g += f'<g transform="rotate(-14 -80 -150)"><path d="{p}" transform="translate(-120,0)" fill="{OCRE_OSC}" stroke="{NEGRO}" stroke-width="5"/>'
        g += f'<rect x="-128" y="-220" width="16" height="90" fill="{OCRE}" stroke="{NEGRO}" stroke-width="3"/><rect x="-155" y="-192" width="70" height="16" fill="{OCRE}" stroke="{NEGRO}" stroke-width="3"/></g>'
    return g + '</g>'

def horno_cara(x, y, s=1.0):
    g = f'<g transform="translate({x},{y}) scale({s})">'
    g += f'<rect x="-120" y="-260" width="240" height="260" rx="22" fill="{MARRON}" stroke="{NEGRO}" stroke-width="6"/>'
    g += f'<rect x="40" y="-380" width="40" height="130" fill="{NEGRO}" transform="rotate(8 60 -250)"/>'
    g += f'<path d="M-70,-20 L-70,-130 A70,70 0 0 1 70,-130 L70,-20 Z" fill="{NEGRO}"/>'
    g += f'<circle cx="0" cy="-90" r="110" fill="#F5A040" opacity="0.18"/>'
    for i, yy in enumerate((-70, -52, -34)):
        g += f'<rect x="{-50 + i * 4}" y="{yy}" width="{100 - i * 8}" height="9" rx="4" fill="#FFC060"/>'
    g += f'<path d="M-30,-40 Q-20,-80 -6,-50 Q4,-95 18,-48 Q30,-75 36,-40 Z" fill="#F5A040" opacity="0.8"/>'
    for sx in (-1, 1):
        g += f'<circle cx="{sx * 38}" cy="-160" r="22" fill="{OCRE}" stroke="{NEGRO}" stroke-width="4"/><circle cx="{sx * 38}" cy="-158" r="14" fill="#FFC060"/>'
        g += f'<rect x="{sx * 38 - 30}" y="-198" width="60" height="10" fill="{NEGRO}" transform="rotate({sx * 14} {sx * 38} -193)"/>'
    return g + '</g>'

def guadana_sombra(x, y, s=1.0):
    return (f'<g transform="translate({x},{y}) scale({s})" fill="{NEGRO}" opacity="0.93">'
            f'<path d="M120,60 L150,-430" stroke="{NEGRO}" stroke-width="12"/>'
            f'<path d="M150,-430 Q60,-490 -50,-420 Q50,-445 144,-402 Z"/>'
            # túnica con capucha puntiaguda y borde raído
            f'<path d="M-6,-300 Q-40,-370 -10,-412 Q30,-452 78,-418 Q104,-392 96,-340 Q130,-200 112,20 L92,0 L76,26 L58,0 L40,28 L22,0 L4,26 L-14,0 L-36,24 Q-56,-150 -6,-300 Z"/>'
            f'<path d="M-14,-330 Q-30,-380 4,-404 Q-6,-370 6,-330 Z" fill="#2a2019"/>'
            # brazo huesudo sosteniendo la guadaña
            f'<path d="M70,-250 Q110,-250 136,-286" stroke="{NEGRO}" stroke-width="22" fill="none" stroke-linecap="round"/>'
            f'<circle cx="138" cy="-288" r="16"/></g>'
            f'<ellipse cx="{x + 8 * s}" cy="{y - 362 * s}" rx="{6 * s}" ry="{4 * s}" fill="{GLOW}"/><ellipse cx="{x + 32 * s}" cy="{y - 362 * s}" rx="{6 * s}" ry="{4 * s}" fill="{GLOW}"/>')

def fondo_pared(c1=MARRON, c2="#2a2019", rayas=True):
    s = f'<rect width="{W}" height="{H}" fill="{c2}"/>'
    if rayas:
        for i in range(0, W, 40):
            s += f'<rect x="{i}" y="0" width="20" height="{H}" fill="{c1}" opacity="0.6"/>'
    return s

def piso(y, col=MAD):
    return f'<rect x="0" y="{y}" width="{W}" height="{H - y}" fill="{col}"/><path d="M0,{y} L{W},{y}" stroke="{NEGRO}" stroke-width="5"/>'

def titulo(txt, y=760):
    return (f'<rect x="90" y="{y - 32}" width="420" height="46" rx="6" fill="{MARRON}" stroke="{OCRE}" stroke-width="3"/>'
            f'<text x="300" y="{y}" font-family="DejaVu Serif" font-weight="bold" font-size="23" text-anchor="middle" fill="{HUESO}">{txt}</text>')

def svg(body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">{body}</svg>'

# ------------------------------------------------------------------ escenas
def c1():
    b = fondo_pared() + piso(600)
    b += f'<ellipse cx="400" cy="610" rx="120" ry="18" fill="{NEGRO}" opacity="0.4"/>'
    b += ataud_parado(455, 610, 1.15)
    b += gato(150, 650, 1.6, False, "nervioso", (5, 0), "camara_arriba")
    b += f'<g transform="translate(278,432)"><path d="M0,-40 L10,-12 L40,-16 L16,4 L30,32 L2,16 L-18,40 L-12,10 L-40,2 L-12,-8 Z" fill="{GLOW}" stroke="{OCRE}" stroke-width="3"/></g>'
    return b + titulo("EL ÚLTIMO REPORTAJE")

def c2():
    b = f'<rect width="{W}" height="{H}" fill="#2a2019"/>' + luna(440, 150, 70)
    for x, y, s in ((120, 120, 1.2), (200, 90, 0.8), (520, 300, 1.0)): b += murcielago(x, y, s)
    b += arbol(90, 620, 1.3)
    b += f'<path d="M0,600 Q150,560 300,590 Q450,620 600,580 L600,800 L0,800 Z" fill="{MARRON}"/>'
    b += lapida(470, 610, 80, 110, "R.I.P.", 6) + cruz(560, 600, 90) + lapida(60, 640, 60, 80, "", -8)
    b += gato(300, 690, 1.45, True, "susto", (-3, 2), "linterna")
    b += f'<path d="M0,700 Q120,680 240,705 Q360,730 600,690 L600,730 Q360,760 0,735 Z" fill="{HUESO}" opacity="0.18"/>'
    return b + titulo("RONDA DE MEDIANOCHE")

def c3():
    b = fondo_pared(MAD, MARRON, False)
    b += f'<ellipse cx="330" cy="330" rx="260" ry="300" fill="{GLOW}" opacity="0.28"/>'
    b += guadana_sombra(360, 610, 1.15)
    b += piso(610, MARRON)
    b += gato(160, 700, 1.5, False, "susto", (6, -2), "manos_arriba", "puntillas")
    return b + titulo("¿QUIÉN ANDA AHÍ?")

def c4():
    b = fondo_pared(MARRON, "#2a2019")
    b += f'<ellipse cx="300" cy="330" rx="200" ry="250" fill="{OCRE_OSC}" stroke="{OCRE}" stroke-width="14"/>'
    b += f'<ellipse cx="300" cy="330" rx="180" ry="230" fill="{HUESO}"/>'
    b += f'<clipPath id="ov"><ellipse cx="300" cy="330" rx="180" ry="230"/></clipPath>'
    b += f'<g clip-path="url(#ov)">' + gato(300, 690, 2.2, False, "sonrisa", (0, 0), "busto", cola=False) + '</g>'
    b += f'<path d="M420,80 L520,80 L520,180 Z" fill="{NEGRO}"/><path d="M455,80 L520,145" stroke="{OCRE}" stroke-width="10"/>'
    for x in (90, 510):  # velas
        b += f'<rect x="{x - 14}" y="520" width="28" height="110" fill="{CREMA}" stroke="{NEGRO}" stroke-width="3"/>'
        b += f'<circle cx="{x}" cy="505" r="30" fill="{GLOW}" opacity="0.35"/><path d="M{x},486 Q{x - 10},508 {x},520 Q{x + 10},508 {x},486 Z" fill="#F5A040"/>'
        b += f'<rect x="{x - 26}" y="625" width="52" height="14" fill="{MAD}" stroke="{NEGRO}" stroke-width="3"/>'
    for x in (220, 300, 380):  # lirios
        b += f'<path d="M{x},700 L{x},620" stroke="{MAD}" stroke-width="5"/><path d="M{x},620 Q{x - 22},600 {x - 14},585 Q{x},600 {x},620 Q{x},595 {x + 14},585 Q{x + 22},600 {x},620 Z" fill="{CREMA}" stroke="{NEGRO}" stroke-width="2"/>'
    return b + titulo("IN MEMORIAM")

def c5():
    b = f'<rect width="{W}" height="{H}" fill="#2a2019"/>' + luna(120, 130, 55)
    b += f'<path d="M0,640 Q300,560 600,640 L600,800 L0,800 Z" fill="{MARRON}"/>'
    b += f'<path d="M200,640 Q300,600 400,640 Z" fill="{MAD}"/>'
    b += lapida(300, 620, 120, 170, "R.I.P.")
    b += f'<ellipse cx="300" cy="300" rx="150" ry="190" fill="{GLOW}" opacity="0.10"/>'
    b += f'<g opacity="0.78">' + gato(300, 400, 1.35, False, "espeluznante", (0, 3), "camara", fantasma=True) + '</g>'
    for x, y in ((180, 380), (430, 330), (470, 450)):
        b += f'<path d="M{x},{y} q10,-14 20,0 q10,-14 20,0" stroke="{CREMA}" stroke-width="3" fill="none" opacity="0.5"/>'
    return b + titulo("EL REPORTERO ETERNO")

def c6():
    b = fondo_pared("#3a2a20", "#22180f", False)
    for i in range(0, W, 60):
        for j in range(0, 600, 30):
            b += f'<rect x="{i + (30 if (j // 30) % 2 else 0)}" y="{j}" width="56" height="26" fill="{MARRON}" stroke="#1d140d" stroke-width="2"/>'
    b += piso(600, "#2a1f17")
    b += horno_cara(360, 600, 1.0)
    b += gato(125, 700, 1.5, False, "susto", (5, 0), "camara")
    return b + titulo("EL HORNO SONRÍE")

# ------------------------------------------------------------------ render + envejecido
rng = np.random.default_rng(3)
def envejecer(png):
    im = np.asarray(Image.open(png).convert('RGB')).astype(float)
    g = im.mean(axis=2, keepdims=True)
    sep = np.concatenate([g * 1.07 + 8, g * 0.9 + 4, g * 0.68], axis=2)          # virar a sepia
    im = im * 0.45 + sep * 0.55
    ys, xs = np.mgrid[0:H, 0:W]
    d = np.sqrt(((xs - W / 2) / (W / 2)) ** 2 + ((ys - H / 2) / (H / 2)) ** 2)
    im *= (1 - np.clip(d - 0.55, 0, 1) * 0.55)[..., None]                       # viñeta
    noise = rng.normal(0, 7, (H, W, 1)); im += noise                           # grano
    for _ in range(14):                                                         # rayones
        x = rng.integers(0, W); im[:, x:x + 1] *= rng.uniform(0.85, 1.12)
    spots = np.zeros((H, W));
    for _ in range(25):
        cx, cy, r = rng.integers(0, W), rng.integers(0, H), rng.integers(3, 14)
        spots[max(0, cy - r):cy + r, max(0, cx - r):cx + r] += rng.uniform(.1, .3)
    spots = np.asarray(Image.fromarray((np.clip(spots, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4))) / 255.
    im *= (1 - spots[..., None] * 0.5)
    Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).save(png, optimize=True)

for i, fn in enumerate((c1, c2, c3, c4, c5, c6), 1):
    sv = os.path.join(OUT, f"Cuadro_{i:02d}.svg"); png = os.path.join(OUT, f"T_Cuadro_{i:02d}.png")
    open(sv, 'w').write(svg(fn()))
    subprocess.run(["rsvg-convert", "-w", str(W), "-h", str(H), sv, "-o", png], check=True)
    envejecer(png)
    print("ok", png)
