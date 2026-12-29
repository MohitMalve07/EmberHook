"""Makes every sound and song of Hook & Ember. Run: python build_audio.py [songs] [sounds]   (needs numpy, scipy, ffmpeg)

Songs and retro sounds are synthesized here. The real metal, wood and fire come from the CC0 clips in sources/.
Writes Assets/Audio/{Music,Sounds} and Assets/Audio/AUDIO_CREDITS.md, then checks its own work.
"""
import functools
import os
import re
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Audio")
SONG_LUFS = -16.0
SOUND_PEAK = 10 ** (-3 / 20)

# ---------------------------------------------------------------- building blocks


def hz(note):
    return 440.0 * 2.0 ** ((note - 69) / 12.0)


def clock(seconds):
    return np.arange(int(seconds * SR)) / SR


def noise(seconds, seed):
    return np.random.default_rng(seed).uniform(-1, 1, int(seconds * SR))


def band(x, low=None, high=None, order=2):
    kind, cut = ("band", [low, high]) if low and high else ("high", low) if low else ("low", high)
    return sosfilt(butter(order, np.array(cut) / (SR / 2), btype=kind, output="sos"), x)


def pulse(phase, duty=0.5):
    return np.tanh(np.where(phase % 1.0 < duty, 3.5, -3.5))


def sweep(seconds, start, end, curve=1.0):
    """The phase of a tone that slides from one pitch to another."""
    u = np.linspace(0, 1, int(seconds * SR), endpoint=False) ** curve
    return np.cumsum(start * (end / start) ** u) / SR


def fade(x, first=0.002, last=0.01):
    a, b = max(1, int(first * SR)), max(1, int(last * SR))
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def ring(seconds, parts):
    """Struck metal or wood: (pitch, loudness, how fast it dies)."""
    t = clock(seconds)
    return sum(a * np.sin(2 * np.pi * f * t) * np.exp(-d * t) for f, a, d in parts)


def mix(seconds, *parts):
    """Each part is (start in seconds, loudness, sound)."""
    out = np.zeros(int(seconds * SR))
    for at, loud, clip in parts:
        i = int(at * SR)
        clip = clip[:len(out) - i]
        out[i:i + len(clip)] += clip * loud
    return out


def source(name, start=0.0, seconds=None):
    raw = subprocess.check_output(["ffmpeg", "-loglevel", "error", "-i", os.path.join(HERE, "sources", name + ".mp3"),
                                   "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"])
    x = np.frombuffer(raw, "<f4").astype(float)[int(start * SR):]
    x = x[:int(seconds * SR)] if seconds else x
    return x / np.abs(x).max()


# ---------------------------------------------------------------- instruments (each note is made once)


@functools.lru_cache(None)
def pluck(note, seconds, bright=1.0):
    """A plucked string with a little arcade pulse under it."""
    t, f = clock(seconds), hz(note)
    x = np.zeros(len(t))
    for k in range(1, 28):
        if k * f > 9000:
            break
        x += np.sin(np.pi * k * 0.21) / k ** (1.55 - 0.35 * bright) * np.exp(-(2.2 + 0.55 * k) * t) * np.sin(2 * np.pi * k * f * t)
    x += 0.12 * band(pulse(f * t, 0.25), high=3800) * np.exp(-7 * t)
    x[:int(0.006 * SR)] += 0.25 * noise(0.006, note)[:int(0.006 * SR)]
    return fade(x, 0.001, 0.03)


@functools.lru_cache(None)
def bass(note, seconds):
    t, f = clock(seconds), hz(note)
    x = np.sin(2 * np.pi * f * t + 2.2 * np.exp(-9 * t) * np.sin(4 * np.pi * f * t))
    x = np.tanh(1.4 * x) + 1.1 * band(pulse(f * t, 0.5), 220, 1700)  # phone speakers only play the overtones
    return fade(x * np.exp(-2.6 * t), 0.003, 0.03)


@functools.lru_cache(None)
def music_box(note, seconds=1.6):
    f = hz(note)
    return fade(ring(seconds, [(f, 1, 3.2), (2 * f, .22, 5), (3.01 * f, .16, 7), (5.4 * f, .1, 14)]), 0.001, 0.05)


@functools.lru_cache(None)
def harpsichord(note, seconds):
    """Two strings an octave apart, plucked near the end by a quill: bright, dry and equally loud all the time."""
    t = clock(seconds)
    x = np.zeros(len(t))
    for f, loud in ((hz(note), 1), (2.003 * hz(note), .45)):
        for k in range(1, 40):
            if k * f > 10000:
                break
            x += loud * np.sin(np.pi * k * .11) / k ** .55 * np.exp(-(2.4 + .22 * k) * t) * np.sin(2 * np.pi * k * f * t)
    x[:int(.004 * SR)] += .5 * noise(.004, note)[:int(.004 * SR)]
    return fade(x / 2.2, .001, .03)


@functools.lru_cache(None)
def bell(note, seconds):
    """A small tower bell: its hum, the note, the minor third above it and a hard strike."""
    f, seconds = hz(note), max(seconds, .9)
    x = ring(seconds, [(.5 * f, .3, 2.6), (f, 1, 3.4), (1.19 * f, .3, 5), (1.5 * f, .16, 6), (2 * f, .42, 6.5), (2.74 * f, .22, 10), (4.07 * f, .14, 17)])
    return fade(x + .1 * band(pulse(f * clock(seconds), .25), high=5000) * np.exp(-16 * clock(seconds)), .001, .05)


@functools.lru_cache(None)
def pad(notes, seconds):
    t = clock(seconds)
    x = sum(pulse(hz(n) * d * t, 0.5) for n in notes for d in (0.997, 1.003))
    swell = np.minimum(1, np.minimum(t / 0.5, (seconds - t) / 0.6))
    return band(x, high=700) * swell / len(notes)


