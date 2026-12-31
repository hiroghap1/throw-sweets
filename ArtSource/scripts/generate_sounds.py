"""効果音をすべて計算で作る（外部素材なし）。実行: python3 ArtSource/scripts/generate_sounds.py

出力（PoittoSweets/Assets/Audio/、44.1kHz 16bit モノラル）:
  Throw.wav        投げ「ぽいっ」     : 音程がすっと上がる柔らかい音 + 風切り
  Bump_1..3.wav    お菓子どうし「ぽんっ」「ぽよん」「ぽこっ」: 泡がはじけるように音程が上がる。高さはド（C5）。Unity 側でお菓子の大きさに合わせて音階に乗せる
  Land.wav         着地「ぽふっ」     : カウンターに落ちたときの、丸くて小さい音
  Merge_2..11.wav   合成（数字 = できあがるティア）: 木琴とベルの駆け上がり。大きいほど音数ときらめきが増える
  GameOver.wav     ゲームオーバー     : やさしく下がる 4 音
  Deliver.wav      注文のお届け       : 店のベル「チリン」
  Swap.wav         入れ替え           : くるっと入れ替わる 2 音
  Clear.wav        ステージクリア     : 明るいファンファーレ
  OpenBox.wav      箱が開く           : ふたが「ぽんっ」と外れ、きらめきが上がる
  Eat.wav          猫が食べる         : 「もぐ、もぐ、もぐ」
  Meow.wav         猫のひと声         : 「にゃ」
  Punch.wav        ねこパンチ         : 肉球の「ぽむっ」
  Star.wav         星がたまる         : 小さなベル 1 つ
  Jelly.wav        プリンにぶつかる   : 「ぷるんっ」。高さはド（C5）
  JellyGone.wav    プリンが消える     : 「ぷるんっ、きらり」
  Squeak.wav       ねずみにぶつかる   : 「チュチュッ」
  Choco.wav        ハートのチョコがたまる : 「ぽわっ」
  ChocoIn.wav      箱に 1 粒入る     : 「ことっ、きらり」
  Honey.wav        はちみつに止まる   : 「ぺとっ」
  Spin.wav         お皿に乗る         : オルゴールが「ころろん」
  Page.wav         お話のページ       : 紙を「ぱらっ」
  Suzu.wav         首のすず           : 「ちりん、ちりん」
  Ding.wav         オーブン           : 「チーン」
  Wind.wav         ゼンマイ           : 「きりきり、きりり」
  Growl.wav        おなか             : 「ぐう〜っ」
  Shooting.wav     ながれ星           : きらきらと下りる
  Rain.wav         雨の夜             : さーっと、つなぎ目なくくり返す
  Button_*.wav     ボタンを押す       : Tap「ぽちっ」 / Go「ぽろんっ」（始まる・進む） / Back「ぽこっ」（閉じる） / Nope「ぽすぽす」（使えない）
"""
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

SR = 44100
OUT = Path(__file__).resolve().parent.parent.parent / "PoittoSweets" / "Assets" / "Audio"
rng = np.random.default_rng(7)


def t_(sec):
    return np.arange(int(SR * sec)) / SR


def band(x, lo, hi):
    return sosfilt(butter(2, [lo, hi], "bandpass", fs=SR, output="sos"), x)


def note(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def marimba(f, sec=.7, level=1.0):
    """木琴: 基音 + 4 倍音 + 10 倍音。高い成分ほど早く消える"""
    t = t_(sec)
    k = 5.5 + f / 260
    x = np.sin(2 * np.pi * f * t) * np.exp(-t * k)
    x += .28 * np.sin(2 * np.pi * f * 3.98 * t) * np.exp(-t * k * 3.2)
    x += .07 * np.sin(2 * np.pi * f * 9.9 * t) * np.exp(-t * k * 8)
    return level * x * np.minimum(t / .003, 1)


def bell(f, sec=1.1, level=1.0):
    """小さなベル。きらめき用"""
    t = t_(sec)
    x = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * d) for r, a, d in ((1, 1, 5), (2.01, .45, 7), (3.02, .2, 11), (5.4, .08, 18)))
    return level * x * np.minimum(t / .002, 1)


