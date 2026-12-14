"""GROW1 & CREW1 props: building plot stages, estate-agent boards, and the construction/removal/council crews.

    blender -b --factory-startup --python tools/models/grow.py -- all
    blender -b --factory-startup --python tools/models/grow.py -- all --no-briefs --meta /tmp/meta-grow.json

Godot coordinates through town.py's G()/S()/gbox (x right, y up, front faces +Z).
Plot props match town.py's standard house footprint (8.0 m wide x 7.0 m deep), ground centre, front +Z.
Animated/attachable empties:
  * crew.mixer:         drum-pivot (under drum-yoke tilt) — spin local Y to turn the orange mixing drum
  * crew.removal-van:   tailgate-pivot (bottom rear hinge) -> tailgate mesh — rotate local X to lower ramp
  * crew.cherry-picker: boom-pivot -> articulated arm + bucket-pivot -> fibreglass worker basket
  * crew.builder:       hand-r — right-hand grip empty for holding a hammer or plank
"""
import json
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, S, gbox, gcyl, poly, slab, label  # noqa: E402

# Palette additions: reuse existing surfaces.json names wherever possible.
# Only "sand" is a new colour not yet listed in game/content/surfaces.json.
k.PALETTE.update({
    "earth": (0.36, 0.26, 0.16),         # surfaces.json: soil
    "galv": (0.70, 0.72, 0.72),          # surfaces.json: metal
    "string-white": (0.95, 0.95, 0.92),  # surfaces.json: plain
    "white-paint": (0.90, 0.90, 0.88),   # surfaces.json: metal
    "yellow": (0.95, 0.80, 0.15),        # surfaces.json: metal
    "tape": (0.78, 0.68, 0.45),          # surfaces.json: plain
    "sand": (0.82, 0.72, 0.46),          # NEW -> soil
})

NEW_SURFACES = {
    "sand": "soil",
}

# Standard house footprint from town.py (8.0 x 7.0 m)
HW, HD = t.W, t.D  # 8.0, 7.0


# ---------------------------------------------------------------------------------------- local helpers
def pbox(name, c, s, colour, parent=None, bevel=0.0, rot=(0, 0, 0)):
    """Godot-space box with optional parent (coords are local to parent when parent is set)."""
    return k.box(name, G(*c), S(*s), M(colour), parent=parent, bevel=bevel, rot=rot)


def pcyl(name, base, r, h, colour, sides=10, r2=None, parent=None):
    """Godot-space upright cylinder/cone standing on `base` (local to parent when set)."""
    x, y, z = base
    if r2 is None:
        return k.cylinder(name, G(x, y + h / 2, z), r, h, M(colour), sides=sides, parent=parent)
    return k.cone(name, G(x, y + h / 2, z), r, r2, h, M(colour), sides=sides, parent=parent)


def pbeam(name, a, b, thick, colour, parent=None, round_=False):
    return k.beam(name, G(*a), G(*b), thick, M(colour), parent=parent, round_=round_)


def join_parts(parts, name):
    """Merge a list of sibling meshes (sharing the same parent) into one named mesh."""
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


