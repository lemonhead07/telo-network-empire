"""Detail textures for surfaces (LOOK2): small greyscale tiles that say what a thing is made of.

    python3 tools/textures/make.py [name ...]      # all of them, or just these
    godot --headless --path game --import          # then let Godot pick them up

Each texture is 256 x 256, tiles seamlessly, and is centred on mid grey: the game multiplies a material's own colour by
1 + strength * 2 * (grey - 0.5) (game/shaders/surface.gdshader), so a texture only adds detail and never changes the
colour a model was given. Which material gets which texture, at what size and strength: game/content/surfaces.json.
Writes game/assets/textures/<name>.png and docs/img/textures.jpg (every texture side by side, for looking at).
Needs numpy and Pillow. Deterministic: the same script always writes the same images.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "game", "assets", "textures")
SHEET = os.path.join(ROOT, "docs", "img", "textures.jpg")
N = 256

# pixel grids: u across (0..1), v down (0..1)
V, U = np.mgrid[0:N, 0:N] / N


def rng(seed):
    return np.random.default_rng(seed)


def value_noise(period, seed, smooth=True):
    """Tileable value noise: random values on a period x period grid, interpolated (smoothstep), wrapping at the edges."""
    g = rng(seed).random((period, period))
    x, y = U * period, V * period
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - x0, y - y0
    if smooth:
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    x0, y0, x1, y1 = x0 % period, y0 % period, (x0 + 1) % period, (y0 + 1) % period
    a, b, c, d = g[y0, x0], g[y0, x1], g[y1, x0], g[y1, x1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(periods, seed, falloff=0.5):
    out, amp, total = np.zeros((N, N)), 1.0, 0.0
    for i, p in enumerate(periods):
        out += value_noise(p, seed + i) * amp
        total += amp
        amp *= falloff
    return out / total


def norm(img, mean=0.5, spread=0.5):
    """Centre on mid grey; the largest swing from the mean becomes `spread`."""
    img = img - img.mean()
    m = np.abs(img).max() or 1.0
    return np.clip(mean + img / m * spread, 0, 1)


def soft_line(dist, width):
    """1 inside a line `width` wide (dist in the same units), easing off over a pixel."""
    px = 1.0 / N
    return np.clip((width / 2 - dist) / px + 0.5, 0, 1)


def courses(rows, cols, stagger=0.5, seed=1, jitter=0.0):
    """Rows of blocks (bricks, tiles, slates, boards): for each pixel, its block id, and its distance to the block's edges."""
    r = rng(seed)
    row = np.floor(V * rows).astype(int)
    offs = (row * stagger) % 1.0
    if jitter:
        offs = (offs + r.random(rows)[row % rows] * jitter) % 1.0
    x = (U * cols + offs) % cols
    col = np.floor(x).astype(int)
    fu, fv = x - col, V * rows - row
    block = (row % rows) * 1000 + col % cols
    tone = r.random(rows * 1000 + cols + 1)[block]
    return fu, fv, tone, row, col


def brick():
    # 4 bricks across and 12 courses in 0.9 m: 225 x 75 mm with the mortar. Mortar is lighter and a little recessed.
    fu, fv, tone, _, _ = courses(12, 4, 0.5, seed=3)
    du, dv = np.minimum(fu, 1 - fu) / 4, np.minimum(fv, 1 - fv) / 12   # distance to the joint, in tile units
    mortar = np.maximum(soft_line(du, 0.012), soft_line(dv, 0.012))
    face = 0.42 + tone * 0.16 + (fbm((32, 64), 7) - 0.5) * 0.10
    face -= np.clip(0.02 - np.minimum(du, dv), 0, 1) * 2.0            # a darker rim next to the joint
    return norm(face * (1 - mortar) + 0.72 * mortar, spread=0.45)