def mix(parts, tail=.05):
    """(開始秒, 波形) を重ねる"""
    out = np.zeros(max(int(SR * s) + len(x) for s, x in parts) + int(SR * tail))
    for s, x in parts:
        i = int(SR * s)
        out[i:i + len(x)] += x
    return out


def room(x, amount=.16):
    """小さな部屋の響き"""
    out = np.r_[x, np.zeros(int(SR * .30))]
    wet = np.zeros_like(out)
    for d, g in ((.023, .8), (.037, .65), (.053, .5), (.079, .36), (.113, .24), (.161, .15)):
        i = int(SR * d)
        wet[i:i + len(x)] += x * g
    return out + amount * sosfilt(butter(1, 4200, "low", fs=SR, output="sos"), wet)


def save(name, x, peak, loop=False):
    fade = int(SR * .03)
    x = x - x.mean()
    if not loop:
        x[-fade:] *= np.linspace(1, 0, fade)
    x = x / np.abs(x).max() * peak
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"[sound] {name}  {len(x) / SR:.2f}s")


def pop(f0, sec=.26, rise=.42, wobble=0., decay=17., level=1.0):
    """泡がはじける「ぽ」。低い所から一気に f0 へ上がる。wobble を足すと「よん」とゆれる
    スマホの小さなスピーカーは 400Hz より下がほとんど出ないので、f0 はそれより上にする"""
    t = t_(sec)
    f = f0 * (1 - rise * np.exp(-t * 62) + wobble * np.sin(2 * np.pi * 12 * t) * np.exp(-t * 9))
    phase = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(phase) * np.exp(-t * decay) + .24 * np.sin(2 * phase) * np.exp(-t * decay * 1.9) + .08 * np.sin(3 * phase) * np.exp(-t * decay * 3)
    lip = band(rng.standard_normal(len(t)), 1400, 5200) * np.exp(-t * 260)      # はじける瞬間の「p」
    return level * (x + .10 * lip / np.abs(lip).max()) * np.minimum(t / .0025, 1)


def bump(kind):
    c5 = note(72)
    if kind == 1:                                                              # ぽんっ
        return room(pop(c5), .08)
    if kind == 2:                                                              # ぽよん
        return room(pop(c5, .36, .34, .13, 11), .08)
    return room(mix([(0, pop(c5, .12, .45, 0, 34)), (.062, pop(note(79), .22, .40, 0, 20, .85))]), .08)  # ぽこっ


def throw():
    t = t_(.26)
    f = 330 + 520 * (1 - np.exp(-t * 16))                    # 「ぽ」から「い」へ上がる
    tone = np.sin(2 * np.pi * np.cumsum(f) / SR) + .18 * np.sin(4 * np.pi * np.cumsum(f) / SR)
    tone *= np.minimum(t / .006, 1) * np.exp(-t * 13)
    air = band(rng.standard_normal(len(t)), 900, 3800) * np.sin(np.pi * np.clip(t / .24, 0, 1)) ** 2
    return tone + .22 * air / np.abs(air).max()


def land():
    t = t_(.24)
    f = 330 + 190 * np.exp(-t * 48)
    phase = 2 * np.pi * np.cumsum(f) / SR
    thump = (np.sin(phase) + .30 * np.sin(2 * phase) * np.exp(-t * 20)) * np.exp(-t * 24) * np.minimum(t / .003, 1)
    puff = band(rng.standard_normal(len(t)), 500, 2400) * np.exp(-t * 48) * np.minimum(t / .002, 1)
    return thump + .34 * puff / np.abs(puff).max()


