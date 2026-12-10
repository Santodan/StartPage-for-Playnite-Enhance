"""Example media for trying StartPage's image, GIF and video options (original artwork, generated here; no external sources).

    python make_examples.py          (needs Pillow, numpy and ffmpeg on PATH)

line/         small transparent GIFs and PNGs for the divider (on the line, running along it, repeated) and shortcut icons
backgrounds/  full-frame looping videos, GIFs and stills for backgrounds, intros, transitions and the Image widget
intros/       1920x1080 startup intros (the StartPage logo intro and three more)
transitions/  short clips for page transitions (transparent ones for "Over the effect", full-frame ones for "Instead of")
"""
import math
import os
import shutil
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True  # no __pycache__ beside the test media
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
LINE = os.path.join(HERE, 'line')
BACK = os.path.join(HERE, 'backgrounds')
SS = 4  # supersampling for smooth edges
FULL_W, FULL_H = 1920, 1080  # full-frame media (backgrounds, transitions, intros)

sys.path.insert(0, os.path.join(HERE, '..', '..', 'source', 'StartPage', 'Resources', 'TestMedia'))
import make_test_media  # the galloping horse, gold star and spinner used by the test dashboard


# ---------- helpers ----------
def save_gif(frames, path, ms):
    """RGBA frames -> GIF with 1-bit transparency (clean edges on dark and light themes)."""
    out = []
    for im in frames:
        alpha = im.getchannel('A').point(lambda a: 255 if a >= 120 else 0)
        pal = im.convert('RGB').quantize(colors=255, method=Image.MEDIANCUT)
        pal.paste(255, mask=Image.eval(alpha, lambda a: 255 - a))
        out.append(pal)
    out[0].save(path, save_all=True, append_images=out[1:], duration=ms, loop=0, transparency=255, disposal=2, optimize=False)


def canvas(w, h):
    return Image.new('RGBA', (w * SS, h * SS), (0, 0, 0, 0))


def shrink(im, w, h):
    return im.resize((w, h), Image.LANCZOS)