def roof_tile():
    # 5 rows of 4 tiles in 1.2 m, staggered; each row's lower edge sits proud and throws a dark line on the row below
    fu, fv, tone, _, _ = courses(5, 4, 0.5, seed=11)
    du = np.minimum(fu, 1 - fu) / 4
    img = 0.48 + tone * 0.14 + (fbm((16, 32, 64), 12) - 0.5) * 0.12
    img += (fv - 0.5) * 0.10                                          # lighter towards each tile's lower lip
    img -= soft_line(du, 0.006) * 0.25
    img = np.where(fv > 0.9, img - (fv - 0.9) * 3.0, img)             # the shadow under the next row's lip
    return norm(img, spread=0.48)


def slate():
    # 6 rows of 5 slates in 1 m, thinner gaps, more difference between slates, a little streaking down them
    fu, fv, tone, _, _ = courses(6, 5, 0.5, seed=21, jitter=0.1)
    du = np.minimum(fu, 1 - fu) / 5
    img = 0.45 + tone * 0.22 + (value_noise(64, 22) - 0.5) * 0.06 + (fbm((4, 128), 23) - 0.5) * 0.08
    img -= soft_line(du, 0.004) * 0.3
    img = np.where(fv > 0.92, img - (fv - 0.92) * 3.5, img)
    return norm(img, spread=0.48)


def render():
    # painted render: broad soft patches and a fine sand grain
    img = (fbm((4, 8), 31) - 0.5) * 0.6 + (value_noise(128, 32, smooth=False) - 0.5) * 0.35 + (value_noise(256, 33, smooth=False) - 0.5) * 0.25
    return norm(img, spread=0.4)


def plaster():
    img = (fbm((3, 6), 41) - 0.5) * 0.8 + (value_noise(128, 42) - 0.5) * 0.2
    return norm(img, spread=0.3)


def weatherboard():
    # 8 boards in 1.2 m (150 mm): each lighter at its top, its lower lip in shadow, a faint grain along it
    rows = 8
    fv = (V * rows) % 1.0
    grain = fbm((2, 64), 51) * 0.5 + value_noise(4, 52) * 0.5
    grain = np.sin((V * 160 + grain * 6) * np.pi) * 0.03
    img = 0.55 - fv * 0.14 + grain
    img = np.where(fv > 0.9, 0.22 + (1 - fv) * 2.0, img)
    return norm(img, spread=0.45)


def wood_grain(seed, rings=40):
    # fine grain lines, gently wavy, with little broad patching: models run their wood every which way, so it must not shout
    warp = fbm((2, 4, 8), seed) * 2.0
    lines = np.sin((V * rings + warp) * 2 * np.pi)
    fine = value_noise(256, seed + 9, smooth=False) - 0.5
    return lines * 0.3 + (fbm((2, 4), seed + 5) - 0.5) * 0.25 + (fbm((8, 32), seed + 7) - 0.5) * 0.3 + fine * 0.25


def wood():
    return norm(wood_grain(61), spread=0.45)


def floorboard():
    # boards 150 mm wide running along u, 8 across 1.2 m; ends staggered, each board its own tone and grain
    fu, fv, tone, row, _ = courses(8, 2, 0.37, seed=71, jitter=0.4)
    du, dv = np.minimum(fu, 1 - fu) / 2, np.minimum(fv, 1 - fv) / 8
    grain = np.sin((fv * 3 + row * 0.37 + fbm((2, 8), 72) * 1.5) * 2 * np.pi) * 0.06
    img = 0.48 + (tone - 0.5) * 0.22 + grain + (value_noise(256, 73, smooth=False) - 0.5) * 0.05
    gap = np.maximum(soft_line(dv, 0.004), soft_line(du, 0.003))
    return norm(img * (1 - gap) + 0.12 * gap, spread=0.45)


def carpet():
    img = (value_noise(256, 81, smooth=False) - 0.5) * 0.6 + (value_noise(128, 82) - 0.5) * 0.4 + (fbm((4, 8), 83) - 0.5) * 0.35
    return norm(img, spread=0.4)


