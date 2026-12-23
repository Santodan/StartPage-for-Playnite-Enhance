"""Third set of example media: 5 more GIFs in each folder, around heartbeats, lightning and light (original artwork).

    python make_extra_examples.py     (needs Pillow and numpy; uses the helpers of make_examples.py and make_more_examples.py)

line/         ECG pulse, lightning bolt, electric arc, twinkling sparkles, pulsing orb (small, transparent)
backgrounds/  thunderstorm, heartbeat monitor, neon grid, rising bubbles, light rays (looping, 1920x1080)
transitions/  lightning flash and glitch (full frame); heartbeat pulse, ripple wave and light sweep (transparent)
intros/       heartbeat logo, lightning logo, neon sign, orbiting dots, glitch title (1920x1080)
"""
import math
import os
import sys

sys.dont_write_bytecode = True
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

import make_examples as base
from make_examples import save_gif, canvas, shrink, intro_font, clamp01, ease, full_frame, FULL_W, FULL_H, SS
from make_more_examples import opaque_gif, text_center, logo

HERE = base.HERE
LINE, BACK, TRANS, INTROS = base.LINE, base.BACK, base.TRANS, os.path.join(base.HERE, 'intros')
W, H = FULL_W, FULL_H
HW, HH = W // 2, H // 2  # full-frame media is drawn at half size and scaled up (smaller files, same look)
RNG = np.random.default_rng(825)


def vivid_gif(frames, path, ms):
    """Opaque GIF with a 255-colour octree palette per frame: small bright details (dots, titles) keep their colours."""
    pal = [im.convert('RGB').quantize(colors=255, method=Image.Quantize.FASTOCTREE) for im in frames]
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=ms, loop=0, optimize=False)


def window(u, start, length):
    """A smooth bump: 0 outside [start, start + length], sin^2 inside."""
    if u < start or u > start + length:
        return 0.0
    return math.sin(math.pi * (u - start) / length) ** 2


def heartbeat(u):
    """Heartbeat over one period (0..1): a strong beat and a softer one."""
    return window(u, 0.02, 0.16) + 0.6 * window(u, 0.22, 0.15)


def ecg(x):
    """ECG trace height (-1..1, up is positive) at phase x (0..1): P wave, QRS spike, T wave."""
    y = 0.12 * window(x, 0.10, 0.10)
    if 0.28 <= x < 0.31: y -= 0.18 * (x - 0.28) / 0.03
    elif 0.31 <= x < 0.34: y += -0.18 + 1.18 * (x - 0.31) / 0.03
    elif 0.34 <= x < 0.37: y += 1.0 - 1.35 * (x - 0.34) / 0.03
    elif 0.37 <= x < 0.40: y += -0.35 + 0.35 * (x - 0.37) / 0.03
    y += 0.25 * window(x, 0.50, 0.16)
    return y


def gradient(w, h, top, bottom):
    t = np.linspace(0, 1, h)[:, None, None]
    rgb = np.array(top)[None, None, :] * (1 - t) + np.array(bottom)[None, None, :] * t
    return Image.fromarray(np.repeat(rgb, w, axis=1).astype(np.uint8), 'RGB')


def up(im):
    return im.resize((W, H), Image.BILINEAR)


def bolt_points(x0, y0, x1, y1, rng, jag, steps=10):
    points = [(x0, y0)]
    for k in range(1, steps):
        t = k / steps
        points.append((x0 + (x1 - x0) * t + rng.uniform(-jag, jag), y0 + (y1 - y0) * t + rng.uniform(-jag * 0.3, jag * 0.3)))
    points.append((x1, y1))
    return points


