"""The places people live and work, the street, and what grows round them. One builder per prop id.

    blender -b --factory-startup --python tools/models/town.py -- all
    blender -b --factory-startup --python tools/models/town.py -- house.a shop.sols

Same conventions as batch.py (see _kit.py for axes). Builders here are written in GODOT coordinates
(x right, y up, z towards the street/front) through G() and S(), because the game's code that places
doors, windows, install points and collision is in Godot coordinates and these models must match it.

  * Buildings: pivot is the lot origin (ground level, centre of the footprint); the front faces Godot +Z.
  * Street things and plants: pivot is the foot; the front faces Godot +Z.
"""
import json
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402

k.PALETTE.update({
    # houses
    "wall-cream": (0.86, 0.80, 0.62), "wall-blue": (0.62, 0.70, 0.76), "wall-pink": (0.84, 0.62, 0.54),
    "wall-sage": (0.68, 0.74, 0.58), "wall-white": (0.90, 0.89, 0.84), "wall-tan": (0.74, 0.60, 0.46),
    "roof-red": (0.52, 0.22, 0.17), "roof-grey": (0.30, 0.31, 0.34), "roof-brown": (0.40, 0.29, 0.20), "roof-charcoal": (0.20, 0.20, 0.23),
    "trim": (0.94, 0.92, 0.86), "plinth": (0.48, 0.46, 0.43), "glass": (0.24, 0.34, 0.44), "glass-in": (0.62, 0.78, 0.90),
    "floorboard": (0.50, 0.36, 0.24), "ceiling": (0.92, 0.89, 0.82), "skirting": (0.36, 0.25, 0.16), "gutter": (0.32, 0.32, 0.34),
    "shutter-green": (0.20, 0.36, 0.26), "shutter-blue": (0.20, 0.30, 0.48), "shutter-red": (0.55, 0.18, 0.14),
    "brick": (0.60, 0.32, 0.24), "brick-dark": (0.48, 0.25, 0.19), "chimney-pot": (0.62, 0.38, 0.26),
    "paper-1": (0.86, 0.80, 0.64), "paper-2": (0.74, 0.80, 0.70), "paper-3": (0.88, 0.74, 0.70), "paper-4": (0.80, 0.82, 0.86),
    "fabric-1": (0.36, 0.42, 0.50), "fabric-2": (0.55, 0.30, 0.22), "fabric-3": (0.42, 0.50, 0.30), "fabric-4": (0.60, 0.50, 0.32),
    "rug": (0.55, 0.25, 0.22), "rug-edge": (0.80, 0.70, 0.45), "wood": (0.42, 0.28, 0.16), "wood-light": (0.66, 0.50, 0.32),
    "tv": (0.15, 0.15, 0.16), "tv-screen": (0.30, 0.40, 0.42), "lampshade": (0.95, 0.86, 0.62), "brass": (0.78, 0.62, 0.25),
    "book-1": (0.60, 0.15, 0.12), "book-2": (0.18, 0.30, 0.50), "book-3": (0.25, 0.42, 0.25), "book-4": (0.85, 0.75, 0.40),
    "ink": (0.12, 0.12, 0.14), "label": (0.95, 0.94, 0.88), "steel": (0.62, 0.64, 0.66), "concrete": (0.68, 0.67, 0.64),
    "door-green": (0.24, 0.34, 0.22), "corrugated": (0.70, 0.72, 0.72), "beige-box": (0.82, 0.74, 0.56),
})
M = k.mat


# ---------------------------------------------------------------------------------------- Godot-space helpers
def G(x, y, z):
    """A Godot position as a Blender one."""
    return (x, -z, y)


def S(x, y, z):
    """A Godot size as a Blender one."""
    return (x, z, y)


def gbox(name, c, s, colour, bevel=0.0, rot_y=0.0):
    o = k.box(name, G(*c), S(*s), M(colour), bevel=bevel)
    if rot_y:
        o.rotation_euler = (0, 0, rot_y)
    return o


def gcyl(name, base, r, h, colour, sides=10, r2=None):
    """Upright (Godot +Y) cylinder or cone standing on `base`."""
    x, y, z = base
    if r2 is None:
        return k.cylinder(name, G(x, y + h / 2, z), r, h, M(colour), sides=sides)
    return k.cone(name, G(x, y + h / 2, z), r, r2, h, M(colour), sides=sides)


def poly(name, verts, faces, colour):
    """A mesh from Godot-space vertices and faces (any winding: normals are recalculated outward)."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([G(*v) for v in verts], [], faces)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(M(colour))
    for p in me.polygons:
        p.use_smooth = False
    return o


def slab(name, a, b, c, d, thick, colour):
    """A thick quad (roof plane, awning): corners a-b-c-d in Godot space, extruded `thick` along its normal."""
    from mathutils import Vector
    A, B, C, D = (Vector(p) for p in (a, b, c, d))
    n = (B - A).cross(D - A).normalized() * thick
    top = [A, B, C, D]
    bot = [p - n for p in top]
    verts = [tuple(p) for p in top + bot]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    return poly(name, verts, faces, colour)


def label(name, body, c, size, colour, face="+Z", extrude=0.003):
    rot = {"+Z": (math.pi / 2, 0, 0), "-Z": (math.pi / 2, 0, math.pi), "+X": (math.pi / 2, 0, math.pi / 2),
           "-X": (math.pi / 2, 0, -math.pi / 2), "up": (0, 0, 0)}[face]
    return k.text(name, body, G(*c), size, M(colour), rotation=rot, extrude=extrude)


# ======================================================================================== houses
# Footprint, walls, door and windows match TownBuilder.HouseMesh exactly (collision is still built there):
# 8 x 7 m, walls 0.2 thick, floor 0.15 up, door gap 1.1 wide in the middle of the front (+Z) wall,
# windows 1.3 x 1.0 centred at x = +-2.5, y = 1.7 front and back. The junction box and drop-wire clips go on the
# front wall at x = -3.6, so nothing stands proud there. The furniture is house.interior-a..d (ROOM1), placed by the game.
F, T, W, D = 0.15, 0.2, 8.0, 7.0

HOUSES = {
    #        wall          roof            shutters         wall h  paper     fabric      extras
    "a": ("wall-cream", "roof-red", "shutter-green", 3.0, "paper-1", "fabric-1", {"shutters", "canopy"}),
    "b": ("wall-blue", "roof-grey", None, 3.5, "paper-2", "fabric-2", {"clapboard", "porch"}),
    "c": ("wall-pink", "roof-brown", "shutter-blue", 3.0, "paper-3", "fabric-3", {"shutters", "canopy", "side-chimney"}),
    "d": ("wall-sage", "roof-red", None, 3.5, "paper-4", "fabric-4", {"brick-dado", "canopy"}),
    "e": ("wall-white", "roof-charcoal", "shutter-red", 3.0, "paper-2", "fabric-2", {"clapboard", "dormer", "shutters"}),
    "f": ("brick", "roof-grey", None, 3.5, "paper-1", "fabric-1", {"porch", "white-trim"}),
}


def window(name, x, z, out, wall_colour, shutters=None, w=1.3, h=1.0, y=1.7, side=False):
    """A window in a front/back wall (out = +1 front, -1 back) or a side wall (side=True, x is the wall, z the centre)."""
    if side:
        sx = out
        gbox(f"{name}-trim", (x + sx * 0.02, y, z), (0.06, h + 0.2, w + 0.2), "trim")
        gbox(f"{name}-glass", (x + sx * 0.05, y, z), (0.03, h, w), "glass")
        gbox(f"{name}-bar", (x + sx * 0.07, y, z), (0.02, h, 0.06), "trim")
        gbox(f"{name}-sill", (x + sx * 0.08, y - h / 2 - 0.08, z), (0.16, 0.07, w + 0.3), "trim")
        gbox(f"{name}-in", (x - sx * (T + 0.03), y, z), (0.02, h, w), "glass-in")
        return
    zo = out * (D / 2)
    gbox(f"{name}-trim", (x, y, zo + out * 0.02), (w + 0.2, h + 0.2, 0.06), "trim")
    gbox(f"{name}-glass", (x, y, zo + out * 0.05), (w, h, 0.03), "glass")
    gbox(f"{name}-mullion", (x, y, zo + out * 0.07), (0.06, h, 0.02), "trim")
    gbox(f"{name}-transom", (x, y + 0.2, zo + out * 0.07), (w, 0.05, 0.02), "trim")
    gbox(f"{name}-sill", (x, y - h / 2 - 0.08, zo + out * 0.09), (w + 0.3, 0.07, 0.18), "trim")
    if shutters:
        for s in (-1, 1):
            gbox(f"{name}-shutter{s}", (x + s * (w / 2 + 0.2), y, zo + out * 0.04), (0.34, h + 0.15, 0.04), shutters)
            for i in range(4):
                gbox(f"{name}-slat{s}{i}", (x + s * (w / 2 + 0.2), y - 0.38 + i * 0.25, zo + out * 0.065), (0.3, 0.03, 0.012), "ink")
    # seen from indoors: a pale pane on the inside of the wall
    gbox(f"{name}-in-trim", (x, y, zo - out * (T + 0.025)), (w + 0.2, h + 0.2, 0.02), "trim")
    gbox(f"{name}-in", (x, y, zo - out * (T + 0.035)), (w, h, 0.02), "glass-in")


def house(v):
    wall, roof, shut, wh, paper, fabric, extra = HOUSES[v]
    trim_col = "trim"
    # --- shell -----------------------------------------------------------------------------------
    gbox("foundation", (0, -0.3, 0), (W + 0.1, 0.6, D + 0.1), "plinth")
    gbox("floor", (0, F / 2, 0), (W - 2 * T, F, D - 2 * T), "floorboard")
    gbox("wall-back", (0, wh / 2, -D / 2 + T / 2), (W, wh, T), wall)
    gbox("wall-left", (-W / 2 + T / 2, wh / 2, 0), (T, wh, D - 2 * T), wall)
    gbox("wall-right", (W / 2 - T / 2, wh / 2, 0), (T, wh, D - 2 * T), wall)
    for s in (-1, 1):
        gbox(f"wall-front{s}", (s * 2.275, wh / 2, D / 2 - T / 2), (3.45, wh, T), wall)
    lintel = F + 2.05
    gbox("lintel", (0, (lintel + wh) / 2, D / 2 - T / 2), (1.1, wh - lintel, T), wall)
    gbox("ceiling", (0, wh - 0.05, 0), (W - 2 * T, 0.1, D - 2 * T), "ceiling")
    if "clapboard" in extra:  # horizontal boards on every outside wall
        for i in range(int(wh / 0.3)):
            y = 0.25 + i * 0.3
            if y > lintel + 0.05:
                gbox(f"board-f{i}", (0, y, D / 2 + 0.012), (W, 0.04, 0.025), "trim")
            else:
                for s in (-1, 1):
                    gbox(f"board-f{i}{s}", (s * 2.3, y, D / 2 + 0.012), (3.4, 0.04, 0.025), "trim")
            gbox(f"board-b{i}", (0, y, -D / 2 - 0.012), (W, 0.04, 0.025), "trim")
            for s in (-1, 1):
                gbox(f"board-s{i}{s}", (s * (W / 2 + 0.012), y, 0), (0.025, 0.04, D), "trim")
    if "brick-dado" in extra:  # brick up to the window sills
        h = 1.05
        gbox("dado-b", (0, h / 2, -D / 2 - 0.02), (W + 0.04, h, 0.04), "brick")
        for s in (-1, 1):
            gbox(f"dado-s{s}", (s * (W / 2 + 0.02), h / 2, 0), (0.04, h, D + 0.04), "brick")
            gbox(f"dado-f{s}", (s * 2.3, h / 2, D / 2 + 0.02), (3.4, h, 0.04), "brick")
        for s in (-1, 1):
            gbox(f"dado-cap{s}", (s * 2.3, h, D / 2 + 0.03), (3.4, 0.06, 0.06), "concrete")
    if wall == "brick":  # brick courses picked out
        for i in range(int(wh / 0.45)):
            y = 0.2 + i * 0.45
            gbox(f"course-b{i}", (0, y, -D / 2 - 0.006), (W, 0.03, 0.012), "brick-dark")
            for s in (-1, 1):
                gbox(f"course-s{i}{s}", (s * (W / 2 + 0.006), y, 0), (0.012, 0.03, D), "brick-dark")
                if y > lintel:
                    gbox(f"course-f{i}{s}", (s * 2.0, y, D / 2 + 0.006), (4.0, 0.03, 0.012), "brick-dark")
                else:
                    gbox(f"course-f{i}{s}", (s * 2.3, y, D / 2 + 0.006), (3.4, 0.03, 0.012), "brick-dark")
    # corner boards
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"corner{sx}{sz}", (sx * (W / 2 + 0.02), wh / 2, sz * (D / 2 + 0.02)), (0.1, wh, 0.1), trim_col)

    # --- door surround, step, number ---------------------------------------------------------------
    for s in (-1, 1):
        gbox(f"doorpost{s}", (s * 0.62, (F + lintel) / 2 + 0.05, D / 2 + 0.03), (0.12, lintel - F + 0.1, 0.06), trim_col)
    gbox("doorhead", (0, lintel + 0.08, D / 2 + 0.03), (1.4, 0.14, 0.08), trim_col)
    gbox("number-plate", (1.0, 1.55, D / 2 + 0.02), (0.22, 0.16, 0.02), "brass")
    label("number", str(ord(v) - 96 + 10), (1.0, 1.55, D / 2 + 0.035), 0.1, "ink")
    if "canopy" in extra:
        slab("canopy", (-0.9, lintel + 0.45, D / 2), (0.9, lintel + 0.45, D / 2), (0.9, lintel + 0.3, D / 2 + 0.75), (-0.9, lintel + 0.3, D / 2 + 0.75), 0.06, roof)
        for s in (-1, 1):
            k.beam(f"bracket{s}", G(s * 0.8, lintel + 0.05, D / 2), G(s * 0.8, lintel + 0.33, D / 2 + 0.6), 0.05, M(trim_col))
    if "porch" in extra:
        for s in (-1, 1):
            gbox(f"porch-post{s}", (s * 1.1, (lintel + 0.35) / 2, D / 2 + 1.35), (0.14, lintel + 0.35, 0.14), trim_col)
        slab("porch-roof", (-1.4, lintel + 0.75, D / 2), (1.4, lintel + 0.75, D / 2), (1.4, lintel + 0.4, D / 2 + 1.6), (-1.4, lintel + 0.4, D / 2 + 1.6), 0.08, roof)
        gbox("porch-beam", (0, lintel + 0.32, D / 2 + 1.35), (2.4, 0.12, 0.12), trim_col)

    # --- windows: front and back (match the night-light quads), and one each side --------------------
    for x in (-2.5, 2.5):
        window(f"wf{x}", x, 0, 1, wall, shut if "shutters" in extra else None)
        window(f"wb{x}", x, 0, -1, wall, None)
    for s in (-1, 1):
        window(f"ws{s}", s * W / 2, -1.6, s, wall, side=True, w=0.9, h=0.9)

    # --- roof: two slopes with thickness, gable ends closed, ridge, gutters, chimney --------------------
    rw, rd, rise, eave = W + 0.8, D + 0.8, 2.3, 0.0
    hw, hd = rw / 2, rd / 2
    slab("roof-front", (-hw, wh + eave, hd), (hw, wh + eave, hd), (hw, wh + rise, 0), (-hw, wh + rise, 0), 0.12, roof)
    slab("roof-back", (hw, wh + eave, -hd), (-hw, wh + eave, -hd), (-hw, wh + rise, 0), (hw, wh + rise, 0), 0.12, roof)
    # tile courses
    for i in range(1, 6):
        t = i / 6
        y, z = wh + rise * t + 0.02, hd * (1 - t)
        gbox(f"tiles-f{i}", (0, y, z + 0.0), (rw, 0.03, 0.05), "roof-charcoal" if roof != "roof-charcoal" else "roof-grey")
        gbox(f"tiles-b{i}", (0, y, -z), (rw, 0.03, 0.05), "roof-charcoal" if roof != "roof-charcoal" else "roof-grey")
    gbox("ridge", (0, wh + rise + 0.03, 0), (rw + 0.05, 0.12, 0.22), "roof-charcoal" if roof != "roof-charcoal" else "roof-grey")
    for s in (-1, 1):  # gable triangles in the wall colour, with a little vent
        x = s * (W / 2)
        eaves_y = wh + rise * (1 - (D / 2) / hd) - 0.1
        poly(f"gable{s}", [(x, wh, -D / 2), (x, wh, D / 2), (x, eaves_y, D / 2), (x, wh + rise - 0.1, 0), (x, eaves_y, -D / 2)],
             [(0, 1, 2, 3, 4)], wall)
        gbox(f"gable-vent{s}", (x + s * 0.03, wh + 0.9, 0), (0.04, 0.35, 0.5), "ink")
        for sz in (-1, 1):
            k.beam(f"barge{s}{sz}", G(s * (hw + 0.02), wh - 0.05, sz * hd), G(s * (hw + 0.02), wh + rise + 0.02, 0), 0.08, M(trim_col))
    for sz in (-1, 1):  # the strip of wall between the wall top and the roof's underside at the eaves
        fh = rise * (1 - (D / 2) / hd) - 0.02
        gbox(f"frieze{sz}", (0, wh + fh / 2, sz * (D / 2 - T / 2)), (W, fh, T), wall)
    for s in (-1, 1):
        gbox(f"gutter{s}", (0, wh - 0.05, s * (hd + 0.04)), (rw, 0.1, 0.1), "gutter")
        gbox(f"downpipe{s}", (s * (W / 2 + 0.15), (wh - 0.05) / 2, s * (hd - 0.1)), (0.08, wh, 0.08), "gutter")
    cx, cz = (2.6, -1.2) if "side-chimney" not in extra else (-W / 2 - 0.25, -0.8)
    ch_base = wh + 0.6 if "side-chimney" not in extra else 0.0
    ch_h = (wh + 1.6 + 0.9) - ch_base
    gbox("chimney", (cx, ch_base + ch_h / 2, cz), (0.7, ch_h, 0.7), "brick")
    gbox("chimney-cap", (cx, ch_base + ch_h + 0.04, cz), (0.82, 0.08, 0.82), "concrete")
    for i, dx in enumerate((-0.15, 0.15)):
        gcyl(f"pot{i}", (cx + dx, ch_base + ch_h + 0.08, cz), 0.09, 0.3, "chimney-pot", sides=8)
    if "dormer" in extra:  # a small dormer on the front slope
        y0, z0 = wh + rise * 0.35, hd * 0.65
        gbox("dormer", (1.6, y0 + 0.45, z0 - 0.2), (1.4, 0.9, 1.2), wall)
        gbox("dormer-glass", (1.6, y0 + 0.45, z0 + 0.41), (0.9, 0.6, 0.03), "glass")
        gbox("dormer-trim", (1.6, y0 + 0.45, z0 + 0.4), (1.05, 0.75, 0.03), trim_col)
        slab("dormer-roof-l", (0.8, y0 + 0.9, z0 + 0.45), (1.6, y0 + 1.25, z0 + 0.45), (1.6, y0 + 1.25, z0 - 0.8), (0.8, y0 + 0.9, z0 - 0.8), 0.06, roof)
        slab("dormer-roof-r", (1.6, y0 + 1.25, z0 + 0.45), (2.4, y0 + 0.9, z0 + 0.45), (2.4, y0 + 0.9, z0 - 0.8), (1.6, y0 + 1.25, z0 - 0.8), 0.06, roof)

    # --- indoors ----------------------------------------------------------------------------------------
    li = 0.006
    gbox("paper-back", (0, wh / 2, -D / 2 + T + li), (W - 2 * T, wh - 0.1, 0.01), paper)
    for s in (-1, 1):
        gbox(f"paper-side{s}", (s * (W / 2 - T - li), wh / 2, 0), (0.01, wh - 0.1, D - 2 * T), paper)
        gbox(f"paper-front{s}", (s * 2.3, wh / 2, D / 2 - T - li), (3.4 - 0.05, wh - 0.1, 0.01), paper)
    gbox("paper-lintel", (0, (lintel + wh) / 2, D / 2 - T - li), (1.1, wh - lintel - 0.1, 0.01), paper)
    sk = 0.1
    gbox("skirt-back", (0, F + sk / 2, -D / 2 + T + 0.015), (W - 2 * T, sk, 0.02), "skirting")
    for s in (-1, 1):
        gbox(f"skirt-side{s}", (s * (W / 2 - T - 0.015), F + sk / 2, 0), (0.02, sk, D - 2 * T), "skirting")
        gbox(f"skirt-front{s}", (s * 2.3, F + sk / 2, D / 2 - T - 0.015), (3.3, sk, 0.02), "skirting")
    # the furniture is a separate model, one of four layouts per lot (house.interior-a..d below, ROOM1); the ceiling light stays
    gcyl("ceiling-rose", (0, wh - 0.14, 0), 0.08, 0.04, "ceiling", sides=8)
    gcyl("ceiling-shade", (0, wh - 0.45, 0), 0.25, 0.25, "lampshade", sides=8, r2=0.08)
    k.beam("flex", G(0, wh - 0.1, 0), G(0, wh - 0.22, 0), 0.01, M("ink"))


def _house(v):
    return lambda: house(v)


# ======================================================================================== indoors (ROOM1)
# The front room's furniture, one of four layouts (house.interior-a..d) that the game picks per lot by its id
# (World/HouseRooms.cs), which also repapers the house model's "paper-" walls per lot so neighbours don't match.
# Same space as house(): the house's own origin, floor top at y = F, the front door at +Z. Everything is joined into one
# mesh except boxes named "solid-...": the game turns those into the furniture's collision and drops them.
# Keep clear in every layout, because the game's own things stand there:
#   * the hall table's footprint x -3.7..-3.0, z -0.95..-0.05, its top at F + 0.705 (telephone at z -0.25, modem at -0.75);
#   * the left wall from z -0.05 to the front, below 1.1 m: the cable, its staples, the socket (z 0.3) and their twists;
#   * the rug at (1.5, F, -0.9), 2.6 x 1.8: bench jobs are laid out on it, so nothing stands on it;
#   * a lane in from the door (x -0.7..0.7), the resident at (-2.3, F, 2.2), the job sheet on the front wall at x 1.1..1.4;
#   * windows (1.2-2.2 m front and back at x +-2.5; 1.25-2.15 m on the sides at z -1.6): nothing taller than 1.0 under them.
k.PALETTE.update({
    "solid": (1.0, 0.0, 1.0),
    "curtain-gold": (0.80, 0.62, 0.30), "curtain-green": (0.38, 0.48, 0.32), "curtain-rose": (0.76, 0.48, 0.46),
    "curtain-brown": (0.55, 0.38, 0.24),
    "rug-brown": (0.45, 0.30, 0.20), "rug-orange": (0.84, 0.52, 0.24), "rug-green": (0.30, 0.44, 0.32),
    "rug-blue": (0.27, 0.35, 0.54), "rug-cream": (0.88, 0.82, 0.68),
    "leaf-1": (0.24, 0.46, 0.22), "leaf-2": (0.36, 0.56, 0.26), "plate": (0.92, 0.92, 0.88), "clock-face": (0.95, 0.93, 0.86),
    "chrome": (0.80, 0.81, 0.82), "gold": (0.85, 0.70, 0.30), "fire-glow": (1.0, 0.62, 0.24), "page": (0.93, 0.91, 0.84),
    "apple": (0.70, 0.16, 0.12), "orange": (0.95, 0.55, 0.12), "paper-pink": (0.92, 0.72, 0.74), "lamp-amber": (1.0, 0.78, 0.38), "cat-ginger": (0.84, 0.52, 0.26), "wood-dark": (0.28, 0.18, 0.11),
    "cardigan": (0.62, 0.24, 0.30), "cardigan-green": (0.30, 0.48, 0.40), "lamp-green": (0.36, 0.78, 0.30), "slate": (0.30, 0.31, 0.33),
})


def _turn(face, x, z):
    return {"+Z": (x, z), "-Z": (-x, -z), "+X": (z, -x), "-X": (-z, x)}[face]


class At:
    """A piece of furniture standing at (ox, oz) on the floor with its front facing `face` (+Z, -Z, +X or -X).
    Its own coordinates: x across its front, y up from the floor, z forward (out of its front)."""

    def __init__(self, name, ox, oz, face="+Z"):
        self.name, self.ox, self.oz, self.face = name, ox, oz, face

    def p(self, x, y, z):
        rx, rz = _turn(self.face, x, z)
        return (self.ox + rx, F + y, self.oz + rz)

    def s(self, sx, sy, sz):
        return (sz, sy, sx) if self.face in ("+X", "-X") else (sx, sy, sz)

    def box(self, n, c, s, colour, bevel=0.0, rot=0.0):
        return gbox(f"{self.name}-{n}", self.p(*c), self.s(*s), colour, bevel=bevel, rot_y=rot)

    def cyl(self, n, base, r, h, colour, sides=8, r2=None):
        return gcyl(f"{self.name}-{n}", self.p(*base), r, h, colour, sides=sides, r2=r2)

    def beam(self, n, a, b, thick, colour, round_=False):
        return k.beam(f"{self.name}-{n}", G(*self.p(*a)), G(*self.p(*b)), thick, M(colour), round_=round_)

    def disc(self, n, c, r, t, colour, sides=12):
        """A disc facing forward (a plate on its edge, a clock face)."""
        return k.cylinder(f"{self.name}-{n}", G(*self.p(*c)), r, t, M(colour), axis="Y" if self.face in ("+Z", "-Z") else "X", sides=sides)

    def solid(self, c, s):
        o = gbox(f"solid-{self.name}", self.p(*c), self.s(*s), "solid")
        o.hide_render = True
        return o


def sofa(name, ox, oz, face, fabric, w=2.2, seats=2, cushion=None):
    a, d = At(name, ox, oz, face), 0.85
    a.box("base", (0, 0.27, 0), (w, 0.3, d), fabric)
    a.box("back", (0, 0.62, -d / 2 + 0.11), (w, 0.66, 0.22), fabric, bevel=0.03)
    for sx in (-1, 1):
        a.box(f"arm{sx}", (sx * (w / 2 - 0.09), 0.42, 0), (0.18, 0.42, d), fabric, bevel=0.03)
        for sz in (-1, 1):
            a.box(f"foot{sx}{sz}", (sx * (w / 2 - 0.1), 0.06, sz * (d / 2 - 0.08)), (0.06, 0.12, 0.06), "wood-dark")
    cw = (w - 0.36) / seats
    for i in range(seats):
        x = -w / 2 + 0.18 + cw * (i + 0.5)
        a.box(f"seat{i}", (x, 0.47, 0.16), (cw - 0.02, 0.12, 0.5), fabric, bevel=0.03)
        a.box(f"backcush{i}", (x, 0.68, -0.135), (cw - 0.04, 0.42, 0.14), fabric, bevel=0.04)
    if cushion:   # a scatter cushion in another colour, propped in the corner
        a.box("scatter", (-w / 2 + 0.36, 0.66, -0.02), (0.36, 0.34, 0.12), cushion, bevel=0.04, rot=0.25)
    a.solid((0, 0.45, 0), (w, 0.9, d))
    return a


def armchair(name, ox, oz, face, fabric, cushion=None):
    return sofa(name, ox, oz, face, fabric, w=0.95, seats=1, cushion=cushion)


def television(name, ox, oz, face, w=1.0, doors=True):
    """A rented colour set on a cabinet: wood-effect case, screen, two knobs, a rabbit-ears aerial."""
    a = At(name, ox, oz, face)
    a.box("cabinet", (0, 0.25, 0), (w, 0.5, 0.45), "wood")
    if doors:
        for sx in (-1, 1):
            a.box(f"door{sx}", (sx * w / 4, 0.25, 0.228), (w / 2 - 0.04, 0.4, 0.01), "wood-light")
            a.box(f"knob{sx}", (sx * 0.05, 0.27, 0.24), (0.025, 0.04, 0.02), "brass")
    a.box("tv", (0, 0.76, -0.02), (0.68, 0.52, 0.42), "tv", bevel=0.02)
    a.box("screen", (-0.06, 0.77, 0.195), (0.46, 0.38, 0.01), "tv-screen", bevel=0.01)
    a.box("trim", (0.25, 0.76, 0.192), (0.12, 0.46, 0.01), "wood")
    for i in range(2):
        a.disc(f"dial{i}", (0.25, 0.86 - i * 0.12, 0.2), 0.03, 0.02, "chrome", sides=8)
    a.beam("ears-a", (0.0, 1.02, -0.05), (-0.22, 1.42, -0.1), 0.012, "chrome")
    a.beam("ears-b", (0.0, 1.02, -0.05), (0.2, 1.4, -0.08), 0.012, "chrome")
    a.cyl("ears-base", (0.0, 1.02, -0.05), 0.05, 0.03, "tv", sides=8)
    a.box("doily", (-0.28, 1.025, 0.08), (0.12, 0.004, 0.12), "label")
    a.solid((0, 0.5, 0), (w, 1.0, 0.45))
    return a


BOOK = ["book-1", "book-2", "book-3", "book-4"]


def bookcase(name, ox, oz, face, w=1.3, h=0.95, d=0.32, shelves=2, ornament=True):
    a = At(name, ox, oz, face)
    for sx in (-1, 1):
        a.box(f"side{sx}", (sx * (w / 2 - 0.015), h / 2, 0), (0.03, h, d), "wood")
    a.box("top", (0, h - 0.015, 0), (w, 0.03, d), "wood")
    a.box("back", (0, h / 2, -d / 2 + 0.01), (w, h, 0.02), "wood-dark")
    a.box("plinth", (0, 0.04, 0.0), (w - 0.06, 0.08, d - 0.02), "wood")
    gap = (h - 0.11) / shelves
    for r in range(shelves):
        y0 = 0.08 + r * gap
        if r:
            a.box(f"shelf{r}", (0, y0, 0), (w - 0.06, 0.02, d - 0.03), "wood")
        x = -w / 2 + 0.05
        i = r * 5
        while x < w / 2 - 0.12:
            bw = 0.04 + ((i * 7) % 4) * 0.012
            bh = min(gap - 0.05, 0.2 + ((i * 5) % 5) * 0.025)
            a.box(f"book{r}-{i}", (x + bw / 2, y0 + 0.01 + bh / 2, 0.02), (bw, bh, d - 0.1), BOOK[i % 4])
            x += bw + (0.07 if i % 9 == 4 else 0.008)   # now and then a gap where one's been taken out
            i += 1
            if ornament and r == shelves - 1 and x > w / 2 - 0.42:   # the last shelf ends in a china dog, a vase
                a.cyl(f"vase{r}", (w / 2 - 0.16, y0 + 0.01, 0.02), 0.05, 0.18, "plate", sides=8, r2=0.03)
                break
    if ornament:
        a.box("frame", (-w / 4, h + 0.1, 0.0), (0.16, 0.2, 0.02), "gold")
        a.box("photo", (-w / 4, h + 0.1, 0.012), (0.12, 0.15, 0.005), "wall-blue")
        a.cyl("clockish", (w / 4, h, 0.0), 0.06, 0.04, "brass", sides=8)
    a.solid((0, h / 2, 0), (w, h, d))
    return a


def standard_lamp(name, ox, oz, lit=False):
    a = At(name, ox, oz)
    a.cyl("base", (0, 0, 0), 0.16, 0.04, "brass")
    a.cyl("pole", (0, 0.04, 0), 0.02, 1.4, "brass", sides=6)
    a.cyl("shade", (0, 1.32, 0), 0.25, 0.3, "lamp-amber" if lit else "lampshade", sides=8, r2=0.15)
    return a


def plant(name, ox, oz, big=False, base_y=0.0):
    a = At(name, ox, oz)
    r = 0.17 if big else 0.1
    a.cyl("pot", (0, base_y, 0), r, r * 1.6, "chimney-pot", sides=8, r2=r * 1.25)
    a.cyl("soil", (0, base_y + r * 1.55, 0), r * 1.15, 0.02, "wood-dark", sides=8)
    n = 9 if big else 6
    for i in range(n):   # leaves fanned round the stem, rising
        ang = i * 2.4
        rise = base_y + r * 1.6 + 0.05 + i * (0.09 if big else 0.04)
        reach = (0.26 if big else 0.14) * (1 - i / (n + 3))
        a.box(f"leaf{i}", (math.cos(ang) * reach / 2, rise, math.sin(ang) * reach / 2), (reach, 0.015, 0.08 if big else 0.05),
              "leaf-1" if i % 2 else "leaf-2", rot=-ang)
    if big:
        a.cyl("stem", (0, base_y + r * 1.6, 0), 0.015, 0.8, "wood-dark", sides=5)
    return a


def picture(name, x, y, z, face, w, h, sky="wall-blue", land="leaf-1", frame="gold"):
    """A framed picture on a wall: (x, y, z) on the wall's face, facing into the room. A landscape: sky over land."""
    a = At(name, x, z, face)
    a.box("frame", (0, y - F, 0.015), (w, h, 0.03), frame)
    a.box("sky", (0, y - F + h * 0.12, 0.032), (w - 0.08, h * 0.5 - 0.04, 0.005), sky)
    a.box("land", (0, y - F - h * 0.2, 0.032), (w - 0.08, h * 0.36 - 0.02, 0.005), land)
    return a