# ======================================================================================== 1. plot.pegs
def plot_pegs():
    """Pegged building plot matching the 8 x 7 m house footprint: 4 corner stakes, batter boards,
    taut builder's string outlining the foundation rectangle, and a plot-number stake."""
    wx, dz = HW / 2, HD / 2  # 4.0, 3.5
    off = 0.50               # batter board setback outside corner
    arm = 0.85               # batter board arm length along each edge
    str_y = 0.42             # taut string height

    # Subtle cleared earth scrape patches right at each corner so the plot grounds cleanly
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"scrape{sx}{sz}", (sx * (wx + 0.12), 0.015, sz * (dz + 0.12)), (1.3, 0.03, 1.3), "earth", bevel=0.01)

    # 4 corner peg stakes right on the foundation corners (with bright orange survey tips)
    for sx in (-1, 1):
        for sz in (-1, 1):
            cx, cz = sx * wx, sz * dz
            gbox(f"peg{sx}{sz}", (cx, 0.25, cz), (0.065, 0.50, 0.065), "wood-light")
            gbox(f"peg-tip{sx}{sz}", (cx, 0.48, cz), (0.070, 0.09, 0.070), "buoy-orange")

            # L-shaped batter board hurdle set outside each corner
            ox, oz = sx * (wx + off), sz * (dz + off)
            px = sx * (wx + off - arm)
            pz = sz * (dz + off - arm)
            for tag, bx, bz in (("c", ox, oz), ("x", px, oz), ("z", ox, pz)):
                gbox(f"stake-{tag}{sx}{sz}", (bx, 0.36, bz), (0.07, 0.72, 0.07), "wood")
                gbox(f"stake-cap-{tag}{sx}{sz}", (bx, 0.70, bz), (0.074, 0.06, 0.074), "barrier-red")
            # Horizontal batter boards nailed across the outside stakes
            gbox(f"batter-x{sx}{sz}", ((ox + px) / 2, str_y, oz - sz * 0.045), (arm + 0.14, 0.12, 0.03), "crate-wood")
            gbox(f"batter-z{sx}{sz}", (ox - sx * 0.045, str_y, (oz + pz) / 2), (0.03, 0.12, arm + 0.14), "crate-wood")

    # Taut builder's string lines extending all the way between batter boards (crossing at the 4 corners)
    for sz in (-1, 1):
        z = sz * dz
        pbeam(f"string-x{sz}", (-wx - off, str_y, z), (wx + off, str_y, z), 0.022, "buoy-orange", round_=True)
        # Double white guide strand slightly below for high visibility
        pbeam(f"string-xw{sz}", (-wx - off, str_y - 0.04, z), (wx + off, str_y - 0.04, z), 0.015, "string-white", round_=True)
        # Small marker flags tied along the string
        for fx in (-2.0, 0.0, 2.0):
            gbox(f"flag-x{sz}{fx}", (fx, str_y - 0.07, z), (0.09, 0.11, 0.012), "buoy-orange" if fx != 0 else "string-white")
    for sx in (-1, 1):
        x = sx * wx
        pbeam(f"string-z{sx}", (x, str_y, -dz - off), (x, str_y, dz + off), 0.022, "buoy-orange", round_=True)
        pbeam(f"string-zw{sx}", (x, str_y - 0.04, -dz - off), (x, str_y - 0.04, dz + off), 0.015, "string-white", round_=True)
        for fz in (-1.5, 1.5):
            gbox(f"flag-z{sx}{fz}", (x, str_y - 0.07, fz), (0.012, 0.11, 0.09), "buoy-orange")

    # Plot-number stake near front-left corner facing +Z
    nx, nz = -2.8, dz + 0.72
    gbox("num-post", (nx, 0.52, nz), (0.075, 1.04, 0.075), "wood")
    gbox("num-board-back", (nx, 0.90, nz + 0.045), (0.58, 0.30, 0.03), "wood-dark")
    gbox("num-board", (nx, 0.90, nz + 0.062), (0.52, 0.24, 0.012), "label")
    label("num-text", "PLOT 14", (nx, 0.90, nz + 0.072), 0.11, "ink")

    # Small bundle of spare stakes and a wooden mallet near the front-right batter board
    for i in range(4):
        o = gbox(f"spare-peg{i}", (2.9 + i * 0.05, 0.04 + (i // 2) * 0.05, dz + 0.75), (0.055, 0.055, 0.65), "wood-light", rot_y=0.18 + i * 0.04)
        del o
    gbox("mallet-head", (2.35, 0.07, dz + 0.78), (0.12, 0.14, 0.22), "wood", rot_y=0.4)
    pbeam("mallet-handle", (2.35, 0.07, dz + 0.78), (2.05, 0.05, dz + 0.58), 0.035, "wood-light", round_=True)


# ======================================================================================== 2. plot.footings
def plot_footings():
    """Concrete footings & slab (8 x 7 m footprint): excavated earth strip, poured concrete foundation slab
    with perimeter dwarf-brick footing courses, stacked brick pallet and sand pile on corners."""
    wx, dz = HW / 2, HD / 2
    slab_h = 0.22
    bw = 0.24  # brick dwarf wall thickness
    bh = 0.42  # dwarf wall height above slab

    # Excavated earth apron & spoil strip around the slab perimeter
    gbox("earth-pad", (0, 0.035, 0), (HW + 1.25, 0.07, HD + 1.25), "earth")
    spoil_spots = [
        (-wx - 0.50, -1.6, 0.65, 0.22, 1.8), (-wx - 0.45, 1.4, 0.58, 0.18, 1.6),
        (wx + 0.50, -1.8, 0.62, 0.20, 1.7), (wx + 0.48, 0.8, 0.60, 0.24, 1.4),
        (-1.8, -dz - 0.48, 2.2, 0.21, 0.62), (1.9, -dz - 0.46, 2.0, 0.19, 0.58),
        (-2.4, dz + 0.48, 1.8, 0.16, 0.55), (2.3, dz + 0.48, 1.9, 0.17, 0.55),
    ]
    for i, (x, z, sx, sy, sz) in enumerate(spoil_spots):
        gbox(f"spoil{i}", (x, sy / 2 + 0.03, z), (sx, sy, sz), "earth", bevel=0.06)

    # Poured concrete foundation slab + dark plinth skirting & expansion joints
    gbox("slab-plinth", (0, 0.09, 0), (HW + 0.18, 0.18, HD + 0.18), "plinth")
    gbox("slab", (0, slab_h / 2 + 0.02, 0), (HW + 0.06, slab_h, HD + 0.06), "concrete", bevel=0.02)
    gbox("joint-x", (0, slab_h + 0.021, 0), (HW - 0.4, 0.004, 0.03), "plinth")
    gbox("joint-z", (0, slab_h + 0.021, 0), (0.03, 0.004, HD - 0.4), "plinth")

    # Perimeter dwarf-brick footing courses (matching house doorway gap x in [-0.55, 0.55] on +Z)
    y0 = slab_h + 0.02
    gbox("brick-back", (0, y0 + bh / 2, -dz + bw / 2), (HW, bh, bw), "brick")
    for s in (-1, 1):
        gbox(f"brick-side{s}", (s * (wx - bw / 2), y0 + bh / 2, 0), (bw, bh, HD - 2 * bw), "brick")
        # Front wall split around the 1.1 m doorway
        gbox(f"brick-front{s}", (s * 2.275, y0 + bh / 2, dz - bw / 2), (3.45, bh, bw), "brick")
        # Mortar / dark brick accent courses
        for c in range(2):
            cy = y0 + 0.14 + c * 0.16
            gbox(f"course-s{s}{c}", (s * (wx + 0.004), cy, 0), (0.012, 0.024, HD), "brick-dark")
            gbox(f"course-f{s}{c}", (s * 2.275, cy, dz + 0.004), (3.45, 0.024, 0.012), "brick-dark")
    for c in range(2):
        gbox(f"course-b{c}", (0, y0 + 0.14 + c * 0.16, -dz - 0.004), (HW, 0.024, 0.012), "brick-dark")

    # Damp-proof course strip along top of dwarf walls
    gbox("dpc-back", (0, y0 + bh + 0.008, -dz + bw / 2), (HW + 0.02, 0.016, bw + 0.02), "ink")
    for s in (-1, 1):
        gbox(f"dpc-side{s}", (s * (wx - bw / 2), y0 + bh + 0.008, 0), (bw + 0.02, 0.016, HD - 2 * bw), "ink")
        gbox(f"dpc-front{s}", (s * 2.275, y0 + bh + 0.008, dz - bw / 2), (3.45, 0.016, bw + 0.02), "ink")

    # Internal sleeper pier stubs & projecting PVC soil/drain pipes
    for px in (-1.8, 0.0, 1.8):
        for pz in (-1.2, 0.8):
            gbox(f"pier{px}{pz}", (px, y0 + 0.14, pz), (0.36, 0.28, 0.36), "brick")
    gcyl("drain-pipe1", (-2.6, y0, -2.0), 0.08, 0.65, "pipe-grey", sides=8)
    gcyl("drain-pipe2", (-2.2, y0, -2.2), 0.055, 0.48, "orange", sides=8)

    # Stacked brick pallet on the front-right corner of the slab
    bpx, bpz = 2.45, 1.85
    gbox("pallet-top", (bpx, y0 + 0.11, bpz), (1.25, 0.04, 1.05), "yard-wood")
    for sx in (-0.52, 0.0, 0.52):
        gbox(f"pallet-runner{sx}", (bpx + sx, y0 + 0.045, bpz), (0.10, 0.09, 1.02), "wood-dark")
    # 3 tiers of stacked bricks with black banding straps
    for tier in range(3):
        ty = y0 + 0.13 + tier * 0.26 + 0.125
        gbox(f"bricks-t{tier}", (bpx, ty, bpz), (1.12 - tier * 0.02, 0.24, 0.94 - tier * 0.02), "brick" if tier % 2 == 0 else "brick-dark")
    for sx in (-0.34, 0.34):
        gbox(f"brick-strap{sx}", (bpx + sx, y0 + 0.52, bpz), (0.025, 0.78, 0.96), "ink")
    # Loose bricks beside the pallet
    for i, (dx, dz_) in enumerate(((-0.78, 0.25), (-0.75, 0.0), (-0.78, -0.22))):
        gbox(f"loose-brick{i}", (bpx + dx, y0 + 0.04, bpz + dz_), (0.22, 0.08, 0.11), "brick", rot_y=0.2 * i)

    # Builder's sand pile + shovel + cement bags on the front-left corner
    spx, spz = -2.35, 1.75
    gcyl("sand-main", (spx, y0, spz), 1.05, 0.78, "sand", sides=9, r2=0.12)
    gcyl("sand-lump1", (spx + 0.42, y0, spz + 0.28), 0.65, 0.44, "sand", sides=7, r2=0.08)
    gcyl("sand-lump2", (spx - 0.38, y0, spz - 0.25), 0.60, 0.40, "sand", sides=7, r2=0.08)
    # Shovel stuck into the sand pile
    pbeam("shovel-handle", (spx + 0.48, y0 + 0.28, spz + 0.42), (spx + 0.85, y0 + 1.28, spz + 0.75), 0.038, "wood-light", round_=True)
    gbox("shovel-blade", (spx + 0.44, y0 + 0.24, spz + 0.38), (0.26, 0.30, 0.025), "steel", rot_y=-0.6)
    gbox("shovel-grip", (spx + 0.86, y0 + 1.30, spz + 0.76), (0.14, 0.04, 0.04), "wood", rot_y=-0.6)
    # 3 stacked cement bags beside the sand
    for i in range(3):
        gbox(f"cement-bag{i}", (spx - 0.95, y0 + 0.08 + i * 0.14, spz - 0.95 + (i % 2) * 0.04),
             (0.46, 0.14, 0.72), "cardboard", bevel=0.03, rot_y=0.08 * (i - 1))
        gbox(f"cement-lbl{i}", (spx - 0.95, y0 + 0.152 + i * 0.14, spz - 0.95 + (i % 2) * 0.04),
             (0.24, 0.005, 0.30), "label", rot_y=0.08 * (i - 1))


# ======================================================================================== 3. plot.frame
def plot_frame():
    """Timber house frame (8 x 7 m footprint, ~5.5 m tall): concrete slab base, timber wall stud frames
    with doorway & window openings matching house.a, and pitched wooden roof trusses."""
    wx, dz = HW / 2, HD / 2
    slab_h = 0.22
    wh = 3.05          # top of wall plate
    rise = 2.40        # roof peak at 3.05 + 2.40 = 5.45 m (~5.5 m)
    st = 0.11          # stud thickness (slightly bold for clean low-poly silhouette)
    sw = 0.15          # stud wall depth
    timber = "crate-wood"
    trim_timber = "wood-light"

    # Concrete foundation slab & dwarf plinth
    gbox("slab-plinth", (0, 0.07, 0), (HW + 0.16, 0.14, HD + 0.16), "plinth")
    gbox("slab", (0, slab_h / 2 + 0.02, 0), (HW + 0.06, slab_h, HD + 0.06), "concrete", bevel=0.015)
    y0 = slab_h + 0.02
    wall_h = wh - y0

    # --- Sole plates & double top plates ---
    # Back wall plates
    gbox("sole-b", (0, y0 + 0.05, -dz + sw / 2), (HW, 0.10, sw), "wood")
    gbox("top-b", (0, wh - 0.07, -dz + sw / 2), (HW, 0.14, sw), timber)
    # Front wall plates (sole plate broken at doorway x in [-0.55, 0.55])
    for s in (-1, 1):
        gbox(f"sole-f{s}", (s * 2.275, y0 + 0.05, dz - sw / 2), (3.45, 0.10, sw), "wood")
    gbox("top-f", (0, wh - 0.07, dz - sw / 2), (HW, 0.14, sw), timber)
    # Side wall plates
    for s in (-1, 1):
        gbox(f"sole-s{s}", (s * (wx - sw / 2), y0 + 0.05, 0), (sw, 0.10, HD - 2 * sw), "wood")
        gbox(f"top-s{s}", (s * (wx - sw / 2), wh - 0.07, 0), (sw, 0.14, HD - 2 * sw), timber)

    # Corner posts
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"corner{sx}{sz}", (sx * (wx - sw / 2), (y0 + wh) / 2, sz * (dz - sw / 2)), (sw + 0.02, wall_h, sw + 0.02), trim_timber)

    # --- Front (+Z) & Back (-Z) stud walls with doorway & window openings ---
    # Windows at x = +-2.5, w = 1.3 (x in [-3.15, -1.85] and [1.85, 3.15]), y in [1.20, 2.20]
    # Front doorway at x in [-0.55, 0.55], y up to 2.20
    door_y = 2.20
    win_y0, win_y1 = 1.20, 2.20

    def wall_z(tag, z, has_door):
        # Full-height studs (skip inside window & door openings)
        stud_xs = [-3.35, -3.15, -1.85, -1.20, -0.58, 0.58, 1.20, 1.85, 3.15, 3.35]
        if not has_door:
            stud_xs.append(0.0)
        for i, x in enumerate(stud_xs):
            gbox(f"{tag}-stud{i}", (x, (y0 + wh) / 2, z), (st, wall_h, sw), timber)
        # Window frames (sills, headers, cripple studs) at x = -2.5 and +2.5
        for wx_c in (-2.5, 2.5):
            gbox(f"{tag}-wsill{wx_c}", (wx_c, win_y0 - 0.05, z), (1.36, 0.10, sw), trim_timber)
            gbox(f"{tag}-whead{wx_c}", (wx_c, win_y1 + 0.07, z), (1.42, 0.14, sw), trim_timber)
            # Cripple studs below sill and above header
            for dx in (-0.35, 0.35):
                ch_b = win_y0 - 0.10 - (y0 + 0.10)
                gbox(f"{tag}-wcb{wx_c}{dx}", (wx_c + dx, y0 + 0.10 + ch_b / 2, z), (st * 0.85, ch_b, sw * 0.9), timber)
                ch_t = (wh - 0.14) - (win_y1 + 0.14)
                gbox(f"{tag}-wct{wx_c}{dx}", (wx_c + dx, win_y1 + 0.14 + ch_t / 2, z), (st * 0.85, ch_t, sw * 0.9), timber)
        if has_door:
            # Heavy door header lintel & cripple studs above
            gbox(f"{tag}-dhead", (0, door_y + 0.08, z), (1.26, 0.16, sw), trim_timber)
            ch_d = (wh - 0.14) - (door_y + 0.16)
            for dx in (-0.25, 0.25):
                gbox(f"{tag}-dct{dx}", (dx, door_y + 0.16 + ch_d / 2, z), (st * 0.85, ch_d, sw * 0.9), timber)
        else:
            # Mid-height noggins across centre bay
            gbox(f"{tag}-nog-c", (0, 1.65, z), (1.16, 0.08, sw * 0.9), timber)
        # Diagonal wind braces at outer bays
        for sx in (-1, 1):
            pbeam(f"{tag}-brace{sx}", (sx * 1.85, y0 + 0.12, z), (sx * 0.62, wh - 0.16, z), 0.075, trim_timber)

    wall_z("front", dz - sw / 2, has_door=True)
    wall_z("back", -dz + sw / 2, has_door=False)

    # --- Left (-X) & Right (+X) stud walls with side window at z = -1.6 (w = 0.9, y in [1.25, 2.15]) ---
    for sx in (-1, 1):
        x = sx * (wx - sw / 2)
        stud_zs = [-2.75, -2.08, -1.12, -0.45, 0.35, 1.15, 1.95, 2.75]
        for i, z in enumerate(stud_zs):
            gbox(f"side{sx}-stud{i}", (x, (y0 + wh) / 2, z), (sw, wall_h, st), timber)
        # Side window opening at z = -1.6
        gbox(f"side{sx}-wsill", (x, 1.20, -1.6), (sw, 0.10, 0.96), trim_timber)
        gbox(f"side{sx}-whead", (x, 2.22, -1.6), (sw, 0.14, 1.02), trim_timber)
        gbox(f"side{sx}-wcb", (x, (y0 + 0.10 + 1.15) / 2, -1.6), (sw * 0.9, 1.15 - (y0 + 0.10), st * 0.85), timber)
        gbox(f"side{sx}-wct", (x, (2.29 + wh - 0.14) / 2, -1.6), (sw * 0.9, (wh - 0.14) - 2.29, st * 0.85), timber)
        # Mid-height noggins & diagonal wind brace
        gbox(f"side{sx}-nog", (x, 1.65, 1.55), (sw * 0.9, 0.08, 3.8), timber)
        pbeam(f"side{sx}-brace", (x, y0 + 0.12, 0.35), (x, wh - 0.16, 2.70), 0.075, trim_timber)

    # Interior ceiling tie-beam and a stack of sawn timber planks inside the ground floor
    gbox("mid-joist", (0, wh - 0.08, 0), (HW - 2 * sw, 0.14, 0.12), trim_timber)
    for i in range(4):
        gbox(f"stack-plank{i}", (-1.4, y0 + 0.05 + i * 0.085, -0.4), (2.4, 0.07, 0.36 - (i % 2) * 0.04), "yard-wood", rot_y=0.06 * (i - 1))

    # --- Pitched wooden roof trusses (7 trusses along X, peak y = 5.45) ---
    over = 0.38  # eave overhang past wall
    eave_z = dz + over
    eave_y = wh - rise * (over / dz)
    peak_y = wh + rise
    truss_xs = [-wx + 0.08 + i * ((HW - 0.16) / 6) for i in range(7)]

    for i, tx in enumerate(truss_xs):
        # Bottom tie chord
        gbox(f"truss-tie{i}", (tx, wh + 0.05, 0), (0.09, 0.11, HD), timber)
        # Left/front and right/back rafters
        pbeam(f"truss-rf{i}", (tx, eave_y, eave_z), (tx, peak_y, 0.0), 0.10, timber)
        pbeam(f"truss-rb{i}", (tx, eave_y, -eave_z), (tx, peak_y, 0.0), 0.10, timber)
        # Central king post
        gbox(f"truss-king{i}", (tx, wh + rise / 2, 0), (0.085, rise - 0.08, 0.09), trim_timber)
        # Two diagonal web struts (classic king-post / fink look)
        for sz in (-1, 1):
            pbeam(f"truss-web{i}{sz}", (tx, wh + 0.08, 0.0), (tx, wh + rise * 0.50, sz * (dz * 0.50)), 0.07, trim_timber)
            pbeam(f"truss-sub{i}{sz}", (tx, wh + 0.08, sz * (dz * 0.50)), (tx, wh + rise * 0.50, sz * (dz * 0.50)), 0.065, timber)

    # Continuous ridge board, longitudinal purlins, and diagonal roof wind-bracing
    gbox("ridge-board", (0, peak_y - 0.02, 0), (HW + 0.55, 0.16, 0.06), trim_timber)
    for sz in (-1, 1):
        for frac in (0.33, 0.67):
            py = wh + rise * frac + 0.06
            pz = sz * dz * (1.0 - frac)
            gbox(f"purlin{sz}{frac:.2f}", (0, py, pz), (HW + 0.50, 0.07, 0.09), trim_timber)
        # Diagonal roof bracing across bays
        pbeam(f"roof-brace{sz}", (-wx + 0.2, wh + 0.15, sz * (dz - 0.2)), (wx - 0.2, peak_y - 0.15, sz * 0.2), 0.07, "wood")


# ======================================================================================== 4. plot.scaffold
def plot_scaffold():
    """House scaffolding (~9.2 x 8.2 m surround leaving a clear interior for an 8 x 7 m house, ~5.2 m tall):
    galvanised steel standards, ledgers, diagonal cross-braces, two levels of wooden scaffold planks,
    toe boards, and a leaning access ladder."""
    # Outer standards at +-4.60 (9.2 m) x +-4.10 (8.2 m); inner standards at +-4.12 x +-3.62 -> 8.24 x 7.24 m clear interior
    ox, oz = 4.60, 4.10
    ix, iz = 4.12, 3.62
    h = 5.20
    tube = 0.055
    lifts = (2.00, 3.90)  # two working deck levels

    # Bay coordinates along X and Z (even bays with clear doorway span at front ground)
    xs = [-ox, -2.30, 0.0, 2.30, ox]
    zs = [-oz, -2.05, 0.0, 2.05, oz]

    def standard(tag, x, z):
        # Sole board + steel base plate + upright galvanised tube
        gbox(f"pad-{tag}", (x, 0.02, z), (0.24, 0.04, 0.24), "wood-dark")
        gbox(f"plate-{tag}", (x, 0.05, z), (0.14, 0.025, 0.14), "council-grey")
        gcyl(f"std-{tag}", (x, 0.06, z), tube / 2, h - 0.06, "galv", sides=6)

    # Front & back lines of standards (outer + inner)
    for sz, zo, zi in ((1, oz, iz), (-1, -oz, -iz)):
        for i, x in enumerate(xs):
            standard(f"o{sz}_{i}", x, zo)
            # Inner standard clamped inside corner range
            x_in = max(-ix, min(ix, x))
            standard(f"i{sz}_{i}", x_in, zi)
            # Short horizontal transoms tying inner to outer at each lift and guardrail
            for y in (lifts[0], lifts[1], lifts[1] + 1.0):
                pbeam(f"tr-fb{sz}_{i}_{y:.1f}", (x_in, y, zi), (x, y, zo), 0.048, "galv", round_=True)

    # Left & right intermediate standards (skipping corners already placed)
    for sx, xo, xi in ((1, ox, ix), (-1, -ox, -ix)):
        for j, z in enumerate(zs[1:-1]):
            standard(f"so{sx}_{j}", xo, z)
            standard(f"si{sx}_{j}", xi, z)
            for y in (lifts[0], lifts[1], lifts[1] + 1.0):
                pbeam(f"tr-lr{sx}_{j}_{y:.1f}", (xi, y, z), (xo, y, z), 0.048, "galv", round_=True)

    # Continuous ledgers (at lifts) & outer guardrails (1.0 m above each lift) on all 4 sides
    for y in (lifts[0], lifts[0] + 1.0, lifts[1], lifts[1] + 1.0):
        is_guard = y not in lifts
        for sz, zo, zi in ((1, oz, iz), (-1, -oz, -iz)):
            pbeam(f"led-fo{sz}_{y:.1f}", (-ox, y, zo), (ox, y, zo), 0.048, "galv", round_=True)
            if not is_guard:
                pbeam(f"led-fi{sz}_{y:.1f}", (-ix, y, zi), (ix, y, zi), 0.045, "galv", round_=True)
        for sx, xo, xi in ((1, ox, ix), (-1, -ox, -ix)):
            pbeam(f"led-so{sx}_{y:.1f}", (xo, y, -oz), (xo, y, oz), 0.048, "galv", round_=True)
            if not is_guard:
                pbeam(f"led-si{sx}_{y:.1f}", (xi, y, -iz), (xi, y, iz), 0.045, "galv", round_=True)
    # Mid guardrails at +0.55 m above each lift on outer faces
    for ly in lifts:
        my = ly + 0.55
        for sz in (-1, 1):
            pbeam(f"mid-fb{sz}_{ly:.1f}", (-ox, my, sz * oz), (ox, my, sz * oz), 0.036, "galv", round_=True)
        for sx in (-1, 1):
            pbeam(f"mid-lr{sx}_{ly:.1f}", (sx * ox, my, -oz), (sx * ox, my, oz), 0.036, "galv", round_=True)

    # Diagonal cross-braces on outer faces of all 4 sides
    for sz in (-1, 1):
        z = sz * (oz + 0.04)
        # Front: brace outer bays so ground centre stays clear; back: brace across two bays
        pbeam(f"br-fb{sz}a", (-ox, 0.25, z), (-2.30, lifts[0], z), 0.045, "galv", round_=True)
        pbeam(f"br-fb{sz}b", (-2.30, lifts[0], z), (0.0, lifts[1], z), 0.045, "galv", round_=True)
        pbeam(f"br-fb{sz}c", (ox, 0.25, z), (2.30, lifts[0], z), 0.045, "galv", round_=True)
        pbeam(f"br-fb{sz}d", (2.30, lifts[0], z), (0.0, lifts[1], z), 0.045, "galv", round_=True)
    for sx in (-1, 1):
        x = sx * (ox + 0.04)
        pbeam(f"br-lr{sx}a", (x, 0.25, -oz), (x, lifts[0], -2.05), 0.045, "galv", round_=True)
        pbeam(f"br-lr{sx}b", (x, lifts[0], -2.05), (x, lifts[1], 0.0), 0.045, "galv", round_=True)
        pbeam(f"br-lr{sx}c", (x, 0.25, oz), (x, lifts[0], 2.05), 0.045, "galv", round_=True)
        pbeam(f"br-lr{sx}d", (x, lifts[0], 2.05), (x, lifts[1], 0.0), 0.045, "galv", round_=True)

    # Two levels of wooden scaffold planks + perimeter toe boards
    for li, ly in enumerate(lifts):
        py = ly + 0.045
        ty = ly + 0.14
        # Front & back decks (3 planks side by side)
        for sz in (-1, 1):
            zc = sz * ((oz + iz) / 2)
            for p in (-1, 0, 1):
                col = "yard-wood" if (p + li) % 2 == 0 else "wood-light"
                gbox(f"plank-fb{li}{sz}{p}", (0, py, zc + p * 0.16), (2 * ox + 0.10, 0.045, 0.145), col)
            gbox(f"toe-fb{li}{sz}", (0, ty, sz * (oz - 0.04)), (2 * ox, 0.16, 0.03), "crate-wood")
        # Left & right decks (running between front and back decks)
        for sx in (-1, 1):
            xc = sx * ((ox + ix) / 2)
            for p in (-1, 0, 1):
                col = "wood-light" if (p + li) % 2 == 0 else "yard-wood"
                gbox(f"plank-lr{li}{sx}{p}", (xc + p * 0.16, py, 0), (0.145, 0.045, 2 * iz), col)
            gbox(f"toe-lr{li}{sx}", (sx * (ox - 0.04), ty, 0), (0.03, 0.16, 2 * oz), "crate-wood")

    # Leaning access ladder on the front-right bay (ground to above top deck)
    lx = 2.95
    z_bot, y_bot = oz + 0.95, 0.0
    z_top, y_top = oz + 0.06, 4.75
    lw = 0.44
    for s in (-1, 1):
        pbeam(f"lad-stile{s}", (lx + s * lw / 2, y_bot, z_bot), (lx + s * lw / 2, y_top, z_top), 0.05, "steel")
    n_rungs = 14
    for r in range(1, n_rungs + 1):
        f = r / (n_rungs + 0.5)
        ry = y_bot + (y_top - y_bot) * f
        rz = z_bot + (z_top - z_bot) * f
        pbeam(f"lad-rung{r}", (lx - lw / 2, ry, rz), (lx + lw / 2, ry, rz), 0.028, "galv", round_=True)


# ======================================================================================== 5 & 6. estate-agent boards
def _estate_board(sold=False):
    """Shared estate-agent post & angled double-sided board (~2.1 m tall, front +Z)."""
    # Timber post rising cleanly to the bottom edge of the sign board (no clipping through either face!)
    gbox("post-base", (0, 0.06, 0), (0.14, 0.12, 0.14), "wood-dark")
    gbox("post", (0, 0.67, 0), (0.095, 1.34, 0.095), "trim")
    gbox("post-collar", (0, 1.32, 0), (0.13, 0.05, 0.13), "shutter-blue")

    # Angled double-sided board assembly sitting cleanly atop the post (y = 1.34..2.08)
    board = k.empty("board", G(0, 1.71, 0))
    board.rotation_euler = (0, 0, math.radians(-12))

    bw, bh, bt = 0.96, 0.68, 0.052
    # Main sign board panel + bold coloured outer border + top finial cap
    pbox("panel", (0, 0, 0), (bw, bh, bt), "label", parent=board, bevel=0.006)
    pbox("top-cap", (0, bh / 2 + 0.048, 0), (0.14, 0.04, 0.10), "shutter-blue", parent=board)
    for sy in (-1, 1):
        pbox(f"frame-h{sy}", (0, sy * (bh / 2 + 0.018), 0), (bw + 0.07, 0.04, bt + 0.012), "shutter-blue", parent=board)
    for sx in (-1, 1):
        pbox(f"frame-v{sx}", (sx * (bw / 2 + 0.018), 0, 0), (0.04, bh + 0.07, bt + 0.012), "shutter-blue", parent=board)
    # Bold coloured header bar on both faces + footer bar
    for sz in (-1, 1):
        zf = sz * (bt / 2 + 0.005)
        pbox(f"header{sz}", (0, bh / 2 - 0.10, zf), (bw - 0.02, 0.18, 0.008), "shutter-blue", parent=board)
        pbox(f"footer{sz}", (0, -bh / 2 + 0.06, zf), (bw - 0.02, 0.10, 0.008), "shutter-blue", parent=board)
        # Raised header & "FOR SALE" lettering on BOTH front and back
        hdr_rot = (math.pi / 2, 0, 0) if sz > 0 else (math.pi / 2, 0, math.pi)
        k.text(f"hdr-txt{sz}", "LANTERN ESTATES", G(0, bh / 2 - 0.10, zf + sz * 0.006), 0.072, M("label"), rotation=hdr_rot, extrude=0.004, parent=board)
        k.text(f"main-txt{sz}", "FOR SALE", G(0, -0.02, zf + sz * 0.006), 0.155, M("barrier-red"), rotation=hdr_rot, extrude=0.006, parent=board)
        k.text(f"ftr-txt{sz}", "TEL. 4821", G(0, -bh / 2 + 0.06, zf + sz * 0.006), 0.055, M("label"), rotation=hdr_rot, extrude=0.004, parent=board)

        if sold:
            # Diagonal red/yellow "SOLD" slip slapped across both faces
            slip = k.empty(f"sold-slip{sz}", G(0, -0.02, zf + sz * 0.018), parent=board)
            slip.rotation_euler = (0, sz * math.radians(-18), 0)
            pbox(f"slip-border{sz}", (0, 0, 0), (bw * 1.04, 0.24, 0.014), "barrier-red", parent=slip)
            pbox(f"slip-face{sz}", (0, 0, sz * 0.005), (bw * 1.00, 0.18, 0.010), "sign-yellow", parent=slip)
            k.text(f"sold-txt{sz}", "S O L D", G(0, 0, sz * 0.012), 0.145, M("barrier-red"), rotation=hdr_rot, extrude=0.006, parent=slip)

    # Diagonal support brackets from the timber post up to the underside of the board
    for sx in (-1, 1):
        pbeam(f"brace{sx}", (0, -0.66, 0), (sx * 0.36, -bh / 2 - 0.01, 0), 0.048, "trim", parent=board)


def plot_for_sale():
    """FOR SALE estate-agent board (~2.1 m tall, double-sided, angled)."""
    _estate_board(sold=False)


def plot_sold():
    """SOLD estate-agent board (~2.1 m tall, matching post & board with diagonal red/yellow SOLD slip)."""
    _estate_board(sold=True)


# ======================================================================================== 7. crew.mixer
def crew_mixer():
    """Portable cement mixer (~1.3 m long, front +Z): steel A-frame with two rubber wheels,
    engine box, and a separate orange conical mixing drum parented to empty `drum-pivot`."""
    # Chassis & tubular A-frame (total length ~1.30 m: z from -0.58 to +0.72)
    wheel_r = 0.17
    wheel_z = -0.34
    frame_y = 0.24
    # Longitudinal frame rails
    for sx in (-1, 1):
        pbeam(f"rail{sx}", (sx * 0.24, frame_y, -0.46), (sx * 0.24, frame_y, 0.44), 0.048, "council-grey")
        # Twin push/pull handles extending forward (+Z)
        pbeam(f"handle{sx}", (sx * 0.24, frame_y, 0.42), (sx * 0.22, 0.56, 0.72), 0.038, "council-grey", round_=True)
        pbeam(f"grip{sx}", (sx * 0.22, 0.52, 0.67), (sx * 0.22, 0.58, 0.74), 0.048, "tyre", round_=True)
        # Front support leg with rubber foot
        pbeam(f"leg{sx}", (sx * 0.24, frame_y, 0.36), (sx * 0.26, 0.04, 0.40), 0.044, "council-grey")
        gbox(f"foot{sx}", (sx * 0.26, 0.02, 0.40), (0.09, 0.04, 0.09), "tyre")
        # A-frame uprights rising to drum yoke trunnions at y = 0.74, z = 0.05
        pbeam(f"aframe-f{sx}", (sx * 0.24, frame_y, 0.34), (sx * 0.28, 0.74, 0.05), 0.046, "council-grey")
        pbeam(f"aframe-b{sx}", (sx * 0.24, frame_y, -0.30), (sx * 0.28, 0.74, 0.05), 0.046, "council-grey")
    # Crossbars & axle
    pbeam("front-brace", (-0.26, 0.14, 0.38), (0.26, 0.14, 0.38), 0.036, "council-grey")
    pbeam("rear-cross", (-0.26, frame_y, -0.44), (0.26, frame_y, -0.44), 0.045, "council-grey")
    pbeam("axle", (-0.36, wheel_r, wheel_z), (0.36, wheel_r, wheel_z), 0.04, "steel", round_=True)

    # Two small rubber wheels
    for sx in (-1, 1):
        k.cylinder(f"wheel{sx}", G(sx * 0.34, wheel_r, wheel_z), wheel_r, 0.08, M("tyre"), axis="X", sides=12)
        k.cylinder(f"hub{sx}", G(sx * 0.385, wheel_r, wheel_z), 0.075, 0.018, M("steel"), axis="X", sides=8)

    # Engine box mounted on the rear deck
    gbox("deck", (0, frame_y + 0.025, -0.26), (0.50, 0.04, 0.40), "council-grey")
    gbox("engine-box", (0, frame_y + 0.22, -0.28), (0.38, 0.36, 0.34), "steel", bevel=0.015)
    gbox("engine-lid", (0, frame_y + 0.41, -0.28), (0.40, 0.03, 0.36), "council-grey")
    for i in range(4):
        gbox(f"vent{i}", (0, frame_y + 0.14 + i * 0.06, -0.455), (0.26, 0.022, 0.01), "ink")
    gcyl("exhaust", (-0.12, frame_y + 0.42, -0.36), 0.022, 0.12, "ink", sides=6)
    gbox("switch", (0.195, frame_y + 0.28, -0.22), (0.02, 0.08, 0.07), "barrier-red")

    # Tilt handwheel on the right (+X) trunnion
    pbeam("trunnion-ax", (-0.31, 0.74, 0.05), (0.36, 0.74, 0.05), 0.045, "steel", round_=True)
    for a in range(8):
        ang0 = a * math.tau / 8
        ang1 = (a + 1) * math.tau / 8
        r_hw = 0.18
        pbeam(f"hw-rim{a}", (0.36, 0.74 + math.cos(ang0) * r_hw, 0.05 + math.sin(ang0) * r_hw),
              (0.36, 0.74 + math.cos(ang1) * r_hw, 0.05 + math.sin(ang1) * r_hw), 0.024, "ink", round_=True)
    for a in range(3):
        ang = a * math.tau / 3
        pbeam(f"hw-spoke{a}", (0.36, 0.74, 0.05), (0.36, 0.74 + math.cos(ang) * 0.18, 0.05 + math.sin(ang) * 0.18), 0.022, "ink", round_=True)

    # Drum tilt yoke -> `drum-pivot` empty -> separate orange conical mixing drum
    # Tilting drum-yoke +48 deg around X points its local +Y (Blender +Z) upward & forward toward +Z,
    # so spinning `drum-pivot` around its local Y axis rotates the conical drum cleanly with zero wobble.
    yoke = k.empty("drum-yoke", G(0, 0.74, 0.05))
    yoke.rotation_euler = (math.radians(48), 0, 0)
    # Cradle arm connecting yoke shaft to bottom of drum
    pbox("cradle-bar", (0, -0.36, 0), (0.58, 0.05, 0.07), "council-grey", parent=yoke)
    for sx in (-1, 1):
        pbeam(f"cradle-arm{sx}", (sx * 0.27, 0.0, 0.0), (sx * 0.27, -0.36, 0.0), 0.045, "council-grey", parent=yoke)
    pcyl("drum-shaft", (0, -0.36, 0), 0.04, 0.12, "steel", sides=8, parent=yoke)

    drum_pivot = k.empty("drum-pivot", (0, 0, 0), parent=yoke)
    drum_parts = [
        # Rear bowl bottom
        pcyl("drum-base", (0, -0.28, 0), 0.14, 0.10, "orange", sides=14, r2=0.31, parent=drum_pivot),
        # Main belly + ring gear band
        pcyl("drum-belly", (0, -0.18, 0), 0.31, 0.20, "orange", sides=14, r2=0.33, parent=drum_pivot),
        pcyl("drum-gear", (0, -0.15, 0), 0.345, 0.055, "steel", sides=14, parent=drum_pivot),
        # Upper conical taper toward mouth
        pcyl("drum-cone", (0, 0.02, 0), 0.33, 0.32, "orange", sides=14, r2=0.20, parent=drum_pivot),
        # Wet concrete mix & internal mixing paddles clearly visible at the open mouth (reads rotation!)
        pcyl("drum-mix", (0, 0.335, 0), 0.175, 0.016, "concrete", sides=12, r2=0.165, parent=drum_pivot),
        pbox("drum-blade1", (0.085, 0.352, 0.02), (0.032, 0.055, 0.14), "steel", parent=drum_pivot, rot=(0, 0, 0.35)),
        pbox("drum-blade2", (-0.085, 0.352, -0.02), (0.032, 0.055, 0.14), "steel", parent=drum_pivot, rot=(0, 0, 0.35)),
        # Exterior orange stiffening ribs on the cone so drum spin is unmistakably visible from the side too
        pbox("drum-rib1", (0.26, 0.14, 0), (0.035, 0.28, 0.04), "council-grey", parent=drum_pivot, rot=(0, 0.36, 0)),
        pbox("drum-rib2", (-0.26, 0.14, 0), (0.035, 0.28, 0.04), "council-grey", parent=drum_pivot, rot=(0, -0.36, 0)),
    ]
    # Rolled open mouth rim (12-segment ring around the opening so the interior stays open & visible)
    for i in range(12):
        a0 = i * math.tau / 12
        a1 = (i + 1) * math.tau / 12
        r_lip = 0.195
        drum_parts.append(pbeam(f"drum-lip{i}", (math.cos(a0) * r_lip, 0.355, math.sin(a0) * r_lip),
                                (math.cos(a1) * r_lip, 0.355, math.sin(a1) * r_lip), 0.038, "orange", parent=drum_pivot, round_=True))
    join_parts(drum_parts, "drum")


# ======================================================================================== 8. crew.removal-van
def crew_removal_van():
    """Boxy 1980s Luton removal lorry/van (~5.8 m long x 2.3 m wide x 3.1 m tall, front +Z):
    cab with windscreen & headlamps, tall Luton box over the cab, wheels, separate rear `tailgate`
    mesh parented to `tailgate-pivot`, and stacked cardboard moving boxes visible inside."""
    L, Wd, H = 5.8, 2.3, 3.1  # z in [-2.9, +2.9], x in [-1.15, +1.15], y in [0, 3.1]
    wr = 0.40                 # wheel radius
    box_y0 = 0.78             # cargo deck floor height
    box_z0, box_z1 = -2.85, 1.25  # rear to bulkhead

    # Chassis rails, undercarriage, bumpers, exhaust
    gbox("chassis", (0, 0.56, 0.0), (1.55, 0.22, L - 0.35), "council-grey")
    gbox("bumper-f", (0, 0.48, L / 2 - 0.02), (Wd - 0.04, 0.18, 0.12), "ink")
    gbox("bumper-b", (0, 0.46, -L / 2 + 0.04), (Wd - 0.04, 0.16, 0.12), "ink")
    gbox("plate-f", (0, 0.50, L / 2 + 0.05), (0.50, 0.12, 0.02), "plate")
    gbox("plate-b", (0, 0.48, -L / 2 - 0.03), (0.50, 0.12, 0.02), "poster-yellow")
    # Fuel tank & spare tyre under chassis
    gbox("fuel-tank", (-0.82, 0.56, -0.15), (0.34, 0.32, 0.85), "ink")

    # 4 wheels (wider rear duals)
    for sx in (-1, 1):
        for sz_pos, ww in ((1.85, 0.26), (-1.65, 0.34)):
            k.cylinder(f"wheel{sx}{sz_pos}", G(sx * 0.96, wr, sz_pos), wr, ww, M("tyre"), axis="X", sides=14)
            k.cylinder(f"hub{sx}{sz_pos}", G(sx * (0.96 + ww / 2 + 0.01), wr, sz_pos), 0.20, 0.025, M("steel"), axis="X", sides=8)
            gbox(f"mudflap{sx}{sz_pos}", (sx * 0.96, 0.38, sz_pos - 0.42), (ww, 0.36, 0.03), "ink")

    # Forward cab (z = +1.20 to +2.86, front faces +Z)
    cab_w = 2.14
    gbox("cab-lower", (0, 1.06, 2.04), (cab_w, 0.96, 1.66), "car-teal", bevel=0.05)
    gbox("cab-upper", (0, 1.84, 1.94), (cab_w - 0.06, 0.68, 1.48), "car-teal", bevel=0.04)
    gbox("cab-nose", (0, 0.94, 2.82), (cab_w - 0.04, 0.62, 0.18), "car-teal", bevel=0.03)
    # Windscreen & wipers
    gbox("windscreen", (0, 1.84, 2.69), (cab_w - 0.28, 0.56, 0.04), "car-glass")
    for sx in (-0.35, 0.35):
        pbeam(f"wiper{sx}", (sx, 1.56, 2.72), (sx + 0.28, 1.76, 2.72), 0.018, "ink")
    # Front grille, chrome trim, rectangular headlamps & amber indicators
    gbox("grille-frame", (0, 0.98, 2.91), (1.76, 0.38, 0.03), "chrome")
    gbox("grille", (0, 0.98, 2.925), (1.10, 0.30, 0.02), "ink")
    for i in range(3):
        gbox(f"grille-bar{i}", (0, 0.89 + i * 0.09, 2.94), (1.08, 0.02, 0.015), "chrome")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.72, 0.98, 2.925), (0.26, 0.20, 0.025), "headlamp")
        gbox(f"indicator{sx}", (sx * 0.94, 0.98, 2.925), (0.14, 0.20, 0.025), "lamp-amber")
        # Side cab windows, door handles, mirrors & step
        gbox(f"cab-win{sx}", (sx * (cab_w / 2 - 0.01), 1.84, 1.96), (0.04, 0.52, 0.82), "car-glass")
        gbox(f"cab-handle{sx}", (sx * (cab_w / 2 + 0.01), 1.32, 1.55), (0.03, 0.05, 0.16), "chrome")
        pbeam(f"mir-arm{sx}", (sx * (cab_w / 2), 1.90, 2.45), (sx * (cab_w / 2 + 0.22), 1.90, 2.52), 0.022, "ink")
        gbox(f"mirror{sx}", (sx * (cab_w / 2 + 0.24), 1.82, 2.52), (0.06, 0.28, 0.15), "ink")
        gbox(f"step{sx}", (sx * (cab_w / 2 - 0.04), 0.56, 1.85), (0.12, 0.06, 0.42), "steel")

    # Tall HOLLOW Luton box body (y = 0.78 to 3.10, z = -2.85 to +1.25) + over-cab Luton pod
    wall_t = 0.08
    box_h = H - box_y0  # 2.32 m
    box_len = box_z1 - box_z0  # 4.10 m
    box_zc = (box_z0 + box_z1) / 2
    gbox("box-floor", (0, box_y0 - 0.04, box_zc), (Wd, 0.08, box_len), "yard-wood")
    gbox("box-roof", (0, H - 0.04, box_zc), (Wd, 0.08, box_len), "lorry-cream")
    gbox("box-front", (0, box_y0 + box_h / 2, box_z1 - wall_t / 2), (Wd, box_h, wall_t), "lorry-cream")
    for sx in (-1, 1):
        gbox(f"box-side{sx}", (sx * (Wd / 2 - wall_t / 2), box_y0 + box_h / 2, box_zc), (wall_t, box_h, box_len), "lorry-cream")
        # Lower teal livery band, maroon pinstripe, aluminium corner rails & side ribs
        gbox(f"livery-band{sx}", (sx * (Wd / 2 + 0.006), box_y0 + 0.36, box_zc), (0.015, 0.68, box_len), "car-teal")
        gbox(f"livery-pin{sx}", (sx * (Wd / 2 + 0.010), box_y0 + 0.74, box_zc), (0.015, 0.08, box_len), "car-maroon")
        gbox(f"rail-top{sx}", (sx * (Wd / 2 + 0.01), H - 0.03, box_zc + 0.55), (0.04, 0.06, box_len + 1.25), "steel")
        for r in range(5):
            rz = box_z0 + 0.35 + r * 0.85
            gbox(f"rib{sx}{r}", (sx * (Wd / 2 + 0.008), box_y0 + box_h / 2, rz), (0.02, box_h - 0.14, 0.045), "steel")
        label(f"side-txt{sx}", "REMOVALS", (sx * (Wd / 2 + 0.016), 2.28, -0.75), 0.36, "car-teal", face="+X" if sx > 0 else "-X")

    # Luton over-cab pod (projects over cab roof from z = +1.25 to +2.58, y = 2.22 to 3.10)
    luton_y0 = 2.22
    luton_h = H - luton_y0
    poly("luton-pod", [
        (-Wd / 2, luton_y0, 1.25), (Wd / 2, luton_y0, 1.25),
        (Wd / 2, luton_y0, 2.58), (-Wd / 2, luton_y0, 2.58),
        (-Wd / 2, H, 1.25), (Wd / 2, H, 1.25),
        (Wd / 2, H, 2.38), (-Wd / 2, H, 2.38),
    ], [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (2, 6, 7, 3), (0, 3, 7, 4), (1, 5, 6, 2)], "lorry-cream")
    gbox("luton-stripe", (0, luton_y0 + 0.16, 2.54), (Wd + 0.02, 0.14, 0.08), "car-maroon")
    label("luton-txt", "REMOVALS", (0, 2.74, 2.50), 0.24, "car-teal", face="+Z")

    # Rear frame surround, rolled shutter drum at top, tail lights
    gbox("rear-header", (0, H - 0.14, box_z0 + 0.06), (Wd, 0.24, 0.14), "car-teal")
    k.cylinder("shutter-roll", G(0, H - 0.22, box_z0 + 0.20), 0.11, Wd - 0.20, M("steel"), axis="X", sides=10)
    for sx in (-1, 1):
        gbox(f"rear-post{sx}", (sx * (Wd / 2 - 0.06), box_y0 + box_h / 2, box_z0 + 0.04), (0.12, box_h, 0.10), "steel")
        gbox(f"tail{sx}", (sx * 0.90, 0.62, box_z0 - 0.01), (0.24, 0.12, 0.04), "tail")
        gbox(f"rear-ind{sx}", (sx * 1.07, 0.62, box_z0 - 0.01), (0.10, 0.12, 0.04), "lamp-amber")

    # Stacked cardboard moving boxes visible inside the rear cargo bay!
    boxes = [
        # (x, y_bottom, z, sx, sy, sz, rot_y)
        (-0.55, box_y0, -2.15, 0.68, 0.62, 0.62, 0.04),
        (0.28, box_y0, -2.10, 0.72, 0.58, 0.68, -0.06),
        (-0.52, box_y0 + 0.62, -2.12, 0.62, 0.56, 0.56, -0.05),
        (0.25, box_y0 + 0.58, -2.08, 0.66, 0.62, 0.58, 0.08),
        (-0.48, box_y0 + 1.18, -2.05, 0.56, 0.50, 0.52, 0.10),
        (0.26, box_y0 + 1.20, -2.04, 0.58, 0.52, 0.54, -0.09),
        (-0.42, box_y0 + 1.68, -2.02, 0.48, 0.40, 0.46, -0.04),
        (-0.35, box_y0, -1.25, 0.85, 0.80, 0.75, 0.0),
        (0.45, box_y0, -1.20, 0.70, 0.75, 0.72, 0.05),
        (0.05, box_y0 + 0.80, -1.22, 0.78, 0.68, 0.68, -0.03),
        (0.08, box_y0 + 1.48, -1.20, 0.64, 0.54, 0.56, 0.07),
    ]
    for i, (bx, by0, bz, bsx, bsy, bsz, brot) in enumerate(boxes):
        gbox(f"mbox{i}", (bx, by0 + bsy / 2, bz), (bsx, bsy, bsz), "cardboard", bevel=0.01, rot_y=brot)
        # Packing tape strip & fragile label on rear face
        gbox(f"mtape{i}", (bx, by0 + bsy - 0.02, bz), (bsx + 0.008, 0.045, 0.07), "tape", rot_y=brot)
        if i % 2 == 0:
            gbox(f"mlbl{i}", (bx, by0 + bsy * 0.55, bz - bsz / 2 - 0.005), (0.16, 0.10, 0.008), "label", rot_y=brot)
    # Rolled rug tucked along the right wall inside
    k.cylinder("rolled-rug", G(0.86, box_y0 + 0.22, -1.65), 0.18, 2.0, M("rug"), axis="Y", sides=10)

    # Separate rear `tailgate` mesh parented to `tailgate-pivot` (hinged at bottom rear so code can lower it)
    tg_pivot = k.empty("tailgate-pivot", G(0, box_y0, box_z0 - 0.02))
    tg_h = 1.24  # half-height tailboard ramp: leaves upper box stacks visible when closed, reaches ground when lowered
    tg_w = Wd - 0.14
    tg_parts = [
        pbox("tg-main", (0, tg_h / 2, -0.035), (tg_w, tg_h, 0.06), "car-teal", parent=tg_pivot, bevel=0.01),
        pbox("tg-panel", (0, tg_h / 2 + 0.06, -0.068), (tg_w - 0.18, tg_h - 0.22, 0.015), "lorry-cream", parent=tg_pivot),
        pbox("tg-stripe", (0, tg_h - 0.12, -0.072), (tg_w - 0.10, 0.09, 0.012), "car-maroon", parent=tg_pivot),
        pbox("tg-edge-t", (0, tg_h - 0.02, -0.035), (tg_w + 0.02, 0.05, 0.08), "steel", parent=tg_pivot),
        pbox("tg-edge-b", (0, 0.02, -0.035), (tg_w + 0.02, 0.05, 0.08), "steel", parent=tg_pivot),
    ]
    for sx in (-0.82, 0.0, 0.82):
        tg_parts.append(pbox(f"tg-hinge{sx}", (sx, 0.02, -0.06), (0.12, 0.08, 0.08), "council-grey", parent=tg_pivot))
    for sx in (-1, 1):
        tg_parts.append(pbox(f"tg-latch{sx}", (sx * (tg_w / 2 - 0.06), tg_h - 0.12, -0.075), (0.06, 0.16, 0.04), "chrome", parent=tg_pivot))
    join_parts(tg_parts, "tailgate")


