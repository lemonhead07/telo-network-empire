"""Living street, roadside, village pit-stop, and micro-interaction models for ALIVE1.

    blender -b --factory-startup --python tools/models/streetlife.py -- all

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
    "tea-mint": (0.48, 0.76, 0.64),
    "tea-cream": (0.95, 0.92, 0.84),
    "tea-red": (0.78, 0.19, 0.16),
    "tea-gold": (0.90, 0.70, 0.22),
    "tea-chrome": (0.78, 0.80, 0.82),
    "tea-pie": (0.76, 0.50, 0.22),
    "dog-tan": (0.74, 0.52, 0.30),
    "dog-cream": (0.93, 0.88, 0.76),
    "dog-dark": (0.28, 0.19, 0.12),
    "dog-scarf": (0.80, 0.16, 0.14),
    "gull-white": (0.95, 0.95, 0.94),
    "gull-grey": (0.56, 0.60, 0.64),
    "gull-beak": (0.94, 0.74, 0.14),
    "gull-foot": (0.90, 0.44, 0.14),
    "postbox-red": (0.76, 0.12, 0.11),
    "shelter-green": (0.16, 0.36, 0.24),
    "bus-yellow": (0.92, 0.74, 0.16),
    "cone-orange": (0.95, 0.40, 0.08),
    "copper-coil": (0.78, 0.42, 0.20),
    "note-blue": (0.34, 0.60, 0.84),
    "note-pink": (0.92, 0.58, 0.66),
    "note-yellow": (0.96, 0.88, 0.42),
    "note-green": (0.44, 0.74, 0.46),
    "pint-amber": (0.84, 0.52, 0.12),
    "pint-foam": (0.97, 0.95, 0.88),
    "granite": (0.58, 0.58, 0.55),
    "stone-dark": (0.48, 0.46, 0.42),
    "cork": (0.68, 0.50, 0.30),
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


def vehicle_tea_van():
    """1980s Mobile Tea & Pie Van ('BETTY'S TEA & PIES') with open serving hatch on +Z side."""
    # Length along X (4.4 m), width along Z (2.0 m), serving counter faces +Z
    gbox("chassis", (0, 0.42, 0), (4.2, 0.24, 1.85), "ink")
    # Four wheels
    for sx in (-1.35, 1.35):
        for sz in (-0.92, 0.92):
            gcyl(f"tyre{sx}{sz}", (sx, 0.36, sz), 0.36, 0.22, "van-tyre", 14, rot_x=math.pi / 2)
            gcyl(f"hub{sx}{sz}", (sx, 0.36, sz + (0.04 if sz > 0 else -0.04)), 0.18, 0.18, "tea-chrome", 10, rot_x=math.pi / 2)

    # Lower mint body + upper cream cabin
    gbox("body-lo", (0, 0.88, 0), (4.3, 0.76, 1.96), "tea-mint")
    gbox("body-back", (-0.35, 1.72, -0.45), (3.55, 0.96, 1.05), "tea-cream")
    gbox("cab-top", (1.65, 1.66, 0), (0.95, 0.84, 1.92), "tea-cream")
    gbox("windscreen", (2.14, 1.72, 0), (0.06, 0.62, 1.62), "glass")
    gbox("grille", (2.16, 0.82, 0), (0.06, 0.34, 1.10), "tea-chrome")
    for sz in (-0.72, 0.72):
        gcyl(f"headlamp{sz}", (2.16, 0.84, sz), 0.12, 0.06, "van-lamp", 10, rot_z=math.pi / 2)
    gbox("roof", (0, 2.22, 0), (4.36, 0.12, 2.02), "tea-cream")
    gbox("roof-sign", (-0.2, 2.48, 0.65), (2.7, 0.40, 0.10), "tea-red")
    label("sign-txt", "TEA & PIES", (-0.2, 2.48, 0.71), 0.26, "tea-cream")

    # Open serving counter ledge on +Z side + propped hatch canopy with stripes
    gbox("counter", (-0.35, 1.24, 1.06), (2.65, 0.07, 0.34), "wood")
    for i in range(6):
        cx = -1.45 + i * 0.44
        col = "tea-red" if i % 2 == 0 else "tea-cream"
        gbox(f"hatch{i}", (cx, 2.04, 1.38), (0.44, 0.06, 0.86), col, rot_x=math.radians(16))
    for sx in (-1.52, 0.82):
        tube(f"strut{sx}", (sx, 1.26, 0.98), (sx, 1.96, 1.68), 0.015, "tea-chrome")

    # Inside counter props: shiny steel tea urn, warm glass pie cabinet, mugs
    gcyl("urn", (-1.10, 1.28, 0.56), 0.18, 0.52, "tea-chrome", 12)
    gcyl("urn-lid", (-1.10, 1.80, 0.56), 0.19, 0.05, "tea-red", 12)
    gbox("pie-cab", (0.15, 1.54, 0.58), (0.72, 0.52, 0.44), "tea-chrome")
    gbox("pie-glass", (0.15, 1.54, 0.81), (0.64, 0.42, 0.03), "glass")
    for px in (-0.06, 0.15, 0.36):
        gcyl(f"pie{px}", (px, 1.42, 0.60), 0.08, 0.05, "tea-pie", 10)
    for mx in (-0.64, -0.46):
        gcyl(f"mug{mx}", (mx, 1.28, 1.04), 0.045, 0.10, "tea-gold", 8)

    # Sidewalk A-frame chalkboard menu beside van
    gbox("board-f", (1.68, 0.44, 1.44), (0.58, 0.82, 0.05), "ink", rot_x=math.radians(-12))
    gbox("board-b", (1.68, 0.44, 1.22), (0.58, 0.82, 0.05), "wood", rot_x=math.radians(12))
    gbox("board-txt", (1.68, 0.48, 1.48), (0.44, 0.54, 0.01), "tea-cream", rot_x=math.radians(-12))


def animal_pub_dog():
    """Barnaby the friendly scruffy pub dog sitting with red neckerchief and wagging tail."""
    # Sitting torso + cream chest ruff
    gbox("torso", (0, 0.28, -0.02), (0.28, 0.34, 0.42), "dog-tan", rot_x=math.radians(-22))
    gbox("chest", (0, 0.30, 0.15), (0.22, 0.24, 0.16), "dog-cream")
    # Red neckerchief around neck
    gbox("scarf-band", (0, 0.45, 0.11), (0.25, 0.07, 0.22), "dog-scarf")
    gbox("scarf-knot", (0, 0.39, 0.22), (0.11, 0.11, 0.04), "dog-scarf", rot_x=math.radians(24))
    # Head, snout, floppy dark ears, button nose & eyes
    gbox("head", (0, 0.58, 0.16), (0.23, 0.22, 0.24), "dog-tan")
    gbox("snout", (0, 0.54, 0.31), (0.13, 0.11, 0.14), "dog-cream")
    gbox("nose", (0, 0.57, 0.39), (0.055, 0.045, 0.03), "dog-dark")
    for sx in (-1, 1):
        gbox(f"eye{sx}", (sx * 0.06, 0.62, 0.285), (0.032, 0.032, 0.02), "ink")
        gbox(f"ear{sx}", (sx * 0.135, 0.56, 0.13), (0.06, 0.18, 0.11), "dog-dark", rot_z=math.radians(sx * -14))
        # Front straight paws
        gbox(f"fleg{sx}", (sx * 0.095, 0.17, 0.16), (0.08, 0.34, 0.09), "dog-tan")
        gbox(f"fpaw{sx}", (sx * 0.095, 0.03, 0.21), (0.09, 0.06, 0.12), "dog-cream")
        # Back tucked haunches
        gbox(f"hleg{sx}", (sx * 0.13, 0.12, -0.14), (0.10, 0.22, 0.22), "dog-tan")
        gbox(f"hpaw{sx}", (sx * 0.13, 0.03, 0.01), (0.09, 0.06, 0.14), "dog-cream")
    # Tail (named tail-pivot so Godot can wag it gently!)
    tail = gbox("tail-pivot", (0, 0.20, -0.26), (0.06, 0.24, 0.06), "dog-tan", rot_x=math.radians(-46))
    bpy.context.scene.cursor.location = G(0, 0.14, -0.21)
    bpy.context.view_layer.objects.active = tail
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def animal_seagull():
    """Coastal seagull perched on a weathered harbour bollard."""
    gcyl("bollard", (0, 0.0, 0), 0.14, 0.58, "wood", 8)
    gcyl("bollard-cap", (0, 0.58, 0), 0.15, 0.04, "stone-dark", 8)
    # Gull legs, body, folded slate wings, head, yellow beak
    for sx in (-0.035, 0.035):
        tube(f"leg{sx}", (sx, 0.62, 0.0), (sx, 0.72, 0.0), 0.008, "gull-foot")
    gbox("body", (0, 0.77, -0.01), (0.13, 0.12, 0.28), "gull-white", rot_x=math.radians(10))
    for sx in (-0.072, 0.072):
        gbox(f"wing{sx}", (sx, 0.78, -0.03), (0.03, 0.10, 0.26), "gull-grey", rot_x=math.radians(14))
    gbox("tail", (0, 0.75, -0.19), (0.09, 0.03, 0.11), "gull-white", rot_x=math.radians(18))
    gbox("head", (0, 0.87, 0.11), (0.09, 0.09, 0.10), "gull-white")
    gbox("beak", (0, 0.86, 0.19), (0.028, 0.028, 0.08), "gull-beak")


def prop_noticeboard():
    """Timber-framed gabled Community Noticeboard with cork backing and colourful pinned postcards."""
    # Twin oak posts
    for sx in (-0.72, 0.72):
        gbox(f"post{sx}", (sx, 1.02, 0), (0.11, 2.04, 0.11), "wood")
    # Frame + cork board + subtle pitched canopy roof
    gbox("frame", (0, 1.38, 0), (1.56, 1.06, 0.12), "wood")
    gbox("cork", (0, 1.38, 0.045), (1.38, 0.88, 0.04), "cork")
    gbox("roof-l", (0, 2.04, -0.14), (1.76, 0.07, 0.34), "shelter-green", rot_x=math.radians(-22))
    gbox("roof-r", (0, 2.04, 0.14), (1.76, 0.07, 0.34), "shelter-green", rot_x=math.radians(22))
    gbox("header", (0, 1.88, 0.07), (1.20, 0.16, 0.03), "shelter-green")
    label("hdr-txt", "NOTICES", (0, 1.88, 0.09), 0.11, "tea-cream")

    # Pinned flyers & postcards
    notes = [
        (-0.46, 1.56, 0.28, 0.22, "note-yellow", 0.04),
        (-0.10, 1.58, 0.24, 0.26, "note-blue", -0.05),
        (0.26, 1.54, 0.30, 0.22, "note-pink", 0.03),
        (0.54, 1.56, 0.18, 0.22, "tea-cream", -0.04),
        (-0.42, 1.20, 0.32, 0.24, "tea-cream", -0.03),
        (-0.02, 1.18, 0.26, 0.22, "note-green", 0.06),
        (0.38, 1.22, 0.28, 0.24, "note-yellow", -0.02),
    ]
    for i, (nx, ny, nw, nh, col, rz) in enumerate(notes):
        gbox(f"note{i}", (nx, ny, 0.072), (nw, nh, 0.008), col, rot_z=rz)
        gcyl(f"pin{i}", (nx, ny + nh * 0.38, 0.080), 0.014, 0.016, "tea-red", 6, rot_x=math.pi / 2)


def prop_sprint_post():
    """Yellow-and-black chequered 'LOCAL MILE' hill-sprint timing post with brass start/finish bell."""
    gbox("plinth", (0, 0.06, 0), (0.36, 0.12, 0.36), "stone-dark")
    # Alternating black & yellow post bands
    for i in range(6):
        col = "bus-yellow" if i % 2 == 0 else "ink"
        gbox(f"band{i}", (0, 0.28 + i * 0.30, 0), (0.14, 0.30, 0.14), col)
    # Arrow signboard
    gbox("sign-bg", (0.18, 1.82, 0.08), (0.72, 0.28, 0.04), "bus-yellow")
    label("sign-t", "LOCAL MILE", (0.18, 1.82, 0.11), 0.10, "ink")
    # Mounted brass sprint bell on side bracket
    gbox("bell-arm", (-0.16, 1.48, 0.0), (0.24, 0.04, 0.04), "ink")
    gcyl("bell-cup", (-0.24, 1.38, 0.0), 0.09, 0.12, "tea-gold", 12)


def prop_salvage_crate():
    """Open timber roadside salvage crate overflowing with copper coils, bakelite handset & tape."""
    w, h, d = 0.78, 0.44, 0.56
    gbox("bottom", (0, 0.03, 0), (w, 0.06, d), "wood")
    for s in (-1, 1):
        for y in (0.12, 0.26, 0.39):
            gbox(f"slat-fb{s}{y}", (0, y, s * (d / 2 - 0.02)), (w, 0.10, 0.03), "wood")
            gbox(f"slat-lr{s}{y}", (s * (w / 2 - 0.02), y, 0), (0.03, 0.10, d), "wood")
        for sz in (-1, 1):
            gbox(f"corner{s}{sz}", (s * (w / 2 - 0.04), h / 2, sz * (d / 2 - 0.04)), (0.06, h, 0.06), "wood")
    # Contents sticking up invitingly: copper coil rings, old grey handset, spare box
    gcyl("coil-1", (-0.16, 0.26, 0.0), 0.16, 0.18, "copper-coil", 12)
    gcyl("coil-2", (0.18, 0.24, -0.06), 0.13, 0.22, "copper-coil", 12)
    gbox("old-phone", (0.12, 0.44, 0.10), (0.24, 0.12, 0.18), "ink", rot_y=0.35)
    gbox("tag", (-0.22, 0.32, d / 2 + 0.015), (0.24, 0.16, 0.01), "note-yellow", rot_z=-0.08)


def prop_loose_cab():
    """Roadside street junction cabinet with ajar crooked door & knocked warning cone (quick micro-fix)."""
    gbox("plinth", (0, 0.08, 0), (0.92, 0.16, 0.58), "stone-dark")
    # Hollow cabinet shell
    gbox("back", (0, 0.72, -0.20), (0.82, 1.12, 0.08), "shelter-green")
    for sx in (-0.38, 0.38):
        gbox(f"side{sx}", (sx, 0.72, 0.0), (0.06, 1.12, 0.44), "shelter-green")
    gbox("top", (0, 1.30, 0.0), (0.86, 0.08, 0.48), "shelter-green")
    # Internal telecom jumper strips visible through open door
    gbox("backplate", (0, 0.72, -0.12), (0.66, 0.92, 0.04), "tea-cream")
    for i, col in enumerate(("note-blue", "note-yellow", "tea-red", "copper-coil")):
        gbox(f"strip{i}", (-0.22 + i * 0.14, 0.74, -0.07), (0.06, 0.74, 0.05), col)
    # Crooked ajar door swung out 38 deg
    gbox("door-ajar", (-0.18, 0.72, 0.36), (0.76, 1.06, 0.04), "shelter-green", rot_y=math.radians(-38))
    # Tilted orange safety cone beside cabinet
    gbox("cone-base", (0.74, 0.03, 0.24), (0.34, 0.05, 0.34), "ink")
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.13, radius2=0.03, depth=0.52, location=G(0.74, 0.30, 0.24))
    c = bpy.context.active_object
    c.name = "cone-body"
    c.data.materials.append(M("cone-orange"))
    for p in c.data.polygons:
        p.use_smooth = False


