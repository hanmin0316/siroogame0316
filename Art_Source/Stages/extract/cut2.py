import cv2, numpy as np, sys
from PIL import Image
sys.path.insert(0, '.')
from cut import to_canvas
JOBS = {
 'giant_spider': ('ch02.png', (378, 216, 452, 272)),
 'lake_troll': ('ch03.png', (542, 243, 660, 382)),
 'sand_worm': ('ch05.png', (125, 302, 205, 388)),
 'flame_imp': ('ch07.png', (822, 188, 902, 302)),
 'grave_keeper': ('ch08.png', (158, 315, 220, 414)),
}
out = sys.argv[1]
for mid, (f, (x0, y0, x1, y1)) in JOBS.items():
    im = cv2.imread(f)
    S = 3
    pad = 10
    reg = im[y0 - pad:y1 + pad, x0 - pad:x1 + pad]
    reg = cv2.resize(reg, None, fx=S, fy=S, interpolation=cv2.INTER_CUBIC)
    m = np.zeros(reg.shape[:2], np.uint8)
    bgm = np.zeros((1, 65)); fgm = np.zeros((1, 65))
    rect = (pad * S - 4, pad * S - 4, (x1 - x0) * S + 8, (y1 - y0) * S + 8)
    cv2.grabCut(reg, m, rect, bgm, fgm, 10, cv2.GC_INIT_WITH_RECT)
    a = np.where((m == 1) | (m == 3), 255, 0).astype(np.uint8)
    n, cc, st, _ = cv2.connectedComponentsWithStats(a, connectivity=8)
    if n > 1:
        big = 1 + np.argmax(st[1:, cv2.CC_STAT_AREA])
        keep = np.zeros_like(a)
        for l in range(1, n):
            if st[l, cv2.CC_STAT_AREA] > st[big, cv2.CC_STAT_AREA] * 0.05: keep[cc == l] = 255
        a = keep
    a = cv2.morphologyEx(a, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    a = cv2.GaussianBlur(a, (5, 5), 0)
    rgba = cv2.cvtColor(reg, cv2.COLOR_BGR2RGBA); rgba[:, :, 3] = a
    to_canvas(Image.fromarray(rgba), False).save(f'{out}/{mid}.png')
