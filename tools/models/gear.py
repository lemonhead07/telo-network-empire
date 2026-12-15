"""Personal gear, wheels, van upgrades, and workshop HQ models for GEAR1.

    blender -b --factory-startup --python tools/models/gear.py -- all

Godot coordinates through town.py's G()/gbox (x right, y up, front faces -Z for vehicles, +Z for props).
"""
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl, label  # noqa: E402

k.PALETTE.update({
    "bike-red": (0.76, 0.16, 0.14),
    "bike-chrome": (0.78, 0.80, 0.82),
    "bike-tyre": (0.11, 0.11, 0.12),
    "bike-saddle": (0.28, 0.17, 0.10),
    "pump-red": (0.78, 0.14, 0.12),
    "pump-cream": (0.94, 0.91, 0.82),
    "coffee-body": (0.84, 0.78, 0.66),
    "coffee-dark": (0.16, 0.09, 0.05),
    "coffee-mug": (0.92, 0.46, 0.14),
    "esd-green": (0.20, 0.44, 0.30),
    "solder-blue": (0.18, 0.38, 0.68),
    "crt-green": (0.24, 0.92, 0.42),
    "pc-beige": (0.84, 0.80, 0.70),
    "cat-ginger": (0.86, 0.48, 0.18),
    "cat-cream": (0.95, 0.91, 0.82),
    "basket-tan": (0.64, 0.46, 0.26),
    "cushion-red": (0.68, 0.18, 0.18),
    "telo-teal": (0.12, 0.44, 0.48),
    "telo-amber": (0.94, 0.64, 0.14),
    "pipe-galv": (0.68, 0.71, 0.74),
    "rack-grey": (0.42, 0.44, 0.46),
})