def wall_clock(name, x, y, z, face, r=0.15, rim="wood"):
    a = At(name, x, z, face)
    a.disc("rim", (0, y - F, 0.02), r, 0.04, rim, sides=14)
    a.disc("face", (0, y - F, 0.042), r * 0.86, 0.005, "clock-face", sides=14)
    a.box("hand-h", (0.02, y - F + 0.03, 0.047), (0.015, r * 0.5, 0.004), "ink", rot=0.6)
    a.box("hand-m", (-0.03, y - F + 0.01, 0.048), (0.01, r * 0.75, 0.004), "ink", rot=-0.9)
    return a


def curtains(name, x, z, face, w, colour, y0=1.1, y1=2.42, side=0.3):
    """Curtains drawn back either side of a window and a pelmet over it. (x, z) is the window's centre on the wall's face."""
    a = At(name, x, z, face)
    for sx in (-1, 1):
        cx = sx * (w / 2 + side / 2 - 0.04)
        a.box(f"panel{sx}", (cx, (y0 + y1) / 2 - F, 0.09), (side, y1 - y0, 0.04), colour)
        for i in (-1, 1):   # two folds standing out of it
            a.box(f"fold{sx}{i}", (cx + i * side / 4, (y0 + y1) / 2 - F, 0.11), (0.05, y1 - y0 - 0.02, 0.04), colour)
        a.box(f"tie{sx}", (cx, 1.45 - F, 0.12), (side + 0.02, 0.05, 0.06), colour)
    a.box("pelmet", (0, y1 + 0.04 - F, 0.1), (w + 2 * side + 0.1, 0.2, 0.1), colour, bevel=0.01)
    return a


def all_curtains(colour):
    for x in (-2.5, 2.5):
        curtains(f"cf{x}", x, D / 2 - T, "-Z", 1.3, colour)
        curtains(f"cb{x}", x, -D / 2 + T, "+Z", 1.3, colour)
    for sx in (-1, 1):
        curtains(f"cs{sx}", sx * (W / 2 - T), -1.6, "+X" if sx < 0 else "-X", 0.9, colour, y0=1.15, y1=2.35, side=0.24)


def rug(main, edge, stripes=None, diamond=None, rings=None):
    """The rug where bench jobs are laid out: 2.6 x 1.8 at (1.5, F, -0.9), lying flat (nothing stands on it)."""
    gbox("rug-border", (1.5, F + 0.006, -0.9), (2.8, 0.012, 2.0), edge)
    gbox("rug", (1.5, F + 0.008, -0.9), (2.6, 0.016, 1.8), main)
    if stripes:
        for i in range(5):
            gbox(f"rug-stripe{i}", (1.5, F + 0.017, -1.6 + i * 0.35), (2.4, 0.004, 0.08), stripes)
        for i in range(14):   # a fringe on the short ends
            for sx in (-1, 1):
                gbox(f"rug-fringe{i}{sx}", (1.5 + sx * 1.44, F + 0.004, -1.75 + i * 0.13), (0.1, 0.006, 0.02), edge)
    if diamond:
        gbox("rug-diamond", (1.5, F + 0.017, -0.9), (0.9, 0.004, 0.9), diamond, rot_y=math.pi / 4)
        gbox("rug-diamond-in", (1.5, F + 0.019, -0.9), (0.45, 0.004, 0.45), edge, rot_y=math.pi / 4)
    if rings:
        for i, (ww, dd) in enumerate(((2.3, 1.5), (1.8, 1.0))):
            gbox(f"rug-ring{i}", (1.5, F + 0.017 + i * 0.002, -0.9), (ww, 0.004, dd), rings if i == 0 else main)
            gbox(f"rug-ring{i}-in", (1.5, F + 0.018 + i * 0.002, -0.9), (ww - 0.12, 0.004, dd - 0.12), main if i == 0 else edge)


def hall_table(style):
    """Where the telephone lives (InstallSite puts it, and the modem, on the top). Same footprint and top in every style."""
    a, top = At("hall", -3.35, -0.5, "+X"), 0.705   # front faces into the room; x along the wall
    wood = "wood-light" if style == "lace" else "wood"
    a.box("top", (0, top - 0.025, 0), (0.9, 0.05, 0.7), wood, bevel=0.008)
    for sx in (-1, 1):
        for sz in (-1, 1):
            if style == "console":
                a.beam(f"leg{sx}{sz}", (sx * 0.4, 0.0, sz * 0.28), (sx * 0.38, top - 0.05, sz * 0.25), 0.035, "wood-dark", round_=True)
            else:
                a.box(f"leg{sx}{sz}", (sx * 0.4, (top - 0.05) / 2, sz * 0.3), (0.05, top - 0.05, 0.05), wood)
    if style == "drawer":
        a.box("drawer", (0, top - 0.11, 0.02), (0.8, 0.12, 0.62), "wood-light")
        a.box("knob", (0, top - 0.11, 0.34), (0.06, 0.03, 0.03), "brass")
    if style in ("console", "gossip", "lace"):   # a shelf underneath with the directories on it
        a.box("shelf", (0, 0.16, 0), (0.82, 0.02, 0.6), wood)
        for i, c in enumerate(("book-4", "book-2", "book-4")):
            a.box(f"directory{i}", (-0.15 + i * 0.03, 0.2 + i * 0.045, -0.05), (0.3, 0.045, 0.22), c)
    if style == "console":   # a mirror over it, on the wall
        a.box("mirror-frame", (0, 1.65 - F, -0.33), (0.62, 0.8, 0.03), "gold")
        a.box("mirror", (0, 1.65 - F, -0.315), (0.52, 0.7, 0.005), "glass-in")
    if style == "lace":
        a.box("runner", (0, top + 0.002, 0.0), (0.82, 0.004, 0.3), "label")
        a.box("pad", (0.0, top + 0.006, -0.26), (0.18, 0.012, 0.12), "page")
        a.beam("pen", (-0.08, top + 0.014, -0.22), (0.08, top + 0.014, -0.25), 0.012, "book-2", round_=True)
    if style == "gossip":   # a telephone seat: the table with a padded seat at its end and an arm between
        a.box("seat-frame", (-0.73, 0.22, 0), (0.55, 0.44, 0.62), "wood")
        a.box("seat", (-0.73, 0.49, 0.02), (0.5, 0.1, 0.56), "fabric-4", bevel=0.03)
        a.box("seat-arm", (-0.47, 0.6, 0), (0.06, 0.32, 0.6), "wood")
        a.solid((-0.73, 0.3, 0), (0.55, 0.6, 0.62))
    a.solid((0, top / 2, 0), (0.9, top, 0.7))


def side_table(name, ox, oz, lamp=True, extra=None):
    a = At(name, ox, oz)
    a.box("top", (0, 0.55, 0), (0.45, 0.04, 0.45), "wood", bevel=0.006)
    a.box("shelf", (0, 0.15, 0), (0.4, 0.02, 0.4), "wood")
    for sx in (-1, 1):
        for sz in (-1, 1):
            a.box(f"leg{sx}{sz}", (sx * 0.19, 0.27, sz * 0.19), (0.04, 0.54, 0.04), "wood")
    if lamp:
        a.cyl("lamp-base", (0.05, 0.57, -0.05), 0.07, 0.2, "plate", sides=8, r2=0.04)
        a.cyl("lamp-shade", (0.05, 0.75, -0.05), 0.15, 0.2, "lampshade", sides=8, r2=0.09)
    if extra == "papers":
        a.box("papers", (-0.02, 0.18, 0.0), (0.34, 0.05, 0.26), "page")
    a.solid((0, 0.3, 0), (0.45, 0.6, 0.45))


def birdcage(name, ox, oz):
    a = At(name, ox, oz)
    a.cyl("foot", (0, 0, 0), 0.2, 0.03, "brass")
    a.cyl("stand", (0, 0.03, 0), 0.015, 1.1, "brass", sides=6)
    a.cyl("floor", (0, 1.13, 0), 0.18, 0.02, "brass", sides=10)
    for i in range(10):
        ang = i * math.tau / 10
        a.beam(f"bar{i}", (math.cos(ang) * 0.17, 1.14, math.sin(ang) * 0.17), (math.cos(ang) * 0.12, 1.5, math.sin(ang) * 0.12), 0.006, "brass")
    a.cyl("dome", (0, 1.5, 0), 0.12, 0.08, "brass", sides=10, r2=0.02)
    a.beam("perch", (-0.12, 1.24, 0), (0.12, 1.24, 0), 0.01, "wood")
    a.box("budgie", (0.0, 1.29, 0.0), (0.05, 0.07, 0.09), "lamp-green", bevel=0.015)
    a.box("budgie-head", (0.0, 1.33, 0.035), (0.04, 0.04, 0.04), "lamp-green", bevel=0.01)


def fireplace(name, z):
    """A chimney breast on the right wall with a gas fire, a mantel, a mirror and the things people put on mantels."""
    a = At(name, W / 2 - T, z, "-X")
    a.box("breast", (0, 1.6, 0.18), (1.4, 3.3, 0.36), "paper-1").name = "paper-breast"   # papered with the walls (HouseRooms)
    a.box("skirt", (0, 0.05, 0.365), (1.4, 0.1, 0.01), "skirting")
    for sx in (-1, 1):
        a.box(f"post{sx}", (sx * 0.58, 0.55, 0.4), (0.18, 1.1, 0.1), "wood-dark")
    a.box("mantel", (0, 1.13, 0.43), (1.55, 0.06, 0.2), "wood-dark", bevel=0.006)
    a.box("tiles", (0, 0.55, 0.37), (0.98, 1.1, 0.02), "slate")
    a.box("fire", (0, 0.32, 0.43), (0.56, 0.5, 0.12), "chrome", bevel=0.01)
    for i in range(3):
        a.box(f"radiant{i}", (-0.16 + i * 0.16, 0.3, 0.49), (0.1, 0.3, 0.01), "fire-glow")
    a.box("grille", (0, 0.52, 0.495), (0.5, 0.05, 0.01), "ink")
    a.box("hearth", (0, 0.015, 0.62), (1.5, 0.03, 0.5), "slate")
    a.box("mirror-frame", (0, 1.75, 0.37), (0.9, 0.7, 0.03), "gold")
    a.box("mirror", (0, 1.75, 0.385), (0.8, 0.6, 0.005), "glass-in")
    a.box("clock", (0, 1.27, 0.43), (0.22, 0.22, 0.09), "wood", bevel=0.02)
    a.disc("clock-face", (0, 1.28, 0.48), 0.07, 0.005, "clock-face")
    for sx in (-1, 1):
        a.cyl(f"candlestick{sx}", (sx * 0.6, 1.16, 0.43), 0.035, 0.2, "brass", sides=6, r2=0.015)
    for i, c in enumerate(("paper-pink", "page", "book-4")):   # birthday cards
        a.box(f"card{i}", (-0.42 + i * 0.1, 1.24, 0.42 + (i % 2) * 0.03), (0.08, 0.12, 0.004), c, rot=0.3 * (i - 1))
    a.solid((0, 0.6, 0.25), (1.55, 1.2, 0.5))
    a.solid((0, 1.6, 0.18), (1.4, 3.3, 0.36))


