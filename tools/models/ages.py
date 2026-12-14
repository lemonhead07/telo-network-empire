"""AGE1: the world ages with the acts (docs/THE_WORLD_GROWS.md, D78, D80).

Builds the 16 decade-swapping props that carry Main Street, the villages and Sol's window from 1983 to 2010:
  * Cars: car.hatch-90 (Acts 1-2), car.saloon-95 (Acts 2-3), car.hatch-05 (Acts 4-5)
  * Roofs: roof.aerial (Acts 0-3), roof.dish (Acts 2-5), roof.solar (Act 5)
  * Street furniture: street.lamp-led (Act 5), street.phone-box-card (Acts 1-3), street.phone-box-gone (Acts 4-5)
  * NezTel rebrand: vehicle.nez-van-mod (Acts 2-5)
  * Sol's evolving shop window: age.sols-act1 .. age.sols-act5
  * Night window tech glow: age.window-router (Acts 4-5)

    blender -b --factory-startup --python tools/models/ages.py -- all

Godot coordinates through town.py's G()/gbox (x right, y up, +Z toward the street; cars/vans face -Z to match town.py).
"""
import json
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl, poly, slab, label  # noqa: E402

# Ensure every palette colour used here exists (and matches game/content/surfaces.json)
k.PALETTE.update({
    # new AGE1 colours (all registered in game/content/surfaces.json)
    "car-90-blue": (0.26, 0.42, 0.58),
    "car-95-green": (0.16, 0.34, 0.24),
    "car-05-silver": (0.74, 0.76, 0.78),
    "dish-dark": (0.35, 0.38, 0.42),
    "lamp-dark": (0.26, 0.28, 0.30),
    "led-white": (0.92, 0.96, 1.00),
    "led-cyan": (0.18, 0.85, 0.95),
    "phonecard-blue": (0.14, 0.42, 0.72),
    "nez-cyan": (0.12, 0.64, 0.78),
    "vhs-blue": (0.18, 0.30, 0.62),
    "vhs-red": (0.76, 0.18, 0.16),
    # shared colours from modern.py / batch.py so ages.py is self-contained
    "phone-black": (0.10, 0.10, 0.11),
    "phone-grey": (0.45, 0.46, 0.48),
    "phone-silver": (0.76, 0.77, 0.79),
    "glass-black": (0.04, 0.05, 0.07),
    "screen-lit": (0.30, 0.55, 0.85),
    "key-grey": (0.62, 0.63, 0.64),
    "antenna-black": (0.15, 0.15, 0.16),
    "lcd": (0.62, 0.70, 0.52),
    "panel-white": (0.92, 0.92, 0.90),
    "white-paint": (0.90, 0.90, 0.88),
    "telo-orange": (0.95, 0.48, 0.15),
    "solar": (0.12, 0.20, 0.42),
    "solar-line": (0.55, 0.60, 0.70),
    "galv": (0.70, 0.72, 0.72),
    "rubber": (0.10, 0.10, 0.11),
    "rust": (0.48, 0.24, 0.12),
    "yellow": (0.95, 0.80, 0.15),
    "led-green": (0.30, 0.90, 0.35),
    "led-red": (0.95, 0.20, 0.15),
    "lamp-amber": (1.00, 0.78, 0.38),
    "beige": (0.82, 0.74, 0.56),
    "beige-dark": (0.62, 0.56, 0.42),
    "cream": (0.92, 0.88, 0.76),
    "paper-white": (0.95, 0.95, 0.92),
    "pipe-grey": (0.46, 0.48, 0.50),
})


def _prism_x(name, profile_zy, width, colour):
    """Extrude a 2D (z, y) side-profile polygon along X (centred at x=0, width wide) in Godot space."""
    hw = width / 2.0
    n = len(profile_zy)
    verts = [(-hw, y, z) for z, y in profile_zy] + [(hw, y, z) for z, y in profile_zy]
    faces = [
        tuple(range(n)),
        tuple(range(2 * n - 1, n - 1, -1)),
    ]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    return poly(name, verts, faces, colour)


def _wheels(w, length, r=0.31, hub_col="phone-silver", inset=0.72):
    for sx in (-1, 1):
        for sz in (-1, 1):
            zz = sz * (length / 2 - inset)
            k.cylinder(f"wheel{sx}{sz}", G(sx * (w / 2 - 0.08), r, zz), r, 0.21, M("tyre"), axis="X", sides=14)
            k.cylinder(f"hub{sx}{sz}", G(sx * (w / 2 + 0.03), r, zz), r * 0.56, 0.02, M(hub_col), axis="X", sides=10)
            k.cylinder(f"cap{sx}{sz}", G(sx * (w / 2 + 0.042), r, zz), r * 0.18, 0.015, M("ink"), axis="X", sides=8)


# ======================================================================================== cars (front faces -Z)

def car_hatch_90():
    """Late-80s / early-90s rounded hatchback (Acts 1-2): sloped nose, raked windscreen, colour-coded bumpers, black rub strip, spoiler."""
    w, L = 1.72, 3.85
    body = "car-90-blue"
    # sculpted wedge body profile (z from front -L/2 to rear +L/2)
    _prism_x("body", [
        (-1.90, 0.30), (-1.92, 0.58), (-1.75, 0.72), (-0.95, 0.84),
        (1.65, 0.86), (1.88, 0.82), (1.92, 0.52), (1.84, 0.30),
    ], w, body)
    # greenhouse cabin: raked windscreen and sloped hatch tail
    _prism_x("cabin-glass", [
        (-0.92, 0.83), (-0.32, 1.32), (1.12, 1.32), (1.72, 0.84),
    ], w - 0.16, "car-glass")
    # roof panel and side pillars framing the glass
    _prism_x("roof", [
        (-0.34, 1.30), (1.14, 1.30), (1.10, 1.37), (-0.28, 1.37),
    ], w - 0.14, body)
    for sx in (-1, 1):
        k.beam(f"pillar-a{sx}", G(sx * (w / 2 - 0.09), 0.84, -0.90), G(sx * (w / 2 - 0.10), 1.33, -0.32), 0.07, M(body))
        gbox(f"pillar-b{sx}", (sx * (w / 2 - 0.09), 1.07, 0.25), (0.06, 0.48, 0.09), "ink")
        k.beam(f"pillar-c{sx}", G(sx * (w / 2 - 0.09), 0.85, 1.66), G(sx * (w / 2 - 0.10), 1.33, 1.08), 0.10, M(body))
        gbox(f"rub{sx}", (sx * (w / 2 + 0.008), 0.56, 0.02), (0.02, 0.07, 2.35), "ink")
        gbox(f"handle{sx}", (sx * (w / 2 + 0.01), 0.75, 0.05), (0.02, 0.035, 0.14), "ink")
        gbox(f"mirror{sx}", (sx * (w / 2 + 0.09), 0.93, -0.68), (0.13, 0.09, 0.07), body, bevel=0.01)
    # black plastic hatch spoiler lip
    gbox("spoiler", (0, 1.33, 1.18), (w - 0.18, 0.05, 0.16), "ink", bevel=0.01)
    # wrap-around colour-coded plastic bumpers (the 90s tell: no chrome!)
    gbox("bumper-f", (0, 0.40, -1.92), (w + 0.04, 0.18, 0.12), body, bevel=0.02)
    gbox("bumper-f-trim", (0, 0.44, -1.98), (w + 0.02, 0.04, 0.02), "ink")
    gbox("bumper-b", (0, 0.41, 1.92), (w + 0.04, 0.18, 0.12), body, bevel=0.02)
    gbox("grille", (0, 0.62, -1.91), (0.68, 0.11, 0.03), "ink")
    gbox("plate-f", (0, 0.41, -1.99), (0.48, 0.11, 0.015), "plate")
    gbox("plate-b", (0, 0.58, 1.93), (0.48, 0.11, 0.015), "yellow")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.57, 0.63, -1.89), (0.34, 0.13, 0.04), "headlamp")
        gbox(f"ind{sx}", (sx * 0.79, 0.63, -1.87), (0.10, 0.12, 0.05), "orange")
        gbox(f"tail{sx}", (sx * 0.62, 0.68, 1.91), (0.34, 0.15, 0.03), "tail")
    gbox("sill", (0, 0.28, 0.0), (w - 0.04, 0.06, 2.5), "ink")
    _wheels(w, L, r=0.30, hub_col="phone-silver", inset=0.68)


