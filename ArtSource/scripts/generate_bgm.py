"""タイトルとステージ選択の BGM「おかしの カフェ」を計算で作る（外部素材なし。遊んでいる間の曲は generate_bgm_play.py）。実行: python3 ArtSource/scripts/generate_bgm.py   （約 20 秒）

出力: PoittoSweets/Assets/Audio/Bgm.wav   44.1kHz 16bit ステレオ、32 小節 約 83 秒。最後から最初へ、切れ目なくつながる
ハ長調・4 拍子・毎分 92 拍、少しはねる。A A' B A'' の形で、同じ伴奏の上を オルゴール → 木琴 → 高いオルゴール → 両方 が歌う。
合成音（generate_sounds.py の merge）も同じ調の音だけを使うので、重なっても濁らない。
"""
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, lfilter, sosfilt

from generate_sounds import OUT, SR, band, marimba, note, t_

BPM, SWING = 92, .58                    # SWING: 裏拍の位置（.5 でまっすぐ、.67 で 3 連）
BEAT = 60 / BPM
BARS = 32
LOOP = round(SR * BEAT * 4 * BARS)
rng = np.random.default_rng(3)

# 伴奏の和音: (低音, ウクレレの 4 音)
C, Am, Dm, G, Em, F, A7 = ((48, (60, 64, 67, 71)), (45, (60, 64, 67, 69)), (50, (60, 65, 69, 74)), (43, (59, 65, 67, 74)),
                           (52, (59, 64, 67, 74)), (41, (60, 65, 69, 72)), (45, (61, 64, 67, 69)))
C6 = (48, (60, 64, 67, 69))
CHORDS = {                              # 1 小節に 2 つ（前半・後半）
    "A": [(C, C), (Am, Am), (Dm, Dm), (G, G), (Em, Em), (Am, Am), (Dm, G), (C6, C6)],
    "B": [(F, F), (Em, Em), (Dm, Dm), (C, C), (F, F), (Em, A7), (Dm, Dm), (G, G)],
}
# 旋律: 小節ごとに (拍, 高さ)。「ぽ・いっ・と」と跳ね上がってから降りてくる形をくり返す
A = [
    [(0, 67), (.5, 76), (2, 74), (2.5, 72), (3, 74)],
    [(0, 72), (1, 69), (2.5, 64), (3, 67)],
    [(0, 65), (.5, 74), (2, 72), (2.5, 69), (3, 72)],
    [(0, 71), (1.5, 67), (2, 74)],
    [(0, 67), (.5, 79), (2, 76), (2.5, 74), (3, 76)],
    [(0, 72), (1, 76), (2.5, 74), (3, 72)],
    [(0, 69), (.5, 72), (1, 77), (2, 76), (2.5, 74), (3, 71)],
]
MELODY = {
    "A": A + [[(0, 72), (2.5, 79), (3, 84)]],
    "A2": A + [[(0, 72), (1.5, 67), (2, 72)]],
    "B": [
        [(0, 81), (1.5, 79), (2, 77), (3, 76)],
        [(0, 79), (1.5, 76), (2, 71)],
        [(0, 77), (1.5, 76), (2, 74), (3, 72)],
        [(0, 76), (1, 74), (1.5, 72), (2, 67)],
        [(0, 69), (.5, 72), (1, 77), (2, 81), (3, 79)],
        [(0, 79), (1, 76), (2, 73), (3, 76)],
        [(0, 77), (1, 74), (1.5, 76), (2, 77), (3, 81)],
        [(0, 79), (2, 74), (2.5, 71), (3, 74)],
    ],
}
FORM = [("A", "A"), ("A", "A2"), ("B", "B"), ("A", "A2")]


def music_box(f, sec=2.6):
    """オルゴール: 金属の歯をはじいた、長く残る澄んだ音"""
    t = t_(sec)
    x = np.sin(2 * np.pi * f * t) * np.exp(-t * 2.6) + .30 * np.sin(2 * np.pi * f * 2.001 * t) * np.exp(-t * 4.5)
    x += .10 * np.sin(2 * np.pi * f * 3.003 * t) * np.exp(-t * 8) + .09 * np.sin(2 * np.pi * f * 6.27 * t) * np.exp(-t * 30)
    return x * np.minimum(t / .002, 1)


def ukulele(f, sec=1.3):
    """ウクレレ: はじいた弦（カープラス・ストロング法）"""
    n = int(SR * sec)
    delay = SR / f - .5
    whole, part = int(delay), delay % 1
    loop = .991 * np.convolve([.5, .5], [1 - part, part])
    a = np.zeros(whole + 3)
    a[0] = 1
    a[whole:whole + 3] -= loop
    burst = np.zeros(n)
    burst[:whole] = sosfilt(butter(1, 3200, "low", fs=SR, output="sos"), rng.uniform(-1, 1, whole))
    x = lfilter([1], a, burst)
    x = sosfilt(butter(1, 130, "high", fs=SR, output="sos"), x)
    fade = int(SR * .2)
    x[-fade:] *= np.linspace(1, 0, fade)
    return x / np.abs(x).max()