@functools.lru_cache(None)
def drum(kind):
    """Each floor plays on its own things: pots in the Kitchens, books in the Library, clock parts in the Clockwork."""
    if kind == "pot":  # a big one, upside down
        return fade(np.sin(2 * np.pi * sweep(0.24, 170, 52, 0.45)) * np.exp(-13 * clock(0.24)) + 0.3 * ring(0.24, [(311, 1, 24), (467, .6, 30)]))
    if kind == "pan":
        return fade(ring(0.2, [(620, .5, 26), (1130, .4, 30), (1710, .3, 36), (2590, .2, 44)]) + 0.8 * band(noise(0.2, 2), 900, 6500) * np.exp(-26 * clock(0.2)))
    if kind == "lid":
        return fade(0.6 * band(noise(0.06, 3), 6000) * np.exp(-60 * clock(0.06)) + 0.2 * ring(0.06, [(4100, 1, 70), (5830, .7, 80)]))
    if kind == "open lid":
        return fade(0.5 * band(noise(0.28, 4), 5000) * np.exp(-13 * clock(0.28)) + 0.25 * ring(0.28, [(3170, 1, 14), (4730, .8, 16)]))
    if kind == "small pot":
        return fade(ring(0.22, [(262, 1, 17), (393, .5, 22), (655, .3, 30)]))
    if kind == "middle pot":
        return fade(ring(0.24, [(196, 1, 15), (294, .5, 20), (490, .3, 28)]))
    if kind == "spoon":
        return fade(ring(0.09, [(930, 1, 55), (1510, .5, 70), (2240, .25, 90)]))
    if kind == "low spoon":
        return fade(ring(0.1, [(690, 1, 50), (1120, .5, 64), (1700, .25, 80)]))
    if kind == "shaker":
        return fade(band(noise(0.07, 5), 4200, 11000) * np.sin(np.pi * clock(0.07) / 0.07) ** 2)
    if kind == "book":  # a heavy one, dropped flat
        return fade(np.sin(2 * np.pi * sweep(.22, 150, 58, .4)) * np.exp(-15 * clock(.22)) + .5 * band(noise(.22, 21), 180, 1400) * np.exp(-38 * clock(.22)))
    if kind == "shut":  # clapped shut
        return fade(.9 * band(noise(.16, 22), 500, 5200) * np.exp(-34 * clock(.16)) + .35 * ring(.16, [(410, 1, 34), (655, .6, 42)]))
    if kind == "page":  # a flick with the thumb
        return fade(band(noise(.06, 23), 2600, 10000) * np.sin(np.pi * clock(.06) / .06) ** 3)
    if kind == "page turn":
        t = clock(.2)
        return fade(band(noise(.2, 24), 1800, 9000) * (np.sin(np.pi * np.minimum(1, t / .11)) ** 2 + .7 * np.exp(-60 * np.abs(t - .15))))
    if kind == "desk":  # a knuckle on the desk
        return fade(ring(.11, [(330, 1, 38), (540, .6, 46), (905, .3, 60)]))
    if kind == "low desk":
        return fade(ring(.13, [(247, 1, 32), (402, .6, 40), (680, .3, 54)]))
    if kind == "tick":
        return fade(ring(.05, [(2350, 1, 95), (3720, .6, 120), (980, .5, 80)]))
    if kind == "tock":
        return fade(ring(.06, [(1650, 1, 80), (2640, .6, 100), (720, .5, 70)]))
    if kind == "ratchet":
        return fade(mix(.09, *[(i * .022, 1 - .2 * i, ring(.03, [(3100, 1, 170), (4700, .6, 200)])) for i in range(3)]))
    if kind == "hammer":  # on a big wheel
        return fade(np.sin(2 * np.pi * sweep(.24, 185, 50, .4)) * np.exp(-13 * clock(.24)) + .25 * ring(.24, [(523, 1, 20), (831, .7, 26)]))
    if kind == "strike":  # the striking train
        return fade(.7 * band(noise(.18, 25), 1200, 8000) * np.exp(-30 * clock(.18)) + .5 * ring(.18, [(880, 1, 24), (1397, .7, 28), (2217, .4, 34)]))
    if kind == "wheel":
        return fade(ring(.2, [(466, 1, 18), (740, .5, 24), (1175, .3, 32)]))
    raise KeyError(kind)


SIDES = {"lid": .25, "open lid": .25, "spoon": -.35, "low spoon": .35, "shaker": .2, "small pot": -.3, "middle pot": .3,
         "page": .3, "page turn": -.3, "desk": -.35, "low desk": .35, "tick": -.25, "tock": .25, "ratchet": .35, "wheel": -.3}


# ---------------------------------------------------------------- songs


class Loop:
    """A song of whole bars. Whatever rings past the end comes back at the start, so the seam cannot be heard."""

    def __init__(self, tempo, bars):
        self.step = 60.0 / tempo / 4  # a sixteenth note
        self.sound = np.zeros((round(self.step * 16 * bars * SR), 2))
        self.pitches = set()

    def add(self, bar, step, clip, loud, side=0.0):
        n = len(self.sound)
        at = round((bar * 16 + step) * self.step * SR) % n
        angle = (side + 1) * np.pi / 4
        both = np.column_stack([clip * np.cos(angle), clip * np.sin(angle)]) * loud
        first = min(len(both), n - at)
        self.sound[at:at + first] += both[:first]
        self.sound[:len(both) - first] += both[first:]
        return self

    def tune(self, bars, play, loud, side=0.0, ring_on=1.6):
        for bar, notes in enumerate(bars):
            for step, note, long in notes:
                self.pitches.add(note % 12)
                accent = 1.0 if step % 4 == 0 else 0.84
                self.add(bar, step, play(note, round(long * self.step * ring_on + 0.12, 3)), loud * accent, side)
        return self

    def beat(self, bars, loud):
        for bar, hits in enumerate(bars):
            for kind, steps in hits.items():
                for step, hard in steps:
                    self.add(bar, step, drum(kind), loud * hard, SIDES.get(kind, 0))
        return self

    def echo(self, steps, wet):
        dry, delay = self.sound.copy(), self.step * steps
        for i, strength in enumerate((1, .5, .25)):
            back = np.roll(dry, round(delay * (i + 1) * SR), axis=0)
            self.sound += wet * strength * (back[:, ::-1] if i % 2 == 0 else back)
        return self


def steps(text, hard=1.0):
    """'X..x' to hits: X hard, x soft."""
    return [(i, hard * (1.0 if c == "X" else 0.55)) for i, c in enumerate(text) if c != "."]


def notes(text):
    """'0:74:2 4:77' to (step, note, length in steps)."""
    out = []
    for part in text.split():
        p = [int(v) for v in part.split(":")]
        out.append((p[0], p[1], p[2] if len(p) > 2 else 2))
    return out


D_MINOR = {2, 4, 5, 7, 9, 10, 0, 1}  # C sharp too, which leads home at the end of a phrase
G_MINOR = {7, 9, 10, 0, 2, 3, 5, 6}  # and F sharp for the same reason
C_DORIAN = {0, 2, 3, 5, 7, 9, 10}
E_PHRYGIAN = {4, 5, 7, 9, 11, 0, 2}
KITCHENS_ROOTS = [38, 38, 34, 36, 38, 41, 43, 33, 38, 36, 34, 41, 43, 38, 43, 33]
KITCHENS_TUNE = [notes(b) for b in (
    "0:74 2:77 4:81:3 7:79:1 8:77 10:76 12:74:4", "0:69 2:74 4:77 6:76 8:74 10:72 12:69:4",
    "0:74 2:77 4:82:3 7:81:1 8:79 10:77 12:74:4", "0:76 2:79 4:84:3 7:82:1 8:79 10:76 12:72:4",
    "0:74 2:77 4:81:3 7:79:1 8:77 10:76 12:74:4", "0:72 2:77 4:81 6:84 8:81:3 11:79:1 12:77:4",
    "0:82:3 3:81:1 4:79 6:82 8:86:3 11:84:1 12:82 14:79", "0:81:4 4:79 6:76 8:73 10:76 12:81:4",
    "0:81:6 6:86 8:84:4 12:81:4", "0:79:6 6:84 8:82:4 12:79:4", "0:77:6 6:82 8:81:4 12:77:4", "0:81:3 3:79:3 6:77 8:72:4 12:77 14:79",
    "0:82:3 3:81:3 6:79 8:74 10:79 12:82:4", "0:81:3 3:77:3 6:74 8:77 10:81 12:86:4",
    "0:79 2:81 4:82 6:86 8:82 10:81 12:79:4", "0:81 2:79 4:76 6:73 8:69 10:73 12:76 14:79")]