def car_saloon_95():
    """Mid-90s curvy 'jellymould' family saloon (Acts 2-3): swooping bonnet, raked cabin, boot deck, forest green."""
    w, L = 1.74, 4.15
    body = "car-95-green"
    _prism_x("body", [
        (-2.05, 0.30), (-2.08, 0.54), (-1.85, 0.70), (-0.98, 0.85),
        (1.30, 0.88), (1.96, 0.84), (2.06, 0.70), (2.07, 0.46), (1.95, 0.30),
    ], w, body)
    _prism_x("cabin-glass", [
        (-0.96, 0.84), (-0.28, 1.33), (0.86, 1.33), (1.50, 0.86),
    ], w - 0.16, "car-glass")
    _prism_x("roof", [
        (-0.30, 1.31), (0.88, 1.31), (0.82, 1.38), (-0.22, 1.38),
    ], w - 0.14, body)
    for sx in (-1, 1):
        k.beam(f"pillar-a{sx}", G(sx * (w / 2 - 0.09), 0.85, -0.94), G(sx * (w / 2 - 0.10), 1.34, -0.28), 0.07, M(body))
        gbox(f"pillar-b{sx}", (sx * (w / 2 - 0.09), 1.08, 0.22), (0.05, 0.48, 0.08), "ink")
        k.beam(f"pillar-c{sx}", G(sx * (w / 2 - 0.09), 0.86, 1.46), G(sx * (w / 2 - 0.10), 1.34, 0.84), 0.09, M(body))
        gbox(f"rub{sx}", (sx * (w / 2 + 0.006), 0.55, 0.0), (0.015, 0.05, 2.65), "ink")
        gbox(f"handle-f{sx}", (sx * (w / 2 + 0.01), 0.76, -0.05), (0.02, 0.03, 0.13), body)
        gbox(f"handle-r{sx}", (sx * (w / 2 + 0.01), 0.77, 0.72), (0.02, 0.03, 0.13), body)
        gbox(f"mirror{sx}", (sx * (w / 2 + 0.09), 0.93, -0.66), (0.14, 0.09, 0.08), body, bevel=0.015)
    gbox("bumper-f", (0, 0.40, -2.06), (w + 0.03, 0.19, 0.12), body, bevel=0.03)
    gbox("bumper-b", (0, 0.42, 2.06), (w + 0.03, 0.20, 0.12), body, bevel=0.03)
    gbox("grille", (0, 0.59, -2.04), (0.58, 0.10, 0.04), "ink", bevel=0.01)
    gbox("badge", (0, 0.60, -2.065), (0.08, 0.06, 0.01), "chrome")
    gbox("plate-f", (0, 0.39, -2.125), (0.48, 0.11, 0.015), "plate")
    gbox("plate-b", (0, 0.66, 2.075), (0.48, 0.11, 0.015), "yellow")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.56, 0.60, -2.01), (0.36, 0.12, 0.05), "headlamp", bevel=0.01)
        gbox(f"tail{sx}", (sx * 0.58, 0.71, 2.05), (0.40, 0.13, 0.04), "tail", bevel=0.01)
    gbox("sill", (0, 0.28, 0.0), (w - 0.04, 0.06, 2.7), "ink")
    _wheels(w, L, r=0.31, hub_col="chrome", inset=0.78)


def car_hatch_05():
    """2000s modern compact hatchback (Acts 4-5): tall bubble cabin, short bonnet, metallic silver, big clear headlamps, roof aerial stub."""
    w, L = 1.76, 3.95
    body = "car-05-silver"
    _prism_x("body", [
        (-1.95, 0.32), (-1.98, 0.62), (-1.78, 0.80), (-1.08, 0.94),
        (1.74, 0.98), (1.94, 0.86), (1.96, 0.52), (1.88, 0.32),
    ], w, body)
    # tall 2000s arched roofline
    _prism_x("cabin-glass", [
        (-1.05, 0.92), (-0.36, 1.47), (1.25, 1.46), (1.82, 0.94),
    ], w - 0.16, "car-glass")
    # darker privacy glass on the rear half
    gbox("tint-r", (0, 1.18, 0.92), (w - 0.15, 0.44, 1.15), "glass-black")
    _prism_x("roof", [
        (-0.38, 1.45), (1.28, 1.44), (1.22, 1.52), (-0.30, 1.52),
    ], w - 0.14, body)
    for sx in (-1, 1):
        k.beam(f"pillar-a{sx}", G(sx * (w / 2 - 0.09), 0.93, -1.03), G(sx * (w / 2 - 0.10), 1.47, -0.36), 0.08, M(body))
        gbox(f"pillar-b{sx}", (sx * (w / 2 - 0.08), 1.19, 0.22), (0.06, 0.52, 0.10), "ink")
        k.beam(f"pillar-c{sx}", G(sx * (w / 2 - 0.09), 0.94, 1.76), G(sx * (w / 2 - 0.10), 1.47, 1.24), 0.12, M(body))
        gbox(f"mirror{sx}", (sx * (w / 2 + 0.09), 1.02, -0.78), (0.14, 0.10, 0.08), body, bevel=0.015)
        gbox(f"handle-f{sx}", (sx * (w / 2 + 0.01), 0.85, -0.08), (0.02, 0.035, 0.14), body)
        gbox(f"handle-r{sx}", (sx * (w / 2 + 0.01), 0.87, 0.72), (0.02, 0.035, 0.14), body)
    # black lower crossover-style cladding + high brake light + bee-sting aerial
    gbox("cladding", (0, 0.32, 0.0), (w + 0.03, 0.10, L - 0.12), "ink")
    gbox("bumper-f", (0, 0.46, -1.96), (w + 0.04, 0.24, 0.12), body, bevel=0.03)
    gbox("bumper-b", (0, 0.46, 1.95), (w + 0.04, 0.24, 0.12), body, bevel=0.03)
    gbox("grille", (0, 0.52, -2.015), (0.86, 0.15, 0.02), "ink")
    gbox("plate-f", (0, 0.40, -2.025), (0.48, 0.11, 0.015), "plate")
    gbox("plate-b", (0, 0.52, 2.015), (0.48, 0.11, 0.015), "yellow")
    for sx in (-1, 1):
        # large swept clear 2000s headlamps & tall rear cluster
        gbox(f"headlamp{sx}", (sx * 0.60, 0.72, -1.91), (0.38, 0.18, 0.06), "led-white", bevel=0.015)
        gbox(f"tail{sx}", (sx * 0.70, 1.05, 1.88), (0.18, 0.36, 0.06), "tail", bevel=0.01)
    gbox("brake-high", (0, 1.44, 1.32), (0.34, 0.04, 0.03), "led-red")
    k.beam("aerial", G(0, 1.51, 0.95), G(0, 1.72, 1.12), 0.012, M("antenna-black"), round_=True)
    _wheels(w, L, r=0.33, hub_col="phone-silver", inset=0.66)


# ======================================================================================== roof props

