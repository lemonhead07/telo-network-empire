"""RICH4 (6 Core Act 0 Stand-In Prop Replacements) Blender props.

    blender -b --factory-startup --python tools/models/rich4.py -- all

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
    "r4-walnut":     (0.32, 0.20, 0.11),
    "r4-oak":        (0.56, 0.39, 0.23),
    "r4-oak-dk":     (0.42, 0.27, 0.15),
    "r4-cork":       (0.76, 0.59, 0.39),
    "r4-cork-trim":  (0.66, 0.49, 0.31),
    "r4-brass":      (0.86, 0.69, 0.28),
    "r4-steel":      (0.70, 0.73, 0.76),
    "r4-chrome":     (0.86, 0.88, 0.90),
    "r4-iron":       (0.20, 0.22, 0.24),
    "r4-rubber":     (0.10, 0.10, 0.11),
    "r4-burgundy":   (0.52, 0.11, 0.10),
    "r4-burg-dk":    (0.38, 0.08, 0.07),
    "r4-dial-cream": (0.94, 0.91, 0.82),
    "r4-paper":      (0.96, 0.94, 0.87),
    "r4-masonite":   (0.46, 0.30, 0.17),
    "r4-trike-red":  (0.82, 0.15, 0.12),
    "r4-trike-yel":  (0.92, 0.74, 0.18),
    "r4-pin-red":    (0.84, 0.10, 0.08),
})


def build_job_spike():
    """Turned walnut desk job-spike with brass rim collar & polished steel spindle (JobSpike sheets pierce at y=0.024..0.18)."""
    gcyl("foot",   (0, 0.0, 0),    0.056, 0.005, "r4-rubber", sides=14)
    gcyl("base_a", (0, 0.005, 0),  0.052, 0.011, "r4-walnut", sides=14)
    gcyl("base_b", (0, 0.016, 0),  0.044, 0.006, "r4-walnut", sides=14)
    gcyl("collar", (0, 0.022, 0),  0.016, 0.006, "r4-brass",  sides=12)
    gcyl("nut",    (0, 0.028, 0),  0.009, 0.005, "r4-brass",  sides=8)
    k.cone("needle", G(0, 0.108, 0), 0.0038, 0.0008, 0.152, M("r4-steel"), sides=8)


def build_telephone():
    """Classic 1980s burgundy rotary desk telephone (~0.22x0.14x0.22 m, resting around y=-0.05 to match InstallSite stand-in)."""
    # Felt base & stepped bakelite body
    gbox("base",    (0, -0.044, 0.0),   (0.205, 0.014, 0.215), "r4-rubber")
    gbox("body",    (0, -0.010, -0.005),(0.196, 0.056, 0.198), "r4-burgundy")
    slope = gbox("slope", (0, 0.018, 0.050), (0.188, 0.042, 0.118), "r4-burgundy")
    slope.rotation_euler = (math.radians(22), 0, 0)
    # Rotary dial wheel & cream number card lying flush on the 22 deg sloped front face (+Z/+Y)
    dial_back = gcyl("dial_back", (0, 0.041, 0.056), 0.048, 0.010, "r4-brass", sides=18)
    dial_back.rotation_euler = (math.radians(22), 0, 0)
    dial_face = gcyl("dial_face", (0, 0.045, 0.058), 0.040, 0.008, "r4-dial-cream", sides=18)
    dial_face.rotation_euler = (math.radians(22), 0, 0)
    dial_hub = gcyl("dial_hub", (0, 0.049, 0.060), 0.015, 0.008, "r4-burg-dk", sides=12)
    dial_hub.rotation_euler = (math.radians(22), 0, 0)
    # Rear cradle tower & twin chrome plunger switches
    gbox("cradle", (0, 0.030, -0.046), (0.156, 0.044, 0.088), "r4-burg-dk")
    for sx in (-0.052, 0.052):
        gbox(f"prong_{sx:+.2f}", (sx, 0.058, -0.046), (0.018, 0.022, 0.052), "r4-burgundy")
        gcyl(f"pin_{sx:+.2f}",   (sx, 0.052, -0.018), 0.007, 0.014, "r4-chrome", sides=8)
    # Contoured handset resting horizontally across the cradle
    gbox("hs_bar", (0, 0.076, -0.046), (0.168, 0.028, 0.034), "r4-burgundy")
    for sx in (-0.092, 0.092):
        gbox(f"hs_end_{sx:+.2f}", (sx, 0.068, -0.046), (0.054, 0.044, 0.060), "r4-burg-dk")
        k.cylinder(f"hs_cup_{sx:+.2f}", G(sx, 0.048, -0.046), 0.026, 0.014, M("r4-iron"), axis="Z", sides=12)
    # Coiled black cord tail looping down the left rear side
    k.beam("cord_a", G(-0.096, 0.048, -0.062), G(-0.112, -0.020, -0.078), 0.009, M("r4-rubber"), round_=True)
    k.beam("cord_b", G(-0.112, -0.020, -0.078), G(-0.078, -0.038, -0.098), 0.009, M("r4-rubber"), round_=True)


def build_job_sheet():
    """Hanging oak-masonite clipboard 0.30x0.40x0.03; writable paper face faces -Z (z=-0.02) for InstallSite."""
    gbox("board", (0, 0, 0.002), (0.304, 0.404, 0.018), "r4-masonite")
    # Thin brass corner protectors at bottom corners
    for sx in (-0.140, 0.140):
        gbox(f"corner_{sx:+.2f}", (sx, -0.190, -0.006), (0.026, 0.026, 0.006), "r4-brass")
    # Crisp cream paper sheet on the -Z face (clean surface for _sheetText / _signedStars)
    gbox("paper", (0, -0.020, -0.016), (0.264, 0.336, 0.008), "r4-paper")
    # Steel spring bulldog clip at top edge on -Z side
    gbox("clip_base",   (0, 0.168, -0.016), (0.118, 0.046, 0.014), "r4-steel")
    gbox("clip_jaw",    (0, 0.148, -0.024), (0.106, 0.020, 0.008), "r4-chrome")
    gbox("clip_wire_l", (-0.034, 0.184, -0.020), (0.008, 0.032, 0.008), "r4-steel")
    gbox("clip_wire_r", (0.034,  0.184, -0.020), (0.008, 0.032, 0.008), "r4-steel")
    k.cylinder("clip_ring", G(0, 0.200, -0.008), 0.018, 0.008, M("r4-chrome"), axis="Y", sides=10)
    # Tucked carpenter pencil beside the top-right edge
    gcyl("pencil", (0.148, -0.040, -0.010), 0.006, 0.160, "r4-trike-yel", sides=6)


def build_ticket_rail():
    """Wall-mounted framed oak job ticket rail 1.36x1.0x0.03; face toward +Z (slips sit at z=0.03, header at y=0.44)."""
    # Cork panel backing
    gbox("cork", (0, 0, -0.002), (1.30, 0.94, 0.024), "r4-cork")
    # Bevelled oak frame around perimeter
    gbox("frame_t", (0, 0.485, 0.004),  (1.38, 0.042, 0.036), "r4-oak-dk")
    gbox("frame_b", (0, -0.485, 0.004), (1.38, 0.042, 0.036), "r4-oak-dk")
    gbox("frame_l", (-0.675, 0, 0.004), (0.042, 0.94, 0.036), "r4-oak-dk")
    gbox("frame_r", (0.675, 0, 0.004),  (0.042, 0.94, 0.036), "r4-oak-dk")
    # Brass corner reinforcement brackets
    for sx in (-0.665, 0.665):
        for sy in (-0.475, 0.475):
            gbox(f"br_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.021), (0.056, 0.056, 0.006), "r4-brass")
    # Cream header strip behind "JOB TICKETS" label at y=0.44, z=0.02
    gbox("header_strip", (0, 0.435, 0.012), (0.48, 0.064, 0.006), "r4-dial-cream")
    # Brushed steel ticket clip rail above each row (behind z=0.026 so slips sit cleanly forward)
    gbox("rail_top", (0, 0.358, 0.016), (1.26, 0.026, 0.018), "r4-steel")
    for ry in (0.148, -0.062, -0.272):
        gbox(f"wire_{ry:+.2f}", (0, ry, 0.013), (1.24, 0.008, 0.008), "r4-brass")


def build_cork_wall():
    """Framed cork Memory Wall 2.30x1.36x0.022; bottom-centre pivot on wall line, flat face at z=0.022 toward +Z."""
    W, H, CORK = 2.30, 1.36, 0.022
    # Main corkboard panel (front plane precisely at z = CORK = 0.022)
    gbox("cork", (0, H / 2, CORK / 2), (W, H, CORK), "r4-cork")
    # Subtle horizontal cork seam trims recessed slightly on the edge
    gbox("frame_t", (0, H + 0.020, CORK / 2 + 0.006), (W + 0.08, 0.040, CORK + 0.014), "r4-oak-dk")
    gbox("frame_b", (0, -0.020, CORK / 2 + 0.006),    (W + 0.08, 0.040, CORK + 0.014), "r4-oak-dk")
    gbox("frame_l", (-W / 2 - 0.020, H / 2, CORK / 2 + 0.006), (0.040, H + 0.04, CORK + 0.014), "r4-oak-dk")
    gbox("frame_r", (W / 2 + 0.020, H / 2, CORK / 2 + 0.006),  (0.040, H + 0.04, CORK + 0.014), "r4-oak-dk")
    # Brass corner reinforcement plates
    for sx in (-W / 2 - 0.016, W / 2 + 0.016):
        for sy in (-0.016, H + 0.016):
            gbox(f"cb_{sx:+.2f}_{sy:+.2f}", (sx, sy, CORK + 0.012), (0.064, 0.064, 0.006), "r4-brass")
    # Slim lower chalk/pin tray below the cards (clear of card area y>0.05)
    gbox("tray", (0, -0.024, CORK + 0.036), (1.42, 0.022, 0.048), "r4-oak")
    gbox("tray_lip", (0, -0.010, CORK + 0.056), (1.42, 0.018, 0.010), "r4-oak-dk")
    # A few spare pins sitting in the tray
    for px, col in ((-0.42, "r4-pin-red"), (-0.36, "r4-brass"), (0.48, "r4-pin-red")):
        gcyl(f"pin_{px:+.2f}", (px, -0.012, CORK + 0.038), 0.007, 0.012, col, sides=8)


def build_trike():
    """Child's classic red tubular-steel tricycle parked by the front step (y=0 ground, front wheel at z=+0.30)."""
    # Front wheel (r=0.15 at z=0.30) + rear wheels (r=0.10 at x=+-0.20, z=-0.20)
    k.cylinder("wheel_f", G(0, 0.15, 0.30), 0.150, 0.044, M("r4-rubber"), axis="X", sides=16)
    k.cylinder("hub_f",   G(0, 0.15, 0.30), 0.088, 0.048, M("r4-chrome"), axis="X", sides=12)
    k.cylinder("axle_f",  G(0, 0.15, 0.30), 0.016, 0.180, M("r4-steel"),  axis="X", sides=8)
    for sx in (-0.11, 0.11):
        gbox(f"pedal_{sx:+.2f}", (sx, 0.15, 0.30), (0.042, 0.016, 0.030), "r4-rubber")

    for sx in (-0.20, 0.20):
        k.cylinder(f"wheel_r_{sx:+.2f}", G(sx, 0.10, -0.20), 0.100, 0.038, M("r4-rubber"), axis="X", sides=14)
        k.cylinder(f"hub_r_{sx:+.2f}",   G(sx, 0.10, -0.20), 0.056, 0.042, M("r4-chrome"), axis="X", sides=10)
    # Rear axle & yellow rear step deck
    k.beam("axle_r", G(-0.22, 0.10, -0.20), G(0.22, 0.10, -0.20), 0.014, M("r4-trike-red"), round_=True)
    gbox("step_plate", (0, 0.125, -0.20), (0.30, 0.018, 0.12), "r4-trike-yel")

    # Tubular red frame spine + rear diagonal stays + front fork
    k.beam("fork_l", G(-0.038, 0.15, 0.30), G(-0.022, 0.36, 0.27), 0.013, M("r4-trike-red"), round_=True)
    k.beam("fork_r", G(0.038,  0.15, 0.30), G(0.022,  0.36, 0.27), 0.013, M("r4-trike-red"), round_=True)
    k.beam("stem",   G(0, 0.35, 0.27), G(0, 0.60, 0.24), 0.016, M("r4-chrome"), round_=True)
    k.beam("spine",  G(0, 0.37, 0.26), G(0, 0.24, -0.14), 0.020, M("r4-trike-red"), round_=True)
    k.beam("stay_l", G(0, 0.24, -0.14), G(-0.14, 0.11, -0.20), 0.013, M("r4-trike-red"), round_=True)
    k.beam("stay_r", G(0, 0.24, -0.14), G(0.14,  0.11, -0.20), 0.013, M("r4-trike-red"), round_=True)
    # Seat post & black quilted saddle
    k.beam("seat_post", G(0, 0.28, -0.02), G(0, 0.42, 0.03), 0.015, M("r4-chrome"), round_=True)
    gbox("saddle", (0, 0.435, 0.03), (0.16, 0.044, 0.18), "r4-rubber")
    # Swept chrome handlebars, rubber grips & brass bell
    k.beam("hbar", G(-0.17, 0.60, 0.23), G(0.17, 0.60, 0.23), 0.012, M("r4-chrome"), round_=True)
    for sx in (-0.18, 0.18):
        k.cylinder(f"grip_{sx:+.2f}", G(sx, 0.60, 0.23), 0.018, 0.068, M("r4-rubber"), axis="X", sides=10)
    gcyl("bell", (0.08, 0.614, 0.23), 0.018, 0.018, "r4-brass", sides=10)


