"""RICH1 (Living Empire & Deep Craft Pack) low-poly Blender props.

    blender -b --factory-startup --python tools/models/rich1.py -- all

Exports to game/assets/models/<id>.glb and previews to docs/img/props/<id>.jpg.
Godot coordinates via town.py's G()/gbox/gcyl (x right, y up, front faces +Z).
"""
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl  # noqa: E402

k.PALETTE.update({
    "r1-ledger":       (0.10, 0.25, 0.17),
    "r1-ledger-dk":    (0.06, 0.16, 0.11),
    "r1-pages":        (0.94, 0.90, 0.79),
    "r1-brass":        (0.84, 0.67, 0.26),
    "r1-brass-dk":     (0.58, 0.44, 0.16),
    "r1-pen-blue":     (0.13, 0.22, 0.44),
    "r1-news":         (0.88, 0.85, 0.78),
    "r1-news-alt":     (0.82, 0.79, 0.72),
    "r1-ink":          (0.12, 0.12, 0.14),
    "r1-twine":        (0.68, 0.56, 0.36),
    "r1-atlas-teal":   (0.15, 0.40, 0.44),
    "r1-atlas-cream":  (0.93, 0.89, 0.78),
    "r1-atlas-road":   (0.92, 0.72, 0.16),
    "r1-tdr-yellow":   (0.90, 0.68, 0.14),
    "r1-tdr-body":     (0.20, 0.22, 0.24),
    "r1-tdr-crt":      (0.14, 0.78, 0.34),
    "r1-tdr-bezel":    (0.10, 0.16, 0.12),
    "r1-lead-red":     (0.76, 0.18, 0.16),
    "r1-bakelite":     (0.90, 0.86, 0.75),
    "r1-walnut":       (0.24, 0.16, 0.10),
    "r1-dial":         (0.96, 0.93, 0.84),
    "r1-iron":         (0.14, 0.15, 0.16),
    "r1-oak":          (0.58, 0.42, 0.24),
    "r1-oak-dk":       (0.36, 0.25, 0.14),
    "r1-sign-cream":   (0.94, 0.92, 0.85),
})


def build_ledger_book():
    """Dark-green cloth-bound Founder's Bank & Credit Ledger with brass corners, spine ribs, and resting fountain pen."""
    # Bottom board & page block & top board
    gbox("cover_bot", (0.0, 0.006, 0.0), (0.34, 0.012, 0.24), "r1-ledger-dk")
    gbox("pages",     (0.008, 0.028, 0.0), (0.318, 0.032, 0.226), "r1-pages")
    gbox("cover_top", (0.0, 0.050, 0.0), (0.34, 0.012, 0.24), "r1-ledger")
    # Spine along -X edge with raised gold ribs
    gbox("spine", (-0.166, 0.028, 0.0), (0.018, 0.056, 0.242), "r1-ledger-dk")
    for rz in (-0.085, -0.028, 0.028, 0.085):
        gbox(f"rib_{rz:+.3f}", (-0.176, 0.028, rz), (0.008, 0.058, 0.012), "r1-brass")
    # Gold title plate on front cover
    gbox("title_plate", (0.015, 0.058, -0.035), (0.16, 0.004, 0.072), "r1-brass")
    gbox("title_inlay", (0.015, 0.060, -0.035), (0.142, 0.003, 0.056), "r1-ledger-dk")
    # Brass corner guards on right (+X) corners
    for sz in (-1, 1):
        gbox(f"corner_{sz}", (0.154, 0.052, sz * 0.104), (0.036, 0.014, 0.036), "r1-brass")
    # Resting dark-blue fountain pen with brass clip & nib
    k.beam("pen_body", G(-0.07, 0.063, 0.075), G(0.11, 0.063, 0.055), 0.007, M("r1-pen-blue"), round_=True)
    k.beam("pen_band", G(0.05, 0.063, 0.061), G(0.065, 0.063, 0.060), 0.008, M("r1-brass"), round_=True)
    k.beam("pen_nib",  G(0.11, 0.063, 0.055), G(0.132, 0.063, 0.052), 0.004, M("r1-brass"), round_=True)
    # Bookmark ribbon peeking out bottom edge
    gbox("ribbon", (-0.02, 0.018, 0.128), (0.016, 0.004, 0.032), "r1-lead-red")