def roof_aerial():
    """1980s chimney-lashed Yagi TV aerial (Acts 0-3): galvanised mast, lashing straps, dipole, 6 directors, X-reflector."""
    # chimney corner bracket + lashing bands at base (y = 0)
    gbox("bracket-v", (0, 0.18, -0.05), (0.24, 0.36, 0.03), "galv")
    for y in (0.07, 0.29):
        gbox(f"strap{y}", (0, y, -0.18), (0.28, 0.025, 0.26), "galv")
        gbox(f"clamp{y}", (0, y, 0.0), (0.08, 0.04, 0.08), "steel")
    gcyl("mast", (0, 0.0, 0.04), 0.022, 1.55, "galv", sides=8)
    # horizontal boom running along Z (reflector at -Z, directors toward +Z)
    k.beam("boom", G(0, 1.45, -0.42), G(0, 1.45, 0.82), 0.024, M("galv"))
    gbox("balun", (0, 1.43, -0.10), (0.06, 0.07, 0.09), "ink")
    # folded dipole
    k.beam("dipole-t", G(-0.38, 1.48, -0.10), G(0.38, 1.48, -0.10), 0.014, M("steel"))
    k.beam("dipole-b", G(-0.38, 1.42, -0.10), G(0.38, 1.42, -0.10), 0.014, M("steel"))
    for sx in (-1, 1):
        k.beam(f"dipole-e{sx}", G(sx * 0.38, 1.42, -0.10), G(sx * 0.38, 1.48, -0.10), 0.014, M("steel"))
    # 6 graduated director elements
    for i in range(6):
        z = 0.06 + i * 0.145
        span = 0.34 - i * 0.026
        k.beam(f"dir{i}", G(-span, 1.45, z), G(span, 1.45, z), 0.012, M("galv"))
    # rear X-reflector
    for sy in (-1, 1):
        k.beam(f"refl-a{sy}", G(-0.44, 1.45 + sy * 0.16, -0.40), G(0.44, 1.45 + sy * 0.16, -0.40), 0.014, M("galv"))
    k.beam("refl-v", G(0, 1.25, -0.40), G(0, 1.65, -0.40), 0.018, M("galv"))
    # coax tail down the mast
    k.beam("coax", G(0.02, 1.40, -0.08), G(0.03, 0.10, 0.02), 0.01, M("rubber"), round_=True)
    k.empty("wp-01-bolt", G(0, 0.25, 0.08))


def roof_dish():
    """Domestic oval dark-grey satellite TV mini-dish (Acts 2-5): wall bracket, cranked arm, tilted oval bowl, LNB horn & coax loop."""
    # wall/chimney mounting plate on z=0, projecting to +Z
    gbox("plate", (0, 0, 0.01), (0.16, 0.22, 0.02), "galv")
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.cylinder(f"bolt{sx}{sy}", G(sx * 0.055, sy * 0.08, 0.022), 0.008, 0.012, M("steel"), axis="Y", sides=6)
    # cranked L-arm
    k.beam("arm-out", G(0, 0, 0.02), G(0, 0, 0.26), 0.032, M("galv"), round_=True)
    k.beam("arm-up", G(0, 0, 0.26), G(0, 0.42, 0.26), 0.032, M("galv"), round_=True)
    gbox("clamp", (0, 0.34, 0.29), (0.09, 0.12, 0.08), "ink")
    # oval parabolic dish tilted 25 deg skyward (wider horizontally than tall)
    tilt = math.radians(-25)
    dish_root = k.empty("dish-pivot", G(0, 0.42, 0.34))
    dish_root.rotation_euler = (tilt, 0, 0)
    bowl = k.cone("dish-bowl", (0, 0, 0), 0.36, 0.10, 0.10, M("dish-dark"), sides=18, parent=dish_root, rot=(-math.pi / 2, 0, 0))
    bowl.scale = (1.15, 1.0, 0.82)
    bpy.context.view_layer.objects.active = bowl
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    rim = k.cylinder("dish-rim", (0, -0.048, 0), 0.365, 0.018, M("lamp-dark"), axis="Y", sides=18, parent=dish_root)
    rim.scale = (1.15, 1.0, 0.82)
    bpy.context.view_layer.objects.active = rim
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    # LNB feed boom jutting out from bottom of dish
    k.beam("lnb-arm", (0, -0.02, -0.18), (0, -0.34, -0.05), 0.02, M("lamp-dark"), parent=dish_root)
    k.cylinder("lnb-head", (0, -0.35, -0.02), 0.032, 0.085, M("phone-grey"), axis="Y", sides=10, parent=dish_root)
    k.cylinder("lnb-cap", (0, -0.305, -0.02), 0.026, 0.018, M("panel-white"), axis="Y", sides=10, parent=dish_root)
    # coax drip loop
    k.beam("coax-a", (0.01, -0.36, -0.05), (0.02, -0.22, -0.22), 0.01, M("rubber"), parent=dish_root, round_=True)
    k.beam("coax-b", (0.02, -0.22, -0.22), (0.02, 0.05, -0.16), 0.01, M("rubber"), parent=dish_root, round_=True)
    k.empty("wp-01-bolt", G(0, 0.10, 0.15))


def roof_solar():
    """Act 5 rooftop solar panel pair: two framed dark-blue PV panels pitched at 30.5 deg to sit flush on house.a..f roofs."""
    pitch = math.atan2(2.3, 3.9)  # exact roof slope of house.a..f in town.py (~30.5 deg)
    root = k.empty("solar-pitch", G(0, 0, 0))
    # Blender +X rotation tilts (0, 0, +1) normal toward -Y (Godot +Z, the front roof slope)
    root.rotation_euler = (pitch, 0, 0)
    # mounting rails underneath
    for ly in (-0.36, 0.36):
        k.box(f"rail{ly}", (0, ly, 0.035), (2.42, 0.04, 0.035), M("galv"), parent=root)
        for lx in (-0.95, 0.0, 0.95):
            k.box(f"hook{ly}{lx}", (lx, ly, 0.012), (0.05, 0.09, 0.024), M("steel"), parent=root)
    # two PV panels side by side
    pw, ph = 1.12, 1.05
    for idx, cx in enumerate((-0.59, 0.59)):
        k.box(f"frame{idx}", (cx, 0, 0.07), (pw, ph, 0.042), M("phone-silver"), parent=root)
        k.box(f"cells{idx}", (cx, 0, 0.088), (pw - 0.06, ph - 0.06, 0.012), M("solar"), parent=root)
        # crisp cell grid lines (busbars)
        for c in range(1, 4):
            gx = cx - (pw - 0.06) / 2 + c * (pw - 0.06) / 4
            k.box(f"grid-v{idx}{c}", (gx, 0, 0.095), (0.012, ph - 0.07, 0.004), M("solar-line"), parent=root)
        for r in range(1, 5):
            gy = -(ph - 0.06) / 2 + r * (ph - 0.06) / 5
            k.box(f"grid-h{idx}{r}", (cx, gy, 0.095), (pw - 0.07, 0.012, 0.004), M("solar-line"), parent=root)
    # small black DC junction box tucked at the top edge
    k.box("jbox", (0, 0.45, 0.05), (0.14, 0.10, 0.05), M("ink"), parent=root)


# ======================================================================================== street furniture

