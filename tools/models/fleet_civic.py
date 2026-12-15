"""Pack 5: Specialist Fleet Vehicles & Iconic Small-Town Civic Buildings (WORLD-PACK2).

    blender -b --factory-startup --python tools/models/fleet_civic.py -- all

Godot coordinates via town.py's G()/gbox (x right, y up, front faces +Z).
"""
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, S, M, gable_roof, framed_window, label  # noqa: E402


def gbox(name, c, s, colour, bevel=0.0, rot_x=0.0, rot_y=0.0, rot_z=0.0):
    o = k.box(name, G(*c), S(*s), M(colour), bevel=bevel)
    if rot_x or rot_y or rot_z:
        o.rotation_euler = (rot_x, -rot_z, rot_y)
    return o


def gcyl(name, base, r, h, colour, sides=10, r2=None, rot_x=0.0, rot_y=0.0, rot_z=0.0):
    x, y, z = base
    cy = y if (rot_x or rot_z) else y + h / 2
    o = k.cylinder(name, G(x, cy, z), r, h, M(colour), sides=sides) if r2 is None else k.cone(name, G(x, cy, z), r, r2, h, M(colour), sides=sides)
    if rot_x or rot_y or rot_z:
        o.rotation_euler = (rot_x, -rot_z, rot_y)
    return o


def tube(name, p0, p1, radius, col, sides=8):
    dx, dy, dz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    if length < 1e-4:
        return None
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=length, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    va, vb = Vector(G(*p0)), Vector(G(*p1))
    v = (vb - va).normalized()
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(v)
    o.location = (va + vb) / 2
    o.data.materials.append(M(col))
    for p in o.data.polygons:
        p.use_smooth = False
    return o


k.PALETTE.update({
    "fc-brick": (0.64, 0.30, 0.22),
    "fc-cream": (0.95, 0.92, 0.84),
    "fc-slate": (0.26, 0.29, 0.33),
    "fc-stone": (0.66, 0.64, 0.58),
    "fc-stone-dk": (0.46, 0.45, 0.42),
    "fc-red": (0.78, 0.16, 0.14),
    "fc-burgundy": (0.52, 0.12, 0.16),
    "fc-gold": (0.94, 0.76, 0.22),
    "fc-teal": (0.12, 0.44, 0.48),
    "fc-amber": (0.95, 0.64, 0.14),
    "fc-olive": (0.28, 0.38, 0.24),
    "fc-sea-blue": (0.20, 0.48, 0.72),
    "fc-sky": (0.50, 0.76, 0.90),
    "fc-coral": (0.92, 0.50, 0.46),
    "fc-butter": (0.96, 0.86, 0.42),
    "fc-white": (0.96, 0.96, 0.94),
    "fc-chrome": (0.78, 0.80, 0.82),
    "fc-iron": (0.16, 0.17, 0.18),
    "fc-wood": (0.58, 0.40, 0.24),
    "fc-wicker": (0.76, 0.62, 0.38),
    "fc-orange": (0.94, 0.42, 0.10),
})


