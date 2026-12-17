"""Pack 4: Civic buildings, retro 1980s vehicles, farm animals, and village charm models (WORLDLIFE).

    blender -b --factory-startup --python tools/models/worldlife.py -- all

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


k.PALETTE.update({
    "wl-sandstone": (0.82, 0.76, 0.64),
    "wl-stone-dark": (0.50, 0.48, 0.44),
    "wl-brick": (0.64, 0.30, 0.22),
    "wl-cream": (0.95, 0.92, 0.84),
    "wl-terracotta": (0.76, 0.42, 0.28),
    "wl-bread": (0.78, 0.54, 0.24),
    "wl-slate": (0.27, 0.30, 0.34),
    "wl-bus-green": (0.16, 0.42, 0.26),
    "wl-post-red": (0.78, 0.14, 0.12),
    "wl-milk-blue": (0.24, 0.52, 0.78),
    "wl-white": (0.96, 0.96, 0.94),
    "wl-black": (0.14, 0.14, 0.15),
    "wl-wool": (0.94, 0.92, 0.86),
    "wl-pink": (0.88, 0.60, 0.64),
    "wl-gold": (0.90, 0.72, 0.20),
    "wl-teal": (0.14, 0.46, 0.48),
    "wl-beacon": (0.98, 0.20, 0.14),
    "wl-greenhouse": (0.76, 0.88, 0.86),
    "wl-chrome": (0.78, 0.80, 0.82),
    "wl-gingham": (0.84, 0.22, 0.20),
    "wl-moss": (0.30, 0.50, 0.24),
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


def landmark_town_hall():
    """Handsome 1980s small-town sandstone & brick Town Hall with columned portico and flagpole."""
    w, d, h = 13.0, 8.6, 5.4
    gbox("plinth", (0, 0.22, 0), (w + 0.6, 0.44, d + 0.6), "wl-stone-dark")
    gbox("body", (0, h / 2 + 0.44, 0), (w, h, d), "wl-sandstone")
    gbox("band-mid", (0, 3.15, 0), (w + 0.18, 0.22, d + 0.18), "wl-cream")
    gbox("cornice", (0, h + 0.46, 0), (w + 0.36, 0.28, d + 0.36), "wl-cream")
    gable_roof("roof", 0, 0, h + 0.60, w + 0.4, d + 0.5, 1.85, "wl-slate", end_colour="wl-sandstone", thick=0.14, wall_w=w, wall_d=d)

    # Front stone steps + 4 classical columns + pediment portico
    gbox("step1", (0, 0.14, d / 2 + 1.45), (5.0, 0.28, 1.6), "wl-stone-dark")
    gbox("step2", (0, 0.36, d / 2 + 1.05), (4.6, 0.22, 1.2), "wl-cream")
    for cx in (-2.0, -0.75, 0.75, 2.0):
        gcyl(f"col{cx}", (cx, 0.46, d / 2 + 1.25), 0.18, 3.3, "wl-cream", 10)
    gbox("portico-arch", (0, 3.92, d / 2 + 0.75), (4.9, 0.45, 1.6), "wl-cream")
    gbox("portico-ped", (0, 4.48, d / 2 + 0.75), (4.5, 0.65, 1.5), "wl-sandstone")
    label("hall-sign", "TOWN HALL", (0, 3.94, d / 2 + 1.58), 0.34, "wl-slate")

    # Tall arched oak double doors + two rows of tall municipal windows
    gbox("door", (0, 1.65, d / 2 + 0.04), (1.8, 2.4, 0.12), "wl-brick")
    for wx in (-4.4, -2.9, 2.9, 4.4):
        framed_window(f"wf1_{wx}", wx, 1.95, d / 2 + 0.02, 1.1, 1.6, out=1, frame="wl-cream", glass="glass")
        framed_window(f"wf2_{wx}", wx, 4.35, d / 2 + 0.02, 1.1, 1.35, out=1, frame="wl-cream", glass="glass")
    framed_window("wf2_mid", 0, 4.75, d / 2 + 0.02, 1.3, 1.1, out=1, frame="wl-cream", glass="glass")

    # Rooftop clock cupola + tall flagpole with teal & gold civic pennant
    gbox("cupola", (0, h + 2.45, 0), (1.8, 1.3, 1.8), "wl-cream")
    gbox("cup-roof", (0, h + 3.35, 0), (2.1, 0.5, 2.1), "wl-slate")
    tube("flagpole", (4.6, 0.4, d / 2 + 1.2), (4.6, 7.6, d / 2 + 1.2), 0.045, "wl-chrome")
    gbox("flag", (5.25, 7.1, d / 2 + 1.2), (1.25, 0.68, 0.04), "wl-teal")
    gbox("flag-stripe", (5.25, 6.9, d / 2 + 1.21), (1.25, 0.16, 0.05), "wl-gold")


def landmark_bakery():
    """Mavis's Corner Bakery: warm terracotta & cream shopfront with striped awning & bread window."""
    w, d, h = 7.6, 6.2, 3.9
    gbox("plinth", (0, 0.08, 0), (w + 0.2, 0.16, d + 0.2), "wl-stone-dark")
    gbox("body", (0, h / 2 + 0.16, 0), (w, h, d), "wl-cream")
    gbox("dado", (0, 0.68, d / 2 + 0.03), (w + 0.04, 1.05, 0.08), "wl-terracotta")
    gable_roof("roof", 0, 0, h + 0.16, w + 0.4, d + 0.5, 1.4, "wl-brick", end_colour="wl-cream", thick=0.12, wall_w=w, wall_d=d)
    # Brick bakehouse chimney
    gbox("chimney", (-2.6, h + 1.1, -1.5), (0.85, 2.0, 0.85), "wl-brick")
    gcyl("pot", (-2.6, h + 2.1, -1.5), 0.18, 0.45, "wl-terracotta", 8)

    # Fascia sign & terracotta-and-cream striped awning
    gbox("fascia", (0, h - 0.34, d / 2 + 0.09), (w - 0.3, 0.64, 0.10), "wl-terracotta")
    label("sign", "MAVIS'S BAKERY", (0, h - 0.34, d / 2 + 0.15), 0.34, "wl-cream")
    for i in range(8):
        ax = -2.6 + i * 0.74
        col = "wl-terracotta" if i % 2 == 0 else "wl-cream"
        gbox(f"awn{i}", (ax, 2.68, d / 2 + 0.54), (0.74, 0.08, 1.05), col, rot_x=math.radians(16))

    # Corner door + warm glowing pastry display bay with golden loaves
    gbox("door", (-2.2, 1.20, d / 2 + 0.04), (1.1, 2.15, 0.08), "wl-bus-green")
    gbox("win-box", (1.1, 1.48, d / 2 + 0.10), (3.6, 1.55, 0.24), "wl-cream")
    gbox("win-gl", (1.1, 1.50, d / 2 + 0.22), (3.3, 1.30, 0.03), "glass")
    # Visible golden loaves on bakery sill
    for lx in (-0.1, 0.6, 1.3, 2.0):
        gbox(f"loaf{lx}", (lx, 1.05, d / 2 + 0.12), (0.42, 0.24, 0.24), "wl-bread")


