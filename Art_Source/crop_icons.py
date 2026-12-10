import sys
from PIL import Image
src, outdir = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA')
offsets = {'knight': (0, 0), 'mage': (645, 0), 'priest': (0, 313), 'archer': (645, 313)}
boxes = {  # 기사 칸 기준 좌표 (x0, y0, x1, y1)
    'weapon1': (69, 195, 135, 262), 'weapon2': (69, 299, 135, 365),
    'gear1': (476, 195, 543, 262), 'gear2': (566, 195, 633, 262),
    'skill1': (488, 317, 539, 367), 'skill2': (570, 317, 621, 367),
}
for hero, (dx, dy) in offsets.items():
    for slot, (x0, y0, x1, y1) in boxes.items():
        tile = im.crop((x0 + dx, y0 + dy, x1 + dx, y1 + dy)).resize((128, 128), Image.LANCZOS)
        tile.save('%s/%s_%s.png' % (outdir, hero, slot))