def dining(name, ox, oz):
    """A table laid for four, along x: chairs either side (front and back)."""
    a = At(name, ox, oz)
    a.box("top", (0, 0.72, 0), (1.3, 0.04, 0.85), "wood", bevel=0.008)
    for sx in (-1, 1):
        for sz in (-1, 1):
            a.box(f"leg{sx}{sz}", (sx * 0.58, 0.35, sz * 0.36), (0.06, 0.7, 0.06), "wood")
    a.box("runner", (0, 0.742, 0), (1.1, 0.004, 0.3), "label")
    a.cyl("bowl", (0.05, 0.74, 0), 0.14, 0.08, "plate", sides=10, r2=0.18)
    for i, (dx, dz, c) in enumerate(((0.0, 0.0, "apple"), (0.07, 0.05, "orange"), (-0.06, 0.05, "apple"), (0.03, -0.06, "orange"))):
        a.box(f"fruit{i}", (0.05 + dx, 0.84 + (i // 2) * 0.03, dz), (0.07, 0.07, 0.07), c, bevel=0.025)
    a.cyl("vase", (-0.4, 0.74, 0.05), 0.05, 0.22, "glass-in", sides=8, r2=0.03)
    for i in range(3):
        a.box(f"flower{i}", (-0.42 + i * 0.02, 1.0 + i * 0.03, 0.05 + (i - 1) * 0.04), (0.06, 0.06, 0.06), ("paper-pink", "book-4", "apple")[i], bevel=0.02)
    for sz in (-1, 1):
        for sx in (-1, 1):
            c = At(f"{name}-chair{sx}{sz}", ox + sx * 0.36, oz + sz * 0.62, "-Z" if sz > 0 else "+Z")
            c.box("seat", (0, 0.45, 0), (0.42, 0.05, 0.42), "wood")
            c.box("pad", (0, 0.48, 0.01), (0.38, 0.03, 0.36), "fabric-3")
            for lx in (-1, 1):
                for lz in (-1, 1):
                    c.box(f"leg{lx}{lz}", (lx * 0.18, 0.22, lz * 0.18), (0.035, 0.44, 0.035), "wood")
                c.box(f"post{lx}", (lx * 0.18, 0.72, -0.19), (0.035, 0.5, 0.035), "wood")
            c.box("rail", (0, 0.9, -0.19), (0.4, 0.1, 0.025), "wood")
    a.solid((0, 0.38, 0), (1.3, 0.76, 1.7))


def sideboard(name, ox, oz, face, w=1.8):
    a = At(name, ox, oz, face)
    a.box("body", (0, 0.45, 0), (w, 0.74, 0.46), "wood")
    a.box("top", (0, 0.835, 0.0), (w + 0.04, 0.03, 0.48), "wood-dark", bevel=0.006)
    a.box("plinth", (0, 0.04, 0.0), (w - 0.06, 0.08, 0.42), "wood-dark")
    n = 3
    for i in range(n):
        x = -w / 2 + w / n * (i + 0.5)
        a.box(f"door{i}", (x, 0.38, 0.232), (w / n - 0.05, 0.44, 0.01), "wood-light")
        a.box(f"drawer{i}", (x, 0.71, 0.232), (w / n - 0.05, 0.13, 0.01), "wood-light")
        a.box(f"pull{i}", (x, 0.71, 0.243), (0.1, 0.02, 0.015), "brass")
    for i in range(3):   # the best plates, stood up on the back
        a.disc(f"plate{i}", (-0.5 + i * 0.3, 1.0, -0.16), 0.13, 0.015, "plate", sides=14)
        a.disc(f"plate-rim{i}", (-0.5 + i * 0.3, 1.0, -0.15), 0.1, 0.01, "book-2" if i % 2 else "leaf-1", sides=14)
    a.cyl("vase", (0.6, 0.85, 0.02), 0.07, 0.3, "book-2", sides=8, r2=0.04)
    a.cyl("bowl", (-0.15, 0.85, 0.08), 0.12, 0.06, "gold", sides=10, r2=0.15)
    a.solid((0, 0.43, 0), (w, 0.86, 0.48))


def piano(name, ox, oz, face):
    a = At(name, ox, oz, face)
    w = 1.45
    a.box("case", (0, 0.66, -0.1), (w, 1.22, 0.34), "wood-dark")
    a.box("lid", (0, 1.285, -0.08), (w + 0.04, 0.03, 0.4), "wood-dark", bevel=0.006)
    a.box("keybed", (0, 0.72, 0.12), (w - 0.1, 0.06, 0.25), "wood-dark")
    a.box("keys", (0, 0.76, 0.14), (1.22, 0.025, 0.15), "label")
    for i in range(24):
        if i % 7 in (2, 6):
            continue
        a.box(f"black{i}", (-0.58 + i * 0.05, 0.778, 0.11), (0.022, 0.02, 0.09), "ink")
    a.box("fall", (0, 0.81, 0.05), (w - 0.1, 0.06, 0.04), "wood-dark")
    a.box("music", (0, 0.98, 0.07), (0.42, 0.3, 0.01), "page", rot=0.0)
    for sx in (-1, 1):
        a.box(f"cheek{sx}", (sx * (w / 2 - 0.04), 0.4, 0.12), (0.08, 0.8, 0.26), "wood-dark")
        a.box(f"toe{sx}", (sx * (w / 2 - 0.06), 0.04, 0.22), (0.08, 0.08, 0.2), "wood-dark")
        a.cyl(f"sconce{sx}", (sx * 0.62, 1.3, -0.08), 0.03, 0.14, "brass", sides=6, r2=0.015)
    a.box("photo", (-0.35, 1.38, -0.12), (0.14, 0.18, 0.02), "gold")
    a.box("metronome", (0.35, 1.3, -0.12), (0.1, 0.18, 0.08), "wood")
    a.solid((0, 0.65, 0.0), (w, 1.3, 0.55))
    s = At(f"{name}-stool", ox + _turn(face, 0, 0.62)[0], oz + _turn(face, 0, 0.62)[1], face)
    s.box("seat", (0, 0.5, 0), (0.7, 0.07, 0.36), "wood-dark")
    s.box("pad", (0, 0.545, 0), (0.64, 0.03, 0.3), "fabric-4")
    for lx in (-1, 1):
        for lz in (-1, 1):
            s.box(f"leg{lx}{lz}", (lx * 0.3, 0.24, lz * 0.14), (0.04, 0.48, 0.04), "wood-dark")
    s.solid((0, 0.28, 0), (0.7, 0.56, 0.36))


def writing_desk(name, ox, oz, face):
    a = At(name, ox, oz, face)
    a.box("top", (0, 0.73, 0), (1.2, 0.04, 0.55), "wood", bevel=0.006)
    a.box("pedestal", (0.38, 0.36, 0), (0.4, 0.7, 0.5), "wood")
    for i in range(3):
        a.box(f"drawer{i}", (0.38, 0.6 - i * 0.22, 0.252), (0.36, 0.18, 0.01), "wood-light")
        a.box(f"pull{i}", (0.38, 0.6 - i * 0.22, 0.262), (0.08, 0.02, 0.012), "brass")
    for sz in (-1, 1):
        a.box(f"leg{sz}", (-0.55, 0.36, sz * 0.22), (0.05, 0.7, 0.05), "wood")
    a.box("typewriter", (-0.1, 0.81, 0.02), (0.42, 0.12, 0.3), "cardigan-green", bevel=0.02)
    a.box("keys", (-0.1, 0.86, 0.1), (0.36, 0.03, 0.12), "ink")
    a.box("platen", (-0.1, 0.9, -0.08), (0.46, 0.06, 0.06), "ink")
    a.box("sheet", (-0.1, 0.99, -0.1), (0.21, 0.2, 0.005), "page")
    a.box("pile", (0.38, 0.77, 0.05), (0.22, 0.05, 0.3), "page")
    a.cyl("mug", (0.4, 0.75, -0.15), 0.04, 0.09, "plate", sides=8)
    a.solid((0, 0.38, 0), (1.2, 0.76, 0.55))
    c = At(f"{name}-chair", ox + _turn(face, 0, 0.55)[0], oz + _turn(face, 0, 0.55)[1], face)
    c.box("seat", (0, 0.45, 0), (0.42, 0.05, 0.42), "wood")
    for lx in (-1, 1):
        for lz in (-1, 1):
            c.box(f"leg{lx}{lz}", (lx * 0.18, 0.22, lz * 0.18), (0.035, 0.44, 0.035), "wood")
        c.box(f"post{lx}", (lx * 0.18, 0.72, 0.19), (0.035, 0.5, 0.035), "wood")
    c.box("rail", (0, 0.9, 0.19), (0.4, 0.1, 0.025), "wood")
    c.box("cardigan", (0, 0.82, 0.22), (0.44, 0.3, 0.05), "cardigan")


def cat(name, x, y, z):
    """Asleep, curled on whatever it likes."""
    a = At(name, x, z)
    a.box("body", (0, y - F + 0.07, 0), (0.36, 0.14, 0.26), "cat-ginger", bevel=0.06)
    a.box("head", (0.15, y - F + 0.1, 0.07), (0.13, 0.11, 0.12), "cat-ginger", bevel=0.04)
    for sz in (-1, 1):
        a.cyl(f"ear{sz}", (0.17, y - F + 0.15, 0.07 + sz * 0.035), 0.025, 0.04, "cat-ginger", sides=4, r2=0.0)
    a.beam("tail", (-0.16, y - F + 0.03, 0.08), (0.08, y - F + 0.03, 0.16), 0.04, "cat-ginger", round_=True)


def knitting(name, ox, oz):
    a = At(name, ox, oz)
    a.cyl("basket", (0, 0, 0), 0.17, 0.22, "wood-light", sides=10, r2=0.2)
    for i, c in enumerate(("cardigan", "cardigan-green", "book-4")):
        a.box(f"wool{i}", (-0.07 + i * 0.07, 0.24, (i % 2) * 0.05 - 0.02), (0.1, 0.1, 0.1), c, bevel=0.035)
    a.beam("needle-a", (-0.05, 0.22, 0.0), (0.12, 0.42, -0.05), 0.008, "chrome", round_=True)
    a.beam("needle-b", (0.0, 0.22, 0.03), (0.15, 0.4, 0.02), 0.008, "chrome", round_=True)


def house_interior(v):
    """The four layouts. a: the front room. b: the fireside. c: the dining room. d: the music room."""
    if v == "a":
        hall_table("drawer")
        all_curtains("curtain-gold")
        rug("rug", "rug-edge", stripes="rug-edge")
        sofa("sofa", 1.6, -2.82, "+Z", "fabric-1", cushion="curtain-gold")
        television("tv", 3.52, 0.8, "-X")
        bookcase("books", -2.5, -3.08, "+Z")
        standard_lamp("lamp", -3.45, -2.95)
        armchair("chair", 3.3, 2.35, "-X", "fabric-1")
        side_table("side", 0.2, -2.95, extra="papers")
        birdcage("cage", -1.05, -2.85)
        plant("plant", -1.05, 2.95, big=True)
        picture("pic-r", W / 2 - T, 1.85, 2.35, "-X", 0.7, 0.5)
        picture("pic-b", 0.55, 1.75, -D / 2 + T, "+Z", 0.5, 0.4, sky="paper-pink", land="wall-sage", frame="wood")
        wall_clock("clock", -0.2, 2.3, -D / 2 + T, "+Z")
    elif v == "b":
        hall_table("console")
        all_curtains("curtain-green")
        rug("rug-orange", "rug-brown", stripes="rug-brown")
        fireplace("fire", -0.2)
        armchair("chair1", 2.95, 1.15, "-Z", "fabric-2", cushion="curtain-green")
        armchair("chair2", 3.0, -2.7, "+Z", "fabric-2")
        sofa("sofa", -0.9, -2.82, "+Z", "fabric-2", w=2.0)
        television("tv", -3.52, -2.6, "+X", w=0.9)
        standard_lamp("lamp", 0.45, -3.0)
        knitting("knitting", 2.3, 1.7)
        bookcase("books", 2.5, 3.12, "-Z", h=0.9)
        picture("pic-b", -0.9, 1.75, -D / 2 + T, "+Z", 0.8, 0.55)
        picture("pic-l", -W / 2 + T, 1.8, 1.4, "+X", 0.45, 0.6, sky="wall-blue", land="rug-brown", frame="wood")
    elif v == "c":
        hall_table("lace")
        all_curtains("curtain-rose")
        rug("rug-green", "rug-cream", diamond="rug-cream")
        dining("table", 2.4, 1.65)
        sofa("sofa", 3.35, -1.3, "-X", "fabric-3", cushion="curtain-rose")
        sideboard("sideboard", -0.3, -3.06, "+Z")
        television("tv", -2.6, -3.0, "+Z", w=0.9, doors=False)
        armchair("chair", -2.35, -1.55, "-Z", "fabric-3")
        plant("plant", 3.4, -2.9, big=True)
        for i, x in enumerate((-0.9, -0.3, 0.3)):
            picture(f"photo{i}", x, 1.65 + (i % 2) * 0.12, -D / 2 + T, "+Z", 0.3, 0.38, sky="page", land="wall-sage", frame="wood-dark")
        wall_clock("clock", W / 2 - T, 2.4, 1.0, "-X", rim="gold")
    else:
        hall_table("gossip")
        all_curtains("curtain-brown")
        rug("rug-blue", "rug-cream", rings="rug-orange")
        piano("piano", 3.52, 0.9, "-X")
        bookcase("books", 0.4, -3.08, "+Z", w=2.0, h=1.95, shelves=5)
        plant("shelf-plant", 0.9, -3.08, base_y=1.95)
        sofa("sofa", -2.2, -2.82, "+Z", "fabric-4", w=2.0, cushion="rug-blue")
        television("tv", 3.52, -2.8, "-X", w=0.9)
        armchair("chair", 3.25, -1.45, "-X", "fabric-4")
        cat("cat", 3.2, F + 0.53, -1.45)
        writing_desk("desk", 2.5, 3.0, "-Z")
        plant("plant", -1.05, 2.95, big=True)
        wall_clock("clock", -1.0, 2.2, -D / 2 + T, "+Z")
        picture("pic-l", -W / 2 + T, 1.8, 1.4, "+X", 0.6, 0.45, sky="paper-pink", land="rug-blue")
    # one mesh for the lot (the solid- boxes stay apart: the game makes them collision; so do paper- ones: it repapers them)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.startswith(("solid-", "paper-"))]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    bpy.context.active_object.name = "furniture"


def _interior(v):
    return lambda: house_interior(v)


# ======================================================================================== shared pieces
def gable_roof(n, cx, cz, y, w, d, rise, colour, end_colour=None, thick=0.12, ends_inset=0.0, wall_w=None, wall_d=None):
    """A gable roof with its ridge along X over a w x d rectangle centred at (cx, cz), eaves at height y.
    With end_colour, the triangles under it are closed in that colour at the wall line (wall_w)."""
    hw, hd = w / 2, d / 2
    slab(f"{n}-f", (cx - hw, y, cz + hd), (cx + hw, y, cz + hd), (cx + hw, y + rise, cz), (cx - hw, y + rise, cz), thick, colour)
    slab(f"{n}-b", (cx + hw, y, cz - hd), (cx - hw, y, cz - hd), (cx - hw, y + rise, cz), (cx + hw, y + rise, cz), thick, colour)
    gbox(f"{n}-ridge", (cx, y + rise + 0.03, cz), (w + 0.05, 0.1, 0.2), "roof-charcoal")
    if end_colour:
        ww = wall_w if wall_w else w
        wd = wall_d if wall_d else d
        for s in (-1, 1):
            x = cx + s * ww / 2
            ey = y + rise * (1 - (wd / 2) / hd) - thick
            poly(f"{n}-gable{s}", [(x, y - 0.3, cz - wd / 2), (x, y - 0.3, cz + wd / 2), (x, ey, cz + wd / 2), (x, y + rise - thick, cz), (x, ey, cz - wd / 2)],
                 [(0, 1, 2, 3, 4)], end_colour)


def framed_window(n, x, y, z, w, h, out=1, glass="glass", frame="trim"):
    """A window on a wall facing +Z (out=1) or -Z (out=-1)."""
    gbox(f"{n}-frame", (x, y, z + out * 0.02), (w + 0.16, h + 0.16, 0.05), frame)
    gbox(f"{n}-glass", (x, y, z + out * 0.045), (w, h, 0.02), glass)
    gbox(f"{n}-bar", (x, y, z + out * 0.06), (0.05, h, 0.02), frame)
    gbox(f"{n}-sill", (x, y - h / 2 - 0.06, z + out * 0.08), (w + 0.25, 0.06, 0.15), frame)


def crt(n, x, y, z, size, screen, case="tv", face=1):
    """A television of the period, facing +Z (face=1) or -Z."""
    gbox(f"{n}-case", (x, y + size * 0.4, z), (size, size * 0.8, size * 0.85), case, bevel=0.02)
    gbox(f"{n}-screen", (x - size * 0.08, y + size * 0.42, z + face * size * 0.43), (size * 0.7, size * 0.55, 0.01), screen)
    for i in range(2):
        gcyl(f"{n}-knob{i}", (x + size * 0.38, y + size * 0.25 + i * 0.12 * size, z + face * size * 0.43), 0.02 * size * 2, 0.01, "steel", sides=6)


# ======================================================================================== Sol's Electronics
# Footprint 10 x 8, collision box 10 x 4 x 8 (TownBuilder.Building). The sign text is a Label3D at (0, 3.25, 4.12)
# over the navy board; the counter hotspot is the hatch at x = 3, the door at x = 0.
k.PALETTE.update({
    "shop-wall": (0.80, 0.74, 0.62), "shop-navy": (0.14, 0.18, 0.34), "awning-red": (0.78, 0.18, 0.15), "awning-cream": (0.95, 0.92, 0.82),
    "shop-glass": (0.72, 0.84, 0.92),
    "shop-floor": (0.55, 0.52, 0.48), "screen-blue": (0.35, 0.55, 0.75), "screen-green": (0.35, 0.75, 0.45), "screen-orange": (0.90, 0.60, 0.30),
    "poster-yellow": (0.98, 0.85, 0.25), "radio-wood": (0.52, 0.34, 0.20), "cardboard": (0.72, 0.57, 0.38), "pipe-grey": (0.45, 0.46, 0.48),
    "lino-dark": (0.30, 0.30, 0.32), "counter-top": (0.36, 0.30, 0.24), "box-beige": (0.86, 0.82, 0.70), "card-green": (0.16, 0.45, 0.25),
    "phone-cream": (0.90, 0.86, 0.74), "mat-brown": (0.36, 0.26, 0.18),
})


def shop_sols():
    w, d, h = 10.0, 8.0, 3.7
    gbox("plinth", (0, -0.15, 0), (w + 0.1, 0.3, d + 0.1), "plinth")
    # walls with openings in the front: window (x -3), door (x 0), counter hatch (x 3)
    gbox("wall-back", (0, h / 2, -d / 2 + 0.1), (w, h, 0.2), "shop-wall")
    for s in (-1, 1):
        gbox(f"wall-side{s}", (s * (w / 2 - 0.1), h / 2, 0), (0.2, h, d - 0.4), "shop-wall")
    zf = d / 2 - 0.1
    for x0, x1 in ((-5.0, -4.3), (-1.7, -0.55), (0.55, 1.7), (4.3, 5.0)):  # piers between the openings
        gbox(f"pier{x0}", ((x0 + x1) / 2, h / 2, zf), (x1 - x0, h, 0.2), "shop-wall")
    gbox("stallriser-l", (-3.0, 0.375, zf), (2.6, 0.75, 0.2), "brick")
    gbox("stallriser-r", (3.0, 0.375, zf), (2.6, 0.75, 0.2), "brick")
    gbox("fascia", (0, 2.9, zf), (w, 1.6, 0.2), "shop-wall")
    gbox("over-door", (0, 2.6, zf), (1.1, 0.6, 0.2), "shop-wall")
    gbox("floor", (0, 0.02, 0), (w - 0.4, 0.04, d - 0.4), "shop-floor")
    gbox("ceiling", (0, h - 0.05, 0), (w - 0.4, 0.1, d - 0.4), "ceiling")
    gbox("roof", (0, h + 0.05, 0), (w + 0.4, 0.15, d + 0.4), "roof-charcoal")
    for s in (-1, 1):
        gbox(f"parapet-s{s}", (s * (w / 2 + 0.1), h + 0.3, 0), (0.2, 0.4, d + 0.4), "shop-wall")
    gbox("parapet-b", (0, h + 0.3, -d / 2 - 0.1), (w + 0.4, 0.4, 0.2), "shop-wall")
    gbox("parapet-f", (0, h + 0.3, d / 2 + 0.1), (w + 0.4, 0.4, 0.2), "shop-wall")
    # the sign board (text is drawn by the game) with a trim
    gbox("sign", (0, 3.25, d / 2 + 0.03), (9.0, 0.8, 0.08), "shop-navy")
    gbox("sign-trim", (0, 3.25, d / 2 + 0.01), (9.2, 0.95, 0.06), "awning-cream")
    # striped awning over the windows
    n = 14
    for i in range(n):
        x0 = -4.8 + i * (9.6 / n)
        slab(f"awning{i}", (x0, 2.45, d / 2 + 0.1), (x0 + 9.6 / n, 2.45, d / 2 + 0.1), (x0 + 9.6 / n, 2.05, d / 2 + 1.1), (x0, 2.05, d / 2 + 1.1), 0.03,
             "awning-red" if i % 2 == 0 else "awning-cream")
        gbox(f"valance{i}", (x0 + 4.8 / n, 1.97, d / 2 + 1.1), (9.6 / n, 0.16, 0.02), "awning-red" if i % 2 == 0 else "awning-cream")
    # shop windows: hollow perimeter frames + transparent display glass (AGE1: shows Act 0-5 window stock from the street)
    sg = M("shop-glass", rough=0.12)
    sg.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.16
    if hasattr(sg, "blend_method"):
        sg.blend_method = "BLEND"

    def shop_display_window(n_, x_, y_, z_, ww, hh):
        t = 0.08
        gbox(f"{n_}-frame-t", (x_, y_ + hh / 2 + t / 2, z_ + 0.02), (ww + 2 * t, t, 0.06), "shop-navy")
        gbox(f"{n_}-frame-b", (x_, y_ - hh / 2 - t / 2, z_ + 0.02), (ww + 2 * t, t, 0.06), "shop-navy")
        gbox(f"{n_}-frame-l", (x_ - ww / 2 - t / 2, y_, z_ + 0.02), (t, hh, 0.06), "shop-navy")
        gbox(f"{n_}-frame-r", (x_ + ww / 2 + t / 2, y_, z_ + 0.02), (t, hh, 0.06), "shop-navy")
        gbox(f"{n_}-sill", (x_, y_ - hh / 2 - 0.06, z_ + 0.08), (ww + 0.25, 0.06, 0.15), "shop-navy")
        gbox(f"{n_}-glass", (x_, y_, z_ + 0.03), (ww, hh, 0.012), "shop-glass")

    shop_display_window("display", -3.0, 1.5, d / 2, 2.6, 1.5)
    gbox("display-shelf", (-3.0, 0.78, d / 2 - 0.45), (2.6, 0.06, 0.6), "wood")
    crt("tv1", -3.7, 0.81, d / 2 - 0.45, 0.55, "screen-blue")
    crt("tv2", -2.95, 0.81, d / 2 - 0.45, 0.45, "screen-green")
    gbox("radio", (-2.25, 0.96, d / 2 - 0.4), (0.5, 0.3, 0.2), "radio-wood", bevel=0.02)
    gbox("radio-grille", (-2.35, 0.96, d / 2 - 0.29), (0.22, 0.2, 0.01), "ink")
    gbox("radio-dial", (-2.1, 0.99, d / 2 - 0.29), (0.14, 0.08, 0.01), "poster-yellow")
    gbox("poster", (-3.9, 1.95, d / 2 - 0.06), (0.5, 0.65, 0.01), "poster-yellow")
    label("poster-text", "SALE", (-3.9, 2.05, d / 2 - 0.05), 0.14, "awning-red")
    label("poster-text2", "MODEMS\nIN STOCK", (-3.9, 1.8, d / 2 - 0.05), 0.07, "ink")
    # the door (ROOM2): glazed, with a sign on it; drawn twice, shut and standing open (swung in against the left pier).
    # The game shows one or the other ("door-shut-*", "door-open-*") as the shop opens and closes.
    gbox("door-shut-leaf", (0, 1.05, d / 2 - 0.05), (1.06, 2.1, 0.06), "shop-navy")
    gbox("door-shut-glass", (0, 1.35, d / 2 - 0.015), (0.8, 1.2, 0.02), "glass")
    gbox("door-shut-sign", (0, 1.4, d / 2 + 0.0), (0.4, 0.16, 0.01), "label")
    label("door-shut-text", "CLOSED", (0, 1.4, d / 2 + 0.008), 0.065, "awning-red")
    gbox("door-shut-handle", (0.4, 1.0, d / 2 + 0.02), (0.04, 0.3, 0.04), "steel")
    hz = d / 2 - 0.2 - 0.53   # the open leaf: hinged at the left jamb, lying back along the inside of the pier
    gbox("door-open-leaf", (-0.5, 1.05, hz), (0.06, 2.1, 1.06), "shop-navy")
    gbox("door-open-glass", (-0.465, 1.35, hz), (0.02, 1.2, 0.8), "glass")
    gbox("door-open-sign", (-0.45, 1.4, hz), (0.01, 0.16, 0.4), "label")
    label("door-open-text", "OPEN", (-0.443, 1.4, hz), 0.08, "awning-red", face="+X")
    gbox("door-open-handle", (-0.44, 1.0, hz - 0.4), (0.04, 0.3, 0.04), "steel")
    gbox("doorstep", (0, 0.05, d / 2 + 0.2), (1.4, 0.1, 0.4), "concrete")
    gbox("door-mat", (0, 0.045, d / 2 - 0.75), (1.0, 0.01, 0.6), "mat-brown")
    gcyl("door-bell", (0.35, 2.12, d / 2 - 0.3), 0.06, 0.08, "brass", sides=8, r2=0.02)   # rings when the door goes (Hearing.cs)
    # the second window (where the counter hatch was): a little display of telephones on a shelf
    shop_display_window("display2", 3.0, 1.5, d / 2, 2.6, 1.5)
    gbox("display2-shelf", (3.0, 0.78, d / 2 - 0.4), (2.6, 0.06, 0.5), "wood")
    for i, (x, col) in enumerate(((2.2, "phone-cream"), (2.85, "awning-red"), (3.5, "phone-cream"), (4.05, "shop-navy"))):
        gbox(f"phone{i}-base", (x, 0.86, d / 2 - 0.4), (0.24, 0.1, 0.2), col, bevel=0.02)
        gbox(f"phone{i}-handset", (x, 0.94, d / 2 - 0.42), (0.26, 0.05, 0.06), col)
        gbox(f"phone{i}-tag", (x + 0.1, 0.82, d / 2 - 0.27), (0.08, 0.05, 0.005), "label")

    # ---- inside (ROOM2): a shop you walk into. The counter across the back right, Sol behind it (TownBuilder: person.sol at
    # (3, 0, -2), the counter's hotspot along its front edge); his kit on the shelves behind him; TVs and radios on the back
    # wall left; the glass case of line cards on the west wall; a table of boxed modems in the middle. Walk in by the door at
    # x 0: the floor from the door to the counter is clear.
    gbox("lino-border", (0, 0.041, 0), (w - 0.6, 0.002, d - 0.6), "lino-dark")
    gbox("lino", (0, 0.043, 0), (w - 1.2, 0.002, d - 1.2), "shop-floor")
    for s_ in (-1, 1):
        gbox(f"skirting-s{s_}", (s_ * (w / 2 - 0.21), 0.07, 0), (0.02, 0.14, d - 0.4), "wood")
    gbox("skirting-b", (0, 0.07, -d / 2 + 0.21), (w - 0.4, 0.14, 0.02), "wood")
    # the counter: wood front, a glass top over a tray of plugs and fuses, the till, the bell, a spike of receipts
    cz = -1.0
    gbox("counter", (2.9, 0.48, cz), (3.4, 0.96, 0.65), "wood")
    gbox("counter-kick", (2.9, 0.06, cz + 0.3), (3.4, 0.12, 0.06), "ink")
    gbox("counter-top", (2.9, 0.98, cz), (3.5, 0.04, 0.72), "counter-top")
    gbox("counter-glass", (3.5, 1.005, cz + 0.05), (1.4, 0.01, 0.5), "glass")
    for i in range(6):
        gbox(f"counter-fuse{i}", (2.95 + i * 0.22, 0.99, cz + 0.05), (0.12, 0.02, 0.3), "screen-orange" if i % 2 else "label")
    gbox("till", (1.75, 1.12, cz - 0.05), (0.42, 0.24, 0.38), "steel", bevel=0.02)
    gbox("till-keys", (1.75, 1.25, cz + 0.08), (0.36, 0.02, 0.12), "ink")
    gbox("till-flag", (1.75, 1.32, cz - 0.15), (0.2, 0.1, 0.02), "poster-yellow")
    gcyl("bell-base", (2.45, 1.0, cz + 0.2), 0.07, 0.02, "steel", sides=8)
    gcyl("bell", (2.45, 1.02, cz + 0.2), 0.06, 0.06, "brass", sides=8, r2=0.01)
    gcyl("spike", (4.35, 1.0, cz + 0.15), 0.008, 0.18, "steel", sides=4)
    gbox("spike-slips", (4.35, 1.06, cz + 0.15), (0.12, 0.05, 0.1), "label")
    gbox("counter-card", (2.2, 1.09, cz + 0.28), (0.2, 0.14, 0.01), "label")
    label("counter-card-text", "MODEMS\nASK SOL", (2.2, 1.09, cz + 0.286), 0.03, "ink")
    gbox("counter-flap", (1.0, 0.98, cz), (0.4, 0.04, 0.72), "counter-top")   # the lift-up end Sol comes through
    # behind Sol: shelves of the kit you buy from him
    bz = -d / 2 + 0.45
    gbox("kit-shelves-back", (2.7, 1.2, bz - 0.2), (3.6, 2.4, 0.04), "wood")
    for s_ in (-1, 1):
        gbox(f"kit-shelves-side{s_}", (2.7 + s_ * 1.8, 1.2, bz), (0.04, 2.4, 0.45), "wood")
    for r in range(4):
        gbox(f"kit-shelf{r}", (2.7, 0.15 + r * 0.6, bz), (3.6, 0.03, 0.45), "wood")
    for i in range(6):   # boxed modems, the bottom two shelves
        for r in range(2):
            x = 1.2 + i * 0.5
            gbox(f"modem-box{r}{i}", (x, 0.31 + r * 0.6, bz), (0.42, 0.3, 0.36), "box-beige")
            gbox(f"modem-stripe{r}{i}", (x, 0.36 + r * 0.6, bz + 0.181), (0.42, 0.06, 0.005), "shop-navy")
    for i in range(5):   # line cards in their sleeves, the third shelf
        gbox(f"card-sleeve{i}", (1.25 + i * 0.32, 1.39, bz), (0.05, 0.44, 0.32), "card-green" if i % 2 == 0 else "cardboard")
    for i in range(3):   # reels of jumper wire and cable on the top shelf
        k.cylinder(f"reel{i}", G(3.3 + i * 0.42, 2.05, bz), 0.17, 0.12, M("radio-wood" if i != 1 else "awning-red"), axis="Y", sides=10)
    gbox("module-boxes", (4.1, 1.33, bz), (0.6, 0.33, 0.36), "cardboard")
    label("module-text", "MODULES", (4.1, 1.36, bz + 0.185), 0.05, "ink")
    gbox("shelf-sign", (2.7, 2.6, bz - 0.15), (2.2, 0.3, 0.02), "shop-navy")
    label("shelf-sign-text", "TELEPHONE & DATA", (2.7, 2.6, bz - 0.135), 0.12, "awning-cream")
    # TVs and radios on the back wall, left of the counter
    tz = -d / 2 + 0.5
    gbox("tv-shelves-back", (-2.6, 1.1, tz - 0.25), (3.8, 2.2, 0.04), "wood")
    for s_ in (-1, 1):
        gbox(f"tv-shelves-side{s_}", (-2.6 + s_ * 1.9, 1.1, tz), (0.04, 2.2, 0.55), "wood")
    for r in range(3):
        gbox(f"tv-shelf{r}", (-2.6, 0.1 + r * 0.75, tz), (3.8, 0.04, 0.55), "wood")
    crt("tv-a", -3.85, 0.12, tz, 0.6, "screen-blue")
    crt("tv-b", -3.1, 0.12, tz, 0.5, "screen-green")
    crt("tv-c", -2.35, 0.12, tz, 0.6, "screen-orange")
    crt("tv-d", -1.6, 0.12, tz, 0.45, "screen-blue", case="radio-wood")
    for i in range(4):
        x = -3.9 + i * 0.85
        gbox(f"radio{i}", (x, 1.01, tz + 0.05), (0.55, 0.3, 0.2), "radio-wood" if i % 2 == 0 else "phone-cream", bevel=0.02)
        gbox(f"radio{i}-grille", (x - 0.1, 1.01, tz + 0.155), (0.22, 0.2, 0.01), "ink")
        gbox(f"radio{i}-dial", (x + 0.15, 1.04, tz + 0.155), (0.14, 0.08, 0.01), "poster-yellow")
    for i in range(5):
        gbox(f"tape{i}", (-3.9 + i * 0.7, 1.68, tz + 0.05), (0.45, 0.28, 0.3), "cardboard" if i % 2 else "ink", bevel=0.01)
    # the glass case of line cards on the west wall, facing into the shop (+X)
    lx = -w / 2 + 0.5
    gbox("case-base", (lx, 0.45, -0.4), (0.6, 0.9, 2.6), "wood")
    gbox("case-top", (lx, 0.92, -0.4), (0.64, 0.04, 2.64), "counter-top")
    gbox("case-back", (lx - 0.27, 1.45, -0.4), (0.04, 1.0, 2.6), "shop-navy")
    for s_ in (-1, 1):
        gbox(f"case-end{s_}", (lx, 1.45, -0.4 + s_ * 1.3), (0.6, 1.0, 0.03), "glass")
    gbox("case-front", (lx + 0.29, 1.45, -0.4), (0.02, 1.0, 2.6), "glass")
    gbox("case-lid", (lx, 1.96, -0.4), (0.62, 0.03, 2.62), "glass")
    gbox("case-shelf", (lx, 1.45, -0.4), (0.55, 0.02, 2.55), "glass")
    for row, y in enumerate((0.95, 1.46)):
        for i in range(6):
            z = -1.45 + i * 0.42
            gbox(f"line-card{row}{i}", (lx - 0.05, y + 0.17, z), (0.03, 0.32, 0.26), "card-green")
            gbox(f"line-card{row}{i}-edge", (lx - 0.05, y + 0.02, z), (0.035, 0.03, 0.24), "brass")
            gbox(f"line-card{row}{i}-chip", (lx - 0.03, y + 0.2, z), (0.01, 0.06, 0.1), "ink")
            gbox(f"line-card{row}{i}-tag", (lx + 0.05, y + 0.03, z), (0.12, 0.04, 0.005), "label")
    gbox("case-header", (lx - 0.24, 2.2, -0.4), (0.02, 0.32, 1.6), "poster-yellow")
    label("case-header-text", "LINE CARDS\nfor your exchange", (lx - 0.228, 2.2, -0.4), 0.09, "ink", face="+X")
    # a table of boxed modems and leads in the middle (clear of the way from the door to the counter)
    gbox("table-top", (-2.3, 0.78, 1.3), (1.4, 0.06, 0.9), "wood")
    for sx in (-1, 1):
        for sz_ in (-1, 1):
            gbox(f"table-leg{sx}{sz_}", (-2.3 + sx * 0.62, 0.38, 1.3 + sz_ * 0.38), (0.06, 0.76, 0.06), "wood")
    for i in range(3):
        gbox(f"table-box{i}", (-2.75 + i * 0.45, 0.94, 1.15), (0.4, 0.26, 0.32), "box-beige")
        gbox(f"table-box{i}-stripe", (-2.75 + i * 0.45, 0.98, 1.312), (0.4, 0.05, 0.005), "shop-navy")
    for i in range(2):
        k.cylinder(f"table-lead{i}", G(-2.6 + i * 0.5, 0.84, 1.55), 0.1, 0.05, M("ink"), axis="Z", sides=8)
    gbox("table-sign", (-2.3, 1.05, 1.66), (0.5, 0.25, 0.01), "poster-yellow")
    label("table-sign-text", "300 BAUD\nPLUG IN & GO", (-2.3, 1.05, 1.666), 0.045, "ink")
    # posters, a clock, the lights
    gbox("poster-in1", (w / 2 - 0.21, 1.8, 1.6), (0.01, 0.7, 0.5), "poster-yellow")
    label("poster-in1-text", "AERIALS\nFITTED", (w / 2 - 0.218, 1.8, 1.6), 0.1, "awning-red", face="-X")
    gbox("poster-in2", (w / 2 - 0.21, 1.75, 0.2), (0.01, 0.6, 0.45), "screen-blue")
    label("poster-in2-text", "REPAIRS\nWHILE\nU WAIT*", (w / 2 - 0.218, 1.78, 0.2), 0.07, "awning-cream", face="-X")
    k.cylinder("clock-face", G(0.0, 2.95, -d / 2 + 0.24), 0.18, 0.02, M("label"), axis="Y", sides=12)
    gbox("clock-hand", (0.0, 3.0, -d / 2 + 0.255), (0.02, 0.12, 0.005), "ink")
    for x in (-2.2, 2.2):
        gbox(f"tube{x}", (x, h - 0.15, 0), (0.25, 0.08, 2.4), "steel")
        gbox(f"tube{x}-glow", (x, h - 0.2, 0), (0.18, 0.03, 2.3), "lampshade")
    # behind and above: back door, drainpipe, a big roof aerial, a stack of empty boxes by the side wall
    gbox("back-door", (-3.0, 1.05, -d / 2 - 0.02), (0.95, 2.1, 0.05), "door-green")
    gbox("drainpipe", (w / 2 + 0.08, h / 2, d / 2 - 0.3), (0.1, h, 0.1), "pipe-grey")
    k.beam("mast", G(-3.5, h + 0.1, -2.0), G(-3.5, h + 3.2, -2.0), 0.06, M("steel"), round_=True)
    for i, y in enumerate((h + 2.4, h + 2.9)):
        k.beam(f"boom{i}", G(-3.5, y, -2.0 - 0.9), G(-3.5, y, -2.0 + 0.9), 0.03, M("steel"), round_=True)
        for j in range(6):
            zz = -2.0 - 0.75 + j * 0.3
            k.beam(f"el{i}{j}", G(-3.5 - 0.5 + j * 0.04, y, zz), G(-3.5 + 0.5 - j * 0.04, y, zz), 0.015, M("steel"))
    for i, (dx, dy, dz) in enumerate(((0, 0, 0), (0.1, 0.45, 0.05), (-0.05, 0.9, -0.05), (0.7, 0, 0.1))):
        gbox(f"empties{i}", (-w / 2 - 0.5 + dx, 0.22 + dy, -1.5 + dz), (0.6, 0.45, 0.5), "cardboard")


def street_phone_box():
    red, glass = "awning-red", "glass-in"
    gbox("base", (0, 0.06, 0), (1.05, 0.12, 1.05), "concrete")
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"corner{sx}{sz}", (sx * 0.45, 1.3, sz * 0.45), (0.1, 2.4, 0.1), red)
    for side, (ox, oz, ax) in enumerate(((0, 0.47, "x"), (0, -0.47, "x"), (0.47, 0, "z"), (-0.47, 0, "z"))):
        for r in range(4):
            y = 0.55 + r * 0.45
            size = (0.8, 0.4, 0.02) if ax == "x" else (0.02, 0.4, 0.8)
            gbox(f"pane{side}{r}", (ox, y + 0.22, oz), size, glass)
            bar = (0.8, 0.05, 0.05) if ax == "x" else (0.05, 0.05, 0.8)
            gbox(f"bar{side}{r}", (ox, y, oz), bar, red)
        gbox(f"kick{side}", (ox, 0.3, oz), (0.8, 0.4, 0.04) if ax == "x" else (0.04, 0.4, 0.8), red)
        gbox(f"head{side}", (ox, 2.38, oz), (0.85, 0.25, 0.05) if ax == "x" else (0.05, 0.25, 0.85), red)
    gbox("sign-f", (0, 2.38, 0.5), (0.7, 0.14, 0.01), "label")
    label("sign-text", "TELEPHONE", (0, 2.38, 0.507), 0.07, "ink")
    gbox("roof", (0, 2.58, 0), (1.05, 0.12, 1.05), red)
    gbox("roof2", (0, 2.68, 0), (0.85, 0.1, 0.85), red)
    gbox("phone", (0, 1.45, -0.38), (0.25, 0.35, 0.12), "ink")
    gbox("handset", (-0.08, 1.48, -0.3), (0.06, 0.25, 0.06), "ink")
    gbox("directory", (0.15, 1.05, -0.35), (0.3, 0.05, 0.2), "poster-yellow")


# ======================================================================================== the depot (1 Main Street)
# Footprint 8 x 7, collision box 8 x 4 x 7. Roller door left of the people's door (hotspot at x = 0); the name is a
# Label3D at (0, 2.95, 3.62) on the sign board.
def depot_yard():
    w, d, h = 8.0, 7.0, 3.5
    gbox("plinth", (0, -0.15, 0), (w + 0.1, 0.3, d + 0.1), "plinth")
    gbox("walls-back", (0, h / 2, -d / 2 + 0.1), (w, h, 0.2), "brick")
    for s in (-1, 1):
        gbox(f"walls-side{s}", (s * (w / 2 - 0.1), h / 2, 0), (0.2, h, d - 0.4), "brick")
    zf = d / 2 - 0.1
    gbox("pier-l", (-3.75, h / 2, zf), (0.5, h, 0.2), "brick")
    gbox("pier-m", (-0.45, h / 2, zf), (0.3, h, 0.2), "brick")
    gbox("pier-r", (2.3, h / 2, zf), (3.4, h, 0.2), "brick")
    gbox("over-roller", (-2.0, 3.05, zf), (3.1, 0.9, 0.2), "brick")
    gbox("over-door", (0.15, 2.8, zf), (0.9, 1.4, 0.2), "brick")
    for i in range(int(h / 0.45)):
        y = 0.2 + i * 0.45
        gbox(f"course-b{i}", (0, y, -d / 2 - 0.006), (w, 0.03, 0.012), "brick-dark")
        for s in (-1, 1):
            gbox(f"course-s{i}{s}", (s * (w / 2 + 0.006), y, 0), (0.012, 0.03, d), "brick-dark")
    # roller door: ribbed, slightly raised, with its drum box
    for i in range(13):
        gbox(f"slat{i}", (-2.0, 0.12 + i * 0.2, zf + 0.12), (3.0, 0.17, 0.04), "corrugated")
    gbox("roller-drum", (-2.0, 2.75, zf + 0.2), (3.2, 0.35, 0.3), "steel")
    gbox("roller-handle", (-2.0, 0.35, zf + 0.15), (0.4, 0.05, 0.05), "ink")
    # people's door and window
    gbox("door", (0.15, 1.05, zf + 0.06), (0.9, 2.1, 0.06), "door-green")
    gbox("door-knob", (0.5, 1.0, zf + 0.11), (0.05, 0.05, 0.05), "brass")
    framed_window("window", 2.6, 1.7, d / 2, 1.4, 1.0)
    # sign board, lamp, roof (monopitch, falling to the back)
    gbox("sign", (0, 2.95, d / 2 + 0.05), (5.0, 0.55, 0.06), "label")
    gbox("sign-trim", (0, 2.95, d / 2 + 0.03), (5.15, 0.65, 0.05), "ink")
    k.beam("lamp-arm", G(2.8, 3.2, d / 2), G(2.8, 3.3, d / 2 + 0.5), 0.04, M("ink"))
    gcyl("lamp", (2.8, 3.1, d / 2 + 0.55), 0.18, 0.2, "ink", sides=8, r2=0.05)
    slab("roof", (-w / 2 - 0.2, h + 0.5, d / 2 + 0.3), (w / 2 + 0.2, h + 0.5, d / 2 + 0.3), (w / 2 + 0.2, h - 0.05, -d / 2 - 0.3), (-w / 2 - 0.2, h - 0.05, -d / 2 - 0.3), 0.1, "corrugated")
    for s in (-1, 1):
        poly(f"roof-end{s}", [(s * w / 2, h, d / 2), (s * w / 2, h + 0.45, d / 2), (s * w / 2, h, -d / 2)], [(0, 1, 2)], "brick")
    gbox("gutter", (0, h - 0.1, -d / 2 - 0.35), (w + 0.4, 0.12, 0.12), "gutter")
    gbox("downpipe", (w / 2 - 0.1, h / 2, -d / 2 - 0.35), (0.09, h, 0.09), "gutter")
    # yard clutter beside it: a drum of cable, a pallet, an oil drum
    gbox("pallet", (w / 2 + 1.0, 0.07, 1.5), (1.2, 0.14, 1.0), "wood-light")
    gcyl("oil-drum", (w / 2 + 0.9, 0, -1.5), 0.3, 0.9, "shutter-blue", sides=10)
    gcyl("reel-l", (w / 2 + 1.1, 0.6, 1.5), 0.45, 0.06, "wood-light", sides=10)


# ======================================================================================== Gorse's Yard (ROOM2)
# TownBuilder.YardMesh's layout, which keeps the collision: the shed 16 x 10 x 5.5 at the origin, a gable roof rising
# 1.4 over it, front at z = +5 (the street). The counter hatch in the middle under its canopy (hotspot along z 6.2, the
# counter's solid 2.8 x 1.1 x 0.5 at z 5.95, Gorse behind it at (-0.3, 5.35)); sliding doors at x -5.2 and 5.2; the stock
# out at x 9.5 to 14 (with the lot's yaw of 180 that is west). The name and TRADE COUNTER are Label3Ds at (0, 4.75, 5.12)
# and (0, 3.0, 6.42): the boards sit just behind them. The loading bay (yard.bay) is a separate model at (-13.5, 0, -0.5).
k.PALETTE.update({
    "yard-wall": (0.44, 0.52, 0.47), "yard-roof": (0.33, 0.35, 0.36), "yard-canopy": (0.72, 0.20, 0.16), "yard-counter": (0.62, 0.60, 0.55),
    "yard-wood": (0.56, 0.42, 0.26), "cabinet-green": (0.20, 0.42, 0.28), "board-cream": (0.93, 0.90, 0.80), "rust": (0.48, 0.28, 0.16),
    "wrap": (0.80, 0.84, 0.86), "dock-concrete": (0.60, 0.59, 0.56), "dock-edge": (0.85, 0.70, 0.20), "lorry-green": (0.22, 0.42, 0.30),
    "lorry-cream": (0.90, 0.87, 0.76), "crate-wood": (0.72, 0.58, 0.36), "door-grey": (0.36, 0.42, 0.40), "pole-brown": (0.33, 0.24, 0.16),
})


def yard_counter():
    w, d, h = 16.0, 10.0, 5.5
    gbox("plinth", (0, 0.05, 0), (w + 0.2, 0.1, d + 0.2), "concrete")
    # corrugated walls: the sheet, with its ribs drawn as thin battens, and a rust streak or two under the bolts
    gbox("wall-back", (0, h / 2, -d / 2 + 0.05), (w, h, 0.1), "yard-wall")
    for s_ in (-1, 1):
        gbox(f"wall-side{s_}", (s_ * (w / 2 - 0.05), h / 2, 0), (0.1, h, d), "yard-wall")
    gbox("wall-front", (0, h / 2, d / 2 - 0.05), (w, h, 0.1), "yard-wall")
    for i in range(int(w / 0.5) + 1):
        x = -w / 2 + i * 0.5
        gbox(f"rib-f{i}", (x, h / 2, d / 2 + 0.01), (0.06, h, 0.03), "yard-wall")
        gbox(f"rib-b{i}", (x, h / 2, -d / 2 - 0.01), (0.06, h, 0.03), "yard-wall")
    for i in range(int(d / 0.5) + 1):
        z = -d / 2 + i * 0.5
        for s_ in (-1, 1):
            gbox(f"rib-s{s_}{i}", (s_ * (w / 2 + 0.01), h / 2, z), (0.03, h, 0.06), "yard-wall")
    for i, x in enumerate((-7.4, -2.1, 2.3, 7.1)):
        gbox(f"rust{i}", (x, h - 0.6, d / 2 + 0.03), (0.08, 0.9, 0.01), "rust")
    gbox("date", (0, h - 0.25, d / 2 + 0.03), (0.9, 0.22, 0.01), "board-cream")
    label("date-text", "1931", (0, h - 0.25, d / 2 + 0.04), 0.14, "ink")
    gable_roof("roof", 0, 0, h, w + 0.6, d + 0.6, 1.4, "yard-roof", end_colour="yard-wall", wall_w=w, wall_d=d)
    gbox("gutter-f", (0, h - 0.05, d / 2 + 0.38), (w + 0.6, 0.12, 0.12), "gutter")
    gbox("downpipe", (w / 2 + 0.1, h / 2, d / 2 + 0.38), (0.09, h, 0.09), "gutter")
    # the name board (lettering drawn by the game) and the sliding doors either side, on their top rail
    gbox("name-board", (0, 4.75, d / 2 + 0.06), (9.5, 1.0, 0.06), "board-cream")
    gbox("name-trim", (0, 4.75, d / 2 + 0.04), (9.7, 1.15, 0.04), "ink")
    for s_ in (-1, 1):
        x = s_ * 5.2
        gbox(f"rail{s_}", (x + s_ * 0.9, 4.35, d / 2 + 0.12), (5.6, 0.12, 0.1), "steel")
        gbox(f"slider{s_}", (x, 2.1, d / 2 + 0.1), (3.6, 4.2, 0.06), "door-grey")
        for j in range(7):
            gbox(f"slider{s_}-rib{j}", (x - 1.5 + j * 0.5, 2.1, d / 2 + 0.14), (0.05, 4.2, 0.02), "door-grey")
        gbox(f"slider{s_}-brace", (x, 2.1, d / 2 + 0.15), (3.4, 0.12, 0.02), "steel")
        gbox(f"slider{s_}-handle", (x - s_ * 1.55, 1.2, d / 2 + 0.17), (0.06, 0.5, 0.06), "ink")
        gbox(f"slider{s_}-gap", (x - s_ * 1.85, 2.1, d / 2 + 0.06), (0.1, 4.2, 0.02), "ink")   # left open a hand's width
    # the counter hatch: dark inside, a worn counter top on a block front, the bell and its card, the canopy over
    gbox("hatch", (0, 1.75, d / 2 + 0.02), (2.6, 1.3, 0.06), "ink")
    gbox("hatch-frame-t", (0, 2.42, d / 2 + 0.06), (2.8, 0.08, 0.08), "yard-wood")
    for s_ in (-1, 1):
        gbox(f"hatch-frame{s_}", (s_ * 1.35, 1.75, d / 2 + 0.06), (0.08, 1.4, 0.08), "yard-wood")
    gbox("shutter-rolled", (0, 2.52, d / 2 + 0.12), (2.7, 0.18, 0.18), "door-grey")
    gbox("counter-front", (0, 0.52, d / 2 + 0.95), (2.8, 1.04, 0.5), "yard-counter")
    for i in range(4):
        gbox(f"counter-course{i}", (0, 0.13 + i * 0.26, d / 2 + 1.205), (2.8, 0.02, 0.01), "plinth")
    gbox("counter-top", (0, 1.08, d / 2 + 0.95), (2.9, 0.08, 0.62), "yard-wood")
    gbox("counter-worn", (0.2, 1.125, d / 2 + 0.95), (1.2, 0.005, 0.4), "wood-light")
    gcyl("bell-base", (0.9, 1.12, d / 2 + 1.0), 0.07, 0.02, "steel", sides=8)
    gcyl("bell", (0.9, 1.14, d / 2 + 1.0), 0.06, 0.06, "brass", sides=8, r2=0.01)
    gbox("bell-card", (1.12, 1.2, d / 2 + 0.98), (0.2, 0.14, 0.01), "label", rot_y=-0.3)
    label("bell-card-text", "RING ONCE.\nWE HEARD YOU.", (1.12, 1.2, d / 2 + 0.986), 0.022, "ink")
    gbox("docket-book", (-0.8, 1.135, d / 2 + 0.9), (0.3, 0.03, 0.22), "screen-blue")
    k.beam("pencil", G(-0.55, 1.13, d / 2 + 1.05), G(-0.4, 1.13, d / 2 + 0.95), 0.008, M("poster-yellow"))
    # the canopy on two brackets
    slab("canopy", (-1.9, 2.75, d / 2 + 0.06), (1.9, 2.75, d / 2 + 0.06), (1.9, 2.65, d / 2 + 1.4), (-1.9, 2.65, d / 2 + 1.4), 0.08, "yard-canopy")
    gbox("canopy-fascia", (0, 2.95, d / 2 + 1.4), (3.8, 0.42, 0.04), "yard-canopy")   # TRADE COUNTER is lettered on it by the game
    for s_ in (-1, 1):
        k.beam(f"canopy-bracket{s_}", G(s_ * 1.7, 2.1, d / 2 + 0.06), G(s_ * 1.7, 2.66, d / 2 + 1.3), 0.03, M("ink"))
    gcyl("lamp", (0, 2.62, d / 2 + 0.6), 0.14, 0.12, "ink", sides=8, r2=0.05)
    # stock out the west side: a pole rack, cable drums on their faces, pillars still in their wrapping on pallets
    for x in (10.0, 13.0):
        for z in (-1.0, -6.0):
            gbox(f"rack-post{x}{z}", (x, 0.6, z), (0.2, 1.2, 0.2), "yard-wood")
        gbox(f"rack-bearer{x}", (x, 1.15, -3.5), (0.22, 0.12, 5.4), "yard-wood")
    for i in range(6):
        row = 0 if i < 3 else 1 if i < 5 else 2
        kk = i if i < 3 else i - 3 if i < 5 else 0
        k.cylinder(f"pole{i}", G(10.9 + kk * 0.55 + row * 0.27, 1.34 + row * 0.25, -3.5), 0.13, 7.4, M("pole-brown"), axis="Y", sides=8)
        k.cylinder(f"pole{i}-end", G(10.9 + kk * 0.55 + row * 0.27, 1.34 + row * 0.25, 0.21), 0.11, 0.02, M("yard-wood"), axis="Y", sides=8)
    for i, (x, z, y) in enumerate(((10.4, 2.6, 0.0), (12.4, 2.4, 0.0), (11.4, 2.5, 0.72))):
        gcyl(f"drum{i}-a", (x, y, z), 0.85, 0.1, "yard-wood", sides=12)
        gcyl(f"drum{i}-core", (x, y + 0.1, z), 0.45, 0.52, "ink", sides=12)
        gcyl(f"drum{i}-b", (x, y + 0.62, z), 0.85, 0.1, "yard-wood", sides=12)
        gcyl(f"drum{i}-hub", (x, y + 0.72, z), 0.12, 0.02, "steel", sides=8)
    for i, x in enumerate((9.9, 11.4, 12.9)):
        gbox(f"pallet{i}", (x, 0.08, 5.4), (1.2, 0.16, 0.95), "yard-wood")
        gbox(f"pillar{i}", (x, 0.83, 5.4), (0.95, 1.35, 0.5), "cabinet-green")
        gbox(f"pillar{i}-wrap", (x, 0.95, 5.4), (0.97, 0.9, 0.52), "wrap")
        gbox(f"pillar{i}-tag", (x, 1.2, 5.67), (0.2, 0.12, 0.01), "label")
    gbox("bin", (-w / 2 - 0.6, 0.55, -3.0), (0.9, 1.1, 0.8), "pipe-grey")


def yard_bay():
    gbox("dock", (1.2, 0.55, -1.5), (3.2, 1.1, 7.0), "dock-concrete")
    gbox("dock-edge", (-0.3, 1.16, -1.5), (0.2, 0.12, 7.0), "dock-edge")
    for i in range(4):
        gbox(f"dock-chip{i}", (-0.41, 0.7 + (i % 2) * 0.2, -4.2 + i * 1.8), (0.02, 0.12, 0.3), "plinth")
    gbox("apron", (-3.0, 0.03, 0.0), (5.0, 0.06, 12.0), "dock-concrete")
    for z in (-4.6, 1.6):
        gbox(f"bumper{z}", (-0.38, 0.75, z), (0.12, 0.35, 0.45), "ink")
    k.beam("dock-rail", G(2.7, 1.1, -5.0), G(2.7, 2.0, -5.0), 0.03, M("dock-edge"))
    k.beam("dock-rail2", G(2.7, 2.0, -5.0), G(2.7, 2.0, 2.0), 0.03, M("dock-edge"))
    k.beam("dock-rail3", G(2.7, 1.1, 2.0), G(2.7, 2.0, 2.0), 0.03, M("dock-edge"))
    # the lorry: cab at the street end, a flatbed backed up to the dock, a crate on the bed
    lx = -2.6
    gbox("chassis", (lx, 0.7, 0.6), (1.6, 0.25, 8.2), "ink")
    gbox("cab", (lx, 1.65, 4.0), (2.3, 1.9, 1.9), "lorry-cream", bevel=0.05)
    gbox("cab-roof", (lx, 2.62, 3.95), (2.25, 0.06, 1.8), "lorry-green")
    gbox("windscreen", (lx, 2.0, 4.96), (2.0, 0.8, 0.04), "glass")
    for s_ in (-1, 1):
        gbox(f"side-window{s_}", (lx + s_ * 1.16, 2.05, 4.1), (0.03, 0.65, 0.9), "glass")
        gbox(f"cab-door{s_}", (lx + s_ * 1.16, 1.35, 3.95), (0.02, 0.9, 1.0), "lorry-green")
        label(f"cab-door-text{s_}", "GORSE\n& DAUGHTER", (lx + s_ * 1.175, 1.4, 3.95), 0.12, "lorry-cream", face="+X" if s_ > 0 else "-X")
        k.beam(f"mirror-arm{s_}", G(lx + s_ * 1.15, 2.1, 4.85), G(lx + s_ * 1.45, 2.1, 4.85), 0.02, M("ink"))
        gbox(f"mirror{s_}", (lx + s_ * 1.5, 2.0, 4.85), (0.06, 0.32, 0.18), "ink")
    gbox("grille", (lx, 1.05, 4.98), (1.9, 0.5, 0.04), "steel")
    gbox("bumper", (lx, 0.65, 5.0), (2.35, 0.2, 0.15), "ink")
    for s_ in (-1, 1):
        gbox(f"headlamp{s_}", (lx + s_ * 0.8, 1.05, 5.0), (0.28, 0.2, 0.04), "lampshade")
    gbox("bonnet-band", (lx, 0.85, 4.6), (2.35, 0.5, 1.0), "lorry-green")
    gbox("bed", (lx, 1.05, -0.4), (2.3, 0.2, 6.6), "lorry-green")
    gbox("bed-planks", (lx, 1.16, -0.4), (2.2, 0.02, 6.5), "yard-wood")
    gbox("headboard", (lx, 1.6, 2.95), (2.3, 0.9, 0.1), "lorry-green")
    for s_ in (-1, 1):
        gbox(f"bed-rail{s_}", (lx + s_ * 1.13, 1.28, -0.4), (0.06, 0.24, 6.6), "lorry-cream")
    gbox("crate", (lx, 1.57, -1.2), (1.3, 0.75, 1.1), "crate-wood")
    for i in range(3):
        gbox(f"crate-slat{i}", (lx, 1.32 + i * 0.25, -0.64), (1.32, 0.06, 0.02), "wood")
    k.beam("strap", G(lx - 0.67, 1.2, -1.2), G(lx - 0.67, 1.96, -1.2), 0.02, M("dock-edge"))
    k.beam("strap2", G(lx + 0.67, 1.2, -1.2), G(lx + 0.67, 1.96, -1.2), 0.02, M("dock-edge"))
    for (x, z) in ((-1, 4.0), (1, 4.0), (-1, -1.6), (1, -1.6), (-1, -2.9), (1, -2.9)):
        k.cylinder(f"wheel{x}{z}", G(lx + x * 1.05, 0.45, z), 0.45, 0.3, M("tyre"), axis="X", sides=12)
        k.cylinder(f"hub{x}{z}", G(lx + x * 1.21, 0.45, z), 0.2, 0.03, M("steel"), axis="X", sides=8)
    gbox("number-plate", (lx, 0.85, 5.08), (0.5, 0.12, 0.01), "poster-yellow")


# ======================================================================================== the ferry (ROOM2)
# Ferry.cs: the boat's origin is at the waterline, mid-length on the centre line; the bow (-Z) lies against the jetty's
# head, where the code-built bow door (a ramp that swings) is hinged at (0, 0.95, -12). The car deck is open, its top at
# y 0.95; the wheelhouse stands to starboard (+X). Hull 9 x 24.
k.PALETTE.update({
    "hull-navy": (0.17, 0.24, 0.33), "boot-red": (0.60, 0.16, 0.13), "deck-grey": (0.55, 0.56, 0.55), "ship-white": (0.93, 0.92, 0.88),
    "funnel-red": (0.75, 0.18, 0.14), "buoy-orange": (0.95, 0.45, 0.15), "hut-white": (0.90, 0.88, 0.82), "hut-roof": (0.55, 0.16, 0.14), "rope": (0.78, 0.68, 0.45),
})


def ferry_boat():
    L, B = 24.0, 9.0
    # the hull: a box with a raked bow and stern, the red boot-top at the waterline, a white rubbing strake
    poly("hull", [(-B / 2, -1.3, -L / 2 + 1.0), (B / 2, -1.3, -L / 2 + 1.0), (B / 2, -1.3, L / 2 - 1.2), (-B / 2, -1.3, L / 2 - 1.2),
                  (-B / 2, 0.9, -L / 2), (B / 2, 0.9, -L / 2), (B / 2, 0.9, L / 2), (-B / 2, 0.9, L / 2)],
         [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (2, 6, 7, 3), (0, 3, 7, 4), (1, 5, 6, 2)], "hull-navy")
    gbox("boot-top", (0, -0.95, 0), (B + 0.06, 0.5, L - 1.9), "boot-red")
    gbox("strake", (0, 0.95, 0), (B + 0.2, 0.12, L + 0.2), "ship-white")
    gbox("deck", (0, 0.92, 0), (B - 0.6, 0.06, L - 0.4), "deck-grey")
    for i in range(8):
        gbox(f"deck-line{i}", (-2.2 + (i % 2) * 2.6, 0.955, -9 + i * 2.6), (0.12, 0.01, 1.8), "dock-edge")
    # bulwarks with freeing ports, and the name on both sides
    for s_ in (-1, 1):
        gbox(f"bulwark{s_}", (s_ * 4.3, 1.5, 0), (0.3, 1.0, 22.0), "hull-navy")
        gbox(f"bulwark-cap{s_}", (s_ * 4.3, 2.03, 0), (0.36, 0.06, 22.0), "ship-white")
        for j in range(6):
            gbox(f"port{s_}{j}", (s_ * 4.46, 1.12, -9 + j * 3.6), (0.02, 0.2, 0.8), "ink")
        label(f"name{s_}", "FARLAND FERRY", (s_ * 4.52, 0.3, 2.0), 0.75, "ship-white", face="+X" if s_ > 0 else "-X")
    # the stern gate, raised, and the bow's hinge
    gbox("stern-gate", (0, 1.9, L / 2 - 0.2), (6.4, 1.9, 0.15), "deck-grey")
    for s_ in (-1, 1):
        gbox(f"stern-post{s_}", (s_ * 3.3, 2.3, L / 2 - 0.2), (0.25, 2.8, 0.25), "ship-white")
        gbox(f"bow-post{s_}", (s_ * 3.4, 2.0, -L / 2 + 0.3), (0.3, 2.2, 0.3), "ship-white")
    gbox("stern-beam", (0, 3.7, L / 2 - 0.2), (6.9, 0.25, 0.25), "ship-white")
    gbox("bow-hinge", (0, 0.95, -L / 2 + 0.05), (6.6, 0.18, 0.18), "steel")
    # the wheelhouse to starboard: two decks, windows all round, a mast and the funnel behind
    wx, wz = 3.2, 6.5
    gbox("house-lower", (wx, 2.2, wz), (2.4, 2.4, 7.0), "ship-white")
    gbox("house-upper", (wx, 4.0, wz - 2.0), (2.6, 1.3, 2.6), "ship-white")
    gbox("house-roof", (wx, 4.7, wz - 2.0), (2.8, 0.1, 2.8), "hull-navy")
    gbox("house-windows", (wx, 4.1, wz - 3.31), (2.3, 0.6, 0.02), "glass")
    for s_ in (-1, 1):
        gbox(f"house-windows{s_}", (wx + s_ * 1.31, 4.1, wz - 2.0), (0.02, 0.6, 2.2), "glass")
        for j in range(4):
            k.cylinder(f"porthole{s_}{j}", G(wx + s_ * 1.21, 2.5, wz - 2.6 + j * 1.6), 0.18, 0.04, M("glass"), axis="X", sides=10)
    gbox("house-door", (wx - 1.21, 1.95, wz + 2.3), (0.04, 1.7, 0.8), "hull-navy")
    k.beam("mast", G(wx, 4.75, wz - 2.0), G(wx, 7.4, wz - 2.0), 0.06, M("ship-white"), round_=True)
    k.beam("yard-arm", G(wx - 0.8, 6.6, wz - 2.0), G(wx + 0.8, 6.6, wz - 2.0), 0.03, M("ship-white"))
    gcyl("masthead-lamp", (wx, 7.4, wz - 2.0), 0.08, 0.15, "lampshade", sides=6)
    gcyl("funnel", (wx, 3.4, wz + 2.0), 0.45, 1.8, "funnel-red", sides=10, r2=0.4)
    gcyl("funnel-top", (wx, 5.2, wz + 2.0), 0.41, 0.35, "ink", sides=10)
    gcyl("funnel-band", (wx, 4.4, wz + 2.0), 0.43, 0.18, "ship-white", sides=10)
    # lifebuoys on the house, a liferaft canister, bollards and a coil of rope at each end
    for j, z in enumerate((wz - 1.0, wz + 1.0)):
        k.cylinder(f"buoy{j}", G(wx - 1.23, 2.4, z), 0.32, 0.08, M("buoy-orange"), axis="X", sides=12)
    k.cylinder("liferaft", G(wx, 4.95, wz + 0.2), 0.3, 0.9, M("ship-white"), axis="Y", sides=10)
    for s_ in (-1, 1):
        for z in (-L / 2 + 1.5, L / 2 - 1.6):
            gcyl(f"bitt{s_}{z}", (s_ * 3.7, 0.95, z), 0.14, 0.45, "ink", sides=8)
    gcyl("rope-coil", (-3.3, 0.95, L / 2 - 2.6), 0.35, 0.12, "rope", sides=10)
    k.cylinder("tyre-fender0", G(-4.5, 0.4, -6.0), 0.35, 0.25, M("tyre"), axis="X", sides=10)
    k.cylinder("tyre-fender1", G(-4.5, 0.4, 4.0), 0.35, 0.25, M("tyre"), axis="X", sides=10)


def ferry_hut():
    w, d, h = 2.6, 2.2, 2.6
    gbox("base", (0, 0.08, 0), (w + 0.2, 0.16, d + 0.2), "concrete")
    gbox("walls", (0, h / 2 + 0.08, 0), (w, h - 0.16, d), "hut-white")
    for i in range(10):   # weatherboard courses
        y = 0.35 + i * 0.24
        gbox(f"board-f{i}", (0, y, d / 2 + 0.01), (w, 0.03, 0.02), "hut-white")
        gbox(f"board-b{i}", (0, y, -d / 2 - 0.01), (w, 0.03, 0.02), "hut-white")
        for s_ in (-1, 1):
            gbox(f"board-s{s_}{i}", (s_ * (w / 2 + 0.01), y, 0), (0.02, 0.03, d), "hut-white")
    gable_roof("roof", 0, 0, h, w + 0.4, d + 0.4, 0.7, "hut-roof", end_colour="hut-white", wall_w=w, wall_d=d)
    # the ticket window, its sliding glass half open, the counter, and the sign board above (lettered)
    gbox("window", (0, 1.45, d / 2 + 0.01), (1.3, 0.8, 0.02), "ink")
    gbox("window-frame-t", (0, 1.88, d / 2 + 0.03), (1.45, 0.07, 0.05), "hull-navy")
    gbox("window-frame-b", (0, 1.02, d / 2 + 0.03), (1.45, 0.07, 0.05), "hull-navy")
    for s_ in (-1, 1):
        gbox(f"window-frame{s_}", (s_ * 0.69, 1.45, d / 2 + 0.03), (0.07, 0.86, 0.05), "hull-navy")
    gbox("window-glass", (0.32, 1.45, d / 2 + 0.035), (0.62, 0.78, 0.01), "glass-in")
    gbox("counter", (0, 1.0, d / 2 + 0.15), (1.5, 0.08, 0.3), "wood")
    gbox("ticket-roll", (-0.45, 1.08, d / 2 + 0.12), (0.12, 0.08, 0.1), "label")
    gbox("sign", (0, 2.2, d / 2 + 0.03), (2.0, 0.32, 0.04), "hull-navy")
    label("sign-text", "FERRY TICKETS", (0, 2.2, d / 2 + 0.055), 0.17, "ship-white")
    # the timetable, a lifebuoy, a bench and a bin
    gbox("timetable", (-w / 2 - 0.01, 1.5, 0.3), (0.02, 0.7, 0.5), "label")
    for i in range(5):
        gbox(f"timetable-line{i}", (-w / 2 - 0.025, 1.7 - i * 0.1, 0.3), (0.005, 0.03, 0.38), "ink")
    label("timetable-head", "SAILINGS", (-w / 2 - 0.025, 1.78, 0.3), 0.06, "awning-red", face="-X")
    k.cylinder("buoy", G(w / 2 + 0.05, 1.5, -0.2), 0.3, 0.08, M("buoy-orange"), axis="X", sides=12)
    gbox("bench-seat", (1.9, 0.45, 0.5), (0.4, 0.05, 1.4), "wood")
    gbox("bench-back", (2.08, 0.75, 0.5), (0.04, 0.4, 1.4), "wood")
    for z in (-0.1, 1.1):
        gbox(f"bench-leg{z}", (1.9, 0.22, z), (0.36, 0.44, 0.05), "ink")
    gcyl("bin", (-1.7, 0.0, 1.0), 0.22, 0.7, "hull-navy", sides=8)
    gbox("stovepipe", (0.8, h + 0.6, -0.5), (0.12, 0.7, 0.12), "ink")


# ======================================================================================== Hollow Farm
# Farmhouse at the origin (8 x 7, collision 8 x 4 x 7); the barn's solid is 11 x 5.2 x 15 at (20, 2.6, -6) and the
# silo's 4.2 x 9 x 4.2 at (29, 4.5, -10) (TownBuilder.FarmMesh). The van parks in the yard at (-7, 8).
k.PALETTE.update({
    "farm-white": (0.90, 0.88, 0.80), "barn-red": (0.60, 0.20, 0.16), "barn-trim": (0.92, 0.90, 0.84), "silo": (0.72, 0.74, 0.76),
    "silo-roof": (0.52, 0.54, 0.57), "hay": (0.85, 0.74, 0.42), "tractor-green": (0.25, 0.48, 0.22), "tractor-yellow": (0.95, 0.78, 0.18),
    "tyre": (0.10, 0.10, 0.11), "fence": (0.45, 0.33, 0.21), "water": (0.30, 0.45, 0.55),
})


def tractor(n, x, z, rot=0.0):
    root = k.empty(n, G(x, 0, z))
    root.rotation_euler = (0, 0, rot)
    parts = []
    def P(o):
        o.parent = root
        parts.append(o)
    P(gbox(f"{n}-body", (0, 1.05, 0.2), (0.8, 0.6, 1.8), "tractor-green", bevel=0.03))
    P(gbox(f"{n}-bonnet", (0, 1.25, 0.8), (0.7, 0.35, 1.0), "tractor-green", bevel=0.03))
    P(gbox(f"{n}-grille", (0, 1.1, 1.31), (0.6, 0.4, 0.04), "ink"))
    P(gbox(f"{n}-seat", (0, 1.55, -0.4), (0.45, 0.12, 0.4), "ink"))
    P(gbox(f"{n}-seat-back", (0, 1.8, -0.6), (0.45, 0.45, 0.08), "ink"))
    P(k.beam(f"{n}-wheel-col", G(0, 1.3, 0.1), G(0, 1.75, -0.1), 0.04, M("ink")))
    P(gcyl(f"{n}-steer", (0, 1.73, -0.12), 0.18, 0.03, "ink", sides=10))
    P(k.beam(f"{n}-exhaust", G(0.25, 1.4, 1.0), G(0.25, 2.3, 1.0), 0.06, M("ink"), round_=True))
    for s in (-1, 1):
        P(k.cylinder(f"{n}-rear{s}", G(s * 0.65, 0.75, -0.45), 0.75, 0.4, M("tyre"), axis="X", sides=14))
        P(k.cylinder(f"{n}-rear-hub{s}", G(s * 0.86, 0.75, -0.45), 0.35, 0.03, M("tractor-yellow"), axis="X", sides=10))
        P(k.cylinder(f"{n}-front{s}", G(s * 0.5, 0.42, 1.0), 0.42, 0.25, M("tyre"), axis="X", sides=12))
        P(k.cylinder(f"{n}-front-hub{s}", G(s * 0.63, 0.42, 1.0), 0.2, 0.03, M("tractor-yellow"), axis="X", sides=8))
        P(gbox(f"{n}-mudguard{s}", (s * 0.65, 1.55, -0.45), (0.45, 0.06, 1.2), "tractor-green"))
    return root


def farm_hollow():
    # --- farmhouse
    fw, fd, fh = 8.0, 7.0, 3.1
    gbox("fh-plinth", (0, -0.15, 0), (fw + 0.1, 0.3, fd + 0.1), "plinth")
    gbox("fh-walls", (0, fh / 2, 0), (fw, fh, fd), "farm-white")
    gable_roof("fh-roof", 0, 0, fh, fw + 0.8, fd + 0.8, 2.4, "roof-grey", end_colour="farm-white", wall_w=fw, wall_d=fd)
    gbox("fh-door", (0, 1.0, fd / 2 + 0.03), (1.0, 2.0, 0.06), "door-green")
    gbox("fh-door-frame", (0, 1.05, fd / 2 + 0.01), (1.25, 2.2, 0.04), "trim")
    for x in (-2.5, 2.5):
        framed_window(f"fh-w{x}", x, 1.7, fd / 2, 1.3, 1.0)
        framed_window(f"fh-wb{x}", x, 1.7, -fd / 2, 1.3, 1.0, out=-1)
    # porch on posts
    slab("fh-porch", (-2.0, 2.6, fd / 2), (2.0, 2.6, fd / 2), (2.0, 2.25, fd / 2 + 1.8), (-2.0, 2.25, fd / 2 + 1.8), 0.08, "roof-grey")
    for s in (-1, 1):
        gbox(f"fh-post{s}", (s * 1.8, 1.12, fd / 2 + 1.65), (0.14, 2.25, 0.14), "trim")
    gbox("fh-deck", (0, 0.08, fd / 2 + 0.9), (4.0, 0.16, 1.8), "wood-light")
    gbox("fh-chimney", (-2.6, fh + 1.5, -1.0), (0.7, 2.6, 0.7), "brick")
    for i, dx in enumerate((-0.15, 0.15)):
        gcyl(f"fh-pot{i}", (-2.6 + dx, fh + 2.8, -1.0), 0.09, 0.3, "chimney-pot", sides=8)
    # --- barn (red, white trim, big doors with X-bracing, hay loft)
    bx, bz, bw, bd, bh = 20.0, -6.0, 11.0, 15.0, 5.2
    gbox("barn-walls", (bx, bh / 2, bz), (bw, bh, bd), "barn-red")
    for i in range(int(bw / 0.4)):  # vertical boards on the front
        gbox(f"barn-board{i}", (bx - bw / 2 + 0.2 + i * 0.4, bh / 2, bz + bd / 2 + 0.01), (0.04, bh, 0.02), "brick-dark")
    gable_roof("barn-roof", bx, bz, bh, bw + 0.8, bd + 0.8, 3.2, "roof-charcoal", end_colour="barn-red", wall_w=bw, wall_d=bd)
    zf = bz + bd / 2 + 0.03
    gbox("barn-door-frame", (bx, 1.85, zf), (4.4, 3.8, 0.05), "barn-trim")
    for s in (-1, 1):
        dxc = bx + s * 1.05
        gbox(f"barn-door{s}", (dxc, 1.8, zf + 0.03), (2.0, 3.5, 0.05), "barn-red")
        k.beam(f"barn-x{s}a", G(dxc - 0.95, 0.1, zf + 0.07), G(dxc + 0.95, 3.5, zf + 0.07), 0.12, M("barn-trim"))
        k.beam(f"barn-x{s}b", G(dxc + 0.95, 0.1, zf + 0.07), G(dxc - 0.95, 3.5, zf + 0.07), 0.12, M("barn-trim"))
    gbox("barn-loft", (bx, bh + 1.0, zf), (1.6, 1.4, 0.05), "barn-trim")
    gbox("barn-loft-door", (bx, bh + 1.0, zf + 0.03), (1.3, 1.1, 0.05), "barn-red")
    gbox("barn-hoist", (bx, bh + 2.1, zf + 0.6), (0.15, 0.15, 1.3), "wood")
    for s in (-1, 1):
        for zz in (bz - 4, bz + 1):
            xw = bx + s * bw / 2
            gbox(f"barn-sw{s}{zz}-frame", (xw + s * 0.02, 2.6, zz), (0.05, 0.96, 1.16), "barn-trim")
            gbox(f"barn-sw{s}{zz}-glass", (xw + s * 0.045, 2.6, zz), (0.02, 0.8, 1.0), "glass")
            gbox(f"barn-sw{s}{zz}-bar", (xw + s * 0.06, 2.6, zz), (0.02, 0.8, 0.05), "barn-trim")
    # --- silo
    sx, sz = 29.0, -10.0
    gcyl("silo", (sx, 0, sz), 2.2, 9.0, "silo", sides=16)
    for i in range(6):
        gcyl(f"silo-band{i}", (sx, 1.0 + i * 1.5, sz), 2.23, 0.08, "silo-roof", sides=16)
    gcyl("silo-dome", (sx, 9.0, sz), 2.3, 1.8, "silo-roof", sides=16, r2=0.25)
    for i in range(20):
        gbox(f"silo-rung{i}", (sx, 0.5 + i * 0.42, sz + 2.28), (0.4, 0.04, 0.04), "steel")
    for s in (-1, 1):
        gbox(f"silo-rail{s}", (sx + s * 0.2, 4.6, sz + 2.28), (0.04, 8.4, 0.04), "steel")
    k.beam("silo-chute", G(sx - 1.8, 7.5, sz + 1.0), G(bx + bw / 2, 4.8, sz + 2.0), 0.3, M("silo-roof"), round_=True)
    # --- yard: hay bales, a trough, the tractor, and the old fence toward the road
    for i, (x, z, r) in enumerate(((12, 4, 0.2), (13.6, 4.3, -0.3), (12.8, 4.2, 0.0))):
        y = 0.65 if i < 2 else 1.95
        o = k.cylinder(f"bale{i}", G(x, y, z), 0.65, 1.2, M("hay"), axis="X", sides=12)
        o.rotation_euler.z += r
    gbox("trough", (6.5, 0.3, -5.0), (2.0, 0.6, 0.7), "steel")
    gbox("trough-water", (6.5, 0.55, -5.0), (1.85, 0.04, 0.55), "water")
    tractor("tractor", 9.0, 7.0, math.radians(-25))
    for i, x in enumerate((-8, -4, 4, 8)):
        gbox(f"fence-post{i}", (x, 0.6, 12), (0.15, 1.2, 0.15), "fence")
    for y in (0.5, 0.95):
        gbox(f"fence-rail{y}", (0, y, 12), (16.2, 0.1, 0.08), "fence")
    gbox("sign-post", (-9.5, 0.9, 12.3), (0.12, 1.8, 0.12), "fence")
    gbox("sign", (-9.5, 1.6, 12.38), (1.4, 0.5, 0.05), "farm-white")
    label("sign-text", "HOLLOW FARM\nEGGS", (-9.5, 1.6, 12.42), 0.13, "barn-red")


# ======================================================================================== nature (single meshes, drawn
# thousands of times by PlanetBuilder.Scatter and TownDressing: kept within ~1.5x the old code-built triangle counts)
k.PALETTE.update({
    "bark": (0.38, 0.27, 0.17), "bark-dark": (0.30, 0.21, 0.13), "leaf-1": (0.34, 0.56, 0.23), "leaf-2": (0.29, 0.50, 0.20),
    "leaf-3": (0.40, 0.62, 0.27), "needle-1": (0.19, 0.38, 0.21), "needle-2": (0.23, 0.44, 0.25), "needle-3": (0.27, 0.50, 0.29),
    "rock-1": (0.52, 0.50, 0.48), "rock-2": (0.44, 0.42, 0.41), "moss": (0.36, 0.48, 0.26), "cactus": (0.33, 0.52, 0.30),
    "cactus-dark": (0.27, 0.45, 0.25), "apple": (0.80, 0.16, 0.12), "blossom": (0.95, 0.85, 0.88),
})


def blob(n, c, rx, ry_up, ry_down, colour, sides=7, rot=0.0):
    """A faceted canopy lump: two cones base to base (like LowPoly.Gem), centred at c (Godot)."""
    x, y, z = c
    a = k.cone(f"{n}-u", G(x, y + ry_up / 2, z), rx, 0.0, ry_up, M(colour), sides=sides, rot=(0, 0, rot))
    b = k.cone(f"{n}-d", G(x, y - ry_down / 2, z), 0.0, rx, ry_down, M(colour), sides=sides, rot=(0, 0, rot))
    return a, b


def nature_oak():
    gcyl("trunk", (0, 0, 0), 0.24, 2.0, "bark", sides=6, r2=0.15)
    k.beam("branch-a", G(0, 1.6, 0), G(0.7, 2.5, 0.3), 0.14, M("bark"))
    k.beam("branch-b", G(0, 1.7, 0), G(-0.6, 2.6, -0.3), 0.12, M("bark"))
    blob("crown", (0, 3.1, 0), 1.7, 1.5, 1.1, "leaf-1", sides=7)
    blob("crown-r", (0.85, 2.7, 0.4), 1.05, 0.9, 0.6, "leaf-2", sides=6, rot=0.4)
    blob("crown-l", (-0.75, 2.85, -0.35), 1.0, 0.9, 0.6, "leaf-3", sides=6, rot=0.9)


def nature_pine():
    gcyl("trunk", (0, 0, 0), 0.2, 1.4, "bark-dark", sides=5, r2=0.13)
    for i, (y, r, h, c) in enumerate(((0.9, 1.6, 2.4, "needle-1"), (2.0, 1.25, 2.1, "needle-2"), (3.1, 0.9, 1.8, "needle-3"), (4.1, 0.5, 1.3, "needle-3"))):
        k.cone(f"tier{i}", G(0, y + h / 2, 0), r, 0.0, h, M(c), sides=7, rot=(0, 0, i * 0.45))


def nature_rock():
    blob("rock", (0, 0.25, 0), 0.9, 0.55, 0.4, "rock-1", sides=5)
    blob("rock-b", (0.6, 0.12, 0.35), 0.5, 0.35, 0.3, "rock-2", sides=4, rot=0.7)
    blob("moss", (-0.15, 0.62, -0.1), 0.45, 0.12, 0.05, "moss", sides=5)


def nature_cactus():
    gcyl("stem", (0, 0, 0), 0.28, 2.3, "cactus", sides=7, r2=0.22)
    gcyl("stem-top", (0, 2.3, 0), 0.22, 0.2, "cactus", sides=7, r2=0.1)
    k.beam("arm-r", G(0.15, 1.2, 0), G(0.65, 1.3, 0), 0.22, M("cactus-dark"), round_=True)
    gcyl("arm-r-up", (0.68, 1.2, 0), 0.12, 0.75, "cactus", sides=6, r2=0.09)
    k.beam("arm-l", G(-0.15, 0.9, 0), G(-0.5, 0.95, 0.1), 0.18, M("cactus-dark"), round_=True)
    gcyl("arm-l-up", (-0.52, 0.9, 0.1), 0.1, 0.5, "cactus", sides=6, r2=0.07)
    gcyl("flower", (0, 2.45, 0), 0.08, 0.06, "apple", sides=5)


def nature_fruit_tree():
    gcyl("trunk", (0, 0, 0), 0.13, 1.3, "bark", sides=6, r2=0.1)
    k.beam("fork-a", G(0, 1.1, 0), G(0.45, 1.8, 0.2), 0.09, M("bark"))
    k.beam("fork-b", G(0, 1.15, 0), G(-0.4, 1.85, -0.15), 0.08, M("bark"))
    blob("crown", (0, 2.2, 0), 1.25, 0.9, 0.7, "leaf-3", sides=8)
    blob("crown-b", (0.5, 2.0, 0.35), 0.75, 0.6, 0.4, "leaf-1", sides=6, rot=0.5)
    for i in range(9):
        a = i * 2.39
        r = 0.9 + (i % 3) * 0.12
        gcyl(f"apple{i}", (math.cos(a) * r, 1.75 + (i % 4) * 0.18, math.sin(a) * r), 0.07, 0.12, "apple", sides=5)
    gbox("prop", (0.5, 0.6, 0.0), (0.05, 1.2, 0.05), "wood-light")  # a stick holding up the heavy branch


# ======================================================================================== street things
def street_lamp():
    """Concrete-grey column, arm reaching over the road (-Z), the head lit warm."""
    gcyl("base", (0, 0, 0), 0.16, 0.5, "steel", sides=8, r2=0.11)
    gcyl("column", (0, 0.5, 0), 0.09, 4.6, "steel", sides=8, r2=0.06)
    k.beam("arm", G(0, 5.0, 0), G(0, 5.25, -1.3), 0.07, M("steel"), round_=True)
    gbox("head", (0, 5.18, -1.45), (0.32, 0.16, 0.6), "steel", bevel=0.03)
    gbox("lens", (0, 5.08, -1.45), (0.24, 0.04, 0.48), "lampshade")
    gbox("door", (0, 0.9, 0.095), (0.1, 0.3, 0.02), "ink")


# ======================================================================================== cars and vans (front faces -Z)
k.PALETTE.update({
    "car-teal": (0.24, 0.50, 0.52), "car-mustard": (0.80, 0.62, 0.20), "car-maroon": (0.50, 0.16, 0.18), "car-cream": (0.88, 0.84, 0.70),
    "car-glass": (0.28, 0.38, 0.46), "chrome": (0.80, 0.81, 0.82), "headlamp": (1.0, 0.95, 0.75), "tail": (0.70, 0.08, 0.06),
    "nez-blue": (0.12, 0.20, 0.50), "nez-letter": (0.95, 0.88, 0.45), "dish": (0.88, 0.88, 0.86), "plate": (0.95, 0.94, 0.88), "wood-panel": (0.55, 0.38, 0.22),
})


def car(body, length=3.9, roof_len=2.0, roof_shift=0.15, estate=False, wood=False, hatch=False):
    w = 1.7
    gbox("body", (0, 0.58, 0), (w, 0.55, length), body, bevel=0.06)
    gbox("sill", (0, 0.32, 0), (w + 0.02, 0.06, length - 0.6), "ink")
    if estate:
        roof_len, roof_shift = length * 0.62, 0.45
    if hatch:
        roof_len, roof_shift = length * 0.5, 0.35
    rz = roof_shift
    # cabin: glass band then roof
    gbox("glass", (0, 1.07, rz), (w - 0.12, 0.42, roof_len), "car-glass")
    gbox("roof", (0, 1.31, rz), (w - 0.1, 0.07, roof_len - 0.05), body, bevel=0.02)
    for sx in (-1, 1):
        gbox(f"pillar-a{sx}", (sx * (w / 2 - 0.08), 1.07, rz - roof_len / 2 + 0.05), (0.07, 0.42, 0.08), body)
        gbox(f"pillar-b{sx}", (sx * (w / 2 - 0.07), 1.07, rz), (0.07, 0.42, 0.08), body)
        gbox(f"pillar-c{sx}", (sx * (w / 2 - 0.08), 1.07, rz + roof_len / 2 - 0.05), (0.07, 0.42, 0.1), body)
        if wood:
            gbox(f"wood{sx}", (sx * (w / 2 + 0.005), 0.62, 0.2), (0.01, 0.3, length - 1.2), "wood-panel")
        gbox(f"handle{sx}", (sx * (w / 2 + 0.01), 0.75, -0.2), (0.02, 0.04, 0.16), "chrome")
        gbox(f"mirror{sx}", (sx * (w / 2 + 0.1), 0.95, rz - roof_len / 2 + 0.2), (0.12, 0.1, 0.06), "ink")
    for zz, name in ((-length / 2 - 0.02, "front"), (length / 2 + 0.02, "back")):
        gbox(f"bumper-{name}", (0, 0.42, zz), (w + 0.06, 0.12, 0.08), "chrome")
        gbox(f"plate-{name}", (0, 0.55, zz - 0.02 * (1 if zz < 0 else -1)), (0.5, 0.12, 0.02), "plate")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.58, 0.7, -length / 2 - 0.005), (0.3, 0.16, 0.02), "headlamp")
        gbox(f"tail{sx}", (sx * 0.62, 0.7, length / 2 + 0.005), (0.25, 0.14, 0.02), "tail")
    gbox("grille", (0, 0.68, -length / 2 - 0.006), (0.7, 0.16, 0.02), "ink")
    for sx in (-1, 1):
        for sz in (-1, 1):
            zz = sz * (length / 2 - 0.7)
            k.cylinder(f"wheel{sx}{sz}", G(sx * 0.78, 0.31, zz), 0.31, 0.2, M("tyre"), axis="X", sides=12)
            k.cylinder(f"hub{sx}{sz}", G(sx * 0.89, 0.31, zz), 0.16, 0.02, M("chrome"), axis="X", sides=8)
            gbox(f"arch{sx}{sz}", (sx * (w / 2 + 0.005), 0.62, zz), (0.02, 0.1, 0.75), "ink")