# 合成音の駆け上がり。できあがるお菓子が大きいほど、高く・長く
RUNS = {2: (64, 69), 3: (67, 72), 4: (64, 69, 74), 5: (67, 72, 76), 6: (69, 74, 79), 7: (67, 72, 76, 81), 8: (69, 74, 79, 84),
        9: (72, 76, 81, 86), 10: (69, 74, 79, 84, 88, 93), 11: (72, 76, 79, 84, 88, 91, 96)}


def in_key(midi):
    """BGM（ハ長調）と重なっても濁らないよう、いちばん近い ド・レ・ミ・ソ・ラ に寄せる"""
    return min((m for m in range(midi - 3, midi + 4) if m % 12 in (0, 2, 4, 7, 9)), key=lambda m: (abs(m - midi), -m))


def merge(tier):
    run = RUNS[tier]
    base, count = run[0], len(run)
    tier = round(1 + (tier - 2) * 7 / 9)   # 以下の豪華さは 1（ピンクマカロン）〜 8（最終の苺ケーキ）で数える
    step = .075
    parts = [(i * step, marimba(note(m), level=.8 + .06 * i)) for i, m in enumerate(run)]
    parts.append((0, pop(note(run[0]), .20, .45, 0, 24, .75)))               # くっつく瞬間の「ぽんっ」
    end = (count - 1) * step
    parts.append((end, bell(note(run[-1] + 12), level=.20 + .025 * tier)))
    for i in range(max(0, tier - 3) * 2):   # 散らばるきらめき
        f = note(in_key(base + 24 + int(rng.choice([0, 4, 7, 12, 14]))))
        parts.append((end + .05 + i * .055 + rng.uniform(0, .02), bell(f, .6, level=.10 * (1 - i / 14))))
    if tier >= 7:                           # 最後の 2 段は和音で締める
        parts += [(end + .12, marimba(note(in_key(base + n)), 1.2, .55)) for n in (0, 4, 7, 12)]
    if tier == 8:
        parts += [(end + .42, marimba(note(in_key(base + n)), 1.6, .62)) for n in (5, 9, 12, 17)]
        parts += [(end + .72, marimba(note(in_key(base + n)), 1.8, .75)) for n in (0, 7, 12, 16, 24)]
        parts += [(end + .72 + i * .06, bell(note(in_key(base + 24 + n)), 1.4, .16)) for i, n in enumerate((0, 4, 7, 12, 16))]
    return room(mix(parts))


def game_over():
    notes = [(0, 76), (.20, 72), (.40, 69), (.66, 65)]
    parts = [(s, marimba(note(n), 1.0, .9)) for s, n in notes]
    parts += [(.66, marimba(note(n), 1.3, .5)) for n in (53, 60, 69)]
    return room(mix(parts), .22)


def deliver():
    return room(mix([(0, bell(note(88), .8, .8)), (.09, bell(note(93), 1.1, .9))]), .2)


def swap():
    t = t_(.20)
    air = band(rng.standard_normal(len(t)), 1200, 5000) * np.sin(np.pi * t / .20) ** 2
    return room(mix([(0, .16 * air / np.abs(air).max()), (0, marimba(note(79), .5, .7)), (.08, marimba(note(86), .6, .8))]), .14)


def clear():
    """タタタ・ターン。最後は和音とベルのきらめき"""
    parts = [(s, marimba(note(n), .8, .8)) for s, n in ((0, 67), (.13, 72), (.26, 76))]
    parts += [(.42, marimba(note(n), 1.0, .6)) for n in (65, 69, 77)]
    parts += [(.70, marimba(note(n), 1.8, .7)) for n in (60, 67, 72, 76, 79)]
    parts += [(.70 + i * .07, bell(note(84 + n), 1.4, .20)) for i, n in enumerate((0, 4, 7, 12, 16, 19))]
    return room(mix(parts), .2)


def open_box():
    t = t_(.16)
    f = 240 + 620 * np.exp(-((t - .035) / .03) ** 2)
    pop = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.minimum(t / .002, 1) * np.exp(-t * 26)
    parts = [(0, 1.1 * pop)] + [(.06 + i * .055, bell(note(79 + n), .8, .34)) for i, n in enumerate((0, 4, 7, 12, 16))]
    return room(mix(parts), .2)


