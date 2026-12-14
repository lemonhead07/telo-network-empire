"""Shops, stock boxes, and desk/doorstep paper props for SHOP1 (Acts 1–4).

    blender -b --factory-startup --python tools/models/shop.py -- all
    blender -b --factory-startup --python tools/models/shop.py -- all --no-briefs --meta /path/to/meta.json

Godot coordinates through town.py's G()/gbox (x right, y up, front faces +Z).
- Shop buildings: pivot at ground, centre of footprint; front +Z.
- Shelf, boxes, and room props: pivot at bottom centre (y = 0); front +Z.
- shop.shelf exposes 9 empty anchors slot-0..slot-8 (3 per shelf) where stock boxes sit.
"""
import json
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl, poly, slab, label, gable_roof, framed_window  # noqa: E402

# Additional colours already registered in game/content/surfaces.json (from other model scripts)
k.PALETTE.update({
    "cladding": (0.68, 0.72, 0.76),
    "cladding-dark": (0.42, 0.47, 0.52),
    "shop-white": (0.94, 0.94, 0.91),
    "shop-glass": (0.38, 0.52, 0.62),
    "phone-black": (0.12, 0.12, 0.13),
    "phone-grey": (0.46, 0.47, 0.49),
    "phone-red": (0.74, 0.18, 0.16),
    "telo-orange": (0.92, 0.46, 0.14),
    "tape": (0.78, 0.68, 0.48),
    "paper-white": (0.95, 0.94, 0.90),
    "paper-yellow": (0.96, 0.88, 0.32),
    "paper-blue": (0.22, 0.42, 0.68),
    "margin-red": (0.80, 0.22, 0.20),
    "hazard": (0.95, 0.78, 0.14),
    "rack-grey": (0.42, 0.44, 0.46),
    "string": (0.82, 0.75, 0.56),
    "crate": (0.72, 0.56, 0.36),
})

# Any brand-new palette names not already in game/content/surfaces.json -> surface key
NEW_SURFACES = {}


# ======================================================================================== shops
def shop_dunns():
    """Dunn's Disposals (Act 1): second-hand NezTel kit surplus shop (~7 x 5.5 m, front +Z)."""
    w, d, h = 7.0, 5.5, 3.4
    zf = d / 2
    gbox("plinth", (0, 0.08, 0), (w + 0.16, 0.16, d + 0.16), "plinth")

    # Lower brick dado + weathered corrugated upper shell
    dado_h = 1.05
    gbox("dado-back", (0, dado_h / 2 + 0.08, -zf + 0.1), (w, dado_h, 0.2), "brick")
    for s in (-1, 1):
        gbox(f"dado-side{s}", (s * (w / 2 - 0.1), dado_h / 2 + 0.08, 0), (0.2, dado_h, d - 0.4), "brick")
    gbox("dado-front-l", (-1.1, dado_h / 2 + 0.08, zf - 0.1), (4.8, dado_h, 0.2), "brick")
    gbox("dado-front-r", (2.95, dado_h / 2 + 0.08, zf - 0.1), (1.1, dado_h, 0.2), "brick")
    gbox("dado-cap-l", (-1.1, dado_h + 0.10, zf + 0.01), (4.85, 0.06, 0.26), "concrete")

    upper_h = h - dado_h - 0.08
    upper_y = dado_h + 0.08 + upper_h / 2
    gbox("wall-back", (0, upper_y, -zf + 0.1), (w, upper_h, 0.2), "yard-wall")
    for s in (-1, 1):
        gbox(f"wall-side{s}", (s * (w / 2 - 0.1), upper_y, 0), (0.2, upper_h, d - 0.4), "yard-wall")
    # Front upper wall with recessed bay for display window and doorway
    gbox("wall-front-l", (-3.15, upper_y, zf - 0.1), (0.7, upper_h, 0.2), "yard-wall")
    gbox("wall-front-m", (0.7, upper_y, zf - 0.1), (1.2, upper_h, 0.2), "yard-wall")
    gbox("wall-front-r", (2.95, upper_y, zf - 0.1), (1.1, upper_h, 0.2), "yard-wall")
    gbox("wall-front-top", (0, 2.95, zf - 0.1), (w, 0.9, 0.2), "yard-wall")

    # Corrugation ribs & weathered rust streaks
    for i in range(6):
        z = -2.2 + i * 0.9
        for s in (-1, 1):
            gbox(f"rib-s{s}-{i}", (s * (w / 2 + 0.01), upper_y, z), (0.03, upper_h, 0.06), "door-grey")
    for i, x in enumerate((-3.2, 0.55, 2.95)):
        gbox(f"rust{i}", (x, h - 0.55, zf + 0.015), (0.10, 0.75, 0.01), "rust")

    # Monopitch corrugated roof falling to the back + gable side fillers + gutter
    slab("roof", (-w / 2 - 0.25, h + 0.42, zf + 0.35), (w / 2 + 0.25, h + 0.42, zf + 0.35),
         (w / 2 + 0.25, h - 0.05, -zf - 0.35), (-w / 2 - 0.25, h - 0.05, -zf - 0.35), 0.10, "yard-roof")
    for s in (-1, 1):
        poly(f"roof-end{s}", [(s * w / 2, h, zf), (s * w / 2, h + 0.36, zf), (s * w / 2, h - 0.05, -zf)],
             [(0, 1, 2)], "yard-wall")
    gbox("gutter-b", (0, h - 0.10, -zf - 0.38), (w + 0.5, 0.10, 0.10), "gutter")
    gbox("downpipe", (-w / 2 - 0.08, h / 2, -zf - 0.34), (0.08, h, 0.08), "gutter")

    # Display window with dark interior & surplus gear visible behind a steel mesh grille
    wx, wy, ww, wh = -1.35, 1.78, 2.9, 1.32
    gbox("win-back", (wx, wy, zf - 0.55), (ww + 0.1, wh + 0.1, 0.08), "ink")
    gbox("win-sill-in", (wx, wy - wh / 2 + 0.03, zf - 0.28), (ww, 0.06, 0.52), "wood")
    gbox("win-glass", (wx, wy, zf - 0.04), (ww, wh, 0.02), "glass")
    # Frame around window
    gbox("win-frame-t", (wx, wy + wh / 2 + 0.04, zf + 0.02), (ww + 0.2, 0.08, 0.08), "wood-dark")
    gbox("win-frame-b", (wx, wy - wh / 2 - 0.04, zf + 0.04), (ww + 0.24, 0.08, 0.14), "wood-dark")
    for s in (-1, 1):
        gbox(f"win-frame-s{s}", (wx + s * (ww / 2 + 0.05), wy, zf + 0.02), (0.10, wh + 0.08, 0.08), "wood-dark")
    # Security mesh grille across the display window
    for i in range(9):
        gx = wx - ww / 2 + 0.18 + i * ((ww - 0.36) / 8)
        gbox(f"grille-v{i}", (gx, wy, zf + 0.07), (0.022, wh, 0.022), "rack-grey")
    for j in range(5):
        gy = wy - wh / 2 + 0.14 + j * ((wh - 0.28) / 4)
        gbox(f"grille-h{j}", (wx, gy, zf + 0.075), (ww, 0.022, 0.022), "rack-grey")

    # Faded canvas awning over the display window (below the signboard)
    ax0, ax1 = -3.05, 0.35
    n_stripes = 8
    sw = (ax1 - ax0) / n_stripes
    for i in range(n_stripes):
        x0 = ax0 + i * sw
        col = "canvas" if i % 2 == 0 else "awning-cream"
        slab(f"awn{i}", (x0, 2.66, zf + 0.04), (x0 + sw, 2.66, zf + 0.04),
             (x0 + sw, 2.30, zf + 0.92), (x0, 2.30, zf + 0.92), 0.03, col)
        gbox(f"awn-val{i}", (x0 + sw / 2, 2.22, zf + 0.92), (sw, 0.15, 0.02), col)
    for sx in (ax0 + 0.08, ax1 - 0.08):
        k.beam(f"awn-arm{sx:.1f}", G(sx, 2.02, zf + 0.02), G(sx, 2.32, zf + 0.88), 0.035, M("ink"))

    # Door on the right with doorstep & lamp
    dx = 1.85
    gbox("door-frame-t", (dx, 2.26, zf + 0.02), (1.18, 0.10, 0.08), "wood-dark")
    for s in (-1, 1):
        gbox(f"door-frame-s{s}", (dx + s * 0.54, 1.18, zf + 0.02), (0.10, 2.15, 0.08), "wood-dark")
    gbox("door", (dx, 1.15, zf - 0.04), (0.98, 2.10, 0.06), "door-green")
    gbox("door-glass", (dx, 1.62, zf - 0.005), (0.64, 0.72, 0.02), "glass")
    gbox("door-handle", (dx + 0.36, 1.08, zf + 0.02), (0.04, 0.22, 0.05), "brass")
    gbox("door-sign", (dx, 1.48, zf + 0.012), (0.36, 0.14, 0.01), "board-cream")
    gbox("doorstep", (dx, 0.06, zf + 0.22), (1.30, 0.12, 0.44), "concrete")
    k.beam("lamp-arm", G(dx, 2.52, zf), G(dx, 2.58, zf + 0.42), 0.035, M("ink"))
    gcyl("lamp-shade", (dx, 2.40, zf + 0.44), 0.16, 0.16, "rust", sides=8, r2=0.05)

    # Faded signboard across top fascia: "DUNN'S DISPOSALS"
    gbox("sign-trim", (0, 3.16, zf + 0.03), (6.45, 0.72, 0.05), "wood-dark")
    gbox("sign-board", (0, 3.16, zf + 0.055), (6.25, 0.58, 0.04), "board-cream")
    label("sign-text", "DUNN'S DISPOSALS", (0, 3.16, zf + 0.08), 0.35, "shutter-red")

    # Outside: bargain bin under the window
    bx, bz = -1.35, zf + 0.56
    gbox("bin-base", (bx, 0.34, bz), (1.15, 0.68, 0.65), "crate-wood")
    gbox("bin-rim", (bx, 0.69, bz), (1.22, 0.05, 0.72), "wood")
    # Assorted surplus kit poking out of the bargain bin
    gbox("bin-item0", (bx - 0.30, 0.74, bz - 0.05), (0.28, 0.16, 0.22), "box-beige", rot_y=0.25)
    gbox("bin-item1", (bx + 0.05, 0.76, bz + 0.04), (0.24, 0.18, 0.20), "phone-black", rot_y=-0.35)
    gbox("bin-item2", (bx + 0.34, 0.73, bz - 0.04), (0.22, 0.14, 0.18), "card-green", rot_y=0.18)
    gcyl("bin-coil", (bx - 0.08, 0.70, bz - 0.12), 0.12, 0.06, "ink", sides=8)
    # Yellow bargain card on stick
    gbox("bin-post", (bx + 0.44, 0.92, bz - 0.22), (0.03, 0.45, 0.03), "wood")
    gbox("bin-card", (bx + 0.44, 1.12, bz - 0.20), (0.48, 0.28, 0.02), "poster-yellow")
    gbox("bin-card-bar", (bx + 0.44, 1.18, bz - 0.185), (0.40, 0.06, 0.008), "awning-red")
    gbox("bin-card-bar2", (bx + 0.44, 1.06, bz - 0.185), (0.34, 0.04, 0.008), "ink")

    # Outside: stacked beige surplus crates to the left & right
    crates = [
        (-2.85, 0.22, zf + 0.50, (0.62, 0.44, 0.46), "box-beige", 0.08),
        (-2.82, 0.64, zf + 0.48, (0.54, 0.40, 0.42), "terminal-case", -0.14),
        (-2.84, 1.00, zf + 0.50, (0.44, 0.32, 0.36), "box-beige", 0.10),
        (2.98, 0.20, zf + 0.44, (0.56, 0.40, 0.44), "terminal-case", -0.06),
        (2.96, 0.56, zf + 0.45, (0.48, 0.32, 0.38), "box-beige", 0.15),
    ]
    for i, (cx, cy, cz, sz, col, ry) in enumerate(crates):
        gbox(f"crate{i}", (cx, cy, cz), sz, col, rot_y=ry)
        gbox(f"crate{i}-tag", (cx, cy + 0.02, cz + sz[2] / 2 + 0.008), (sz[0] * 0.4, 0.08, 0.01), "label", rot_y=ry)


