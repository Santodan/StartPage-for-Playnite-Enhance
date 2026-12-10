"""Second set of example media: 5 more GIFs and 5 more images in each folder (original artwork, generated here).

    python make_more_examples.py      (needs Pillow and numpy; run make_examples.py first for the shared helpers)

line/         wheel, fish, flame, butterfly, rocket GIFs; controller, trophy, moon, leaf, coin PNGs (transparent)
backgrounds/  rain, snow, fireflies, plasma, clouds GIFs; mountains, color blobs, night city, forest, planet PNGs (1920x1080)
transitions/  iris, diamonds, shutters, paint blobs (full frame) and confetti (transparent) GIFs; loading card, vignette,
              gold flash, checker and star overlay PNGs (1920x1080)
intros/       logo pulse, loading dots, ring spinner, letters drop, equalizer GIFs; logo, welcome, neon, minimal and night
              cards (1920x1080)
"""
import math
import os
import sys

sys.dont_write_bytecode = True
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import make_examples as base
from make_examples import save_gif, canvas, shrink, intro_font, clamp01, ease, FULL_W, FULL_H, SS

HERE = base.HERE
LINE, BACK, TRANS, INTROS = base.LINE, base.BACK, base.TRANS, os.path.join(base.HERE, 'intros')
W, H = FULL_W, FULL_H
RNG = np.random.default_rng(2026)


def opaque_gif(frames, path, ms, colors=96):
    pal = [im.convert('RGB').quantize(colors=colors, method=Image.MEDIANCUT) for im in frames]
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=ms, loop=0, optimize=False)


def text_center(draw, text, font, cy, fill, w=W):
    box = draw.textbbox((0, 0), text, font=font)
    draw.text((w / 2 - (box[2] - box[0]) / 2, cy - (box[3] - box[1]) / 2 - box[1]), text, font=font, fill=fill)


def logo(size):
    icon = Image.open(os.path.join(HERE, '..', '..', 'source', 'StartPage', 'icon.png')).convert('RGBA')
    return icon.resize((size, size), Image.LANCZOS)


# ====================== line/ (transparent, small) ======================
def wheel():
    frames = []
    for i in range(12):
        a = i / 12 * 2 * math.pi / 6
        im = canvas(80, 80); d = ImageDraw.Draw(im); c = 40 * SS; r = 34 * SS
        d.ellipse([c - r, c - r, c + r, c + r], fill=(40, 40, 48, 255))
        d.ellipse([c - r + 7 * SS, c - r + 7 * SS, c + r - 7 * SS, c + r - 7 * SS], fill=(190, 196, 210, 255))
        for k in range(6):
            ang = a + k * math.pi / 3
            d.line([(c, c), (c + (r - 8 * SS) * math.cos(ang), c + (r - 8 * SS) * math.sin(ang))], fill=(70, 74, 86, 255), width=4 * SS)
        d.ellipse([c - 7 * SS, c - 7 * SS, c + 7 * SS, c + 7 * SS], fill=(230, 80, 60, 255))
        frames.append(shrink(im, 80, 80))
    save_gif(frames, os.path.join(LINE, 'rolling-wheel.gif'), 40)


def fish():
    frames = []
    for i in range(10):
        t = i / 10; wag = math.sin(t * 2 * math.pi)
        im = canvas(110, 70); d = ImageDraw.Draw(im); s = SS
        d.polygon([(28 * s, 35 * s), (6 * s, (20 + wag * 6) * s), (10 * s, 35 * s), (6 * s, (50 + wag * 6) * s)], fill=(240, 130, 40, 255))  # tail
        d.ellipse([22 * s, 14 * s, 96 * s, 56 * s], fill=(255, 160, 50, 255))
        d.polygon([(50 * s, 16 * s), (66 * s, 4 * s), (72 * s, 18 * s)], fill=(240, 130, 40, 255))  # fin
        for k in range(3):
            d.arc([(44 + k * 12) * s, 18 * s, (62 + k * 12) * s, 52 * s], 300, 60, fill=(255, 210, 120, 255), width=2 * s)
        d.ellipse([78 * s, 26 * s, 86 * s, 34 * s], fill=(20, 20, 30, 255))
        frames.append(shrink(im, 110, 70))
    save_gif(frames, os.path.join(LINE, 'fish-swimming.gif'), 70)