def bass(f, sec):
    """丸い低音。スマホの小さなスピーカーでも聞こえるよう、倍音を足す"""
    t = t_(sec)
    x = np.sin(2 * np.pi * f * t) + .45 * np.sin(4 * np.pi * f * t) * np.exp(-t * 3) + .20 * np.sin(6 * np.pi * f * t) * np.exp(-t * 6)
    return x * np.exp(-t * 2.2) * np.minimum(t / .008, 1) * np.minimum((sec - t) / .05, 1)


def shaker(level):
    t = t_(.09)
    x = band(rng.standard_normal(len(t)), 5200, 11000)
    return level * x / np.abs(x).max() * np.minimum(t / .012, 1) * np.exp(-t * 48)


def block():
    """木の「コッ」"""
    t = t_(.10)
    return (np.sin(2 * np.pi * 880 * t) + .5 * np.sin(2 * np.pi * 1330 * t)) * np.exp(-t * 70) * np.minimum(t / .001, 1)


class Track:
    """左右の音量を付けて重ねる。はみ出した余韻は曲の頭へ回すので、くり返しても途切れない"""

    def __init__(self, loop=LOOP, beat=BEAT, swing=SWING):
        self.x = np.zeros((loop, 2))
        self.beat, self.swing = beat, swing

    def add(self, bar, beat, wave_, level, pan=0., loose=.005):
        whole, part = int(beat), beat % 1
        at = (bar * 4 + whole + (self.swing if part == .5 else part)) * self.beat + rng.normal(0, loose)
        i = (round(at * SR) + np.arange(len(wave_))) % len(self.x)
        a = (pan + 1) * np.pi / 4
        self.x[i] += (wave_ * level * rng.uniform(.92, 1.06))[:, None] * [np.cos(a), np.sin(a)]


def song():
    lead, back, drums = Track(), Track(), Track()
    for s, (chord, tune) in enumerate(FORM):
        for b in range(8):
            bar = s * 8 + b
            for half, (root, tones) in enumerate(CHORDS[chord][b]):
                low = root if half == 0 or CHORDS[chord][b][0] != CHORDS[chord][b][1] else (root + 7 if root < 46 else root - 5)
                back.add(bar, half * 2, bass(note(low), BEAT * 1.8), .34, 0)
                for i, m in enumerate(tones):                                     # 2・4 拍目に、ぽろんと弾く
                    back.add(bar, half * 2 + 1 + i * .022, ukulele(note(m)), .105, -.35, .002)
                order = (0, 2, 1, 3) if s != 2 else (3, 1, 2, 0)
                if s:                                                             # 2 回目から、分散和音がそっと加わる
                    for i, k in enumerate(order):
                        back.add(bar, half * 2 + i * .5, marimba(note(tones[k] + 12), .5), .050, .45)
            for e in range(8):
                drums.add(bar, e * .5, shaker(.21 if e % 2 == 0 else .13), 1, .25, .003)
            if s % 2 or s == 2:
                drums.add(bar, 3.5 if b % 4 != 3 else 2.5, block(), .13, -.5)
            for beat, m in MELODY[tune][b]:
                strong = 1.1 if beat in (0, .5) else .95
                if s in (0, 2, 3):
                    lead.add(bar, beat, music_box(note(m + 12)), (.17 if s < 3 else .13) * strong, .12)
                if s in (1, 3):
                    lead.add(bar, beat, marimba(note(m), .9), (.34 if s == 1 else .24) * strong, -.10)
            if s in (1, 3) and b % 2 == 1:                                        # 合いの手のオルゴール
                for i, k in enumerate((1, 2, 3)):
                    lead.add(bar, 2.5 + i * .5, music_box(note(CHORDS[chord][b][1][1][k] + 24)), .045, .55)
    return lead.x, back.x, drums.x


def hall(x):
    """小さなカフェの響き。曲の終わりの余韻も頭へ回す"""
    t = t_(1.1)
    out = np.zeros_like(x)
    for c in range(2):
        ir = sosfilt(butter(1, [350, 4800], "bandpass", fs=SR, output="sos"), rng.standard_normal(len(t))) * np.exp(-t * 6.5)
        ir[:int(SR * .012)] = 0
        wet = fftconvolve(np.r_[x[-len(t):, c], x[:, c]], ir / np.sqrt((ir ** 2).sum()))
        out[:, c] = wet[len(t):len(t) + len(x)]
    return out


def finish(name, lead, back, drums):
    """響きを足し、音量を整えて書き出す"""
    x = lead + back + drums + .16 * hall(lead) + .10 * hall(back)
    x = sosfilt(butter(2, 45, "high", fs=SR, output="sos"), np.r_[x[-SR:], x], axis=0)[SR:]
    x = np.tanh(x / np.abs(x).max() * 1.25) / np.tanh(1.25) * .80                # 山だけをなだらかに抑える
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    rms = lambda v: 20 * np.log10(np.sqrt((v ** 2).mean()))
    print(f"[bgm] {name} {len(x) / SR:.1f}s 平均 {rms(x):.1f}dB 旋律 {rms(lead):.1f} 伴奏 {rms(back):.1f} 打楽器 {rms(drums):.1f} つなぎ目の段差 {np.abs(x[0] - x[-1]).max():.4f}")


if __name__ == "__main__":
    finish("Bgm", *song())
