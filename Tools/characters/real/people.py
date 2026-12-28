"""What both lifelike sources share: dyeing cloth, one picture per person, natural hands, a light smile, lighter versions, export."""
import bpy, os, math, bmesh, numpy as np
from mathutils import Vector as V, Matrix

ORDER = ["red", "blue", "yellow", "green", "orange", "purple", "pink", "cyan", "lime", "navy", "cream", "mocha", "slate", "maroon", "teal", "peach"]      # as in CrewPalette16
PALETTE = dict(red=(.88, .26, .22), blue=(.12, .51, .82), yellow=(.95, .72, .14), green=(.16, .69, .34), orange=(.94, .43, .13), purple=(.56, .28, .82), pink=(.92, .45, .65), cyan=(.17, .67, .76),
               lime=(.54, .73, .21), navy=(.16, .26, .52), cream=(.91, .88, .80), mocha=(.46, .31, .22), slate=(.44, .50, .56), maroon=(.58, .14, .22), teal=(.11, .58, .56), peach=(.95, .62, .46))

# ---------- pictures: arrays of height, width, 4; the first row is the bottom one
def shrink(p, w, h):
    H, W = p.shape[:2]
    while W >= 2 * w and H >= 2 * h: p = (p[0::2, 0::2] + p[1::2, 0::2] + p[0::2, 1::2] + p[1::2, 1::2]) / 4; H, W = p.shape[:2]
    if (W, H) == (w, h): return p
    y = np.clip((np.arange(h) + .5) * H / h - .5, 0, H - 1); x = np.clip((np.arange(w) + .5) * W / w - .5, 0, W - 1); y0 = y.astype(int); x0 = x.astype(int); y1 = np.minimum(y0 + 1, H - 1); x1 = np.minimum(x0 + 1, W - 1); fy = (y - y0)[:, None, None]; fx = (x - x0)[None, :, None]
    return ((p[y0][:, x0] * (1 - fx) + p[y0][:, x1] * fx) * (1 - fy) + (p[y1][:, x0] * (1 - fx) + p[y1][:, x1] * fx) * fy).astype(np.float32)
def load(f, w=None, h=None):
    im = bpy.data.images.load(f, check_existing=False); W, H = im.size; p = np.empty(W * H * im.channels, np.float32); im.pixels.foreach_get(p); p = p.reshape(H, W, im.channels); q = np.ones((H, W, 4), np.float32); q[..., :min(4, im.channels)] = p[..., :4]; bpy.data.images.remove(im)
    return shrink(q, w, h or w) if w else q
