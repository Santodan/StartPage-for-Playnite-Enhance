"""Builds startpage-intro.mp4, the StartPage Enhanced logo intro (original animation of the extension's own icon).

    python make_intro.py          (needs Pillow and ffmpeg on PATH)

1920x1080, 30 fps, 4.2 s: the house logo pops in with a gold glow pulse, then "StartPage" and "Enhanced" rise in below it
(2.2 s), then a seamless 2 s loop where the logo beats like a heart (a strong beat and a softer one), each beat sending a
gold shock ring outwards while the glow flares and sparkles circle the logo (repeat the last 2000 ms while Playnite loads).
The intro part already pulses gently, so it never looks static.
"""
import math
import os
import shutil
import subprocess
import tempfile
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
W, H, FPS = 1920, 1080, 30
# The intro (2.2 s) is followed by a 2 s "breathing" loop: the glow and the logo pulse once and end exactly where they
# began, so repeating the last 2 s (Startup intro > If the GIF or video ends first > Repeat its last part, 2000 ms)
# loops seamlessly while Playnite is still loading.
INTRO_SECONDS, LOOP_SECONDS = 2.2, 2.0
SECONDS = INTRO_SECONDS + LOOP_SECONDS
K = H / 720  # layout was designed at 720p; everything scales with the height
GOLD = (255, 196, 64)


def ease_out_back(t, s=1.7):
    t -= 1
    return t * t * ((s + 1) * t + s) + 1


def ease_out(t):
    return 1 - (1 - t) ** 3


def clamp(v):
    return max(0.0, min(1.0, v))


def font(names, size):
    for name in names:
        path = os.path.join(os.environ.get('WINDIR', 'C:/Windows'), 'Fonts', name)
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def window(u, start, length):
    """0 outside [start, start + length], a smooth sin^2 bump inside (exactly 0 at both ends, so loops stay seamless)."""
    if u < start or u > start + length:
        return 0.0
    return math.sin(math.pi * (u - start) / length) ** 2


def beat(u):
    """Heartbeat inside the 2 s loop: a strong beat, then a softer one; 0 at the loop's start and end."""
    return window(u, 0.05, 0.32) + 0.6 * window(u, 0.42, 0.30)


def background():
    image = Image.new('RGB', (W, H), (8, 12, 26))
    glow = Image.new('L', (W, H), 0)
    ImageDraw.Draw(glow).ellipse([W / 2 - 520 * K, H / 2 - 360 * K, W / 2 + 520 * K, H / 2 + 300 * K], fill=255)
    glow = glow.filter(ImageFilter.GaussianBlur(160 * K))
    image.paste(Image.new('RGB', (W, H), (22, 38, 84)), (0, 0), glow)
    return image


