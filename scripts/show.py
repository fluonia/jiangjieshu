"""Render the portrait showcase from the built atlas and video underlays."""

import functools as ft
import os
import subprocess as sp
import sys
from math import cos, pi, sin
from pathlib import Path

import numpy as np
from PIL import Image, ImageColor, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
os.chdir(ROOT)
W, H = 1080, 1350
fps = 30
bar = 72
N = 12 * bar
spr = Image.open("build/xiaoya/spritesheet.png").convert("RGBA")
assert spr.size == (1536, 1872)
# Frame holds in milliseconds for the nine animation rows.
times = [
    [280, 110, 110, 140, 140, 320],
    [120] * 7 + [220],
    [120] * 7 + [220],
    [140] * 3 + [280],
    [140] * 4 + [280],
    [140] * 7 + [240],
    [150] * 5 + [260],
    [120] * 5 + [220],
    [150] * 5 + [280],
]
assert sum(map(len, times)) == 57
frames = {}
for r, row in enumerate(times):
    for j in range(8):
        a = spr.crop((192 * j, 208 * r, 192 * j + 192, 208 * r + 208))
        assert bool(a.getbbox()) == (j < len(row))
        if j < len(row):
            frames[r, j] = a


def idx(r, t):
    return int(
        np.searchsorted(
            np.cumsum(times[r]), int(round(t * 1000)) % sum(times[r]), side="right"
        )
    )


def clip(t):
    return min(1, max(0, t))


def ease(t):
    return 1 - (1 - clip(t)) ** 3


def smooth(t):
    return (3 - 2 * clip(t)) * clip(t) ** 2


def col(hex):
    return ImageColor.getrgb(hex)


dark = "#113E3A"
red = "#E64B24"
paper = "#FFF6DF"
white = "#FFFBEA"
gold = "#FFC64E"
titles = [
    "待机",
    "向右移动",
    "向左移动",
    "挥手",
    "跳跃",
    "失败",
    "等待",
    "工作中",
    "检查",
]
lines = [
    "尾巴先打个招呼！",
    "跟着节拍，往右走！",
    "左边也来一步！",
    "嘿，我在这儿！",
    "一、二，起跳！",
    "哎呀，捂脸了。",
    "摊开手，等你点头。",
    "拍两下，开工！",
    "这一点，再确认一下。",
]
pal = [
    ("#61C9C3", "#CAEACB", "#5FB9A0", "#228778"),
    ("#77BEE2", "#E2F0D3", "#63B7B2", "#2E8791"),
    ("#78C6CD", "#FFE7B7", "#75BE92", "#3E9375"),
    ("#F99763", "#FFE69B", "#F0AD56", "#CA6847"),
    ("#72C2E1", "#E3F4E2", "#7DC4AC", "#408B80"),
    ("#899FCC", "#D2D5EB", "#858FBD", "#5F6998"),
    ("#EFAA78", "#FFEBBC", "#DF9A67", "#BB6852"),
    ("#58BFBF", "#CDF2D2", "#66AE86", "#367E70"),
    ("#7FADDB", "#E4F4EF", "#69B4B1", "#397C8A"),
]


@ft.lru_cache(None)
def font(kind, size):
    n = {
        "title": "Source Han Serif SC Heavy (TrueType).ttf",
        "bold": "msyhbd.ttc",
        "regular": "SourceHanSansCN-Regular.otf",
        "en": "arialbd.ttf",
        "num": "consolab.ttf",
    }[kind]
    base = Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts"
    for filename in (n, "msyhbd.ttc" if kind == "title" else "msyh.ttc", "simhei.ttf"):
        if (base / filename).is_file():
            return ImageFont.truetype(str(base / filename), size)
    raise FileNotFoundError(
        "Please install Microsoft YaHei or SimHei for Chinese text."
    )


def label(im, xy, txt, sz, fill=dark, kind="bold", align="c", stroke=0):
    d = ImageDraw.Draw(im)
    f = font(kind, sz)
    x, y = xy
    left, t, r, b = f.getbbox(txt, stroke_width=stroke)
    x = x - {"l": left, "c": (left + r) * 0.5, "r": r}[align]
    d.text((round(x), round(y - (b + t) * 0.5)), txt, fill, font=f, stroke_width=stroke)