def eat():
    """口を閉じてかむ音。低い「も」と、こもった「ぐ」"""
    def bite(level):
        t = t_(.15)
        f = 250 + 90 * np.sin(np.pi * t / .15)
        hum = (np.sin(2 * np.pi * np.cumsum(f) / SR) + .75 * np.sin(4 * np.pi * np.cumsum(f) / SR) + .25 * np.sin(6 * np.pi * np.cumsum(f) / SR)) * np.sin(np.pi * t / .15) ** 1.5
        crumb = band(rng.standard_normal(len(t)), 500, 2200) * np.exp(-((t - .085) / .018) ** 2)
        return level * (hum + .45 * crumb / np.abs(crumb).max())
    return room(mix([(0, bite(1)), (.23, bite(.9)), (.46, bite(.75))]), .10)


def meow():
    """声帯の音（倍音の束）に、口の形が「に→や→あ」と変わる共鳴をかける"""
    sec = .46
    t = t_(sec)
    k = t / sec
    f0 = np.interp(k, [0, .18, .45, 1], [620, 830, 780, 520]) * (1 + .012 * np.sin(2 * np.pi * 6.5 * t))
    phase = 2 * np.pi * np.cumsum(f0) / SR
    f1, f2 = np.interp(k, [0, .22, .5, 1], [420, 700, 1050, 800]), np.interp(k, [0, .22, .5, 1], [2900, 2500, 1800, 1500])
    x = np.zeros_like(t)
    for h in range(1, 13):
        f = f0 * h
        gain = np.exp(-((f - f1) / 420) ** 2) + .55 * np.exp(-((f - f2) / 520) ** 2) + .10 / h
        x += gain * np.sin(phase * h) / h ** .35 * (f < 9000)
    env = np.interp(k, [0, .10, .30, .60, 1], [0, .55, 1, .75, 0]) ** 1.2
    return room(x * env, .12)


def purr():
    """のどを鳴らす「ごろごろ」。スマホのスピーカーでも聞こえるよう、低い振動そのものではなく、その刻みで揺れる音にする。
    吸う息と吐く息で高さと強さが変わり、終わりが始まりにつながる"""
    sec, beats = 1.6, (20, 22)                                                    # 息ごとの、のどの震えの数（整数なので、つなぎ目がずれない）
    n = int(sec * SR)
    half = n // 2
    noise = rng.standard_normal(n)
    spec = np.fft.rfft(noise)
    f = np.fft.rfftfreq(n, 1 / SR)
    soft = np.fft.irfft(spec * np.exp(-((f - 430) / 260) ** 2), n)                # 輪になった雑音。くり返しても途切れない
    air = np.fft.irfft(spec * np.exp(-((f - 1500) / 700) ** 2), n)
    out = np.zeros(n)
    for i, count in enumerate(beats):
        k = np.arange(half) / half
        pulse = np.exp(-((k * count) % 1) * 4.2) * np.minimum(((k * count) % 1) / .06, 1)
        breath = np.sin(np.pi * k) ** .45
        tone = np.sin(2 * np.pi * round((196 if i else 220) * half / SR) * k) + .5 * np.sin(2 * np.pi * round((392 if i else 440) * half / SR) * k)
        s = slice(i * half, (i + 1) * half)
        out[s] = (soft[s] / soft.std() * .60 + tone * .42 + air[s] / air.std() * .24) * (pulse + .10) * breath * (1. if i else .8)
    return out


def punch():
    """肉球が当たる「ぽむっ」。はずむように少し音程が戻る"""
    t = t_(.22)
    f = 330 + 330 * np.exp(-t * 34) + 140 * np.sin(np.pi * np.clip(t / .16, 0, 1)) ** 2
    pop = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 17) * np.minimum(t / .002, 1)
    puff = band(rng.standard_normal(len(t)), 400, 2600) * np.exp(-t * 60)
    return room(mix([(0, pop), (0, .30 * puff / np.abs(puff).max())]), .10)


