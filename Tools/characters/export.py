"""Makes the crew for the game: a rig, three versions by distance, and colours in one small shared picture.
blender -b -P export.py -- <out folder> <theme>_<number> ...      e.g. 0_0 0_1 1_15
Then palette.py puts the colours of all figures together. Everyday00.fbx is the first figure of CrewPalette16."""
import bpy, sys, os, math, json, time, numpy as np
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit; from kit import V, Matrix, PI
import crew
from base import *
from mathutils.bvhtree import BVHTree
SLOTS = 32          # colours a figure can have
BONES = ["hips", "spine", "chest", "head"] + [b + s for s in "RL" for b in ("arm", "fore", "hand", "thigh", "shin", "foot")]; NO = {b: i for i, b in enumerate(BONES)}
# triangles of the near version. Whatever is not named here gets as many as its size asks for.
BUDGET = dict(head=2200, hair=2300, beard=800, fade=500, jacket=2600, vest=2300, shirt=1100, legs=1700, hand=460, shoe=420, sole=150, boot=400, bsole=150, collar=460, tee=420, rib=420, strap=320, belt=320, cap=600, beanie=600, bfold=420, knee=140, peak=220, band=200, roll=200, turn=200, cuff=220, cuffs=140, gc=220, gl=240, gst=160, bnd=260, curl=260)
WHOLE = 3500        # the coverall is one piece from neck to ankle
LODS = ((1., 0.), (.34, .02), (.11, .05))       # share of the triangles, and how large a part must be to be there at all
LIFT = (.0012, .0030, .0060)                    # how far the picture on the face floats before the lighter skin


def step(x, a, b): u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)


def seg(P, a, b):
    d = b - a; t = np.clip((P - a) @ d / (d @ d), 0, 1); return np.linalg.norm(P - (a + t[:, None] * d), axis=1)


def weights(P, S, tag):
    """how much each bone moves these points"""
    W = np.zeros((len(P), len(BONES))); hip = S["rl"][0][2]; knee = S["rl"][1][2]
    if tag in ("head", "decal"): W[:, NO["head"]] = 1; return W
    if tag[:4] in ("hand", "foot"): W[:, NO[tag]] = 1; return W
    if tag == "neck":
        t = step(P[:, 2], S["neck"] - .035, S["neck"] + .035); W[:, NO["head"]] = t; W[:, NO["chest"]] = 1 - t; return W
    free = np.ones(len(P))
    for sd, (s, e, w, d, t) in S["arms"]:
        n = "R" if sd < 0 else "L"; s, e, w = (np.array(q) for q in (s, e, w)); u = (e - s) / np.linalg.norm(e - s); v = (w - e) / np.linalg.norm(w - e); r = S["r"]
        a = step((P - s) @ u, -.045, .060) * (1 - step(np.minimum(seg(P, s, e), seg(P, e, w)), r + .004, r + .040)) * (P[:, 0] * sd > 0)
        f = step((P - e) @ ((u + v) / np.linalg.norm(u + v)), -.050, .050); W[:, NO["arm" + n]] += a * (1 - f); W[:, NO["fore" + n]] += a * f; free -= a
    z = P[:, 2]; sp = step(z, hip + .05, hip + .20); ch = step(z, hip + .22, hip + .38); th = (1 - step(z, hip - .10, hip + .035)) * (.45 if tag == "top" else 1.); lr = step(P[:, 0], -.028, .028)
    W[:, NO["chest"]] += free * ch; W[:, NO["spine"]] += free * sp * (1 - ch); W[:, NO["hips"]] += free * (1 - sp) * (1 - th)
    sh = 1 - step(z, knee - .055, knee + .055)
    for n, k in (("L", lr), ("R", 1 - lr)): W[:, NO["thigh" + n]] += free * (1 - sp) * th * k * (1 - sh); W[:, NO["shin" + n]] += free * (1 - sp) * th * k * sh
    return W


def read(me):
    me.calc_loop_triangles(); P = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", P); T = np.empty(len(me.loop_triangles) * 3, np.int64); me.loop_triangles.foreach_get("vertices", T); N = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("normal", N)
    return P.reshape(-1, 3), T.reshape(-1, 3), N.reshape(-1, 3)


def soften(W, T, times):
    E = np.unique(np.sort(np.vstack((T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]])), axis=1), axis=0); n = np.bincount(E.ravel(), minlength=len(W)).astype(float); n[n == 0] = 1
    for _ in range(times):
        A = np.zeros_like(W)
        for k in range(W.shape[1]):
            if W[:, k].any(): A[:, k] = np.bincount(E[:, 0], W[E[:, 1], k], len(W)) + np.bincount(E[:, 1], W[E[:, 0], k], len(W))
        W = .4 * W + .6 * A / n[:, None]
    return W


