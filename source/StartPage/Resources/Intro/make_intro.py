"""Render the StartPage icons, wordmark and bundled intro on Windows.
Run python make_intro.py with Pillow, NumPy and FFmpeg on PATH.
"""
from pathlib import Path
from functools import lru_cache
import shutil
import subprocess

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
PLUGIN = HERE.parents[1]
EXAMPLES = PLUGIN.parents[1] / "examples/media/intros"
FPS = 60
# The settings repeat the last 2000 ms. Put a seek point exactly at the join.
JOIN, PERIOD = 132, 120


# Piece name, entrance frame and displacement in house coordinates.
PIECES = [('house',0,0,0), ('wide',22,-95,35), ('short',32,88,45), ('pad',42,0,-98)]
IMPACT = 80


def ease(t):
    t = min(1, max(0, t))
    return t*t*t*(10 + t*(-15 + 6*t))


def controller(draw, unit):
    # Cubic segments around the grips, shoulders and recessed lower edge.
    outline = [(56, 49)]
    for a,b,c in [
        ((68,49),(77,39),(87,55)),
        ((94,67),(101,100),(91,102)),
        ((81,105),(79,88),(67,88)),
        ((60,88),(52,88),(45,88)),
        ((33,88),(31,105),(21,102)),
        ((11,100),(18,67),(25,55)),
        ((35,39),(44,49),(56,49)),
    ]:
        start = np.array(outline[-1])
        for t in np.linspace(0,1,65)[1:]:
            u = 1-t
            outline.append(u**3*start + 3*u*u*t*np.array(a) + 3*u*t*t*np.array(b) + t**3*np.array(c))
    def point(x, y):
        return round((56+(x-56)*.71)*unit), round((58+(y-74)*.71)*unit)

    draw.polygon([point(x,y) for x,y in outline], 255)
    # The play arrow occupies the left stick position.
    arrow = [point(32,57),point(32,79),point(50,68)]
    draw.polygon(arrow,0)
    for x,y in [(73,59),(82,68),(73,77),(64,68)]:
        draw.ellipse([point(x-3.8,y-3.8),point(x+3.8,y+3.8)],0)


@lru_cache(maxsize=8)
def piece(name, size):
    unit = size/112
    mask = Image.new("L",(size,size))
    draw = ImageDraw.Draw(mask)

    def xy(*coords):
        return tuple(round(v*unit) for v in coords)

    if name == 'house':
        # Continuous gable and rounded walls. Leave the center open for the widgets.
        draw.rounded_rectangle(xy(11,39,101,106),round(14*unit),255)
        draw.rounded_rectangle(xy(21,27,91,96),round(5*unit),0)
        draw.rectangle(xy(0,0,112,43),0)
        ridge = [(8,46),(56,10),(104,46)]
        draw.line([xy(*pt) for pt in ridge],255,round(11*unit))
        for x,y in ridge:
            draw.ellipse(xy(x-5.5,y-5.5,x+5.5,y+5.5),255)
        draw.polygon([xy(11,44),xy(21,34),xy(21,48),xy(11,48)],255)
        draw.polygon([xy(101,44),xy(91,34),xy(91,48),xy(101,48)],255)
        colors = ['#76ffe0','#2bc9ff','#5978ff','#9650ff']
    elif name == 'pad':
        controller(draw,unit)
        colors = ['#ffffff','#dbeaff']
    elif name == 'wide':
        draw.rounded_rectangle(xy(27,84,62,91),round(3.5*unit),255)
        colors = ['#78ffde','#1adeec']
    else:
        draw.rounded_rectangle(xy(67,84,85,91),round(3.5*unit),255)
        colors = ['#b2a1ff','#8765ff']

    stops = [list(bytes.fromhex(c[1:])) for c in colors]
    ramp = np.concatenate([np.linspace(a,b,256) for a,b in zip(stops,stops[1:])])
    color = Image.fromarray(ramp.round().astype('uint8')[:,None,:]).resize((size,size))
    if name == 'house':
        y,x = np.ogrid[:size,:size]
        index = ((.59*x+.65*y)/size-.13).clip(0,1)
        color = Image.fromarray(ramp.round().astype('uint8')[(index*(len(ramp)-1)).astype(int)])
    color.putalpha(mask)
    return color


def mark(size):
    layer = Image.new('RGBA',(size*3,size*3))
    for name,*_ in PIECES:
        layer.alpha_composite(piece(name,size*3))
    return layer.resize((size,size),Image.Resampling.LANCZOS)


def lettering(text, font, size, spacing, color):
    face = ImageFont.truetype(font, size*3)
    widths = [face.getlength(c)+spacing*3 for c in text]
    canvas = Image.new("RGBA", (round(sum(widths))+size, size*6))
    draw = ImageDraw.Draw(canvas)
    x = size/2
    for c, width in zip(text, widths):
        draw.text((x,0), c, font=face, fill=color)
        x += width
    canvas = canvas.crop(canvas.getbbox())
    return canvas.resize(tuple(round(d/3) for d in canvas.size), Image.Resampling.LANCZOS)


def backdrop():
    y,x = np.ogrid[:1080,:1920]
    # Two pools of light, with fixed sub-level dither to soften dark gradient bands.
    bg = np.full((1080,1920,3), [5,8,20], dtype=float)
    for cx,cy,r,color in [(740,300,480,[0,35,44]), (1200,570,460,[29,12,56])]:
        bg += np.exp(-((x-cx)**2+(y-cy)**2)/r**2)[:,:,None]*color
    bg += np.random.default_rng(42).random((1080,1920,1))
    return Image.fromarray(bg.astype("uint8"))