# ======================================================================================== 9. crew.cherry-picker
def crew_cherry_picker():
    """Council street-lamp cherry picker van (~5.2 m long, front +Z): yellow/grey utility flatbed truck
    with amber beacon on cab roof, stabiliser outriggers, turntable base, articulated hydraulic
    `boom-pivot` empty with arm + `bucket-pivot` empty and fibreglass worker basket."""
    L, Wd = 5.2, 2.08  # z in [-2.6, +2.6]
    wr = 0.38

    # Chassis & bumpers
    gbox("chassis", (0, 0.54, 0.0), (1.42, 0.22, L - 0.30), "council-grey")
    gbox("bumper-f", (0, 0.45, L / 2 - 0.02), (Wd, 0.16, 0.12), "council-grey")
    gbox("bumper-b", (0, 0.45, -L / 2 + 0.04), (Wd, 0.16, 0.12), "council-grey")
    # High-vis hazard chevron strip on rear bumper
    for i in range(6):
        gbox(f"chev{i}", (-0.75 + i * 0.30, 0.46, -L / 2 - 0.025), (0.15, 0.12, 0.012), "sign-yellow" if i % 2 == 0 else "ink")
    gbox("plate-f", (0, 0.46, L / 2 + 0.05), (0.48, 0.11, 0.02), "plate")

    # 4 wheels
    for sx in (-1, 1):
        for sz_pos in (1.65, -1.45):
            k.cylinder(f"wheel{sx}{sz_pos}", G(sx * 0.88, wr, sz_pos), wr, 0.26, M("tyre"), axis="X", sides=14)
            k.cylinder(f"hub{sx}{sz_pos}", G(sx * 1.02, wr, sz_pos), 0.18, 0.024, M("steel"), axis="X", sides=8)

    # Utility cab at front (z = +1.05 to +2.56, yellow with grey lower trim)
    cab_w = 2.02
    gbox("cab-lower", (0, 1.02, 1.82), (cab_w, 0.90, 1.50), "yellow", bevel=0.05)
    gbox("cab-skirt", (0, 0.68, 1.82), (cab_w + 0.02, 0.20, 1.52), "council-grey")
    gbox("cab-upper", (0, 1.80, 1.72), (cab_w - 0.08, 0.68, 1.32), "yellow", bevel=0.04)
    gbox("windscreen", (0, 1.80, 2.39), (cab_w - 0.26, 0.54, 0.04), "car-glass")
    gbox("grille", (0, 0.96, 2.58), (1.06, 0.32, 0.03), "council-grey")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.72, 0.96, 2.58), (0.26, 0.18, 0.03), "headlamp")
        gbox(f"indicator{sx}", (sx * 0.90, 0.96, 2.58), (0.10, 0.18, 0.03), "lamp-amber")
        gbox(f"cab-win{sx}", (sx * (cab_w / 2 - 0.01), 1.80, 1.76), (0.04, 0.50, 0.76), "car-glass")
        gbox(f"cab-handle{sx}", (sx * (cab_w / 2 + 0.01), 1.28, 1.40), (0.03, 0.045, 0.14), "ink")
        pbeam(f"mir-arm{sx}", (sx * (cab_w / 2), 1.84, 2.22), (sx * (cab_w / 2 + 0.20), 1.84, 2.28), 0.02, "ink")
        gbox(f"mirror{sx}", (sx * (cab_w / 2 + 0.22), 1.76, 2.28), (0.05, 0.26, 0.14), "ink")
        gbox(f"tail{sx}", (sx * 0.85, 0.74, -L / 2 + 0.02), (0.22, 0.11, 0.03), "tail")

    # Amber rotating beacon on cab roof
    gcyl("beacon-base", (0, 2.14, 1.82), 0.11, 0.05, "council-grey", sides=10)
    gcyl("beacon-lens", (0, 2.19, 1.82), 0.095, 0.15, "lamp-amber", sides=10, r2=0.075)
    gcyl("beacon-cap", (0, 2.34, 1.82), 0.075, 0.02, "council-grey", sides=10)
    # Cab roof headache rack protecting cab from boom
    for sx in (-0.82, 0.82):
        pbeam(f"rack-post{sx}", (sx, 0.94, 1.00), (sx, 2.32, 1.00), 0.055, "council-grey")
    pbeam("rack-top", (-0.84, 2.32, 1.00), (0.84, 2.32, 1.00), 0.055, "yellow")

    # Utility flatbed deck + side tool lockers + traffic cones
    bed_y = 0.92
    gbox("bed-deck", (0, bed_y - 0.05, -0.78), (Wd, 0.12, 3.55), "council-grey")
    for sx in (-1, 1):
        gbox(f"bed-rail{sx}", (sx * (Wd / 2 - 0.04), bed_y + 0.14, -0.78), (0.06, 0.26, 3.50), "yellow")
        # Side utility locker cabinets below the bed
        gbox(f"locker{sx}", (sx * 0.82, 0.62, -0.22), (0.42, 0.44, 1.38), "council-grey", bevel=0.015)
        gbox(f"locker-latch{sx}", (sx * 1.04, 0.68, -0.22), (0.02, 0.08, 0.12), "steel")
    # Two road cones stowed at rear right of bed
    for i, cz in enumerate((-2.25, -2.00)):
        gcyl(f"cone{i}", (0.76, bed_y + 0.01, cz), 0.13, 0.42, "barrier-red", sides=8, r2=0.025)
        gcyl(f"cone-band{i}", (0.76, bed_y + 0.18, cz), 0.085, 0.07, "barrier-white", sides=8)

    # 4 stabiliser outriggers (deployed just past the body width, pads near ground)
    for sz_pos in (-2.22, 0.58):
        gbox(f"outrig-box{sz_pos}", (0, 0.72, sz_pos), (Wd + 0.12, 0.22, 0.24), "council-grey")
        for sx in (-1, 1):
            gbox(f"outrig-arm{sx}{sz_pos}", (sx * 1.18, 0.72, sz_pos), (0.42, 0.15, 0.16), "yellow")
            gbox(f"outrig-cyl{sx}{sz_pos}", (sx * 1.36, 0.46, sz_pos), (0.12, 0.56, 0.12), "council-grey")
            gcyl(f"outrig-rod{sx}{sz_pos}", (sx * 1.36, 0.06, sz_pos), 0.042, 0.30, "steel", sides=8)
            gbox(f"outrig-pad{sx}{sz_pos}", (sx * 1.36, 0.035, sz_pos), (0.28, 0.05, 0.28), "ink")

    # Heavy hydraulic turntable base on the flatbed
    tz = -0.70
    gcyl("turntable-ring", (0, bed_y + 0.01, tz), 0.52, 0.14, "council-grey", sides=14)
    gcyl("turntable-drum", (0, bed_y + 0.15, tz), 0.42, 0.34, "yellow", sides=12)
    for sx in (-0.18, 0.18):
        gbox(f"turret-cheek{sx}", (sx, bed_y + 0.58, tz), (0.09, 0.46, 0.42), "yellow", bevel=0.015)
    k.cylinder("turret-pin", G(0, bed_y + 0.68, tz), 0.055, 0.50, M("steel"), axis="X", sides=8)

    # Articulated hydraulic `boom-pivot` empty + arm + `bucket-pivot` empty + fibreglass worker basket
    boom_y = bed_y + 0.68  # 1.60 m
    boom = k.empty("boom-pivot", G(0, boom_y, tz))

    # Elbow at local (0, 1.05, -1.55); upper arm reaches forward-up to local (0, 2.05, -0.30)
    elbow = (0.0, 1.05, -1.55)
    tip = (0.0, 2.05, -0.30)
    # Lower boom beam + hydraulic lift cylinder
    pbeam("boom-lower", (0, 0, 0), elbow, 0.22, "yellow", parent=boom)
    pbeam("ram-lower-cyl", (0, -0.24, -0.30), (0, 0.30, -0.80), 0.12, "council-grey", parent=boom, round_=True)
    pbeam("ram-lower-rod", (0, 0.26, -0.76), (0, 0.62, -1.08), 0.065, "steel", parent=boom, round_=True)
    # Elbow knuckle joint
    k.cylinder("elbow-knuckle", G(*elbow), 0.16, 0.32, M("council-grey"), axis="X", sides=10, parent=boom)
    k.cylinder("elbow-pin", G(*elbow), 0.06, 0.38, M("steel"), axis="X", sides=8, parent=boom)
    # Upper boom arm + upper hydraulic ram + hydraulic hose
    pbeam("boom-upper", elbow, tip, 0.18, "yellow", parent=boom)
    pbeam("boom-jib-stripe", (0, 1.55, -0.92), (0, 1.85, -0.56), 0.19, "council-grey", parent=boom)
    pbeam("ram-upper-cyl", (0, 0.80, -1.26), (0, 1.32, -0.98), 0.095, "council-grey", parent=boom, round_=True)
    pbeam("ram-upper-rod", (0, 1.28, -1.00), (0, 1.60, -0.80), 0.055, "steel", parent=boom, round_=True)
    pbeam("hose-lower", (0.14, 0.08, -0.05), (0.14, elbow[1] + 0.08, elbow[2]), 0.032, "ink", parent=boom, round_=True)
    pbeam("hose-upper", (0.13, elbow[1] + 0.08, elbow[2]), (0.13, tip[1] - 0.05, tip[2]), 0.032, "ink", parent=boom, round_=True)

    # `bucket-pivot` empty at tip of upper boom -> fibreglass worker basket
    bucket = k.empty("bucket-pivot", G(*tip), parent=boom)
    bw, bh, bd = 0.88, 1.02, 0.80
    bt = 0.05
    # Steel mounting yoke & levelling hinge
    pbox("bkt-bracket", (0, -0.04, 0.0), (0.28, 0.24, 0.24), "steel", parent=bucket)
    pbeam("bkt-arm", (0, -0.08, 0.0), (0, -0.32, 0.34), 0.09, "council-grey", parent=bucket)
    # Hollow open-top fibreglass basket centred forward of the tip so the arm stays clear behind it
    bz_c = 0.44
    by_bot = -0.36
    pbox("bkt-floor", (0, by_bot, bz_c), (bw, 0.06, bd), "white-paint", parent=bucket)
    pbox("bkt-front", (0, by_bot + bh / 2, bz_c + bd / 2 - bt / 2), (bw, bh, bt), "white-paint", parent=bucket)
    pbox("bkt-back", (0, by_bot + bh / 2, bz_c - bd / 2 + bt / 2), (bw, bh, bt), "white-paint", parent=bucket)
    for sx in (-1, 1):
        pbox(f"bkt-side{sx}", (sx * (bw / 2 - bt / 2), by_bot + bh / 2, bz_c), (bt, bh, bd - 2 * bt), "white-paint", parent=bucket)
    # Yellow top rim guard & caution stripe
    top_y = by_bot + bh
    pbox("bkt-rim-f", (0, top_y + 0.02, bz_c + bd / 2 - bt / 2), (bw + 0.04, 0.06, 0.08), "yellow", parent=bucket)
    pbox("bkt-rim-b", (0, top_y + 0.02, bz_c - bd / 2 + bt / 2), (bw + 0.04, 0.06, 0.08), "yellow", parent=bucket)
    for sx in (-1, 1):
        pbox(f"bkt-rim-s{sx}", (sx * (bw / 2 - bt / 2), top_y + 0.02, bz_c), (0.08, 0.06, bd + 0.04), "yellow", parent=bucket)
    pbox("bkt-stripe", (0, by_bot + bh * 0.72, bz_c + bd / 2 + 0.006), (bw - 0.08, 0.10, 0.01), "sign-yellow", parent=bucket)
    # Control console & red stop button on front rim
    pbox("bkt-ctrl", (0.24, top_y + 0.08, bz_c + bd / 2 - 0.08), (0.20, 0.10, 0.14), "council-grey", parent=bucket)
    pcyl("bkt-stick", (0.20, top_y + 0.13, bz_c + bd / 2 - 0.08), 0.015, 0.10, "ink", sides=6, parent=bucket)
    pcyl("bkt-stop", (0.29, top_y + 0.13, bz_c + bd / 2 - 0.08), 0.022, 0.03, "barrier-red", sides=8, parent=bucket)


