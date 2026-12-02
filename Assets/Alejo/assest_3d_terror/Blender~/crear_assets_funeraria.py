# -*- coding: utf-8 -*-
"""
Caricaturas Siniestras - Generador de 10 assets de funeraria (cartoon-terror, low-poly)
Paleta "Sephia": #F0C48A  #BE9A70  #4E3D31  #13100D  #372920

Uso en Blender: pestaña Scripting > Abrir este archivo > Run Script.
Uso por consola:  blender -b -P crear_assets_funeraria.py -- <carpeta_salida>

Optimización:
  * Cada asset es UNA sola malla con UN solo material (atlas de paleta 128x16 px).
    -> 1 draw call por objeto, compatible con SRP Batcher / static batching / GPU instancing.
  * Cada asset < ~1.500 triángulos.
  * Pivote en la base, centrado. Escala real en metros.
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Matrix, Vector, Euler

random.seed(7)

# ------------------------------------------------------------------ salida
argv = sys.argv
OUT = argv[argv.index("--") + 1] if "--" in argv else os.path.join(os.path.dirname(bpy.data.filepath or os.path.abspath(__file__)), "salida_assets")
os.makedirs(OUT, exist_ok=True)

# ------------------------------------------------------------------ paleta / atlas
def hx(h):
    h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))

HUESO, MAD_CLARA, MAD_OSC, NEGRO, MARRON, GLOW, MEDIO, CLARO = range(8)
LIENZO = 8   # cara de pintura (cuadros): 2.º material con UV 0..1
SWATCH = [hx("F0C48A"), hx("BE9A70"), hx("4E3D31"), hx("13100D"), hx("372920"),
          hx("F0C48A"),                      # 5 = brillo (emisivo)
          hx("866B50"),                      # 6 = tono medio (mezcla BE9A70/4E3D31)
          hx("F7DDB5")]                      # 7 = hueso claro (sábanas, velas)
NSW, SW = 8, 16
TEX_W, TEX_H = NSW * SW, SW

def build_palette_images():
    def make(name, emissive):
        img = bpy.data.images.get(name) or bpy.data.images.new(name, TEX_W, TEX_H, alpha=False)
        px = []
        for y in range(TEX_H):
            for x in range(TEX_W):
                i = x // SW
                if emissive:
                    c = SWATCH[i] if i == GLOW else (0, 0, 0)
                else:
                    c = SWATCH[i]
                px += [c[0], c[1], c[2], 1.0]
        img.colorspace_settings.name = 'sRGB'   # antes de escribir píxeles (cambiarlo recarga la imagen)
        img.pixels.foreach_set(px)
        img.update()
        img.pack()                               # la textura queda dentro del .blend
        return img
    return make("T_Terror_Paleta", False), make("T_Terror_Emision", True)

def build_material(pal, emi):
    m = bpy.data.materials.get("M_Terror_Paleta") or bpy.data.materials.new("M_Terror_Paleta")
    if hasattr(m, 'use_nodes') and not m.use_nodes: m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (500, 0)
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); bs.location = (200, 0)
    t1 = nt.nodes.new("ShaderNodeTexImage"); t1.image = pal; t1.interpolation = 'Closest'; t1.location = (-200, 100)
    t2 = nt.nodes.new("ShaderNodeTexImage"); t2.image = emi; t2.interpolation = 'Closest'; t2.location = (-200, -200)
    nt.links.new(t1.outputs[0], bs.inputs["Base Color"])
    nt.links.new(t2.outputs[0], bs.inputs["Emission Color"])
    bs.inputs["Emission Strength"].default_value = 4.0
    bs.inputs["Roughness"].default_value = 0.85
    nt.links.new(bs.outputs[0], out.inputs[0])
    return m

# ------------------------------------------------------------------ utilidades bmesh
def M(loc=(0, 0, 0), rot=(0, 0, 0), sc=(1, 1, 1)):
    return Matrix.LocRotScale(Vector(loc), Euler([math.radians(a) for a in rot]).to_quaternion(), Vector(sc))

class Asset:
    """Acumula partes en un único bmesh. Cada cara guarda el índice de color en material_index."""
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()

    def add(self, bm, col, mat=None, colorize=None):
        if mat is not None:
            bmesh.ops.transform(bm, matrix=mat, verts=bm.verts)
        bm.normal_update()
        for f in bm.faces:
            f.material_index = colorize(f) if colorize else col
        me = bpy.data.meshes.new("tmp"); bm.to_mesh(me); bm.free()
        self.bm.from_mesh(me); bpy.data.meshes.remove(me)

    def deform(self, fn):
        for v in self.bm.verts:
            v.co = fn(v.co.copy())

    def finish(self, material, collection):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.new("UVMap")
        lienzo = [f for f in bm.faces if f.material_index == LIENZO]
        if lienzo:
            xs = [v.co.x for f in lienzo for v in f.verts]; zs = [v.co.z for f in lienzo for v in f.verts]
            x0, x1, z0, z1 = min(xs), max(xs), min(zs), max(zs)
        for f in bm.faces:
            if f.material_index == LIENZO:
                for l in f.loops:
                    # vista de frente (-Y): x de Blender crece a la derecha del espectador
                    l[uv].uv = ((l.vert.co.x - x0) / (x1 - x0), (l.vert.co.z - z0) / (z1 - z0))
                f.material_index = 1
                continue
            u = (f.material_index * SW + SW / 2) / TEX_W
            for l in f.loops:
                l[uv].uv = (u, 0.5)
            f.material_index = 0
        me = bpy.data.meshes.new(self.name); bm.to_mesh(me); bm.free()
        me.materials.append(material)
        if lienzo:
            ml = bpy.data.materials.get("M_Cuadro_Lienzo") or bpy.data.materials.new("M_Cuadro_Lienzo")
            me.materials.append(ml)
        ob = bpy.data.objects.new(self.name, me)
        collection.objects.link(ob)
        # sombreado: suave por ángulo (aristas duras > 35°)
        for p in me.polygons: p.use_smooth = True
        bpy.context.view_layer.objects.active = ob
        for o in bpy.context.view_layer.objects: o.select_set(False)
        ob.select_set(True)
        try:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
        except Exception:
            for p in me.polygons: p.use_smooth = False
        return ob

def bevel(bm, w):
    if w > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts), offset=w, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)

def box(sx, sy, sz, bev=0.0, zcuts=0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(0, 0, sz / 2), verts=bm.verts)   # base en z=0
    if zcuts:
        vert_edges = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 1e-4]
        bmesh.ops.subdivide_edges(bm, edges=vert_edges, cuts=zcuts, use_grid_fill=True)
    bevel(bm, bev)
    return bm

def cyl(r, h, seg=8, r2=None, caps=True):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    bmesh.ops.translate(bm, vec=(0, 0, h / 2), verts=bm.verts)
    return bm

def sphere(r, u=8, v=6):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=r)
    return bm

def lathe(profile, seg=10):
    """profile: lista (radio, z) de abajo hacia arriba; radio 0 en extremos cierra la pieza."""
    bm = bmesh.new()
    vs = [bm.verts.new((r, 0, z)) for r, z in profile]
    es = [bm.edges.new((vs[i], vs[i + 1])) for i in range(len(vs) - 1)]
    bmesh.ops.spin(bm, geom=vs + es, cent=(0, 0, 0), axis=(0, 0, 1), angle=math.tau, steps=seg, use_merge=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    return bm

def prism(pts, depth, bev=0.0):
    """Polígono en plano XY extruido en +Z."""
    bm = bmesh.new()
    vs = [bm.verts.new((x, y, 0)) for x, y in pts]
    f = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    nv = [g for g in ext["geom"] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, 0, depth), verts=nv)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel(bm, bev)
    return bm

def torus(R, r, seg=12, sides=6):
    bm = bmesh.new(); rings = []
    for i in range(seg):
        a = math.tau * i / seg; ring = []
        for j in range(sides):
            b = math.tau * j / sides
            ring.append(bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b))))
        rings.append(ring)
    for i in range(seg):
        for j in range(sides):
            a, b = rings[i], rings[(i + 1) % seg]
            bm.faces.new((a[j], b[j], b[(j + 1) % sides], a[(j + 1) % sides]))
    return bm

def by_z(ranges, default):
    """colorea caras por la altura de su centro: ranges=[(zmin,zmax,col),...]"""
    def f(face):
        z = face.calc_center_median().z
        for a, b, c in ranges:
            if a <= z < b: return c
        return default
    return f

def sheet_body(A, length, loc, rot_z=0, feet=True):
    """Bulto cubierto con sábana (cartoon) + pies con etiqueta."""
    x0, y0, z0 = loc
    base = M((x0, y0, z0), (0, 0, rot_z))
    # torso/piernas
    bm = sphere(0.5, 10, 6)
    for v in bm.verts:
        v.co.x *= length * 0.95; v.co.y *= 0.44; v.co.z = max(v.co.z, -0.05) * 0.38
        v.co.z += 0.02 * math.sin(v.co.x * 9)            # arrugas
    A.add(bm, CLARO, base @ M((0, 0, 0.02)))
    # cabeza
    A.add(sphere(0.15, 8, 6), CLARO, base @ M((length * 0.42, 0, 0.12), sc=(1, 1, 0.85)))
    # pecho que sube
    A.add(sphere(0.2, 8, 5), CLARO, base @ M((length * 0.15, 0, 0.1), sc=(1.4, 1, 0.7)))
    if feet:
        for s in (-1, 1):
            A.add(box(0.12, 0.07, 0.14, 0.015), HUESO, base @ M((-length * 0.5 - 0.02, s * 0.08, 0.02), (0, -15, s * 8)))
        A.add(box(0.005, 0.07, 0.1), CLARO, base @ M((-length * 0.5 - 0.09, 0.1, -0.06), (0, 0, 20)))   # etiqueta
        A.add(cyl(0.004, 0.08, 4), NEGRO, base @ M((-length * 0.5 - 0.08, 0.09, 0.03), (0, 0, 0)))

# ================================================================== ASSETS
def a01_horno():
    A = Asset("01_Horno_Crematorio")
    # cuerpo panzón
    A.add(box(1.8, 2.3, 2.0, bev=0.07, zcuts=2), MARRON, M((0, 0.1, 0.12)))
    # patas
    for x in (-0.75, 0.75):
        for y in (-0.9, 1.1):
            A.add(box(0.18, 0.18, 0.14, 0.02), NEGRO, M((x, y, 0)))
    # marco frontal
    A.add(box(1.5, 0.12, 1.65, bev=0.03), MAD_OSC, M((0, -1.08, 0.3)))
    # puerta arqueada (boca)
    A.add(box(1.0, 0.1, 0.75, bev=0.02), NEGRO, M((0, -1.16, 0.45)))
    A.add(cyl(0.5, 0.1, 10), NEGRO, M((0, -1.11, 1.2), (90, 0, 0)))
    # rejilla de fuego (dientes brillantes)
    for i, z in enumerate((0.55, 0.7, 0.85)):
        A.add(box(0.75 - i * 0.05, 0.04, 0.05), GLOW, M((0, -1.22, z)))
    # ojos (mirillas) brillantes
    for s in (-1, 1):
        A.add(cyl(0.11, 0.06, 8), MAD_CLARA, M((s * 0.24, -1.15, 1.32), (90, 0, 0)))
        A.add(cyl(0.075, 0.07, 8), GLOW, M((s * 0.24, -1.16, 1.33), (90, 0, s * 8)))
    # ceño (cejas de hierro)
    for s in (-1, 1):
        A.add(box(0.3, 0.06, 0.05), NEGRO, M((s * 0.24, -1.2, 1.5), (0, s * 14, 0)))
    # manija
    A.add(box(0.5, 0.06, 0.06, 0.01), MAD_CLARA, M((0, -1.24, 0.98)))
    # panel de control lateral
    A.add(box(0.06, 0.5, 0.6, 0.02), MAD_CLARA, M((0.93, -0.6, 0.9)))
    for z in (1.05, 1.3):
        A.add(cyl(0.05, 0.05, 8), NEGRO, M((0.98, -0.6, z), (0, 90, 0)))
    # chimenea torcida
    A.add(cyl(0.22, 1.0, 8), NEGRO, M((0.35, 0.8, 2.0)))
    A.add(cyl(0.22, 0.7, 8), NEGRO, M((0.35, 0.8, 2.95), (0, 25, 0)))
    A.add(cyl(0.28, 0.12, 8), MAD_OSC, M((0.62, 0.8, 3.52), (0, 25, 0)))
    # deformación cartoon: barriga + leve inclinación
    def d(co):
        if co.z < 2.15:
            t = max(0.0, min(1.0, co.z / 2.1))
            k = 1 + 0.06 * math.sin(t * math.pi) - 0.05 * t
            co.x *= k; co.y = (co.y - 0.1) * (1 + 0.03 * math.sin(t * math.pi)) + 0.1
        co.x += 0.03 * co.z
        return co
    A.deform(d)
    return A

def a02_mesa_necropsia():
    A = Asset("02_Mesa_Necropsia")
    A.add(box(0.7, 0.5, 0.08, 0.02), NEGRO, M((0, 0, 0)))
    A.add(cyl(0.11, 0.72, 8, r2=0.08), MARRON, M((0, 0, 0.08)))
    A.add(box(0.4, 0.3, 0.06, 0.01), NEGRO, M((0, 0, 0.78)))
    A.add(box(2.1, 0.8, 0.07, 0.02), MAD_CLARA, M((0, 0, 0.84)))         # bandeja
    for y in (-0.38, 0.38):
        A.add(box(2.1, 0.04, 0.08, 0.01), MEDIO, M((0, y, 0.9)))
    for x in (-1.03, 1.03):
        A.add(box(0.04, 0.8, 0.08, 0.01), MEDIO, M((x, 0, 0.9)))
    A.add(cyl(0.05, 0.02, 8), NEGRO, M((-0.9, 0, 0.91)))                 # desagüe
    A.add(box(0.14, 0.12, 0.03, 0.01), MEDIO, M((0.85, 0, 0.91)))         # apoya-cabeza
    sheet_body(A, 1.75, (0.0, 0, 0.92))
    # bandeja de herramientas en el borde
    A.add(box(0.35, 0.22, 0.03, 0.005), MEDIO, M((0.7, -0.55, 0.78)))
    A.add(cyl(0.012, 0.65, 4), NEGRO, M((0.7, -0.55, 0.12)))
    A.add(box(0.2, 0.02, 0.01), CLARO, M((0.65, -0.52, 0.81), (0, 0, 15)))
    A.add(box(0.16, 0.03, 0.012), CLARO, M((0.75, -0.6, 0.81), (0, 0, -20)))
    A.deform(lambda co: Vector((co.x, co.y, co.z + 0.02 * math.sin(co.x * 1.5) * (co.z > 0.8))))
    return A

def a03_camara_morgue():
    A = Asset("03_Camara_Morgue")
    W, D, H = 2.4, 1.0, 1.9
    A.add(box(W, D, H, bev=0.05, zcuts=1), MARRON, M((0, 0, 0)))
    A.add(box(W + 0.08, D + 0.08, 0.1, 0.02), NEGRO, M((0, 0, H - 0.02)))   # cornisa
    cols, rows = (-0.78, 0.0, 0.78), (0.15, 1.0)
    for r, z in enumerate(rows):
        for c, x in enumerate(cols):
            fy = -D / 2 - 0.02
            if r == 0 and c == 1:
                # puerta abierta + hueco oscuro + bandeja afuera
                A.add(box(0.66, 0.04, 0.74), NEGRO, M((x, fy + 0.03, z)))
                A.add(box(0.66, 0.04, 0.74, 0.01), MAD_CLARA, M((x + 0.33 + 0.02, fy - 0.33, z), (0, 0, 95)))
                A.add(box(0.6, 1.0, 0.05, 0.01), MEDIO, M((x, fy - 0.5, z + 0.12)))
                A.add(box(0.04, 0.04, 0.12), NEGRO, M((x - 0.25, fy - 0.95, z)))
                A.add(box(0.04, 0.04, 0.12), NEGRO, M((x + 0.25, fy - 0.95, z)))
                sheet_body(A, 0.95, (x, fy - 0.52, z + 0.17), rot_z=90)
                continue
            ang = random.uniform(-2.5, 2.5)
            A.add(box(0.66, 0.05, 0.74, 0.012), MAD_CLARA, M((x, fy, z), (0, ang, 0)))
            A.add(box(0.2, 0.05, 0.05, 0.01), NEGRO, M((x, fy - 0.05, z + 0.5)))
            A.add(box(0.18, 0.012, 0.1), CLARO, M((x, fy - 0.03, z + 0.25)))
    # tubería de frío en el techo
    A.add(cyl(0.05, W, 6), NEGRO, M((-W / 2, 0.3, H + 0.1), (0, 90, 0)))
    A.add(box(0.22, 0.22, 0.25, 0.02), MAD_OSC, M((W / 2 - 0.3, 0.2, H + 0.06)))
    A.deform(lambda co: Vector((co.x + 0.025 * co.z, co.y, co.z)))
    return A

COFFIN = [(1.0, 0.24), (0.55, 0.36), (-1.0, 0.18), (-1.0, -0.18), (0.55, -0.36), (1.0, -0.24)]

def coffin_lid(A, loc, rot, sc=1.0, thick=0.08):
    pts = [(x * 1.03 * sc, y * 1.06 * sc) for x, y in COFFIN]
    A.add(prism(pts, thick, bev=0.02), MAD_OSC, M(loc, rot))
    top = [(x * 0.85 * sc, y * 0.8 * sc) for x, y in COFFIN]
    A.add(prism(top, 0.04, bev=0.01), MARRON, M(loc, rot) @ M((0, 0, thick)))
    # cruz
    A.add(box(0.75 * sc, 0.07 * sc, 0.03), MAD_CLARA, M(loc, rot) @ M((0.05, 0, thick + 0.04)))
    A.add(box(0.07 * sc, 0.38 * sc, 0.03), MAD_CLARA, M(loc, rot) @ M((0.25 * sc, 0, thick + 0.04)))

def a04_ataud():
    A = Asset("04_Ataud_Catafalco")
    # catafalco con faldón
    A.add(box(2.0, 0.72, 0.5, 0.03), NEGRO, M((0, 0, 0)))
    A.add(box(2.08, 0.8, 0.07, 0.02), MARRON, M((0, 0, 0.5)))
    for i in range(7):
        x = -0.9 + i * 0.3
        A.add(box(0.26, 0.05, 0.38, 0.01), MARRON, M((x, -0.41, 0.1), (random.uniform(-3, 3), 0, 0)))
    # caja del ataúd con cavidad
    bm = bmesh.new()
    vs = [bm.verts.new((x, y, 0)) for x, y in COFFIN]
    f = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    top_f = [g for g in ext["geom"] if isinstance(g, bmesh.types.BMFace)][0]
    bmesh.ops.translate(bm, vec=(0, 0, 0.42), verts=top_f.verts)
    ins = bmesh.ops.inset_region(bm, faces=[top_f], thickness=0.045)
    bmesh.ops.translate(bm, vec=(0, 0, -0.3), verts=top_f.verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_edges = [e for e in bm.edges if all(v.co.z < 0.01 for v in e.verts)]
    def col(face):
        c = face.calc_center_median()
        if c.z < 0.395 and abs(face.normal.z) < 0.99 and c.z > 0.1 and inside(c): return NEGRO
        if c.z < 0.2 and face.normal.z > 0.9: return NEGRO
        return MAD_OSC
    def inside(c):
        return abs(c.y) < 0.3 and -0.93 < c.x < 0.95 and c.z > 0.11
    A.add(bm, 0, M((0, 0, 0.57)), colorize=col)
    # moldura y manijas
    for s in (-1, 1):
        for x in (-0.55, 0.0, 0.45):
            w = 0.18 + 0.36 * ((x + 1) / 1.55) if x < 0.55 else 0.36
            yy = s * (0.18 + (0.36 - 0.18) * (x + 1.0) / 1.55 + 0.04)
            A.add(cyl(0.02, 0.22, 6), MAD_CLARA, M((x, yy, 0.78), (0, 90, 0)) @ M((0, 0, -0.11)))
    # tapa entreabierta
    coffin_lid(A, (0.02, 0.03, 1.07), (0, 8, 4))
    # ojos que asoman en la rendija
    for s in (-1, 1):
        A.add(sphere(0.05, 8, 5), GLOW, M((0.8, s * 0.09, 1.01), sc=(0.6, 1, 0.55)))
    return A

def a05_banca():
    A = Asset("05_Banca_Capilla")
    L = 2.0
    A.add(box(L, 0.45, 0.07, 0.02, zcuts=0), MAD_OSC, M((0, 0, 0.43)))
    A.add(box(L, 0.06, 0.55, 0.02), MAD_OSC, M((0, 0.22, 0.5), (-12, 0, 0)))
    A.add(box(L + 0.06, 0.1, 0.06, 0.02), MAD_CLARA, M((0, 0.31, 1.02), (-12, 0, 0)))
    A.add(box(L, 0.04, 0.15, 0.01), MARRON, M((0, -0.2, 0.28)))
    # reclinatorio
    A.add(box(L - 0.1, 0.16, 0.08, 0.02), MARRON, M((0, -0.45, 0.12)))
    for x in (-0.9, 0.9):
        A.add(box(0.05, 0.25, 0.04), NEGRO, M((x, -0.33, 0.12)))
    # laterales con voluta (silueta cartoon)
    side = [(-0.25, 0), (0.28, 0), (0.3, 0.45), (0.42, 1.05), (0.34, 1.2), (0.2, 1.18), (0.18, 1.05),
            (0.24, 0.98), (0.12, 0.5), (-0.18, 0.55), (-0.3, 0.6), (-0.34, 0.5), (-0.22, 0.45)]
    for x in (-L / 2 - 0.03, L / 2 + 0.03):
        A.add(prism(side, 0.07, bev=0.012), MAD_CLARA, M((x + 0.035, 0, 0), (90, 0, -90)))
    # hundimiento en el centro + leve torsión
    def d(co):
        t = co.x / (L / 2)
        if co.z > 0.2 and abs(co.x) < L / 2:
            co.z -= 0.04 * math.cos(t * math.pi / 2)
        co.y += 0.02 * t * co.z
        return co
    A.deform(d)
    return A

def a06_candelabro():
    A = Asset("06_Candelabro_Cirios")
    for i in range(3):
        a = 120 * i
        A.add(box(0.36, 0.06, 0.05, 0.01), NEGRO, M((0, 0, 0), (0, 0, a)) @ M((0.16, 0, 0)))
        A.add(sphere(0.04, 6, 4), NEGRO, M((0.33 * math.cos(math.radians(a)), 0.33 * math.sin(math.radians(a)), 0.02)))
    prof = [(0, 0), (0.07, 0), (0.07, 0.04), (0.04, 0.1), (0.035, 0.35), (0.07, 0.42), (0.035, 0.5),
            (0.03, 0.85), (0.06, 0.9), (0.03, 0.96), (0.028, 1.25), (0.05, 1.3), (0, 1.33)]
    A.add(lathe(prof, 8), NEGRO, M((0, 0, 0.04)))
    # brazos curvos
    def arm(sx):
        pts = [(0, 1.25), (0.12, 1.24), (0.24, 1.3), (0.3, 1.42)]
        for p, q in zip(pts, pts[1:]):
            dx, dz = q[0] - p[0], q[1] - p[1]
            ln = math.hypot(dx, dz); ang = math.degrees(math.atan2(dx, dz))
            A.add(cyl(0.018, ln, 6), NEGRO, M((sx * p[0], 0, p[1]), (0, sx * ang, 0)))
        return (sx * pts[-1][0], 0, pts[-1][1])
    tips = [arm(-1), arm(1), (0, 0, 1.37)]
    for i, (x, y, z) in enumerate(tips):
        A.add(cyl(0.06, 0.04, 8, r2=0.075), MAD_CLARA, M((x, y, z)))
        h = 0.2 + 0.08 * i
        A.add(cyl(0.032, h, 8), CLARO, M((x, y, z + 0.04), (random.uniform(-4, 4), random.uniform(-4, 4), 0)))
        for k in range(2):
            ang = random.uniform(0, math.tau)
            A.add(sphere(0.016, 6, 4), CLARO, M((x + 0.03 * math.cos(ang), y + 0.03 * math.sin(ang), z + 0.04 + h * random.uniform(0.4, 0.9)), sc=(1, 1, 1.8)))
        fl = sphere(0.035, 6, 4)
        for v in fl.verts:
            if v.co.z > 0: v.co.z *= 2.2; v.co.x *= 0.7; v.co.y *= 0.7
        A.add(fl, GLOW, M((x, y, z + 0.04 + h + 0.035)))
        A.add(cyl(0.003, 0.03, 3), NEGRO, M((x, y, z + 0.04 + h)))
    A.deform(lambda co: Vector((co.x + 0.06 * (co.z / 1.7) ** 2, co.y, co.z)))   # tallo torcido
    return A

def a07_corona():
    A = Asset("07_Corona_Funebre")
    # trípode (atril)
    A.add(box(0.05, 0.05, 1.6, 0.008), MAD_OSC, M((-0.38, 0.05, 0), (0, 13, 0)))
    A.add(box(0.05, 0.05, 1.6, 0.008), MAD_OSC, M((0.38, 0.05, 0), (0, -13, 0)))
    A.add(box(0.05, 0.05, 1.35, 0.008), MAD_OSC, M((0, 0.42, 0), (-17, 0, 0)))
    A.add(box(0.9, 0.05, 0.05, 0.008), MAD_OSC, M((0, 0.02, 0.62)))
    # corona
    cz, cy, R = 1.12, -0.06, 0.42
    A.add(torus(R, 0.1, 14, 6), MARRON, M((0, cy, cz), (90, 0, 0)))
    for i in range(16):                                  # hojas
        a = math.tau * i / 16 + 0.2
        A.add(box(0.14, 0.02, 0.06), MAD_OSC, M((R * math.cos(a), cy - 0.08, cz + R * math.sin(a)), (0, -math.degrees(a) + 60, 0)))
    for i in range(10):                                  # flores (algunas marchitas, caídas)
        a = math.tau * i / 10
        droop = 0.08 if i in (6, 7) else 0
        A.add(sphere(0.065, 6, 4), HUESO if i % 3 else CLARO, M((R * math.cos(a), cy - 0.12, cz + R * math.sin(a) - droop), sc=(1, 0.6, 1)))
        A.add(sphere(0.025, 4, 3), MEDIO, M((R * math.cos(a), cy - 0.17, cz + R * math.sin(a) - droop)))
    # cinta con lazo y colas
    A.add(box(0.5, 0.02, 0.1, 0.005), MAD_CLARA, M((0, cy - 0.14, cz - R + 0.02), (0, 0, 0)))
    for s in (-1, 1):
        A.add(box(0.09, 0.02, 0.5, 0.005), MAD_CLARA, M((s * 0.1, cy - 0.15, cz - R - 0.5), (0, s * -12, 0)))
        A.add(sphere(0.06, 6, 4), MAD_CLARA, M((s * 0.06, cy - 0.15, cz - R + 0.07), sc=(1.4, 0.5, 0.8)))
    return A

def a08_banco_carpintero():
    A = Asset("08_Banco_Carpintero")
    L, W, H = 2.3, 0.8, 0.86
    A.add(box(L, W, 0.1, 0.02), MAD_CLARA, M((0, 0, H)))
    for x in (-L / 2 + 0.12, L / 2 - 0.12):
        for y in (-W / 2 + 0.1, W / 2 - 0.1):
            A.add(box(0.11, 0.11, H, 0.01), MAD_OSC, M((x, y, 0), (random.uniform(-2, 2), random.uniform(-2, 2), 0)))
    A.add(box(L - 0.2, W - 0.15, 0.04, 0.01), MAD_OSC, M((0, 0, 0.2)))           # repisa
    for i in range(3):                                                           # tablas
        A.add(box(1.8, 0.18, 0.04, 0.008), MAD_CLARA if i % 2 else MEDIO, M((0.05 * i, -0.15 + 0.2 * i, 0.24 + 0.04 * i), (0, 0, random.uniform(-3, 3))))
    # prensa (tornillo de banco)
    A.add(box(0.16, 0.22, 0.24, 0.01), NEGRO, M((L / 2 - 0.15, -W / 2 - 0.05, H - 0.14)))
    A.add(cyl(0.025, 0.25, 6), MARRON, M((L / 2 - 0.15, -W / 2 - 0.05, H - 0.04), (90, 0, 0)))
    A.add(cyl(0.012, 0.3, 4), MAD_CLARA, M((L / 2 - 0.3, -W / 2 - 0.3, H - 0.04), (0, 90, 0)))
    # tapa de ataúd en construcción sobre el banco
    coffin_lid(A, (-0.15, 0.0, H + 0.1), (0, 0, -4), sc=0.85, thick=0.05)
    # serrucho
    blade = [(0, 0), (0.55, 0.02), (0.55, 0.13), (0, 0.17)]
    A.add(prism(blade, 0.008), CLARO, M((-0.75, -0.25, H + 0.21), (0, 0, 25)) @ M((0, 0, 0)))
    A.add(box(0.14, 0.05, 0.16, 0.01), MAD_OSC, M((-0.86, -0.31, H + 0.2), (0, 90, 25)))
    # martillo
    A.add(cyl(0.015, 0.32, 6), MAD_CLARA, M((0.55, 0.28, H + 0.12), (0, 90, 10)))
    A.add(box(0.05, 0.14, 0.05, 0.008), NEGRO, M((0.87, 0.33, H + 0.1), (0, 0, 10)))
    # clavos
    for i in range(5):
        A.add(cyl(0.006, 0.06, 3), NEGRO, M((0.35 + 0.05 * i, -0.3 + 0.03 * i, H + 0.1), (85, 0, random.uniform(0, 180))))
    return A

def a09_urna():
    A = Asset("09_Urna_Pedestal")
    A.add(box(0.5, 0.5, 0.08, 0.015), MAD_OSC, M((0, 0, 0)))
    A.add(box(0.42, 0.42, 0.06, 0.012), MARRON, M((0, 0, 0.08)))
    A.add(box(0.32, 0.32, 0.8, 0.02, zcuts=3), MAD_CLARA, M((0, 0, 0.14)))
    A.add(box(0.46, 0.46, 0.07, 0.015), MAD_OSC, M((0, 0, 0.94)))
    # urna (torno)
    prof = [(0, 0), (0.1, 0), (0.1, 0.025), (0.06, 0.05), (0.14, 0.15), (0.16, 0.24), (0.11, 0.33),
            (0.075, 0.36), (0.1, 0.38), (0.1, 0.4), (0, 0.4)]
    A.add(lathe(prof, 12), 0, M((0, 0, 1.01)), colorize=by_z([(1.18, 1.27, NEGRO), (1.37, 1.5, NEGRO)], MARRON))
    # tapa ladeada con perilla
    A.add(cyl(0.09, 0.03, 12, r2=0.06), MAD_OSC, M((0.01, 0, 1.415), (6, 0, 0)))
    A.add(sphere(0.035, 8, 5), MAD_CLARA, M((0.012, 0.005, 1.47)))
    # grieta brillante (algo se mueve dentro...)
    A.add(box(0.012, 0.02, 0.12), GLOW, M((0.0, -0.155, 1.18), (0, 18, 0)))
    A.add(box(0.012, 0.02, 0.07), GLOW, M((0.015, -0.15, 1.27), (0, -25, 0)))
    # placa
    A.add(box(0.16, 0.012, 0.1, 0.004), HUESO, M((0, -0.165, 0.62)))
    A.deform(lambda co: Vector((co.x * (1 + 0.08 * math.sin(min(co.z, 0.94) / 0.94 * math.pi) * (co.z > 0.14)), co.y * (1 + 0.08 * math.sin(min(co.z, 0.94) / 0.94 * math.pi) * (co.z > 0.14)), co.z)))
    return A

def a10_reloj():
    A = Asset("10_Reloj_Pendulo")
    A.add(box(0.62, 0.42, 0.5, 0.02), MAD_OSC, M((0, 0, 0)))                  # base
    A.add(box(0.48, 0.34, 1.05, 0.02, zcuts=2), MAD_OSC, M((0, 0, 0.5)))       # cintura
    A.add(box(0.3, 0.03, 0.75, 0.01), NEGRO, M((0, -0.17, 0.62)))              # ventana
    A.add(box(0.015, 0.01, 0.5), MAD_CLARA, M((0.04, -0.19, 0.9), (0, 9, 0)))  # varilla
    A.add(cyl(0.08, 0.02, 10), HUESO, M((0.0, -0.19, 0.8), (90, 0, 0)))       # péndulo
    A.add(box(0.66, 0.44, 0.06, 0.015), MARRON, M((0, 0, 1.55)))
    A.add(box(0.62, 0.42, 0.48, 0.02), MAD_OSC, M((0, 0, 1.6)))                # capota
    # carátula
    A.add(cyl(0.2, 0.03, 12), HUESO, M((0, -0.21, 1.84), (90, 0, 0)))
    A.add(cyl(0.215, 0.025, 12), MAD_CLARA, M((0, -0.205, 1.84), (90, 0, 0)))
    for i in range(12):                                                        # marcas
        a = math.tau * i / 12
        A.add(box(0.02, 0.01, 0.035 if i % 3 else 0.06), NEGRO, M((0.16 * math.sin(a), -0.24, 1.84 + 0.16 * math.cos(a)), (0, math.degrees(a), 0)))
    A.add(box(0.02, 0.012, 0.13), NEGRO, M((0, -0.25, 1.84), (0, 200, 0)))       # aguja hora
    A.add(box(0.012, 0.012, 0.17), NEGRO, M((0, -0.255, 1.84), (0, 13 * 30 + 5, 0)))  # aguja minuto (13:00)
    # "ojos" en la capota sobre la carátula
    for s in (-1, 1):
        A.add(sphere(0.03, 6, 4), GLOW, M((s * 0.16, -0.21, 2.02), sc=(1.3, 0.5, 0.7)))
    # frontón y remate
    ped = [(-0.34, 0), (0.34, 0), (0.0, 0.22)]
    A.add(prism(ped, 0.44, bev=0.01), MARRON, M((0, 0.22, 2.08), (90, 0, 0)))
    A.add(sphere(0.05, 8, 5), MAD_CLARA, M((0, 0, 2.33)))
    for x in (-0.28, 0.28):
        A.add(sphere(0.035, 6, 4), MAD_CLARA, M((x, -0.1, 2.12)))
    # patas
    for x in (-0.25, 0.25):
        for y in (-0.15, 0.15):
            A.add(box(0.08, 0.08, 0.04), NEGRO, M((x, y, -0.04)))
    # inclinación cartoon + capota más ancha
    def d(co):
        z = co.z
        k = 1 + 0.05 * max(0.0, (z - 1.5))
        co.x *= k
        co.x += 0.07 * (z / 2.3) ** 2
        return co
    A.deform(d)
    A.deform(lambda co: Vector((co.x, co.y, co.z + 0.04)))
    return A


# ================================================================== ASSETS (segunda tanda)
def a11_lampara_colgante():
    """Pivote ARRIBA (se cuelga del techo). Cuelga 1.1 m."""
    A = Asset("11_Lampara_Colgante")
    A.add(cyl(0.14, 0.06, 10, r2=0.1), MAD_OSC, M((0, 0, -0.06)))                      # florón
    for i in range(6):                                                                  # cadena
        A.add(torus(0.035, 0.009, 6, 4), NEGRO, M((0, 0, -0.1 - i * 0.09), (90, 0, 90 * (i % 2))))
    A.add(cyl(0.035, 0.1, 6), NEGRO, M((0, 0, -0.72)))
    prof = [(0.0, 0.0), (0.07, 0.0), (0.14, -0.05), (0.24, -0.15), (0.36, -0.27), (0.43, -0.35), (0.40, -0.375),
            (0.33, -0.31), (0.21, -0.19), (0.12, -0.11), (0.0, -0.09)]
    sh = lathe(prof, 12)
    A.add(sh, 0, M((0, 0, -0.72), (5, 3, 0)), colorize=lambda f: CLARO if f.normal.z < -0.25 and f.calc_center_median().z > -1.0 else MARRON)
    A.add(sphere(0.095, 8, 6), GLOW, M((0.012, 0, -0.99)))                             # bombillo
    # araña colgando del borde
    A.add(cyl(0.003, 0.3, 3), NEGRO, M((0.36, 0, -1.38)))
    A.add(sphere(0.035, 6, 4), NEGRO, M((0.36, 0, -1.4), sc=(1, 1, 0.8)))
    for s in (-1, 1):
        for k in range(3):
            A.add(box(0.07, 0.008, 0.008), NEGRO, M((0.36 + s * 0.04, 0, -1.4 + 0.012 * (k - 1)), (0, s * (25 - k * 20), 25 * (k - 1))))
    for s in (-1, 1):
        A.add(sphere(0.01, 4, 3), GLOW, M((0.36 + s * 0.012, -0.028, -1.39)))
    return A

def a12_lampara_pasillo():
    """Aplique de pared. Pivote: centro de la placa, espalda contra el muro (y=0). Frente -Y."""
    A = Asset("12_Lampara_Pasillo")
    A.add(box(0.17, 0.03, 0.36, 0.008), MAD_OSC, M((0, -0.015, -0.18)))
    A.add(box(0.12, 0.02, 0.28, 0.006), MARRON, M((0, -0.035, -0.14)))
    # calaverita decorativa en la placa
    A.add(sphere(0.045, 8, 6), HUESO, M((0, -0.06, 0.02)))
    A.add(box(0.05, 0.03, 0.03, 0.005), HUESO, M((0, -0.07, -0.025)))
    for s in (-1, 1):
        A.add(sphere(0.012, 6, 4), NEGRO, M((s * 0.017, -0.1, 0.025)))
    # brazo curvo
    pts = [(-0.04, -0.1), (-0.15, -0.14), (-0.25, -0.08), (-0.29, 0.03)]
    for (y1, z1), (y2, z2) in zip(pts, pts[1:]):
        ln = math.hypot(y2 - y1, z2 - z1); ang = math.degrees(math.atan2(-(y2 - y1), z2 - z1))
        A.add(cyl(0.014, ln, 6), NEGRO, M((0, y1, z1), (ang, 0, 0)))
    A.add(cyl(0.045, 0.04, 8, r2=0.06), MAD_CLARA, M((0, -0.29, 0.03)))
    tul = [(0.0, 0.0), (0.04, 0.0), (0.09, 0.06), (0.115, 0.14), (0.105, 0.21), (0.085, 0.215), (0.09, 0.15), (0.07, 0.07), (0.0, 0.045)]
    A.add(lathe(tul, 10), GLOW, M((0, -0.29, 0.07), (0, 4, 0)))
    return A

def maceta(A, r=0.22, h=0.45, col=MAD_OSC, banda=MARRON):
    prof = [(0, 0), (r * 0.62, 0), (r * 0.66, 0.04), (r * 0.8, h * 0.45), (r, h * 0.85), (r * 1.08, h * 0.9), (r * 1.08, h), (r * 0.9, h), (0, h - 0.04)]
    bz = by_z([(h * 0.8, h * 1.01, banda)], col)
    A.add(lathe(prof, 10), 0, None, colorize=lambda f: NEGRO if (f.normal.z > 0.6 and f.calc_center_median().length < r * 0.95 + h) and f.calc_center_median().z > h - 0.06 and Vector((f.calc_center_median().x, f.calc_center_median().y)).length < r * 0.85 else bz(f))
    A.add(cyl(r * 0.92, 0.02, 10), NEGRO, M((0, 0, h - 0.05)))

def a13_planta_marchita():
    A = Asset("13_Planta_Marchita")
    maceta(A, 0.22, 0.48, MAD_OSC, MAD_CLARA)
    rnd = random.Random(5)
    def rama(x, y, z, ang, incl, largo, grosor, nivel):
        dx = math.sin(math.radians(incl)) * math.cos(math.radians(ang)); dy = math.sin(math.radians(incl)) * math.sin(math.radians(ang)); dz = math.cos(math.radians(incl))
        A.add(cyl(grosor, largo, 5, r2=grosor * 0.7), MARRON, M((x, y, z), (0, incl, ang)) )
        ex, ey, ez = x + dx * largo, y + dy * largo, z + dz * largo
        if nivel < 3:
            for k in range(3 if nivel < 2 else 2):
                rama(ex, ey, ez, ang + rnd.uniform(-80, 80) + k * 120, min(incl + rnd.uniform(20, 45), 110), largo * 0.7, grosor * 0.72, nivel + 1)
        else:
            hoja = sphere(0.055, 5, 3)
            A.add(hoja, rnd.choice([MEDIO, MAD_CLARA, MAD_OSC]), M((ex, ey, ez - 0.04), (rnd.uniform(-60, 60), 0, rnd.uniform(0, 180)), sc=(0.6, 1.0, 1.9)))
    rama(0, 0, 0.44, 0, 4, 0.38, 0.032, 0)
    # hoja caída en el borde de la maceta
    A.add(sphere(0.05, 5, 3), MEDIO, M((0.22, -0.05, 0.42), (0, 70, 30), sc=(1.6, 0.6, 0.3)))
    return A

def a14_planta_helecho():
    A = Asset("14_Planta_Helecho")
    A.add(box(0.42, 0.42, 0.42, 0.02), MAD_CLARA, M((0, 0, 0)))
    A.add(box(0.46, 0.46, 0.06, 0.012), MARRON, M((0, 0, 0.38)))
    A.add(box(0.36, 0.36, 0.02), NEGRO, M((0, 0, 0.42)))
    rnd = random.Random(9)
    for i in range(11):
        ang = i * 360 / 11 + rnd.uniform(-10, 10)
        incl = rnd.uniform(15, 55); largo = rnd.uniform(0.45, 0.7)
        x = y = 0.0; z = 0.42
        for k in range(4):
            t = k / 4
            inc = math.radians(incl + t * 70)                               # se doblan hacia abajo
            dx, dy, dz = math.sin(inc) * math.cos(math.radians(ang)), math.sin(inc) * math.sin(math.radians(ang)), math.cos(inc)
            seg = largo / 4
            x += dx * seg; y += dy * seg; z += dz * seg
            s = 0.07 * (1 - t * 0.6)
            A.add(sphere(s, 5, 3), MEDIO if (i + k) % 2 else MAD_CLARA, M((x, y, z), (0, math.degrees(inc), ang), sc=(0.35, 1.1, 2.3)))
    return A

def a15_cuadro():
    """Marco torcido con lienzo. Pivote: espalda contra el muro (y=0), centro del lienzo."""
    A = Asset("15_Cuadro")
    W, H, T = 0.62, 0.82, 0.07
    A.add(box(W + 0.06, 0.02, H + 0.06), NEGRO, M((0, -0.01, -(H + 0.06) / 2)))                  # fondo
    for z in (-(H / 2) - 0.04, H / 2):                                                       # travesaños
        A.add(box(W + 0.16, T, 0.08, 0.012), MAD_OSC, M((0, -T / 2, z - 0.0)))
    for x in (-(W / 2) - 0.04, W / 2 + 0.04):
        A.add(box(0.08, T, H + 0.08, 0.012), MAD_OSC, M((x, -T / 2, -(H + 0.08) / 2)))
    for x in (-(W / 2), W / 2):                                                              # filete interior
        A.add(box(0.015, 0.02, H, 0.003), MAD_CLARA, M((x, -T + 0.008, -H / 2)))
    for z in (-H / 2, H / 2 - 0.015):
        A.add(box(W, 0.02, 0.015, 0.003), MAD_CLARA, M((0, -T + 0.008, z)))
    for x in (-(W / 2) - 0.04, W / 2 + 0.04):                                                # adornos de esquina
        for z in (-(H / 2) - 0.02, H / 2 + 0.04):
            A.add(sphere(0.04, 6, 4), MAD_CLARA, M((x, -T, z)))
    A.add(prism([(-0.16, 0), (0.16, 0), (0.0, 0.12)], 0.05, bev=0.006), MAD_OSC, M((0, -0.01, H / 2 + 0.08), (90, 0, 0)))  # copete
    A.add(sphere(0.035, 6, 4), MAD_CLARA, M((0, -0.04, H / 2 + 0.2)))
    A.add(box(W, 0.01, H), LIENZO, M((0, -0.025, -H / 2)))                                   # lienzo
    A.deform(lambda co: Vector((co.x * math.cos(0.05) - co.z * math.sin(0.05), co.y, co.x * math.sin(0.05) + co.z * math.cos(0.05))))  # torcido
    return A


# ================================================================== VENTANAS (16 y 17)
# Pivote: centro del borde INFERIOR del vano, sobre la cara interior del muro (y=0).
# Frente (-Y) mira hacia la habitación; +Y entra en el muro (grosor D).
def cortina_tela(A, x_ext, x_in_arr, z_top, z_bot, z_amarre, lado, pliegues=6, nx=14, nz=9, prof=0.07, y0=-0.12):
    """Cortina de terciopelo con pliegues, recogida con amarre y borde inferior rasgado.
    x_ext: borde pegado al marco. x_in_arr: borde interior arriba. lado: -1 izquierda, +1 derecha."""
    bm = bmesh.new()
    filas = []
    for j in range(nz + 1):
        v = j / nz                                # 0 abajo, 1 arriba
        z = z_bot + (z_top - z_bot) * v
        # ancho: amplio arriba, recogido en el amarre, se abre abajo
        ta = (z - z_amarre) / max(1e-3, (z_top - z_amarre))
        tb = (z_amarre - z) / max(1e-3, (z_amarre - z_bot))
        if z >= z_amarre:
            ancho = 0.32 + 0.68 * (ta ** 1.4)
        else:
            ancho = 0.32 + 0.5 * (tb ** 0.8)
        x_in = x_ext + (x_in_arr - x_ext) * ancho
        fila = []
        for i in range(nx + 1):
            u = i / nx
            x = x_ext + (x_in - x_ext) * u
            amp = prof * (0.55 + 0.45 * abs(math.sin(v * math.pi * 0.5 + 0.3))) * (0.55 if abs(z - z_amarre) < 0.15 else 1.0)
            y = y0 - amp * (0.5 + 0.5 * math.sin(u * math.pi * pliegues))
            zz = z
            if j == 0:                            # dobladillo rasgado
                zz += 0.07 * (math.sin(u * 23.0) * 0.6 + (0.4 if i % 3 == 0 else -0.2))
            fila.append(bm.verts.new((x, y, zz)))
        filas.append(fila)
    for j in range(nz):
        for i in range(nx):
            a, b, c, d = filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i]
            f = bm.faces.new((a, b, c, d) if lado < 0 else (a, d, c, b))
    bm.normal_update()
    def col(f):
        # pliegues sombreados en dos tonos (look cel-shading)
        cx = f.calc_center_median().x
        u = (cx - x_ext) / ((x_in_arr - x_ext) or 1)
        return MARRON if (math.sin(abs(u) * math.pi * pliegues) < -0.25) else MAD_OSC
    # orientar al frente (-Y)
    for f in bm.faces:
        if f.normal.y > 0: f.normal_flip()
    A.add(bm, 0, None, colorize=col)

def amarre(A, x, z, r):
    A.add(torus(r, 0.022, 8, 3), MAD_CLARA, M((x, -0.13, z), (90, 0, 0), sc=(1, 0.55, 1)))
    A.add(cyl(0.03, 0.07, 6, r2=0.012), HUESO, M((x + 0.02, -0.17, z - 0.17)))          # borla
    A.add(sphere(0.035, 6, 4), HUESO, M((x + 0.02, -0.17, z - 0.19)))
    A.add(cyl(0.006, 0.12, 3), MAD_CLARA, M((x + 0.01, -0.16, z - 0.12), (0, 10, 0)))

def barra_cortina(A, W, z, y=-0.14):
    L = W + 0.75
    A.add(cyl(0.022, L, 8), NEGRO, M((-L / 2, y, z), (0, 90, 0)))
    for s in (-1, 1):
        A.add(sphere(0.045, 8, 6), MAD_CLARA, M((s * L / 2, y, z)))
        A.add(cyl(0.03, 0.12, 6, r2=0.0), MAD_CLARA, M((s * (L / 2 + 0.03), y, z), (0, s * 90, 0)))   # punta de lanza
        A.add(box(0.04, 0.16, 0.05), MAD_OSC, M((s * (W / 2 + 0.26), y / 2, z - 0.025)))         # soporte

def cenefa(A, W, z_top, caida, n, y=-0.16, flecos=True):
    """Cenefa con ondas (festones) y borlas en las uniones."""
    paso = W / n
    for k in range(n):
        xa = -W / 2 + k * paso
        bm = bmesh.new(); arr = []; abj = []
        seg = 4
        for i in range(seg + 1):
            t = i / seg; x = xa + paso * t
            sag = caida * math.sin(math.pi * t)
            yy = y - 0.03 * math.sin(math.pi * t)
            arr.append(bm.verts.new((x, y, z_top)))
            abj.append(bm.verts.new((x, yy, z_top - 0.12 - sag)))
        for i in range(seg):
            bm.faces.new((abj[i], abj[i + 1], arr[i + 1], arr[i]))
        bm.normal_update()
        for f in bm.faces:
            if f.normal.y > 0: f.normal_flip()
        A.add(bm, MEDIO)
        # ribete claro del festón
        for i in range(seg):
            t0, t1 = i / seg, (i + 1) / seg
            x0, x1 = xa + paso * t0, xa + paso * t1
            z0 = z_top - 0.12 - caida * math.sin(math.pi * t0); z1 = z_top - 0.12 - caida * math.sin(math.pi * t1)
            ln = math.hypot(x1 - x0, z1 - z0); ang = math.degrees(math.atan2(z1 - z0, x1 - x0))
            A.add(box(ln, 0.012, 0.025), HUESO, M(((x0 + x1) / 2, y - 0.035 * math.sin(math.pi * (t0 + t1) / 2) - 0.004, (z0 + z1) / 2 - 0.0125), (0, -ang, 0)))
        if flecos and k > 0:
            A.add(cyl(0.022, 0.1, 6, r2=0.008), HUESO, M((xa, y - 0.01, z_top - 0.24)))
            A.add(sphere(0.026, 6, 4), HUESO, M((xa, y - 0.01, z_top - 0.25)))

def vano(A, W, H, D, jamba=0.07):
    """Marco dentro del hueco del muro (jambas, dintel y alféizar interior)."""
    for s in (-1, 1):
        A.add(box(jamba, D, H), MAD_OSC, M((s * (W / 2 - jamba / 2), D / 2, 0)))
    A.add(box(W, D, jamba), MAD_OSC, M((0, D / 2, H - jamba)))
    A.add(box(W, D, jamba * 0.6), MAD_CLARA, M((0, D / 2, 0)))

def contramarco(A, W, H, ancho=0.14, saliente=0.06):
    """Moldura en la cara interior del muro, tapa los bordes del vano."""
    for s in (-1, 1):
        A.add(box(ancho, saliente, H + ancho * 0.6, 0.012), MAD_OSC, M((s * (W / 2 + ancho / 2), -saliente / 2, -0.02)))
    A.add(box(W + ancho * 2 + 0.08, saliente + 0.02, ancho + 0.02, 0.015), MAD_OSC, M((0, -(saliente + 0.02) / 2, H)))
    A.add(box(W + ancho * 2 + 0.14, 0.03, 0.035), MAD_CLARA, M((0, -saliente - 0.03, H + ancho - 0.01)))

def vidrio_oscuro(A, W, H, D, n_div, travesano=0.66, grieta=True, telarana=True):
    """SIN fondo: solo parteluces y travesaño. El cristal lo pone la escena (Material_cristal)."""
    yv = D * 0.5
    for k in range(1, n_div):
        x = -W / 2 + W * k / n_div
        A.add(box(0.05, 0.05, H - 0.1), NEGRO, M((x, yv - 0.15, 0.05)))
    A.add(box(W - 0.1, 0.05, 0.05), NEGRO, M((0, yv - 0.15, H * travesano)))
    if telarana: # telaraña en la esquina superior izquierda
        ox, oz = -W / 2 + 0.07, H - 0.07
        for a in (0, -30, -60, -90):
            r = math.radians(a); ln = 0.42
            A.add(box(ln, 0.004, 0.008), CLARO, M((ox + math.cos(r) * ln / 2, 0.06, oz + math.sin(r) * ln / 2), (0, -a, 0)))
        for rr in (0.17, 0.33):
            for a0, a1 in ((0, -30), (-30, -60), (-60, -90)):
                p0 = (ox + rr * math.cos(math.radians(a0)), oz + rr * math.sin(math.radians(a0)))
                p1 = (ox + rr * 0.92 * math.cos(math.radians(a1)), oz + rr * 0.92 * math.sin(math.radians(a1)))
                ln = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); ang = math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
                A.add(box(ln, 0.004, 0.007), CLARO, M(((p0[0] + p1[0]) / 2, 0.06, (p0[1] + p1[1]) / 2), (0, -ang, 0)))
        A.add(sphere(0.03, 6, 4), NEGRO, M((ox + 0.2, 0.05, oz - 0.2)))          # arañita
        for s in (-1, 1):
            A.add(sphere(0.007, 4, 3), GLOW, M((ox + 0.2 + s * 0.01, 0.022, oz - 0.19)))

def a16_ventana_grande(W, H=2.2, D=0.5, piso_bajo=0.62):
    nombre = "16_Ventana_Grande_%03d" % round(W * 100)
    def build():
        A = Asset(nombre)
        n_div = max(2, int(round(W / 1.05)))
        vano(A, W, H, D)
        vidrio_oscuro(A, W, H, D, n_div)
        contramarco(A, W, H)
        # alféizar que sale hacia la habitación + faldón
        A.add(box(W + 0.42, 0.24, 0.07, 0.015), MAD_CLARA, M((0, -0.07, -0.07)))
        A.add(box(W + 0.2, 0.04, 0.16), MAD_OSC, M((0, -0.02, -0.23)))
        for s in (-1, 1):   # ménsulas
            A.add(prism([(0, 0), (0.12, 0), (0, -0.16)], 0.06, bev=0.005), MAD_OSC, M((s * (W / 2 + 0.08) - 0.03, -0.0, -0.07), (90, 0, -90)))
        # barra, cenefa y cortinas hasta el piso
        zb = H + 0.48
        barra_cortina(A, W, zb)
        cenefa(A, W + 0.3, zb + 0.02, 0.12 + 0.02 * n_div, n_div + 1)
        # calaverita al centro de la cenefa
        A.add(sphere(0.07, 8, 5), HUESO, M((0, -0.2, zb - 0.06)))
        A.add(box(0.07, 0.04, 0.04), HUESO, M((0, -0.22, zb - 0.14)))
        for s_ in (-1, 1):
            A.add(sphere(0.017, 4, 3), NEGRO, M((s_ * 0.026, -0.265, zb - 0.05)))
        z_bot = -piso_bajo + 0.05
        for s in (-1, 1):
            x_ext = s * (W / 2 + 0.3)
            x_in = s * (W / 2 - 0.2 * W)
            z_am = H * 0.42
            cortina_tela(A, x_ext, x_in, zb - 0.02, z_bot, z_am, s, pliegues=5 + n_div, nx=8 + 2 * n_div, nz=7)
            amarre(A, s * (W / 2 + 0.3 - 0.11 * W * 0.5) - s * 0.06, z_am, 0.09 + 0.02 * W)
        return A
    build.__name__ = nombre
    return build

def vitral(A, W, H, D, n_pan):
    """SIN fondo: solo el emplomado (rombos y divisiones) delante del cristal de la escena."""
    yv = D * 0.5 - 0.12
    for k in range(n_pan):
        cx = -W / 2 + W * (k + 0.5) / n_pan
        pw = W / n_pan
        rh = (H - 0.2) * 0.42; rw = min(pw * 0.36, rh)
        for (x0, z0), (x1, z1) in (((-rw, 0), (0, rh)), ((0, rh), (rw, 0)), ((rw, 0), (0, -rh)), ((0, -rh), (-rw, 0))):
            ln = math.hypot(x1 - x0, z1 - z0); ang = math.degrees(math.atan2(z1 - z0, x1 - x0))
            A.add(box(ln + 0.02, 0.025, 0.03), NEGRO, M((cx + (x0 + x1) / 2, yv, H / 2 + (z0 + z1) / 2 - 0.015), (0, -ang, 0)))
        A.add(sphere(0.03, 6, 4), MAD_CLARA, M((cx, yv - 0.01, H / 2)))      # botón al centro del rombo
        if k > 0:
            A.add(box(0.05, 0.05, H - 0.1), NEGRO, M((-W / 2 + W * k / n_pan, yv, 0.05)))

def a17_ventana_alargada(W, H=1.1, D=0.5):
    nombre = "17_Ventana_Alargada_%03d" % round(W * 100)
    def build():
        A = Asset(nombre)
        n_pan = max(3, int(round(W / 0.75)))
        vano(A, W, H, D, jamba=0.06)
        vidrio_oscuro(A, W, H, D, max(3, int(round(W / 1.05))), telarana=False)   # misma estructura que la grande
        contramarco(A, W, H, ancho=0.11, saliente=0.05)
        A.add(box(W + 0.3, 0.16, 0.05, 0.012), MAD_CLARA, M((0, -0.05, -0.05)))          # repisa
        # barra y cenefa de flecos; cortinillas cortas recogidas arriba
        zb = H + 0.3
        barra_cortina(A, W, zb, y=-0.12)
        cenefa(A, W + 0.2, zb + 0.02, 0.08, n_pan, y=-0.14)
        for s in (-1, 1):
            x_ext = s * (W / 2 + 0.22)
            x_in = s * (W / 2 - 0.13 * W)
            z_am = H * 0.45
            cortina_tela(A, x_ext, x_in, zb - 0.02, -0.25, z_am, s, pliegues=4 + n_pan // 2, nx=6 + n_pan, nz=5, prof=0.05, y0=-0.1)
            amarre(A, s * (W / 2 + 0.22 - 0.05 * W) - s * 0.03, z_am, 0.07 + 0.012 * W)
        return A
    build.__name__ = nombre
    return build

VENTANAS = [a16_ventana_grande(w) for w in (3.10, 4.20, 5.05, 5.40)] + \
           [a17_ventana_alargada(w) for w in (3.75, 4.25)]

BUILDERS = [a01_horno, a02_mesa_necropsia, a03_camara_morgue, a04_ataud, a05_banca,
            a06_candelabro, a07_corona, a08_banco_carpintero, a09_urna, a10_reloj,
            a11_lampara_colgante, a12_lampara_pasillo, a13_planta_marchita, a14_planta_helecho, a15_cuadro] + VENTANAS

# ================================================================== construir
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def main():
    reset_scene()
    pal, emi = build_palette_images()
    pal.filepath_raw = os.path.join(OUT, "T_Terror_Paleta.png"); pal.file_format = 'PNG'; pal.save()
    emi.filepath_raw = os.path.join(OUT, "T_Terror_Emision.png"); emi.file_format = 'PNG'; emi.save()
    mat = build_material(pal, emi)
    coll = bpy.context.scene.collection
    objs = []
    for i, b in enumerate(BUILDERS):
        ob = b().finish(mat, coll)
        objs.append(ob)
    return objs, mat

def export_all(out):
    """Genera: 1 .blend por asset, 1 .blend con todos, 1 FBX por asset (listo para Unity)."""
    blend_dir = os.path.join(out, "Blender~"); fbx_dir = os.path.join(out, "FBX"); tex_dir = os.path.join(out, "Texturas")
    for d in (blend_dir, fbx_dir, tex_dir): os.makedirs(d, exist_ok=True)
    names = [b.__name__ for b in BUILDERS]
    for idx in range(len(BUILDERS)):
        objs, mat = main()
        keep = objs[idx]
        for o in objs:
            if o is not keep: bpy.data.objects.remove(o, do_unlink=True)
        for me in list(bpy.data.meshes):
            if me.users == 0: bpy.data.meshes.remove(me)
        for o in bpy.context.scene.objects: o.select_set(False)
        keep.select_set(True); bpy.context.view_layer.objects.active = keep
        bpy.ops.export_scene.fbx(filepath=os.path.join(fbx_dir, keep.name + ".fbx"), use_selection=True,
            object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
            bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=True,
            add_leaf_bones=False, path_mode='STRIP', embed_textures=False, use_custom_props=False)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, keep.name + ".blend"), compress=True)
    # archivo con todos, ordenados por piso
    objs, mat = main()
    for i, o in enumerate(objs):
        o.location = ((i % 5) * 3.2, (i // 5) * 3.5, 1.6 if o.name.startswith('11_') else (1.6 if o.name.startswith(('12_', '15_')) else 0))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, "Funeraria_Todos_los_Assets.blend"), compress=True)
    import shutil
    for t in ("T_Terror_Paleta.png", "T_Terror_Emision.png"):
        shutil.move(os.path.join(out, t), os.path.join(tex_dir, t))

if __name__ == "__main__":
    if "--export" in sys.argv:
        export_all(OUT); print("EXPORT OK"); raise SystemExit
    objs, mat = main()
    print("OK", [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in objs])
