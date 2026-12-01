# -*- coding: utf-8 -*-
"""Texturas cartoon-terror tileables para el escenario (paleta Sephia).
Escala: 256 px = 1 m.  Pisos 512x512 (2x2 m).  Muros 512x1024 (2 m ancho x 4 m alto, friso abajo).
Genera albedo (_A) y normal (_N) a partir de una máscara de altura."""
import numpy as np, os, sys, math
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else "out"
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(13)

def hx(h): return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], float)
HUESO, MCLARA, MOSC, NEGRO, MARRON = hx("F0C48A"), hx("BE9A70"), hx("4E3D31"), hx("13100D"), hx("372920")
MEDIO = (MCLARA + MOSC) / 2
def mix(a, b, t): return a * (1 - t) + b * t
def jit(c, amt=10): return np.clip(c * (1 + R.uniform(-amt, amt) / 100.0), 0, 255)   # solo brillo: no sale de la paleta

# ---------------------------------------------------------------- utilidades tileables
def pnoise(w, h, freqs=(2, 4, 8, 16), amp=0.5):
    """ruido periódico (suma de senos con frecuencias enteras) -> tilea perfecto"""
    y, x = np.mgrid[0:h, 0:w]
    n = np.zeros((h, w)); a = 1.0; tot = 0
    for f in freqs:
        for _ in range(3):
            fx, fy = R.integers(-f, f + 1), R.integers(-f, f + 1)
            if fx == 0 and fy == 0: fx = f
            ph = R.uniform(0, math.tau)
            n += a * np.sin(math.tau * (fx * x / w + fy * y / h) + ph); tot += a
        a *= amp
    n /= tot
    return (n - n.min()) / (n.max() - n.min())

class Lienzo:
    """Dibuja con envoltura: lo que sale por un borde entra por el opuesto."""
    def __init__(self, w, h, base):
        self.w, self.h = w, h
        self.img = Image.new("RGB", (3 * w, 3 * h), tuple(int(v) for v in base))
        self.alt = Image.new("L", (3 * w, 3 * h), 128)     # altura (128 = superficie)
        self.d = ImageDraw.Draw(self.img); self.da = ImageDraw.Draw(self.alt)
    def _each(self, fn):
        for ox in (0, self.w, 2 * self.w):
            for oy in (0, self.h, 2 * self.h):
                fn(ox, oy)
    def rect(self, x0, y0, x1, y1, col, alt=None, outline=None, ow=0):
        def f(ox, oy):
            self.d.rectangle([x0 + ox, y0 + oy, x1 + ox, y1 + oy], fill=tuple(int(v) for v in col),
                             outline=None if outline is None else tuple(int(v) for v in outline), width=ow)
            if alt is not None: self.da.rectangle([x0 + ox, y0 + oy, x1 + ox, y1 + oy], fill=alt)
        self._each(f)
    def line(self, pts, col, w, alt=None):
        def f(ox, oy):
            p = [(x + ox, y + oy) for x, y in pts]
            self.d.line(p, fill=tuple(int(v) for v in col), width=w, joint="curve")
            if alt is not None: self.da.line(p, fill=alt, width=w)
        self._each(f)
    def ellipse(self, x0, y0, x1, y1, col, alt=None):
        def f(ox, oy):
            self.d.ellipse([x0 + ox, y0 + oy, x1 + ox, y1 + oy], fill=tuple(int(v) for v in col))
            if alt is not None: self.da.ellipse([x0 + ox, y0 + oy, x1 + ox, y1 + oy], fill=alt)
        self._each(f)
    def poly(self, pts, col, alt=None):
        def f(ox, oy):
            p = [(x + ox, y + oy) for x, y in pts]
            self.d.polygon(p, fill=tuple(int(v) for v in col))
            if alt is not None: self.da.polygon(p, fill=alt)
        self._each(f)
    def result(self):
        c = (self.w, self.h, 2 * self.w, 2 * self.h)
        return np.asarray(self.img.crop(c)).astype(float), np.asarray(self.alt.crop(c)).astype(float)

