"""NET1, FX1/FIT1, and IW3 props: pair gain unit, exchange port cards (modem, ISDN, DSLAM),
heavy multi-pair augmentation cable drum on A-frame stand, hinged pavement joint pit, and
in-world markers (letterbox flag, door note, waterproof fault tag).

    blender -b --factory-startup --python tools/models/network.py -- all
    blender -b --factory-startup --python tools/models/network.py -- all --no-briefs --meta /path/meta.json

Godot coordinates through town.py's G()/gbox (x right, y up, front faces +Z).
Interaction work points (wp-*) and moving pivots (lid-pivot) are baked in per D80.
"""
import json
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, S, M, gbox, gcyl, poly, slab, label  # noqa: E402

# Reuse palette names already registered in game/content/surfaces.json (zero new surface keys needed).
k.PALETTE.update({
    "cabinet-grey": (0.60, 0.62, 0.60),
    "kit-grey": (0.55, 0.56, 0.58),
    "kit-dark": (0.20, 0.21, 0.23),
    "council-grey": (0.30, 0.30, 0.32),
    "galv": (0.70, 0.72, 0.72),
    "steel": (0.62, 0.64, 0.66),
    "chrome": (0.80, 0.81, 0.82),
    "screw": (0.70, 0.70, 0.66),
    "rubber": (0.10, 0.10, 0.11),
    "ink": (0.12, 0.12, 0.14),
    "port": (0.06, 0.06, 0.07),
    "rack-black": (0.12, 0.12, 0.13),
    "pcb": (0.10, 0.36, 0.20),
    "solar": (0.12, 0.20, 0.42),
    "chip": (0.08, 0.08, 0.09),
    "gold": (0.85, 0.70, 0.30),
    "brass": (0.78, 0.62, 0.25),
    "copper": (0.76, 0.44, 0.24),
    "cable-grey": (0.55, 0.56, 0.55),
    "led-green": (0.30, 0.90, 0.35),
    "led-red": (0.95, 0.20, 0.15),
    "lamp-amber": (1.00, 0.72, 0.18),
    "nez-blue": (0.12, 0.20, 0.50),
    "pin-blue": (0.15, 0.35, 0.80),
    "pipe-blue": (0.22, 0.42, 0.72),
    "wire-blue": (0.15, 0.30, 0.80),
    "wire-red": (0.80, 0.15, 0.12),
    "wire-yellow": (0.90, 0.80, 0.20),
    "wire-white": (0.90, 0.90, 0.88),
    "wire-green": (0.20, 0.60, 0.25),
    "telo-orange": (0.95, 0.48, 0.15),
    "sign-yellow": (0.95, 0.80, 0.20),
    "barrier-red": (0.90, 0.25, 0.15),
    "toolbox-red": (0.70, 0.16, 0.12),
    "pin-red": (0.85, 0.15, 0.12),
    "label": (0.95, 0.94, 0.88),
    "paper": (0.95, 0.93, 0.86),
    "paper-yellow": (0.95, 0.90, 0.55),
    "line": (0.60, 0.66, 0.78),
    "wood": (0.56, 0.41, 0.24),
    "wood-light": (0.72, 0.58, 0.36),
    "wood-dark": (0.36, 0.25, 0.15),
    "concrete": (0.68, 0.67, 0.64),
    "plinth": (0.48, 0.46, 0.43),
})

# Any palette colour we add that isn't in game/content/surfaces.json goes here -> surface key.
NEW_SURFACES = {}


def _join_subset(objs, name):
    """Join a specific list of mesh objects into one mesh named `name` (keeping the first object's parent & origin)."""
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