# Falls where the tune climbs, and fills the gaps where it rests.
KITCHENS_COUNTER = [notes(b) for b in (
    "2:93 6:89 10:86 13:89:1 14:93", "2:93 6:89 10:86 13:84:1 14:81", "2:94 6:89 10:86 13:89:1 14:94", "2:91 6:88 10:84 13:88:1 14:91",
    "2:93 6:89 10:86 13:89:1 14:93", "2:96 6:93 10:89 13:93:1 14:96", "2:98 6:94 10:91 13:94:1 14:98", "2:97 6:93 10:88 12:85:1 13:88:1 14:91:1 15:93:1",
    "1:98:1 3:93:1 5:89:1 9:93:1 11:89:1 13:86", "1:96:1 3:91:1 5:88:1 9:91:1 11:88:1 13:84", "1:94:1 3:89:1 5:86:1 9:89:1 11:86:1 13:82", "1:93:1 3:89:1 5:84:1 9:89:1 11:93:1 13:96",
    "1:98:1 3:94:1 5:91:1 9:94:1 11:91:1 13:86", "1:98:1 3:93:1 5:89:1 9:93:1 11:89:1 13:86", "1:98:1 3:94:1 5:91:1 9:91:1 11:94:1 13:98", "0:97:1 1:93:1 2:91:1 3:88:1 4:85:1 8:88:1 9:91:1 10:93:1 11:97:1 12:100:4")]


def lead_in(roots, bar, key):
    """The step before the next bar's note, inside the key."""
    root, after = roots[bar], roots[(bar + 1) % 16]
    lead = after - 1 if after > root else after + 2
    return lead if lead % 12 in key else after - 2 if after > root else after + 1


def kitchens():
    """The four layers that Heat turns on one by one: D minor, 124 beats per minute."""
    def walk(bar, root):
        return [(0, root, 3), (3, root, 2), (6, root + 12, 2), (8, root, 3), (11, root + 7, 2), (14, lead_in(KITCHENS_ROOTS, bar, D_MINOR), 2)]
    cold = Loop(124, 16).tune([walk(b, r) for b, r in enumerate(KITCHENS_ROOTS)], bass, .5, ring_on=1.0)
    cold.beat([{"spoon": steps("X..x..X...x.X...", .5), "low spoon": steps("....x...x.....x.", .5), "shaker": steps("..x...x...x...x.", .7)}] * 16, 1)
    fill = {"pot": steps("X.....X........."), "pan": steps("....X...........", .8), "small pot": steps("........X.X.....", .8), "middle pot": steps("...........XX...", .8), "lid": steps("X.x.X.x.........", .8), "open lid": steps("..............X.", .8)}
    plain = {"pot": steps("X.....X.X......."), "pan": steps("....X.......X...", .8), "lid": steps("X.x.X.x.X.x.X.xx", .8)}
    other = {"pot": steps("X..X....X.X....."), "pan": steps("....X.......X..x", .8), "lid": steps("X.x.X.x.X.x.X...", .8), "open lid": steps("..............X.", .7)}
    warm = Loop(124, 16).beat([fill if b % 8 == 7 else other if b % 2 else plain for b in range(16)], 1.05)
    bright = Loop(124, 16).tune(KITCHENS_TUNE, pluck, .62, -.12).echo(3, .22)
    white = Loop(124, 16).tune(KITCHENS_COUNTER, lambda n, s: pluck(n, s, 1.3), .5, .35).echo(3, .3)
    return {"music_kitchens_1-cold": cold, "music_kitchens_2-warm": warm, "music_kitchens_3-bright": bright, "music_kitchens_4-white": white}


def high(chords, shapes, low):
    """A counter-melody from the notes of each bar's chord, so it can never rub against the tune. Shapes are (step, which note, length)."""
    bars = []
    for bar, chord in enumerate(chords):
        ladder = [n for n in range(low, low + 25) if n % 12 in chord]
        bars.append([(s, ladder[i], long) for s, i, long in shapes[bar]])
    return bars


LIBRARY_ROOTS = [43, 43, 36, 38, 43, 34, 39, 38, 39, 41, 34, 43, 36, 43, 39, 38]
GM, CM, D7, BB, EB, FF = {7, 10, 2}, {0, 3, 7}, {2, 6, 9}, {10, 2, 5}, {3, 7, 10}, {5, 9, 0}
LIBRARY_CHORDS = [GM, GM, CM, D7, GM, BB, EB, D7, EB, FF, BB, GM, CM, GM, EB, D7]
LIBRARY_TUNE = [notes(b) for b in (
    "0:79 2:74:1 3:75:1 4:74 6:70 8:67 10:70 12:74:4", "0:79 2:82:1 3:81:1 4:79 6:78 8:79 10:74 12:70:4",
    "0:75 2:79:1 3:77:1 4:75 6:74 8:72 10:75 12:79:4", "0:78 2:81:1 3:79:1 4:78 6:74 8:69 10:74 12:78:4",
    "0:79 2:74:1 3:75:1 4:74 6:70 8:67 10:70 12:74:4", "0:77 2:82:1 3:81:1 4:82 6:77 8:74 10:77 12:82:4",
    "0:79:3 3:77:1 4:75 6:79 8:82:3 11:81:1 12:79 14:75", "0:74 2:78 4:81 6:78 8:74:4 12:69:4",
    "0:82:6 6:79 8:75:4 12:79:4", "0:81:6 6:77 8:72:4 12:77:4", "0:74:3 3:77:3 6:82 8:86:4 12:82:4", "0:86:3 3:82:3 6:79 8:74:4 12:79 14:81",
    "0:84 2:82:1 3:81:1 4:79 6:75 8:72:4 12:75:4", "0:82 2:81:1 3:79:1 4:74 6:79 8:82:4 12:79:4",
    "0:79 2:77:1 3:75:1 4:74 6:75 8:79:4 12:82:4", "0:81 2:79:1 3:78:1 4:74 6:69 8:72 10:74 12:78:4")]


