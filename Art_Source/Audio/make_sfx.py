"""
효과음(SFX)을 코드로 직접 만들어요. 외부 샘플이 없어서 저작권 걱정이 없어요.

  python3 Art_Source/Audio/make_sfx.py
  -> Assets/Resources/Audio/SFX/*.ogg     (게임용)
  -> Art_Source/Audio/preview/sfx_all.mp3 (모든 효과음을 이름 순서대로 이어 붙인 미리듣기)

  python3 Art_Source/Audio/make_sfx.py hit crit   # 이름을 주면 그 소리만 게임 파일로 다시 써요

필요한 것: numpy, ffmpeg
"""
import os
import subprocess
import sys
import wave
import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_GAME = os.path.join(ROOT, "Assets", "Resources", "Audio", "SFX")
OUT_PREVIEW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "preview")
rng = np.random.default_rng(11)


def T(sec):
    return np.arange(int(sec * SR)) / SR


def noise(sec):
    return rng.standard_normal(int(sec * SR))


def hp(x, times=1):
    """아주 단순한 고음 통과 (차분)"""
    for _ in range(times):
        x = x - np.concatenate([[0], x[:-1]])
    return x


def lp(x, k):
    """이동 평균 저음 통과 (k 가 클수록 둔해요)"""
    return np.convolve(x, np.ones(k) / k, mode="same")


def sweep(f0, f1, sec, curve=1.0, shape="sin"):
    t = T(sec)
    f = f0 + (f1 - f0) * (t / sec) ** curve
    ph = np.cumsum(2 * np.pi * f / SR)
    if shape == "sin":
        return np.sin(ph)
    if shape == "tri":
        return 2 / np.pi * np.arcsin(np.sin(ph))
    if shape == "sq":
        return sum(np.sin(k * ph) / k for k in (1, 3, 5, 7))
    raise ValueError(shape)


def tone(f, sec, harmonics=((1, 1),), decay=8.0):
    t = T(sec)
    y = sum(a * np.sin(2 * np.pi * f * k * t) for k, a in harmonics)
    return y * np.exp(-t * decay)


def attack(x, ms=3):
    n = int(SR * ms / 1000)
    x = x.copy()
    x[:n] *= np.linspace(0, 1, n)
    return x


def mix(*parts):
    """(신호, 시작 초, 크기)"""
    end = max(int(s * SR) + len(sig) for sig, s, g in parts)
    out = np.zeros(end)
    for sig, s, g in parts:
        i = int(s * SR)
        out[i:i + len(sig)] += sig * g
    return out


def tail_fade(x, ms=15):
    n = min(len(x), int(SR * ms / 1000))
    x = x.copy()
    x[-n:] *= np.linspace(1, 0, n)
    return x


def chime(freqs, step=0.05, decay=6.0, length=0.6):
    return mix(*[(attack(tone(f, length, ((1, 1), (2, 0.3), (3, 0.12)), decay), 2), i * step, 1.0)
                 for i, f in enumerate(freqs)])


# ---------- 녹음 소리 + 필터 (평타·치명타용) ----------
# 평타·치명타는 Kenney "Impact Sounds"(CC0, 저작권 없음)의 실제 녹음 타격음에 낮은 쿵 소리를 겹쳐 만들어요.
# 쓰는 원본만 Art_Source/Audio/kenney 에 넣어 뒀어요 (출처: https://kenney.nl/assets/impact-sounds).
KENNEY = os.path.join(os.path.dirname(os.path.abspath(__file__)), "kenney")


def load(name):
    """kenney 폴더의 ogg 를 모노 float 로 읽어요 (앞쪽 무음은 잘라요)"""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(KENNEY, name + ".ogg"),
                          "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, dtype=np.float32).astype(np.float64)
    i = int(np.argmax(np.abs(x) > 0.02 * np.max(np.abs(x))))
    return x[max(0, i - 40):] / np.max(np.abs(x))