def nez_plaque():
    """ROOM2: the enamel plaque the national phone company screws by the door of every house it signs (NezView)."""
    gbox("plate", (0, 0, 0.008), (0.5, 0.32, 0.016), "nez-blue", bevel=0.004)
    gbox("rim", (0, 0, 0.004), (0.52, 0.34, 0.008), "nez-letter")
    k.cylinder("crest", G(0, 0.09, 0.018), 0.04, 0.004, M("nez-letter"), axis="Y", sides=10)
    k.cylinder("crest-bell", G(0, 0.09, 0.022), 0.02, 0.006, M("nez-blue"), axis="Y", sides=8)
    label("text", "NATIONAL\nTELEPHONE", (0, -0.045, 0.017), 0.068, "nez-letter")
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.cylinder(f"screw{sx}{sy}", G(sx * 0.225, sy * 0.135, 0.018), 0.007, 0.004, M("steel"), axis="Y", sides=6)


def nez_van():
    """The national phone company's van: same size as yours (2.0 x 1.9 x 4.6), blue, lettered both sides."""
    L, Wd = 4.6, 2.0
    gbox("body", (0, 1.15, 0.25), (Wd, 1.7, L - 0.5), "nez-blue", bevel=0.05)
    gbox("cab", (0, 0.95, -L / 2 + 0.35), (Wd, 1.3, 0.7), "nez-blue", bevel=0.08)
    gbox("windscreen", (0, 1.5, -L / 2 + 0.34), (1.7, 0.5, 0.65), "car-glass")
    gbox("stripe", (0, 0.85, 0.1), (Wd + 0.02, 0.18, L - 0.2), "nez-letter")
    for sx in (-1, 1):
        gbox(f"side-window{sx}", (sx * (Wd / 2 + 0.005), 1.5, -L / 2 + 0.95), (0.01, 0.45, 0.6), "car-glass")
        label(f"letter{sx}", "NATIONAL TELEPHONE", (sx * (Wd / 2 + 0.012), 1.45, 0.6), 0.2, "nez-letter", face="+X" if sx > 0 else "-X")
        gbox(f"mirror{sx}", (sx * (Wd / 2 + 0.12), 1.4, -L / 2 + 0.6), (0.1, 0.2, 0.06), "ink")
    gbox("bumper-f", (0, 0.4, -L / 2 - 0.02), (Wd + 0.06, 0.16, 0.1), "ink")
    gbox("bumper-b", (0, 0.4, L / 2 + 0.02), (Wd + 0.06, 0.16, 0.1), "ink")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.7, 0.72, -L / 2 - 0.005), (0.3, 0.18, 0.02), "headlamp")
        gbox(f"tail{sx}", (sx * 0.85, 0.8, L / 2 + 0.005), (0.15, 0.3, 0.02), "tail")
        for sz in (-1, 1):
            zz = sz * (L / 2 - 0.8)
            k.cylinder(f"wheel{sx}{sz}", G(sx * 0.9, 0.36, zz), 0.36, 0.24, M("tyre"), axis="X", sides=12)
            k.cylinder(f"hub{sx}{sz}", G(sx * 1.03, 0.36, zz), 0.18, 0.02, M("chrome"), axis="X", sides=8)
    gbox("back-door-seam", (0, 1.15, L / 2 + 0.005), (0.02, 1.5, 0.01), "ink")
    gbox("roof-rack", (0, 2.05, 0.5), (1.6, 0.06, 2.6), "steel")
    gbox("ladder", (0.3, 2.13, 0.5), (0.45, 0.08, 2.8), "steel")
    gcyl("beacon", (-0.5, 2.0, -1.2), 0.1, 0.15, "car-mustard", sides=8)
    gbox("plate-f", (0, 0.55, -L / 2 - 0.07), (0.5, 0.12, 0.02), "plate")


