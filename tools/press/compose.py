#!/usr/bin/env python3
"""The store pictures (MK1), second half: from the renders --shots=press made, write

  docs/marketing/press/screens/<id>.jpg     each screenshot at 1920x1080
  docs/marketing/press/capsules/*.jpg|png   Steam's capsule set at its exact sizes, the game's name lettered on
  docs/marketing/press/sheet.jpg            a contact sheet of all of it, to choose from

  python3 tools/press/compose.py <dir with the renders> [out dir]      (tools/press/make.sh runs it)

The lettering is drawn here in Inter Display (SIL Open Font License: free for commercial use, logos included), falling back
to DejaVu Sans. Which render each capsule is cut from, and where its focus is, is the CAPSULES table below.
"""
import json
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

# name, size, the render it is cut from, focus (0-1 across, 0-1 down: the point kept in the middle of the crop), zoom
# (1: the whole render's width or height; more: closer in), where the lettering goes (None: no lettering; Steam asks for
# none on the library hero). The hero render has a stray road end in its foreground (RD1), so its crops sit high.
CAPSULES = [
    ("header",        (920, 430),   "hero",   (0.42, 0.42), 1.3, "left"),
    ("small",         (462, 174),   "hero",   (0.50, 0.45), 1.3, "fill"),
    ("main",          (1232, 706),  "hero",   (0.42, 0.40), 1.3, "left"),
    ("vertical",      (748, 896),   "planet", (0.50, 0.55), 1.0, "top"),
    ("library",       (600, 900),   "planet", (0.50, 0.55), 1.0, "top"),
    ("library-hero",  (3840, 1240), "hero",   (0.50, 0.42), 1.0, None),
]

CREAM, AMBER, INK = (246, 236, 212), (242, 178, 61), (38, 26, 18)
FONTS = {
    "black": ["/usr/share/fonts/opentype/inter/InterDisplay-Black.otf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"],
    "bold": ["/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"],
    "label": ["/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"],
}


def font(kind, size):
    for path in FONTS[kind]:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def shots():
    text = open(os.path.join(ROOT, "tools/press/shots.json")).read()
    return json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.M))


def cover(img, size, focus, zoom=1.0):
    """Scale img to cover size (zoom times closer), then crop around the focus point."""
    w, h = size
    k = max(w / img.width, h / img.height) * zoom
    big = img.resize((round(img.width * k), round(img.height * k)), Image.LANCZOS)
    x = min(max(round(big.width * focus[0] - w / 2), 0), big.width - w)
    y = min(max(round(big.height * focus[1] - h / 2), 0), big.height - h)
    return big.crop((x, y, x + w, y + h))


def tracked(draw, xy, text, fnt, spacing, **kw):
    """Text with extra space between the letters; returns its width."""
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=fnt, **kw)
        x += draw.textlength(ch, font=fnt) + spacing
    return x - xy[0] - spacing


def tracked_width(draw, text, fnt, spacing):
    return sum(draw.textlength(ch, font=fnt) for ch in text) + spacing * (len(text) - 1)


def logo(width):
    """The name, lettered: TELO over a telephone wire slung between two insulators, NETWORK EMPIRE under it. Transparent."""
    s = width / 1280
    big, small = font("black", round(300 * s)), font("bold", round(64 * s))
    track_big, track_small = round(18 * s), round(15 * s)
    probe = ImageDraw.Draw(Image.new("L", (1, 1)))
    tw = tracked_width(probe, "TELO", big, track_big)
    sw = tracked_width(probe, "NETWORK EMPIRE", small, track_small)
    asc_big = big.getbbox("TELO")[3]
    h = round(asc_big + 150 * s + small.getbbox("NETWORK EMPIRE")[3] + 40 * s)
    img = Image.new("RGBA", (width, h), (0, 0, 0, 0))

    def letters(layer, fill, stroke):
        d = ImageDraw.Draw(layer)
        x0 = (width - tw) / 2
        tracked(d, (x0, 0), "TELO", big, track_big, fill=fill, stroke_width=round(10 * s), stroke_fill=stroke)
        # the wire: a sag from insulator to insulator across the width of the name, beneath it
        y_wire = asc_big + 52 * s
        left, right = x0 - 10 * s, x0 + tw + 10 * s
        pts = [(left + (right - left) * t / 40, y_wire + 34 * s * (1 - (2 * t / 40 - 1) ** 2)) for t in range(41)]
        d.line(pts, fill=stroke, width=round(12 * s), joint="curve")
        d.line(pts, fill=fill, width=round(5 * s), joint="curve")
        for px in (left, right):
            r = 13 * s
            d.ellipse((px - r, y_wire - r, px + r, y_wire + r), fill=AMBER if fill != INK else INK, outline=stroke, width=round(5 * s))
        tracked(d, ((width - sw) / 2, y_wire + 72 * s), "NETWORK EMPIRE", small, track_small, fill=AMBER if fill != INK else INK,
                stroke_width=round(6 * s), stroke_fill=stroke)

    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    letters(shadow, INK, INK)
    shadow = shadow.filter(ImageFilter.GaussianBlur(6 * s))
    img.alpha_composite(shadow, (round(8 * s), round(10 * s)))
    letters(img, CREAM, INK)
    return img