def biquad(x, kind, f, q=0.707, gain_db=0.0):
    """RBJ 2차 필터 (lowpass / highpass / bandpass / lowshelf / highshelf / peak)"""
    w = 2 * np.pi * f / SR
    cw, sw = np.cos(w), np.sin(w)
    al = sw / (2 * q)
    A = 10 ** (gain_db / 40)
    if kind == "lowpass":
        b = [(1 - cw) / 2, 1 - cw, (1 - cw) / 2]; a = [1 + al, -2 * cw, 1 - al]
    elif kind == "highpass":
        b = [(1 + cw) / 2, -(1 + cw), (1 + cw) / 2]; a = [1 + al, -2 * cw, 1 - al]
    elif kind == "bandpass":
        b = [al, 0, -al]; a = [1 + al, -2 * cw, 1 - al]
    elif kind == "peak":
        b = [1 + al * A, -2 * cw, 1 - al * A]; a = [1 + al / A, -2 * cw, 1 - al / A]
    elif kind in ("lowshelf", "highshelf"):
        sq = 2 * np.sqrt(A) * al
        s = 1 if kind == "lowshelf" else -1
        b = [A * ((A + 1) - s * (A - 1) * cw + sq), s * 2 * A * ((A - 1) - s * (A + 1) * cw), A * ((A + 1) - s * (A - 1) * cw - sq)]
        a = [(A + 1) + s * (A - 1) * cw + sq, -s * 2 * ((A - 1) + s * (A + 1) * cw), (A + 1) + s * (A - 1) * cw - sq]
    else:
        raise ValueError(kind)
    b = [v / a[0] for v in b]; a1, a2 = a[1] / a[0], a[2] / a[0]
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for n, v in enumerate(x):
        o = b[0] * v + b[1] * x1 + b[2] * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, v, y1, o
        y[n] = o
    return y


def sweep_band(x, f0, f1, q=1.2, block=256):
    """대역 통과 주파수를 f0 → f1 로 옮기며 걸러요 (휙 하는 바람 소리)"""
    out = np.zeros_like(x)
    n = len(x)
    for i in range(0, n, block):
        f = f0 * (f1 / f0) ** (i / n)
        seg = x[max(0, i - 512):i + block]
        out[i:i + block] = biquad(seg, "bandpass", f, q)[-len(x[i:i + block]):]
    return out


def room(x, ms=(23, 37, 53, 71), g=0.18, decay=0.55):
    """아주 짧은 방 울림 (소리가 얇게 들리지 않게)"""
    out = np.concatenate([x, np.zeros(int(SR * 0.12))])
    for k, d in enumerate(ms):
        i = int(SR * d / 1000)
        tail = lp(x, 6) * g * decay ** k
        out[i:i + len(x)] += tail
    return out


def soft_clip(x, drive=1.5):
    return np.tanh(x * drive) / np.tanh(drive)


def thump(f0, f1, sec, decay):
    """낮게 떨어지는 쿵 (사인파)"""
    return attack(sweep(f0, f1, sec, curve=0.4) * np.exp(-T(sec) * decay), 2)


# ---------- 평타 ----------

def sfx_slash():
    """칼 휘두르기: 낮고 굵은 바람 소리 '훅' (고음 잡음 대신 대역을 좁혀 둔탁하게)"""
    sec = 0.2
    t = T(sec)
    n = sweep_band(noise(sec), 1800, 600, q=1.4)
    env = np.sin(np.pi * np.clip(t / sec, 0, 1)) ** 1.5
    return biquad(n * env, "lowpass", 3000)


def sfx_bow():
    """활 쏘기: 낮은 줄 '퉁' + 짧은 화살 바람"""
    twang = attack(sweep(260, 200, 0.2, shape="tri") * np.exp(-T(0.2) * 20), 1)
    twang = biquad(twang, "lowpass", 1800)
    whoosh = sweep_band(noise(0.13), 1600, 700, q=1.5) * np.sin(np.pi * T(0.13) / 0.13)
    return mix((twang, 0, 0.9), (whoosh, 0.015, 0.8))


def sfx_magic():
    """마법탄: 낮게 웅 하고 나가는 '부웅' (날카로운 반짝임 빼고)"""
    body = sweep(330, 660, 0.22, curve=0.7, shape="tri") * np.exp(-T(0.22) * 9)
    air = sweep_band(noise(0.22), 500, 1400, q=2.0) * np.exp(-T(0.22) * 8)
    shimmer = chime([880, 1109], step=0.03, decay=16, length=0.22)
    out = mix((attack(body, 4), 0, 0.6), (air, 0, 0.5), (shimmer, 0.02, 0.12))
    return biquad(out, "lowpass", 3200)


def sfx_heal_cast():
    """회복 쏘기: 부드럽게 올라가는 '뾰롱'"""
    return chime([784, 988, 1175], step=0.045, decay=10, length=0.35) * 0.7


def fit(x, sec, fade_ms=60):
    """길이를 sec 로 자르고 끝을 부드럽게 줄여요"""
    x = x[:int(SR * sec)].copy()
    n = min(len(x), int(SR * fade_ms / 1000))
    x[-n:] *= np.linspace(1, 0, n) ** 2
    return x


