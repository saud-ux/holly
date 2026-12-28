"""The two themes of the crew: everyday clothes (0) and the workshop team (1). Sixteen of each, in the order of CrewPalette16."""
from base import *
import base

# ---------- parts all of them share
def sneaker(x, y, turn, lift, up, sole, toe, lace, k=1., pitch=0., tongue=None):
    tag("footR" if x < 0 else "footL"); keep = kit.XF; kit.XF = keep @ Matrix.Translation((x, y, lift)) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(pitch, 4, 'X') @ Matrix.Scale(k, 4)
    o = melt("shoe", [egg((0, .062, .058), (.036, .044, .045)), capsule((0, .035, .075), (0, .030, .100), .040, .041), capsule((0, .02, .070), (0, -.075, .052), .041, .040), egg((0, -.105, .042), (.047, .075, .034)), egg((0, -.03, .036), (.038, .11, .030))], up, .0045, 5)
    W = lambda t: kit.smooth_table([(0, .012), (.03, .028), (.12, .039), (.35, .038), (.55, .044), (.75, .053), (.88, .047), (.97, .026), (1, .010)], t)[0]
    R = []
    for z, g in ((0, -.004), (.004, .001), (.018, .002), (.027, .0005), (.029, -.004)):
        side = [(W(t) + g, .108 - t * .292 - (g if t > .5 else -g)) for t in [i / 22 for i in range(23)]]; R.append([V((w, yy, z)) for w, yy in side] + [V((-w, yy, z)) for w, yy in side[::-1]])
    grid("sole", R, sole, sub=0)
    sf = Surf(o)
    for i in range(4):
        yy = -.028 - .021 * i; q = [sf.ray((xx, yy - abs(xx) * .15, .3), (0, 0, -1), .002) for xx in (-.021, -.011, 0, .011, .021)]
        if all(q): tube("lace", q, [.0040, .0040], lace, n=7, flat=.7, sub=0)
    kit.XF = keep; tag("skin")

def legs(skel, m, r, z0=None, wrinkle=.010, waist=None, name="legs", vox=.006, more=()):
    q = []
    for sd, l in ((-1, skel["rl"]), (1, skel["ll"])):
        h, k, a = map(V, l[:3]); q.append(tube("leg", [h + V((0, 0, .04)), h, h.lerp(k, .5) + V((0, -.006, 0)), k, k.lerp(a, .5) + V((0, .006, 0)), a], r, None, n=20, seg=26, sub=0))
    T = skel["T"]; lo = T[0][0]; w = waist or T[3][0]
    q.append(grid("pel", [[kit.P(2*PI*j/40, lo + (w - lo) * i / 8, .002 - .012 * max(0, (i - 4) / 4), T) for j in range(40)] for i in range(9)], None, sub=0)); q += list(more)
    return melt(name, q, m, vox, 6, wrinkle=wrinkle, wscale=.09)

def tee(skel, m, z0, z1, off=.004):
    T = skel["T"]; return grid("tee", [[kit.P(2*PI*j/48, z0 + (z1 - z0) * i / 24, off, T) for j in range(48)] for i in range(25)], m, sub=1)

def sleeves(skel, r, inn=.10, drop=0., stop=0.):
    q = []
    for sd, (s, e, w, d, t) in skel["arms"]:
        i = V((inn * sd, s.y, s.z + drop)); w2 = w + (e - w).normalized() * stop; q.append(tube("slv", [i, s, s.lerp(e, .5), e, e.lerp(w2, .55), w2], r, None, n=18, seg=26, sub=0))
    return q

def jacket(skel, m, hem, top, edge, off, r, thick=.014, wrinkle=.010, inn=.10, stop=0., more=(), vox=.0055, drop=0.):
    b = wrap("jk", hem, top, edge, None, off, rows=26, cols=64, table=skel["T"], solid=thick, sub=0)
    return melt("jacket", [b] + (sleeves(skel, r, inn, drop, stop) if r else []) + list(more), m, vox, 6, wrinkle=wrinkle, wscale=.075)

def edges(skel, m, hem, top, edge, off, rad=.0035):
    for sd in (-1, 1): tube("zip", [kit.P(sd * (edge(z) - .010), z, off, skel["T"]) for z in [hem + (top - hem) * i / 20 for i in range(21)]], [rad] * 2, m, n=8, sm=False)

def ribs(skel, m, stripe, hem, h, edge, off, wr, cuff=.052, T=None):
    wrap("rib", hem, hem + h, edge, m, off, rows=5, cols=200, table=T or skel["T"], solid=.012, fold=lambda z: .006, nf=70, sub=1)
    if stripe: wrap("ribs", hem + h * .38, hem + h * .62, edge, stripe, off + .0035, rows=2, cols=80, table=T or skel["T"], solid=.012, sub=1)
    for sd, (s, e, w, d, t) in skel["arms"]:
        u = (w - e).normalized(); tube("cuff", [w - u * cuff, w - u * cuff * .5, w + u * .004], [wr * 1.06, wr * 1.0, wr * .92], m, n=28, seg=8, solid=.008, caps=False)
        if stripe: tube("cuffs", [w - u * cuff * .62, w - u * cuff * .38], [wr * 1.10, wr * 1.08], stripe, n=28, sm=False, solid=.006, caps=False)

def neck_ring(c, prof, open_, m, solid=.008, lean=0., name="collar", point=0., n=44, on=None, sx=1.10):
    """prof: (radius, height); the ring is open in front"""
    c = V(c); R = []
    if on: (r0, z0), (r1, z1) = prof[-2:]; prof = tuple(prof[:-1]) + ((r0 + (r1 - r0) * .45, z0 + (z1 - z0) * .35), (r1, z1))
    for r, z in prof:
        row = []
        for j in range(n + 1):
            th = open_ + (2*PI - 2*open_) * j / n; f = max(0, math.cos(th)); p = c + V((math.sin(th) * r * sx, -math.cos(th) * r, z - lean * f - point * f ** 3 * max(0, r - prof[0][0]) / max(1e-4, prof[-1][0] - prof[0][0])))
            if on and (r, z) in prof[-2:]:
                if f > .25: h = on.front(p.x, p.z, .0115); p = h if h is not None and h.y < p.y + .02 else p
                else: h = on.ray((p.x, p.y, 3), (0, 0, -1), .0115); p = V((p.x, p.y, max(p.z, h.z))) if h is not None else p
            row.append(p)
        R.append(row)
    return grid(name, R, m, close=False, solid=solid)

def lanyard(sf, z0, z1, x0, m, card, front, k=1.):
    for sd in (-1, 1): line_on(sf, [(sd * x0, z0), (sd * x0 * .72, z0 + (z1 - z0) * .4), (sd * .006, z1 + .012)], [.0062 * k] * 2, m, .002, flat=.35, seg=16)
    tag("rigid"); p = sf.front(0, z1 - .035 * k, .010); rbox(p + V((0, 0, .032 * k)), (.012 * k, .008, .018 * k), paint("clip", (.6, .62, .65), .3, metal=1)); rbox(p, (.058 * k, .008, .078 * k), card, .006); rbox(p + V((0, -.0032, -.004 * k)), (.046 * k, .005, .056 * k), front, .004); tag("top")

