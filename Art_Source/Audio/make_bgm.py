"""
배경음악(BGM) 3곡을 코드로 직접 만들어요. 외부 샘플을 쓰지 않아서 저작권 걱정이 없어요.

  python3 Art_Source/Audio/make_bgm.py
  -> Assets/Resources/Audio/BGM/{hunt,dungeon,raid}.ogg  (게임용, 끊김 없이 반복)
  -> Art_Source/Audio/preview/*.mp3                       (미리듣기용, 2바퀴)

필요한 것: numpy, ffmpeg (libvorbis, libmp3lame)
"""
import os
import subprocess
import sys
import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_GAME = os.path.join(ROOT, "Assets", "Resources", "Audio", "BGM")
OUT_PREVIEW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "preview")

NOTE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):
    """'C#5', 'Bb4' -> MIDI 번호"""
    n = NOTE[name[0]]
    i = 1
    while name[i] in "#b":
        n += 1 if name[i] == "#" else -1
        i += 1
    return n + 12 * (int(name[i:]) + 1)


def freq(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


def parse(seq):
    """'E5/1 G5/.5 r/1' -> [(midi or None, beats), ...]"""
    out = []
    for tok in seq.split():
        n, d = tok.split("/")
        out.append((None if n == "r" else midi(n), float(d)))
    return out


# ---------- 소리 (악기) ----------

def env_adsr(n, a, d, s, r, sustain_len):
    a, d, r = int(a * SR), int(d * SR), int(r * SR)
    hold = max(0, sustain_len - a - d)
    e = np.concatenate([
        np.linspace(0, 1, max(a, 1), endpoint=False),
        np.linspace(1, s, max(d, 1), endpoint=False),
        np.full(hold, s),
        np.linspace(s, 0, max(r, 1)),
    ])
    if len(e) < n:
        e = np.pad(e, (0, n - len(e)))
    return e[:n]


def additive(f, t, harmonics):
    y = np.zeros_like(t)
    for k, amp in harmonics:
        if f * k < SR / 2 - 500:
            y += amp * np.sin(2 * np.pi * f * k * t)
    return y


def inst_lead(f, dur):
    """귀여운 사각파 계열 멜로디 (비브라토 약간)"""
    n = int((dur + 0.25) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.15) * 4, 0, 1)
    ph = np.cumsum(2 * np.pi * f * vib / SR)
    y = sum((1.0 / k) * np.sin(k * ph) for k in (1, 3, 5, 7, 9) if f * k < 15000)
    y += 0.25 * np.sin(2 * ph)
    return 0.32 * y * env_adsr(n, 0.01, 0.12, 0.65, 0.18, int(dur * SR * 0.9))


def inst_bell(f, dur):
    """반짝이는 종소리 (아르페지오)"""
    n = int(1.2 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 9) \
        + 0.2 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * 14)
    return 0.22 * y * np.exp(-t * 5.5) * np.minimum(1, t * 400)


def inst_marimba(f, dur):
    n = int(1.0 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(2 * np.pi * f * 4.0 * t) * np.exp(-t * 30) \
        + 0.15 * np.sin(2 * np.pi * f * 10 * t) * np.exp(-t * 60)
    return 0.4 * y * np.exp(-t * 4.5) * np.minimum(1, t * 600)


def inst_flute(f, dur):
    """부드러운 피리 (던전 멜로디)"""
    n = int((dur + 0.3) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2 * np.pi * 5 * t) * np.clip((t - 0.2) * 3, 0, 1)
    ph = np.cumsum(2 * np.pi * f * vib / SR)
    y = np.sin(ph) + 0.3 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)
    rng = np.random.default_rng(int(f))
    breath = rng.standard_normal(n) * 0.02
    return 0.36 * (y + breath) * env_adsr(n, 0.05, 0.1, 0.8, 0.25, int(dur * SR * 0.95))


def inst_brass(f, dur):
    """레이드용 굵은 금관 리드"""
    n = int((dur + 0.25) * SR)
    t = np.arange(n) / SR
    vib = 1 + 0.006 * np.sin(2 * np.pi * 6 * t) * np.clip((t - 0.2) * 3, 0, 1)
    ph = np.cumsum(2 * np.pi * f * vib / SR)
    bright = np.clip(t * 12, 0.3, 1.0)
    y = np.zeros(n)
    for k in range(1, 12):
        if f * k > 14000:
            break
        y += (1.0 / k) * np.sin(k * ph) * (bright if k > 3 else 1)
    return 0.26 * y * env_adsr(n, 0.03, 0.15, 0.75, 0.2, int(dur * SR * 0.92))