def landmark_garage():
    """Alf's Corner Garage & MOT Bay: 10 x 7 x 4.2 m brick workshop with open service bay & hydraulic lift."""
    w, d, h = 10.0, 7.0, 4.2
    gbox("plinth", (0, 0.08, 0), (w + 0.3, 0.16, d + 0.3), "fc-stone-dk")
    gbox("floor", (0, 0.12, 0), (w - 0.1, 0.08, d - 0.1), "fc-stone")
    # Hollow walls with wide open bay on left + office window on right
    gbox("back", (0, h / 2 + 0.12, -d / 2 + 0.14), (w, h, 0.28), "fc-brick")
    for s in (-1, 1):
        gbox(f"side{s}", (s * (w / 2 - 0.14), h / 2 + 0.12, 0), (0.28, h, d - 0.5), "fc-brick")
    # Front wall: open bay from x=-4.2..-0.4, office wall x=-0.4..+5.0
    gbox("front-l", (-4.6, h / 2 + 0.12, d / 2 - 0.14), (0.8, h, 0.28), "fc-brick")
    gbox("front-top", (-2.3, h - 0.38, d / 2 - 0.14), (3.8, 1.0, 0.28), "fc-brick")
    gbox("front-r", (2.3, h / 2 + 0.12, d / 2 - 0.14), (5.4, h, 0.28), "fc-brick")
    # Rolled-up corrugated shutter at top of bay opening
    gbox("shutter", (-2.3, 3.22, d / 2 - 0.02), (3.7, 0.42, 0.18), "fc-chrome")
    # Office door & big parts window
    gbox("office-door", (0.75, 1.18, d / 2 + 0.02), (1.05, 2.1, 0.08), "fc-red")
    framed_window("office-win", 3.1, 1.85, d / 2 + 0.02, 2.4, 1.4, out=1, frame="fc-cream", glass="glass")
    # Fascia banner + roof
    gbox("fascia", (0, h + 0.02, d / 2 + 0.08), (w + 0.1, 0.72, 0.12), "fc-red")
    gbox("fascia-trim", (0, h - 0.34, d / 2 + 0.10), (w + 0.16, 0.08, 0.14), "fc-gold")
    label("sign", "ALF'S GARAGE & MOT", (0, h + 0.02, d / 2 + 0.16), 0.38, "fc-white")
    gable_roof("roof", 0, 0, h + 0.38, w + 0.4, d + 0.5, 1.15, "fc-slate", end_colour="fc-brick", thick=0.12, wall_w=w, wall_d=d)

    # Inside service bay: twin-post red hydraulic car lift & workbench
    for sx in (-3.55, -1.05):
        gbox(f"lift{sx}", (sx, 1.48, -0.4), (0.18, 2.75, 0.22), "fc-red")
        gbox(f"arm{sx}", (sx + (0.45 if sx < -2 else -0.45), 0.72, -0.4), (0.85, 0.10, 0.14), "fc-amber")
    # Outside forecourt props: blue & red oil drums + stacked black tyres
    gcyl("drum1", (4.2, 0.16, d / 2 + 0.65), 0.30, 0.88, "fc-sea-blue", 12)
    gcyl("drum2", (3.5, 0.16, d / 2 + 0.75), 0.30, 0.88, "fc-red", 12)
    for i in range(3):
        gcyl(f"tyre{i}", (-4.6, 0.16 + i * 0.24, d / 2 + 0.65), 0.36, 0.22, "van-tyre", 12)


def landmark_chippy():
    """The Golden Cod Fish & Chips shopfront with coastal blue dado, striped awning & fryer flue."""
    w, d, h = 7.5, 6.0, 3.85
    gbox("plinth", (0, 0.08, 0), (w + 0.2, 0.16, d + 0.2), "fc-stone-dk")
    gbox("body", (0, h / 2 + 0.16, 0), (w, h, d), "fc-cream")
    gbox("dado", (0, 0.66, d / 2 + 0.03), (w + 0.04, 1.0, 0.08), "fc-sea-blue")
    gable_roof("roof", 0, 0, h + 0.16, w + 0.4, d + 0.5, 1.35, "fc-slate", end_colour="fc-cream", thick=0.12, wall_w=w, wall_d=d)
    # Stainless steel fryer chimney stack
    gcyl("flue", (2.5, h + 0.6, -1.6), 0.22, 2.2, "fc-chrome", 10)
    gcyl("flue-cap", (2.5, h + 2.8, -1.6), 0.34, 0.16, "fc-chrome", 10, r2=0.05)
    # Fascia sign & blue-and-cream striped awning
    gbox("fascia", (0, h - 0.30, d / 2 + 0.09), (w - 0.2, 0.66, 0.10), "fc-sea-blue")
    gbox("fascia-gold", (0, h - 0.64, d / 2 + 0.11), (w - 0.16, 0.07, 0.12), "fc-gold")
    label("sign", "THE GOLDEN COD", (0, h - 0.30, d / 2 + 0.15), 0.34, "fc-gold")
    for i in range(8):
        ax = -2.55 + i * 0.73
        col = "fc-sea-blue" if i % 2 == 0 else "fc-white"
        gbox(f"awn{i}", (ax, 2.66, d / 2 + 0.52), (0.73, 0.08, 1.02), col, rot_x=math.radians(15))
    gbox("door", (-2.1, 1.20, d / 2 + 0.04), (1.1, 2.15, 0.08), "fc-sea-blue")
    framed_window("win", 1.1, 1.65, d / 2 + 0.04, 3.4, 1.45, out=1, frame="fc-cream", glass="glass")
    # Sidewalk menu board
    gbox("menu", (-3.2, 0.55, d / 2 + 0.68), (0.62, 0.92, 0.06), "fc-iron", rot_x=math.radians(-10))
    label("menu-t", "FISH & CHIPS", (-3.2, 0.68, d / 2 + 0.72), 0.08, "fc-gold")