def library():
    """G minor, 118 beats per minute: a harpsichord, with books and pages as drums."""
    def walk(bar, root):  # tiptoes, with a rest after each pair of steps
        return [(0, root, 2), (2, root + 7 if root != 34 else root + 12, 2), (6, root + 12, 2), (8, root, 2), (10, root + 12, 2), (12, root + 7, 2), (14, lead_in(LIBRARY_ROOTS, bar, G_MINOR), 2)]
    cold = Loop(118, 16).tune([walk(b, r) for b, r in enumerate(LIBRARY_ROOTS)], bass, .4, ring_on=.8)
    cold.beat([{"page": steps("..X...X...X...Xx", .75), "desk": steps("X.......X..x....", .5), "low desk": steps("....X.........x.", .5),
                "page turn": steps("............X..." if b % 4 == 3 else "................", .8)} for b in range(16)], 1)
    plain = {"book": steps("X.......X.x....."), "shut": steps("....X.......X...", .8), "page": steps("X.xxX.xxX.xxX.xx", .9)}
    other = {"book": steps("X..x....X.....x."), "shut": steps("....X.......X..x", .8), "page": steps("X.xxX.xxX.xx....", .9), "page turn": steps("............X...", 1)}
    fill = {"book": steps("X.....X........."), "shut": steps("....X.......X.Xx", .8), "desk": steps("........X.X.....", .8), "low desk": steps("...........XX...", .8), "page": steps("X.xxX.xx........", .9)}
    warm = Loop(118, 16).beat([fill if b % 8 == 7 else other if b % 2 else plain for b in range(16)], 1.05)
    bright = Loop(118, 16).tune(LIBRARY_TUNE, harpsichord, .72, -.12, ring_on=1.3).echo(3, .16)
    run = [(2, 2, 1), (3, 3, 1), (6, 4, 2), (10, 3, 2), (13, 2, 1), (14, 1, 2)]
    fall = [(1, 5, 1), (3, 4, 1), (5, 3, 1), (9, 4, 1), (11, 3, 1), (13, 2, 2)]
    last = [(s, i, 1) for s, i in enumerate((0, 1, 2, 3, 4, 3, 2, 3, 4, 5))] + [(12, 5, 4)]
    white = Loop(118, 16).tune(high(LIBRARY_CHORDS, [run] * 8 + [fall] * 7 + [last], 84), harpsichord, .9, .35, ring_on=1.3).echo(3, .24)
    return {"music_library_1-cold": cold, "music_library_2-warm": warm, "music_library_3-bright": bright, "music_library_4-white": white}


CLOCKWORK_ROOTS = [36, 41, 36, 41, 39, 34, 43, 41, 36, 39, 34, 41, 43, 39, 34, 43]
CLOCKWORK_CHORDS = [CM, FF, CM, FF, EB, BB, GM, FF, CM, EB, BB, FF, GM, EB, BB, GM]
CLOCKWORK_TUNE = [notes(b) for b in (
    "0:84:3 3:79:3 6:75 8:79:3 11:84:1 12:86 14:87", "0:89:3 3:84:3 6:81 8:84:6 14:82", "0:84:3 3:79:3 6:75 8:79:3 11:84:1 12:87 14:84", "0:81:3 3:77:3 6:84 8:81:6 14:79",
    "0:82:3 3:79:3 6:75 8:79 10:82 12:87:4", "0:86:3 3:82:3 6:77 8:82:4 12:86:4", "0:82:3 3:79:3 6:74 8:79 10:82 12:86 14:82", "0:84:6 6:81 8:77:8",
    "0:91:4 4:87:4 8:84:6 14:86", "0:87:4 4:82:4 8:79:6 14:82", "0:86:4 4:82:4 8:77:4 12:82:4", "0:84:4 4:81:4 8:89:6 14:87",
    "0:86:3 3:82:3 6:79 8:86:3 11:82:3 14:79", "0:87:3 3:82:3 6:79 8:87:3 11:82:3 14:79", "0:89:3 3:86:3 6:82 8:89:3 11:86:3 14:82", "0:86 2:82 4:79 6:82 8:86:4 12:79:4")]


def clockwork():
    """C Dorian, 132 beats per minute: bells over a clock that ticks on every beat."""
    def walk(_, root):  # a gear with the same teeth in every bar: 3 + 3 + 2
        return [(0, root, 2), (3, root, 2), (6, root + 12, 2), (8, root, 2), (11, root + 7, 2), (14, root + 12, 2)]
    ticking = {"tick": steps("X.......X.......", 1), "tock": steps("....X.......X...", 1)}
    cold = Loop(132, 16).tune([walk(b, r) for b, r in enumerate(CLOCKWORK_ROOTS)], bass, .5, ring_on=.8)
    cold.beat([{**ticking, "ratchet": steps("..x...x...x...xx" if b % 2 else "..x...x...x...x.", .6)} for b in range(16)], 1)
    plain = {"hammer": steps("X..X..X.X..X...."), "strike": steps("....X.......X...", .8), "ratchet": steps("X.X.X.X.X.X.X.X.", .6)}
    other = {"hammer": steps("X..X..X.X.....x."), "strike": steps("....X.......X..x", .8), "ratchet": steps("X.X.X.X.X.X.XXXX", .6), "wheel": steps("..........X.....", .6)}
    fill = {"hammer": steps("X..X..X........."), "strike": steps("....X.......X.X.", .8), "wheel": steps("........X..X..X.", .9), "ratchet": steps("X.X.X.X.XXXXXXXX", .6)}
    warm = Loop(132, 16).beat([fill if b % 8 == 7 else other if b % 2 else plain for b in range(16)], 1.05)
    bright = Loop(132, 16).tune(CLOCKWORK_TUNE, bell, .55, -.12, ring_on=1.4).echo(3, .16)
    teeth = [(s, i, 1) for s, i in zip(range(0, 16, 2), (1, 3, 2, 4, 3, 5, 4, 2))]
    turn = [(s, i, 1) for s, i in zip((1, 2, 5, 7, 9, 10, 13, 15), (5, 4, 3, 4, 5, 4, 3, 2))]
    white = Loop(132, 16).tune(high(CLOCKWORK_CHORDS, [teeth] * 8 + [turn] * 8, 84), lambda n, s: music_box(n, .9), .4, .35).echo(3, .24)
    return {"music_clockwork_1-cold": cold, "music_clockwork_2-warm": warm, "music_clockwork_3-bright": bright, "music_clockwork_4-white": white}


