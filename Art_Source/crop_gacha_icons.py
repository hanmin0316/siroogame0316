"""
소환(가챠) 아이콘 자르기: Art_Source/gacha_class_sheet.png (직업별 장비 & 스킬 시트)에서
직업 4개 x (장비 23칸 + 스킬 14칸) = 148개 아이콘을 잘라 128x128 PNG 로 저장해요.

    python3 Art_Source/crop_gacha_icons.py Art_Source/gacha_class_sheet.png Assets/Resources/Art/Icons/Gacha

파일 이름: {영웅id}_eq_{등급}{번호}.png / {영웅id}_sk_{등급}{번호}.png
  등급 0 하급, 1 중급, 2 상급, 3 최상급, 4 신화 / 번호는 시트에서 왼쪽부터 0, 1, 2 …
  (예: knight_eq_40.png = 기사 신화 장비 첫 번째)
시트(1344x756) 기준 칸 위치는 아래 숫자예요. 다른 크기의 시트를 쓰면 이 숫자를 맞춰 주세요.
"""
import os
import sys

from PIL import Image, ImageFilter

PITCH_X, PITCH_Y, SIZE = 45.3, 44.3, 39
QUADS = {"knight": (0, 0), "mage": (645, 0), "archer": (0, 329), "priest": (645, 329)}
COUNTS = {"eq": [5, 5, 5, 5, 3], "sk": [3, 3, 3, 3, 2]}
ORIGIN = {"eq": (154, 175), "sk": (507, 175)}
OUT_SIZE = 128
INSET = 1  # 테두리 바깥 배경이 끼지 않게 살짝 안쪽만


def main(src, out_dir):
    sheet = Image.open(src).convert("RGB")
    os.makedirs(out_dir, exist_ok=True)
    n = 0
    for hero, (dx, dy) in QUADS.items():
        for kind, counts in COUNTS.items():
            ox, oy = ORIGIN[kind]
            for grade, count in enumerate(counts):
                for i in range(count):
                    x = round(ox + dx + i * PITCH_X) + INSET
                    y = round(oy + dy + grade * PITCH_Y) + INSET
                    s = SIZE - INSET * 2
                    icon = sheet.crop((x, y, x + s, y + s)).resize((OUT_SIZE, OUT_SIZE), Image.LANCZOS)
                    icon = icon.filter(ImageFilter.UnsharpMask(radius=1.5, percent=60, threshold=2))
                    icon.save(os.path.join(out_dir, f"{hero}_{kind}_{grade}{i}.png"), optimize=True)
                    n += 1
    print(f"{n}개 아이콘을 저장했어요 → {out_dir}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