def tube(name, p0, p1, radius, col):
    """Create a cylinder rod connecting two Godot-space points p0 -> p1."""
    dx, dy, dz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
    length = math.sqrt(dx * dx + dy * dy + dz * dz)
    if length < 1e-4:
        return None
    mx, my, mz = (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, (p0[2] + p1[2]) / 2
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=radius, depth=length, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = name
    # Align Blender +Z axis along G(p1)-G(p0)
    a, b = G(*p0), G(*p1)
    from mathutils import Vector
    va, vb = Vector(a), Vector(b)
    v = (vb - va).normalized()
    q = Vector((0, 0, 1)).rotation_difference(v)
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = q
    o.location = (va + vb) / 2
    o.data.materials.append(M(col))
    return o


def bike_wheel(name, z_pos):
    """Build a bicycle wheel at (0, 0.34, z_pos) aligned along X axis (rolls around local X)."""
    r = 0.34
    # Tyre rim built as 12-segment octagon ring + hub + 4 cross-spokes, parented into one object
    parts = []
    segs = 12
    for i in range(segs):
        a0 = 2 * math.pi * i / segs
        a1 = 2 * math.pi * (i + 1) / segs
        p0 = (0, r + math.sin(a0) * (r - 0.03), z_pos + math.cos(a0) * (r - 0.03))
        p1 = (0, r + math.sin(a1) * (r - 0.03), z_pos + math.cos(a1) * (r - 0.03))
        parts.append(tube(f"{name}_t{i}", p0, p1, 0.032, "bike-tyre"))
    for i in range(4):
        ang = math.pi * i / 4
        p0 = (0, r - math.sin(ang) * (r - 0.04), z_pos - math.cos(ang) * (r - 0.04))
        p1 = (0, r + math.sin(ang) * (r - 0.04), z_pos + math.cos(ang) * (r - 0.04))
        parts.append(tube(f"{name}_s{i}", p0, p1, 0.008, "bike-chrome"))
    parts.append(tube(f"{name}_hub", (-0.055, r, z_pos), (0.055, r, z_pos), 0.025, "bike-chrome"))

    # Join parts with origin at wheel axle (0, r, z_pos) so Godot RotateObjectLocal(Right, ...) rolls cleanly
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    w = bpy.context.active_object
    w.name = name
    bpy.context.scene.cursor.location = G(0, r, z_pos)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return w


def vehicle_bike():
    """Second-Hand BMX / Push-Bike (front -Z, ~1.72 m long, wheel-f & wheel-r roll)."""
    bike_wheel("wheel-f", -0.54)
    bike_wheel("wheel-r", 0.54)

    # Diamond tubular frame (front -Z)
    bb = (0, 0.31, 0.08)       # bottom bracket
    seat_top = (0, 0.80, 0.24)
    head_top = (0, 0.84, -0.40)
    head_bot = (0, 0.66, -0.45)
    rear_ax = (0, 0.34, 0.54)
    front_ax = (0, 0.34, -0.54)

    tube("top-tube", seat_top, head_top, 0.019, "bike-red")
    tube("down-tube", bb, head_bot, 0.021, "bike-red")
    tube("seat-tube", bb, seat_top, 0.019, "bike-red")
    tube("head-tube", head_bot, head_top, 0.022, "bike-red")
    for s in (-1, 1):
        tube(f"chainstay{s}", (s * 0.02, bb[1], bb[2]), (s * 0.055, rear_ax[1], rear_ax[2]), 0.013, "bike-red")
        tube(f"seatstay{s}", (s * 0.015, seat_top[1] - 0.04, seat_top[2]), (s * 0.055, rear_ax[1], rear_ax[2]), 0.012, "bike-red")
        tube(f"fork{s}", (s * 0.02, head_bot[1], head_bot[2]), (s * 0.055, front_ax[1], front_ax[2]), 0.015, "bike-red")

    # Seat post + leather saddle
    tube("seat-post", seat_top, (0, 0.93, 0.28), 0.014, "bike-chrome")
    gbox("saddle", (0, 0.96, 0.29), (0.14, 0.055, 0.26), "bike-saddle")

    # Handlebars + grips + shiny brass bell
    stem = (0, 1.02, -0.44)
    tube("stem", head_top, stem, 0.016, "bike-chrome")
    tube("bars", (-0.30, 1.04, -0.41), (0.30, 1.04, -0.41), 0.014, "bike-chrome")
    for s in (-1, 1):
        tube(f"grip{s}", (s * 0.20, 1.04, -0.41), (s * 0.31, 1.04, -0.41), 0.020, "bike-tyre")
    gcyl("bell", (0.13, 1.07, -0.42), 0.028, 0.026, "telo-amber", 10)

    # Wire front basket & rear carrier rack
    gbox("basket-bot", (0, 0.72, -0.60), (0.30, 0.02, 0.22), "bike-chrome")
    for s in (-1, 1):
        gbox(f"basket-s{s}", (s * 0.145, 0.81, -0.60), (0.014, 0.18, 0.22), "bike-chrome")
    gbox("basket-f", (0, 0.81, -0.705), (0.30, 0.18, 0.014), "bike-chrome")
    gbox("basket-b", (0, 0.81, -0.495), (0.30, 0.18, 0.014), "bike-chrome")
    gbox("rear-rack", (0, 0.72, 0.56), (0.18, 0.025, 0.38), "rack-grey")
    # Crank & pedals + mudguards
    gbox("chainring", (0.045, bb[1], bb[2]), (0.015, 0.16, 0.16), "bike-chrome")
    for s in (-1, 1):
        gbox(f"pedal{s}", (s * 0.12, bb[1] + s * 0.08, bb[2]), (0.08, 0.025, 0.06), "bike-tyre")


def prop_petrol_pump():
    """Classic 1980s red forecourt petrol pump (front +Z)."""
    gbox("plinth", (0, 0.06, 0), (0.76, 0.12, 0.56), "concrete")
    gbox("body", (0, 0.84, 0), (0.58, 1.44, 0.38), "pump-red")
    gbox("trim-top", (0, 1.58, 0), (0.62, 0.08, 0.42), "pump-cream")
    gbox("dial-frame", (0, 1.18, 0.195), (0.46, 0.44, 0.03), "pump-cream")
    gbox("dial-win", (0, 1.22, 0.212), (0.38, 0.24, 0.01), "ink")
    gbox("dial-digits", (0, 1.24, 0.219), (0.30, 0.07, 0.008), "pump-cream")
    gbox("dial-litres", (0, 1.15, 0.219), (0.24, 0.05, 0.008), "telo-amber")
    # Top globe sign (gcyl base y sits flush on trim-top 1.62)
    gcyl("globe-neck", (0, 1.60, 0), 0.07, 0.14, "bike-chrome", 10)
    gcyl("globe-ring", (0, 1.72, 0), 0.20, 0.24, "pump-cream", 14)
    gbox("globe-band", (0, 1.84, 0.202), (0.30, 0.08, 0.014), "pump-red")
    # Side hose & nozzle
    gbox("nozzle-boot", (0.31, 1.08, 0.02), (0.06, 0.26, 0.10), "bike-chrome")
    tube("hose-a", (0.31, 1.00, 0.02), (0.42, 0.62, 0.06), 0.020, "bike-tyre")
    tube("hose-b", (0.42, 0.62, 0.06), (0.31, 0.38, 0.02), 0.020, "bike-tyre")
    tube("nozzle", (0.33, 1.22, 0.02), (0.33, 1.38, 0.05), 0.014, "bike-chrome")


def room_coffee():
    """Filter coffee maker, glass carafe, orange mug & red-stripe thermos (desk prop, front +Z)."""
    gbox("base", (-0.06, 0.02, 0), (0.22, 0.04, 0.24), "coffee-dark")
    gbox("back", (-0.06, 0.17, -0.075), (0.20, 0.28, 0.09), "coffee-body")
    gbox("top-hood", (-0.06, 0.30, 0.01), (0.20, 0.06, 0.22), "coffee-body")
    gbox("power-led", (0.01, 0.03, 0.122), (0.025, 0.018, 0.008), "pump-red")
    # Carafe filled with dark coffee
    gcyl("carafe-coffee", (-0.06, 0.04, 0.03), 0.072, 0.10, "coffee-dark", 10)
    gcyl("carafe-glass", (-0.06, 0.14, 0.03), 0.065, 0.09, "glass", 10)
    gbox("carafe-handle", (-0.06, 0.14, 0.115), (0.022, 0.11, 0.03), "coffee-dark")
    # Mug & thermos beside brewer
    gcyl("mug", (0.14, 0.0, 0.06), 0.045, 0.10, "coffee-mug", 10)
    gcyl("mug-in", (0.14, 0.085, 0.06), 0.038, 0.02, "coffee-dark", 10)
    gcyl("thermos", (0.16, 0.0, -0.06), 0.048, 0.26, "bike-chrome", 10)
    gcyl("thermos-band", (0.16, 0.12, -0.06), 0.050, 0.06, "pump-red", 10)
    gcyl("thermos-cap", (0.16, 0.26, -0.06), 0.046, 0.05, "coffee-dark", 10)


def room_workbench():
    """Solder & refurbish workbench with vise, soldering station, multimeter & salvage tray (1.45 x 0.68 m)."""
    w, d, h = 1.45, 0.68, 0.86
    gbox("top", (0, h - 0.03, 0), (w, 0.06, d), "wood")
    gbox("shelf", (0, 0.24, 0), (w - 0.12, 0.04, d - 0.12), "wood-dark")
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"leg{sx}{sz}", (sx * (w / 2 - 0.07), (h - 0.06) / 2, sz * (d / 2 - 0.07)), (0.06, h - 0.06, 0.06), "rack-grey")
    # Back tool pegboard
    gbox("pegboard", (0, h + 0.34, -d / 2 + 0.02), (w - 0.06, 0.64, 0.03), "wood-dark")
    # Green ESD mat
    gbox("esd-mat", (-0.12, h + 0.004, 0.04), (0.68, 0.008, 0.44), "esd-green")
    # Blue soldering station + iron
    gbox("solder-box", (-0.54, h + 0.06, -0.10), (0.16, 0.12, 0.18), "solder-blue")
    gbox("solder-dial", (-0.54, h + 0.06, -0.005), (0.05, 0.05, 0.02), "telo-amber")
    tube("solder-iron", (-0.42, h + 0.03, -0.06), (-0.34, h + 0.16, -0.14), 0.014, "bike-chrome")
    # Yellow/red multimeter
    gbox("meter", (0.12, h + 0.025, -0.12), (0.11, 0.04, 0.17), "telo-amber")
    gbox("meter-scr", (0.12, h + 0.047, -0.15), (0.08, 0.006, 0.06), "ink")
    # Salvage tray on right side
    gbox("tray-bot", (0.48, h + 0.015, 0.04), (0.36, 0.02, 0.38), "rack-grey")
    for s in (-1, 1):
        gbox(f"tray-s{s}", (0.48 + s * 0.175, h + 0.05, 0.04), (0.015, 0.08, 0.38), "rack-grey")
    # Bench vise on front-left corner
    gbox("vise", (-0.56, h + 0.06, 0.24), (0.14, 0.12, 0.16), "telo-teal")
    # Overhead lamp arm
    tube("lamp-arm1", (0.58, h, -0.24), (0.52, h + 0.44, -0.20), 0.014, "rack-grey")
    tube("lamp-arm2", (0.52, h + 0.44, -0.20), (0.18, h + 0.56, -0.02), 0.014, "rack-grey")
    gcyl("lamp-shade", (0.14, h + 0.46, 0.0), 0.08, 0.11, "coffee-mug", 10)