def landmark_cinema():
    """The Rex 1980s Art-Deco Small-Town Cinema with lit marquee, ticket booth & poster cases."""
    w, d, h = 12.0, 9.0, 6.2
    gbox("plinth", (0, 0.14, 0), (w + 0.4, 0.28, d + 0.4), "fc-stone-dk")
    gbox("body", (0, h / 2 + 0.28, 0), (w, h, d), "fc-cream")
    # Art-Deco stepped front parapet & burgundy pilasters
    gbox("parapet-mid", (0, h + 0.85, d / 2 - 0.22), (5.8, 1.25, 0.45), "fc-cream")
    gbox("parapet-top", (0, h + 1.62, d / 2 - 0.22), (3.4, 0.55, 0.45), "fc-burgundy")
    label("rex-top", "THE REX", (0, h + 0.90, d / 2 + 0.04), 0.56, "fc-burgundy")
    for px in (-5.5, -3.2, 3.2, 5.5):
        gbox(f"pil{px}", (px, h / 2 + 0.28, d / 2 + 0.06), (0.48, h, 0.18), "fc-burgundy")
    # Glowing cantilever marquee canopy jutting over pavement
    gbox("marq-box", (0, 3.65, d / 2 + 1.05), (7.6, 1.12, 2.1), "fc-burgundy")
    gbox("marq-face", (0, 3.65, d / 2 + 2.11), (7.2, 0.86, 0.06), "fc-white")
    gbox("marq-top", (0, 4.24, d / 2 + 1.05), (7.8, 0.10, 2.25), "fc-gold")
    gbox("marq-bot", (0, 3.06, d / 2 + 1.05), (7.8, 0.10, 2.25), "fc-gold")
    label("marq-t1", "NOW SHOWING", (0, 3.86, d / 2 + 2.16), 0.22, "fc-red")
    label("marq-t2", "ELECTRIC DREAMS", (0, 3.46, d / 2 + 2.16), 0.28, "fc-iron")
    # Red carpet entrance + central glass ticket booth + twin movie poster cases
    gbox("carpet", (0, 0.18, d / 2 + 1.1), (3.6, 0.04, 2.2), "fc-red")
    gbox("booth-lo", (0, 0.68, d / 2 + 0.55), (1.2, 1.12, 1.1), "fc-burgundy")
    gbox("booth-gl", (0, 1.65, d / 2 + 0.55), (1.12, 0.92, 1.02), "glass")
    for sx, pcol in ((-4.35, "fc-sea-blue"), (4.35, "fc-amber")):
        gbox(f"case{sx}", (sx, 1.75, d / 2 + 0.08), (1.35, 1.95, 0.12), "fc-gold")
        gbox(f"poster{sx}", (sx, 1.75, d / 2 + 0.15), (1.12, 1.72, 0.03), pcol)
    gbox("roof", (0, h + 0.36, -0.2), (w + 0.2, 0.24, d - 0.1), "fc-slate")