def landmark_radio_mast_hill():
    """Tall Red-and-White Guyed Broadcast Radio Mast (18 m) with hilltop equipment hut."""
    # Equipment hut at base
    gbox("hut", (2.4, 1.15, 0.4), (2.8, 2.3, 2.4), "wl-cream")
    gbox("hut-roof", (2.4, 2.38, 0.4), (3.1, 0.18, 2.7), "wl-slate")
    gbox("hut-door", (2.4, 1.0, 1.62), (0.9, 1.8, 0.06), "wl-teal")
    # 6 alternating red & white lattice mast sections
    gbox("base-pad", (0, 0.18, 0), (1.8, 0.36, 1.8), "wl-stone-dark")
    for i in range(6):
        y0 = 0.36 + i * 2.8
        col = "wl-post-red" if i % 2 == 0 else "wl-white"
        r = 0.55 - i * 0.055
        for c in range(3):
            a0 = c * 2 * math.pi / 3
            a1 = (c + 1) * 2 * math.pi / 3
            p0 = (math.cos(a0) * r, y0, math.sin(a0) * r)
            p1 = (math.cos(a0) * (r - 0.055), y0 + 2.8, math.sin(a0) * (r - 0.055))
            q0 = (math.cos(a1) * r, y0, math.sin(a1) * r)
            tube(f"leg{i}_{c}", p0, p1, 0.055, col, 6)
            tube(f"diag{i}_{c}", p0, (q0[0], y0 + 1.4, q0[2]), 0.03, col, 6)
            tube(f"ring{i}_{c}", p0, q0, 0.035, col, 6)
    # Top aviation warning beacon + microwave dish drum
    gcyl("beacon", (0, 17.2, 0), 0.24, 0.42, "wl-beacon", 10)
    gcyl("dish", (0.55, 13.5, 0.0), 0.65, 0.24, "wl-white", 12, rot_z=math.pi / 2)
    # 3 tensioned guy wires anchored to concrete blocks
    for c in range(3):
        ang = c * 2 * math.pi / 3 + math.pi / 3
        ax, az = math.cos(ang) * 5.8, math.sin(ang) * 5.8
        gbox(f"anchor{c}", (ax, 0.22, az), (0.65, 0.44, 0.65), "wl-stone-dark")
        tube(f"guy-hi{c}", (0, 14.5, 0), (ax, 0.35, az), 0.018, "wl-chrome", 5)
        tube(f"guy-lo{c}", (0, 8.2, 0), (ax, 0.35, az), 0.018, "wl-chrome", 5)