def shop_trade_counter():
    """Millbrook Trade Counter (Act 2): industrial brick/cladding facade, roller shutter, glass door, pallet & reel (~8 x 6 m)."""
    w, d, h = 8.0, 6.0, 4.0
    zf = d / 2
    gbox("plinth", (0, 0.06, 0), (w + 0.2, 0.12, d + 0.2), "dock-concrete")

    # Brick lower half (up to 2.2m) + steel cladding upper half
    bh = 2.2
    uh = h - bh
    gbox("brick-back", (0, bh / 2, -zf + 0.12), (w, bh, 0.24), "brick")
    for s in (-1, 1):
        gbox(f"brick-side{s}", (s * (w / 2 - 0.12), bh / 2, 0), (0.24, bh, d - 0.48), "brick")
    # Front brick piers flanking roller bay (x -3.2..-0.2) and glass door/window (x 1.3..3.5)
    gbox("brick-f-l", (-3.6, bh / 2, zf - 0.12), (0.8, bh, 0.24), "brick")
    gbox("brick-f-m", (0.6, bh / 2, zf - 0.12), (1.6, bh, 0.24), "brick")
    gbox("brick-f-r", (3.75, bh / 2, zf - 0.12), (0.5, bh, 0.24), "brick")
    gbox("brick-f-sill", (2.9, 0.48, zf - 0.12), (1.2, 0.96, 0.24), "brick")

    # Brick accent courses on sides
    for i in range(4):
        y = 0.35 + i * 0.52
        for s in (-1, 1):
            gbox(f"course{s}-{i}", (s * (w / 2 + 0.006), y, 0), (0.012, 0.03, d - 0.2), "brick-dark")

    # Upper steel cladding walls
    uy = bh + uh / 2
    gbox("clad-back", (0, uy, -zf + 0.1), (w + 0.06, uh, 0.2), "cladding")
    for s in (-1, 1):
        gbox(f"clad-side{s}", (s * (w / 2 - 0.08), uy, 0), (0.2, uh, d + 0.06), "cladding")
    gbox("clad-front-l", (-3.6, uy, zf - 0.1), (0.86, uh, 0.2), "cladding")
    gbox("clad-front-r", (1.9, uy, zf - 0.1), (4.26, uh, 0.2), "cladding")
    gbox("clad-front-top", (-1.7, 3.45, zf - 0.1), (3.1, 1.1, 0.2), "cladding")
    gbox("belt-trim", (0, bh, zf + 0.02), (w + 0.12, 0.08, 0.08), "cladding-dark")

    # Cladding ribs on sides
    for i in range(6):
        z = -2.4 + i * 0.96
        for s in (-1, 1):
            gbox(f"clad-rib{s}-{i}", (s * (w / 2 + 0.03), uy, z), (0.03, uh, 0.06), "cladding-dark")

    # Low-pitch gable roof + industrial vent + gutters
    gable_roof("roof", 0, 0, h, w + 0.5, d + 0.5, 0.9, "roof-grey", end_colour="cladding", wall_w=w, wall_d=d)
    gbox("gutter-f", (0, h - 0.06, zf + 0.30), (w + 0.5, 0.10, 0.10), "gutter")
    gbox("downpipe", (w / 2 + 0.12, h / 2, zf + 0.24), (0.09, h, 0.09), "gutter")
    gbox("roof-vent", (2.0, h + 0.65, -1.0), (0.9, 0.55, 0.9), "steel")

    # Roller shutter loading bay (left: x = -1.7, width = 3.0, height = 2.85)
    rx = -1.7
    gbox("bay-back", (rx, 1.40, zf - 0.18), (3.0, 2.8, 0.08), "ink")
    for i in range(10):
        gbox(f"slat{i}", (rx, 0.18 + i * 0.25, zf - 0.02), (2.94, 0.21, 0.05), "door-grey" if i % 2 == 0 else "corrugated")
    gbox("roller-box", (rx, 2.76, zf + 0.12), (3.2, 0.30, 0.28), "cladding-dark")
    gbox("roller-handle", (rx, 0.32, zf + 0.04), (0.42, 0.05, 0.05), "ink")
    gbox("bay-apron", (rx, 0.03, zf + 0.55), (3.3, 0.06, 1.1), "dock-concrete")
    # Yellow/black safety bollards flanking the roller bay
    for s in (-1, 1):
        bx = rx + s * 1.66
        gcyl(f"bollard{s}", (bx, 0.0, zf + 0.28), 0.08, 0.85, "hazard", sides=8)
        gcyl(f"bollard-band{s}", (bx, 0.55, zf + 0.28), 0.084, 0.14, "ink", sides=8)

    # Glass trade door (x = 1.85) + adjacent counter window (x = 2.95)
    dx = 1.80
    gbox("door-frame", (dx, 1.12, zf - 0.02), (1.16, 2.24, 0.10), "rack-grey")
    gbox("door-glass-t", (dx, 1.50, zf + 0.02), (0.94, 1.25, 0.03), "shop-glass")
    gbox("door-glass-b", (dx, 0.45, zf + 0.02), (0.94, 0.65, 0.03), "shop-glass")
    gbox("door-midbar", (dx, 0.84, zf + 0.04), (0.98, 0.08, 0.05), "rack-grey")
    gbox("door-push", (dx, 1.02, zf + 0.07), (0.78, 0.045, 0.06), "chrome")
    gbox("doorstep", (dx, 0.06, zf + 0.25), (1.45, 0.12, 0.50), "concrete")
    # Small canopy over trade entrance
    gbox("door-canopy", (2.35, 2.38, zf + 0.42), (2.45, 0.12, 0.88), "cladding-dark")
    gbox("door-canopy-trim", (2.35, 2.38, zf + 0.87), (2.45, 0.12, 0.04), "hazard")

    # Counter window beside door
    framed_window("counter-win", 2.95, 1.56, zf, 1.10, 1.12, glass="shop-glass", frame="rack-grey")
    gbox("win-sticker", (2.95, 1.86, zf + 0.06), (0.85, 0.24, 0.01), "hazard")

    # Bold industrial fascia sign: "TRADE COUNTER"
    gbox("fascia-bg", (0, 3.40, zf + 0.06), (7.6, 0.78, 0.08), "nez-blue")
    gbox("fascia-bar-b", (0, 2.98, zf + 0.08), (7.6, 0.07, 0.06), "hazard")
    gbox("fascia-bar-t", (0, 3.82, zf + 0.08), (7.6, 0.07, 0.06), "hazard")
    label("fascia-text", "TRADE COUNTER", (0, 3.40, zf + 0.11), 0.44, "shop-white")

    # Outside: wooden pallet with stacked cartons (right side)
    px, pz = 3.15, zf + 0.92
    for sx in (-0.48, 0.0, 0.48):
        gbox(f"pal-run{sx:.1f}", (px + sx, 0.05, pz), (0.10, 0.10, 0.96), "yard-wood")
    for j in range(5):
        gbox(f"pal-slat{j}", (px, 0.115, pz - 0.40 + j * 0.20), (1.14, 0.03, 0.14), "crate-wood")
    gbox("pal-box0", (px - 0.24, 0.34, pz - 0.12), (0.48, 0.42, 0.44), "cardboard")
    gbox("pal-box0-tape", (px - 0.24, 0.555, pz - 0.12), (0.49, 0.01, 0.08), "tape")
    gbox("pal-box1", (px + 0.26, 0.32, pz + 0.08), (0.44, 0.38, 0.46), "box-beige")
    gbox("pal-box2", (px - 0.02, 0.72, pz - 0.04), (0.50, 0.34, 0.42), "cardboard", rot_y=0.14)
    gbox("pal-box2-tape", (px - 0.02, 0.895, pz - 0.04), (0.51, 0.01, 0.07), "tape", rot_y=0.14)

    # Outside: upright wooden cable reel on the left (clear of bollard)
    cx, cz = -3.72, zf + 0.96
    reel_r = 0.52
    for s in (-1, 1):
        k.cylinder(f"reel-flange{s}", G(cx + s * 0.24, reel_r, cz), reel_r, 0.07, M("yard-wood"), axis="X", sides=12)
    k.cylinder("reel-core", G(cx, reel_r, cz), 0.38, 0.42, M("ink"), axis="X", sides=12)
    k.cylinder("reel-wrap", G(cx, reel_r, cz), 0.395, 0.22, M("wire-blue"), axis="X", sides=12)
    k.cylinder("reel-hub", G(cx, reel_r, cz), 0.09, 0.58, M("steel"), axis="X", sides=8)