def build_chronicle_stack():
    """Folded stack of 5 staggered Halden Chronicle broadsheets tied with crossed hemp twine."""
    offsets = (
        (0.000, 0.000, 0.0),
        (0.008, -0.006, 2.0),
        (-0.006, 0.007, -1.5),
        (0.005, 0.003, 1.0),
        (0.000, 0.000, 0.0),
    )
    for i, (ox, oz, deg) in enumerate(offsets):
        y = 0.010 + i * 0.020
        mat = "r1-news" if i % 2 == 0 else "r1-news-alt"
        sheet = gbox(f"paper_{i}", (ox, y, oz), (0.35, 0.018, 0.27), mat)
        if deg != 0:
            sheet.rotation_euler = (0, 0, math.radians(deg))
    # Printed masthead bar, headline lines & photo block on top sheet
    gbox("masthead",    (0.0, 0.100, -0.088), (0.31, 0.004, 0.040), "r1-ink")
    gbox("rule_top",    (0.0, 0.100, -0.056), (0.31, 0.003, 0.006), "r1-ink")
    gbox("headline",    (-0.05, 0.100, -0.022), (0.20, 0.003, 0.024), "r1-ink")
    gbox("photo_box",   (0.095, 0.100, 0.025), (0.11, 0.004, 0.095), "r1-iron")
    for k_i, lz in enumerate((0.012, 0.036, 0.060, 0.084)):
        gbox(f"col_{k_i}", (-0.065, 0.100, lz), (0.165, 0.002, 0.010), "r1-news-alt")
    # Crossed hemp twine bundle
    gbox("twine_x", (0.0, 0.052, 0.0), (0.358, 0.104, 0.010), "r1-twine")
    gbox("twine_z", (0.0, 0.052, 0.0), (0.010, 0.104, 0.278), "r1-twine")
    gbox("twine_knot", (0.0, 0.106, 0.0), (0.028, 0.010, 0.028), "r1-twine")


def build_road_atlas():
    """1983 Valley & Coast Road Atlas with teal/cream cover, yellow highway graphic, compass & spiral spine."""
    gbox("back",  (0.0, 0.004, 0.0), (0.30, 0.008, 0.22), "r1-atlas-teal")
    gbox("pages", (0.006, 0.014, 0.0), (0.284, 0.014, 0.212), "r1-pages")
    gbox("front", (0.0, 0.024, 0.0), (0.30, 0.008, 0.22), "r1-atlas-teal")
    # Cream banner inset & yellow highway route graphic
    gbox("banner", (0.01, 0.029, -0.056), (0.24, 0.003, 0.064), "r1-atlas-cream")
    gbox("title_bar", (0.01, 0.031, -0.056), (0.18, 0.002, 0.018), "r1-ink")
    k.beam("road_a", G(-0.09, 0.031, 0.07), G(0.01, 0.031, 0.02), 0.009, M("r1-atlas-road"), round_=True)
    k.beam("road_b", G(0.01, 0.031, 0.02), G(0.11, 0.031, 0.05), 0.009, M("r1-atlas-road"), round_=True)
    # Compass rose on lower-right cover
    gcyl("compass_rim", (0.09, 0.028, 0.07), 0.022, 0.004, "r1-atlas-cream", sides=12)
    gcyl("compass_pin", (0.09, 0.031, 0.07), 0.008, 0.004, "r1-lead-red", sides=8)
    # Dark wire spiral spine on -X edge
    for i in range(9):
        sz = -0.09 + i * 0.0225
        gbox(f"ring_{i}", (-0.151, 0.014, sz), (0.014, 0.028, 0.006), "r1-iron")