# ======================================================================================== 1. net.pair-gain
def net_pair_gain():
    """Pole/pillar-mounted Pair Gain Unit (centre-back pivot, front +Z, ~0.34 x 0.44 x 0.18 m):
    cast-grey weatherproof housing, angled rain hood, side cooling fins, mounting brackets,
    twin black rubber drop-cable glands underneath, PG-2 front badge, green status LED.
    Empties: wp-01-mount, wp-02-connect."""
    # Back pole-mounting straps & standoff bar (back face at z = 0)
    gbox("back-spine", (0, 0.01, 0.008), (0.12, 0.32, 0.016), "council-grey")
    for sy in (-1, 1):
        y = sy * 0.135
        gbox(f"bracket{sy}", (0, y, 0.010), (0.33, 0.032, 0.014), "galv")
        for sx in (-1, 1):
            k.cylinder(f"mount-bolt{sy}{sx}", G(sx * 0.148, y, 0.019), 0.008, 0.008, M("steel"), axis="Y", sides=6)

    # Weatherproof cast-grey metal housing
    gbox("body", (0, 0.01, 0.095), (0.28, 0.34, 0.15), "cabinet-grey", bevel=0.010)
    gbox("door", (0, 0.01, 0.172), (0.24, 0.295, 0.012), "kit-grey", bevel=0.004)
    # Door latch on right edge and 4 corner hex screws
    gbox("latch-base", (0.126, 0.01, 0.168), (0.022, 0.052, 0.022), "steel")
    gbox("latch-tongue", (0.135, 0.01, 0.178), (0.010, 0.024, 0.012), "council-grey")
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.cylinder(f"screw{sx}{sy}", G(sx * 0.105, 0.01 + sy * 0.128, 0.179), 0.006, 0.005, M("screw"), axis="Y", sides=6)

    # Side cooling fins (6 horizontal cast fins on each side -> total width 0.34 m)
    for sx in (-1, 1):
        for i in range(6):
            fy = -0.105 + i * 0.046
            gbox(f"fin{sx}{i}", (sx * 0.155, fy, 0.095), (0.030, 0.012, 0.125), "council-grey")

    # Angled overhanging rain hood on top (solid wedged cap with zero gap)
    slab("hood",
         (-0.165, 0.214, 0.006), (0.165, 0.214, 0.006),
         (0.165, 0.184, 0.192), (-0.165, 0.184, 0.192),
         0.020, "council-grey")
    poly("hood-fill", [
        (-0.155, 0.198, 0.016), (0.155, 0.198, 0.016),
        (0.155, 0.172, 0.180), (-0.155, 0.172, 0.180),
        (-0.155, 0.172, 0.016), (0.155, 0.172, 0.016),
    ], [(0, 1, 2, 3), (4, 5, 1, 0), (3, 2, 5, 4), (0, 3, 4), (1, 5, 2)], "council-grey")

    # Front stencilled PG-2 badge, orange TELO accent strip, green status LED, and test port
    gbox("badge-plate", (0, 0.072, 0.180), (0.16, 0.072, 0.005), "label")
    label("badge-text", "PG-2", (0, 0.072, 0.184), 0.045, "ink", face="+Z", extrude=0.0025)
    gbox("stripe", (0, -0.005, 0.1795), (0.20, 0.018, 0.004), "telo-orange")
    # Small green status LED in dark bezel
    k.cylinder("led-bezel", G(0.068, -0.075, 0.180), 0.013, 0.006, M("ink"), axis="Y", sides=10)
    k.cylinder("led-green", G(0.068, -0.075, 0.184), 0.0085, 0.006, M("led-green"), axis="Y", sides=10)
    # Recessed brass earthing / test lug on lower-left front
    k.cylinder("test-lug", G(-0.068, -0.075, 0.180), 0.011, 0.007, M("brass"), axis="Y", sides=8)
    k.cylinder("test-hole", G(-0.068, -0.075, 0.1835), 0.005, 0.003, M("ink"), axis="Y", sides=6)

    # Twin black rubber drop-cable glands underneath (extending down to y = -0.222)
    for sx in (-1, 1):
        gx = sx * 0.068
        gcyl(f"gland-nut{sx}", (gx, -0.174, 0.098), 0.022, 0.014, "galv", sides=6)
        gcyl(f"gland-body{sx}", (gx, -0.204, 0.098), 0.017, 0.030, "rubber", sides=10)
        gcyl(f"gland-boot{sx}", (gx, -0.222, 0.098), 0.009, 0.018, "rubber", sides=8, r2=0.014)

    # Work point empties (D80)
    k.empty("wp-01-mount", G(0, 0.135, 0.19))
    k.empty("wp-02-connect", G(0, -0.19, 0.14))


# ======================================================================================== 2-4. Exchange port cards
def _card_base(pcb_colour, face_colour, pull_colour, label_text):
    """Shared exchange card chassis (bottom centre, front +Z, matching kit.line-card scale ~0.22 x 0.062 x 0.32 m)."""
    # PCB horizontal near bottom, gold edge connector at back (-Z), faceplate at front (+Z)
    gbox("pcb", (0, 0.012, 0.0), (0.20, 0.010, 0.296), pcb_colour)
    # Card-guide edges along left/right of PCB
    for sx in (-1, 1):
        gbox(f"rail{sx}", (sx * 0.098, 0.012, 0.0), (0.006, 0.012, 0.292), "galv")
    # Gold edge connector at rear (-Z)
    gbox("edge", (0, 0.012, -0.148), (0.168, 0.015, 0.022), "gold")
    for x in (-0.042, 0.038):
        gbox(f"edge-key{x}", (x, 0.012, -0.155), (0.005, 0.016, 0.010), "ink")
    # Vertical faceplate facing +Z (bottom at y = 0)
    gbox("faceplate", (0, 0.031, 0.152), (0.22, 0.062, 0.010), face_colour, bevel=0.002)
    # Captive rack thumbscrews at far left & right of faceplate
    for sx in (-1, 1):
        k.cylinder(f"thumb{sx}", G(sx * 0.099, 0.031, 0.160), 0.0065, 0.008, M("chrome"), axis="Y", sides=8)
    # Front pull handle / tab on the left side of the faceplate
    for sy in (-1, 1):
        gbox(f"pull-post{sy}", (-0.072, 0.031 + sy * 0.015, 0.167), (0.012, 0.008, 0.022), pull_colour)
    gbox("pull-bar", (-0.072, 0.031, 0.178), (0.014, 0.038, 0.009), pull_colour, bevel=0.002)
    # Faceplate name label (lower-right / centre-right)
    gbox("name-plate", (0.022, 0.015, 0.1585), (0.106, 0.020, 0.003), "label")
    label("name-text", label_text, (0.022, 0.015, 0.1608), 0.015, "ink", face="+Z", extrude=0.0015)