def street_lamp_led():
    """Act 5 sleek white-LED street lamp: anthracite column, clean arm, flat finned LED head; matches street.lamp lens at (0, 5.05, -1.45)."""
    gcyl("base", (0, 0, 0), 0.13, 0.65, "lamp-dark", sides=8, r2=0.095)
    gcyl("column", (0, 0.65, 0), 0.08, 4.45, "lamp-dark", sides=8, r2=0.055)
    gbox("door", (0, 0.95, 0.082), (0.085, 0.34, 0.018), "steel")
    gbox("numplate", (0, 1.9, 0.076), (0.08, 0.11, 0.01), "yellow")
    # sleek modern angled outreach arm
    k.beam("arm-a", G(0, 5.05, 0.0), G(0, 5.20, -1.18), 0.062, M("lamp-dark"), round_=True)
    gbox("collar", (0, 5.05, 0.0), (0.13, 0.16, 0.13), "lamp-dark")
    # flat finned cobra LED luminaire centred at (0, 5.13, -1.45)
    gbox("head", (0, 5.14, -1.45), (0.34, 0.08, 0.62), "lamp-dark", bevel=0.015)
    for i in range(6):
        gbox(f"fin{i}", (-0.12 + i * 0.048, 5.195, -1.42), (0.016, 0.032, 0.48), "phone-grey")
    # crisp cool-white LED emitter array underneath (matches TownDressing lens position)
    gbox("lens-frame", (0, 5.095, -1.45), (0.28, 0.02, 0.50), "phone-silver")
    gbox("lens", (0, 5.08, -1.45), (0.24, 0.018, 0.44), "led-white")
    gcyl("photocell", (0, 5.18, -1.24), 0.028, 0.045, "car-glass", sides=8)
    k.empty("lamp-lens", G(0, 5.05, -1.45))


def street_phone_box_card():
    """Late-80s/90s modern glass & steel Phonecard kiosk (Acts 1-3): full-height glass, blue/yellow stripe, card payphone inside."""
    gbox("base", (0, 0.05, 0), (1.05, 0.10, 1.05), "concrete")
    # brushed-steel frame posts
    for sx in (-1, 1):
        for sz in (-1, 1):
            gbox(f"post{sx}{sz}", (sx * 0.46, 1.25, sz * 0.46), (0.075, 2.32, 0.075), "phone-silver")
    # glass sides (3 sides enclosed, front +Z open-framed glazed door)
    for side, (ox, oz, ax) in enumerate(((0, 0.47, "x"), (0, -0.47, "x"), (0.47, 0, "z"), (-0.47, 0, "z"))):
        pane_s = (0.84, 1.98, 0.02) if ax == "x" else (0.02, 1.98, 0.84)
        gbox(f"glass{side}", (ox, 1.24, oz), pane_s, "glass-in")
        # signature corporate blue + yellow privacy band at waist height
        band_s = (0.85, 0.24, 0.03) if ax == "x" else (0.03, 0.24, 0.85)
        gbox(f"band-b{side}", (ox, 1.18, oz), band_s, "phonecard-blue")
        trim_s = (0.85, 0.055, 0.032) if ax == "x" else (0.032, 0.055, 0.85)
        gbox(f"band-y{side}", (ox, 1.04, oz), trim_s, "poster-yellow")
        # kick plate & illuminated top fascia
        kick_s = (0.84, 0.20, 0.04) if ax == "x" else (0.04, 0.20, 0.84)
        gbox(f"kick{side}", (ox, 0.18, oz), kick_s, "lamp-dark")
        head_s = (0.94, 0.26, 0.06) if ax == "x" else (0.06, 0.26, 0.94)
        gbox(f"head{side}", (ox, 2.34, oz), head_s, "phonecard-blue")
    # crisp PHONECARD signage on front and sides
    label("sign-f", "PHONECARD", (0, 2.34, 0.505), 0.088, "paper-white")
    label("sign-l", "PHONE", (-0.505, 2.34, 0), 0.095, "paper-white", face="-X")
    label("sign-r", "PHONE", (0.505, 2.34, 0), 0.095, "paper-white", face="+X")
    gbox("door-handle", (0.34, 1.15, 0.50), (0.035, 0.36, 0.045), "lamp-dark")
    # stepped metallic roof cap
    gbox("roof", (0, 2.50, 0), (1.06, 0.09, 1.06), "lamp-dark", bevel=0.02)
    gbox("roof-top", (0, 2.57, 0), (0.92, 0.06, 0.92), "phone-silver", bevel=0.015)
    # stainless card payphone inside on back wall
    gbox("unit", (0, 1.45, -0.36), (0.28, 0.44, 0.15), "phone-silver", bevel=0.01)
    gbox("unit-lcd", (0.04, 1.57, -0.28), (0.12, 0.05, 0.01), "lcd")
    gbox("card-slot", (0.04, 1.48, -0.28), (0.09, 0.025, 0.012), "phonecard-blue")
    gbox("keypad", (0.04, 1.36, -0.28), (0.11, 0.12, 0.01), "ink")
    gbox("handset", (-0.09, 1.48, -0.27), (0.055, 0.24, 0.055), "ink", bevel=0.008)
    gbox("shelf", (0, 1.08, -0.32), (0.52, 0.04, 0.22), "phone-silver")
    gbox("sticker", (0.26, 1.56, -0.44), (0.20, 0.14, 0.01), "poster-yellow")


def street_phone_box_gone():
    """Act 4-5 removed phone box scar: weathered concrete pad, four sawn-off rusty bolts, capped telecom duct stub."""
    gbox("pad", (0, 0.045, 0), (1.05, 0.09, 1.05), "concrete")
    gbox("scar", (0, 0.092, 0), (0.92, 0.005, 0.92), "lamp-dark")
    for sx in (-1, 1):
        for sz in (-1, 1):
            gcyl(f"bolt{sx}{sz}", (sx * 0.43, 0.09, sz * 0.43), 0.018, 0.032, "rust", sides=6)
    # capped grey underground telecom duct stub with hazard tape
    gcyl("duct", (0.0, 0.09, -0.28), 0.045, 0.22, "pipe-grey", sides=8)
    gcyl("duct-cap", (0.0, 0.30, -0.28), 0.052, 0.035, "ink", sides=8)
    gcyl("duct-tape", (0.0, 0.22, -0.28), 0.049, 0.055, "yellow", sides=8)
    # tiny council removal marker peg
    gcyl("peg", (0.30, 0.09, 0.22), 0.02, 0.28, "yellow", sides=6)
    gbox("peg-top", (0.30, 0.36, 0.22), (0.12, 0.08, 0.02), "paper-white")


# ======================================================================================== NezTel modern van (Act 2-5)