def fabric():
    # a plain weave: threads across and along, alternately over and under
    t = 32
    over = ((np.floor(U * t) + np.floor(V * t)) % 2).astype(float)
    across = np.abs(np.sin(V * t * np.pi))
    along = np.abs(np.sin(U * t * np.pi))
    img = np.where(over > 0.5, across * 0.6 + along * 0.4, along * 0.6 + across * 0.4)
    img += (value_noise(64, 91) - 0.5) * 0.3
    return norm(img, spread=0.4)


def wallpaper():
    # one roll's width (0.53 m) across: a pale stripe either side of a small repeating sprig, printed slightly uneven
    img = np.full((N, N), 0.5)
    stripes = soft_line(np.abs(((U * 4) % 1.0) - 0.5) / 4, 0.012)
    img += stripes * 0.18
    pic = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(pic)
    for cx in (0, 64, 128, 192, 256):
        for cy in (0, 64, 128, 192, 256):
            x, y = cx + (32 if (cy // 64) % 2 else 0), cy
            for (px, py) in ((x, y), (x - N, y), (x, y - N)):
                d.polygon([(px, py - 7), (px + 5, py), (px, py + 7), (px - 5, py)], fill=255)
    motif = np.asarray(pic, float) / 255
    img -= motif * 0.22
    img += (fbm((4, 16), 101) - 0.5) * 0.08
    return norm(img, spread=0.35)


def wallpaper_bold():
    # the bolder 1970s roll: big rings in a half-drop, each with a dot, between faint vertical bands (ROOM1)
    img = np.full((N, N), 0.5)
    img += soft_line(np.abs(((U * 2) % 1.0) - 0.5) / 2, 0.02) * 0.08
    pic = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(pic)
    for cx in (0, 128, 256):
        for cy in (0, 128, 256):
            x, y = cx + (64 if (cx // 128) % 2 else 0), cy + (64 if (cx // 128) % 2 else 0)
            for (px, py) in ((x, y), (x - N, y), (x, y - N), (x - N, y - N)):
                d.ellipse([px - 44, py - 44, px + 44, py + 44], outline=255, width=12)
                d.ellipse([px - 12, py - 12, px + 12, py + 12], fill=170)
    motif = np.asarray(pic, float) / 255
    img -= motif * 0.3
    img += (fbm((4, 16), 103) - 0.5) * 0.06
    return norm(img, spread=0.38)


def concrete():
    blot = fbm((3, 6, 12), 111) - 0.5
    sand = value_noise(256, 112, smooth=False) - 0.5
    pits = (value_noise(64, 113, smooth=False) > 0.985).astype(float)
    img = blot * 0.6 + sand * 0.2 - pits * 0.5
    return norm(img, spread=0.42)


def floor_tile():
    # 2 x 2 tiles of 600 mm in 1.2 m: grey joints, each tile its own tone, scuffs
    fu, fv, tone, _, _ = courses(2, 2, 0.0, seed=121)
    du, dv = np.minimum(fu, 1 - fu) / 2, np.minimum(fv, 1 - fv) / 2
    img = 0.55 + (tone - 0.5) * 0.12 + (fbm((8, 32), 122) - 0.5) * 0.12
    joint = np.maximum(soft_line(du, 0.008), soft_line(dv, 0.008))
    return norm(img * (1 - joint) + 0.2 * joint, spread=0.42)


def lino():
    # 300 mm tiles, alternately a little lighter, with a fleck through them
    check = ((np.floor(U * 4) + np.floor(V * 4)) % 2) * 0.12
    fleck = (value_noise(128, 131, smooth=False) > 0.93) * 0.25 - (value_noise(128, 132, smooth=False) > 0.95) * 0.25
    fu, fv = (U * 4) % 1, (V * 4) % 1
    joint = np.maximum(soft_line(np.minimum(fu, 1 - fu) / 4, 0.004), soft_line(np.minimum(fv, 1 - fv) / 4, 0.004))
    img = 0.5 + check + fleck + (fbm((4, 16), 133) - 0.5) * 0.1 - joint * 0.3
    return norm(img, spread=0.38)


def metal():
    # paint on steel: an orange-peel ripple and the odd fine scratch
    peel = value_noise(128, 141) - 0.5
    img = peel * 0.4 + (fbm((4, 8), 142) - 0.5) * 0.4
    r = rng(143)
    pic = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(pic)
    for _ in range(14):
        x, y, a, l = r.random() * N, r.random() * N, r.random() * np.pi, 10 + r.random() * 40
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                d.line([(x + ox, y + oy), (x + ox + np.cos(a) * l, y + oy + np.sin(a) * l)], fill=255, width=1)
    img += np.asarray(pic, float) / 255 * 0.6
    return norm(img, spread=0.35)


def corrugated():
    # 8 ridges in 0.6 m (75 mm pitch), running along v
    ridge = np.cos(U * 8 * 2 * np.pi)
    img = ridge * 0.5 + (fbm((4, 16), 151) - 0.5) * 0.25
    return norm(img, spread=0.45)


def asphalt():
    grit = value_noise(256, 161, smooth=False) - 0.5
    chips = (value_noise(128, 162, smooth=False) > 0.9) * 0.6 - (value_noise(128, 163, smooth=False) > 0.92) * 0.4
    patches = fbm((2, 4, 8), 164) - 0.5
    return norm(grit * 0.5 + chips * 0.5 + patches * 0.9, spread=0.45)


def paving():
    # 3 x 3 slabs of 600 mm in 1.8 m, softly weathered with muted mortar joints
    fu, fv, tone, _, _ = courses(3, 3, 0.0, seed=171)
    du, dv = np.minimum(fu, 1 - fu) / 3, np.minimum(fv, 1 - fv) / 3
    img = 0.54 + (tone - 0.5) * 0.14 + (value_noise(256, 172, smooth=False) - 0.5) * 0.11 + (fbm((6, 12, 24), 173) - 0.5) * 0.18
    joint = np.maximum(soft_line(du, 0.010), soft_line(dv, 0.010))
    return norm(img * (1 - joint) + 0.28 * joint, spread=0.38)


def stone():
    # coursed rubble: rows of different heights, blocks of different widths, deep joints
    heights = [0.16, 0.12, 0.2, 0.14, 0.18, 0.2]
    edges = np.cumsum([0] + heights)
    edges /= edges[-1]
    r = rng(181)
    img = np.zeros((N, N))
    for i in range(len(heights)):
        rowmask = (V >= edges[i]) & (V < edges[i + 1])
        n = 3 + i % 2
        cuts = (np.arange(n) + 0.25 + r.random(n) * 0.5) / n   # one joint in each fifth or quarter, never two close together
        cuts = (cuts + r.random()) % 1.0
        cuts.sort()
        x = U[rowmask]
        idx = np.searchsorted(cuts, x)
        tone = r.random(len(cuts) + 1)
        tone[-1] = tone[0]   # the block that wraps round the edge is one block
        dist_u = np.min(np.abs(x[:, None] - np.concatenate([cuts, cuts - 1, cuts + 1])[None, :]), axis=1)
        vv = V[rowmask]
        dist_v = np.minimum(vv - edges[i], edges[i + 1] - vv)
        joint = np.maximum(soft_line(dist_u, 0.012), soft_line(dist_v, 0.012))
        face = 0.5 + (tone[idx % len(tone)] - 0.5) * 0.3
        img[rowmask] = face * (1 - joint) + 0.15 * joint
    img += (fbm((8, 32, 64), 182) - 0.5) * 0.18
    return norm(img, spread=0.45)


def bark():
    warp = fbm((2, 8), 191) * 1.5
    ridges = np.abs(np.sin((U * 10 + warp) * np.pi))
    return norm(ridges * 0.6 + (value_noise(64, 192) - 0.5) * 0.4, spread=0.45)


def cardboard():
    flutes = np.sin(V * 48 * 2 * np.pi) * 0.15
    return norm(flutes + (fbm((8, 32), 201) - 0.5) * 0.4 + (value_noise(256, 202, smooth=False) - 0.5) * 0.2, spread=0.3)


def furrows():
    # ploughed tilled soil: 6 wavy ridges across 2.4 m (~0.4 m furrow pitch) with clods and organic grit
    warp = (fbm((2, 4), 211) - 0.5) * 0.35
    ridge = np.cos((U * 6 + warp) * 2 * np.pi)
    trough_shadow = -np.clip(-ridge - 0.35, 0, 1) * 0.45
    clods = (fbm((16, 32, 64), 212) - 0.5) * 0.55 + (value_noise(128, 213, smooth=False) - 0.5) * 0.35
    return norm(ridge * 0.55 + trough_shadow + clods, spread=0.46)


def grass():
    # soft painterly turf (GROUND1): broad meadow hollows, clumpy tuft clouds, and gentle directional blades (no sharp grid)
    broad = fbm((3, 6, 12), 221) - 0.5
    tufts = fbm((16, 32), 222) - 0.5
    fine = (value_noise(64, 223) - 0.5) * 0.55 + (value_noise(128, 224) - 0.5) * 0.45
    # subtle layered blade strokes drawn seamlessly across tile edges so close-up grass has organic grain
    r = rng(225)
    strokes = Image.new("L", (N, N), 128)
    d = ImageDraw.Draw(strokes)
    for _ in range(900):
        x, y = r.random() * N, r.random() * N
        ang = r.random() * np.pi
        length = 3.0 + r.random() * 6.5
        shade = int(128 + (r.random() - 0.5) * 95)
        dx, dy = np.cos(ang) * length, np.sin(ang) * length
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if -10 <= x + ox <= N + 10 and -10 <= y + oy <= N + 10:
                    d.line([(x + ox, y + oy), (x + ox + dx, y + oy + dy)], fill=shade, width=1)
    blades = np.asarray(strokes, float) / 255.0 - 0.5
    return norm(broad * 0.55 + tufts * 0.50 + fine * 0.30 + blades * 0.32, spread=0.42)


TEXTURES = {
    "brick": brick, "roof-tile": roof_tile, "slate": slate, "render": render, "plaster": plaster,
    "weatherboard": weatherboard, "wood": wood, "floorboard": floorboard, "carpet": carpet, "fabric": fabric,
    "wallpaper": wallpaper, "wallpaper-bold": wallpaper_bold, "concrete": concrete, "floor-tile": floor_tile, "lino": lino, "metal": metal,
    "corrugated": corrugated, "asphalt": asphalt, "paving": paving, "stone": stone, "bark": bark, "cardboard": cardboard,
    "furrows": furrows, "grass": grass,
}


def save(name, img):
    a = np.clip(img * 255 + 0.5, 0, 255).astype(np.uint8)
    path = os.path.join(OUT, name + ".png")
    Image.fromarray(a, "L").save(path, optimize=True)
    return a


def sheet(images):
    """Every texture side by side, labelled, each shown tiled 2 x 2 so seams would show."""
    cols, cell = 6, 2 * N // 2
    rows = (len(images) + cols - 1) // cols
    out = Image.new("RGB", (cols * (cell + 8) + 8, rows * (cell + 26) + 8), (40, 40, 44))
    d = ImageDraw.Draw(out)
    for i, (name, a) in enumerate(images):
        tiled = Image.fromarray(np.tile(a, (2, 2)), "L").resize((cell, cell)).convert("RGB")
        x, y = 8 + (i % cols) * (cell + 8), 8 + (i // cols) * (cell + 26)
        out.paste(tiled, (x, y))
        d.text((x, y + cell + 4), name, fill=(230, 230, 220))
    out.save(SHEET, quality=85)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    want = sys.argv[1:] or list(TEXTURES)
    made = []
    for name in want:
        a = save(name, TEXTURES[name]())
        made.append((name, a))
        print(f"TEXTURE {name}: mean {a.mean() / 255:.2f}, {a.min()}-{a.max()}")
    if not sys.argv[1:]:
        sheet(made)
        print("SHEET", SHEET)
