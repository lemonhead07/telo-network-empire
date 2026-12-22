"""RICH3 (Act 6 Mobile Network Live, NezTel Rivalry, Number Please Gossip & QU5 Final 4 Strange Jobs) Blender props.

    blender -b --factory-startup --python tools/models/rich3.py -- all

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
    "r3-stone":       (0.68, 0.66, 0.61),
    "r3-stone-dk":    (0.46, 0.44, 0.40),
    "r3-cream":       (0.94, 0.91, 0.83),
    "r3-oak":         (0.48, 0.34, 0.20),
    "r3-oak-dk":      (0.30, 0.20, 0.12),
    "r3-brass":       (0.86, 0.69, 0.27),
    "r3-brass-dk":    (0.58, 0.44, 0.16),
    "r3-ribbon":      (0.96, 0.95, 0.92),
    "r3-blush":       (0.92, 0.72, 0.74),
    "r3-teal":        (0.14, 0.46, 0.48),
    "r3-amber":       (0.92, 0.70, 0.18),
    "r3-steel":       (0.62, 0.66, 0.68),
    "r3-rust":        (0.54, 0.30, 0.18),
    "r3-solar":       (0.12, 0.26, 0.56),
    "r3-solar-grid":  (0.76, 0.84, 0.92),
    "r3-led-green":   (0.20, 0.86, 0.42),
    "r3-iron":        (0.18, 0.20, 0.22),
    "r3-marine":      (0.12, 0.14, 0.16),
    "r3-barnacle":    (0.74, 0.72, 0.62),
    "r3-driftwood":   (0.58, 0.52, 0.44),
    "r3-ballot-blue": (0.16, 0.32, 0.58),
    "r3-phone-blk":   (0.14, 0.14, 0.16),
})


def build_wedding_chapel():
    """Farland stone chapel porch pillar & bell-board with trailing drop wire -> bunting & speaker box."""
    gbox("plinth", (0, 0.08, 0), (1.06, 0.16, 0.58), "r3-stone-dk")
    gbox("pillar", (-0.28, 0.76, -0.06), (0.34, 1.24, 0.36), "r3-stone")
    gbox("cap",    (-0.28, 1.40, -0.06), (0.42, 0.08, 0.44), "r3-stone-dk")
    gbox("board",  (0.18, 0.82, 0.02), (0.58, 0.88, 0.12), "r3-cream")
    gbox("trim",   (0.18, 1.26, 0.04), (0.64, 0.06, 0.16), "r3-oak-dk")
    # Jack box & twin handset sockets
    gbox("jack_box", (0.18, 0.64, 0.10), (0.24, 0.22, 0.08), "r3-brass-dk")
    gbox("jack_l",   (0.12, 0.64, 0.145), (0.04, 0.06, 0.014), "r3-iron")
    gbox("jack_r",   (0.24, 0.64, 0.145), (0.04, 0.06, 0.014), "r3-iron")
    # Step 0->1 swap: loose trailing white drop wire
    k.beam("hidden-after-0-wire_a", G(-0.24, 1.22, 0.14), G(0.08, 0.92, 0.20), 0.014, M("r3-ribbon"), round_=True)
    k.beam("hidden-after-0-wire_b", G(0.08, 0.92, 0.20), G(0.28, 0.24, 0.22), 0.014, M("r3-ribbon"), round_=True)
    # Step 1->2 swap: crisp wedding bunting ribbons + brass loudspeaker horn
    for i, bx in enumerate((-0.18, -0.02, 0.14, 0.30, 0.44)):
        col = "r3-blush" if i % 2 == 0 else "r3-ribbon"
        gbox(f"shown-after-1-flag_{i}", (bx, 1.18, 0.15), (0.11, 0.13, 0.016), col)
    k.beam("shown-after-1-bunt", G(-0.32, 1.25, 0.15), G(0.48, 1.25, 0.15), 0.008, M("r3-brass"), round_=True)
    k.cylinder("shown-after-1-horn", G(0.18, 0.98, 0.14), 0.085, 0.11, M("r3-brass"), axis="Y", sides=14)
    for name, at in (
        ("wp-s0-01-check", (0.18, 0.72, 0.26)),
        ("wp-s1-01-cut",   (0.06, 0.88, 0.24)),
        ("wp-s2-01-tape",  (0.12, 0.64, 0.24)),
        ("wp-s2-02-screw", (0.18, 0.98, 0.24)),
        ("wp-s3-01-check", (0.18, 0.72, 0.26)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_wedding_ribbon():
    """Keepsake: white silk ribbon bow & tiny brass chapel bell on dark oak block."""
    gbox("base",  (0, 0.012, 0), (0.092, 0.024, 0.076), "r3-oak-dk")
    gbox("bow_l", (-0.022, 0.046, 0), (0.036, 0.026, 0.022), "r3-ribbon")
    gbox("bow_r", (0.022,  0.046, 0), (0.036, 0.026, 0.022), "r3-blush")
    gcyl("bell",  (0, 0.034, 0.016), 0.018, 0.042, "r3-brass", sides=12)
    gcyl("top",   (0, 0.076, 0.016), 0.008, 0.016, "r3-brass-dk", sides=8)


def build_election_desk():
    """Wrenfold parish election tally desk with ballot tin, jammed rotary phone -> 3 press handsets & tally board."""
    for lx in (-0.48, 0.48):
        for lz in (-0.22, 0.22):
            gbox(f"leg_{lx:+.2f}_{lz:+.2f}", (lx, 0.36, lz), (0.06, 0.72, 0.06), "r3-oak-dk")
    gbox("top",    (0, 0.74, 0), (1.14, 0.05, 0.62), "r3-oak")
    gbox("ballot", (-0.34, 0.90, -0.04), (0.26, 0.26, 0.24), "r3-ballot-blue")
    gbox("slot",   (-0.34, 1.032, -0.04), (0.14, 0.012, 0.026), "r3-iron")
    # Step 0->1 swap: jammed single rotary phone & tangled cord
    gbox("hidden-after-0-phone", (0.18, 0.80, 0.08), (0.18, 0.09, 0.16), "r3-phone-blk")
    k.beam("hidden-after-0-cord_a", G(0.18, 0.82, 0.16), G(0.42, 0.78, 0.24), 0.012, M("r3-phone-blk"), round_=True)
    k.beam("hidden-after-0-cord_b", G(0.42, 0.78, 0.24), G(-0.06, 0.79, 0.22), 0.012, M("r3-phone-blk"), round_=True)
    # Step 1->2 swap: 3 lined-up press handsets & tall brass tally board
    gbox("shown-after-1-board", (0.16, 0.96, -0.22), (0.58, 0.38, 0.04), "r3-teal")
    gbox("shown-after-1-trim",  (0.16, 0.96, -0.20), (0.52, 0.32, 0.012), "r3-cream")
    for px in (-0.02, 0.18, 0.38):
        gbox(f"shown-after-1-p_{px:+.2f}", (px, 0.80, 0.08), (0.12, 0.07, 0.14), "r3-amber")
        gbox(f"shown-after-1-h_{px:+.2f}", (px, 0.845, 0.08), (0.13, 0.025, 0.036), "r3-iron")
    for name, at in (
        ("wp-s0-01-check", (0.18, 0.82, 0.24)),
        ("wp-s1-01-cut",   (0.16, 0.80, 0.28)),
        ("wp-s2-01-place", (0.18, 0.84, 0.22)),
        ("wp-s2-02-screw", (0.16, 0.96, -0.06)),
        ("wp-s3-01-check", (0.18, 0.84, 0.22)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_rosette():
    """Keepsake: teal & gold pleated election teller's rosette on walnut stand."""
    gbox("stand", (0, 0.010, 0), (0.08, 0.020, 0.044), "r3-oak-dk")
    k.beam("tail_l", G(-0.018, 0.020, 0.0), G(-0.024, 0.062, 0.008), 0.012, M("r3-teal"), round_=False)
    k.beam("tail_r", G(0.018, 0.020, 0.0), G(0.024, 0.062, 0.008), 0.012, M("r3-teal"), round_=False)
    k.cylinder("disc_outer", G(0, 0.072, 0.012), 0.036, 0.016, M("r3-teal"), axis="Y", sides=14)
    k.cylinder("disc_inner", G(0, 0.072, 0.020), 0.020, 0.012, M("r3-amber"), axis="Y", sides=12)