def strap(sf, c, a, m, w=.017, off=.007):
    c = V(c); u = V((math.sin(a), 0, math.cos(a))); f = V((0, -1, 0)); P = [sf.at(c, u * math.cos(t) + f * math.sin(t), off) for t in [2*PI*i/60 for i in range(60)]]; P = [p for p in P if p is not None]
    S = list(P); far = lambda p: (p - c).length
    for _ in range(30): S = [max(P[i], (S[i - 1] + S[(i + 1) % len(S)]) / 2, key=far) for i in range(len(S))]
    rows = []
    n_ = u.cross(f).normalized()
    for i, p in enumerate(S): rows.append([p + n_ * w, p - n_ * w])
    rows.append(rows[0]); grid("strap", rows, m, close=False, solid=.005, sub=1); return S

def watch(arm, m, face, r=.030):
    tag("rigid"); s, e, w, d, t = arm; u = (w - e).normalized(); c = w - u * .002; tube("wb", [c - u * .011, c + u * .011], [r] * 2, m, n=24, sm=False, caps=False, solid=.004)
    o = V((1 if w.x > 0 else -1, -.55, 0)); o = (o - u * o.dot(u)).normalized(); a = o.cross(u); R = Matrix((a, u, o)).transposed(); rbox(c + o * (r + .002), (.030, .034, .010), m, .006, R); rbox(c + o * (r + .0065), (.024, .028, .003), face, .003, R); tag("top")

def gpu(c, k=1.):
    """the graphics card of the game, held flat"""
    c = V(c); b = paint("gpub", (.13, .14, .16), .4); s = paint("gpus", (.62, .65, .70), .3, metal=.8); f = paint("gpuf", (.05, .05, .06), .35); g_ = paint("gold", (.95, .75, .30), .3, metal=1); T = Matrix.Rotation(1.02, 3, 'X')
    rbox(c, (.30 * k, .125 * k, .042 * k), b, .010, T); rbox(c + T @ V((0, 0, .0215 * k)), (.285 * k, .110 * k, .004), s, .004, T)
    for x in (-.072, .072):
        o = c + T @ V((x * k, 0, .024 * k)); lathe("ring", o, T @ V((0, 0, 1)), [(0, .049 * k), (.004, .051 * k), (.005, .047 * k), (.001, .046 * k)], b, n=36, caps=False, sub=0); lathe("fan", o, T @ V((0, 0, 1)), [(0, .0465 * k), (.001, .0465 * k)], f, n=36, sub=0); lathe("hub", o, T @ V((0, 0, 1)), [(0, .014 * k), (.004, .014 * k), (.005, .010 * k)], s, n=20, sub=0)
        for i in range(9):
            a = 2*PI*i/9; p = [o + T @ V((math.cos(a + t * .8) * rr * k, math.sin(a + t * .8) * rr * k, .003)) for t, rr in ((0, .013), (.5, .029), (1, .044))]; tube("bl", p, [.004 * k, .008 * k, .007 * k], paint("blade", (.22, .23, .26), .4), n=6, flat=.25, ref=T @ V((0, 0, 1)), sub=0, seg=6)
    rbox(c + T @ V((.02 * k, .066 * k, 0)), (.13 * k, .012 * k, .006 * k), g_, .001, T)

def pose(kind, S, la, lb, hipz, reach=1.):
    """arms as shoulder, elbow, wrist, hand direction, thumb side"""
    out = []
    for sd in (-1, 1):
        s = V((sd * S[0], .004, S[1])); L = la + lb; k = kind if isinstance(kind, str) else kind[0 if sd < 0 else 1]
        if k == "rest": t, pole, d, th = s + V((sd * .56 * L, -.03, -.80 * L)), (0, 1, -.2), (sd * .56, -.06, -.80), (0, -1, 0)
        if k == "down": t, pole, d, th = s + V((sd * .085 * reach, -.055, -L * .965)), (sd * .5, 1, 0), (-sd * .06, -.16, -1), (-sd * .25, -1, 0)
        if k == "hip": t, pole, d, th = V((sd * (S[0] + .038), .045, hipz + .105)), (sd, .55, 0), (-sd * .20, -1, -.42), (0, -.3, 1)
        if k == "carry": t, pole, d, th = V((sd * .172 * reach, -.265 * reach, S[1] - L * .50)), (sd * .7, .3, -1), (-sd * .50, -1, .05), (sd * .2, -.1, 1)
        if k == "wave": t, pole, d, th = s + V((sd * L * .50, -.10, L * .52)), (sd * .6, .1, -1), (sd * .10, -.05, 1), (-sd, -.1, 0)
        if k == "thumb": t, pole, d, th = s + V((sd * .02, -L * .60, -L * .30)), (sd * .7, .2, -1), (-sd * .3, -1, .15), (0, .1, 1)
        e, w = ik(s, t, la, lb, pole); out.append((sd, (s, e, w, V(d).normalized(), V(th))))
    return out

def noise_curls(hd, rng, n, th, el, r, size):
    q = []
    for i in range(n): q.append(egg(hd.cr(rng.uniform(*th), rng.uniform(*el), rng.uniform(*r)), [hd.W * rng.uniform(*size)] * 3, n=10))
    return q