# ======================================================================================== people (stand at the origin, face +Z)
k.PALETTE.update({
    "skin-3": (0.72, 0.52, 0.38), "hair-grey": (0.72, 0.72, 0.70), "hair-blond": (0.82, 0.68, 0.40), "hair-red": (0.62, 0.30, 0.15),
    "cardigan": (0.55, 0.40, 0.26), "jumper-yellow": (0.88, 0.74, 0.30), "shirt-blue": (0.62, 0.72, 0.85), "trouser-grey": (0.40, 0.40, 0.42),
    "tweed": (0.42, 0.42, 0.28), "denim": (0.32, 0.42, 0.60), "black-tee": (0.15, 0.15, 0.17), "waistcoat": (0.30, 0.22, 0.30),
    "dress-green": (0.30, 0.50, 0.38), "shop-coat": (0.56, 0.42, 0.28),
    "skin-1": (0.86, 0.66, 0.52), "skin-2": (0.55, 0.38, 0.27), "hair-dark": (0.16, 0.12, 0.10), "hair-brown": (0.40, 0.26, 0.15),
    "overalls": (0.25, 0.40, 0.60), "overalls-dark": (0.19, 0.31, 0.47), "cap-blue": (0.20, 0.25, 0.40), "shoe": (0.14, 0.11, 0.09),
    "hoodie": (0.48, 0.22, 0.42), "jeans": (0.24, 0.30, 0.44), "tee": (0.92, 0.90, 0.84), "headphones": (0.15, 0.15, 0.16),
    "clipboard": (0.50, 0.35, 0.20), "paper": (0.95, 0.93, 0.86), "hi-vis": (0.95, 0.75, 0.15),
})


