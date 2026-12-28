"""Puts the colours of all figures into one small picture, so that the whole crew shares a single material:
blender -b -P palette.py -- <out folder of export.py>
A row belongs to a figure and a column to one of its colours. Within a field it goes from shade (below) to light (above). Alpha is the smoothness."""
import bpy, sys, os, json, numpy as np
out = sys.argv[-1]; CELL = 16; N = 32; SHADE = np.array((.40, .37, .43)); P = np.zeros((N * CELL, N * CELL, 4)); P[..., :3] = .5
for f in sorted(os.listdir(os.path.join(out, "colours"))):
    row = (16 if f.startswith("Workshop") else 0) + int(f[-7:-5]); t = np.clip((np.arange(CELL) - 1) / (CELL - 3), 0, 1)[:, None]
    for c, (r, g, b, s) in enumerate(json.load(open(os.path.join(out, "colours", f)))):
        x = np.clip(np.array((r, g, b)) * (SHADE + (1 - SHADE) * t), 0, 1); x = np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-6) ** (1 / 2.4) - .055)
        P[row * CELL:(row + 1) * CELL, c * CELL:(c + 1) * CELL, :3] = x[:, None]; P[row * CELL:(row + 1) * CELL, c * CELL:(c + 1) * CELL, 3] = min(s, .8)
im = bpy.data.images.new("p", N * CELL, N * CELL, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(P.astype(np.float32).ravel()); im.filepath_raw = os.path.join(out, "CrewColours.png"); im.file_format = 'PNG'; im.save(); print("RESULT palette", len(os.listdir(os.path.join(out, "colours"))))