def encode_mp4(frames_dir, fps, target):
    # Written next to the target first: a file Playnite is playing right now cannot be replaced, so it is kept with a warning.
    temporary = target + '.new.mp4'
    subprocess.check_call(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-framerate', str(fps), '-i', os.path.join(frames_dir, 'f%04d.png'),
                           '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '22', '-preset', 'slow', '-movflags', '+faststart', temporary])
    try:
        os.replace(temporary, target)
    except PermissionError:
        os.remove(temporary)
        print('WARNING: ' + target + ' is in use (close Playnite or pick another background) and was not replaced.')


# ---------- line GIFs (transparent) ----------
def bird():
    frames = []
    for i in range(10):
        t = i / 10
        im = canvas(96, 72); d = ImageDraw.Draw(im)
        flap = math.sin(t * 2 * math.pi)
        bob = -flap * 4 * SS
        body = (54, 120, 196, 255); wing = (34, 88, 160, 255); beak = (255, 180, 40, 255)
        cx, cy = 48 * SS, 40 * SS + bob
        tip_y = cy - flap * 26 * SS
        d.polygon([(cx - 6 * SS, cy - 2 * SS), (cx - 30 * SS, tip_y - 4 * SS), (cx + 4 * SS, cy)], fill=wing)          # far wing
        d.ellipse([cx - 22 * SS, cy - 10 * SS, cx + 18 * SS, cy + 10 * SS], fill=body)                                # body
        d.polygon([(cx - 20 * SS, cy), (cx - 36 * SS, cy - 8 * SS), (cx - 34 * SS, cy + 8 * SS)], fill=wing)            # tail
        d.ellipse([cx + 8 * SS, cy - 16 * SS, cx + 26 * SS, cy + 2 * SS], fill=body)                                   # head
        d.polygon([(cx + 25 * SS, cy - 9 * SS), (cx + 36 * SS, cy - 6 * SS), (cx + 25 * SS, cy - 3 * SS)], fill=beak)  # beak
        d.ellipse([cx + 17 * SS, cy - 12 * SS, cx + 21 * SS, cy - 8 * SS], fill=(15, 15, 20, 255))                     # eye
        d.polygon([(cx - 2 * SS, cy - 2 * SS), (cx + 18 * SS, tip_y), (cx + 8 * SS, cy + 2 * SS)], fill=(84, 150, 220, 255))  # near wing
        frames.append(shrink(im, 96, 72))
    save_gif(frames, os.path.join(LINE, 'bird-flying.gif'), 70)


def bouncing_ball():
    frames = []
    for i in range(16):
        t = i / 16
        h = abs(math.sin(t * math.pi))                 # 0 on the ground, 1 at the top
        squash = 1 + 0.35 * max(0, 0.25 - h) / 0.25      # squashed when touching the ground
        im = canvas(64, 96); d = ImageDraw.Draw(im)
        r = 14 * SS; ground = 92 * SS
        cy = ground - r / squash - h * 60 * SS
        rx, ry = r * squash, r / squash
        d.ellipse([32 * SS - 12 * SS * (1 - h * 0.5), ground - 3 * SS, 32 * SS + 12 * SS * (1 - h * 0.5), ground + 1 * SS], fill=(0, 0, 0, 90))  # shadow
        d.ellipse([32 * SS - rx, cy - ry, 32 * SS + rx, cy + ry], fill=(230, 70, 60, 255))
        d.ellipse([32 * SS - rx * 0.5, cy - ry * 0.7, 32 * SS - rx * 0.05, cy - ry * 0.25], fill=(255, 170, 160, 255))  # shine
        frames.append(shrink(im, 64, 96))
    save_gif(frames, os.path.join(LINE, 'bouncing-ball.gif'), 45)


def heart():
    frames = []
    for i in range(12):
        t = i / 12
        beat = 1 + 0.18 * max(0, math.sin(t * 2 * math.pi)) ** 3 + 0.08 * max(0, math.sin(t * 4 * math.pi + 1)) ** 3
        im = canvas(80, 80); d = ImageDraw.Draw(im)
        c = 40 * SS; s = 26 * SS * beat
        pts = []
        for k in range(120):
            a = k / 120 * 2 * math.pi
            x = 16 * math.sin(a) ** 3
            y = -(13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a))
            pts.append((c + x / 17 * s, c + y / 17 * s + 2 * SS))
        d.polygon(pts, fill=(226, 54, 92, 255))
        d.ellipse([c - 0.55 * s, c - 0.55 * s, c - 0.2 * s, c - 0.25 * s], fill=(255, 150, 175, 255))
        frames.append(shrink(im, 80, 80))
    save_gif(frames, os.path.join(LINE, 'heart-beat.gif'), 60)


def spinning_star():
    frames = []
    for i in range(18):
        a = i / 18 * 2 * math.pi / 5
        im = canvas(72, 72); d = ImageDraw.Draw(im)
        c = 36 * SS
        pts = [(c + (30 if k % 2 == 0 else 13) * SS * math.sin(a + k * math.pi / 5), c - (30 if k % 2 == 0 else 13) * SS * math.cos(a + k * math.pi / 5)) for k in range(10)]
        d.polygon(pts, fill=(255, 205, 60, 255))
        inner = [(c + (18 if k % 2 == 0 else 8) * SS * math.sin(a + k * math.pi / 5), c - (18 if k % 2 == 0 else 8) * SS * math.cos(a + k * math.pi / 5)) for k in range(10)]
        d.polygon(inner, fill=(255, 236, 150, 255))
        frames.append(shrink(im, 72, 72))
    save_gif(frames, os.path.join(LINE, 'spinning-star.gif'), 50)


