"""A row of finished people, or only their faces when the picture is called *_face.png: blender -b -P preview.py -- <folder> <picture.png> <name> ..."""
import bpy, sys, os, math
from mathutils import Vector as V
a = sys.argv[sys.argv.index("--") + 1:]; folder, out, names = a[0].rstrip("/") + "/", a[1], a[2:]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; n = len(names); near = out.endswith("_face.png"); gap = .42 if near else .95
def material(name, pic, normal=None, cut=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; i = t.nodes.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(pic); t.links.new(i.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .7
    if cut: t.links.new(i.outputs[1], b.inputs["Alpha"])
    if normal: j = t.nodes.new("ShaderNodeTexImage"); j.image = bpy.data.images.load(normal); j.image.colorspace_settings.name = 'Non-Color'; k = t.nodes.new("ShaderNodeNormalMap"); t.links.new(j.outputs[0], k.inputs[1]); t.links.new(k.outputs[0], b.inputs["Normal"])
    return m
for i, w in enumerate(names):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=folder + w + ".fbx"); new = [o for o in bpy.data.objects if o not in old]
    for o in new:
        if o.type == 'MESH' and not o.name.split(".")[0].endswith("LOD0"): bpy.data.objects.remove(o); continue
        if o.type == 'MESH':
            for k, s in enumerate(o.material_slots):
                q = s.material.name.split(".")[0]
                if q == "Hair" and not os.path.exists(folder + w + "_hair.png"): continue
                s.material = material(w + q, folder + w + ".jpg", folder + w + "_n.jpg") if q == "Skin" else material(w + q, folder + w + "_hair.png", cut=True) if q == "Hair" else material(q, folder + "RocketTools.png")
        if o.type == 'ARMATURE': o.location.x += (i - (n - 1) / 2) * gap; o.rotation_euler.z += math.radians((n / 2 - i) * 2)
def light(at, e, size): l = bpy.data.lights.new("l", 'AREA'); l.energy = e; l.size = size; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (V((0, 0, 1)) - V(at)).to_track_quat('-Z', 'Y').to_euler()
light((-3, -4.5, 4), 420, 2); light((4, -3.5, 2.6), 170, 2.5); light((0, 3, 3.6), 200, 2)
c = bpy.data.cameras.new("c"); o = bpy.data.objects.new("c", c); sc.collection.objects.link(o); o.location = (0, -9, 1.7 if near else 1.25); o.rotation_euler = (V((0, 0, 1.64 if near else .93)) - o.location).to_track_quat('-Z', 'Y').to_euler(); c.lens = 36 * 9 / (n * gap + (.3 if not near else 0)); sc.camera = o
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.70, .74, .80, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
sc.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
for d in p.devices: d.use = d.type == 'OPTIX'
sc.cycles.device = 'GPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1920, int(1920 * (.56 if near else 2.05) / (n * gap + (.3 if not near else 0))); sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -.25; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
