"""Basic shapes for the characters (Blender, no window). Taken from the owner's other game. Figures face -Y, feet on z = 0."""
import bpy, math, random
from mathutils import Vector as V, Matrix, noise
PI = math.pi
COLL = None
MATS = {}
XF = Matrix.Identity(4)      # where the figure stands
TAG = "skin"                 # what the next shapes hang on, see weights() in export.py


# ---------- materials
def mat(name, col=(.5, .5, .5), rough=.6, metal=0., sheen=0., bump=0., scale=300., sss=0., emit=0., coat=0.):
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    b.inputs["Sheen Weight"].default_value = sheen; b.inputs["Sheen Roughness"].default_value = .35
    if sheen: b.inputs["Sheen Tint"].default_value = (*[min(1, c * 2.2 + .08) for c in col], 1)
    b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = .12
    if sss:
        b.inputs["Subsurface Weight"].default_value = sss; b.inputs["Subsurface Radius"].default_value = (1, .35, .2); b.inputs["Subsurface Scale"].default_value = .008
    if emit: b.inputs["Emission Color"].default_value = (*col, 1); b.inputs["Emission Strength"].default_value = emit
    if bump:
        co = nt.nodes.new("ShaderNodeTexCoord"); n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = 3
        bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = bump; bp.inputs["Distance"].default_value = .002
        nt.links.new(co.outputs["Object"], n.inputs["Vector"]); nt.links.new(n.outputs["Fac"], bp.inputs["Height"]); nt.links.new(bp.outputs[0], b.inputs["Normal"])
    MATS[name] = m; return m