def flame():
    frames = []
    for i in range(10):
        t = i / 10
        im = canvas(64, 96); d = ImageDraw.Draw(im); s = SS
        for layer, (col, scale) in enumerate([((230, 70, 30, 255), 1.0), ((255, 150, 40, 255), 0.72), ((255, 230, 120, 255), 0.42)]):
            sway = math.sin(t * 2 * math.pi + layer) * 5 * scale
            top = (10 + 8 * math.sin(t * 4 * math.pi + layer) + (1 - scale) * 30) * s
            pts = [(32 * s + sway * s, top)]
            for k in range(21):
                a = math.pi * k / 20
                pts.append((32 * s + math.cos(a) * 24 * scale * s, (70 + math.sin(a) * 22 * scale) * s))
            d.polygon(pts, fill=col)
        frames.append(shrink(im, 64, 96))
    save_gif(frames, os.path.join(LINE, 'flame.gif'), 60)


def butterfly():
    frames = []
    for i in range(10):
        t = i / 10; open_ = 0.25 + 0.75 * abs(math.cos(t * math.pi))
        im = canvas(96, 80); d = ImageDraw.Draw(im); s = SS; cx, cy = 48 * s, 42 * s
        for side in (-1, 1):  # wings attached at the body, opening and closing
            up = 40 * open_ * s; low = 30 * open_ * s
            d.ellipse([min(cx, cx + side * up), cy - 32 * s, max(cx, cx + side * up), cy + 4 * s], fill=(110, 70, 220, 255))
            d.ellipse([min(cx, cx + side * low), cy - 2 * s, max(cx, cx + side * low), cy + 26 * s], fill=(80, 170, 240, 255))
        d.ellipse([cx - 4 * s, cy - 24 * s, cx + 4 * s, cy + 26 * s], fill=(40, 30, 50, 255))
        d.line([(cx, cy - 22 * s), (cx + 10 * s, cy - 36 * s)], fill=(40, 30, 50, 255), width=2 * s)
        d.line([(cx, cy - 22 * s), (cx - 10 * s, cy - 36 * s)], fill=(40, 30, 50, 255), width=2 * s)
        frames.append(shrink(im, 96, 80))
    save_gif(frames, os.path.join(LINE, 'butterfly.gif'), 60)


def rocket():
    frames = []
    for i in range(8):
        t = i / 8
        im = canvas(130, 64); d = ImageDraw.Draw(im); s = SS
        flick = 1 + 0.25 * math.sin(t * 2 * math.pi * 2)
        d.polygon([(30 * s, 24 * s), ((30 - 26 * flick) * s, 32 * s), (30 * s, 40 * s)], fill=(255, 160, 40, 255))
        d.polygon([(30 * s, 27 * s), ((30 - 14 * flick) * s, 32 * s), (30 * s, 37 * s)], fill=(255, 240, 150, 255))
        d.rounded_rectangle([30 * s, 20 * s, 96 * s, 44 * s], radius=10 * s, fill=(225, 230, 240, 255))
        d.polygon([(96 * s, 20 * s), (124 * s, 32 * s), (96 * s, 44 * s)], fill=(220, 60, 60, 255))
        d.polygon([(38 * s, 20 * s), (28 * s, 6 * s), (54 * s, 20 * s)], fill=(220, 60, 60, 255))
        d.polygon([(38 * s, 44 * s), (28 * s, 58 * s), (54 * s, 44 * s)], fill=(220, 60, 60, 255))
        d.ellipse([70 * s, 25 * s, 84 * s, 39 * s], fill=(70, 150, 230, 255))
        frames.append(shrink(im, 130, 64))
    save_gif(frames, os.path.join(LINE, 'rocket.gif'), 50)