def landmark_bridge_pier():
    """Weathered Timber Harbour Fishing Pier (9 m long) with oak pilings and mooring bollards."""
    gbox("deck", (0, 1.05, 0), (3.4, 0.16, 9.2), "wood")
    for i in range(5):
        pz = -4.0 + i * 2.0
        for sx in (-1.45, 1.45):
            gcyl(f"pile{i}{sx}", (sx, -1.4, pz), 0.14, 2.95, "wl-stone-dark", 8)
            gcyl(f"cap{i}{sx}", (sx, 1.55, pz), 0.16, 0.06, "wl-gold", 8)
        gbox(f"cross{i}", (0, 0.88, pz), (3.2, 0.16, 0.18), "wood")
    for sx in (-1.45, 1.45):
        tube(f"rope{sx}", (sx, 1.42, -4.0), (sx, 1.42, 4.0), 0.032, "wl-cream")


def landmark_stone_well():
    """Old Village Stone Wishing Well with pitched timber roof and hanging wooden bucket."""
    gcyl("wall", (0, 0.0, 0), 0.92, 0.92, "wl-sandstone", 12)
    gcyl("rim", (0, 0.92, 0), 0.98, 0.12, "wl-stone-dark", 12)
    gcyl("water", (0, 0.55, 0), 0.72, 0.08, "wl-milk-blue", 10)
    for sx in (-0.82, 0.82):
        gbox(f"post{sx}", (sx, 1.55, 0), (0.12, 1.35, 0.12), "wood")
    gbox("roof-l", (0, 2.38, -0.45), (2.05, 0.10, 1.15), "wl-brick", rot_x=math.radians(-34))
    gbox("roof-r", (0, 2.38, 0.45), (2.05, 0.10, 1.15), "wl-brick", rot_x=math.radians(34))
    tube("roller", (-0.82, 1.72, 0), (0.82, 1.72, 0), 0.05, "wood")
    tube("rope", (0, 1.72, 0), (0, 1.18, 0), 0.018, "wl-cream")
    gcyl("bucket", (0, 0.92, 0), 0.16, 0.28, "wood", 10)