def build_bush_radio():
    """Highmoor solar bush-radio concentrator mast with rusted misaligned boom -> crisp Yagi array."""
    gbox("plinth", (0, 0.07, 0), (0.76, 0.14, 0.64), "r3-stone-dk")
    gcyl("mast",   (0, 0.14, 0), 0.055, 1.66, "r3-steel", sides=10)
    gbox("locker", (0, 0.56, 0.16), (0.44, 0.52, 0.28), "r3-cream")
    gbox("lock",   (0.14, 0.56, 0.308), (0.04, 0.07, 0.016), "r3-brass")
    # Angled blue solar panel mounted on mast
    panel = gbox("solar", (0.0, 1.18, 0.18), (0.64, 0.42, 0.03), "r3-solar")
    panel.rotation_euler = (math.radians(-30), 0, 0)
    # Step 0->1 swap: rusted bent Yagi boom
    k.beam("hidden-after-0-rust", G(-0.32, 1.62, 0.0), G(0.36, 1.48, 0.22), 0.022, M("r3-rust"), round_=True)
    # Step 1->2 swap: crisp aligned silver Yagi array & green solar charge LED
    k.beam("shown-after-1-boom", G(0.0, 1.72, -0.26), G(0.0, 1.72, 0.38), 0.020, M("r3-steel"), round_=True)
    for rz in (-0.18, 0.0, 0.18, 0.32):
        w = 0.28 - rz * 0.18
        k.beam(f"shown-after-1-el_{rz:+.2f}", G(-w, 1.72, rz), G(w, 1.72, rz), 0.010, M("r3-solar-grid"), round_=True)
    gbox("shown-after-1-led", (-0.12, 0.72, 0.308), (0.030, 0.030, 0.012), "r3-led-green")
    for name, at in (
        ("wp-s0-01-check", (0.0, 0.62, 0.36)),
        ("wp-s1-01-cut",   (0.0, 1.54, 0.28)),
        ("wp-s2-01-place", (0.0, 1.72, 0.22)),
        ("wp-s2-02-screw", (0.0, 1.18, 0.32)),
        ("wp-s3-01-check", (0.0, 0.68, 0.36)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_solar_cell():
    """Keepsake: pocket blue silicon solar cell in brass bezel on oak stand."""
    gbox("stand", (0, 0.012, 0), (0.095, 0.024, 0.068), "r3-oak")
    bezel = gbox("bezel", (0, 0.048, -0.004), (0.088, 0.062, 0.016), "r3-brass")
    bezel.rotation_euler = (math.radians(-28), 0, 0)
    cell = gbox("cell", (0, 0.050, 0.002), (0.074, 0.048, 0.012), "r3-solar")
    cell.rotation_euler = (math.radians(-28), 0, 0)


def build_tide_cable():
    """Coastal granite rock outcrop & tidal cable landing cleat (The Lighthouse)."""
    gbox("rock_a", (0, 0.24, 0), (1.16, 0.48, 0.72), "r3-stone")
    gbox("rock_b", (-0.28, 0.56, -0.10), (0.58, 0.28, 0.48), "r3-stone-dk")
    gbox("cleat",  (0.18, 0.52, 0.08), (0.28, 0.14, 0.22), "r3-iron")
    # Step 0->1 swap: barnacle-crusted split sheath
    k.beam("hidden-after-0-split", G(-0.56, 0.32, 0.28), G(0.56, 0.48, 0.22), 0.036, M("r3-barnacle"), round_=True)
    # Step 1->2 swap: heavy armoured black marine sleeve & bolted brass tide shackles
    k.beam("shown-after-1-armour", G(-0.58, 0.50, 0.20), G(0.58, 0.50, 0.20), 0.042, M("r3-marine"), round_=True)
    for sx in (-0.24, 0.24):
        gbox(f"shown-after-1-shackle_{sx:+.2f}", (sx, 0.50, 0.20), (0.08, 0.12, 0.12), "r3-brass")
    for name, at in (
        ("wp-s0-01-check", (0.0, 0.52, 0.34)),
        ("wp-s1-01-cut",   (-0.18, 0.46, 0.34)),
        ("wp-s2-01-tape",  (0.0, 0.52, 0.34)),
        ("wp-s2-02-screw", (0.24, 0.52, 0.32)),
        ("wp-s3-01-check", (0.0, 0.52, 0.34)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_brass_shackle():
    """Keepsake: heavy marine brass cable shackle on driftwood plinth."""
    gbox("plinth", (0, 0.012, 0), (0.092, 0.024, 0.068), "r3-driftwood")
    gbox("leg_l",  (-0.024, 0.056, 0), (0.016, 0.064, 0.018), "r3-brass")
    gbox("leg_r",  (0.024,  0.056, 0), (0.016, 0.064, 0.018), "r3-brass")
    gbox("arch",   (0, 0.088, 0), (0.064, 0.018, 0.020), "r3-brass")
    gcyl("pin",    (-0.036, 0.038, 0), 0.010, 0.072, "r3-brass-dk", sides=10)


PROPS = {
    "site.wedding-chapel": (build_wedding_chapel, "Farland chapel bell-board & wedding drop", "Stone porch pillar and cream chapel board with wedding bunting, brass loudspeaker and twin handset box.", "ground centre; front +Z", False),
    "keep.wedding-ribbon": (build_wedding_ribbon, "Chapel wedding ribbon & bell", "The Wedding Line's keepsake: white silk ribbon bow and miniature brass bell on dark oak.", "bottom centre; front +Z", False),
    "site.election-desk":  (build_election_desk,  "Wrenfold election tally desk", "Parish trestle desk with ballot tin, three press handsets and brass tally board (Election Night).", "ground centre; front +Z", False),
    "keep.rosette":        (build_rosette,        "Election teller's rosette", "Election Night's keepsake: teal and gold pleated rosette on a walnut stand.", "bottom centre; front +Z", False),
    "site.bush-radio":     (build_bush_radio,     "Highmoor solar bush radio mast", "Galvanised solar radio concentrator mast with blue panel, battery locker and aligned Yagi array.", "ground centre; front +Z", False),
    "keep.solar-cell":     (build_solar_cell,     "Pocket silicon solar cell", "The Far Station's keepsake: blue silicon solar cell sample in brass bezel on oak stand.", "bottom centre; front +Z", False),
    "site.tide-cable":     (build_tide_cable,     "Coastal tidal cable landing", "Granite outcrop and iron landing cleat with armoured marine sleeve and brass tide shackles.", "ground centre; front +Z", False),
    "keep.brass-shackle":  (build_brass_shackle,  "Marine brass cable shackle", "The Lighthouse's keepsake: heavy brass shackle mounted on a driftwood plinth.", "bottom centre; front +Z", False),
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
    print(f"RICH3 OK {len(results)} props")