def dot(d, x, y, a, c):
    d.ellipse((x - a, y - a, x + a, y + a), fill=c)


def sparkle(d, x, y, a, c):
    pts = []
    for i in range(40):
        z = pi * i / 20
        pts.append((x + a * cos(z) ** 3, y + 1.22 * a * sin(z) ** 3))
    d.polygon(pts, c)


def paw(im, x, y, size=1):
    p = Image.new("RGBA", (240, 220))
    d = ImageDraw.Draw(p)
    for u, v, rad in [(38, 90, 24), (87, 46, 26), (150, 46, 26), (201, 90, 24)]:
        d.ellipse((u - rad, v - rad * 1.23, u + rad, v + rad * 1.23), red)
    d.rounded_rectangle((56, 131, 184, 196), 30, red)
    dot(d, 120, 138, 45, red)
    p = p.rotate(13, Image.Resampling.BICUBIC, expand=True)
    p = p.resize((int(78 * size), int(75 * size)), Image.Resampling.LANCZOS)
    im.paste(p, (int(x - p.width * 0.5), int(y - p.height * 0.5)), p)


rng = np.random.default_rng(907)


def texture(rgb):
    h, w = rgb.shape[:2]
    noise = rng.normal(0, 2.2, (h, w, 1))
    return Image.fromarray(np.clip(rgb + noise, 0, 255).astype("uint8"))


bg = texture(np.broadcast_to(np.array(col(paper), np.float32), (H, W, 3)))


def header(im, r):
    paw(im, 98, 88)
    label(
        im,
        (146, 88),
        "讲解鼠" if r >= 0 else "CODEX PETS",
        45 if r >= 0 else 35,
        dark,
        "title" if r >= 0 else "en",
        "l",
    )
    if 0 <= r <= 8:
        label(im, (926, 90), f"{r + 1:02d}", 43, red, "num", "r")
        label(im, (1012, 90), "/ 09", 33, dark, "num", "r")
    else:
        label(
            im, (1009, 89), "动作图鉴" if r == -1 else "动作全览", 37, dark, "bold", "r"
        )
    ImageDraw.Draw(im).line((72, 148, 1008, 148), "#CFC9AB", 2)


def stripe(im, x, y, ang, length, width, c):
    d = ImageDraw.Draw(im)
    x1 = x + length * cos(ang)
    y1 = y + length * sin(ang)
    d.line((x, y, x1, y1), c, width)
    dot(d, x, y, width / 2, c)
    dot(d, x1, y1, width / 2, c)


def accent(im, x, y, side, a=1):
    for j in range(3):
        ang = (j - 1) * 0.59
        length = [30, 47, 27][j] * a
        stripe(
            im,
            x + side * cos(ang) * 30,
            y + sin(ang) * 36,
            ang if side == 1 else pi - ang,
            length,
            10,
            red,
        )


def cloud(d, x, y, s, c):
    d.rounded_rectangle(
        (x - 93 * s, y - 13 * s, x + 93 * s, y + 13 * s), radius=13 * s, fill=c
    )
    for dx, r in [(-44, 25), (4, 40), (47, 19)]:
        dot(d, x + dx * s, y + (12 - r) * s, r * s, c)


def hills(d, s, phase, level, height, c):
    pts = [
        (
            x,
            s
            * (
                level
                + height * sin(x / s * 7.8 + phase)
                + 0.024 * sin(16.7 * x / s + phase)
            ),
        )
        for x in range(0, s, 2)
    ]
    d.polygon(pts + [(s, s), (0, s)], c)


@ft.lru_cache(None)
def sky(r, size):
    a, b, c, e = map(col, pal[r])
    t = np.linspace(0, 1, size)[:, None, None]
    grad = np.broadcast_to((1 - t) * a + t * b, (size, size, 3))
    im = texture(grad)
    d = ImageDraw.Draw(im)
    s = size / 800
    if r != 5:
        x = 594 if r not in (1, 4, 7) else 175
        dot(d, x * s, 221 * s, 83 * s, "#FFDC75")
        dot(d, x * s, 221 * s, 70 * s, "#FFF1AD")
    for i in range(2):
        hills(d, size, r * 0.54 + i * 3, 0.67 + 0.115 * i, 0.057 + i * 0.015, [c, e][i])
    return im