def boss():
    """The Stockpot. E Phrygian, 150 beats per minute, on the Kitchens' plucked strings."""
    roots = [40, 40, 41, 40, 40, 38, 41, 40, 45, 40, 41, 43, 36, 41, 38, 40]
    drive = [[(s, r + (12 if s in (6, 14) else 1 if s == 12 and r == 40 else 0), 2) for s in range(0, 16, 2)] for r in roots]
    tune = [notes(b) for b in (
        "0:76 2:76:1 3:77:1 4:76 6:79 8:77 10:76 12:74 14:77", "0:76:3 3:71:3 6:74 8:76:6 14:71", "0:77 2:77:1 3:79:1 4:77 6:81 8:79 10:77 12:76 14:77", "0:76:3 3:74:3 6:71 8:76:6 14:76",
        "0:76 2:76:1 3:77:1 4:76 6:79 8:77 10:76 12:74 14:77", "0:74:3 3:77:3 6:81 8:79:4 12:77:4", "0:77 2:81 4:84 6:81 8:77 10:81 12:84:4", "0:83:3 3:79:3 6:76 8:83:6 14:79",
        "0:84:3 3:81:3 6:76 8:81:4 12:84:4", "0:83:3 3:79:3 6:76 8:79:4 12:83:4", "0:84:3 3:81:3 6:77 8:81:4 12:84:4", "0:86:3 3:83:3 6:79 8:83:4 12:86:4",
        "0:88 2:84:1 3:88:1 4:84 6:79 8:84 10:79 12:76 14:79", "0:89 2:84:1 3:89:1 4:84 6:81 8:84 10:81 12:77 14:81", "0:86 2:81:1 3:86:1 4:81 6:77 8:81 10:77 12:74 14:77", "0:77:3 3:76:3 6:74 8:77 10:76 12:71:4")]
    x = Loop(150, 16).tune(drive, bass, .42, ring_on=.9).tune(tune, pluck, .58, -.1).tune([[(s, n - 12, long) for s, n, long in b] for b in tune], pluck, .3, .3)
    x.echo(3, .14)
    main = {"pot": steps("X..X..X.X..X..X."), "pan": steps("....X.......X...", .9), "lid": steps("X.X.X.X.X.X.X.X.", .7), "middle pot": steps("..............X.", .5)}
    roll = {"pot": steps("X.....X........."), "pan": steps("....X.......X.XX", .9), "small pot": steps("........XX......", .8), "middle pot": steps("..........XX....", .8), "open lid": steps("X...............", .8)}
    return {"music_boss": x.beat([roll if b % 4 == 3 else main for b in range(16)], .5)}


def boss_library():
    """The Overdue: the same key and speed on the harpsichord, with trills that flutter like wings."""
    roots = [40, 41, 40, 38, 40, 41, 43, 40, 45, 43, 41, 40, 45, 41, 38, 40]
    drive = [[(s, r + (12 if s in (2, 6, 10, 14) else 7 if s == 12 and r != 40 else 0), 2) for s in range(0, 16, 2)] for r in roots]
    tune = [notes(b) for b in (
        "0:76:1 1:77:1 2:76:1 3:77:1 4:76 6:71 8:79 10:76 12:83:4", "0:84:1 1:83:1 2:81:1 3:79:1 4:77 6:81 8:84:4 12:81:4", "0:83:1 1:84:1 2:83:1 3:84:1 4:83 6:79 8:76:4 12:71:4", "0:74:1 1:76:1 2:77:1 3:79:1 4:81 6:77 8:74:4 12:77:4",
        "0:76:1 1:77:1 2:76:1 3:77:1 4:76 6:71 8:79 10:76 12:83:4", "0:81:1 1:83:1 2:84:1 3:86:1 4:84 6:81 8:77:4 12:84:4", "0:86 2:83 4:79 6:83 8:86:4 12:83:4", "0:88:3 3:83:3 6:79 8:76:8",
        "0:88 2:84:1 3:81:1 4:84 6:88 8:84:4 12:81:4", "0:86 2:83:1 3:79:1 4:83 6:86 8:83:4 12:79:4", "0:84 2:81:1 3:77:1 4:81 6:84 8:81:4 12:77:4", "0:83 2:79:1 3:76:1 4:79 6:83 8:79:4 12:76:4",
        "0:81:1 1:84:1 2:88:1 3:84:1 4:81:1 5:84:1 6:88:1 7:84:1 8:93:4 12:88:4", "0:81:1 1:84:1 2:89:1 3:84:1 4:81:1 5:84:1 6:89:1 7:84:1 8:93:4 12:89:4",
        "0:81:1 1:86:1 2:89:1 3:86:1 4:81:1 5:86:1 6:89:1 7:86:1 8:93:4 12:89:4", "0:88:1 1:86:1 2:84:1 3:83:1 4:81:1 5:79:1 6:77:1 7:79:1 8:76:4 12:71:4")]
    x = Loop(150, 16).tune(drive, bass, .42, ring_on=.9).tune(tune, harpsichord, .58, -.1, ring_on=1.3).tune([[(s, n - 12, long) for s, n, long in b if s % 2 == 0] for b in tune], harpsichord, .3, .3, ring_on=1.3)
    x.echo(3, .12)
    main = {"book": steps("X..X..X.X..X..X."), "shut": steps("....X.......X...", 1), "page": steps("X.xxX.xxX.xxX.xx", 1.1)}
    roll = {"book": steps("X.....X........."), "shut": steps("....X.......X.XX", 1), "desk": steps("........XX......", .9), "low desk": steps("..........XX....", .9), "page turn": steps("X...............", 1.2)}
    return {"music_library_boss": x.beat([roll if b % 4 == 3 else main for b in range(16)], .5)}


def boss_clockwork():
    """The Regulator: the same key and speed on the bells. A clock strikes the quarters, then its works run away."""
    roots = [40, 40, 36, 38, 40, 40, 41, 43, 36, 38, 40, 45, 41, 43, 38, 40]
    drive = [[(s, r + (12 if s % 4 == 2 else 0), 2) for s in range(0, 16, 2)] for r in roots]
    tune = [notes(b) for b in (
        "0:79:4 4:76:4 8:77:4 12:71:4", "0:76:4 4:77:4 8:79:4 12:76:4", "0:79:3 3:76:3 6:72 8:76 10:79 12:84:4", "0:81:3 3:77:3 6:74 8:77 10:81 12:86:4",
        "0:88:4 4:83:4 8:84:4 12:79:4", "0:83:4 4:84:4 8:83 10:79 12:76:4", "0:81 2:84 4:89 6:84 8:81:4 12:84:4", "0:83 2:86 4:91 6:86 8:83:4 12:86:4",
        "0:88:3 3:84:3 6:79 8:88:3 11:84:3 14:79", "0:89:3 3:86:3 6:81 8:89:3 11:86:3 14:81", "0:91:3 3:88:3 6:83 8:91:3 11:88:3 14:83", "0:93:4 4:88:4 8:84:4 12:81:4",
        "0:84 2:81 4:77 6:81 8:84 10:89 12:84:4", "0:83 2:79 4:74 6:79 8:83 10:86 12:83:4", "0:81:4 4:77:4 8:81:4 12:86:4", "0:79:4 4:76:4 8:77 10:74 12:71:4")]
    x = Loop(150, 16).tune(drive, bass, .42, ring_on=.9).tune(tune, bell, .55, -.1).tune([[(s, n - 12, long) for s, n, long in b] for b in tune], pluck, .3, .3)
    x.echo(3, .12)
    ticking = {"tick": steps("X.......X.......", 1.2), "tock": steps("....X.......X...", 1.2)}
    main = {**ticking, "hammer": steps("X..X..X.X..X..X."), "strike": steps("....X.......X...", .9), "ratchet": steps("..X...X...X...X.", .7)}
    roll = {**ticking, "hammer": steps("X.....X........."), "strike": steps("....X.......X.XX", .9), "wheel": steps("........XXXX....", .8), "ratchet": steps("X.X.X.X.XXXXXXXX", .7)}
    return {"music_clockwork_boss": x.beat([roll if b % 4 == 3 else main for b in range(16)], .5)}