def prop_pub_table():
    """Rustic pub beer-garden picnic table with red-and-cream sun umbrella and two frothy pints."""
    # Table top + two attached benches
    gbox("top", (0, 0.76, 0), (1.85, 0.06, 0.78), "wood")
    for sz in (-0.64, 0.64):
        gbox(f"seat{sz}", (0, 0.46, sz), (1.85, 0.05, 0.30), "wood")
    for sx in (-0.70, 0.70):
        gbox(f"brace{sx}", (sx, 0.42, 0), (0.08, 0.07, 1.48), "wood")
        for sz in (-0.62, 0.62):
            tube(f"leg{sx}{sz}", (sx, 0.0, sz), (sx, 0.75, sz * 0.45), 0.04, "wood")
    # Umbrella pole + 8-panel alternating red/cream canopy
    tube("pole", (0, 0.0, 0), (0, 2.38, 0), 0.028, "wood")
    for i in range(8):
        ang = i * math.pi / 4
        col = "tea-red" if i % 2 == 0 else "tea-cream"
        px, pz = math.sin(ang) * 0.56, math.cos(ang) * 0.56
        gbox(f"canopy{i}", (px, 2.22, pz), (0.52, 0.04, 1.05), col, rot_y=ang, rot_x=math.radians(16))
    gcyl("finial", (0, 2.38, 0), 0.05, 0.08, "tea-gold", 8)
    # Two frosty pints on the table
    for px, pz in ((-0.38, 0.12), (0.42, -0.14)):
        gcyl(f"pint{px}", (px, 0.79, pz), 0.045, 0.14, "pint-amber", 10)
        gcyl(f"foam{px}", (px, 0.93, pz), 0.047, 0.03, "pint-foam", 10)


