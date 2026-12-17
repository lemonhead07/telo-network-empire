"""Living World & Pace Pack (LIVE1) low-poly 1980s props.

    blender -b --factory-startup --python tools/models/live.py -- all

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
from town import G, M, gbox, gcyl, label  # noqa: E402

k.PALETTE.update({
    "bus-green":     (0.14, 0.38, 0.22),
    "bus-cream":     (0.93, 0.90, 0.80),
    "bus-post":      (0.24, 0.27, 0.28),
    "tape-shell":    (0.14, 0.15, 0.17),
    "tape-label":    (0.94, 0.56, 0.14),
    "tape-stripe":   (0.12, 0.50, 0.54),
    "tape-reel":     (0.90, 0.88, 0.82),
    "errand-yellow": (0.94, 0.78, 0.18),
    "errand-cork":   (0.66, 0.48, 0.28),
    "errand-paper":  (0.96, 0.94, 0.86),
    "parcel-kraft":  (0.68, 0.50, 0.30),
    "parcel-string": (0.76, 0.16, 0.14),
    "pin-red":       (0.84, 0.16, 0.14),
    "glass-case":    (0.74, 0.84, 0.88),
})


def build_cassette_tape():
    """Chunky readable 1980s chrome Walkman cassette tape (scaled slightly up for world pickup)."""
    # Main cassette shell (0.34m wide x 0.22m tall standing angled on a little stand so it catches the eye)
    gbox("shell", (0, 0.12, 0), (0.34, 0.22, 0.055), "tape-shell")
    # Coloured retro label sticker on front & back
    gbox("label_f", (0, 0.145, 0.030), (0.29, 0.13, 0.006), "tape-label")
    gbox("stripe_f", (0, 0.185, 0.033), (0.29, 0.035, 0.005), "tape-stripe")
    gbox("label_b", (0, 0.145, -0.030), (0.29, 0.13, 0.006), "tape-label")
    # Central clear window & twin white tape reels
    gbox("window", (0, 0.125, 0.033), (0.15, 0.055, 0.006), "glass-case")
    for sx in (-0.07, 0.07):
        o = gcyl(f"reel_{sx:+.2f}", (sx, 0.125, 0.030), 0.024, 0.014, "tape-reel", sides=10)
        o.rotation_euler = (math.pi / 2, 0, 0)
    # Bottom trapezoidal tape-head ridge
    gbox("bridge", (0, 0.03, 0), (0.23, 0.045, 0.072), "tape-shell")
    # Tiny chrome corner screws
    for sx in (-0.145, 0.145):
        for sy in (0.03, 0.205):
            gbox(f"scr_{sx:+.2f}_{sy:.2f}", (sx, sy, 0.030), (0.014, 0.014, 0.006), "tape-reel")


def build_bus_timetable():
    """Classic green & cream enamel ROUTE 42 bus stop flag pole with glazed timetable case."""
    # Concrete kerb base + painted steel post (2.45m tall)
    gbox("base", (0, 0.06, 0), (0.28, 0.12, 0.28), "bus-post")
    gcyl("post", (0, 0.10, 0), 0.042, 2.34, "bus-post", sides=10)
    # Enamel ROUTE 42 flag at top (2.18m high, protruding +X)
    gbox("flag_bg", (0.24, 2.18, 0), (0.50, 0.34, 0.038), "bus-green")
    gbox("flag_band", (0.24, 2.18, 0), (0.46, 0.15, 0.044), "bus-cream")
    gbox("flag_top", (0.24, 2.30, 0), (0.42, 0.045, 0.044), "errand-yellow")
    # Finial ball on top of post
    gcyl("cap", (0, 2.42, 0), 0.06, 0.08, "bus-green", sides=10)
    # Glazed timetable frame at eye height (1.35m, facing +Z)
    gbox("case_frame", (0, 1.36, 0.065), (0.42, 0.52, 0.055), "bus-green")
    gbox("case_paper", (0, 1.36, 0.095), (0.34, 0.44, 0.008), "errand-paper")
    # Timetable header strip & schedule rows
    gbox("tt_head", (0, 1.52, 0.100), (0.31, 0.06, 0.006), "bus-green")
    for i in range(5):
        gbox(f"tt_row_{i}", (0, 1.42 - i * 0.065, 0.100), (0.28, 0.018, 0.005), "bus-post")


def build_errand_board():
    """Bright yellow-rimmed 'LOCAL ERRANDS' cork mini-board with pinned job slips."""
    # Wooden stake + yellow-framed cork board at 1.25m eye height
    gbox("post", (0, 0.62, -0.04), (0.08, 1.24, 0.08), "bus-post")
    gbox("frame", (0, 1.28, 0.0), (0.68, 0.56, 0.05), "errand-yellow")
    gbox("cork", (0, 1.28, 0.024), (0.60, 0.48, 0.018), "errand-cork")
    # Header bar
    gbox("header", (0, 1.47, 0.036), (0.56, 0.075, 0.012), "bus-green")
    # Three pinned cream errand cards with red drawing pins
    cards = [(-0.18, 1.24, 0.04), (0.04, 1.26, -0.03), (0.18, 1.15, 0.06)]
    for idx, (cx, cy, tilt) in enumerate(cards):
        c = gbox(f"card_{idx}", (cx, cy, 0.038), (0.17, 0.20, 0.008), "errand-paper")
        c.rotation_euler = (0, tilt, 0)
        gbox(f"pin_{idx}", (cx, cy + 0.075, 0.046), (0.024, 0.024, 0.016), "pin-red")


def build_errand_parcel():
    """Brown kraft errand parcel tied with red twine and a cream address tag."""
    gbox("box", (0, 0.16, 0), (0.44, 0.30, 0.34), "parcel-kraft")
    # Crossed red twine straps
    gbox("twine_x", (0, 0.16, 0), (0.455, 0.315, 0.028), "parcel-string")
    gbox("twine_z", (0, 0.16, 0), (0.028, 0.315, 0.355), "parcel-string")
    # Knot on top + cream luggage tag
    gbox("knot", (0, 0.325, 0), (0.06, 0.03, 0.06), "parcel-string")
    tag = gbox("tag", (0.10, 0.322, 0.06), (0.15, 0.010, 0.085), "errand-paper")
    tag.rotation_euler = (0, 0, 0.25)
    gbox("tag_hole", (0.04, 0.328, 0.06), (0.02, 0.012, 0.02), "errand-yellow")


PROPS = {
    "prop.cassette-tape": (build_cassette_tape, "1980s Walkman Cassette Tape", "Collectible chrome cassette tape with amber-and-teal retro label and twin spoked reels.", "ground, bottom centre; front +Z", False),
    "prop.bus-timetable": (build_bus_timetable, "Route 42 Bus Stop & Timetable", "Green-and-cream enamel Route 42 bus stop flag pole with glazed timetable board.", "ground, bottom centre; front +Z", False),
    "prop.errand-board":  (build_errand_board, "Local Errands Mini-Board", "Yellow-framed cork board with pinned daily community errand cards.", "ground, bottom centre; front +Z", False),
    "prop.errand-parcel": (build_errand_parcel, "Twine-Tied Errand Parcel", "Brown kraft paper parcel tied with red string and a cream address tag.", "ground, bottom centre; front +Z", False),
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
    print(f"LIVE1 OK {len(results)} props")