def gem():
    im = canvas(96, 96); d = ImageDraw.Draw(im); s = SS
    top = [(20 * s, 36 * s), (34 * s, 18 * s), (62 * s, 18 * s), (76 * s, 36 * s)]
    d.polygon(top + [(48 * s, 86 * s)], fill=(40, 170, 200, 255))
    d.polygon([(20 * s, 36 * s), (76 * s, 36 * s), (48 * s, 86 * s)], fill=(30, 130, 170, 255))
    d.polygon([(34 * s, 18 * s), (62 * s, 18 * s), (54 * s, 36 * s), (42 * s, 36 * s)], fill=(150, 235, 250, 255))
    d.polygon([(42 * s, 36 * s), (54 * s, 36 * s), (48 * s, 86 * s)], fill=(90, 210, 235, 255))
    shrink(im, 96, 96).save(os.path.join(LINE, 'gem.png'), optimize=True)


def line_set():
    os.makedirs(LINE, exist_ok=True)
    save_gif(make_test_media.frames(), os.path.join(LINE, 'horse-galloping.gif'), 60)
    bird(); bouncing_ball(); heart(); spinning_star(); gem()
    # The spinner and star from the test dashboard, for the folder too.
    shutil.copy(os.path.join(make_test_media.HERE, 'divider-pulse.gif'), os.path.join(LINE, 'dots-spinner.gif'))
    shutil.copy(os.path.join(make_test_media.HERE, 'divider-ornament.png'), os.path.join(LINE, 'gold-star.png'))


# ---------- backgrounds ----------
def aurora_frames(w, h, n):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    x /= w; y /= h
    for i in range(n):
        t = i / n * 2 * np.pi
        band1 = np.exp(-((y - 0.42 - 0.08 * np.sin(x * 6 + t) - 0.05 * np.sin(x * 13 - 2 * t)) ** 2) / 0.006)
        band2 = np.exp(-((y - 0.58 - 0.07 * np.sin(x * 5 - t + 1) - 0.04 * np.sin(x * 11 + 2 * t)) ** 2) / 0.010)
        base = np.stack([8 + 10 * y, 12 + 14 * y, 30 + 30 * y], -1)
        green = np.array([40, 230, 150]); violet = np.array([150, 80, 240])
        img = base + band1[..., None] * green * 0.85 + band2[..., None] * violet * 0.7
        yield Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), 'RGB')


def starfield_frames(w, h, n, rng):
    stars = rng.random((900, 3))  # x, y in -1..1 space, depth
    stars[:, :2] = stars[:, :2] * 2 - 1
    for i in range(n):
        t = i / n
        im = Image.new('RGB', (w, h), (4, 6, 16)); d = ImageDraw.Draw(im)
        for sx, sy, sz in stars:
            z = (sz - t) % 1.0 + 0.02           # moves toward the viewer and wraps: a seamless loop
            px = w / 2 + sx / z * w * 0.18; py = h / 2 + sy / z * h * 0.18
            if 0 <= px < w and 0 <= py < h:
                r = max(1.2, 4.6 * (1 - z)); b = int(255 * min(1, 0.25 + (1 - z) * 1.5))
                d.ellipse([px - r, py - r, px + r, py + r], fill=(b, b, min(255, b + 30)))
        yield im


def waves_frames(w, h, n):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    x /= w; y /= h
    for i in range(n):
        t = i / n * 2 * np.pi
        img = np.stack([20 + 30 * y, 40 + 60 * y, 90 + 90 * y], -1)
        for k, (amp, freq, off, col) in enumerate([(0.05, 3, 0.55, (40, 120, 200)), (0.04, 4, 0.68, (30, 90, 170)), (0.03, 6, 0.8, (20, 60, 130))]):
            surface = off + amp * np.sin(x * freq * 2 * np.pi + t * (k + 1))
            img = np.where((y > surface)[..., None], np.array(col, np.float32) * (0.8 + 0.4 * (y - surface)[..., None]), img)
        yield Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), 'RGB')


