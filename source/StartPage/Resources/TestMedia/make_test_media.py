"""Builds the media used by the "Test: step 25.6 utility widgets" starter template (original artwork, no external sources).

    python make_test_media.py

divider-ornament.png  128x128 still image: a gold four-point star with a soft glow (transparent background).
divider-pulse.gif     96x96 animated GIF, 24 frames at 50 ms: eight dots orbiting a ring, the leading dot brightest.
divider-horse.gif     120x84 animated GIF, 12 frames at 60 ms: a galloping horse facing right (runs along a divider line).
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SUPER = 4  # draw large, then shrink for smooth edges


def star_points(cx, cy, outer, inner, points=4, rotation=-math.pi / 2):
    result = []
    for i in range(points * 2):
        radius = outer if i % 2 == 0 else inner
        angle = rotation + i * math.pi / points
        result.append((cx + radius * math.cos(angle), cy + radius * math.sin(angle)))
    return result


def ornament():
    size = 128 * SUPER
    c = size / 2
    glow = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([c - 150, c - 150, c + 150, c + 150], fill=(255, 196, 80, 120))
    glow = glow.filter(ImageFilter.GaussianBlur(70))
    image = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    image.alpha_composite(glow)
    draw = ImageDraw.Draw(image)
    draw.polygon(star_points(c, c, 230, 62), fill=(214, 158, 46, 255))                       # main star
    draw.polygon(star_points(c, c, 150, 40, rotation=-math.pi / 4), fill=(240, 200, 110, 255))  # diagonal star
    draw.polygon(star_points(c, c, 150, 26), fill=(255, 236, 180, 255))                       # highlight
    draw.ellipse([c - 30, c - 30, c + 30, c + 30], fill=(255, 250, 235, 255))                  # center
    image.resize((128, 128), Image.LANCZOS).save(os.path.join(HERE, 'divider-ornament.png'), optimize=True)


def pulse():
    frames = []
    size = 96 * SUPER
    c = size / 2
    ring = 34 * SUPER
    for frame in range(24):
        image = Image.new('RGBA', (size, size), (0, 0, 0, 0))
        draw = ImageDraw.Draw(image)
        lead = frame / 24 * 2 * math.pi
        for dot in range(8):
            angle = lead - dot * (2 * math.pi / 8) - math.pi / 2
            radius = (9 - dot * 0.6) * SUPER
            x, y = c + ring * math.cos(angle), c + ring * math.sin(angle)
            shade = int(255 - dot * 22)
            draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=(80, shade, 255, 255))
        small = image.resize((96, 96), Image.LANCZOS)
        # GIF has 1-bit transparency: keep pixels that are mostly opaque, so edges stay clean on dark and light backgrounds.
        alpha = small.getchannel('A').point(lambda a: 255 if a >= 110 else 0)
        small.putalpha(alpha)
        palette = small.convert('RGB').quantize(colors=255, method=Image.MEDIANCUT)
        palette.paste(255, mask=Image.eval(alpha, lambda a: 255 - a))
        frames.append(palette)
    frames[0].save(os.path.join(HERE, 'divider-pulse.gif'), save_all=True, append_images=frames[1:], duration=50, loop=0,
                   transparency=255, disposal=2, optimize=False)


# ---- galloping horse ----
S = SUPER
W, H = 120, 84
BODY = (122, 74, 40, 255); DARK = (52, 30, 18, 255); OUT = (250, 236, 210, 255); HOOF = (30, 20, 14, 255)

def leg(draw, hip, upper, lower, a1, a2, width, color):
    knee = (hip[0] + upper * math.sin(a1), hip[1] + upper * math.cos(a1))
    foot = (knee[0] + lower * math.sin(a2), knee[1] + lower * math.cos(a2))
    draw.line([hip, knee], fill=color, width=width); draw.line([knee, foot], fill=color, width=width)
    r = width / 2
    for p in (hip, knee): draw.ellipse([p[0]-r, p[1]-r, p[0]+r, p[1]+r], fill=color)
    draw.ellipse([foot[0]-r*1.1, foot[1]-r*1.1, foot[0]+r*1.1, foot[1]+r*1.1], fill=HOOF)

def horse(draw, t, color, grow=0):
    g = grow * S
    bob = math.sin(t * 2 * math.pi * 2) * 2.0 * S
    def P(x, y): return (x * S, y * S + bob)
    lw = int(5 * S + 2 * g)
    # far legs (darker), near legs (body color); gallop: front pair and hind pair swing out of phase
    for far, shade in ((True, DARK if color != OUT else OUT), (False, color)):
        off = 0.25 if far else 0.0
        ph = (t + off) * 2 * math.pi
        front = math.sin(ph) * 0.75; hind = math.sin(ph + math.pi) * 0.75
        leg(draw, P(86 + (3 if far else 0), 44), 15 * S, 15 * S, front, front * 0.4 - 0.3 * max(0, -math.sin(ph)), lw, shade)
        leg(draw, P(38 + (3 if far else 0), 44), 15 * S, 15 * S, hind, hind * 0.4 + 0.35 * max(0, math.sin(ph)), lw, shade)
    # tail
    sway = math.sin(t * 2 * math.pi) * 4
    draw.polygon([P(32, 32), P(14, 40 + sway), P(8, 56 + sway), P(18, 52 + sway), P(34, 40)], fill=DARK if color != OUT else OUT)
    # body, neck, head
    draw.ellipse([P(28 - grow, 26 - grow)[0], P(28 - grow, 26 - grow)[1], P(96 + grow, 52 + grow)[0], P(96 + grow, 52 + grow)[1]], fill=color)
    draw.polygon([P(80 - grow, 34), P(92 - grow, 10 - grow), P(104 + grow, 8 - grow), P(100 + grow, 30), P(94 + grow, 40)], fill=color)
    draw.polygon([P(96 - grow, 6 - grow), P(112 + grow, 14 - grow), P(116 + grow, 22 + grow), P(108 + grow, 26 + grow), P(98 - grow, 20)], fill=color)
    draw.polygon([P(97 - grow, 8), P(99, -1 - grow), P(103 + grow, 7)], fill=color)  # ear
    if color != OUT:
        draw.polygon([P(80, 30), P(90, 8), P(97, 6), P(94, 14), P(86, 34)], fill=DARK)   # mane
        e = P(105, 13); draw.ellipse([e[0] - 1.6 * S, e[1] - 1.6 * S, e[0] + 1.6 * S, e[1] + 1.6 * S], fill=(15, 10, 8, 255))

def frames(n=12):
    out = []
    for i in range(n):
        t = i / n
        big = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
        d = ImageDraw.Draw(big)
        horse(d, t, OUT, grow=1.6)   # light outline: the same horse drawn slightly larger underneath
        horse(d, t, BODY)
        out.append(big.resize((W, H), Image.LANCZOS))
    return out

def save_gif(images, path, ms=60):
    pal = []
    for im in images:
        alpha = im.getchannel('A').point(lambda a: 255 if a >= 120 else 0)
        rgb = im.convert('RGB').quantize(colors=255, method=Image.MEDIANCUT)
        rgb.paste(255, mask=Image.eval(alpha, lambda a: 255 - a))
        pal.append(rgb)
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=ms, loop=0, transparency=255, disposal=2, optimize=False)


def horse_gif():
    save_gif(frames(), os.path.join(HERE, 'divider-horse.gif'))


if __name__ == '__main__':
    ornament()
    pulse()
    horse_gif()
    print('done')