def landmark_library():
    """Carnegie Red-Brick Village Library with stone archway, tall windows & book-return box."""
    w, d, h = 10.0, 7.0, 4.6
    gbox("plinth", (0, 0.20, 0), (w + 0.4, 0.40, d + 0.4), "fc-stone")
    gbox("body", (0, h / 2 + 0.40, 0), (w, h, d), "fc-brick")
    gbox("cornice", (0, h + 0.42, 0), (w + 0.34, 0.26, d + 0.34), "fc-cream")
    gable_roof("roof", 0, 0, h + 0.55, w + 0.4, d + 0.5, 1.65, "fc-slate", end_colour="fc-brick", thick=0.14, wall_w=w, wall_d=d)
    # Stone entry steps + carved surround + oak door
    gbox("step1", (0, 0.12, d / 2 + 0.85), (3.4, 0.24, 1.2), "fc-stone")
    gbox("step2", (0, 0.30, d / 2 + 0.55), (3.0, 0.18, 0.8), "fc-cream")
    gbox("portal", (0, 1.85, d / 2 + 0.08), (2.4, 2.95, 0.22), "fc-cream")
    gbox("door", (0, 1.55, d / 2 + 0.16), (1.45, 2.25, 0.10), "fc-wood")
    gbox("lintel", (0, 3.55, d / 2 + 0.12), (3.2, 0.46, 0.20), "fc-cream")
    label("lib-txt", "PUBLIC LIBRARY", (0, 3.55, d / 2 + 0.24), 0.24, "fc-slate")
    for wx in (-3.3, 3.3):
        framed_window(f"win{wx}", wx, 2.35, d / 2 + 0.03, 1.8, 2.05, out=1, frame="fc-cream", glass="glass")
    # Blue metal book-return drop box beside steps
    gbox("drop-box", (2.2, 0.65, d / 2 + 0.72), (0.62, 1.15, 0.56), "fc-sea-blue")
    gbox("drop-slot", (2.2, 0.98, d / 2 + 1.02), (0.42, 0.09, 0.06), "fc-iron")


def landmark_fete_tent():
    """Festive Red-and-Cream Striped Village Fete Marquee Tent with cake tables & flags."""
    w, d, h = 6.8, 4.8, 2.35
    for sx in (-w / 2 + 0.1, 0, w / 2 - 0.1):
        for sz in (-d / 2 + 0.1, d / 2 - 0.1):
            tube(f"pole{sx}{sz}", (sx, 0.0, sz), (sx, h, sz), 0.045, "fc-wood")
    # Pitched striped marquee roof
    for i in range(8):
        x0 = -w / 2 + (i + 0.5) * (w / 8)
        col = "fc-red" if i % 2 == 0 else "fc-cream"
        gbox(f"rl{i}", (x0, h + 0.62, -d / 4), (w / 8 + 0.01, 0.07, d / 2 + 0.45), col, rot_x=math.radians(-26))
        gbox(f"rr{i}", (x0, h + 0.62, d / 4), (w / 8 + 0.01, 0.07, d / 2 + 0.45), col, rot_x=math.radians(26))
    for sx in (-2.0, 2.0):
        tube(f"fin{sx}", (sx, h + 1.15, 0), (sx, h + 1.85, 0), 0.03, "fc-gold")
        gbox(f"pen{sx}", (sx + 0.35, h + 1.65, 0), (0.68, 0.28, 0.03), "fc-teal" if sx < 0 else "fc-gold")
    # Trestle tables with white cloth & colourful village cakes/jars inside
    for sx in (-1.65, 1.65):
        gbox(f"tbl{sx}", (sx, 0.44, -0.4), (2.2, 0.82, 0.95), "fc-white")
        gbox(f"cake1_{sx}", (sx - 0.5, 0.94, -0.4), (0.36, 0.20, 0.36), "fc-coral")
        gbox(f"cake2_{sx}", (sx + 0.4, 0.96, -0.4), (0.32, 0.24, 0.32), "fc-butter")


