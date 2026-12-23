"""FULL1 (Final 9 Keepsakes -> FALLBACKS 0 + 6 Act 6-8 Landmark/Tool Props) Blender models.

    blender -b --factory-startup --python tools/models/full1.py -- all

Exports to game/assets/models/<id>.glb and previews to docs/img/props/<id>.jpg.
Godot coordinates via town.py's G()/gbox/gcyl (x right, y up, front faces +Z).
Spec: docs/props/full1.json (D80 visual-first brief).
"""
import math
import os
import sys

import bpy
from mathutils import Euler

sys.path.insert(0, os.path.dirname(__file__))
import _kit as k  # noqa: E402
import town as t  # noqa: E402
from town import G, M, gbox, gcyl, label  # noqa: E402

k.PALETTE.update({
    "f1-glass-tint":       (0.76, 0.87, 0.85),
    "f1-red-gingham":      (0.76, 0.16, 0.16),
    "f1-gingham-white":    (0.95, 0.93, 0.88),
    "f1-tar-black":        (0.09, 0.09, 0.10),
    "f1-copper-wire":      (0.84, 0.48, 0.22),
    "f1-paper-cream":      (0.94, 0.91, 0.82),
    "f1-marmalade":        (0.86, 0.48, 0.12),
    "f1-frog-smudge":      (0.42, 0.56, 0.34),
    "f1-bakelite-cream":   (0.87, 0.82, 0.69),
    "f1-brass-bright":     (0.91, 0.75, 0.30),
    "f1-brass-dull":       (0.64, 0.52, 0.24),
    "f1-brass-patina":     (0.56, 0.48, 0.25),
    "f1-steel-dark":       (0.26, 0.28, 0.30),
    "f1-enamel-dark":      (0.14, 0.16, 0.20),
    "f1-sulphur-yellow":   (0.97, 0.84, 0.18),
    "f1-feather-white":    (0.96, 0.95, 0.91),
    "f1-wood-oak":         (0.54, 0.38, 0.22),
    "f1-wood-base":        (0.38, 0.26, 0.16),
    "f1-card-kraft":       (0.66, 0.52, 0.34),
    "f1-crayon-blue":      (0.24, 0.46, 0.78),
    "f1-crayon-red":       (0.84, 0.20, 0.18),
    "f1-crayon-yellow":    (0.94, 0.78, 0.18),
    "f1-carbon-blue":      (0.76, 0.83, 0.95),
    "f1-ink-navy":         (0.15, 0.20, 0.36),
    "f1-steel-clip":       (0.74, 0.76, 0.78),
    "f1-gum-bark":         (0.76, 0.72, 0.64),
    "f1-wood-heart":       (0.74, 0.56, 0.38),
    "f1-wood-ring":        (0.58, 0.41, 0.25),
    "f1-ink-dark":         (0.18, 0.16, 0.14),
    "f1-sheath-black":     (0.10, 0.11, 0.12),
    "f1-copper-core":      (0.86, 0.50, 0.22),
    "f1-steel-armour":     (0.62, 0.64, 0.67),
    "f1-tooth-ivory":      (0.95, 0.93, 0.85),
    "f1-tartan-red":       (0.68, 0.14, 0.14),
    "f1-tartan-green":     (0.14, 0.36, 0.20),
    "f1-tartan-gold":      (0.88, 0.74, 0.24),
    "f1-steel-cup":        (0.76, 0.78, 0.80),
    "f1-rubber-black":     (0.14, 0.15, 0.16),
    "f1-felt-navy":        (0.14, 0.22, 0.36),
    "f1-orange-telo":      (0.90, 0.42, 0.12),
    "f1-nez-blue":         (0.16, 0.30, 0.52),
    "f1-rubber-yellow":    (0.93, 0.76, 0.14),
    "f1-plastic-charcoal": (0.20, 0.22, 0.25),
    "f1-lcd-green":        (0.58, 0.72, 0.52),
    "f1-steel-whip":       (0.72, 0.74, 0.76),
    "f1-panel-white":      (0.91, 0.90, 0.86),
    "f1-solar-blue":       (0.14, 0.26, 0.48),
    "f1-solar-grid":       (0.74, 0.80, 0.86),
    "f1-steel-galv":       (0.66, 0.69, 0.72),
    "f1-louvre-dark":      (0.24, 0.26, 0.29),
    "f1-cabinet-slate":    (0.34, 0.38, 0.42),
    "f1-concrete-plinth":  (0.60, 0.59, 0.55),
    "f1-led-green":        (0.24, 0.90, 0.36),
    "f1-led-amber":        (0.96, 0.68, 0.14),
    "f1-fibre-yellow":     (0.95, 0.84, 0.16),
    "f1-radome-white":     (0.93, 0.93, 0.91),
    "f1-sensor-teal":      (0.20, 0.56, 0.58),
    "f1-iron-weathered":   (0.28, 0.31, 0.30),
    "f1-rust":             (0.48, 0.26, 0.16),
})