def shop_silicon_cellar():
    """The Silicon Cellar (Act 2): painted timber/brick computer & modem shop with visible CRT & tower in window (~7 x 5.5 m)."""
    w, d, h = 7.0, 5.5, 3.6
    zf = d / 2
    gbox("plinth", (0, 0.06, 0), (w + 0.14, 0.12, d + 0.14), "plinth")

    # Brick main building shell
    gbox("wall-back", (0, h / 2, -zf + 0.12), (w, h, 0.24), "brick")
    for s in (-1, 1):
        gbox(f"wall-side{s}", (s * (w / 2 - 0.12), h / 2, 0), (0.24, h, d - 0.48), "brick")
    for i in range(6):
        y = 0.35 + i * 0.52
        for s in (-1, 1):
            gbox(f"course{s}-{i}", (s * (w / 2 + 0.006), y, 0), (0.012, 0.03, d - 0.2), "brick-dark")

    # Painted timber shopfront surrounding the recessed display bay and doorway
    gbox("front-pier-l", (-3.15, h / 2, zf - 0.12), (0.7, h, 0.24), "shop-navy")
    gbox("front-pier-m", (1.20, h / 2, zf - 0.12), (0.5, h, 0.24), "shop-navy")
    gbox("front-pier-r", (3.00, h / 2, zf - 0.12), (1.0, h, 0.24), "brick")
    gbox("front-fascia-wall", (0, 3.05, zf - 0.12), (w, 1.10, 0.24), "shop-navy")
    gbox("stallriser", (-0.92, 0.40, zf - 0.10), (3.80, 0.80, 0.22), "shop-navy")
    gbox("stallriser-panel", (-0.92, 0.40, zf + 0.02), (3.45, 0.54, 0.03), "shutter-blue")
    # Painted timber pilasters & cornice trim
    for px in (-2.84, 0.98, 2.48):
        gbox(f"pilaster{px:.1f}", (px, 1.45, zf + 0.03), (0.14, 2.75, 0.08), "trim")
    gbox("cornice", (0, 3.55, zf + 0.08), (w + 0.22, 0.14, 0.22), "trim")

    # Slate gable roof + chimney
    gable_roof("roof", 0, 0, h, w + 0.5, d + 0.5, 1.45, "roof-grey", end_colour="brick", wall_w=w, wall_d=d)
    gbox("gutter-f", (0, h - 0.04, zf + 0.28), (w + 0.5, 0.09, 0.09), "gutter")
    gbox("chimney", (2.3, h + 1.1, -1.2), (0.65, 1.8, 0.65), "brick")
    gbox("chimney-cap", (2.3, h + 2.04, -1.2), (0.76, 0.08, 0.76), "concrete")
    gcyl("pot", (2.3, h + 2.08, -1.2), 0.10, 0.28, "chimney-pot", sides=8)

    # Big open-view recessed display window (x = -2.80..0.95, y = 0.80..2.50, recessed to z = zf - 0.90)
    wx, ww = -0.92, 3.72
    gbox("bay-back", (wx, 1.65, zf - 0.90), (ww + 0.1, 1.80, 0.08), "wall-cream")
    gbox("bay-floor", (wx, 0.80, zf - 0.45), (ww + 0.1, 0.06, 0.92), "wood-light")
    gbox("bay-ceil", (wx, 2.52, zf - 0.45), (ww + 0.1, 0.06, 0.92), "ceiling")
    for s in (-1, 1):
        gbox(f"bay-side{s}", (wx + s * (ww / 2 + 0.02), 1.65, zf - 0.45), (0.06, 1.75, 0.90), "wall-cream")
    # Window sill, mullions & narrow upper transom glass so it reads as glazed while showing the gear clearly
    gbox("win-sill", (wx, 0.80, zf + 0.06), (ww + 0.22, 0.08, 0.18), "trim")
    gbox("win-transom-bar", (wx, 2.26, zf + 0.02), (ww, 0.06, 0.06), "trim")
    gbox("win-transom-glass", (wx, 2.39, zf + 0.01), (ww, 0.22, 0.02), "shop-glass")
    gbox("win-mullion", (-0.92, 1.65, zf + 0.02), (0.05, 1.72, 0.06), "trim")

    # INSIDE THE WINDOW: CRT monitor, keyboard, beige computer tower, and a boxed modem
    iz = zf - 0.42
    # 1) CRT monitor on left-centre of display deck
    mx = -1.78
    gbox("crt-stand", (mx, 0.88, iz), (0.44, 0.10, 0.36), "terminal-case")
    gbox("crt-body", (mx, 1.24, iz - 0.04), (0.64, 0.62, 0.56), "terminal-case", bevel=0.02)
    gbox("crt-bezel", (mx, 1.26, iz + 0.245), (0.54, 0.46, 0.03), "ink")
    gbox("crt-screen", (mx, 1.26, iz + 0.262), (0.48, 0.38, 0.01), "screen-green")
    gbox("crt-line0", (mx - 0.06, 1.36, iz + 0.27), (0.28, 0.025, 0.005), "paper-white")
    gbox("crt-line1", (mx - 0.10, 1.30, iz + 0.27), (0.20, 0.025, 0.005), "paper-white")
    gbox("crt-led", (mx + 0.23, 0.99, iz + 0.248), (0.04, 0.025, 0.01), "led-green")
    # Keyboard in front of CRT
    gbox("kbd-body", (mx, 0.86, iz + 0.30), (0.56, 0.06, 0.20), "terminal-case")
    gbox("kbd-keys", (mx, 0.895, iz + 0.30), (0.48, 0.015, 0.14), "terminal-key")

    # 2) Beige computer tower beside the CRT
    tx = -1.16
    gbox("tower-case", (tx, 1.23, iz - 0.02), (0.34, 0.80, 0.52), "box-beige", bevel=0.015)
    gbox("tower-bay0", (tx, 1.48, iz + 0.245), (0.24, 0.06, 0.015), "ink")
    gbox("tower-bay1", (tx, 1.37, iz + 0.245), (0.24, 0.06, 0.015), "ink")
    gbox("tower-slot0", (tx, 1.48, iz + 0.255), (0.18, 0.014, 0.01), "phone-grey")
    gbox("tower-slot1", (tx, 1.37, iz + 0.255), (0.18, 0.014, 0.01), "phone-grey")
    gbox("tower-led-g", (tx - 0.09, 1.24, iz + 0.246), (0.03, 0.025, 0.01), "led-green")
    gbox("tower-led-r", (tx - 0.03, 1.24, iz + 0.246), (0.03, 0.025, 0.01), "led-red")
    gbox("tower-vent", (tx, 1.00, iz + 0.245), (0.24, 0.22, 0.01), "terminal-key")

    # 3) Modem + display box on the right half of the display window
    gbox("disp-modem", (-0.15, 0.90, iz + 0.06), (0.48, 0.14, 0.32), "phone-black", bevel=0.01)
    for i, col in enumerate(("led-green", "led-green", "lamp-amber", "led-red")):
        gbox(f"disp-mled{i}", (-0.30 + i * 0.08, 0.91, iz + 0.225), (0.03, 0.025, 0.01), col)
    gbox("disp-box", (0.45, 1.06, iz - 0.06), (0.50, 0.46, 0.34), "paper-blue")
    gbox("disp-box-band", (0.45, 1.16, iz + 0.115), (0.50, 0.10, 0.01), "poster-yellow")
    # Small colourful rainbow banner on the interior back wall
    for i, col in enumerate(("awning-red", "telo-orange", "poster-yellow", "screen-green", "paper-blue")):
        gbox(f"bay-stripe{i}", (0.10, 1.98 - i * 0.09, zf - 0.85), (1.35, 0.08, 0.015), col)

    # Door on right-centre (x = 1.96)
    dx = 1.96
    gbox("door-lintel", (dx, 2.38, zf - 0.10), (1.12, 0.36, 0.22), "shop-navy")
    gbox("door-head-trim", (dx, 2.24, zf + 0.02), (1.12, 0.06, 0.06), "trim")
    gbox("door", (dx, 1.12, zf - 0.06), (1.02, 2.20, 0.06), "shop-navy")
    gbox("door-glass", (dx, 1.54, zf - 0.02), (0.72, 1.10, 0.02), "shop-glass")
    gbox("door-handle", (dx + 0.38, 1.04, zf + 0.02), (0.04, 0.24, 0.04), "brass")
    gbox("door-open-tag", (dx, 1.52, zf + 0.005), (0.34, 0.16, 0.01), "poster-yellow")
    gbox("doorstep", (dx, 0.06, zf + 0.22), (1.28, 0.12, 0.44), "concrete")

    # Colourful poster mounted on the right brick pier
    px = 3.00
    gbox("poster-frame", (px, 1.58, zf + 0.02), (0.74, 1.02, 0.04), "trim")
    gbox("poster-bg", (px, 1.58, zf + 0.042), (0.64, 0.92, 0.015), "poster-yellow")
    gbox("poster-top", (px, 1.92, zf + 0.052), (0.64, 0.22, 0.01), "awning-red")
    gbox("poster-mid", (px, 1.56, zf + 0.052), (0.50, 0.34, 0.01), "paper-blue")
    gbox("poster-dot", (px, 1.56, zf + 0.060), (0.28, 0.18, 0.008), "screen-green")
    gbox("poster-bot", (px, 1.24, zf + 0.052), (0.52, 0.14, 0.01), "telo-orange")

    # Fascia sign: "SILICON CELLAR" with retro colour accent bars
    gbox("fascia-border", (0, 3.04, zf + 0.03), (6.72, 0.78, 0.05), "trim")
    gbox("fascia-board", (0, 3.04, zf + 0.055), (6.52, 0.64, 0.04), "shop-navy")
    for i, col in enumerate(("awning-red", "telo-orange", "poster-yellow", "screen-green")):
        gbox(f"fascia-accent-l{i}", (-2.95 + i * 0.11, 3.04, zf + 0.08), (0.08, 0.56, 0.015), col)
        gbox(f"fascia-accent-r{i}", (2.62 + i * 0.11, 3.04, zf + 0.08), (0.08, 0.56, 0.015), col)
    label("fascia-text", "SILICON CELLAR", (0, 3.04, zf + 0.085), 0.38, "poster-yellow")