def build_tdr_meter():
    """Rugged yellow-and-charcoal 1980s TDR Pulse Reflectometer with glowing green CRT trace, brass dial & clip leads."""
    # Rubberised yellow outer bumper shell + dark recessed faceplate
    gbox("shell", (0.0, 0.068, 0.0), (0.24, 0.136, 0.17), "r1-tdr-yellow")
    gbox("face",  (0.0, 0.068, 0.080), (0.205, 0.106, 0.018), "r1-tdr-body")
    # Recessed green phosphor CRT scope window on left
    gbox("crt_bezel", (-0.042, 0.074, 0.089), (0.104, 0.076, 0.012), "r1-tdr-bezel")
    gbox("crt_glass", (-0.042, 0.074, 0.093), (0.088, 0.060, 0.006), "r1-tdr-crt")
    # Rotary brass range dial + toggle switch on right
    k.cylinder("range_dial", G(0.056, 0.080, 0.094), 0.024, 0.018, M("r1-brass"), axis="Y", sides=14)
    gbox("dial_ptr", (0.056, 0.088, 0.104), (0.006, 0.020, 0.008), "r1-ink")
    gbox("pwr_btn",  (0.056, 0.038, 0.092), (0.022, 0.016, 0.014), "r1-lead-red")
    # Top carry handle arch
    gbox("handle_l", (-0.075, 0.146, 0.0), (0.018, 0.028, 0.024), "r1-iron")
    gbox("handle_r", (0.075, 0.146, 0.0), (0.018, 0.028, 0.024), "r1-iron")
    gbox("handle_bar", (0.0, 0.160, 0.0), (0.168, 0.016, 0.026), "r1-tdr-body")
    # Coiled red & black test leads tucked on right flank
    k.beam("lead_red", G(0.125, 0.050, 0.03), G(0.138, 0.022, -0.05), 0.006, M("r1-lead-red"), round_=True)
    k.beam("lead_blk", G(0.125, 0.072, 0.04), G(0.138, 0.036, -0.03), 0.006, M("r1-iron"), round_=True)
    # Four rubber feet
    for fx in (-0.095, 0.095):
        for fz in (-0.06, 0.06):
            gbox(f"foot_{fx:+.2f}_{fz:+.2f}", (fx, 0.005, fz), (0.026, 0.010, 0.026), "r1-iron")


def build_wall_clock():
    """Round cream bakelite & walnut/brass wall clock facing +Z (hands remain code-driven in WallClock.cs)."""
    # Outer dark walnut case (back at z=-0.020, rim out to z=+0.038)
    k.cylinder("case", G(0, 0, 0.008), 0.180, 0.052, M("r1-walnut"), axis="Y", sides=24)
    # Brass inner bezel ring
    k.cylinder("bezel", G(0, 0, 0.032), 0.168, 0.016, M("r1-brass"), axis="Y", sides=24)
    # Cream enamel dial face sitting right at z = 0.042 (code hands sit at 0.050 / 0.054)
    k.cylinder("dial", G(0, 0, 0.039), 0.156, 0.006, M("r1-dial"), axis="Y", sides=24)
    # 12 crisp embossed dark hour ticks
    for i in range(12):
        ang = i * (2 * math.pi / 12)
        ln = 0.030 if i % 3 == 0 else 0.016
        wd = 0.011 if i % 3 == 0 else 0.006
        r = 0.142 - ln * 0.5
        tx, ty = math.sin(ang) * r, math.cos(ang) * r
        tick = gbox(f"tick_{i}", (tx, ty, 0.044), (wd, ln, 0.004), "r1-ink")
        tick.rotation_euler = (0, ang, 0)
    # Decorative brass finial ring at top
    gbox("hanger", (0.0, 0.190, 0.005), (0.026, 0.024, 0.014), "r1-brass")


def build_sw_bell():
    """Cast-iron yoke & twin spun-brass magneto switchboard bell gongs facing +Z."""
    gbox("backplate", (0.0, 0.005, -0.016), (0.11, 0.055, 0.016), "r1-iron")
    gbox("yoke",      (0.0, 0.020, 0.002), (0.095, 0.020, 0.024), "r1-iron")
    # Twin spun-brass bell gongs
    for sx in (-0.029, 0.029):
        k.cylinder(f"gong_{sx:+.3f}", G(sx, 0.026, 0.022), 0.025, 0.026, M("r1-brass"), axis="Y", sides=14)
        k.cylinder(f"nut_{sx:+.3f}",  G(sx, 0.026, 0.037), 0.006, 0.006, M("r1-brass-dk"), axis="Y", sides=8)
    # Central striker rod & brass hammer ball
    k.beam("striker_rod", G(0.0, 0.010, 0.018), G(0.0, 0.046, 0.028), 0.004, M("r1-iron"), round_=True)
    k.cylinder("hammer", G(0.0, 0.048, 0.028), 0.009, 0.012, M("r1-brass-dk"), axis="Y", sides=10)