def vehicle_nez_van_mod():
    """Rebranded 1990s/2000s NezTel corporate fleet van (Acts 2-5): white body, sloped cab, blue/cyan swoop, NEZTEL livery, lightbar, pipe tube."""
    Wd, L = 2.0, 4.6
    # sculpted van body with raked modern cab front
    _prism_x("body", [
        (-2.28, 0.36), (-2.30, 0.88), (-2.08, 1.12), (-1.56, 1.30),
        (-1.05, 1.95), (2.25, 1.95), (2.30, 1.85), (2.30, 0.36),
    ], Wd, "white-paint")
    # raked windscreen & side cab windows
    _prism_x("windscreen", [
        (-1.60, 1.26), (-1.08, 1.88), (-0.98, 1.88), (-1.50, 1.26),
    ], Wd - 0.16, "car-glass")
    for sx in (-1, 1):
        gbox(f"cab-win{sx}", (sx * (Wd / 2 + 0.005), 1.54, -1.20), (0.015, 0.46, 0.72), "car-glass")
        # bold corporate blue lower band + diagonal cyan accent swoop
        gbox(f"band-blue{sx}", (sx * (Wd / 2 + 0.008), 0.68, 0.30), (0.018, 0.28, 3.60), "nez-blue")
        gbox(f"band-cyan{sx}", (sx * (Wd / 2 + 0.010), 0.86, 0.55), (0.018, 0.10, 3.10), "nez-cyan")
        k.beam(f"swoop{sx}", G(sx * (Wd / 2 + 0.010), 0.86, -0.96), G(sx * (Wd / 2 + 0.010), 1.32, -0.58), 0.10, M("nez-cyan"))
        label(f"logo{sx}", "NEZTEL", (sx * (Wd / 2 + 0.016), 1.38, 0.62), 0.38, "nez-blue", face="+X" if sx > 0 else "-X")
        gbox(f"mirror{sx}", (sx * (Wd / 2 + 0.11), 1.42, -1.55), (0.12, 0.24, 0.07), "ink", bevel=0.01)
    # rear doors + branding
    gbox("rear-seam", (0, 1.16, 2.305), (0.025, 1.54, 0.01), "ink")
    gbox("rear-band", (0, 0.68, 2.308), (Wd - 0.08, 0.26, 0.015), "nez-blue")
    label("rear-logo", "NEZTEL", (0, 1.42, 2.312), 0.24, "nez-blue", face="+Z")
    # modern black plastic bumpers, grille & clear headlamps
    gbox("bumper-f", (0, 0.44, -2.31), (Wd + 0.06, 0.22, 0.12), "ink", bevel=0.02)
    gbox("bumper-b", (0, 0.44, 2.31), (Wd + 0.06, 0.22, 0.12), "ink", bevel=0.02)
    gbox("grille", (0, 0.78, -2.295), (0.95, 0.18, 0.02), "ink")
    gbox("plate-f", (0, 0.43, -2.375), (0.50, 0.12, 0.015), "plate")
    gbox("plate-b", (0, 0.54, 2.375), (0.50, 0.12, 0.015), "yellow")
    for sx in (-1, 1):
        gbox(f"headlamp{sx}", (sx * 0.72, 0.80, -2.27), (0.34, 0.20, 0.05), "led-white", bevel=0.01)
        gbox(f"tail{sx}", (sx * 0.84, 0.95, 2.305), (0.16, 0.42, 0.03), "tail")
    # roof rack, amber lightbar & silver conduit pipe tube
    gbox("rack", (0, 2.02, 0.62), (1.68, 0.06, 2.95), "lamp-dark")
    gbox("lightbar", (0, 2.03, -0.82), (0.96, 0.11, 0.22), "orange", bevel=0.02)
    gbox("lightbar-mid", (0, 2.035, -0.82), (0.28, 0.115, 0.225), "white-paint")
    k.cylinder("pipe-tube", G(-0.56, 2.13, 0.65), 0.10, 3.05, M("phone-silver"), axis="Y", sides=10)
    k.cylinder("pipe-cap-f", G(-0.56, 2.13, -0.88), 0.105, 0.05, M("nez-blue"), axis="Y", sides=10)
    gbox("ladder", (0.36, 2.10, 0.65), (0.46, 0.08, 2.90), "galv")
    _wheels(Wd, L, r=0.36, hub_col="phone-silver", inset=0.80)


# ======================================================================================== Sol's evolving shop windows (Acts 1-5)
# Each dressing sits on Sol's display shelf: pivot (0, 0, 0) = bottom-centre of the shelf top,
# facing +Z (out onto Main Street), width <= 2.35 m, depth <= 0.52 m, height <= 1.28 m.

def _sign_card(name, x, y, z, w, h, bg, text_lines, fg="ink", rot_y=0.0, text_size=0.085, stand_col="steel"):
    """Freestanding display card on a proper grounded stand reaching y=0 (never floating)."""
    card = gbox(f"{name}-card", (x, y + h / 2, z), (w, h, 0.016), bg, rot_y=rot_y)
    if y > 0.03:
        gcyl(f"{name}-pole", (x, 0.015, z - 0.02), 0.014, y + h * 0.45, stand_col, sides=8)
        gbox(f"{name}-base", (x, 0.01, z - 0.02), (min(w * 0.55, 0.28), 0.02, 0.18), stand_col, rot_y=rot_y)
    else:
        gbox(f"{name}-strut", (x, y + h * 0.35, z - 0.07), (0.04, h * 0.7, 0.10), "cardboard", rot_y=rot_y)
    lbl = label(f"{name}-txt", text_lines, (x, y + h / 2, z + 0.012), text_size, fg)
    if rot_y:
        lbl.rotation_euler = (math.pi / 2, 0, rot_y)
    return card


def age_sols_act1():
    """Sol's window, Act 1 (1985-89): top-loading VHS video recorder + rental tapes, cream wedge 8-bit home computer + green CRT, cassette deck."""
    # Left: chunky silver/black VHS VCR + colourful rental tape stack
    gbox("vcr-body", (-0.78, 0.08, 0.0), (0.50, 0.16, 0.34), "phone-silver", bevel=0.01)
    gbox("vcr-face", (-0.78, 0.08, 0.172), (0.48, 0.13, 0.01), "ink")
    gbox("vcr-slot", (-0.88, 0.10, 0.178), (0.20, 0.04, 0.008), "phone-grey")
    gbox("vcr-clock", (-0.64, 0.10, 0.178), (0.11, 0.035, 0.008), "led-red")
    gbox("vcr-deck", (-0.88, 0.165, 0.0), (0.22, 0.02, 0.18), "lamp-dark")
    for i, col in enumerate(("vhs-red", "vhs-blue", "poster-yellow", "awning-red")):
        gbox(f"vhs{i}", (-0.78 + (i - 1.5) * 0.04, 0.21 + i * 0.045, -0.02), (0.24, 0.042, 0.15), col)
    # Centre: 8-bit home micro (classic cream wedge keyboard) + colour CRT glowing green + tape deck
    gbox("plinth-c", (0.02, 0.05, -0.04), (0.82, 0.10, 0.44), "shop-navy")
    # small CRT monitor behind the micro
    gbox("crt-case", (-0.08, 0.30, -0.10), (0.40, 0.38, 0.32), "beige", bevel=0.015)
    gbox("crt-bezel", (-0.08, 0.31, 0.062), (0.34, 0.28, 0.012), "ink")
    gbox("crt-screen", (-0.08, 0.31, 0.070), (0.30, 0.24, 0.008), "screen-green")
    # wedge home micro in front
    gbox("micro-body", (-0.04, 0.135, 0.14), (0.44, 0.065, 0.22), "cream", bevel=0.008)
    gbox("micro-keys", (-0.04, 0.17, 0.16), (0.38, 0.015, 0.12), "ink")
    gbox("micro-fn", (-0.04, 0.172, 0.07), (0.34, 0.015, 0.03), "vhs-red")
    # cassette data recorder beside it
    gbox("tape-deck", (0.30, 0.13, 0.08), (0.18, 0.06, 0.24), "phone-grey", bevel=0.006)
    gbox("tape-win", (0.30, 0.162, 0.06), (0.12, 0.008, 0.09), "ink")
    # Right: push-button telephone on riser + loud 1986 HOME MICRO / VHS display card
    gbox("phone-riser", (0.76, 0.10, 0.06), (0.34, 0.20, 0.28), "awning-red")
    gbox("pb-base", (0.76, 0.24, 0.06), (0.22, 0.08, 0.20), "phone-cream", bevel=0.01)
    gbox("pb-handset", (0.76, 0.30, 0.04), (0.24, 0.05, 0.06), "phone-cream", bevel=0.01)
    gbox("pb-keys", (0.76, 0.282, 0.11), (0.10, 0.01, 0.09), "ink")
    _sign_card("card1", 0.78, 0.38, -0.08, 0.56, 0.50, "poster-yellow", "HOME\nMICRO\n& VHS", "vhs-red", rot_y=-0.12, text_size=0.082)