def landmark_war_memorial():
    """Carved Village Stone Obelisk Memorial on stepped plinth with poppy wreath."""
    gbox("s1", (0, 0.14, 0), (2.4, 0.28, 2.4), "wl-stone-dark")
    gbox("s2", (0, 0.38, 0), (1.85, 0.22, 1.85), "wl-sandstone")
    gbox("ped", (0, 1.05, 0), (1.15, 1.15, 1.15), "wl-sandstone")
    gbox("plaque", (0, 1.05, 0.59), (0.72, 0.62, 0.03), "wl-slate")
    gcyl("shaft", (0, 1.62, 0), 0.46, 2.65, "wl-sandstone", sides=4, r2=0.22)
    gcyl("tip", (0, 4.27, 0), 0.22, 0.42, "wl-sandstone", sides=4, r2=0.01)
    # Wreath resting on steps
    gcyl("wreath", (0, 0.52, 0.68), 0.24, 0.08, "wl-moss", 10, rot_x=math.radians(65))
    gcyl("poppy", (0, 0.56, 0.72), 0.09, 0.06, "wl-post-red", 8, rot_x=math.radians(65))


def landmark_greenhouse():
    """Timber-and-Glass Garden Greenhouse with raised potting benches and tomato plants."""
    w, d, h = 3.2, 4.4, 2.1
    gbox("base-l", (-w / 2 + 0.08, 0.32, 0), (0.16, 0.64, d), "wl-brick")
    gbox("base-r", (w / 2 - 0.08, 0.32, 0), (0.16, 0.64, d), "wl-brick")
    gbox("base-b", (0, 0.32, -d / 2 + 0.08), (w, 0.64, 0.16), "wl-brick")
    # Glass panes & white timber mullions
    gbox("gl-l", (-w / 2 + 0.06, 1.38, 0), (0.04, 1.48, d - 0.16), "wl-greenhouse")
    gbox("gl-r", (w / 2 - 0.06, 1.38, 0), (0.04, 1.48, d - 0.16), "wl-greenhouse")
    gbox("gl-b", (0, 1.38, -d / 2 + 0.06), (w - 0.16, 1.48, 0.04), "wl-greenhouse")
    gbox("gl-f", (0, 1.38, d / 2 - 0.06), (w - 0.16, 1.48, 0.04), "wl-greenhouse")
    for z in (-d / 2 + 0.08, -0.7, 0.7, d / 2 - 0.08):
        for sx in (-w / 2 + 0.08, w / 2 - 0.08):
            gbox(f"mull{sx}{z}", (sx, 1.38, z), (0.09, 1.54, 0.09), "wl-white")
    gbox("roof-l", (-0.84, 2.52, 0), (1.85, 0.07, d + 0.16), "wl-greenhouse", rot_z=math.radians(26))
    gbox("roof-r", (0.84, 2.52, 0), (1.85, 0.07, d + 0.16), "wl-greenhouse", rot_z=math.radians(-26))
    gbox("ridge", (0, 2.94, 0), (0.12, 0.10, d + 0.20), "wl-white")
    # Green plants visible inside
    for sx in (-0.95, 0.95):
        gbox(f"bench{sx}", (sx, 0.78, 0), (0.76, 0.08, d - 0.8), "wood")
        gbox(f"plants{sx}", (sx, 1.15, 0), (0.58, 0.56, d - 1.2), "wl-moss")


def animal_sheep():
    """Cluster of three fluffy grazing pasture sheep."""
    spots = ((0.0, 0.0, 0.2), (-1.4, -0.9, -1.1), (1.3, -0.7, 2.2))
    for i, (ox, oz, ry) in enumerate(spots):
        c, s = math.cos(ry), math.sin(ry)
        def P(dx, dy, dz):
            return (ox + dx * c + dz * s, dy, oz - dx * s + dz * c)
        gbox(f"body{i}", P(0, 0.58, 0), (0.48, 0.44, 0.76), "wl-wool", rot_y=ry)
        gbox(f"fluff{i}", P(0, 0.64, -0.04), (0.54, 0.36, 0.64), "wl-wool", rot_y=ry)
        gbox(f"head{i}", P(0, 0.62, 0.46), (0.24, 0.24, 0.28), "wl-black", rot_y=ry)
        for lx in (-0.15, 0.15):
            for lz in (-0.24, 0.24):
                gbox(f"leg{i}_{lx}_{lz}", P(lx, 0.20, lz), (0.07, 0.40, 0.07), "wl-black", rot_y=ry)


