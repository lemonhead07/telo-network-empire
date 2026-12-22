"""RICH2 (Living Town Stories, Crew Morale & World Polish Pack) low-poly Blender props.

    blender -b --factory-startup --python tools/models/rich2.py -- all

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
    "r2-mahogany":     (0.32, 0.16, 0.10),
    "r2-mahogany-dk":  (0.20, 0.10, 0.06),
    "r2-brass":        (0.86, 0.69, 0.27),
    "r2-brass-dk":     (0.58, 0.44, 0.16),
    "r2-tape":         (0.24, 0.16, 0.11),
    "r2-vu-green":     (0.22, 0.80, 0.42),
    "r2-iron":         (0.18, 0.20, 0.22),
    "r2-cabinet":      (0.52, 0.54, 0.52),
    "r2-cabinet-dk":   (0.34, 0.36, 0.35),
    "r2-post":         (0.42, 0.30, 0.19),
    "r2-wire-red":     (0.76, 0.18, 0.16),
    "r2-wire-blue":    (0.18, 0.38, 0.72),
    "r2-bakelite":     (0.16, 0.14, 0.13),
    "r2-ply":          (0.68, 0.55, 0.36),
    "r2-ply-dk":       (0.46, 0.35, 0.22),
    "r2-tin":          (0.62, 0.64, 0.66),
    "r2-modem-dark":   (0.22, 0.24, 0.26),
    "r2-modem-silver": (0.76, 0.78, 0.80),
    "r2-ivory":        (0.92, 0.89, 0.80),
    "r2-plinth":       (0.55, 0.54, 0.51),
})


def build_speaking_clock():
    """1980s mahogany-and-brass Speaking Clock tape-loop console (The Speaking Clock)."""
    gbox("plinth", (0, 0.05, 0), (0.86, 0.10, 0.52), "r2-plinth")
    gbox("cab",    (0, 0.62, 0), (0.78, 1.04, 0.46), "r2-mahogany")
    gbox("crown",  (0, 1.18, 0), (0.84, 0.08, 0.52), "r2-mahogany-dk")
    gbox("panel",  (0, 0.74, 0.232), (0.66, 0.64, 0.02), "r2-iron")
    # Recessed green VU meter & clock plate
    gbox("vu_bezel", (0, 0.96, 0.246), (0.28, 0.10, 0.016), "r2-brass-dk")
    gbox("vu_glass", (0, 0.96, 0.252), (0.24, 0.07, 0.008), "r2-vu-green")
    gbox("label",    (0, 0.50, 0.244), (0.36, 0.08, 0.010), "r2-brass")
    # Twin brass reel spindles
    for rx in (-0.18, 0.18):
        k.cylinder(f"spindle_{rx:+.2f}", G(rx, 0.74, 0.245), 0.115, 0.026, M("r2-iron"), axis="Y", sides=16)
        k.cylinder(f"hub_{rx:+.2f}",     G(rx, 0.74, 0.264), 0.032, 0.020, M("r2-brass"), axis="Y", sides=10)
    # Step 0->1 swap: tangled brown tape loops spilling across the front
    for i, (ax, ay, bx, by) in enumerate((
        (-0.22, 0.68, -0.05, 0.46), (-0.05, 0.46, 0.14, 0.58),
        (0.14, 0.58, 0.24, 0.40), (-0.14, 0.62, 0.22, 0.66),
    )):
        k.beam(f"hidden-after-0-tape_{i}", G(ax, ay, 0.268), G(bx, by, 0.278), 0.014, M("r2-tape"), round_=False)
    # Step 1->2 swap: gleaming gold master reel & brass chime bell perched on crown
    k.cylinder("shown-after-1-gold_reel", G(-0.18, 0.74, 0.266), 0.102, 0.022, M("r2-brass"), axis="Y", sides=16)
    gcyl("shown-after-1-bell_base", (0.22, 1.22, 0.06), 0.055, 0.03, "r2-mahogany-dk", sides=12)
    gcyl("shown-after-1-bell_dome", (0.22, 1.25, 0.06), 0.062, 0.08, "r2-brass", sides=14)
    gcyl("shown-after-1-bell_knob", (0.22, 1.33, 0.06), 0.016, 0.03, "r2-brass-dk", sides=8)
    for name, at in (
        ("wp-s0-01-check", (0.0, 0.96, 0.30)),
        ("wp-s1-01-cut",   (-0.08, 0.60, 0.32)),
        ("wp-s2-01-place", (-0.18, 0.74, 0.32)),
        ("wp-s2-02-screw", (0.22, 1.24, 0.18)),
        ("wp-s3-01-check", (0.0, 0.96, 0.30)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_brass_bell():
    """Keepsake: miniature spun-brass speaking-clock chime bell on turned walnut plinth."""
    gcyl("plinth", (0, 0.000, 0), 0.044, 0.026, "r2-mahogany-dk", sides=14)
    gcyl("stem",   (0, 0.026, 0), 0.012, 0.018, "r2-brass-dk", sides=10)
    gcyl("dome_lo",(0, 0.044, 0), 0.038, 0.034, "r2-brass", sides=16)
    gcyl("dome_hi",(0, 0.078, 0), 0.028, 0.024, "r2-brass", sides=14)
    gcyl("finial", (0, 0.102, 0), 0.010, 0.018, "r2-brass-dk", sides=10)


def build_pair_feud_box():
    """Timber post & grey pair-gain cabinet with knotted DIY wires -> tidy dual-drop conduit (The Twins on One Pair)."""
    gbox("post",    (0.0, 0.78, -0.06), (0.16, 1.56, 0.16), "r2-post")
    gbox("cab",     (0.0, 0.98, 0.06),  (0.68, 0.78, 0.30), "r2-cabinet")
    gbox("cap",     (0.0, 1.39, 0.06),  (0.74, 0.06, 0.36), "r2-cabinet-dk")
    gbox("recess",  (0.0, 0.96, 0.214), (0.56, 0.62, 0.014), "r2-cabinet-dk")
    gbox("plate",   (0.0, 1.24, 0.222), (0.30, 0.07, 0.010), "r2-ivory")
    # Terminal strips inside
    for tx in (-0.16, 0.16):
        gbox(f"strip_{tx:+.2f}", (tx, 0.94, 0.222), (0.10, 0.42, 0.022), "r2-ivory")
    # Step 0->1 swap: chaotic knotted red/blue DIY splice wires
    for i, (ax, ay, bx, by, mat) in enumerate((
        (-0.18, 1.06, 0.19, 0.86, "r2-wire-red"),
        (-0.15, 0.82, 0.18, 1.08, "r2-wire-blue"),
        (-0.24, 0.94, 0.22, 0.98, "r2-wire-red"),
        (-0.10, 0.72, 0.12, 1.12, "r2-wire-blue"),
    )):
        k.beam(f"hidden-after-0-knot_{i}", G(ax, ay, 0.248), G(bx, by, 0.262), 0.014, M(mat), round_=True)
    # Step 1->2 swap: clean black dual conduit drops + twin brass tag plates
    for sx in (-0.16, 0.16):
        k.beam(f"shown-after-1-drop_{sx:+.2f}", G(sx, 0.12, 0.16), G(sx, 0.74, 0.22), 0.022, M("r2-iron"), round_=True)
        gbox(f"shown-after-1-tag_{sx:+.2f}", (sx, 0.80, 0.236), (0.11, 0.055, 0.012), "r2-brass")
    for name, at in (
        ("wp-s0-01-check", (0.0, 0.98, 0.28)),
        ("wp-s1-01-cut",   (0.0, 0.92, 0.30)),
        ("wp-s2-01-tape",  (-0.16, 0.78, 0.26)),
        ("wp-s2-02-screw", (0.16, 0.78, 0.26)),
        ("wp-s3-01-check", (0.0, 1.06, 0.28)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_split_plug():
    """Keepsake: vintage bakelite twin-jack Y-splitter mounted on a small brass keepsake plaque."""
    gbox("plaque",  (0, 0.008, 0), (0.105, 0.016, 0.075), "r2-brass")
    gbox("stem",    (0, 0.036, 0), (0.038, 0.044, 0.028), "r2-bakelite")
    gbox("arm_l",   (-0.024, 0.068, 0), (0.028, 0.036, 0.028), "r2-bakelite")
    gbox("arm_r",   (0.024,  0.068, 0), (0.028, 0.036, 0.028), "r2-bakelite")
    gbox("jack_l",  (-0.024, 0.088, 0), (0.016, 0.006, 0.016), "r2-iron")
    gbox("jack_r",  (0.024,  0.088, 0), (0.016, 0.006, 0.016), "r2-iron")


def build_cord_shelf():
    """Switchboard cord shelf matching SwitchboardStation.cs (0.60×0.12 m ply plank + valance + 6 brass grommets)."""
    gbox("plank",   (0, 0.000, 0.0), (0.60, 0.025, 0.12), "r2-ply")
    gbox("valance", (0, -0.050, -0.055), (0.60, 0.080, 0.014), "r2-ply-dk")
    gbox("lip",     (0, 0.006, 0.058), (0.60, 0.018, 0.008), "r2-brass-dk")
    for i in range(6):
        gx = -0.225 + i * 0.090
        gcyl(f"grom_{i}", (gx, 0.011, 0.01), 0.016, 0.008, "r2-brass", sides=10)


def build_tea_chest():
    """Birch-plywood British tea chest with riveted sheet-tin corner bands (centred at origin matching GameRoot.cs)."""
    gbox("body", (0, 0, 0), (0.36, 0.50, 0.66), "r2-ply")
    for sy in (-0.23, 0.23):
        gbox(f"rim_y_{sy:+.2f}", (0, sy, 0), (0.372, 0.042, 0.672), "r2-tin")
    for sz in (-0.31, 0.31):
        gbox(f"rim_z_{sz:+.2f}", (0, 0, sz), (0.372, 0.504, 0.040), "r2-tin")
    gbox("stencil", (0, 0.04, 0.332), (0.24, 0.12, 0.006), "r2-ply-dk")


def build_broadband_modem():
    """Early-2000s charcoal & silver ADSL router with glowing green LEDs & angled rear aerial."""
    gbox("base",  (0, 0.014, 0), (0.24, 0.028, 0.16), "r2-modem-dark")
    gbox("shell", (0, 0.036, 0), (0.22, 0.024, 0.14), "r2-modem-silver")
    gbox("strip", (0, 0.028, 0.081), (0.20, 0.018, 0.008), "r2-iron")
    for i in range(4):
        gbox(f"led_{i}", (-0.06 + i * 0.034, 0.030, 0.086), (0.014, 0.008, 0.006), "r2-vu-green")
    k.beam("aerial", G(0.085, 0.040, -0.065), G(0.095, 0.190, -0.095), 0.007, M("r2-iron"), round_=True)


def build_line_filter():
    """Ivory ADSL microfilter splitter with twin phone/DSL sockets & short tail lead."""
    gbox("body",   (0, 0.016, 0), (0.082, 0.032, 0.056), "r2-ivory")
    gbox("slot_a", (-0.020, 0.016, 0.029), (0.020, 0.018, 0.006), "r2-iron")
    gbox("slot_b", (0.020,  0.016, 0.029), (0.020, 0.018, 0.006), "r2-iron")
    k.beam("tail", G(0.0, 0.016, -0.028), G(-0.015, 0.014, -0.068), 0.006, M("r2-cabinet-dk"), round_=True)


PROPS = {
    "site.speaking-clock": (build_speaking_clock, "Borough Speaking Clock console", "Mahogany-and-brass 1980s tape-loop console with VU meter, tangled tape loop and gold master reel (The Speaking Clock).", "ground centre; front +Z", False),
    "keep.brass-bell":     (build_brass_bell,     "Speaking clock brass chime bell", "The Speaking Clock's keepsake: miniature spun-brass chime bell on a turned walnut plinth.", "bottom centre; front +Z", False),
    "site.pair-feud-box":  (build_pair_feud_box,  "Kettle Cross pair-gain feud box", "Timber post and grey pair-gain cabinet with knotted DIY wires swapped to clean dual conduit (The Twins on One Pair).", "ground centre; front +Z", False),
    "keep.split-plug":     (build_split_plug,     "Bakelite twin-jack splitter", "The Twins on One Pair's keepsake: vintage Y-splitter mounted on a brass keepsake plaque.", "bottom centre; front +Z", False),
    "sw.cord-shelf":       (build_cord_shelf,     "Switchboard cord shelf", "Warm ply cord shelf with valance board, brass lip and 6 recessed brass cord-hole grommets.", "centre; front +Z", False),
    "room.tea-chest":      (build_tea_chest,      "Plywood tea chest", "Stamped birch-plywood British tea chest with riveted sheet-tin corner edgings.", "centre; front +Z", False),
    "kit.broadband-modem": (build_broadband_modem,"ADSL broadband modem", "Charcoal and silver ADSL router with glowing green status LEDs and rear aerial.", "bottom centre; front +Z", False),
    "kit.line-filter":     (build_line_filter,    "ADSL microfilter splitter", "Ivory twin-jack phone/DSL microfilter splitter with short tail lead.", "bottom centre; front +Z", False),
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
    print(f"RICH2 OK {len(results)} props")