def person(top, legs, skin, hair, cap=None, bib=False, clipboard=False, headphones=False, hood=False, holding=True, extras=()):
    """A low-poly person. `holding` bends both forearms forward (carrying something); otherwise arms hang.
    extras: glasses, apron, tie, scarf, flatcap, waistcoat, cardigan, bald, long-hair, stripes, coat."""
    # shoes and legs
    for s in (-1, 1):
        gbox(f"shoe{s}", (s * 0.1, 0.05, 0.04), (0.13, 0.1, 0.28), "shoe", bevel=0.02)
        gcyl(f"shin{s}", (s * 0.1, 0.1, 0), 0.065, 0.42, legs, sides=6, r2=0.075)
        gcyl(f"thigh{s}", (s * 0.1, 0.5, 0), 0.08, 0.42, legs, sides=6, r2=0.09)
    gbox("hips", (0, 0.95, 0), (0.36, 0.16, 0.22), legs, bevel=0.03)
    # torso, a little wider at the shoulders
    k.cone("torso", G(0, 1.25, 0), 0.19, 0.23, 0.5, M(top), sides=8)
    o = bpy.context.active_object
    o.scale = (1.0, 0.62, 1.0)
    if bib:
        gbox("bib", (0, 1.2, 0.12), (0.22, 0.3, 0.02), legs)
        for sx in (-1, 1):
            k.beam(f"strap{sx}", G(sx * 0.09, 1.34, 0.125), G(sx * 0.12, 1.5, 0.06), 0.035, M(legs))
            gcyl(f"button{sx}", (sx * 0.09, 1.33, 0.13), 0.015, 0.01, "steel", sides=6)
        gbox("pocket", (0.0, 1.17, 0.135), (0.1, 0.08, 0.01), "overalls-dark")
    if hood:
        k.cone("hood", G(0, 1.47, -0.1), 0.17, 0.12, 0.16, M(top), sides=8)
        gbox("pouch", (0, 1.1, 0.13), (0.24, 0.12, 0.02), top)
        for sx in (-1, 1):
            k.beam(f"cord{sx}", G(sx * 0.04, 1.47, 0.12), G(sx * 0.05, 1.3, 0.14), 0.012, M("tee"))
    gcyl("neck", (0, 1.48, 0), 0.05, 0.07, skin, sides=6)
    # arms: upper arm down, forearm forward (holding something at waist height)
    for s in (-1, 1):
        sh = (s * 0.25, 1.46, 0)
        el = (s * 0.27, 1.17, 0.02)
        wr = ((s * 0.2, 1.05, 0.24) if (clipboard and s == 1) or s == -1 else (s * 0.28, 0.92, 0.04)) if holding else (s * 0.29, 0.9, 0.05)
        k.beam(f"upper{s}", G(*sh), G(*el), 0.11, M(top), round_=True)
        k.beam(f"fore{s}", G(*el), G(*wr), 0.095, M(top), round_=True)
        gbox(f"hand{s}", (wr[0], wr[1], wr[2] + 0.03), (0.07, 0.09, 0.08), skin, bevel=0.02)
    # head: face, nose, ears, hair (or a cap)
    gbox("head", (0, 1.64, 0), (0.2, 0.25, 0.22), skin, bevel=0.05)
    gbox("nose", (0, 1.62, 0.12), (0.04, 0.06, 0.04), skin)
    for s in (-1, 1):
        gbox(f"ear{s}", (s * 0.105, 1.63, 0), (0.025, 0.06, 0.05), skin)
        gbox(f"eye{s}", (s * 0.05, 1.67, 0.111), (0.03, 0.02, 0.01), "ink")
    gbox("mouth", (0, 1.57, 0.111), (0.06, 0.012, 0.01), "skin-2" if skin == "skin-1" else "ink")
    if "bald" in extras:
        for sx in (-1, 1):
            gbox(f"hair-side{sx}", (sx * 0.1, 1.66, -0.03), (0.03, 0.1, 0.16), hair)
        gbox("hair-back", (0, 1.64, -0.1), (0.21, 0.1, 0.05), hair)
    else:
        gbox("hair", (0, 1.74, -0.02), (0.22, 0.08, 0.24), hair, bevel=0.03)
        gbox("hair-back", (0, 1.66 if "long-hair" not in extras else 1.55, -0.1), (0.21, 0.16 if "long-hair" not in extras else 0.36, 0.05), hair)
    if "glasses" in extras:
        for sx in (-1, 1):
            gbox(f"lens{sx}", (sx * 0.05, 1.67, 0.115), (0.06, 0.045, 0.01), "glass-in")
            gbox(f"rim{sx}", (sx * 0.05, 1.67, 0.113), (0.07, 0.055, 0.008), "ink")
        gbox("bridge", (0, 1.675, 0.116), (0.03, 0.01, 0.01), "ink")
    if "apron" in extras:
        gbox("apron", (0, 1.05, 0.135), (0.3, 0.6, 0.02), "pillow")
        gbox("apron-pocket", (0, 0.95, 0.147), (0.16, 0.1, 0.01), "rug-edge")
        k.beam("apron-tie", G(-0.15, 1.3, 0.13), G(0.15, 1.3, 0.13), 0.02, M("pillow"))
    if "tie" in extras:
        gbox("collar", (0, 1.46, 0.08), (0.16, 0.05, 0.06), "tee")
        gbox("tie", (0, 1.28, 0.135), (0.06, 0.32, 0.015), "book-1")
    if "scarf" in extras:
        gcyl("scarf", (0, 1.43, 0), 0.11, 0.08, "book-4", sides=8)
        for i in range(4):
            gbox(f"scarf-tail{i}", (0.07, 1.36 - i * 0.09, 0.13), (0.07, 0.09, 0.02), "book-4" if i % 2 == 0 else "book-1")
    if "flatcap" in extras:
        gbox("flatcap", (0, 1.785, 0.02), (0.24, 0.05, 0.26), "roof-brown", bevel=0.02)
        gbox("flatcap-peak", (0, 1.77, 0.15), (0.22, 0.02, 0.08), "roof-brown")
    if "waistcoat" in extras:
        gbox("shirt-front", (0, 1.3, 0.125), (0.1, 0.32, 0.01), "tee")
        for i in range(3):
            gcyl(f"wc-button{i}", (0.06, 1.15 + i * 0.08, 0.13), 0.01, 0.008, "brass", sides=6)
    if "cardigan" in extras:
        gbox("cardigan-edge", (0.0, 1.22, 0.128), (0.04, 0.46, 0.01), "rug-edge")
        for i in range(4):
            gcyl(f"cg-button{i}", (0.0, 1.05 + i * 0.1, 0.133), 0.012, 0.008, "wood-light", sides=6)
    if "stripes" in extras:
        for i in range(4):
            gcyl(f"stripe{i}", (0, 1.06 + i * 0.1, 0), 0.215 - i * 0.008, 0.035, "book-2", sides=8)
    if "coat" in extras:  # a long shopkeeper's coat over the trousers
        k.cone("coat-skirt", G(0, 0.82, 0), 0.24, 0.2, 0.36, M(top), sides=8)
        for i in range(3):
            gcyl(f"coat-button{i}", (0, 0.85 + i * 0.15, 0.15), 0.012, 0.008, "ink", sides=6)
        gbox("coat-pocket", (0.11, 1.38, 0.125), (0.08, 0.06, 0.01), "ink")
        gbox("coat-pens", (0.11, 1.42, 0.13), (0.02, 0.06, 0.01), "book-1")
    if cap:
        gbox("cap", (0, 1.78, 0.0), (0.23, 0.07, 0.24), cap, bevel=0.03)
        gbox("peak", (0, 1.75, 0.15), (0.2, 0.02, 0.12), cap)
        gbox("badge", (0, 1.785, 0.122), (0.06, 0.03, 0.005), "hi-vis")
    if headphones:
        k.beam("band", G(-0.115, 1.66, 0), G(0, 1.8, 0), 0.025, M("headphones"))
        k.beam("band2", G(0, 1.8, 0), G(0.115, 1.66, 0), 0.025, M("headphones"))
        for s in (-1, 1):
            gcyl(f"cup{s}", (s * 0.12, 1.6, 0), 0.05, 0.05, "headphones", sides=8)
        k.beam("lead", G(0.12, 1.58, 0), G(0.15, 1.1, 0.12), 0.01, M("headphones"))
    if not holding:
        pass
    elif clipboard:
        gbox("clipboard", (0.12, 1.08, 0.3), (0.24, 0.32, 0.02), "clipboard", rot_y=0.3)
        gbox("clip-paper", (0.12, 1.06, 0.312), (0.2, 0.26, 0.005), "paper", rot_y=0.3)
        gbox("pen", (-0.18, 1.1, 0.28), (0.01, 0.12, 0.01), "ink")
    elif headphones:
        gbox("floppy", (-0.2, 1.08, 0.3), (0.13, 0.13, 0.005), "headphones")
        gbox("floppy-label", (-0.2, 1.11, 0.304), (0.09, 0.05, 0.003), "paper")


# ======================================================================================== your room (the HQ), outside only
# RoomBuilder's walls are 0.1 thick on the 6 x 5 boundary, 2.7 high, doorway 1.0 wide at x = 1.2 on the +Z wall,
# a window 1.2 x 0.9 at z = 0.8, y = 1.6 on the +X wall. This model is a skin just outside them, so everything inside
# (switchboard, desk, bed) is untouched. The shop sign is a Label3D at z = 2.57: the board sits just behind it.
k.PALETTE.update({"render": (0.74, 0.66, 0.52), "bike-red": (0.70, 0.15, 0.12), "bin": (0.30, 0.34, 0.30)})


def room_hq():
    W2, D2, H = 3.0, 2.5, 2.7
    o = 0.06          # skin sits this far outside the boundary
    top = 3.0
    dx0, dx1 = 0.7, 1.7
    # a plinth round the outside of the walls only (the room's own floor is inside at y = 0)
    po = o + 0.05
    gbox("plinth-back", (0, 0.1, -D2 - po), (2 * W2 + 2 * po + 0.1, 0.3, 0.1), "plinth")
    for sx in (-1, 1):
        gbox(f"plinth-side{sx}", (sx * (W2 + po), 0.1, 0), (0.1, 0.3, 2 * D2 + 2 * po), "plinth")
    gbox("plinth-front-l", ((-W2 - po + dx0) / 2, 0.1, D2 + po), (dx0 + W2 + po, 0.3, 0.1), "plinth")
    gbox("plinth-front-r", ((dx1 + W2 + po) / 2, 0.1, D2 + po), (W2 + po - dx1, 0.3, 0.1), "plinth")
    # back and left walls: whole
    gbox("skin-back", (0, top / 2, -D2 - o), (2 * W2 + 2 * o, top, 0.02), "render")
    gbox("skin-left", (-W2 - o, top / 2, 0), (0.02, top, 2 * D2 + 2 * o), "render")
    # right wall, round the window (z 0.2..1.4, y 1.15..2.05)
    zx0, zx1, wy0, wy1 = 0.2, 1.4, 1.15, 2.05
    x = W2 + o
    gbox("skin-right-a", (x, top / 2, (-D2 - o + zx0) / 2), (0.02, top, zx0 + D2 + o), "render")
    gbox("skin-right-b", (x, top / 2, (zx1 + D2 + o) / 2), (0.02, top, D2 + o - zx1), "render")
    gbox("skin-right-c", (x, wy0 / 2, (zx0 + zx1) / 2), (0.02, wy0, zx1 - zx0), "render")
    gbox("skin-right-d", (x, (wy1 + top) / 2, (zx0 + zx1) / 2), (0.02, top - wy1, zx1 - zx0), "render")
    gbox("win-frame-t", (x + 0.03, wy1 + 0.04, 0.8), (0.06, 0.08, 1.36), "trim")
    gbox("win-frame-b", (x + 0.05, wy0 - 0.05, 0.8), (0.12, 0.07, 1.45), "trim")
    for zz in (zx0 - 0.04, zx1 + 0.04):
        gbox(f"win-frame-s{zz}", (x + 0.03, (wy0 + wy1) / 2, zz), (0.06, wy1 - wy0 + 0.16, 0.08), "trim")
    # front wall, round the doorway
    z = D2 + 0.055
    gbox("skin-front-l", (( -W2 - o + dx0) / 2, top / 2, z), (dx0 + W2 + o, top, 0.01), "render")
    gbox("skin-front-r", ((dx1 + W2 + o) / 2, top / 2, z), (W2 + o - dx1, top, 0.01), "render")
    gbox("skin-front-top", (1.2, (2.1 + top) / 2, z), (1.0, top - 2.1, 0.01), "render")
    for xx in (dx0 - 0.05, dx1 + 0.05):
        gbox(f"door-post{xx}", (xx, 1.08, z + 0.03), (0.1, 2.16, 0.06), "trim")
    gbox("door-head", (1.2, 2.17, z + 0.03), (1.2, 0.1, 0.06), "trim")
    # the door, standing open flat against the wall to the left of the doorway
    gbox("door-leaf", (dx0 - 0.58, 1.05, z + 0.06), (0.95, 2.05, 0.05), "door-green")
    gbox("door-knob", (dx0 - 0.98, 1.0, z + 0.1), (0.05, 0.05, 0.05), "brass")
    gbox("letter-slot", (dx0 - 0.58, 1.2, z + 0.09), (0.25, 0.04, 0.01), "brass")
    # the sign board behind the painted lettering, a lamp over the door
    gbox("sign-board", (1.2, 2.42, z + 0.0085), (3.2, 0.42, 0.007), "label")   # front at 2.567, the lettering at 2.57
    gbox("sign-edge", (1.2, 2.42, z + 0.0065), (3.32, 0.52, 0.003), "ink")
    k.beam("lamp-arm", G(2.1, 2.2, z), G(2.1, 2.3, z + 0.35), 0.03, M("ink"))
    gcyl("lamp-shade", (2.1, 2.12, z + 0.4), 0.14, 0.16, "ink", sides=8, r2=0.04)
    gbox("lamp-bulb", (2.1, 2.1, z + 0.4), (0.08, 0.05, 0.08), "lampshade")
    # a pitched roof (ridge along X) over the old flat slab, with gables, gutters and a downpipe
    gable_roof("roof", 0, 0, 2.95, 2 * W2 + 0.8, 2 * D2 + 0.8, 1.6, "roof-red", end_colour="render", wall_w=2 * W2 + 2 * o + 0.02, wall_d=2 * D2 + 2 * o)
    for sz in (-1, 1):
        gbox(f"gutter{sz}", (0, 2.9, sz * (D2 + 0.45)), (2 * W2 + 0.8, 0.1, 0.1), "gutter")
    gbox("downpipe", (W2 + 0.2, 1.45, D2 + 0.4), (0.08, 2.9, 0.08), "gutter")
    gbox("chimney", (-1.8, 3.9, -0.8), (0.5, 1.4, 0.5), "brick")
    gcyl("chimney-pot", (-1.8, 4.6, -0.8), 0.08, 0.28, "chimney-pot", sides=8)
    # the aerial the whole business started with
    k.beam("aerial-mast", G(1.8, 3.5, -0.6), G(1.8, 6.0, -0.6), 0.05, M("steel"), round_=True)
    for i, y in enumerate((5.2, 5.7)):
        k.beam(f"aerial-boom{i}", G(1.8, y, -1.4), G(1.8, y, 0.2), 0.025, M("steel"))
        for j in range(5):
            zz = -1.3 + j * 0.35
            k.beam(f"aerial-el{i}{j}", G(1.8 - 0.45 + j * 0.05, y, zz), G(1.8 + 0.45 - j * 0.05, y, zz), 0.012, M("steel"))
    k.beam("aerial-lead", G(1.8, 4.0, -0.6), G(W2 + 0.07, 2.4, -1.2), 0.012, M("ink"))
    # bins and a bicycle against the left wall
    for i, zz in enumerate((-0.6, 0.2)):
        gcyl(f"bin{i}", (-W2 - 0.45, 0, zz), 0.28, 0.85, "bin", sides=10, r2=0.31)
        gcyl(f"bin-lid{i}", (-W2 - 0.45, 0.85, zz), 0.33, 0.06, "bin", sides=10)
    bx, bz = -W2 - 0.25, 1.6
    for zz in (bz - 0.55, bz + 0.55):
        k.cylinder(f"bike-wheel{zz}", G(bx, 0.34, zz), 0.34, 0.03, M("tyre"), axis="X", sides=14)
    k.beam("bike-top", G(bx, 0.8, bz - 0.35), G(bx, 0.8, bz + 0.3), 0.04, M("bike-red"), round_=True)
    k.beam("bike-down", G(bx, 0.8, bz + 0.3), G(bx, 0.34, bz), 0.04, M("bike-red"), round_=True)
    k.beam("bike-seat-tube", G(bx, 0.34, bz), G(bx, 0.85, bz - 0.4), 0.04, M("bike-red"), round_=True)
    k.beam("bike-stay", G(bx, 0.34, bz), G(bx, 0.34, bz - 0.55), 0.03, M("bike-red"), round_=True)
    k.beam("bike-fork", G(bx, 0.8, bz + 0.3), G(bx, 0.34, bz + 0.55), 0.03, M("steel"), round_=True)
    gbox("bike-saddle", (bx, 0.9, bz - 0.42), (0.1, 0.05, 0.22), "ink")
    k.beam("bike-bars", G(bx - 0.22, 0.98, bz + 0.33), G(bx + 0.22, 0.98, bz + 0.33), 0.03, M("steel"), round_=True)
    gbox("bike-basket", (bx, 0.92, bz + 0.5), (0.3, 0.2, 0.25), "wood-light")