def save(f, a, quality=93):
    H, W = a.shape[:2]; im = bpy.data.images.new("o", W, H, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.file_format = 'JPEG' if f.endswith(".jpg") else 'PNG'; im.save(filepath=f, quality=quality); bpy.data.images.remove(im)

# ---------- dyeing
def hsv(p):
    r, g, b = p[..., 0], p[..., 1], p[..., 2]; mx = p[..., :3].max(-1); d = mx - p[..., :3].min(-1) + 1e-9; h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60; return h, d / (mx + 1e-6), mx
def soft(x, a, b): return np.clip((x - a) / (b - a), 0, 1)
def pick(p, hue=None, width=20, sat=(.3, .45), val=(.03, 2.), rects=None):
    """where a cloth is: by its hue, or for black and grey cloth (hue None) by being dull and not brighter than val[1]. rects: (left, top, right, bottom), top-down"""
    h, s, v = hsv(p); m = soft(v, val[0], val[0] + .04) * (1 - soft(v, val[1], val[1] + .06))
    m = m * ((1 - soft(np.abs((h - hue + 180) % 360 - 180), width, width + 10)) * soft(s, *sat) if hue is not None else 1 - soft(s, *sat))
    if rects:
        H, W = v.shape; z = np.zeros((H, W), np.float32)
        for l, t, r, b in rects: z[int((1 - b) * H):int((1 - t) * H), int(l * W):int(r * W)] = 1
        m = m * z
    return m.astype(np.float32)
def dye(p, m, rgb, gamma=.95):
    """the folds and the weave stay, only the colour changes"""
    l = p[..., :3] @ np.array((.30, .59, .11), np.float32); ref = np.median(l[m > .6]) if (m > .6).any() else .5; t = np.array(rgb, np.float32); new = t * np.power(np.maximum(l / ref, 0), gamma)[..., None]; hi = np.clip(l / ref - 1.25, 0, 1)[..., None]; new = np.minimum(new + (1 - np.minimum(new, 1)) * hi * .30, 1.); q = p.copy(); q[..., :3] = p[..., :3] * (1 - m[..., None]) + new * m[..., None]; return q
def ink(shape, me, faces, uv, pad=3, height=None):
    """a picture that is 1 where these faces lie; with height, an array of the same size, it is filled with how high every dot sits on the figure"""
    H, W = shape; z = np.zeros((H, W), bool)
    for f in faces:
        q = [uv[i].uv for i in me.polygons[f].loop_indices]; tall = [me.vertices[i].co.z for i in me.polygons[f].vertices]
        for k in range(1, len(q) - 1):
            a, b, c = ((q[i][0] * W, q[i][1] * H) for i in (0, k, k + 1)); x0, x1 = max(int(min(a[0], b[0], c[0])) - 1, 0), min(int(max(a[0], b[0], c[0])) + 2, W); y0, y1 = max(int(min(a[1], b[1], c[1])) - 1, 0), min(int(max(a[1], b[1], c[1])) + 2, H); d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0: continue
            X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); u = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d; v = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d; hit = (u >= -.02) & (v >= -.02) & (u + v <= 1.02); z[y0:y1, x0:x1] |= hit
            if height is not None: height[y0:y1, x0:x1][hit] = (u * tall[0] + v * tall[k] + (1 - u - v) * tall[k + 1])[hit]
    for _ in range(pad): z = z | np.roll(z, 1, 0) | np.roll(z, -1, 0) | np.roll(z, 1, 1) | np.roll(z, -1, 1)
    return z

# ---------- the rig
def turn(rig, name, axis, degrees):
    """turns a posed bone about an axis of the whole figure, at its own joint"""
    b = rig.pose.bones[name]; h = b.head.copy(); b.matrix = Matrix.Translation(h) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def relax(rig, fingers, thighs=0., spread=None):
    """hands half closed, as hanging hands are, and the feet under the hips. fingers: {side: four lists of joints, index first}"""
    for side, rows in fingers.items():
        P = rig.pose.bones; hand = P["hand" + side].head; along = (P[rows[1][0]].head - hand).normalized(); across = (P[rows[0][0]].head - P[rows[3][0]].head).normalized(); palm = along.cross(across).normalized()
        if palm.z > 0: palm = -palm
        axis = along.cross(palm).normalized()
        for i, joints in enumerate(rows):
            for n, a in zip(joints, (15 + 3 * i, 24 + 2 * i, 14)): turn(rig, n, axis, a)
    if thighs:
        for s, k in (("L", 1), ("R", -1)): d = 1 if rig.pose.bones["thigh" + s].head.x > 0 else -1; turn(rig, "thigh" + s, V((0, 1, 0)), thighs * d); turn(rig, "foot" + s, V((0, 1, 0)), -thighs * d)
def settle(rig, objs):
    """the pose becomes the shape the figure rests in"""
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in objs: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')

# ---------- one picture for a person
class Sheet:
    def __init__(s, w, h, fill=(.5, .5, .5, 1.)): s.w, s.h = w, h; s.a = np.ones((h, w, 4), np.float32) * np.array(fill, np.float32)
    def put(s, p, x, y, w, h, src=(0, 0, 1, 1)):
        """lays the part src (u0, v0, u1, v1) of picture p on the field x, y, w, h"""
        H, W = p.shape[:2]; c = p[int(src[1] * H):max(int(src[3] * H), int(src[1] * H) + 1), int(src[0] * W):max(int(src[2] * W), int(src[0] * W) + 1)]; s.a[y:y + h, x:x + w] = shrink(c, w, h)
