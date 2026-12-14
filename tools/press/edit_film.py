#!/usr/bin/env python3
"""MK2: cut the long gameplay video from recordings (make_film.sh, make_clip.sh) by an edit list.

    python3 tools/press/edit_film.py <edit.json> <out.mp4> [<clips-dir>]

A source given as a bare clip name (no "/", no ".mp4") is <clips-dir>/<name>.mp4: make_clip.sh's output, as the trailer's
edit list (tools/press/trailer.json) names them; a segment's "src" that is not in "sources" is such a name.

The edit list is JSON: {"sources": {name: mp4 path, ...}, "segments": [ ... ]}. Each segment is one piece of one recording:
    {"src": name, "from": s, "to": s,            seconds into that recording (a FILM log's frame=N is N/30 s); negative
                                                 counts back from its end, and "to": 0 is the end
     "speed": 1,                                 2, 3, 4...: fast-forward (the sound is sped up too; "mute": true drops it)
     "title": ["ACT 1 · 1986", "The Bulletin Board", "a line about it"],   lettered bottom left, fading, for its first ~5 s
     "logo": true, "logo_under": "a line",       the game's logo over the middle (docs/marketing/press/capsules/logo-*.png)
     "fadein": 0.5, "fadeout": 0.5}             dip from / to black
Each segment is made as its own 1920x1080 30 fps file, then they are joined. "size": [1080, 1920] at the top of the list
makes a phone version instead (make_clip.sh with PHONE=1): the title then sits higher, clear of the app's own lettering. Nothing here is committed output (D55).
"""
import json, os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
W, H, FPS = 1920, 1080, 30   # Steam's trailer size; the game records at 1600x900 and is scaled up
LOGO = os.path.join(ROOT, "docs/marketing/press/capsules/logo-1280x720.png")
CREAM, AMBER, INK = (245, 235, 214), (242, 177, 58), (38, 26, 20)
BOLD = ["/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf", "/usr/share/fonts/truetype/ubuntu/UbuntuSans[wdth,wght].ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"]


def font(size, weight="Bold"):
    for path in BOLD:
        if os.path.exists(path):
            f = ImageFont.truetype(path, size)
            try:
                f.set_variation_by_name(weight)
            except Exception:
                pass
            return f
    return ImageFont.load_default()


