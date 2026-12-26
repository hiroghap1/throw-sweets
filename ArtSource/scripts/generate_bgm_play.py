"""遊んでいる間の BGM「ぽいっと マーチ」を計算で作る（外部素材なし）。実行: python3 ArtSource/scripts/generate_bgm_play.py   （約 20 秒）

出力: PoittoSweets/Assets/Audio/Bgm_Play.wav   44.1kHz 16bit ステレオ、40 小節 約 81 秒。最後から最初へ、切れ目なくつながる
ハ長調・4 拍子・毎分 118 拍。A A' B A' C の形。口笛が歌い、ウクレレの裏打ちと手拍子がはずむ。
タイトルの「おかしの カフェ」（generate_bgm.py）と同じ「ぽ・いっ・と」の跳ね上がりで始まる、姉妹の曲。
木琴は合成音、泡の音はぶつかる音に使っているので、聞き分けられるよう旋律には使わない。
"""
import numpy as np
from scipy.signal import butter, sosfilt

from generate_bgm import Track, bass, block, finish, music_box, shaker, ukulele
from generate_sounds import SR, band, note, t_

BPM, SWING, BARS = 118, .56, 40
BEAT = 60 / BPM
LOOP = round(SR * BEAT * 4 * BARS)
rng = np.random.default_rng(5)

# 和音: (低音, 5 度などもう 1 つの低音, ウクレレの 3 音)
C, G, Am, Em, F, Dm = (48, 43, (67, 72, 76)), (43, 50, (67, 71, 74)), (45, 52, (64, 69, 72)), (52, 47, (67, 71, 76)), (41, 48, (65, 69, 72)), (50, 45, (65, 69, 74))
CE, GB = (52, 48, (67, 72, 76)), (47, 43, (67, 71, 74))
CHORDS = {
    "A": [C, GB, Am, Em, F, CE, Dm, G],
    "A2": [C, GB, Am, Em, F, CE, (Dm, G), C],
    "B": [Am, Em, F, C, Dm, Am, F, G],
    "C": [F, G, Em, Am, Dm, G, C, G],
}
A = [
    [(0, 67), (.5, 76), (1.5, 76), (2, 79), (3, 76)],
    [(0, 74), (1, 71), (1.5, 74), (2.5, 79)],
    [(0, 69), (.5, 76), (1.5, 76), (2, 81), (3, 76)],
    [(0, 79), (1, 76), (1.5, 74), (2, 71)],
    [(0, 72), (.5, 77), (1.5, 77), (2, 81), (3, 77)],
    [(0, 79), (1, 76), (2, 72), (3, 74)],
]
MELODY = {
    "A": A + [[(0, 77), (.5, 76), (1, 74), (2, 69), (3, 72)], [(0, 71), (1, 74), (2, 79)]],
    "A2": A + [[(0, 77), (.5, 76), (1, 74), (2, 71), (3, 74)], [(0, 72), (1.5, 79), (2, 84)]],
    "B": [
        [(0, 81), (1, 84), (2, 81), (2.5, 79), (3, 76)],
        [(0, 79), (1.5, 76), (2, 71)],
        [(0, 77), (1, 81), (2, 77), (2.5, 76), (3, 72)],
        [(0, 76), (1.5, 72), (2, 67)],
        [(0, 74), (.5, 77), (1, 81), (2, 77), (3, 74)],
        [(0, 76), (.5, 72), (1, 69), (2, 72), (3, 76)],
        [(0, 77), (1, 76), (1.5, 77), (2, 81)],
        [(0, 79), (.5, 79), (1, 79), (2, 83), (3, 86)],
    ],
    "C": [                                  # 呼びかけ。空いた後半はオルゴールがこたえる
        [(0, 81), (.5, 81), (1.5, 77)],
        [(0, 83), (.5, 83), (1.5, 79)],
        [(0, 79), (.5, 79), (1.5, 76)],
        [(0, 81), (1, 76), (2, 72)],
        [(0, 77), (.5, 77), (1.5, 74)],
        [(0, 79), (.5, 79), (1.5, 74)],
        [(0, 76), (.5, 79), (1, 84), (2, 79), (3, 76)],
        [(0, 74), (1, 71), (2, 67)],
    ],
}
FORM = ["A", "A2", "B", "A2", "C"]
LEVEL = {"A": .125, "A2": .130, "B": .145, "C": .105}   # 口笛の大きさ。C で一度しずかになり、頭へ戻る