def build_keepsake_shelf():
    """Wide oak wall shelf (1.16 m) with raised front trim lip, beadboard back strip & 3 brass L-brackets.
    Back sits against z = 0, top plank surface sits at y = 0.015 (matching Quests.cs keepsake placements)."""
    gbox("plank", (0.0, 0.0, 0.11), (1.16, 0.030, 0.22), "r1-oak")
    gbox("front_lip", (0.0, 0.016, 0.214), (1.16, 0.018, 0.012), "r1-oak-dk")
    gbox("back_strip", (0.0, 0.042, 0.008), (1.16, 0.072, 0.016), "r1-oak-dk")
    for bx in (-0.44, 0.0, 0.44):
        gbox(f"br_v_{bx:+.2f}", (bx, -0.068, 0.012), (0.028, 0.115, 0.018), "r1-brass-dk")
        gbox(f"br_h_{bx:+.2f}", (bx, -0.020, 0.095), (0.028, 0.018, 0.165), "r1-brass-dk")
        k.beam(f"br_d_{bx:+.2f}", G(bx, -0.115, 0.018), G(bx, -0.024, 0.165), 0.008, M("r1-brass"), round_=False)


def build_road_sign():
    """Cast-iron charcoal post with fluted base, finial cap & framed cream signboard facing +Z."""
    # Ground plinth collar & fluted lower post
    gcyl("plinth", (0.0, 0.0, 0.0), 0.11, 0.16, "r1-iron", sides=10)
    gcyl("collar", (0.0, 0.16, 0.0), 0.075, 0.08, "r1-iron", sides=10)
    gcyl("post",   (0.0, 0.20, 0.0), 0.048, 2.08, "r1-iron", sides=10)
    gcyl("finial", (0.0, 2.28, 0.0), 0.062, 0.08, "r1-brass-dk", sides=10)
    # Framed signboard mounted at y = 1.90 m, cream face at z = +0.056
    gbox("board_frame", (0.0, 1.90, 0.028), (1.36, 0.72, 0.056), "r1-iron")
    gbox("board_face",  (0.0, 1.90, 0.050), (1.26, 0.62, 0.020), "r1-sign-cream")
    # Decorative corner rivets
    for rx in (-0.59, 0.59):
        for ry in (1.63, 2.17):
            gbox(f"riv_{rx:+.2f}_{ry:.2f}", (rx, ry, 0.060), (0.022, 0.022, 0.008), "r1-brass-dk")


PROPS = {
    "room.ledger-book":    (build_ledger_book,    "Founder's Bank & Credit Ledger", "Dark-green cloth-bound bank ledger with brass corner guards, spine ribs and resting fountain pen.", "bottom centre; front +Z", False),
    "room.chronicle-stack":(build_chronicle_stack,"The Halden Chronicle stack", "Folded stack of five local broadsheets with ink masthead, photo block and crossed twine.", "bottom centre; front +Z", False),
    "room.road-atlas":     (build_road_atlas,     "1983 Valley & Coast Road Atlas", "Teal and cream spiral-bound road atlas with yellow highway graphic and compass rose.", "bottom centre; front +Z", False),
    "prop.tdr-meter":      (build_tdr_meter,      "TDR Pulse Reflectometer", "Rugged yellow 1980s cable fault TDR meter with glowing green CRT scope, brass dial and clip leads.", "bottom centre; front +Z", False),
    "room.wall-clock":     (build_wall_clock,     "Walnut & brass wall clock", "Round cream enamel bakelite clock case with brass bezel and 12 embossed hour ticks (hands code-driven).", "centre back; face +Z", False),
    "sw.bell":             (build_sw_bell,        "Switchboard magneto bell", "Twin spun-brass trembler bell gongs on a cast-iron yoke with central striker hammer.", "back centre; front +Z", False),
    "room.keepsake-shelf": (build_keepsake_shelf, "Oak keepsake shelf", "Wide 1.16 m oak shelf with raised front trim lip, beadboard back strip and three brass L-brackets.", "back centre against wall; front +Z", False),
    "road.sign":           (build_road_sign,      "Cast-iron direction signboard", "Charcoal fluted post with brass finial cap and framed cream signboard panel for village fingerposts.", "ground centre; front +Z", False),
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
    print(f"RICH1 OK {len(results)} props")