def animal_cow():
    """Black-and-white Friesian dairy cow grazing in the meadow."""
    gbox("torso", (0, 1.05, 0), (0.76, 0.72, 1.56), "wl-white")
    gbox("spot1", (-0.39, 1.12, 0.22), (0.04, 0.46, 0.52), "wl-black")
    gbox("spot2", (0.39, 1.02, -0.28), (0.04, 0.50, 0.58), "wl-black")
    gbox("spot3", (0, 1.42, -0.10), (0.58, 0.04, 0.64), "wl-black")
    gbox("neck", (0, 1.18, 0.86), (0.42, 0.48, 0.38), "wl-black")
    gbox("head", (0, 1.24, 1.14), (0.38, 0.38, 0.46), "wl-white")
    gbox("muzzle", (0, 1.14, 1.40), (0.32, 0.20, 0.14), "wl-pink")
    for sx in (-0.24, 0.24):
        gbox(f"ear{sx}", (sx, 1.38, 1.04), (0.16, 0.09, 0.08), "wl-black")
        for sz in (-0.56, 0.56):
            gbox(f"leg{sx}{sz}", (sx * 1.05, 0.36, sz), (0.14, 0.72, 0.14), "wl-white")
            gbox(f"hoof{sx}{sz}", (sx * 1.05, 0.04, sz), (0.15, 0.08, 0.15), "wl-black")
    tube("tail", (0, 1.25, -0.78), (0, 0.62, -0.92), 0.03, "wl-black")


def animal_cat_street():
    """Tuxedo street cat sitting neatly on a low brick garden pillar."""
    gbox("pillar", (0, 0.42, 0), (0.48, 0.84, 0.48), "wl-brick")
    gbox("cap", (0, 0.88, 0), (0.56, 0.08, 0.56), "wl-sandstone")
    gbox("body", (0, 1.08, -0.02), (0.18, 0.28, 0.22), "wl-black")
    gbox("bib", (0, 1.08, 0.08), (0.12, 0.20, 0.06), "wl-white")
    gbox("head", (0, 1.28, 0.05), (0.17, 0.16, 0.17), "wl-black")
    for sx in (-0.06, 0.06):
        gbox(f"ear{sx}", (sx, 1.39, 0.04), (0.05, 0.07, 0.04), "wl-black")
        gbox(f"paw{sx}", (sx, 0.94, 0.11), (0.05, 0.05, 0.08), "wl-white")
    tube("tail", (0, 0.97, -0.12), (0.14, 1.06, -0.18), 0.022, "wl-black")