def darken(img, where):
    """A soft shade behind the lettering, so it reads on any picture."""
    w, h = img.size
    shade = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(shade)
    for i in range(256):
        a = round(170 * (1 - i / 255) ** 1.6)
        if where == "left":
            x = w * 0.62 * i / 255
            d.rectangle((x, 0, x + w * 0.62 / 255 + 1, h), fill=a)
        elif where == "top":
            y = h * 0.5 * i / 255
            d.rectangle((0, y, w, y + h * 0.5 / 255 + 1), fill=a)
        else:
            d.rectangle((0, 0, w, h), fill=110)
            break
    black = Image.new("RGB", img.size, (12, 9, 6))
    return Image.composite(black, img, shade)


def capsule(src, size, focus, zoom, where):
    img = cover(src, size, focus, zoom).convert("RGB")
    if where is None:
        return img
    w, h = size
    img = darken(img, where)
    if where == "left":
        mark = logo(round(w * 0.52))
        at = (round(w * 0.04), (h - mark.height) // 2)
    elif where == "top":
        mark = logo(round(w * 0.9))
        at = ((w - mark.width) // 2, round(h * 0.06))
    else:   # fill: the small capsule is mostly the name
        mark = logo(round(w * 0.86))
        if mark.height > h * 0.9:
            mark = logo(round(w * 0.86 * h * 0.9 / mark.height))
        at = ((w - mark.width) // 2, (h - mark.height) // 2)
    out = img.convert("RGBA")
    out.alpha_composite(mark, at)
    return out.convert("RGB")


def sheet(screens, caps, out):
    """Every screenshot as a numbered thumbnail with its id, then the capsules (wrapping into rows), on one page."""
    W, cols, pad = 1600, 3, 16
    tw = (W - pad * (cols + 1)) // cols
    th = tw * 9 // 16
    rows = (len(screens) + cols - 1) // cols
    label = font("label", 18)
    # the capsules at one height, laid out left to right and wrapped
    row_h, place, x, y = 230, [], pad, 0
    for name, img in caps:
        k = min(row_h / img.height, (W - 2 * pad) / img.width)
        w, h = round(img.width * k), round(img.height * k)
        if x + w > W - pad:
            x, y = pad, y + row_h + 34
        place.append((name, img, x, y, w, h))
        x += w + pad
    caps_h = y + row_h + 34
    top = 70 + rows * (th + 40) + 46
    page = Image.new("RGB", (W, top + caps_h + pad), (30, 27, 24))
    d = ImageDraw.Draw(page)
    d.text((pad, 20), "TELO: Network Empire  -  store pictures (MK1). Screenshots 1920x1080; capsules at Steam's sizes.", font=font("bold", 24), fill=CREAM)
    for i, (sid, img) in enumerate(screens):
        x, y = pad + (i % cols) * (tw + pad), 70 + (i // cols) * (th + 40)
        page.paste(img.resize((tw, th), Image.LANCZOS), (x, y))
        d.text((x, y + th + 6), f"{i + 1}. {sid}", font=label, fill=CREAM)
    d.text((pad, top - 36), "Capsules", font=font("bold", 22), fill=CREAM)
    for name, img, x, y, w, h in place:
        thumb = img.convert("RGBA").resize((w, h), Image.LANCZOS)
        bg = Image.new("RGBA", thumb.size, (70, 64, 58, 255))   # shows the logo's transparency
        bg.alpha_composite(thumb)
        page.paste(bg.convert("RGB"), (x, top + y))
        d.text((x, top + y + h + 4), f"{name}  {img.width}x{img.height}", font=label, fill=CREAM)
    page.save(out, quality=88)


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    renders = sys.argv[1]
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, "docs/marketing/press")
    os.makedirs(os.path.join(out, "screens"), exist_ok=True)
    os.makedirs(os.path.join(out, "capsules"), exist_ok=True)
    src = {}
    screens = []
    for shot in shots():
        path = os.path.join(renders, shot["id"] + ".png")
        if not os.path.exists(path):
            print(f"COMPOSE no render for {shot['id']} (skipped)")
            continue
        img = Image.open(path).convert("RGB")
        src[shot["id"]] = img
        if shot.get("screenshot", True):
            screen = img if img.size == (1920, 1080) else cover(img, (1920, 1080), (0.5, 0.5))
            screen.save(os.path.join(out, "screens", shot["id"] + ".jpg"), quality=90)
            screens.append((shot["id"], screen))
    # a shot taken out of the list takes its old screenshot with it
    for old in os.listdir(os.path.join(out, "screens")):
        if old.endswith(".jpg") and old[:-4] not in {sid for sid, _ in screens}:
            os.remove(os.path.join(out, "screens", old))
    caps = []
    for name, size, sid, focus, zoom, where in CAPSULES:
        img = src.get(sid) or (screens[0][1] if screens else None)
        if img is None:
            continue
        if sid not in src:
            print(f"COMPOSE {name}: no render '{sid}', cut from {screens[0][0]} instead")
        if img.width < size[0] or img.height < size[1] * 0.98:
            print(f"COMPOSE {name}: {sid} is {img.width}x{img.height}, enlarged to cover {size[0]}x{size[1]}")
        c = capsule(img, size, focus, zoom, where)
        c.save(os.path.join(out, "capsules", f"{name}-{size[0]}x{size[1]}.jpg"), quality=92)
        caps.append((name, c))
    mark = logo(1280)
    page = Image.new("RGBA", (1280, 720), (0, 0, 0, 0))
    page.alpha_composite(mark, (0, (720 - mark.height) // 2))
    page.save(os.path.join(out, "capsules", "logo-1280x720.png"))
    caps.append(("logo", page))
    sheet(screens, caps, os.path.join(out, "sheet.jpg"))
    print(f"COMPOSE OK {len(screens)} screenshots, {len(caps)} capsules -> {out}")


if __name__ == "__main__":
    main()
