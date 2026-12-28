"""People of the Microsoft Rocketbox library (MIT) for the game, in our colours and without helmets:
blender -b -P rocket.py -- <folder of the avatars> <out folder> <theme 0|1>_<number> ..."""
import bpy, sys, os, bmesh, time, numpy as np
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import *
NAMES = {"Pelvis": "hips", "Spine1": "spine", "Spine2": "chest", "Head": "head"}
for s in "LR": NAMES.update({s + " UpperArm": "arm" + s, s + " Forearm": "fore" + s, s + " Hand": "hand" + s, s + " Thigh": "thigh" + s, s + " Calf": "shin" + s, s + " Foot": "foot" + s})
# where the cloth that takes the colour is. The pictures of men and women are laid out differently.
COAT = [(.28, 0, .72, .95), (0, .43, .30, .84), (.70, .43, 1, .84)]; LADY = [(0, .27, 1, .56), (.28, 0, .72, .97)]; BODY = [(.27, 0, .73, .84)]
BLUES = [dict(hue=212, width=24, sat=(.35, .55))]
CLOTH = dict(
    Male_Adult_10=[dict(hue=0, width=9, sat=(.45, .62))], Female_Adult_01=[dict(hue=347, width=14, sat=(.20, .32))], Male_Adult_05=[dict(hue=35, width=14, sat=(.14, .24), val=(.28, 2), rects=[(.28, 0, .72, .76)])], Female_Adult_17=[dict(hue=147, width=32, sat=(.14, .26))],
    Male_Adult_06=[dict(hue=357, width=11, sat=(.45, .62))], Female_Adult_03=[dict(hue=295, width=24, sat=(.35, .5))], Female_Adult_05=[dict(hue=357, width=17, sat=(.06, .13), val=(.35, 2), rects=LADY)], Male_Adult_08=[dict(hue=213, width=20, sat=(.10, .18), val=(.36, 2))],
    Male_Adult_04=[dict(sat=(.42, .55), val=(.02, .30), rects=COAT)], Male_Adult_12=[dict(hue=215, width=26, sat=(.12, .22), val=(.04, .62), rects=COAT)], Male_Adult_21=[], Female_Adult_04=[dict(hue=12, width=20, sat=(.28, .40), val=(.04, .50), rects=LADY)],
    Male_Adult_03=[dict(sat=(.32, .42), val=(.06, .62), rects=COAT)], Female_Adult_12=[dict(sat=(.45, .6), val=(.015, .26), rects=[(0, .20, 1, .50), (.31, 0, .66, .97)])], Female_Adult_06=[dict(hue=47, width=16, sat=(.22, .34), rects=[(0, .31, 1, 1), (.31, 0, .67, .4)])], Male_Adult_16=[dict(hue=218, width=22, sat=(.25, .4), val=(.05, .62), rects=COAT)],
    Construction_Male_07=BLUES + [dict(hue=14, width=20, sat=(.30, .45), rects=BODY)], Construction_Male_08=BLUES + [dict(hue=54, width=26, sat=(.24, .38), rects=BODY)], Construction_Female_01=BLUES + [dict(hue=54, width=26, sat=(.24, .38), rects=BODY)],
    Gardener_Male_01=[dict(hue=25, width=16, sat=(.24, .36), val=(.03, .42))])
DARK = dict(Male_Adult_04=.62, Female_Adult_12=.55, Male_Adult_12=.75, Gardener_Male_01=.85, Female_Adult_04=.85, Male_Adult_03=.8)      # black cloth has more noise than folds
EVERYDAY = ["Male_Adult_10", "Female_Adult_01", "Male_Adult_05", "Female_Adult_17", "Male_Adult_06", "Female_Adult_03", "Female_Adult_05", "Male_Adult_08", "Male_Adult_04", "Male_Adult_12", "Male_Adult_21", "Female_Adult_04", "Male_Adult_03", "Female_Adult_12", "Female_Adult_06", "Male_Adult_16"]
C = "Construction_Male_0"; F = "Construction_Female_01"
WORKSHOP = [(C + "5", 0), (F, "Female_Adult_08"), (C + "3", 0), (C + "6", 0), (C + "2", 0), (F, "Business_Female_04"), (F, "Female_Adult_13"), (C + "4", 0), (C + "8", 0), (C + "7", 0), (F, 0), ("Gardener_Male_01", 0), (C + "2", "Male_Adult_02"), (F, "Female_Adult_11"), (C + "5", "Delivery_Male_01"), (F, "Business_Female_01")]

def split(o, slots, wanted, name):
    c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); c.name = name; bm = bmesh.new(); bm.from_mesh(c.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if slots[f.material_index] != wanted], context='FACES'); bm.to_mesh(c.data); bm.free(); return c
def dominant(o, words):
    ids = {g.index for g in o.vertex_groups if any(w in g.name for w in words)}; good = [False] * len(o.data.vertices)
    for v in o.data.vertices: good[v.index] = sum(g.weight for g in v.groups if g.group in ids) > .5
    return [f.index for f in o.data.polygons if all(good[i] for i in f.vertices)]

