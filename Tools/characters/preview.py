"""Pictures of the crew, to look at before anything goes into the game:
blender -b -P preview.py -- <theme 0|1> <out.png> <samples> <percent> [first] [count] [pose]"""
import bpy, sys, os, math
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit; from kit import V, Matrix, PI
import crew; from base import *
a = sys.argv[sys.argv.index("--") + 1:]; theme, out, samples, pct = int(a[0]), a[1], int(a[2]), int(a[3]); first = int(a[4]) if len(a) > 4 else 0; count = int(a[5]) if len(a) > 5 else 8; kind = a[6] if len(a) > 6 else "down"
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; kit.COLL = sc.collection; kit.MATS.clear()
for n in range(count): kit.XF = Matrix.Translation(((n - (count - 1) / 2) * .80, 0, 0)) @ Matrix.Rotation(math.radians(-n * 2 + count), 4, 'Z'); crew.build(theme, first + n, kind)
kit.XF = Matrix.Identity(4); kit.TAG = "skin"
def light(at, e, size, col=(1, 1, 1)): l = bpy.data.lights.new("l", 'AREA'); l.energy = e; l.size = size; l.color = col; o = bpy.data.objects.new("l", l); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (V((0, 0, 1)) - V(at)).to_track_quat('-Z', 'Y').to_euler()
grid("cyc", [[V((x, y, z)) for x in (-14, 14)] for y, z in [(-9, 0)] + [(3.2 + 1.6 * math.sin(t), 1.6 - 1.6 * math.cos(t)) for t in [PI / 2 * i / 12 for i in range(13)]] + [(4.8, 9)]], paint("floor", (.80, .84, .88), .9), close=False, sub=0)
light((-3.2, -4.2, 4.2), 300, 1.9, (1, .97, .93)); light((4.2, -3.2, 2.6), 100, 2.5, (.90, .95, 1)); light((1.5, 3.0, 3.6), 200, 1.6)
c = bpy.data.cameras.new("c"); o = bpy.data.objects.new("c", c); sc.collection.objects.link(o); o.location = (0, -9, 1.25); o.rotation_euler = (V((0, 0, .95)) - o.location).to_track_quat('-Z', 'Y').to_euler(); c.lens = 36 * 9 / (count * .80 + .25); sc.camera = o
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.80, .87, .95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .55
sc.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
for d in p.devices: d.use = d.type == 'OPTIX'
sc.cycles.device = 'GPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
sc.render.resolution_x, sc.render.resolution_y = 1920, int(1920 * 2.12 / (count * .80 + .25)); sc.render.resolution_percentage = pct; sc.view_settings.view_transform = 'Khronos PBR Neutral'
sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True); print("faces", sum(len(o.data.polygons) for o in sc.objects if o.type == 'MESH'))
