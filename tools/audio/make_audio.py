"""Makes all music and sound effects from scratch, so nothing has to be licensed.
Needs numpy and ffmpeg. Run: python3 tools/audio/make_audio.py [name ...]"""
import os, subprocess, sys, wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Game/Resources/Audio")
rng = np.random.default_rng(7)


def t_(sec): return np.arange(int(sec * SR)) / SR
def hz(midi): return 440 * 2 ** ((midi - 69) / 12)
def attack(x, sec=0.003): n = min(len(x), int(sec * SR)); x[:n] *= np.linspace(0, 1, n); return x
def release(x, sec=0.02): n = min(len(x), int(sec * SR)); x[-n:] *= np.linspace(1, 0, n); return x
def shape(x): return release(attack(x))
def noise(sec): return rng.uniform(-1, 1, int(sec * SR))


def band(x, lo, hi):
    """Keeps the frequencies between lo and hi, with soft edges."""
    f = np.fft.rfftfreq(len(x), 1 / SR); X = np.fft.rfft(x)
    return np.fft.irfft(X / (1 + (f / hi) ** 4) * (1 - 1 / (1 + (f / max(lo, 1)) ** 4)), len(x))


def bright(x):
    """Less deep bass and more sparkle, because phone speakers are small."""
    f = np.fft.rfftfreq(len(x), 1 / SR); up = (f / 900) ** 2 / (1 + (f / 900) ** 2); deep = 1 / (1 + (f / 130) ** 2)
    return np.fft.irfft(np.fft.rfft(x) * (1 + 2.2 * up - .4 * deep), len(x))


def sweep(f0, f1, sec, bend):
    t = t_(sec); f = f1 + (f0 - f1) * np.exp(-t * bend); return np.sin(2 * np.pi * np.cumsum(f) / SR)


# ---------- instruments: each takes a note and gives a sound ----------
def kalimba(m, d=1.1):
    t = t_(d); f = hz(m); return shape(np.sin(2*np.pi*f*t)*np.exp(-t*4.2) + .22*np.sin(2*np.pi*2*f*t)*np.exp(-t*7) + .16*np.sin(2*np.pi*5.4*f*t)*np.exp(-t*30))
def marimba(m, d=.7):
    t = t_(d); f = hz(m); return shape(np.sin(2*np.pi*f*t)*np.exp(-t*7) + .28*np.sin(2*np.pi*3.93*f*t)*np.exp(-t*19) + .06*np.sin(2*np.pi*9.2*f*t)*np.exp(-t*45))
def guitar(m, d=.8):
    t = t_(d); f = hz(m); x = sum(np.sin(2*np.pi*k*f*(1+.0004*k*k)*t + k)*np.exp(-t*(2.6+1.5*k))*abs(np.sin(k*.72))/k**.9 for k in range(1, 12) if k*f < 15000); return shape(x * .8)
def harp(m, d=1.5):
    t = t_(d); f = hz(m); return shape(sum(np.sin(2*np.pi*k*f*t)*np.exp(-t*(1.7+1.3*k))/k**1.5 for k in range(1, 9) if k*f < 15000) * .8)
def flute(m, d=.5):
    t = t_(d); f = hz(m); v = 1 + .004*np.sin(2*np.pi*5.2*t)*np.minimum(t*4, 1); p = 2*np.pi*np.cumsum(f*v)/SR
    return release(attack(np.sin(p) + .22*np.sin(2*p) + .06*np.sin(3*p) + .05*band(noise(d), f*.8, f*3), .045), min(.12, d*.4)) * .8
def bass(m, d=.42):
    t = t_(d); f = hz(m); return release(attack(np.tanh(1.5*(np.sin(2*np.pi*f*t) + .35*np.sin(4*np.pi*f*t) + .14*np.sin(6*np.pi*f*t)))*np.exp(-t*3.2), .006), .05)
def pad(m, d=2):
    t = t_(d); f = hz(m); return release(attack(sum(np.sin(2*np.pi*f*q*t + i) for i, q in enumerate((.997, 1, 1.003, 2.001))) * .25, .35), .4)