def shop_warehouse9():
    """Warehouse 9 Electrical (Act 4): big steel-clad retail shed, bold yellow/blue fascia, wide sliding glass entrance, trolley bay, promo sign (~12 x 9 m)."""
    w, d, h = 12.0, 9.0, 4.6
    zf = d / 2
    gbox("plinth", (0, 0.06, 0), (w + 0.3, 0.12, d + 0.3), "concrete")

    # Main steel-clad retail shed body
    gbox("wall-back", (0, h / 2, -zf + 0.15), (w, h, 0.3), "cladding")
    for s in (-1, 1):
        gbox(f"wall-side{s}", (s * (w / 2 - 0.15), h / 2, 0), (0.3, h, d - 0.6), "cladding")
        gbox(f"dado-side{s}", (s * (w / 2 + 0.01), 0.42, 0), (0.04, 0.84, d), "cladding-dark")
    gbox("wall-front", (0, h / 2, zf - 0.15), (w, h, 0.3), "cladding")
    gbox("dado-front", (0, 0.42, zf + 0.01), (w, 0.84, 0.04), "cladding-dark")

    # Structural cladding ribs on sides (low-poly)
    for i in range(5):
        z = -3.6 + i * 1.8
        for s in (-1, 1):
            gbox(f"s-rib{s}-{i}", (s * (w / 2 + 0.03), h / 2, z), (0.05, h, 0.10), "cladding-dark")

    # Wide low-pitch industrial roof + rooftop HVAC units + gutters
    gable_roof("roof", 0, 0, h, w + 0.6, d + 0.6, 1.15, "roof-grey", end_colour="cladding", wall_w=w, wall_d=d)
    gbox("gutter-f", (0, h - 0.06, zf + 0.35), (w + 0.6, 0.12, 0.12), "gutter")
    for s in (-1, 1):
        gbox(f"downpipe{s}", (s * (w / 2 + 0.12), h / 2, zf + 0.25), (0.10, h, 0.10), "gutter")
    for i, (hx, hz) in enumerate(((-3.2, -1.6), (2.8, -2.0))):
        gbox(f"hvac{i}", (hx, h + 0.65, hz), (1.4, 0.7, 1.2), "steel")
        gbox(f"hvac-grille{i}", (hx, h + 0.68, hz + 0.61), (1.0, 0.42, 0.02), "ink")

    # Bold yellow & blue fascia: "WAREHOUSE 9" (seated cleanly below eaves)
    gbox("fascia-blue", (0, 3.86, zf + 0.10), (w + 0.24, 1.04, 0.18), "nez-blue")
    gbox("fascia-yellow-b", (0, 3.24, zf + 0.12), (w + 0.24, 0.20, 0.20), "sign-yellow")
    gbox("fascia-yellow-t", (0, 4.46, zf + 0.12), (w + 0.24, 0.16, 0.20), "sign-yellow")
    label("fascia-text", "WAREHOUSE 9", (0, 3.86, zf + 0.20), 0.72, "sign-yellow")

    # Wide sliding glass entrance (centre-left, x = -0.8, width = 3.8, height = 2.6)
    ex = -0.8
    gbox("ent-frame", (ex, 1.35, zf + 0.01), (4.0, 2.70, 0.06), "rack-grey")
    # 4 glass panels (2 fixed outer, 2 sliding inner clearly proud of the frame)
    for i, dx in enumerate((-1.42, -0.48, 0.48, 1.42)):
        z_off = 0.06 if i in (1, 2) else 0.08
        gbox(f"ent-glass{i}", (ex + dx, 1.32, zf + z_off), (0.86, 2.46, 0.025), "shop-glass")
    for dx in (-0.95, 0.0, 0.95):
        gbox(f"ent-stile{dx:.1f}", (ex + dx, 1.32, zf + 0.085), (0.07, 2.52, 0.05), "rack-grey")
    gbox("ent-mat", (ex, 0.02, zf + 0.45), (3.4, 0.03, 0.85), "ink")
    # Blue & yellow entrance canopy
    gbox("ent-canopy", (ex, 2.86, zf + 0.65), (4.5, 0.22, 1.30), "nez-blue")
    gbox("ent-canopy-trim", (ex, 2.86, zf + 1.32), (4.54, 0.14, 0.06), "sign-yellow")

    # Left retail display window
    framed_window("shop-win", -4.1, 1.60, zf, 2.2, 1.65, glass="shop-glass", frame="nez-blue")

    # Bright promotional wall sign on right front wall (above trolley bay roof)
    gbox("promo-bg", (3.65, 2.38, zf + 0.05), (3.1, 1.12, 0.06), "sign-yellow")
    gbox("promo-border", (3.65, 2.38, zf + 0.03), (3.24, 1.26, 0.04), "barrier-red")
    gbox("promo-band", (3.65, 2.74, zf + 0.085), (2.96, 0.28, 0.02), "barrier-red")
    label("promo-text", "LOW PRICES!", (3.65, 2.22, zf + 0.09), 0.30, "nez-blue")

    # Shopping trolley bay outside on the right (x = 3.65, z = zf + 1.15)
    tx, tz = 3.65, zf + 1.15
    bw, bd, bh = 2.6, 1.6, 1.45
    gbox("tbay-pad", (tx, 0.02, tz), (bw + 0.2, 0.04, bd + 0.2), "dock-concrete")
    for sx in (-1, 1):
        for sz in (-1, 1):
            gcyl(f"tbay-post{sx}{sz}", (tx + sx * bw / 2, 0.04, tz + sz * bd / 2), 0.04, bh, "steel", sides=6)
        gbox(f"tbay-rail{sx}", (tx + sx * bw / 2, 0.72, tz), (0.04, 0.08, bd), "nez-blue")
    gbox("tbay-back-rail", (tx, 0.72, tz - bd / 2), (bw, 0.08, 0.04), "nez-blue")
    slab("tbay-roof", (tx - bw / 2 - 0.08, bh + 0.04, tz + bd / 2 + 0.08),
         (tx + bw / 2 + 0.08, bh + 0.04, tz + bd / 2 + 0.08),
         (tx + bw / 2 + 0.08, bh + 0.16, tz - bd / 2 - 0.08),
         (tx - bw / 2 - 0.08, bh + 0.16, tz - bd / 2 - 0.08), 0.05, "shop-glass")
    gbox("tbay-sign", (tx, bh + 0.18, tz + bd / 2 + 0.08), (1.6, 0.22, 0.04), "sign-yellow")
    # 3 nested shopping trolleys inside the bay
    for i in range(3):
        cx = tx - 0.72 + i * 0.72
        gbox(f"trol-base{i}", (cx, 0.18, tz), (0.50, 0.04, 0.80), "steel")
        gbox(f"trol-basket{i}", (cx, 0.64, tz - 0.04), (0.48, 0.42, 0.70), "phone-grey")
        gbox(f"trol-rim{i}", (cx, 0.86, tz - 0.04), (0.50, 0.03, 0.72), "steel")
        gbox(f"trol-handle{i}", (cx, 0.94, tz + 0.34), (0.50, 0.045, 0.045), "barrier-red")
        for sx in (-0.20, 0.20):
            for sz in (-0.30, 0.30):
                gbox(f"trol-w{i}{sx:.1f}{sz:.1f}", (cx + sx, 0.08, tz + sz), (0.04, 0.12, 0.10), "ink")

    # Free-standing bright promotional totem on far front-left (clear of display window)
    sx, sz = -5.45, zf + 1.05
    gbox("totem-base", (sx, 0.06, sz), (0.90, 0.12, 0.55), "rack-grey")
    gbox("totem-board", (sx, 0.86, sz), (0.82, 1.50, 0.10), "sign-yellow")
    gbox("totem-top", (sx, 1.38, sz), (0.84, 0.36, 0.11), "barrier-red")
    gbox("totem-mid", (sx, 0.84, sz), (0.72, 0.26, 0.11), "nez-blue")
    gbox("totem-bot", (sx, 0.42, sz), (0.64, 0.16, 0.11), "barrier-red")