def vehicle_hill_rig():
    """4x4 Off-Road Telco Hill Rig (Defender-style truck with mud tyres, bullbar, roof rack & spare wheel)."""
    w, l = 1.86, 4.35
    # Chunky oversized mud tyres
    for sz in (-1.30, 1.32):
        for sx in (-w / 2 + 0.02, w / 2 - 0.02):
            gcyl(f"w{sx}{sz}", (sx, 0.46, sz), 0.46, 0.30, "van-tyre", 14, rot_z=math.pi / 2)
            gcyl(f"h{sx}{sz}", (sx + (0.05 if sx > 0 else -0.05), 0.46, sz), 0.22, 0.24, "fc-cream", 10, rot_z=math.pi / 2)
    gbox("chassis", (0, 0.54, 0), (w - 0.2, 0.24, l - 0.2), "fc-iron")
    gbox("body-lo", (0, 1.06, -0.25), (w, 0.86, l - 0.5), "fc-olive")
    gbox("bonnet", (0, 1.12, 1.48), (w - 0.16, 0.56, 1.18), "fc-olive")
    gbox("cab-top", (0, 1.84, -0.35), (w - 0.08, 0.78, 3.15), "fc-cream")
    gbox("windscreen", (0, 1.76, 1.24), (w - 0.24, 0.60, 0.06), "glass", rot_x=math.radians(-10))
    for sx in (-1, 1):
        gbox(f"swin{sx}", (sx * (w / 2 - 0.02), 1.80, -0.25), (0.04, 0.54, 2.2), "glass")
        gbox(f"stripe{sx}", (sx * (w / 2 + 0.01), 1.18, -0.4), (0.02, 0.14, 2.6), "fc-amber")
    # Heavy front bullbar + amber spotlights + roof rack + rear spare tyre
    gbox("bullbar", (0, 0.92, l / 2 + 0.06), (w - 0.2, 0.52, 0.12), "fc-iron")
    for sx in (-0.42, 0.42):
        gcyl(f"spot{sx}", (sx, 1.08, l / 2 + 0.14), 0.11, 0.08, "fc-amber", 10, rot_x=math.pi / 2)
    gbox("rack", (0, 2.34, -0.35), (w - 0.18, 0.14, 2.75), "fc-iron")
    gcyl("spare", (0, 1.22, -l / 2 + 0.10), 0.42, 0.24, "van-tyre", 12, rot_x=math.pi / 2)


def vehicle_bucket_truck():
    """TELO Cherry-Picker Bucket Truck with articulated hydraulic boom and insulated fibreglass bucket."""
    w, l = 2.10, 5.4
    for sz in (-1.65, 1.65):
        for sx in (-w / 2 + 0.04, w / 2 - 0.04):
            gcyl(f"w{sx}{sz}", (sx, 0.45, sz), 0.45, 0.28, "van-tyre", 14, rot_z=math.pi / 2)
            gcyl(f"h{sx}{sz}", (sx + (0.04 if sx > 0 else -0.04), 0.45, sz), 0.22, 0.24, "fc-chrome", 10, rot_z=math.pi / 2)
    gbox("chassis", (0, 0.54, 0), (w - 0.18, 0.24, l - 0.2), "fc-iron")
    gbox("cab", (0, 1.52, 1.72), (w, 1.68, 1.75), "fc-teal")
    gbox("cab-win", (0, 1.78, 2.60), (w - 0.22, 0.78, 0.05), "glass")
    gbox("cab-stripe", (0, 1.15, 1.72), (w + 0.03, 0.22, 1.78), "fc-amber")
    gcyl("beacon", (0, 2.38, 1.85), 0.11, 0.18, "fc-amber", 10)
    # Rear utility tool body + hydraulic pedestal + stowed articulated boom + white operator bucket
    gbox("bed", (0, 1.12, -0.92), (w, 0.96, 3.35), "fc-teal")
    gbox("bed-trim", (0, 1.12, -0.92), (w + 0.03, 0.18, 3.38), "fc-amber")
    gcyl("turret", (0, 1.60, -1.65), 0.36, 0.75, "fc-iron", 10)
    tube("boom-lo", (0, 2.25, -1.65), (0, 3.45, 0.45), 0.14, "fc-amber", 8)
    tube("boom-hi", (0, 3.45, 0.45), (0, 2.95, -2.35), 0.11, "fc-white", 8)
    gbox("bucket", (0, 2.95, -2.75), (0.95, 1.05, 0.92), "fc-white")
    gbox("bucket-rim", (0, 3.48, -2.75), (1.00, 0.08, 0.98), "fc-amber")


