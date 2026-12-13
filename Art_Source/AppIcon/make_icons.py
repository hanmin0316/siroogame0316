import sys
from PIL import Image, ImageFilter, ImageDraw
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB')
cx, cy, side = 1023, 1024, 1630
art = im.crop((cx-side//2, cy-side//2, cx+side//2, cy+side//2))
art.resize((1024,1024), Image.LANCZOS).save(f'{out}/app_icon.png', optimize=True)
art.resize((512,512), Image.LANCZOS).save(f'{out}/icon_512.png', optimize=True)
# adaptive background 432: blurred backdrop + sharp art 320 in middle (visible area is centre 288)
bg = art.resize((432,432), Image.LANCZOS).filter(ImageFilter.GaussianBlur(10))
bg.paste(art.resize((300,300), Image.LANCZOS), (66,66))
bg.save(f'{out}/adaptive_background.png', optimize=True)
Image.new('RGBA',(432,432),(0,0,0,0)).save(f'{out}/adaptive_foreground.png', optimize=True)
# preview of launcher shapes
vis = bg.crop((72,72,360,360)).resize((288,288))
prev = Image.new('RGB',(4*320+40, 360+40),(236,239,244))
def masked(shape):
    m = Image.new('L',(288,288),0); d = ImageDraw.Draw(m)
    if shape=='circle': d.ellipse((0,0,287,287),fill=255)
    elif shape=='squircle': d.rounded_rectangle((0,0,287,287),radius=110,fill=255)
    elif shape=='rounded': d.rounded_rectangle((0,0,287,287),radius=50,fill=255)
    return m
x=30
s512 = art.resize((288,288), Image.LANCZOS)
m = Image.new('L',(288,288),0); ImageDraw.Draw(m).rounded_rectangle((0,0,287,287),radius=58,fill=255)
prev.paste(s512,(x,40),m); x+=320
for sh in ['circle','squircle','rounded']:
    prev.paste(vis,(x,40),masked(sh)); x+=320
prev.save(f'{out}/icon_preview.png')