# ======================================================================================== shop shelf
def shop_shelf():
    """Shop display shelving unit (1.8 x 1.9 x 0.45 m, bottom centre, front +Z) with 9 slot anchors slot-0..slot-8."""
    w, h, d = 1.80, 1.90, 0.45
    post = 0.04
    # 4 corner metal uprights + feet
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = sx * (w / 2 - post / 2), sz * (d / 2 - post / 2)
            gbox(f"upright{sx}{sz}", (px, h / 2, pz), (post, h, post), "rack-grey")
            gbox(f"foot{sx}{sz}", (px, 0.01, pz), (post + 0.01, 0.02, post + 0.01), "ink")
        # Top and bottom side tie bars
        gbox(f"side-top{sx}", (sx * (w / 2 - post / 2), h - 0.03, 0), (0.03, 0.04, d - post), "steel")
        gbox(f"side-bot{sx}", (sx * (w / 2 - post / 2), 0.12, 0), (0.03, 0.04, d - post), "steel")
    # Back top header & diagonal cross-braces
    gbox("header-bar", (0, h - 0.04, -d / 2 + 0.02), (w - post, 0.07, 0.03), "shop-navy")
    k.beam("brace-a", G(-w / 2 + 0.03, 0.15, -d / 2 + 0.02), G(w / 2 - 0.03, h - 0.12, -d / 2 + 0.02), 0.022, M("steel"))
    k.beam("brace-b", G(w / 2 - 0.03, 0.15, -d / 2 + 0.02), G(-w / 2 + 0.03, h - 0.12, -d / 2 + 0.02), 0.022, M("steel"))

    # 3 wooden shelves with front price-strip rails & 9 empty anchors (slot-0..slot-8)
    shelf_tops = (0.36, 0.94, 1.52)
    shelf_t = 0.032
    sw, sd = w - 0.04, d - 0.04
    slot_idx = 0
    for row, top_y in enumerate(shelf_tops):
        cy = top_y - shelf_t / 2
        gbox(f"shelf{row}", (0, cy, 0), (sw, shelf_t, sd), "wood-light")
        # Side & rear metal support rails under each shelf
        gbox(f"support-b{row}", (0, cy - 0.015, -d / 2 + 0.025), (sw, 0.025, 0.025), "steel")
        # Front price strip rail + 3 yellow price ticket inserts (fitted cleanly between uprights)
        rw = w - 2 * post - 0.004
        gbox(f"price-rail{row}", (0, cy, d / 2 - 0.008), (rw, 0.042, 0.016), "shop-white")
        gbox(f"price-lip{row}", (0, cy + 0.018, d / 2 - 0.002), (rw, 0.008, 0.01), "awning-red")
        for col, x in enumerate((-0.56, 0.0, 0.56)):
            gbox(f"price-tag{row}{col}", (x, cy - 0.002, d / 2 + 0.002), (0.14, 0.026, 0.005), "poster-yellow")
            k.empty(f"slot-{slot_idx}", G(x, top_y, 0.0))
            slot_idx += 1