def do_hair(hd, kind, hm, rng, k=1.):
    q = []; W = hd.W; J = rng.uniform
    if kind == "wavy":
        q.append(hd.cap(LINE, 1.04, 1.18)); q += [egg(hd.cr(x, 58, 1.06), (.24 * W, .20 * W, .16 * W)) for x in (-26, -4, 18)]; q += [egg(hd.cr(x, 62, 1.12), (.24 * W, .22 * W, .20 * W)) for x in (-40, -14, 12, 38)]; q += [egg(hd.cr(x, 77, 1.13), (.24 * W, .24 * W, .20 * W)) for x in (-50, 0, 50, 180)]
        for i in range(15):
            a = -62 + 124 * i / 14 + J(-4, 4); up = J(.9, 1.12); s = J(-14, 14) + 14
            q.append(hd.lock([(a, 28 + J(-2, 3), 1.02), (a + s * .4, 47, 1.17 * up), (a * .8 + s, 72, 1.24 * up), (a * .5 + s * 1.6 + 60, 82, 1.12)], [.07, .17, .17, .05]))
        for i in range(12): a = 70 + 220 * i / 11; q.append(hd.lock([(a, 66, 1.10), (a + 6, 40, 1.15), (a + J(-6, 10), J(2, 14) if 95 < a < 265 else 14, 1.09)], [.08, .17, .05]))
        for i in range(9): a = 120 + 120 * i / 8; q.append(hd.lock([(a, 40, 1.12), (a + 4, 8, 1.13), (a + J(-6, 8), -24, 1.03)], [.10, .17, .04]))
        q.append(hd.lock([(24, 32, 1.03), (8, 42, 1.20), (-10, 33, 1.16), (-16, 20, 1.09)], [.06, .13, .10, .02]))
    if kind == "bob":
        q.append(hd.cap(LINE, 1.05, 1.10))
        for a in (52, 66, 80, 95, 110, 126, 143, 160, 177, 194, 211, 228, 245, 262, 277, 291, 305): 
            f = abs(a - 180) > 100; q.append(hd.strand(a if a < 180 else a, -1.02 + J(-.08, .06) + (.08 if f else 0), 1.13, (.10, .21, .21, .05), .16, (18, 80), turn=J(-5, 5)) if a <= 180 else hd.strand(a - 360, -1.02 + J(-.08, .06), 1.13, (.10, .21, .21, .05), .16, (18, 80), turn=J(-5, 5)))
        for p1, p2, p3 in ((6, -20, -40), (0, -30, -54), (14, 0, -24)): q.append(hd.lock([(20, 80, 1.10), (p1, 60, 1.17), (p2, 42, 1.15), (p3, 27 - abs(p3) * .1, 1.09)], [.07, .16, .15, .04]))
        q.append(hd.lock([(20, 80, 1.10), (-14, 58, 1.20), (-42, 32, 1.18), (-64, 4, 1.16), (-72, -28, 1.14)], [.07, .19, .19, .14, .04])); q.append(hd.lock([(20, 80, 1.10), (44, 56, 1.18), (58, 26, 1.17), (70, -8, 1.15), (74, -34, 1.13)], [.07, .18, .17, .13, .04]))
    if kind == "sleek":
        q.append(hd.cap(LINE, 1.06, 1.17))
        for a in range(48, 316, 13): aa = a if a <= 180 else a - 360; q.append(hd.strand(aa, -.92 - (.10 if abs(aa) < 95 else 0), 1.16, (.10, .22, .23, .12), -.03, (-16, 82), mid=1.13))
        for i in range(8): a = -46 + 13 * i; q.append(hd.lock([(-16, 82, 1.10), (a * .7, 58, 1.18), (a, 32, 1.17), (a + 4, 13, 1.12)], [.08, .16, .16, .06]))
    if kind == "fade":
        top = lin([(0, 36), (40, 34), (62, 30), (75, 27), (100, 27), (180, 14)]); q.append(hd.cap(top, 1.06, 1.17)); fc = hd.skin.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value[:3]
        fm = kit.mat("fade" + hd.skin.name, tuple(x * .30 for x in fc), .75); melt("fade", [hd.cap(LINE, 1.005, 1.02, thick=.02)], fm, max(.0030, W * .022), 3)
        for i in range(300): th = J(-180, 180); lo = top(abs(th)) + 7; q.append(egg(hd.cr(th, lo + (89 - lo) * rng.random() ** 1.3, J(1.13, 1.18)), [W * J(.045, .075)] * 3, n=8))
    if kind == "bun":
        q.append(hd.cap(LINE_HIGH, 1.04, 1.09))
        for i in range(22): a = 360 * i / 22; q.append(hd.lock([(a, 32 if abs(a - 180) > 85 else -14, 1.04), (a, 58, 1.13), (180, 80, 1.18)], [.07, .15, .10]))
        b = hd.cr(180, 76, 1.42); q.append(egg(b, (.44 * W,) * 3))
        for i in range(64): d = V((J(-1, 1), J(-1, 1), J(-.8, 1))).normalized(); q.append(egg(b + d * W * J(.38, .56), [W * J(.10, .16)] * 3, n=10))
        for sd in (-1, 1):
            for t0, ln in ((62, 1.1), (74, .85)):
                P = [hd.cr(sd * t0, 30, 1.10)]; n_ = 16
                for i in range(1, n_): a = i * 1.35; P.append(hd.side(sd * (t0 + 3 * math.cos(a)), .36 - ln * i / n_, 1.14 + .06 * math.sin(a)))
                q.append(tube("curl", P, [.035 * W, .055 * W, .05 * W, .02 * W], None, n=8, seg=60, sub=0))
    if kind == "sweep":
        q.append(hd.cap(LINE, 1.04, 1.12)); q += [egg(hd.cr(x, 60, 1.08), (.24 * W, .22 * W, .20 * W)) for x in (-24, 0, 24)]
        for i in range(17):
            a = -64 + 124 * i / 16 + J(-3, 3); up = J(.95, 1.10); q.append(hd.lock([(a, 29 - abs(a) * .12 + J(-2, 2), 1.02), (a + 8, 46, 1.23 * up), (a + 30 + J(-8, 8), 63, 1.27 * up), (a + 66 + J(-10, 10), 70, 1.12)], [.06, .14, .12, .02], flat=.8))
        for i in range(12): a = 100 + 160 * i / 11; q.append(hd.lock([(a - 26, 72, 1.12), (a - 8, 54, 1.20), (a + J(-6, 6), 34, 1.13)], [.06, .15, .04], flat=.8))
        for i in range(17): a = 70 + 220 * i / 16; q.append(hd.lock([(a - 4, 46, 1.10), (a, 22, 1.13), (a + J(-3, 5), 4 if abs(a - 180) > 74 else J(-30, -22), 1.03)], [.07, .12, .03], flat=.8))
    if kind == "afro":
        q.append(hd.cap(LINE, 1.05, 1.30, thick=.10))
        for i in range(330): th = J(-180, 180); lo = LINE(abs(th)); el = lo + (89 - lo) * rng.random() ** .8; r = 1.10 + .22 * min(1, (el - lo) / 34); q.append(egg(hd.cr(th, el, r * J(.98, 1.03)), [W * J(.09, .15)] * 3, n=8))
    if kind == "long":
        q.append(hd.cap(LINE, 1.05, 1.12))
        for a in range(50, 314, 12): aa = a if a <= 180 else a - 360; q.append(hd.strand(aa, -1.75 - (.0 if abs(aa) < 95 else .12) + J(-.08, .05), 1.13, (.10, .21, .22, .06), .05, (-14, 80), turn=J(-4, 4), mid=1.12))
        for p1, p2, p3 in ((-2, 18, 40), (-6, 6, 22), (-22, -34, -50)): q.append(hd.lock([(-14, 80, 1.10), (p1, 60, 1.17), (p2, 42, 1.16), (p3, 26 - abs(p3) * .1, 1.09)], [.07, .16, .15, .04]))
        q.append(hd.lock([(-14, 80, 1.10), (20, 58, 1.20), (46, 32, 1.18), (64, 4, 1.16), (70, -28, 1.14)], [.07, .19, .19, .14, .04])); q.append(hd.lock([(-14, 80, 1.10), (-40, 56, 1.18), (-58, 26, 1.17), (-70, -8, 1.15), (-73, -34, 1.13)], [.07, .18, .17, .13, .04]))
    if kind == "tuft":       # what shows under a cap
        q.append(hd.cap(LINE, 1.03, 1.03))
        for i in range(15): a = 66 + 228 * i / 14; q.append(hd.lock([(a, 30, 1.06), (a, 8, 1.10), (a + J(-5, 5), 8 if abs(a - 180) > 80 else J(-34, -26), 1.07)], [.12, .17, .05]))
    if kind == "tail":
        q.append(hd.cap(LINE_HIGH, 1.04, 1.08))
        for i in range(20): a = 360 * i / 20; q.append(hd.lock([(a, 42 if abs(a - 180) > 85 else -16, 1.04), (a, 58, 1.11), (180, 58, 1.18)], [.08, .16, .09]))
        b = hd.cr(180, 52, 1.22)
        for i in range(7): x = (i - 3) * .10 * W; q.append(tube("pt", [b, b + V((x * .8, .42 * W, .16 * W)), b + V((x * 1.6, .62 * W, -.55 * W)), b + V((x * 1.2, .50 * W, -1.5 * W)), b + V((x * .3, .44 * W, -1.95 * W))], [.12 * W, .19 * W, .20 * W, .14 * W, .02 * W], None, n=10, seg=26, sub=0))
    return melt("hair", q, hm, max(.0030, W * .027), 3, .45)

