import cv2, numpy as np, sys
sys.path.insert(0, '/tmp/art')
from bgdata import D
BGIDS = {1:"field",2:"ch02_moss_valley",3:"ch03_underground_lake",4:"ch04_steam_factory",5:"ch05_desert",6:"ch06_snowfield",7:"ch07_volcano",8:"ch08_graveyard",9:"ch09_cloud_kingdom",10:"ch10_demon_castle"}
out = sys.argv[1]
for ch, stages in D.items():
    im = cv2.imread('/tmp/art/ch%02d.png' % ch)
    for st, (x0, x1, y0, boxes) in stages.items():
        h = round((x1 - x0) / 1.388)
        y1 = y0 + h
        crop = im[y0:y1, x0:x1].copy()
        if boxes:
            H, W = crop.shape[:2]
            rects = []
            for bx0, by0, bx1, by1 in boxes:
                a, b = max(0, bx0 - x0 - 3), max(0, by0 - y0 - 3)
                c, d = min(W, bx1 - x0 + 3), min(H, by1 - y0 + 3)
                if c > a and d > b: rects.append((a, b, c, d))
            def hits(r):
                return any(not (r[2] <= q[0] or r[0] >= q[2] or r[3] <= q[1] or r[1] >= q[3]) for q in rects)
            small = np.zeros(crop.shape[:2], np.uint8)
            for (a, b, c, d) in rects:
                w, h = c - a, d - b
                done = False
                if False:
                    for dx in (-(w + 6), w + 6, -2 * (w + 6), 2 * (w + 6)):
                        src = (a + dx, b, c + dx, d)
                        if src[0] < 2 or src[2] > W - 2 or hits(src): continue
                        patch = crop[b:d, a + dx:c + dx].copy()
                        m = np.full(patch.shape[:2], 255, np.uint8)
                        m[:2, :] = 0; m[-2:, :] = 0; m[:, :2] = 0; m[:, -2:] = 0
                        try:
                            crop = cv2.seamlessClone(patch, crop, m, ((a + c) // 2, (b + d) // 2), cv2.NORMAL_CLONE)
                            done = True
                        except cv2.error:
                            pass
                        break
                if not done:
                    small[b:d, a:c] = 255
            if small.any():
                crop = cv2.inpaint(crop, small, 9, cv2.INPAINT_TELEA)
                blur = cv2.GaussianBlur(crop, (0, 0), 2.5)
                m = cv2.GaussianBlur(small, (0, 0), 4).astype(np.float32)[:, :, None] / 255.0
                crop = (crop * (1 - m) + blur * m).astype(np.uint8)
        # 바닥이 캐릭터 발밑(그림 아래에서 33~53%)에 오도록: 장면을 위쪽 75% 에 두고,
        # 아래 25% 는 장면 맨 아래 바닥을 늘려서 채워요 (앞쪽 바닥처럼 보이게 살짝 흐리고 어둡게)
        top = cv2.resize(crop, (1024, 768), interpolation=cv2.INTER_CUBIC)
        hh = crop.shape[0]
        strip = crop[int(hh * 0.8):]
        floor = cv2.resize(strip, (1024, 256 + 32), interpolation=cv2.INTER_CUBIC)
        floor = cv2.GaussianBlur(floor, (0, 0), 2.2)
        shade = np.linspace(1.0, 0.82, floor.shape[0], dtype=np.float32)[:, None, None]
        floor = (floor.astype(np.float32) * shade).clip(0, 255).astype(np.uint8)
        big = np.vstack([top, floor[32:]])
        # 이음매를 부드럽게
        fade = np.linspace(0, 1, 32, dtype=np.float32)[:, None, None]
        seam = top[-32:].astype(np.float32) * (1 - fade) + floor[:32].astype(np.float32) * fade
        big[768 - 32:768] = seam.astype(np.uint8)
        sharp = cv2.addWeighted(big, 1.35, cv2.GaussianBlur(big, (0, 0), 2.0), -0.35, 0)
        cv2.imwrite('%s/%s_%02d.png' % (out, BGIDS[ch], st), sharp)
