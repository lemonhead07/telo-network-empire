"""World landmarks, civic skyline buildings, countryside icons, and town-investment props for WORLD1/TOWN1.

    blender -b --factory-startup --python tools/models/worldcraft.py -- all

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
from town import G, S, M, label  # noqa: E402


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

k.PALETTE.update({
    "wc-stone": (0.72, 0.69, 0.62),
    "wc-stone-dark": (0.50, 0.48, 0.44),
    "wc-copper": (0.34, 0.58, 0.48),
    "wc-cream": (0.95, 0.93, 0.86),
    "wc-slate": (0.26, 0.30, 0.34),
    "wc-redwood": (0.56, 0.28, 0.18),
    "wc-galv": (0.70, 0.73, 0.76),
    "wc-steel": (0.38, 0.42, 0.46),
    "wc-white": (0.96, 0.96, 0.94),
    "wc-red": (0.78, 0.16, 0.14),
    "wc-blue": (0.18, 0.38, 0.66),
    "wc-teal": (0.12, 0.44, 0.48),
    "wc-amber": (0.94, 0.66, 0.16),
    "wc-green": (0.20, 0.44, 0.26),
    "wc-hay": (0.86, 0.72, 0.30),
    "wc-sail": (0.94, 0.89, 0.76),
    "wc-water": (0.24, 0.56, 0.78),
    "wc-flower-r": (0.88, 0.22, 0.24),
    "wc-flower-y": (0.96, 0.82, 0.20),
    "wc-flower-p": (0.64, 0.36, 0.78),
    "wc-leaf": (0.26, 0.52, 0.22),
    "wc-soil": (0.34, 0.24, 0.16),
})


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


def cone_y(name, center, r1, r2, h, col, sides=8):
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=r1, radius2=r2, depth=h, location=G(center[0], center[1] + h / 2, center[2]))
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(M(col))
    for p in o.data.polygons:
        p.use_smooth = False
    return o


def landmark_clock_tower():
    """Town Clock & Memorial Tower (9.8 m tall stone tower, 4 clock faces, verdigris copper spire)."""
    gbox("step1", (0, 0.14, 0), (3.8, 0.28, 3.8), "wc-stone-dark")
    gbox("step2", (0, 0.38, 0), (3.2, 0.22, 3.2), "wc-stone")
    gbox("base", (0, 1.50, 0), (2.5, 2.05, 2.5), "wc-stone")
    gbox("plaque", (0, 1.45, 1.27), (1.1, 0.75, 0.04), "wc-stone-dark")
    gbox("cornice1", (0, 2.58, 0), (2.75, 0.18, 2.75), "wc-stone-dark")
    gbox("shaft", (0, 4.45, 0), (2.15, 3.60, 2.15), "wc-stone")
    gbox("cornice2", (0, 6.30, 0), (2.48, 0.22, 2.48), "wc-stone-dark")
    gbox("belfry", (0, 7.15, 0), (2.25, 1.50, 2.25), "wc-cream")
    # Four clock faces
    for side in range(4):
        ang = side * math.pi / 2
        fx, fz = math.sin(ang) * 1.15, math.cos(ang) * 1.15
        gbox(f"rim{side}", (fx, 7.15, fz), (1.16 if side % 2 == 0 else 0.06, 1.16, 0.06 if side % 2 == 0 else 1.16), "wc-stone-dark")
        gbox(f"dial{side}", (fx * 1.02, 7.15, fz * 1.02), (0.98 if side % 2 == 0 else 0.04, 0.98, 0.04 if side % 2 == 0 else 0.98), "wc-white")
        # Hands (10:10)
        gbox(f"hhand{side}", (fx * 1.05, 7.22, fz * 1.05), (0.34 if side % 2 == 0 else 0.03, 0.06, 0.03 if side % 2 == 0 else 0.34), "ink")
        gbox(f"mhand{side}", (fx * 1.05, 7.30, fz * 1.05), (0.06 if side % 2 == 0 else 0.03, 0.42, 0.03 if side % 2 == 0 else 0.06), "ink")
    # Verdigris copper spire + brass finial
    cone_y("spire", (0, 7.90, 0), 1.68, 0.08, 2.25, "wc-copper", sides=4)
    tube("finial", (0, 10.10, 0), (0, 10.85, 0), 0.035, "wc-amber")
    gbox("vane", (0.14, 10.65, 0), (0.56, 0.14, 0.03), "wc-amber")


def landmark_bandstand():
    """Octagonal Park Gazebo Bandstand (5.6 m wide stone plinth, 8 cream columns, green slate roof)."""
    gcyl("plinth", (0, 0.0, 0), 2.85, 0.48, "wc-stone", 8)
    gcyl("floor", (0, 0.48, 0), 2.70, 0.08, "wc-redwood", 8)
    # Entry steps on +Z side
    gbox("step-b", (0, 0.12, 2.85), (1.5, 0.24, 0.46), "wc-stone-dark")
    gbox("step-t", (0, 0.34, 2.68), (1.5, 0.20, 0.36), "wc-stone")
    # 8 columns + decorative railings (skip +Z entry opening)
    r = 2.42
    for i in range(8):
        a0 = (i + 0.5) * math.pi / 4
        a1 = (i + 1.5) * math.pi / 4
        x0, z0 = math.sin(a0) * r, math.cos(a0) * r
        x1, z1 = math.sin(a1) * r, math.cos(a1) * r
        gcyl(f"col{i}", (x0, 0.54, z0), 0.10, 2.65, "wc-cream", 8)
        if i != 7:  # leave front opening clear
            tube(f"rail-t{i}", (x0, 1.38, z0), (x1, 1.38, z1), 0.045, "wc-cream")
            tube(f"rail-b{i}", (x0, 0.72, z0), (x1, 0.72, z1), 0.035, "wc-green")
        tube(f"eave{i}", (x0, 3.16, z0), (x1, 3.16, z1), 0.08, "wc-green")
    cone_y("roof", (0, 3.18, 0), 3.15, 0.14, 1.85, "wc-green", sides=8)
    tube("finial", (0, 5.00, 0), (0, 5.55, 0), 0.04, "wc-amber")


def landmark_water_tower():
    """Tall Timber & Galvanised Steel Water Tower (12.5 m tall iconic valley skyline landmark)."""
    # 4 splayed steel legs with cross-bracing
    leg_bot = 2.25
    leg_top = 1.65
    y_plat = 7.4
    corners = ((-1, -1), (1, -1), (1, 1), (-1, 1))
    for i, (sx, sz) in enumerate(corners):
        gbox(f"foot{i}", (sx * leg_bot, 0.25, sz * leg_bot), (0.72, 0.50, 0.72), "wc-stone-dark")
        tube(f"leg{i}", (sx * leg_bot, 0.45, sz * leg_bot), (sx * leg_top, y_plat, sz * leg_top), 0.13, "wc-steel", 8)
    # Cross braces at 2 heights
    for lvl, frac in ((0, 0.35), (1, 0.70)):
        y = 0.45 + (y_plat - 0.45) * frac
        rad = leg_bot + (leg_top - leg_bot) * frac
        for i in range(4):
            a, b = corners[i], corners[(i + 1) % 4]
            tube(f"hbr{lvl}_{i}", (a[0] * rad, y, a[1] * rad), (b[0] * rad, y, b[1] * rad), 0.06, "wc-steel")
    # Central riser pipe + ladder
    gcyl("riser", (0, 0.0, 0), 0.36, y_plat, "wc-galv", 10)
    for sx in (-0.22, 0.22):
        tube(f"lad{sx}", (sx, 0.2, 2.0), (sx, y_plat + 0.6, 1.55), 0.03, "wc-steel")
    # Walk platform & redwood banded tank
    gcyl("platform", (0, y_plat, 0), 2.65, 0.24, "wc-steel", 12)
    gcyl("tank", (0, y_plat + 0.24, 0), 2.15, 3.60, "wc-redwood", 16)
    for bh in (0.7, 1.6, 2.5, 3.3):
        gcyl(f"hoop{bh}", (0, y_plat + 0.24 + bh, 0), 2.20, 0.09, "wc-steel", 16)
    cone_y("roof", (0, y_plat + 3.84, 0), 2.48, 0.10, 1.65, "wc-galv", sides=14)


def landmark_windmill():
    """Countryside Whitewashed Stone Windmill with rotating sails-pivot hub."""
    cone_y("tower", (0, 0.0, 0), 2.85, 1.75, 7.6, "wc-white", sides=12)
    gcyl("base-ring", (0, 0.0, 0), 3.05, 0.65, "wc-stone-dark", 12)
    gbox("door", (0, 1.15, 2.75), (1.05, 2.0, 0.25), "wc-green")
    gbox("win1", (0, 3.8, 2.34), (0.68, 0.85, 0.16), "wc-slate")
    gbox("win2", (0, 5.8, 2.02), (0.60, 0.72, 0.16), "wc-slate")
    # Green wooden cap dome
    cone_y("cap", (0, 7.55, 0), 2.02, 0.55, 1.95, "wc-green", sides=10)
    # Rotating sails joined into a single 'sails-pivot' object centred at hub (0, 7.65, 2.05)
    hub_y, hub_z = 7.65, 2.05
    parts = [gcyl("hub", (0, hub_y, hub_z), 0.26, 0.55, "wc-redwood", 10, rot_x=math.pi / 2)]
    for i in range(4):
        ang = i * math.pi / 2 + math.pi / 4
        dx, dy = math.cos(ang), math.sin(ang)
        parts.append(tube(f"spar{i}", (0, hub_y, hub_z + 0.18), (dx * 4.4, hub_y + dy * 4.4, hub_z + 0.18), 0.08, "wc-redwood"))
        # Sail cloth panel offset slightly beside spar
        sx_mid, sy_mid = dx * 2.55 - dy * 0.36, hub_y + dy * 2.55 + dx * 0.36
        parts.append(gbox(f"sail{i}", (sx_mid, sy_mid, hub_z + 0.24), (3.1, 0.72, 0.05), "wc-sail", rot_z=ang))
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    sails = bpy.context.active_object
    sails.name = "sails-pivot"
    bpy.context.scene.cursor.location = G(0, hub_y, hub_z)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def landmark_lighthouse():
    """Red-and-White Striped Coastal Lighthouse (14.5 m tall) with keeper cottage and glass lantern."""
    # Rock plinth + keeper's cottage beside tower
    gcyl("plinth", (0, 0.0, 0), 3.2, 0.60, "wc-stone-dark", 12)
    gbox("cottage", (3.8, 1.55, -0.4), (4.2, 2.9, 3.6), "wc-white")
    gbox("cot-roof", (3.8, 3.25, -0.4), (4.5, 0.65, 3.9), "wc-slate")
    gbox("cot-door", (3.8, 1.05, 1.44), (0.95, 1.9, 0.10), "wc-red")
    gbox("cot-win", (5.1, 1.65, 1.44), (0.90, 0.90, 0.10), "glass")

    # 5 alternating red & white tower bands tapering upward
    bands = [
        (0.6, 2.6, 2.35, 2.15, "wc-white"),
        (3.2, 2.5, 2.15, 1.95, "wc-red"),
        (5.7, 2.5, 1.95, 1.75, "wc-white"),
        (8.2, 2.5, 1.75, 1.56, "wc-red"),
        (10.7, 1.5, 1.56, 1.44, "wc-white"),
    ]
    for i, (y0, h, r1, r2, col) in enumerate(bands):
        cone_y(f"band{i}", (0, y0, 0), r1, r2, h, col, sides=14)
    gbox("tower-door", (0, 1.55, 2.30), (0.95, 1.90, 0.20), "wc-red")

    # Iron gallery balcony + glass lantern room + red cupola dome
    gcyl("gallery", (0, 12.15, 0), 1.95, 0.24, "wc-slate", 14)
    for i in range(12):
        ang = i * math.pi / 6
        rx, rz = math.sin(ang) * 1.82, math.cos(ang) * 1.82
        tube(f"railpost{i}", (rx, 12.35, rz), (rx, 13.15, rz), 0.03, "wc-slate")
    gcyl("lantern-glass", (0, 12.39, 0), 1.25, 1.45, "glass", 12)
    gcyl("lens-core", (0, 12.65, 0), 0.55, 0.90, "wc-amber", 10)
    cone_y("dome", (0, 13.84, 0), 1.42, 0.12, 1.15, "wc-red", sides=12)
    tube("spire", (0, 14.95, 0), (0, 15.65, 0), 0.04, "wc-amber")


def landmark_harbour_crane():
    """Farland Quay Dockside Iron Jib Crane with teal cab, yellow boom, and cargo crates."""
    gbox("plinth", (0, 0.28, 0), (3.4, 0.56, 3.4), "wc-stone-dark")
    # Steel gantry portal legs
    for sx in (-1.25, 1.25):
        for sz in (-1.25, 1.25):
            tube(f"gleg{sx}{sz}", (sx, 0.50, sz), (sx * 0.65, 3.4, sz * 0.65), 0.14, "wc-teal")
    gbox("turntable", (0, 3.55, 0), (2.2, 0.42, 2.2), "wc-steel")
    # Operator house
    gbox("cab", (0, 4.75, -0.35), (2.1, 2.0, 2.5), "wc-teal")
    gbox("cab-win", (0, 4.95, 0.92), (1.6, 1.0, 0.06), "glass")
    gbox("counterwt", (0, 4.35, -1.75), (2.0, 1.1, 0.9), "wc-amber")
    # Angled lattice jib boom reaching +Z over harbour
    for sx in (-0.36, 0.36):
        tube(f"boom-lo{sx}", (sx, 4.2, 0.65), (sx * 0.5, 9.6, 6.2), 0.10, "wc-amber")
        tube(f"boom-hi{sx}", (sx, 5.5, 0.25), (sx * 0.5, 9.6, 6.2), 0.07, "wc-amber")
    tube("cable", (0, 9.5, 6.1), (0, 4.8, 6.1), 0.025, "ink")
    gbox("hook-blk", (0, 4.65, 6.1), (0.35, 0.42, 0.28), "wc-amber")
    # Cargo crates beside base
    gbox("crate1", (2.4, 0.62, 0.4), (1.2, 1.24, 1.2), "wc-redwood")
    gbox("crate2", (2.5, 0.52, -1.0), (1.0, 1.04, 1.1), "wc-sail")


def landmark_market_stall():
    """Millbrook Striped Canvas Market Stall with wooden trestle and fruit/veg crates."""
    w, d = 3.1, 1.55
    for sx in (-w / 2 + 0.08, w / 2 - 0.08):
        gbox(f"pf{sx}", (sx, 1.25, d / 2 - 0.08), (0.09, 2.50, 0.09), "wood")
        gbox(f"pb{sx}", (sx, 1.08, -d / 2 + 0.08), (0.09, 2.16, 0.09), "wood")
    gbox("table", (0, 0.84, 0.0), (w - 0.08, 0.07, d - 0.14), "wood")
    gbox("skirt", (0, 0.44, d / 2 - 0.10), (w - 0.14, 0.78, 0.04), "wc-blue")
    # Alternating red & cream awning stripes
    for i in range(6):
        cx = -w / 2 + 0.26 + i * (w / 6)
        col = "wc-red" if i % 2 == 0 else "wc-cream"
        gbox(f"awn{i}", (cx, 2.38, 0.04), (w / 6 + 0.01, 0.06, d + 0.52), col, rot_x=math.radians(12))
    # Produce crates on table
    goods = ((-0.95, "wc-flower-r"), (-0.32, "wc-leaf"), (0.32, "wc-amber"), (0.95, "wc-flower-y"))
    for gx, col in goods:
        gbox(f"crate{gx}", (gx, 1.00, 0.06), (0.54, 0.24, 0.68), "wood")
        gbox(f"goods{gx}", (gx, 1.14, 0.06), (0.46, 0.12, 0.58), col)


def landmark_billboard():
    """Roadside TELO Wooden & Steel Hoarding Billboard ('TELO - LOCAL LINES THAT LAST')."""
    for sx in (-2.2, 0.0, 2.2):
        gbox(f"post{sx}", (sx, 2.4, 0), (0.18, 4.8, 0.18), "wc-steel")
        tube(f"brace{sx}", (sx, 0.0, -1.6), (sx, 3.6, -0.1), 0.09, "wc-steel")
    gbox("frame", (0, 3.55, 0.14), (6.2, 2.75, 0.14), "wc-cream")
    gbox("panel", (0, 3.55, 0.22), (5.9, 2.45, 0.05), "wc-teal")
    gbox("stripe", (0, 2.70, 0.25), (5.9, 0.46, 0.04), "wc-amber")
    label("hdr", "TELO TELECOM", (0, 4.05, 0.28), 0.52, "wc-white")
    label("sub", "LOCAL LINES THAT LAST", (0, 2.70, 0.29), 0.26, "ink")
    # Overhead floodlamp goosenecks
    for sx in (-1.9, 0.0, 1.9):
        tube(f"larm{sx}", (sx, 4.85, 0.20), (sx, 5.15, 1.05), 0.035, "wc-steel")
        gbox(f"lamp{sx}", (sx, 5.10, 1.08), (0.34, 0.12, 0.18), "wc-amber")


def landmark_fc_board():
    """Wrenfold F.C. Goalposts, Sponsor Pitch Hoarding ('TELO - WRENFOLD FC'), and Floodlight Mast."""
    # Classic white football goalpost
    for sx in (-2.4, 2.4):
        gcyl(f"gpost{sx}", (sx, 0.0, 0), 0.065, 2.25, "wc-white", 8)
        tube(f"net-s{sx}", (sx, 2.22, 0), (sx, 0.0, -1.45), 0.03, "wc-galv")
    tube("crossbar", (-2.4, 2.22, 0), (2.4, 2.22, 0), 0.065, "wc-white")
    tube("net-b", (-2.4, 0.06, -1.45), (2.4, 0.06, -1.45), 0.03, "wc-galv")
    # Pitch-side TELO sponsor board beside goal
    gbox("board", (4.5, 0.56, 0.0), (3.4, 0.96, 0.12), "wc-teal")
    gbox("board-trim", (4.5, 1.06, 0.0), (3.46, 0.08, 0.14), "wc-amber")
    label("fc-txt", "TELO  WRENFOLD FC", (4.5, 0.58, 0.08), 0.24, "wc-white")
    # Tall floodlight mast behind hoarding
    gcyl("mast", (6.5, 0.0, -0.6), 0.11, 7.6, "wc-galv", 8)
    gbox("lamp-bar", (6.5, 7.65, -0.45), (1.35, 0.42, 0.22), "wc-steel")
    for lx in (6.1, 6.5, 6.9):
        gbox(f"fl{lx}", (lx, 7.65, -0.32), (0.28, 0.28, 0.06), "wc-white")


def landmark_hay_bales():
    """Cluster of golden rolled hay bales and an old wooden farm cart."""
    gcyl("bale1", (-0.8, 0.65, 0.2), 0.65, 1.35, "wc-hay", 12, rot_x=math.pi / 2)
    gcyl("bale2", (0.65, 0.65, 0.1), 0.65, 1.35, "wc-hay", 12, rot_x=math.pi / 2, rot_y=0.3)
    gcyl("bale3", (-0.08, 1.72, 0.18), 0.62, 1.32, "wc-hay", 12, rot_x=math.pi / 2, rot_y=-0.15)
    # Wooden rustic hay cart beside bales
    gbox("cart-bed", (2.4, 0.72, -0.4), (1.6, 0.12, 2.3), "wc-redwood")
    for sx in (-0.75, 0.75):
        gbox(f"cside{sx}", (2.4 + sx, 1.08, -0.4), (0.07, 0.64, 2.3), "wc-redwood")
        gcyl(f"cwheel{sx}", (2.4 + sx * 1.18, 0.56, -0.4), 0.56, 0.10, "wood", 12, rot_z=math.pi / 2)
        tube(f"shaft{sx}", (2.4 + sx * 0.6, 0.68, 0.75), (2.4 + sx * 0.55, 0.52, 2.05), 0.045, "wc-redwood")


def landmark_tractor():
    """Vintage Red 1980s Farm Tractor (big rear wheels, small front wheels, rollbar cab, stack)."""
    # Rear big wheels & front small wheels
    for sx in (-0.88, 0.88):
        gcyl(f"rw{sx}", (sx, 0.72, -0.78), 0.72, 0.36, "van-tyre", 14, rot_z=math.pi / 2)
        gcyl(f"rhub{sx}", (sx + (0.06 if sx > 0 else -0.06), 0.72, -0.78), 0.36, 0.30, "wc-amber", 10, rot_z=math.pi / 2)
        gcyl(f"fw{sx}", (sx * 0.86, 0.42, 1.08), 0.42, 0.22, "van-tyre", 12, rot_z=math.pi / 2)
        gcyl(f"fhub{sx}", (sx * 0.86 + (0.04 if sx > 0 else -0.04), 0.42, 1.08), 0.20, 0.18, "wc-amber", 8, rot_z=math.pi / 2)
    # Engine chassis + red bonnet + yellow grille
    gbox("chassis", (0, 0.68, 0.10), (0.76, 0.46, 2.35), "wc-slate")
    gbox("bonnet", (0, 1.16, 0.58), (0.82, 0.62, 1.58), "wc-red")
    gbox("grille", (0, 1.12, 1.38), (0.64, 0.52, 0.06), "wc-amber")
    # Mudguards & open ROPS cab roof
    for sx in (-0.84, 0.84):
        gbox(f"fender{sx}", (sx, 1.38, -0.78), (0.44, 0.08, 1.15), "wc-red")
        tube(f"rollf{sx}", (sx * 0.66, 1.25, -0.20), (sx * 0.66, 2.36, -0.32), 0.04, "wc-slate")
        tube(f"rollb{sx}", (sx * 0.66, 1.25, -1.16), (sx * 0.66, 2.36, -1.12), 0.04, "wc-slate")
    gbox("cab-roof", (0, 2.40, -0.72), (1.42, 0.10, 1.06), "wc-white")
    gbox("seat", (0, 1.28, -0.72), (0.48, 0.28, 0.46), "ink")
    tube("exhaust", (0.34, 1.44, 0.62), (0.34, 2.28, 0.62), 0.045, "wc-slate")


def landmark_boats_moored():
    """Small painted wooden coastal fishing dinghy with orange life-ring and outboard motor."""
    # Hull prism + tapered bow pointing +Z
    gbox("hull-mid", (0, 0.30, -0.25), (1.45, 0.58, 2.25), "wc-white")
    gbox("hull-stripe", (0, 0.52, -0.25), (1.50, 0.14, 2.28), "wc-blue")
    gbox("bow-mid", (0, 0.31, 1.15), (1.05, 0.56, 0.65), "wc-white")
    gbox("bow-stripe", (0, 0.52, 1.15), (1.10, 0.14, 0.67), "wc-blue")
    gbox("bow-tip", (0, 0.33, 1.65), (0.52, 0.54, 0.45), "wc-white")
    gbox("deck-in", (0, 0.20, -0.20), (1.20, 0.08, 1.95), "wc-redwood")
    for bz in (-0.85, 0.05, 0.72):
        gbox(f"thwart{bz}", (0, 0.44, bz), (1.30, 0.06, 0.26), "wood")
    # Outboard motor at stern + orange lifering
    gbox("motor", (0, 0.68, -1.46), (0.34, 0.46, 0.32), "wc-slate")
    gcyl("lifering", (0.58, 0.56, -0.25), 0.22, 0.08, "wc-red", 10, rot_z=math.pi / 2)


def prop_flower_planter():
    """Brick & timber street flower planter overflowing with colourful blooms."""
    gbox("base", (0, 0.26, 0), (1.55, 0.52, 0.68), "wc-redwood")
    gbox("rim", (0, 0.54, 0), (1.65, 0.08, 0.76), "wc-stone")
    gbox("soil", (0, 0.50, 0), (1.42, 0.08, 0.56), "wc-soil")
    gbox("foliage", (0, 0.64, 0), (1.38, 0.24, 0.52), "wc-leaf")
    cols = ("wc-flower-r", "wc-flower-y", "wc-flower-p", "wc-flower-r", "wc-flower-y")
    for i, col in enumerate(cols):
        fx = -0.54 + i * 0.27
        gbox(f"fl{i}", (fx, 0.80 + (i % 2) * 0.06, ((i % 3) - 1) * 0.12), (0.20, 0.16, 0.20), col)


def prop_town_sign():
    """Painted timber Welcome Town Boundary Sign on twin oak posts."""
    for sx in (-0.82, 0.82):
        gbox(f"post{sx}", (sx, 1.05, 0), (0.12, 2.10, 0.12), "wood")
    gbox("board", (0, 1.52, 0), (1.92, 0.84, 0.09), "wc-green")
    gbox("border", (0, 1.52, 0.048), (1.76, 0.68, 0.02), "wc-cream")
    gbox("inner", (0, 1.52, 0.060), (1.66, 0.58, 0.02), "wc-green")
    gbox("roof-l", (0, 2.12, -0.10), (2.10, 0.07, 0.26), "wc-slate", rot_x=math.radians(-22))
    gbox("roof-r", (0, 2.12, 0.10), (2.10, 0.07, 0.26), "wc-slate", rot_x=math.radians(22))


def prop_fountain():
    """Carved stone Town Square drinking fountain and tiered water basin."""
    gcyl("step", (0, 0.0, 0), 1.65, 0.22, "wc-stone-dark", 8)
    gcyl("basin-out", (0, 0.22, 0), 1.38, 0.64, "wc-stone", 8)
    gcyl("water-lo", (0, 0.72, 0), 1.18, 0.10, "wc-water", 8)
    gcyl("pedestal", (0, 0.22, 0), 0.34, 1.45, "wc-stone", 8)
    gcyl("bowl-hi", (0, 1.58, 0), 0.72, 0.24, "wc-stone", 8)
    gcyl("water-hi", (0, 1.76, 0), 0.58, 0.06, "wc-water", 8)
    gcyl("spout", (0, 1.82, 0), 0.12, 0.38, "wc-amber", 8)


def landmark_bridge_arch():
    """Mossy stone footpath stile & low country arch marking pedestrian/BMX shortcuts."""
    for sx in (-1.35, 1.35):
        gbox(f"wall{sx}", (sx, 0.52, 0), (1.45, 1.04, 0.52), "wc-stone")
        gbox(f"cap{sx}", (sx, 1.08, 0), (1.52, 0.10, 0.58), "wc-stone-dark")
    # Timber stile steps in gap
    gbox("step-l", (0, 0.26, 0.22), (0.95, 0.08, 0.26), "wood")
    gbox("step-r", (0, 0.26, -0.22), (0.95, 0.08, 0.26), "wood")
    gbox("rail-top", (0, 0.66, 0), (1.20, 0.10, 0.12), "wood")
    gbox("post-guide", (-0.56, 0.72, 0.24), (0.10, 1.44, 0.10), "wood")
    gbox("arrow", (-0.28, 1.24, 0.24), (0.64, 0.18, 0.04), "wc-amber")


PROPS = {
    "landmark.clock-tower": (landmark_clock_tower, "Town Clock & Memorial Tower", "Square dressed stone clock tower with four dials, pitched verdigris-copper spire, and brass weathervane.", "ground, bottom centre; front +Z", False),
    "landmark.bandstand": (landmark_bandstand, "Town Park Gazebo Bandstand", "Octagonal stone-and-timber park bandstand with eight cream columns, balustrades, and green slate roof.", "ground, bottom centre; front +Z", False),
    "landmark.water-tower": (landmark_water_tower, "Valley Water Tower", "Tall cross-braced steel trestle supporting a hooped redwood water tank and galvanised conical roof.", "ground, bottom centre; front +Z", False),
    "landmark.windmill": (landmark_windmill, "Countryside Stone Windmill", "Whitewashed tapered stone windmill with green timber cap and rotating sails-pivot canvas sails.", "ground, bottom centre; front +Z", False),
    "landmark.lighthouse": (landmark_lighthouse, "Farland Coastal Lighthouse", "Red-and-white striped stone lighthouse with keeper cottage annex, iron gallery balcony, and amber lantern room.", "ground, bottom centre; front +Z", False),
    "landmark.harbour-crane": (landmark_harbour_crane, "Farland Quay Dockside Crane", "Heavy teal-and-amber dockside jib crane on concrete plinth with hanging hook and stacked wooden cargo crates.", "ground, bottom centre; front +Z", False),
    "landmark.market-stall": (landmark_market_stall, "Millbrook Striped Market Stall", "Wooden market stall with red-and-cream striped canopy and crates of fresh fruit, greens, and bread.", "ground, bottom centre; front +Z", False),
    "landmark.billboard": (landmark_billboard, "Roadside TELO Hoarding Billboard", "Large timber-and-steel roadside advertising billboard painted TELO - LOCAL LINES THAT LAST with top floodlamps.", "ground, bottom centre; front +Z", False),
    "landmark.fc-board": (landmark_fc_board, "Wrenfold FC Goalpost & Sponsor Board", "White football goalpost, pitch-side TELO WRENFOLD FC sponsor hoarding, and tall steel floodlight mast.", "ground, bottom centre; front +Z", False),
    "landmark.hay-bales": (landmark_hay_bales, "Rolled Hay Bales & Farm Cart", "Cluster of three golden rolled hay bales beside a rustic wooden spoked-wheel farm cart.", "ground, bottom centre; front +Z", False),
    "landmark.tractor": (landmark_tractor, "Vintage Red Farm Tractor", "Classic 1980s red agricultural tractor with chunky rear tyres, yellow grille, exhaust stack, and rollbar roof.", "ground, bottom centre; front +Z", False),
    "landmark.boats-moored": (landmark_boats_moored, "Moored Coastal Fishing Boat", "White-and-blue wooden fishing dinghy with timber thwarts, orange lifering, and stern outboard motor.", "ground, bottom centre; front +Z", False),
    "prop.flower-planter": (prop_flower_planter, "Street Flower Planter", "Timber-and-stone street planter box overflowing with red, gold, and purple flowers.", "ground, bottom centre; front +Z", False),
    "prop.town-sign": (prop_town_sign, "Welcome Town Boundary Sign", "Gabled green-and-cream painted town entrance signboard mounted on twin oak posts.", "ground, bottom centre; front +Z", False),
    "prop.fountain": (prop_fountain, "Stone Town Square Fountain", "Carved octagonal tiered limestone fountain with sparkling blue water and brass spout.", "ground, bottom centre; front +Z", False),
    "landmark.bridge-arch": (landmark_bridge_arch, "Stone Footpath Stile & Arch", "Low mossy stone wall gap with wooden footpath stile steps and yellow waymarker arrow.", "ground, bottom centre; front +Z", False),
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
    print(f"WORLDCRAFT OK {len(results)} props")
