"""RICH6 (11 Core Stand-In Replacements + room.guild-frame) Blender props.

    blender -b --factory-startup --python tools/models/rich6.py -- all

Exports to game/assets/models/<id>.glb and previews to docs/img/props/<id>.jpg.
Godot coordinates via town.py's G()/gbox/gcyl (x right, y up, front faces +Z).
"""
import math
import os
import sys

import bpy
from mathutils import Euler

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl  # noqa: E402

k.PALETTE.update({
    "r6-sheath":      (0.10, 0.11, 0.12),
    "r6-insul":       (0.92, 0.90, 0.84),
    "r6-copper":      (0.84, 0.48, 0.22),
    "r6-rod-yel":     (0.93, 0.74, 0.16),
    "r6-brass":       (0.84, 0.67, 0.26),
    "r6-rubber":      (0.14, 0.15, 0.17),
    "r6-dial":        (0.95, 0.93, 0.86),
    "r6-lead-red":    (0.76, 0.16, 0.14),
    "r6-creosote":    (0.30, 0.22, 0.15),
    "r6-creosote-dk": (0.21, 0.15, 0.10),
    "r6-earth":       (0.34, 0.25, 0.16),
    "r6-steel":       (0.64, 0.67, 0.70),
    "r6-stake":       (0.66, 0.52, 0.34),
    "r6-flag-yel":    (0.94, 0.80, 0.20),
    "r6-cardboard":   (0.64, 0.49, 0.31),
    "r6-strap":       (0.28, 0.21, 0.15),
    "r6-tape":        (0.90, 0.85, 0.58),
    "r6-paper":       (0.95, 0.93, 0.87),
    "r6-damp":        (0.46, 0.49, 0.38),
    "r6-damp-dk":     (0.32, 0.35, 0.27),
    "r6-moss":        (0.34, 0.46, 0.24),
    "r6-gutter":      (0.56, 0.58, 0.60),
    "r6-frog":        (0.30, 0.56, 0.24),
    "r6-water":       (0.34, 0.38, 0.34),
    "r6-crack":       (0.18, 0.17, 0.15),
    "r6-brick":       (0.60, 0.30, 0.23),
    "r6-mortar":      (0.76, 0.73, 0.66),
    "r6-cereal":      (0.92, 0.88, 0.76),
    "r6-cereal-sun":  (0.97, 0.95, 0.87),
    "r6-rule-blue":   (0.24, 0.44, 0.70),
    "r6-concrete":    (0.58, 0.57, 0.53),
    "r6-concrete-dk": (0.46, 0.45, 0.42),
    "r6-mud":         (0.34, 0.31, 0.24),
    "r6-sleeve":      (0.24, 0.26, 0.29),
    "r6-bark":        (0.40, 0.31, 0.23),
    "r6-leaf":        (0.30, 0.44, 0.25),
    "r6-rust":        (0.46, 0.25, 0.16),
    "r6-mahogany":    (0.36, 0.18, 0.12),
    "r6-baize":       (0.13, 0.29, 0.19),
    "r6-chalk":       (0.90, 0.90, 0.86),
})


