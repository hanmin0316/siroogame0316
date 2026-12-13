import sys, numpy as np
from PIL import Image
src, outdir, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
im = np.array(Image.open(src).convert('RGB')).astype(np.float32)
H, W, _ = im.shape
A = np.array([250,243,224],np.float32); B = np.array([183,225,215],np.float32)
d = B - A
t = np.clip(((im - A) @ d) / (d @ d), 0, 1)
proj = A + t[..., None] * d
dist = np.sqrt(((im - proj) ** 2).sum(-1))

def dilate(m):
    r = m.copy()
    r[1:] |= m[:-1]; r[:-1] |= m[1:]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]
    return r

def fill(mask, seed):
    reach = seed & mask
    while True:
        n = dilate(reach) & mask
        if n.sum() == reach.sum(): return n
        reach = n

cs = W // 4
# 왼쪽을 보는 의상은 좌우 반전해서 모든 영웅이 오른쪽(몬스터 쪽)을 보게 해요
FLIP = {'knight': {3, 8, 9}, 'priest': {4, 12}}.get(prefix, set())
CANVAS_W, CANVAS_H, FEET, MAXH = 256, 512, 454, 345
idx = 0
for r in range(4):
    for c in range(4):
        idx += 1
        sl = (slice(r*cs, (r+1)*cs), slice(c*cs, (c+1)*cs))
        dd = dist[sl]; rgb = im[sl]
        mask = dd < 30
        seed = np.zeros_like(mask); seed[0, :] = seed[-1, :] = seed[:, 0] = seed[:, -1] = True
        bg = fill(mask, seed)
        # 닫힌 배경 조각 (팔과 무기 사이 등): 배경색과 거의 같은 평평한 영역
        flat = (dd < 9) & ~bg & (t[sl] > 0.6)  # 민트 줄무늬만 (흰 옷·수염은 크림색과 비슷해서 건드리지 않음)
        # 큰 덩어리만: 3번 침식해도 남는 부분에서 다시 채우기
        core = flat.copy()
        for _ in range(3):
            core = core & ~dilate(~core)
        bg |= fill(flat, core)
        # 테두리 번짐 정리
        for _ in range(2):
            bg |= dilate(bg) & (dd < 55)
        alpha = np.where(bg, 0, 255).astype(np.uint8)
        # 작은 떠다니는 점 제거는 생략 (반짝이 효과 유지)
        ys, xs = np.where(alpha > 0)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        rgba = np.dstack([rgb.astype(np.uint8), alpha])[y0:y1, x0:x1]
        tile = Image.fromarray(rgba, 'RGBA')
        if idx in FLIP:
            tile = tile.transpose(Image.FLIP_LEFT_RIGHT)
        w, h = tile.size
        s = min(1.45, (CANVAS_W - 6) / w, MAXH / h)
        tile = tile.convert('RGBa').resize((max(1, round(w*s)), max(1, round(h*s))), Image.LANCZOS).convert('RGBA')
        canvas = Image.new('RGBA', (CANVAS_W, CANVAS_H), (0, 0, 0, 0))
        tw, th = tile.size
        canvas.paste(tile, ((CANVAS_W - tw)//2, FEET - th), tile)
        canvas.save('%s/%s_%02d.png' % (outdir, prefix, idx))
print('ok', prefix)