def net_card_modem():
    """Exchange Modem Bank Port Card (bottom centre, front +Z): green PCB with black chips and gold edge connector,
    brushed steel faceplate with 4 green + 2 amber status LEDs, rubber pull tab, and MODEM label."""
    _card_base("pcb", "steel", "rubber", "MODEM")
    # Black DIP ICs on the PCB (arranged so they read clearly over the faceplate)
    chips = [
        (-0.048, -0.070, 0.056, 0.013, 0.032),
        (0.042, -0.070, 0.056, 0.013, 0.032),
        (-0.042, -0.010, 0.048, 0.012, 0.028),
        (0.042, -0.010, 0.048, 0.012, 0.028),
        (0.0, 0.065, 0.072, 0.012, 0.026),
    ]
    for i, (cx, cz, sx, sy, sz) in enumerate(chips):
        gbox(f"chip{i}", (cx, 0.017 + sy / 2, cz), (sx, sy, sz), "chip")
    # Paper EPROM label on main controller chip
    gbox("eprom-lbl", (-0.048, 0.031, -0.070), (0.034, 0.002, 0.016), "label")
    # Electrolytic capacitors & silver quartz crystals
    for i in range(6):
        gcyl(f"cap{i}", (-0.072 + (i % 3) * 0.020, 0.017, 0.045 + (i // 3) * 0.024), 0.006, 0.022, "nez-blue", sides=8)
    for i, cx in enumerate((0.058, 0.074)):
        gbox(f"xtal{i}", (cx, 0.025, 0.060), (0.010, 0.016, 0.014), "chrome")

    # 4 green + 2 amber status LEDs across upper faceplate
    gbox("led-strip", (0.022, 0.044, 0.158), (0.118, 0.016, 0.003), "ink")
    leds = ["led-green", "led-green", "led-green", "led-green", "lamp-amber", "lamp-amber"]
    for i, col in enumerate(leds):
        lx = -0.025 + i * 0.0185
        k.cylinder(f"led{i}", G(lx, 0.044, 0.1605), 0.0052, 0.006, M(col), axis="Y", sides=8)


def net_card_isdn():
    """Exchange ISDN Port Card (bottom centre, front +Z): green PCB with transformer blocks and gold edge connector,
    steel faceplate with bright blue pull handle, twin channel green LEDs, and ISDN label."""
    _card_base("pcb", "steel", "pin-blue", "ISDN")
    # 4 distinctive ISDN isolation transformer blocks across rear & middle of PCB
    for i, (tx, tz) in enumerate(((-0.052, -0.072), (0.052, -0.072), (-0.052, 0.005), (0.052, 0.005))):
        gbox(f"xfmr-core{i}", (tx, 0.030, tz), (0.038, 0.026, 0.038), "paper-yellow", bevel=0.002)
        gbox(f"xfmr-coil{i}", (tx, 0.030, tz), (0.041, 0.014, 0.026), "copper")
        gbox(f"xfmr-cap{i}", (tx, 0.044, tz), (0.034, 0.004, 0.034), "kit-dark")
    # ISDN framing controller ICs & cream relay blocks
    gbox("ic-main", (0.0, 0.024, -0.035), (0.042, 0.014, 0.042), "chip")
    for i, rx in enumerate((-0.045, 0.0, 0.045)):
        gbox(f"relay{i}", (rx, 0.027, 0.082), (0.026, 0.020, 0.018), "pipe-blue")

    # Twin channel green LEDs (B1 & B2 channels) + small S0/U test socket on upper faceplate
    gbox("led-housing", (0.005, 0.044, 0.158), (0.062, 0.017, 0.004), "ink")
    for i, lx in enumerate((-0.012, 0.004, 0.022)):
        # Twin bright green B-channel LEDs + status LED
        col = "led-green" if i < 2 else "lamp-amber"
        r = 0.0058 if i < 2 else 0.0042
        k.cylinder(f"ch-led{i}", G(lx, 0.044, 0.161), r, 0.006, M(col), axis="Y", sides=8)
    # Small blue-accented ISDN jack on upper right
    gbox("isdn-jack-rim", (0.062, 0.044, 0.1585), (0.022, 0.018, 0.004), "pin-blue")
    gbox("isdn-jack-slot", (0.062, 0.044, 0.1595), (0.014, 0.012, 0.004), "port")


def net_card_dslam():
    """Exchange DSLAM Broadband Port Card (bottom centre, front +Z): dark-green/blue dense PCB with heatsinks
    and gold edge connector, grey metal faceplate with 8 tiny port slots, yellow/orange pull handle,
    sync LEDs, and DSLAM label."""
    _card_base("solar", "kit-grey", "telo-orange", "DSLAM")
    # Yellow grip highlight on the orange pull bar
    gbox("pull-grip", (-0.072, 0.031, 0.182), (0.015, 0.024, 0.004), "sign-yellow")

    # Two tall black finned heatsinks + one silver heatsink (dense broadband DSP array)
    for idx, (hx, hz) in enumerate(((-0.048, -0.065), (0.046, -0.065))):
        gbox(f"hs-base{idx}", (hx, 0.021, hz), (0.068, 0.008, 0.068), "rack-black")
        for f in range(6):
            gbox(f"hs-fin{idx}-{f}", (hx - 0.028 + f * 0.0112, 0.036, hz), (0.004, 0.026, 0.066), "rack-black")
    # Silver finned heatsink in middle-front
    gbox("hs-alu-base", (0.0, 0.021, 0.028), (0.120, 0.007, 0.044), "galv")
    for f in range(7):
        gbox(f"hs-alu-fin{f}", (-0.052 + f * 0.0173, 0.034, 0.028), (0.004, 0.022, 0.042), "steel")
    # Dense row of 8 line-driver ICs and brass/blue capacitors near faceplate
    for i in range(8):
        gbox(f"drv{i}", (-0.078 + i * 0.022, 0.021, 0.095), (0.016, 0.008, 0.024), "chip")
        gcyl(f"dcap{i}", (-0.078 + i * 0.022, 0.017, 0.068), 0.005, 0.016, "brass" if i % 2 else "nez-blue", sides=6)

    # 8 tiny port slots across the faceplate + 8 sync LEDs directly above them
    gbox("port-bank", (0.020, 0.038, 0.158), (0.126, 0.016, 0.004), "steel")
    for i in range(8):
        px = -0.034 + i * 0.0155
        gbox(f"port{i}", (px, 0.038, 0.1592), (0.0105, 0.011, 0.004), "port")
        # Sync LED above each port
        col = "led-green" if i != 5 else "lamp-amber"
        gbox(f"sync{i}", (px, 0.052, 0.1585), (0.0055, 0.0045, 0.004), col)


# ======================================================================================== 5. net.aug-drum
def net_aug_drum():
    """Heavy multi-pair cable augmentation drum on A-frame stand (ground centre, front +Z,
    ~1.4 m wide x 1.35 m tall x 1.1 m deep): steel tubular A-frame jacks either side, heavy wooden
    cable drum suspended on steel axle, thick black/blue-banded trunk cable wound round it with tail
    coming off front, TELO 50PR stencil on flange. Empties: wp-01-mount, wp-02-pull."""
    axle_y = 0.72
    frame_x = 0.57

    # Steel tubular A-frame jacks on left and right sides
    for sx in (-1, 1):
        x = sx * frame_x
        # Base skid rail + front/back steel foot plates on y = 0
        gbox(f"skid{sx}", (x, 0.032, 0.0), (0.075, 0.044, 1.02), "council-grey")
        for sz in (-1, 1):
            gbox(f"foot{sx}{sz}", (x, 0.010, sz * 0.48), (0.14, 0.020, 0.12), "kit-dark")
        # Two angled tubular A-frame legs meeting at axle cradle
        k.beam(f"leg-f{sx}", G(x, 0.04, 0.44), G(x, axle_y + 0.06, 0.04), 0.058, M("steel"), round_=True)
        k.beam(f"leg-b{sx}", G(x, 0.04, -0.44), G(x, axle_y + 0.06, -0.04), 0.058, M("steel"), round_=True)
        # Mid horizontal brace + screw-jack vertical guide post
        k.beam(f"brace{sx}", G(x, 0.36, -0.25), G(x, 0.36, 0.25), 0.042, M("steel"), round_=True)
        gcyl(f"jack-post{sx}", (x, 0.36, 0.0), 0.024, 0.46, "galv", sides=8)
        # Axle U-cradle block & orange hand-wheel collar on top of jack
        gbox(f"cradle{sx}", (x, axle_y + 0.02, 0.0), (0.09, 0.13, 0.14), "council-grey", bevel=0.006)
        gbox(f"cradle-cap{sx}", (x, axle_y + 0.10, 0.0), (0.11, 0.025, 0.10), "telo-orange")
        # Locking collar outside axle
        k.cylinder(f"collar{sx}", G(sx * 0.65, axle_y, 0.0), 0.052, 0.036, M("council-grey"), axis="X", sides=8)
        # Screw jack crank handle sticking slightly outward at mid-height
        k.beam(f"crank{sx}", G(x, 0.52, 0.0), G(sx * 0.68, 0.56, 0.0), 0.022, M("telo-orange"), round_=True)

    # Rear tie bar joining the two A-frames at the back so front stays open for pulling cable
    k.beam("rear-tie", G(-frame_x, 0.09, -0.44), G(frame_x, 0.09, -0.44), 0.045, M("council-grey"), round_=True)

    # Heavy horizontal steel axle spindle spanning across both cradles (1.38 m total width)
    k.cylinder("axle", G(0, axle_y, 0.0), 0.036, 1.38, M("galv"), axis="X", sides=10)

    # Heavy wooden cable drum suspended on the axle (radius 0.58 m -> y from 0.14 m to 1.30 m)
    flange_r = 0.58
    flange_x = 0.36
    for sx in (-1, 1):
        fx = sx * flange_x
        k.cylinder(f"flange{sx}", G(fx, axle_y, 0.0), flange_r, 0.065, M("wood-light"), axis="X", sides=16)
        # Outer rim tyre band & reinforcing plank battens
        k.cylinder(f"hub-plate{sx}", G(fx + sx * 0.035, axle_y, 0.0), 0.14, 0.016, M("council-grey"), axis="X", sides=10)
        for sz in (-1, 1):
            gbox(f"batten{sx}{sz}", (fx + sx * 0.034, axle_y, sz * 0.25), (0.016, 0.88, 0.08), "wood")
        # Stencil "TELO 50PR" on both outer flanges in the clear upper band above the A-frame
        face = "+X" if sx > 0 else "-X"
        label(f"stencil-top{sx}", "TELO", (fx + sx * 0.044, axle_y + 0.34, 0.0), 0.11, "ink", face=face, extrude=0.003)
        label(f"stencil-bot{sx}", "50PR", (fx + sx * 0.044, axle_y - 0.34, 0.0), 0.11, "ink", face=face, extrude=0.003)

    # 6 long tie-bolts through the inner barrel ring (around the hub, inside the cable wrap)
    for i in range(6):
        a = i * math.tau / 6 + 0.26
        by = axle_y + math.sin(a) * 0.22
        bz = math.cos(a) * 0.22
        k.cylinder(f"tie-bolt{i}", G(0, by, bz), 0.014, 0.84, M("galv"), axis="X", sides=6)

    # Thick black/blue-banded 50-pair trunk cable wound around the drum core
    k.cylinder("cable-core", G(0, axle_y, 0.0), 0.43, 0.66, M("rubber"), axis="X", sides=16)
    for i in range(9):
        cx = -0.27 + i * 0.0675
        k.cylinder(f"coil{i}", G(cx, axle_y, 0.0), 0.472, 0.056, M("rubber"), axis="X", sides=16)
        # Bright blue identification bands on every third coil
        if i in (1, 4, 7):
            k.cylinder(f"band{i}", G(cx, axle_y, 0.0), 0.479, 0.022, M("wire-blue"), axis="X", sides=16)

    # Thick cable tail peeling smoothly off the front (+Z) of the drum down toward ground level
    pts = [
        (0.06, axle_y + 0.20, 0.42),
        (0.06, axle_y + 0.04, 0.48),
        (0.06, 0.44, 0.50),
        (0.06, 0.15, 0.51),
        (0.06, 0.04, 0.56),
    ]
    for i in range(len(pts) - 1):
        k.beam(f"tail{i}", G(*pts[i]), G(*pts[i + 1]), 0.058, M("rubber"), round_=True)
    # Blue tracer collar + stripped copper multi-pair tip on the front tail end
    k.beam("tail-band", G(0.06, 0.29, 0.505), G(0.06, 0.21, 0.508), 0.063, M("wire-blue"), round_=True)
    k.beam("tail-copper", G(0.06, 0.04, 0.55), G(0.06, 0.04, 0.60), 0.042, M("copper"), round_=True)

    # Work point empties (D80)
    k.empty("wp-01-mount", G(-frame_x, axle_y + 0.04, 0.12))
    k.empty("wp-02-pull", G(0.06, 0.34, 0.55))


# ======================================================================================== 6. street.pit
def street_pit():
    """Pavement joint / loading-coil pit (ground centre at pavement level y = 0, front +Z, ~0.90 x 0.55 m):
    recessed concrete collar & box down to y = -0.35 m, interior copper/lead cable sleeve and pair tails,
    empties `coil` and `water` inside, separate cast-iron chequered lid mesh parented to `lid-pivot`
    along back edge with raised TELEPHONES lettering, plus wp-01-open and wp-02-work."""
    w, d, depth = 0.90, 0.55, 0.35
    iw, id_ = 0.74, 0.40  # clear interior opening
    wall_t = 0.06

    # Top concrete pavement collar (4 slabs leaving the central opening hollow)
    side_w = (w - iw) / 2
    side_d = (d - id_) / 2
    gbox("collar-f", (0, -0.015, id_ / 2 + side_d / 2), (w, 0.046, side_d), "concrete", bevel=0.004)
    gbox("collar-b", (0, -0.015, -(id_ / 2 + side_d / 2)), (w, 0.046, side_d), "concrete", bevel=0.004)
    gbox("collar-l", (-(iw / 2 + side_w / 2), -0.015, 0), (side_w, 0.046, id_), "concrete", bevel=0.004)
    gbox("collar-r", (iw / 2 + side_w / 2, -0.015, 0), (side_w, 0.046, id_), "concrete", bevel=0.004)

    # Cast-iron seating frame around the inner rim
    rim_t = 0.022
    gbox("frame-f", (0, 0.004, id_ / 2 + rim_t / 2), (iw + 2 * rim_t, 0.022, rim_t), "council-grey")
    gbox("frame-b", (0, 0.004, -(id_ / 2 + rim_t / 2)), (iw + 2 * rim_t, 0.022, rim_t), "council-grey")
    gbox("frame-l", (-(iw / 2 + rim_t / 2), 0.004, 0), (rim_t, 0.022, id_), "council-grey")
    gbox("frame-r", (iw / 2 + rim_t / 2, 0.004, 0), (rim_t, 0.022, id_), "council-grey")

    # Recessed concrete pit box walls & floor down to y = -0.35 m
    wall_h = depth - 0.04
    wall_cy = -0.02 - wall_h / 2
    gbox("pit-f", (0, wall_cy, id_ / 2 + wall_t / 2), (iw + 2 * wall_t, wall_h, wall_t), "plinth")
    gbox("pit-b", (0, wall_cy, -(id_ / 2 + wall_t / 2)), (iw + 2 * wall_t, wall_h, wall_t), "plinth")
    gbox("pit-l", (-(iw / 2 + wall_t / 2), wall_cy, 0), (wall_t, wall_h, id_), "plinth")
    gbox("pit-r", (iw / 2 + wall_t / 2, wall_cy, 0), (wall_t, wall_h, id_), "plinth")
    gbox("pit-floor", (0, -depth + 0.02, 0), (iw + 2 * wall_t, 0.04, id_ + 2 * wall_t), "plinth")

    # Interior cable duct entries & support brackets
    for sx in (-1, 1):
        k.cylinder(f"duct-port{sx}", G(sx * (iw / 2 - 0.004), -0.21, -0.02), 0.042, 0.016, M("ink"), axis="X", sides=10)
        gbox(f"bearer{sx}", (sx * 0.24, -0.26, -0.02), (0.04, 0.03, 0.22), "council-grey")

    # Interior copper/lead cable sleeve running across the pit
    k.cylinder("trunk-cable", G(0, -0.21, -0.02), 0.026, iw - 0.02, M("rubber"), axis="X", sides=10)
    k.cylinder("lead-sleeve", G(0, -0.21, -0.02), 0.046, 0.28, M("cable-grey"), axis="X", sides=12)
    for sx in (-1, 1):
        # Wiped copper/solder end cones (wide against sleeve, narrow on cable) & brass earthing clamps
        k.cone(f"wipe{sx}", G(sx * 0.16, -0.21, -0.02), 0.028 if sx < 0 else 0.046,
               0.046 if sx < 0 else 0.028, 0.045, M("copper"), sides=10, rot=(0, math.pi / 2, 0))
        k.cylinder(f"clamp{sx}", G(sx * 0.20, -0.21, -0.02), 0.032, 0.018, M("brass"), axis="X", sides=8)

    # Exposed colourful twisted-pair tails fanning neatly inside the pit
    pair_specs = [
        ("wire-blue", (-0.11, -0.18, 0.01), (-0.17, -0.13, 0.08)),
        ("wire-white", (-0.04, -0.18, 0.01), (-0.06, -0.12, 0.09)),
        ("wire-red", (0.04, -0.18, 0.01), (0.06, -0.12, 0.09)),
        ("wire-yellow", (0.11, -0.18, 0.01), (0.17, -0.13, 0.08)),
        ("copper", (-0.17, -0.13, 0.08), (-0.19, -0.11, 0.10)),
        ("copper", (0.17, -0.13, 0.08), (0.19, -0.11, 0.10)),
    ]
    for i, (col, a, b) in enumerate(pair_specs):
        k.beam(f"pair{i}", G(*a), G(*b), 0.011, M(col), round_=True)

    # Interior empties for FIT1 loading coils and wet joints
    k.empty("coil", G(0.0, -0.16, 0.07))
    k.empty("water", G(0.0, -0.29, 0.0))

    # Separate cast-iron chequered lid mesh parented to `lid-pivot` along the back edge
    lid_w, lid_d, lid_h = 0.74, 0.40, 0.022
    lid_pivot = k.empty("lid-pivot", G(0, 0.010, -lid_d / 2))
    lid_parts = []
    # Main cast-iron lid slab (local Godot coords relative to lid-pivot: z from 0 to +lid_d)
    lid_parts.append(k.box("lid", G(0, 0.004, lid_d / 2), S(lid_w, lid_h, lid_d), M("kit-dark"), parent=lid_pivot, bevel=0.003))
    # Raised cast-iron border frame around the lid top
    for lx, lz, sx, sz in (
        (0, 0.015, lid_w - 0.01, 0.024),
        (0, lid_d - 0.015, lid_w - 0.01, 0.024),
        (-lid_w / 2 + 0.015, lid_d / 2, 0.024, lid_d - 0.01),
        (lid_w / 2 - 0.015, lid_d / 2, 0.024, lid_d - 0.01),
    ):
        lid_parts.append(k.box(f"lid-rim-{lx:.2f}-{lz:.2f}", G(lx, 0.016, lz), S(sx, 0.006, sz), M("council-grey"), parent=lid_pivot))
    # Hinge knuckles along the back edge (local z = 0)
    for sx in (-1, 1):
        lid_parts.append(k.cylinder(f"hinge{sx}", G(sx * 0.24, 0.004, 0.0), 0.014, 0.065, M("council-grey"), axis="X", sides=8, parent=lid_pivot))
    # Chequered tread blocks along the top & bottom strips (leaving a clean centre band for TELEPHONES)
    for row_z in (0.065, 0.110, 0.290, 0.335):
        for i in range(11):
            cx = -0.30 + i * 0.060
            # Alternate slight 45-deg diamond studs for classic cast-iron chequer plate
            c = k.box(f"cheq-{row_z:.2f}-{i}", G(cx, 0.017, row_z), S(0.028, 0.006, 0.028), M("council-grey"), parent=lid_pivot)
            c.rotation_euler = (0, 0, math.pi / 4)
            lid_parts.append(c)
    # Recessed keyhole lift slots near left and right ends
    for sx in (-1, 1):
        lid_parts.append(k.box(f"keyhole{sx}", G(sx * 0.31, 0.0155, lid_d / 2), S(0.018, 0.005, 0.055), M("ink"), parent=lid_pivot))
    # Centre nameplate strip and raised "TELEPHONES" lettering on top of the lid
    lid_parts.append(k.box("name-bar", G(0, 0.0155, lid_d / 2), S(0.54, 0.004, 0.115), M("kit-dark"), parent=lid_pivot))
    lid_parts.append(k.text("lid-text", "TELEPHONES", G(0, 0.019, lid_d / 2), 0.064, M("steel"), rotation=(0, 0, 0), extrude=0.0025, parent=lid_pivot))
    # Merge all lid parts into one clean mesh child `"lid"` under `lid-pivot`
    _join_subset(lid_parts, "lid")

    # Work point empties (D80)
    k.empty("wp-01-open", G(0.0, 0.03, 0.18))
    k.empty("wp-02-work", G(0.0, -0.17, 0.0))


# ======================================================================================== 7. iw.letterbox-flag
def iw_letterbox_flag():
    """In-world letterbox flag for IW3 (pivot at hinge base, ~0.04 x 0.16 x 0.02 m):
    bright red metal flag arm with curved tip and steel pivot pin; replaces floating marker."""
    # Steel pivot pin & mounting washer right at origin (0, 0, 0), pin along Godot Z (Blender Y)
    k.cylinder("pivot-pin", G(0, 0, 0), 0.0055, 0.020, M("steel"), axis="Y", sides=10)
    k.cylinder("pivot-washer", G(0, 0, 0.006), 0.0095, 0.003, M("chrome"), axis="Y", sides=10)

    # Red metal pivot hub & vertical arm rising from y = 0
    k.cylinder("arm-hub", G(0, 0, 0), 0.010, 0.008, M("barrier-red"), axis="Y", sides=10)
    gbox("arm", (-0.003, 0.072, 0), (0.012, 0.144, 0.006), "barrier-red", bevel=0.001)
    # Subtle stamped stiffening rib up the front of the arm
    gbox("arm-rib", (-0.003, 0.068, 0.0035), (0.004, 0.110, 0.002), "toolbox-red")

    # Flag pennant blade with curved top tip (extruded polygon in Godot XY plane, z = +-0.003)
    profile = [
        (-0.009, 0.105),
        (0.026, 0.105),
        (0.030, 0.114),
        (0.030, 0.142),
        (0.024, 0.153),
        (0.012, 0.159),
        (-0.004, 0.158),
        (-0.009, 0.149),
    ]
    n = len(profile)
    verts = [(x, y, 0.0032) for x, y in profile] + [(x, y, -0.0032) for x, y in profile]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    poly("flag-tip", verts, faces, "barrier-red")


# ======================================================================================== 8. iw.door-note
def iw_door_note():
    """In-world door note for IW3 (centre-back pivot, front +Z, ~0.16 x 0.22 x 0.015 m):
    folded cream/yellow note clipped under a brass door clip with ruled dark-ink lines."""
    # Back sheet of the folded note (flush at z = 0)
    gbox("note-back", (0, -0.006, 0.0018), (0.156, 0.204, 0.003), "paper")
    # Front folded cream/yellow sheet (slight outward fold lift at the bottom half)
    gbox("note-top", (0, 0.044, 0.0052), (0.152, 0.102, 0.003), "paper-yellow")
    # Lower half angled very slightly forward from the fold crease to read as a folded note
    bot = gbox("note-bot", (0, -0.056, 0.0072), (0.152, 0.100, 0.003), "paper-yellow")
    bot.rotation_euler = (math.radians(-2.2), 0, 0)
    # Crisp horizontal fold crease bar
    gbox("fold-crease", (0, -0.006, 0.0068), (0.152, 0.003, 0.0015), "paper")

    # Ruled dark-ink writing lines on the front face (clean margin below brass clip jaw)
    gbox("ink-head", (-0.015, 0.056, 0.0072), (0.092, 0.005, 0.0012), "ink")
    for i, (w_line, ox) in enumerate(((0.118, -0.004), (0.108, -0.009), (0.122, -0.002))):
        gbox(f"ink-u{i}", (ox, 0.038 - i * 0.015, 0.0072), (w_line, 0.0032, 0.0012), "ink")
    # 3 lower lines on note-bot (tilted to match the slight fold lift)
    for i, (w_line, ox) in enumerate(((0.114, -0.006), (0.102, -0.012), (0.068, -0.029))):
        y = -0.026 - i * 0.020
        z = 0.0080 + (i + 1) * 0.00075
        ln = gbox(f"ink-l{i}", (ox, y, z), (w_line, 0.0032, 0.0012), "ink")
        ln.rotation_euler = (math.radians(-2.2), 0, 0)

    # Brass door clip clamping the top edge of the note
    gbox("clip-base", (0, 0.095, 0.0032), (0.058, 0.030, 0.005), "brass", bevel=0.001)
    for sx in (-1, 1):
        k.cylinder(f"clip-screw{sx}", G(sx * 0.021, 0.099, 0.0062), 0.0035, 0.0025, M("gold"), axis="Y", sides=6)
    gbox("clip-hinge", (0, 0.091, 0.0088), (0.048, 0.008, 0.008), "brass")
    gbox("clip-jaw", (0, 0.080, 0.0112), (0.044, 0.024, 0.005), "brass", bevel=0.0012)
    gbox("clip-tab", (0, 0.103, 0.0115), (0.028, 0.016, 0.004), "gold", bevel=0.001)


# ======================================================================================== 9. iw.fault-tag
def iw_fault_tag():
    """In-world waterproof fault tag for IW3 (top-hole pivot, front +Z, ~0.08 x 0.14 x 0.01 m):
    red-and-yellow striped waterproof card tag with brass eyelet and twisted copper tie wire."""
    # Chamfered-top waterproof card body hanging below origin (y from +0.014 down to -0.114, w = 0.080)
    card_pts = [
        (-0.024, 0.014), (0.024, 0.014),
        (0.040, -0.004), (0.040, -0.114),
        (-0.040, -0.114), (-0.040, -0.004),
    ]
    n = len(card_pts)
    t_half = 0.0024
    verts = [(x, y, t_half) for x, y in card_pts] + [(x, y, -t_half) for x, y in card_pts]
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    poly("card", verts, faces, "sign-yellow")

    # Bold red hazard stripes on both front (+Z) and back (-Z) faces
    # Clipped cleanly to x in [-0.039, +0.039], y in [-0.113, -0.012]
    stripe_bands = [
        (-0.028, -0.013),
        (-0.056, -0.041),
        (-0.084, -0.069),
        (-0.112, -0.097),
    ]
    for sz in (-1, 1):
        z0 = sz * 0.0025
        z1 = sz * 0.0033
        for idx, (y0, y1) in enumerate(stripe_bands):
            gbox(f"stripe{sz}-{idx}", (0, (y0 + y1) / 2, (z0 + z1) / 2), (0.078, y1 - y0, abs(z1 - z0)), "pin-red")

    # Brass eyelet ring centred right at the top-hole pivot (0, 0, 0)
    k.cylinder("eyelet-rim", G(0, 0, 0), 0.0088, 0.0072, M("brass"), axis="Y", sides=12)
    k.cylinder("eyelet-hole", G(0, 0, 0), 0.0042, 0.0080, M("ink"), axis="Y", sides=10)

    # Twisted copper tie wire looping cleanly through the eyelet and rising above the top edge
    wire_a = [(0.0, 0.0, 0.0042), (0.001, 0.015, 0.0042), (-0.003, 0.023, -0.002), (0.003, 0.031, 0.002), (0.0, 0.036, 0.0)]
    wire_b = [(0.0, 0.0, -0.0042), (-0.001, 0.015, -0.0042), (0.003, 0.023, 0.002), (-0.003, 0.031, -0.002), (0.0, 0.036, 0.0)]
    for i in range(len(wire_a) - 1):
        k.beam(f"wire-a{i}", G(*wire_a[i]), G(*wire_a[i + 1]), 0.0026, M("copper"), round_=True)
        k.beam(f"wire-b{i}", G(*wire_b[i]), G(*wire_b[i + 1]), 0.0026, M("copper"), round_=True)
    # Small top loop bend
    k.beam("wire-loop-l", G(0.0, 0.035, 0.0), G(-0.007, 0.040, 0.002), 0.0024, M("copper"), round_=True)
    k.beam("wire-loop-r", G(0.0, 0.035, 0.0), G(0.007, 0.040, -0.002), 0.0024, M("copper"), round_=True)


# ======================================================================================== registry
PROPS = {
    "net.pair-gain": (
        net_pair_gain,
        "Pair Gain Unit (PG-2)",
        "Pole/pillar-mounted cast-grey weatherproof pair gain housing with angled rain hood, side cooling fins, mounting brackets, twin rubber drop-cable glands underneath, PG-2 badge and green status LED. Empties: wp-01-mount, wp-02-connect.",
        "centre-back; front +Z",
        False,
    ),
    "net.card-modem": (
        net_card_modem,
        "Modem bank port card",
        "Exchange modem port card: green PCB with black DIP chips and gold edge connector, brushed steel faceplate with 4 green + 2 amber status LEDs, rubber pull tab and MODEM label.",
        "bottom centre; front +Z",
        False,
    ),
    "net.card-isdn": (
        net_card_isdn,
        "ISDN port card",
        "Exchange ISDN port card: green PCB with copper-wound isolation transformer blocks and gold edge connector, steel faceplate with bright blue pull handle, twin channel green LEDs and ISDN label.",
        "bottom centre; front +Z",
        False,
    ),
    "net.card-dslam": (
        net_card_dslam,
        "DSLAM broadband port card",
        "Exchange DSLAM broadband port card: dark-blue dense PCB with finned heatsinks and gold edge connector, grey metal faceplate with 8 port slots, yellow/orange pull handle, sync LEDs and DSLAM label.",
        "bottom centre; front +Z",
        False,
    ),
    "net.aug-drum": (
        net_aug_drum,
        "Augmentation cable drum (50PR)",
        "Heavy wooden 50-pair trunk cable drum suspended on steel tubular A-frame jacks: black cable with blue identification bands, front cable tail, TELO 50PR stencilled on both flanges. Empties: wp-01-mount, wp-02-pull.",
        "ground centre; front +Z",
        False,
    ),
    "street.pit": (
        street_pit,
        "Pavement joint pit",
        "Recessed concrete pavement joint and loading-coil pit extending down to -0.35 m with interior copper/lead cable sleeve and pair tails (empties coil, water), plus a separate cast-iron chequered lid with raised TELEPHONES lettering parented to lid-pivot along the back edge. Empties: wp-01-open, wp-02-work.",
        "ground centre at pavement level y=0; front +Z",
        False,
    ),
    "iw.letterbox-flag": (
        iw_letterbox_flag,
        "Letterbox flag",
        "In-world bright red metal letterbox flag arm with curved pennant tip and steel pivot pin.",
        "hinge base; front +Z",
        False,
    ),
    "iw.door-note": (
        iw_door_note,
        "Door enquiry note",
        "In-world folded cream/yellow note clipped under a brass door clip with ruled dark-ink writing lines.",
        "centre-back; front +Z",
        False,
    ),
    "iw.fault-tag": (
        iw_fault_tag,
        "Waterproof fault tag",
        "In-world red-and-yellow striped waterproof card fault tag with brass eyelet and twisted copper tie wire.",
        "top-hole pivot; front +Z",
        False,
    ),
}


if __name__ == "__main__":
    argv = k.args()
    no_briefs = False
    meta_path = None
    want = []
    i = 0
    while i < len(argv):
        if argv[i] == "--no-briefs":
            no_briefs = True
            i += 1
        elif argv[i] == "--meta" and i + 1 < len(argv):
            meta_path = argv[i + 1]
            i += 2
        else:
            want.append(argv[i])
            i += 1
    want = want or ["all"]

    t.PROPS.clear()
    t.PROPS.update(PROPS)
    ids = list(PROPS) if want == ["all"] else [
        pid for w in want for pid in PROPS if pid == w or (w.endswith("*") and pid.startswith(w[:-1]))
    ]
    results = [t.build(pid) for pid in ids]
    for r in results:
        print(f"BUILT {r['id']}: {r['tris']} tris, size {r['size']}")

    if no_briefs:
        if meta_path:
            os.makedirs(os.path.dirname(os.path.abspath(meta_path)), exist_ok=True)
            with open(meta_path, "w", encoding="utf-8") as f:
                json.dump({"props": results, "new_surfaces": NEW_SURFACES}, f, indent=2, ensure_ascii=False)
                f.write("\n")
            print(f"META {meta_path}")
    else:
        t.update_briefs(results)
        if meta_path:
            os.makedirs(os.path.dirname(os.path.abspath(meta_path)), exist_ok=True)
            with open(meta_path, "w", encoding="utf-8") as f:
                json.dump({"props": results, "new_surfaces": NEW_SURFACES}, f, indent=2, ensure_ascii=False)
                f.write("\n")
    print(f"NETWORK OK {len(results)} props")