def write_video(frames, fps, target):
    folder = tempfile.mkdtemp(prefix='startpage-example-')
    try:
        for i, frame in enumerate(frames):
            frame.save(os.path.join(folder, 'f%04d.png' % i))
        encode_mp4(folder, fps, target)
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def sunset_still(w, h):
    y = np.linspace(0, 1, h)[:, None, None]
    top = np.array([40, 30, 90]); mid = np.array([240, 110, 90]); low = np.array([255, 200, 120])
    sky = np.where(y < 0.6, top + (mid - top) * (y / 0.6), mid + (low - mid) * ((y - 0.6) / 0.4))
    im = Image.fromarray(np.repeat(sky, w, axis=1).astype(np.uint8), 'RGB')
    d = ImageDraw.Draw(im)
    k = h / 720
    d.ellipse([w * 0.5 - 90 * k, h * 0.62 - 90 * k, w * 0.5 + 90 * k, h * 0.62 + 90 * k], fill=(255, 230, 170))
    hills = [(0, h)] + [(x, h * 0.72 + 30 * k * math.sin(x / (140 * k)) + 18 * k * math.sin(x / (47 * k))) for x in range(0, w + 10, 10)] + [(w, h)]
    d.polygon(hills, fill=(40, 24, 60))
    hills2 = [(0, h)] + [(x, h * 0.82 + 22 * k * math.sin(x / (90 * k) + 2)) for x in range(0, w + 10, 10)] + [(w, h)]
    d.polygon(hills2, fill=(24, 14, 38))
    im.save(os.path.join(BACK, 'sunset-hills.png'), optimize=True)


def backgrounds():
    os.makedirs(BACK, exist_ok=True)
    # 1920x1080 like a full-screen Playnite window.
    write_video(aurora_frames(FULL_W, FULL_H, 240), 30, os.path.join(BACK, 'aurora.mp4'))
    write_video(starfield_frames(FULL_W, FULL_H, 180, np.random.default_rng(7)), 30, os.path.join(BACK, 'starfield.mp4'))
    frames = list(waves_frames(FULL_W, FULL_H, 24))
    pal = [im.quantize(colors=96, method=Image.MEDIANCUT) for im in frames]
    pal[0].save(os.path.join(BACK, 'ocean-waves.gif'), save_all=True, append_images=pal[1:], duration=70, loop=0, optimize=False)
    sunset_still(FULL_W, FULL_H)


# ---------- transitions (short clips played when switching dashboard pages) ----------
TRANS = os.path.join(HERE, 'transitions')


def stripes_sweep(w=1920, h=1080, n=20):
    """Opaque: diagonal blue/gold stripes sweep in from the left, cover the screen, then sweep out to the right."""
    frames = []
    colors = [(24, 56, 140), (255, 196, 64), (40, 90, 200), (14, 30, 80)]
    for i in range(n):
        t = i / (n - 1)
        im = Image.new('RGB', (w, h), (10, 14, 30)); d = ImageDraw.Draw(im)
        for k in range(10):
            # Each stripe enters a little later than the one before, and leaves in the same order.
            enter = clamp01((t * 2.2) - k * 0.06); leave = clamp01((t - 0.55) * 2.2 - k * 0.06)
            x0 = -w * 0.6 + (w * 1.6) * leave; x1 = -w * 0.6 + (w * 1.6) * enter
            if x1 <= x0: continue
            y0 = k * h / 10; y1 = (k + 1) * h / 10 + 1; slant = h * 0.25
            d.polygon([(x0 - slant * (k / 10), y0), (x1 + slant * (1 - k / 10), y0), (x1 + slant * (1 - (k + 1) / 10), y1), (x0 - slant * ((k + 1) / 10), y1)], fill=colors[k % len(colors)])
        frames.append(im)
    pal = [im.quantize(colors=64, method=Image.MEDIANCUT) for im in frames]
    pal[0].save(os.path.join(TRANS, 'stripes-sweep.gif'), save_all=True, append_images=pal[1:], duration=45, loop=0, optimize=False)