def cloth(name, col, sheen=.25): return mat(name, col, .85, sheen=sheen, bump=.35, scale=500)
def velvet(name, col): return mat(name, col, .75, sheen=.9, bump=.15, scale=250)
def brass(): return mat("brass", (.72, .46, .16), .27, 1., bump=.05, scale=60)
def gold(): return mat("gold", (.85, .58, .22), .3, 1.)
# ---------- meshes
def obj(name, verts, faces, m, sub=1, solid=0., wrinkle=0., wscale=.09, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.validate(); me.update()
    o = bpy.data.objects.new(name, me); COLL.objects.link(o); o.matrix_world = XF; o["tag"] = TAG
    if m: me.materials.append(m)
    if smooth:
        for p in me.polygons: p.use_smooth = True
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    if wrinkle:
        s0 = o.modifiers.new("s0", 'SUBSURF'); s0.levels = s0.render_levels = 1
        t = bpy.data.textures.get("wr%g" % wscale) or bpy.data.textures.new("wr%g" % wscale, 'CLOUDS'); t.noise_scale = wscale; t.noise_depth = 2
        d = o.modifiers.new("w", 'DISPLACE'); d.texture = t; d.strength = wrinkle; d.mid_level = .5; d.texture_coords = 'LOCAL'
    if solid: s = o.modifiers.new("sol", 'SOLIDIFY'); s.thickness = solid; s.offset = 0
    if sub: s = o.modifiers.new("s", 'SUBSURF'); s.levels = s.render_levels = sub
    return o


def grid(name, rows, m, close=True, caps=True, **k):
    n = len(rows[0]); vs = [p for r in rows for p in r]; fs = []
    for i in range(len(rows) - 1):
        for j in range(n if close else n - 1):
            a, b = i * n + j, i * n + (j + 1) % n
            fs.append((a, b, b + n, a + n))
    if caps and close:
        for i, base in ((0, 0), (len(rows) - 1, (len(rows) - 1) * n)):
            c = sum((V(p) for p in rows[i]), V()) / n; vs.append(c); ci = len(vs) - 1
            for j in range(n): fs.append((base + j, base + (j + 1) % n, ci))
    return obj(name, vs, fs, m, **k)


def smooth_table(t, z):
    """t: rows (z, a, b, ...) sorted by z; smooth interpolation (Catmull-Rom)."""
    if z <= t[0][0]: return t[0][1:]
    if z >= t[-1][0]: return t[-1][1:]
    for i in range(len(t) - 1):
        if t[i][0] <= z <= t[i + 1][0]: break
    p0, p1, p2, p3 = t[max(i - 1, 0)], t[i], t[i + 1], t[min(i + 2, len(t) - 1)]
    u = (z - p1[0]) / (p2[0] - p1[0]); out = []
    for k in range(1, len(p1)):
        h = p2[0] - p1[0]
        m1 = (p2[k] - p0[k]) / max(p2[0] - p0[0], 1e-6) * h; m2 = (p3[k] - p1[k]) / max(p3[0] - p1[0], 1e-6) * h
        out.append((2*u**3 - 3*u*u + 1) * p1[k] + (u**3 - 2*u*u + u) * m1 + (-2*u**3 + 3*u*u) * p2[k] + (u**3 - u*u) * m2)
    return out


def spline(pts, n):
    pts = [V(p) for p in pts]; out = []
    for i in range(n + 1):
        t = i / n * (len(pts) - 1); k = min(int(t), len(pts) - 2); u = t - k
        p0, p1, p2, p3 = pts[max(k-1, 0)], pts[k], pts[k+1], pts[min(k+2, len(pts)-1)]
        out.append(.5 * (2*p1 + (p2-p0)*u + (2*p0-5*p1+4*p2-p3)*u*u + (3*p1-p0-3*p2+p3)*u**3))
    return out


def tube(name, pts, rad, m, n=12, seg=None, flat=1., ref=V((0, 1, 0)), sm=True, folds=0., **k):
    """round limb through pts; rad: list of radii along it; flat: thickness along ref"""
    seg = seg or max(6, 5 * (len(pts) - 1))
    P = spline(pts, seg) if sm else [V(p) for p in pts]
    if not sm: seg = len(pts) - 1
    rows = []
    for i, p in enumerate(P):
        d = (P[min(i+1, seg)] - P[max(i-1, 0)]).normalized()
        a = d.cross(ref); a = a.normalized() if a.length > 1e-3 else V((1, 0, 0)); b = a.cross(d).normalized()
        t = i / seg * (len(rad) - 1); q = min(int(t), len(rad) - 2); r = rad[q] + (rad[q+1] - rad[q]) * (t - q)
        rows.append([p + a * math.cos(2*PI*j/n) * r + b * math.sin(2*PI*j/n) * r * flat for j in range(n)])
    return grid(name, rows, m, **k)


def lathe(name, base, axis, prof, m, n=32, sx=1., sy=1., side=None, **k):
    """prof: (distance along axis, radius)"""
    axis = V(axis).normalized(); base = V(base)
    a = side or (V((1, 0, 0)) if abs(axis.x) < .9 else V((0, 1, 0))); a = V(a); a = (a - axis * a.dot(axis)).normalized(); b = axis.cross(a)
    rows = [[base + axis * h + a * math.cos(2*PI*j/n) * max(r, 1e-4) * sx + b * math.sin(2*PI*j/n) * max(r, 1e-4) * sy for j in range(n)] for h, r in prof]
    return grid(name, rows, m, **k)


def ball(name, c, r, m, s=(1, 1, 1), n=16, **k):
    c = V(c); rows = []
    for i in range(1, n // 2):
        f = PI * i / (n // 2)
        rows.append([c + V((math.sin(f) * math.cos(2*PI*j/n) * s[0], math.sin(f) * math.sin(2*PI*j/n) * s[1], math.cos(f) * s[2])) * r for j in range(n)])
    return grid(name, rows, m, **k)


# ---------- the body
TORSO = [(.80, .118, .074, .0), (.86, .150, .098, .0), (.92, .166, .120, .0), (1.00, .160, .114, .0), (1.10, .143, .104, -.002), (1.20, .152, .112, -.006), (1.30, .172, .124, -.008),
         (1.38, .182, .122, -.002), (1.44, .172, .102, .008), (1.475, .125, .080, .014), (1.505, .072, .064, .014), (1.55, .056, .058, .008)]


def P(theta, z, off=0., table=TORSO, fold=0., nf=9, ph=0., p=2.3):
    rx, ry, cy = smooth_table(table, z); rx += off; ry += off
    c, s = math.cos(theta), math.sin(theta)
    k = (abs(c) ** p + abs(s) ** p) ** (-1 / p) * (1 + fold * (math.sin(nf * theta + ph) + .4 * math.sin(nf * 1.7 * theta + 2 * ph)))
    return V((rx * s * k, cy - ry * c * k, z))


def wrap(name, z0, z1, edge, m, off=0., rows=22, cols=40, table=TORSO, fold=lambda z: 0., nf=9, ph=0., shift=None, p=2.3, **k):
    """cloth round the body, open in front between -edge(z) and edge(z)"""
    R = []
    for i in range(rows + 1):
        r = []
        for j in range(cols + 1):
            u = j / cols
            z = z0 + (z1 - z0) * i / rows
            e = edge(z); th = e + (2 * PI - 2 * e) * u
            zz = z + (shift(th, i / rows) if shift else 0)
            r.append(P(th, zz, off(z) if callable(off) else off, table, fold(z), nf, ph, p))
        R.append(r)
    return grid(name, R, m, close=False, **k)


def body(m, z0=.86, z1=1.55, off=0., name="body", **k):
    rows = [[P(2*PI*j/36, z0 + (z1 - z0) * i / 24, off) for j in range(36)] for i in range(25)]
    return grid(name, rows, m, **k)


def lin(pts):
    def f(z):
        if z <= pts[0][0]: return pts[0][1]
        for (a, x), (b, y) in zip(pts, pts[1:]):
            if z <= b: u = (z - a) / (b - a); u = u * u * (3 - 2 * u); return x + (y - x) * u
        return pts[-1][1]
    return f
