"""Pack 6: Countryside Wonders, Roadside Rest Stops & Living Wildlife (WORLD-PACK2).

    blender -b --factory-startup --python tools/models/wilderness.py -- all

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
from town import G, S, M, gable_roof, label  # noqa: E402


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
    "wd-granite": (0.56, 0.56, 0.53),
    "wd-granite-dk": (0.40, 0.40, 0.38),
    "wd-moss": (0.28, 0.48, 0.22),
    "wd-ivy": (0.22, 0.42, 0.18),
    "wd-tent-org": (0.90, 0.44, 0.14),
    "wd-tent-teal": (0.16, 0.52, 0.52),
    "wd-ember": (0.98, 0.46, 0.10),
    "wd-brick": (0.62, 0.30, 0.22),
    "wd-cream": (0.94, 0.91, 0.83),
    "wd-slate": (0.27, 0.30, 0.34),
    "wd-galv": (0.72, 0.75, 0.78),
    "wd-steel": (0.42, 0.45, 0.48),
    "wd-apple-r": (0.82, 0.16, 0.14),
    "wd-apple-g": (0.44, 0.72, 0.22),
    "wd-horse": (0.52, 0.26, 0.14),
    "wd-horse-dk": (0.20, 0.12, 0.08),
    "wd-deer": (0.64, 0.42, 0.24),
    "wd-antler": (0.84, 0.78, 0.66),
    "wd-fox": (0.86, 0.36, 0.12),
    "wd-white": (0.95, 0.95, 0.92),
    "wd-duck-grn": (0.14, 0.42, 0.24),
    "wd-duck-brn": (0.56, 0.42, 0.28),
    "wd-brass": (0.88, 0.72, 0.24),
    "wd-bark": (0.40, 0.26, 0.16),
    "wd-cutwood": (0.82, 0.68, 0.46),
})


def landmark_stone_circle():
    """Ancient Standing Stone Circle ('The Seven Sisters') — 7 moss-flecked megaliths & altar stone."""
    r = 4.6
    heights = (3.4, 2.8, 3.8, 2.5, 3.6, 3.1, 2.9)
    tilts = (0.06, -0.09, 0.04, 0.11, -0.05, 0.08, -0.07)
    for i in range(7):
        ang = i * 2 * math.pi / 7
        sx, sz = math.sin(ang) * r, math.cos(ang) * r
        h = heights[i]
        gbox(f"stone{i}", (sx, h / 2 - 0.15, sz), (1.15, h, 0.72), "wd-granite", rot_y=ang, rot_z=tilts[i])
        gbox(f"moss{i}", (sx, h - 0.35, sz), (0.95, 0.35, 0.62), "wd-moss", rot_y=ang, rot_z=tilts[i])
    # Central fallen altar slab
    gbox("altar", (0, 0.32, 0), (2.2, 0.64, 1.35), "wd-granite-dk", rot_y=0.35)
    gbox("altar-moss", (0.2, 0.66, 0.1), (1.4, 0.06, 0.8), "wd-moss", rot_y=0.35)


def landmark_ruined_tower():
    """Mossy Ruined Medieval Stone Watchtower (8.8 m tall) with jagged battlements & creeping ivy."""
    gcyl("base", (0, 0.0, 0), 2.95, 1.2, "wd-granite-dk", 12)
    gcyl("shaft", (0, 1.2, 0), 2.55, 5.8, "wd-granite", 12, r2=2.35)
    # Jagged ruined battlements (some merlons missing!)
    for i in range(10):
        if i in (2, 5, 6):
            continue
        ang = i * 2 * math.pi / 10
        mx, mz = math.sin(ang) * 2.18, math.cos(ang) * 2.18
        mh = 1.4 if i % 2 == 0 else 0.85
        gbox(f"merlon{i}", (mx, 7.0 + mh / 2, mz), (0.95, mh, 0.55), "wd-granite", rot_y=ang)
    # Dark arched entry + arrow slits + creeping ivy patches
    gbox("arch", (0, 1.35, 2.52), (1.25, 2.25, 0.35), "ink")
    gbox("slit1", (1.6, 4.4, 1.9), (0.24, 0.95, 0.25), "ink", rot_y=0.7)
    gbox("slit2", (-1.8, 5.2, 1.7), (0.24, 0.95, 0.25), "ink", rot_y=-0.8)
    for px, py, pz, s in ((-2.3, 2.6, 1.2, 1.4), (2.2, 4.2, -1.1, 1.6), (-1.4, 6.2, -2.0, 1.1)):
        gbox(f"ivy{px}", (px, py, pz), (s, s * 1.1, 0.35), "wd-ivy")
    # Fallen masonry rubble stones beside base
    for rx, rz, rs in ((-3.4, 1.4, 0.75), (-2.8, 2.4, 0.55), (3.1, -1.2, 0.65)):
        gbox(f"rub{rx}", (rx, rs * 0.4, rz), (rs * 1.2, rs * 0.8, rs), "wd-granite-dk", rot_y=rx)


def landmark_campsite():
    """1980s Woodland Campsite with orange & teal A-frame tents, crackling campfire ring & camp chairs."""
    # Orange A-frame tent (-2.4, 0, -1.0)
    def tent(prefix, ox, oz, ry, col):
        c, s = math.cos(ry), math.sin(ry)
        def P(dx, dy, dz):
            return (ox + dx * c + dz * s, dy, oz - dx * s + dz * c)
        gbox(f"{prefix}-fl", P(0, 0.04, 0), (1.9, 0.08, 2.5), "wd-slate", rot_y=ry)
        gbox(f"{prefix}-l", P(-0.52, 0.78, 0), (0.08, 1.68, 2.55), col, rot_y=ry, rot_z=math.radians(-32))
        gbox(f"{prefix}-r", P(0.52, 0.78, 0), (0.08, 1.68, 2.55), col, rot_y=ry, rot_z=math.radians(32))
        gbox(f"{prefix}-bk", P(0, 0.68, -1.22), (1.45, 1.30, 0.06), col, rot_y=ry)
        tube(f"{prefix}-pf", P(0, 0.0, 1.24), P(0, 1.48, 1.24), 0.025, "wd-galv")
    tent("t1", -2.3, -1.1, 0.42, "wd-tent-org")
    tent("t2", 2.4, -1.3, -0.52, "wd-tent-teal")

    # Central stone campfire ring + logs + glowing ember core
    for i in range(9):
        ang = i * 2 * math.pi / 9
        gbox(f"cst{i}", (math.sin(ang) * 0.68, 0.14, 0.8 + math.cos(ang) * 0.68), (0.34, 0.26, 0.28), "wd-granite-dk", rot_y=ang)
    gbox("log1", (0, 0.16, 0.8), (0.85, 0.14, 0.16), "wd-bark", rot_y=0.5)
    gbox("log2", (0, 0.18, 0.8), (0.85, 0.14, 0.16), "wd-bark", rot_y=-0.6)
    gcyl("ember", (0, 0.12, 0.8), 0.36, 0.22, "wd-ember", 8, r2=0.10)
    # Two timber log benches around fire
    gbox("seat1", (-1.55, 0.26, 1.55), (1.5, 0.32, 0.36), "wd-bark", rot_y=-0.65)
    gbox("seat2", (1.55, 0.26, 1.55), (1.5, 0.32, 0.36), "wd-bark", rot_y=0.65)


def landmark_signal_box():
    """Old Two-Storey Valley Railway Signal Box with wrap-around upper windows & semaphore arm."""
    w, d = 5.4, 3.8
    # Brick lower locking room + cream timber glazed upper operating floor
    gbox("base", (0, 1.25, 0), (w, 2.5, d), "wd-brick")
    gbox("sill", (0, 2.56, 0), (w + 0.18, 0.16, d + 0.18), "wd-cream")
    gbox("upper-gl", (0, 3.35, 0), (w - 0.16, 1.42, d - 0.16), "glass")
    # Timber corner mullions & roof overhang
    for sx in (-w / 2 + 0.10, 0, w / 2 - 0.10):
        for sz in (-d / 2 + 0.10, d / 2 - 0.10):
            gbox(f"mull{sx}{sz}", (sx, 3.35, sz), (0.14, 1.48, 0.14), "wd-cream")
    gable_roof("roof", 0, 0, 4.10, w + 0.7, d + 0.7, 1.35, "wd-slate", end_colour="wd-cream", thick=0.12, wall_w=w, wall_d=d)
    # Nameboard across front
    gbox("name-bg", (0, 2.60, d / 2 + 0.14), (3.6, 0.42, 0.06), "wd-slate")
    label("name-txt", "VALLEY JUNCTION", (0, 2.60, d / 2 + 0.19), 0.20, "wd-white")
    # External wooden stair up the right side
    tube("stair-r", (w / 2 + 0.55, 0.0, 1.6), (w / 2 + 0.55, 2.55, -0.6), 0.10, "wood")
    gbox("landing", (w / 2 + 0.55, 2.52, -0.95), (1.1, 0.12, 1.2), "wood")
    # Tall red-and-white semaphore signal post beside box
    gbox("sig-post", (-w / 2 - 1.2, 3.4, 0.6), (0.20, 6.8, 0.20), "wd-white")
    gbox("sig-arm", (-w / 2 - 0.55, 6.1, 0.72), (1.35, 0.24, 0.05), "wd-apple-r", rot_z=math.radians(18))


def landmark_wind_pump():
    """9 m Galvanised Farm Wind-Pump Mill with spinning multi-blade rotor-pivot & water trough."""
    h = 7.8
    for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        tube(f"leg{sx}{sz}", (sx * 1.15, 0.0, sz * 1.15), (sx * 0.24, h, sz * 0.24), 0.065, "wd-steel", 6)
    for frac in (0.28, 0.56, 0.82):
        y = h * frac
        r = 1.15 * (1 - frac) + 0.24 * frac
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            tube(f"br{frac}_{a}", (a[0] * r, y, a[1] * r), (b[0] * r, y, b[1] * r), 0.035, "wd-steel", 5)
    # Tail vane & water trough at base
    gbox("head", (0, h + 0.18, 0), (0.45, 0.42, 0.72), "wd-steel")
    gbox("tail-vane", (0, h + 0.25, -1.65), (0.06, 0.72, 1.45), "wd-apple-r")
    tube("tail-arm", (0, h + 0.22, -0.2), (0, h + 0.22, -1.4), 0.04, "wd-steel")
    gbox("trough", (1.9, 0.34, 0.0), (1.8, 0.68, 0.88), "wd-galv")

    # Multi-blade rotor wheel joined into 'rotor-pivot' at (0, h+0.18, 0.56)
    parts = [gcyl("hub", (0, h + 0.18, 0.56), 0.18, 0.28, "wd-apple-r", 10, rot_x=math.pi / 2)]
    for i in range(10):
        ang = i * 2 * math.pi / 10
        dx, dy = math.cos(ang), math.sin(ang)
        parts.append(gbox(f"blade{i}", (dx * 0.92, h + 0.18 + dy * 0.92, 0.62), (1.32, 0.30, 0.04), "wd-galv", rot_z=ang))
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    rotor = bpy.context.active_object
    rotor.name = "rotor-pivot"
    bpy.context.scene.cursor.location = G(0, h + 0.18, 0.56)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def landmark_orchard_shed():
    """Apple Orchard Cider Shed with lean-to porch and crates brimming with red & green apples."""
    w, d, h = 4.6, 3.6, 2.8
    gbox("body", (0, h / 2, -0.3), (w, h, d), "wd-bark")
    gable_roof("roof", 0, -0.3, h, w + 0.4, d + 0.5, 1.1, "wd-galv", end_colour="wd-bark", thick=0.10, wall_w=w, wall_d=d)
    gbox("door", (-1.1, 1.05, d / 2 - 0.26), (1.0, 2.05, 0.08), "wd-moss")
    gbox("porch-roof", (0, 2.42, d / 2 + 0.55), (w + 0.2, 0.08, 1.55), "wd-galv", rot_x=math.radians(14))
    for sx in (-w / 2 + 0.15, w / 2 - 0.15):
        gbox(f"ppost{sx}", (sx, 1.12, d / 2 + 1.15), (0.12, 2.24, 0.12), "wood")
    # Crates of red & green apples lined under porch
    for i, (cx, col) in enumerate(((0.35, "wd-apple-r"), (1.15, "wd-apple-g"), (1.85, "wd-apple-r"))):
        gbox(f"crate{i}", (cx, 0.24, d / 2 + 0.55), (0.64, 0.44, 0.52), "wd-cutwood")
        gbox(f"ap{i}", (cx, 0.48, d / 2 + 0.55), (0.54, 0.14, 0.42), col)


def landmark_rest_shelter():
    """Timber Shingled Roadside Picnic & Regional Map Shelter for long country drives."""
    w, d, h = 4.2, 3.0, 2.4
    gbox("pad", (0, 0.06, 0), (w + 0.5, 0.12, d + 0.5), "wd-granite")
    for sx in (-w / 2 + 0.14, w / 2 - 0.14):
        for sz in (-d / 2 + 0.14, d / 2 - 0.14):
            gbox(f"post{sx}{sz}", (sx, h / 2 + 0.06, sz), (0.16, h, 0.16), "wd-bark")
    gable_roof("roof", 0, 0, h + 0.06, w + 0.6, d + 0.6, 1.05, "wd-slate", end_colour="wd-bark", thick=0.10, wall_w=w, wall_d=d)
    # Built-in picnic table + regional map board on back wall
    gbox("top", (0, 0.78, 0.18), (2.2, 0.08, 0.85), "wood")
    for sz in (-0.42, 0.78):
        gbox(f"seat{sz}", (0, 0.46, sz), (2.2, 0.06, 0.30), "wood")
    gbox("map-frame", (0, 1.48, -d / 2 + 0.14), (2.1, 1.15, 0.10), "wd-bark")
    gbox("map-face", (0, 1.48, -d / 2 + 0.20), (1.92, 0.96, 0.03), "wd-cream")


def animal_horse():
    """Chestnut Pasture Horse with dark mane, white blaze & tail."""
    gbox("torso", (0, 1.18, 0), (0.64, 0.62, 1.52), "wd-horse")
    gbox("neck", (0, 1.56, 0.78), (0.34, 0.66, 0.36), "wd-horse", rot_x=math.radians(26))
    gbox("mane", (0, 1.66, 0.64), (0.10, 0.62, 0.14), "wd-horse-dk", rot_x=math.radians(26))
    gbox("head", (0, 1.84, 1.10), (0.28, 0.32, 0.56), "wd-horse", rot_x=math.radians(18))
    gbox("blaze", (0, 1.88, 1.38), (0.10, 0.22, 0.04), "wd-white", rot_x=math.radians(18))
    for sx in (-0.11, 0.11):
        gbox(f"ear{sx}", (sx, 2.04, 0.92), (0.06, 0.16, 0.08), "wd-horse")
    for sx in (-0.21, 0.21):
        for sz in (-0.56, 0.56):
            gbox(f"leg{sx}{sz}", (sx, 0.45, sz), (0.12, 0.90, 0.13), "wd-horse")
            gbox(f"hoof{sx}{sz}", (sx, 0.05, sz), (0.13, 0.10, 0.14), "wd-horse-dk")
    tube("tail", (0, 1.36, -0.76), (0, 0.68, -0.94), 0.055, "wd-horse-dk")


def animal_deer():
    """Graceful Woodland Red Stag with branching cream antlers."""
    gbox("torso", (0, 1.02, 0), (0.46, 0.48, 1.24), "wd-deer")
    gbox("rump", (0, 1.04, -0.60), (0.36, 0.32, 0.10), "wd-white")
    gbox("neck", (0, 1.38, 0.62), (0.24, 0.58, 0.26), "wd-deer", rot_x=math.radians(20))
    gbox("head", (0, 1.66, 0.86), (0.22, 0.24, 0.42), "wd-deer")
    for sx in (-0.16, 0.16):
        for sz in (-0.46, 0.46):
            gbox(f"leg{sx}{sz}", (sx, 0.40, sz), (0.08, 0.80, 0.09), "wd-deer")
    # Branching antlers
    for sx in (-1, 1):
        tube(f"ant-m{sx}", (sx * 0.07, 1.76, 0.78), (sx * 0.34, 2.18, 0.66), 0.022, "wd-antler", 6)
        tube(f"ant-t1{sx}", (sx * 0.20, 1.98, 0.72), (sx * 0.18, 2.26, 0.84), 0.016, "wd-antler", 5)
        tube(f"ant-t2{sx}", (sx * 0.28, 2.08, 0.68), (sx * 0.44, 2.28, 0.76), 0.016, "wd-antler", 5)


def animal_ducks():
    """Cluster of three pond mallard ducks & green bulrush cattail reeds."""
    spots = ((0, 0, 0.3, True), (-0.75, 0.45, -0.9, False), (0.72, -0.35, 1.8, True))
    for i, (ox, oz, ry, drake) in enumerate(spots):
        gbox(f"body{i}", (ox, 0.14, oz), (0.22, 0.16, 0.40), "wd-duck-brn", rot_y=ry)
        gbox(f"head{i}", (ox + math.sin(ry) * 0.18, 0.28, oz + math.cos(ry) * 0.18), (0.12, 0.14, 0.14), "wd-duck-grn" if drake else "wd-duck-brn", rot_y=ry)
        gbox(f"beak{i}", (ox + math.sin(ry) * 0.28, 0.26, oz + math.cos(ry) * 0.28), (0.06, 0.04, 0.10), "wd-brass", rot_y=ry)
    for rx, rz, rh in ((-1.1, -0.5, 1.15), (-0.95, -0.65, 0.95), (1.05, 0.55, 1.05)):
        tube(f"reed{rx}", (rx, 0.0, rz), (rx + 0.05, rh, rz), 0.02, "wd-moss", 5)
        gcyl(f"cat{rx}", (rx + 0.04, rh - 0.22, rz), 0.042, 0.18, "wd-horse-dk", 6)


def animal_fox():
    """Cheeky Red Town Fox with white-tipped bushy tail & alert pointed ears."""
    gbox("torso", (0, 0.34, 0), (0.24, 0.24, 0.62), "wd-fox")
    gbox("chest", (0, 0.32, 0.28), (0.20, 0.18, 0.12), "wd-white")
    gbox("head", (0, 0.48, 0.38), (0.22, 0.19, 0.26), "wd-fox")
    gbox("snout", (0, 0.44, 0.56), (0.10, 0.09, 0.16), "wd-fox")
    for sx in (-0.08, 0.08):
        gbox(f"ear{sx}", (sx, 0.62, 0.34), (0.06, 0.13, 0.06), "wd-horse-dk")
        for sz in (-0.22, 0.22):
            gbox(f"leg{sx}{sz}", (sx, 0.12, sz), (0.06, 0.24, 0.06), "wd-horse-dk")
    gbox("tail", (0, 0.34, -0.50), (0.14, 0.14, 0.46), "wd-fox", rot_x=math.radians(14))
    gbox("tail-tip", (0, 0.38, -0.74), (0.13, 0.13, 0.16), "wd-white", rot_x=math.radians(14))


def prop_wood_pile():
    """Roofed Timber Log Store stacked with split firewood beside a chopping stump."""
    gbox("back", (0, 0.72, -0.34), (1.85, 1.44, 0.08), "wd-bark")
    for sx in (-0.88, 0.88):
        gbox(f"side{sx}", (sx, 0.72, 0), (0.08, 1.44, 0.72), "wd-bark")
    gbox("roof", (0, 1.50, 0.04), (2.05, 0.09, 0.96), "wd-slate", rot_x=math.radians(12))
    # Rows of split firewood logs
    for row in range(4):
        for col in range(6):
            lx = -0.68 + col * 0.27 + (0.05 if row % 2 else 0)
            ly = 0.18 + row * 0.22
            gcyl(f"log{row}_{col}", (lx, ly, 0.0), 0.10, 0.56, "wd-cutwood" if (row + col) % 2 == 0 else "wd-bark", 7, rot_x=math.pi / 2)
    gcyl("stump", (1.42, 0.0, 0.22), 0.24, 0.52, "wd-bark", 10)
    gcyl("stump-top", (1.42, 0.52, 0.22), 0.22, 0.02, "wd-cutwood", 10)


def prop_milk_churns():
    """Raised Timber Roadside Dairy Stand holding three gleaming silver galvanised milk churns."""
    gbox("deck", (0, 0.74, 0), (1.65, 0.10, 0.92), "wood")
    for sx in (-0.72, 0.72):
        for sz in (-0.36, 0.36):
            gbox(f"leg{sx}{sz}", (sx, 0.37, sz), (0.11, 0.74, 0.11), "wd-bark")
    for cx, cz in ((-0.46, 0.0), (0.04, 0.08), (0.50, -0.06)):
        gcyl(f"ch-b{cx}", (cx, 0.79, cz), 0.16, 0.44, "wd-galv", 12)
        gcyl(f"ch-n{cx}", (cx, 1.23, cz), 0.16, 0.14, "wd-galv", 12, r2=0.10)
        gcyl(f"ch-l{cx}", (cx, 1.37, cz), 0.12, 0.06, "wd-steel", 10)


def prop_lookout_scope():
    """Brass Hilltop Coin Telescope mounted on a carved stone viewpoint column."""
    gcyl("base", (0, 0.0, 0), 0.42, 0.18, "wd-granite-dk", 10)
    gcyl("col", (0, 0.18, 0), 0.18, 1.12, "wd-granite", 10)
    gcyl("yoke", (0, 1.30, 0), 0.10, 0.18, "wd-brass", 8)
    gcyl("barrel-b", (0, 1.54, -0.10), 0.065, 0.38, "wd-brass", 12, rot_x=math.pi / 2)
    gcyl("barrel-f", (0, 1.54, 0.22), 0.095, 0.34, "wd-brass", 12, rot_x=math.pi / 2)
    gcyl("lens", (0, 1.54, 0.39), 0.082, 0.03, "glass", 10, rot_x=math.pi / 2)


PROPS = {
    "landmark.stone-circle": (landmark_stone_circle, "Ancient Standing Stone Circle", "Seven moss-flecked granite megaliths standing in a hilltop circle around a weathered altar slab.", "ground, bottom centre; front +Z", False),
    "landmark.ruined-tower": (landmark_ruined_tower, "Ruined Stone Watchtower", "Crumbling 8.8 m medieval stone watchtower with jagged battlements, creeping ivy, and fallen masonry.", "ground, bottom centre; front +Z", False),
    "landmark.campsite": (landmark_campsite, "1980s Woodland Campsite", "Orange and teal canvas A-frame tents pitched around a stone campfire ring with glowing embers and log benches.", "ground, bottom centre; front +Z", False),
    "landmark.signal-box": (landmark_signal_box, "Old Valley Railway Signal Box", "Two-storey brick-and-cream timber railway signal box with wrap-around windows, stairs, and red semaphore arm.", "ground, bottom centre; front +Z", False),
    "landmark.wind-pump": (landmark_wind_pump, "Farm Galvanised Wind-Pump Mill", "Lattice steel farm wind-pump tower with spinning 10-blade rotor-pivot, red tail vane, and water trough.", "ground, bottom centre; front +Z", False),
    "landmark.orchard-shed": (landmark_orchard_shed, "Apple Orchard Cider Shed", "Weathered timber orchard shed with galvanised awning and wooden crates piled with red and green apples.", "ground, bottom centre; front +Z", False),
    "landmark.rest-shelter": (landmark_rest_shelter, "Roadside Picnic & Map Shelter", "Timber shingled countryside rest pavilion with built-in picnic table and painted regional map board.", "ground, bottom centre; front +Z", False),
    "animal.horse": (animal_horse, "Chestnut Pasture Horse", "Warm chestnut meadow horse with dark mane, white blaze, and flowing tail.", "ground, bottom centre; front +Z", False),
    "animal.deer": (animal_deer, "Woodland Red Stag", "Graceful tawny woodland stag with branching antlers standing alert near the forest edge.", "ground, bottom centre; front +Z", False),
    "animal.ducks": (animal_ducks, "Pond Mallard Ducks & Reeds", "Three painted mallard ducks nestled beside tall green bulrush cattail reeds.", "ground, bottom centre; front +Z", False),
    "animal.fox": (animal_fox, "Red Town Fox", "Russet countryside fox with white-tipped bushy tail and black-tipped pointed ears.", "ground, bottom centre; front +Z", False),
    "prop.wood-pile": (prop_wood_pile, "Split-Log Woodshed & Stump", "Roofed timber firewood store stacked with split logs beside a chopping stump.", "ground, bottom centre; front +Z", False),
    "prop.milk-churns": (prop_milk_churns, "Roadside Dairy Milk Churns", "Raised timber roadside dairy platform holding three silver galvanised milk churns.", "ground, bottom centre; front +Z", False),
    "prop.lookout-scope": (prop_lookout_scope, "Hilltop Brass Lookout Telescope", "Scenic brass viewing telescope mounted on a carved granite viewpoint column.", "ground, bottom centre; front +Z", False),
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
    print(f"WILDERNESS OK {len(results)} props")