def person(folder, out, theme, i):
    t0 = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); colour = ORDER[i]; name = "Rocket%s%02d" % (("Everyday", "Workshop")[theme], i); who, face = (EVERYDAY[i], 0) if theme == 0 else WORKSHOP[i]
    def take(a):
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=folder + a + "/" + a + ".fbx"); new = [o for o in bpy.data.objects if o not in before]; o = next(x for x in new if x.type == 'MESH'); r = next(x for x in new if x.type == 'ARMATURE'); kinds = [m.name.split(".")[0].split("_", 1)[1] for m in o.data.materials]; code = o.data.materials[0].name.split("_")[0]
        for x in (o, r): x.animation_data_clear()      # it would bring the old size and place back
        for b in r.pose.bones: b.matrix_basis = Matrix()
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); r.select_set(True); bpy.context.view_layer.objects.active = r; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); return o, r, kinds, folder + a + "/" + code + "_"
    o, rig, kinds, base = take(who); body = split(o, kinds, "body", "body"); tools = split(o, kinds, "tools", "tools") if "tools" in kinds else None; hbase = base; h, hk = o, kinds
    own_neck = split(o, kinds, "head", "ownhead")
    if face:
        h, r2, hk, hbase = take(face)
    head = split(h, hk, "head", "head"); cards = next((k for k in hk if k in ("opacity", "keffiyeh")), None); hair = split(h, hk, cards, "hair") if cards else None
    # colours
    p = load(base + "body_color.tga", 2048); rgb = PALETTE[colour]
    for c in CLOTH.get(who, BLUES): p = dye(p, pick(p, **c), rgb, DARK.get(who, .95))
    hp = load(hbase + "head_color.tga", 2048)
    if face:      # the hands belong to somebody else: give them the skin of the new neck
        def neck(ob, pic): m = ink(pic.shape[:2], ob.data, dominant(ob, ["Neck"]) or dominant(ob, ["Head"]), ob.data.uv_layers.active.data, 0); return np.median(pic[m][:, :3], axis=0)
        own = load(base + "head_color.tga", 2048); k = np.clip(neck(head, hp) / np.maximum(neck(own_neck, own), .02), .2, 3.5); m = ink(p.shape[:2], body.data, dominant(body, ["Hand", "Finger"]), body.data.uv_layers.active.data, 6)
        hs, ss, vs = hsv(p); m = m * (soft(ss, .12, .2)) * (1 - soft(np.abs(hs - 18), 26, 36)); p[..., :3] = p[..., :3] * (1 - m[..., None]) + np.clip(p[..., :3] * k, 0, 1) * m[..., None]
        # the new neck may end higher than the collar is open: let it go on under the shirt
        bm = bmesh.new(); bm.from_mesh(head.data); ring = [e for e in bm.edges if e.is_boundary and all(1.33 < v.co.z < 1.60 for v in e.verts)]; g = bmesh.ops.extrude_edge_only(bm, edges=ring); vs_ = [v for v in g["geom"] if isinstance(v, bmesh.types.BMVert)]
        cen = sum((v.co for v in vs_), V()) / max(len(vs_), 1)
        for v in vs_: v.co = v.co + V(((cen.x - v.co.x) * .06, (cen.y - v.co.y) * .02, -.09))
        bm.to_mesh(head.data); bm.free()
        for ob in (head, hair):
            if ob: ob.modifiers.clear(); md = ob.modifiers.new("a", 'ARMATURE'); md.object = rig; ob.parent = rig
    sheet = Sheet(2048, 1024); sheet.put(p, 0, 0, 1024, 1024); sheet.put(hp, 1024, 0, 1024, 1024); save(out + name + ".jpg", sheet.a)
    n = Sheet(1024, 512, (.5, .5, 1, 1)); n.put(load(base + "body_normal.tga"), 0, 0, 512, 512); n.put(load(hbase + "head_normal.tga"), 512, 0, 512, 512); save(out + name + "_n.jpg", n.a, 95)
    move_uv(body, (0, 0, 1024, 1024), (2048, 1024)); move_uv(head, (1024, 0, 1024, 1024), (2048, 1024))
    if hair: hp2 = load(hbase + cards + "_color.tga", 512); hp2[..., :3] = np.clip(hp2[..., :3] * (1.35 if cards == "opacity" else 1.), 0, 1); save(out + name + "_hair.png", hp2)
    tp = out + "RocketTools.png"
    if tools and not os.path.exists(tp): save(tp, load(base + "tools_color.tga", 512))
    # a natural stance
    for b in rig.data.bones:
        k = b.name.replace("Bip01 ", "")
        if k in NAMES:
            for ob in (body, head, hair, tools):
                if ob and b.name in ob.vertex_groups: ob.vertex_groups[b.name].name = NAMES[k]
            b.name = NAMES[k]
    every = [x for x in (body, head, hair, tools) if x]
    for x in every: x.modifiers.clear(); md = x.modifiers.new("a", 'ARMATURE'); md.object = rig
    relax(rig, {s: [["Bip01 %s Finger%d%s" % (s, f, j) for j in ("", "1", "2")] for f in (1, 2, 3, 4)] for s in "LR"})
    for s, x in (("L", 1), ("R", -1)):      # a trace of a smile
        for b, up, side in (("MouthCorner", .0030, .0016), ("Cheek", .0014, .0004), ("Upperlip", .0006, 0)):
            q = rig.pose.bones.get("Bip01 " + s + b)
            if q: sg = 1 if q.head.x > 0 else -1; q.matrix = Matrix.Translation(V((side * sg, 0, up))) @ q.matrix; bpy.context.view_layer.update()
    settle(rig, every); mats = [bpy.data.materials.new(m) for m in ("Skin", "Hair", "Tools")]
    solid, fine = (1, .42, .15), (1, .55, .22); lods = assemble([(body, 0, solid), (head, 0, fine)] + ([(hair, 1, fine)] if hair else []) + ([(tools, 2, solid)] if tools else []), name, mats)
    write(rig, lods, out + name + ".fbx"); print("RESULT %s triangles %s, %.0f s" % (name, [tris(x) for x in lods], time.time() - t0), flush=True)

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    for q in a[2:]: person(a[0].rstrip("/") + "/", a[1].rstrip("/") + "/", *map(int, q.split("_")))