def prop_postbox():
    """Classic red cast-iron cylindrical Pillar Postbox on street corners."""
    gcyl("base", (0, 0.0, 0), 0.28, 0.22, "ink", 14)
    gcyl("body", (0, 0.22, 0), 0.25, 1.12, "postbox-red", 14)
    gcyl("collar", (0, 1.34, 0), 0.29, 0.08, "postbox-red", 14)
    gcyl("dome", (0, 1.42, 0), 0.26, 0.14, "postbox-red", 14)
    gcyl("knob", (0, 1.56, 0), 0.06, 0.06, "postbox-red", 10)
    gbox("slot", (0, 1.14, 0.245), (0.22, 0.055, 0.03), "ink")
    gbox("plate", (0, 0.88, 0.248), (0.18, 0.22, 0.02), "tea-cream")


def prop_bus_shelter():
    """Vintage 1980s timber & dark-green steel village bus shelter with bench and yellow flag post."""
    w, d, h = 3.2, 1.45, 2.35
    gbox("pad", (0, 0.04, 0), (w + 0.3, 0.08, d + 0.3), "stone-dark")
    # Green steel columns + back/side low kickpanels + glass
    for sx in (-w / 2 + 0.08, 0, w / 2 - 0.08):
        gbox(f"bpost{sx}", (sx, h / 2, -d / 2 + 0.08), (0.09, h, 0.09), "shelter-green")
    for sx in (-w / 2 + 0.08, w / 2 - 0.08):
        gbox(f"fpost{sx}", (sx, h / 2, d / 2 - 0.08), (0.09, h, 0.09), "shelter-green")
        gbox(f"side-lo{sx}", (sx, 0.48, 0), (0.06, 0.86, d - 0.16), "shelter-green")
        gbox(f"side-gl{sx}", (sx, 1.54, 0), (0.03, 1.24, d - 0.22), "glass")
    gbox("back-lo", (0, 0.48, -d / 2 + 0.08), (w - 0.16, 0.86, 0.06), "shelter-green")
    gbox("back-gl", (0, 1.54, -d / 2 + 0.08), (w - 0.20, 1.24, 0.03), "glass")
    # Sloped canopy roof
    gbox("roof", (0, h + 0.06, 0.06), (w + 0.32, 0.10, d + 0.42), "shelter-green", rot_x=math.radians(6))
    # Inside timber bench + timetable frame
    gbox("bench", (0, 0.46, -0.34), (2.4, 0.06, 0.38), "wood")
    for sx in (-0.95, 0.95):
        gbox(f"bleg{sx}", (sx, 0.23, -0.34), (0.07, 0.46, 0.32), "ink")
    gbox("timetable", (-0.65, 1.48, -d / 2 + 0.13), (0.56, 0.68, 0.03), "tea-cream")
    # Bus stop flag post beside shelter
    tube("flag-pole", (w / 2 + 0.42, 0.0, d / 2 - 0.10), (w / 2 + 0.42, 2.55, d / 2 - 0.10), 0.032, "tea-chrome")
    gbox("flag-sign", (w / 2 + 0.42, 2.42, d / 2 - 0.10), (0.44, 0.32, 0.04), "bus-yellow")
    label("bus-txt", "BUS", (w / 2 + 0.42, 2.42, d / 2 - 0.07), 0.14, "ink")


