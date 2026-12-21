"""Two new Strange Jobs (QU3) low-poly props: The Humming Line & Bees in the Pillar.

    blender -b --factory-startup --python tools/models/qu3.py -- all

Exports to game/assets/models/<id>.glb and previews to docs/img/props/<id>.jpg.
Godot coordinates via town.py's G()/gbox (x right, y up, front faces +Z).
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
    "qu3-post":       (0.42, 0.30, 0.19),
    "qu3-post-dark":  (0.28, 0.20, 0.12),
    "qu3-porcelain":  (0.95, 0.94, 0.90),
    "qu3-wire":       (0.18, 0.19, 0.21),
    "qu3-copper":     (0.76, 0.44, 0.22),
    "qu3-energiser":  (0.54, 0.57, 0.56),
    "qu3-warn":       (0.92, 0.72, 0.14),
    "qu3-pillar":     (0.24, 0.40, 0.28),
    "qu3-pillar-dk":  (0.16, 0.27, 0.19),
    "qu3-plinth":     (0.56, 0.55, 0.52),
    "qu3-comb":       (0.88, 0.62, 0.14),
    "qu3-comb-dk":    (0.64, 0.41, 0.08),
    "qu3-bee":        (0.12, 0.11, 0.10),
    "qu3-brass":      (0.82, 0.66, 0.26),
    "qu3-honey":      (0.86, 0.54, 0.10),
    "qu3-honey-cap":  (0.78, 0.22, 0.18),
    "qu3-label":      (0.95, 0.91, 0.78),
    "qu3-grass":      (0.32, 0.44, 0.22),
})


def build_electric_fence():
    """Hollow Farm paddock fence post with ceramic insulators, pulse energiser box,
    untwisted drop wire (hidden-after-0) and clean twisted drop (shown-after-1)."""
    # Grassy bank turf patch
    gbox("turf", (0, 0.04, 0), (2.4, 0.08, 0.85), "qu3-grass")

    # Three timber fence posts with horizontal rails
    for i, px in enumerate((-0.95, 0.0, 0.95)):
        gbox(f"post_{i}", (px, 0.68, 0.0), (0.14, 1.32, 0.14), "qu3-post")
        gbox(f"post_cap_{i}", (px, 1.35, 0.0), (0.16, 0.04, 0.16), "qu3-post-dark")
    gbox("rail_hi", (0, 1.02, 0.08), (2.1, 0.07, 0.05), "qu3-post")
    gbox("rail_lo", (0, 0.56, 0.08), (2.1, 0.07, 0.05), "qu3-post")

    # Tall rear telephone lead-in pole stub beside centre post (carries clean twisted pair)
    gbox("drop_pole", (0.28, 1.25, -0.22), (0.15, 2.48, 0.15), "qu3-post-dark")
    gbox("crossarm",  (0.28, 2.34, -0.22), (0.76, 0.08, 0.08), "qu3-post")

    # Porcelain bobbins & live fence wires running horizontally
    for px in (-0.95, 0.0, 0.95):
        for wy in (0.78, 1.18):
            k.cylinder(f"ins_{px:+.1f}_{wy:.2f}", G(px, wy, 0.13), 0.032, 0.06, M("qu3-porcelain"), axis="Y", sides=10)
    for wy in (0.78, 1.18):
        k.beam(f"fwire_{wy:.2f}", G(-1.05, wy, 0.16), G(1.05, wy, 0.16), 0.012, M("qu3-wire"), round_=True)

    # Pulse energiser box bolted to the centre post
    gbox("energiser", (0.0, 0.92, -0.14), (0.26, 0.30, 0.16), "qu3-energiser")
    gbox("energiser_warn", (0.0, 0.98, -0.225), (0.14, 0.10, 0.01), "qu3-warn")
    gbox("energiser_led",  (0.08, 0.85, -0.225), (0.025, 0.025, 0.012), "qu3-honey-cap")
    # Earth lead down to grass stake
    k.beam("earth_lead", G(-0.08, 0.77, -0.14), G(-0.32, 0.14, -0.18), 0.012, M("qu3-copper"), round_=True)
    gcyl("earth_stake", (-0.32, 0.16, -0.18), 0.020, 0.30, "qu3-copper", sides=8)

    # Step 0->1 swap: untwisted flat drop clipped right next to the fence wire
    k.beam("hidden-after-0-untwisted", G(-0.98, 1.12, 0.11), G(0.98, 1.12, 0.11), 0.016, M("qu3-copper"), round_=True)
    # Step 1->2 swap: clean black twisted drop raised high on the crossarm, well clear of the fence
    k.beam("shown-after-1-twisted_a", G(-0.92, 2.38, -0.22), G(0.28, 2.40, -0.22), 0.016, M("qu3-wire"), round_=True)
    k.beam("shown-after-1-twisted_b", G(0.28, 2.40, -0.22), G(1.02, 2.34, -0.22), 0.016, M("qu3-wire"), round_=True)
    gcyl("shown-after-1-bobbins", (0.28, 2.42, -0.22), 0.04, 0.07, "qu3-porcelain", sides=10)

    # Interaction work-point empties
    for name, at in (
        ("wp-s0-01-check", (0.0, 0.96, 0.20)),
        ("wp-s1-01-cut",   (0.18, 1.12, 0.16)),
        ("wp-s2-01-tape",  (0.28, 1.68, -0.10)),
        ("wp-s2-02-screw", (0.0, 1.02, 0.18)),
        ("wp-s3-01-check", (0.28, 1.28, -0.06)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_bee_pillar():
    """Green Eastgate street distribution pillar with louver vents, honeycomb & bees
    (hidden-after-0) and bright brass bee-mesh vent guard (shown-after-1)."""
    # Concrete plinth
    gbox("plinth", (0, 0.10, 0), (1.06, 0.20, 0.56), "qu3-plinth")
    # Main green sheet-metal shell with pitched cap
    gbox("body",   (0, 0.88, 0), (0.94, 1.38, 0.44), "qu3-pillar")
    gbox("roof",   (0, 1.60, 0), (1.02, 0.08, 0.52), "qu3-pillar-dk")
    gbox("roof_t", (0, 1.66, 0), (0.94, 0.05, 0.44), "qu3-pillar-dk")

    # Twin recessed front doors with central seam and brass lock
    gbox("door_l", (-0.215, 0.92, 0.228), (0.41, 1.16, 0.025), "qu3-pillar")
    gbox("door_r", (0.215,  0.92, 0.228), (0.41, 1.16, 0.025), "qu3-pillar")
    gbox("seam",   (0.0,    0.92, 0.236), (0.014, 1.18, 0.018), "qu3-pillar-dk")
    gbox("lock",   (0.06,   0.98, 0.246), (0.055, 0.085, 0.018), "qu3-brass")
    gbox("plate",  (0.0,    1.36, 0.244), (0.28, 0.08, 0.012), "qu3-label")

    # Lower front louver vent recess (where bees moved in)
    gbox("vent_recess", (0, 0.42, 0.234), (0.64, 0.22, 0.018), "qu3-pillar-dk")
    for i in range(4):
        gbox(f"louver_{i}", (0, 0.355 + i * 0.044, 0.242), (0.60, 0.016, 0.016), "qu3-pillar")

    # Step 0->1 swap: overflowing golden honeycomb & tiny hovering bees
    gbox("hidden-after-0-comb_a", (-0.12, 0.40, 0.258), (0.22, 0.16, 0.05), "qu3-comb")
    gbox("hidden-after-0-comb_b", (0.08,  0.37, 0.264), (0.18, 0.12, 0.06), "qu3-comb-dk")
    gbox("hidden-after-0-comb_c", (-0.02, 0.49, 0.256), (0.14, 0.09, 0.04), "qu3-comb")
    for bi, (bx, by, bz) in enumerate((
        (-0.24, 0.56, 0.36), (0.16, 0.62, 0.40), (0.04, 0.45, 0.42),
        (-0.14, 0.72, 0.33), (0.28, 0.44, 0.35),
    )):
        gbox(f"hidden-after-0-bee_{bi}", (bx, by, bz), (0.032, 0.024, 0.040), "qu3-bee")
        gbox(f"hidden-after-0-stripe_{bi}", (bx, by, bz), (0.035, 0.012, 0.018), "qu3-warn")

    # Step 1->2 swap: gleaming bolted brass bee-mesh guard over the lower vent
    gbox("shown-after-1-mesh_frame", (0, 0.42, 0.252), (0.66, 0.24, 0.022), "qu3-brass")
    gbox("shown-after-1-mesh_core",  (0, 0.42, 0.258), (0.60, 0.18, 0.016), "qu3-pillar-dk")
    for mx in range(-3, 4):
        gbox(f"shown-after-1-bar_{mx}", (mx * 0.08, 0.42, 0.264), (0.012, 0.18, 0.010), "qu3-brass")

    for name, at in (
        ("wp-s0-01-check", (0.0, 1.05, 0.32)),
        ("wp-s1-01-cut",   (-0.08, 0.42, 0.30)),
        ("wp-s2-01-screw", (-0.28, 0.42, 0.29)),
        ("wp-s2-02-screw", (0.28, 0.42, 0.29)),
        ("wp-s3-01-check", (0.0, 1.05, 0.32)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_fence_insulator():
    """Keepsake: white glazed porcelain bobbin insulator tied with copper wire on an oak tag."""
    gbox("base", (0, 0.012, 0), (0.11, 0.024, 0.09), "qu3-post")
    gcyl("ins_bot", (0, 0.024, 0), 0.036, 0.028, "qu3-porcelain", sides=14)
    gcyl("ins_mid", (0, 0.052, 0), 0.026, 0.036, "qu3-porcelain", sides=14)
    gcyl("ins_top", (0, 0.088, 0), 0.034, 0.024, "qu3-porcelain", sides=14)
    gcyl("wire_band", (0, 0.065, 0), 0.029, 0.010, "qu3-copper", sides=14)
    k.beam("wire_tail", G(0.028, 0.070, 0.0), G(0.056, 0.086, 0.02), 0.004, M("qu3-copper"), round_=True)


def build_honey_jar():
    """Keepsake: amber glass honey jar with cream paper label and red gingham cloth lid."""
    gcyl("jar_body",  (0, 0.000, 0), 0.044, 0.112, "qu3-honey", sides=14)
    gcyl("label",     (0, 0.028, 0), 0.046, 0.050, "qu3-label", sides=14)
    gcyl("jar_neck",  (0, 0.110, 0), 0.032, 0.020, "qu3-honey", sides=12)
    gcyl("cloth_cap", (0, 0.124, 0), 0.040, 0.026, "qu3-honey-cap", sides=12)
    gcyl("twine",     (0, 0.122, 0), 0.042, 0.008, "qu3-label", sides=12)


PROPS = {
    "site.electric-fence":   (build_electric_fence,  "Hollow Farm electric fence & drop pole", "Farm paddock posts, ceramic insulators, pulse energiser box, untwisted fence drop and clean high twisted pair (The Humming Line).", "ground centre; front +Z", False),
    "site.bee-pillar":       (build_bee_pillar,      "Eastgate buzzing street pillar", "Green street cabinet with louver vents, golden honeycomb and bees inside the vent, and a bolted brass mesh guard (Bees in the Pillar).", "ground centre; front +Z", False),
    "keep.fence-insulator":  (build_fence_insulator, "Porcelain fence insulator", "The Humming Line's keepsake: Ruth Adeyemi's spare white ceramic bobbin insulator wrapped in copper wire on an oak block.", "bottom centre; front +Z", False),
    "keep.honey-jar":        (build_honey_jar,       "Jar of Eastgate pillar honey", "Bees in the Pillar's keepsake: warm amber honey from Rev. Ojo's rehomed swarm, cream label and red cloth lid.", "bottom centre; front +Z", False),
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
    print(f"QU3 OK {len(results)} props")