def draw_bolt(im, points, rng, width, color=(255, 255, 255), glow=(150, 190, 255), branches=3):
    """A glowing lightning bolt with a few branches (on an RGB/RGBA image)."""
    layer = Image.new('L', im.size, 0); d = ImageDraw.Draw(layer)
    d.line(points, fill=255, width=width, joint='curve')
    for _ in range(branches):
        start = points[rng.integers(2, len(points) - 2)]
        end = (start[0] + rng.uniform(-1, 1) * im.width * 0.12, start[1] + rng.uniform(0.05, 0.2) * im.height)
        d.line(bolt_points(start[0], start[1], end[0], end[1], rng, im.width * 0.02, 5), fill=200, width=max(1, width // 2), joint='curve')
    halo = layer.filter(ImageFilter.GaussianBlur(width * 4))
    im.paste(Image.new(im.mode, im.size, glow + ((255,) if im.mode == 'RGBA' else ())), (0, 0), halo)
    im.paste(Image.new(im.mode, im.size, color + ((255,) if im.mode == 'RGBA' else ())), (0, 0), layer)


# ====================== line/ (transparent, small) ======================
def ecg_pulse():
    """A heart-monitor trace scrolling left (seamless: it moves one beat per loop)."""
    frames = []; n = 24; w, h = 240, 60
    for i in range(n):
        im = canvas(w, h); d = ImageDraw.Draw(im); s = SS
        shift = i / n
        points = [(x * s, (h / 2 - ecg(((x / 120) + shift) % 1) * 24) * s) for x in range(0, w + 1)]
        d.line(points, fill=(255, 70, 100, 255), width=3 * s, joint='curve')
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(LINE, 'ecg-pulse.gif'), 45)


def lightning_bolt():
    """A yellow bolt that flickers and crackles with small sparks."""
    frames = []; w, h = 64, 96; s = SS
    shape = [(38, 2), (14, 50), (30, 50), (22, 94), (52, 38), (35, 38), (46, 2)]
    flicker = [1, 1, .4, 1, 0, 1, .7, 1, 1, .3, 1, 1]
    rng = np.random.default_rng(3)
    for i, level in enumerate(flicker):
        im = canvas(w, h); d = ImageDraw.Draw(im)
        if level > 0:
            fill = (255, int(200 + 55 * level), int(60 * level), 255)
            d.polygon([(x * s, y * s) for x, y in shape], fill=fill, outline=(200, 120, 0, 255))
            d.polygon([(x * s, y * s) for x, y in [(36, 10), (22, 46), (30, 46), (28, 70)]], fill=(255, 255, 220, 255))
            for _ in range(3 if level == 1 else 1):
                x, y = rng.uniform(6, 58), rng.uniform(10, 90)
                d.line([(x * s, y * s), ((x + rng.uniform(-6, 6)) * s, (y + rng.uniform(-6, 6)) * s)], fill=(255, 250, 180, 255), width=2 * s)
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(LINE, 'lightning-bolt.gif'), 70)


def electric_arc():
    """A crackling electric arc between two nodes (a new jagged path every frame)."""
    frames = []; w, h = 200, 48; s = SS; rng = np.random.default_rng(11)
    for i in range(10):
        im = canvas(w, h); d = ImageDraw.Draw(im)
        for node in (14, w - 14):
            d.ellipse([(node - 9) * s, (h / 2 - 9) * s, (node + 9) * s, (h / 2 + 9) * s], fill=(60, 70, 90, 255), outline=(150, 220, 255, 255), width=2 * s)
        for k, (color, width) in enumerate([((90, 180, 255, 255), 5), ((230, 250, 255, 255), 2)]):
            points = [(x * s, y * s) for x, y in bolt_points(22, h / 2, w - 22, h / 2, rng if k == 0 else np.random.default_rng(i * 7 + 1), 9, 12)]
            if k == 1: points = prev
            d.line(points, fill=color, width=width * s, joint='curve'); prev = points
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(LINE, 'electric-arc.gif'), 60)


def sparkle(d, x, y, r, color):
    d.polygon([(x, y - r), (x + r * .22, y - r * .22), (x + r, y), (x + r * .22, y + r * .22), (x, y + r), (x - r * .22, y + r * .22), (x - r, y), (x - r * .22, y - r * .22)], fill=color)