def stamp():
    """肉球のスタンプ「ぺたんっ」。やわらかく当たって、少し吸いつく"""
    t = t_(.30)
    soft = np.sin(2 * np.pi * np.cumsum(150 + 170 * np.exp(-t * 55)) / SR) * np.exp(-t * 17)
    slap = band(rng.standard_normal(len(t)), 500, 2600) * np.exp(-t * 75)
    lift = pop(note(76), .16, .30, 0., 26., .30)
    return room(mix([(0, (soft + .42 * slap / np.abs(slap).max()) * np.minimum(t / .002, 1)), (.13, lift)]), .10)


def choco():
    """ハートのチョコがたまる「ぽわっ」。木琴とベルを小さく重ねる。Unity の側で ド・ミ・ソ・ド に上げる"""
    return room(mix([(0, pop(note(84), .20, .34, .04, 20, .8)), (.02, marimba(note(84), .4, .45)), (.05, bell(note(96), .5, .16))]), .14)


def choco_in():
    """紙カップに 1 粒入る「ことっ、かさっ」。あとから小さなきらめき"""
    t = t_(.20)
    tap = np.sin(2 * np.pi * np.cumsum(420 + 260 * np.exp(-t * 60)) / SR) * np.exp(-t * 30) * np.minimum(t / .002, 1)
    t = t_(.12)
    paper = band(rng.standard_normal(len(t)), 2600, 7000) * np.exp(-((t - .03) / .024) ** 2)
    return room(mix([(0, tap), (.012, .20 * paper / np.abs(paper).max()), (.05, bell(note(84), .7, .40)), (.10, bell(note(91), .7, .26))]), .16)


def star():
    return room(mix([(0, bell(note(86), .6, .9)), (.05, bell(note(93), .7, .5))]), .2)


def button(kind):
    """何度も聞く音なので、短く、控えめに。高さは BGM（ハ長調）の和音に入る ド・ミ・ソ だけ"""
    if kind == "Tap":
        return room(mix([(0, pop(note(79), .12, .38, 0, 38)), (.012, marimba(note(91), .22, .22))]), .06)
    if kind == "Go":
        return room(mix([(0, pop(note(79), .14, .40, 0, 30, .8)), (.065, pop(note(84), .22, .30, .05, 18)), (.065, marimba(note(88), .5, .42)), (.12, bell(note(96), .5, .16))]), .12)
    if kind == "Back":
        return room(mix([(0, pop(note(79), .11, .34, 0, 36, .9)), (.058, pop(note(72), .16, .30, 0, 26))]), .06)
    return room(mix([(0, pop(note(72), .10, .16, 0, 46)), (.10, pop(note(72), .12, .16, 0, 42, .9))]), .05)


def jelly(f0=None, sec=.46):
    """ぷるぷるのプリン。はじけたあと、音程が大きくゆれながら静まる"""
    t = t_(sec)
    f0 = f0 or note(72)
    f = f0 * (1 - .30 * np.exp(-t * 60) + .16 * np.sin(2 * np.pi * 11 * t) * np.exp(-t * 6.5))
    phase = 2 * np.pi * np.cumsum(f) / SR
    x = (np.sin(phase) + .34 * np.sin(2 * phase) + .10 * np.sin(3 * phase)) * (.45 + .55 * np.cos(np.pi * 11 * t) ** 2) * np.exp(-t * 7.5)
    lip = band(rng.standard_normal(len(t)), 900, 3600) * np.exp(-t * 150)
    return room((x + .14 * lip / np.abs(lip).max()) * np.minimum(t / .003, 1), .08)


def jelly_gone():
    parts = [(0, jelly(note(76), .30))] + [(.10 + i * .06, marimba(note(n), .5, .5)) for i, n in enumerate((79, 84, 88))]
    return room(mix(parts + [(.30 + i * .05, bell(note(n), .8, .22)) for i, n in enumerate((91, 96, 100))]), .16)