# ======================================================================================== 10. crew.builder
def crew_builder():
    """Construction crew builder figure (~1.75 m tall, front +Z): matches town.py's person proportions,
    wearing high-vis vest over work shirt, work trousers, rugged boots, yellow safety hard hat,
    and an empty `hand-r` at the right hand for holding a hammer or plank."""
    skin = "skin-1"
    hair = "hair-brown"
    shirt = "shirt-blue"
    legs = "trouser-grey"

    # Sturdy work boots (dark leather upper + thick rubber sole) & trousers
    for s in (-1, 1):
        gbox(f"boot-sole{s}", (s * 0.10, 0.022, 0.04), (0.145, 0.044, 0.29), "shoe", bevel=0.01)
        gbox(f"boot{s}", (s * 0.10, 0.075, 0.03), (0.135, 0.095, 0.26), "wood-dark", bevel=0.02)
        gcyl(f"shin{s}", (s * 0.10, 0.11, 0), 0.068, 0.41, legs, sides=6, r2=0.076)
        gbox(f"knee-pad{s}", (s * 0.10, 0.46, 0.072), (0.09, 0.12, 0.025), "council-grey", bevel=0.008)
        gcyl(f"thigh{s}", (s * 0.10, 0.50, 0), 0.082, 0.42, legs, sides=6, r2=0.092)
    gbox("hips", (0, 0.94, 0), (0.37, 0.16, 0.23), legs, bevel=0.03)

    # Tool belt with pouches & buckle around the waist
    gbox("belt", (0, 1.00, 0), (0.39, 0.055, 0.25), "wood", bevel=0.01)
    gbox("buckle", (0, 1.00, 0.13), (0.065, 0.06, 0.02), "steel")
    gbox("pouch-l", (0.21, 0.95, 0.02), (0.07, 0.14, 0.12), "wood-dark", bevel=0.015)
    gbox("pouch-r", (-0.21, 0.96, -0.02), (0.06, 0.11, 0.10), "wood-dark", bevel=0.015)

    # Torso in high-vis vest over blue shirt collar/sleeves
    k.cone("torso", G(0, 1.24, 0), 0.195, 0.235, 0.48, M("hi-vis-vest"), sides=8)
    o = bpy.context.active_object
    o.scale = (1.0, 0.63, 1.0)
    # Shirt collar V-neck peeking at top of vest
    gbox("shirt-neck", (0, 1.44, 0.06), (0.14, 0.08, 0.12), shirt)
    # High-vis reflective silver strips (snug against tapered vest sides)
    for y_band, bw_r in ((1.12, 0.30), (1.28, 0.32)):
        gbox(f"refl-f{y_band:.2f}", (0, y_band, 0.124), (bw_r, 0.040, 0.018), "label")
        gbox(f"refl-b{y_band:.2f}", (0, y_band, -0.124), (bw_r, 0.040, 0.018), "label")
    for sx in (-0.09, 0.09):
        gbox(f"refl-vf{sx}", (sx, 1.37, 0.122), (0.038, 0.21, 0.018), "label")
        gbox(f"refl-vb{sx}", (sx, 1.37, -0.122), (0.038, 0.21, 0.018), "label")

    # Neck
    gcyl("neck", (0, 1.47, 0), 0.05, 0.07, skin, sides=6)

    # Arms: left (+X, s=+1) relaxed at side; right (-X, s=-1) bent forward holding tool
    for s in (-1, 1):
        sh = (s * 0.25, 1.45, 0.0)
        el = (s * 0.27, 1.16, 0.02)
        wr = (-0.21, 1.05, 0.25) if s == -1 else (0.29, 0.90, 0.05)
        pbeam(f"upper{s}", sh, el, 0.11, shirt, round_=True)
        pbeam(f"fore{s}", el, wr, 0.095, shirt, round_=True)
        gbox(f"hand{s}", (wr[0], wr[1], wr[2] + 0.03), (0.072, 0.09, 0.082), skin, bevel=0.02)

    # Empty `hand-r` at right hand (-X, bent forward) for attaching hammer or plank
    k.empty("hand-r", G(-0.21, 1.05, 0.29))

    # Head: face, nose, ears, eyes, mouth, short hair under hard hat
    gbox("head", (0, 1.62, 0), (0.20, 0.24, 0.22), skin, bevel=0.05)
    gbox("nose", (0, 1.60, 0.12), (0.04, 0.055, 0.04), skin)
    for s in (-1, 1):
        gbox(f"ear{s}", (s * 0.105, 1.61, 0), (0.025, 0.055, 0.048), skin)
        gbox(f"eye{s}", (s * 0.05, 1.65, 0.111), (0.03, 0.02, 0.01), "ink")
    gbox("mouth", (0, 1.55, 0.111), (0.06, 0.012, 0.01), "skin-2")
    gbox("hair-back", (0, 1.63, -0.098), (0.20, 0.13, 0.045), hair)
    for sx in (-1, 1):
        gbox(f"hair-side{sx}", (sx * 0.098, 1.66, -0.03), (0.028, 0.08, 0.14), hair)

    # Yellow safety hard hat (dome, wrap-around brim, front peak, central crest ridge; total height ~1.79 m)
    gcyl("hat-dome", (0, 1.69, 0.0), 0.132, 0.095, "sign-yellow", sides=10, r2=0.095)
    gcyl("hat-top", (0, 1.775, 0.0), 0.095, 0.025, "sign-yellow", sides=10, r2=0.04)
    gcyl("hat-brim", (0, 1.69, 0.0), 0.155, 0.022, "sign-yellow", sides=12)
    gbox("hat-peak", (0, 1.698, 0.145), (0.18, 0.020, 0.10), "sign-yellow", bevel=0.005)
    gbox("hat-ridge", (0, 1.775, 0.0), (0.042, 0.055, 0.21), "sign-yellow", bevel=0.008)