def line_images():
    s = SS
    im = canvas(128, 96); d = ImageDraw.Draw(im)  # gamepad
    d.rounded_rectangle([14 * s, 24 * s, 114 * s, 72 * s], radius=24 * s, fill=(60, 66, 84, 255))
    d.ellipse([6 * s, 40 * s, 44 * s, 88 * s], fill=(60, 66, 84, 255)); d.ellipse([84 * s, 40 * s, 122 * s, 88 * s], fill=(60, 66, 84, 255))
    d.rectangle([28 * s, 42 * s, 36 * s, 62 * s], fill=(220, 225, 235, 255)); d.rectangle([22 * s, 48 * s, 42 * s, 56 * s], fill=(220, 225, 235, 255))
    for (x, y, col) in [(92, 44, (90, 200, 120)), (102, 52, (230, 80, 80)), (82, 52, (80, 150, 240)), (92, 60, (240, 200, 70))]:
        d.ellipse([(x - 5) * s, (y - 5) * s, (x + 5) * s, (y + 5) * s], fill=col + (255,))
    shrink(im, 128, 96).save(os.path.join(LINE, 'gamepad.png'), optimize=True)
    im = canvas(96, 112); d = ImageDraw.Draw(im)  # trophy
    gold, dark = (245, 190, 50, 255), (200, 140, 30, 255)
    d.pieslice([18 * s, -20 * s, 78 * s, 64 * s], 0, 180, fill=gold)
    d.arc([2 * s, 8 * s, 30 * s, 44 * s], 90, 270, fill=dark, width=6 * s); d.arc([66 * s, 8 * s, 94 * s, 44 * s], 270, 90, fill=dark, width=6 * s)
    d.rectangle([42 * s, 62 * s, 54 * s, 84 * s], fill=dark); d.rounded_rectangle([24 * s, 84 * s, 72 * s, 104 * s], radius=4 * s, fill=gold)
    shrink(im, 96, 112).save(os.path.join(LINE, 'trophy.png'), optimize=True)
    im = canvas(96, 96); d = ImageDraw.Draw(im)  # crescent moon
    d.ellipse([10 * s, 10 * s, 86 * s, 86 * s], fill=(250, 236, 180, 255)); d.ellipse([34 * s, 2 * s, 102 * s, 70 * s], fill=(0, 0, 0, 0))
    shrink(im, 96, 96).save(os.path.join(LINE, 'moon.png'), optimize=True)
    im = canvas(96, 96); d = ImageDraw.Draw(im)  # leaf: two arcs meeting at the tip and the stem, with veins
    outline = [(48 * s + 34 * s * math.sin(math.pi * k / 30), (10 + 76 * k / 30) * s) for k in range(31)]
    outline += [(48 * s - 34 * s * math.sin(math.pi * k / 30), (86 - 76 * k / 30) * s) for k in range(31)]
    d.polygon(outline, fill=(80, 170, 70, 255))
    d.line([(48 * s, 6 * s), (48 * s, 94 * s)], fill=(40, 110, 40, 255), width=3 * s)
    for k in range(4):
        y0 = (26 + k * 14) * s
        d.line([(48 * s, y0 + 8 * s), (30 * s, y0)], fill=(50, 130, 50, 255), width=2 * s); d.line([(48 * s, y0 + 8 * s), (66 * s, y0)], fill=(50, 130, 50, 255), width=2 * s)
    shrink(im, 96, 96).save(os.path.join(LINE, 'leaf.png'), optimize=True)
    im = canvas(96, 96); d = ImageDraw.Draw(im)  # coin
    d.ellipse([6 * s, 6 * s, 90 * s, 90 * s], fill=(210, 150, 30, 255)); d.ellipse([14 * s, 14 * s, 82 * s, 82 * s], fill=(250, 200, 60, 255))
    f = intro_font(44 * s); text_center(d, '$', f, 48 * s, (200, 140, 30, 255), w=96 * s)
    shrink(im, 96, 96).save(os.path.join(LINE, 'coin.png'), optimize=True)


# ====================== backgrounds/ (1920x1080) ======================
def rain():
    drops = RNG.random((420, 3)); frames = []
    for i in range(16):
        t = i / 16
        im = Image.new('RGB', (W, H), (14, 22, 40)); d = ImageDraw.Draw(im)
        for x, y, z in drops:
            py = ((y + t) % 1.0) * (H + 120) - 60; px = x * W + py * 0.12
            length = 30 + 50 * z; c = int(90 + 100 * z)
            d.line([(px, py), (px + length * 0.12, py + length)], fill=(c, c + 20, min(255, c + 60)), width=1 + int(z * 2))
        frames.append(im)
    opaque_gif(frames, os.path.join(BACK, 'rain.gif'), 50, 32)


def snow():
    flakes = RNG.random((350, 4)); frames = []
    for i in range(24):
        t = i / 24
        im = Image.new('RGB', (W, H), (26, 36, 60)); d = ImageDraw.Draw(im)
        for x, y, z, ph in flakes:
            py = ((y + t) % 1.0) * (H + 40) - 20; px = (x * W + 20 * math.sin((t + ph) * 2 * math.pi)) % W
            r = 1.5 + 4 * z
            d.ellipse([px - r, py - r, px + r, py + r], fill=(230, 238, 255))
        frames.append(im)
    opaque_gif(frames, os.path.join(BACK, 'snow.gif'), 70, 16)