@ft.lru_cache(None)
def mask(size):
    ms = Image.new("L", (size * 3, size * 3))
    ImageDraw.Draw(ms).ellipse((0, 0, size * 3 - 1, size * 3 - 1), 255)
    return ms.resize((size, size), Image.Resampling.LANCZOS)


@ft.lru_cache(175)
def pose(r, j, height):
    a = frames[r, j]
    return a.resize((round(192 * height / 208), height), Image.Resampling.LANCZOS)


def glyph(im, r, t, s):
    d = ImageDraw.Draw(im)
    z = sin(t * pi * 2 / 0.6)
    if r in [1, 2]:
        dx = 1 if r == 1 else -1
        for k in range(2):
            x = (
                (610 + dx * (k * 44 + 7 * z))
                if dx == 1
                else (190 + dx * (k * 44 + 7 * z))
            )
            d.line(
                [(x * s, 304 * s), ((x + dx * 24) * s, 335 * s), (x * s, 366 * s)],
                white,
                max(3, int(16 * s)),
                joint="curve",
            )
    elif r == 5:
        for k in range(3):
            x = (548 + 45 * k) * s
            y = (190 + k * 14 + 13 * z) * s
            d.rounded_rectangle(
                (x, y, x + 13 * s, y + (68 - 11 * k) * s), int(6 * s), white
            )
    elif r == 6:
        for k in range(3):
            dot(
                d,
                (117 + k * 45) * s,
                (293 - 18 * max(0, sin(t * 2 * pi / 0.9 - k * 1.1))) * s,
                13 * s,
                white,
            )
    elif r == 8:
        x = 173 * s
        y = 297 * s
        d.line(
            [(x - 37 * s, y), (x - 9 * s, y + 27 * s), (x + 41 * s, y - 36 * s)],
            white,
            max(3, int(16 * s)),
            joint="curve",
        )
    elif r == 4:
        for x in (206, 605):
            for k in range(2):
                y = (378 + 50 * k - 22 * z) * s
                d.line(
                    [((x - 29) * s, y), (x * s, y - 24 * s), ((x + 29) * s, y)],
                    white,
                    max(3, int(12 * s)),
                    joint="curve",
                )
    else:
        for x, y, a in [(168, 300, 33), (240, 223, 14), (660, 365, 22)]:
            sparkle(
                d, x * s, y * s, a * s * (1 + 0.21 * sin(t * 2 * pi / 0.9 + x)), white
            )


# Keep the pet's original poses, adding a short horizontal pan for movement.
def portrait(r, t, size, opening=False):
    im = sky(r, size).copy()
    d = ImageDraw.Draw(im)
    s = size / 800
    for x, y, k in [(70, 411, 0.91), (706, 466, 1.22), (213, 98, 0.47)]:
        cloud(
            d,
            s * (x + 18 * sin(t * 1.4 + k * 3)),
            y * s,
            k * s,
            "#FFF9E5" if r != 5 else "#E3E2F2",
        )
    glyph(im, r, t, s)
    h = round(size * 0.90)
    j = idx(r, t)
    p = pose(r, j, h)
    off = 0
    if r in (1, 2):
        off = (1 if r == 1 else -1) * s * 124 * (smooth(t / 2.4) - 0.5)
    y = 32 * s
    # A soft contact shadow stays on the ground during the knee lift.
    ground = int(y + 202 * h / 208)
    cx = size / 2 + off
    half = (79 if r == 4 and j in [1, 2, 3] else 103) * s
    d.ellipse(
        (cx - half, ground - 9 * s, cx + half, ground + 8 * s),
        "#296459" if r != 5 else "#484C74",
    )
    if opening:
        y += s * 30 * (1 - ease(t / 0.45))
    im.paste(p, (round((size - p.width) / 2 + off), round(y)), p)
    return im


def mount(im, scene, x, y):
    n = scene.width
    im.paste(scene, (round(x - n / 2), round(y - n / 2)), mask(n))