def vehicle_bus_80s():
    """Retro 1980s Green-and-Cream Country Single-Decker Bus (7.4 m long, front +Z)."""
    w, l = 2.35, 7.4
    gbox("chassis", (0, 0.44, 0), (w - 0.1, 0.26, l - 0.3), "wl-black")
    for sz in (-2.2, 2.2):
        for sx in (-w / 2 + 0.06, w / 2 - 0.06):
            gcyl(f"w{sx}{sz}", (sx, 0.46, sz), 0.46, 0.28, "van-tyre", 14, rot_z=math.pi / 2)
            gcyl(f"h{sx}{sz}", (sx + (0.04 if sx > 0 else -0.04), 0.46, sz), 0.22, 0.24, "wl-chrome", 10, rot_z=math.pi / 2)
    gbox("body-lo", (0, 1.05, 0), (w, 0.98, l), "wl-bus-green")
    gbox("stripe", (0, 1.58, 0), (w + 0.03, 0.14, l + 0.02), "wl-cream")
    gbox("body-hi", (0, 2.15, 0), (w - 0.04, 1.02, l - 0.06), "wl-cream")
    gbox("roof", (0, 2.72, 0), (w - 0.08, 0.18, l - 0.12), "wl-bus-green")
    # Row of passenger windows down both sides + front windscreen + destination blind
    for sz in (-2.6, -1.4, -0.2, 1.0, 2.2):
        for sx in (-1, 1):
            gbox(f"win{sx}{sz}", (sx * (w / 2 - 0.01), 2.12, sz), (0.04, 0.78, 0.96), "glass")
    gbox("windscreen", (0, 2.02, l / 2 - 0.01), (w - 0.24, 0.86, 0.05), "glass")
    gbox("dest-box", (0, 2.54, l / 2 - 0.01), (1.3, 0.24, 0.06), "wl-black")
    label("dest-txt", "42  MILLBROOK", (0, 2.54, l / 2 + 0.03), 0.14, "wl-gold")
    gbox("bumper", (0, 0.56, l / 2 + 0.04), (w + 0.06, 0.18, 0.12), "wl-chrome")
    for sx in (-0.82, 0.82):
        gcyl(f"lamp{sx}", (sx, 0.92, l / 2 + 0.01), 0.13, 0.06, "van-lamp", 10, rot_x=math.pi / 2)


def vehicle_post_van():
    """Classic Red 1980s Small Town Post Van (front +Z)."""
    w, l = 1.75, 3.85
    for sz in (-1.15, 1.15):
        for sx in (-w / 2 + 0.04, w / 2 - 0.04):
            gcyl(f"w{sx}{sz}", (sx, 0.34, sz), 0.34, 0.20, "van-tyre", 12, rot_z=math.pi / 2)
            gcyl(f"h{sx}{sz}", (sx + (0.03 if sx > 0 else -0.03), 0.34, sz), 0.16, 0.18, "wl-chrome", 8, rot_z=math.pi / 2)
    gbox("body", (0, 1.02, -0.25), (w, 1.34, l - 0.75), "wl-post-red")
    gbox("bonnet", (0, 0.76, 1.52), (w - 0.08, 0.74, 0.85), "wl-post-red")
    gbox("windscreen", (0, 1.38, 1.14), (w - 0.20, 0.58, 0.06), "glass", rot_x=math.radians(-16))
    gbox("stripe-l", (-w / 2 - 0.01, 1.05, -0.45), (0.02, 0.14, 2.2), "wl-gold")
    gbox("stripe-r", (w / 2 + 0.01, 1.05, -0.45), (0.02, 0.14, 2.2), "wl-gold")
    gbox("grille", (0, 0.76, 1.96), (0.95, 0.34, 0.04), "wl-black")
    for sx in (-0.64, 0.64):
        gcyl(f"lamp{sx}", (sx, 0.78, 1.96), 0.11, 0.05, "van-lamp", 8, rot_x=math.pi / 2)