def move_uv(o, field, sheet, src=(0, 0, 1, 1), faces=None):
    x, y, w, h = field; W, H = sheet; uv = o.data.uv_layers.active.data; pad = 1.5
    for f in (o.data.polygons if faces is None else [o.data.polygons[i] for i in faces]):
        for i in f.loop_indices:
            u, v = uv[i].uv; u = min(max((u - src[0]) / (src[2] - src[0]), 0), 1); v = min(max((v - src[1]) / (src[3] - src[1]), 0), 1); uv[i].uv = ((x + pad + u * (w - 2 * pad)) / W, (y + pad + v * (h - 2 * pad)) / H)

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def thin(o, ratio, name=None):
    """a copy with fewer triangles"""
    c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c)
    if name: c.name = name
    if ratio <= 0: c.data.clear_geometry(); return c
    if ratio < 1: m = c.modifiers.new("d", 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True; me = bpy.data.meshes.new_from_object(c.evaluated_get(bpy.context.evaluated_depsgraph_get())); c.modifiers.clear(); c.data = me
    return c
def join(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join() if len(objs) > 1 else None; o = objs[0]; o.name = o.data.name = name; return o
def assemble(kind, name, mats):
    """the three versions of a figure. kind: (mesh, number of its material, share of the triangles kept in each version)"""
    lods = []
    for l in range(3):
        objs = []
        for ob, k, keep in kind:
            c = thin(ob, keep[l]); c.data.materials.clear(); objs.append(c)
            for m in mats: c.data.materials.append(m)
            for f in c.data.polygons: f.material_index = k; f.use_smooth = True
        lods.append(join(objs, "%s_LOD%d" % (name, l)))
    return lods
MOVED = {"hips", "spine", "chest", "head"} | {b + s for b in ("arm", "fore", "hand", "thigh", "shin", "foot") for s in "LR"}      # what CrewBody turns
def few_bones(rig, objs):
    """gives the skin of every bone that never moves (fingers, face, neck) to the nearest one that does"""
    up = {}
    for b in rig.data.bones:
        a = b
        while a and a.name not in MOVED: a = a.parent
        up[b.name] = a.name if a else "hips"
    above = {n: next((p.name for p in rig.data.bones[n].parent_recursive if p.name in MOVED), None) for n in MOVED}
    for o in objs:
        name = {g.index: up.get(g.name, "hips") for g in o.vertex_groups}; to = {}
        for v in o.data.vertices:
            w = {}
            for g in v.groups: w[name[g.group]] = w.get(name[g.group], 0) + g.weight
            t = sum(w.values()) or 1
            for n, x in w.items(): to.setdefault(n, []).append((v.index, x / t))
        o.vertex_groups.clear()
        for n in sorted(MOVED):
            g = o.vertex_groups.new(name=n)
            for i, x in to.get(n, ()): g.add([i], x, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT'); E = rig.data.edit_bones
    for n, p in above.items(): E[n].use_connect = False; E[n].parent = E[p] if p else None
    for b in list(E):
        if b.name not in MOVED: E.remove(b)
    bpy.ops.object.mode_set(mode='OBJECT')
def write(rig, lods, path):
    few_bones(rig, lods)
    for o in lods: o.parent = rig; o.modifiers.clear(); m = o.modifiers.new("a", 'ARMATURE'); m.object = rig
    keep = set(lods) | {rig}
    for o in list(bpy.context.scene.objects):
        if o not in keep: bpy.data.objects.remove(o)
    for o in lods: bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.material_slot_remove_unused()
    rig.name = "Rig"; bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', use_mesh_modifiers=False, apply_scale_options='FBX_SCALE_UNITS')