def room_stockshelf():
    """Bulk spare-parts timber & steel shelving rack for the player's room (1.25 x 0.44 x 1.72 m)."""
    w, d, h = 1.25, 0.44, 1.72
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"post{sx}{sz}", (sx * (w / 2 - 0.03), h / 2, sz * (d / 2 - 0.03)), (0.04, h, 0.04), "rack-grey")
    for i, y in enumerate((0.26, 0.78, 1.28, 1.68)):
        gbox(f"shelf{i}", (0, y, 0), (w - 0.02, 0.035, d - 0.02), "wood")
    # Back cross-brace
    tube("brace1", (-w / 2 + 0.05, 0.30, -d / 2 + 0.02), (w / 2 - 0.05, 1.62, -d / 2 + 0.02), 0.010, "rack-grey")
    tube("brace2", (w / 2 - 0.05, 0.30, -d / 2 + 0.02), (-w / 2 + 0.05, 1.62, -d / 2 + 0.02), 0.010, "rack-grey")


def room_home_pc():
    """1984 Home Microcomputer: beige wedge keyboard unit, floppy drive, green-phosphor CRT monitor."""
    # Keyboard wedge base
    gbox("kb-base", (0, 0.04, 0.14), (0.44, 0.075, 0.24), "pc-beige")
    gbox("kb-keys", (-0.02, 0.082, 0.15), (0.36, 0.015, 0.14), "rack-grey")
    gbox("kb-fn", (-0.02, 0.082, 0.06), (0.34, 0.015, 0.03), "pump-red")
    # Floppy drive unit behind keyboard
    gbox("drive", (0, 0.055, -0.10), (0.40, 0.11, 0.28), "pc-beige")
    gbox("drive-slot", (0.10, 0.06, 0.042), (0.14, 0.018, 0.01), "ink")
    gbox("drive-led", (0.16, 0.035, 0.042), (0.02, 0.012, 0.01), "pump-red")
    # Chunky CRT monitor on top of drive
    gbox("crt-body", (0, 0.27, -0.10), (0.34, 0.30, 0.30), "pc-beige")
    gbox("crt-bezel", (0, 0.28, 0.052), (0.29, 0.23, 0.016), "ink")
    gbox("crt-screen", (0, 0.28, 0.061), (0.25, 0.19, 0.008), "crt-green")