def vehicle_milk_float():
    """Iconic 1980s Cream-and-Blue Electric Milk Float stacked with crates of milk bottles (front +Z)."""
    w, l = 1.65, 3.6
    for sz in (-1.05, 1.05):
        for sx in (-w / 2 + 0.04, w / 2 - 0.04):
            gcyl(f"w{sx}{sz}", (sx, 0.32, sz), 0.32, 0.18, "van-tyre", 12, rot_z=math.pi / 2)
    # Flatbed deck + open-sided cab at front
    gbox("deck", (0, 0.66, -0.35), (w, 0.16, 2.35), "wl-milk-blue")
    gbox("cab-base", (0, 0.82, 1.30), (w - 0.06, 0.86, 0.96), "wl-milk-blue")
    gbox("cab-top", (0, 1.56, 1.32), (w - 0.10, 0.66, 0.88), "wl-cream")
    gbox("windscreen", (0, 1.54, 1.77), (w - 0.24, 0.54, 0.04), "glass")
    # Canopied roof over milk crates
    for sx in (-w / 2 + 0.08, w / 2 - 0.08):
        tube(f"post{sx}", (sx, 0.72, -1.45), (sx, 1.88, -1.45), 0.03, "wl-chrome")
    gbox("canopy", (0, 1.92, -0.08), (w, 0.08, 3.15), "wl-cream")
    # Stacked plastic crates full of white milk bottles!
    for ix, cx in enumerate((-0.44, 0.44)):
        for iz, cz in enumerate((-1.05, -0.38, 0.28)):
            col = "wl-milk-blue" if (ix + iz) % 2 == 0 else "wl-post-red"
            gbox(f"crate{ix}{iz}", (cx, 0.88, cz), (0.64, 0.28, 0.56), col)
            gbox(f"bottles{ix}{iz}", (cx, 1.04, cz), (0.54, 0.14, 0.46), "wl-white")


def prop_street_kiosk():
    """1980s Corner Newspaper & Sweets Kiosk ('CHRONICLE NEWS')."""
    w, d, h = 2.6, 1.9, 2.45
    gbox("body", (0, h / 2, 0), (w, h, d), "wl-bus-green")
    gbox("counter", (0, 1.02, d / 2 + 0.14), (w - 0.2, 0.08, 0.34), "wood")
    gbox("hatch-open", (0, 1.55, d / 2 - 0.02), (w - 0.36, 0.96, 0.08), "wl-black")
    gbox("fascia", (0, h - 0.20, d / 2 + 0.06), (w + 0.08, 0.38, 0.08), "wl-post-red")
    label("kiosk-txt", "CHRONICLE NEWS", (0, h - 0.20, d / 2 + 0.11), 0.18, "wl-white")
    gbox("roof", (0, h + 0.08, 0.12), (w + 0.45, 0.12, d + 0.65), "wl-slate", rot_x=math.radians(8))
    # Stacked newspapers on front ledge
    for nx in (-0.7, -0.15, 0.45):
        gbox(f"news{nx}", (nx, 1.12, d / 2 + 0.12), (0.38, 0.14, 0.26), "wl-white")


def prop_picnic_blanket():
    """Red-and-cream gingham picnic blanket with woven wicker basket and sandwiches."""
    gbox("blanket", (0, 0.02, 0), (2.2, 0.03, 1.8), "wl-cream")
    for i in range(4):
        gbox(f"sx{i}", (-0.75 + i * 0.50, 0.038, 0), (0.24, 0.01, 1.78), "wl-gingham")
    for i in range(3):
        gbox(f"sz{i}", (0, 0.042, -0.58 + i * 0.58), (2.18, 0.01, 0.24), "wl-gingham")
    gbox("basket", (0.45, 0.20, -0.25), (0.56, 0.34, 0.38), "wl-bread")
    gbox("lid", (0.45, 0.38, -0.25), (0.58, 0.05, 0.40), "wl-bread")
    gcyl("thermos", (-0.35, 0.04, 0.22), 0.06, 0.26, "wl-teal", 10)


def prop_wheelbarrow():
    """Rustic steel-and-timber garden wheelbarrow with soil mound and green watering can."""
    gbox("tray", (0, 0.52, 0.05), (0.62, 0.30, 0.86), "wl-teal")
    gbox("dirt", (0, 0.66, 0.05), (0.52, 0.14, 0.72), "wl-stone-dark")
    gcyl("wheel", (0, 0.22, 0.62), 0.22, 0.08, "van-tyre", 12, rot_z=math.pi / 2)
    for sx in (-0.26, 0.26):
        tube(f"hdl{sx}", (sx, 0.44, -0.82), (sx, 0.24, 0.62), 0.026, "wood")
        tube(f"leg{sx}", (sx, 0.0, -0.32), (sx, 0.40, -0.22), 0.022, "wl-slate")
    # Green watering can beside barrow
    gcyl("can", (0.62, 0.0, -0.15), 0.13, 0.28, "wl-bus-green", 10)
    tube("spout", (0.62, 0.08, -0.05), (0.62, 0.32, 0.22), 0.022, "wl-bus-green")