def menu():
    """D minor, 96 beats per minute, on a music box. The tune is the Kitchens' tune, half asleep."""
    chords = [(50, 57, 62, 65), (46, 53, 58, 62), (41, 53, 57, 60), (48, 55, 60, 64), (50, 57, 62, 65), (43, 55, 58, 62), (46, 53, 58, 62), (45, 52, 57, 61),
              (50, 57, 62, 65), (41, 53, 57, 60), (43, 55, 58, 62), (50, 57, 62, 65), (46, 53, 58, 62), (48, 55, 60, 64), (43, 55, 58, 62), (45, 52, 57, 61)]
    tune = [notes(b) for b in (
        "0:74:4 4:77:4 8:81:6 14:79", "0:77:6 6:74 8:70:8", "0:72:4 4:77:4 8:81:6 14:79", "0:76:6 6:74 8:72:8", "0:74:4 4:77:4 8:81:6 14:84", "0:82:6 6:81 8:79:8", "0:77:4 4:79:4 8:82:4 12:77:4", "0:76:6 6:73 8:69:8",
        "0:86:6 6:84 8:81:8", "0:84:6 6:81 8:77:8", "0:82:6 6:79 8:74:8", "0:81:6 6:77 8:74:8", "0:82:4 4:81:4 8:77:4 12:74:4", "0:79:4 4:76:4 8:72:4 12:76:4", "0:74:4 4:79:4 8:82:4 12:79:4", "0:81:6 6:79 8:76:4 12:73:4")]
    x = Loop(96, 16)
    for bar, c in enumerate(chords):
        x.add(bar, 0, pad(c[1:], round(x.step * 16 + .6, 3)), .1)
        x.add(bar, 0, bass(c[0] - 12 if c[0] > 45 else c[0], 1.4), .22)
        for i, n in enumerate((1, 2, 3, 2, 1, 2, 3, 2)):
            x.add(bar, i * 2, music_box(c[n] + 12), .13 if i else .17, .4 * (-1) ** i)
    return {"music_menu": x.tune(tune, lambda n, s: music_box(n), .42).echo(6, .25)}


def loudness(sound):
    path = os.path.join(OUT, "check.tmp.wav")
    write(path, sound)
    log = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    os.remove(path)
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", log)[-1]), float(re.findall(r"Peak:\s+(-?[\d.]+) dBFS", log)[-1])


def songs():
    for group, key in ((menu(), D_MINOR), (kitchens(), D_MINOR), (library(), G_MINOR), (clockwork(), C_DORIAN),
                       (boss(), E_PHRYGIAN), (boss_library(), E_PHRYGIAN), (boss_clockwork(), E_PHRYGIAN)):
        assert all(loop.pitches <= key for loop in group.values()), f"a note outside the key in {list(group)}"
        layers = {name: np.tanh(loop.sound * 1.1) / 1.1 for name, loop in group.items()}  # rounds off the sharpest hits
        lufs, peak = loudness(sum(layers.values()) * .25)
        gain = .25 * 10 ** (min(SONG_LUFS - lufs, -1.5 - peak) / 20)  # one gain for all layers, or their balance would change
        for name, x in layers.items():
            path = os.path.join(OUT, "Music", name)
            write(path + ".tmp.wav", x * gain)
            subprocess.check_call(["ffmpeg", "-y", "-loglevel", "error", "-i", path + ".tmp.wav", "-c:a", "libvorbis", "-q:a", "5", path + ".tmp.ogg"])
            os.remove(path + ".tmp.wav")
            # Every ogg gets a random number inside. An unchanged song keeps its old file, so git shows only real changes.
            if os.path.exists(path + ".ogg") and np.array_equal(decode(path + ".ogg"), decode(path + ".tmp.ogg")):
                os.remove(path + ".tmp.ogg")
            else:
                os.replace(path + ".tmp.ogg", path + ".ogg")


# ---------------------------------------------------------------- sounds


def shine(note, seconds, fall=9.0):
    """A short arcade ping."""
    t, f = clock(seconds), hz(note)
    return fade((np.sin(2 * np.pi * f * t) + .35 * pulse(f * t, .25) + .3 * np.sin(4 * np.pi * f * t)) * np.exp(-fall * t))


def squeak(start, end, seconds, duty, wobble=0.0):
    t = clock(seconds)
    phase = sweep(seconds, start, end, 1.4) + wobble * np.sin(2 * np.pi * 26 * t)
    return fade(band(pulse(phase, duty), 300, 7000) * np.minimum(1, t / .015), .002, .03)


def coin_run():
    ladder = [86, 89, 93, 98, 93, 98, 101, 105]
    return mix(.8, *[(i * .055, .55 + .05 * i, shine(n, .3 if i < 7 else .4, 12)) for i, n in enumerate(ladder)])


def flutter(x, speed):
    """Cuts a sound up like beating wings."""
    return x * (.55 + .45 * np.sign(np.sin(2 * np.pi * speed * clock(len(x) / SR + .001)[:len(x)])))


def breath(seconds, low, high_, seed):
    """Air that is sucked in: noise that gets louder and brighter."""
    u = clock(seconds) / seconds
    return fade((band(noise(seconds, seed), low, high_) * (1 - u) + band(noise(seconds, seed), 2 * low, 2 * high_) * u) * u, .005, .02)


def zap():
    """A spark that jumps from one to the next: a buzz whose pitch leaps about while it falls, with crackle on top."""
    t = clock(.36)
    leaps = 1 + .5 * np.random.default_rng(43).uniform(-1, 1, 40)[(t / .012).astype(int)]
    buzz = pulse(np.cumsum((2600 - 5600 * t).clip(500) * leaps) / SR, .3)
    crackle = band(noise(.36, 44), 2500, 10000) * (np.random.default_rng(45).random(60)[(t / .007).astype(int)] > .55)
    return fade((band(buzz, 400, 8000) + 1.1 * crackle) * np.exp(-8 * t), .001, .03)