def main():
    logo = Image.open(os.path.join(ROOT, 'icon.png')).convert('RGBA')
    base = background()
    title = font(['segoeuib.ttf', 'arialbd.ttf'], int(64 * K))
    subtitle = font(['segoeui.ttf', 'arial.ttf'], int(34 * K))
    frames = int(FPS * SECONDS)
    folder = tempfile.mkdtemp(prefix='startpage-intro-')
    try:
        for index in range(frames):
            t = index / FPS
            frame = base.copy().convert('RGBA')
            # Gold glow pulse behind the logo.
            pulse = clamp((t - 0.35) / 0.9)
            strength = math.sin(pulse * math.pi) * 0.9 + (0.35 if t > 1.25 else 0.35 * clamp((t - 0.35) / 0.9))
            # Heartbeat loop: every effect is 0 at both ends of the loop, so its last frame leads straight back into its first.
            u = t - INTRO_SECONDS
            breathe = beat(u) if t >= INTRO_SECONDS else 0.35 * window(t, 1.3, 0.8)
            strength += 0.9 * breathe
            if strength > 0:
                halo = Image.new('L', (W, H), 0)
                r = (170 + 70 * pulse + 90 * breathe) * K
                ImageDraw.Draw(halo).ellipse([W / 2 - r, 300 * K - r, W / 2 + r, 300 * K + r], fill=int(min(255, 150 * strength)))
                halo = halo.filter(ImageFilter.GaussianBlur(70 * K))
                frame.paste(Image.new('RGBA', (W, H), GOLD + (255,)), (0, 0), halo)
            if t >= INTRO_SECONDS:
                # A gold shock ring leaves the logo on each beat and fades out before the loop ends.
                rings = Image.new('L', (W, H), 0); ring_draw = ImageDraw.Draw(rings)
                for start, power in ((0.12, 1.0), (0.5, 0.6)):
                    p = (u - start) / 1.3
                    if 0 <= p <= 1:
                        radius = (180 + 520 * ease_out(p)) * K
                        ring_draw.ellipse([W / 2 - radius, 300 * K - radius, W / 2 + radius, 300 * K + radius], outline=int(230 * power * (1 - p) ** 1.5), width=max(2, int(10 * K * (1 - p) + 2)))
                if rings.getbbox():
                    glow_rings = rings.filter(ImageFilter.GaussianBlur(10 * K))
                    frame.paste(Image.new('RGBA', (W, H), GOLD + (255,)), (0, 0), glow_rings)
                    frame.paste(Image.new('RGBA', (W, H), (255, 236, 180, 255)), (0, 0), rings.point(lambda v: v // 2))
                # Sparkles orbit the logo once per loop and twinkle with the beat.
                sparkles = Image.new('RGBA', (W, H), (0, 0, 0, 0)); spark_draw = ImageDraw.Draw(sparkles)
                for k in range(8):
                    angle = 2 * math.pi * (k / 8 + u / LOOP_SECONDS)
                    orbit = (230 + 18 * math.sin(2 * math.pi * (u / LOOP_SECONDS * 2 + k / 4))) * K
                    x, y = W / 2 + orbit * math.cos(angle), 300 * K + orbit * 0.82 * math.sin(angle)
                    twinkle = 0.45 + 0.55 * abs(math.sin(math.pi * (u / LOOP_SECONDS * 2 + k / 8)))
                    size = (4 + 6 * twinkle + 6 * breathe) * K
                    alpha = int(255 * min(1, twinkle * 0.8 + breathe * 0.4))
                    spark_draw.line([x - size * 2, y, x + size * 2, y], fill=(255, 240, 200, alpha), width=max(1, int(2 * K)))
                    spark_draw.line([x, y - size * 2, x, y + size * 2], fill=(255, 240, 200, alpha), width=max(1, int(2 * K)))
                    spark_draw.ellipse([x - size / 2, y - size / 2, x + size / 2, y + size / 2], fill=(255, 250, 230, alpha))
                frame.alpha_composite(sparkles.filter(ImageFilter.GaussianBlur(1.2 * K)))
                frame.alpha_composite(sparkles)
            # Logo pop-in.
            appear = clamp(t / 0.75)
            if appear > 0:
                scale = (0.55 + 0.45 * ease_out_back(appear)) * (1 + 0.12 * breathe)
                size = int(330 * K * scale)
                icon = logo.resize((size, size), Image.LANCZOS)
                alpha = icon.getchannel('A').point(lambda a: int(a * clamp(appear * 1.6)))
                icon.putalpha(alpha)
                frame.alpha_composite(icon, (int(W / 2 - size / 2), int(300 * K - size / 2)))
            # Title and subtitle rise in.
            layer = Image.new('RGBA', (W, H), (0, 0, 0, 0))
            draw = ImageDraw.Draw(layer)
            for text, face, color, start, y in (('StartPage', title, (245, 247, 252), 0.95, 520 * K), ('Enhanced', subtitle, GOLD, 1.25, 594 * K)):
                p = ease_out(clamp((t - start) / 0.6))
                if p <= 0:
                    continue
                box = draw.textbbox((0, 0), text, font=face)
                x = W / 2 - (box[2] - box[0]) / 2
                draw.text((x, y + 24 * K * (1 - p)), text, font=face, fill=color + (int(255 * p),))
            frame.alpha_composite(layer)
            frame.convert('RGB').save(os.path.join(folder, 'frame%03d.png' % index))
        target = os.path.join(HERE, 'startpage-intro.mp4')
        subprocess.check_call(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-framerate', str(FPS), '-i', os.path.join(folder, 'frame%03d.png'),
                               '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-preset', 'slow', '-movflags', '+faststart', target])
    finally:
        shutil.rmtree(folder, ignore_errors=True)
    print('done')


if __name__ == '__main__':
    main()