def beard(hd, hm, full=1.):
    o = hd.c + V((0, 0, -.30 * hd.H)); top = lin([(0, -24), (20, -22), (34, -4), (50, 6), (76, 30)]); R = []
    for i in range(13):
        t = i / 12; r = []
        for j in range(61):
            th = -75 + 150 * j / 60; el = top(abs(th)) + (-80 - top(abs(th))) * t; a_, b_ = math.radians(th), math.radians(el)
            r.append(hd.sf.at(o, (math.sin(a_) * math.cos(b_), -math.cos(a_) * math.cos(b_), math.sin(b_)), .0015 + .016 * full * math.sin(PI * min(1, .12 + t * .8)) * (1 - .60 * abs(th) / 75)))
        R.append(r)
    melt("beard", [grid("bd", R, None, close=False, solid=.010, sub=0)], hm, .0036, 3, wrinkle=.006, wscale=.018)
    for sd in (-1, 1): line_on(hd.sf, [hd.p(sd * x, z) for x, z in ((.01, -.36), (.18, -.37), (.36, -.44), (.46, -.60))], [.055 * hd.W, .085 * hd.W, .080 * hd.W, .050 * hd.W], hm, .002, flat=.8)

# =====================================================================================  0  everyday people, as on the approved sheets
def natural(col, sp, kind="down", turn_feet=.22):
    C = PALETTE[col]; wo = sp.get("woman"); rng = random.Random(len(col) * 7 + 3); sk = paint("skin" + sp["skin"], SKIN[sp["skin"]], .52, sss=.12, bump=.03, scale=500); hm = paint("hair" + sp["hair"], HAIR[sp["hair"]], .66, bump=.25, scale=160)
    g = .93 if wo else 1.; S = {}
    S["T"] = [(z, rx * (g if z > 1.0 else 1.0), ry * (.96 if wo else 1), cy) for z, rx, ry, cy in ((.82, .118, .085, 0), (.88, .154, .106, 0), (.95, .160, .110, 0), (1.03, .143 if wo else .148, .101, 0), (1.12, .140 if wo else .150, .101, -.002), (1.22, .160, .110, -.006), (1.31, .168, .108, -.004), (1.355, .150, .095, .002), (1.39, .112, .082, .008), (1.415, .080, .070, .010), (1.44, .062, .060, .011), (1.50, .054, .055, .010))]
    S["rl"] = ((-.086, 0, .90), (-.100, -.014, .49), (-.112, .012, .10)); S["ll"] = ((.086, 0, .90), (.104, -.020, .49), (.124, -.010, .10)); S["arms"] = pose(kind, (.160 * g, 1.338), .255, .228, .90)
    white = cloth("white", (.95, .94, .91)); grey = cloth("grey", (.66, .67, .69)); cream = cloth("creamrib", (.93, .87, .75)); dark = paint("darkm", (.16, .17, .20), .5); steel = paint("steel", (.70, .71, .74), .3, metal=1)
    pants = cloth("pants" + sp["pants"], dict(slate=(.31, .33, .37), black=(.20, .20, .22), navy=(.18, .22, .33), olive=(.40, .40, .28), jeans=(.26, .36, .50), khaki=(.66, .57, .43))[sp["pants"]]); main = cloth("main" + col, C); rib = cloth("rib" + col, shade(C, .88))
    jog = sp["pants"] in ("slate", "olive") and not sp.get("plain")
    lg = legs(S, pants, (.092, .094, .082, .067, .061, .046 if jog else .053), wrinkle=.016 if jog else .009); sfl = Surf(lg)
    for l, sd in ((S["rl"], -1), (S["ll"], 1)):
        a = V(l[2]); k_ = V(l[1])
        sneaker(a.x, a.y - .012, sd * turn_feet, 0, main if sp.get("shoe", 1) else white, white, None, white, 1.0)
        if jog: tube("anc", [a + V((0, 0, .035)), a + V((0, 0, -.012))], [.050, .043], pants, n=28, sm=False, caps=False, solid=.008)
        else: tube("roll", [a + V((0, 0, .036)), a + V((0, 0, -.004))], [.0590, .0585], pants, n=28, sm=False, caps=False, solid=.010)
        tube("ankle", [a + V((0, 0, .03)), a + V((0, 0, -.03))], [.034, .034], sk if wo else white, n=16, sm=False)
        if jog:
            p = V((l[1][0], -.004, .60)); q = sfl.ray(p + V((sd * .4, 0, 0)), (-sd, 0, 0), .006); rbox(q, (.026, .115, .125), pants, .012); rbox(q + V((sd * .006, 0, .052)), (.026, .122, .036), pants, .012)
    tag("top"); kind_top = sp["top"]; t_ = tee(S, white if kind_top in ("bomber", "hood", "cardi") else grey if kind_top == "over" else cloth("henley", (.30, .30, .32)) if kind_top == "vest" else cloth("knit", (.94, .90, .80)), .93, 1.408, .008)
    if kind_top == "bomber":
        e = lin([(1.0, .34), (1.15, .36), (1.30, .42), (1.42, .66)]); jk = jacket(S, main, 1.0, 1.425, e, .024, (.060, .068, .068, .065, .066, .056), wrinkle=.020, stop=.03); ribs(S, main, cream, .955, .058, e, .022, .049); neck_ring((0, .012, 1.408), ((.094, 0), (.096, .022), (.086, .046)), .58, rib, .013, .030); neck_ring((0, .012, 1.408), ((.0985, .018), (.0955, .031)), .64, cream, .010, .030); edges(S, steel, .965, 1.40, e, .036, .0032)
    if kind_top == "jean":
        e = lin([(.88, .34), (1.0, .32), (1.20, .34), (1.42, .60)]); jk = jacket(S, main, .88, 1.425, e, .024, (.056, .061, .060, .058, .057, .054), wrinkle=.012, stop=.075); neck_ring((0, .012, 1.408), ((.088, 0), (.088, .034), (.100, .038), (.128, -.018)), .52, main, .008, .026, point=.042, on=Surf(jk))
    if kind_top == "over":
        e = lin([(.88, .34), (1.0, .34), (1.20, .38), (1.42, .62)]); jk = jacket(S, main, .90, 1.425, e, .026, (.060, .068, .067, .065, .064, .060), wrinkle=.015, stop=.070); neck_ring((0, .012, 1.408), ((.090, 0), (.090, .036), (.104, .040), (.136, -.020)), .52, main, .009, .026, point=.046, on=Surf(jk))
    if kind_top == "hood":
        e = lin([(1.0, .36), (1.15, .38), (1.30, .44), (1.42, .64)]); jk = jacket(S, main, 1.0, 1.425, e, .024, (.060, .067, .066, .064, .064, .055), wrinkle=.018, stop=.03, more=[tube("hd", [(-.060, -.108, 1.345), (-.092, -.055, 1.415), (-.096, .030, 1.440), (-.056, .100, 1.425), (0, .122, 1.412), (.056, .100, 1.425), (.096, .030, 1.440), (.092, -.055, 1.415), (.060, -.108, 1.345)], (.014, .022, .028, .040, .046, .040, .028, .022, .014), None, n=14, seg=50, sub=0), egg((0, .118, 1.355), (.085, .040, .075))]); ribs(S, main, None, .955, .058, e, .022, .049); edges(S, steel, .965, 1.38, e, .036, .0032)
    if kind_top == "cardi":
        e = lin([(.98, .34), (1.15, .36), (1.30, .42), (1.42, .64)]); jk = jacket(S, main, .95, 1.425, e, .026, (.060, .070, .072, .072, .070, .058), wrinkle=.018, stop=.075); ribs(S, main, None, .905, .058, e, .024, .050, T=S["T"]) ; neck_ring((0, .012, 1.408), ((.094, 0), (.096, .018), (.088, .034)), .60, rib, .013, .030)
    if kind_top == "vest":
        e = lin([(.95, .30), (1.15, .30), (1.30, .36), (1.42, .58)]); quilt = lambda z: .022 + .015 * abs(math.sin((z - .95) * PI / .066)) ** .6
        jk = melt("vest", [wrap("jk", .95, 1.415, e, None, quilt, rows=56, cols=64, table=[(z, rx * (1. if z < 1.30 else .96), ry, cy) for z, rx, ry, cy in S["T"]], solid=.016, sub=0)], main, .0052, 3); edges(S, steel, .96, 1.40, e, .040, .0034)
        neck_ring((0, .012, 1.405), ((.092, 0), (.098, .026), (.090, .056)), .52, main, .018, .028); hl = cloth("henley", (.30, .30, .32)); melt("shirt", sleeves(S, (.056, .062, .060, .056, .054, .048), .10, 0, .085), hl, .0055, 6, wrinkle=.012, wscale=.075)
    sf = Surf(jk, t_)
    if kind_top in ("jean", "over", "cardi"):
        for z in [.95 + i * .083 for i in range(5)]:
            for sd in ((1,) if kind_top != "jean" else (-1, 1)): tag("rigid"); p = sf.front(kit.P(sd * (e(z) + .09), z, .03, S["T"]).x, z, .002); ball("btn", p, .0072, steel if kind_top == "jean" else dark, (1, .5, 1), n=10)
    tag("top")
    if kind_top == "jean":
        for sd in (-1, 1): p = sf.front(sd * .098, 1.225, .003); R = Matrix.Rotation(sd * .32, 3, 'Z'); rbox(p, (.068, .010, .070), rib, .006, R); rbox(p + V((0, -.004, .030)), (.074, .010, .024), main, .005, R)
    if kind_top in ("bomber", "hood"):
        for sd in (-1, 1): line_on(sf, [(sd * .095, 1.13), (sd * .118, 1.055)], [.0055, .0055], cream if kind_top == "bomber" else steel, .001, flat=.6, seg=6)
    if kind_top == "hood":
        for sd in (-1, 1): tube("draw", [(sd * .060, -.120, 1.345), (sd * .061, -.142, 1.30), (sd * .064, -.146, 1.235)], [.0035, .0035], white, n=8)
    for i, (sd, a) in enumerate(S["arms"]):
        s, el, w, d, t = a; bare = kind_top in ("jean", "over", "cardi", "vest")
        if bare: tube("arm", [el.lerp(w, .3), el.lerp(w, .8), w + d * .01], [.041, .035, .029] if not wo else [.036, .031, .025], sk, n=16); u = (w - el).normalized(); b = w - u * .082; tube("turn", [b - u * .018, b + u * .016], [.066, .064] if kind_top in ("jean", "over") else [.060, .056] if kind_top == "cardi" else [.052, .050], main if kind_top != "vest" else cloth("henley", (.30, .30, .32)), n=28, sm=False, caps=False, solid=.012)
        else: tube("arm", [el.lerp(w, .7), w + d * .012], [.030, .026], sk, n=14, sm=False)
        tag("handR" if sd < 0 else "handL"); hand(w, d, t, sk, .95 if wo else 1.05, .30 if kind != "carry" else .34, sd=sd); tag("top")
        if sp.get("watch") == i and bare: watch(a, dark, paint("wface", (.10, .30, .36), .15, coat=.5), .031 if not wo else .028)
    if sp.get("card"): lanyard(sf, 1.395, 1.175, .052, cloth("lany", (.20, .24, .36)), dark, paint("cardw", (.93, .94, .95), .4))
    if sp.get("bag"):
        st = strap(sf, (0, 0, 1.16), -.62, cloth("strap", (.22, .22, .23))); tag("rigid"); p = sf.at((0, 0, .985), (.95, -.55, 0), .040); R = Matrix.Rotation(.95, 3, 'Z'); rbox(p, (.135, .060, .165), dark, .016, R); rbox(p + R @ V((0, -.028, .030)), (.140, .014, .095), paint("bagf", (.20, .21, .24), .5), .010, R)
    tag("head"); hd = Head((0, -.010, 1.622), .114, .126, .160, sk, .77 if wo else .82, .72 if wo else .95, 1.0 if wo else .96, .95, .04 if wo else .14, (1.375, .050 if wo else .057))
    hd.eyes("human", sp.get("iris", (.33, .20, .11)), x=.39, z=.03, w=.215 if wo else .190, hu=.130 if wo else .108, hl=.112 if wo else .098, tilt=.10 if wo else .04, lash=paint("lash", (.09, .06, .06), .5), lashw=1.5 if wo else 1.)
    hd.brows(hm, z=.27 if wo else .245, k=.75 if wo else 1.15, arch=.075 if wo else .05)
    lip = paint("lip" + sp["skin"] + str(bool(wo)), mix(SKIN[sp["skin"]], (.80, .28, .28), .55 if wo else .32), .4); hd.mouth("grin" if sp.get("grin", 1) else "smile", lip, w=.33 if wo else .36, z=-.47, up=.075, open_=.13, k=1.2 if wo else .8)
    do_hair(hd, sp["cut"], hm, rng)
    if sp.get("glasses"): hd.glasses(paint("frame", (.62, .50, .34), .3, metal=.7), .27, .39, .02)
    if sp.get("ring"):
        for sd in (-1, 1): c = hd.side(sd * 97, -.40, 1.08); tube("hoop", [c + V((0, math.cos(a) * .014, math.sin(a) * .016)) for a in [2*PI*i/20 for i in range(21)]], [.0018] * 2, steel, n=6, sm=False)
    if sp.get("beard"): beard(hd, hm, sp["beard"])
    S.update(neck=1.445, r=.074, head=hd.c); tag("skin")
    if kind == "carry": w = [a[2] for sd, a in S["arms"]]; gpu(((w[0].x + w[1].x) / 2, min(w[0].y, w[1].y) - .070, w[0].z + .085))
    return S