def beam():
    """The light comes on: a soft fifth that swells up and lets go."""
    t = clock(.8)
    swell = np.sin(np.pi * (t / .8) ** .6) ** 2
    tones = sum(loud * np.sin(2 * np.pi * f * t + .8 * np.sin(2 * np.pi * 6 * t)) for f, loud in ((440, 1), (660, .7), (880, .4), (1320, .25)))
    return fade((tones + .25 * band(noise(.8, 46), 1500, 7000)) * swell, .005, .05)


def growl():
    """Three seconds that loop: a low voice in the fire. Whole numbers of waves, so it ends where it began."""
    t = clock(3.0)
    turn = 2 * np.pi * t / 3.0
    voice = np.tanh(2.2 * np.sin(165 * turn + 1.6 * np.sin(66 * turn) + .8 * np.sin(4 * turn)))
    voice += .9 * np.sin(990 * turn + 3 * np.sin(165 * turn) + 2 * np.sin(66 * turn))  # 330 Hz, for phone speakers
    fire = source("campfire_558967", 2.0, 3.5)
    join = int(.5 * SR)
    ramp = np.sqrt(np.linspace(0, 1, join))
    fire[:join] = fire[:join] * ramp + fire[len(t):len(t) + join] * ramp[::-1]
    x = np.concatenate([voice * (.7 + .3 * np.sin(5 * turn))] * 3)
    x = sosfiltfilt(butter(2, np.array([90, 2200]) / (SR / 2), btype="band", output="sos"), x)[len(t):2 * len(t)]
    return x + .9 * fire[:len(t)]


def sounds():
    clink, anvil = source("metal_clink_96134"), source("metal_anvil_530486", .04)
    thud, crack, match = source("thud_215162"), source("wood_crack_351422", .18, .3), source("match_strike_385167", .3, .7)
    rope = band(noise(.09, 11), 500, 3200) * np.sin(np.pi * clock(.09) / .09) ** 2
    puff = band(noise(.5, 12), 300, 2600) * np.exp(-9 * clock(.5))
    low = lambda s, a, b, f: np.tanh(1.8 * np.sin(2 * np.pi * sweep(s, a, b, .6))) * np.exp(-f * clock(s))
    whoomp_t = clock(.7)
    whoomp = band(noise(.7, 13), 110, 900) * np.minimum(1, whoomp_t / .09) * np.exp(-6 * np.maximum(0, whoomp_t - .09))
    boom = mix(1.5, (0, 1, low(.9, 190, 46, 4.5)), (0, .7, anvil), (0, .6, thud), (.02, .5, band(noise(1.2, 14), 150, 2600) * np.exp(-4 * clock(1.2))))
    return {
        "sound_hook-hit": mix(.32, (0, 1, clink), (0, .3, ring(.3, [(1568, 1, 16), (2349, .6, 20), (3951, .35, 26)])), (0, .55, rope)),
        "sound_coin": shine(93, .24, 15),
        "sound_coin-run": coin_run(),
        "sound_spark": fade(band(pulse(sweep(.07, 1900, 700), .3), 500, 6000) * np.exp(-38 * clock(.07))),
        "sound_step": mix(.12, (0, 1, drum("low spoon")), (0, .7, thud[:int(.1 * SR)]), (0, .25, crack[:int(.05 * SR)])),
        "sound_brazier": mix(1.0, (0, .4, match), (.1, 2.2, whoomp), (.1, .5, low(.5, 120, 62, 7))),
        "sound_warning_soup": squeak(520, 1250, .2, .5, .12),
        "sound_warning_arm": mix(.3, (0, 1, squeak(300, 820, .12, .25)), (.15, 1, squeak(360, 1000, .14, .25))),
        "sound_warning_boil": mix(.42, *[(i * .1, .7 + .1 * i, squeak(420 + 130 * i, 640 + 220 * i, .09, .4, .05)) for i in range(4)]),
        "sound_warning_pages": mix(.32, (0, .8, drum("page turn")), (.05, 1, squeak(520, 1300, .11, .35)), (.18, 1, squeak(620, 1500, .11, .35)), (.13, .8, drum("page turn"))),
        "sound_warning_dive": flutter(squeak(240, 1500, .45, .5), 22),
        "sound_warning_storm": mix(.5, (0, 1, squeak(430, 900, .48, .3, .9)), (0, 1.3, flutter(breath(.48, 1500, 4500, 31), 28))),
        "sound_warning_weights": mix(.42, (0, .8, ring(.2, [(587, 1, 18), (939, .6, 24)])), (.02, .8, squeak(190, 420, .14, .15)), (.2, .8, ring(.2, [(880, 1, 18), (1408, .6, 24)])), (.22, .8, squeak(290, 640, .14, .15))),
        "sound_warning_swing": mix(.5, (0, 1.2, drum("tock")), (.03, 1, squeak(150, 780, .4, .12, .06)), (.42, 1.2, drum("tick"))),
        "sound_warning_feathers": mix(.3, *[(i * .08, .7 + .15 * i, fade(np.sin(2 * np.pi * sweep(.07, 1500 + 350 * i, 2300 + 500 * i)) + .4 * pulse(sweep(.07, 1500 + 350 * i, 2300 + 500 * i), .5))) for i in range(3)]),
        "sound_warning_moth": mix(.3, *[(i * .075, .7 + .15 * i, squeak(430 + 90 * i, 760 + 160 * i, .045, .5)) for i in range(3)], (0, .9, flutter(breath(.24, 900, 3000, 33), 27))),
        "sound_warning_imp": mix(.45, (0, 1.5, breath(.42, 500, 2400, 32)), (.1, .6, squeak(230, 640, .32, .5, .03))),
        "sound_warning_false-ring": mix(.16, (0, .5, drum("ratchet")), (.03, 1, fade(np.sin(2 * np.pi * sweep(.12, 1050, 1650)) * np.exp(-9 * clock(.12))))),
        "sound_hurt": mix(.6, (0, 1, low(.55, 340, 70, 6)), (0, .5, band(pulse(sweep(.4, 420, 90), .35), high=2600) * np.exp(-7 * clock(.4))), (0, .7, thud), (0, .35, crack)),
        "sound_last-flame-out": mix(1.9, (0, .9, low(.7, 300, 55, 5)), (0, .6, thud), (.1, .8, puff), *[(.35 + .22 * i, .55, pluck(n, 1.0)) for i, n in enumerate((62, 57, 53, 50))]),
        "sound_boss-beaten": mix(2.2, (0, 1, boom), *[(.45 + .11 * i, .5, pluck(n, .9)) for i, n in enumerate((50, 57, 62, 66, 69, 74))], (1.12, .3, shine(86, .8, 5))),
        "sound_blaze-growl": growl(),
        "sound_fusion_lightning": zap(),
        "sound_fusion_ball": mix(.4, (0, .8, low(.38, 170, 60, 8)), (0, 1.1, band(noise(.14, 41), 300, 1800) * np.exp(-26 * clock(.14))), (.03, .8, squeak(130, 260, .3, .5))),
        "sound_fusion_fishing": mix(.5, (0, 1.4, breath(.24, 900, 3600, 42)), *[(.02 + .03 * i, .25, drum("tick")) for i in range(6)], (.22, .6, shine(86, .26, 12))),
        "sound_fusion_lighthouse": beam(),
    }