@ft.lru_cache(None)
def page(r):
    im = bg.copy()
    header(im, r)
    d = ImageDraw.Draw(im)
    dot(d, 540, 591, 402, dark)
    dot(d, 540, 591, 398, paper)
    if r == -1:
        label(im, (540, 1130), "讲解鼠", 169, dark, "title")
        accent(im, 235, 1123, -1)
        accent(im, 845, 1123, 1)
        label(im, (540, 1271), "全 身 舞 步  ·  九 种 动 作", 36, red, "bold")
    else:
        label(im, (540, 1098), titles[r], 114, dark, "title")
        half = font("title", 114).getlength(titles[r]) / 2
        for sign in (-1, 1):
            sparkle(d, 540 + sign * (half + 66), 1102, 18, red)
        label(im, (540, 1213), lines[r], 44, dark, "regular")
        for n in range(9):
            x = 76 + 104 * n
            d.rounded_rectangle((x, 1283, x + 94, 1294), 6, red if n < r else "#DBD2B9")
    return im


def main_scene(r, t):
    im = page(r).copy()
    d = ImageDraw.Draw(im)
    intro = r == -1
    row = (0 if t < 1.1 else 3) if intro else r
    scene = portrait(
        row, t if not intro or t < 1.1 else t - 1.1, 774, intro and t < 1.1
    )
    mount(im, scene, 540, 591)
    if not intro:
        x = 76 + 104 * r
        d.rounded_rectangle((x, 1283, x + max(10, 94 * clip(t / 2.36)), 1294), 6, red)
    for x, y, rad in [(123, 342, 27), (158, 296, 10), (956, 816, 24), (913, 889, 13)]:
        sparkle(
            d,
            x,
            y,
            rad * (1 + 0.16 * sin(t * pi / 0.6 + x)),
            red if rad > 18 else "#EC9B22",
        )
    return im


grid = bg.copy()
header(grid, 9)
for r in range(9):
    x = 214 + 326 * (r % 3)
    y = 314 + 382 * (r // 3)
    label(grid, (x, y + 171), titles[r], 42, dark, "bold")


def outro(t):
    im = grid.copy()
    for r in range(9):
        x = 214 + 326 * (r % 3)
        y = 314 + 382 * (r // 3)
        sc = portrait(r, t % 2.4, 260)
        mount(im, sc, x, y)
    return im


def render(n):
    chapter = n // bar
    if chapter >= 10:
        return outro((n - 10 * bar) / fps)
    return main_scene(chapter - 1, (n % bar) / fps)


def contact():
    im = Image.new("RGB", (360 * 4, 450 * 3), "#E6E0C3")
    for i in range(11):
        frame = render(i * 72 + 27)
        im.paste(
            frame.resize((356, 445), Image.Resampling.LANCZOS),
            (i % 4 * 360, i // 4 * 450),
        )
        if i in (0, 1, 10):
            frame.save(f"build/example{i}.png")
    im.save("build/story.jpg", quality=92)


if __name__ == "__main__" and len(sys.argv) < 2:
    sys.exit("Usage: show.py contact | movie FFMPEG")
if __name__ == "__main__" and sys.argv[1] == "contact":
    contact()
if __name__ == "__main__" and sys.argv[1] == "movie":
    if len(sys.argv) != 3:
        sys.exit("Pass the FFmpeg executable as the last argument.")
    enc = sp.Popen(
        [
            sys.argv[2],
            "-v",
            "error",
            "-y",
            "-f",
            "rawvideo",
            "-pixel_format",
            "rgb24",
            "-video_size",
            f"{W}x{H}",
            "-framerate",
            str(fps),
            "-i",
            "pipe:0",
            "-an",
            "-c:v",
            "libx264",
            "-threads",
            "6",
            "-crf",
            "16",
            "-pix_fmt",
            "yuv420p",
            "-preset",
            "veryfast",
            "-g",
            "72",
            "-force_key_frames",
            "expr:gte(t,n_forced*2.4)",
            "-vf",
            "scale=out_color_matrix=bt709:out_range=tv",
            "-colorspace",
            "bt709",
            "-color_primaries",
            "bt709",
            "-color_trc",
            "bt709",
            "build/motion.mp4",
        ],
        stdin=sp.PIPE,
    )
    displayed = set()
    for n in range(N):
        if bar <= n < 10 * bar:
            r = n // bar - 1
            displayed.add((r, idx(r, n % bar / fps)))
        enc.stdin.write(render(n).tobytes())
    enc.stdin.close()
    if enc.wait() != 0:
        raise RuntimeError("FFmpeg could not finish encoding the showcase")
    if displayed != set(frames):
        raise RuntimeError("At least one pose was skipped during rendering")
    print(len(displayed), "poses shown,", N, "frames")