def grime(rgb, strength=0.3, dark=NEGRO, freqs=(2, 4, 8), mask_bias=0.55):
    n = pnoise(rgb.shape[1], rgb.shape[0], freqs)
    m = np.clip((n - mask_bias) / (1 - mask_bias), 0, 1)[..., None] * strength
    return rgb * (1 - m) + dark * m

def speckle(rgb, alt, count, col, rmin=1, rmax=3, dalt=-6):
    h, w = rgb.shape[:2]
    for _ in range(count):
        x, y, r = R.integers(0, w), R.integers(0, h), R.integers(rmin, rmax + 1)
        yy, xx = np.ogrid[-r:r + 1, -r:r + 1]; m = xx * xx + yy * yy <= r * r
        ys, xs = (np.arange(y - r, y + r + 1) % h), (np.arange(x - r, x + r + 1) % w)
        sub = rgb[np.ix_(ys, xs)]; sub[m] = col; rgb[np.ix_(ys, xs)] = sub
        if alt is not None:
            sa = alt[np.ix_(ys, xs)]; sa[m] += dalt; alt[np.ix_(ys, xs)] = sa
    return rgb

def crack(L, x, y, length, col=NEGRO, w=2, step=10):
    pts = [(x, y)]; ang = R.uniform(0, math.tau)
    for _ in range(int(length / step)):
        ang += R.uniform(-0.8, 0.8)
        x += math.cos(ang) * step; y += math.sin(ang) * step; pts.append((x, y))
        if R.random() < 0.25:   # rama
            a2 = ang + R.choice([-1, 1]) * R.uniform(0.6, 1.2)
            L.line([(x, y), (x + math.cos(a2) * step * 1.5, y + math.sin(a2) * step * 1.5)], col, max(1, w - 1), alt=90)
    L.line(pts, col, w, alt=80)

def wood_grain(rgb, x0, y0, x1, y1, base, vertical=False, lines=6):
    """vetas cartoon dentro de un rectángulo (sin envoltura; el rect debe estar dentro)"""
    img = Image.fromarray(rgb.astype(np.uint8)); d = ImageDraw.Draw(img)
    dark = tuple(int(v) for v in mix(base, NEGRO, 0.35))
    for _ in range(lines):
        if vertical:
            x = R.uniform(x0 + 4, x1 - 4); pts = []
            for yy in np.linspace(y0, y1, 8):
                x += R.uniform(-2.5, 2.5); pts.append((x, yy))
        else:
            y = R.uniform(y0 + 4, y1 - 4); pts = []
            for xx in np.linspace(x0, x1, 8):
                y += R.uniform(-2.5, 2.5); pts.append((xx, y))
        d.line(pts, fill=dark, width=1)
    if R.random() < 0.5:   # nudo
        cx, cy = R.uniform(x0 + 10, max(x0 + 11, x1 - 10)), R.uniform(y0 + 6, max(y0 + 7, y1 - 6))
        d.ellipse([cx - 6, cy - 3, cx + 6, cy + 3], outline=dark, width=2)
    return np.asarray(img).astype(float)