def age_sols_act2():
    """Sol's window, Act 2 (1989-95): two chunky brick mobile phones on blue risers, fax machine, cordless phone, boxed 14.4k modems."""
    # Left: stepped navy plinth with TWO giant brick mobiles + starburst sticker
    gbox("brick-plinth-a", (-0.82, 0.12, -0.02), (0.48, 0.24, 0.34), "shop-navy")
    gbox("brick-plinth-b", (-0.68, 0.28, -0.06), (0.24, 0.10, 0.24), "phonecard-blue")
    for idx, (bx, by, bz) in enumerate(((-0.92, 0.24, 0.04), (-0.68, 0.33, -0.04))):
        gbox(f"brick{idx}", (bx, by + 0.14, bz), (0.08, 0.28, 0.06), "phone-grey", bevel=0.008)
        gcyl(f"brick-ant{idx}", (bx + 0.024, by + 0.28, bz - 0.01), 0.006, 0.16, "antenna-black", sides=6)
        gbox(f"brick-lcd{idx}", (bx, by + 0.23, bz + 0.032), (0.055, 0.032, 0.006), "lcd")
        gbox(f"brick-keys{idx}", (bx, by + 0.11, bz + 0.032), (0.056, 0.13, 0.006), "ink")
    # Centre: desktop Fax Machine with curling white paper + 1st-gen cordless phone
    gbox("fax-body", (-0.05, 0.08, 0.02), (0.44, 0.16, 0.32), "cream", bevel=0.012)
    gbox("fax-tray", (-0.05, 0.21, -0.10), (0.30, 0.18, 0.03), "paper-white")
    gbox("fax-handset", (-0.23, 0.17, 0.02), (0.06, 0.05, 0.24), "cream", bevel=0.008)
    gbox("fax-keys", (0.04, 0.162, 0.08), (0.20, 0.01, 0.10), "ink")
    gbox("cordless-base", (0.32, 0.05, 0.08), (0.16, 0.10, 0.18), "beige", bevel=0.008)
    gbox("cordless-hs", (0.32, 0.19, 0.08), (0.065, 0.22, 0.05), "beige", bevel=0.008)
    gcyl("cordless-ant", (0.34, 0.30, 0.07), 0.004, 0.22, "chrome", sides=6)
    # Right: stack of boxed 14.4K MODEM cartons + GO MOBILE! poster
    for r in range(3):
        bx = 0.78 + (r % 2) * 0.03
        gbox(f"m14-box{r}", (bx, 0.07 + r * 0.145, 0.04), (0.42, 0.14, 0.26), "box-beige")
        gbox(f"m14-band{r}", (bx, 0.07 + r * 0.145, 0.172), (0.42, 0.045, 0.006), "nez-cyan")
    label("m14-lbl", "14.4K", (0.78, 0.36, 0.177), 0.055, "paper-white")
    _sign_card("card2", 0.05, 0.44, -0.14, 0.72, 0.48, "poster-yellow", "GO MOBILE!\nFAX & 14.4K", "shop-navy", text_size=0.082)


def age_sols_act3():
    """Sol's window, Act 3 (1995-2001): beige desktop PC tower + glowing blue CRT + keyboard/mouse + 56K Internet packs."""
    # Left: full 1998 beige PC setup
    gbox("pc-tower", (-0.92, 0.24, -0.02), (0.22, 0.48, 0.40), "beige", bevel=0.01)
    gbox("pc-cd", (-0.92, 0.41, 0.182), (0.16, 0.045, 0.008), "beige-dark")
    gbox("pc-floppy", (-0.92, 0.34, 0.182), (0.11, 0.025, 0.008), "ink")
    gbox("pc-led", (-0.86, 0.26, 0.182), (0.018, 0.018, 0.008), "led-green")
    # chubby 15-inch beige CRT monitor glowing desktop blue
    gbox("crt-stand", (-0.42, 0.04, -0.02), (0.26, 0.08, 0.24), "beige")
    gbox("crt-body", (-0.42, 0.28, -0.02), (0.42, 0.38, 0.38), "beige", bevel=0.02)
    gbox("crt-bezel", (-0.42, 0.29, 0.172), (0.36, 0.30, 0.012), "beige-dark")
    gbox("crt-scr", (-0.42, 0.29, 0.180), (0.31, 0.25, 0.008), "screen-blue")
    gbox("crt-bar", (-0.42, 0.185, 0.185), (0.31, 0.025, 0.004), "phone-silver")
    # keyboard + mouse on blue mat + tiny speakers
    gbox("kbd", (-0.42, 0.022, 0.21), (0.42, 0.032, 0.14), "beige", bevel=0.005)
    gbox("kbd-keys", (-0.42, 0.04, 0.21), (0.38, 0.008, 0.10), "beige-dark")
    gbox("mat", (-0.10, 0.006, 0.20), (0.16, 0.01, 0.15), "phonecard-blue")
    gbox("mouse", (-0.10, 0.024, 0.20), (0.06, 0.028, 0.09), "beige", bevel=0.01)
    for sx in (-0.68, -0.16):
        gbox(f"spk{sx}", (sx, 0.10, 0.06), (0.08, 0.20, 0.09), "beige", bevel=0.006)
    # Centre: pyramid of 56K INTERNET starter boxes + sleek dark 56k modem on top
    for i, (bx, by, col) in enumerate(((0.18, 0.11, "phonecard-blue"), (0.46, 0.11, "vhs-red"), (0.32, 0.33, "poster-yellow"))):
        gbox(f"pack{i}", (bx, by, 0.04), (0.24, 0.22, 0.14), col)
        gbox(f"pack-lbl{i}", (bx, by + 0.02, 0.112), (0.18, 0.10, 0.006), "paper-white")
    gbox("mod56", (0.32, 0.47, 0.04), (0.22, 0.05, 0.16), "lamp-dark", bevel=0.008)
    for j in range(4):
        gbox(f"mod56-led{j}", (0.25 + j * 0.04, 0.47, 0.122), (0.014, 0.014, 0.006), "led-green" if j < 3 else "led-red")
    # Right: GET ONLINE! / 56K stand
    _sign_card("card3", 0.84, 0.10, 0.0, 0.56, 0.62, "phonecard-blue", "GET\nONLINE!\n56K PC", "poster-yellow", rot_y=-0.10, text_size=0.086)


def age_sols_act4():
    """Sol's window, Act 4 (2001-07): silver-bezelled widescreen flat TV, open silver laptop on riser, black Wi-Fi broadband router & boxes."""
    # Left: silver-framed widescreen flat-panel TV on pedestal
    gbox("tv-foot", (-0.66, 0.02, -0.02), (0.38, 0.03, 0.24), "phone-silver", bevel=0.006)
    gbox("tv-neck", (-0.66, 0.11, -0.04), (0.10, 0.18, 0.06), "phone-grey")
    gbox("tv-frame", (-0.66, 0.42, -0.02), (0.86, 0.52, 0.06), "phone-silver", bevel=0.012)
    gbox("tv-scr", (-0.66, 0.43, 0.012), (0.76, 0.42, 0.008), "screen-lit")
    gbox("tv-band", (-0.66, 0.30, 0.018), (0.76, 0.14, 0.004), "leaf-2")
    gbox("tv-led", (-0.30, 0.19, 0.013), (0.016, 0.012, 0.004), "led-green")
    # Centre: open silver laptop on white display plinth + black twin-antenna Wi-Fi router
    gbox("lap-riser", (0.12, 0.08, 0.02), (0.48, 0.16, 0.38), "panel-white")
    gbox("lap-deck", (0.12, 0.172, 0.06), (0.36, 0.022, 0.25), "phone-silver", bevel=0.004)
    gbox("lap-keys", (0.12, 0.185, 0.04), (0.31, 0.004, 0.11), "ink")
    lid = gbox("lap-lid", (0.12, 0.29, -0.08), (0.36, 0.24, 0.014), "phone-silver", bevel=0.004)
    lid.rotation_euler = (math.radians(-18), 0, 0)
    lscr = gbox("lap-scr", (0.12, 0.29, -0.071), (0.32, 0.20, 0.004), "screen-blue")
    lscr.rotation_euler = (math.radians(-18), 0, 0)
    # broadband router beside it
    gbox("rtr-body", (0.52, 0.05, 0.08), (0.24, 0.06, 0.16), "phone-black", bevel=0.01)
    for sx in (-1, 1):
        k.beam(f"rtr-ant{sx}", G(0.52 + sx * 0.09, 0.07, 0.02), G(0.52 + sx * 0.12, 0.22, 0.01), 0.012, M("antenna-black"), round_=True)
    for j, col in enumerate(("led-green", "led-green", "led-cyan", "lamp-amber")):
        gbox(f"rtr-led{j}", (0.45 + j * 0.042, 0.05, 0.162), (0.018, 0.014, 0.006), col)
    # Right: crisp blue/white BROADBAND boxes + sign
    for r in range(2):
        gbox(f"bb-box{r}", (0.86, 0.09 + r * 0.185, 0.04), (0.34, 0.18, 0.22), "panel-white")
        gbox(f"bb-band{r}", (0.86, 0.11 + r * 0.185, 0.152), (0.34, 0.06, 0.006), "nez-cyan")
    _sign_card("card4", 0.56, 0.36, -0.10, 0.62, 0.46, "panel-white", "BROADBAND\n& WIFI", "phonecard-blue", text_size=0.078)


