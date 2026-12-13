"""Bake mono PCM material effects. No external files, codecs or runtime synthesis."""
from math import exp, pi, sin, sqrt, tanh
from pathlib import Path
from random import Random
from struct import pack
import sys

RATE = 24000
# Independent material layers: onset, duration (ms), relative gain, starting and
# ending filter coefficient, attack fraction, short reflection (samples).
def layer(dst, rng, start, length, gain, first, last, attack=.025, bounce=0):
    n = int(length * 24)
    offset = int(start * 24)
    if len(dst) < offset + n:
        dst.extend([0.] * (offset + n - len(dst)))
    samples = []
    a = b = c = 0.
    for i in range(n):
        t = i / n
        k = first + (last - first) * t
        a += k * (rng.random() * 2 - 1 - a)
        b += k * (a - b)
        c += k * .25 * (b - c)
        v = (b - c) / sqrt(k)
        if bounce and i >= bounce:
            v += .72 * samples[i - bounce]
        samples.append(v)
        env = min(1, t / attack) * (1 - t) ** 2
        dst[offset + i] += gain * v * env


def clip(key, layers):
    buf = []
    rng = Random(3012 + key)
    for args in layers:
        layer(buf, rng, *args)
    # Tuned resonances give each material a pitch. Leave some of the impact noise
    # underneath so the note still sounds attached to the object that made it.
    motifs = {
        0:(880,1320), 1:(183,290), 2:(150,445), 3:(392,587,784),
        4:(98,192), 5:(110,73), 6:(392,494,587,784), 7:(83,),
        8:(330,494), 9:(148,), 10:(412,827), 11:(440,659,880),
        12:(523,784,1047), 13:(660,554), 14:(174,), 15:(82,123),
        16:(277,247), 17:(659,), 18:(330,392,494), 19:(523,659),
        20:(587,740,880), 21:(440,660), 22:(697,), 23:(392,494),
        24:(117,), 25:(92,), 26:(293,440), 27:(124,), 28:(196,147,98),
        29:(659,831,988), 30:(196,147), 31:(61,),
    }
    for index,hz in enumerate(motifs[key]):
        start=int(index*RATE*(.062 if key in (6,28,29) else .032))
        length=int(RATE*(.12 if key in (7,9,10,14,22,24,25) else .27))
        if len(buf)<start+length:buf.extend([0.]*(start+length-len(buf)))
        for j in range(length):
            t=j/RATE
            env=min(1,t*220)*(1-j/length)**3
            buf[start+j]+=.30*env*(sin(2*pi*hz*t)+.20*sin(4*pi*hz*t))
    return buf


def air(seed, k):
    # Air over vents. Blend the overlap to make a continuous, click-free loop.
    rng = Random(seed)
    n, tail = RATE * 4, RATE // 2
    a = b = c = gust = 0.
    buf = []
    for i in range(n + tail):
        gust += .00032 * (rng.random() - .5 - gust)
        noise = rng.random() - .5
        a += k * (noise - a)
        b += k * .18 * (a - b)
        c += k * .075 * (b - c)
        buf.append((b - c + .035 * a) * (1 + min(.5, max(-.5, gust * 65))))
    for i in range(tail):
        buf[i] = buf[i + n] + (buf[i] - buf[i + n]) * (i / tail)
    # End on the same sample even when sample rates differ at the mixer.
    delta = buf[0] - buf[n - 1]
    for i in range(32):
        buf[n - 32 + i] += delta * (i / 31)
    return buf[:n]