def fireflies():
    flies = RNG.random((70, 4)); frames = []
    for i in range(24):
        t = i / 24
        im = Image.new('RGB', (W, H), (6, 16, 12)); glow = Image.new('L', (W, H), 0); g = ImageDraw.Draw(glow)
        for x, y, ph, sp in flies:
            px = x * W + 40 * math.sin((t + ph) * 2 * math.pi); py = y * H + 30 * math.cos((t * 2 + ph) * 2 * math.pi)
            b = int(255 * (0.5 + 0.5 * math.sin((t + ph) * 4 * math.pi)))
            g.ellipse([px - 16, py - 16, px + 16, py + 16], fill=b)
        glow = glow.filter(ImageFilter.GaussianBlur(10)).point(lambda v: min(255, v * 2))
        im.paste(Image.new('RGB', (W, H), (210, 255, 120)), (0, 0), glow)
        frames.append(im)
    opaque_gif(frames, os.path.join(BACK, 'fireflies.gif'), 80, 48)


def plasma():
    y, x = np.mgrid[0:H // 2, 0:W // 2].astype(np.float32); x /= 160; y /= 160; frames = []
    for i in range(12):
        t = i / 12 * 2 * math.pi
        v = np.sin(x + t) + np.sin(y * 1.3 - t) + np.sin((x + y) * 0.7 + t) + np.sin(np.sqrt(x * x + y * y) - t)
        img = np.stack([128 + 90 * np.sin(v + t), 80 + 60 * np.sin(v + 2.1), 160 + 90 * np.sin(v + 4.2)], -1)
        frames.append(Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), 'RGB').resize((W, H), Image.BILINEAR))
    opaque_gif(frames, os.path.join(BACK, 'plasma.gif'), 120, 48)


def clouds():
    blobs = RNG.random((14, 3)); frames = []
    sky = np.zeros((H, W, 3), np.uint8); yy = np.linspace(0, 1, H)[:, None, None]
    sky[:] = (np.array([70, 130, 210]) * (1 - yy) + np.array([170, 210, 240]) * yy).astype(np.uint8)
    for i in range(20):
        t = i / 20
        im = Image.fromarray(sky.copy(), 'RGB'); mask = Image.new('L', (W, H), 0); m = ImageDraw.Draw(mask)
        for x, y, z in blobs:
            px = ((x + t * (0.3 + 0.4 * z)) % 1.2 - 0.1) * W; py = y * H * 0.7; r = 120 + 140 * z
            for k in range(4):
                m.ellipse([px - r + k * r * 0.5, py - r * 0.5, px + r * 0.4 + k * r * 0.5, py + r * 0.4], fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(30))
        im.paste(Image.new('RGB', (W, H), (250, 252, 255)), (0, 0), mask)
        frames.append(im)
    opaque_gif(frames, os.path.join(BACK, 'clouds.gif'), 90, 48)


