"""Story Events Delivered By Things (IW4) low-poly 1980s room delivery props.

    blender -b --factory-startup --python tools/models/delivery.py -- all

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
    "iw4-coir":      (0.62, 0.46, 0.26),
    "iw4-coir-edge": (0.36, 0.24, 0.14),
    "iw4-oak":       (0.45, 0.29, 0.15),
    "iw4-brass":     (0.82, 0.66, 0.26),
    "iw4-cream":     (0.96, 0.94, 0.87),
    "iw4-airmail":   (0.20, 0.42, 0.72),
    "iw4-stamp-red": (0.78, 0.16, 0.14),
    "iw4-fax-beige": (0.84, 0.80, 0.70),
    "iw4-fax-dark":  (0.24, 0.25, 0.28),
    "iw4-fax-hood":  (0.32, 0.34, 0.38),
    "iw4-fax-key":   (0.56, 0.54, 0.48),
    "iw4-led-green": (0.18, 0.82, 0.34),
    "iw4-walnut":    (0.38, 0.22, 0.12),
    "iw4-chrome":    (0.78, 0.80, 0.83),
    "iw4-dial":      (0.95, 0.76, 0.30),
})


def build_mail_tray():
    """Woven coir doormat with oak post tray, brass 'POST' plate, and base envelope."""
    # Woven coir mat flush on floorboards (y = 0)
    gbox("mat_border", (0, 0.008, 0), (0.62, 0.016, 0.40), "iw4-coir-edge")
    gbox("mat_inner",  (0, 0.012, 0), (0.54, 0.014, 0.32), "iw4-coir")

    # Oak post catch-tray sitting on the mat
    tw, th, td = 0.34, 0.055, 0.24
    gbox("tray_base",  (0, 0.025, 0), (tw, 0.014, td), "iw4-oak")
    gbox("tray_back",  (0, 0.052, -td / 2 + 0.010), (tw, th, 0.018), "iw4-oak")
    gbox("tray_l",     (-tw / 2 + 0.010, 0.052, 0), (0.018, th, td), "iw4-oak")
    gbox("tray_r",     (tw / 2 - 0.010, 0.052, 0),  (0.018, th, td), "iw4-oak")
    # Low front lip with brass nameplate
    gbox("tray_front", (0, 0.040, td / 2 - 0.010),  (tw, 0.032, 0.018), "iw4-oak")
    gbox("brass_tag",  (0, 0.042, td / 2 + 0.002),  (0.11, 0.018, 0.006), "iw4-brass")
    for sx in (-tw / 2 + 0.012, tw / 2 - 0.012):
        gbox(f"corner_{sx:+.2f}", (sx, 0.042, td / 2 + 0.001), (0.022, 0.026, 0.010), "iw4-brass")

    # Base resting letter inside the tray (always neat even when inbox is empty)
    env = gbox("base_letter", (-0.02, 0.036, -0.01), (0.21, 0.007, 0.13), "iw4-cream")
    env.rotation_euler = (0, 0, 0.06)
    gbox("base_stamp", (0.055, 0.041, -0.04), (0.024, 0.003, 0.028), "iw4-airmail")


def build_fax_machine():
    """1985 beige thermal desk fax on a compact oak-and-steel side stand, with handset and thermal paper roll."""
    # Compact side stand (floor y=0, tabletop at y=0.72)
    sw, sh, sd = 0.52, 0.72, 0.42
    gbox("stand_top",   (0, sh - 0.018, 0), (sw, 0.036, sd), "iw4-oak")
    gbox("stand_shelf", (0, 0.24, 0),       (sw - 0.06, 0.022, sd - 0.06), "iw4-oak")
    for sx in (-sw / 2 + 0.035, sw / 2 - 0.035):
        for sz in (-sd / 2 + 0.035, sd / 2 - 0.035):
            gbox(f"leg_{sx:+.2f}_{sz:+.2f}", (sx, sh / 2 - 0.018, sz), (0.034, sh - 0.036, 0.034), "iw4-fax-dark")
    # Spare thermal paper rolls stored on lower shelf
    for i, rx in enumerate((-0.11, 0.04)):
        gcyl(f"spare_roll_{i}", (rx, 0.252, 0.0), 0.045, 0.22, "iw4-cream", sides=12)

    # Fax chassis on top of stand (y = 0.72..0.92, front faces +Z)
    y0 = sh
    gbox("fax_base",  (0, y0 + 0.055, 0.01),  (0.42, 0.11, 0.30), "iw4-fax-beige")
    gbox("fax_rear",  (0, y0 + 0.125, -0.06), (0.40, 0.09, 0.15), "iw4-fax-beige")
    # Smoked-grey paper-roll hood & visible cream thermal roll inside
    gbox("fax_hood",  (0.03, y0 + 0.165, -0.05), (0.28, 0.055, 0.11), "iw4-fax-hood")
    # Sloped keypad console on front-right
    gbox("console",   (0.04, y0 + 0.105, 0.085), (0.28, 0.025, 0.11), "iw4-fax-dark")
    for row in range(3):
        for col in range(4):
            gbox(f"key_{row}_{col}", (-0.04 + col * 0.032, y0 + 0.120, 0.055 + row * 0.028),
                 (0.022, 0.010, 0.018), "iw4-fax-key")
    # Big green START/RECEIVE button + status LED
    gbox("btn_start", (0.125, y0 + 0.122, 0.095), (0.042, 0.014, 0.032), "iw4-led-green")
    gbox("lcd_strip", (0.04,  y0 + 0.120, 0.025), (0.18, 0.008, 0.022), "iw4-fax-hood")

    # Black telephone handset resting on left cradle
    gbox("cradle",    (-0.155, y0 + 0.112, 0.01), (0.07, 0.025, 0.23), "iw4-fax-dark")
    gbox("hand_bar",  (-0.155, y0 + 0.152, 0.01), (0.036, 0.028, 0.20), "iw4-fax-dark")
    gbox("hand_ear",  (-0.155, y0 + 0.135, -0.08), (0.052, 0.045, 0.052), "iw4-fax-dark")
    gbox("hand_mic",  (-0.155, y0 + 0.135, 0.10),  (0.052, 0.045, 0.052), "iw4-fax-dark")

    # Document feed slot & starter paper lip in front
    gbox("slot",      (0.03, y0 + 0.055, 0.162), (0.24, 0.016, 0.012), "iw4-fax-dark")
    gbox("paper_lip", (0.03, y0 + 0.045, 0.185), (0.21, 0.004, 0.055), "iw4-cream")


def build_desk_radio():
    """1983 walnut-and-chrome transistor desk radio with backlit amber dial and telescopic aerial."""
    w, h, d = 0.28, 0.165, 0.11
    # Walnut wood cabinet (base y=0, front +Z)
    gbox("cabinet",   (0, h / 2, 0), (w, h, d), "iw4-walnut")
    gbox("trim_face", (0, h / 2, d / 2 - 0.004), (w - 0.016, h - 0.018, 0.012), "iw4-chrome")
    # Slatted dark speaker grille on the left half
    gbox("grille_bg", (-0.055, h / 2, d / 2 + 0.003), (0.135, 0.120, 0.006), "iw4-fax-dark")
    for i in range(5):
        gbox(f"slat_{i}", (-0.055, 0.042 + i * 0.020, d / 2 + 0.007), (0.125, 0.006, 0.004), "iw4-chrome")

    # Warm amber frequency tuning window on the right half + red needle
    gbox("dial_win",   (0.068, 0.112, d / 2 + 0.004), (0.098, 0.042, 0.006), "iw4-dial")
    gbox("dial_needle",(0.058, 0.112, d / 2 + 0.009), (0.005, 0.036, 0.004), "iw4-stamp-red")

    # Two chrome rotary knobs (VOLUME / TUNE) below the dial
    for kx in (0.042, 0.095):
        k.cylinder(f"knob_{kx:.3f}", G(kx, 0.048, d / 2 + 0.012), 0.016, 0.016, M("iw4-chrome"), axis="Y", sides=10)
        gbox(f"knob_cap_{kx:.3f}", (kx, 0.048, d / 2 + 0.020), (0.014, 0.014, 0.004), "iw4-fax-dark")

    # Top brushed-chrome handle & angled telescopic aerial
    gbox("handle_l",  (-0.10, h + 0.018, 0), (0.014, 0.036, 0.018), "iw4-chrome")
    gbox("handle_r",  (0.10,  h + 0.018, 0), (0.014, 0.036, 0.018), "iw4-chrome")
    gbox("handle_bar",(0,     h + 0.034, 0), (0.214, 0.014, 0.020), "iw4-fax-dark")
    k.beam("aerial", G(0.11, h, -0.02), G(0.24, h + 0.28, -0.05), 0.006, M("iw4-chrome"), round_=True)
    gcyl("aerial_tip", (0.24, h + 0.275, -0.05), 0.008, 0.014, "iw4-chrome", sides=8)


PROPS = {
    "room.mail-tray":   (build_mail_tray,   "Door-Mat Post & Mail Tray", "Woven coir doormat with oak letter catch-tray and brass POST plate just inside your front door.", "floor centre; front +Z", False),
    "room.fax-machine": (build_fax_machine, "1985 Thermal Desk Fax Machine", "Beige thermal fax machine with telephone handset, keypad, and curling paper roll on an oak side stand.", "floor centre; front +Z", False),
    "room.desk-radio":  (build_desk_radio,  "1983 Transistor Desk Radio", "Walnut-and-chrome portable desk radio with glowing amber tuning dial and telescopic aerial.", "bottom centre; front +Z", False),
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
    print(f"DELIVERY OK {len(results)} props")