# ======================================================================================== stock boxes
def box_phone():
    """Retail telephone carton (0.28 x 0.16 x 0.24 m, bottom centre, front +Z)."""
    w, h, d = 0.28, 0.16, 0.24
    gbox("carton", (0, h / 2, 0), (w, h, d), "box-beige", bevel=0.004)
    # Red retail accent band around upper front & sides
    gbox("band-f", (0, h - 0.024, d / 2 + 0.001), (w - 0.006, 0.032, 0.002), "awning-red")
    gbox("band-top", (0, h + 0.001, -d / 2 + 0.035), (w - 0.012, 0.002, 0.045), "awning-red")
    gbox("lid-seam", (0, h + 0.001, 0.02), (w - 0.02, 0.0015, 0.004), "ink")
    # Stylized telephone silhouette on front left
    px = -0.055
    gbox("sil-base", (px, 0.045, d / 2 + 0.002), (0.095, 0.034, 0.003), "shop-navy")
    gbox("sil-handset", (px, 0.088, d / 2 + 0.002), (0.115, 0.020, 0.003), "shop-navy")
    for s in (-1, 1):
        gbox(f"sil-ear{s}", (px + s * 0.048, 0.075, d / 2 + 0.002), (0.022, 0.022, 0.003), "shop-navy")
    k.cylinder("sil-dial", G(px, 0.048, d / 2 + 0.004), 0.015, 0.002, M("label"), axis="Y", sides=10)
    # Spec label card on front right
    lx = 0.072
    gbox("spec-card", (lx, 0.068, d / 2 + 0.002), (0.095, 0.075, 0.003), "label")
    gbox("spec-hdr", (lx, 0.094, d / 2 + 0.004), (0.082, 0.012, 0.002), "awning-red")
    for i in range(3):
        gbox(f"spec-ln{i}", (lx, 0.074 - i * 0.014, d / 2 + 0.004), (0.074, 0.005, 0.002), "ink")
    # Top silhouette mark
    gbox("top-panel", (0, h + 0.0015, 0.03), (0.16, 0.002, 0.10), "shop-navy")
    gbox("top-icon", (0, h + 0.003, 0.03), (0.10, 0.002, 0.045), "label")


def box_modem():
    """Retail modem/router carton (0.34 x 0.12 x 0.24 m, bottom centre, front +Z)."""
    w, h, d = 0.34, 0.12, 0.24
    gbox("carton", (0, h / 2, 0), (w, h, d), "shop-white", bevel=0.004)
    # Bold navy & orange tech stripes wrapping front and top
    gbox("stripe-blue", (0, h - 0.022, d / 2 + 0.001), (w - 0.006, 0.030, 0.002), "nez-blue")
    gbox("stripe-org", (0, h - 0.041, d / 2 + 0.001), (w - 0.006, 0.008, 0.002), "telo-orange")
    gbox("top-blue", (-0.06, h + 0.001, 0), (0.18, 0.002, d - 0.016), "nez-blue")
    gbox("top-org", (0.04, h + 0.001, 0), (0.022, 0.002, d - 0.016), "telo-orange")
    # LED-strip graphic on front-left & top
    gbox("led-strip", (-0.065, 0.044, d / 2 + 0.002), (0.155, 0.030, 0.003), "ink")
    for i, col in enumerate(("led-green", "led-green", "lamp-amber", "led-red")):
        gbox(f"led{i}", (-0.115 + i * 0.032, 0.044, d / 2 + 0.004), (0.016, 0.014, 0.002), col)
    gbox("top-led-bar", (-0.06, h + 0.003, 0.05), (0.12, 0.002, 0.025), "ink")
    for i, col in enumerate(("led-green", "led-green", "lamp-amber", "led-red")):
        gbox(f"top-led{i}", (-0.10 + i * 0.026, h + 0.0045, 0.05), (0.012, 0.002, 0.012), col)
    # Spec label on front-right
    lx = 0.095
    gbox("spec-card", (lx, 0.046, d / 2 + 0.002), (0.11, 0.052, 0.003), "label")
    for i in range(3):
        gbox(f"spec-ln{i}", (lx, 0.060 - i * 0.013, d / 2 + 0.004), (0.088, 0.005, 0.002), "ink")


def box_tool():
    """Tool/meter trade box (0.30 x 0.14 x 0.22 m, bottom centre, front +Z)."""
    w, h, d = 0.30, 0.14, 0.22
    gbox("carton", (0, h / 2, 0), (w, h, d), "phone-grey", bevel=0.004)
    # Sturdy orange trade band across top & front sides
    gbox("band-top", (0, h + 0.001, 0), (w - 0.012, 0.002, 0.09), "telo-orange")
    gbox("band-f", (0, h - 0.026, d / 2 + 0.001), (w - 0.006, 0.036, 0.002), "telo-orange")
    # Handle cutout on front upper & side carry slot
    gbox("handle-rim", (0, h - 0.026, d / 2 + 0.002), (0.095, 0.026, 0.003), "rack-grey")
    gbox("handle-hole", (0, h - 0.026, d / 2 + 0.0035), (0.075, 0.016, 0.003), "ink")
    gbox("top-handle", (0, h + 0.003, 0.0), (0.095, 0.003, 0.022), "ink")
    # Spec label on front-right + caution/meter badge on front-left
    gbox("spec-card", (0.065, 0.052, d / 2 + 0.002), (0.125, 0.066, 0.003), "label")
    gbox("spec-hdr", (0.065, 0.074, d / 2 + 0.004), (0.11, 0.012, 0.002), "telo-orange")
    for i in range(3):
        gbox(f"spec-ln{i}", (0.065, 0.056 - i * 0.013, d / 2 + 0.004), (0.10, 0.005, 0.002), "ink")
    gbox("meter-badge", (-0.085, 0.052, d / 2 + 0.002), (0.075, 0.062, 0.003), "hazard")
    gbox("meter-dial", (-0.085, 0.058, d / 2 + 0.004), (0.052, 0.028, 0.002), "ink")


def box_cable():
    """Internal cable dispenser pull-box (0.32 x 0.32 x 0.20 m, bottom centre, front +Z)."""
    w, h, d = 0.32, 0.32, 0.20
    gbox("carton", (0, h / 2, 0), (w, h, d), "cardboard", bevel=0.004)
    # Packing tape on top + navy trade stripe at bottom front
    gbox("tape-top", (0, h + 0.001, 0), (w - 0.008, 0.002, 0.045), "tape")
    gbox("stripe-bot", (0, 0.045, d / 2 + 0.001), (w - 0.008, 0.050, 0.002), "nez-blue")
    # Circular feed hole + grommet ring on front centre
    hy = 0.175
    k.cylinder("grommet", G(0, hy, d / 2 + 0.002), 0.038, 0.006, M("shop-white"), axis="Y", sides=12)
    k.cylinder("feed-hole", G(0, hy, d / 2 + 0.004), 0.024, 0.005, M("ink"), axis="Y", sides=12)
    # Black wire tail poking out of feed hole and drooping slightly forward
    p0 = G(0, hy, d / 2 + 0.002)
    p1 = G(0.012, hy - 0.008, d / 2 + 0.032)
    p2 = G(0.032, hy - 0.040, d / 2 + 0.046)
    p3 = G(0.042, hy - 0.052, d / 2 + 0.048)
    k.beam("wire-a", p0, p1, 0.010, M("ink"), round_=True)
    k.beam("wire-b", p1, p2, 0.010, M("ink"), round_=True)
    k.beam("wire-tip", p2, p3, 0.006, M("copper"), round_=True)
    # Spec label in upper-left front corner
    lx, ly = -0.075, 0.258
    gbox("spec-card", (lx, ly, d / 2 + 0.002), (0.125, 0.075, 0.003), "label")
    gbox("spec-hdr", (lx, ly + 0.024, d / 2 + 0.004), (0.11, 0.014, 0.002), "nez-blue")
    for i in range(3):
        gbox(f"spec-ln{i}", (lx, ly + 0.006 - i * 0.014, d / 2 + 0.004), (0.095, 0.005, 0.002), "ink")