def _grot(obj, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    """Apply Godot Euler (X, Y, Z in degrees) to a Blender object created via G()."""
    obj.rotation_euler = Euler((math.radians(rx_deg), math.radians(-rz_deg), math.radians(ry_deg)), "XYZ")
    return obj


def _empty(name, at, parent=None):
    emp = bpy.data.objects.new(name, None)
    emp.location = G(*at)
    bpy.context.collection.objects.link(emp)
    if parent is not None:
        emp.parent = parent
    return emp


def _translucent_glass(name="f1-glass-tint", alpha=0.32):
    m = M(name, rough=0.14)
    m.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = alpha
    if hasattr(m, "blend_method"):
        m.blend_method = "BLEND"
    r, g, b = k.PALETTE[name]
    m.diffuse_color = (k.srgb_to_linear(r), k.srgb_to_linear(g), k.srgb_to_linear(b), alpha)
    return m


# ================================================================================================
#  FINAL 9 KEEPSAKES (bottom-centre pivot y=0, +Z front -> FALLBACKS 0)
# ================================================================================================

def build_joint_jar():
    """keep.joint-jar: NezTel's wet black 1977 buried joint inside a glass jam jar with gingham lid & frog smudge."""
    _translucent_glass("f1-glass-tint", alpha=0.30)

    # Interior wet black tarred cable joint & poking copper pairs (built first so visible through glass)
    gcyl("joint_lower", (0.0, 0.012, 0.0), 0.020, 0.044, "f1-tar-black", sides=10, r2=0.024)
    gcyl("joint_lump", (0.002, 0.052, -0.002), 0.025, 0.026, "f1-tar-black", sides=10, r2=0.017)
    gbox("joint_tape_band", (0.0, 0.056, 0.0), (0.046, 0.016, 0.046), "f1-rubber-black")
    for i, (ax, az, bx, bz, by) in enumerate((
        (-0.008, 0.004, -0.018, 0.010, 0.095),
        (0.006, -0.004, 0.016, 0.008, 0.098),
        (0.000, 0.008, -0.004, 0.018, 0.092),
        (0.010, 0.006, 0.020, -0.010, 0.088),
    )):
        k.beam(f"cu_{i}", G(ax, 0.072, az), G(bx, by, bz), 0.0036, M("f1-copper-wire"), round_=True)

    # Translucent glass jar body + thicker glass foot ring & shoulder
    gcyl("jar_foot", (0, 0.0, 0), 0.042, 0.008, "f1-glass-tint", sides=12)
    gcyl("jar_wall", (0, 0.008, 0), 0.044, 0.088, "f1-glass-tint", sides=12)
    gcyl("jar_shoulder", (0, 0.096, 0), 0.044, 0.014, "f1-glass-tint", sides=12, r2=0.035)
    gcyl("jar_neck", (0, 0.110, 0), 0.035, 0.010, "f1-glass-tint", sides=12)

    # Red-and-white gingham cloth jar cover + butcher's twine tie
    gcyl("lid_cap", (0, 0.114, 0), 0.041, 0.016, "f1-red-gingham", sides=12, r2=0.039)
    # Clean flush white gingham cross-check bands across top and skirt
    for a_deg in (0, 90):
        b = gbox(f"gingham_top_{a_deg}", (0, 0.1235, 0), (0.072, 0.014, 0.014), "f1-gingham-white")
        _grot(b, ry_deg=a_deg)
    gcyl("lid_skirt", (0, 0.110, 0), 0.0425, 0.006, "f1-red-gingham", sides=12)
    gcyl("twine_tie", (0, 0.112, 0), 0.0432, 0.004, "f1-paper-cream", sides=12)

    # Charm 1: frog-shaped olive smudge on the front (+Z) glass
    gbox("frog_body", (0.006, 0.056, 0.045), (0.018, 0.015, 0.002), "f1-frog-smudge")
    gbox("frog_eye_l", (0.001, 0.065, 0.0455), (0.006, 0.006, 0.002), "f1-frog-smudge")
    gbox("frog_eye_r", (0.011, 0.065, 0.0455), (0.006, 0.006, 0.002), "f1-frog-smudge")
    gbox("frog_leg_l", (-0.005, 0.050, 0.045), (0.008, 0.006, 0.002), "f1-frog-smudge")
    gbox("frog_leg_r", (0.017, 0.050, 0.045), (0.008, 0.006, 0.002), "f1-frog-smudge")

    # Charm 2: half-peeled marmalade label on the back (-Z) with curled corner
    gbox("label_back", (-0.006, 0.048, -0.0445), (0.040, 0.044, 0.002), "f1-paper-cream")
    gbox("label_marm", (-0.006, 0.054, -0.0458), (0.034, 0.014, 0.0015), "f1-marmalade")
    peel = gbox("label_peel", (0.022, 0.048, -0.047), (0.022, 0.042, 0.002), "f1-paper-cream")
    _grot(peel, ry_deg=-34.0, rz_deg=5.0)


def build_party_bell():
    """keep.party-bell: NezTel's cream bakelite twin-gong extension bell (y=0 bottom centre, +Z front, back plate z=-0.04).
    Includes child empty wp-s0-01-clip at (0, -0.05, 0.04) for dual-use quest-party-line wall stage."""
    # Make left brass noticeably brighter/shinier than tarnished right brass
    M("f1-brass-bright", rough=0.22, metal=0.78)
    M("f1-brass-dull", rough=0.62, metal=0.40)

    # Flat rear mounting plate at z=-0.04 (flush against wall when mounted)
    gbox("backplate", (0, 0.080, -0.038), (0.218, 0.156, 0.004), "f1-steel-dark")
    # Cream bakelite moulded housing box (0.214 x 0.152 x 0.054)
    gbox("housing", (0, 0.080, -0.009), (0.214, 0.152, 0.054), "f1-bakelite-cream", bevel=0.005)
    # Recessed lower brass/enamel maker strip
    gbox("badge_bg", (0, 0.022, 0.019), (0.092, 0.018, 0.004), "f1-enamel-dark")
    gbox("badge_trim", (0, 0.022, 0.0215), (0.068, 0.006, 0.002), "f1-brass-bright")

    # Top twin binding terminal posts
    for sx in (-0.040, 0.040):
        gcyl(f"term_post_{sx:+.2f}", (sx, 0.155, -0.008), 0.008, 0.012, "f1-brass-dull", sides=8)
        gcyl(f"term_nut_{sx:+.2f}", (sx, 0.163, -0.008), 0.010, 0.005, "f1-brass-bright", sides=6)

    # Twin brass dome gongs (left mirror-bright from silencing fingers, right dull tarnished)
    for tag, sx, col in (("l_bright", -0.054, "f1-brass-bright"), ("r_dull", 0.054, "f1-brass-dull")):
        k.cylinder(f"gong_base_{tag}", G(sx, 0.092, 0.024), 0.044, 0.014, M(col), axis="Y", sides=14)
        k.cone(f"gong_dome_{tag}", G(sx, 0.092, 0.036), 0.042, 0.022, 0.012, M(col), sides=14, rot=(math.pi / 2, 0, 0))
        k.cylinder(f"gong_cap_{tag}", G(sx, 0.092, 0.042), 0.011, 0.006, M("f1-steel-dark"), axis="Y", sides=8)

    # Central striker clapper rod & hammer head between the gongs
    gbox("striker_slot", (0, 0.056, 0.020), (0.014, 0.030, 0.006), "f1-steel-dark")
    k.beam("striker_rod", G(0, 0.054, 0.026), G(0.004, 0.096, 0.032), 0.006, M("f1-steel-clip"), round_=True)
    k.cylinder("striker_head", G(0.004, 0.098, 0.033), 0.011, 0.010, M("f1-brass-bright"), axis="Y", sides=10)

    # Bottom terminal clip empty for quest-party-line test set
    _empty("wp-s0-01-clip", (0.0, -0.05, 0.04))


def build_crest_feather():
    """keep.crest-feather: Gerald the cockatoo's sulphur-yellow curved crest feather in a small wooden pin block."""
    # Chamfered oak pin block plinth (0.05 x 0.024 x 0.05)
    gbox("plinth", (0, 0.012, 0), (0.050, 0.024, 0.050), "f1-wood-oak", bevel=0.003)
    gcyl("pin_collar", (0, 0.024, 0), 0.009, 0.008, "f1-brass-bright", sides=8)

    # White quill shaft & downy base fluff (with tiny chewed notch near y=0.044)
    k.beam("quill_lo", G(0, 0.028, 0), G(0.002, 0.052, -0.004), 0.0045, M("f1-feather-white"), round_=True)
    gbox("down_l", (-0.007, 0.045, -0.002), (0.012, 0.024, 0.005), "f1-feather-white")
    # Chewed right lower edge (shorter notched barb)
    gbox("down_r_lo", (0.005, 0.038, -0.002), (0.008, 0.010, 0.005), "f1-feather-white")
    gbox("down_r_hi", (0.007, 0.054, -0.003), (0.010, 0.012, 0.005), "f1-feather-white")

    # Sweeping curved sulphur-yellow crest plume (curves up and curls gracefully forward at crown)
    segs = (
        ("plume_0", (0.001, 0.068, -0.006), (0.024, 0.032, 0.005), -10.0, 0.0, -4.0),
        ("plume_1", (0.003, 0.094, -0.010), (0.028, 0.034, 0.005), -4.0,  0.0, -7.0),
        ("plume_2", (0.006, 0.120, -0.008), (0.026, 0.032, 0.005), 14.0,  0.0, -5.0),
        ("plume_3", (0.009, 0.142, 0.002),  (0.020, 0.026, 0.0045), 34.0, 0.0, -3.0),
        ("plume_tip", (0.010, 0.155, 0.014), (0.011, 0.018, 0.004), 56.0, 0.0, 0.0),
    )
    for name, pos, sz, rx, ry, rz in segs:
        _grot(gbox(name, pos, sz, "f1-sulphur-yellow"), rx_deg=rx, ry_deg=ry, rz_deg=rz)
    # Pale feather rachis spine running along the inner curve
    k.beam("rachis_1", G(0.001, 0.052, -0.004), G(0.005, 0.108, -0.009), 0.003, M("f1-feather-white"), round_=True)
    k.beam("rachis_2", G(0.005, 0.108, -0.009), G(0.009, 0.146, 0.004), 0.0025, M("f1-feather-white"), round_=True)


def build_child_drawing():
    """keep.child-drawing: Cream crayon drawing of smiling switchboard in a folded kraft cardboard easel frame."""
    # Tilted frame group leaning back 12 deg so it stands naturally on the shelf
    grp = _empty("easel_tilt", (0, 0.0, 0.010))
    _grot(grp, rx_deg=-12.0)

    # Outer folded kraft cardboard frame (0.16 x 0.12)
    parts = [
        gbox("frame_back", (0, 0.060, 0.0), (0.160, 0.120, 0.006), "f1-card-kraft"),
        gbox("frame_t", (0, 0.114, 0.005), (0.160, 0.012, 0.006), "f1-card-kraft"),
        gbox("frame_b", (0, 0.006, 0.005), (0.160, 0.012, 0.006), "f1-card-kraft"),
        gbox("frame_l", (-0.074, 0.060, 0.005), (0.012, 0.096, 0.006), "f1-card-kraft"),
        gbox("frame_r", (0.074, 0.060, 0.005), (0.012, 0.096, 0.006), "f1-card-kraft"),
        # Cream drawing paper sheet
        gbox("paper", (0, 0.060, 0.0045), (0.138, 0.098, 0.0025), "f1-paper-cream"),
        # Crayon switchboard outline in blue
        gbox("sw_top", (0, 0.090, 0.0068), (0.088, 0.007, 0.0018), "f1-crayon-blue"),
        gbox("sw_bot", (0, 0.028, 0.0068), (0.088, 0.007, 0.0018), "f1-crayon-blue"),
        gbox("sw_l", (-0.041, 0.059, 0.0068), (0.007, 0.060, 0.0018), "f1-crayon-blue"),
        gbox("sw_r", (0.041, 0.059, 0.0068), (0.007, 0.060, 0.0018), "f1-crayon-blue"),
        # Charm: two bright red crayon jack-holes drawn as eyes
        gbox("eye_l", (-0.018, 0.072, 0.0074), (0.014, 0.014, 0.002), "f1-crayon-red"),
        gbox("eye_r", (0.018, 0.072, 0.0074), (0.014, 0.014, 0.002), "f1-crayon-red"),
        # Wobbly yellow/blue crayon cord-loop smile
        gbox("smile_mid", (0, 0.042, 0.0074), (0.026, 0.006, 0.0018), "f1-crayon-yellow"),
        _grot(gbox("smile_l", (-0.018, 0.048, 0.0074), (0.016, 0.006, 0.0018), "f1-crayon-yellow"), rz_deg=-35.0),
        _grot(gbox("smile_r", (0.018, 0.048, 0.0074), (0.016, 0.006, 0.0018), "f1-crayon-yellow"), rz_deg=35.0),
        # Trailing crayon plug cord + little yellow sun in upper corner
        gbox("cord_loop", (0.051, 0.045, 0.0070), (0.012, 0.005, 0.0015), "f1-crayon-red"),
        gbox("sun", (-0.056, 0.095, 0.0070), (0.014, 0.014, 0.0015), "f1-crayon-yellow"),
    ]
    for p in parts:
        p.parent = grp

    # Rear cardboard prop leg touching y=0 cleanly behind the tilted frame
    leg = gbox("easel_leg", (0, 0.036, -0.022), (0.036, 0.074, 0.005), "f1-card-kraft")
    _grot(leg, rx_deg=24.0)


def build_logbook_page():
    """keep.logbook-page: Pale blue carbon-copy log sheet held by a silver bulldog clip on a tilted wooden desk stand."""
    # Wooden desk base (y=0..0.014)
    gbox("stand_base", (0, 0.007, 0.0), (0.116, 0.014, 0.042), "f1-wood-base", bevel=0.002)
    gbox("stand_groove", (0, 0.015, 0.004), (0.118, 0.006, 0.008), "f1-wood-oak")

    grp = _empty("sheet_tilt", (0, 0.012, 0.006))
    _grot(grp, rx_deg=-10.0)
    parts = [
        # Thin wood backing card + pale blue carbon sheet
        gbox("backboard", (0, 0.070, -0.003), (0.114, 0.136, 0.004), "f1-wood-oak"),
        gbox("carbon_sheet", (0, 0.072, 0.0005), (0.110, 0.134, 0.0025), "f1-carbon-blue"),
        # Vertical timestamp column rule
        gbox("col_rule", (-0.026, 0.070, 0.0024), (0.0022, 0.120, 0.001), "f1-ink-navy"),
        # Header underline
        gbox("hdr_rule", (0.0, 0.120, 0.0024), (0.096, 0.0026, 0.001), "f1-ink-navy"),
    ]
    # Ruled timestamp log lines
    for i in range(5):
        y = 0.104 - i * 0.016
        parts.append(gbox(f"ts_{i}", (-0.040, y, 0.0025), (0.020, 0.0032, 0.001), "f1-ink-navy"))
        parts.append(gbox(f"ln_{i}", (0.012, y, 0.0025), (0.064 - (i % 2) * 0.010, 0.0032, 0.001), "f1-ink-navy"))
    # Charm: heavier final ink stroke at the bottom ("silence. Phone company attended.")
    parts.append(gbox("final_stroke", (0.0, 0.022, 0.0027), (0.092, 0.0068, 0.0015), "f1-ink-navy"))

    # Silver bulldog clip at top centre
    parts.extend([
        gbox("clip_jaw_f", (0, 0.136, 0.0055), (0.040, 0.018, 0.004), "f1-steel-clip"),
        gbox("clip_jaw_b", (0, 0.136, -0.0075), (0.040, 0.018, 0.004), "f1-steel-clip"),
        k.cylinder("clip_barrel", G(0, 0.144, -0.001), 0.006, 0.042, M("f1-steel-clip"), axis="X", sides=8),
        _grot(gbox("clip_ear_f", (0, 0.151, 0.007), (0.024, 0.016, 0.0025), "f1-steel-clip"), rx_deg=24.0),
        _grot(gbox("clip_ear_b", (0, 0.151, -0.009), (0.024, 0.016, 0.0025), "f1-steel-clip"), rx_deg=-24.0),
    ])
    for p in parts:
        p.parent = grp


def build_branch_slice():
    """keep.branch-slice: Thick circular eucalyptus cross-section standing upright on flat bevel with rings & radial split."""
    cy = 0.056
    # Flat resting foot bevel so it stands securely on y=0
    gbox("foot_bevel", (0, 0.006, 0), (0.064, 0.012, 0.034), "f1-gum-bark")
    # Outer pale gum bark disc (axis along Godot Z -> Blender Y)
    k.cylinder("bark_disc", G(0, cy, 0), 0.059, 0.034, M("f1-gum-bark"), axis="Y", sides=14)
    # Warm eucalyptus heartwood face + concentric growth rings on both front & back
    for sz in (-1, 1):
        zf = sz * 0.0172
        k.cylinder(f"heart_{sz:+d}", G(0, cy, zf), 0.052, 0.002, M("f1-wood-heart"), axis="Y", sides=14)
        k.cylinder(f"ring1_{sz:+d}", G(0, cy, zf + sz * 0.0008), 0.040, 0.0014, M("f1-wood-ring"), axis="Y", sides=12)
        k.cylinder(f"ring2_{sz:+d}", G(0, cy, zf + sz * 0.0013), 0.031, 0.0012, M("f1-wood-heart"), axis="Y", sides=12)
        k.cylinder(f"ring3_{sz:+d}", G(0, cy, zf + sz * 0.0017), 0.020, 0.0010, M("f1-wood-ring"), axis="Y", sides=10)
        k.cylinder(f"pith_{sz:+d}",  G(0, cy, zf + sz * 0.0021), 0.008, 0.0010, M("f1-ink-dark"), axis="Y", sides=8)

    # Charm 1: small radial drying split on the upper-right edge
    split = gbox("radial_split", (0.029, cy + 0.026, 0.0), (0.040, 0.007, 0.0385), "f1-ink-dark")
    _grot(split, rz_deg=42.0)
    # Charm 2: Ma Pruitt's notched year mark on lower front face
    gbox("year_mark_a", (-0.016, 0.030, 0.0195), (0.016, 0.004, 0.0014), "f1-ink-dark")
    gbox("year_mark_b", (0.008, 0.030, 0.0195), (0.016, 0.004, 0.0014), "f1-ink-dark")
    gbox("year_mark_c", (-0.004, 0.024, 0.0195), (0.024, 0.003, 0.0014), "f1-ink-dark")


def build_shark_tooth():
    """keep.shark-tooth: Horizontal black armoured subsea cable section with white serrated shark tooth & copper ends."""
    # Two tiny oak display chocks so the round subsea cable rests solidly at y=0
    for sx in (-0.042, 0.042):
        gbox(f"chock_{sx:+.2f}", (sx, 0.005, 0.0), (0.014, 0.010, 0.040), "f1-wood-oak")

    # Black outer subsea jacket lying along X
    k.cylinder("sheath", G(0, 0.021, 0), 0.019, 0.144, M("f1-sheath-black"), axis="X", sides=12)
    # Exposed steel armour collar & cut copper pairs peeking out both ends
    for sx in (-1, 1):
        k.cylinder(f"armour_{sx:+d}", G(sx * 0.075, 0.021, 0), 0.0155, 0.010, M("f1-steel-armour"), axis="X", sides=10)
        for j, (dy, dz) in enumerate(((0.005, 0.004), (-0.005, 0.004), (0.0, -0.006))):
            k.cylinder(f"cu_{sx:+d}_{j}", G(sx * 0.081, 0.021 + dy, dz), 0.0035, 0.011, M("f1-copper-core"), axis="X", sides=6)

    # Torn sheath welt around the bite + bold serrated white triangular shark tooth wedged into the top
    gbox("bite_welt", (0.016, 0.037, 0.001), (0.036, 0.008, 0.020), "f1-rubber-black")
    tooth_grp = _empty("tooth_grp", (0.018, 0.035, 0.0))
    _grot(tooth_grp, rx_deg=5.0, ry_deg=-8.0, rz_deg=-15.0)
    for obj in (
        gbox("tooth_root", (0, 0.004, 0), (0.030, 0.009, 0.012), "f1-gum-bark"),
        gbox("tooth_lo", (0, 0.013, 0), (0.027, 0.013, 0.0095), "f1-tooth-ivory"),
        gbox("tooth_mid", (0.001, 0.023, 0), (0.018, 0.012, 0.0075), "f1-tooth-ivory"),
        gbox("tooth_tip", (0.002, 0.032, 0), (0.008, 0.010, 0.0050), "f1-tooth-ivory"),
    ):
        obj.parent = tooth_grp
    # Subtle scratched initials notch on front sheath
    gbox("scratch_1", (-0.026, 0.021, 0.0195), (0.014, 0.0025, 0.001), "f1-steel-armour")
    gbox("scratch_2", (-0.014, 0.021, 0.0195), (0.008, 0.0025, 0.001), "f1-steel-armour")


def build_crew_thermos():
    """keep.crew-thermos: 1961 red-and-green tartan steel vacuum flask with lower dent and brushed-metal cup cap."""
    M("f1-steel-cup", rough=0.30, metal=0.72)

    # Black rubber base bumper
    gcyl("base_rubber", (0, 0.0, 0), 0.039, 0.012, "f1-rubber-black", sides=14)
    # Red tartan enamel flask cylinder
    gcyl("flask_body", (0, 0.012, 0), 0.0385, 0.136, "f1-tartan-red", sides=14)
    # Tartan horizontal green & gold bands
    for yb, h, col in (
        (0.034, 0.020, "f1-tartan-green"),
        (0.080, 0.022, "f1-tartan-green"),
        (0.124, 0.014, "f1-tartan-green"),
        (0.042, 0.004, "f1-tartan-gold"),
        (0.089, 0.004, "f1-tartan-gold"),
        (0.114, 0.003, "f1-tartan-gold"),
    ):
        gcyl(f"band_{yb:.3f}", (0, yb, 0), 0.0393, h, col, sides=14)
    # Tartan vertical green stripes around cylinder
    for deg in (0, 60, 120):
        st = gbox(f"vstripe_{deg}", (0, 0.080, 0), (0.0795, 0.132, 0.010), "f1-tartan-green")
        _grot(st, ry_deg=deg)

    # Charm: visible thumb-sized dent crease on lower front tin band (from the third pit)
    dent = gbox("pit_dent", (0.010, 0.048, 0.0365), (0.022, 0.024, 0.007), "f1-rubber-black")
    _grot(dent, ry_deg=14.0, rz_deg=-12.0)
    dent_rim = gbox("pit_dent_rim", (0.010, 0.048, 0.0385), (0.016, 0.016, 0.003), "f1-tartan-red")
    _grot(dent_rim, ry_deg=14.0, rz_deg=-12.0)

    # Tapered brushed steel shoulder, black gasket & screw-on cup cap
    gcyl("shoulder", (0, 0.148, 0), 0.0385, 0.014, "f1-steel-cup", sides=14, r2=0.034)
    gcyl("gasket", (0, 0.160, 0), 0.0355, 0.006, "f1-rubber-black", sides=14)
    gcyl("cup_cap", (0, 0.165, 0), 0.0345, 0.033, "f1-steel-cup", sides=14, r2=0.032)
    gcyl("cup_lip", (0, 0.195, 0), 0.0335, 0.005, "f1-steel-cup", sides=14)


def build_name_plate():
    """keep.name-plate: Heavy bevelled cast-brass badge ('T.O. 1987') tilted on two brass pegs, thumb-polished corner."""
    M("f1-brass-bright", rough=0.20, metal=0.80)
    M("f1-brass-patina", rough=0.58, metal=0.48)

    # Two small brass pegs resting at y=0
    for sx in (-0.038, 0.038):
        gcyl(f"peg_{sx:+.3f}", (sx, 0.0, -0.006), 0.0055, 0.014, "f1-brass-patina", sides=8)
        gbox(f"peg_foot_{sx:+.3f}", (sx, 0.003, 0.0), (0.012, 0.006, 0.024), "f1-brass-patina")

    grp = _empty("plate_tilt", (0, 0.005, 0.004))
    _grot(grp, rx_deg=-16.0)
    parts = [
        # Heavy bevelled cast-brass badge
        gbox("brass_body", (0, 0.025, 0.0), (0.120, 0.050, 0.009), "f1-brass-patina", bevel=0.0025),
        # Dark recessed enamel panel
        gbox("enamel_in", (0, 0.025, 0.0046), (0.104, 0.036, 0.002), "f1-enamel-dark"),
        # Crisp raised cast-brass 'T.O. 1987' lettering
        label("plate_txt", "T.O. 1987", (0.0, 0.025, 0.0064), 0.0165, "f1-brass-bright", face="+Z", extrude=0.0012),
        # Charm: mirror-bright thumb-rubbed bottom-right corner
        gbox("thumb_polish", (0.044, 0.009, 0.0048), (0.028, 0.015, 0.0026), "f1-brass-bright"),
    ]
    # 4 corner brass rivets
    for sx in (-0.052, 0.052):
        for sy in (0.008, 0.042):
            parts.append(k.cylinder(f"rivet_{sx:+.2f}_{sy:.2f}", G(sx, sy, 0.0055), 0.003, 0.002, M("f1-brass-bright"), axis="Y", sides=6))
    for p in parts:
        p.parent = grp


# ================================================================================================
#  6 ACT 6-8 PROPS WITH LOCKED wp-* EMPTIES (FULL2-FULL4)
# ================================================================================================

def build_auction_board():
    """site.auction-board (Act 6, FULL2): 1.8x2.0x0.75 municipal spectrum bidding board & lectern w/ wp-bid & wp-notice."""
    # Twin stout oak posts & ground feet
    for sx in (-0.82, 0.82):
        gbox(f"foot_{sx:+.2f}", (sx, 0.04, 0.04), (0.14, 0.08, 0.68), "f1-wood-base")
        gbox(f"post_{sx:+.2f}", (sx, 0.98, 0.0), (0.10, 1.96, 0.10), "f1-wood-oak")
        gbox(f"cap_{sx:+.2f}", (sx, 1.98, 0.0), (0.13, 0.04, 0.13), "f1-brass-bright")

    # Board frame & overhanging rain pediment
    gbox("board_back", (0, 1.42, -0.02), (1.64, 1.06, 0.06), "f1-wood-oak")
    gbox("board_felt", (0, 1.38, 0.016), (1.52, 0.88, 0.02), "f1-felt-navy")
    gbox("header_bar", (0, 1.88, 0.025), (1.56, 0.14, 0.03), "f1-orange-telo")
    gbox("canopy", (0, 1.99, 0.04), (1.80, 0.05, 0.24), "f1-wood-base")
    label("hdr_txt", "SPECTRUM AUCTION", (0, 1.88, 0.043), 0.082, "f1-paper-cream", face="+Z", extrude=0.003)

    # 3 Frequency band cards (900 MHz / 1800 MHz / 2100 MHz) with chalk-smudged reserve bars
    for bx, tag in ((-0.48, "900 MHz"), (0.0, "1800 MHz"), (0.48, "2100 MHz")):
        gbox(f"card_{tag}", (bx, 1.40, 0.032), (0.42, 0.68, 0.012), "f1-paper-cream")
        gbox(f"card_hdr_{tag}", (bx, 1.66, 0.040), (0.38, 0.11, 0.008), "f1-nez-blue")
        label(f"card_lbl_{tag}", tag, (bx, 1.66, 0.046), 0.056, "f1-paper-cream", face="+Z", extrude=0.002)
        for ri in range(4):
            gbox(f"bid_ln_{tag}_{ri}", (bx, 1.50 - ri * 0.10, 0.040), (0.32 - ri * 0.03, 0.022, 0.005), "f1-ink-navy")
        # Orange TELO reserve bar + chalk smudge
        gbox(f"reserve_{tag}", (bx, 1.13, 0.041), (0.34, 0.045, 0.006), "f1-orange-telo")
        gbox(f"chalk_{tag}", (bx + 0.04, 1.19, 0.040), (0.18, 0.028, 0.004), "f1-gingham-white")
        # Brass drawing pin at top
        k.cylinder(f"pin_{tag}", G(bx, 1.72, 0.042), 0.014, 0.008, M("f1-brass-bright"), axis="Y", sides=8)

    # Sloped oak & brass bidding lectern at waist height (+Z front), anchored cleanly to the oak posts
    gbox("lectern_sup_l", (-0.76, 0.74, 0.17), (0.07, 0.34, 0.36), "f1-wood-oak")
    gbox("lectern_sup_r", (0.76, 0.74, 0.17), (0.07, 0.34, 0.36), "f1-wood-oak")
    desk = gbox("lectern_top", (0, 0.90, 0.24), (1.60, 0.05, 0.42), "f1-wood-oak")
    _grot(desk, rx_deg=14.0)
    gbox("lectern_lip", (0, 0.87, 0.43), (1.60, 0.04, 0.025), "f1-brass-bright")
    # Bid sheet & two brass-trimmed bid paddles resting on lectern
    sheet = gbox("bid_sheet", (-0.28, 0.94, 0.24), (0.36, 0.008, 0.26), "f1-paper-cream")
    _grot(sheet, rx_deg=14.0)
    for px, col in ((0.20, "f1-orange-telo"), (0.44, "f1-nez-blue")):
        p_grp = _empty(f"paddle_{px:.2f}", (px, 0.94, 0.24))
        _grot(p_grp, rx_deg=14.0, ry_deg=10.0)
        for obj in (
            gbox(f"pad_head_{px:.2f}", (0, 0.008, -0.04), (0.14, 0.012, 0.16), col),
            gbox(f"pad_rim_{px:.2f}", (0, 0.005, -0.04), (0.155, 0.008, 0.175), "f1-brass-bright"),
            gbox(f"pad_handle_{px:.2f}", (0, 0.008, 0.09), (0.032, 0.012, 0.11), "f1-wood-base"),
        ):
            obj.parent = p_grp

    # Charm: NezTel briefcase resting beside the right leg
    bc = _empty("neztel_briefcase", (0.64, 0.0, 0.16))
    _grot(bc, ry_deg=-22.0)
    for obj in (
        gbox("bc_body", (0, 0.17, 0), (0.44, 0.34, 0.12), "f1-nez-blue", bevel=0.01),
        gbox("bc_handle", (0, 0.36, 0), (0.14, 0.035, 0.028), "f1-rubber-black"),
        gbox("bc_clasp_l", (-0.12, 0.34, 0.062), (0.04, 0.03, 0.012), "f1-brass-bright"),
        gbox("bc_clasp_r", (0.12, 0.34, 0.062), (0.04, 0.03, 0.012), "f1-brass-bright"),
    ):
        obj.parent = bc

    _empty("wp-bid", (0.28, 1.00, 0.36))
    _empty("wp-notice", (-0.30, 1.40, 0.12))


def build_rf_meter():
    """tool.rf-meter (Act 6, FULL2): 0.11x0.26x0.05 rugged handheld RF signal meter (grip centre y=0, +Z front)."""
    # Yellow rugged rubber bumper around charcoal meter body (spans y=-0.075..+0.090)
    gbox("bumper", (0, 0.008, 0.0), (0.108, 0.166, 0.048), "f1-rubber-yellow", bevel=0.006)
    gbox("chassis", (0, 0.008, 0.004), (0.092, 0.150, 0.044), "f1-plastic-charcoal", bevel=0.003)

    # Recessed green LCD / analogue meter display window
    gbox("lcd_bezel", (0, 0.042, 0.0255), (0.080, 0.056, 0.005), "f1-enamel-dark")
    gbox("lcd_screen", (0, 0.042, 0.0272), (0.072, 0.048, 0.003), "f1-lcd-green")
    # Signal bar & sweeping analogue needle inside window
    for bi in range(5):
        gbox(f"sig_bar_{bi}", (-0.022 + bi * 0.011, 0.028 + bi * 0.003, 0.0290), (0.007, 0.008 + bi * 0.005, 0.0012), "f1-enamel-dark")
    needle = gbox("needle", (0.008, 0.048, 0.0292), (0.003, 0.028, 0.0012), "f1-crayon-red")
    _grot(needle, rz_deg=-28.0)

    # Rotary band selector knob & orange/grey function buttons
    k.cylinder("band_knob", G(-0.020, -0.028, 0.028), 0.016, 0.010, M("f1-plastic-charcoal"), axis="Y", sides=12)
    gbox("knob_ptr", (-0.020, -0.024, 0.034), (0.004, 0.014, 0.003), "f1-rubber-yellow")
    for row in range(2):
        for col in range(2):
            bc = "f1-orange-telo" if (row == 0 and col == 0) else "f1-steel-whip"
            gbox(f"btn_{row}_{col}", (0.014 + col * 0.019, -0.018 - row * 0.020, 0.027), (0.013, 0.011, 0.005), bc)

    # Top BNC connector collar & stubby steel dipole whip antenna (up to y=+0.185 -> total height ~0.26 m)
    gcyl("bnc_collar", (0.024, 0.090, 0.0), 0.009, 0.014, "f1-brass-bright", sides=10)
    gcyl("whip_base", (0.024, 0.104, 0.0), 0.006, 0.018, "f1-rubber-black", sides=8)
    gcyl("whip_rod", (0.024, 0.122, 0.0), 0.0032, 0.056, "f1-steel-whip", sides=8)
    gcyl("whip_tip", (0.024, 0.178, 0.0), 0.0052, 0.007, "f1-rubber-black", sides=8)

    # Charm: black embossed Dymo tape along the +X side reading 'TELO RF-1'
    gbox("dymo_tape", (0.055, 0.006, 0.0), (0.003, 0.096, 0.016), "f1-enamel-dark")
    dymo = label("dymo_txt", "TELO RF-1", (0.057, 0.006, 0.0), 0.0105, "f1-paper-cream", face="+X", extrude=0.0008)
    _grot(dymo, rx_deg=90.0, ry_deg=90.0, rz_deg=90.0)

    _empty("wp-screen", (0.0, 0.042, 0.034))


def build_solar_dc():
    """site.solar-dc (Act 7, FULL3): 6.5x3.4x5.2 Glasspan desert-white modular server hall w/ solar canopy & chiller."""
    # Concrete foundation slab
    gbox("slab", (0, 0.11, 0), (6.46, 0.22, 5.16), "f1-concrete-plinth")

    # Main desert-white insulated modular container server hall (left-centre)
    gbox("hall_body", (-0.55, 1.48, -0.20), (4.30, 2.52, 3.60), "f1-panel-white")
    # Corrugated container seam pilasters
    for px in (-2.65, -1.60, -0.55, 0.50, 1.55):
        gbox(f"rib_f_{px:+.2f}", (px, 1.48, 1.62), (0.07, 2.50, 0.05), "f1-steel-galv")
        gbox(f"rib_b_{px:+.2f}", (px, 1.48, -2.02), (0.07, 2.50, 0.05), "f1-steel-galv")
    # Signature orange TELO fascia racing stripe
    gbox("telo_stripe", (-0.55, 2.56, -0.20), (4.36, 0.24, 3.66), "f1-orange-telo")

    # Front security entry door with sun-hood & keypad (wp-door)
    gbox("door_frame", (-1.15, 1.24, 1.61), (1.06, 2.06, 0.08), "f1-steel-galv")
    gbox("door_leaf", (-1.15, 1.22, 1.63), (0.94, 1.98, 0.05), "f1-cabinet-slate")
    gbox("door_handle", (-0.78, 1.15, 1.68), (0.04, 0.18, 0.06), "f1-steel-whip")
    hood = gbox("door_hood", (-1.15, 2.34, 1.94), (1.28, 0.06, 0.66), "f1-steel-galv")
    _grot(hood, rx_deg=12.0)
    gbox("keypad", (-0.52, 1.32, 1.64), (0.14, 0.22, 0.06), "f1-enamel-dark")
    gbox("keypad_led", (-0.52, 1.40, 1.675), (0.08, 0.025, 0.015), "f1-led-green")

    # Outdoor solar inverter & breaker cabinet with glowing green breaker status bar (wp-power)
    gbox("pwr_cab", (0.78, 1.12, 1.84), (1.10, 1.80, 0.48), "f1-cabinet-slate", bevel=0.015)
    gbox("pwr_stripe", (0.78, 1.88, 2.09), (1.02, 0.08, 0.02), "f1-orange-telo")
    gbox("pwr_status_bg", (0.78, 1.56, 2.09), (0.68, 0.14, 0.02), "f1-enamel-dark")
    gbox("pwr_status_led", (0.78, 1.56, 2.105), (0.58, 0.055, 0.015), "f1-led-green")
    gbox("pwr_switch", (0.52, 1.16, 2.10), (0.14, 0.24, 0.05), "f1-crayon-red")
    gbox("pwr_meter", (1.00, 1.18, 2.095), (0.24, 0.20, 0.03), "f1-lcd-green")

    # East-side evaporative chiller unit with dark horizontal louvres & fan cowls (wp-cool)
    gbox("chiller_body", (2.38, 1.16, -0.05), (1.36, 1.90, 3.10), "f1-panel-white")
    gbox("chiller_louvre_bg", (3.07, 1.16, -0.05), (0.04, 1.40, 2.60), "f1-louvre-dark")
    for li in range(7):
        gbox(f"chiller_slat_{li}", (3.09, 0.56 + li * 0.20, -0.05), (0.05, 0.045, 2.54), "f1-steel-galv")
    gbox("chiller_front_lv", (2.38, 1.16, 1.51), (1.04, 1.24, 0.05), "f1-louvre-dark")
    for fli in range(6):
        gbox(f"chiller_fslat_{fli}", (2.38, 0.68 + fli * 0.19, 1.54), (0.98, 0.042, 0.04), "f1-steel-galv")
    for cz in (-0.75, 0.65):
        gcyl(f"chiller_fan_{cz:+.2f}", (2.38, 2.11, cz), 0.44, 0.24, "f1-steel-galv", sides=12)
        gcyl(f"chiller_core_{cz:+.2f}", (2.38, 2.34, cz), 0.38, 0.04, "f1-louvre-dark", sides=12)
    # Coolant pipes bridging chiller into server hall
    for pz in (-0.85, 0.45):
        k.cylinder(f"pipe_{pz:+.2f}", G(1.65, 1.78, pz), 0.08, 0.44, M("f1-sensor-teal"), axis="X", sides=8)

    # Galvanised steel portal frame supporting tilted twin-row photovoltaic solar canopy
    for sx in (-3.05, -0.10, 2.95):
        for sz in (-2.35, 2.25):
            h = 3.12 if sz < 0 else 2.66
            gbox(f"truss_col_{sx:+.1f}_{sz:+.1f}", (sx, h / 2 + 0.18, sz), (0.12, h, 0.12), "f1-steel-galv")
        k.beam(f"truss_rafter_{sx:+.1f}", G(sx, 3.24, -2.35), G(sx, 2.78, 2.25), 0.11, M("f1-steel-galv"))
    for sz, sy in ((-1.35, 3.16), (0.95, 2.94)):
        gbox(f"purlin_{sz:+.1f}", (0.0, sy, sz), (6.30, 0.08, 0.08), "f1-steel-galv")

    # Twin rows of tilted photovoltaic blue solar arrays across the canopy
    for row_z, row_y in ((-1.15, 3.24), (1.05, 3.01)):
        for col_i in range(4):
            px = -2.28 + col_i * 1.52
            pan = _empty(f"solar_{row_z:+.1f}_{col_i}", (px, row_y, row_z))
            _grot(pan, rx_deg=6.0)
            for obj in (
                gbox(f"s_frame_{row_z:+.1f}_{col_i}", (0, 0, 0), (1.42, 0.06, 1.98), "f1-steel-galv"),
                gbox(f"s_cells_{row_z:+.1f}_{col_i}", (0, 0.032, 0), (1.34, 0.016, 1.90), "f1-solar-blue"),
                gbox(f"s_grid_x_{row_z:+.1f}_{col_i}", (0, 0.042, 0), (0.025, 0.008, 1.90), "f1-solar-grid"),
                gbox(f"s_grid_z_{row_z:+.1f}_{col_i}", (0, 0.042, 0), (1.34, 0.008, 0.025), "f1-solar-grid"),
            ):
                obj.parent = pan

    _empty("wp-power", (0.78, 1.32, 2.18))
    _empty("wp-cool", (2.40, 1.25, 1.66))
    _empty("wp-door", (-1.15, 1.32, 1.78))


def build_edge_cdn():
    """site.edge-cdn (Act 7, FULL3): 1.1x1.65x0.85 kerbside matte-slate street micro-DC cabinet w/ wp-rack & wp-fibre."""
    # Chamfered concrete plinth
    gbox("plinth", (0, 0.08, 0), (1.08, 0.16, 0.84), "f1-concrete-plinth", bevel=0.012)
    # Main matte-slate cabinet body
    gbox("cabinet", (0, 0.86, 0), (0.98, 1.40, 0.74), "f1-cabinet-slate", bevel=0.015)
    # Pitched rainwater roof hood
    roof = gbox("roof_cap", (0, 1.60, 0.01), (1.06, 0.09, 0.82), "f1-steel-galv")
    _grot(roof, rx_deg=3.5)
    # Orange TELO stripe across upper front
    gbox("telo_bar", (0, 1.48, 0.376), (0.94, 0.085, 0.018), "f1-orange-telo")

    # Upper front rack access door + optic status sight window & LEDs (wp-rack)
    gbox("upper_door", (0, 1.07, 0.374), (0.86, 0.66, 0.020), "f1-cabinet-slate")
    gbox("led_win", (0, 1.24, 0.386), (0.52, 0.14, 0.012), "f1-enamel-dark")
    for li, col in enumerate(("f1-led-green", "f1-led-green", "f1-led-amber", "f1-led-green", "f1-led-amber")):
        gbox(f"led_{li}", (-0.18 + li * 0.09, 1.24, 0.394), (0.042, 0.042, 0.010), col)
    gbox("rack_handle", (0.35, 1.04, 0.392), (0.036, 0.12, 0.024), "f1-steel-whip")

    # Lower fibre splice tray hatch with visible yellow fibre patch boot (wp-fibre)
    gbox("lower_hatch", (0, 0.44, 0.374), (0.86, 0.44, 0.020), "f1-cabinet-slate")
    gbox("fibre_slot", (-0.14, 0.44, 0.385), (0.38, 0.18, 0.014), "f1-louvre-dark")
    for fi in range(3):
        k.beam(f"fibre_{fi}", G(-0.26 + fi * 0.08, 0.38, 0.394), G(-0.20 + fi * 0.08, 0.50, 0.394), 0.014, M("f1-fibre-yellow"), round_=True)
    gbox("hatch_lock", (0.34, 0.44, 0.390), (0.04, 0.08, 0.020), "f1-steel-whip")

    # Side honeycombed cooling louvre vents on both +-X faces
    for sx in (-1, 1):
        gbox(f"vent_box_{sx:+d}", (sx * 0.51, 0.90, 0.0), (0.06, 0.96, 0.52), "f1-louvre-dark")
        for vi in range(7):
            gbox(f"vent_fin_{sx:+d}_{vi}", (sx * 0.54, 0.48 + vi * 0.14, 0.0), (0.025, 0.036, 0.46), "f1-steel-galv")

    # Charm: stencilled active-optics warning plaque on front-right edge
    gbox("warn_plaque", (0.24, 0.84, 0.387), (0.28, 0.14, 0.008), "f1-paper-cream")
    gbox("warn_hdr", (0.24, 0.885, 0.392), (0.24, 0.028, 0.004), "f1-orange-telo")
    gbox("warn_ln1", (0.24, 0.84, 0.392), (0.22, 0.014, 0.004), "f1-enamel-dark")
    gbox("warn_ln2", (0.24, 0.805, 0.392), (0.18, 0.014, 0.004), "f1-enamel-dark")

    _empty("wp-rack", (0.0, 1.12, 0.44))
    _empty("wp-fibre", (-0.10, 0.44, 0.44))


def build_sensor_mast():
    """site.sensor-mast (Act 8, FULL4): 0.75x5.8x0.75 smart-street 5G & city sensor monopole w/ wp-mount & wp-collar."""
    # Concrete base collar + bolted flange
    gcyl("base_plinth", (0, 0.0, 0), 0.35, 0.16, "f1-concrete-plinth", sides=8)
    gcyl("base_flange", (0, 0.16, 0), 0.30, 0.04, "f1-steel-galv", sides=8)

    # Ground equipment collar housing (y=0.20..1.42) with orange TELO trim & coiled yellow patch loop
    gcyl("collar_body", (0, 0.20, 0), 0.26, 1.22, "f1-steel-galv", sides=10, r2=0.23)
    gcyl("collar_cap", (0, 1.42, 0), 0.25, 0.12, "f1-cabinet-slate", sides=10, r2=0.14)
    gcyl("collar_stripe", (0, 1.26, 0), 0.242, 0.08, "f1-orange-telo", sides=10)
    # Recessed collar door + visible yellow patch loop charm
    gbox("collar_door", (0, 0.78, 0.245), (0.24, 0.74, 0.03), "f1-cabinet-slate")
    gbox("collar_recess", (0, 0.74, 0.262), (0.14, 0.18, 0.016), "f1-enamel-dark")
    k.beam("patch_a", G(-0.04, 0.68, 0.272), G(0.04, 0.78, 0.272), 0.014, M("f1-fibre-yellow"), round_=True)
    k.beam("patch_b", G(0.04, 0.68, 0.272), G(-0.04, 0.78, 0.272), 0.014, M("f1-fibre-yellow"), round_=True)

    # Sleek tapered galvanised monopole (y=1.54..5.56)
    gcyl("mast_shaft", (0, 1.54, 0), 0.130, 4.02, "f1-steel-galv", sides=10, r2=0.082)

    # Mid-pole anemometer / city weather sensor pod on bracket arm (y=3.35, wp-mount)
    gbox("sensor_arm", (0.18, 3.32, 0.0), (0.34, 0.06, 0.06), "f1-steel-galv")
    gcyl("sensor_pod", (0.32, 3.22, 0.0), 0.095, 0.26, "f1-sensor-teal", sides=10)
    gcyl("sensor_dome", (0.32, 3.48, 0.0), 0.085, 0.07, "f1-radome-white", sides=10, r2=0.04)
    gbox("sensor_led", (0.32, 3.32, 0.095), (0.04, 0.025, 0.015), "f1-led-green")
    # Mini cross-arm anemometer wind cups
    gbox("anem_bar_x", (0.32, 3.59, 0.0), (0.24, 0.016, 0.016), "f1-steel-whip")
    gbox("anem_bar_z", (0.32, 3.59, 0.0), (0.016, 0.016, 0.24), "f1-steel-whip")
    for dx, dz in ((-0.12, 0), (0.12, 0), (0, -0.12), (0, 0.12)):
        gcyl(f"cup_{dx:+.2f}_{dz:+.2f}", (0.32 + dx, 3.57, dz), 0.024, 0.04, "f1-orange-telo", sides=6)

    # Three wrap-around white 5G micro-sector radomes at 120 deg around upper mast (y=4.55..5.45)
    for idx in range(3):
        ang = math.radians(idx * 120.0 + 30.0)
        rx = math.sin(ang) * 0.185
        rz = math.cos(ang) * 0.185
        p_grp = _empty(f"radome_{idx}", (rx, 5.00, rz))
        _grot(p_grp, ry_deg=idx * 120.0 + 30.0)
        for obj in (
            gbox(f"rad_panel_{idx}", (0, 0, 0), (0.20, 0.88, 0.11), "f1-radome-white", bevel=0.012),
            gbox(f"rad_band_{idx}", (0, 0.34, 0.056), (0.16, 0.05, 0.012), "f1-orange-telo"),
            gbox(f"rad_brkt_t_{idx}", (0, 0.28, -0.09), (0.06, 0.05, 0.12), "f1-steel-galv"),
            gbox(f"rad_brkt_b_{idx}", (0, -0.28, -0.09), (0.06, 0.05, 0.12), "f1-steel-galv"),
        ):
            obj.parent = p_grp

    # Crown obstruction strobe finial (y=5.56..5.80)
    gcyl("crown_cap", (0, 5.56, 0), 0.105, 0.09, "f1-cabinet-slate", sides=10)
    gcyl("strobe_lens", (0, 5.65, 0), 0.060, 0.10, "f1-radome-white", sides=10, r2=0.045)
    gcyl("strobe_tip", (0, 5.75, 0), 0.036, 0.05, "f1-led-amber", sides=8, r2=0.018)

    _empty("wp-mount", (0.32, 3.32, 0.12))
    _empty("wp-collar", (0.0, 0.80, 0.30))


def build_exchange_zero():
    """site.exchange-zero (Act 8 Finale, FULL4): 0.85x1.45x0.60 weathered 1983 cast-iron pedestal w/ handmade brass jumper block."""
    M("f1-brass-bright", rough=0.22, metal=0.78)
    M("f1-brass-patina", rough=0.56, metal=0.45)

    # Stepped weathered concrete plinth with rust staining
    gbox("plinth", (0, 0.07, 0), (0.84, 0.14, 0.58), "f1-concrete-plinth", bevel=0.012)
    gbox("rust_base", (0, 0.155, 0.265), (0.74, 0.05, 0.025), "f1-rust")

    # Hollow weathered cast-iron pedestal walls (open front recess revealing handmade 1983 jumper block!)
    gbox("back_wall", (0, 0.74, -0.17), (0.76, 1.20, 0.16), "f1-iron-weathered")
    gbox("side_l", (-0.33, 0.74, 0.03), (0.10, 1.20, 0.44), "f1-iron-weathered")
    gbox("side_r", (0.33, 0.74, 0.03), (0.10, 1.20, 0.44), "f1-iron-weathered")
    gbox("floor_shelf", (0, 0.22, 0.03), (0.64, 0.16, 0.44), "f1-iron-weathered")
    gbox("top_lintel", (0, 1.24, 0.03), (0.76, 0.18, 0.46), "f1-iron-weathered")
    # Faded orange TELO heritage stripe around upper cornice (clear of lintel/cap, zero z-fighting)
    gbox("telo_heritage", (0, 1.345, 0.025), (0.79, 0.040, 0.49), "f1-orange-telo")
    # Domed cast-iron rain cap (y=1.365..1.45)
    gbox("cap_lo", (0, 1.390, 0.02), (0.85, 0.050, 0.55), "f1-iron-weathered", bevel=0.008)
    gbox("cap_hi", (0, 1.430, 0.02), (0.66, 0.040, 0.40), "f1-iron-weathered", bevel=0.008)

    # Engraved 'EXCHANGE 0' patina-brass plaque mounted on top front lintel (wp-plaque)
    gbox("plaque_bg", (0, 1.23, 0.265), (0.58, 0.13, 0.018), "f1-brass-patina", bevel=0.004)
    gbox("plaque_in", (0, 1.23, 0.275), (0.52, 0.095, 0.008), "f1-enamel-dark")
    label("plaque_txt", "EXCHANGE 0", (0, 1.23, 0.281), 0.056, "f1-brass-bright", face="+Z", extrude=0.0025)

    # Interior handmade 1983 bakelite & brass master jumper block + copper drip loops (wp-wire)
    gbox("bakelite_board", (0, 0.76, -0.05), (0.50, 0.68, 0.05), "f1-bakelite-cream", bevel=0.006)
    gbox("block_trim_t", (0, 1.04, -0.02), (0.44, 0.05, 0.03), "f1-wood-base")
    gbox("block_trim_b", (0, 0.48, -0.02), (0.44, 0.05, 0.03), "f1-wood-base")
    for row in range(3):
        ry = 0.94 - row * 0.18
        for col in range(4):
            cx = -0.15 + col * 0.10
            k.cylinder(f"post_{row}_{col}", G(cx, ry, 0.0), 0.014, 0.045, M("f1-brass-bright"), axis="Y", sides=8)
        # Copper jumper wire with a tidy U-shaped drip loop
        k.beam(f"drip_a_{row}", G(-0.15, ry, 0.016), G(-0.02, ry - 0.055, 0.030), 0.009, M("f1-copper-wire"), round_=True)
        k.beam(f"drip_b_{row}", G(-0.02, ry - 0.055, 0.030), G(0.15, ry, 0.016), 0.009, M("f1-copper-wire"), round_=True)
    # Incoming riser trunk cable from plinth
    gcyl("riser_cable", (0, 0.24, -0.04), 0.038, 0.22, "f1-sheath-black", sides=8)

    # Hinged front cast-iron door swung wide open to the left (-118 deg) revealing brass jumper block & PIP's handwritten lid note
    hinge = _empty("door_hinge", (-0.30, 0.74, 0.25))
    _grot(hinge, ry_deg=-118.0)
    for obj in (
        gbox("door_leaf", (0.28, 0.0, 0.0), (0.56, 0.84, 0.035), "f1-iron-weathered", bevel=0.006),
        gbox("door_panel", (0.28, 0.0, 0.020), (0.44, 0.70, 0.012), "f1-cabinet-slate"),
        gbox("door_rust", (0.14, -0.26, 0.026), (0.18, 0.14, 0.006), "f1-rust"),
        gbox("door_latch", (0.50, 0.02, 0.034), (0.045, 0.14, 0.035), "f1-brass-patina"),
        # Charm: cream handwritten note taped inside the lid ("START HERE, DON'T FORGET THE DRIP LOOP.")
        gbox("lid_note", (0.28, 0.10, -0.022), (0.30, 0.22, 0.006), "f1-paper-cream"),
        gbox("lid_note_l1", (0.28, 0.15, -0.026), (0.22, 0.014, 0.003), "f1-ink-dark"),
        gbox("lid_note_l2", (0.28, 0.10, -0.026), (0.24, 0.014, 0.003), "f1-ink-dark"),
        gbox("lid_note_l3", (0.28, 0.05, -0.026), (0.20, 0.014, 0.003), "f1-ink-dark"),
    ):
        obj.parent = hinge

    _empty("wp-open", (0.22, 0.76, 0.42))
    _empty("wp-wire", (0.0, 0.76, 0.14))
    _empty("wp-plaque", (0.0, 1.23, 0.30))


PROPS = {
    # Final 9 keepsakes (FALLBACKS 0)
    "keep.joint-jar":     (build_joint_jar,     "The old joint in a jam jar",            "The Ghost of Church Lane's keepsake: NezTel's wet black 1977 buried cable joint inside a glass jam jar with gingham lid, curled marmalade label and frog smudge.", "bottom centre; front +Z", False),
    "keep.party-bell":    (build_party_bell,    "NezTel's party-line bell",              "NezTel's cream bakelite twin-gong extension bell with one shiny finger-polished brass gong, one dull gong, striker clapper, flat rear wall plate and wp-s0-01-clip.", "bottom centre; front +Z; rear z=-0.04", False),
    "keep.crest-feather": (build_crest_feather, "A yellow crest feather",                "Gerald the cockatoo's sulphur-yellow curved crest feather mounted in a small oak pin block with a notched quill edge.", "bottom centre; front +Z", False),
    "keep.child-drawing": (build_child_drawing, "A child's drawing of the switchboard",  "Dial-a-Story's keepsake: crayon drawing of a smiling switchboard with red jack-hole eyes propped in a folded kraft cardboard easel frame.", "bottom centre; front +Z", False),
    "keep.logbook-page":  (build_logbook_page,  "A page of the logbook",                 "The Man with the Logbook's keepsake: pale blue carbon-copy log sheet with ruled timestamps and heavy final ink stroke held by a bulldog clip on a wooden stand.", "bottom centre; front +Z", False),
    "keep.branch-slice":  (build_branch_slice,  "A slice of the gum branch",             "The Tree in the Way's keepsake: thick eucalyptus branch disc standing upright with pale bark rim, concentric rings, radial split and notched year mark.", "bottom centre; front +Z", False),
    "keep.shark-tooth":   (build_shark_tooth,   "A tooth in a cable sheath",             "The Bite's keepsake: black armoured subsea cable section with exposed copper ends and a serrated white shark tooth wedged into the sheath.", "bottom centre; front +Z", False),
    "keep.crew-thermos":  (build_crew_thermos,  "The 1961 crew's thermos",               "The Coils of 1961's keepsake: red-and-green tartan steel vacuum flask with lower pit dent and brushed steel screw-on drinking cup cap.", "bottom centre; front +Z", False),
    "keep.name-plate":    (build_name_plate,    "The box's brass name plate",            "The Box Nobody Owns' keepsake: heavy bevelled cast-brass 'T.O. 1987' badge resting on brass pegs with a thumb-polished bottom-right corner.", "bottom centre; front +Z", False),
    # 6 Act 6-8 props (FULL2-FULL4)
    "site.auction-board": (build_auction_board, "Spectrum auction board",                "Act 6 (FULL2): municipal oak spectrum bidding board with 900/1800/2100 MHz cards, brass bid paddles on lectern, NezTel briefcase, and wp-bid/wp-notice empties.", "ground centre; front +Z", False),
    "tool.rf-meter":      (build_rf_meter,      "Handheld RF field meter",               "Act 6 (FULL2): rugged yellow-and-charcoal handheld RF signal meter with sweeping analogue needle window, rotary band knob, dipole whip, Dymo tape and wp-screen empty.", "grip centre; front +Z", False),
    "site.solar-dc":      (build_solar_dc,      "Glasspan solar modular hall",           "Act 7 (FULL3): desert-white modular container server hall under a twin-row solar canopy with chiller louvres, orange TELO stripe, shaded keypad door and wp-power/wp-cool/wp-door.", "ground centre; front +Z", False),
    "site.edge-cdn":      (build_edge_cdn,      "Kerbside edge CDN cabinet",             "Act 7 (FULL3): compact matte-slate micro-datacentre street cabinet on concrete plinth with optic LEDs, yellow fibre splice tray, cooling vents and wp-rack/wp-fibre.", "ground centre; front +Z", False),
    "site.sensor-mast":   (build_sensor_mast,   "5G & city sensor pole",                 "Act 8 (FULL4): sleek galvanised smart-street monopole with 3 wrap-around 5G radomes, teal weather/anemometer pod, ground equipment collar and wp-mount/wp-collar.", "ground centre; front +Z", False),
    "site.exchange-zero": (build_exchange_zero, "Exchange 0 junction box",               "Act 8 Finale (FULL4): weathered 1983 cast-iron street pedestal with ajar hinged door, handwritten drip-loop note, handmade brass/bakelite master jumper block, 'EXCHANGE 0' brass plate and wp-open/wp-wire/wp-plaque.", "ground centre; front +Z", False),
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
    print(f"FULL1 OK {len(results)} props")