# ======================================================================================== registry
PROPS = {
    "plot.pegs": (plot_pegs, "Pegged building plot",
                  "8 x 7 m building plot marked out with four corner stakes, L-shaped batter boards, taut orange and white builder's string, and a plot-number stake.",
                  "ground, centre of footprint; front +Z", False),
    "plot.footings": (plot_footings, "Concrete footings and slab",
                      "8 x 7 m house foundation: excavated earth strip, poured concrete slab with dwarf-brick footing courses, stacked brick pallet and builder's sand pile.",
                      "ground, centre of footprint; front +Z", False),
    "plot.frame": (plot_frame, "Timber house frame",
                   "8 x 7 m timber house frame (~5.5 m tall): concrete slab base, wall stud frames with doorway and window openings, and pitched wooden roof trusses.",
                   "ground, centre of footprint; front +Z", False),
    "plot.scaffold": (plot_scaffold, "House scaffolding",
                      "9.2 x 8.2 m galvanised steel scaffolding surround leaving a clear interior for a house (~5.2 m tall): standards, ledgers, cross-braces, two plank levels, toe boards and access ladder.",
                      "ground, centre of surround; front +Z", False),
    "plot.for-sale": (plot_for_sale, "FOR SALE board",
                      "2.1 m estate-agent timber post with angled double-sided sign board, blue header and red FOR SALE lettering.",
                      "ground, centre; front +Z", False),
    "plot.sold": (plot_sold, "SOLD board",
                  "2.1 m estate-agent board matching plot.for-sale with a diagonal red and yellow SOLD slip across both faces.",
                  "ground, centre; front +Z", False),
    "crew.mixer": (crew_mixer, "Portable cement mixer",
                   "1.3 m portable site cement mixer: steel A-frame with two rubber wheels, engine box, tilt wheel, and separate orange conical mixing drum under drum-pivot.",
                   "ground, centre; front +Z", False),
    "crew.removal-van": (crew_removal_van, "Removal lorry",
                         "Boxy 1980s Luton removal van (5.8 x 2.3 x 3.1 m): cab with windscreen and headlamps, over-cab Luton box, separate rear tailgate under tailgate-pivot, and stacked cardboard moving boxes inside.",
                         "ground, centre; front +Z", False),
    "crew.cherry-picker": (crew_cherry_picker, "Cherry picker van",
                           "5.2 m council street-lamp utility flatbed truck in yellow and grey with cab roof amber beacon, stabiliser outriggers, turntable, boom-pivot arm and bucket-pivot fibreglass worker basket.",
                           "ground, centre; front +Z", False),
    "crew.builder": (crew_builder, "Builder",
                     "1.75 m construction crew builder in town.py proportions: high-vis vest with reflective strips, work trousers, tool belt, boots, yellow hard hat, and hand-r empty.",
                     "feet, centre; front +Z", False),
}