def sparkle_twinkle():
    """Four sparkles twinkling one after another."""
    frames = []; n = 16; w = h = 80; s = SS
    spots = [(26, 28, 16, 0.0), (56, 22, 11, 0.25), (52, 54, 18, 0.5), (22, 58, 10, 0.75)]
    for i in range(n):
        im = canvas(w, h); d = ImageDraw.Draw(im)
        for x, y, r, phase in spots:
            level = math.sin(math.pi * ((i / n + phase) % 1)) ** 2
            if level > .08:
                sparkle(d, x * s, y * s, r * s * (0.35 + 0.65 * level), (255, int(220 + 35 * level), int(120 + 120 * level), 255))
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(LINE, 'sparkle-twinkle.gif'), 60)


def glowing_orb():
    """A shaded orb that beats like a heart, with a ring that pulses out."""
    frames = []; n = 20; w = h = 72; s = SS
    for i in range(n):
        u = i / n; b = heartbeat(u)
        im = canvas(w, h); d = ImageDraw.Draw(im); c = 36 * s
        ring = (20 + 14 * ((u * 2) % 1)) * s
        if (u * 2) % 1 < .8:
            d.ellipse([c - ring, c - ring, c + ring, c + ring], outline=(120, 220, 255, 255), width=2 * s)
        r = (16 + 5 * b) * s
        for k in range(8, 0, -1):
            rr = r * k / 8; t = k / 8
            d.ellipse([c - rr - r * .15 * (1 - t), c - rr - r * .2 * (1 - t), c + rr - r * .15 * (1 - t), c + rr - r * .2 * (1 - t)],
                      fill=(int(30 + 200 * (1 - t) + 25 * b), int(120 + 120 * (1 - t)), 255, 255))
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(LINE, 'glowing-orb.gif'), 60)