def room_cat_bed():
    """Workshop cat 'Patch' curled up in a woven basket on a red cushion, with milk bowl."""
    gcyl("basket", (0, 0.0, 0), 0.27, 0.16, "basket-tan", 12)
    gcyl("cushion", (0, 0.10, 0), 0.23, 0.08, "cushion-red", 12)
    # Curled ginger-and-white cat body
    gcyl("cat-body", (-0.02, 0.16, 0.01), 0.14, 0.11, "cat-ginger", 10)
    gbox("cat-patch", (0.04, 0.23, -0.02), (0.11, 0.09, 0.12), "cat-cream")
    # Head + pointy ears + curled tail
    gcyl("cat-head", (0.09, 0.22, 0.08), 0.075, 0.09, "cat-ginger", 10)
    gbox("cat-snout", (0.13, 0.25, 0.12), (0.045, 0.04, 0.04), "cat-cream")
    for s in (-1, 1):
        gbox(f"ear{s}", (0.07 + s * 0.04, 0.32, 0.07), (0.032, 0.05, 0.025), "cat-ginger")
    tube("cat-tail", (-0.13, 0.21, -0.04), (-0.04, 0.21, 0.15), 0.028, "cat-ginger")
    # Little blue milk bowl beside basket
    gcyl("bowl", (0.34, 0.0, 0.12), 0.075, 0.055, "solder-blue", 10)
    gcyl("milk", (0.34, 0.050, 0.12), 0.062, 0.01, "cat-cream", 10)


