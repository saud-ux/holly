"""People made with MakeHuman (MPFB) for the game; the parts it ships are CC0:
blender -b -P human.py -- <asset folder> <targets folder> <out folder> <theme 0|1>_<number> ..."""
import bpy, sys, os, time, bmesh, numpy as np
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import *
from bl_ext.user_default.mpfb.services.humanservice import HumanService as H
from bl_ext.user_default.mpfb.services.targetservice import TargetService as T
NAMES = dict(pelvis="hips", spine_02="spine", spine_03="chest", head="head")
for s, t in (("l", "L"), ("r", "R")): NAMES.update({"upperarm_" + s: "arm" + t, "lowerarm_" + s: "fore" + t, "hand_" + s: "hand" + t, "thigh_" + s: "thigh" + t, "calf_" + s: "shin" + t, "foot_" + s: "foot" + t})
BLACK, DARK, BROWN, CHESTNUT, BLOND, SAND, GREY, WHITE, RED = (.045, .04, .04), (.09, .065, .05), (.17, .11, .075), (.27, .15, .09), (.62, .47, .28), (.42, .30, .19), (.38, .37, .36), (.72, .71, .69), (.42, .17, .08)
TAN, INK, COAL, SNOW, CLAY = (.52, .27, .12), (.05, .05, .055), (.15, .16, .18), (.80, .80, .78), (.27, .17, .11)
A, B, C = "african", "caucasian", "asian"
# man or woman, age (.5 is 25 years, 1 is 90), muscle, weight, (African, Caucasian, Asian), skin, skin tone, eyes, hair, its colour, eyebrows, clothes, how they are dyed, shoes, face
EVERYDAY = [
    (1, .52, .60, .50, (.2, .6, .2), "young_caucasian_male2", (.86, .78, .70), "brown", "short02", DARK, 1, "male_casualsuit05", "", TAN, dict(oval=.4)),
    (0, .47, .50, .44, (.1, .8, .1), "young_caucasian_female", (.95, .88, .82), "brownlight", "long01", BROWN, 2, "female_casualsuit01", "", CLAY, dict(oval=.5)),
    (1, .50, .65, .52, (.95, .05, 0), "young_african_male", (1.05, 1, .98), "brown", "short01", BLACK, 1, "male_casualsuit02", "", INK, dict(square=.4)),
    (0, .55, .52, .50, (.6, .3, .1), "young_african_female", (1.1, 1.05, 1.02), "brown", "ponytail01", DARK, 3, "male_casualsuit03", "stripes", CLAY, dict(round=.4)),
    (1, .72, .48, .62, (0, .95, .05), "middleage_caucasian_male", (1, .95, .92), "grey", "short04", GREY, 1, "male_casualsuit01", "", TAN, dict(square=.5)),
    (0, .48, .50, .42, (.05, .15, .8), "young_asian_female", (1, 1, 1), "brown", "long01", BLACK, 4, "female_casualsuit01", "dark", INK, dict(round=.5)),
    (0, .52, .50, .47, (.1, .85, .05), "young_caucasian_female2", (.95, .90, .86), "green", "braid01", CHESTNUT, 5, "male_casualsuit05", "", TAN, dict(oval=.6)),
    (1, .47, .55, .46, (.05, .15, .8), "young_asian_male", (1, .98, .95), "brown", "short04", BLACK, 1, "male_casualsuit04", "", COAL, dict(oval=.3)),
    (1, .48, .58, .48, (.8, .15, .05), "young_african_male", (1.25, 1.18, 1.12), "brownlight", "afro01", BLACK, 1, "male_casualsuit04", "dark", INK, dict(oval=.5)),
    (1, .60, .60, .55, (.15, .75, .10), "middleage_caucasian_male", (.88, .80, .73), "brown", "short01", DARK, 1, "male_casualsuit01", "", INK, dict(rectangular=.5)),
    (0, .74, .45, .56, (0, .9, .1), "middleage_caucasian_female", (1, .97, .95), "blue", "bob02", (.52, .50, .47), 2, "male_casualsuit03", "stripes", CLAY, dict(round=.3)),
    (1, .82, .42, .56, (.9, .1, 0), "old_african_male", (1, 1, 1), "brown", "short01", GREY, 1, "male_casualsuit03", "stripes", TAN, dict(square=.3)),
    (1, .50, .52, .45, (0, 1, 0), "young_caucasian_male", (1, .97, .95), "blue", "short03", SAND, 1, "male_casualsuit06", "", COAL, dict(oval=.4)),
    (0, .50, .52, .46, (0, .95, .05), "young_caucasian_female2", (1, .97, .95), "bluegreen", "ponytail01", RED, 6, "male_casualsuit02", "", INK, dict(triangular=.3)),
    (1, .68, .55, .60, (.1, .35, .55), "middleage_asian_male", (.93, .86, .80), "brown", "short02", BLACK, 1, "male_casualsuit05", "dark", INK, dict(round=.4)),
    (0, .53, .50, .52, (.9, .1, 0), "young_african_female", (1, 1, 1), "brown", "afro01", BLACK, 3, "female_casualsuit01", "", CLAY, dict(round=.4))]