def vehicle_work_boat():
    """TELO 6.2 m Harbour Motor Launch with enclosed wheelhouse, radar arch, life-ring & outboard."""
    gbox("hull-mid", (0, 0.44, -0.35), (2.25, 0.84, 4.1), "fc-teal")
    gbox("hull-stripe", (0, 0.72, -0.35), (2.30, 0.16, 4.15), "fc-amber")
    gbox("bow1", (0, 0.46, 2.15), (1.65, 0.80, 0.95), "fc-teal")
    gbox("bow2", (0, 0.48, 2.85), (0.82, 0.76, 0.65), "fc-teal")
    gbox("deck", (0, 0.88, -0.25), (2.10, 0.08, 4.5), "fc-white")
    # Enclosed wheelhouse cabin
    gbox("cabin", (0, 1.56, 0.45), (1.68, 1.28, 1.95), "fc-white")
    gbox("cab-win-f", (0, 1.76, 1.44), (1.42, 0.58, 0.05), "glass")
    for sx in (-0.85, 0.85):
        gbox(f"cab-win{sx}", (sx, 1.76, 0.45), (0.04, 0.54, 1.35), "glass")
    gbox("cab-roof", (0, 2.24, 0.45), (1.82, 0.10, 2.12), "fc-teal")
    # Radar mast + stern outboard motor + orange life-ring
    tube("mast", (0, 2.28, 0.25), (0, 3.15, 0.25), 0.04, "fc-chrome")
    gbox("radar", (0, 3.05, 0.25), (0.68, 0.14, 0.18), "fc-white")
    gbox("outboard", (0, 0.85, -2.55), (0.48, 0.78, 0.42), "fc-slate")
    gcyl("lifering", (0.88, 1.42, -0.15), 0.26, 0.09, "fc-orange", 10, rot_z=math.pi / 2)


def landmark_boathouse():
    """Weathered Coastal Blue-and-White Timber Boathouse with double boat doors & slipway."""
    w, d, h = 6.2, 8.2, 3.6
    gbox("plinth", (0, 0.15, 0), (w + 0.3, 0.30, d + 0.3), "fc-stone-dk")
    gbox("body", (0, h / 2 + 0.30, 0), (w, h, d), "fc-sea-blue")
    gbox("trim-b", (0, 0.46, 0), (w + 0.08, 0.32, d + 0.08), "fc-white")
    gable_roof("roof", 0, 0, h + 0.30, w + 0.5, d + 0.6, 1.55, "fc-slate", end_colour="fc-white", thick=0.12, wall_w=w, wall_d=d)
    # Wide twin boathouse doors facing +Z + timber slipway ramp
    gbox("door-l", (-1.15, 1.65, d / 2 + 0.04), (2.1, 2.75, 0.10), "fc-white")
    gbox("door-r", (1.15, 1.65, d / 2 + 0.04), (2.1, 2.75, 0.10), "fc-white")
    gbox("slipway", (0, 0.12, d / 2 + 2.4), (4.4, 0.12, 4.8), "fc-wood", rot_x=math.radians(5))
    gcyl("buoy", (-2.6, 1.8, d / 2 + 0.12), 0.28, 0.10, "fc-orange", 10, rot_x=math.pi / 2)


def landmark_beach_huts():
    """Trio of Pastel Striped Seaside Beach Huts (coral, sky-blue, butter-yellow) with deck chairs."""
    cols = ("fc-coral", "fc-sky", "fc-butter")
    for i, col in enumerate(cols):
        ox = -2.6 + i * 2.6
        gbox(f"deck{i}", (ox, 0.12, 0.25), (2.2, 0.24, 2.6), "fc-wood")
        gbox(f"hut{i}", (ox, 1.22, -0.15), (2.1, 2.0, 2.0), col)
        gbox(f"door{i}", (ox, 1.12, 0.87), (0.85, 1.75, 0.06), "fc-white")
        gbox(f"rl{i}", (ox - 0.58, 2.48, -0.15), (1.35, 0.08, 2.35), "fc-white", rot_z=math.radians(28))
        gbox(f"rr{i}", (ox + 0.58, 2.48, -0.15), (1.35, 0.08, 2.35), "fc-white", rot_z=math.radians(-28))
        # Deck chair out front
        gbox(f"chair{i}", (ox + 0.45, 0.44, 1.25), (0.58, 0.05, 0.78), col, rot_x=math.radians(-28))