# =====================================================================================  1  the workshop's own people: coveralls and tools
def worker(col, sp, kind="down"):
    C = PALETTE[col]; wo = sp.get("woman"); rng = random.Random(len(col) * 7 + 3); sk = paint("skin" + sp["skin"], SKIN[sp["skin"]], .5, sss=.10, bump=.02); hm = paint("hair" + sp["hair"], HAIR[sp["hair"]], .66, bump=.2, scale=130); b = sp.get("belly", 0.) ; g = .93 if wo else 1.
    S = {}; S["T"] = [(z, (rx + b * bx) * g, (ry + b * bx * 1.5) * g, cy - b * bx * .8) for z, rx, ry, cy, bx in ((.72, .125, .100, 0, 0), (.78, .168, .128, 0, .2), (.85, .176, .134, 0, .6), (.94, .172, .130, 0, 1), (1.03, .176, .132, -.002, .9), (1.12, .186, .134, -.004, .5), (1.20, .184, .124, 0, .2), (1.26, .150, .102, .006, 0), (1.30, .096, .082, .010, 0), (1.36, .070, .070, .010, 0))]
    S["rl"] = ((-.098, 0, .80), (-.114, -.014, .46), (-.126, .010, .16)); S["ll"] = ((.098, 0, .80), (.118, -.020, .46), (.136, -.012, .16)); S["arms"] = pose(kind, (.190 * g, 1.205), .232, .205, .80, 1.12)
    main = cloth("main" + col, C); deep = cloth("deep" + col, shade(C, .66)); white = cloth("white", (.95, .94, .91)); lea = paint("tool", (.46, .29, .17), .55, bump=.2, scale=120); dark = paint("darkm", (.16, .17, .20), .5); steel = paint("steel", (.70, .71, .74), .3, metal=1); refl = paint("refl", (.86, .88, .88), .35); rub = paint("rubber", (.17, .16, .16), .6); glove = cloth("glove", (.27, .28, .31)); palm = cloth("palm" + col, shade(C, .85))
    tag("skin"); e = lin([(.8, .001), (1.12, .001), (1.20, .22), (1.30, .62)]); tee(S, white, 1.0, 1.300, .002)
    up = [wrap("up", .84, 1.285, e, None, .010, rows=26, cols=64, table=S["T"], solid=.020, sub=0)] + sleeves(S, (.080, .082, .078, .072, .072, .062), .10, 0, .03) + [grid("mid", [[kit.P(2*PI*j/40, .80 + .30 * i / 8, .006, S["T"]) for j in range(40)] for i in range(9)], None, sub=0)]
    ov = legs(S, main, (.100, .104, .096, .084, .082, .082), wrinkle=.013, waist=.94, more=up, vox=.0065); sf = Surf(ov)
    tag("top"); neck_ring((0, .010, 1.272), ((.104, 0), (.104, .034), (.120, .040), (.152, -.022)), .50, deep, .011, .026, point=.050, on=sf)
    line_on(sf, [(0, 1.165 - i * .06) for i in range(5)], [.0050, .0050], steel, .0005, flat=.6, seg=20); tag("rigid"); rbox(sf.front(0, 1.165, .004), (.012, .008, .022), steel, .003); tag("top")
    # belt and what hangs on it
    zb = .895; R = [[sf.at((0, 0, zb + dz), (math.sin(a), -math.cos(a), 0), .006) for a in [2*PI*j/56 for j in range(56)]] for dz in (-.022, .022)]
    R = [[(r[(j - 1) % 56] + r[j] + r[(j + 1) % 56]) / 3 for j in range(56)] for r in R]; grid("belt", R, lea, caps=False, solid=.010); tag("rigid"); q = sf.front(0, zb, .016); rbox(q, (.056, .010, .052), steel, .006); rbox(q + V((0, -.004, 0)), (.034, .010, .030), lea, .003)
    for a, w_, tools in ((.85, .085, 1), (-.95, .075, 2)):
        d = V((math.sin(a), -math.cos(a), 0)); p = sf.at((0, 0, zb - .055), d, .030); M = Matrix.Rotation(a, 3, 'Z'); rbox(p, (w_, .042, .105), lea, .012, M); rbox(p + M @ V((0, -.020, .034)), (w_ + .006, .014, .042), paint("tool2", (.38, .23, .13), .55), .008, M)
        if tools == 1:
            for i, cc in enumerate(((.88, .22, .18), (.95, .72, .14))): o = p + M @ V((-.018 + .036 * i, .004, .045)); lathe("scr", o, (0, 0, 1), [(0, .005), (.018, .005), (.020, .010), (.034, .0125), (.070, .0115), (.080, .006)], paint("scr%d" % i, cc, .3, coat=.4), n=14)
        else: o = p + M @ V((0, .004, .045)); rbox(o + V((0, 0, .028)), (.014, .007, .070), steel, .002, M); lathe("wr", o + V((0, 0, .072)) - M @ V((0, .005, 0)), M @ V((0, 1, 0)), [(0, .017), (.001, .019), (.009, .019), (.010, .017)], steel, n=6, sub=0)
    # chest pocket, name, bands
    p = sf.front(.095, 1.085, .002); M = Matrix.Rotation(.34, 3, 'Z'); rbox(p, (.082, .010, .080), main, .008, M); rbox(p + V((0, -.004, .034)), (.088, .010, .024), deep, .006, M); tube("pen", [p + M @ V((.022, -.006, .03)), p + M @ V((.022, -.006, .062))], [.005, .005], paint("pen", (.12, .30, .70), .3), n=10, sm=False)
    p = sf.front(-.092, 1.105, .002); tag("rigid"); M = Matrix.Rotation(-.34, 3, 'Z'); rbox(p, (.080, .007, .030), white, .004, M); rbox(p + M @ V((0, -.002, 0)), (.054, .006, .006), dark, .001, M)
    tag("top")
    def band(a, b_, r, m, w=.030): a, b_ = V(a), V(b_); u = (b_ - a).normalized(); c = a.lerp(b_, .5); tube("band", [c - u * w / 2, c + u * w / 2], [r, r], m, n=30, sm=False, caps=False, solid=.004)
    for sd, (s, el, w, d, t) in S["arms"]:
        c = s.lerp(el, .62); u = (el - s).normalized(); P = []
        for dz in (-.014, .014): P.append([sf.at(c + u * dz, V((1, 0, 0)).cross(u) * math.sin(a) + u.cross(V((1, 0, 0)).cross(u)) * math.cos(a), .0015) if 0 else c + u * dz + (V((0, 1, 0)).cross(u).normalized() * math.cos(a) + u.cross(V((0, 1, 0)).cross(u).normalized()) * math.sin(a)) * .0865 for a in [2*PI*j/30 for j in range(30)]])
        grid("band", P, refl, caps=False, solid=.005)
        u = (w - el).normalized(); tube("gc", [w - u * .040, w - u * .018, w + u * .006], [.058, .052, .040], palm, n=28, caps=False, solid=.010); tag("handR" if sd < 0 else "handL"); hand(w, d, t, glove, 1.20, .30, fat=1.30, fingers=4, spread=.8, vox=.0042, sd=sd); tag("top")
    tag("skin")
    for l, sd in ((S["rl"], -1), (S["ll"], 1)):
        k_, a = V(l[1]), V(l[2]); band(k_.lerp(a, .40), k_.lerp(a, .56), .0965, refl)
        kp = sf.ray((k_.x, -1, k_.z + .005), (0, 1, 0), .004); melt("knee", [egg(kp + V((0, .012, 0)), (.054, .024, .066))], dark, .005, 3); tag("footR" if sd < 0 else "footL")
        keep = kit.XF; kit.XF = keep @ Matrix.Translation((a.x, a.y - .010, 0)) @ Matrix.Rotation(sd * .22, 4, 'Z') @ Matrix.Scale(1.18, 4)
        melt("boot", [egg((0, .058, .058), (.040, .046, .048)), capsule((0, .024, .070), (0, .020, .135), .047, .050), capsule((0, .02, .070), (0, -.075, .054), .045, .044), egg((0, -.100, .046), (.052, .074, .042))], rub, .005, 5)
        W = lambda t: kit.smooth_table([(0, .014), (.03, .030), (.12, .040), (.35, .040), (.55, .046), (.75, .053), (.88, .046), (.97, .026), (1, .010)], t)[0]; Q = []
        for z, g_ in ((0, 0), (.022, .002), (.026, -.002)): side = [(W(t) + g_, .106 - t * .284) for t in [i / 22 for i in range(23)]]; Q.append([V((w, y, z)) for w, y in side] + [V((-w, y, z)) for w, y in side[::-1]])
        grid("bsole", Q, paint("bsole", (.44, .33, .24), .7), sub=0); kit.XF = keep; tag("skin")
    # head
    tag("head"); hd = Head((0, -.010, 1.490), .138, .148, .190, sk, sp.get("jaw", .92), sp.get("nose", 1.25), 1.1, 1.05, .14, (1.24, .066), sp.get("long", 1.)); hd.eyes("cartoon", x=.36, z=.03, w=.190, hu=.120, hl=.130, tilt=.03, lash=paint("lash", (.09, .06, .06), .5), lashw=1.4 if wo else .9, look=sp.get("look", (0, 0)))
    hd.brows(hm, x0=.14, x1=.62, z=.245, k=.95 if wo else 1.7, arch=.06, slope=sp.get("slope", 0)); lip = paint("lipw" + sp["skin"], shade(SKIN[sp["skin"]], .50), .5); hd.mouth(sp.get("mouth", "smile"), lip, w=.32, z=-.50, up=.085, open_=.15, k=1.)
    if sp.get("beard"): beard(hd, hm, sp["beard"])
    if sp.get("mous"): 
        for sd in (-1, 1): line_on(hd.sf, [hd.p(sd * x, z) for x, z in ((.02, -.335), (.20, -.355), (.38, -.42), (.50, -.39))], [.050 * hd.W, .095 * hd.W, .075 * hd.W, .012 * hd.W], hm, .003, flat=.8)
    if sp.get("glasses"): hd.glasses(dark, .27, .36, .03, .4)
    do_hair(hd, sp["cut"], hm, rng); W, H, D = hd.W, hd.H, hd.D; hat = sp.get("hat")
    if hat == "cap":
        q = [hd.cap(lambda t: 26 - 10 * t / 180, 1.18, 1.17, thick=.05)]; melt("cap", q, main, .005, 4); Q = []
        for i in range(9): u = i / 8; Q.append([hd.cr(a, 27, 1.17) + V((math.sin(math.radians(a)) * .10 * W * u, -(.86 * W) * u * math.cos(math.radians(a * 1.12)) ** .6, -.16 * W * u * u - .10 * W * u * abs(math.sin(math.radians(a))))) for a in [-62 + 124 * j / 24 for j in range(25)]])
        grid("peak", Q, deep, close=False, solid=.010); ball("cbtn", hd.cr(0, 90, 1.22), .010, deep, (1, 1, .5), n=12); p = hd.cr(0, 48, 1.24); rbox(p, (.075, .008, .040), white, .006, Matrix.Rotation(-.75, 3, 'X'))
    if hat == "beanie":
        melt("beanie", [hd.cap(lambda t: 30 - 22 * t / 180, 1.17, 1.24, thick=.05)], main, .005, 3); Q = [[hd.cr(360 * j / 160, (30 - 22 * min(j, 160 - j) / 80) + dz, r + .012 * (j % 2)) for j in range(160)] for dz, r in ((-3, 1.18), (0, 1.23), (10, 1.24), (14, 1.20))]; grid("bfold", Q, deep, caps=False, solid=.010)
    if hat == "headset":
        A = [hd.side(sd_ * 90, 0, 1) for sd_ in (1,)]; P = [hd.s if 0 else hd.c + V((math.sin(a) * 1.24 * W, .06 * D, .10 * H + math.cos(a) * 1.10 * H)) for a in [-1.62 + 3.24 * i / 24 for i in range(25)]]; tube("hb", P, [.085 * W] * 2, dark, n=12, sm=False, flat=.45, ref=V((0, 1, 0)), sub=1)
        for sd in (-1, 1):
            c = hd.c + V((sd * 1.12 * W, .06 * D, .02 * H)); lathe("ec", c, (sd, 0, 0), [(0, .30 * W), (.02 * W, .36 * W), (.12 * W, .36 * W), (.15 * W, .33 * W)], rub, n=30, sy=1.1); lathe("ec2", c + V((sd * .14 * W, 0, 0)), (sd, 0, 0), [(0, .34 * W), (.10 * W, .33 * W), (.14 * W, .27 * W), (.15 * W, .02 * W)], main, n=30, sy=1.1)
        c = hd.c + V((-1.22 * W, 0, -.08 * H)); tube("mic", [c, c + V((.02 * W, -.55 * D, -.30 * H)), hd.c + V((-.52 * W, -1.12 * D, -.50 * H))], [.030 * W] * 2, dark, n=8); ball("mict", hd.c + V((-.50 * W, -1.13 * D, -.50 * H)), .075 * W, dark, (1.4, 1, 1), n=12)
    if hat == "goggles":
        Q = [[hd.cr(360 * j / 60, 34 + 0 * j + dz, 1.24) for j in range(60)] for dz in (-4, 5)]; grid("gst", Q, dark, caps=False, solid=.008)
        for sd in (-1, 1):
            o = hd.cr(sd * 23, 38, 1.24); d = (o - hd.c); d.z *= .55; d.normalize(); lathe("gg", o - d * .10 * W, d, [(0, .34 * W), (.05 * W, .37 * W), (.22 * W, .35 * W), (.26 * W, .31 * W), (.20 * W, .29 * W)], main, n=30, caps=False, solid=.004); lathe("ggl", o + d * .06 * W, d, [(0, .30 * W), (.03 * W, .25 * W), (.05 * W, .02 * W)], paint("lens", (.35, .75, .85), .08, coat=1), n=30)
        ball("ggb", hd.cr(0, 37, 1.27), .09 * W, dark, (1.5, 1, .8), n=12)
    if hat == "bandana":
        Q = [[hd.cr(360 * j / 60, 40 - 14 * (1 - math.cos(2*PI*j/60)) / 2 * 2 + dz, r) for j in range(60)] for dz, r in ((-9, 1.12), (-4, 1.17), (8, 1.17), (13, 1.13))]; grid("bnd", Q, main, caps=False, solid=.008); o = hd.cr(8, 46, 1.22)
        for sd in (-1, 1): tube("kn", [o, o + V((sd * .20 * W, -.05 * W, .22 * W)), o + V((sd * .34 * W, 0, .38 * W))], [.05 * W, .13 * W, .02 * W], main, n=12, flat=.5, ref=V((0, 1, 0)))
        ball("knt", o, .085 * W, main, n=12)
    S.update(neck=1.325, r=.088, head=hd.c); tag("skin")
    if kind == "carry": w = [a[2] for sd, a in S["arms"]]; gpu((0, min(w[0].y, w[1].y) - .090, w[0].z + .100), 1.08)
    return S