WORKSHOP = [
    (1, .58, .68, .55, (0, 1, 0), "young_caucasian_male", (.96, .90, .86), "blue", "short04", BROWN, 1, "male_worksuit01", "white", TAN, dict(square=.6)),
    (0, .50, .55, .46, (.55, .35, .1), "young_african_female", (1.15, 1.10, 1.06), "brown", "braid01", BLACK, 3, "male_worksuit01", "bands", INK, dict(oval=.4)),
    (1, .50, .66, .52, (1, 0, 0), "young_african_male", (1, 1, 1), "brown", "short01", BLACK, 1, "male_worksuit01", "coal", TAN, dict(rectangular=.4)),
    (0, .48, .55, .46, (.1, .8, .1), "young_caucasian_female", (.93, .88, .84), "brownlight", "ponytail01", CHESTNUT, 2, "male_worksuit01", "shirt", CLAY, dict(oval=.5)),
    (1, .74, .52, .66, (0, 1, 0), "old_caucasian_male", (1, .96, .94), "lightblue", "short04", WHITE, 1, "male_worksuit01", "bands", TAN, dict(round=.5)),
    (0, .54, .54, .48, (0, .2, .8), "young_asian_female", (.97, .95, .93), "brown", "ponytail01", BLACK, 4, "male_casualsuit01", "shirt", INK, dict(oval=.4)),
    (0, .56, .55, .50, (0, 1, 0), "young_caucasian_female2", (1, .97, .95), "green", "ponytail01", BLOND, 6, "male_worksuit01", "coal", TAN, dict(round=.3)),
    (1, .55, .62, .50, (.05, .25, .7), "young_asian_male", (.95, .92, .88), "brown", "short02", BLACK, 1, "male_worksuit01", "white", INK, dict(square=.3)),
    (1, .50, .62, .47, (.7, .25, .05), "young_african_male", (1.3, 1.22, 1.15), "brownlight", "short01", BLACK, 1, "male_worksuit01", "shirt", TAN, dict(oval=.5)),
    (1, .62, .64, .60, (.2, .7, .1), "middleage_caucasian_male", (.84, .76, .69), "brown", "short02", BLACK, 1, "male_worksuit01", "bands", INK, dict(square=.5)),
    (0, .66, .50, .52, (0, .95, .05), "middleage_caucasian_female", (1, .97, .95), "grey", "bob02", SAND, 2, "male_worksuit01", "coal", CLAY, dict(oval=.4)),
    (1, .66, .55, .58, (.9, .1, 0), "middleage_african_male", (1, 1, 1), "brown", "short01", GREY, 1, "male_casualsuit05", "work", INK, dict(round=.4)),
    (1, .52, .58, .50, (.25, .55, .2), "young_caucasian_male2", (.80, .71, .63), "brown", "short01", DARK, 1, "male_worksuit01", "coal", INK, dict(oval=.5)),
    (0, .70, .50, .55, (.85, .15, 0), "middleage_african_female", (1.08, 1.05, 1.02), "brown", "afro01", BLACK, 3, "male_worksuit01", "white", TAN, dict(round=.4)),
    (1, .56, .60, .54, (0, 1, 0), "middleage_caucasian_male", (1, .95, .92), "green", "short04", RED, 1, "male_casualsuit01", "shirt", TAN, dict(rectangular=.4)),
    (0, .50, .55, .46, (.35, .45, .2), "young_caucasian_female", (.82, .73, .65), "brown", "long01", DARK, 5, "male_worksuit01", "shirt", INK, dict(oval=.5))]
SHEET = (2048, 1024); TOP, HEAD, SKIN, SHOES, EYES = (0, 0, 1024, 1024), (1024, 0, 576, 1024), (1600, 512, 448, 512), (1600, 128, 384, 384), (1600, 0, 128, 128); FACE = (.625, .14, 1., .83)