# ====================== backgrounds/ (opaque 1920x1080 loops) ======================
def thunderstorm():
    """Dark clouds, falling rain and two lightning strikes per loop (the sky flashes)."""
    n = 24; rng = np.random.default_rng(5)
    sky = np.asarray(gradient(HW, HH, (12, 16, 30), (30, 34, 52))).astype(float)
    clouds = Image.fromarray((rng.random((HH // 8, HW // 8)) * 255).astype(np.uint8)).resize((HW, HH), Image.BICUBIC).filter(ImageFilter.GaussianBlur(18))
    shade = np.asarray(clouds).astype(float)[:, :, None] / 255 * np.linspace(1, .2, HH)[:, None, None]
    drops = [(rng.uniform(0, HW), rng.uniform(0, HH), rng.uniform(14, 26)) for _ in range(220)]
    strikes = {3: (0.3, 1.0), 4: (0.3, .5), 14: (0.7, 1.0), 15: (0.7, .6), 16: (0.7, .3)}
    frames = []
    for i in range(n):
        flash = strikes.get(i, (0, 0))[1]
        rgb = sky + shade * (70 + 160 * flash) * np.array([.75, .8, 1.0])
        im = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), 'RGB'); d = ImageDraw.Draw(im)
        for x, y, length in drops:
            yy = (y + i / n * HH * 2) % HH; xx = (x - (yy - y) * .15) % HW
            d.line([(xx, yy), (xx - length * .15, yy + length)], fill=(140, 160, 200), width=1)
        if i in strikes and strikes[i][1] >= .9:
            x = strikes[i][0] * HW
            draw_bolt(im, bolt_points(x, 0, x + rng.uniform(-80, 80), HH * .75, np.random.default_rng(i), 40, 12), np.random.default_rng(i + 1), 3)
        frames.append(up(im))
    opaque_gif(frames, os.path.join(BACK, 'thunderstorm.gif'), 90, colors=48)


def heartbeat_monitor():
    """A dark heart monitor: grid, a green trace sweeping across with a fading tail and a bright head."""
    n = 30; frames = []
    base_im = Image.new('RGB', (HW, HH), (4, 14, 10)); d = ImageDraw.Draw(base_im)
    for x in range(0, HW, 24): d.line([(x, 0), (x, HH)], fill=(10, 40, 26) if x % 120 else (16, 60, 38))
    for y in range(0, HH, 24): d.line([(0, y), (HW, y)], fill=(10, 40, 26) if y % 120 else (16, 60, 38))
    beats = 2  # beats across the screen
    for i in range(n):
        head = i / n * HW
        trace = Image.new('L', (HW, HH), 0); t = ImageDraw.Draw(trace)
        for x in range(0, HW - 1, 2):
            age = (head - x) % HW / HW
            if age > .85: continue
            level = int(255 * (1 - age / .85) ** 1.4)
            y0 = HH / 2 - ecg((x / HW * beats) % 1) * HH * .28; y1 = HH / 2 - ecg(((x + 2) / HW * beats) % 1) * HH * .28
            t.line([(x, y0), (x + 2, y1)], fill=level, width=3)
        im = base_im.copy()
        im.paste((40, 255, 140), (0, 0), trace.filter(ImageFilter.GaussianBlur(4)))
        im.paste((200, 255, 220), (0, 0), trace)
        hy = HH / 2 - ecg((head / HW * beats) % 1) * HH * .28
        ImageDraw.Draw(im).ellipse([head - 6, hy - 6, head + 6, hy + 6], fill=(230, 255, 240))
        frames.append(up(im))
    opaque_gif(frames, os.path.join(BACK, 'heartbeat-monitor.gif'), 70)


def neon_grid():
    """A synthwave horizon: striped sun, pink sky and a magenta grid rolling toward you."""
    n = 16; frames = []; horizon = int(HH * .55)
    sky = gradient(HW, horizon, (20, 8, 48), (210, 60, 140))
    for i in range(n):
        im = Image.new('RGB', (HW, HH), (10, 4, 24)); im.paste(sky, (0, 0)); d = ImageDraw.Draw(im)
        r = HH * .22; cx = HW / 2; cy = horizon - r * .35
        sun = Image.new('L', (HW, HH), 0); sd = ImageDraw.Draw(sun); sd.ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
        for k in range(6):
            y = cy + r * (0.1 + k * 0.16); sd.rectangle([0, y, HW, y + 3 + k * 2], fill=0)
        sun.paste(0, (0, horizon, HW, HH))
        im.paste(gradient(HW, HH, (255, 230, 90), (255, 70, 150)), (0, 0), sun)
        d.rectangle([0, horizon, HW, HH], fill=(14, 4, 30))
        for k in range(-24, 25):
            d.line([(HW / 2 + k * 18, horizon), (HW / 2 + k * 160, HH)], fill=(230, 60, 200), width=2)
        for k in range(12):
            z = (k + i / n) / 12; y = horizon + (HH - horizon) * z ** 2.2
            d.line([(0, y), (HW, y)], fill=(230, 60, 200), width=2)
        glow = im.filter(ImageFilter.GaussianBlur(6))
        frames.append(up(ImageChops.screen(im, glow.point(lambda v: v // 2))))
    opaque_gif(frames, os.path.join(BACK, 'neon-grid.gif'), 70, colors=128)


def bubbles():
    """Bubbles rising through deep teal water (seamless: every bubble rises exactly one screen per loop)."""
    n = 24; rng = np.random.default_rng(9); frames = []
    water = gradient(HW, HH, (10, 70, 90), (4, 18, 36))
    items = [(rng.uniform(0, HW), rng.uniform(0, HH), rng.uniform(5, 26), rng.uniform(0, 1)) for _ in range(46)]
    for i in range(n):
        im = water.copy(); d = ImageDraw.Draw(im)
        for x, y, r, phase in items:
            yy = (y - i / n * (HH + 60)) % (HH + 60) - 30
            xx = x + math.sin(2 * math.pi * (i / n + phase)) * 8
            d.ellipse([xx - r, yy - r, xx + r, yy + r], outline=(150, 230, 240), width=2)
            d.ellipse([xx - r * .5, yy - r * .6, xx - r * .15, yy - r * .25], fill=(210, 250, 255))
        frames.append(up(im))
    opaque_gif(frames, os.path.join(BACK, 'bubbles.gif'), 80)


def light_rays():
    """Warm light rays turning slowly from the top (seamless: 12 rays turn one ray spacing per loop)."""
    n = 24; rays = 12; frames = []
    yy, xx = np.mgrid[0:HH, 0:HW].astype(float)
    angle = np.arctan2(yy + HH * .15, xx - HW / 2); dist = np.hypot(xx - HW / 2, yy + HH * .15)
    sky = np.asarray(gradient(HW, HH, (60, 30, 20), (16, 8, 18))).astype(float)
    for i in range(n):
        turn = 2 * math.pi / rays * i / n
        beam = (np.cos((angle - turn) * rays) * .5 + .5) ** 6 * np.clip(1 - dist / (HH * 1.25), 0, 1)
        rgb = sky + beam[:, :, None] * np.array([255, 190, 110]) * .85
        frames.append(up(Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), 'RGB').filter(ImageFilter.GaussianBlur(2))))
    opaque_gif(frames, os.path.join(BACK, 'light-rays.gif'), 80, colors=48)


# ====================== transitions/ ======================
def lightning_flash():
    """Full frame: dark, a bolt strikes, the screen flashes white and fades back to dark."""
    frames = []; rng = np.random.default_rng(21)
    points = bolt_points(HW * .45, 0, HW * .55, HH, rng, 60, 14)
    for i in range(16):
        im = Image.new('RGB', (HW, HH), (6, 8, 18))
        if 2 <= i <= 4:
            draw_bolt(im, points[:int(len(points) * (i - 1) / 3) + 1], np.random.default_rng(4), 5)
        elif i >= 5:
            white = clamp01(1 - (i - 5) / 10)
            im = Image.blend(im, Image.new('RGB', (HW, HH), (235, 240, 255)), white)
        frames.append(up(im))
    opaque_gif(frames, os.path.join(TRANS, 'lightning-flash.gif'), 60)


def glitch():
    """Full frame: the screen breaks into shifted colour slices and noise, then settles to black."""
    frames = []; rng = np.random.default_rng(31)
    for i in range(14):
        strength = math.sin(math.pi * i / 13)
        im = Image.new('RGB', (HW, HH), (8, 8, 14)); d = ImageDraw.Draw(im)
        for _ in range(int(40 * strength) + 2):
            y = rng.uniform(0, HH); hgt = rng.uniform(4, 40) * strength + 2; x = rng.uniform(-HW * .3, HW * .3)
            color = [(255, 40, 90), (40, 220, 255), (240, 240, 255), (120, 60, 255)][rng.integers(0, 4)]
            d.rectangle([x, y, x + rng.uniform(HW * .3, HW), y + hgt], fill=tuple(int(c * (.4 + .6 * strength)) for c in color))
        noise = Image.fromarray((rng.random((HH // 24, HW // 24)) * 70 * strength).astype(np.uint8)).resize((HW, HH), Image.NEAREST)  # coarse blocks keep the file small
        im = ImageChops.add(im, Image.merge('RGB', (noise, noise, noise)))
        frames.append(up(im))
    opaque_gif(frames, os.path.join(TRANS, 'glitch.gif'), 55, colors=32)


def heartbeat_pulse():
    """Transparent: a red heart beats twice and sends a ring outward with each beat."""
    frames = []; w, h = 480, 270; s = 2
    for i in range(18):
        u = i / 18; b = heartbeat(u * .9)
        im = Image.new('RGBA', (w * s, h * s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); cx, cy = w * s / 2, h * s / 2
        for start in (0.06, 0.26):
            p = (u - start) / .6
            if 0 <= p <= 1:
                r = (40 + 220 * ease(p)) * s
                d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(255, 70, 100, 255), width=max(2, int(10 * s * (1 - p))))
        size = (38 + 16 * b) * s
        d.ellipse([cx - size, cy - size * .7, cx, cy + size * .1], fill=(235, 40, 80, 255))
        d.ellipse([cx, cy - size * .7, cx + size, cy + size * .1], fill=(235, 40, 80, 255))
        d.polygon([(cx - size * .97, cy - size * .15), (cx + size * .97, cy - size * .15), (cx, cy + size * 1.05)], fill=(235, 40, 80, 255))
        frames.append(im.resize((w, h), Image.LANCZOS))
    path = os.path.join(TRANS, 'heartbeat-pulse.gif'); save_gif(frames, path, 60); full_frame(path, 60, 4)


def ripple_wave():
    """Transparent: rings of water ripple out from the centre."""
    frames = []; w, h = 480, 270; s = 2
    for i in range(18):
        im = Image.new('RGBA', (w * s, h * s), (0, 0, 0, 0)); d = ImageDraw.Draw(im); cx, cy = w * s / 2, h * s / 2
        for k in range(4):
            p = i / 18 * 1.4 - k * .18
            if 0 <= p <= 1:
                r = (10 + 270 * ease(p)) * s
                d.ellipse([cx - r, cy - r * .56, cx + r, cy + r * .56], outline=(120, 220, 255, 255), width=max(2, int(8 * s * (1 - p))))
        frames.append(im.resize((w, h), Image.LANCZOS))
    path = os.path.join(TRANS, 'ripple-wave.gif'); save_gif(frames, path, 50); full_frame(path, 50, 4)


def light_sweep():
    """Transparent: a bright diagonal band of light sweeps across the screen."""
    frames = []; w, h = 480, 270
    for i in range(16):
        im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        x = -200 + (w + 400) * ease(i / 15)
        for width, color in ((90, (255, 214, 120, 255)), (46, (255, 240, 200, 255)), (14, (255, 255, 255, 255))):
            d.polygon([(x - width, h), (x + width, h), (x + width + 160, 0), (x - width + 160, 0)], fill=color)
        frames.append(im)
    path = os.path.join(TRANS, 'light-sweep.gif'); save_gif(frames, path, 45); full_frame(path, 45, 4)


# ====================== intros/ (1920x1080) ======================
def dark_room():
    room = gradient(W, H, (10, 14, 30), (4, 6, 14))
    glow = Image.new('L', (W, H), 0); ImageDraw.Draw(glow).ellipse([W / 2 - 600, H / 2 - 420, W / 2 + 600, H / 2 + 300], fill=110)
    room.paste((30, 44, 90), (0, 0), glow.filter(ImageFilter.GaussianBlur(160)))
    return room


def heartbeat_logo():
    """The StartPage logo beats like a heart over an ECG line that runs across the screen (loops)."""
    n = 24; frames = []; room = dark_room(); title = intro_font(64)
    icon = logo(300)
    for i in range(n):
        u = i / n; b = heartbeat(u)
        im = room.copy().convert('RGBA')
        halo = Image.new('L', (W, H), 0); r = 190 + 80 * b
        ImageDraw.Draw(halo).ellipse([W / 2 - r, 420 - r, W / 2 + r, 420 + r], fill=int(90 + 150 * b))
        im.paste((255, 70, 100, 255), (0, 0), halo.filter(ImageFilter.GaussianBlur(70)))
        line = Image.new('L', (W, H), 0); ld = ImageDraw.Draw(line)
        points = [(x, 790 - ecg(((x / W * 2) - u * 2) % 1) * 90) for x in range(0, W + 1, 4)]
        ld.line(points, fill=255, width=5, joint='curve')
        im.paste((255, 90, 120, 255), (0, 0), line.filter(ImageFilter.GaussianBlur(8)))
        im.paste((255, 220, 230, 255), (0, 0), line)
        size = int(300 * (1 + .12 * b)); im.alpha_composite(icon.resize((size, size), Image.LANCZOS), (W // 2 - size // 2, 420 - size // 2))
        d = ImageDraw.Draw(im); text_center(d, 'StartPage Enhanced', title, 650, (245, 247, 252, 255))
        frames.append(im.convert('RGB'))
    vivid_gif(frames, os.path.join(INTROS, 'heartbeat-logo.gif'), 60)


def lightning_logo():
    """A storm: lightning strikes, the flash reveals the StartPage logo, which then keeps a crackling glow."""
    n = 22; frames = []; room = gradient(W, H, (8, 10, 22), (2, 3, 8)); title = intro_font(72); icon = logo(320)
    rng = np.random.default_rng(41)
    for i in range(n):
        im = room.copy().convert('RGBA')
        revealed = i >= 6
        if 3 <= i <= 5:
            draw_bolt(im, bolt_points(W * .5 + rng.uniform(-40, 40), 0, W * .5, 400, np.random.default_rng(i), 70, 12), np.random.default_rng(i + 9), 8)
        if i == 6:
            im = Image.blend(im.convert('RGB'), Image.new('RGB', (W, H), (230, 236, 255)), .85).convert('RGBA')
        if revealed:
            fade = clamp01((i - 6) / 4)
            halo = Image.new('L', (W, H), 0); ImageDraw.Draw(halo).ellipse([W / 2 - 260, 400 - 260, W / 2 + 260, 400 + 260], fill=int(200 * fade * (.8 + .2 * math.sin(i))))
            im.paste((110, 160, 255, 255), (0, 0), halo.filter(ImageFilter.GaussianBlur(80)))
            logo_layer = icon.copy(); logo_layer.putalpha(logo_layer.getchannel('A').point(lambda a: int(a * max(fade, .3))))
            im.alpha_composite(logo_layer, (W // 2 - 160, 400 - 160))
            if i % 4 == 1:  # a small crackle around the logo
                a = rng.uniform(0, 2 * math.pi); x0, y0 = W / 2 + 180 * math.cos(a), 400 + 180 * math.sin(a)
                draw_bolt(im, bolt_points(x0, y0, x0 + 90 * math.cos(a), y0 + 90 * math.sin(a), np.random.default_rng(i), 14, 5), np.random.default_rng(i), 3, branches=0)
            d = ImageDraw.Draw(im); text_center(d, 'StartPage Enhanced', title, 660, (235, 240, 255, int(255 * fade)))
        frames.append(im.convert('RGB'))
    vivid_gif(frames, os.path.join(INTROS, 'lightning-logo.gif'), 90)


def neon_sign():
    """'StartPage' in pink neon tubes that flicker on, then glow steadily (with a small buzz flicker)."""
    font = intro_font(170); sub = intro_font(54, bold=False)
    wall = gradient(W, H, (18, 10, 30), (8, 4, 14))
    bricks = ImageDraw.Draw(wall)
    for y in range(0, H, 60):
        for x in range(-((y // 60) % 2) * 60, W, 120): bricks.rectangle([x, y, x + 118, y + 58], outline=(26, 16, 40))
    states = [0, 0, 1, 0, .3, 1, 0, 1, 1, .6, 1, 1, 1, 1, 1, .8, 1, 1, 1, 1]
    frames = []
    for i, level in enumerate(states):
        im = wall.copy()
        tube = Image.new('L', (W, H), 0); d = ImageDraw.Draw(tube)
        text_center(d, 'StartPage', font, 470, int(255 * level))
        enhanced = Image.new('L', (W, H), 0); text_center(ImageDraw.Draw(enhanced), 'ENHANCED', sub, 640, int(255 * (level if i >= 8 else 0)))
        for mask, color in ((tube, (255, 60, 170)), (enhanced, (80, 220, 255))):
            im.paste(color, (0, 0), mask.filter(ImageFilter.GaussianBlur(26)))
            im.paste(color, (0, 0), mask.filter(ImageFilter.GaussianBlur(8)))
            im.paste((255, 235, 250), (0, 0), mask.point(lambda v: v * 3 // 5))
        frames.append(im)
    vivid_gif(frames, os.path.join(INTROS, 'neon-sign.gif'), 110)


def orbit_dots():
    """Coloured dots with light trails orbit the StartPage logo (loops)."""
    n = 24; frames = []; room = dark_room(); icon = logo(260); title = intro_font(60)
    colors = [(255, 196, 64), (90, 200, 255), (255, 90, 150), (130, 255, 160)]
    for i in range(n):
        im = room.copy().convert('RGBA'); trails = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(trails)
        for k, color in enumerate(colors):
            for tail in range(10):
                a = 2 * math.pi * ((i - tail * .35) / n + k / len(colors)); tilt = .45 + .1 * k
                x, y = W / 2 + 300 * math.cos(a), 430 + 300 * tilt * math.sin(a)
                r = 14 - tail * 1.1
                d.ellipse([x - r, y - r, x + r, y + r], fill=color + (int(255 * (1 - tail / 10)),))
        im.alpha_composite(trails.filter(ImageFilter.GaussianBlur(6))); im.alpha_composite(trails)
        im.alpha_composite(icon, (W // 2 - 130, 430 - 130))
        text_center(ImageDraw.Draw(im), 'StartPage Enhanced', title, 700, (245, 247, 252, 255))
        frames.append(im.convert('RGB'))
    vivid_gif(frames, os.path.join(INTROS, 'orbit-dots.gif'), 55)


def glitch_title():
    """'StartPage Enhanced' glitches in with red/cyan split and slices, then settles and stays."""
    n = 20; frames = []; room = dark_room(); title = intro_font(150); sub = intro_font(52, bold=False); rng = np.random.default_rng(51)
    for i in range(n):
        settle = clamp01(1 - i / 12)
        mask = Image.new('L', (W, H), 0); d = ImageDraw.Draw(mask)
        text_center(d, 'StartPage', title, 480, 255); text_center(d, 'ENHANCED', sub, 620, 255)
        im = room.copy()
        if settle > 0:
            off = int(30 * settle * rng.uniform(.5, 1.5))
            im.paste((255, 40, 90), (-off, 0), mask); im.paste((40, 230, 255), (off, 0), mask)
            for _ in range(int(10 * settle) + 1):  # shifted slices
                y = int(rng.uniform(380, 660)); hgt = int(rng.uniform(6, 30)); shift = int(rng.uniform(-80, 80) * settle)
                strip = mask.crop((0, y, W, y + hgt)); mask.paste(0, (0, y, W, y + hgt)); mask.paste(strip, (shift, y))
        im.paste((240, 244, 255), (0, 0), mask)
        if i >= 12:
            glow = mask.filter(ImageFilter.GaussianBlur(20)).point(lambda v: v // 3)
            im = ImageChops.screen(im, Image.merge('RGB', (glow, glow, glow)))
        frames.append(im)
    vivid_gif(frames, os.path.join(INTROS, 'glitch-title.gif'), 70)


def main():
    for folder in (LINE, BACK, TRANS, INTROS): os.makedirs(folder, exist_ok=True)
    jobs = [ecg_pulse, lightning_bolt, electric_arc, sparkle_twinkle, glowing_orb,
            thunderstorm, heartbeat_monitor, neon_grid, bubbles, light_rays,
            lightning_flash, glitch, heartbeat_pulse, ripple_wave, light_sweep,
            heartbeat_logo, lightning_logo, neon_sign, orbit_dots, glitch_title]
    only = set(sys.argv[1:])
    for job in jobs:
        if not only or job.__name__ in only:
            job(); print('made', job.__name__)


if __name__ == '__main__':
    main()