def prop_bunting_arch():
    """Overhead Festive Village Bunting String between twin painted timber poles (6.4 m span)."""
    span = 6.4
    for sx in (-span / 2, span / 2):
        gcyl(f"pole{sx}", (sx, 0.0, 0), 0.075, 3.85, "fc-white", 8)
        gcyl(f"cap{sx}", (sx, 3.85, 0), 0.10, 0.12, "fc-gold", 8)
    flag_cols = ("fc-red", "fc-gold", "fc-teal", "fc-coral", "fc-white")
    n = 11
    prev = (-span / 2, 3.72, 0)
    for i in range(n + 1):
        u = i / n
        x = -span / 2 + u * span
        sag = 0.65 * 4 * u * (1 - u)
        y = 3.72 - sag
        if i > 0:
            tube(f"cord{i}", prev, (x, y, 0), 0.014, "fc-iron", 5)
            mx, my = (prev[0] + x) / 2, (prev[1] + y) / 2 - 0.18
            gbox(f"flag{i}", (mx, my, 0), (0.34, 0.34, 0.025), flag_cols[i % len(flag_cols)], rot_z=math.radians(45))
        prev = (x, y, 0)


def prop_park_gate():
    """Wrought-Iron Town Park Entrance Archway Gate between brick piers ('TOWN PARK')."""
    for sx in (-2.0, 2.0):
        gbox(f"pier{sx}", (sx, 1.15, 0), (0.68, 2.30, 0.68), "fc-brick")
        gbox(f"cap{sx}", (sx, 2.36, 0), (0.80, 0.14, 0.80), "fc-cream")
        gcyl(f"lamp{sx}", (sx, 2.45, 0), 0.16, 0.32, "fc-amber", 8)
        # Half-open wrought-iron gate leaf
        gbox(f"leaf{sx}", (sx * 0.65, 0.95, 0.45), (0.95, 1.55, 0.06), "fc-iron", rot_y=math.radians(sx * -28))
    # Arched iron sign header spanning piers
    gbox("arch", (0, 3.05, 0), (4.2, 0.48, 0.10), "fc-iron")
    gbox("arch-board", (0, 3.05, 0.06), (3.4, 0.34, 0.04), "fc-teal")
    label("park-txt", "TOWN PARK", (0, 3.05, 0.10), 0.24, "fc-gold")
    for sx in (-1.95, 1.95):
        tube(f"post{sx}", (sx, 2.40, 0), (sx, 3.15, 0), 0.045, "fc-iron")


def prop_crab_pots():
    """Harbour Stack of Wicker Crab Pots, Coiled Mooring Rope, and Painted Fish Crates."""
    for i, (px, py, pz) in enumerate(((-0.55, 0.24, 0.1), (0.28, 0.24, -0.1), (-0.12, 0.72, 0.0))):
        gbox(f"pot{i}", (px, py, pz), (0.76, 0.46, 0.56), "fc-wicker", rot_y=i * 0.28)
        gbox(f"pot-rim{i}", (px, py + 0.22, pz), (0.78, 0.05, 0.58), "fc-wood", rot_y=i * 0.28)
    gcyl("rope1", (0.95, 0.0, 0.35), 0.32, 0.18, "fc-wicker", 12)
    gcyl("rope2", (0.95, 0.18, 0.35), 0.26, 0.12, "fc-wicker", 12)
    gbox("fishbox", (-0.95, 0.18, -0.48), (0.72, 0.36, 0.48), "fc-sea-blue", rot_y=0.2)


def prop_buoy_bell():
    """Floating Red-and-White Steel Channel Bell Buoy with lattice cage and amber navigation beacon."""
    gcyl("float-b", (0, -0.45, 0), 1.05, 0.85, "fc-red", 12)
    gcyl("float-t", (0, 0.40, 0), 1.12, 0.32, "fc-white", 12)
    for i in range(4):
        ang = i * math.pi / 2
        x0, z0 = math.cos(ang) * 0.72, math.sin(ang) * 0.72
        x1, z1 = math.cos(ang) * 0.28, math.sin(ang) * 0.28
        tube(f"strut{i}", (x0, 0.70, z0), (x1, 2.55, z1), 0.045, "fc-red", 6)
    gcyl("bell", (0, 1.45, 0), 0.26, 0.34, "fc-gold", 10, r2=0.10)
    gcyl("top-cap", (0, 2.52, 0), 0.36, 0.14, "fc-white", 10)
    gcyl("beacon", (0, 2.66, 0), 0.18, 0.32, "fc-amber", 10)