if __name__ == "__main__":
    t.PROPS.clear()
    t.PROPS.update(PROPS)
    argv = k.args()
    no_briefs = False
    meta_path = None
    want = []
    idx = 0
    while idx < len(argv):
        if argv[idx] == "--no-briefs":
            no_briefs = True
            idx += 1
        elif argv[idx] == "--meta" and idx + 1 < len(argv):
            meta_path = argv[idx + 1]
            idx += 2
        else:
            want.append(argv[idx])
            idx += 1
    want = want or ["all"]
    ids = list(PROPS) if want == ["all"] else [i for w in want for i in PROPS if i == w or (w.endswith("*") and i.startswith(w[:-1]))]
    results = [t.build(pid) for pid in ids]
    for r in results:
        print(f"BUILT {r['id']}: {r['tris']} tris, size {r['size']}")
    if meta_path:
        os.makedirs(os.path.dirname(os.path.abspath(meta_path)), exist_ok=True)
        with open(meta_path, "w", encoding="utf-8") as f:
            json.dump({"props": results, "new_surfaces": NEW_SURFACES}, f, indent=1, ensure_ascii=False)
            f.write("\n")
        print(f"META -> {meta_path}")
    if not no_briefs:
        t.update_briefs(results)
    print(f"GROW OK {len(results)} props")