PROPS = {
    "room.job-spike":    (build_job_spike,    "Turned walnut job spike",         "Stepped walnut saucer base with brass collar and tapered steel spike needle for signed job sheets.", "bottom centre; spike vertical", False),
    "install.telephone": (build_telephone,    "Burgundy rotary desk telephone",  "Classic 1980s burgundy bakelite rotary phone with cream dial, brass ring, chrome cradle pins and coiled cord.", "centre; front +Z", False),
    "install.job-sheet": (build_job_sheet,    "Masonite job-sheet clipboard",    "Oak-masonite clipboard with cream paper, steel bulldog clip, brass corner guards and carpenter pencil.", "centre; paper faces -Z", False),
    "room.ticket-rail":  (build_ticket_rail,  "Framed oak job ticket rail",      "Oak-framed cork board with brushed steel top rail, brass divider wires and corner brackets for 8 slips.", "centre; front +Z", False),
    "room.cork-wall":    (build_cork_wall,    "Framed Memory Wall corkboard",    "2.3 m oak-framed corkboard with brass corners, lower spare-pin tray and flat pinning surface at z=0.022.", "bottom centre; face +Z", False),
    "house.trike":       (build_trike,        "Red child's tricycle",            "Classic painted tubular-steel tricycle with chrome hubs, rubber grips, brass bell and yellow step deck.", "ground centre; front +Z", False),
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
    print(f"RICH4 OK {len(results)} props")