def save_sounds():
    for name, x in sounds().items():
        x = x - x.mean()
        x = np.tanh(1.15 * x / np.abs(x).max()) / np.tanh(1.15)
        if name != "sound_blaze-growl":
            x = fade(x, .0005, .008)
        write(os.path.join(OUT, "Sounds", name + ".wav"), x * SOUND_PEAK)


# ---------------------------------------------------------------- files, credits, checks


def write(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as f:
        f.setnchannels(1 if x.ndim == 1 else x.shape[1])
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes((np.clip(x, -.999, .999) * 32767).astype("<i2").tobytes())


SOURCES = {
    "metal_clink_96134": ("Clink1", "BMacZero", "https://freesound.org/people/BMacZero/sounds/96134", ["sound_hook-hit"]),
    "metal_anvil_530486": ("Metal Impact", "Rickplayer", "https://freesound.org/people/Rickplayer/sounds/530486", ["sound_boss-beaten"]),
    "thud_215162": ("thud.wav", "OtisJames", "https://freesound.org/people/OtisJames/sounds/215162", ["sound_boss-beaten", "sound_hurt", "sound_last-flame-out", "sound_step"]),
    "wood_crack_351422": ("Wood crack", "Diramus", "https://freesound.org/people/Diramus/sounds/351422", ["sound_hurt", "sound_step"]),
    "match_strike_385167": ("Match Strike (2).wav", "juggle4ben", "https://freesound.org/people/juggle4ben/sounds/385167", ["sound_brazier"]),
    "campfire_558967": ("Ambiance_Campfire_Loop_Stereo.wav", "Nox_Sound", "https://freesound.org/people/Nox_Sound/sounds/558967", ["sound_blaze-growl"]),
}


def files():
    return [(d, f) for d in ("Music", "Sounds") for f in sorted(os.listdir(os.path.join(OUT, d))) if f.endswith((".ogg", ".wav"))]


def credits():
    lines = ["# Hook & Ember: audio credits", "",
             "Written by `Tools/audio_pipeline/build_audio.py`. Every song and sound was made for this game with that script.",
             "Some have a real recording mixed in. All recordings are CC0 1.0 (public domain): commercial use is allowed and no credit is required.", "",
             "| File | Made from | License |", "| :--- | :--- | :--- |"]
    for folder, name in files():
        used = [s for s, (_, _, _, targets) in SOURCES.items() if name[:-4] in targets]
        lines.append(f"| `{folder}/{name}` | {' + '.join(['Synthesized'] + ['`' + u + '`' for u in used])} | {'Own work, CC0 1.0 parts' if used else 'Own work'} |")
    lines += ["", "## Recordings", "", "Found through Openverse for earlier projects, and copied from there. The files are in `Tools/audio_pipeline/sources/`.", "",
              "| Recording | Title | By | License | Page |", "| :--- | :--- | :--- | :--- | :--- |"]
    lines += [f"| `{key}` | {title} | {by} | CC0 1.0 | {page} |" for key, (title, by, page, _) in SOURCES.items()]
    with open(os.path.join(OUT, "AUDIO_CREDITS.md"), "w", encoding="utf8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def decode(path):
    raw = subprocess.check_output(["ffmpeg", "-loglevel", "error", "-i", path, "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"])
    return np.frombuffer(raw, "<f4").reshape(-1, 2).astype(float)


def picture(x):
    """What an ear could tell sounds apart by: how loud each pitch range is, 10 ms at a time."""
    x = x.mean(axis=1)[:int(.5 * SR)]
    x = np.pad(x, (0, int(.5 * SR) - len(x) + 1024))
    frames = np.abs(np.fft.rfft(np.lib.stride_tricks.sliding_window_view(x, 1024)[::441] * np.hanning(1024)))
    edges = np.geomspace(150, 11000, 25) / SR * 1024
    p = np.log10(1e-2 + np.array([frames[:, int(a):max(int(b), int(a) + 1)].mean(axis=1) for a, b in zip(edges, edges[1:])]))
    p -= p.mean()
    return p / np.sqrt((p ** 2).sum())


def check():
    floors = {}
    for folder, name in files():
        x = decode(os.path.join(OUT, folder, name))
        peak = 20 * np.log10(np.abs(x).max())
        assert peak <= -1.0, f"{name} peaks at {peak:.1f} dB"
        loops = folder == "Music" or "growl" in name
        inside = np.abs(np.diff(x, axis=0)).max()
        seam = np.abs(x[0] - x[-1]).max()
        assert not loops or seam <= inside, f"{name} clicks where it loops"
        lufs = loudness(x)[0] if len(x) > .5 * SR else float("nan")
        spectrum = np.abs(np.fft.rfft(x.mean(axis=1))) ** 2
        phone = spectrum[int(250 * len(x) / SR):].sum() / spectrum.sum()
        print(f"{name:34} {len(x) / SR:6.2f} s {len(x):8} peak {peak:5.1f} dB {lufs:6.1f} LUFS  over 250 Hz {phone:4.0%}" + (f"  seam {seam:.4f} of {inside:.4f}" if loops else ""))
        layer = re.fullmatch(r"music_(\w+)_\d-\w+\.ogg", name)
        if layer:
            floors.setdefault(layer[1], []).append(x)
    for floor, parts in floors.items():
        assert len(parts) == 4 and len({len(p) for p in parts}) == 1, f"the four layers of {floor} must be equally long"
        for heat in range(4):
            print(f"{floor} with {heat + 1} layers: %.1f LUFS, peak %.1f dB" % loudness(sum(parts[:heat + 1])) + "   the new one alone: %.1f LUFS" % loudness(parts[heat])[0])
    warnings = {n: picture(decode(os.path.join(OUT, d, n))) for d, n in files() if "warning" in n or "hook-hit" in n or "fusion" in n}
    alike = sorted(((float((a * b).sum()), x, y) for x, a in warnings.items() for y, b in warnings.items() if x < y), reverse=True)
    print("most alike:", *["%.2f %s %s" % pair for pair in alike[:5]], sep="\n  ")


if __name__ == "__main__":
    wanted = sys.argv[1:] or ["songs", "sounds"]
    if "songs" in wanted:
        songs()
    if "sounds" in wanted:
        save_sounds()
    credits()
    check()
