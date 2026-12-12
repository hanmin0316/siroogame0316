import cv2, numpy as np, json, sys
from PIL import Image, ImageDraw, ImageFont
im = cv2.imread('bestiary.png')
lab = cv2.cvtColor(im, cv2.COLOR_BGR2LAB).astype(np.int32)
boxes = {int(k): v for k, v in json.load(open('boxes.json')).items()}
for k in boxes:
    for b in boxes[k]: b[3] -= 6
B6 = [(598,457),(656,452),(724,788),(789,832),(834,893),(894,964),(964,1033),(1043,1101)]
boxes[6] = [[a, 438, b, 510] for a, b in [(598,650),(656,722),(724,789),(789,833),(833,894),(894,964),(964,1034),(1043,1101)]]
b9 = boxes[9]
i = [j for j, b in enumerate(b9) if b[0] == 296][0]
b9[i:i+1] = [[296, 727, 358, 801], [358, 727, 428, 801]]
IDS = {
 1: ["slime","bat","goblin","mushroom","scarecrow_knight","ogre"],
 2: ["firefly_sprite","acorn_squirrel","gray_wolf","thorn_vine","alpha_wolf","swamp_witch","elder_treant"],
 3: ["glow_slime","echo_bat","shell_crab","rock_mole","stone_golem","droplet_queen","lake_wyrm"],
 4: ["wrench_goblin","rust_beetle","crate_mimic","lantern_ghost","bomb_goblin","steam_troll","drill_mole","clockwork_giant"],
 5: ["sand_scorpion","cactus_man","dust_devil","mummy","desert_bandit","sphinx","pharaoh"],
 6: ["snow_slime","ice_bat","frost_wolf","penguin_soldier","yeti","ice_golem","frost_knight","ice_queen"],
 7: ["magma_slime","fire_lizard","spark_sprite","obsidian_beetle","lava_golem","fire_giant","fire_dragon"],
 8: ["little_ghost","skeleton","zombie","curse_crow","banshee","death_knight","lich"],
 9: ["cloud_puff","harpy","wind_fairy","sky_turtle","griffin","thunder_golem","storm_spirit","sky_dragon"],
 10: ["imp","hell_hound","gargoyle","dark_mage","vampire_count","shadow_knight","demon_king"],
}
def cut(x0, y0, x1, y1, pad=4, T=26):
    x0, y0, x1, y1 = x0 - pad, y0 - pad, x1 + pad, y1 + 2
    reg = lab[y0:y1, x0:x1]
    h, w = reg.shape[:2]
    edge = np.concatenate([reg[0], reg[-1], reg[:, 0], reg[:, -1]])
    ref = np.median(edge, axis=0)
    d = np.sqrt(((reg - ref) ** 2).sum(axis=2))
    low = (d < T).astype(np.uint8)
    # flood background from border through low-distance pixels
    n, cc = cv2.connectedComponents(low, connectivity=4)
    border = set(np.unique(np.concatenate([cc[0], cc[-1], cc[:, 0], cc[:, -1]])))
    bg = np.isin(cc, [l for l in border if l != 0 or low[0,0]]) & (low == 1)
    fg = (~bg).astype(np.uint8)
    # keep big components only
    n, cc, st, _ = cv2.connectedComponentsWithStats(fg, connectivity=8)
    keep = np.zeros_like(fg)
    big = st[1:, cv2.CC_STAT_AREA].max() if n > 1 else 0
    for l in range(1, n):
        if st[l, cv2.CC_STAT_AREA] >= max(30, big * 0.04): keep[cc == l] = 1
    keep = cv2.erode(keep, np.ones((2, 2), np.uint8))
    a = cv2.GaussianBlur((keep * 255).astype(np.uint8), (3, 3), 0)
    rgba = cv2.cvtColor(im[y0:y1, x0:x1], cv2.COLOR_BGR2RGBA)
    rgba[:, :, 3] = a
    return Image.fromarray(rgba)
def to_canvas(spr, flip):
    bb = spr.getbbox(); spr = spr.crop(bb)
    if flip: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
    s = min(232 / spr.width, 232 / spr.height)
    spr = spr.resize((max(1, round(spr.width * s)), max(1, round(spr.height * s))), Image.LANCZOS)
    c = Image.new('RGBA', (256, 256), (0, 0, 0, 0))
    c.alpha_composite(spr, ((256 - spr.width) // 2, (256 - spr.height) // 2))
    return c
if __name__ == '__main__':
    flips = set(json.load(open('flips.json'))) if len(sys.argv) > 1 else set()
    outdir = sys.argv[1] if len(sys.argv) > 1 else None
    tiles = []
    for ch, ids in IDS.items():
        assert len(ids) == len(boxes[ch]), (ch, len(boxes[ch]))
        for mid, b in zip(ids, boxes[ch]):
            c = to_canvas(cut(*b), mid in flips)
            tiles.append((mid, c))
            if outdir: c.save(f'{outdir}/{mid}.png')
    cols = 10; cs = 128
    sheet = Image.new('RGB', (cols * cs, ((len(tiles) + cols - 1) // cols) * (cs + 14)), (70, 90, 70))
    d = ImageDraw.Draw(sheet)
    for i, (mid, c) in enumerate(tiles):
        x, y = (i % cols) * cs, (i // cols) * (cs + 14)
        sheet.paste(c.resize((cs, cs)), (x, y), c.resize((cs, cs)))
        d.text((x + 2, y + cs), mid, fill=(255, 255, 255))
    sheet.save('contact.png')
