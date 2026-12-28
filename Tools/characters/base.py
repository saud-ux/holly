"""Shapes that both themes of the crew share: soft melted bodies, hands, heads, faces and hair."""
import bpy, bmesh, math, random
import kit
from kit import V, PI, Matrix, grid, tube, lathe, ball, obj, spline, lin, wrap
from mathutils.bvhtree import BVHTree

def srgb(c): return tuple((x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4) for x in c)
PALETTE = dict(red=(.88, .26, .22), blue=(.12, .51, .82), yellow=(.95, .72, .14), green=(.16, .69, .34), orange=(.94, .43, .13), purple=(.56, .28, .82), pink=(.92, .45, .65), cyan=(.15, .78, .85),
               lime=(.58, .84, .20), navy=(.16, .26, .52), cream=(.91, .88, .80), mocha=(.46, .31, .22), slate=(.44, .50, .56), maroon=(.58, .14, .22), teal=(.11, .58, .56), peach=(.95, .62, .46))
SKIN = dict(light=(.95, .77, .66), tan=(.86, .66, .52), olive=(.78, .57, .42), brown=(.55, .36, .25), dark=(.40, .25, .17))
HAIR = dict(black=(.10, .085, .09), brown=(.36, .21, .13), dark=(.19, .12, .09), plum=(.17, .11, .19), blond=(.80, .60, .32), ginger=(.66, .31, .14), grey=(.62, .62, .64))

def paint(name, c, rough=.8, sheen=0., bump=0., scale=350., sss=0., metal=0., coat=0., emit=0.):
    return kit.mat(name, srgb(c), rough, metal=metal, sheen=sheen, bump=bump, scale=scale, sss=sss, coat=coat, emit=emit)
def tag(t): kit.TAG = t
def cloth(name, c): return paint(name, c, .82, sheen=.12, bump=.22, scale=420)
def shade(c, k): return tuple(max(0, min(1, x * k)) for x in c)
def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))

def fresh():
    bpy.context.view_layer.update(); return bpy.context.evaluated_depsgraph_get()

def freeze(o):
    me = bpy.data.meshes.new_from_object(o.evaluated_get(fresh())); m = o.data.materials[0] if o.data.materials else None
    o.modifiers.clear(); o.data = me
    if m and not me.materials: me.materials.append(m)
    for p in me.polygons: p.use_smooth = True
    return o

