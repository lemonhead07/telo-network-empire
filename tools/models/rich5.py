"""RICH5 (7 Core World, Character & Room Stand-In Replacements) Blender props.

    blender -b --factory-startup --python tools/models/rich5.py -- all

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
    "r5-paper":      (0.96, 0.94, 0.87),
    "r5-parchment":  (0.97, 0.95, 0.88),
    "r5-oak":        (0.52, 0.36, 0.21),
    "r5-oak-dk":     (0.36, 0.23, 0.13),
    "r5-brass":      (0.86, 0.69, 0.28),
    "r5-green-hdr":  (0.14, 0.34, 0.21),
    "r5-red-pin":    (0.84, 0.13, 0.11),
    "r5-red-band":   (0.86, 0.17, 0.15),
    "r5-gold":       (0.96, 0.78, 0.20),
    "r5-mustard":    (0.82, 0.62, 0.24),
    "r5-berry":      (0.58, 0.27, 0.35),
    "r5-navy":       (0.20, 0.24, 0.34),
    "r5-skin":       (0.42, 0.28, 0.19),
    "r5-skin-lt":    (0.82, 0.64, 0.50),
    "r5-hair-silv":  (0.82, 0.81, 0.78),
    "r5-wool-teal":  (0.26, 0.58, 0.62),
    "r5-headset":    (0.12, 0.12, 0.14),
    "r5-tweed":      (0.44, 0.40, 0.33),
    "r5-trouser":    (0.23, 0.24, 0.28),
    "r5-bark":       (0.42, 0.33, 0.25),
    "r5-wood-snap":  (0.76, 0.63, 0.45),
    "r5-leaf-a":     (0.28, 0.44, 0.24),
    "r5-leaf-b":     (0.36, 0.52, 0.29),
    "r5-steel":      (0.68, 0.71, 0.74),
    "r5-coax":       (0.14, 0.14, 0.16),
})


def build_line_plan():
    """A0 Line Plan backing sheet (1.19x0.84, face +Z). Drawing quad sits at z=0.0034 so sheet MUST stay <= z=0.002."""
    W, H = 1.19, 0.84
    gbox("sheet", (0, 0, 0.0008), (W + 0.012, H + 0.012, 0.0018), "r5-paper")
    # Top and bottom bevelled oak hanging battens strictly outside +/- H/2
    gbox("batten_t", (0, H / 2 + 0.016, 0.008), (W + 0.06, 0.028, 0.016), "r5-oak-dk")
    gbox("batten_b", (0, -H / 2 - 0.016, 0.008), (W + 0.06, 0.028, 0.016), "r5-oak-dk")
    # Slim side oak rails outside +/- W/2
    gbox("rail_l", (-W / 2 - 0.016, 0, 0.006), (0.020, H + 0.02, 0.012), "r5-oak")
    gbox("rail_r", (W / 2 + 0.016, 0, 0.006), (0.020, H + 0.02, 0.012), "r5-oak")
    # Four brass corner thumbtacks outside drawing margins
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.cylinder(f"tack_{sx:+d}_{sy:+d}", G(sx * (W / 2 - 0.004), sy * (H / 2 - 0.004), 0.004), 0.009, 0.004, M("r5-brass"), axis="Y", sides=10)


def build_grace():
    """Grace Okafor seated at the switchboard facing -Z (chair back at +Z, bottom centre y=0)."""
    # Turned wooden kitchen chair (seat at y=0.44)
    gbox("seat", (0, 0.44, 0.02), (0.44, 0.04, 0.42), "r5-oak")
    for lx in (-0.18, 0.18):
        gcyl(f"leg_f_{lx:+.2f}", (lx, 0.0, -0.15), 0.022, 0.42, "r5-oak-dk", sides=8)
        gcyl(f"leg_b_{lx:+.2f}", (lx, 0.0, 0.19), 0.022, 0.90, "r5-oak-dk", sides=8)
    for ry in (0.64, 0.78, 0.89):
        gbox(f"slat_{ry:.2f}", (0, ry, 0.19), (0.38, 0.06, 0.024), "r5-oak")
    # Mustard seat cushion
    gbox("cushion", (0, 0.485, 0.03), (0.38, 0.055, 0.35), "r5-mustard")
    # Seated figure: navy skirt, legs & shoes
    gbox("lap", (0, 0.565, -0.09), (0.36, 0.12, 0.36), "r5-navy")
    for lx in (-0.09, 0.09):
        gcyl(f"shin_{lx:+.2f}", (lx, 0.06, -0.26), 0.052, 0.46, "r5-navy", sides=8)
        gbox(f"shoe_{lx:+.2f}", (lx, 0.04, -0.30), (0.10, 0.08, 0.18), "r5-headset")
    # Warm berry cardigan torso, collar & sleeves
    gbox("torso", (0, 0.84, 0.04), (0.36, 0.48, 0.24), "r5-berry")
    gbox("collar", (0, 1.07, -0.02), (0.16, 0.05, 0.16), "r5-paper")
    for sx in (-1, 1):
        k.beam(f"arm_{sx:+d}", G(sx * 0.21, 0.98, 0.02), G(sx * 0.16, 0.68, -0.18), 0.048, M("r5-berry"), round_=True)
        gbox(f"hand_{sx:+d}", (sx * 0.12, 0.66, -0.20), (0.06, 0.05, 0.06), "r5-skin")
    # Knitting wool skein & needles resting in her lap
    gcyl("wool", (0, 0.63, -0.20), 0.055, 0.16, "r5-wool-teal", sides=10)
    k.beam("needle_l", G(-0.14, 0.68, -0.20), G(0.08, 0.72, -0.24), 0.008, M("r5-steel"), round_=True)
    k.beam("needle_r", G(0.14, 0.68, -0.20), G(-0.08, 0.72, -0.24), 0.008, M("r5-steel"), round_=True)
    # Head, warm curls & operator headset reaching toward -Z
    gcyl("neck", (0, 1.08, 0.03), 0.045, 0.07, "r5-skin", sides=8)
    gbox("head", (0, 1.21, 0.03), (0.19, 0.22, 0.19), "r5-skin")
    gbox("hair_top", (0, 1.31, 0.05), (0.24, 0.12, 0.23), "r5-hair-silv")
    gbox("hair_back", (0, 1.22, 0.13), (0.22, 0.16, 0.08), "r5-hair-silv")
    gbox("hs_band", (0, 1.375, 0.03), (0.26, 0.020, 0.034), "r5-headset")
    gbox("hs_cup_l", (-0.115, 1.22, 0.03), (0.030, 0.080, 0.080), "r5-headset")
    k.beam("hs_boom", G(-0.115, 1.19, 0.01), G(-0.04, 1.15, -0.11), 0.010, M("r5-headset"), round_=True)
    gbox("hs_mic", (-0.04, 1.15, -0.115), (0.028, 0.028, 0.034), "r5-headset")


def build_club_member():
    """Friendly Thursday club member standing ~1.78 m tall (bottom centre y=0, face +Z)."""
    for lx in (-0.10, 0.10):
        gbox(f"shoe_{lx:+.2f}", (lx, 0.045, 0.03), (0.12, 0.09, 0.24), "r5-headset")
        gbox(f"leg_{lx:+.2f}", (lx, 0.45, 0), (0.15, 0.78, 0.18), "r5-trouser")
    # Tweed jacket, cream collar & brass buttons
    gbox("torso", (0, 1.13, 0), (0.44, 0.60, 0.25), "r5-tweed")
    gbox("collar", (0, 1.43, 0.02), (0.18, 0.05, 0.20), "r5-paper")
    for by in (1.02, 1.16, 1.30):
        gbox(f"btn_{by:.2f}", (0, by, 0.13), (0.022, 0.022, 0.010), "r5-brass")
    for sx in (-1, 1):
        gbox(f"arm_{sx:+d}", (sx * 0.28, 1.12, 0), (0.12, 0.54, 0.14), "r5-tweed")
        gbox(f"hand_{sx:+d}", (sx * 0.28, 0.82, 0.01), (0.08, 0.09, 0.09), "r5-skin-lt")
    gcyl("neck", (0, 1.44, 0), 0.05, 0.07, "r5-skin-lt", sides=8)
    gbox("head", (0, 1.59, 0), (0.22, 0.24, 0.22), "r5-skin-lt")
    gbox("hair", (0, 1.71, -0.02), (0.24, 0.09, 0.24), "r5-hair-silv")
    gbox("brim", (0, 1.70, 0.12), (0.22, 0.025, 0.08), "r5-navy")


def build_council_notice():
    """Official A4 Borough Council public notice (0.21x0.297, face +Z). Cream sheet <= z=0.0015 so labels sit clear!"""
    gbox("sheet", (0, 0, 0.0), (0.210, 0.297, 0.0024), "r5-parchment")
    gbox("hdr", (0, 0.118, 0.0014), (0.194, 0.032, 0.0012), "r5-green-hdr")
    # Decorative bottom rule and red borough wax seal (below body text)
    gbox("rule_b", (0, -0.112, 0.0014), (0.172, 0.003, 0.0008), "r5-green-hdr")
    k.cylinder("seal", G(0.072, -0.124, 0.0022), 0.015, 0.0022, M("r5-red-pin"), axis="Y", sides=12)
    # Red brass thumbtack at top centre
    k.cylinder("pin", G(0, 0.142, 0.0045), 0.008, 0.004, M("r5-red-pin"), axis="Y", sides=10)


def build_neztel_leaflet():
    """Glossy NezTel price-cut leaflet lying flat on the floor (0.15x0.21, face +Y; Label3D at y=0.0045, z=-0.065)."""
    # Bottom fanned sheet for depth
    under = gbox("under", (0.006, 0.0008, 0.005), (0.150, 0.0016, 0.210), "r5-paper")
    under.rotation_euler = (0, 0, math.radians(-5))
    # Main glossy leaflet sheet (top at y=0.0030, clear below Label3D at y=0.0045)
    gbox("sheet", (0, 0.0022, 0), (0.150, 0.0016, 0.210), "r5-parchment")
    gbox("band", (0, 0.0032, -0.065), (0.150, 0.0012, 0.076), "r5-red-band")
    # Golden starburst promo badge & subtle fold line
    star_a = gbox("star_a", (0.036, 0.0034, 0.045), (0.056, 0.0012, 0.056), "r5-gold")
    star_b = gbox("star_b", (0.036, 0.0034, 0.045), (0.056, 0.0012, 0.056), "r5-gold")
    star_b.rotation_euler = (0, 0, math.radians(45))
    gbox("crease", (0, 0.0032, 0.002), (0.148, 0.0008, 0.002), "r5-hair-silv")


def build_storm_branch():
    """Fallen eucalyptus/gum branch (~2.4 m wide, grounded at y=0) with splintered snap & olive leaf clusters."""
    k.beam("trunk_a", G(-1.18, 0.08, -0.08), G(-0.08, 0.14, 0.06), 0.068, M("r5-bark"), round_=True)
    k.beam("trunk_b", G(-0.08, 0.14, 0.06), G(1.12, 0.10, -0.04), 0.056, M("r5-bark"), round_=True)
    gbox("snap_end", (-1.18, 0.08, -0.08), (0.06, 0.09, 0.09), "r5-wood-snap")
    # Forked twigs
    k.beam("twig_1", G(0.28, 0.13, 0.03), G(0.86, 0.22, 0.42), 0.028, M("r5-bark"), round_=True)
    k.beam("twig_2", G(-0.34, 0.12, 0.02), G(-0.82, 0.21, -0.36), 0.024, M("r5-bark"), round_=True)
    k.beam("twig_3", G(0.62, 0.12, -0.01), G(1.06, 0.26, -0.32), 0.022, M("r5-bark"), round_=True)
    # Layered olive-green gum leaf clusters
    for name, at, sz, col in (
        ("leaf_1", (0.98, 0.22, 0.36), (0.48, 0.22, 0.42), "r5-leaf-a"),
        ("leaf_2", (1.14, 0.18, 0.12), (0.42, 0.20, 0.38), "r5-leaf-b"),
        ("leaf_3", (-0.82, 0.20, -0.34), (0.44, 0.20, 0.38), "r5-leaf-a"),
        ("leaf_4", (0.96, 0.26, -0.28), (0.38, 0.18, 0.34), "r5-leaf-b"),
        ("leaf_5", (0.58, 0.24, 0.28), (0.36, 0.16, 0.32), "r5-leaf-b"),
    ):
        gbox(name, at, sz, col)


def build_bent_aerial():
    """Galvanised rooftop TV mast with brick standoff brackets, snapped askew 5-element Yagi boom & coax tail."""
    gcyl("mast", (0, -0.35, 0), 0.026, 2.55, "r5-steel", sides=10)
    gcyl("cap", (0, 2.20, 0), 0.032, 0.04, "r5-headset", sides=10)
    for by in (-0.20, 0.50):
        gbox(f"br_{by:+.2f}", (0, by, -0.08), (0.08, 0.06, 0.16), "r5-steel")
        gbox(f"fl_{by:+.2f}", (0, by, -0.155), (0.14, 0.12, 0.02), "r5-steel")
    # Snapped drooping Yagi boom off y=2.10
    p0 = (0.0, 2.10, 0.0)
    p1 = (0.52, 1.82, 0.88)
    k.beam("boom", G(*p0), G(*p1), 0.018, M("r5-steel"), round_=True)
    for i in range(5):
        f = 0.16 + i * 0.19
        px = p0[0] + (p1[0] - p0[0]) * f
        py = p0[1] + (p1[1] - p0[1]) * f
        pz = p0[2] + (p1[2] - p0[2]) * f
        span = 0.44 - i * 0.06
        k.beam(f"el_{i}", G(px - span, py + 0.10, pz), G(px + span, py - 0.10, pz), 0.011, M("r5-steel"), round_=True)
    # Loose black coax cable tail
    k.beam("coax_a", G(0.08, 2.02, 0.12), G(0.18, 1.32, 0.06), 0.008, M("r5-coax"), round_=True)
    k.beam("coax_b", G(0.18, 1.32, 0.06), G(0.04, 0.62, 0.02), 0.008, M("r5-coax"), round_=True)


PROPS = {
    "room.line-plan":       (build_line_plan,       "Framed A0 line plan backing",    "Cream drafting sheet with oak top/bottom battens, slim rails and corner brass thumbtacks (drawing sits at z=0.0034).", "centre; face +Z", False),
    "staff.grace":          (build_grace,           "Grace Okafor at the board",      "Seated evening operator in berry cardigan with headset, wooden kitchen chair, cushion and teal knitting.", "bottom centre; faces -Z", False),
    "person.club-member":   (build_club_member,     "Thursday club member",           "Standing villager in tweed jacket, cream collar, dark trousers and cap hair for hand-over steps.", "bottom centre; face +Z", False),
    "piece.council-notice": (build_council_notice,  "Borough Council public notice",  "Official A4 parchment notice with green heading strip, red wax seal and top brass thumbtack.", "centre; face +Z", False),
    "piece.neztel-leaflet": (build_neztel_leaflet,  "NezTel price-cut leaflet",       "Fanned glossy promotional flyer with crimson top band, golden starburst badge and fold crease.", "bottom centre; face +Y", False),
    "piece.storm-branch":   (build_storm_branch,    "Fallen gum tree branch",         "2.4 m storm-snapped eucalyptus limb with pale splintered wood, forked twigs and olive leaf clusters.", "bottom centre; spans X", False),
    "house.bent-aerial":    (build_bent_aerial,     "Storm-bent rooftop TV aerial",   "Galvanised mast with brick standoff brackets, snapped askew 5-element Yagi boom and dangling coax tail.", "mast base near y=0", False),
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
    print(f"RICH5 OK {len(results)} props")
