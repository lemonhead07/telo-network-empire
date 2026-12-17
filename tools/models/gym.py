"""Ironworks Gym building and workout equipment models for GYM1.

    blender -b --factory-startup --python tools/models/gym.py -- all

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
    "gym-brick": (0.64, 0.31, 0.23),
    "gym-cream": (0.92, 0.89, 0.80),
    "gym-teal": (0.14, 0.46, 0.48),
    "gym-iron": (0.18, 0.19, 0.21),
    "gym-steel": (0.72, 0.75, 0.78),
    "gym-rubber": (0.13, 0.13, 0.14),
    "gym-plate-red": (0.76, 0.17, 0.15),
    "gym-plate-blue": (0.18, 0.36, 0.68),
    "gym-plate-gold": (0.90, 0.72, 0.16),
    "gym-leather": (0.58, 0.16, 0.14),
    "gym-chalkboard": (0.14, 0.26, 0.18),
    "gym-mirror": (0.72, 0.82, 0.88),
    "gym-wood": (0.68, 0.50, 0.30),
    "gym-roof": (0.34, 0.38, 0.42),
    "gym-water": (0.48, 0.76, 0.90),
    "gym-led": (0.24, 0.92, 0.42),
    "gym-amber": (0.95, 0.66, 0.16),
    "gym-brass": (0.88, 0.72, 0.24),
    "gym-mahogany": (0.34, 0.16, 0.10),
    "gym-white": (0.95, 0.95, 0.92),
    "stone-dark": (0.48, 0.46, 0.42),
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


def building_gym():
    """Main Street Ironworks Gym: walkable 11 x 8 x 4.2 m 1980s small-town athletics hall."""
    w, d, h, th = 11.0, 8.0, 4.2, 0.26
    door_w, door_h = 2.2, 2.45

    # Concrete plinth & polished timber gym floor + lifting rubber mats
    gbox("plinth", (0, -0.14, 0), (w + 0.3, 0.28, d + 0.3), "stone-dark")
    gbox("floor", (0, 0.04, 0), (w - 0.12, 0.08, d - 0.12), "gym-wood")
    gbox("mat-west", (-3.1, 0.09, -1.2), (3.6, 0.025, 4.2), "gym-rubber")
    gbox("mat-east", (3.1, 0.09, -1.2), (3.4, 0.025, 3.6), "gym-rubber")
    gbox("runner-mat", (0, 0.09, 2.2), (2.4, 0.02, 2.8), "gym-teal")

    # Hollow exterior brick walls with wide front doorway (+Z)
    gbox("wall-back", (0, h / 2, -d / 2 + th / 2), (w, h, th), "gym-brick")
    for s in (-1, 1):
        gbox(f"wall-side{s}", (s * (w / 2 - th / 2), h / 2, 0), (th, h, d - 2 * th), "gym-brick")
    side_w = (w - door_w) / 2
    gbox("wall-front-l", (-w / 2 + side_w / 2, h / 2, d / 2 - th / 2), (side_w, h, th), "gym-brick")
    gbox("wall-front-r", (w / 2 - side_w / 2, h / 2, d / 2 - th / 2), (side_w, h, th), "gym-brick")
    gbox("wall-front-top", (0, (h + door_h) / 2, d / 2 - th / 2), (door_w, h - door_h, th), "gym-brick")

    # Cream interior plaster lining on back & side walls (inset slightly so no z-fighting)
    gbox("in-back", (0, h / 2, -d / 2 + th + 0.015), (w - 2 * th - 0.04, h - 0.2, 0.02), "gym-cream")
    for s in (-1, 1):
        gbox(f"in-side{s}", (s * (w / 2 - th - 0.015), h / 2, 0), (0.02, h - 0.2, d - 2 * th - 0.04), "gym-cream")
        # Teal waist stripe inside
        gbox(f"stripe-side{s}", (s * (w / 2 - th - 0.03), 1.15, 0), (0.015, 0.14, d - 2 * th - 0.06), "gym-teal")
    gbox("stripe-back", (0, 1.15, -d / 2 + th + 0.03), (w - 2 * th - 0.06, 0.14, 0.015), "gym-teal")

    # Interior gym wall mirror on west lifting wall
    gbox("mirror-frame", (-w / 2 + th + 0.04, 1.65, -1.2), (0.04, 1.55, 3.2), "gym-iron")
    gbox("mirror-glass", (-w / 2 + th + 0.065, 1.65, -1.2), (0.015, 1.42, 3.06), "gym-mirror")

    # Exterior brick pilasters & cream fascia banner across front
    for px in (-w / 2 + 0.18, -door_w / 2 - 0.14, door_w / 2 + 0.14, w / 2 - 0.18):
        gbox(f"pilaster{px}", (px, h / 2, d / 2 + 0.04), (0.28, h, 0.10), "gym-cream")
    gbox("fascia-bg", (0, h - 0.42, d / 2 + 0.09), (w - 0.4, 0.72, 0.10), "gym-teal")
    gbox("fascia-trim-t", (0, h - 0.04, d / 2 + 0.12), (w - 0.2, 0.08, 0.14), "gym-cream")
    gbox("fascia-trim-b", (0, h - 0.80, d / 2 + 0.12), (w - 0.2, 0.08, 0.14), "gym-plate-gold")

    # Painted front signboard lettering
    label("sign-text", "IRONWORKS GYM", (0, h - 0.42, d / 2 + 0.15), 0.44, "gym-white")

    # Open double doorway framing + teal awning canopy
    gbox("door-head", (0, door_h + 0.06, d / 2 + 0.02), (door_w + 0.22, 0.12, 0.34), "gym-iron")
    for s in (-1, 1):
        gbox(f"door-jamb{s}", (s * (door_w / 2 + 0.05), door_h / 2, d / 2 + 0.02), (0.10, door_h, 0.34), "gym-iron")
        # Propped-open double glass door leaves folded inward neatly
        gbox(f"door-leaf{s}", (s * (door_w / 2 - 0.08), door_h / 2 - 0.04, d / 2 - 0.52), (0.06, door_h - 0.12, 0.92), "gym-teal")
        gbox(f"door-pane{s}", (s * (door_w / 2 - 0.08), door_h * 0.62, d / 2 - 0.52), (0.075, 1.05, 0.66), "glass")
    # Entry canopy with red & cream stripes
    for i in range(6):
        cx = -1.25 + i * 0.50
        col = "gym-plate-red" if i % 2 == 0 else "gym-cream"
        gbox(f"awning{i}", (cx, door_h + 0.28, d / 2 + 0.52), (0.50, 0.10, 0.95), col, rot_x=math.radians(14))

    # Front & side windows (flush with side walls, no protruding frames)
    for sx in (-3.3, 3.3):
        framed_window(f"win-f{sx}", sx, 2.0, d / 2 + 0.02, 2.1, 1.45, out=1, frame="gym-cream", glass="glass")
    for s in (-1, 1):
        wx = s * (w / 2 + 0.02)
        for sz in (-2.0, 1.6):
            gbox(f"win-s-fr{s}{sz}", (wx, 2.55, sz), (0.06, 1.18, 2.04), "gym-cream")
            gbox(f"win-s-gl{s}{sz}", (wx + s * 0.02, 2.55, sz), (0.03, 1.00, 1.86), "glass")
            gbox(f"win-s-mu{s}{sz}", (wx + s * 0.035, 2.55, sz), (0.02, 1.00, 0.06), "gym-cream")

    # Corrugated steel gable roof + raised skylight lantern along ridge
    gable_roof("roof", 0, 0, h, w + 0.5, d + 0.6, 1.45, "gym-roof", end_colour="gym-brick", thick=0.14, wall_w=w, wall_d=d)
    gbox("skylight-base", (0, h + 1.42, 0), (5.8, 0.36, 1.25), "gym-cream")
    gbox("skylight-glass", (0, h + 1.48, 0), (5.5, 0.22, 1.30), "glass")
    gbox("skylight-cap", (0, h + 1.66, 0), (6.1, 0.12, 1.48), "gym-roof")

    # Warm overhead industrial pendant lamps inside
    for lx in (-2.8, 2.8):
        for lz in (-1.4, 1.4):
            tube(f"cord{lx}{lz}", (lx, h + 0.4, lz), (lx, 3.55, lz), 0.015, "gym-iron")
            gcyl(f"shade{lx}{lz}", (lx, 3.45, lz), 0.28, 0.14, "gym-teal", 10)
            gcyl(f"bulb{lx}{lz}", (lx, 3.38, lz), 0.10, 0.08, "gym-white", 8)


def gym_barbell():
    """Cast-iron power squat rack, loaded Olympic barbell with coloured plates, and bench."""
    # Base H-frame
    for sx in (-0.62, 0.62):
        gbox(f"base{sx}", (sx, 0.04, 0), (0.09, 0.08, 1.30), "gym-iron")
        gbox(f"post-f{sx}", (sx, 1.08, 0.42), (0.08, 2.08, 0.08), "gym-iron")
        gbox(f"post-b{sx}", (sx, 1.08, -0.48), (0.08, 2.08, 0.08), "gym-iron")
        gbox(f"top-s{sx}", (sx, 2.10, -0.03), (0.08, 0.08, 0.98), "gym-iron")
        # Safety spotter arms
        gbox(f"spot{sx}", (sx, 0.88, -0.03), (0.06, 0.05, 0.86), "gym-steel")
        # J-hooks
        gbox(f"jhook{sx}", (sx, 1.34, 0.48), (0.09, 0.10, 0.12), "gym-plate-gold")
    gbox("cross-top", (0, 2.10, -0.48), (1.32, 0.08, 0.08), "gym-iron")
    gbox("cross-bot", (0, 0.10, -0.48), (1.32, 0.08, 0.08), "gym-iron")
    tube("chin-bar", (-0.62, 2.10, 0.42), (0.62, 2.10, 0.42), 0.022, "gym-steel")

    # Loaded barbell resting on J-hooks
    y_bar, z_bar = 1.38, 0.48
    tube("bar", (-1.05, y_bar, z_bar), (1.05, y_bar, z_bar), 0.018, "gym-steel", 10)
    for sx in (-1, 1):
        # Inner red 20kg, middle blue 15kg, outer gold 10kg plates
        for off, rad, col in ((0.72, 0.22, "gym-plate-red"), (0.79, 0.19, "gym-plate-blue"), (0.85, 0.15, "gym-plate-gold")):
            tube(f"pl{sx}{off}", (sx * (off - 0.022), y_bar, z_bar), (sx * (off + 0.022), y_bar, z_bar), rad, col, 14)

    # Flat lifting bench tucked in the rack
    gbox("bench-pad", (0, 0.44, -0.02), (0.32, 0.08, 1.12), "gym-leather")
    gbox("bench-rail", (0, 0.36, -0.02), (0.08, 0.08, 1.02), "gym-iron")
    for sz in (-0.42, 0.42):
        gbox(f"bench-leg{sz}", (0, 0.18, sz), (0.38, 0.36, 0.06), "gym-iron")


def gym_treadmill():
    """Retro 1980s chunky beige & steel motorized treadmill with glowing LED tempo strip."""
    # Running deck & rubber belt
    gbox("deck-base", (0, 0.11, 0.05), (0.74, 0.14, 1.72), "gym-cream", rot_x=math.radians(-4))
    gbox("belt", (0, 0.185, 0.08), (0.54, 0.03, 1.48), "gym-rubber", rot_x=math.radians(-4))
    # Front motor hood
    gbox("motor-hood", (0, 0.24, -0.68), (0.76, 0.26, 0.42), "gym-teal")
    gbox("vent", (0, 0.28, -0.895), (0.56, 0.12, 0.02), "gym-iron")

    # Upright console columns & handrails
    for sx in (-0.34, 0.34):
        tube(f"upright{sx}", (sx, 0.22, -0.64), (sx, 1.18, -0.58), 0.03, "gym-steel")
        tube(f"rail{sx}", (sx, 1.02, -0.58), (sx, 0.96, 0.08), 0.024, "gym-iron")
        tube(f"rail-drop{sx}", (sx, 0.96, 0.08), (sx, 0.18, 0.08), 0.022, "gym-steel")

    # Slanted retro console with green LED pace bar & red stop button
    gbox("console", (0, 1.16, -0.56), (0.74, 0.24, 0.26), "gym-cream", rot_x=math.radians(-32))
    gbox("screen", (0, 1.24, -0.49), (0.48, 0.10, 0.04), "gym-iron", rot_x=math.radians(-32))
    gbox("led-bar", (0, 1.25, -0.475), (0.38, 0.04, 0.02), "gym-led", rot_x=math.radians(-32))
    gbox("stop-btn", (0.26, 1.18, -0.47), (0.07, 0.05, 0.04), "gym-plate-red", rot_x=math.radians(-32))


def gym_pullup():
    """Steel pull-up & dip tower frame with chalk stand."""
    # Base feet & vertical posts
    for sx in (-0.54, 0.54):
        gbox(f"foot{sx}", (sx, 0.04, 0), (0.08, 0.08, 1.18), "gym-iron")
        gbox(f"post{sx}", (sx, 1.14, -0.20), (0.07, 2.20, 0.07), "gym-iron")
        # Dip handles jutting forward
        gbox(f"dip{sx}", (sx, 1.16, 0.16), (0.06, 0.06, 0.68), "gym-teal")
        gbox(f"armpad{sx}", (sx, 1.21, 0.08), (0.12, 0.05, 0.34), "gym-leather")
        # Step bar
        gbox(f"step{sx}", (sx, 0.42, 0.05), (0.06, 0.05, 0.46), "gym-steel")
    gbox("back-pad", (0, 1.42, -0.14), (0.36, 0.48, 0.08), "gym-leather")
    gbox("back-cross", (0, 1.42, -0.20), (1.12, 0.07, 0.07), "gym-iron")
    # Overhead wide-grip pull-up bar with angled ends
    tube("pull-mid", (-0.56, 2.22, -0.02), (0.56, 2.22, -0.02), 0.024, "gym-steel")
    tube("pull-l", (-0.56, 2.22, -0.02), (-0.74, 2.15, 0.06), 0.024, "gym-rubber")
    tube("pull-r", (0.56, 2.22, -0.02), (0.74, 2.15, 0.06), 0.024, "gym-rubber")
    for sx in (-0.54, 0.54):
        tube(f"arm-top{sx}", (sx, 2.22, -0.20), (sx, 2.22, -0.02), 0.026, "gym-iron")

    # Standing magnesium chalk bowl beside tower
    gcyl("chalk-base", (0.86, 0.0, 0.10), 0.18, 0.04, "gym-iron", 10)
    gcyl("chalk-stem", (0.86, 0.04, 0.10), 0.03, 0.86, "gym-steel", 8)
    gcyl("chalk-bowl", (0.86, 0.90, 0.10), 0.18, 0.12, "gym-teal", 12)
    gcyl("chalk-mound", (0.86, 0.97, 0.10), 0.14, 0.06, "gym-white", 10)


def gym_plyobox():
    """Stacked timber plyometric jump boxes, kettlebells, and wooden agility hurdle."""
    # Large 60cm timber plyo box
    gbox("plyo-lg", (-0.28, 0.30, 0.0), (0.64, 0.60, 0.54), "gym-wood")
    gbox("plyo-top", (-0.28, 0.61, 0.0), (0.66, 0.03, 0.56), "gym-rubber")
    gbox("plyo-handle-l", (-0.28, 0.42, 0.275), (0.18, 0.06, 0.02), "gym-iron")
    # Medium 45cm box beside it
    gbox("plyo-md", (0.36, 0.22, 0.04), (0.48, 0.44, 0.44), "gym-wood")
    gbox("plyo-md-top", (0.36, 0.45, 0.04), (0.50, 0.03, 0.46), "gym-teal")
    # Two cast-iron kettlebells on floor in front
    for kx, kr, col in ((-0.48, 0.11, "gym-plate-red"), (-0.18, 0.095, "gym-plate-blue")):
        gcyl(f"kb-body{kx}", (kx, 0.0, 0.46), kr, kr * 1.7, col, 10)
        tube(f"kb-hl{kx}", (kx - kr * 0.6, kr * 1.6, 0.46), (kx - kr * 0.6, kr * 2.35, 0.46), 0.018, "gym-iron")
        tube(f"kb-hr{kx}", (kx + kr * 0.6, kr * 1.6, 0.46), (kx + kr * 0.6, kr * 2.35, 0.46), 0.018, "gym-iron")
        tube(f"kb-ht{kx}", (kx - kr * 0.6, kr * 2.35, 0.46), (kx + kr * 0.6, kr * 2.35, 0.46), 0.018, "gym-iron")


def gym_chalkboard():
    """Wall-mounted timber-framed green slate gym Personal Bests & Fitness Rank chalkboard."""
    w, h = 2.0, 1.30
    gbox("slate", (0, h / 2, 0), (w, h, 0.04), "gym-chalkboard")
    gbox("frame-t", (0, h + 0.03, 0.01), (w + 0.12, 0.07, 0.07), "gym-wood")
    gbox("frame-b", (0, -0.03, 0.04), (w + 0.12, 0.07, 0.14), "gym-wood")  # chalk tray ledge
    for sx in (-1, 1):
        gbox(f"frame-s{sx}", (sx * (w / 2 + 0.03), h / 2, 0.01), (0.07, h + 0.04, 0.07), "gym-wood")
    # Chalk sticks & wooden felt duster on ledge
    gbox("duster", (-0.55, 0.03, 0.08), (0.16, 0.05, 0.06), "gym-mahogany")
    for i, cx in enumerate((0.20, 0.34, 0.46)):
        gcyl(f"chalk{i}", (cx, 0.015, 0.07), 0.012, 0.08, "gym-white" if i < 2 else "gym-plate-gold", 6)
    # Pinned yellow punch card on corner
    gbox("punch-card", (w / 2 - 0.18, h - 0.22, 0.028), (0.18, 0.24, 0.01), "gym-cream")
    gcyl("pin", (w / 2 - 0.18, h - 0.12, 0.035), 0.015, 0.02, "gym-plate-red", 8)


def gym_boombox():
    """1980s silver twin-cassette gym boombox on a timber wall shelf."""
    # Wall shelf
    gbox("shelf", (0, 0.02, 0), (0.86, 0.04, 0.32), "gym-wood")
    # Boombox body
    gbox("body", (0, 0.19, 0), (0.64, 0.30, 0.20), "gym-steel")
    gbox("trim-top", (0, 0.345, 0), (0.64, 0.02, 0.20), "gym-iron")
    # Twin speakers
    for sx in (-0.21, 0.21):
        gcyl(f"spk-ring{sx}", (sx, 0.18, 0.102), 0.105, 0.018, "gym-iron", 14, rot_x=math.pi / 2)
        gcyl(f"spk-cone{sx}", (sx, 0.18, 0.108), 0.075, 0.012, "gym-rubber", 12, rot_x=math.pi / 2)
        gcyl(f"spk-cap{sx}", (sx, 0.18, 0.114), 0.028, 0.010, "gym-steel", 10, rot_x=math.pi / 2)
    # Centre cassette deck + glowing amber radio dial
    gbox("deck", (0, 0.14, 0.104), (0.14, 0.10, 0.016), "gym-rubber")
    gbox("dial", (0, 0.26, 0.104), (0.18, 0.055, 0.014), "gym-amber")
    # Chrome carry handle + angled antenna
    for sx in (-0.22, 0.22):
        tube(f"hdl-s{sx}", (sx, 0.35, 0), (sx, 0.43, 0), 0.012, "gym-iron")
    tube("hdl-top", (-0.22, 0.43, 0), (0.22, 0.43, 0), 0.014, "gym-steel")
    tube("aerial", (0.26, 0.34, -0.06), (0.48, 0.72, -0.06), 0.006, "gym-steel")


def gym_lockers():
    """Four-door vintage teal steel gym lockers, timber changing bench, and water cooler."""
    # Four lockers
    w = 1.68
    gbox("locker-body", (-0.25, 0.94, -0.18), (w, 1.88, 0.46), "gym-teal")
    for i in range(4):
        lx = -0.25 - w / 2 + 0.21 + i * 0.42
        gbox(f"door{i}", (lx, 0.94, 0.06), (0.38, 1.78, 0.025), "gym-teal")
        gbox(f"vent-t{i}", (lx, 1.62, 0.075), (0.22, 0.10, 0.012), "gym-iron")
        gbox(f"handle{i}", (lx + 0.13, 1.02, 0.085), (0.03, 0.12, 0.03), "gym-steel")
        gbox(f"tag{i}", (lx, 1.44, 0.075), (0.08, 0.05, 0.01), "gym-cream")
    # Wooden changing bench in front
    gbox("bench-top", (-0.25, 0.44, 0.56), (1.56, 0.05, 0.36), "gym-wood")
    for sx in (-0.82, 0.32):
        gbox(f"bleg{sx}", (sx, 0.22, 0.56), (0.06, 0.44, 0.32), "gym-iron")
    # Office water cooler beside lockers
    wx = 0.88
    gbox("cooler-body", (wx, 0.48, -0.14), (0.36, 0.96, 0.36), "gym-cream")
    gbox("cooler-recess", (wx, 0.72, 0.03), (0.20, 0.24, 0.06), "gym-iron")
    gbox("tap-b", (wx - 0.04, 0.80, 0.06), (0.03, 0.03, 0.04), "gym-plate-blue")
    gbox("tap-r", (wx + 0.04, 0.80, 0.06), (0.03, 0.03, 0.04), "gym-plate-red")
    gcyl("jug", (wx, 0.96, -0.14), 0.14, 0.44, "gym-water", 12)
    gcyl("jug-cap", (wx, 1.40, -0.14), 0.05, 0.05, "gym-white", 8)


def gym_punchbag():
    """Hanging red stitched-leather heavy punching bag on a bolted wall bracket."""
    # Wall plate & steel gallows arm
    gbox("wall-plate", (0, 2.05, -0.42), (0.24, 0.62, 0.05), "gym-iron")
    tube("arm-top", (0, 2.28, -0.40), (0, 2.28, 0.12), 0.028, "gym-iron")
    tube("arm-brace", (0, 1.82, -0.40), (0, 2.28, 0.04), 0.022, "gym-iron")
    # Hanging chains
    for sx, sz in ((-0.12, 0.0), (0.12, 0.0), (0.0, -0.12), (0.0, 0.12)):
        tube(f"chain{sx}{sz}", (0, 2.26, 0.10), (sx, 1.86, 0.10 + sz), 0.008, "gym-steel")
    # Heavy bag cylinder + top/bottom caps + cream stripe
    gcyl("bag-body", (0, 0.72, 0.10), 0.19, 1.14, "gym-leather", 14)
    gcyl("bag-band", (0, 1.38, 0.10), 0.196, 0.12, "gym-cream", 14)
    gcyl("bag-cap-t", (0, 1.84, 0.10), 0.18, 0.04, "gym-iron", 12)
    gcyl("bag-cap-b", (0, 0.70, 0.10), 0.18, 0.04, "gym-iron", 12)


def gym_trophy():
    """Brass 'Local Mile Champion' trophy cup on a mahogany plinth for the HQ shelf."""
    gbox("base-b", (0, 0.03, 0), (0.14, 0.06, 0.14), "gym-mahogany")
    gbox("base-t", (0, 0.075, 0), (0.11, 0.03, 0.11), "gym-mahogany")
    gbox("plaque", (0, 0.032, 0.072), (0.09, 0.035, 0.006), "gym-brass")
    gcyl("stem", (0, 0.09, 0), 0.018, 0.07, "gym-brass", 10)
    gcyl("cup-lo", (0, 0.15, 0), 0.045, 0.06, "gym-brass", 12)
    gcyl("cup-hi", (0, 0.20, 0), 0.072, 0.09, "gym-brass", 12)
    for sx in (-1, 1):
        tube(f"h-top{sx}", (sx * 0.068, 0.27, 0), (sx * 0.10, 0.25, 0), 0.008, "gym-brass")
        tube(f"h-mid{sx}", (sx * 0.10, 0.25, 0), (sx * 0.09, 0.19, 0), 0.008, "gym-brass")
        tube(f"h-bot{sx}", (sx * 0.09, 0.19, 0), (sx * 0.046, 0.17, 0), 0.008, "gym-brass")


PROPS = {
    "building.gym": (building_gym, "Main Street Ironworks Gym", "Walkable 1980s small-town brick athletics hall with open double doors, skylight gable roof, painted sign, timber floor, rubber lifting mats, and wall mirror.", "ground, bottom centre; front +Z", False),
    "gym.barbell": (gym_barbell, "Ironworks Squat Rack & Barbell", "Cast-iron squat rack with safety arms, Olympic barbell loaded with red/blue/gold plates, and a red leather lifting bench.", "ground, bottom centre; front +Z", False),
    "gym.treadmill": (gym_treadmill, "1980s Motorized Treadmill", "Chunky retro beige-and-teal treadmill with slanted rubber belt, steel handrails, and green LED tempo bar.", "ground, bottom centre; front +Z", False),
    "gym.pullup": (gym_pullup, "Pull-Up & Dip Station", "Steel chin-up and dip tower frame with leather pads and a standing magnesium chalk bowl.", "ground, bottom centre; front +Z", False),
    "gym.plyobox": (gym_plyobox, "Plyo Jump Boxes & Kettlebells", "Timber plyometric jump boxes with rubber non-slip tops and cast-iron coloured kettlebells.", "ground, bottom centre; front +Z", False),
    "gym.chalkboard": (gym_chalkboard, "Gym PB Chalkboard", "Timber-framed green slate chalkboard with chalk tray, duster, and pinned membership punch card.", "bottom centre; front +Z", False),
    "gym.boombox": (gym_boombox, "1980s Gym Boombox", "Silver twin-cassette boombox with twin speakers, glowing amber dial, and telescoping aerial on a wooden shelf.", "bottom centre; front +Z", False),
    "gym.lockers": (gym_lockers, "Teal Gym Lockers & Water Cooler", "Four-door steel gym locker bank with wooden changing bench and blue-jug water cooler.", "ground, bottom centre; front +Z", False),
    "gym.punchbag": (gym_punchbag, "Heavy Leather Punching Bag", "Red stitched-leather punching bag hung by steel chains from a bolted wall bracket.", "ground, bottom centre; front +Z", False),
    "gym.trophy": (gym_trophy, "Local Mile Champion Trophy", "Gleaming brass cup on a mahogany plinth awarded for beating Lenny's Local Mile sprint record.", "bottom centre; front +Z", False),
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
    print(f"GYM OK {len(results)} props")