def box_card():
    """Exchange card antistatic carton (0.38 x 0.08 x 0.26 m, bottom centre, front +Z)."""
    w, h, d = 0.38, 0.08, 0.26
    gbox("carton", (0, h / 2, 0), (w, h, d), "terminal-case", bevel=0.003)
    # Tuck-in lid seam on front
    gbox("lid-lip", (0, h - 0.014, d / 2 + 0.001), (w - 0.02, 0.004, 0.002), "ink")
    # Yellow ESD caution band wrapping top & front
    gbox("esd-top", (-0.06, h + 0.001, 0), (0.11, 0.002, d - 0.008), "hazard")
    gbox("esd-front", (-0.06, h / 2, d / 2 + 0.0015), (0.11, h - 0.008, 0.002), "hazard")
    # Black ESD hazard stripes/bars on the yellow band
    for i in range(3):
        gbox(f"esd-mark-t{i}", (-0.06, h + 0.0025, -0.06 + i * 0.06), (0.082, 0.002, 0.014), "ink")
    gbox("esd-mark-f", (-0.06, h / 2, d / 2 + 0.003), (0.075, 0.016, 0.002), "ink")
    # Small green PCB icon on top right
    gbox("pcb-icon", (0.095, h + 0.0015, -0.03), (0.11, 0.002, 0.09), "card-green")
    gbox("pcb-gold", (0.095, h + 0.0025, 0.015), (0.09, 0.002, 0.012), "brass")
    # Spec label on front-right & top-right corner
    gbox("spec-front", (0.095, h / 2 - 0.004, d / 2 + 0.002), (0.135, 0.044, 0.003), "label")
    for i in range(2):
        gbox(f"spec-fln{i}", (0.095, h / 2 + 0.004 - i * 0.014, d / 2 + 0.004), (0.11, 0.005, 0.002), "ink")
    gbox("spec-top", (0.095, h + 0.0015, 0.075), (0.125, 0.002, 0.065), "label")
    gbox("esd-seal", (-0.155, h + 0.002, 0.085), (0.038, 0.002, 0.038), "led-red")


def box_appliance():
    """Larger appliance corrugated box (0.44 x 0.30 x 0.34 m, bottom centre, front +Z)."""
    w, h, d = 0.44, 0.30, 0.34
    gbox("carton", (0, h / 2, 0), (w, h, d), "cardboard", bevel=0.005)
    # Packing tape over top centre seam, folding down front & back
    gbox("tape-top", (0, h + 0.0015, 0), (w + 0.002, 0.003, 0.056), "tape")
    for s in (-1, 1):
        gbox(f"tape-side{s}", (s * (w / 2 + 0.0015), h - 0.042, 0), (0.003, 0.085, 0.056), "tape")
        # Side carry hand-holds
        gbox(f"hand{s}", (s * (w / 2 + 0.002), h * 0.62, 0), (0.004, 0.032, 0.10), "ink")
    # Twin upward handling arrows on front-left ("THIS WAY UP")
    ax = -0.125
    gbox("arrow-base", (ax, 0.065, d / 2 + 0.002), (0.105, 0.010, 0.003), "ink")
    for dx in (-0.028, 0.028):
        gbox(f"arrow-stem{dx:.2f}", (ax + dx, 0.110, d / 2 + 0.002), (0.014, 0.065, 0.003), "ink")
        poly(f"arrow-head{dx:.2f}", [
            (ax + dx - 0.022, 0.138, d / 2 + 0.002),
            (ax + dx + 0.022, 0.138, d / 2 + 0.002),
            (ax + dx, 0.172, d / 2 + 0.002),
            (ax + dx - 0.022, 0.138, d / 2 + 0.005),
            (ax + dx + 0.022, 0.138, d / 2 + 0.005),
            (ax + dx, 0.172, d / 2 + 0.005),
        ], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], "ink")
    # Bold spec label on front-right
    lx, ly = 0.085, 0.145
    gbox("spec-card", (lx, ly, d / 2 + 0.002), (0.175, 0.135, 0.003), "label")
    gbox("spec-hdr", (lx, ly + 0.046, d / 2 + 0.004), (0.155, 0.024, 0.002), "nez-blue")
    for i in range(4):
        gbox(f"spec-ln{i}", (lx, ly + 0.016 - i * 0.020, d / 2 + 0.004), (0.14, 0.007, 0.002), "ink")
    # Corner fragile/red tag
    gbox("top-label", (0.10, h + 0.002, 0.09), (0.14, 0.002, 0.08), "label")


# ======================================================================================== desk & doorstep props
def room_catalogue():
    """Brannock & Hale trade catalogue (0.24 x 0.035 x 0.32 m, bottom centre, front +Z)."""
    w, h, d = 0.24, 0.035, 0.32
    # Back cover, thick cream page block, front yellow softcover
    gbox("back-cover", (0, 0.002, 0), (w, 0.004, d), "poster-yellow")
    gbox("pages", (0.003, h / 2, 0), (w - 0.010, h - 0.008, d - 0.008), "page")
    gbox("front-cover", (0, h - 0.002, 0), (w, 0.004, d), "poster-yellow")
    # Navy spine wrapping left edge (-X) onto cover (proud by 0.5 mm to avoid coplanar z-fighting)
    gbox("spine", (-w / 2 + 0.003, h / 2, 0), (0.008, h + 0.001, d + 0.001), "shop-navy")
    gbox("spine-wrap", (-w / 2 + 0.018, h + 0.001, 0), (0.036, 0.0015, d + 0.001), "shop-navy")
    # Navy masthead band at top (-Z) of cover + crisp "B&H" lettering
    gbox("cover-hdr", (0.018, h + 0.001, -0.095), (w - 0.044, 0.002, 0.085), "shop-navy")
    label("cover-bh", "B&H", (0.018, h + 0.0025, -0.095), 0.052, "poster-yellow", face="up", extrude=0.001)
    # Red edition stripe & product catalogue photo panels on front cover
    gbox("cover-red", (0.018, h + 0.001, -0.042), (w - 0.044, 0.002, 0.014), "margin-red")
    for i, dx in enumerate((-0.028, 0.062)):
        gbox(f"cat-pic{i}", (dx, h + 0.001, 0.045), (0.075, 0.002, 0.115), "paper-white")
        gbox(f"cat-item{i}", (dx, h + 0.0022, 0.045), (0.048, 0.0015, 0.065), "shop-navy" if i == 0 else "phone-grey")
    gbox("cover-foot", (0.018, h + 0.001, 0.128), (w - 0.060, 0.002, 0.012), "ink")


def room_order_form():
    """Printed order form on a thin pad (0.22 x 0.008 x 0.30 m, bottom centre, front +Z)."""
    w, h, d = 0.22, 0.008, 0.30
    # Thin cardboard pad base + cream paper stack
    gbox("pad-base", (0, 0.0015, 0), (w, 0.003, d), "cardboard")
    gbox("sheets", (0, 0.0055, 0.001), (w - 0.006, 0.005, d - 0.006), "paper")
    # Red top gummed stub & bold red header stripe
    gbox("pad-stub", (0, 0.0060, -d / 2 + 0.008), (w - 0.004, 0.0045, 0.014), "margin-red")
    gbox("hdr-stripe", (0, h + 0.0005, -0.112), (w - 0.026, 0.001, 0.018), "margin-red")
    gbox("hdr-sub", (-0.032, h + 0.0005, -0.090), (0.115, 0.001, 0.006), "ink")
    gbox("hdr-box", (0.068, h + 0.0005, -0.090), (0.048, 0.001, 0.012), "shop-navy")
    # Ruled form lines + column divider
    for i in range(8):
        z = -0.062 + i * 0.022
        gbox(f"rule{i}", (0, h + 0.0004, z), (w - 0.028, 0.0008, 0.0025), "phone-grey")
    gbox("col-div", (0.042, h + 0.0005, 0.015), (0.0025, 0.0008, 0.168), "margin-red")
    # Bottom total box & signature bar
    gbox("total-box", (0.066, h + 0.0005, 0.115), (0.056, 0.001, 0.018), "margin-red")
    gbox("sig-line", (-0.042, h + 0.0005, 0.118), (0.095, 0.0008, 0.003), "ink")