ORDER = ["red", "blue", "yellow", "green", "orange", "purple", "pink", "cyan", "lime", "navy", "cream", "mocha", "slate", "maroon", "teal", "peach"]
W = dict(woman=1)
NAT = dict(
    red=dict(skin="olive", hair="black", cut="wavy", top="bomber", pants="slate", card=1),
    blue=dict(W, skin="light", hair="brown", cut="bob", top="jean", pants="black", watch=0, shoe=0),
    yellow=dict(skin="brown", hair="black", cut="fade", top="over", pants="navy", glasses=1, bag=1),
    green=dict(W, skin="dark", hair="dark", cut="bun", top="hood", pants="olive", ring=1),
    orange=dict(skin="tan", hair="black", cut="sweep", top="vest", pants="jeans", card=1, watch=1),
    purple=dict(W, skin="light", hair="plum", cut="sleek", top="cardi", pants="black", grin=0, watch=1),
    pink=dict(W, skin="tan", hair="dark", cut="tail", top="hood", pants="jeans", ring=1),
    cyan=dict(skin="light", hair="blond", cut="sweep", top="bomber", pants="navy", shoe=0, iris=(.24, .42, .56)),
    lime=dict(skin="dark", hair="black", cut="afro", top="hood", pants="slate"),
    navy=dict(skin="olive", hair="black", cut="fade", top="over", pants="khaki", beard=.8, shoe=0, grin=0),
    cream=dict(W, skin="brown", hair="dark", cut="long", top="jean", pants="khaki", shoe=0, watch=1),
    mocha=dict(skin="light", hair="ginger", cut="wavy", top="vest", pants="jeans", beard=1., iris=(.22, .44, .32)),
    slate=dict(skin="tan", hair="grey", cut="sweep", top="over", pants="black", glasses=1, beard=.6, grin=0),
    maroon=dict(W, skin="light", hair="black", cut="long", top="bomber", pants="black", glasses=1, card=1),
    teal=dict(skin="dark", hair="black", cut="fade", top="cardi", pants="slate", plain=1, bag=1, beard=.7),
    peach=dict(W, skin="olive", hair="brown", cut="afro", top="jean", pants="navy", ring=1))
