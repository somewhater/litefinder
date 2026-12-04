import math
from PIL import Image, ImageDraw, ImageFilter

S = 2048
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

def squircle_mask(size, n=5.0, inset=0.0):
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    cx = cy = size / 2
    a = size / 2 - inset
    pts = []
    steps = 720
    for i in range(steps):
        t = 2 * math.pi * i / steps
        ct, st = math.cos(t), math.sin(t)
        x = cx + a * (abs(ct) ** (2.0 / n)) * (1 if ct >= 0 else -1)
        y = cy + a * (abs(st) ** (2.0 / n)) * (1 if st >= 0 else -1)
        pts.append((x, y))
    d.polygon(pts, fill=255)
    return m

mask = squircle_mask(S, 5.2, inset=int(S * 0.035))

# vertical gradient blue
top = (86, 186, 255, 255)
bot = (0, 92, 245, 255)
grad = Image.new("RGBA", (S, S))
gd = ImageDraw.Draw(grad)
for y in range(S):
    t = y / (S - 1)
    # ease
    tt = t * t * (3 - 2 * t)
    r = int(top[0] + (bot[0] - top[0]) * tt)
    g = int(top[1] + (bot[1] - top[1]) * tt)
    b = int(top[2] + (bot[2] - top[2]) * tt)
    gd.line([(0, y), (S, y)], fill=(r, g, b, 255))

# soft radial highlight top-left
hi = Image.new("RGBA", (S, S), (0, 0, 0, 0))
hd = ImageDraw.Draw(hi)
hd.ellipse([-int(S*0.25), -int(S*0.55), int(S*0.95), int(S*0.55)], fill=(255, 255, 255, 52))
hi = hi.filter(ImageFilter.GaussianBlur(int(S*0.09)))
grad = Image.alpha_composite(grad, hi)
grad.putalpha(mask)

# subtle inner border (top light)
border = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bd = ImageDraw.Draw(border)
bd.rounded_rectangle([int(S*0.035), int(S*0.035), S - int(S*0.035), S - int(S*0.035)],
                     radius=int(S*0.22), outline=(255, 255, 255, 55), width=int(S*0.012))
border.putalpha(Image.composite(border.split()[3], Image.new("L", (S, S), 0), mask))
grad = Image.alpha_composite(grad, border)

# folder glyph with shadow
folder = Image.new("RGBA", (S, S), (0, 0, 0, 0))
fd = ImageDraw.Draw(folder)
# dimensions
x0, x1 = int(S*0.235), int(S*0.765)
ytop, ybot = int(S*0.345), int(S*0.735)
tab_h = int(S*0.105)
tab_w = int(S*0.30)
r = int(S*0.045)
# tab
fd.rounded_rectangle([x0, ytop - tab_h + r, x0 + tab_w, ytop + tab_h], radius=r, fill=(255, 255, 255, 240))
# body
fd.rounded_rectangle([x0, ytop - int(S*0.012), x1, ybot], radius=int(S*0.048), fill=(255, 255, 255, 245))
# subtle fold shadow line
fd.line([(x0 + r, ytop + int(S*0.045)), (x1 - r, ytop + int(S*0.045))], fill=(0, 90, 235, 18), width=int(S*0.006))
# small blue tab accent? no

shadow = folder.filter(ImageFilter.GaussianBlur(int(S*0.018)))
shadow_alpha = shadow.split()[3].point(lambda v: int(v * 0.35))
shadow.putalpha(shadow_alpha)
shadow = Image.composite(shadow, Image.new("RGBA", (S, S), (0,0,0,0)), shadow.split()[3])
offset_shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
offset_shadow.paste(shadow, (0, int(S*0.02)), shadow)
grad = Image.alpha_composite(grad, offset_shadow)
grad = Image.alpha_composite(grad, folder)

# tiny sparkle top-right of folder
sp = ImageDraw.Draw(grad)
cx, cy = int(S*0.715), int(S*0.315)
def star(draw, cx, cy, r1, r2, color):
    pts = []
    for i in range(8):
        ang = math.pi/4*i - math.pi/2
        rad = r1 if i % 2 == 0 else r2
        pts.append((cx + rad*math.cos(ang), cy + rad*math.sin(ang)))
    draw.polygon(pts, fill=color)
star(sp, cx, cy, int(S*0.042), int(S*0.010), (255, 255, 255, 235))

img = grad

# downsample
icon = img.resize((1024, 1024), Image.LANCZOS)
icon.save(r"D:\2026\AI\dsh-workspace\litefinder\assets\app-1024.png")
icon.save(r"D:\2026\AI\dsh-workspace\litefinder\assets\app.ico", sizes=[(256,256),(128,128),(64,64),(48,48),(32,32),(24,24),(20,20),(16,16)])
print("icon written")