def prop_park_bench():
    """Cast-iron & slatted-oak scenic lookout bench with armrests."""
    for i, dz in enumerate((-0.14, 0.0, 0.14)):
        gbox(f"seat{i}", (0, 0.45, dz), (1.76, 0.04, 0.11), "wood")
    for i, dy in enumerate((0.66, 0.80, 0.93)):
        gbox(f"back{i}", (0, dy, -0.22 - i * 0.03), (1.76, 0.09, 0.035), "wood", rot_x=math.radians(-12))
    for sx in (-0.76, 0.76):
        gbox(f"leg-f{sx}", (sx, 0.24, 0.18), (0.06, 0.48, 0.07), "ink")
        gbox(f"leg-b{sx}", (sx, 0.48, -0.22), (0.06, 0.96, 0.07), "ink")
        gbox(f"arm{sx}", (sx, 0.62, 0.0), (0.07, 0.05, 0.48), "ink")
        gbox(f"cross{sx}", (sx, 0.24, 0.0), (0.05, 0.05, 0.42), "ink")


def prop_milestone():
    """Carved weathered granite roadside milestone stone."""
    gbox("base", (0, 0.08, 0), (0.58, 0.16, 0.36), "stone-dark")
    gbox("shaft", (0, 0.46, 0), (0.46, 0.62, 0.26), "granite")
    gcyl("arch-top", (0, 0.77, 0), 0.23, 0.26, "granite", 12, rot_x=math.pi / 2)
    gbox("face", (0, 0.56, 0.135), (0.32, 0.38, 0.015), "tea-cream")