PROPS = {
    "landmark.garage": (landmark_garage, "Alf's Corner Garage & MOT Bay", "Brick 1980s corner service garage with open bay door, red hydraulic car lift, oil drums, and tyre stack.", "ground, bottom centre; front +Z", False),
    "landmark.chippy": (landmark_chippy, "The Golden Cod Fish & Chips", "Coastal blue-and-cream fish & chip shop with striped awning, steel fryer flue, and sidewalk menu board.", "ground, bottom centre; front +Z", False),
    "landmark.cinema": (landmark_cinema, "The Rex Art-Deco Cinema", "1980s cream-and-burgundy Art-Deco cinema with glowing ELECTRIC DREAMS marquee, ticket booth, and movie poster cases.", "ground, bottom centre; front +Z", False),
    "landmark.library": (landmark_library, "Carnegie Public Library", "Red-brick small-town library with carved stone entrance, tall reading-room windows, and blue book-return box.", "ground, bottom centre; front +Z", False),
    "landmark.fete-tent": (landmark_fete_tent, "Village Fete Striped Marquee", "Red-and-cream striped village fete pavilion tent with cake trestle tables and pennant flags.", "ground, bottom centre; front +Z", False),
    "vehicle.hill-rig": (vehicle_hill_rig, "4x4 Telco Hill Rig", "Olive-and-cream heavy-duty 4x4 off-road truck with chunky mud tyres, front bullbar, spotlights, roof rack, and spare tyre.", "ground, bottom centre; front +Z", False),
    "vehicle.bucket-truck": (vehicle_bucket_truck, "TELO Cherry-Picker Bucket Truck", "Teal-and-amber utility truck with articulated hydraulic boom arm and white operator bucket.", "ground, bottom centre; front +Z", False),
    "vehicle.work-boat": (vehicle_work_boat, "TELO Harbour Motor Launch", "6.2 m teal-and-white coastal motor launch with enclosed wheelhouse, radar arch, life-ring, and outboard.", "ground, bottom centre; front +Z", False),
    "landmark.boathouse": (landmark_boathouse, "Coastal Timber Boathouse", "Painted blue-and-white timber boathouse with double boat doors, wooden slipway, and orange lifebuoy.", "ground, bottom centre; front +Z", False),
    "landmark.beach-huts": (landmark_beach_huts, "Pastel Seaside Beach Huts", "Trio of coral, sky-blue, and butter-yellow classic beach huts with wooden decking and deck chairs.", "ground, bottom centre; front +Z", False),
    "prop.bunting-arch": (prop_bunting_arch, "Overhead Village Bunting", "Twin white timber poles strung with colourful red, gold, and teal village festival bunting flags.", "ground, bottom centre; front +Z", False),
    "prop.park-gate": (prop_park_gate, "Town Park Archway Gate", "Brick piers with glowing lanterns and wrought-iron archway reading TOWN PARK.", "ground, bottom centre; front +Z", False),
    "prop.crab-pots": (prop_crab_pots, "Harbour Crab Pots & Rope", "Stacked wicker lobster creels, coiled hemp mooring rope, and painted blue fish crates.", "ground, bottom centre; front +Z", False),
    "prop.buoy-bell": (prop_buoy_bell, "Channel Bell Buoy", "Floating red-and-white steel harbour bell buoy with brass bell and amber top navigation lantern.", "ground, bottom centre; front +Z", False),
}


if __name__ == "__main__":
    t.PROPS.clear()
    t.PROPS.update(PROPS)
    argv = list(k.args())
    want = argv or ["all"]
    ids = list(PROPS) if want == ["all"] else [
        pid for w in want for pid in PROPS if pid == w or (w.endswith("*") and pid.startswith(w[:-1]))
    ]
    results = [t.build(pid) for pid in ids]
    for r in results:
        print(f"BUILT {r['id']}: {r['tris']} tris, size {r['size']}")
    t.update_briefs(results)
    print(f"FLEET_CIVIC OK {len(results)} props")