def save(name, rgb, alt, strength=2.2):
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)
    Image.fromarray(rgb).save(os.path.join(OUT, name + "_A.png"), optimize=True)
    a = Image.fromarray(np.clip(alt, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    a = np.asarray(a).astype(float) / 255.0
    dx = (np.roll(a, -1, 1) - np.roll(a, 1, 1)) * strength
    dy = (np.roll(a, -1, 0) - np.roll(a, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(a)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(os.path.join(OUT, name + "_N.png"), optimize=True)
    print("ok", name, rgb.shape)

PX = 256  # px por metro

# ================================================================ PISOS 512x512 (2x2 m)
def piso_piedra():
    W = H = 512; L = Lienzo(W, H, NEGRO)
    rows = [(0, 128), (128, 256), (256, 384), (384, 512)]
    for r, (y0, y1) in enumerate(rows):
        x = R.integers(0, 64) + (64 if r % 2 else 0)
        while x < W + 64:
            wdt = R.choice([128, 192, 256])
            c = jit(mix(MOSC, MARRON, R.uniform(0, 0.8)), 8)
            L.rect(x + 4, y0 + 4, x + wdt - 4, y1 - 4, c, alt=150, outline=mix(c, NEGRO, .5), ow=3)
            L.rect(x + 8, y0 + 8, x + wdt - 10, y0 + 12, mix(c, MCLARA, .25), alt=165)   # brillo borde
            x += wdt
    rgb, alt = L.result()
    for _ in range(5): crack(L, R.uniform(0, W), R.uniform(0, H), R.uniform(40, 120))
    rgb, alt = L.result()
    rgb = grime(rgb, .45, NEGRO, (2, 4), .5)              # hollín
    rgb = speckle(rgb, alt, 300, mix(MOSC, NEGRO, .6), 1, 2)
    save("T_Piso_PiedraHollin", rgb, alt)

def piso_damero():
    W = H = 512; L = Lienzo(W, H, MARRON)
    s = 128
    for i in range(4):
        for j in range(4):
            c = jit(mix(HUESO, MCLARA, .35), 6) if (i + j) % 2 == 0 else jit(mix(MARRON, NEGRO, .2), 5)
            L.rect(i * s + 3, j * s + 3, i * s + s - 3, j * s + s - 3, c, alt=150, outline=mix(c, NEGRO, .45), ow=2)
            if R.random() < 0.3:  # esquina rota
                x, y = i * s + R.choice([3, s - 22]), j * s + R.choice([3, s - 22])
                L.poly([(x, y), (x + 20, y), (x, y + 18)], mix(MOSC, NEGRO, .3), alt=110)
    for _ in range(4): crack(L, R.uniform(0, W), R.uniform(0, H), R.uniform(30, 90), w=2)
    rgb, alt = L.result()
    rgb = grime(rgb, .4, MOSC, (2, 4, 8), .55)
    # manchas sospechosas
    n = pnoise(W, H, (3, 6)); m = (np.clip((n - .78) / .22, 0, 1) ** .6)[..., None] * .55
    rgb = rgb * (1 - m) + mix(MARRON, NEGRO, .3) * m
    save("T_Piso_Damero", rgb, alt)

def piso_tablones(name, colA, colB, ancho=64, claro=False, aserrin=0):
    W = H = 512; L = Lienzo(W, H, NEGRO)
    for r in range(H // ancho):
        y0 = r * ancho; x = R.integers(0, 256)
        while x < W + 256:
            ln = R.choice([192, 256, 320, 384])
            c = jit(mix(colA, colB, R.uniform(0, 1)), 7)
            L.rect(x + 2, y0 + 2, x + ln - 2, y0 + ancho - 2, c, alt=150, outline=mix(c, NEGRO, .55), ow=2)
            L.rect(x + 4, y0 + 4, x + ln - 6, y0 + 6, mix(c, HUESO, .2), alt=158)
            for px in (x + 10, x + ln - 12):   # clavos
                for py in (y0 + 14, y0 + ancho - 16):
                    L.ellipse(px - 2, py - 2, px + 2, py + 2, NEGRO, alt=120)
            x += ln
    rgb, alt = L.result()
    # vetas
    for r in range(H // ancho):
        y0 = r * ancho
        for x0 in range(0, W, 128):
            rgb = wood_grain(rgb, x0, y0 + 6, x0 + 128, y0 + ancho - 6, mix(colA, colB, .5), lines=3)
    rgb = grime(rgb, .3 if not claro else .2, NEGRO, (2, 4), .55)
    if aserrin:
        rgb = speckle(rgb, None, aserrin, mix(HUESO, MCLARA, .3), 1, 2)
        n = pnoise(W, H, (2, 3)); m = np.clip((n - .7) / .3, 0, 1)[..., None] * .45
        rgb = rgb * (1 - m) + mix(HUESO, MCLARA, .4) * m
    save(name, rgb, alt)

def piso_baldosa():
    W = H = 512; L = Lienzo(W, H, MEDIO)
    s = 85  # ~0.33 m (6 por tile)
    for i in range(6):
        for j in range(6):
            base = mix(MCLARA, HUESO, .35) if (i + j) % 2 == 0 else mix(MCLARA, MEDIO, .25)
            c = jit(base, 6)
            x0, y0 = int(i * W / 6), int(j * H / 6); x1, y1 = int((i + 1) * W / 6), int((j + 1) * H / 6)
            L.rect(x0 + 2, y0 + 2, x1 - 2, y1 - 2, c, alt=150, outline=mix(c, MOSC, .5), ow=2)
            # rombo decorativo en las esquinas
            L.poly([(x0, y0 - 7), (x0 + 7, y0), (x0, y0 + 7), (x0 - 7, y0)], MOSC, alt=140)
    for _ in range(3): crack(L, R.uniform(0, W), R.uniform(0, H), R.uniform(30, 70), col=MOSC, w=1)
    rgb, alt = L.result()
    rgb = grime(rgb, .3, MOSC, (2, 4, 8), .55)
    save("T_Piso_BaldosaBeige", rgb, alt, 1.6)

def alfombra():
    """Camino de alfombra: U se repite a lo largo; V = ancho (borde arriba y abajo)."""
    W = H = 512; L = Lienzo(W, H, MARRON)
    L.rect(0, 0, W, 40, MOSC, alt=140); L.rect(0, H - 40, W, H, MOSC, alt=140)
    L.rect(0, 40, W, 52, HUESO, alt=150); L.rect(0, H - 52, W, H - 40, HUESO, alt=150)
    L.rect(0, 64, W, 70, MCLARA, alt=145); L.rect(0, H - 70, W, H - 64, MCLARA, alt=145)
    for i in range(4):  # rombos
        cx = i * 128 + 64; cy = H // 2
        L.poly([(cx, cy - 90), (cx + 50, cy), (cx, cy + 90), (cx - 50, cy)], mix(MARRON, MOSC, .6), alt=140)
        L.poly([(cx, cy - 55), (cx + 30, cy), (cx, cy + 55), (cx - 30, cy)], mix(MCLARA, MOSC, .5), alt=145)
        L.ellipse(cx - 9, cy - 9, cx + 9, cy + 9, HUESO, alt=150)
    for x in range(0, W, 16):  # flecos de borde
        L.rect(x, 18, x + 6, 26, mix(MOSC, NEGRO, .4), alt=135); L.rect(x, H - 26, x + 6, H - 18, mix(MOSC, NEGRO, .4), alt=135)
    rgb, alt = L.result()
    rgb = grime(rgb, .3, NEGRO, (2, 4), .6)
    rgb = speckle(rgb, alt, 600, mix(MARRON, NEGRO, .3), 1, 1, -3)
    save("T_Alfombra", rgb, alt, 1.2)

def techo():
    """4x4 m en 512: vigas oscuras cada 2 m"""
    W = H = 512; L = Lienzo(W, H, mix(MARRON, MOSC, .4))
    for y in (0, 256):
        L.rect(0, y, W, y + 36, mix(MARRON, NEGRO, .45), alt=170, outline=NEGRO, ow=3)
        L.rect(0, y + 36, W, y + 44, mix(MARRON, NEGRO, .7), alt=120)
    for _ in range(4): crack(L, R.uniform(0, W), R.uniform(0, H), R.uniform(40, 120), col=mix(MARRON, NEGRO, .6))
    rgb, alt = L.result()
    rgb = grime(rgb, .45, NEGRO, (2, 4), .45)
    # telarañas en manchas claras
    rgb = speckle(rgb, None, 120, mix(MCLARA, MOSC, .4), 1, 1)
    save("T_Techo", rgb, alt, 1.5)

# ================================================================ MUROS 512x1024 (2 m x 4 m). y=0 es arriba en la imagen
def muro_friso(name, arriba_fn, friso_alto_m, friso_col, rail_col):
    W, H = 512, 1024
    L = Lienzo(W, H, MCLARA)
    arriba_fn(L, W, H - int(friso_alto_m * PX))
    fy = H - int(friso_alto_m * PX)
    # friso de madera con paneles
    L.rect(0, fy, W, H, friso_col, alt=150)
    for i in range(4):
        x0 = i * 128
        L.rect(x0 + 14, fy + 36, x0 + 114, H - 36, mix(friso_col, NEGRO, .18), alt=165, outline=mix(friso_col, NEGRO, .55), ow=3)
        L.rect(x0 + 20, fy + 42, x0 + 108, fy + 48, mix(friso_col, HUESO, .25), alt=172)
    L.rect(0, fy - 10, W, fy + 16, rail_col, alt=185, outline=NEGRO, ow=2)      # pasamanos
    L.rect(0, fy - 10, W, fy - 6, mix(rail_col, HUESO, .3), alt=190)
    L.rect(0, H - 22, W, H, mix(rail_col, NEGRO, .3), alt=160)                 # zócalo
    rgb, alt = L.result()
    for i in range(4):
        rgb = wood_grain(rgb, i * 128 + 16, fy + 50, i * 128 + 112, H - 40, friso_col, vertical=True, lines=4)
    # cornisa arriba
    rgb[:14] = mix(rail_col, NEGRO, .3); alt[:14] = 175
    return rgb, alt, fy

def tapiz(L, W, fy):
    s = 64
    for i in range(W // s):
        c = mix(MEDIO, MOSC, .25) if i % 2 == 0 else mix(MCLARA, MEDIO, .4)
        L.rect(i * s, 0, i * s + s, fy, c, alt=150)
        L.rect(i * s, 0, i * s + 3, fy, mix(c, NEGRO, .35), alt=145)
        if i % 2 == 1:   # damasco cartoon: rombos + puntos
            for y in range(40, fy - 20, 96):
                cx = i * s + s // 2
                L.poly([(cx, y - 22), (cx + 14, y), (cx, y + 22), (cx - 14, y)], mix(MCLARA, MOSC, .55), alt=152)
                L.ellipse(cx - 4, y + 40, cx + 4, y + 48, mix(MCLARA, MOSC, .5), alt=151)

def muro_tapiz():
    rgb, alt, fy = muro_friso("T_Muro_TapizFriso", tapiz, 1.1, MOSC, MARRON)
    # manchas de humedad que bajan + tapiz despegado
    n = pnoise(512, 1024, (2, 4)); m = np.clip((n - .62) / .38, 0, 1)
    m[fy - 10:] = 0
    rgb = rgb * (1 - m[..., None] * .5) + mix(MARRON, NEGRO, .2) * (m[..., None] * .5)
    img = Image.fromarray(rgb.astype(np.uint8)); d = ImageDraw.Draw(img)
    for _ in range(6):
        x = R.uniform(20, 490); y = R.uniform(30, fy - 200)
        for k in range(R.integers(1, 3)):   # chorreos que se afinan
            xx = x + R.uniform(-15, 15); ln = R.uniform(60, 180)
            for t in range(int(ln)):
                w = 3 * (1 - t / ln) + .8
                d.ellipse([xx - w, y + t - 1, xx + w, y + t + 1], fill=tuple(int(v) for v in mix(MEDIO, MARRON, .6)))
    save("T_Muro_TapizFriso", np.asarray(img).astype(float), alt)

def muro_yeso():
    def yeso(L, W, fy):
        L.rect(0, 0, W, fy, mix(HUESO, MCLARA, .45), alt=150)
        for _ in range(6): crack(L, R.uniform(0, W), R.uniform(30, fy - 30), R.uniform(60, 200), col=mix(MOSC, NEGRO, .3), w=2)
        for _ in range(4):   # desconchado (se ve el ladrillo)
            x, y = R.uniform(0, W), R.uniform(40, fy - 80)
            pts = [(x + math.cos(a) * R.uniform(18, 40), y + math.sin(a) * R.uniform(12, 30)) for a in np.linspace(0, math.tau, 9)[:-1]]
            L.poly(pts, mix(MOSC, MARRON, .4), alt=120)
    rgb, alt, fy = muro_friso("T_Muro_YesoFriso", yeso, 1.0, mix(MCLARA, MOSC, .45), MOSC)
    n = pnoise(512, 1024, (2, 4, 8)); m = np.clip((n - .6) / .4, 0, 1); m[fy - 10:] *= .3
    rgb = rgb * (1 - m[..., None] * .35) + MOSC * (m[..., None] * .35)
    save("T_Muro_YesoFriso", rgb, alt)

def muro_ladrillo():
    W, H = 512, 1024; L = Lienzo(W, H, mix(NEGRO, MARRON, .4))
    bh, bw = 40, 102   # ~0.15 x 0.4 m
    for r in range(H // bh + 1):
        y0 = r * bh; off = (bw // 2) if r % 2 else 0
        for i in range(-1, W // bw + 2):
            x0 = i * bw + off
            c = jit(mix(MOSC, MARRON, R.uniform(0, 1)), 9)
            if R.random() < .12: c = mix(c, MCLARA, .3)
            L.rect(x0 + 3, y0 + 3, x0 + bw - 3, y0 + bh - 3, c, alt=160, outline=mix(c, NEGRO, .5), ow=2)
            L.rect(x0 + 5, y0 + 5, x0 + bw - 8, y0 + 8, mix(c, HUESO, .18), alt=168)
    for _ in range(5): crack(L, R.uniform(0, W), R.uniform(0, H), R.uniform(50, 150), w=2)
    rgb, alt = L.result()
    # hollín más fuerte arriba (cerca del techo), ladrillos desgastados abajo
    g = np.linspace(.55, .05, H)[:, None, None]
    rgb = rgb * (1 - g) + NEGRO * g
    rgb = grime(rgb, .35, NEGRO, (2, 4), .5)
    save("T_Muro_LadrilloHollin", rgb, alt, 2.6)

def muro_azulejo():
    """azulejo hasta 1.5 m, arriba revoque manchado"""
    W, H = 512, 1024; L = Lienzo(W, H, mix(MCLARA, HUESO, .3))
    ty = H - int(1.5 * PX)
    L.rect(0, 0, W, ty, mix(MCLARA, MEDIO, .3), alt=150)
    s = 51  # ~0.2 m
    for i in range(10):
        for j in range(int(1.5 * PX / s) + 1):
            x0, y0 = int(i * W / 10), H - (j + 1) * s
            c = jit(mix(HUESO, MCLARA, .4), 6)
            if R.random() < .1: c = mix(c, MOSC, .3)
            L.rect(x0 + 2, y0 + 2, x0 + int(W / 10) - 2, y0 + s - 2, c, alt=155, outline=mix(c, MOSC, .55), ow=2)
            L.rect(x0 + 5, y0 + 5, x0 + 14, y0 + 9, mix(c, np.array([255., 245., 225.]), .5), alt=158)
    L.rect(0, ty - 14, W, ty + 4, MOSC, alt=170, outline=NEGRO, ow=2)   # moldura
    L.rect(0, H - 18, W, H, MARRON, alt=150)
    for _ in range(5): crack(L, R.uniform(0, W), R.uniform(20, ty - 20), R.uniform(60, 180), col=mix(MOSC, NEGRO, .4))
    rgb, alt = L.result()
    n = pnoise(W, H, (2, 4, 8)); m = np.clip((n - .55) / .45, 0, 1)
    rgb = rgb * (1 - m[..., None] * .4) + mix(MARRON, MOSC, .3) * (m[..., None] * .4)
    img = Image.fromarray(rgb.astype(np.uint8)); d = ImageDraw.Draw(img)
    for _ in range(5):  # chorreos sobre el azulejo
        x = R.uniform(10, 500); y = R.uniform(ty - 260, ty - 60); ln = R.uniform(80, 220)
        for k in range(int(ln)):
            w = 4 * (1 - k / ln) + 1
            d.ellipse([x - w, y + k - 1, x + w, y + k + 1], fill=tuple(int(v) for v in mix(MCLARA, MARRON, .55)))
    save("T_Muro_AzulejoManchado", np.asarray(img).astype(float), alt)

def muro_tablon():
    W, H = 512, 1024; L = Lienzo(W, H, NEGRO)
    bw = 64
    for i in range(W // bw):
        c = jit(mix(MCLARA, MOSC, R.uniform(.1, .6)), 8)
        L.rect(i * bw + 3, 0, i * bw + bw - 3, H, c, alt=155, outline=mix(c, NEGRO, .5), ow=2)
        L.rect(i * bw + 6, 0, i * bw + 9, H, mix(c, HUESO, .2), alt=160)
        for y in (120, 520, 900):
            L.ellipse(i * bw + bw // 2 - 3, y - 3, i * bw + bw // 2 + 3, y + 3, NEGRO, alt=130)
    # travesaño horizontal
    for y in (300, 780):
        L.rect(0, y, W, y + 40, mix(MOSC, MARRON, .3), alt=175, outline=NEGRO, ow=2)
    rgb, alt = L.result()
    for i in range(W // bw):
        rgb = wood_grain(rgb, i * bw + 8, 0, i * bw + bw - 8, H, mix(MCLARA, MOSC, .4), vertical=True, lines=4)
    rgb = grime(rgb, .3, NEGRO, (2, 4), .55)
    # herramientas pintadas (siluetas) en el panel - sin; aserrín abajo
    g = np.clip(np.linspace(-1.5, 1, H), 0, 1)[:, None, None] * .35
    rgb = rgb * (1 - g) + mix(HUESO, MCLARA, .5) * g
    save("T_Muro_TablonCrudo", rgb, alt)

if __name__ == "__main__" and "--techo" not in sys.argv:
    piso_piedra(); piso_damero()
    piso_tablones("T_Piso_TablonOscuro", MOSC, MARRON, 64)
    piso_tablones("T_Piso_TablasRusticas", MCLARA, MEDIO, 64, claro=True, aserrin=900)
    piso_baldosa(); alfombra(); techo()
    muro_tapiz(); muro_yeso(); muro_ladrillo(); muro_azulejo(); muro_tablon()

# ================================================================ TECHO DEL PISO 4
def tejado():
    """tejas de pizarra en escama (2x2 m)"""
    W = H = 512; L = Lienzo(W, H, NEGRO)
    fila, ancho = 48, 64
    for r in range(H // fila + 1):
        off = ancho // 2 if r % 2 else 0
        for i in range(-1, W // ancho + 2):
            x0 = i * ancho + off; y0 = r * fila
            c = jit(mix(MARRON, NEGRO, R.uniform(.1, .5)), 10)
            pts = [(x0 + 2, y0), (x0 + ancho - 2, y0), (x0 + ancho - 2, y0 + fila * 0.7)]
            pts += [(x0 + ancho / 2 + math.cos(a) * (ancho / 2 - 2), y0 + fila * 0.7 + math.sin(a) * fila * 0.55) for a in np.linspace(0, math.pi, 8)]
            pts += [(x0 + 2, y0 + fila * 0.7)]
            L.poly(pts, c, alt=150)
            L.line(pts[2:-1], mix(c, NEGRO, .6), 3, alt=110)
            L.line([(x0 + 8, y0 + 6), (x0 + ancho - 10, y0 + 6)], mix(c, MCLARA, .2), 2, alt=160)
    rgb, alt = L.result()
    rgb = grime(rgb, .3, mix(MOSC, MCLARA, .3), (2, 4), .6)     # musgo/polvo claro
    save("T_Tejado_Pizarra", rgb, alt, 2.4)

def estuco():
    """estuco crema con molduras horizontales (2 m x 4 m de alto)"""
    W, H = 512, 1024; L = Lienzo(W, H, mix(HUESO, MCLARA, .3))
    for y in (0, 512):
        L.rect(0, y, W, y + 26, mix(HUESO, NEGRO, .12), alt=180, outline=mix(MCLARA, MOSC, .5), ow=2)
        L.rect(0, y + 26, W, y + 34, mix(MCLARA, MOSC, .35), alt=140)
    for _ in range(5): crack(L, R.uniform(0, W), R.uniform(40, H - 40), R.uniform(40, 120), col=mix(MCLARA, MOSC, .6), w=2)
    rgb, alt = L.result()
    n = pnoise(W, H, (2, 4, 8)); m = np.clip((n - .55) / .45, 0, 1)
    rgb = rgb * (1 - m[..., None] * .3) + MOSC * (m[..., None] * .3)
    g = np.clip(np.linspace(-0.2, 1, H), 0, 1)[:, None, None] * .25        # chorreado bajo la cornisa
    rgb = rgb * (1 - g * pnoise(W, H, (8, 16))[..., None]) + MARRON * (g * pnoise(W, H, (8, 16))[..., None])
    save("T_Estuco_Crema", rgb, alt, 1.6)

def letrero():
    from PIL import ImageFont
    W, H = 1024, 320
    img = Image.new("RGB", (W, H), tuple(int(v) for v in MARRON)); d = ImageDraw.Draw(img)
    d.rectangle([10, 10, W - 10, H - 10], outline=tuple(int(v) for v in HUESO), width=8)
    d.rectangle([24, 24, W - 24, H - 24], outline=tuple(int(v) for v in MCLARA), width=3)
    f1 = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf", 118)
    f2 = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf", 38)
    t = "FUNERARIA"; w = d.textlength(t, font=f1)
    d.text(((W - w) / 2 + 4, 82), t, font=f1, fill=tuple(int(v) for v in NEGRO))
    d.text(((W - w) / 2, 78), t, font=f1, fill=tuple(int(v) for v in HUESO))
    t2 = "~  Descanse en Paz  ~"; w2 = d.textlength(t2, font=f2)
    d.text(((W - w2) / 2, 236), t2, font=f2, fill=tuple(int(v) for v in MCLARA))
    # orejitas de gato sobre el texto (guiño al protagonista)
    cx = W / 2
    d.polygon([(cx - 40, 58), (cx - 26, 22), (cx - 12, 52)], fill=tuple(int(v) for v in HUESO))
    d.polygon([(cx + 40, 58), (cx + 26, 22), (cx + 12, 52)], fill=tuple(int(v) for v in HUESO))
    for x in (60, W - 60):
        d.ellipse([x - 14, H / 2 - 14, x + 14, H / 2 + 14], fill=tuple(int(v) for v in MCLARA), outline=tuple(int(v) for v in NEGRO), width=3)
    rgb = np.asarray(img).astype(float)
    rgb = grime(rgb, .35, NEGRO, (2, 4, 8), .55)
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(os.path.join(OUT, "T_Letrero_Funeraria_A.png"), optimize=True)
    print("ok letrero")

if __name__ == "__main__" and "--techo" in sys.argv:
    tejado(); estuco(); letrero()