def prop_litter_bin():
    """Classic dark-green cast-iron street litter bin with domed hood."""
    gcyl("base", (0, 0.0, 0), 0.24, 0.08, "ink", 10)
    gcyl("body", (0, 0.08, 0), 0.22, 0.72, "shelter-green", 10)
    gcyl("band", (0, 0.64, 0), 0.23, 0.06, "tea-gold", 10)
    gcyl("hood", (0, 0.80, 0), 0.24, 0.16, "shelter-green", 10)
    gbox("mouth", (0, 0.86, 0.20), (0.24, 0.12, 0.08), "ink")


def prop_bike_rack():
    """Three-hoop galvanised steel bicycle rack on concrete kerb."""
    gbox("rail", (0, 0.04, 0), (1.76, 0.08, 0.42), "stone-dark")
    for sx in (-0.56, 0.0, 0.56):
        tube(f"hl{sx}", (sx, 0.06, -0.14), (sx, 0.76, -0.14), 0.022, "tea-chrome")
        tube(f"hr{sx}", (sx, 0.06, 0.14), (sx, 0.76, 0.14), 0.022, "tea-chrome")
        tube(f"ht{sx}", (sx, 0.76, -0.14), (sx, 0.76, 0.14), 0.022, "tea-chrome")


PROPS = {
    "vehicle.tea-van": (vehicle_tea_van, "Betty's Mobile Tea & Pie Van", "1980s cream-and-mint mobile tea and meat-pie van with open striped hatch, shiny tea urn, pie cabinet, and A-frame chalkboard.", "ground, bottom centre; front +Z", False),
    "animal.pub-dog": (animal_pub_dog, "Barnaby the Pub Dog", "Scruffy tan-and-cream pub dog sitting happily in a red neckerchief with a wagging tail-pivot.", "ground, bottom centre; front +Z", False),
    "animal.seagull": (animal_seagull, "Coastal Seagull on Bollard", "Low-poly white-and-slate coastal seagull perched atop a weathered harbour mooring bollard.", "ground, bottom centre; front +Z", False),
    "prop.noticeboard": (prop_noticeboard, "Community Noticeboard", "Timber-framed gabled noticeboard on oak posts with cork backing and brightly coloured pinned postcards and local ads.", "ground, bottom centre; front +Z", False),
    "prop.sprint-post": (prop_sprint_post, "Local Mile Sprint Post", "Yellow-and-black chequered timing post with arrow signboard and brass start/finish bell.", "ground, bottom centre; front +Z", False),
    "prop.salvage-crate": (prop_salvage_crate, "Roadside Salvage Crate", "Open timber crate overflowing with copper coils, a spare bakelite handset, and a salvage tag.", "ground, bottom centre; front +Z", False),
    "prop.loose-cab": (prop_loose_cab, "Loose Street Junction Cabinet", "Weathered green telecom street cabinet with ajar crooked door showing coloured jumper strips and a safety cone.", "ground, bottom centre; front +Z", False),
    "prop.pub-table": (prop_pub_table, "Pub Beer-Garden Table", "Rustic wooden picnic table shaded by a red-and-cream umbrella with two frothy pint glasses.", "ground, bottom centre; front +Z", False),
    "prop.postbox": (prop_postbox, "Red Pillar Postbox", "Classic cylindrical red cast-iron pillar postbox with domed cap and collection plate.", "ground, bottom centre; front +Z", False),
    "prop.bus-shelter": (prop_bus_shelter, "1980s Village Bus Shelter", "Dark-green steel and glass bus shelter with wooden bench, timetable frame, and yellow BUS flag post.", "ground, bottom centre; front +Z", False),
    "prop.park-bench": (prop_park_bench, "Scenic Lookout Bench", "Slatted oak and cast-iron park bench with armrests for streets and hilltop viewpoints.", "ground, bottom centre; front +Z", False),
    "prop.milestone": (prop_milestone, "Carved Roadside Milestone", "Weathered arched granite roadside milestone stone marking distance between settlements.", "ground, bottom centre; front +Z", False),
    "prop.litter-bin": (prop_litter_bin, "Cast-Iron Street Bin", "Dark-green cast-iron street litter bin with gold band and domed top.", "ground, bottom centre; front +Z", False),
    "prop.bike-rack": (prop_bike_rack, "Steel Street Bike Rack", "Three-hoop galvanised steel bicycle rack mounted on a concrete kerb.", "ground, bottom centre; front +Z", False),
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
    print(f"STREETLIFE OK {len(results)} props")