@lru_cache(maxsize=4)
def artwork(name):
    # Crop only the transparent margins. Render the largest zoom from a 2160px master.
    master = piece(name,2160)
    left,top,right,bottom = master.getbbox()
    return master.crop((left-24,top-24,right+24,bottom+24)),left-24,top-24


def assemble(image, f):
    pull = ease(f/67)
    beat = f-IMPACT
    scale = 1 - .09*ease((beat+10)/10) + .23*ease(beat/6) - .14*ease((beat-6)/17)
    size = (360+890*(1-pull))*scale
    center = 540-127*ease((f-47)/49)
    for name,start,dx,dy in PIECES:
        travel = 1 if name == 'house' else ease((f-start)/38)
        if travel == 0:
            continue
        source,left,top = artwork(name)
        ratio = size/2160
        x = 960 + (left-1080)*ratio + dx*(1-travel)*size/112
        y = center + (top-1080)*ratio + dy*(1-travel)*size/112
        opacity = ease((f-start+8)/22) if name == 'house' else ease((f-start)/17)
        # Fractional crop offsets keep slow motion smooth as the camera settles.
        ix,iy = round(x+12*ratio),round(y+12*ratio)
        w,h = round((source.width-24)*ratio),round((source.height-24)*ratio)
        box = ((ix-x)/ratio,(iy-y)/ratio,(ix+w-x)/ratio,(iy+h-y)/ratio)
        part = source.resize((w,h),Image.Resampling.LANCZOS,box=box)
        alpha = part.getchannel('A')
        image.paste(part,(ix,iy),alpha.point(lambda a: a*opacity))


def impact(image, beat):
    # The last piece lands on the beat. A wave travels beyond the eaves and dissipates.
    if 0 < beat < 36:
        t = beat/36
        y,x = np.ogrid[:1080,:1920]
        r = np.hypot(x-960,y-413).astype('float32')
        radius = 145 + 580*(1-(1-t)**2)
        light = 105*np.exp(-((r-radius)/(9+28*t))**2)
        light += 120*np.exp(-(r/300)**2)
        strength = ease(beat/4)*(1-t)**2
        image.paste((175,240,255),(0,0,1920,1080),Image.fromarray((light*strength).astype('uint8')))


def render():
    icon = mark(1024)
    for path in (PLUGIN, PLUGIN.parent):
        icon.save(path/"icon.png")
        icon.save(path/"icon.ico", sizes=[(s,s) for s in (16,20,24,32,40,48,64,96,128,256)])
    title = lettering("StartPage", "segoeuib.ttf", 110, -4, "#f5faff")
    subtitle = lettering("ENHANCED", "seguisb.ttf", 34, 10, "#7cefe7")
    symbol = mark(360)
    bg = backdrop()
    logo = Image.new("RGBA", bg.size)
    for part, center in [(symbol,413), (title,677), (subtitle,777)]:
        logo.alpha_composite(part, ((1920-part.width)//2, center-part.height//2))
    logo.crop(logo.getbbox()).save(PLUGIN.parent/"logo.png")
    empty = bg.copy()
    bg.paste(logo, mask=logo)
    bg.save(EXAMPLES/"logo-card.png")

    y,x = np.ogrid[:360,:360]
    for f in range(JOIN+PERIOD):
        image = empty.copy()
        emblem = symbol
        if f < IMPACT+23:
            assemble(image,f)
        if f >= JOIN:
            # One soft reflection per cycle. Both ends are clear of the emblem.
            phase = ((f-JOIN) % PERIOD) / PERIOD
            intensity = np.exp(-((x+.4*y+240-phase*1000)/70)**2)
            shine = Image.fromarray((intensity*85).astype("uint8"))
            emblem = Image.composite(Image.new("RGB",symbol.size,"white"),symbol.convert("RGB"),shine)
            emblem.putalpha(symbol.getchannel("A"))
        for part, center, p in [(emblem,413,int(f >= IMPACT+23)), (title,677,ease((f-82)/21)),
                                (subtitle,777,ease((f-93)/23))]:
            if not p:
                continue
            pos = ((1920-part.width)//2, round(center-part.height/2+30*(1-p)))
            alpha = part.getchannel("A")
            image.paste(part,pos,alpha if p == 1 else alpha.point(lambda a: a*p))
        impact(image,f-IMPACT)
        yield image


if __name__ == "__main__":
    video = HERE/"startpage-intro.mp4"
    args = ["ffmpeg","-v","error","-y","-f","rawvideo","-pix_fmt","rgb24","-s","1920x1080",
            "-r",str(FPS),"-i","-","-vf","scale=out_color_matrix=bt709","-colorspace","bt709",
            "-color_primaries","bt709","-color_trc","bt709","-c:v","libx264","-crf","13",
            "-pix_fmt","yuv420p","-force_key_frames",str(JOIN/FPS),"-movflags","+faststart",str(video)]
    with subprocess.Popen(args, stdin=subprocess.PIPE) as encoder:
        for frame in render():
            encoder.stdin.write(frame.tobytes())
    if encoder.returncode:
        raise SystemExit(encoder.returncode)
    shutil.copyfile(video, EXAMPLES/"startpage-logo.mp4")