def background_images():
    yy = np.linspace(0, 1, H)[:, None, None]
    def gradient(top, bottom):
        return Image.fromarray(np.repeat((np.array(top) * (1 - yy) + np.array(bottom) * yy).astype(np.uint8), W, axis=1), 'RGB')
    im = gradient((250, 180, 120), (110, 80, 140)); d = ImageDraw.Draw(im)  # mountains
    for k, col in enumerate([(120, 90, 150), (80, 60, 120), (50, 36, 84), (28, 20, 50)]):
        pts = [(0, H)] + [(x, H * (0.45 + 0.12 * k) - 120 * abs(math.sin(x / (300 - 40 * k) + k * 1.7)) - 40 * math.sin(x / 97 + k)) for x in range(0, W + 20, 20)] + [(W, H)]
        d.polygon(pts, fill=col)
    im.save(os.path.join(BACK, 'mountains.png'), optimize=True)
    im = Image.new('RGB', (W, H), (20, 20, 40)); layer = Image.new('RGB', (W, H), (20, 20, 40)); d = ImageDraw.Draw(layer)  # color blobs
    for (x, y, r, col) in [(0.2, 0.3, 500, (230, 80, 150)), (0.75, 0.25, 520, (80, 120, 240)), (0.55, 0.8, 560, (60, 200, 190)), (0.1, 0.9, 400, (250, 170, 60))]:
        d.ellipse([x * W - r, y * H - r, x * W + r, y * H + r], fill=col)
    layer.filter(ImageFilter.GaussianBlur(180)).save(os.path.join(BACK, 'color-blobs.png'), optimize=True)
    im = gradient((10, 14, 40), (40, 30, 80)); d = ImageDraw.Draw(im)  # night city
    for x, y in RNG.random((160, 2)): d.point((x * W, y * H * 0.5), fill=(220, 220, 255))
    x = 0
    while x < W:
        bw = int(RNG.integers(60, 160)); bh = int(RNG.integers(200, 620))
        d.rectangle([x, H - bh, x + bw, H], fill=(18, 18, 34))
        for wy in range(H - bh + 16, H - 10, 26):
            for wx in range(x + 10, x + bw - 12, 20):
                if RNG.random() < 0.35: d.rectangle([wx, wy, wx + 8, wy + 12], fill=(250, 210, 120))
        x += bw + int(RNG.integers(2, 12))
    im.save(os.path.join(BACK, 'night-city.png'), optimize=True)
    im = gradient((200, 225, 230), (120, 160, 150)); d = ImageDraw.Draw(im)  # forest
    for k, col in enumerate([(130, 170, 160), (90, 130, 110), (50, 90, 70), (24, 54, 40)]):
        base_y = H * (0.55 + 0.12 * k); spacing = 70 - 10 * k
        for xi in range(-1, W // spacing + 2):
            px = xi * spacing + (k * 37) % spacing; th = 180 + 60 * k + 40 * math.sin(xi * 1.7 + k)
            d.polygon([(px, base_y - th), (px - 40 - 6 * k, base_y + 10), (px + 40 + 6 * k, base_y + 10)], fill=col)
        d.rectangle([0, base_y, W, H], fill=col)
    im.save(os.path.join(BACK, 'forest.png'), optimize=True)
    im = Image.new('RGB', (W, H), (4, 6, 18)); d = ImageDraw.Draw(im)  # planet
    for x, y, z in RNG.random((500, 3)): r = 0.5 + 1.5 * z; d.ellipse([x * W - r, y * H - r, x * W + r, y * H + r], fill=(200, 210, 255))
    cx, cy, r = W * 0.62, H * 0.55, 300
    planet = Image.new('L', (W, H), 0); ImageDraw.Draw(planet).ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
    shade = Image.fromarray(np.clip(np.stack([180 - 60 * np.linspace(0, 1, W)[None, :] + 0 * np.ones((H, 1)), 110 - 40 * np.linspace(0, 1, W)[None, :] + 0 * np.ones((H, 1)), 80 + 0 * np.ones((H, W))], -1), 0, 255).astype(np.uint8), 'RGB')
    im.paste(shade, (0, 0), planet)
    d.ellipse([cx - r * 1.9, cy - r * 0.35, cx + r * 1.9, cy + r * 0.35], outline=(230, 200, 150), width=10)
    im.save(os.path.join(BACK, 'planet.png'), optimize=True)


# ====================== transitions/ (1920x1080) ======================
def iris():
    frames = []
    for i in range(18):
        t = i / 17; open_ = abs(1 - 2 * t)  # closes to black, then opens
        im = Image.new('RGBA', (W, H), (8, 8, 16, 255)); d = ImageDraw.Draw(im)
        r = open_ * math.hypot(W, H) / 2
        d.ellipse([W / 2 - r, H / 2 - r, W / 2 + r, H / 2 + r], fill=(0, 0, 0, 0))
        frames.append(im)
    save_gif(frames, os.path.join(TRANS, 'circle-iris.gif'), 40)


def diamonds():
    frames = []; cell = 120
    for i in range(18):
        t = i / 17
        im = Image.new('RGB', (W, H), (12, 16, 30)); d = ImageDraw.Draw(im)
        for gy in range(0, H + cell, cell):
            for gx in range(0, W + cell, cell):
                delay = (gx / W) * 0.5; p = clamp01((t - delay) * 2.0)
                s = cell * (math.sin(p * math.pi))
                if s > 1: d.polygon([(gx, gy - s), (gx + s, gy), (gx, gy + s), (gx - s, gy)], fill=(70, 120, 230))
        frames.append(im)
    opaque_gif(frames, os.path.join(TRANS, 'diamonds.gif'), 45, 16)


def shutters():
    frames = []; slats = 12
    for i in range(18):
        t = i / 17; close = math.sin(t * math.pi)
        im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for k in range(slats):
            y0 = k * H / slats; hgt = H / slats * close
            d.rectangle([0, y0, W, y0 + hgt], fill=(30, 34, 46, 255))
            if hgt > 4: d.rectangle([0, y0 + hgt - 4, W, y0 + hgt], fill=(255, 196, 64, 255))
        frames.append(im)
    save_gif(frames, os.path.join(TRANS, 'shutters.gif'), 40)


def paint_blobs():
    blobs = RNG.random((18, 3)); frames = []
    colors = [(240, 90, 120), (90, 160, 240), (250, 200, 70), (120, 220, 150)]
    for i in range(20):
        t = i / 19; grow = math.sin(t * math.pi) * 1.15
        im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for k, (x, y, z) in enumerate(blobs):
            r = grow * (260 + 200 * z)
            d.ellipse([x * W - r, y * H - r, x * W + r, y * H + r], fill=colors[k % 4] + (255,))
        frames.append(im)
    save_gif(frames, os.path.join(TRANS, 'paint-blobs.gif'), 45)


def confetti():
    bits = RNG.random((160, 5)); frames = []
    colors = [(240, 90, 120), (90, 160, 240), (250, 200, 70), (120, 220, 150), (200, 120, 240)]
    for i in range(22):
        t = i / 21
        im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        for k, (x, vy, sp, z, ph) in enumerate(bits):
            px = W / 2 + (x - 0.5) * W * 1.2 * ease(t); py = H * 0.55 - (0.7 + 0.5 * vy) * H * math.sin(t * math.pi * 0.9) + t * t * H * 0.4
            a = (ph + t * (2 + 4 * sp)) * math.pi; sz = 10 + 14 * z
            pts = [(px + sz * math.cos(a + q * math.pi / 2), py + sz * 0.5 * math.sin(a + q * math.pi / 2)) for q in range(4)]
            d.polygon(pts, fill=colors[k % 5] + (255,))
        frames.append(im)
    save_gif(frames, os.path.join(TRANS, 'confetti.gif'), 45)


def transition_images():
    im = Image.new('RGB', (W, H), (10, 14, 30)); d = ImageDraw.Draw(im)  # loading card
    text_center(d, 'Loading...', intro_font(96), H / 2, (240, 244, 255))
    d.rounded_rectangle([W / 2 - 300, H / 2 + 90, W / 2 + 300, H / 2 + 104], radius=7, fill=(40, 50, 80)); d.rounded_rectangle([W / 2 - 300, H / 2 + 90, W / 2 + 60, H / 2 + 104], radius=7, fill=(255, 196, 64))
    im.save(os.path.join(TRANS, 'loading-card.png'), optimize=True)
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    dist = np.sqrt(((x - W / 2) / (W / 2)) ** 2 + ((y - H / 2) / (H / 2)) ** 2)
    alpha = np.clip((dist - 0.55) * 1.6, 0, 1) * 235  # dark vignette frame, transparent middle
    Image.fromarray(np.dstack([np.zeros((H, W, 3), np.uint8), alpha.astype(np.uint8)]), 'RGBA').save(os.path.join(TRANS, 'vignette-frame.png'), optimize=True)
    flash = np.clip(1 - dist * 0.9, 0, 1) ** 1.5 * 255  # radial gold light
    Image.fromarray(np.dstack([np.full((H, W), 255, np.uint8), np.full((H, W), 210, np.uint8), np.full((H, W), 120, np.uint8), flash.astype(np.uint8)]), 'RGBA').save(os.path.join(TRANS, 'gold-flash.png'), optimize=True)
    im = Image.new('RGB', (W, H), (24, 28, 44)); d = ImageDraw.Draw(im)  # checker
    for gy in range(0, H, 120):
        for gx in range(0, W, 120):
            if (gx // 120 + gy // 120) % 2 == 0: d.rectangle([gx, gy, gx + 119, gy + 119], fill=(40, 70, 140))
    im.save(os.path.join(TRANS, 'checker.png'), optimize=True)
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)  # star overlay
    for x, y, z in RNG.random((90, 3)):
        px, py, s = x * W, y * H, 6 + 22 * z
        d.polygon([(px, py - s), (px + s * 0.25, py), (px, py + s), (px - s * 0.25, py)], fill=(255, 240, 190, 255))
        d.polygon([(px - s, py), (px, py + s * 0.25), (px + s, py), (px, py - s * 0.25)], fill=(255, 240, 190, 255))
    im.save(os.path.join(TRANS, 'star-overlay.png'), optimize=True)


# ====================== intros/ (1920x1080) ======================
def intro_bg(top=(8, 12, 26), glow=(22, 38, 84)):
    im = Image.new('RGB', (W, H), top); mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).ellipse([W / 2 - 780, H / 2 - 540, W / 2 + 780, H / 2 + 450], fill=255)
    im.paste(Image.new('RGB', (W, H), glow), (0, 0), mask.filter(ImageFilter.GaussianBlur(240)))
    return im