def squeak():
    """おもちゃのねずみの「チュチュッ」。短い笛の音が 2 回はね上がる"""
    def chirp(sec, lo, hi, level):
        t = t_(sec)
        k = t / sec
        f = lo + (hi - lo) * np.sin(np.pi * k * .62)
        phase = 2 * np.pi * np.cumsum(f) / SR
        return level * (np.sin(phase) + .22 * np.sin(2 * phase)) * np.sin(np.pi * k) ** .7
    return room(mix([(0, chirp(.075, 1250, 2100, .8)), (.095, chirp(.12, 1400, 2500, 1.))]), .10)


def honey():
    """はちみつに止まる「ぺとっ」。低い「ぺ」が沈んで、とろりと少しもどる。最後に小さくきらり"""
    t = t_(.34)
    f = note(64) * (1 - .34 * (1 - np.exp(-t * 26)) + .10 * np.exp(-((t - .17) / .05) ** 2))
    phase = 2 * np.pi * np.cumsum(f) / SR
    x = (np.sin(phase) + .30 * np.sin(2 * phase)) * (np.exp(-t * 17) + .34 * np.exp(-((t - .17) / .045) ** 2))
    lip = band(rng.standard_normal(len(t)), 500, 2200) * np.exp(-t * 90)
    return room(mix([(0, (x + .26 * lip / np.abs(lip).max()) * np.minimum(t / .003, 1)), (.15, bell(note(91), .5, .10))]), .08)


def spin():
    """くるくるお皿に乗る。オルゴールが、くるっと一回り"""
    turn = [(i * .062, marimba(note(n), .5, .50 - .04 * i) + 0) for i, n in enumerate((84, 88, 91, 96))]
    glint = [(i * .062 + .01, bell(note(n + 12), .45, .16)) for i, n in enumerate((84, 88, 91, 96))]
    return room(mix(turn + glint), .16)


def page():
    """紙をめくる「ぱらっ」"""
    t = t_(.24)
    n = rng.standard_normal(len(t))
    x = band(n, 1800, 7000) * np.exp(-((t - .07) / .035) ** 2) + .6 * band(n, 900, 3200) * np.exp(-((t - .15) / .03) ** 2)
    return x


def suzu():
    """小さなすず。高い倍音が少しずれて、ちりちりとゆれる"""
    def one(level):
        t = t_(.55)
        x = sum(a * np.sin(2 * np.pi * f * t + p) * np.exp(-t * d) for f, a, d, p in ((note(100), 1, 9, 0), (note(100) * 1.012, .7, 10, 1), (note(107), .5, 13, 2), (note(112) * 1.01, .3, 17, 0)))
        shake = .6 + .4 * np.abs(np.sin(2 * np.pi * 13 * t))
        return level * x * shake * np.minimum(t / .002, 1)
    return room(mix([(0, one(1)), (.16, one(.7)), (.42, one(.9)), (.56, one(.5))]), .2)


def ding():
    return room(mix([(0, bell(note(88), 1.6, 1.)), (0, bell(note(95), 1.2, .35))]), .2)


def wind():
    """ゼンマイを巻く、小さな歯車の音。だんだん高くなる"""
    def tick(f):
        t = t_(.03)
        return (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 2.7 * t)) * np.exp(-t * 190)
    parts, s = [], 0.
    for turn in range(3):
        for i in range(9):
            parts.append((s, tick(1300 + turn * 180 + i * 22) * (.7 + .3 * (i % 2))))
            s += .032
        s += .13
    return room(mix(parts), .1)