snap = (0, 49, .73, .88, .24, .025, 9)
sole = (0, 97, 1, .106, .038)
lock = (0, 102, .9, .44, .17, .025, 19)
rush = (0, 225, 1, .09, .46, .48)
clunk = (0, 225, 1, .15, .026, .014, 65)
glass = (0, 155, .82, .82, .29, .019, 11)
arc = (0, 159, .96, .92, .21, .09, 26)
# First 22 records follow RunnerGame.Effect. Each group describes one action.
EVENTS = [
    [glass, (22, 135, .42, .51, .93, .07, 7)],                 # crystal
    [sole, (5, 208, 1, .12, .68, .28)],                       # push off
    [rush, (26, 233, .75, .56, .038, .07, 35)],              # dash
    [(0, 400, 1, .03, .75, .44, 37), (91, 405, .64, .5, .03, .26, 53)],
    [snap, clunk, (32, 167, .72, .7, .07, .01, 16)],          # bot contact
    [clunk, (4, 348, .98, .39, .022, .044, 91), (40, 141, .39, .7, .1)],
    [lock, (47, 536, .93, .065, .43, .21, 25), (184, 453, .55, .88, .06, .09)],
    [sole, (2, 165, .68, .18, .028, .03, 52), (16, 98, .3, .48, .22)],
    [lock, (51, 300, 1, .055, .28, .3, 51), (182, 124, .45, .38, .04)],
    [sole, (6, 59, .47, .42, .15)],                          # walk
    [lock, (3, 74, .48, .79, .4, .02, 14)],                  # rung
    [arc, (32, 316, .86, .072, .61, .31, 21)],
    [lock, (56, 251, .94, .82, .24, .05, 15), (74, 252, .5, .66, .56)],
    [(0, 182, 1, .25, .89, .25, 30), (8, 121, .37, .61, .46)],
    [(0, 136, 1, .61, .21, .36), sole],                      # pivot
    [clunk, (10, 211, .62, .19, .1, .26, 37)],
    [(0, 325, 1, .13, .63, .17, 58), (28, 258, .54, .46, .23, .16, 19)],
    [(0, 252, 1, .87, .055, .18, 17), snap],
    [rush, (84, 360, .8, .099, .042, .12, 47), lock],
    [snap, (35, 125, .75, .29, .072, .033, 25)],
    [glass, (15, 234, .8, .75, .18, .13, 9), (62, 263, .41, .91, .51)],
    [rush, (50, 313, .72, .145, .85, .34, 18)],
    [snap, (0, 64, .69, .22, .092)],                         # UI press
    [(0, 153, 1, .12, .58, .42)],                            # navigation
    [(0, 72, 1, .18, .038), (5, 58, .63, .57, .15, .05, 24)],
    [(0, 107, 1, .35, .102, .02, 31), (15, 89, .65, .63, .115)],
    [(0, 158, 1, .26, .041, .31, 32)],                       # echo motion
    [arc, (17, 266, .86, .63, .017, .15, 9)],                 # electrical hazard
    [clunk, (45, 549, 1, .13, .013, .15, 105)],               # shutdown
    [glass, (20, 357, .85, .41, .73, .22, 8), (63, 186, .5, .81, .44, .11, 13)],
    [(0, 452, 1, .37, .028, .52, 93)],                        # freefall
    [lock, (7, 251, .95, .5, .031, .05, 45)],                 # press
]


def bake():
    records = [clip(i, event) for i, event in enumerate(EVENTS)] + [air(12, .14), air(72, .32)]
    out = bytearray(pack('<II', RATE, len(records)))
    for i, samples in enumerate(records):
        peak = max(map(abs, samples))
        pcm = [round(29600 * tanh(x * 1.85 / peak)) for x in samples]
        assert 0.04 < sqrt(sum(x*x for x in pcm)/len(pcm))/32768 < .55
        assert abs(pcm[-1] - pcm[0]) < 1300
        out += pack('<I', len(pcm)) + pack('<%dh' % len(pcm), *pcm)
    return out


if __name__ == '__main__':
    dest = Path(__file__).resolve().parents[1] / 'game/Assets/Runner/Resources/HeistSounds.bytes'
    data = bake()
    if '--check' in sys.argv:
        assert dest.read_bytes() == data
    else:
        dest.write_bytes(data)
    print('Verified 32 event effects and 2 seamless air beds,', len(data), 'bytes')