# ---------------------------------------------------------------------------------------- your room's own walls (ROOM1)
# RoomBuilder.BuildShell's boxes as a model: the same floor, walls and ceiling (collision stays code-built), painted two
# tones inside with a dado rail, skirting, a ceiling with joists and a damp patch, a pendant lamp where the room's light is,
# the window framed round the code's glowing pane (east wall, z 0.2..1.4, y 1.15..2.05; no sill: the keepsake shelf is
# under it), the doorway's lining, a light switch, the meter board, a pipe in the corner, a socket with the kettle's flex,
# and the shelf of radio parts over the filing cabinet. Kept clear: the frame's wall (north, x -2.96..-0.54), the line
# plan (north, x 0.7..1.9, y 1.18..2.02), the memory wall (south, x -1.68..0.62, y 0.98..2.34), the left wall's
# boards (x -2.95, z -1.6..1.35), the ad board (east, z -1.55..-0.75) and the keepsake shelf (east, z 0.35..1.25, y 1.0).
k.PALETTE.update({"room-paint": (0.80, 0.74, 0.60), "room-dado": (0.36, 0.40, 0.30), "damp": (0.62, 0.56, 0.44),
                  "enamel": (0.22, 0.32, 0.26), "bulb": (1.0, 0.92, 0.70), "conduit": (0.52, 0.52, 0.50),
                  "valve": (0.78, 0.80, 0.78), "radio-wood": (0.48, 0.30, 0.17), "grille-cloth": (0.70, 0.60, 0.42),
                  "cardboard": (0.66, 0.52, 0.34), "copper": (0.76, 0.44, 0.24), "meter-face": (0.92, 0.90, 0.82),
                  "wire-red": (0.75, 0.15, 0.10), "wire-blue": (0.15, 0.30, 0.70)})