def logo_pulse():
    bg = intro_bg(); icon = logo(480); frames = []
    for i in range(20):
        b = (1 - math.cos(2 * math.pi * i / 20)) / 2
        im = bg.copy().convert('RGBA'); halo = Image.new('L', (W, H), 0); r = 260 + 60 * b
        ImageDraw.Draw(halo).ellipse([W / 2 - r, 430 - r, W / 2 + r, 430 + r], fill=int(110 + 120 * b))
        im.paste(Image.new('RGBA', (W, H), (255, 196, 64, 255)), (0, 0), halo.filter(ImageFilter.GaussianBlur(100)))
        size = int(480 * (1 + 0.04 * b)); ic = icon.resize((size, size), Image.LANCZOS)
        im.alpha_composite(ic, (int(W / 2 - size / 2), int(430 - size / 2)))
        d = ImageDraw.Draw(im); text_center(d, 'StartPage', intro_font(96), 820, (245, 247, 252)); text_center(d, 'Enhanced', intro_font(52, False), 910, (255, 196, 64))
        frames.append(im)
    opaque_gif(frames, os.path.join(INTROS, 'logo-pulse.gif'), 100, 128)


def loading_dots():
    bg = intro_bg(); frames = []
    for i in range(18):
        t = i / 18
        im = bg.copy(); d = ImageDraw.Draw(im)
        for k in range(3):
            jump = max(0, math.sin((t - k * 0.15) * 2 * math.pi)) * 60
            cx = W / 2 + (k - 1) * 90; cy = H / 2 - jump
            d.ellipse([cx - 26, cy - 26, cx + 26, cy + 26], fill=(255, 196, 64) if k == 1 else (120, 170, 255))
        text_center(d, 'Loading your library', intro_font(56, False), H / 2 + 140, (220, 228, 245))
        frames.append(im)
    opaque_gif(frames, os.path.join(INTROS, 'loading-dots.gif'), 60, 48)