def whistle(f, sec):
    """口笛: ほとんど倍音のない丸い音。下からすくい上げ、長い音だけゆれる"""
    t = t_(sec + .10)
    bend = 1 - .035 * np.exp(-t * 48)
    vib = 1 + .006 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - .16) / .15, 0, 1)
    phase = 2 * np.pi * np.cumsum(f * bend * vib) / SR
    env = np.minimum(t / .022, 1) * (.80 + .20 * np.exp(-t * 7)) * np.clip((sec + .10 - t) / .10, 0, 1) ** 1.5
    air = band(rng.standard_normal(len(t)), min(f * .9, 6000), min(f * 2.4, 12000))
    x = np.sin(phase) + .10 * np.sin(2 * phase) + .035 * np.sin(3 * phase)
    return (x + .045 * air / np.abs(air).max()) * env


def pluck(f, sec=.42):
    """指ではじく短い弦"""
    x = ukulele(f, sec)
    return x * np.exp(-t_(sec) * 9)[:len(x)]


def clap():
    """やわらかい手拍子。3 人分が少しずれて重なる"""
    t = t_(.16)
    x = np.zeros_like(t)
    for d in (0, .009, .017):
        i = int(SR * d)
        x[i:] += (rng.standard_normal(len(t)) * np.exp(-t * (150 if d < .017 else 42)))[:len(t) - i]
    x = band(x, 900, 3600)
    return x / np.abs(x).max()


def tom():
    """足ぶみの「とん」。小さなスピーカーでも聞こえる高さを足す"""
    t = t_(.20)
    f = 92 + 120 * np.exp(-t * 40)
    phase = 2 * np.pi * np.cumsum(f) / SR
    return (np.sin(phase) + .5 * np.sin(2 * phase) * np.exp(-t * 14)) * np.exp(-t * 19) * np.minimum(t / .003, 1)


def song():
    lead, back, drums = (Track(LOOP, BEAT, SWING) for _ in range(3))
    for s, part in enumerate(FORM):
        for b in range(8):
            bar, rest = s * 8 + b, part == "C" and b < 6                           # C の前半は、足ぶみと手拍子だけにして息をつく
            chord = CHORDS[part][b]
            halves = chord if isinstance(chord[0], tuple) else (chord, chord)
            for h, (root, other, tones) in enumerate(halves):
                low = root if h == 0 or halves[0] is not halves[1] else other
                back.add(bar, h * 2, bass(note(low), BEAT * .95), .34, 0)
                if not rest:
                    back.add(bar, h * 2 + 1.5, bass(note(low), BEAT * .42), .20, 0)
                for off in (.5, 1.5):                                              # 裏拍で「チャッ」
                    for i, m in enumerate(tones):
                        back.add(bar, h * 2 + off, pluck(note(m), .34), .165 if not rest else .10, -.38, .003)
                if s in (1, 3) or part == "B":                                     # 分散和音
                    for i, k in enumerate((0, 2, 1, 2)):
                        back.add(bar, h * 2 + i * .5, pluck(note(tones[k] + 12)), .125, .46)
            for e in range(8):
                drums.add(bar, e * .5, shaker(.26 if e % 2 else .15), 1, .28, .003)
            for beat in (0, 2):
                drums.add(bar, beat, tom(), .30, 0, .003)
            for beat in (1, 3):
                drums.add(bar, beat, clap(), .21 if not rest else .25, -.18, .003)
            if b == 7:                                                             # 次の段へ
                for beat in (2.5, 3, 3.5):
                    drums.add(bar, beat, block(), .17, -.5)

            tune = MELODY[part][b]
            for i, (beat, m) in enumerate(tune):
                until = tune[i + 1][0] if i + 1 < len(tune) else 4
                long = min(until - beat, 1.8) * BEAT * (.86 if until - beat > .5 else .72)
                lead.add(bar, beat, whistle(note(m), long), LEVEL[part] * (1.08 if beat == 0 else 1), .06)
                if s in (1, 3):                                                    # くり返しは、オルゴールが 1 オクターブ上でなぞる
                    lead.add(bar, beat, music_box(note(m + 12), 1.2), .050, .34)
            tones = halves[1][2]
            if part == "C" and b < 6:
                for i, k in enumerate((0, 1, 2)):
                    lead.add(bar, 2.5 + i * .5, music_box(note(tones[k] + 12), 1.4), .085, .5)
            elif part in ("A", "B") and b % 2 == 1:
                for i, k in enumerate((2, 1)):
                    lead.add(bar, 3 + i * .5, music_box(note(tones[k] + 12), 1.2), .045, .5)
    return lead.x, back.x, drums.x


if __name__ == "__main__":
    finish("Bgm_Play", *song())