def age_sols_act5():
    """Sol's window, Act 5 (2007-10): slim black LED TV, 3 touchscreen phones on white minimalist risers, upright white fibre Wi-Fi router, NO BUTTONS."""
    # Left: ultra-thin black widescreen LED TV on chrome/glass pedestal
    gbox("ledtv-base", (-0.70, 0.015, -0.02), (0.36, 0.025, 0.22), "glass-black")
    gbox("ledtv-neck", (-0.70, 0.11, -0.03), (0.07, 0.18, 0.04), "chrome")
    gbox("ledtv-frame", (-0.70, 0.44, -0.02), (0.90, 0.54, 0.032), "phone-black", bevel=0.008)
    gbox("ledtv-scr", (-0.70, 0.44, -0.002), (0.84, 0.48, 0.006), "screen-lit")
    gbox("ledtv-art", (-0.70, 0.44, 0.002), (0.34, 0.24, 0.004), "telo-orange")
    # Centre: sleek white stepped stand with THREE black-glass touchscreen phones
    gbox("stand-base", (0.14, 0.05, 0.02), (0.68, 0.10, 0.36), "panel-white", bevel=0.008)
    for i, (px, py) in enumerate(((-0.08, 0.10), (0.14, 0.18), (0.36, 0.10))):
        gbox(f"riser{i}", (px, py / 2 + 0.05, 0.02), (0.14, py, 0.14), "panel-white")
        ph = gbox(f"touch{i}", (px, py + 0.13, 0.03), (0.095, 0.18, 0.016), "phone-black", bevel=0.006)
        ph.rotation_euler = (math.radians(15), 0, 0)
        sc = gbox(f"touch-scr{i}", (px, py + 0.132, 0.040), (0.082, 0.142, 0.004), "glass-black")
        sc.rotation_euler = (math.radians(15), 0, 0)
        # tiny colourful app tiles on the glass
        for j, col in enumerate(("led-cyan", "led-green", "telo-orange", "poster-yellow")):
            ti = gbox(f"tile{i}{j}", (px - 0.018 + (j % 2) * 0.036, py + 0.15 - (j // 2) * 0.038, 0.044), (0.022, 0.022, 0.003), col)
            ti.rotation_euler = (math.radians(15), 0, 0)
    # Right: upright sleek white dual-band Wi-Fi router + minimalist NO BUTTONS / FIBRE WIFI card
    gbox("fwifi-base", (0.72, 0.02, 0.08), (0.18, 0.03, 0.14), "phone-black")
    gbox("fwifi-body", (0.72, 0.17, 0.08), (0.07, 0.28, 0.20), "panel-white", bevel=0.012)
    gbox("fwifi-strip", (0.72, 0.17, 0.182), (0.016, 0.22, 0.006), "led-cyan")
    _sign_card("card5", 0.78, 0.36, -0.08, 0.62, 0.46, "panel-white", "NO BUTTONS.\nFIBRE WIFI", "telo-orange", rot_y=-0.08, text_size=0.078)


# ======================================================================================== night window-sill router (Acts 4-5)

def age_window_router():
    """Act 4-5 house window-sill Wi-Fi router: black box, twin angled antennas, bright LED strip facing +Z out the window."""
    gbox("body", (0, 0.03, 0), (0.24, 0.055, 0.14), "phone-black", bevel=0.008)
    gbox("bezel", (0, 0.03, 0.071), (0.21, 0.032, 0.005), "lamp-dark")
    for sx in (-1, 1):
        gbox(f"foot{sx}", (sx * 0.09, 0.004, 0), (0.03, 0.008, 0.10), "rubber")
        k.beam(f"ant{sx}", G(sx * 0.095, 0.05, -0.05), G(sx * 0.135, 0.21, -0.06), 0.012, M("antenna-black"), round_=True)
    # five unmistakable bright LEDs on the front face (+Z)
    for i, col in enumerate(("led-green", "led-green", "led-cyan", "led-cyan", "lamp-amber")):
        gbox(f"led{i}", (-0.072 + i * 0.036, 0.03, 0.075), (0.018, 0.014, 0.006), col)
    # yellow Ethernet patch plug on the back
    gbox("eth-plug", (0.04, 0.03, -0.078), (0.022, 0.018, 0.024), "yellow")
    k.beam("eth-cord", G(0.04, 0.03, -0.09), G(0.08, 0.01, -0.14), 0.009, M("yellow"), round_=True)


# ======================================================================================== Prop registry & rich D80 briefs

PROPS = {
    "car.hatch-90": (
        car_hatch_90, "1990s hatchback",
        "Act 1-2 family hatchback: sloped bonnet, raked windscreen, colour-coded bumpers, black side rub strip, tailgate spoiler. Front faces -Z.",
        "ground under centre of body (x 0, z 0)", True,
        {"charm": "Colour-coded plastic bumpers replacing 80s chrome; tiny black tailgate spoiler.", "usedBy": ["ages"]},
    ),
    "car.saloon-95": (
        car_saloon_95, "Mid-90s saloon",
        "Act 2-3 curvy 'jellymould' family saloon in forest green: low rounded nose, steeply raked cabin, boot deck, integrated bumpers. Front faces -Z.",
        "ground under centre of body (x 0, z 0)", True,
        {"charm": "Classic mid-90s forest-green paint and chrome bonnet badge.", "usedBy": ["ages"]},
    ),
    "car.hatch-05": (
        car_hatch_05, "2000s compact hatchback",
        "Act 4-5 silver compact hatchback: tall arched roofline, short stubby bonnet, large clear headlamps, dark rear glass, roof bee-sting aerial. Front faces -Z.",
        "ground under centre of body (x 0, z 0)", True,
        {"charm": "Metallic silver paint (the 2000s car-park colour) and a high-level brake light.", "usedBy": ["ages"]},
    ),
    "roof.aerial": (
        roof_aerial, "Roof TV aerial",
        "Act 0-3 chimney-lashed galvanised Yagi TV aerial: lashing straps, mast, folded dipole, six graduated directors and rear X-reflector. Faces +Z.",
        "bottom of chimney mounting bracket", False,
        {"anchors": {"wp-01-bolt": [0, 0.25, 0.08]}, "charm": "Galvanised lashing straps and a black coax tail running down the mast.", "usedBy": ["ages", "crews"]},
    ),
    "roof.dish": (
        roof_dish, "Satellite mini-dish",
        "Act 2-5 domestic oval dark-grey satellite TV dish on a cranked wall bracket with LNB feed arm and coax drip loop. Faces +Z.",
        "wall mounting plate centre (z 0)", False,
        {"anchors": {"wp-01-bolt": [0, 0.10, 0.15]}, "charm": "Neat little coax drip loop hanging off the LNB horn.", "usedBy": ["ages", "crews"]},
    ),
    "roof.solar": (
        roof_solar, "Roof solar panels",
        "Act 5 pair of aluminium-framed photovoltaic solar panels on twin rails, pitched at 30.5 deg to lie flush on house.a..f roofs.",
        "centre of mounting frame base", False,
        {"charm": "Exact house-roof pitch with silver busbar grid lines and a tucked-away DC isolator box.", "usedBy": ["ages"]},
    ),
    "street.lamp-led": (
        street_lamp_led, "White-LED street lamp",
        "Act 5 sleek anthracite street lamp with flat finned LED luminaire and crisp cool-white emitter array. Matches street.lamp lens at (0, 5.05, -1.45).",
        "ground centre; arm reaches -Z", False,
        {"anchors": {"lamp-lens": [0, 5.05, -1.45]}, "charm": "Finned heatsink ribs on top of the flat cobra head and a tiny council number tag.", "usedBy": ["ages", "crews"]},
    ),
    "street.phone-box-card": (
        street_phone_box_card, "Card phone box",
        "Act 1-3 modern glass-and-steel Phonecard kiosk: full-height glass, blue-and-yellow privacy band, PHONECARD fascia, stainless card payphone inside.",
        "ground centre; door faces +Z", False,
        {"charm": "No yellow phone book on the shelf any more; replaced by a card-slot payphone with a tiny LCD.", "usedBy": ["ages"]},
    ),
    "street.phone-box-gone": (
        street_phone_box_gone, "Removed phone box plinth",
        "Act 4-5 bare concrete slab left after the phone box is hauled away: dark square scar, four sawn-off rusty bolts, capped grey telecom duct with yellow tape.",
        "ground centre", False,
        {"charm": "Four rusty bolt stubs and a taped-over cable duct where Main Street's phone box used to stand.", "usedBy": ["ages"]},
    ),
    "vehicle.nez-van-mod": (
        vehicle_nez_van_mod, "Modern NezTel van",
        "Act 2-5 rebranded corporate NezTel fleet van: crisp white body, raked cab, blue and cyan livery stripes, bold NEZTEL lettering, amber roof lightbar and silver conduit pipe tube. Front faces -Z.",
        "ground under centre of body (x 0, z 0)", True,
        {"charm": "Rebranded from stodgy 'NATIONAL TELEPHONE' blue to slick white-and-cyan NEZTEL corporate livery.", "usedBy": ["ages"]},
    ),
    "age.sols-act1": (
        age_sols_act1, "Sol's window (Act 1: 1985-89)",
        "Shop display shelf dressing for Act 1: chunky VHS video recorder with rental tapes, cream wedge 8-bit home computer, green-glowing CRT, cassette deck and HOME MICRO & VHS sign.",
        "bottom centre of display shelf; faces +Z", False,
        {"charm": "Stacked colourful VHS rental boxes and red function keys on the wedge micro.", "usedBy": ["ages"]},
    ),
    "age.sols-act2": (
        age_sols_act2, "Sol's window (Act 2: 1989-95)",
        "Shop display shelf dressing for Act 2: two giant brick mobile phones on a blue plinth, desktop fax machine with curling paper, cordless phone, stacked 14.4K modem boxes and GO MOBILE! sign.",
        "bottom centre of display shelf; faces +Z", False,
        {"charm": "Two enormous grey brick phones given pride of place on velvet-blue risers.", "usedBy": ["ages"]},
    ),
    "age.sols-act3": (
        age_sols_act3, "Sol's window (Act 3: 1995-2001)",
        "Shop display shelf dressing for Act 3: full beige desktop PC tower, 15-inch CRT glowing desktop blue, keyboard and ball mouse, pyramid of 56K Internet starter boxes and GET ONLINE! sign.",
        "bottom centre of display shelf; faces +Z", False,
        {"charm": "A full beige 1998 PC rig complete with twin beige speakers and blue mousemat.", "usedBy": ["ages"]},
    ),
    "age.sols-act4": (
        age_sols_act4, "Sol's window (Act 4: 2001-07)",
        "Shop display shelf dressing for Act 4: silver-bezelled widescreen flat TV, open silver laptop on a white plinth, black twin-antenna Wi-Fi router, broadband boxes and BROADBAND & WIFI sign.",
        "bottom centre of display shelf; faces +Z", False,
        {"charm": "The first flat-panel TV and blinking Wi-Fi router taking over Sol's shelf.", "usedBy": ["ages"]},
    ),
    "age.sols-act5": (
        age_sols_act5, "Sol's window (Act 5: 2007-10)",
        "Shop display shelf dressing for Act 5: ultra-slim black LED TV, three black-glass touchscreen phones on white risers, upright white fibre Wi-Fi router and NO BUTTONS. / FIBRE WIFI sign.",
        "bottom centre of display shelf; faces +Z", False,
        {"charm": "Three buttonless black-glass phones with bright app tiles on minimalist white stands.", "usedBy": ["ages"]},
    ),
    "age.window-router": (
        age_window_router, "Window-sill Wi-Fi router",
        "Act 4-5 broadband Wi-Fi router sitting on a house's inner window sill: black housing, twin angled antennas, five bright green/cyan/amber LEDs facing +Z out the window.",
        "bottom centre; LEDs face +Z", False,
        {"charm": "Five unmistakable twinkling status LEDs visible from the pavement at night.", "usedBy": ["ages"]},
    ),
}


def build_age(pid):
    fn, name, what, pivot, single, extra = PROPS[pid]
    k.reset()
    fn()
    bpy.context.view_layer.update()
    if single:
        k.join_all(pid.replace(".", "-"))
    lo, hi = t.bounds()
    size = hi - lo
    centre = (lo + hi) / 2
    span = max(size.x, size.y, size.z)
    # Vehicles face -Z in Godot (+Y in Blender), so view from front-quarter (~32 deg);
    # +Z-facing props (windows, dishes, phone box, solar) view from street side (~200 deg).
    if pid.startswith(("car.", "vehicle.")):
        deg, dist, h_off = 32, span * 1.65 + 0.20, span * 0.42
    elif pid.startswith("age.sols-"):
        deg, dist, h_off = 192, span * 1.60 + 0.15, span * 0.36
    elif pid == "street.lamp-led":
        deg, dist, h_off = 115, span * 2.35, 1.4
        centre.y += 0.35
        centre.z += 0.15
    elif pid == "street.phone-box-card":
        deg, dist, h_off = 205, span * 2.15, span * 0.25
    elif pid == "roof.dish":
        deg, dist, h_off = 205, span * 2.15 + 0.15, span * 0.35
    elif pid == "roof.solar":
        deg, dist, h_off = 198, span * 1.65, span * 0.80
    else:
        deg, dist, h_off = 200, span * 1.70 + 0.20, span * 0.42
    k.preview(pid, distance=dist, height=centre.z + h_off, target=tuple(centre), views=((deg, "front"),))
    k.export(pid)
    os.replace(os.path.join(k.PREVIEWS, pid + "-front" + k.PREVIEW_EXT), os.path.join(k.PREVIEWS, pid + k.PREVIEW_EXT))
    rec = {
        "id": pid,
        "name": name,
        "what": what,
        "size": [round(size.x, 3), round(size.z, 3), round(size.y, 3)],
        "pivot": pivot,
        "tris": k.triangle_count(),
        "status": "modelled",
    }
    rec.update(extra)
    return rec


def update_briefs(results):
    path = os.path.join(k.ROOT, "game", "content", "props.json")
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    by_id = {p["id"]: p for p in data["props"]}
    for r in results:
        if r["id"] in by_id:
            by_id[r["id"]].update(r)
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
        r = build_age(pid)
        results.append(r)
        print(f"BUILT {r['id']}: {r['tris']} tris, size {r['size']}")
    update_briefs(results)
    print(f"AGES OK {len(results)} props")