def sfx_hit():
    """평타 맞음: 녹음한 주먹 타격 '퍽' + 중저음 몸통.
    폰 스피커는 200Hz 아래를 거의 못 내서, 몸통을 250~800Hz 에 두고 4kHz 위 쇳소리는 깎아요."""
    punch = load("impact_punch_medium_000")
    punch = biquad(punch, "highpass", 90)
    punch = biquad(punch, "peak", 650, q=0.9, gain_db=4)
    punch = biquad(punch, "highshelf", 3500, gain_db=-10)
    body = biquad(attack(sweep(320, 160, 0.1, curve=0.5, shape="tri") * np.exp(-T(0.1) * 32), 2), "lowpass", 1500)
    snap = biquad(noise(0.03), "bandpass", 1600, q=1.2) * np.exp(-T(0.03) * 150)
    x = mix((punch, 0, 1.0), (body, 0, 0.35), (snap, 0, 0.9))
    return fit(soft_clip(room(x, g=0.1), 1.3), 0.3)


def sfx_crit():
    """치명타: 무거운 타격 '콰앙' + 짧은 쇳소리. 높은 '챙' 차임 대신 중음(0.6~1.5kHz) 금속 울림."""
    punch = load("impact_punch_heavy_002")
    soft = load("impact_soft_heavy_002")
    metal = biquad(load("impact_metal_heavy_001"), "lowpass", 2400)
    metal = biquad(metal, "peak", 1000, q=1.0, gain_db=4)
    body = biquad(attack(sweep(260, 110, 0.22, curve=0.5, shape="tri") * np.exp(-T(0.22) * 14), 2), "lowpass", 1600)
    x = mix((punch, 0, 1.0), (soft, 0, 0.45), (body, 0, 0.45), (metal, 0.006, 0.8))
    x = biquad(x, "highpass", 70)
    x = biquad(x, "peak", 500, q=0.8, gain_db=3)
    x = biquad(x, "highshelf", 4000, gain_db=-8)
    return fit(soft_clip(room(x, g=0.2), drive=1.8), 0.5, 120)


def sfx_hurt():
    """영웅이 맞았을 때: 작고 둔한 툭"""
    body = attack(sweep(180, 110, 0.1) * np.exp(-T(0.1) * 30), 1)
    return mix((body, 0, 0.8), (lp(noise(0.04), 4) * np.exp(-T(0.04) * 60), 0, 0.4))


def sfx_heal():
    """회복받음: 반짝 반짝"""
    return chime([1319, 1760], step=0.06, decay=12, length=0.3) * 0.6


def sfx_monster_die():
    """몬스터 사라짐: 뽁 + 코인 띵"""
    pop = attack(sweep(300, 900, 0.08, shape="tri") * np.exp(-T(0.08) * 25), 1)
    coin = chime([1976, 2637], step=0.07, decay=10, length=0.3)
    return mix((pop, 0, 0.7), (coin, 0.05, 0.35))


# ---------- 스킬 (8개, 모두 다른 소리) ----------

def skill_knight_1():
    """방패 강타: 쇠붙이 '쾅-챙'"""
    thud = attack(sweep(140, 55, 0.3, curve=0.5) * np.exp(-T(0.3) * 10), 1)
    t = T(0.6)
    metal = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((523, 1), (1187, 0.6), (1830, 0.4), (2650, 0.25)))
    metal *= np.exp(-t * 7)
    crack = lp(hp(noise(0.08)), 2) * np.exp(-T(0.08) * 40)
    return mix((thud, 0, 1.0), (attack(metal, 1), 0, 0.35), (crack, 0, 0.5))


def skill_knight_2():
    """도발: 낮고 굵은 뿔나팔 '뿌우-'"""
    sec = 0.6
    t = T(sec)
    f = 110 * (1 + 0.03 * np.sin(2 * np.pi * 6 * t))
    ph = np.cumsum(2 * np.pi * f / SR)
    horn = sum(np.sin(k * ph) / k ** 0.8 for k in range(1, 10))
    env = np.minimum(1, t / 0.06) * np.exp(-np.maximum(t - 0.35, 0) * 10)
    stomp = attack(sweep(100, 45, 0.25) * np.exp(-T(0.25) * 12), 1)
    return mix((horn * env, 0, 0.3), (stomp, 0, 0.9))


def skill_mage_1():
    """파이어볼: 불 붙는 '화르르' + 펑"""
    whoosh_t = T(0.35)
    roar = lp(noise(0.35), 6) * np.sin(np.pi * whoosh_t / 0.35) * (1 + 0.5 * np.sin(2 * np.pi * 30 * whoosh_t))
    boom = attack(sweep(120, 40, 0.5, curve=0.4) * np.exp(-T(0.5) * 7), 1)
    crackle = lp(hp(noise(0.4)), 2) * np.exp(-T(0.4) * 9) * (rng.random(int(0.4 * SR)) > 0.97)
    return mix((roar, 0, 0.9), (boom, 0.28, 1.0), (crackle * 3, 0.3, 0.6))