def pixel_dissolve(w=1920, h=1080, fps=30, seconds=1.3):
    """Opaque: squares fill the screen in random order, then clear in random order (a retro dissolve)."""
    cols, rows = 32, 18; size = w // cols
    rng = np.random.default_rng(3)
    order_in = rng.random((rows, cols)); order_out = rng.random((rows, cols))
    n = int(fps * seconds)
    def frames():
        for i in range(n):
            t = i / (n - 1)
            im = Image.new('RGB', (w, h), (6, 10, 24)); d = ImageDraw.Draw(im)
            for r in range(rows):
                for c in range(cols):
                    shown = order_in[r, c] < t * 2.0 and not order_out[r, c] < (t - 0.5) * 2.0
                    if shown:
                        shade = 0.75 + 0.25 * ((r + c) % 2)
                        d.rectangle([c * size, r * size, (c + 1) * size - 2, (r + 1) * size - 2], fill=(int(40 * shade), int(170 * shade), int(230 * shade)))
            yield im
    write_video(frames(), fps, os.path.join(TRANS, 'pixel-dissolve.mp4'))


def burst_ring(size=900, n=16):
    """Transparent (for Over the effect): a gold ring and rays burst out from the center."""
    frames = []
    for i in range(n):
        t = i / (n - 1)
        im = canvas(size, size); d = ImageDraw.Draw(im); c = size / 2 * SS
        r = (0.1 + 0.85 * ease(t)) * size / 2 * SS; width = max(1, int((1 - t) * 14 * SS))
        d.ellipse([c - r, c - r, c + r, c + r], outline=(255, 200, 70, 255), width=width)
        for k in range(12):
            a = k / 12 * 2 * math.pi
            r0 = r * 0.55; r1 = r * (0.75 + 0.2 * (1 - t))
            d.line([(c + r0 * math.cos(a), c + r0 * math.sin(a)), (c + r1 * math.cos(a), c + r1 * math.sin(a))], fill=(255, 236, 160, 255), width=max(1, int((1 - t) * 8 * SS)))
        if t < 0.4:
            core = (0.4 - t) / 0.4 * 40 * SS
            d.ellipse([c - core, c - core, c + core, c + core], fill=(255, 250, 220, 255))
        frames.append(shrink(im, size, size))
    save_gif(frames, os.path.join(TRANS, 'burst-ring.gif'), 45)


def comet_swoosh(w=640, h=220, n=20):
    """Transparent (for Over the effect): a comet with sparkles flies across from left to right."""
    rng = np.random.default_rng(11)
    sparks = [(rng.random(), rng.random() - 0.5, rng.random()) for _ in range(26)]
    frames = []
    for i in range(n):
        t = i / (n - 1)
        im = canvas(w, h); d = ImageDraw.Draw(im)
        head = (-0.1 + 1.25 * t) * w * SS; y = h / 2 * SS + math.sin(t * math.pi) * -24 * SS
        for k in range(16):  # tail: shrinking gold-to-orange discs behind the head
            x = head - k * 22 * SS; r = (34 - k * 2) * SS
            col = (255, max(90, 225 - k * 9), max(30, 110 - k * 5), 255)
            d.ellipse([x - r, y - r, x + r, y + r], fill=col)
        d.ellipse([head - 34 * SS, y - 34 * SS, head + 34 * SS, y + 34 * SS], fill=(255, 238, 170, 255))
        d.ellipse([head - 20 * SS, y - 20 * SS, head + 20 * SS, y + 20 * SS], fill=(255, 252, 235, 255))
        for sx, sy, phase in sparks:  # sparkles left behind, twinkling
            px = sx * w * SS
            if px > head - 10 * SS: continue
            age = (head - px) / (w * SS)
            if age > 0.5: continue
            s = (6 + 5 * math.sin((phase + t) * 12)) * SS * (1 - age * 2)
            if s <= 0: continue
            py = y + sy * 120 * SS
            d.polygon([(px, py - s * 2), (px + s * 0.5, py), (px, py + s * 2), (px - s * 0.5, py)], fill=(255, 240, 190, 255))
            d.polygon([(px - s * 2, py), (px, py + s * 0.5), (px + s * 2, py), (px, py - s * 0.5)], fill=(255, 240, 190, 255))
        frames.append(shrink(im, w, h))
    save_gif(frames, os.path.join(TRANS, 'comet-swoosh.gif'), 45)