PROPS = {
    "landmark.town-hall": (landmark_town_hall, "Town Hall", "Sandstone and brick municipal Town Hall with classical columned portico, cupola, and tall civic flagpole.", "ground, bottom centre; front +Z", False),
    "landmark.bakery": (landmark_bakery, "Mavis's Corner Bakery", "Terracotta-and-cream corner bakery with striped awning, brick bakehouse chimney, and fresh loaves in the window.", "ground, bottom centre; front +Z", False),
    "landmark.radio-mast-hill": (landmark_radio_mast_hill, "Hilltop Broadcast Radio Mast", "18 m red-and-white guyed lattice broadcast mast with hilltop equipment hut, dish, and aviation warning beacon.", "ground, bottom centre; front +Z", False),
    "landmark.bridge-pier": (landmark_bridge_pier, "Farland Timber Fishing Pier", "Weathered oak harbour pier on timber pilings with rope railings and brass-capped mooring bollards.", "ground, bottom centre; front +Z", False),
    "landmark.stone-well": (landmark_stone_well, "Village Wishing Well", "Old sandstone village wishing well with pitched tiled roof, wooden windlass, and hanging oak bucket.", "ground, bottom centre; front +Z", False),
    "landmark.war-memorial": (landmark_war_memorial, "Village Stone Obelisk", "Stepped carved sandstone village obelisk memorial with slate plaque and mossy poppy wreath.", "ground, bottom centre; front +Z", False),
    "landmark.greenhouse": (landmark_greenhouse, "Timber & Glass Greenhouse", "Brick-base glasshouse with white timber mullions, potting benches, and lush green tomato plants inside.", "ground, bottom centre; front +Z", False),
    "animal.sheep": (animal_sheep, "Flock of Grazing Sheep", "Cluster of three fluffy white low-poly pasture sheep with black faces and legs.", "ground, bottom centre; front +Z", False),
    "animal.cow": (animal_cow, "Friesian Dairy Cow", "Black-and-white Friesian meadow cow with pink muzzle and swishing tail.", "ground, bottom centre; front +Z", False),
    "animal.cat-street": (animal_cat_street, "Tuxedo Street Cat on Wall", "Friendly tuxedo cat perched neatly atop a brick garden gate pillar.", "ground, bottom centre; front +Z", False),
    "vehicle.bus-80s": (vehicle_bus_80s, "1980s Country Bus (Route 42)", "Green-and-cream single-decker country bus with illuminated 42 MILLBROOK destination blind.", "ground, bottom centre; front +Z", False),
    "vehicle.post-van": (vehicle_post_van, "Classic Red Post Van", "1980s red small-town mail van with gold stripe and rounded bonnet.", "ground, bottom centre; front +Z", False),
    "vehicle.milk-float": (vehicle_milk_float, "Electric Milk Float", "Cream-and-blue 1980s electric milk float loaded with red and blue crates of white milk bottles.", "ground, bottom centre; front +Z", False),
    "prop.street-kiosk": (prop_street_kiosk, "Chronicle Newspaper Kiosk", "Green timber corner newsstand with CHRONICLE NEWS sign and stacks of morning newspapers.", "ground, bottom centre; front +Z", False),
    "prop.picnic-blanket": (prop_picnic_blanket, "Gingham Picnic Blanket", "Red-and-cream gingham blanket spread on the grass with wicker picnic basket and thermos.", "ground, bottom centre; front +Z", False),
    "prop.wheelbarrow": (prop_wheelbarrow, "Garden Wheelbarrow & Can", "Teal steel garden wheelbarrow loaded with soil beside a green watering can.", "ground, bottom centre; front +Z", False),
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
    print(f"WORLDLIFE OK {len(results)} props")
