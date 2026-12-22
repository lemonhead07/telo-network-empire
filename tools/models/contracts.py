"""Commercial Contracts & Tenders (CONTRACTS) low-poly 1980s props.

    blender -b --factory-startup --python tools/models/contracts.py -- all

Exports to game/assets/models/<id>.glb and previews to docs/img/props/<id>.jpg.
Godot coordinates via town.py's G()/gbox (x right, y up, front faces +Z).
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import gbox, gcyl  # noqa: E402

k.PALETTE.update({
    "con-mahogany": (0.34, 0.16, 0.10),
    "con-brass":    (0.84, 0.68, 0.26),
    "con-navy":     (0.12, 0.22, 0.42),
    "con-cream":    (0.96, 0.94, 0.86),
    "con-wax":      (0.76, 0.14, 0.14),
    "con-steel":    (0.54, 0.56, 0.58),
    "con-enamel":   (0.88, 0.86, 0.78),
    "con-led-g":    (0.18, 0.82, 0.34),
    "con-led-a":    (0.96, 0.68, 0.14),
    "con-dark":     (0.20, 0.22, 0.26),
})


def build_tender_clip():
    """Wall-mounted mahogany & brass Commercial Tenders clipboard with navy-headed tender briefs & wax seal."""
    w, h = 0.52, 0.68
    # Backboard (centre-back at z=0, front +Z)
    gbox("board",      (0, 0, 0.012), (w, h, 0.022), "con-mahogany")
    # Brass corner brackets
    for sx in (-w / 2 + 0.025, w / 2 - 0.025):
        for sy in (-h / 2 + 0.025, h / 2 - 0.025):
            gbox(f"corner_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.022), (0.045, 0.045, 0.010), "con-brass")
    # Heavy spring brass top clip
    gbox("clip_base",  (0, h / 2 - 0.055, 0.030), (0.20, 0.055, 0.020), "con-brass")
    gbox("clip_bar",   (0, h / 2 - 0.025, 0.042), (0.14, 0.032, 0.016), "con-brass")
    # Layered cream tender briefs clipped underneath
    gbox("sheet_back", (0.008, -0.028, 0.026), (w - 0.08, h - 0.13, 0.006), "con-cream")
    gbox("sheet_top",  (0.0,   -0.022, 0.031), (w - 0.09, h - 0.14, 0.006), "con-cream")
    # Navy corporate header band on the top brief + crimson official tender seal
    gbox("sheet_hdr",  (0.0,   h / 2 - 0.135, 0.036), (w - 0.11, 0.068, 0.004), "con-navy")
    gbox("wax_seal",   (0.12,  -h / 2 + 0.125, 0.038), (0.046, 0.046, 0.008), "con-wax")
    gbox("ribbon",     (0.12,  -h / 2 + 0.085, 0.035), (0.018, 0.055, 0.004), "con-navy")


def build_contract_box():
    """Freestanding 1980s Commercial Leased-Line NTU termination cabinet on a steel pedestal."""
    # Galvanised steel base plinth & twin conduit risers (floor y=0, front +Z)
    gbox("foot",       (0, 0.03, 0),    (0.54, 0.06, 0.36), "con-dark")
    gbox("plinth",     (0, 0.34, 0),    (0.42, 0.56, 0.26), "con-steel")
    for sx in (-0.11, 0.11):
        gcyl(f"conduit_{sx:+.2f}", (sx, 0.06, -0.04), 0.032, 0.58, "con-dark", sides=10)

    # Cream enamel business NTU cabinet on top (y = 0.62 .. 1.24)
    gbox("cab_body",   (0, 0.93, 0),     (0.48, 0.62, 0.30), "con-enamel")
    gbox("cab_cap",    (0, 1.255, 0.01), (0.52, 0.04, 0.34), "con-navy")
    # Front navy corporate badge plate & brass bezel
    gbox("nameplate",  (0, 1.13, 0.155), (0.36, 0.095, 0.012), "con-navy")
    gbox("badge_trim", (0, 1.13, 0.151), (0.38, 0.110, 0.008), "con-brass")
    # Inspection door panel + rotary keylock + status LEDs bezel
    gbox("door",       (0, 0.86, 0.152), (0.38, 0.38, 0.012), "con-cream")
    gbox("led_bezel",  (-0.08, 0.98, 0.162), (0.14, 0.045, 0.012), "con-dark")
    gbox("led_pwr",    (-0.115, 0.98, 0.170), (0.022, 0.022, 0.008), "con-led-g")
    gbox("led_sync",   (-0.045, 0.98, 0.170), (0.022, 0.022, 0.008), "con-led-a")
    gcyl("keylock",    (0.11, 0.96, 0.160), 0.020, 0.018, "con-brass", sides=10)
    # Louvred cooling vents near bottom of door
    for i in range(4):
        gbox(f"vent_{i}", (0, 0.72 + i * 0.035, 0.160), (0.28, 0.012, 0.008), "con-dark")


PROPS = {
    "room.tender-clip":  (build_tender_clip,  "Commercial Tenders Clipboard", "Wall-mounted mahogany and brass clipboard holding navy-headed commercial tender briefs with crimson wax seals.", "centre-back; front +Z", False),
    "prop.contract-box": (build_contract_box, "Commercial Leased-Line NTU Cabinet", "Freestanding 1980s cream-and-navy business leased-line termination box with brass badge, keylock, and twin status LEDs.", "floor centre; front +Z", False),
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
    print(f"CONTRACTS OK {len(results)} props")