def full_frame(path, ms, scale):
    """Re-saves a transparent GIF on a 1920x1080 transparent frame, scaled by `scale` and centred."""
    gif = Image.open(path); frames = []
    for index in range(gif.n_frames):
        gif.seek(index); frame = gif.convert('RGBA')
        if scale != 1: frame = frame.resize((int(frame.width * scale), int(frame.height * scale)), Image.LANCZOS)
        if frame.width > FULL_W or frame.height > FULL_H: frame.thumbnail((FULL_W, FULL_H), Image.LANCZOS)
        full = Image.new('RGBA', (FULL_W, FULL_H), (0, 0, 0, 0))
        full.alpha_composite(frame, ((FULL_W - frame.width) // 2, (FULL_H - frame.height) // 2))
        frames.append(full)
    save_gif(frames, path, ms)


def clamp01(v):
    return max(0.0, min(1.0, v))


def ease(t):
    return 1 - (1 - t) ** 3


def transitions():
    os.makedirs(TRANS, exist_ok=True)
    stripes_sweep(); pixel_dissolve()
    # The transparent overlays are drawn at a smaller size and centred on a 1920x1080 transparent frame, so Fit fills the screen.
    burst_ring(); comet_swoosh()
    full_frame(os.path.join(TRANS, 'burst-ring.gif'), 45, 1.0)
    full_frame(os.path.join(TRANS, 'comet-swoosh.gif'), 45, 2.6)


# ---------- startup intros (1920x1080 videos for the startup intro and page intros) ----------
INTROS = os.path.join(HERE, 'intros')


def intro_font(size, bold=True):
    names = ['segoeuib.ttf', 'arialbd.ttf'] if bold else ['segoeui.ttf', 'arial.ttf']
    for name in names:
        path = os.path.join(os.environ.get('WINDIR', 'C:/Windows'), 'Fonts', name)
        if os.path.exists(path):
            from PIL import ImageFont
            return ImageFont.truetype(path, size)
    from PIL import ImageFont
    return ImageFont.load_default()


def centered_text(draw, text, font, y, fill):
    box = draw.textbbox((0, 0), text, font=font)
    draw.text((FULL_W / 2 - (box[2] - box[0]) / 2, y), text, font=font, fill=fill)


def neon_horizon(fps=30, seconds=3.6):
    """A neon grid rolling toward the viewer, a striped sun rising over the horizon, then READY TO PLAY."""
    w, h = FULL_W, FULL_H; horizon = int(h * 0.58); n = int(fps * seconds)
    sky = np.zeros((h, w, 3), np.float32)
    yy = np.linspace(0, 1, horizon)[:, None]
    sky[:horizon] = (np.array([10, 4, 30]) + (np.array([90, 20, 110]) - np.array([10, 4, 30])) * yy[..., None] ** 1.6)[:, :, :] * np.ones((1, w, 1))
    sky[horizon:] = np.array([8, 2, 20])
    title = intro_font(110); sub = intro_font(40, False)
    def frames():
        for i in range(n):
            t = i / fps
            im = Image.fromarray(sky.astype(np.uint8), 'RGB'); d = ImageDraw.Draw(im)
            rise = ease(clamp01(t / 2.2)); r = 230
            cy = horizon + r * 0.9 - rise * r * 1.3
            sun = Image.new('L', (w, h), 0); ImageDraw.Draw(sun).ellipse([w / 2 - r, cy - r, w / 2 + r, cy + r], fill=255)
            for k in range(7):  # horizontal gaps in the lower half of the sun
                gy = cy + r * (0.15 + k * 0.12)
                ImageDraw.Draw(sun).rectangle([0, gy, w, gy + 6 + k * 2], fill=0)
            ImageDraw.Draw(sun).rectangle([0, horizon, w, h], fill=0)
            colour = Image.new('RGB', (w, h)); cd = ImageDraw.Draw(colour)
            for row in range(int(cy - r), int(cy + r) + 1, 4):
                f = clamp01((row - (cy - r)) / (2 * r))
                cd.rectangle([0, row, w, row + 4], fill=(255, int(220 - 140 * f), int(80 + 60 * f)))
            im.paste(colour, (0, 0), sun)
            scroll = (t * 1.6) % 1.0  # grid lines move toward the viewer
            for k in range(14):
                z = (k + 1 - scroll) / 14.0
                if z <= 0: continue
                y = horizon + (h - horizon) * (z ** 2.2)
                d.line([(0, y), (w, y)], fill=(255, 60, 200), width=max(1, int(4 * z)))
            for k in range(-12, 13):
                d.line([(w / 2 + k * 40, horizon), (w / 2 + k * 260, h)], fill=(255, 60, 200), width=3)
            d.line([(0, horizon), (w, horizon)], fill=(255, 140, 230), width=4)
            p = ease(clamp01((t - 2.0) / 0.7))
            if p > 0:
                layer = Image.new('RGBA', (w, h), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
                centered_text(ld, 'READY TO PLAY', title, h * 0.16 + 30 * (1 - p), (255, 255, 255, int(255 * p)))
                glow = layer.filter(ImageFilter.GaussianBlur(14))
                im = im.convert('RGBA'); im.alpha_composite(glow); im.alpha_composite(layer); im = im.convert('RGB')
            yield im
    write_video(frames(), fps, os.path.join(INTROS, 'neon-horizon.mp4'))


def particle_ring(fps=30, seconds=3.2):
    """Hundreds of particles fly in from everywhere, lock into a glowing ring, the ring flashes, then Welcome back."""
    w, h = FULL_W, FULL_H; n = int(fps * seconds)
    rng = np.random.default_rng(21); count = 700
    start = np.stack([rng.uniform(-0.2, 1.2, count) * w, rng.uniform(-0.2, 1.2, count) * h], 1)
    angles = np.linspace(0, 2 * np.pi, count, endpoint=False); radius = 360
    target = np.stack([w / 2 + radius * np.cos(angles), h * 0.45 + radius * np.sin(angles)], 1)
    delay = rng.uniform(0, 0.5, count)
    title = intro_font(84); sub = intro_font(36, False)
    def frames():
        for i in range(n):
            t = i / fps
            im = Image.new('RGB', (w, h), (4, 8, 20)); d = ImageDraw.Draw(im)
            prog = np.clip((t - delay) / 1.3, 0, 1); prog = 1 - (1 - prog) ** 3
            pos = start + (target - start) * prog[:, None]
            spin = clamp01((t - 1.6) / 1.6) * 0.6
            if spin > 0:
                a = angles + spin
                pos = np.stack([w / 2 + radius * np.cos(a), h * 0.45 + radius * np.sin(a)], 1) * prog[:, None] + pos * (1 - prog[:, None])
            for (x, y), pr in zip(pos, prog):
                s = 2 + 2.5 * pr; c = int(120 + 135 * pr)
                d.ellipse([x - s, y - s, x + s, y + s], fill=(c, min(255, c + 40), 255))
            flash = clamp01(1 - abs(t - 1.75) / 0.35)
            if flash > 0 or t > 1.75:
                glow = Image.new('L', (w, h), 0)
                ImageDraw.Draw(glow).ellipse([w / 2 - radius - 30, h * 0.45 - radius - 30, w / 2 + radius + 30, h * 0.45 + radius + 30], outline=255, width=28)
                glow = glow.filter(ImageFilter.GaussianBlur(26)).point(lambda v: int(v * (0.45 + 0.55 * flash)))
                im.paste(Image.new('RGB', (w, h), (120, 200, 255)), (0, 0), glow)
            p = ease(clamp01((t - 1.9) / 0.7))
            if p > 0:
                layer = Image.new('RGBA', (w, h), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
                centered_text(ld, 'Welcome back', title, h * 0.45 - 60 + 20 * (1 - p), (240, 248, 255, int(255 * p)))
                centered_text(ld, 'your games are ready', sub, h * 0.45 + 50, (150, 210, 255, int(220 * p)))
                im = im.convert('RGBA'); im.alpha_composite(layer); im = im.convert('RGB')
            yield im
    write_video(frames(), fps, os.path.join(INTROS, 'particle-ring.mp4'))


def curtain_reveal(fps=30, seconds=2.8):
    """Two dark panels slide apart over a warm gradient, a gold light sweeps across, then Let's play."""
    w, h = FULL_W, FULL_H; n = int(fps * seconds)
    x = np.linspace(0, 1, w)[None, :, None]; y = np.linspace(0, 1, h)[:, None, None]
    base = (np.array([40, 16, 60]) * (1 - y) + np.array([150, 50, 40]) * y) * (0.8 + 0.2 * np.sin(x * 3.14))
    base = np.clip(base, 0, 255).astype(np.uint8)
    title = intro_font(120)
    def frames():
        for i in range(n):
            t = i / fps
            im = Image.fromarray(base, 'RGB').convert('RGBA')
            p = ease(clamp01((t - 1.0) / 0.6))
            if p > 0:
                layer = Image.new('RGBA', (w, h), (0, 0, 0, 0)); ld = ImageDraw.Draw(layer)
                centered_text(ld, "Let's play", title, h * 0.42, (255, 236, 200, int(255 * p)))
                im.alpha_composite(layer)
            sweep = clamp01((t - 0.7) / 1.0)
            if 0 < sweep < 1:  # a soft diagonal band of light crossing the screen
                band = Image.new('L', (w, h), 0); cx = -300 + (w + 600) * sweep
                ImageDraw.Draw(band).polygon([(cx - 120, 0), (cx + 40, 0), (cx - 160, h), (cx - 320, h)], fill=150)
                band = band.filter(ImageFilter.GaussianBlur(40))
                im.paste(Image.new('RGBA', (w, h), (255, 220, 150, 255)), (0, 0), band)
            open_ = ease(clamp01(t / 1.1))
            d = ImageDraw.Draw(im); half = w / 2 * (1 - open_)
            d.rectangle([0, 0, half, h], fill=(10, 8, 16, 255)); d.rectangle([w - half, 0, w, h], fill=(10, 8, 16, 255))
            if half > 4:
                d.rectangle([half - 4, 0, half, h], fill=(255, 196, 64, 255)); d.rectangle([w - half, 0, w - half + 4, h], fill=(255, 196, 64, 255))
            yield im.convert('RGB')
    write_video(frames(), fps, os.path.join(INTROS, 'curtain-reveal.mp4'))


def intros():
    os.makedirs(INTROS, exist_ok=True)
    neon_horizon(); particle_ring(); curtain_reveal()
    # The StartPage Enhanced logo intro bundled with the extension (Resources/Intro/make_intro.py).
    shutil.copy(os.path.join(HERE, '..', '..', 'source', 'StartPage', 'Resources', 'Intro', 'startpage-intro.mp4'), os.path.join(INTROS, 'startpage-logo.mp4'))


if __name__ == '__main__':
    line_set()
    backgrounds()
    transitions()
    intros()
    print('done')