def fewer(o, target):
    """the same shape with about so many triangles"""
    me = o.data; now = sum(len(p.vertices) - 2 for p in me.polygons)
    if now <= target: return me
    m = o.modifiers.new("d", 'DECIMATE'); m.ratio = max(target / now, .0005); m.use_collapse_triangulate = True
    out = bpy.data.meshes.new_from_object(o.evaluated_get(fresh())); o.modifiers.clear(); return out


def figure(theme, i, out):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; kit.COLL = sc.collection; kit.MATS.clear(); kit.XF = Matrix.Identity(4)
    S = crew.build(theme, i, "rest"); name = "%s%02d" % (crew.THEMES[theme][0], i); parts = []; mats = []
    for o in [o for o in sc.objects if o.type == 'MESH']:
        for m in o.modifiers:
            if m.type == 'SUBSURF' and len(o.data.polygons) > 150: m.levels = 0
            if m.type == 'BEVEL': m.segments = 2
    dg = fresh(); skin = None
    for o in [o for o in sc.objects if o.type == 'MESH']:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); base = o.name.split(".")[0]; me.transform(o.matrix_world); me.update(); m = me.materials[0]; h = bpy.data.objects.new("h", me); sc.collection.objects.link(h); P, T, N = read(me); tg = o["tag"]
        if m.name not in mats: mats.append(m.name)
        area = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1).sum() / 2; size = np.linalg.norm(P.max(0) - P.min(0))
        if tg == "rigid": W = np.repeat(weights(P.mean(0)[None], S, tg), len(P), 0)
        else:
            W = weights(P, S, tg)
            if base in ("jacket", "vest", "shirt", "legs", "tee"): W = soften(W, T, 14)
        whole = base == "legs" and P[:, 2].max() - P[:, 2].min() > 1.0
        parts.append(dict(base=base, tag=tg, o=h, P=P, T=T, N=N, W=W, mat=mats.index(m.name), size=size, budget=WHOLE if whole else len(T) if tg == "decal" else BUDGET.get(base, float(np.clip(area * 14000, 44, 300))), tree=BVHTree.FromPolygons(P.tolist(), T.tolist())))
        if base == "head": skin = parts[-1]
        bpy.data.objects.remove(o)
    assert len(mats) <= SLOTS, (name, len(mats))
    sc.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'OPTIX'
    sc.cycles.device = 'GPU'; sc.cycles.samples = 48; w = bpy.data.worlds.new("w"); sc.world = w; w.light_settings.distance = .22; sc.render.bake.target = 'VERTEX_COLORS'; made = []; counts = []
    for l, (share, least) in enumerate(LODS):
        PP, TT, NN, WW, UU = [], [], [], [], []; at = 0; face = None
        for p in sorted(parts, key=lambda p: p is not skin):
            if p["size"] < least and p["tag"] != "decal": continue
            if l == 2 and p["tag"] == "decal" and p["size"] < .012: continue
            P, T, _ = read(fewer(p["o"], max(p["budget"] * (max(share, .7) if p["base"] == "tee" and l == 1 else share) * (1.6 if p["tag"] == "decal" and l else 1), 8)))
            if not len(T): continue
            N = np.empty_like(P); W = np.empty((len(P), len(BONES)))
            for v, q in enumerate(P):
                h, n, f, _ = p["tree"].find_nearest(q); tri = p["T"][f]; c = p["P"][tri]; k = 1 / (np.linalg.norm(c - np.array(h), axis=1) + 1e-6); k /= k.sum(); N[v] = k @ p["N"][tri]; W[v] = k @ p["W"][tri]
            if p is skin: face = BVHTree.FromPolygons(P.tolist(), T.tolist())
            elif p["tag"] == "decal":      # back onto the lighter skin
                for v, q in enumerate(P):
                    a = skin["tree"].ray_cast(V((q[0], -2, q[2])), V((0, 1, 0))); b = face.ray_cast(V((q[0], -2, q[2])), V((0, 1, 0)))
                    P[v, 1] += (min(b[0].y - a[0].y, .004) if a[0] and b[0] else 0) - LIFT[l]
            if p["base"] == "patch":      # an open sheet has no outside of its own: it looks where the face looks
                back = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])[:, 1] > 0; T[back] = T[back][:, ::-1]
            # a shell has two sides: a point must not take the light of the other one
            fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); own = np.zeros_like(P)
            for k in range(3): np.add.at(own, T[:, k], fn)
            own /= np.linalg.norm(own, axis=1)[:, None] + 1e-12; bad = (N * own).sum(1) < .25; N[bad] = own[bad]; N /= np.linalg.norm(N, axis=1)[:, None] + 1e-12
            PP.append(P); TT.append(T + at); NN.append(N); WW.append(W); UU.append(np.full(len(P), p["mat"])); at += len(P)
        P, T, N, W, U = (np.concatenate(x) for x in (PP, TT, NN, WW, UU))
        me = bpy.data.meshes.new("ao"); me.from_pydata(P.tolist(), [], T.tolist()); me.materials.append(bpy.data.materials.new("m")); ca = me.color_attributes.new("AO", 'FLOAT_COLOR', 'POINT'); me.color_attributes.active_color = ca; o = bpy.data.objects.new("ao", me); sc.collection.objects.link(o)
        for q in sc.objects: q.hide_render = q is not o
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type='AO'); ao = np.empty(len(P) * 4, np.float32); me.color_attributes["AO"].data.foreach_get("color", ao); ao = ao.reshape(-1, 4)[:, 0]; bpy.data.objects.remove(o)
        # what no light ever reaches lies under the clothes: leave it out
        T = T[ao[T].max(1) > .015]; used = np.unique(T); new = np.full(len(P), -1); new[used] = np.arange(len(used)); T = new[T]; P, N, W, U, ao = P[used], N[used], W[used], U[used], ao[used]
        cut = np.sort(W, axis=1)[:, -4][:, None]; W = np.where(W >= np.maximum(cut, .02), W, 0); W /= W.sum(1, keepdims=True)
        me = bpy.data.meshes.new("%s_LOD%d" % (name, l)); me.from_pydata(P.tolist(), [], T.tolist()); o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); me.materials.append(bpy.data.materials.get("Crew") or bpy.data.materials.new("Crew"))
        uv = me.uv_layers.new(name="UVMap"); li = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", li); row = theme * 16 + i; q = np.stack(((U + .5) / SLOTS, (row + .06 + .88 * np.clip(ao, 0, 1)) / 32), 1)[li]; uv.data.foreach_set("uv", q.astype(np.float32).ravel())
        me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool)); me.normals_split_custom_set_from_vertices(N.tolist())
        for k, b in enumerate(BONES):
            g = o.vertex_groups.new(name=b)
            for v in np.nonzero(W[:, k])[0]: g.add([int(v)], float(W[v, k]), 'REPLACE')
        made.append(o); counts.append(len(T))
    for p in parts: bpy.data.objects.remove(p["o"])
    ad = bpy.data.armatures.new("Rig"); arm = bpy.data.objects.new("Rig", ad); sc.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); B = {}
    def bone(n, a, b, par): q = ad.edit_bones.new(n); q.head = a; q.tail = b; q.parent = B.get(par); B[n] = q
    hz = S["rl"][0][2]; bone("hips", (0, 0, hz + .04), (0, 0, hz + .12), None); bone("spine", (0, 0, hz + .14), (0, 0, hz + .26), "hips"); bone("chest", (0, 0, hz + .30), (0, 0, S["neck"] - .04), "spine"); bone("head", (0, .010, S["neck"]), (0, .010, S["neck"] + .2), "chest")
    for sd, (s, e, w, d, t) in S["arms"]: n = "R" if sd < 0 else "L"; bone("arm" + n, s, e, "chest"); bone("fore" + n, e, w, "arm" + n); bone("hand" + n, w, w + d * .10, "fore" + n)
    for n, (h, k, a) in (("R", map(V, S["rl"])), ("L", map(V, S["ll"]))): bone("thigh" + n, h, k, "hips"); bone("shin" + n, k, a, "thigh" + n); bone("foot" + n, a, a + V((0, -.10, -.05)), "shin" + n)
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
    for o in made: o.parent = arm; m = o.modifiers.new("a", 'ARMATURE'); m.object = arm; o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_UNITS')
    def look(n): b = kit.MATS[n].node_tree.nodes["Principled BSDF"]; return list(b.inputs["Base Color"].default_value)[:3] + [1 - b.inputs["Roughness"].default_value]
    json.dump([look(n) for n in mats], open(os.path.join(out, "colours", name + ".json"), "w")); print("RESULT %s triangles %s colours %d, %.0f s" % (name, counts, len(mats), time.time() - t0), flush=True)


a = sys.argv[sys.argv.index("--") + 1:]; os.makedirs(os.path.join(a[0], "colours"), exist_ok=True)
for q in a[1:]: figure(*map(int, q.split("_")), a[0])