def van_pipe_tube():
    """Heavy-duty galvanised roof conduit pipe tube mounted on the van's roof rack."""
    tube("pipe", (0, 0.08, -1.20), (0, 0.08, 1.20), 0.085, "pipe-galv")
    for z in (-1.20, 1.20):
        tube(f"cap{z}", (0, 0.08, z - 0.03), (0, 0.08, z + 0.03), 0.092, "telo-amber")
    for z in (-0.85, 0.0, 0.85):
        gbox(f"clamp{z}", (0, 0.04, z), (0.20, 0.06, 0.06), "rack-grey")


def van_shelving():
    """Fitted rear van shelving unit with coloured parts bins."""
    w, d, h = 1.48, 0.42, 0.96
    for sx in (-1, 1):
        gbox(f"side{sx}", (sx * (w / 2 - 0.02), h / 2, 0), (0.04, h, d), "rack-grey")
    for y in (0.12, 0.48, 0.86):
        gbox(f"deck{y}", (0, y, 0), (w - 0.04, 0.03, d - 0.02), "wood")
    cols = ("solder-blue", "telo-amber", "pump-red", "telo-teal")
    for i in range(4):
        x = -0.52 + i * 0.35
        gbox(f"bin-b{i}", (x, 0.24, 0.02), (0.26, 0.18, 0.32), cols[i])
        gbox(f"bin-t{i}", (x, 0.60, 0.02), (0.26, 0.18, 0.32), cols[(i + 1) % 4])


PROPS = {
    "vehicle.bike": (vehicle_bike, "Second-Hand BMX Bike", "Red tubular BMX push-bike with spinning front and rear wheels, front wire basket, brass handlebar bell, and rear luggage rack.", "ground, bottom centre; front -Z", False),
    "prop.petrol-pump": (prop_petrol_pump, "Main Street Petrol Pump", "Classic 1980s red forecourt petrol pump with cream dial window, hanging black hose and silver nozzle, and glowing top globe sign.", "ground, bottom centre; front +Z", False),
    "room.coffee": (room_coffee, "Filter Coffee Maker", "Beige 1980s filter coffee brewer with dark glass carafe, orange ceramic mug, and red-striped silver thermos.", "bottom centre; front +Z", False),
    "room.workbench": (room_workbench, "Solder Refurb Workbench", "Timber workshop bench with green ESD mat, blue soldering station, multimeter, bench vise, overhead lamp, and salvage tray.", "ground, bottom centre; front +Z", False),
    "room.stockshelf": (room_stockshelf, "Bulk Spare-Parts Shelving", "Sturdy steel-and-timber workshop shelving rack for stacked modems, modules, and salvage spares.", "ground, bottom centre; front +Z", False),
    "room.home-pc": (room_home_pc, "1984 Home Microcomputer", "Classic beige 1984 home microcomputer with wedge keyboard, floppy drive, and glowing phosphor-green CRT monitor.", "bottom centre; front +Z", False),
    "room.cat-bed": (room_cat_bed, "Patch the Workshop Cat", "Ginger-and-white workshop cat curled up on a red cushion inside a woven wicker basket beside a tiny blue milk bowl.", "ground, bottom centre; front +Z", False),
    "van.pipe-tube": (van_pipe_tube, "Van Roof Conduit Pipe Tube", "Galvanised steel conduit pipe tube with yellow end-caps and mounting clamps for the van roof rack.", "bottom centre; front -Z", False),
    "van.shelving": (van_shelving, "Van Rear Shelving Kit", "Fitted rear van steel-and-timber shelving unit loaded with coloured component bins.", "bottom centre; front +Z", False),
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
    print(f"GEAR OK {len(results)} props")