def file(folder, key="diffusetexture"):
    for l in open([folder + "/" + f for f in os.listdir(folder) if f.endswith(".mhmat")][0], encoding="utf8", errors="ignore"):
        if l.lower().startswith(key): f = folder + "/" + l.split(None, 1)[1].strip(); return f if os.path.exists(f) else None
def patch(p, suit):
    """takes the MakeHuman emblem off a shirt: the same place of its back is laid over it"""
    h, w = p.shape[:2]
    def lay(l, t, r, b, dx): Y = slice(int((1 - b) * h), int((1 - t) * h)); X = slice(int(l * w), int(r * w)); d = int(dx * w); p[Y, X] = p[Y, X.start - d:X.stop - d]
    if suit in ("male_casualsuit02", "male_casualsuit04"): lay(.485, .085, .635, .245, .375)
    elif suit == "female_casualsuit01": lay(.70, .14, .885, .32, .52)
    elif suit == "male_casualsuit06":
        for l, t, r, b in ((.44, .085, .63, .22), (.19, .10, .30, .175), (.72, .14, .76, .18)): Y = slice(int((1 - b) * h), int((1 - t) * h)); X = slice(int(l * w), int(r * w)); p[Y, X, :3] = np.median(p[Y, X, :3].reshape(-1, 3), axis=0)
    return p
def whole(p, r): h, w = p.shape[:2]; m = np.zeros((h, w), np.float32); m[int((1 - r[3]) * h):int((1 - r[1]) * h), int(r[0] * w):int(r[2] * w)] = 1; return m
def cloth(D, suit, mode, rgb, o):
    p = patch(load(file(D + "clothes/" + suit), 1024), suit); ao = file(D + "clothes/" + suit, "aomaptexture"); h, w = p.shape[:2]; l = p[..., :3] @ np.array((.30, .59, .11), np.float32); rgb = np.array(rgb)
    if suit == "male_worksuit01":
        polo = pick(p, sat=(.10, .16), val=(.55, 2), rects=[(.31, .04, .69, .35)]); overall = pick(p, 220, 28, (.14, .26)); one, two = dict(white=(rgb, SNOW), coal=(rgb, COAL), bands=(rgb, COAL), shirt=((.13, .15, .20), rgb))[mode]; p = dye(dye(p, overall, one), polo, two)
        if mode == "bands":
            z = np.full((h, w), -1., np.float32); ink((h, w), o.data, range(len(o.data.polygons)), o.data.uv_layers.active.data, 0, z); top = max(v.co.z for v in o.data.vertices); z /= top
            for a, b in ((.235, .262), (.290, .317)): m = ((z > a) & (z < b)).astype(np.float32); p = dye(p, m, (.83, .84, .80)); e = (((z > a - .004) & (z <= a)) | ((z >= b) & (z < b + .004))).astype(np.float32); p = dye(p, e, COAL)
    elif suit in ("male_casualsuit02", "male_casualsuit04", "female_casualsuit01"):
        above, below = dict(male_casualsuit02=([(0, 0, 1, .41), (.735, .55, 1, 1)], (0, .41, .735, 1)), male_casualsuit04=([(0, 0, 1, .405)], (0, .405, 1, 1)), female_casualsuit01=([(0, 0, 1, .42), (.72, .55, 1, 1)], (0, .42, .72, 1)))[suit]
        trim = pick(p, 28, 16, (.5, .65)); shirt = pick(p, 214, 26, (.16, .28), (.02, 2), above); p = dye(dye(p, trim, SNOW if mode != "dark" else COAL), shirt, rgb)
        if mode == "dark": p = dye(p, whole(p, below), COAL)
    elif suit == "male_casualsuit03":      # a striped shirt: the stripes stay, in the colour
        m = np.ones((h, w), np.float32) * (1 - pick(p, 208, 26, (.16, .26), (.10, 2))) * soft(l, .02, .05); [m.__setitem__((slice(int((1 - b) * h), int((1 - t) * h)), slice(int(x * w), int(r * w))), 0) for x, t, r, b in ((0, 0, .435, .25), (.15, .25, .435, .585), (.435, 0, .83, .20), (.475, .20, .785, .585))]; low = soft(np.array(l), 0, .55)[..., None]; q = p.copy(); q[..., :3] = rgb * (.62 + .30 * (1 - low)) + (1 - rgb) * low * .75; cut = np.maximum(m, 0)[..., None]; p[..., :3] = p[..., :3] * (1 - cut) + q[..., :3] * cut
    elif suit == "male_casualsuit05":
        coat = pick(p, sat=(.20, .30), val=(.10, .60)); coat[:int(.45 * h), :int(.60 * w)] = 0; under = pick(p, 350, 18, (.30, .45), rects=[(0, 0, 1, .56), (.58, .56, 1, .64)]); p = dye(dye(p, under, SNOW if mode != "work" else COAL), coat, rgb)
        if mode in ("dark", "work"): p = dye(p, whole(p, (0, .55, .62, 1)), COAL)
    elif suit == "male_casualsuit06": m = (1 - soft(hsv(p)[1], .05, .10)) * soft(l, .55, .65); m[:int(.56 * h)] = 0; p = dye(p, m, rgb)
    elif suit == "male_casualsuit01": m = pick(p, 226, 16, (.22, .30), (.14, 2)); m[:, int(.36 * w):int(.70 * w)] = 0; p = dye(p, m, rgb)
    if ao: p[..., :3] *= .35 + .65 * patch(load(ao, 1024), suit)[..., :1]
    return p