def _grot(obj, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    """Apply Godot Euler (X, Y, Z in degrees) to a Blender object created via G()."""
    obj.rotation_euler = Euler((math.radians(rx_deg), math.radians(-rz_deg), math.radians(ry_deg)), "XYZ")
    return obj


def build_cable_end():
    """Black armoured cable end (y=0..0.205) with inner white sheath collar and 3 bright twisted copper tips."""
    gcyl("sheath", (0, 0.0, 0), 0.018, 0.155, "r6-sheath", sides=10)
    gcyl("crimp", (0, 0.140, 0), 0.0195, 0.016, "r6-steel", sides=10)
    gcyl("collar", (0, 0.155, 0), 0.013, 0.018, "r6-insul", sides=10)
    for i, (dx, dz) in enumerate(((0.006, 0.0), (-0.005, 0.005), (-0.004, -0.006))):
        k.beam(f"cu_{i}", G(dx * 0.5, 0.170, dz * 0.5), G(dx * 1.4, 0.205, dz * 1.4), 0.0042, M("r6-copper"), round_=True)


def build_rods():
    """Yellow fibreglass duct-rodding cane (y=-0.15..+0.35) with brass screw ferrules and rounded nose bullet."""
    gcyl("ferrule_b", (0, -0.15, 0), 0.014, 0.032, "r6-brass", sides=10)
    gcyl("cane", (0, -0.118, 0), 0.012, 0.416, "r6-rod-yel", sides=10)
    gcyl("ferrule_t", (0, 0.298, 0), 0.0145, 0.030, "r6-brass", sides=10)
    gcyl("bullet", (0, 0.328, 0), 0.0145, 0.022, "r6-brass", sides=10, r2=0.005)


def build_test_clip():
    """1980s handheld trade test meter (0.12x0.16x0.05, origin-centred, front +Z).
    Dial window stays <= z=0.0255 so TestVerb's live _needle (z=0.029) and _lamp (z=0.028) stay crisp!"""
    gbox("bumper", (0, 0, -0.001), (0.122, 0.162, 0.048), "r6-rubber", bevel=0.006)
    gbox("face", (0, 0, 0.021), (0.106, 0.146, 0.008), "r6-sheath")
    # Recessed cream dial window behind z=0.0255
    gbox("dial_bg", (0, 0.028, 0.0238), (0.090, 0.062, 0.0028), "r6-dial")
    gbox("dial_frame_t", (0, 0.061, 0.0250), (0.096, 0.005, 0.003), "r6-steel")
    gbox("dial_frame_b", (0, -0.005, 0.0250), (0.096, 0.005, 0.003), "r6-steel")
    # Subtle red/black scale arc marks
    gbox("scale_arc", (0, 0.044, 0.0252), (0.064, 0.004, 0.0008), "r6-lead-red")
    # Lower-left rotary range selector dial & brass bezel
    k.cylinder("knob_base", G(-0.024, -0.042, 0.025), 0.020, 0.006, M("r6-steel"), axis="Y", sides=12)
    gbox("knob_bar", (-0.024, -0.042, 0.0295), (0.008, 0.030, 0.006), "r6-rubber")
    # Indicator lamp bezel surround (live lamp sits at +0.035, -0.05, +0.028)
    k.cylinder("lamp_rim", G(0.035, -0.050, 0.0250), 0.015, 0.003, M("r6-brass"), axis="Y", sides=10)
    # Red & black crocodile lead stubs emerging on -X edge
    k.beam("lead_red", G(-0.060, -0.018, 0.010), G(-0.088, -0.022, 0.020), 0.006, M("r6-lead-red"), round_=True)
    gbox("clip_red", (-0.092, -0.022, 0.020), (0.024, 0.014, 0.014), "r6-lead-red")
    k.beam("lead_blk", G(-0.060, -0.042, 0.010), G(-0.096, -0.048, 0.020), 0.006, M("r6-sheath"), round_=True)
    gbox("clip_blk", (-0.100, -0.048, 0.020), (0.024, 0.014, 0.014), "r6-sheath")


def build_pole_planted():
    """6.0 m tapered creosote telegraph pole with earth collar, crossarm, steel braces, porcelain insulators & climbing steps."""
    gcyl("earth_collar", (0, -0.04, 0), 0.36, 0.08, "r6-earth", sides=10, r2=0.31)
    gcyl("pole", (0, 0.0, 0), 0.135, 6.0, "r6-creosote", sides=8, r2=0.098)
    gcyl("cap", (0, 5.98, 0), 0.102, 0.05, "r6-creosote-dk", sides=8)
    # Heavy crossarm + diagonal steel braces
    gbox("crossarm", (0, 5.60, 0.08), (1.06, 0.095, 0.095), "r6-creosote-dk")
    gbox("plate", (0, 5.60, 0.132), (0.14, 0.14, 0.018), "r6-steel")
    for sx in (-1, 1):
        k.beam(f"brace_{sx:+d}", G(sx * 0.06, 5.20, 0.08), G(sx * 0.36, 5.56, 0.08), 0.014, M("r6-steel"))
        # Pin insulator: steel stalk + double-skirt porcelain bell
        gcyl(f"pin_{sx:+d}", (sx * 0.40, 5.64, 0.08), 0.014, 0.06, "r6-steel", sides=8)
        gcyl(f"ins_lo_{sx:+d}", (sx * 0.40, 5.69, 0.08), 0.046, 0.036, "r6-insul", sides=10)
        gcyl(f"ins_hi_{sx:+d}", (sx * 0.40, 5.726, 0.08), 0.036, 0.048, "r6-insul", sides=10, r2=0.022)
    # 6 alternating galvanised climbing steps
    for i in range(6):
        sx = -1 if i % 2 == 0 else 1
        y = 2.20 + i * 0.40
        gbox(f"step_shank_{i}", (sx * 0.145, y, 0), (0.16, 0.026, 0.026), "r6-steel")
        gbox(f"step_lip_{i}", (sx * 0.22, y + 0.026, 0), (0.022, 0.056, 0.030), "r6-steel")


def build_route_stake():
    """Chamfered pale-wood survey stake (0.90 m tall) with iron cable hook and yellow raincoat-strip flag."""
    gcyl("tip", (0, 0.0, 0), 0.008, 0.10, "r6-stake", sides=4, r2=0.034)
    gbox("post", (0, 0.49, 0), (0.050, 0.80, 0.050), "r6-stake")
    gbox("head_cap", (0, 0.90, 0), (0.054, 0.022, 0.054), "r6-steel")
    # Iron cable hook near top
    gbox("hook_arm", (0, 0.84, 0.042), (0.022, 0.022, 0.052), "r6-steel")
    gbox("hook_up", (0, 0.865, 0.062), (0.022, 0.050, 0.018), "r6-steel")
    # Fluttering yellow raincoat-strip pennant flag
    flag = gbox("flag", (0.048, 0.72, 0.030), (0.105, 0.115, 0.008), "r6-flag-yel")
    _grot(flag, ry_deg=12.0, rz_deg=-8.0)


def build_wrapped_part():
    """Unit 1x1x1 cardboard Yard parcel (bottom-centre y=0..1.0) scaled dynamically in CarryVerb.cs."""
    gbox("box", (0, 0.50, 0), (0.98, 0.99, 0.98), "r6-cardboard")
    # Reinforced tape seams along top/edges
    gbox("top_seam", (0, 0.996, 0), (0.99, 0.008, 0.10), "r6-tape")
    for sx in (-0.48, 0.48):
        gbox(f"corner_{sx:+.2f}", (sx, 0.50, 0.48), (0.04, 1.00, 0.04), "r6-tape")
    # Criss-cross dark strapping bands
    for sz in (-0.28, 0.28):
        gbox(f"strap_x_{sz:+.2f}", (0, 0.50, sz), (1.00, 1.004, 0.055), "r6-strap")
    gbox("strap_z", (0, 0.50, 0), (0.055, 1.004, 1.00), "r6-strap")
    # White Yard docket sheet on +Z face
    gbox("docket", (0.0, 0.62, 0.496), (0.40, 0.22, 0.008), "r6-paper")
    for li in range(3):
        gbox(f"docket_ln_{li}", (0.0, 0.665 - li * 0.042, 0.501), (0.28 - li * 0.04, 0.018, 0.003), "r6-strap")
    # Sideways red 'THIS WAY UP' charm arrow!
    gbox("arrow_shaft", (-0.28, 0.30, 0.496), (0.14, 0.030, 0.008), "r6-lead-red")
    _grot(gbox("arrow_tip_a", (-0.21, 0.33, 0.496), (0.070, 0.022, 0.008), "r6-lead-red"), rz_deg=-35.0)
    _grot(gbox("arrow_tip_b", (-0.21, 0.27, 0.496), (0.070, 0.022, 0.008), "r6-lead-red"), rz_deg=35.0)


def build_gutter_stain():
    """Top-centre pivot at gutter (y=0 down to -2.60): broken gutter corner, damp moss wall streaks, bucket + frog."""
    # Broken galvanised gutter corner at top
    gbox("gutter_main", (0.0, 0.12, 0.12), (0.42, 0.10, 0.14), "r6-gutter")
    gbox("gutter_lip", (0.0, 0.07, 0.16), (0.44, 0.04, 0.06), "r6-concrete-dk")
    gbox("drop_stub", (0.02, -0.02, 0.10), (0.09, 0.18, 0.09), "r6-gutter")
    # Multi-layered ragged damp grey-green streaks hugging z=0..+0.012
    streaks = (
        ("st_0", 0.0,   -0.65, 0.24, 1.30, 0.006, "r6-damp"),
        ("st_1", 0.11,  -1.10, 0.09, 2.10, 0.007, "r6-damp"),
        ("st_2", -0.11, -0.58, 0.08, 1.15, 0.007, "r6-damp"),
        ("st_3", 0.02,  -1.85, 0.36, 1.45, 0.008, "r6-damp"),
        ("st_4", -0.03, -0.95, 0.07, 1.85, 0.010, "r6-damp-dk"),
        ("st_5", 0.07,  -1.35, 0.05, 1.65, 0.010, "r6-damp-dk"),
    )
    for name, x, y, w, h, d, col in streaks:
        gbox(name, (x, y, d * 0.5), (w, h, d), col)
    # Moss cushion pooling at foot of wall
    gbox("moss_a", (0.02, -2.42, 0.008), (0.54, 0.34, 0.016), "r6-moss")
    gbox("moss_b", (-0.16, -2.50, 0.012), (0.28, 0.18, 0.024), "r6-moss")
    # Galvanised catch bucket half full of rainwater + tiny frog perched on rim
    gcyl("bucket_body", (0.02, -2.60, 0.22), 0.115, 0.24, "r6-gutter", sides=10, r2=0.145)
    gcyl("bucket_water", (0.02, -2.44, 0.22), 0.132, 0.012, "r6-water", sides=10)
    gbox("frog_body", (0.14, -2.35, 0.22), (0.052, 0.034, 0.060), "r6-frog")
    gbox("frog_head", (0.14, -2.33, 0.252), (0.038, 0.026, 0.030), "r6-frog")


def build_cracked_render():
    """Thin wall-hugging zig-zag render crack + lower-right spalled brick patch (top pivot at (0,0,0))."""
    pts = [(0.0, 0.0), (0.12, -0.22), (0.05, -0.45), (0.18, -0.70), (0.10, -1.00)]
    for i in range(len(pts) - 1):
        ax, ay = pts[i]
        bx, by = pts[i + 1]
        k.beam(f"crack_{i}", G(ax, ay, 0.005), G(bx, by, 0.005), 0.013, M("r6-crack"))
    # Hairline branch off middle zig-zag
    k.beam("crack_br", G(0.12, -0.22, 0.005), G(0.24, -0.34, 0.005), 0.008, M("r6-crack"))
    # Spalled render patch exposing clay bricks & pale mortar
    gbox("mortar_bg", (0.30, -1.28, 0.003), (0.36, 0.26, 0.006), "r6-mortar")
    for row in range(3):
        off = 0.055 if row % 2 == 1 else 0.0
        for col in range(2):
            gbox(f"brick_{row}_{col}", (0.20 + col * 0.14 + off, -1.20 - row * 0.075, 0.0075), (0.118, 0.055, 0.006), "r6-brick")
    # Pencilled year check marks beside crack (charm detail)
    gbox("mark_1", (-0.08, -0.22, 0.006), (0.06, 0.008, 0.004), "r6-crack")
    gbox("mark_2", (-0.06, -0.45, 0.006), (0.06, 0.008, 0.004), "r6-crack")


def build_repairs_card():
    """A5 cereal-box repairs window card (0.148x0.21, bottom-centre, front +Z <= z=0.0022 for Label3D)."""
    W, H = 0.148, 0.210
    gbox("card", (0, H / 2, 0.0005), (W, H, 0.0026), "r6-cereal")
    # Sun-faded left margin strip
    gbox("faded", (-W * 0.32, H / 2, 0.0019), (W * 0.36, H - 0.002, 0.0005), "r6-cereal-sun")
    # 4 corner yellowed sticky-tape strips
    for sx in (-1, 1):
        for sy in (-1, 1):
            tape = gbox(f"tape_{sx:+d}_{sy:+d}", (sx * (W / 2 - 0.008), H / 2 + sy * (H / 2 - 0.008), 0.0024), (0.032, 0.011, 0.0006), "r6-tape")
            _grot(tape, rz_deg=24.0 * sx * sy)


def build_price_card():
    """A5 ruled white index card (0.148x0.21, bottom-centre, front +Z <= z=0.0022 for Label3D)."""
    W, H = 0.148, 0.210
    gbox("card", (0, H / 2, 0.0005), (W, H, 0.0026), "r6-paper")
    # Blue horizontal header rule & faint index lines (clear behind Label3D at z=0.0038)
    gbox("rule_hdr", (0, H - 0.060, 0.0019), (W * 0.84, 0.0022, 0.0005), "r6-rule-blue")
    for li in range(3):
        gbox(f"rule_{li}", (0, H - 0.095 - li * 0.028, 0.0019), (W * 0.78, 0.0010, 0.0004), "r6-rule-blue")
    # Top corner tape tabs
    for sx in (-1, 1):
        tape = gbox(f"tape_{sx:+d}", (sx * (W / 2 - 0.008), H - 0.008, 0.0024), (0.030, 0.011, 0.0006), "r6-tape")
        _grot(tape, rz_deg=-18.0 * sx)


def build_storm_pit():
    """Concrete cable pit (1.4x0.25x1.2, centre ground pivot) matching Storms.cs / ProjectSiteView exactly."""
    # Curb walls & muddy water floor
    gbox("wall_n", (0, 0.09, -0.55), (1.36, 0.18, 0.13), "r6-concrete")
    gbox("wall_s", (0, 0.09, 0.55), (1.36, 0.18, 0.13), "r6-concrete")
    gbox("wall_w", (-0.62, 0.09, 0), (0.13, 0.18, 0.98), "r6-concrete")
    gbox("wall_e", (0.62, 0.09, 0), (0.13, 0.18, 0.98), "r6-concrete")
    gbox("water", (0, 0.018, 0), (1.12, 0.03, 0.98), "r6-mud")
    # Chalk tally marks inside north rim (charm detail)
    for ti in range(4):
        gbox(f"chalk_{ti}", (0.28 + ti * 0.032, 0.13, -0.482), (0.009, 0.065, 0.005), "r6-chalk")

    # Dragged-off concrete pit lid resting to the east + iron key + tiny frog
    lid_grp = bpy.data.objects.new("lid_group", None)
    lid_grp.location = G(1.55, 0.02, 0.15)
    _grot(lid_grp, rx_deg=0.0, ry_deg=20.0, rz_deg=4.5)
    bpy.context.collection.objects.link(lid_grp)

    for obj in (
        gbox("lid_slab", (0, 0.03, 0), (1.20, 0.06, 0.90), "r6-concrete-dk"),
        gbox("lid_slot", (0, 0.064, 0), (0.50, 0.012, 0.08), "r6-rubber"),
        k.beam("lid_key", G(-0.22, 0.085, 0.16), G(0.10, 0.085, 0.24), 0.014, M("r6-rust"), round_=True),
        gbox("lid_frog", (0.34, 0.080, -0.18), (0.062, 0.042, 0.070), "r6-frog"),
        gbox("lid_frog_hd", (0.34, 0.098, -0.145), (0.044, 0.028, 0.032), "r6-frog"),
    ):
        obj.parent = lid_grp

    # Incoming armoured cable along floor & cream terminal block on north wall
    gbox("cable_main", (0, 0.08, -0.10), (1.32, 0.058, 0.058), "r6-sheath")
    gbox("term_block", (-0.25, 0.22, -0.46), (0.34, 0.16, 0.055), "r6-insul")
    gbox("term_brass", (-0.25, 0.22, -0.428), (0.28, 0.034, 0.018), "r6-brass")

    # Step 1 visibility swaps matching ProjectSiteView ("hidden-after-1-*" / "shown-after-1-*")
    gbox("hidden-after-1-joint_body", (0.15, 0.10, -0.10), (0.24, 0.10, 0.10), "r6-sheath")
    gbox("hidden-after-1-joint_cu", (0.15, 0.16, -0.06), (0.10, 0.045, 0.045), "r6-copper")

    gbox("shown-after-1-sleeve_body", (0.15, 0.10, -0.10), (0.32, 0.125, 0.125), "r6-sleeve")
    gbox("shown-after-1-sleeve_band", (0.15, 0.10, -0.10), (0.048, 0.135, 0.135), "r6-flag-yel")

    br = bpy.data.objects.new("hidden-after-1-branch", None)
    br.location = G(-0.20, 0.02, 0.35)
    _grot(br, ry_deg=23.0)
    bpy.context.collection.objects.link(br)
    for obj in (
        gbox("hidden-after-1-branch_log", (0, 0.12, 0), (2.35, 0.115, 0.115), "r6-bark"),
        gbox("hidden-after-1-branch_twig", (0.68, 0.18, 0.25), (0.72, 0.06, 0.06), "r6-bark"),
        gbox("hidden-after-1-branch_leaf_a", (1.05, 0.22, 0.38), (0.50, 0.18, 0.40), "r6-leaf"),
        gbox("hidden-after-1-branch_leaf_b", (-0.88, 0.20, -0.20), (0.42, 0.16, 0.35), "r6-leaf"),
    ):
        obj.parent = br

    # Exact work-point empties matching Storms.cs
    for name, at in (
        ("wp-s0-01-clip", (-0.25, 0.22, -0.42)),
        ("wp-s1-01-cut", (0.05, 0.14, -0.04)),
        ("wp-s1-02-tape", (0.20, 0.14, -0.04)),
        ("wp-s1-03-screw", (0.30, 0.12, -0.04)),
        ("wp-s2-01-clip", (-0.25, 0.22, -0.42)),
    ):
        emp = bpy.data.objects.new(name, None)
        emp.location = G(*at)
        bpy.context.collection.objects.link(emp)


def build_guild_frame():
    """Mahogany & brass Trade Guild Certificates display frame (0.96x0.42x0.036, back z=0, front +Z).
    4 green baize recesses at x=-0.33, -0.11, +0.11, +0.33 with front at z=0.014 for dynamic parchment cards."""
    W, H = 0.96, 0.42
    # Backboard & 4 recessed baize mats (front at z=0.014)
    gbox("back", (0, 0, 0.004), (W - 0.04, H - 0.04, 0.008), "r6-mahogany")
    for idx, rx in enumerate((-0.33, -0.11, 0.11, 0.33)):
        gbox(f"baize_{idx}", (rx, -0.018, 0.011), (0.190, 0.286, 0.006), "r6-baize")
        gbox(f"divider_{idx}", (rx, -0.018, 0.015), (0.198, 0.294, 0.004), "r6-brass")
        gbox(f"inner_{idx}", (rx, -0.018, 0.0165), (0.184, 0.280, 0.002), "r6-baize")
    # Outer bevelled mahogany frame rails
    gbox("rail_t", (0, H / 2 - 0.018, 0.018), (W, 0.036, 0.036), "r6-mahogany")
    gbox("rail_b", (0, -H / 2 + 0.018, 0.018), (W, 0.036, 0.036), "r6-mahogany")
    gbox("rail_l", (-W / 2 + 0.018, 0, 0.018), (0.036, H - 0.072, 0.036), "r6-mahogany")
    gbox("rail_r", (W / 2 - 0.018, 0, 0.018), (0.036, H - 0.072, 0.036), "r6-mahogany")
    # Top engraved brass header plaque
    gbox("hdr_plate", (0, H / 2 - 0.046, 0.022), (0.44, 0.040, 0.010), "r6-brass")
    # Brass corner L-brackets
    for sx in (-1, 1):
        for sy in (-1, 1):
            gbox(f"br_h_{sx:+d}_{sy:+d}", (sx * (W / 2 - 0.036), sy * (H / 2 - 0.016), 0.0365), (0.072, 0.022, 0.004), "r6-brass")
            gbox(f"br_v_{sx:+d}_{sy:+d}", (sx * (W / 2 - 0.016), sy * (H / 2 - 0.036), 0.0365), (0.022, 0.072, 0.004), "r6-brass")


PROPS = {
    "piece.cable-end":      (build_cable_end,      "Armoured cable end",           "Black sheath with crimped collar, white inner sleeve and 3 bright twisted copper wire tips.", "bottom centre; y=0..0.205", False),
    "piece.rods":           (build_rods,           "Yellow duct-rodding cane",     "Fibreglass duct rod with brass screw ferrules and rounded brass nose bullet.", "y=-0.15..0.35", False),
    "piece.test-clip":      (build_test_clip,      "Handheld trade test meter",    "Black 1980s meter with bumper case, recessed dial behind z=0.0255, rotary knob and croc leads.", "centre; face +Z", False),
    "piece.pole-planted":   (build_pole_planted,   "Planted telegraph pole",       "6 m tapered creosote pole with earth collar, crossarm, steel braces, insulators and 6 climbing steps.", "bottom centre; y=0", False),
    "piece.route-stake":    (build_route_stake,    "Route marker survey stake",    "Chamfered pale-wood stake with iron cable hook and fluttering yellow raincoat-strip pennant flag.", "bottom centre; y=0", False),
    "piece.wrapped-part":   (build_wrapped_part,   "Wrapped Yard project parcel",  "Unit 1x1x1 brown cardboard parcel with dark strapping, docket sheet and sideways red arrow.", "bottom centre; y=0..1.0", False),
    "house.gutter-stain":   (build_gutter_stain,   "Leaking gutter damp stain",    "Broken gutter corner above ragged moss streaks, wall-foot moss and rainwater bucket with frog.", "top centre at gutter y=0", False),
    "house.cracked-render": (build_cracked_render, "Cracked render wall tell",     "Zig-zag charcoal wall crack, pencil year marks and spalled patch exposing clay bricks and mortar.", "top of crack; face +Z", False),
    "shop.repairs-card":    (build_repairs_card,   "Sol's repairs window card",    "A5 cereal-box card with sun-faded left margin and 4 angled sticky-tape corner tabs (face <= z=0.0022).", "bottom centre; face +Z", False),
    "shop.price-card":      (build_price_card,     "Sol's modem price card",       "A5 white ruled index card with blue header rule and 2 top tape tabs (face <= z=0.0022).", "bottom centre; face +Z", False),
    "site.storm-pit":       (build_storm_pit,      "Town storm-damaged cable pit", "Concrete pit, muddy floor, chalk tally, lid with frog, terminal block, joint/sleeve/branch swaps & wp-* empties.", "ground centre; y=0", False),
    "room.guild-frame":     (build_guild_frame,    "Trade Guild certificate frame","Mahogany-and-brass 4-slot diploma frame with recessed green baize mats for earned guild certificates.", "centre; back z=0, face +Z", False),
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
    print(f"RICH6 OK {len(results)} props")