WRK = dict(
    red=dict(skin="olive", hair="black", cut="fade", hat="goggles", beard=1., belly=.014, nose=1.3),
    blue=dict(W, skin="light", hair="brown", cut="bob", hat="headset", nose=.85, jaw=.82, mouth="grin"),
    yellow=dict(skin="brown", hair="black", cut="tuft", hat="cap", glasses=1, nose=1.1, mouth="grin", jaw=.86),
    green=dict(W, skin="dark", hair="dark", cut="bun", hat="bandana", nose=.95, jaw=.82),
    orange=dict(skin="light", hair="ginger", cut="sweep", beard=1., nose=1.4, belly=.016),
    purple=dict(W, skin="light", hair="plum", cut="tuft", hat="beanie", nose=.8, jaw=.82),
    pink=dict(W, skin="tan", hair="dark", cut="tail", hat="bandana", nose=.8, jaw=.80, mouth="grin"),
    cyan=dict(skin="light", hair="blond", cut="sweep", hat="goggles", nose=1.05, mouth="grin", jaw=.86),
    lime=dict(skin="dark", hair="black", cut="afro", nose=1.2, mouth="grin", glasses=1),
    navy=dict(skin="olive", hair="black", cut="wavy", mous=1, nose=1.35, belly=.010),
    cream=dict(W, skin="brown", hair="dark", cut="long", hat="headset", nose=.9, jaw=.82),
    mocha=dict(skin="light", hair="ginger", cut="tuft", hat="beanie", beard=.8, nose=1.2),
    slate=dict(skin="tan", hair="grey", cut="sweep", glasses=1, mous=1, nose=1.3, belly=.022),
    maroon=dict(W, skin="light", hair="black", cut="sleek", glasses=1, nose=.8, jaw=.82, mouth="grin"),
    teal=dict(skin="dark", hair="black", cut="tuft", hat="cap", beard=.8, nose=1.2),
    peach=dict(W, skin="olive", hair="brown", cut="afro", hat="goggles", nose=.9, jaw=.82, mouth="grin"))
THEMES = [("Everyday", natural, NAT), ("Workshop", worker, WRK)]

def build(theme, i, kind="down"):
    """figure i of a theme; gives back where its joints are"""
    kit.TAG = "skin"; colour = ORDER[i]; _, make, specs = THEMES[theme]; return make(colour, specs[colour], kind)