def growl():
    """おなかの「ぐう〜っ」。こもった低い声がゆれながら上がって下がる"""
    t = t_(.85)
    k = t / t[-1]
    f = 118 + 46 * np.sin(np.pi * k ** .8) + 9 * np.sin(2 * np.pi * 11 * t)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(np.sin(ph * n) / n ** .7 for n in range(1, 9)) * (.62 + .38 * np.sin(2 * np.pi * 17 * t))
    return band(x, 160, 900) * np.sin(np.pi * np.clip(k * 1.02, 0, 1)) ** .6


def shooting():
    return room(mix([(i * .045, bell(note(n), .8, .8 - i * .06)) for i, n in enumerate((108, 105, 103, 100, 98, 96, 93))]), .3)


def rain(sec=4.):
    """さーっという雨と、ぽつぽつ。最後と最初を重ねて、つなぎ目を消す"""
    n, over = int(SR * sec), int(SR * .5)
    m = n + over
    x = band(rng.standard_normal(m), 1400, 7500) * .5 + band(rng.standard_normal(m), 300, 1400) * .35
    for _ in range(90):
        i, f = rng.integers(0, m - 1600), rng.uniform(1400, 3400)
        t = np.arange(1500) / SR
        x[i:i + 1500] += rng.uniform(.5, 1.6) * np.sin(2 * np.pi * f * (1 + t * 9) * t) * np.exp(-t * 170)
    w = np.sin(np.linspace(0, np.pi / 2, over))
    x[:over] = x[:over] * w + x[n:] * w[::-1]
    return x[:n]


def tick():
    """残り 10 秒の、時計の「コッ」。Unity の側で、終わりに近づくほど高くする"""
    t = t_(.05)
    click = band(rng.standard_normal(len(t)), 1800, 6000) * np.exp(-t * 160)
    return room(mix([(0, marimba(note(84), .22, .9)), (0, marimba(note(91), .16, .35)), (0, .22 * click / np.abs(click).max())]), .08)


def time_up():
    """キッチンタイマーの「チリリリリン」。最後は、できあがりの和音"""
    parts = [(i * .058, bell(note(91 if i % 2 else 88), .5, .55 + .03 * i)) for i in range(12)]
    parts += [(.74, bell(note(n), 1.6, .5)) for n in (84, 88, 91)]
    parts += [(.74, marimba(note(n), 1.4, .55)) for n in (60, 67, 72, 76)]
    return room(mix(parts), .2)


if __name__ == "__main__":
    save("Throw", throw(), .55)
    save("Land", land(), .55)
    for kind, peak in ((1, .68), (2, .53), (3, .60)):   # 聞こえの大きさがそろう値
        save(f"Bump_{kind}", bump(kind), peak)
    for tier in range(2, 12):
        save(f"Merge_{tier}", merge(tier), .60 + .02 * tier)
    save("GameOver", game_over(), .70)
    save("Deliver", deliver(), .55)
    save("Swap", swap(), .55)
    save("Clear", clear(), .80)
    save("OpenBox", open_box(), .60)
    save("Eat", eat(), .55)
    save("Meow", meow(), .50)
    save("Punch", punch(), .62)
    save("Star", star(), .45)
    for kind, peak in (("Tap", .42), ("Go", .46), ("Back", .42), ("Nope", .42)):
        save(f"Button_{kind}", button(kind), peak)
    save("Jelly", jelly(), .56)
    save("JellyGone", jelly_gone(), .55)
    save("Squeak", squeak(), .34)
    save("Purr", purr(), .55)
    save("Stamp", stamp(), .62)
    save("Page", page(), .30)
    save("Suzu", suzu(), .40)
    save("Ding", ding(), .50)
    save("Wind", wind(), .34)
    save("Growl", growl(), .42)
    save("Shooting", shooting(), .34)
    save("Rain", rain(), .30, loop=True)
    save("Honey", honey(), .50)   # 乱数の順番が変わらないよう、新しい音は最後に足す（前の音がそのまま残る）
    save("Spin", spin(), .46)
    save("Choco", choco(), .44)
    save("ChocoIn", choco_in(), .60)
    save("Tick", tick(), .42)
    save("TimeUp", time_up(), .66)