def low(): return shape(sweep(150, 62, .38, 26) * np.exp(-t_(.38)*9) + .15*band(noise(.38), 200, 1500)*np.exp(-t_(.38)*60))
def tone(f=235): return shape((sweep(f*1.25, f, .22, 40) + .4*np.sin(2*np.pi*f*1.59*t_(.22))) * np.exp(-t_(.22)*17) + .2*band(noise(.22), 800, 4000)*np.exp(-t_(.22)*70))
def slap(): return shape(band(noise(.13), 900, 6000)*np.exp(-t_(.13)*38)*1.6 + .4*np.sin(2*np.pi*410*t_(.13))*np.exp(-t_(.13)*32))
def shaker(long=False): d = .09 if long else .05; return release(attack(band(noise(d), 5000, 13000)*1.5, .012), d*.7)
def agogo(hi): f = 1180 if hi else 795; t = t_(.3); return shape(np.tanh(1.4*(np.sin(2*np.pi*f*t) + .5*np.sin(2*np.pi*f*1.504*t)))*np.exp(-t*15))
def clap(): x = np.zeros(int(.2*SR)); [np.add.at(x, np.arange(int(.05*SR))+int(o*SR), band(noise(.05), 900, 5000)*np.exp(-t_(.05)*70)*1.5) for o in (0, .011, .024)]; return x