def title_png(lines, path):
    """Three lines bottom left: a small amber kicker, the big name, a line about it; outlined like the logo, with a soft shadow."""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    specs = [(lines[0], font(36, "ExtraBold"), AMBER, 6), (lines[1], font(88, "ExtraBold"), CREAM, 9)]
    if len(lines) > 2: specs.append((lines[2], font(41, "SemiBold"), CREAM, 6))
    x, y = 86, H - (96 if W > H else 470)   # on a phone the bottom of the screen is the app's
    placed = []
    for text, f, col, stroke in reversed(specs):
        box = f.getbbox(text, stroke_width=stroke)
        y -= box[3] - box[1] + 10
        placed.append((text, f, col, stroke, (x, y - box[1])))
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    for text, f, col, stroke, (px, py) in placed:
        sd.text((px + 4, py + 6), text, font=f, fill=(0, 0, 0, 150), stroke_width=stroke, stroke_fill=(0, 0, 0, 150))
    img = Image.alpha_composite(img, shadow.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(img)
    for text, f, col, stroke, at in placed:
        d.text(at, text, font=f, fill=col + (255,), stroke_width=stroke, stroke_fill=INK + (255,))
    img.save(path)


def logo_png(path, under=None):
    """The logo over the middle; "under" is a line lettered beneath it (the end card)."""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    logo = Image.open(LOGO).convert("RGBA")
    logo = logo.resize((int(logo.width * 1.25), int(logo.height * 1.25)), Image.LANCZOS)
    top = (H - logo.height) // 2 - (70 if under else 20)
    img.alpha_composite(logo, ((W - logo.width) // 2, top))
    if under:
        f = font(46, "ExtraBold")
        box = f.getbbox(under, stroke_width=6)
        at = ((W - (box[2] - box[0])) // 2, top + logo.height - 60)
        shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(shadow).text((at[0] + 4, at[1] + 6), under, font=f, fill=(0, 0, 0, 150), stroke_width=6, stroke_fill=(0, 0, 0, 150))
        img = Image.alpha_composite(img, shadow.filter(ImageFilter.GaussianBlur(6)))
        ImageDraw.Draw(img).text(at, under, font=f, fill=CREAM + (255,), stroke_width=6, stroke_fill=INK + (255,))
    img.save(path)


def atempo(speed):
    chain, s = [], speed
    while s > 2.0:
        chain.append("atempo=2.0"); s /= 2.0
    chain.append(f"atempo={s:.4f}")
    return ",".join(chain)


def segment(seg, sources, work, i):
    src = sources[seg["src"]]
    t0, t1 = float(seg["from"]), float(seg["to"])
    if t0 < 0 or t1 <= 0:   # counted back from the recording's end ("to": 0 is its end)
        n = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", src],
                                 capture_output=True, text=True, check=True).stdout)
        t0, t1 = (t0 + n if t0 < 0 else t0), (t1 + n if t1 <= 0 else t1)
    speed = float(seg.get("speed", 1))
    dur = (t1 - t0) / speed
    fin, fout = float(seg.get("fadein", 0)), float(seg.get("fadeout", 0))
    out = os.path.join(work, f"seg{i:03d}.mp4")
    inputs = ["-ss", f"{t0:.3f}", "-t", f"{t1 - t0:.3f}", "-i", src]
    v = f"[0:v]setpts=(PTS-STARTPTS)/{speed},fps={FPS},scale={W}:{H}:flags=lanczos,format=yuv420p"
    if fin: v += f",fade=t=in:st=0:d={fin}"
    if fout: v += f",fade=t=out:st={max(0, dur - fout):.3f}:d={fout}"
    v += "[v0]"
    graph, last = [v], "[v0]"
    k = 1
    for kind in ("logo", "title"):
        if not seg.get(kind):
            continue
        png = os.path.join(work, f"seg{i:03d}-{kind}.png")
        if kind == "logo": logo_png(png, seg.get("logo_under"))
        else: title_png(seg["title"], png)
        show = float(seg.get(f"{kind}_seconds", 5.0 if kind == "title" else min(dur, 6.0)))
        start = float(seg.get(f"{kind}_at", 0.6 if kind == "title" else 0.3))
        inputs += ["-loop", "1", "-t", f"{dur:.3f}", "-i", png]
        graph.append(f"[{k}:v]format=rgba,fade=t=in:st={start}:d=0.7:alpha=1,fade=t=out:st={start + show - 0.9:.3f}:d=0.9:alpha=1[o{k}]")
        graph.append(f"{last}[o{k}]overlay=0:0:shortest=1[v{k}]")
        last = f"[v{k}]"
        k += 1
    if seg.get("mute"):
        a = f"anullsrc=r=48000:cl=stereo,atrim=0:{dur:.3f}[a]"
    else:
        a = f"[0:a]asetpts=PTS-STARTPTS,aresample=48000,{atempo(speed) if speed != 1 else 'anull'},apad,atrim=0:{dur:.3f}"
        if fin: a += f",afade=t=in:st=0:d={fin}"
        if fout: a += f",afade=t=out:st={max(0, dur - fout):.3f}:d={fout}"
        a += "[a]"
    graph.append(a)
    cmd = ["ffmpeg", "-loglevel", "error", "-y", *inputs, "-filter_complex", ";".join(graph), "-map", last, "-map", "[a]",
           "-t", f"{dur:.3f}", "-r", str(FPS), "-c:v", "libx264", "-preset", "medium", "-crf", "17", "-pix_fmt", "yuv420p",
           "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2", out]
    subprocess.run(cmd, check=True)
    return out, dur


def main():
    edit_path, out = sys.argv[1], os.path.abspath(sys.argv[2])
    edit = json.load(open(edit_path))
    global W, H
    W, H = edit.get("size", (W, H))
    base = os.path.dirname(os.path.abspath(edit_path))
    clips = os.path.abspath(sys.argv[3]) if len(sys.argv) > 3 else base
    def where(v):
        if "/" not in v and not v.endswith(".mp4"): return os.path.join(clips, v + ".mp4")
        return v if os.path.isabs(v) else os.path.join(base, v)
    sources = {k: where(v) for k, v in edit.get("sources", {}).items()}
    for seg in edit["segments"]: sources.setdefault(seg["src"], where(seg["src"]))   # a bare clip name needs no line in "sources"
    work = tempfile.mkdtemp(prefix="film-", dir=os.path.dirname(out))
    parts, total = [], 0.0
    for i, seg in enumerate(edit["segments"]):
        p, d = segment(seg, sources, work, i)
        parts.append(p); total += d
        print(f"  {i:2d}  {seg['src']:<10} {seg['from']:>7.1f}-{seg['to']:<7.1f} x{seg.get('speed', 1):<3} -> {d:5.1f} s   (total {int(total // 60)}:{total % 60:04.1f})")
    lst = os.path.join(work, "list.txt")
    with open(lst, "w") as f:
        f.writelines(f"file '{p}'\n" for p in parts)
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", "-movflags", "+faststart", out], check=True)
    for p in os.listdir(work): os.remove(os.path.join(work, p))
    os.rmdir(work)
    print(f"ok   {int(total // 60)}:{total % 60:04.1f} -> {out}")


if __name__ == "__main__":
    main()