def skill_mage_2():
    """순간이동: 위로 휘익 올라가는 '슈웅-뿅'"""
    up = sweep(300, 2400, 0.3, curve=2.0, shape="tri")
    up = up * np.sin(np.pi * T(0.3) / 0.3) * (0.6 + 0.4 * np.sin(2 * np.pi * 25 * T(0.3)))
    pop = chime([2349, 3136], step=0.03, decay=14, length=0.3)
    return mix((up, 0, 0.55), (pop, 0.28, 0.4))


def skill_priest_1():
    """성스러운 치유: 천사 화음 '아-' + 하프"""
    sec = 0.9
    t = T(sec)
    pad = np.zeros_like(t)
    for f in (523.25, 659.25, 783.99, 1046.5):
        for det in (-3, 3):
            ff = f * 2 ** (det / 1200)
            pad += np.sin(2 * np.pi * ff * t) + 0.25 * np.sin(4 * np.pi * ff * t)
    pad *= np.minimum(1, t / 0.12) * np.exp(-np.maximum(t - 0.3, 0) * 5)
    harp = chime([1046.5, 1318.5, 1568, 2093], step=0.06, decay=6, length=0.6)
    return mix((pad, 0, 0.08), (harp, 0.05, 0.5))


def skill_priest_2():
    """보호막: 유리 방울 '우웅-띵'"""
    sec = 0.6
    t = T(sec)
    hum = np.sin(2 * np.pi * 220 * t + 2 * np.sin(2 * np.pi * 7 * t)) * np.minimum(1, t / 0.05) * np.exp(-t * 4)
    glass = tone(1480, 0.8, ((1, 1), (2.76, 0.5), (5.4, 0.2)), decay=5)
    return mix((hum, 0, 0.45), (attack(glass, 1), 0.08, 0.45))


def skill_archer_1():
    """더블 샷: 팅-팅 두 번"""
    a = sfx_bow()
    b = mix((attack(sweep(392, 300, 0.2, shape="tri") * np.exp(-T(0.2) * 18), 1), 0, 0.9),
            (lp(hp(noise(0.12)), 2) * np.sin(np.pi * T(0.12) / 0.12) * 0.35, 0.02, 1))
    return mix((a, 0, 1.0), (b, 0.11, 1.0))


def skill_archer_2():
    """매의 눈: 매 울음 '삐이-' + 조준 '띵'"""
    sec = 0.45
    t = T(sec)
    f = 2200 + 500 * np.sin(np.pi * t / sec) - 600 * (t / sec) ** 2
    ph = np.cumsum(2 * np.pi * f / SR)
    cry = (np.sin(ph) + 0.2 * np.sin(2 * ph)) * np.sin(np.pi * t / sec) ** 0.7 * (0.8 + 0.2 * np.sin(2 * np.pi * 18 * t))
    lock = attack(tone(2637, 0.25, ((1, 1), (2, 0.2)), decay=20), 1)
    return mix((cry, 0, 0.3), (lock, 0.38, 0.5))


SOUNDS = {
    "slash": sfx_slash, "bow": sfx_bow, "magic": sfx_magic, "heal_cast": sfx_heal_cast,
    "hit": sfx_hit, "crit": sfx_crit, "hurt": sfx_hurt, "heal": sfx_heal, "monster_die": sfx_monster_die,
    "knight_skill1": skill_knight_1, "knight_skill2": skill_knight_2,
    "mage_skill1": skill_mage_1, "mage_skill2": skill_mage_2,
    "priest_skill1": skill_priest_1, "priest_skill2": skill_priest_2,
    "archer_skill1": skill_archer_1, "archer_skill2": skill_archer_2,
}


def write_wav(path, x, channels=1):
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(channels)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


if __name__ == "__main__":
    os.makedirs(OUT_GAME, exist_ok=True)
    os.makedirs(OUT_PREVIEW, exist_ok=True)
    preview = []
    for name, fn in SOUNDS.items():
        x = tail_fade(fn())
        x = x / np.max(np.abs(x)) * 0.85  # 모두 같은 최대 크기로 (게임에서 따로 크기 조절)
        preview += [x, np.zeros(int(0.45 * SR))]
        if len(sys.argv) > 1 and name not in sys.argv[1:]:
            continue
        tmp = os.path.join(OUT_PREVIEW, "_" + name + ".wav")
        write_wav(tmp, x)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-c:a", "libvorbis", "-q:a", "6",
                        os.path.join(OUT_GAME, name + ".ogg")], check=True)
        os.remove(tmp)
        print(name, "%.2f초" % (len(x) / SR))
    tmp = os.path.join(OUT_PREVIEW, "_sfx_all.wav")
    write_wav(tmp, np.concatenate(preview))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-c:a", "libmp3lame", "-b:a", "160k",
                    os.path.join(OUT_PREVIEW, "sfx_all.mp3")], check=True)
    os.remove(tmp)