def person(D, TG, out, theme, i):
    t0 = time.time(); [bpy.data.objects.remove(x) for x in list(bpy.data.objects)]; name = "Human%s%02d" % (("Everyday", "Workshop")[theme], i); g, age, mus, fat, race, skin, tone, eye, hair, hc, brow, suit, mode, shoe, face = (EVERYDAY, WORKSHOP)[theme][i]; rgb = PALETTE[ORDER[i]]
    body = H.create_human(scale=.1, macro_detail_dict=dict(gender=float(g), age=age, muscle=mus, weight=fat, proportions=.72, height=.6, cupsize=.42, firmness=.6, race=dict(african=race[0], caucasian=race[1], asian=race[2])))
    kin = (A, B, C)[int(np.argmax(race))]
    for k, v in face.items(): T.load_target(body, TG + "head/head-%s.target.gz" % k, weight=v)
    for k, v in (("mouth-corner-puller", .40), ("eyebrows-left-inner-up", .45), ("eyebrows-right-inner-up", .45), ("eyebrows-left-up", .15), ("eyebrows-right-up", .15)): T.load_target(body, TG + "expression/units/%s/%s.target.gz" % (kin, k), weight=v)
    rig = H.add_builtin_rig(body, "game_engine"); parts = dict(skin=body); shoes = "shoes01" if shoe != INK else "shoes04"; brows = "eyebrow%03d" % brow
    for part, kind, f in (("eyes", "Eyes", "eyes/low-poly/low-poly"), ("brows", "Eyebrows", "eyebrows/%s/%s" % (brows, brows)), ("lashes", "Eyelashes", "eyelashes/eyelashes02/eyelashes02"), ("hair", "Hair", "hair/%s/%s" % (hair, hair)), ("top", "Clothes", "clothes/%s/%s" % (suit, suit)), ("shoes", "Clothes", "clothes/%s/%s" % (shoes, shoes))):
        parts[part] = H.add_mhclo_asset(D + f + ".mhclo", body, asset_type=kind, subdiv_levels=0, material_type="MAKESKIN")
    # what the clothes cover is taken away, then every part becomes one plain mesh on the rig
    dg = bpy.context.evaluated_depsgraph_get(); P = {}; bones = {b.name for b in rig.data.bones}
    for part, o in parts.items():
        for md in o.modifiers:
            if md.type in ('ARMATURE', 'SUBSURF'): md.show_viewport = False
        dg.update(); n = bpy.data.objects.new(part, bpy.data.meshes.new_from_object(o.evaluated_get(dg))); bpy.context.scene.collection.objects.link(n); n.matrix_world = o.matrix_world.copy(); P[part] = n
        for q in o.vertex_groups: n.vertex_groups.new(name=q.name)
        for q in [q for q in n.vertex_groups if q.name not in bones]: n.vertex_groups.remove(q)
        for q in n.vertex_groups: q.name = NAMES.get(q.name, q.name)
    for o in list(parts.values()): bpy.data.objects.remove(o)
    for b in rig.data.bones: b.name = NAMES.get(b.name, b.name)
    for o in list(bpy.context.scene.objects):
        if o is not rig and o not in P.values(): bpy.data.objects.remove(o)
    bm = bmesh.new(); bm.from_mesh(P["shoes"].data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if (P["shoes"].matrix_world @ v.co).z > .135], context='VERTS'); bm.to_mesh(P["shoes"].data); bm.free()      # no socks through the trousers
    for n in P.values(): n.parent = rig; md = n.modifiers.new("a", 'ARMATURE'); md.object = rig
    bpy.context.view_layer.update(); k = (1.60 if g else 1.535) / rig.data.bones["head"].head_local.z; rig.scale = (k,) * 3; bpy.context.view_layer.update(); bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = rig; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    wide = abs(rig.data.bones["footL"].head_local.x), abs(rig.data.bones["thighL"].head_local.x); relax(rig, {t: [["%s_%02d_%s" % (f, j, s) for j in (1, 2, 3)] for f in ("index", "middle", "ring", "pinky")] for s, t in (("l", "L"), ("r", "R"))}, max(0., math.degrees(math.atan((wide[0] - .105) / .85)))); settle(rig, list(P.values()))
    # pictures
    sheet = Sheet(*SHEET); sheet.put(cloth(D, suit, mode, rgb, P["top"]), *TOP); sk = load(file(D + "skins/" + skin), 2048); sk[..., :3] = sk[..., :3] ** (.76 if "african" in skin else 1.) * np.array(tone, np.float32);      # the game would show dark skin nearly black
    sheet.put(sk, *HEAD, FACE); sheet.put(sk, *SKIN); sheet.put(load(D + "eyes/materials/" + eye + "_eye.png", 512), *EYES)
    q = load(file(D + "clothes/" + shoes), 512); m = soft(q[..., :3].max(-1), .02, .06) * (1 - pick(q, 250, 25, (.03, .06), (.35, 2))); sheet.put(dye(q, m, shoe, .8), *SHOES)
    save(out + name + ".jpg", sheet.a); n = Sheet(1024, 512, (.5, .5, 1, 1)); nm = file(D + "clothes/" + suit, "normalmaptexture"); n.put(load(nm, 1024), 0, 0, 512, 512) if nm else None; save(out + name + "_n.jpg", n.a, 95)
    hs = Sheet(1024, 512, (0, 0, 0, 0)); q = load(file(D + "hair/" + hair), 1024); full = q[..., 3] > .3; l = q[..., :3].mean(-1); ref = max(float(np.median(l[full])), .02); q[..., :3] = np.clip(np.array(hc, np.float32) * np.clip(l / ref, .25, 2.6)[..., None] ** .95, 0, 1); hs.a[..., :3] = hc; hs.put(q, 0, 0, 512, 512)
    for f, x, y in (("eyebrows/" + brows, 512, 256), ("eyelashes/eyelashes02", 512, 0)): q = load(file(D + f), 512); q[..., :3] = np.array(hc, np.float32) * (.75 if y else .35); hs.put(q, x, y, 256, 256)
    save(out + name + "_hair.png", hs.a)
    # where each part looks in them
    u = P["skin"].data.uv_layers.active.data; faces = [], []
    for f in P["skin"].data.polygons: c = sum((u[j].uv for j in f.loop_indices), u[f.loop_start].uv * 0) / f.loop_total; faces[not (c[0] > FACE[0] and FACE[1] < c[1] < FACE[3])].append(f.index)
    move_uv(P["skin"], HEAD, SHEET, FACE, faces[0]); move_uv(P["skin"], SKIN, SHEET, (0, 0, 1, 1), faces[1]); move_uv(P["top"], TOP, SHEET); move_uv(P["eyes"], EYES, SHEET); move_uv(P["hair"], (0, 0, 512, 512), (1024, 512)); move_uv(P["brows"], (512, 256, 256, 256), (1024, 512)); move_uv(P["lashes"], (512, 0, 256, 256), (1024, 512))
    move_uv(P["shoes"], SHOES, SHEET)
    goal = dict(skin=(5200, 2200, 650), eyes=(400, 60, 24), brows=(192, 60, 0), lashes=(368, 0, 0), hair=(3600, 1500, 480), top=(5200, 2100, 720), shoes=(1300, 500, 140)); kind = []
    for part, o in P.items(): n = tris(o); kind.append((o, 1 if part in ("hair", "brows", "lashes") else 0, [min(1, q / n) for q in goal[part]]))
    count = {p: tris(o) for p, o in P.items()}; lods = assemble(kind, name, [bpy.data.materials.new(m) for m in ("Skin", "Hair")]); write(rig, lods, out + name + ".fbx"); print("RESULT %s %s -> %s feet %.3f thighs %.3f, %.0f s" % (name, count, [tris(x) for x in lods], *wide, time.time() - t0), flush=True)

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    for q in a[3:]:
        for attempt in range(5):
            try: person(a[0].rstrip("/") + "/", a[1].rstrip("/") + "/", a[2].rstrip("/") + "/", *map(int, q.split("_"))); break
            except PermissionError: time.sleep(1 + attempt)      # several copies of Blender share the log file of MPFB