def room_parcel():
    """Delivered parcel for the doorstep (0.38 x 0.22 x 0.30 m, bottom centre, front +Z)."""
    w, h, d = 0.38, 0.22, 0.30
    # Brown-paper wrapped parcel body (resting at y = 0.003 so bottom twine stays >= y = 0)
    gbox("wrap", (0, h / 2 + 0.002, 0), (w, h - 0.004, d), "crate", bevel=0.008)
    # Paper end-fold flaps on -X and +X ends
    for s in (-1, 1):
        gbox(f"fold-h{s}", (s * (w / 2 + 0.0015), h / 2 + 0.002, 0), (0.003, 0.006, d - 0.04), "cardboard")
        gbox(f"fold-v{s}", (s * (w / 2 + 0.0015), h * 0.62, 0), (0.003, h * 0.55, 0.008), "cardboard")
    # Twine string tied cross-wise around X and Z (bottom flush at y = 0)
    tw = 0.008
    gbox("twine-z", (0, h / 2 + 0.0015, 0), (tw, h + 0.003, d + 0.006), "string")
    gbox("twine-x", (0, h / 2 + 0.0015, 0), (w + 0.006, h + 0.003, tw), "string")
    # Small twine knot & bow loops on top centre
    gbox("knot", (0, h + 0.007, 0), (0.022, 0.014, 0.022), "string", bevel=0.004)
    for ang in (0.65, -0.65):
        gbox(f"bow{ang:.1f}", (math.sin(ang) * 0.026, h + 0.007, math.cos(ang) * 0.026),
             (0.014, 0.008, 0.042), "string", rot_y=ang)
    # White address label (slightly angled on top-left) with ruled address lines
    lx, lz = -0.075, 0.055
    gbox("addr-label", (lx, h + 0.002, lz), (0.145, 0.0025, 0.095), "paper-white", rot_y=0.06)
    for i in range(3):
        gbox(f"addr-ln{i}", (lx, h + 0.0038, lz - 0.022 + i * 0.020), (0.11, 0.0015, 0.005), "ink", rot_y=0.06)
    # Red postage stamp in top-right corner + tiny cancel bars
    sx, sz = 0.125, -0.088
    gbox("stamp-edge", (sx, h + 0.002, sz), (0.040, 0.002, 0.046), "paper-white")
    gbox("stamp-red", (sx, h + 0.0032, sz), (0.032, 0.0018, 0.038), "margin-red")
    gbox("postmark", (sx - 0.028, h + 0.0035, sz + 0.004), (0.032, 0.0012, 0.004), "ink")


def room_magazine():
    """Monthly trade magazine for the doormat (0.22 x 0.012 x 0.29 m, bottom centre, front +Z)."""
    w, h, d = 0.22, 0.012, 0.29
    # Back cover, pages, glossy front cover, stapled left spine
    gbox("back-cover", (0, 0.0015, 0), (w, 0.003, d), "shop-white")
    gbox("pages", (0.002, h / 2, 0), (w - 0.006, h - 0.005, d - 0.006), "paper-white")
    gbox("front-cover", (0, h - 0.0015, 0), (w, 0.003, d), "shop-white")
    gbox("spine", (-w / 2 + 0.002, h / 2, 0), (0.004, h, d), "nez-blue")
    for sz in (-0.075, 0.075):
        gbox(f"staple{sz:.2f}", (-w / 2 - 0.0005, h / 2, sz), (0.002, 0.002, 0.014), "chrome")
    # Bold red masthead band across top (-Z) of cover + issue badge
    gbox("masthead", (0.002, h + 0.0008, -0.108), (w - 0.014, 0.0016, 0.056), "awning-red")
    gbox("mast-title", (-0.015, h + 0.0018, -0.108), (0.135, 0.0012, 0.026), "shop-white")
    gbox("issue-badge", (0.082, h + 0.0018, -0.108), (0.034, 0.0012, 0.034), "poster-yellow")
    # Cover photo panel in middle/right
    gbox("photo-frame", (0.022, h + 0.0008, 0.015), (0.145, 0.0016, 0.155), "shop-navy")
    gbox("photo-sky", (0.022, h + 0.0018, 0.015), (0.132, 0.0012, 0.140), "screen-blue")
    # Stylized telecom dish/modem graphic inside photo panel
    gbox("photo-subj", (0.022, h + 0.0026, 0.035), (0.085, 0.0012, 0.055), "box-beige")
    gbox("photo-accent", (0.022, h + 0.0026, -0.022), (0.055, 0.0012, 0.035), "telo-orange")
    # Left sidebar feature callouts & bottom headline bar
    for i, col in enumerate(("nez-blue", "ink", "awning-red", "ink")):
        gbox(f"side-txt{i}", (-0.078, h + 0.0012, -0.042 + i * 0.036), (0.038, 0.0012, 0.014), col)
    gbox("foot-bar", (0.002, h + 0.0010, 0.118), (w - 0.024, 0.0014, 0.022), "poster-yellow")
    gbox("foot-txt", (0.002, h + 0.0018, 0.118), (w - 0.046, 0.0010, 0.008), "ink")


# ======================================================================================== registry
PROPS = {
    "shop.dunns": (shop_dunns, "Dunn's Disposals", "Act 1 second-hand NezTel kit surplus shop: brick dado and corrugated walls, faded DUNN'S DISPOSALS sign, mesh grille over the display window, canvas awning, bargain bin and stacked beige crates outside.", "ground, centre of footprint; front +Z", False),
    "shop.trade-counter": (shop_trade_counter, "Millbrook Trade Counter", "Act 2 same-day trade counter: industrial brick and cladding facade, roller shutter loading bay with bollards, glass trade door, TRADE COUNTER fascia sign, wooden pallet and cable reel outside.", "ground, centre of footprint; front +Z", False),
    "shop.silicon-cellar": (shop_silicon_cellar, "The Silicon Cellar", "Act 2 Millbrook computer and modem shop: painted timber and brick shopfront, big display window showing a CRT monitor and beige computer tower inside, SILICON CELLAR fascia sign, colourful poster.", "ground, centre of footprint; front +Z", False),
    "shop.warehouse9": (shop_warehouse9, "Warehouse 9 Electrical", "Act 4 cheap retail electrical warehouse: big steel-clad retail shed, bold yellow and blue WAREHOUSE 9 fascia, wide sliding glass entrance, shopping trolley bay with trolleys, bright promotional signs.", "ground, centre of footprint; front +Z", False),
    "shop.shelf": (shop_shelf, "Shop display shelving unit", "Metal uprights with cross-bracing, three wooden shelves, front price-strip rails with tickets, and nine slot anchors (slot-0..slot-8) for stock boxes.", "bottom centre; front +Z", False),
    "box.phone": (box_phone, "Telephone carton", "Retail telephone box with red accent band, telephone silhouette graphic, and front spec label card.", "bottom centre; front +Z", False),
    "box.modem": (box_modem, "Modem carton", "Retail modem/router box in white and navy with orange stripe, LED-strip graphic, and spec label.", "bottom centre; front +Z", False),
    "box.tool": (box_tool, "Tool trade box", "Sturdy grey and orange trade tool/meter carton with handle cutout, meter badge, and spec label.", "bottom centre; front +Z", False),
    "box.cable": (box_cable, "Cable dispenser box", "Cardboard pull-box carton with circular front feed hole, black wire tail poking out, and spec label.", "bottom centre; front +Z", False),
    "box.card": (box_card, "Exchange card antistatic carton", "Flat ESD-labelled trade carton with yellow caution band, PCB icon, and spec label.", "bottom centre; front +Z", False),
    "box.appliance": (box_appliance, "Appliance box", "Stout corrugated carton with packing tape, side hand-holds, twin upward handling arrows, and spec label.", "bottom centre; front +Z", False),
    "room.catalogue": (room_catalogue, "Brannock & Hale trade catalogue", "Thick yellow and navy softcover trade catalogue lying flat with B&H header and cover product panels.", "bottom centre; front +Z", False),
    "room.order-form": (room_order_form, "Printed order form", "Cream printed order form on a thin pad with red top stub, red header stripe, and ruled lines.", "bottom centre; front +Z", False),
    "room.parcel": (room_parcel, "Delivered parcel", "Brown-paper wrapped doorstep parcel tied with cross-wise twine string, white address label, and red postage stamp.", "bottom centre; front +Z", False),
    "room.magazine": (room_magazine, "Monthly trade magazine", "Glossy-cover monthly trade magazine with bold red masthead band, cover photo panel, and stapled spine.", "bottom centre; front +Z", False),
}


if __name__ == "__main__":
    t.PROPS.clear()
    t.PROPS.update(PROPS)
    argv = list(k.args())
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
                json.dump({"props": results, "new_surfaces": NEW_SURFACES}, f, indent=1, ensure_ascii=False)
                f.write("\n")
            print(f"META -> {meta_path}")
    else:
        t.update_briefs(results)
    print(f"SHOP OK {len(results)} props")