class Song:
    """A loop. Sounds that ring past the end are carried round to the start, so it repeats without a gap."""
    def __init__(s, bpm, bars, swing=0): s.step = 60 / bpm / 4; s.n = int(round(s.step * 16 * bars * SR)); s.x = np.zeros((s.n, 2)); s.wet = np.zeros((s.n, 2)); s.bars = bars; s.swing = swing
    def put(s, step, snd, vol=1, pan=0, wet=.12):
        at = int((step + (s.swing if int(step) % 2 else 0)) * s.step * SR + rng.uniform(0, .004) * SR); i = (at + np.arange(len(snd))) % s.n; lr = np.array([np.cos((pan+1)*np.pi/4), np.sin((pan+1)*np.pi/4)]) * 1.41 * vol
        np.add.at(s.x, i, snd[:, None] * lr); np.add.at(s.wet, i, snd[:, None] * lr * wet)
    def drums(s, a, b, pat, sound, vol, pan=0, wet=.1, soft=.55):
        """x is a hit, o is a quiet hit, . is nothing. 16 signs are one bar."""
        bars = len(pat) // 16
        for bar in range(a, b):
            for i, c in enumerate(pat[(bar % bars)*16:(bar % bars)*16+16]):
                if c != '.': s.put(bar*16+i, sound(), vol*(1 if c == 'x' else soft)*rng.uniform(.88, 1.06), pan, wet)
    def tune(s, bar, notes, sound, key, scale, vol, pan=0, wet=.3, octave=0, hold=None):
        """notes: (step, scale degree[, length in steps])."""
        for q in notes:
            m = key + 12*octave + 12*(q[1] // len(scale)) + scale[q[1] % len(scale)]; snd = sound(m, q[2]*s.step*1.05) if hold and len(q) > 2 else sound(m); s.put(bar*16+q[0], snd, vol*rng.uniform(.9, 1.05), pan, wet)
    def done(s):
        out = s.x.copy()
        for d, g in ((.031, .5), (.047, .42), (.071, .34), (.113, .26), (.167, .2), (.241, .14)):   # a small room
            r = np.roll(s.wet, int(d*SR), 0); out += g * (r if int(d*1000) % 2 else r[:, ::-1])
        out = np.stack([bright(band(out[:, c], 32, 15000)) for c in (0, 1)], 1); return finish(out, -15.5)


def finish(x, rms_db):
    """Same loudness for every piece, with soft peaks."""
    x = x / (np.sqrt(np.mean(x**2)) + 1e-9) * 10 ** (rms_db / 20); return np.tanh(x * 1.05) * .93


MAJOR = (0, 2, 4, 5, 7, 9, 11); PENTA = (0, 2, 4, 7, 9); MINOR = (0, 3, 5, 7, 10); DOR = (0, 2, 3, 5, 7, 9, 10)
def chord(deg, scale=MAJOR): return [deg, deg + 2, deg + 4]


def world(bpm, key, chords, lead, call, answer, high, comp, groove, scale=PENTA, harmony=MAJOR, second=None, comp_pat=(3, 6, 10, 14), swing=.12, lead_vol=.42):
    """Shared plan: 4 bars of groove and accompaniment, 8 bars of melody, 4 bars that lift, 16 bars in all."""
    s = Song(bpm, 16, swing); hold = lead is flute
    for bar in range(16):
        c = chords[bar % len(chords)]; root = harmony[c % 7] + 12*(c // 7); lo = key - 24 + root; lo += 12 if lo < 31 else 0
        for st, iv in ((0, 0), (3, 0), (6, 7), (8, 12), (11, 7), (14, 0)) if bar % 2 == 0 else ((0, 0), (4, 7), (6, 0), (10, 12), (12, 7), (14, 4)): s.put(bar*16+st, bass(lo + (iv if iv != 4 else 5)), .5 if st % 8 == 0 else .38, 0, .03)
        for i, st in enumerate(comp_pat):
            for j, d in enumerate(chord(c)): s.put(bar*16+st+j*.12, comp(key + harmony[d % 7] + 12*(d // 7) - (12 if key > 62 else 0)), .15 if i % 2 else .19, .45, .25)
        if 4 <= bar < 12 or bar >= 14: s.tune(bar, (call if bar % 4 < 2 else answer)[bar % 2], lead, key, scale, lead_vol, -.18, .32, hold=hold)
        if bar >= 8 and second: s.tune(bar, high[bar % 2], second, key, scale, .2, -.5, .4, 1)
        elif 12 <= bar < 14: s.tune(bar, high[bar % 2], lead, key, scale, lead_vol, -.18, .32, hold=hold)
    for a, b, pat, snd, vol, pan in groove: s.drums(a, b, pat, snd, vol, pan)
    return s.done()


DJ = lambda full=True: [(0, 16, "x.....x.x.....o." "x.....x.x..x....", low, .62, 0), (0, 16, "..o.x.oo..o.x.xo" "..o.x.oo..xox.oo", tone, .24, -.3), (0, 16, "....x.......x..." "....x.......x.ox", slap, .2, .25), (0, 16, "xoxoxoxoxoxoxoxo", shaker, .1, .55)]
CALL = ([(0, 4, 3), (3, 5, 3), (6, 4, 2), (8, 3, 2), (11, 2, 3), (14, 3, 2)], [(0, 4, 6), (8, 2, 2), (10, 3, 2), (12, 4, 4)])
ANSW = ([(0, 5, 3), (3, 4, 3), (6, 3, 2), (8, 2, 2), (11, 1, 3), (14, 2, 2)], [(0, 0, 4), (6, 2, 2), (8, 1, 3), (12, 0, 4)])
HIGH = ([(0, 5, 2), (2, 7, 2), (4, 5, 2), (6, 4, 2), (8, 5, 2), (11, 4, 2), (14, 2, 2)], [(0, 3, 2), (3, 4, 2), (6, 5, 2), (8, 4, 2), (10, 2, 2), (12, 0, 3)])


def menu(): return world(100, 65, [0, 3, 4, 0], kalimba, CALL, ANSW, HIGH, guitar, DJ(), second=marimba)
def world0():   # savanna: thumb piano and hand drums
    return world(112, 62, [0, 0, 3, 4], kalimba, ([(0, 2), (2, 4), (4, 5), (7, 4), (8, 4), (10, 2), (12, 3), (14, 2)], [(0, 0), (3, 2), (6, 3), (8, 4), (12, 2)]), ([(0, 5), (2, 4), (4, 5), (7, 7), (8, 5), (10, 4), (12, 3), (14, 2)], [(0, 2), (3, 1), (6, 0), (10, 1), (12, 0)]), HIGH, guitar, DJ() + [(4, 16, "x..x..x...x.x...", lambda: agogo(True), .07, .6)], second=marimba)
def world1():   # coast: lazy guitar and marimba
    return world(98, 60, [0, 5, 3, 4], marimba, ([(0, 4), (4, 5), (6, 4), (8, 2), (10, 3), (14, 4)], [(0, 3), (4, 2), (6, 0), (10, 2), (12, 1)]), ([(0, 5), (4, 7), (6, 5), (8, 4), (10, 3), (14, 2)], [(0, 1), (4, 2), (6, 1), (8, 0), (12, 0)]), HIGH, guitar, [(0, 16, "x...x...x...x...", low, .5, 0), (0, 16, "....o.......o..o", tone, .26, -.3), (0, 16, "x.oxx.oxx.oxx.ox", lambda: shaker(True), .1, .5), (4, 16, "..x..x....x..x..", clap, .1, .2)], second=harp, comp_pat=(2, 6, 10, 14), swing=.18)
def world2():   # market: fast drums and guitar
    return world(122, 64, [0, 3, 0, 4], guitar, ([(0, 4), (2, 4), (3, 5), (5, 4), (6, 2), (8, 3), (10, 3), (11, 4), (13, 3), (14, 2)], [(0, 2), (2, 0), (4, 2), (6, 3), (8, 4), (11, 2), (14, 4)]), ([(0, 5), (2, 5), (3, 7), (5, 5), (6, 4), (8, 4), (10, 4), (11, 5), (13, 4), (14, 3)], [(0, 2), (2, 1), (4, 0), (6, 1), (8, 0), (12, 0)]), HIGH, marimba, [(0, 16, "x..x..x.x..x..x.", low, .55, 0), (0, 16, "o.xxo.xoo.xxo.xx", tone, .24, -.35), (0, 16, "o.xxo.xoo.xxo.xx", lambda: tone(330), .12, .4), (0, 16, "....x..x....x..." "....x..x....x.xx", slap, .24, .2), (0, 16, "x.x.xx.x.x.xx.x.", lambda: agogo(False), .07, .6), (2, 16, "xoxoxoxoxoxoxoxo", shaker, .1, .5)], second=kalimba, swing=.08, lead_vol=.5)
def world3():   # city at night: deep bass, clicks and claps
    return world(110, 57, [0, 0, 5, 4], harp, ([(0, 2, 2), (3, 3, 2), (6, 4, 3), (10, 3, 2), (12, 2, 3)], [(0, 0, 3), (4, 1, 2), (6, 2, 4), (12, 1, 2), (14, 0, 2)]), ([(0, 5, 2), (3, 4, 2), (6, 3, 3), (10, 4, 2), (12, 2, 3)], [(0, 3, 3), (4, 2, 2), (6, 1, 2), (8, 0, 5)]), HIGH, kalimba, [(0, 16, "x..x..x...x.x...", low, .72, 0), (0, 16, "....x.......x...", clap, .22, .1), (0, 16, "ooxoooxoooxoooxo", shaker, .12, .5), (0, 16, "...o..o....o..oo", lambda: tone(180), .3, -.3), (8, 16, "x.....x...x.....", lambda: agogo(False), .05, .6)], scale=MINOR, harmony=(0, 2, 3, 5, 7, 8, 10), second=marimba, swing=.1, lead_vol=.55)
def world4():   # snow peak: flute and harp
    return world(94, 62, [0, 4, 5, 3], flute, ([(0, 4, 6), (6, 5, 2), (8, 4, 4), (12, 2, 4)], [(0, 3, 6), (6, 2, 2), (8, 0, 7)]), ([(0, 5, 6), (6, 7, 2), (8, 5, 4), (12, 4, 4)], [(0, 3, 4), (4, 2, 4), (8, 0, 7)]), HIGH, harp, [(0, 16, "x.......x..o....", low, .55, 0), (0, 16, "....o..o....o.o.", tone, .22, -.3), (0, 16, "o.x.o.x.o.x.o.x.", shaker, .12, .5), (4, 16, "x.....x.....x...", lambda: agogo(True), .05, .6)], second=kalimba, comp_pat=(0, 2, 4, 6, 8, 10, 12, 14), swing=.05, lead_vol=.34)


# ---------- sound effects ----------
def seq(notes, sound, gap, tail=.9):
    x = np.zeros(int((gap*len(notes)+tail)*SR))
    for i, m in enumerate(notes):
        snd = sound(m); a = int(i*gap*SR); n = min(len(snd), len(x)-a); x[a:a+n] += snd[:n]
    return x
def mix(*xs):
    x = np.zeros(max(map(len, xs)))
    for q in xs: x[:len(q)] += q
    return x
def whoosh(sec, lo, hi): t = t_(sec); return band(noise(sec), lo, hi) * np.sin(np.pi*np.minimum(t/sec, 1))**2
def loop_noise(sec, lo, hi):
    n = int(sec*SR); f = np.fft.rfftfreq(n, 1/SR); X = np.exp(2j*np.pi*rng.random(len(f))) / (1+(f/hi)**4) * (1-1/(1+(f/lo)**4)); x = np.fft.irfft(X, n); return x/np.abs(x).max()


VOWEL = dict(a=(850, 1300, 2700), e=(520, 1900, 2600), i=(310, 2300, 3100), o=(480, 850, 2500), u=(330, 720, 2300), m=(260, 1000, 2100))
def voice(sec, pitch, mouth, size=1., rough=0., wobble=0., air=.05):
    """A cartoon animal: a buzzing throat with a mouth that changes its shape. pitch and mouth are lists of (time from 0 to 1, value). A bigger animal has a longer mouth."""
    t = t_(sec); u = t/sec; f = np.exp(np.interp(u, [p[0] for p in pitch], [np.log(p[1]) for p in pitch])); f = f*(1 + wobble*np.sin(2*np.pi*7.5*t)); grit = np.interp(t, np.arange(0, sec+.02, .006), rng.uniform(-1, 1, len(np.arange(0, sec+.02, .006)))); f = f*(1 + .10*rough*grit)
    ph = 2*np.pi*np.cumsum(f)/SR; forms = [np.interp(u, [m[0] for m in mouth], [VOWEL[m[1]][i]/size for m in mouth]) for i in range(3)]; x = np.zeros(len(t))
    for k in range(1, 46):
        fk = f*k; gain = sum(g/(1 + ((fk - F)/(w*(1 + .15*i)))**2) for i, (F, g, w) in enumerate(zip(forms, (1, .7, .35), (110, 150, 220)))); x += np.sin(ph*k + k*k*.3)*(gain + .03)*k**-.45*(fk < 14000)
    x = x/np.abs(x).max(); x = np.tanh(x*(1.4 + 2*rough))*(1 - .55*rough*(np.sin(ph*.5) > .3)); x = band(x, 70, 14000); return release(attack(x + air*band(noise(sec), 500, 5000)[:len(x)], .012), min(.07, sec*.3))
def say(*parts):
    """Puts voices behind each other. A number is a pause in seconds."""
    return np.concatenate([np.zeros(int(p*SR)) if isinstance(p, (int, float)) else p for p in parts])


FX = {
    # What animals say when the ball bumps into them.
    "zebra": lambda: say(voice(.20, [(0, 420), (.5, 900), (1, 760)], [(0, "i"), (1, "a")], .8, .2), .02, *[voice(.10, [(0, 640 - 60*i), (1, 430 - 45*i)], [(0, "a"), (1, "o")], .8, .35) for i in range(4)], voice(.22, [(0, 380), (1, 240)], [(0, "a"), (1, "m")], .9, .5)),
    "zebra2": lambda: say(voice(.16, [(0, 520), (1, 980)], [(0, "u"), (1, "i")], .8), voice(.42, [(0, 960), (.3, 1050), (1, 420)], [(0, "i"), (.5, "a"), (1, "o")], .85, .25, .06)),
    "zebra3": lambda: say(voice(.13, [(0, 300), (1, 520)], [(0, "m"), (1, "o")], .9, .4), .05, voice(.13, [(0, 340), (1, 640)], [(0, "m"), (1, "o")], .9, .4), .05, voice(.36, [(0, 500), (.35, 880), (1, 560)], [(0, "e"), (1, "a")], .85, .3, .05)),
    "rhino": lambda: say(voice(.16, [(0, 130), (1, 95)], [(0, "u"), (1, "o")], 1.3, .8, 0, .3), .05, voice(.55, [(0, 120), (.3, 260), (1, 85)], [(0, "o"), (.4, "a"), (1, "u")], 1.25, .7, .03, .2)),
    "elephant": lambda: say(voice(.12, [(0, 330), (1, 560)], [(0, "u"), (1, "e")], .9, .3), voice(.62, [(0, 600), (.25, 880), (.7, 820), (1, 500)], [(0, "e"), (.4, "a"), (1, "e")], .85, .45, .035, .1)),
    "giraffe": lambda: say(voice(.62, [(0, 210), (.35, 340), (.6, 300), (1, 390)], [(0, "m"), (.4, "e"), (1, "m")], 1.05, .15, .05)),
    "camel": lambda: say(voice(.7, [(0, 150), (.25, 240), (.6, 180), (1, 120)], [(0, "m"), (.3, "a"), (.7, "o"), (1, "m")], 1.2, .6, .08, .1)),
    "monkey": lambda: say(*[q for i in range(3) for q in (voice(.09, [(0, 480 + 60*i), (1, 700 + 80*i)], [(0, "u"), (1, "o")], .7), .035)], voice(.13, [(0, 900), (1, 1350)], [(0, "a"), (1, "i")], .65, .2), .03, voice(.20, [(0, 1000), (.4, 1450), (1, 800)], [(0, "a"), (1, "i")], .65, .2)),
    "gorilla": lambda: say(*[q for i in range(3) for q in (voice(.13, [(0, 150 + 25*i), (1, 210 + 30*i)], [(0, "u"), (1, "o")], 1.15, .3, 0, .15), .04)], voice(.3, [(0, 260), (1, 150)], [(0, "a"), (1, "o")], 1.15, .5)),
    "flamingo": lambda: say(voice(.13, [(0, 420), (1, 560)], [(0, "e"), (1, "a")], .75, .5), .05, voice(.24, [(0, 560), (.3, 640), (1, 380)], [(0, "a"), (1, "e")], .75, .6)),
    "click": lambda: marimba(79, .16),
    "coin": lambda: mix(kalimba(88, .5), np.concatenate([np.zeros(int(.05*SR)), kalimba(95, .5)])),
    "coins": lambda: seq([88, 91, 95, 93, 95, 100], kalimba, .07),
    "hit": lambda: mix(tone(170)*1.2, slap(), low()*.8),
    "bump": lambda: tone(140),
    "land": lambda: low(),
    "fall": lambda: release(sweep(620, 130, .75, 3.2)*np.exp(-t_(.75)*1.5)*.7 + whoosh(.75, 300, 2500)*.4, .1),
    "caught": lambda: mix(low()*1.2, seq([55, 52, 48], marimba, .13)),
    "checkpoint": lambda: seq([72, 76, 79], marimba, .08),
    "power": lambda: mix(seq([69, 74, 78, 81], kalimba, .055), whoosh(.45, 800, 6000)*.5),
    "shield": lambda: mix(band(noise(.4), 2500, 11000)*np.exp(-t_(.4)*13), seq([86, 81], kalimba, .05, .5)*.6),
    "crack": lambda: mix(band(noise(.2), 500, 5000)*np.exp(-t_(.2)*45)*1.4, slap()*.6),
    "lantern": lambda: mix(seq([74, 78, 81, 86, 90], harp, .09, 1.4), seq([86, 90, 93], kalimba, .15)*.4),
    "jump": lambda: mix(whoosh(.7, 400, 5000), seq([67, 71, 74, 79], marimba, .06)*.6),
    "grow": lambda: mix(attack(release(np.sin(2*np.pi*np.cumsum(np.linspace(130, 520, int(.55*SR)))/SR), .15), .03)*.7, whoosh(.55, 200, 2500)*.5, seq([60, 67, 72, 76], marimba, .08)*.7),
    "shrink": lambda: mix(attack(release(np.sin(2*np.pi*np.cumsum(np.linspace(900, 330, int(.32*SR)))/SR), .12), .02)*.5, seq([88, 84, 79, 76], kalimba, .05, .5)*.7),
    "smash": lambda: mix(low()*1.4, band(noise(.55), 300, 4500)*np.exp(-t_(.55)*9)*1.1, np.concatenate([np.zeros(int(.06*SR)), slap(), slap()*.7, tone(150)*.5])),
    "fire": lambda: mix(whoosh(.9, 250, 5000), band(noise(.9), 150, 900)*np.exp(-t_(.9)*3)*.9, seq([67, 71, 74, 79, 83], marimba, .06)*.7),
    "win": lambda: mix(seq([67, 71, 74, 79, 74, 79, 83], marimba, .1, 1.2), np.concatenate([low(), np.zeros(int(.1*SR)), low(), tone(), low()])*.6, seq([79, 83, 86], kalimba, .2, 1.2)*.4),
    "roll": lambda: loop_noise(2, 60, 420),
}
TUNES = dict(menu=menu, world0=world0, world1=world1, world2=world2, world3=world3, world4=world4)


def save(name, x, q):
    os.makedirs(OUT, exist_ok=True); tmp = os.path.join(OUT, name + ".tmp.wav"); ch = 1 if x.ndim == 1 else 2
    with wave.open(tmp, "wb") as w: w.setnchannels(ch); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    if ch == 1: os.replace(tmp, os.path.join(OUT, name + ".wav"))
    else: subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", tmp, "-c:a", "libvorbis", "-q:a", str(q), "-map_metadata", "-1", os.path.join(OUT, name + ".ogg")], check=True); os.remove(tmp)


if __name__ == "__main__":
    for n in sys.argv[1:] or [*FX, *TUNES]:
        if n in FX:
            x = FX[n]()
            if n != "roll": x = x.copy(); x[-SR//25:] *= np.linspace(1, 0, SR//25)   # ends in silence, or it would click
            save(n, x / np.abs(x).max() * .85, 0)
        else: save(n, TUNES[n](), 4)