def ring_spinner():
    bg = intro_bg((6, 10, 20), (30, 20, 60)); frames = []
    for i in range(18):
        a = i / 18 * 360
        im = bg.copy(); d = ImageDraw.Draw(im)
        d.arc([W / 2 - 140, H / 2 - 200, W / 2 + 140, H / 2 + 80], 0, 360, fill=(40, 46, 80), width=18)
        d.arc([W / 2 - 140, H / 2 - 200, W / 2 + 140, H / 2 + 80], a, a + 100, fill=(140, 110, 255), width=18)
        d.arc([W / 2 - 140, H / 2 - 200, W / 2 + 140, H / 2 + 80], a + 180, a + 230, fill=(255, 196, 64), width=18)
        text_center(d, 'Starting Playnite', intro_font(64), H / 2 + 200, (235, 240, 255))
        frames.append(im)
    opaque_gif(frames, os.path.join(INTROS, 'ring-spinner.gif'), 50, 48)


def letters_drop():
    bg = intro_bg((10, 8, 24), (60, 20, 70)); word = 'GAME ON'; font = intro_font(220); frames = []
    widths = [ImageDraw.Draw(bg).textbbox((0, 0), ch, font=font)[2] for ch in word]; total = sum(widths) + 20 * (len(word) - 1)
    for i in range(30):
        t = i / 29
        im = bg.copy(); d = ImageDraw.Draw(im); x = W / 2 - total / 2
        for k, ch in enumerate(word):
            p = clamp01((t - k * 0.07) / 0.35); drop = (1 - ease(p)) * -400 + math.sin(p * math.pi) * 20
            col = (255, 196, 64) if k % 2 == 0 else (245, 247, 252)
            if p > 0: d.text((x, H / 2 - 140 + drop), ch, font=font, fill=col)
            x += widths[k] + 20
        frames.append(im)
    frames += [frames[-1]] * 10  # hold the word
    opaque_gif(frames, os.path.join(INTROS, 'letters-drop.gif'), 50, 48)


