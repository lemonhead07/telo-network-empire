"""Visual Readability & Progressive Story Discovery (PROG1) low-poly 1980s room props.

    blender -b --factory-startup --python tools/models/story.py -- all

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
    "story-pine":    (0.46, 0.30, 0.16),
    "story-cork":    (0.66, 0.50, 0.31),
    "story-cream":   (0.96, 0.94, 0.87),
    "story-header":  (0.14, 0.36, 0.24),
    "story-brass":   (0.82, 0.66, 0.26),
    "story-shade":   (0.12, 0.42, 0.26),
    "story-kraft":   (0.68, 0.52, 0.32),
    "story-wax":     (0.76, 0.14, 0.12),
    "manual-teal":   (0.12, 0.40, 0.44),
    "manual-amber":  (0.92, 0.62, 0.16),
    "manual-pages":  (0.94, 0.91, 0.82),
    "manual-ring":   (0.74, 0.77, 0.80),
})


def build_story_board():
    """Pine-framed 'WHAT'S NEXT' cork story & instruction board with brass reading lamp & sealed envelopes."""
    w, h = 1.04, 1.16
    # Cork back + pine frame (pivot centre-back at z=0, facing +Z)
    gbox("cork", (0, 0, 0.015), (w - 0.06, h - 0.06, 0.024), "story-cork")
    gbox("frame_top", (0, h / 2 - 0.02, 0.022), (w, 0.045, 0.044), "story-pine")
    gbox("frame_bot", (0, -h / 2 + 0.02, 0.022), (w, 0.045, 0.044), "story-pine")
    gbox("frame_l", (-w / 2 + 0.02, 0, 0.022), (0.045, h, 0.044), "story-pine")
    gbox("frame_r", (w / 2 - 0.02, 0, 0.022), (0.045, h, 0.044), "story-pine")

    # Green enamel top title bar with brass corner rivets
    gbox("header", (0, h / 2 - 0.105, 0.032), (w - 0.12, 0.095, 0.012), "story-header")
    for sx in (-w / 2 + 0.09, w / 2 - 0.09):
        gbox(f"rivet_{sx:+.2f}", (sx, h / 2 - 0.105, 0.040), (0.018, 0.018, 0.008), "story-brass")

    # Large pinned cream instruction card in the main area (live Label3D renders cleanly on its face at z=0.042)
    gbox("sheet", (0, 0.06, 0.031), (w - 0.14, 0.68, 0.008), "story-cream")
    for sx in (-0.40, 0.40):
        for sy in (0.37, -0.25):
            gbox(f"pin_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.039), (0.020, 0.020, 0.014), "story-wax")

    # Lower brass clip rail holding two sealed kraft mystery envelopes ("???")
    gbox("rail", (0, -0.34, 0.034), (w - 0.14, 0.018, 0.016), "story-brass")
    for idx, (ex, tilt) in enumerate([(-0.22, 0.04), (0.20, -0.05)]):
        env = gbox(f"env_{idx}", (ex, -0.42, 0.032), (0.32, 0.16, 0.010), "story-kraft")
        env.rotation_euler = (0, 0, tilt)
        gbox(f"seal_{idx}", (ex, -0.42, 0.040), (0.038, 0.038, 0.008), "story-wax")

    # Overhead curved brass banker's reading lamp (mounted on top frame, jutting +Z)
    gbox("lamp_mount", (0, h / 2 + 0.01, 0.03), (0.14, 0.04, 0.04), "story-brass")
    gbox("lamp_arm", (0, h / 2 + 0.06, 0.13), (0.024, 0.024, 0.22), "story-brass")
    gbox("lamp_shade", (0, h / 2 + 0.03, 0.24), (0.34, 0.075, 0.11), "story-shade")
    gbox("lamp_rim", (0, h / 2 - 0.006, 0.24), (0.32, 0.012, 0.095), "story-brass")


def build_field_manual():
    """Teal-and-amber ring-bound 'TELO FIELD MANUAL' resting flat on your desk."""
    # Bottom cover, thick cream page block, top teal cover
    gbox("cover_bot", (0, 0.006, 0), (0.27, 0.010, 0.34), "manual-teal")
    gbox("pages", (0.008, 0.026, 0), (0.245, 0.032, 0.315), "manual-pages")
    gbox("cover_top", (0, 0.046, 0), (0.27, 0.010, 0.34), "manual-teal")
    # Amber spine & front title plate
    gbox("spine", (-0.132, 0.026, 0), (0.018, 0.050, 0.342), "manual-amber")
    gbox("plate", (0.015, 0.053, -0.04), (0.18, 0.006, 0.11), "story-cream")
    gbox("stripe", (0.015, 0.054, 0.07), (0.22, 0.005, 0.024), "manual-amber")
    # Silver binder rings along spine edge + red ribbon bookmark
    for rz in (-0.11, 0.0, 0.11):
        gcyl(f"ring_{rz:+.2f}", (-0.142, 0.010, rz), 0.010, 0.032, "manual-ring", sides=8)
    gbox("ribbon", (0.04, 0.022, 0.185), (0.022, 0.004, 0.065), "story-wax")


def build_guide_plaque():
    """Brass-rimmed laminated quick-reference instruction plaque for the Switchboard & Van."""
    w, h = 0.44, 0.30
    gbox("backing", (0, 0, 0.006), (w, h, 0.010), "story-brass")
    gbox("card", (0, 0, 0.012), (w - 0.024, h - 0.024, 0.006), "story-cream")
    gbox("top_bar", (0, h / 2 - 0.038, 0.016), (w - 0.04, 0.042, 0.004), "manual-teal")
    for sx in (-w / 2 + 0.025, w / 2 - 0.025):
        for sy in (-h / 2 + 0.025, h / 2 - 0.025):
            gbox(f"bolt_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.016), (0.012, 0.012, 0.006), "story-brass")


PROPS = {
    "room.story-board":  (build_story_board,  "What's Next Story & Instruction Board", "Pine-framed cork clue board with brass reading lamp, pinned chapter instructions, and sealed mystery envelopes.", "centre-back; front +Z", False),
    "room.field-manual": (build_field_manual, "TELO Field Instruction Manual", "Teal-and-amber ring-bound company manual that grows with new pages as you unlock chapters.", "bottom centre; front +Z", False),
    "room.guide-plaque": (build_guide_plaque, "Laminated Station Quick-Ref Plaque", "Brass-rimmed cream quick-reference instruction plaque mounted beside the Switchboard and Van kit.", "centre-back; front +Z", False),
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
    print(f"STORY OK {len(results)} props")