def melt(name, objs, m, vox=.004, smooth=6, fac=.5, wrinkle=0., wscale=.10):
    """several closed shapes become one soft one, like clay pressed together"""
    dg = fresh(); bm = bmesh.new()
    for o in objs:
        e = o.evaluated_get(dg); me = e.to_mesh(); bm.from_mesh(me); e.to_mesh_clear()
    for o in objs: bpy.data.objects.remove(o)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.clear(); me.materials.append(m)
    o = bpy.data.objects.new(name, me); kit.COLL.objects.link(o); o.matrix_world = kit.XF; o["tag"] = kit.TAG
    r = o.modifiers.new("r", 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = vox; r.use_smooth_shade = True
    if wrinkle:
        key = "wr%g" % wscale; t = bpy.data.textures.get(key) or bpy.data.textures.new(key, 'CLOUDS'); t.noise_scale = wscale; t.noise_depth = 1
        d = o.modifiers.new("w", 'DISPLACE'); d.texture = t; d.strength = wrinkle; d.mid_level = .5; d.texture_coords = 'LOCAL'
    if smooth: s = o.modifiers.new("s", 'SMOOTH'); s.factor = fac; s.iterations = smooth
    freeze(o)
    if not o.data.materials: o.data.materials.append(m)
    else: o.data.materials[0] = m
    for p in o.data.polygons: p.material_index = 0
    return o

class Surf:
    """finds the skin of a finished shape, so that things can be laid on it"""
    def __init__(s, *objs): dg = fresh(); s.t = [BVHTree.FromObject(o, dg) for o in objs]
    def ray(s, a, d, off=0., miss=None):
        best = None
        for t in s.t:
            h = t.ray_cast(V(a), V(d).normalized())
            if h[0] is not None and (best is None or h[3] < best[3]): best = h
        if best is None: return V(miss) if miss is not None else None
        n = best[1]; n = -n if n.dot(V(d)) > 0 else n
        return best[0] + n * off
    def front(s, x, z, off=0.): return s.ray((x, -2, z), (0, 1, 0), off)
    def back(s, x, z, off=0.): return s.ray((x, 2, z), (0, -1, 0), off)
    def at(s, c, d, off=0.): c = V(c); d = V(d).normalized(); return s.ray(c + d * 1.2, -d, off)

def capsule(a, b, ra, rb, n=14):
    a, b = V(a), V(b); d = b - a; L = max(d.length, 1e-5); pr = []
    for i in range(1, 6): f = PI / 2 * i / 6; pr.append((-ra * math.cos(f), ra * math.sin(f)))
    pr += [(0, ra), (L, rb)]
    for i in range(1, 6): f = PI / 2 * i / 6; pr.append((L + rb * math.sin(f), rb * math.cos(f)))
    return lathe("cap", a, d, pr, None, n=n, sub=0)

def egg(c, r, n=24, rot=None):
    c = V(c); rows = []
    for i in range(1, n // 2):
        f = PI * i / (n // 2); row = []
        for j in range(n):
            p = V((math.sin(f) * math.cos(2*PI*j/n) * r[0], math.sin(f) * math.sin(2*PI*j/n) * r[1], math.cos(f) * r[2])); row.append(c + (rot @ p if rot else p))
        rows.append(row)
    return grid("egg", rows, None, sub=0)

def rbox(c, s, m, bev=.006, rot=None, name="box"):
    c = V(c); hs = [x / 2 for x in s]; R = rot or Matrix.Identity(3)
    vs = [c + R @ V((x * hs[0], y * hs[1], z * hs[2])) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    o = obj(name, vs, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, sub=0, smooth=True)
    b = o.modifiers.new("b", 'BEVEL'); b.width = min(bev, min(hs) * .95); b.segments = 4; w = o.modifiers.new("n", 'WEIGHTED_NORMAL'); w.keep_sharp = False; return o

def patch(sf, outline, m, off=.001, rings=3, centre=None, name="patch"):
    """a flat picture laid on the face: outline is a closed list of (x, z)"""
    n = len(outline); cx, cz = centre or (sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n)
    vs = [sf.front(cx, cz, off)]; fs = []
    for r in range(1, rings + 1):
        for x, z in outline: vs.append(sf.front(cx + (x - cx) * r / rings, cz + (z - cz) * r / rings, off))
    if any(v is None for v in vs): return None
    for j in range(n): fs.append((0, 1 + j, 1 + (j + 1) % n))
    for r in range(rings - 1):
        for j in range(n): a = 1 + r * n; fs.append((a + j, a + n + j, a + n + (j + 1) % n, a + (j + 1) % n))
    keep = kit.TAG; tag("decal"); o = obj(name, vs, fs, m, sub=0); tag(keep)
    return o

def inside(outline, cx, cz, r, n=24, k=1.):
    """a circle cut off where the outline ends"""
    out = []
    for j in range(n):
        a = 2*PI*j/n; dx, dz = math.cos(a), math.sin(a) * k; best = r
        for (x1, z1), (x2, z2) in zip(outline, outline[1:] + outline[:1]):
            ex, ez = x2 - x1, z2 - z1; det = dx * -ez + ex * dz
            if abs(det) < 1e-12: continue
            t = ((x1 - cx) * -ez + ex * (z1 - cz)) / det; u = (dx * (z1 - cz) - dz * (x1 - cx)) / det
            if t > 0 and -1e-6 <= u <= 1 + 1e-6: best = min(best, t)
        out.append((cx + dx * best, cz + dz * best))
    return out

def line_on(sf, pts, rad, m, off=.0005, seg=14, flat=1., n=6, name="line"):
    P = spline([(p[0], 0, p[1]) for p in pts], seg); Q = [sf.front(p.x, p.z, off) for p in P]
    if any(q is None for q in Q): return None
    keep = kit.TAG; tag("decal" if keep == "head" else keep); o = tube(name, Q, rad, m, n=n, sm=False, flat=flat, ref=V((0, -1, 0)), sub=0); tag(keep); return o

def ik(s, t, la, lb, pole):
    s, t = V(s), V(t); d = t - s; L = min(d.length, (la + lb) * .999); d.normalize(); t = s + d * L
    a = (la * la + L * L - lb * lb) / (2 * L); h = math.sqrt(max(la * la - a * a, 0)); p = V(pole); p = (p - d * p.dot(d)).normalized()
    return s + d * a + p * h, t

def hand(w, d, side, m, k=1., curl=.35, spread=1., fat=1., fingers=4, thumb=.7, vox=.0035, sd=-1):
    """w wrist, d towards the fingers, side towards the thumb; the fingers bend towards side x d"""
    w = V(w); d = V(d).normalized(); s = V(side); s = (s - d * s.dot(d)).normalized(); n = d.cross(s) * (1 if sd < 0 else -1); q = []
    r = .0098 * k * fat; q.append(capsule(w - d * .02 * k, w + d * .02 * k, .023 * k, .026 * k))
    for o in ((-.018, -.006, .008, .020) if fingers == 4 else (-.016, .002, .018)): q.append(capsule(w + d * .018 * k + s * o * k, w + d * .072 * k + s * o * 1.35 * k, .017 * k, .0135 * k * min(fat, 1.2)))
    offs = ((.030, .94), (.010, 1.05), (-.010, 1.), (-.029, .8)) if fingers == 4 else ((.027, .95), (.0, 1.04), (-.027, .88))
    for i, (o, ln) in enumerate(offs):
        p = w + d * .080 * k + s * o * k; dd = (d + s * o * 2.4 * spread).normalized(); a = 0
        for L in (.034, .025, .020):
            a += curl * (1 + .10 * i); v = dd * math.cos(a) - n * math.sin(a); p2 = p + v * L * ln * k; q.append(capsule(p, p2, r, r * .95, n=10)); p = p2
    p = w + d * .024 * k + s * .020 * k; t1 = (d * .7 + s * .75 - n * .3 * thumb).normalized(); t2 = (d + s * .12 - n * thumb).normalized()
    q += [capsule(p, p + t1 * .038 * k, .0155 * k, .0125 * k * fat, n=10), capsule(p + t1 * .038 * k, p + (t1 * .038 + t2 * .034) * k, .0122 * k * fat, .0098 * k * fat, n=10)]
    return melt("hand", q, m, vox * max(k, .8), 5)

# ---------- the heads
class Head:
    def __init__(s, c, W, D, H, skin, jaw=.74, nose=1., cheeks=1., ears=1., chin=0., neck=None, long=1.):
        s.c, s.W, s.D, s.H = V(c), W, D, H; c = s.c; s.skin = skin
        q = [egg(c + V((0, .02 * D, .12 * H)), (W, D, .88 * H)), egg(c + V((0, -.12 * D, -.42 * H * long)), (W * jaw, D * .74, .56 * H * long)), egg(c + V((0, -.42 * D, -.80 * H * long)), (W * (.30 + chin), D * .36, .18 * H))]
        for x in (-1, 1):
            q.append(egg(c + V((x * .36 * W, -.40 * D, -.28 * H)), (.50 * W * cheeks, .46 * D, .46 * H))) if cheeks else None
            if ears: q += [egg(c + V((x * 1.02 * W, .10 * D, -.06 * H)), (.10 * W, .20 * D * ears, .22 * H * ears), rot=Matrix.Rotation(x * .35, 3, 'Z')), egg(c + V((x * 1.08 * W, .17 * D, -.03 * H)), (.07 * W, .17 * D * ears, .21 * H * ears), rot=Matrix.Rotation(x * .45, 3, 'Z'))]
        if nose: q += [egg(c + V((0, -1.00 * D, -.17 * H)), (.115 * W * nose, .17 * D * nose, .085 * H * nose)), capsule(c + V((0, -.93 * D, .10 * H)), c + V((0, -1.00 * D, -.13 * H)), .050 * W * nose, .085 * W * nose)] + [egg(c + V((x * .11 * W * nose, -.96 * D, -.20 * H)), (.065 * W * nose, .10 * D, .05 * H * nose)) for x in (-1, 1)]
        if neck: q.append(capsule(c + V((0, .10 * D, -.55 * H)), V((0, .012, neck[0])), neck[1] * .96, neck[1]))
        q = [o for o in q if o]; tag("neck"); s.o = melt("head", q, skin, max(.0030, W * .026), 16); s.sf = Surf(s.o); tag("head")
    def p(s, x, z): return s.c.x + x * s.W, s.c.z + z * s.H
    def cr(s, th, el, r=1.):
        """a point over the skull: th round it (0 front, 90 the figure's left), el up from the middle, degrees"""
        th, el = math.radians(th), math.radians(el); return s.c + V((s.W * r * math.sin(th) * math.cos(el), .02 * s.D - s.D * r * math.cos(th) * math.cos(el), .12 * s.H + .88 * s.H * r * math.sin(el)))
    def side(s, th, z, r=1.): th = math.radians(th); return s.c + V((s.W * r * math.sin(th), .02 * s.D - s.D * r * math.cos(th), z * s.H))

    # the picture on the face
    def eyes(s, kind, iris=(.30, .18, .10), x=.38, z=.03, w=.20, hu=.17, hl=.12, tilt=.0, lash=None, lashw=1., look=(0, 0), lid=None):
        W, H = s.W, s.H; white = paint("eyewhite", (.97, .97, .96), .25); black = paint("eyeblack", (.035, .03, .035), .18, coat=.6); shine = paint("eyeshine", (1, 1, 1), .2, emit=.5)
        for sd in (-1, 1):
            cx, cz = s.p(sd * x, z)
            if kind == "dot":
                patch(s.sf, [(cx + math.cos(a) * w * W, cz + math.sin(a) * hu * H) for a in [2*PI*j/28 for j in range(28)]], black, .0012 + .006 * W)
                patch(s.sf, [(cx + (.28 + .34 * math.cos(a)) * w * W, cz + (.42 + .27 * math.sin(a)) * hu * H) for a in [2*PI*j/14 for j in range(14)]], shine, .0030 + .014 * W, rings=3)
                patch(s.sf, [(cx + (-.35 + .15 * math.cos(a)) * w * W, cz + (-.45 + .12 * math.sin(a)) * hu * H) for a in [2*PI*j/12 for j in range(12)]], shine, .0030 + .014 * W, rings=2)
                continue
            out = []
            for j in range(32):
                a = 2*PI*j/32; ca, sa = math.cos(a), math.sin(a); out.append((cx + ca * w * W, cz + sa * (hu if sa > 0 else hl) * H * (1 - .10 * abs(ca) ** 3) + tilt * sd * ca * w * H))
            patch(s.sf, out, white, .0008, rings=4)
            ix, iz = cx + look[0] * W - sd * .012 * W, cz + look[1] * H + .012 * H; R = .80 * w * W if kind == "human" else .66 * w * W
            if kind == "human":
                patch(s.sf, inside(out, ix, iz, R * 1.0), paint("irisring%g" % iris[0], shade(iris, .45), .2, coat=.6), .0018, rings=2, centre=(ix, iz)); patch(s.sf, inside(out, ix, iz, R * .84), paint("iris%g" % iris[0], iris, .2, coat=.6), .0028, rings=2, centre=(ix, iz))
                patch(s.sf, inside(out, ix, iz, R * .50), black, .0038, centre=(ix, iz), rings=1)
            else: patch(s.sf, inside(out, ix, iz, R), black, .0022, rings=2, centre=(ix, iz))
            patch(s.sf, inside(out, ix + .30 * R, iz + .36 * R, R * .24, n=12), shine, .0050, rings=1)
            up = sorted([p for p in out if p[1] > cz + tilt * sd * (p[0] - cx) - .004 * H], key=lambda p: p[0] * sd)
            up = up[::max(1, len(up) // 7)] + [up[-1]]
            if lashw > 1.3: up.append((up[-1][0] + sd * .05 * W, up[-1][1] + .030 * H))
            line_on(s.sf, up, [.004 * W, .024 * W * lashw, .030 * W * lashw, .010 * W], lash or black, .0030, seg=14, flat=.5, name="lash")
            if lid:  # the fold over the eye
                line_on(s.sf, [(p[0], p[1] + .045 * H) for p in up[1:9]], [.002 * W, .010 * W, .002 * W], lid, .0002, seg=20, flat=.5)
    def brows(s, m, x0=.16, x1=.60, z=.30, arch=.06, k=1., slope=0.):
        for sd in (-1, 1):
            pts = [s.p(sd * (x0 + (x1 - x0) * t), z + arch * math.sin(PI * min(1, t * .75 + .1)) - .05 * t * t + slope * t) for t in (0, .33, .66, 1)]; W = s.W
            line_on(s.sf, pts, [.026 * W * k, .042 * W * k, .036 * W * k, .010 * W * k], m, .001, flat=.55, name="brow")
    def mouth(s, kind, lip, w=.30, z=-.46, up=.07, open_=.10, k=1.):
        W, H = s.W, s.H; n = 14; X = [(-1 + 2 * i / n) for i in range(n + 1)]
        if kind == "grin":
            top = [s.p(w * t, z + up * t * t * .75) for t in X]; bot = [s.p(w * t, z + up * t * t * .75 - open_ * (1 - t * t) ** .8) for t in X]
            out = top + bot[::-1][1:-1]
            patch(s.sf, out, paint("teeth", (.97, .96, .94), .3), .0010, rings=5); line_on(s.sf, top, [.006 * W, .016 * W * k, .006 * W], lip, .0022, flat=.6); line_on(s.sf, bot, [.006 * W, .030 * W * k, .006 * W], lip, .0022, flat=.6)
        elif kind == "smile": line_on(s.sf, [s.p(w * t, z + up * t * t) for t in X], [.007 * W, .020 * W * k, .022 * W * k, .020 * W * k, .007 * W], lip, .0004, flat=.6)
        elif kind == "smirk": line_on(s.sf, [s.p(w * t, z + up * (.15 + .85 * max(0, t)) * t * t) for t in X], [.007 * W, .020 * W * k, .022 * W * k, .007 * W], lip, .0004, flat=.6)
    def blush(s, m, x=.62, z=-.24, r=.13):
        for sd in (-1, 1): cx, cz = s.p(sd * x, z); patch(s.sf, [(cx + math.cos(a) * r * s.W, cz + math.sin(a) * r * .62 * s.W) for a in [2*PI*j/20 for j in range(20)]], m, .0010 + .004 * s.W)
    def glasses(s, m, r=.30, x=.38, z=.02, square=0.):
        W, H, D = s.W, s.H, s.D; y = min(s.sf.front(*s.p(sd * xx, z)).y for sd in (-1, 1) for xx in (x - r * .8, x)) - .035 * W
        for sd in (-1, 1):
            cx, cz = s.p(sd * x, z); pw = 2 + square * 3; ring = []
            for i in range(23): a = 2*PI*i/22; ca, sa = math.cos(a), math.sin(a); q = (abs(ca) ** pw + abs(sa) ** pw) ** (-1 / pw); ring.append(V((cx + ca * q * r * W, y + .10 * W * max(0, ca * sd) ** 2, cz + sa * q * r * W * .92)))
            tube("gl", ring, [.026 * W] * 2, m, n=6, sm=False, sub=0); tube("glt", [V((cx + sd * r * W, y + .10 * W, cz + .05 * W)), s.c + V((sd * 1.05 * W, -.25 * D, z * H + .04 * W)), s.c + V((sd * 1.07 * W, .12 * D, z * H + .02 * W))], [.020 * W] * 2, m, n=8)
        tube("glb", [V((s.c.x - (x - r) * W, y, s.c.z + z * H + .06 * W)), V((s.c.x, y - .03 * W, s.c.z + z * H + .10 * W)), V((s.c.x + (x - r) * W, y, s.c.z + z * H + .06 * W))], [.022 * W] * 2, m, n=8)

    # hair
    def cap(s, line, r0=1.05, r1=1.10, rows=14, cols=56, thick=.05):
        """the hair close to the skull, down to line(th)"""
        R = []
        for i in range(rows + 1):
            t = i / rows; r = []
            for j in range(cols):
                th = 360 * j / cols; th = th if th <= 180 else th - 360; lo = line(abs(th)); r.append(s.cr(th, 89 + (lo - 89) * t, r1 + (r0 - r1) * t ** 1.5))
            R.append(r)
        return grid("hcap", R, None, caps=False, sub=0, solid=thick * s.W * 2)
    def lock(s, pts, rad, flat=.55, n=10, seg=None):
        P = [s.cr(*p) if len(p) == 3 else V(p[0]) for p in pts]; o = (P[len(P) // 2] - s.c); o.normalize()
        return tube("lk", P, [r * s.W for r in rad], None, n=n, flat=flat, ref=o, seg=seg or 5 * (len(P) - 1), sub=0)
    def strand(s, a, z1, r=1.10, rad=(.08, .15, .16, .07), flip=0., top=(12, 78), turn=0., mid=1.12):
        """a long one: from the parting over the skull and straight down to height z1"""
        th = a; P = [s.cr(top[0] + (th - top[0]) * .15, top[1], 1.08), s.cr(top[0] + (th - top[0]) * .72, 52, mid + .02), s.cr(th, 18, mid + .04)]
        for z in (-.25, -.25 + (z1 + .25) * .55, z1): t = (z + .25) / (z1 + .25); P.append(s.side(th + turn * t, z, r + .02 + flip * t * t))
        o = s.side(th, 0, 2) - s.side(th, 0, 1); return tube("st", P, [x * s.W for x in rad], None, n=10, flat=.45, ref=o.normalized(), seg=26, sub=0)

LINE = lin([(0, 31), (35, 28), (58, 16), (74, -8), (84, -14), (92, 14), (118, 10), (135, -22), (180, -34)])      # hairline
LINE_HIGH = lin([(0, 36), (40, 32), (60, 20), (76, 2), (84, -4), (94, 18), (120, 8), (140, -16), (180, -26)])