def inst_pad(f, dur, bright=4):
    n = int((dur + 0.6) * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for det in (-0.12, 0.0, 0.12):
        ff = f * 2 ** (det / 12)
        y += additive(ff, t, [(k, 1.0 / k) for k in range(1, bright + 1)])
    return 0.07 * y * env_adsr(n, 0.25, 0.3, 0.8, 0.5, int(dur * SR))


def inst_bass(f, dur):
    n = int((dur + 0.08) * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + 0.45 * np.sin(4 * np.pi * f * t) * np.exp(-t * 8) \
        + 0.2 * np.sin(6 * np.pi * f * t) * np.exp(-t * 12)
    return 0.5 * y * env_adsr(n, 0.005, 0.08, 0.7, 0.06, int(dur * SR * 0.85))


def inst_pizz(f, dur):
    n = int(0.6 * SR)
    t = np.arange(n) / SR
    y = additive(f, t, [(1, 1), (2, 0.4), (3, 0.2)])
    return 0.5 * y * np.exp(-t * 9) * np.minimum(1, t * 500)


def inst_drivebass(f, dur):
    n = int((dur + 0.03) * SR)
    t = np.arange(n) / SR
    y = additive(f, t, [(k, 1.0 / k) for k in range(1, 9)])
    return 0.33 * y * env_adsr(n, 0.004, 0.06, 0.6, 0.03, int(dur * SR * 0.8))


_rng = np.random.default_rng(7)


def drum_kick(v=1.0):
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    f = 50 + 110 * np.exp(-t * 35)
    ph = np.cumsum(2 * np.pi * f / SR)
    return 0.9 * v * np.sin(ph) * np.exp(-t * 9)


def drum_snare(v=1.0):
    n = int(0.25 * SR)
    t = np.arange(n) / SR
    noise = _rng.standard_normal(n)
    noise = noise - np.concatenate([[0], noise[:-1]]) * 0.6  # 살짝 밝게
    body = np.sin(2 * np.pi * 190 * t) * np.exp(-t * 25)
    return 0.35 * v * (0.6 * noise * np.exp(-t * 18) + body)


def drum_clap(v=1.0):
    n = int(0.22 * SR)
    t = np.arange(n) / SR
    noise = _rng.standard_normal(n)
    noise = noise - np.concatenate([[0], noise[:-1]])
    e = np.exp(-t * 22) + 0.6 * np.exp(-np.maximum(t - 0.012, 0) * 40) * (t > 0.012)
    return 0.16 * v * noise * e


def drum_hat(v=1.0, open_=False):
    n = int((0.25 if open_ else 0.06) * SR)
    t = np.arange(n) / SR
    noise = _rng.standard_normal(n)
    noise = noise - np.concatenate([[0], noise[:-1]])
    noise = noise - np.concatenate([[0], noise[:-1]])
    return 0.06 * v * noise * np.exp(-t * (14 if open_ else 70))


def drum_tom(f=110, v=1.0):
    n = int(0.4 * SR)
    t = np.arange(n) / SR
    ff = f * (1 + 0.5 * np.exp(-t * 20))
    ph = np.cumsum(2 * np.pi * ff / SR)
    return 0.5 * v * np.sin(ph) * np.exp(-t * 7)


def drum_crash(v=1.0):
    n = int(1.6 * SR)
    t = np.arange(n) / SR
    noise = _rng.standard_normal(n)
    noise = noise - np.concatenate([[0], noise[:-1]])
    return 0.07 * v * noise * np.exp(-t * 2.5)


# ---------- 믹싱 ----------

class Song:
    def __init__(self, bpm, bars, beats_per_bar=4, tail=3.0):
        self.spb = 60.0 / bpm
        self.length = int(round(bars * beats_per_bar * self.spb * SR))
        self.buf = np.zeros((self.length + int(tail * SR), 2))
        self.wet = np.zeros_like(self.buf)  # 리버브로 보낼 소리

    def add(self, sig, beat, gain=1.0, pan=0.0, send=0.2):
        start = int(round(beat * self.spb * SR))
        end = min(start + len(sig), len(self.buf))
        s = sig[: end - start] * gain
        l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
        self.buf[start:end, 0] += s * l * 1.41
        self.buf[start:end, 1] += s * r * 1.41
        self.wet[start:end, 0] += s * l * send
        self.wet[start:end, 1] += s * r * send

    def melody(self, seq, inst, start=0.0, transpose=0, **kw):
        b = start
        for m, d in parse(seq):
            if m is not None:
                self.add(inst(freq(m + transpose), d * self.spb), b, **kw)
            b += d
        return b

    def render(self, reverb_mix=1.0):
        out = self.buf + reverb(self.wet) * reverb_mix
        # 끝에서 넘친 소리(잔향)를 처음으로 감아서 끊김 없는 반복
        loop = out[: self.length].copy()
        tail = out[self.length:]
        loop[: len(tail)] += tail
        # 부드러운 리미터
        peak = np.max(np.abs(loop))
        loop = np.tanh(loop / peak * 1.25) / np.tanh(1.25) * 0.89
        return loop


def _comb(x, d, g):
    y = x.copy()
    for k in range(d, len(x), d):
        y[k:k + d] += g * y[k - d:k][: len(y[k:k + d])]
    return y


def _allpass(x, d, g):
    # y[n] = -g*x[n] + x[n-d] + g*y[n-d]
    y = -g * x
    y[d:] += x[:-d]
    for k in range(d, len(x), d):
        seg = y[k:k + d]
        seg += g * y[k - d:k][: len(seg)]
    return y


def reverb(wet):
    out = np.zeros_like(wet)
    for ch, spread in ((0, 0), (1, 23)):
        x = wet[:, ch]
        y = np.zeros_like(x)
        for d in (1557, 1617, 1491, 1422):
            y += _comb(x, d + spread, 0.82)
        y *= 0.25
        for d in (225, 556, 441):
            y = _allpass(y, d + spread, 0.5)
        # 고음 살짝 깎기 (단순 이동 평균)
        y = np.convolve(y, np.ones(6) / 6, mode="same")
        out[:, ch] = y
    return out


# ---------- 곡 1: 초원 사냥 (기본 사냥 / 메인) ----------

def chord_tones(name):
    """'C', 'Am', 'G7', 'Bb', 'C#dim' 대충 -> 루트 + 3화음 (midi, 4옥타브 기준)"""
    root = name[0]
    i = 1
    while i < len(name) and name[i] in "#b":
        root += name[i]
        i += 1
    q = name[i:]
    r = midi(root + "3")
    if q.startswith("m"):
        return r, [r, r + 3, r + 7]
    return r, [r, r + 4, r + 7]


def song_hunt():
    s = Song(bpm=124, bars=16)
    chords = [("C", 4), ("G", 4), ("Am", 4), ("F", 4), ("C", 4), ("G", 4), ("F", 4), ("G", 4),
              ("Am", 4), ("F", 4), ("C", 4), ("G", 4), ("F", 4), ("G", 4), ("Em", 2), ("Am", 2), ("F", 2), ("G", 2)]
    mel = """
    E5/1 G5/.5 E5/.5 C5/1 D5/1   D5/1 B4/.5 D5/.5 G5/2
    A4/.5 C5/.5 E5/1 A5/1 G5/1   F5/1.5 E5/.5 C5/2
    E5/.5 E5/.5 G5/1 C6/1 B5/.5 A5/.5   G5/1 D5/1 B4/1 D5/1
    C5/.5 D5/.5 F5/1 A5/1 G5/.5 F5/.5   D5/3 r/1
    C6/1 B5/.5 A5/.5 E5/2   F5/.5 G5/.5 A5/1 C6/1 A5/1
    G5/1.5 E5/.5 C5/1 E5/1   D5/.5 E5/.5 D5/.5 B4/.5 G4/2
    A4/.5 C5/.5 F5/1 E5/.5 F5/.5 A5/1   G5/.5 A5/.5 B5/1 D6/1 B5/1
    C6/1 B5/1 A5/1 E5/1   F5/1 E5/1 D5/1 G4/1
    """
    s.melody(mel, inst_lead, gain=0.85, pan=0.0, send=0.25)
    # 멜로디 한 옥타브 아래로 살짝 겹치기 (두께)
    s.melody(mel, inst_bell, transpose=-12, gain=0.35, pan=0.3, send=0.3)

    b = 0.0
    for name, beats in chords:
        r, tones = chord_tones(name)
        s.add(inst_pad(freq(tones[0] + 12), beats * s.spb, 3), b, gain=0.8, pan=-0.4, send=0.5)
        s.add(inst_pad(freq(tones[1] + 12), beats * s.spb, 3), b, gain=0.8, pan=0.4, send=0.5)
        s.add(inst_pad(freq(tones[2] + 12), beats * s.spb, 3), b, gain=0.8, pan=0.0, send=0.5)
        arp = [tones[0] + 24, tones[1] + 24, tones[2] + 24, tones[1] + 24]
        for k in range(int(beats * 2)):
            s.add(inst_bell(freq(arp[k % 4] + 12), 0.2), b + k * 0.5, gain=0.35, pan=-0.5 if k % 2 else 0.5, send=0.4)
        for k in range(int(beats)):
            note = r - 12 if k % 2 == 0 else r - 5
            s.add(inst_bass(freq(note), 0.45 * s.spb), b + k, gain=0.75, send=0.05)
            s.add(inst_bass(freq(r), 0.25 * s.spb), b + k + 0.5, gain=0.35, send=0.05)
        b += beats

    for bar in range(16):
        o = bar * 4
        for k in range(4):
            if k in (0, 2):
                s.add(drum_kick(0.8), o + k, send=0.0)
            else:
                s.add(drum_clap(1.0), o + k, send=0.25)
        for k in range(8):
            s.add(drum_hat(1.0 if k % 2 else 0.6, open_=(k == 7 and bar % 2 == 1)), o + k * 0.5, pan=0.3, send=0.05)
    return s


# ---------- 곡 2: 신비한 던전 (요일 / 주말 던전) ----------

def song_dungeon():
    s = Song(bpm=98, bars=16)
    chords = ["Am", "Am", "G", "G", "F", "F", "E", "E", "Dm", "Am", "Dm", "E", "F", "G", "Am", "E"]
    mel = """
    A4/1.5 C5/.5 E5/1 D5/1   C5/1 B4/.5 A4/.5 E4/2
    G4/1.5 B4/.5 D5/1 E5/1   D5/1 B4/1 G4/2
    A4/1 C5/1 F5/1.5 E5/.5   D5/1 C5/1 A4/2
    B4/1 G#4/1 E4/1 G#4/1    B4/3 r/1
    D5/1 F5/1 A5/1.5 G5/.5   E5/2 C5/1 A4/1
    F5/1 E5/.5 D5/.5 A4/1 D5/1   E5/1.5 D5/.5 B4/1 G#4/1
    A4/.5 C5/.5 F5/1 A5/1 G5/1   F5/.5 E5/.5 D5/1 B4/1 G5/1
    E5/1 C5/1 A4/1 C5/1   B4/1 G#4/1 E4/1 B4/1
    """
    s.melody(mel, inst_flute, gain=0.9, pan=0.1, send=0.4)
    s.melody(mel, inst_marimba, transpose=-12, gain=0.25, pan=-0.3, send=0.3)

    for bar, name in enumerate(chords):
        b = bar * 4
        r, tones = chord_tones(name)
        if name == "E":
            tones = [r, r + 4, r + 7]
        for i, tn in enumerate(tones):
            s.add(inst_pad(freq(tn + 12), 4 * s.spb, 2), b, gain=0.9, pan=(-0.5, 0.5, 0)[i], send=0.6)
        # 똑똑 떨어지는 마림바 아르페지오
        pat = [0, 2, 1, 2, 0, 2, 1, 2]
        for k in range(8):
            tn = tones[pat[k]] + 12 + (12 if k in (2, 6) else 0)
            s.add(inst_marimba(freq(tn), 0.3), b + k * 0.5, gain=0.3 if k % 2 else 0.4,
                  pan=-0.6 if k % 2 else 0.6, send=0.45)
        # 피치카토 베이스
        for k, off in enumerate((0, 1.5, 2, 3)):
            note = r - 12 if k != 2 else r - 5
            s.add(inst_pizz(freq(note), 0.3), b + off, gain=0.8, send=0.15)
        # 둥둥 북
        s.add(drum_tom(80, 0.9), b, send=0.2)
        s.add(drum_tom(80, 0.5), b + 2.5, send=0.2)
        s.add(drum_tom(120, 0.45), b + 3.5, pan=0.3, send=0.2)
        for k in range(4):
            s.add(drum_hat(0.5), b + k + 0.5, pan=-0.3, send=0.1)
        s.add(drum_snare(0.35), b + 3, pan=0.1, send=0.3)
    return s


# ---------- 곡 3: 심연의 군주 (레이드 보스) ----------

def song_raid():
    s = Song(bpm=150, bars=16)
    chords = ["Dm", "Dm", "Bb", "C", "Dm", "Dm", "Gm", "A", "Bb", "C", "Dm", "Dm", "Bb", "C", "A", "A"]
    mel = """
    D5/1.5 A4/.5 D5/1 F5/1   E5/1 D5/1 A4/2
    F5/1.5 D5/.5 Bb4/1 D5/1   E5/1 G5/1 E5/1 C5/1
    A5/1.5 G5/.5 F5/1 E5/1   D5/1 F5/1 A5/2
    Bb5/1.5 A5/.5 G5/1 D5/1   C#5/1 E5/1 A5/2
    D6/1.5 C6/.5 Bb5/1 F5/1   G5/1.5 F5/.5 E5/1 C5/1
    F5/1 E5/1 D5/1 A5/1   D6/3 r/1
    Bb5/1 A5/1 F5/1 D5/1   C6/1 Bb5/1 G5/1 E5/1
    A5/1 G5/.5 F5/.5 E5/1 C#5/1   A4/2 E5/1 C#5/1
    """
    s.melody(mel, inst_brass, transpose=-12, gain=0.95, pan=0.0, send=0.3)
    s.melody(mel, inst_bell, gain=0.18, pan=0.4, send=0.3)

    for bar, name in enumerate(chords):
        b = bar * 4
        r, tones = chord_tones(name)
        if name == "A":
            tones = [r, r + 4, r + 7]
        # 어두운 합창 패드
        for i, tn in enumerate(tones):
            s.add(inst_pad(freq(tn), 4 * s.spb, 6), b, gain=1.0, pan=(-0.6, 0.6, 0)[i], send=0.5)
        # 몰아치는 8분음표 베이스
        for k in range(8):
            note = r - 12 + (12 if k in (3, 7) else 0)
            s.add(inst_drivebass(freq(note), 0.45 * s.spb), b + k * 0.5, gain=0.8 if k % 2 == 0 else 0.6, send=0.05)
        # 드럼
        for kb in (0, 1.5, 2, 3.5 if bar % 2 else 2.75):
            s.add(drum_kick(1.0), b + kb, send=0.0)
        s.add(drum_snare(1.0), b + 1, send=0.25)
        s.add(drum_snare(1.0), b + 3, send=0.25)
        if bar % 4 == 3:
            for k, f in enumerate((180, 150, 120, 95)):
                s.add(drum_tom(f, 0.6), b + 3 + k * 0.25, pan=0.5 - k * 0.3, send=0.2)
        for k in range(8):
            s.add(drum_hat(0.9 if k % 2 else 0.5), b + k * 0.5, pan=0.35, send=0.05)
        if bar in (0, 8):
            s.add(drum_crash(1.0), b, pan=-0.3, send=0.3)
    return s


# ---------- 저장 ----------

def write(name, audio, loops_for_preview=2):
    os.makedirs(OUT_GAME, exist_ok=True)
    os.makedirs(OUT_PREVIEW, exist_ok=True)
    wav = os.path.join(OUT_PREVIEW, name + ".wav")
    pcm = (np.clip(audio, -1, 1) * 32767).astype("<i2")
    import wave
    with wave.open(wav, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    ogg = os.path.join(OUT_GAME, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
    # 미리듣기: 2바퀴 돌고 마지막에 페이드아웃
    prev = np.tile(audio, (loops_for_preview, 1))
    fade = int(3 * SR)
    prev[-fade:] *= np.linspace(1, 0, fade)[:, None]
    pcm = (np.clip(prev, -1, 1) * 32767).astype("<i2")
    with wave.open(wav, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    mp3 = os.path.join(OUT_PREVIEW, name + ".mp3")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libmp3lame", "-b:a", "160k", mp3], check=True)
    os.remove(wav)
    print(name, "%.1f초" % (len(audio) / SR), "->", ogg)


if __name__ == "__main__":
    which = sys.argv[1:] or ["hunt", "dungeon", "raid"]
    songs = {"hunt": song_hunt, "dungeon": song_dungeon, "raid": song_raid}
    for nm in which:
        write(nm, songs[nm]().render())