def equalizer():
    bg = intro_bg((6, 8, 18), (16, 40, 60)); frames = []; bars = 16
    phases = RNG.random(bars) * 2 * math.pi
    for i in range(20):
        t = i / 20
        im = bg.copy(); d = ImageDraw.Draw(im)
        for k in range(bars):
            hgt = 60 + 220 * (0.5 + 0.5 * math.sin(t * 2 * math.pi * 2 + phases[k]))
            x = W / 2 + (k - bars / 2) * 50 + 10
            d.rounded_rectangle([x, H / 2 + 60 - hgt, x + 32, H / 2 + 60], radius=8, fill=(int(80 + 10 * k), int(200 - 6 * k), 255))
        text_center(d, 'Press start', intro_font(60), H / 2 + 180, (230, 240, 255))
        frames.append(im)
    opaque_gif(frames, os.path.join(INTROS, 'equalizer.gif'), 70, 64)


def intro_images():
    im = intro_bg(); icon = logo(480); im = im.convert('RGBA'); halo = Image.new('L', (W, H), 0)  # logo card
    ImageDraw.Draw(halo).ellipse([W / 2 - 300, 130, W / 2 + 300, 730], fill=170)
    im.paste(Image.new('RGBA', (W, H), (255, 196, 64, 255)), (0, 0), halo.filter(ImageFilter.GaussianBlur(110)))
    im.alpha_composite(icon, (W // 2 - 240, 190)); d = ImageDraw.Draw(im)
    text_center(d, 'StartPage', intro_font(96), 820, (245, 247, 252)); text_center(d, 'Enhanced', intro_font(52, False), 910, (255, 196, 64))
    im.convert('RGB').save(os.path.join(INTROS, 'logo-card.png'), optimize=True)
    im = intro_bg((20, 12, 30), (90, 40, 80)); d = ImageDraw.Draw(im)  # welcome card
    text_center(d, 'Welcome back', intro_font(140), H / 2 - 40, (255, 240, 230)); text_center(d, 'your games are waiting', intro_font(52, False), H / 2 + 90, (250, 180, 170))
    im.save(os.path.join(INTROS, 'welcome-card.png'), optimize=True)
    im = Image.new('RGB', (W, H), (8, 2, 20)); layer = Image.new('RGBA', (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)  # neon card
    text_center(ld, 'READY TO PLAY', intro_font(170), H / 2, (255, 90, 220, 255))
    im = im.convert('RGBA'); im.alpha_composite(layer.filter(ImageFilter.GaussianBlur(22))); im.alpha_composite(layer.filter(ImageFilter.GaussianBlur(6))); im.alpha_composite(layer)
    ImageDraw.Draw(im).rectangle([W / 2 - 700, H / 2 + 140, W / 2 + 700, H / 2 + 146], fill=(120, 220, 255, 255))
    im.convert('RGB').save(os.path.join(INTROS, 'neon-card.png'), optimize=True)
    yy = np.linspace(0, 1, H)[:, None, None]  # minimal card
    im = Image.fromarray(np.repeat((np.array([240, 236, 228]) * (1 - yy) + np.array([220, 210, 196]) * yy).astype(np.uint8), W, axis=1), 'RGB'); d = ImageDraw.Draw(im)
    text_center(d, "Let's play", intro_font(150), H / 2 - 20, (40, 36, 48)); d.rectangle([W / 2 - 60, H / 2 + 90, W / 2 + 60, H / 2 + 96], fill=(230, 120, 60))
    im.save(os.path.join(INTROS, 'minimal-card.png'), optimize=True)
    im = intro_bg((4, 6, 20), (20, 30, 70)); d = ImageDraw.Draw(im)  # night card
    for x, y, z in RNG.random((300, 3)): r = 0.6 + 1.8 * z; d.ellipse([x * W - r, y * H - r, x * W + r, y * H + r], fill=(220, 225, 255))
    d.ellipse([W * 0.72 - 90, 160, W * 0.72 + 90, 340], fill=(250, 236, 180)); d.ellipse([W * 0.72 - 40, 130, W * 0.72 + 130, 300], fill=(10, 16, 40))
    text_center(d, 'Good evening', intro_font(140), H / 2 + 40, (235, 240, 255))
    im.save(os.path.join(INTROS, 'night-card.png'), optimize=True)


if __name__ == '__main__':
    for folder in (LINE, BACK, TRANS, INTROS): os.makedirs(folder, exist_ok=True)
    wheel(); fish(); flame(); butterfly(); rocket(); line_images()
    rain(); snow(); fireflies(); plasma(); clouds(); background_images()
    iris(); diamonds(); shutters(); paint_blobs(); confetti(); transition_images()
    logo_pulse(); loading_dots(); ring_spinner(); letters_drop(); equalizer(); intro_images()
    print('done')