def room_shell():
    Wh, Dh, H = 3.0, 2.5, 2.7
    ix, iz = Wh - 0.05, Dh - 0.05          # the walls' inner faces
    dx0, dx1, dh = 0.7, 1.7, 2.1           # the doorway in the south (+Z) wall
    gbox("floor", (0, -0.25, 0), (2 * Wh, 0.5, 2 * Dh), "floorboard")
    gbox("ceiling", (0, H + 0.05, 0), (2 * Wh, 0.1, 2 * Dh), "ceiling")
    gbox("wall-n", (0, H / 2, -Dh), (2 * Wh, H, 0.1), "room-paint")
    gbox("wall-w", (-Wh, H / 2, 0), (0.1, H, 2 * Dh), "room-paint")
    gbox("wall-e", (Wh, H / 2, 0), (0.1, H, 2 * Dh), "room-paint")
    gbox("wall-s-l", ((-Wh + dx0) / 2, H / 2, Dh), (dx0 + Wh, H, 0.1), "room-paint")
    gbox("wall-s-r", ((dx1 + Wh) / 2, H / 2, Dh), (Wh - dx1, H, 0.1), "room-paint")
    gbox("wall-s-top", (1.2, (H + dh) / 2, Dh), (1.0, H - dh, 0.1), "room-paint")
    # the lower walls painted dark (it hides the knocks), a dado rail over it, skirting under it
    dado, t = 1.0, 0.004
    def band(name, c, s):
        gbox(f"dado-{name}", c, s, "room-dado")
    band("n", (0, (dado + 0.1) / 2, -iz + t), (2 * ix, dado - 0.1, 2 * t))
    band("w", (-ix + t, (dado + 0.1) / 2, 0), (2 * t, dado - 0.1, 2 * iz))
    band("e", (ix - t, (dado + 0.1) / 2, 0), (2 * t, dado - 0.1, 2 * iz))
    band("s-l", ((-ix + dx0) / 2, (dado + 0.1) / 2, iz - t), (dx0 + ix, dado - 0.1, 2 * t))
    band("s-r", ((dx1 + ix) / 2, (dado + 0.1) / 2, iz - t), (ix - dx1, dado - 0.1, 2 * t))
    for name, c, s in (("n", (0, 0, -iz + 0.012), (2 * ix, 0, 0.024)), ("w", (-ix + 0.012, 0, 0), (0.024, 0, 2 * iz)),
                       ("e", (ix - 0.012, 0, 0), (0.024, 0, 2 * iz)), ("s-l", ((-ix + dx0) / 2, 0, iz - 0.012), (dx0 + ix, 0, 0.024)),
                       ("s-r", ((dx1 + ix) / 2, 0, iz - 0.012), (ix - dx1, 0, 0.024))):
        gbox(f"skirt-{name}", (c[0], 0.06, c[2]), (s[0], 0.12, s[2]), "skirting")
        gbox(f"rail-{name}", (c[0], dado, c[2]), (s[0], 0.04, s[2]), "wood")
    # the doorway's lining and architrave
    for xx in (dx0 - 0.04, dx1 + 0.04):
        gbox(f"door-arch{xx}", (xx, dh / 2, iz - 0.015), (0.08, dh, 0.03), "trim")
    gbox("door-head", (1.2, dh + 0.04, iz - 0.015), (dx1 - dx0 + 0.16, 0.08, 0.03), "trim")
    # a light switch by the door, its cable up to the ceiling in conduit, and the meter board in the corner
    gbox("switch", (2.25, 1.35, iz - 0.012), (0.08, 0.12, 0.024), "label", bevel=0.005)
    gbox("switch-dolly", (2.25, 1.36, iz - 0.028), (0.015, 0.04, 0.012), "ink")
    gbox("conduit-a", (2.25, (1.41 + H) / 2, iz - 0.012), (0.02, H - 1.41, 0.02), "conduit")
    gbox("meter-board", (2.5, 2.1, iz - 0.012), (0.42, 0.5, 0.024), "wood-dark")
    gbox("meter", (2.42, 2.16, iz - 0.05), (0.18, 0.24, 0.06), "ink", bevel=0.01)
    gbox("meter-window", (2.42, 2.2, iz - 0.081), (0.12, 0.07, 0.004), "meter-face")
    gbox("fuse", (2.62, 2.0, iz - 0.04), (0.12, 0.16, 0.05), "conduit")
    gbox("meter-tail", (2.62, (2.08 + H) / 2, iz - 0.012), (0.03, H - 2.08, 0.02), "ink")
    # the pipe up the south-west corner, behind the bed's head, with its stopcock and two brackets
    gcyl("pipe", (-ix + 0.04, 0.0, iz - 0.04), 0.018, H, "copper", sides=8)
    k.beam("stopcock", G(-ix + 0.04, 0.5, iz - 0.04), G(-ix + 0.13, 0.5, iz - 0.04), 0.03, M("copper"))
    k.beam("stopcock-handle", G(-ix + 0.13, 0.46, iz - 0.04), G(-ix + 0.13, 0.54, iz - 0.04), 0.02, M("ink"))
    for y in (1.0, 2.2):
        gbox(f"pipe-clip{y}", (-ix + 0.04, y, iz - 0.04), (0.05, 0.03, 0.05), "conduit")
    # a socket low on the east wall, the kettle's flex up the back of the cabinet
    gbox("socket", (ix - 0.012, 0.32, 1.55), (0.024, 0.09, 0.14), "label", bevel=0.004)
    gbox("plug", (ix - 0.035, 0.32, 1.52), (0.03, 0.06, 0.05), "ink")
    k.beam("flex-a", G(ix - 0.05, 0.32, 1.52), G(ix - 0.05, 1.3, 1.78), 0.012, M("ink"))
    k.beam("flex-b", G(ix - 0.05, 1.3, 1.78), G(2.7, 1.42, 1.95), 0.012, M("ink"))
    # the ceiling: two joists, a damp patch over the frame's corner, a crack, and the lamp on its flex
    for zz in (-1.1, 1.1):
        gbox(f"joist{zz}", (0, H - 0.06, zz), (2 * ix, 0.12, 0.12), "wood-dark")
    for i, (cx, cz, w, d, r) in enumerate(((-2.4, -2.0, 0.7, 0.45, 0.3), (-2.1, -1.8, 0.5, 0.4, -0.4), (-2.55, -1.75, 0.35, 0.3, 0.9))):
        gbox(f"damp{i}", (cx, H - 0.002, cz), (w, 0.003, d), "damp", rot_y=r)
    gbox("crack", (0.9, H - 0.002, 0.45), (1.1, 0.003, 0.012), "damp", rot_y=0.35)
    gcyl("rose", (0.5, H - 0.03, 0), 0.06, 0.03, "label", sides=8)
    k.beam("lamp-flex", G(0.5, H - 0.03, 0), G(0.5, 2.42, 0), 0.008, M("ink"))
    gcyl("shade", (0.5, 2.28, 0), 0.2, 0.14, "enamel", sides=10, r2=0.04)
    gcyl("shade-in", (0.5, 2.275, 0), 0.19, 0.01, "label", sides=10)
    gbox("bulb", (0.5, 2.25, 0), (0.07, 0.08, 0.07), "bulb", bevel=0.025)
    # the window: lined and framed round the glowing pane, a glazing bar and meeting rail, the blind half down
    z0, z1, y0, y1, fx = 0.2, 1.4, 1.15, 2.05, ix - 0.045
    gbox("win-head", (fx, y1 + 0.04, (z0 + z1) / 2), (0.09, 0.08, z1 - z0 + 0.16), "trim")
    gbox("win-foot", (ix - 0.012, y0 - 0.025, (z0 + z1) / 2), (0.024, 0.05, z1 - z0 + 0.16), "trim")
    for zz in (z0 - 0.04, z1 + 0.04):
        gbox(f"win-side{zz}", (fx, (y0 + y1) / 2, zz), (0.09, y1 - y0 + 0.1, 0.08), "trim")
    gbox("win-bar", (ix - 0.09, (y0 + y1) / 2, (z0 + z1) / 2), (0.012, y1 - y0, 0.04), "trim")
    gbox("win-rail", (ix - 0.09, 1.58, (z0 + z1) / 2), (0.014, 0.05, z1 - z0), "trim")
    gbox("win-latch", (ix - 0.1, 1.58, (z0 + z1) / 2 + 0.06), (0.02, 0.025, 0.07), "brass")
    k.cylinder("blind-roll", G(ix - 0.11, y1 - 0.02, (z0 + z1) / 2), 0.035, z1 - z0 + 0.1, M("grille-cloth"), axis="Y", sides=8)
    gbox("blind", (ix - 0.1, y1 - 0.11, (z0 + z1) / 2), (0.006, 0.16, z1 - z0 - 0.04), "grille-cloth")
    gbox("blind-bar", (ix - 0.1, y1 - 0.19, (z0 + z1) / 2), (0.016, 0.02, z1 - z0 - 0.02), "wood")
    k.beam("blind-cord", G(ix - 0.1, y1 - 0.19, z1 - 0.15), G(ix - 0.1, y1 - 0.42, z1 - 0.15), 0.004, M("ink"))
    gcyl("blind-ring", (ix - 0.1, y1 - 0.45, z1 - 0.15), 0.015, 0.03, "brass", sides=6)
    # the shelf of radio parts over the filing cabinet: two boards on brackets, a set in bits, a meter, valves in boxes
    sz0, sz1 = 1.58, 2.4
    for i, y in enumerate((1.78, 2.14)):
        gbox(f"shelf{i}", (ix - 0.11, y, (sz0 + sz1) / 2), (0.22, 0.025, sz1 - sz0), "wood")
        for zz in (sz0 + 0.1, sz1 - 0.1):
            gbox(f"bracket{i}{zz}", (ix - 0.012, y - 0.1, zz), (0.02, 0.18, 0.03), "ink")
            k.beam(f"brace{i}{zz}", G(ix - 0.02, y - 0.18, zz), G(ix - 0.18, y - 0.02, zz), 0.015, M("ink"))
    top = 1.78 + 0.0125
    gbox("chassis", (ix - 0.12, top + 0.03, 1.78), (0.16, 0.06, 0.3), "conduit")
    for j, zz in enumerate((1.69, 1.75, 1.82, 1.88)):
        gcyl(f"valve{j}", (ix - 0.14 + (j % 2) * 0.04, top + 0.06, zz), 0.016, 0.07 + (j % 2) * 0.02, "valve", sides=6)
    gbox("transformer", (ix - 0.1, top + 0.1, 1.67), (0.07, 0.08, 0.06), "ink")
    gbox("multimeter", (ix - 0.11, top + 0.07, 2.03), (0.08, 0.14, 0.11), "ink", bevel=0.01)
    gbox("multimeter-face", (ix - 0.152, top + 0.1, 2.03), (0.004, 0.05, 0.08), "meter-face")
    for j, c in enumerate(("wire-red", "wire-blue")):
        k.cylinder(f"reel{j}", G(ix - 0.1, top + 0.04, 2.2 + j * 0.1), 0.04, 0.05, M(c), axis="X", sides=10)
    gcyl("solder", (ix - 0.1, top, 2.34), 0.035, 0.03, "conduit", sides=10)
    top2 = 2.14 + 0.0125
    gbox("radio", (ix - 0.12, top2 + 0.12, 1.78), (0.18, 0.24, 0.34), "radio-wood", bevel=0.02)
    gbox("radio-grille", (ix - 0.212, top2 + 0.14, 1.72), (0.004, 0.14, 0.16), "grille-cloth")
    gbox("radio-dial", (ix - 0.212, top2 + 0.05, 1.86), (0.004, 0.05, 0.12), "meter-face")
    for j in range(4):
        gbox(f"box{j}", (ix - 0.11, top2 + 0.05 + (j // 2) * 0.1, 2.02 + (j % 2) * 0.17), (0.16, 0.1, 0.15), "cardboard")
        gbox(f"box-label{j}", (ix - 0.192, top2 + 0.05 + (j // 2) * 0.1, 2.02 + (j % 2) * 0.17), (0.004, 0.04, 0.09), "label")


# ======================================================================================== in your room
# Each matches the box GameRoot builds for it (pivot at the box centre, front facing +Z), except the terminal,
# whose pivot is on the floor like its node; its screen is a quad 0.42 wide at (0, 0.9, 0.135) drawn by the game.
k.PALETTE.update({
    "desk-wood": (0.46, 0.31, 0.18), "desk-top": (0.52, 0.36, 0.21), "canvas": (0.30, 0.36, 0.24), "blanket": (0.55, 0.20, 0.18),
    "pillow": (0.90, 0.88, 0.80), "terminal-case": (0.76, 0.73, 0.64), "terminal-key": (0.66, 0.64, 0.57), "key-dark": (0.30, 0.30, 0.30),
    "tape-window": (0.20, 0.22, 0.24), "led-red": (0.95, 0.2, 0.15), "led-green": (0.3, 0.9, 0.35), "cassette": (0.85, 0.84, 0.78), "mug": (0.90, 0.88, 0.80), "coffee": (0.25, 0.15, 0.08),
})


def room_desk():
    w, h, d = 1.7, 0.74, 0.8
    gbox("top", (0, h / 2 - 0.02, 0), (w, 0.04, d), "desk-top", bevel=0.008)
    # drawer pedestal on the right, two legs on the left
    gbox("pedestal", (w / 2 - 0.25, -0.02, 0), (0.46, h - 0.06, d - 0.06), "desk-wood")
    for i in range(3):
        y = h / 2 - 0.17 - i * 0.22
        gbox(f"drawer{i}", (w / 2 - 0.25, y, d / 2 - 0.02), (0.4, 0.18, 0.02), "desk-top")
        gbox(f"pull{i}", (w / 2 - 0.25, y, d / 2 - 0.005), (0.12, 0.025, 0.015), "brass")
    for z in (-1, 1):
        gbox(f"leg{z}", (-w / 2 + 0.06, -0.02, z * (d / 2 - 0.06)), (0.05, h - 0.06, 0.05), "desk-wood")
    gbox("modesty", (-0.1, 0.05, -d / 2 + 0.03), (w - 0.6, 0.45, 0.02), "desk-wood")
    # a mug of cold coffee and a pencil pot, out of the way of the game's things
    gcyl("mug", (w / 2 - 0.12, h / 2, -d / 2 + 0.15), 0.045, 0.1, "mug", sides=8)
    gcyl("coffee", (w / 2 - 0.12, h / 2 + 0.085, -d / 2 + 0.15), 0.04, 0.01, "coffee", sides=8)
    gcyl("pot", (-w / 2 + 0.12, h / 2, -d / 2 + 0.12), 0.04, 0.1, "steel", sides=8)
    for i in range(3):
        k.beam(f"pencil{i}", G(-w / 2 + 0.12 + (i - 1) * 0.015, h / 2 + 0.05, -d / 2 + 0.12), G(-w / 2 + 0.12 + (i - 1) * 0.03, h / 2 + 0.17, -d / 2 + 0.1 + i * 0.01), 0.008, M(["book-1", "book-4", "book-2"][i]))


def room_answering_machine():
    w, h, d = 0.26, 0.1, 0.2
    gbox("body", (0, 0, 0), (w, h, d), "tv", bevel=0.01)
    gbox("lid", (-0.03, h / 2 + 0.002, -0.01), (0.15, 0.004, 0.11), "tape-window")
    gbox("cassette", (-0.03, h / 2 - 0.004, -0.01), (0.12, 0.006, 0.08), "cassette")
    for i in range(4):
        gbox(f"key{i}", (0.05 + (i % 2) * 0.04, h / 2 + 0.004, -0.04 + (i // 2) * 0.05), (0.03, 0.01, 0.035), "key-dark" if i else "led-red")
    gbox("speaker", (0, 0.0, d / 2 + 0.002), (0.18, 0.05, 0.004), "key-dark")
    gcyl("lamp", (0.1, h / 2, 0.07), 0.008, 0.008, "led-red", sides=6)
    k.beam("cord", G(-w / 2, -0.02, -0.05), G(-w / 2 - 0.1, -0.05, -0.12), 0.01, M("tv"))


def room_camp_bed():
    w, h, d = 0.9, 0.44, 1.9
    gbox("canvas", (0, h / 2 - 0.06, 0), (w - 0.1, 0.03, d - 0.1), "canvas")
    for s in (-1, 1):
        gbox(f"rail{s}", (s * (w / 2 - 0.04), h / 2 - 0.06, 0), (0.04, 0.05, d), "steel")
        for z in (-1, 1):  # X-legs at each end
            k.beam(f"leg{s}{z}a", G(s * (w / 2 - 0.05), -h / 2, z * (d / 2 - 0.1)), G(s * (w / 2 - 0.05), h / 2 - 0.08, z * (d / 2 - 0.3)), 0.03, M("steel"))
    for z in (-1, 1):
        gbox(f"stretcher{z}", (0, -h / 2 + 0.05, z * (d / 2 - 0.2)), (w - 0.1, 0.03, 0.03), "steel")
    gbox("pillow", (0, h / 2 - 0.0, -d / 2 + 0.25), (w - 0.25, 0.1, 0.35), "pillow", bevel=0.03)
    gbox("blanket", (0, h / 2 - 0.02, 0.35), (w - 0.08, 0.05, 1.0), "blanket", bevel=0.02)
    gbox("blanket-fold", (0, h / 2 + 0.02, -0.12), (w - 0.06, 0.06, 0.12), "blanket", bevel=0.02)


def room_terminal():
    # side table
    gbox("table-top", (0, 0.66, 0), (0.7, 0.04, 0.62), "desk-top")
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"table-leg{sx}{sz}", (sx * 0.31, 0.32, sz * 0.27), (0.04, 0.64, 0.04), "desk-wood")
    gbox("table-shelf", (0, 0.15, 0), (0.62, 0.02, 0.54), "desk-wood")
    gbox("manuals", (0.1, 0.19, 0), (0.3, 0.06, 0.22), "book-2")
    # the terminal: a cream tube with a bezel round the screen quad (0.42 x ~0.32 at z 0.135)
    gbox("tube", (0, 0.9, -0.08), (0.52, 0.44, 0.42), "terminal-case", bevel=0.02)
    gbox("bezel-t", (0, 1.095, 0.128), (0.52, 0.05, 0.02), "terminal-case")
    gbox("bezel-b", (0, 0.715, 0.128), (0.52, 0.05, 0.02), "terminal-case")
    for s in (-1, 1):
        gbox(f"bezel-s{s}", (s * 0.235, 0.9, 0.128), (0.05, 0.43, 0.02), "terminal-case")
    k.cone("back", G(0, 0.92, -0.38), 0.17, 0.25, 0.2, M("terminal-case"), sides=4, rot=(math.pi / 2, 0, math.pi / 4))
    gbox("badge", (0.17, 0.71, 0.14), (0.08, 0.02, 0.005), "steel")
    gcyl("power", (-0.2, 0.71, 0.138), 0.01, 0.006, "led-green", sides=6)
    # keyboard with rows of keys
    gbox("keyboard", (0, 0.7, 0.2), (0.46, 0.035, 0.17), "terminal-key", bevel=0.006)
    for r in range(4):
        for c in range(12):
            gbox(f"key{r}-{c}", (-0.2 + c * 0.036, 0.722, 0.14 + r * 0.035), (0.028, 0.012, 0.026), "key-dark" if r == 0 else "terminal-case")
    k.beam("kb-cord", G(0, 0.69, 0.11), G(0, 0.69, -0.05), 0.012, M("key-dark"))
    # a floppy box
    gbox("disks", (-0.22, 0.73, 0.18), (0.15, 0.1, 0.16), "shutter-blue")


def room_clutter():
    """Lived-in things for the free corners of your room (room origin, floor at 0). Clear of every interactable."""
    # rug in the middle of the floor
    gbox("rug-edge", (0.4, 0.015, 0.3), (2.35, 0.03, 1.75), "rug-edge")
    gbox("rug", (0.4, 0.02, 0.3), (2.2, 0.03, 1.6), "rug")
    for i in range(5):
        gbox(f"rug-stripe{i}", (0.4, 0.036, -0.3 + i * 0.3), (2.0, 0.004, 0.05), "rug-edge")
    # filing cabinet in the front-right corner, kettle and tea things on top
    cx, cz = 2.62, 2.05
    gbox("cabinet", (cx, 0.65, cz), (0.5, 1.3, 0.6), "cabinet-grey" if "cabinet-grey" in k.PALETTE else "steel", bevel=0.01)
    for i in range(3):
        gbox(f"cab-drawer{i}", (cx - 0.255, 1.1 - i * 0.4, cz), (0.01, 0.34, 0.52), "steel")
        gbox(f"cab-handle{i}", (cx - 0.265, 1.2 - i * 0.4, cz), (0.02, 0.03, 0.16), "ink")
        gbox(f"cab-label{i}", (cx - 0.262, 1.05 - i * 0.4, cz), (0.004, 0.05, 0.1), "label")
    gcyl("kettle", (cx, 1.3, cz - 0.1), 0.1, 0.2, "steel", sides=10, r2=0.07)
    k.beam("kettle-spout", G(cx - 0.08, 1.38, cz - 0.1), G(cx - 0.16, 1.46, cz - 0.1), 0.03, M("steel"), round_=True)
    k.beam("kettle-handle", G(cx + 0.06, 1.52, cz - 0.1), G(cx + 0.11, 1.42, cz - 0.1), 0.02, M("ink"))
    gcyl("mug-a", (cx + 0.05, 1.3, cz + 0.15), 0.04, 0.09, "phone-red" if "phone-red" in k.PALETTE else "book-1", sides=8)
    gbox("tea-tin", (cx - 0.12, 1.36, cz + 0.17), (0.1, 0.12, 0.1), "shutter-green")
    # a coat on a hook just past the door (the wall left of the door is the memory wall's, TREE1), the hat hung over it
    gbox("hook-board", (1.9, 1.65, 2.42), (0.34, 0.08, 0.03), "wood")
    gbox("coat", (1.9, 1.15, 2.36), (0.34, 0.95, 0.1), "roof-brown", bevel=0.03)
    gbox("coat-collar", (1.9, 1.6, 2.35), (0.26, 0.1, 0.12), "roof-brown")
    gcyl("hat", (1.9, 1.69, 2.29), 0.11, 0.1, "ink", sides=10)
    gcyl("hat-brim", (1.9, 1.675, 2.29), 0.16, 0.015, "ink", sides=10)
    # paraffin heater by the bed's foot, glowing a little
    gcyl("heater", (-1.3, 0, 2.15), 0.18, 0.6, "shutter-green", sides=10)
    gcyl("heater-window", (-1.3, 0.3, 2.15), 0.185, 0.1, "awning-red" if "awning-red" in k.PALETTE else "book-1", sides=10)
    gcyl("heater-top", (-1.3, 0.6, 2.15), 0.15, 0.05, "steel", sides=10)
    # the grid map on the front wall, right of the door
    gbox("map", (2.45, 1.55, 2.43), (0.7, 0.5, 0.01), "paper")
    for i in range(5):
        k.beam(f"map-line{i}", G(2.15 + i * 0.12, 1.35 + (i % 2) * 0.1, 2.42), G(2.25 + i * 0.1, 1.72 - (i % 3) * 0.08, 2.42), 0.008, M("shutter-blue"))
    gbox("map-pin", (2.3, 1.5, 2.42), (0.025, 0.025, 0.02), "book-1")


# ======================================================================================== Nadir (Nez's exchange)
# NezView places it at the antipode: pivot at ground level on the pier top; front (+Z) has the doors at z = 9.
# Footprint of the old boxes: pier 40 x 30 (top at 0), hall 30 x 12 x 18, tower at (10, -4) 28 m high.
k.PALETTE.update({"nez-concrete": (0.66, 0.66, 0.64), "nez-concrete-dark": (0.50, 0.50, 0.50), "nez-glass": (0.20, 0.27, 0.36),
                  "nez-gold": (0.85, 0.72, 0.35), "sea-stain": (0.32, 0.36, 0.34)})


def nez_nadir():
    # the pier: a stepped concrete block down into the sea, stained where the waves reach
    gbox("pier", (0, -4.0, 0), (40, 8, 30), "nez-concrete-dark")
    gbox("pier-stain", (0, -6.5, 0), (40.2, 3.0, 30.2), "sea-stain")
    gbox("pier-lip", (0, -0.15, 0), (40.6, 0.3, 30.6), "nez-concrete")
    for sx in (-1, 1):
        for i in range(4):
            gbox(f"bollard{sx}{i}", (sx * 19.5, 0.4, -12 + i * 8), (0.5, 0.8, 0.5), "ink")
    # the hall: plinth, tall window strips between fins, the blue band and a cornice
    gbox("hall-plinth", (0, 0.6, 0), (31, 1.2, 19), "nez-concrete-dark")
    gbox("hall", (0, 6.6, 0), (30, 10.8, 18), "nez-concrete")
    for i in range(13):
        x = -13.2 + i * 2.2
        for sz in (-1, 1):
            if sz == 1 and abs(x) < 3.6:
                continue  # the doors
            gbox(f"strip{i}{sz}", (x, 6.8, sz * 9.03), (1.2, 8.4, 0.06), "nez-glass")
            gbox(f"fin{i}{sz}", (x + 1.1, 6.8, sz * 9.25), (0.3, 9.6, 0.5), "nez-concrete")
    for i in range(7):
        z = -6.9 + i * 2.3
        for sx in (-1, 1):
            gbox(f"side-strip{i}{sx}", (sx * 15.03, 6.8, z), (0.06, 8.4, 1.2), "nez-glass")
    gbox("band", (0, 12.4, 0), (31, 0.8, 19), "nez-blue")
    gbox("cornice", (0, 12.95, 0), (31.6, 0.3, 19.6), "nez-concrete")
    gbox("roof", (0, 13.1, 0), (29.5, 0.2, 17.5), "roof-charcoal")
    for i in range(4):
        gbox(f"plant{i}", (-10 + i * 5, 13.9, -4), (3.0, 1.4, 2.5), "nez-concrete-dark")
        gcyl(f"fan{i}", (-10 + i * 5, 14.6, -4), 0.9, 0.1, "ink", sides=12)
    # the entrance: steps up the plinth, a canopy, bronze doors, the crest
    for i in range(4):
        gbox(f"step{i}", (0, 0.15 + i * 0.3, 9.5 + (3 - i) * 0.45), (9.0 - i * 0.4, 0.3, 0.45), "nez-concrete")
    gbox("doors", (0, 3.0, 9.05), (6, 4.8, 0.2), "nez-gold")
    for i in range(3):
        gbox(f"door-seam{i}", (-2 + i * 2, 3.0, 9.16), (0.06, 4.8, 0.02), "ink")
    slab("canopy", (-5, 6.0, 9), (5, 6.0, 9), (5, 5.8, 12), (-5, 5.8, 12), 0.3, "nez-concrete")
    for sx in (-1, 1):
        gcyl(f"canopy-col{sx}", (sx * 4.5, 1.2, 11.6), 0.25, 4.6, "nez-concrete", sides=10)
    gcyl("crest", (0, 9.6, 9.1), 1.4, 0.15, "nez-gold", sides=16)
    k.cylinder("crest-disc", G(0, 9.6, 9.18), 1.4, 0.12, M("nez-gold"), axis="Y", sides=16)
    k.cylinder("crest-inner", G(0, 9.6, 9.26), 1.0, 0.06, M("nez-blue"), axis="Y", sides=16)
    for i in range(3):  # three lightning-ish bolts: the national lines
        k.beam(f"crest-bolt{i}", G(-0.6 + i * 0.6, 10.2, 9.3), G(-0.4 + i * 0.6, 9.0, 9.3), 0.12, M("nez-gold"))
    # flagpoles either side of the steps
    for sx in (-1, 1):
        gcyl(f"flagpole{sx}", (sx * 7, 1.2, 12), 0.08, 10.0, "steel", sides=8)
        gbox(f"flag{sx}", (sx * 7 + sx * 0.9, 10.2, 12), (1.8, 1.1, 0.04), "nez-blue")
        gbox(f"flag-stripe{sx}", (sx * 7 + sx * 0.9, 10.2, 12.025), (1.8, 0.2, 0.01), "nez-letter")
    # the tower: a tapering concrete shaft with a lattice top, platforms, dishes and horns all round
    tx, tz = 10.0, -4.0
    gcyl("tower-shaft", (tx, 13.2, tz), 2.0, 12.0, "nez-concrete", sides=12, r2=1.5)
    for i, y in enumerate((25.2, 29.5)):
        gcyl(f"platform{i}", (tx, y, tz), 3.2, 0.4, "nez-concrete-dark", sides=12)
        for j in range(12):
            a = j * math.tau / 12
            gbox(f"rail{i}-{j}", (tx + math.cos(a) * 3.1, y + 0.9, tz + math.sin(a) * 3.1), (0.06, 1.0, 0.06), "steel")
    gcyl("tower-upper", (tx, 25.6, tz), 1.3, 3.9, "nez-concrete", sides=12, r2=1.2)
    gcyl("tower-mast", (tx, 29.9, tz), 0.25, 8.0, "steel", sides=8, r2=0.1)
    gcyl("beacon", (tx, 37.9, tz), 0.3, 0.4, "led-red", sides=8)
    for i in range(6):
        a = i * math.tau / 6 + 0.3
        y = 26.8 if i % 2 else 28.2
        cx, cz = tx + math.cos(a) * 2.4, tz + math.sin(a) * 2.4
        dish = k.empty(f"dish{i}", G(cx, y, cz))
        dish.rotation_euler = (math.radians(90), 0, -a + math.pi / 2)
        k.cone(f"dish{i}-bowl", (0, 0, 0), 1.1, 0.35, 0.45, M("dish") if "dish" in k.PALETTE else M("paper"), sides=12, parent=dish)
        k.beam(f"dish{i}-arm", G(tx, y, tz), G(cx, y, cz), 0.15, M("steel"))
    for i in range(4):  # horn antennas, squarer and older
        a = i * math.tau / 4 + 0.8
        cx, cz = tx + math.cos(a) * 1.9, tz + math.sin(a) * 1.9
        horn = k.empty(f"horn{i}", G(cx, 31.0, cz))
        horn.rotation_euler = (0, 0, -a)
        k.cone(f"horn{i}-body", (0.8, 0, 0), 0.25, 0.9, 1.8, M("nez-concrete"), sides=4, parent=horn, rot=(0, math.pi / 2, 0))
    # waveguides down the shaft
    for i in range(3):
        a = i * 0.5 + 2.6
        k.beam(f"guide{i}", G(tx + math.cos(a) * 1.95, 1.3, tz + math.sin(a) * 1.95), G(tx + math.cos(a) * 1.55, 25.0, tz + math.sin(a) * 1.55), 0.18, M("nez-concrete-dark"))


# ======================================================================================== the council's road barrier
# GameRoot.BuildRoadBarrier: 18 m across (X), the sign board 3.4 x 1.1 centred at y 1.75 (lettering drawn by the game
# on both faces at z = +-0.06), collision 18 x 2.2 x 0.5.
k.PALETTE.update({"barrier-red": (0.90, 0.25, 0.15), "barrier-white": (0.95, 0.93, 0.88), "sign-yellow": (0.95, 0.80, 0.20),
                  "sandbag": (0.62, 0.55, 0.40), "hi-vis-vest": (0.98, 0.62, 0.12), "council-grey": (0.30, 0.30, 0.32)})


def placed(fn, at, rot_y=0.0):
    """Build something with its own builder, then move it as a group (to put a person into a scene)."""
    before = set(bpy.context.scene.objects)
    fn()
    root = k.empty("group", G(*at))
    for o in set(bpy.context.scene.objects) - before:
        if o.parent is None and o is not root:
            o.parent = root
    root.rotation_euler = (0, 0, rot_y)
    return root


def world_road_barrier():
    # trestles: A-frames at the posts, striped boards between, two rows
    for x in (-8.5, -3.0, 3.0, 8.5):
        for sz in (-1, 1):
            k.beam(f"trestle{x}{sz}", G(x, 0, sz * 0.35), G(x, 1.15, 0), 0.07, M("council-grey"))
        gbox(f"trestle-foot{x}", (x, 0.05, 0), (0.14, 0.1, 0.9), "council-grey")
        gcyl(f"lamp-base{x}", (x, 1.15, 0), 0.06, 0.1, "council-grey", sides=6)
        gcyl(f"lamp{x}", (x, 1.25, 0), 0.08, 0.14, "sign-yellow", sides=8)
    for k_ in range(-4, 5):
        col = "barrier-red" if k_ % 2 == 0 else "barrier-white"
        gbox(f"board{k_}", (k_ * 2.0, 0.9, 0), (2.0, 0.3, 0.1), col)
        gbox(f"board-low{k_}", (k_ * 2.0, 0.45, 0), (2.0, 0.2, 0.08), "barrier-white" if k_ % 2 == 0 else "barrier-red")
    # the sign on two posts (lettering is the game's)
    for sx in (-1, 1):
        gbox(f"sign-post{sx}", (sx * 1.5, 1.2, 0), (0.08, 2.4, 0.08), "council-grey")
    gbox("sign", (0, 1.75, 0), (3.4, 1.1, 0.08), "sign-yellow")
    gbox("sign-edge", (0, 1.75, 0), (3.5, 1.2, 0.06), "ink")
    # cones along the front, sandbags on the feet
    for i, x in enumerate((-7, -5, -1, 1.2, 5.5, 7.5)):
        gcyl(f"cone{i}", (x, 0, 1.2), 0.18, 0.55, "barrier-red", sides=8, r2=0.03)
        gcyl(f"cone-band{i}", (x, 0.25, 1.2), 0.11, 0.08, "barrier-white", sides=8)
        gbox(f"cone-base{i}", (x, 0.02, 1.2), (0.42, 0.04, 0.42), "ink")
    for i, x in enumerate((-8.5, 8.5, 3.0)):
        gbox(f"sandbag{i}", (x + 0.3, 0.12, 0.25), (0.55, 0.22, 0.32), "sandbag", bevel=0.06)
    # the council worker, leaning, with tea
    placed(lambda: person("hi-vis-vest", "trouser-grey", "skin-1", "hair-brown", holding=True, extras=("flatcap",)), (5.2, 0, 0.75), math.radians(-20))
    gcyl("tea", (5.32, 1.06, 1.05), 0.045, 0.1, "mug", sides=8)
    gbox("thermos", (4.6, 0.2, 0.6), (0.12, 0.4, 0.12), "shutter-green")


# ======================================================================================== PIP's handset and the notebook
# Both replace a box in GameRoot (pivot at the box centre, in the box's own tilted frame). The game draws their screens:
# the handset's is 0.34 wide at z = +0.025 (the box face is at +0.015); the notebook's page lies flat 0.013 above centre.
k.PALETTE.update({"pip-case": (0.20, 0.21, 0.24), "pip-bezel": (0.30, 0.31, 0.34), "notebook-red": (0.55, 0.13, 0.11),
                  "page": (0.94, 0.92, 0.84), "ribbon": (0.85, 0.70, 0.25), "pencil": (0.92, 0.75, 0.20),
                  "cork": (0.58, 0.43, 0.28), "frame-wood": (0.36, 0.24, 0.14), "pin-red": (0.75, 0.12, 0.10), "pin-blue": (0.15, 0.30, 0.65),
                  "pin-yellow": (0.90, 0.75, 0.15)})


def room_pip_handset():
    gbox("shell", (0, -0.005, -0.012), (0.42, 0.33, 0.05), "pip-case", bevel=0.012)
    for sy in (-1, 1):
        gbox(f"bezel-h{sy}", (0, sy * 0.145, 0.016), (0.4, 0.03, 0.012), "pip-bezel")
    for sx in (-1, 1):
        gbox(f"bezel-v{sx}", (sx * 0.19, 0, 0.016), (0.03, 0.26, 0.012), "pip-bezel")
    for i in range(5):
        gbox(f"grille{i}", (-0.12 + i * 0.025, -0.15, 0.024), (0.012, 0.012, 0.004), "ink")
    gcyl("lamp", (0.16, 0.152, 0.02), 0.009, 0.01, "led-green", sides=8)
    label("brand", "PIP", (0.1, -0.151, 0.024), 0.022, "ribbon")
    gbox("antenna-base", (0.17, 0.17, -0.015), (0.04, 0.03, 0.03), "pip-case")
    gcyl("antenna", (0.17, 0.18, -0.015), 0.008, 0.2, "steel", sides=6)
    gcyl("antenna-tip", (0.17, 0.38, -0.015), 0.014, 0.02, "ink", sides=6)
    k.beam("stand", G(0, 0.05, -0.04), G(0, -0.1, -0.16), 0.03, M("pip-case"))
    gbox("stand-foot", (0, -0.115, -0.15), (0.2, 0.02, 0.06), "pip-case")
    k.beam("coil", G(-0.2, -0.1, -0.03), G(-0.28, -0.12, -0.15), 0.015, M("ink"), round_=True)


def room_title_board():
    """ROOM2: the cork board over the desk that the title letter is pinned to (FrontDoor.cs). Its face is at z 0, the letter
    (drawn by the game, 1.3 wide) at z 0.004; the red pin at the top holds it."""
    gbox("cork", (0, 0, -0.004), (1.38, 0.9, 0.008), "cork")
    for sy in (-1, 1):
        gbox(f"frame-h{sy}", (0, sy * 0.47, -0.004), (1.46, 0.04, 0.03), "frame-wood")
    for sx in (-1, 1):
        gbox(f"frame-v{sx}", (sx * 0.71, 0, -0.004), (0.04, 0.98, 0.03), "frame-wood")
    gbox("back", (0, 0, -0.016), (1.44, 0.96, 0.008), "frame-wood")
    k.cylinder("pin", G(0, 0.405, 0.012), 0.012, 0.012, M("pin-red"), axis="Y", sides=8)
    for i, (x, y, col) in enumerate(((-0.66, 0.4, "pin-blue"), (0.65, -0.39, "pin-yellow"), (0.66, 0.41, "pin-red"))):
        k.cylinder(f"pin{i}", G(x, y, 0.006), 0.009, 0.01, M(col), axis="Y", sides=8)
    # what was there before the letter: a corner of a bus timetable, a torn receipt, a pin with nothing on it
    gbox("timetable-corner", (-0.665, -0.36, 0.001), (0.05, 0.12, 0.002), "label")
    gbox("receipt", (0.664, 0.3, 0.001), (0.045, 0.18, 0.002), "page")
    k.beam("hanging-string", G(-0.5, 0.49, -0.02), G(0, 0.62, -0.02), 0.004, M("ink"))
    k.beam("hanging-string2", G(0.5, 0.49, -0.02), G(0, 0.62, -0.02), 0.004, M("ink"))
    gcyl("nail", (0, 0.61, -0.03), 0.006, 0.03, "steel", sides=6)


def room_notebook():
    for sx in (-1, 1):
        gbox(f"cover{sx}", (sx * 0.135, -0.004, 0), (0.27, 0.008, 0.36), "notebook-red")
        gbox(f"pages{sx}", (sx * 0.128, 0.004, 0), (0.25, 0.01, 0.33), "page")
    gbox("spine", (0, -0.002, 0), (0.025, 0.012, 0.36), "notebook-red")
    gbox("ribbon", (0.02, 0.0095, 0.19), (0.012, 0.002, 0.08), "ribbon")
    k.beam("pencil", G(0.3, 0.002, -0.12), G(0.33, 0.002, 0.12), 0.012, M("pencil"), round_=True)
    gcyl("pencil-tip", (0.333, 0.0, 0.135), 0.004, 0.012, "ink", sides=6)


# ======================================================================================== registry
PROPS = {}
for v in HOUSES:
    PROPS[f"house.{v}"] = (_house(v), f"House ({v})", f"A small 1980s house, style {v}: hollow, with a furnished front room. "
                           "Walls, door gap and windows match TownBuilder.HouseMesh.", "ground, centre of footprint", False)

for v, what in (("a", "the front room: sofa under the back window, the television by the right wall, a low bookcase, a budgie"),
                ("b", "the fireside: a gas fire under a mantel and mirror, two armchairs, knitting, a console with a mirror in the hall"),
                ("c", "the dining room: a table laid for four with fruit, the best plates on the sideboard, photos, a lace runner"),
                ("d", "the music room: an upright piano, a tall bookcase, a writing desk with a typewriter, a cat asleep, a telephone seat")):
    PROPS[f"house.interior-{v}"] = (_interior(v), f"House front room ({v})", f"Furniture for a house, {what}. Curtains, rug "
                                    "(where bench jobs go), hall table (the telephone's). Joined; solid- boxes become collision.",
                                    "the house's origin", False)

PROPS["shop.sols"] = (shop_sols, "Sol's Electronics", "The town's electronics shop, a shop you walk into (ROOM2): display windows of televisions and telephones, striped awning, the door shut or standing open, and inside the counter where modems are sold, Sol's shelves of kit behind it, TVs and radios, the glass case of line cards, a table of boxed modems; a roof aerial.", "ground, centre of footprint", False)
PROPS["depot.yard"] = (depot_yard, "1 Main Street (the depot)", "A brick workshop with a roller door and a sign board; the yard you lease for your staff.", "ground, centre of footprint", False)
PROPS["yard.counter"] = (yard_counter, "Gorse's Yard (the trade counter)", "The builders' and line merchants (EA2b, D43): a tall corrugated trade shed dated 1931, the counter hatch under a red canopy with a bell and its card (RING ONCE. WE HEARD YOU.), sliding doors either side, poles on a rack, cable drums on their faces and green pillars in their wrapping out on the west side.", "ground, centre of the shed's footprint (the stock runs out to x +14)", False)
PROPS["yard.bay"] = (yard_bay, "The Yard's loading bay and lorry", "A raised concrete dock with a chipped yellow edge and a rail, its apron, and the Yard's green flatbed lorry backed up to it, GORSE & DAUGHTER on the cab doors and a crate strapped on the bed.", "ground, centre of the apron", False)
PROPS["ferry.boat"] = (ferry_boat, "The Farland ferry", "A little roll-on roll-off car ferry (Ferry.cs): navy hull with a red boot-top, open car deck with painted lanes, the wheelhouse and red funnel to one side, lifebuoys, bitts, tyre fenders, FARLAND FERRY on both sides. The bow door is the game's.", "waterline, centre", False)
PROPS["ferry.hut"] = (ferry_hut, "Ferry ticket hut", "A white weatherboard hut with a red roof by the slipway: the ticket window half open on its counter, FERRY TICKETS over it, the sailings on the side, a lifebuoy, a bench and a bin.", "ground, centre", False)
PROPS["farm.hollow"] = (farm_hollow, "Hollow Farm", "Farmhouse with a porch, red barn with X-braced doors and hay loft, silo, tractor, hay bales, the fence toward the road.", "farmhouse ground centre", False)
PROPS["street.phone-box"] = (street_phone_box, "Phone box", "The national phone company's red kiosk outside Sol's.", "foot, centre", False)

PROPS["nature.oak"] = (nature_oak, "Oak", "A broad faceted oak, three canopy lumps. Scattered on grassland and in hedgerows.", "foot of the trunk", True)
PROPS["nature.pine"] = (nature_pine, "Pine", "Four tiers of needles on a dark trunk. Forests and cold places.", "foot of the trunk", True)
PROPS["nature.rock"] = (nature_rock, "Rock", "A boulder with a smaller one beside it and a cap of moss.", "ground, centre", True)
PROPS["nature.cactus"] = (nature_cactus, "Cactus", "A desert cactus with two arms and one red flower.", "foot", True)
PROPS["nature.fruit-tree"] = (nature_fruit_tree, "Apple tree", "A small garden apple tree with fruit on it and a stick propping up a branch.", "foot of the trunk", True)
PROPS["street.lamp"] = (street_lamp, "Street lamp", "Grey column with an arm reaching over the road (towards -Z), a warm lens.", "foot, centre", True)
PROPS["car.saloon"] = (lambda: car("car-teal"), "Saloon car", "A household's four-door saloon, teal.", "ground, centre", False)
PROPS["car.estate"] = (lambda: car("car-cream", length=4.2, estate=True, wood=True), "Estate car", "A long estate with wood panels down the sides.", "ground, centre", False)
PROPS["car.hatch"] = (lambda: car("car-mustard", length=3.5, hatch=True), "Hatchback", "A small mustard hatchback.", "ground, centre", False)
PROPS["car.coupe"] = (lambda: car("car-maroon", length=4.0, roof_len=1.5, roof_shift=0.3), "Coupe", "A maroon two-door with a short roof.", "ground, centre", False)
PROPS["nez.plaque"] = (nez_plaque, "National Telephone plaque", "A blue enamel plaque with a bell crest, NATIONAL TELEPHONE in cream, four screws: by the door of each house the monopoly signs.", "back, centre (flat on the wall, facing +Z)", False)
PROPS["vehicle.nez-van"] = (nez_van, "National Telephone van", "The monopoly's blue van, lettered on both sides, ladder on the roof.", "ground, centre", False)

PROPS["person.engineer"] = (lambda: person("overalls", "overalls", "skin-1", "hair-brown", cap="cap-blue", bib=True, clipboard=True),
                            "Engineer (Jory)", "A line engineer in blue overalls and cap, clipboard in hand.", "feet, facing +Z", False)
PROPS["person.sysop"] = (lambda: person("hoodie", "jeans", "skin-2", "hair-dark", headphones=True, hood=True),
                         "Sysop (Tobi)", "Runs the Board: hoodie, jeans, headphones round the neck, a floppy disk in hand.", "feet, facing +Z", False)

PROPS["room.hq"] = (room_hq, "Your room (outside)", "The rented workshop seen from the street: rendered walls round RoomBuilder's room, pitched roof, sign board, open door, aerial, bins, a bicycle.", "room origin", False)

PROPS["room.shell"] = (room_shell, "Your room (inside)", "The rented room's floor, walls and ceiling as RoomBuilder lays them out: two-tone paint with a dado rail, joists and a damp patch, a pendant lamp, the window framed with a blind half down, the meter board, a pipe, and a shelf of radio parts over the filing cabinet.", "room origin", False)
PROPS["room.desk"] = (room_desk, "Desk", "Your desk: drawer pedestal, a mug of cold coffee, a pencil pot. Top surface at +0.37 from the centre.", "box centre", False)
PROPS["room.answering-machine"] = (room_answering_machine, "Answering machine", "Black cassette answering machine with a red light.", "box centre", False)
PROPS["room.camp-bed"] = (room_camp_bed, "Camp bed", "A folding camp bed with a red blanket and a pillow.", "box centre", False)
PROPS["room.terminal"] = (room_terminal, "The Board's terminal", "A cream terminal on a side table, keyboard and floppy box; the game draws the screen.", "floor, centre", False)

PROPS["room.clutter"] = (room_clutter, "Room clutter", "A rug, a filing cabinet with the kettle on it, a coat on a hook, a paraffin heater, a map of the lines.", "room origin", False)

PROPS["nez.nadir"] = (nez_nadir, "Nadir exchange", "The national phone company's grand exchange at the antipode: concrete hall on a sea pier, bronze doors and crest, flags, and a tower crowded with dishes and horns.", "pier top, centre", False)

RESIDENTS = {
    # archetype: (top, legs, skin, hair, extras)
    "tech-inexperienced": ("cardigan", "trouser-grey", "skin-1", "hair-grey", ("glasses", "cardigan")),
    "curious": ("jumper-yellow", "denim", "skin-2", "hair-dark", ("glasses", "stripes")),
    "family": ("dress-green", "jeans", "skin-3", "hair-red", ("apron", "long-hair")),
    "gamer": ("black-tee", "jeans", "skin-1", "hair-blond", ()),
    "reliability-sensitive": ("shirt-blue", "trouser-grey", "skin-3", "hair-brown", ("tie",)),
    "price-sensitive": ("tweed", "trouser-grey", "skin-1", "hair-grey", ("flatcap",)),
    "small-business": ("waistcoat", "trouser-grey", "skin-2", "hair-dark", ("waistcoat", "tie")),
    "student": ("denim", "black-tee", "skin-3", "hair-brown", ("scarf", "long-hair")),
}
for arch, (top, legs, skin, hair, extras) in RESIDENTS.items():
    PROPS[f"person.res-{arch}"] = ((lambda t=top, l=legs, sk=skin, h=hair, e=extras: person(t, l, sk, h, holding=False, headphones=(arch == "gamer"), extras=e))
                                   if arch != "gamer" else (lambda: person("black-tee", "jeans", "skin-1", "hair-blond", holding=False, headphones=True)),
                                   f"Resident ({arch})", f"A householder of the '{arch}' kind, arms at their sides.", "feet, facing +Z", False)
PROPS["person.sol"] = (lambda: person("shop-coat", "trouser-grey", "skin-2", "hair-grey", holding=False, extras=("glasses", "bald", "coat")),
                       "Sol", "Sol of Sol's Electronics: brown shop coat with pens in the pocket, glasses, not much hair.", "feet, facing +Z", False)

PROPS["world.road-barrier"] = (world_road_barrier, "Council road barrier", "Striped boards on trestles with lamps, a ROAD CLOSED board, cones, sandbags, and a council worker with tea, not working.", "road centre, ground", False)

PROPS["room.pip-handset"] = (room_pip_handset, "PIP's handset", "A chunky handset on a little stand: bezel round the screen the game draws, aerial, lamp, coiled lead.", "box centre", False)
PROPS["room.title-board"] = (room_title_board, "Cork board (the title letter)", "A cork board in a wooden frame on a string over the desk: the title letter is pinned to it with a red pin; other pins and the corners of older notes round its edge.", "the cork's face, centre", False)
PROPS["room.notebook"] = (room_notebook, "Company notebook", "An open red hardback with a ribbon and a pencil; the game draws the page.", "box centre", False)


def bounds():
    from mathutils import Vector
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    dg = bpy.context.evaluated_depsgraph_get()
    for o in bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        for vv in o.evaluated_get(dg).bound_box:
            w = o.matrix_world @ Vector(vv)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    return lo, hi


def build(pid):
    fn, name, what, pivot, single = PROPS[pid]
    k.reset()
    fn()
    bpy.context.view_layer.update()
    if single:
        k.join_all(pid.replace(".", "-"))
    lo, hi = bounds()
    size = hi - lo
    centre = (lo + hi) / 2
    span = max(size.x, size.y, size.z)
    # front view from the street side (Blender -Y), a little to the right and above
    if pid.startswith("person."):  # whole figure, from the front, at eye height
        k.preview(pid, distance=span * 2.4, height=centre.z + 0.3, target=tuple(centre), views=((160, "front"),))
    else:
        k.preview(pid, distance=span * 1.7 + 0.25, height=centre.z + span * 0.45, target=tuple(centre), views=((200, "front"),))
    k.export(pid)
    os.replace(os.path.join(k.PREVIEWS, pid + "-front" + k.PREVIEW_EXT), os.path.join(k.PREVIEWS, pid + k.PREVIEW_EXT))
    return {"id": pid, "name": name, "what": what, "size": [round(size.x, 3), round(size.z, 3), round(size.y, 3)],
            "pivot": pivot, "tris": k.triangle_count(), "status": "modelled"}


def update_briefs(results):
    path = os.path.join(k.ROOT, "game", "content", "props.json")
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    by_id = {p["id"]: p for p in data["props"]}
    for r in results:
        if r["id"] in by_id:
            by_id[r["id"]].update({"size": r["size"], "tris": r["tris"], "status": "modelled"})
        else:
            data["props"].append(r)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1, ensure_ascii=False)
        f.write("\n")


if __name__ == "__main__":
    want = k.args() or ["all"]
    ids = list(PROPS) if want == ["all"] else [i for w in want for i in PROPS if i == w or (w.endswith("*") and i.startswith(w[:-1]))]
    results = []
    for pid in ids:
        results.append(build(pid))
        print(f"BUILT {pid}: {results[-1]['tris']} tris, size {results[-1]['size']}")
    update_briefs(results)
    print(f"TOWN OK {len(results)} props")
