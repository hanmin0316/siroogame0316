import cv2, numpy as np, sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
# 유저가 그린 챕터 배경(ch01~ch10.jpg)을 게임 배경 크기(21.1 x 15.2)로 맞춰요.
# 그림의 바닥 윗선(F)을 캐릭터 발밑(YF)에 두고, 모자라는 아래쪽은 바닥 띠를 뒤집어 이어 붙여요.
# world canvas: x -10.55..10.55, y -7.6..7.6 ; sprite stretched to this rect
CW, CH = 21.1, 15.2
PPU = 100
F = {1:.30, 2:.25, 3:.21, 4:.22, 5:.28, 6:.28, 7:.32, 8:.22, 9:.25, 10:.26}
B = {1:.11, 2:.08, 3:.08, 4:.085, 5:.07, 8:.08, 9:.11, 10:.12}
YF = 1.2      # 바닥 윗선이 올 높이 (뒷줄 발 y 0.4 보다 조금 위)
HS = 13.5     # 그림 세로 크기 (월드)
def load(ch):
    im = cv2.imread(os.path.join(HERE, 'ch%02d.jpg' % ch))
    m = np.zeros(im.shape[:2], np.uint8); cv2.circle(m, (2216, 1632), 34, 255, -1)
    return cv2.inpaint(im, m, 6, cv2.INPAINT_TELEA)
def compose(ch, hs=HS, yf=YF):
    src = load(ch)
    f = F[ch]
    W, H = int(CW * PPU), int(CH * PPU)
    ih = int(hs * PPU); iw = int(ih * src.shape[1] / src.shape[0])
    img = cv2.resize(src, (iw, ih), interpolation=cv2.INTER_AREA)
    # image placement: floor-top fraction f at world yf
    top_world = yf + (1 - f) * hs
    ty = int((CH / 2 - top_world) * PPU)          # canvas row of image top
    tx = (W - iw) // 2
    # build a tall strip: image + downward extension (mirrored floor, slightly stretched, repeated)
    b = int(B.get(ch, 0) * ih)
    if b: img = img[:ih - b]; ih -= b
    floor_h = int(min(f - B.get(ch, 0), 0.09) * hs * PPU)
    fl = img[ih - floor_h:]
    ext = []
    need = H - (ty + ih) + 10
    cur = fl; flip = True; scale = 1.25
    tot = 0
    while tot < need:
        piece = cv2.flip(cur, 0) if flip else cur
        piece = cv2.resize(piece, (iw, int(piece.shape[0] * scale)), interpolation=cv2.INTER_CUBIC)
        ext.append(piece); tot += piece.shape[0]; flip = not flip; cur = cv2.flip(piece, 0) if not flip else piece
    tall = np.vstack([img] + ext) if ext else img
    # crop vertically to canvas
    y0 = -ty
    if y0 < 0:
        pad = np.repeat(tall[:1], -y0, 0); tall = np.vstack([pad, tall]); y0 = 0
    tall = tall[y0:y0 + H]
    # sides: mirror
    if tx > 0:
        left = cv2.flip(tall[:, :tx], 1); right = cv2.flip(tall[:, -(W - iw - tx):], 1)
        out = np.hstack([left, tall, right])
    else:
        out = tall[:, -tx:-tx + W]
    out = out[:, :W].astype(np.float32)
    # darken below image bottom gradually + soften seams with blur blend
    ib = ty + ih
    yy = np.arange(H)[:, None, None].astype(np.float32)
    dark = np.clip(1 - (yy - ib) / (H - ib + 1) * 0.35, 0.65, 1)
    out *= dark
    # seam feather: blur band around image bottom row and side seams
    o8 = out.clip(0, 255).astype(np.uint8)
    bl = cv2.GaussianBlur(o8, (0, 0), 6)
    m = np.zeros((H, W), np.float32)
    if 0 < ib < H: m[max(0, ib - 14):ib + 14] = 1
    for sx in (tx, tx + iw):
        if 0 < sx < W: m[:, max(0, sx - 10):sx + 10] = 1
    m = cv2.GaussianBlur(m, (0, 0), 5)[:, :, None]
    o8 = (o8 * (1 - m) + bl * m).astype(np.uint8)
    return o8, dict(tx=tx, ty=ty, ib=ib)
if __name__ == '__main__':
    for ch in range(1, 11):
        o, info = compose(ch)
        ids = {1: "field", 2: "ch02_moss_valley", 3: "ch03_underground_lake", 4: "ch04_steam_factory", 5: "ch05_desert",
               6: "ch06_snowfield", 7: "ch07_volcano", 8: "ch08_graveyard", 9: "ch09_cloud_kingdom", 10: "ch10_demon_castle"}
        o = cv2.resize(o, (2048, 2048), interpolation=cv2.INTER_AREA)
        cv2.imwrite(os.path.join(HERE, '../../../Assets/Resources/Art/Background/%s.jpg' % ids[ch]), o, [cv2.IMWRITE_JPEG_QUALITY, 88]); print(ch, info)
