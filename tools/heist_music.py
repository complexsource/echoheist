"""Render the five original Echo Heist scores. Requires imageio-ffmpeg for Ogg output."""
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import subprocess
import sys
import imageio_ffmpeg

RATE = 24000
DEST = Path(__file__).resolve().parents[1] / 'game/Assets/Runner/Resources'
# Tempo, root (MIDI), four harmonic roots, eight-note melodic cell, swing, timbre.
SCORES = [
    (104, 50, (0, 5, 3, 7), (0, 7, 10, 3, 5, 12, 7, 5), .07, .28),
    (118, 47, (0, 3, 8, 5), (7, 3, 0, 10, 12, 5, 3, 7), .02, .45),
    (96,  54, (0, 8, 5, 3), (12, 7, 3, 5, 10, 7, 0, 3), .13, .12),
    (126, 45, (0, 5, 7, 3), (0, 3, 7, 5, 0, 10, 7, 12), .04, .60),
    (110, 52, (0, 3, 5, 8), (3, 7, 12, 10, 5, 7, 3, 0), .10, .36),
]

def render(index, score):
    bpm, root, chords, melody, swing, color = score
    beat = 60 / bpm
    mix = array('f', [0]) * round(32 * beat * RATE)
    rng = Random(570 + index)
    def note(at, duration, pitch, kind, gain):
        offset = round(at * beat * RATE)
        length = round(duration * beat * RATE)
        omega = 2*pi*440*2**((pitch-69)/12)
        prev = 0
        for j in range(length):
            t = j/RATE
            p = omega*t
            end = min(1, (length-j)/240)
            env = min(1,t*130)*end
            if kind == 'pad':
                v = (sin(p)+.3*sin(p*1.003)+.14*sin(2*p))*min(1,t*4)*min(1,(length-j)/5000)
            elif kind == 'bass':
                v = (sin(p)+.27*sin(2*p)*exp(-8*t))*exp(-3*t)
            elif kind == 'pluck':
                v = (sin(p+color*exp(-5*t)*sin(2*p))+.23*sin(3*p)*exp(-10*t))*exp(-6*t)
            elif kind == 'glass':
                v=(sin(p+.036*sin(17*t))+.32*sin(2.01*p)*exp(-4*t)+.1*sin(3.97*p))*exp(-2.3*t)
            elif kind == 'anvil':
                v=(sin(p)+.58*sin(2.62*p)+.32*sin(5.13*p))*exp(-11*t)
            elif kind == 'wind':
                v=(sin(p+.085*sin(t*31))+.15*sin(2*p))*min(1,t*8)*exp(-1.6*t)
            elif kind == 'pulse':
                v=(sin(p)+.29*sin(3*p)+.13*sin(5*p))*exp(-7*t)
            elif kind == 'kick':
                v = sin(2*pi*47*t+13*(1-exp(-35*t)))*exp(-14*t)
            else:
                noise = rng.uniform(-1,1)
                v = (noise-prev)*exp(-(48 if kind=='hat' else 24)*t)
                prev = noise
                if kind=='snare': v = .60*v+.33*sin(2*pi*176*t)*exp(-22*t)
            mix[(offset+j)%len(mix)] += gain*env*v
    for bar in range(8):
        start = bar*4
        tonic = root+chords[(bar//2)%4]
        for interval in (0,3,7):
            note(start,4.12,tonic+12+interval,'pad',.069)
        # Separate rhythmic fingerprints and a call / answer at each turn.
        if index==0:
            for k in (0,3,5,7):
                note(start+k*.5,.45,tonic+(12 if k%3 else 7),'pulse',.084)
        elif index==1:
            for k in (0,2,3):
                note(start+k,1.98,tonic+24+(7 if k==2 else 0),'glass',.091)
                note(start+k+.38,1.45,tonic+12,'glass',.045)
        elif index==2:
            for k in (0,1.75,2.5,3.25):
                note(start+k,.41,tonic+(12 if k<2 else 7),'anvil',.116)
        elif index==3:
            for k in (0,1.5,2.5):
                note(start+k,1.62,tonic+19+((0,3,5,7)[(int(k)+bar)%4]),'wind',.115)
        else:
            for k in (0,.75,1.5,2.25,3):
                note(start+k,1.38,tonic+24+melody[(7-int(2*k)+bar)%8],'glass',.077)
                note(start+k+.22,.28,tonic,'pulse',.054)
        for tick in range(8):
            pos=start+tick*.5+(swing if tick%2 else 0)
            note(pos,.19,0,'hat',(.04 if tick%2 else .024)*(.48 if index in (1,3) else 1))
            if tick in (0,4) or (bar%2 and tick==7):
                note(pos,.52,0,'kick',(.42,.21,.44,.25,.31)[index])
            if tick in (2,6):note(pos,.36,0,'snare',.14)
            if tick in (0,3,4,6):
                note(pos,.60,tonic-12+(7 if tick==6 else 0),'bass',.29)
            if (tick+index+bar)%3!=1:
                pitch=tonic+12+melody[(tick+bar//2)%8]+(12 if bar==7 and tick>=6 else 0)
                note(pos,.95,pitch,'pluck',(.154,.098,.122,.112,.097)[index])
                note(pos+.75,.72,pitch,'pluck',.045)
    pcm = array('h',(round(28000*tanh(v*1.4)) for v in mix))
    # PCM/WAV also works on browsers without the media codecs Unity uses for AudioClips.
    web_dir=Path(__file__).resolve().parents[1]/'web'/'runner'
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-hide_banner','-loglevel','error','-y',
                    '-f','s16le','-ar',str(RATE),'-ac','1','-i','pipe:0','-ar','16000','-c:a','pcm_s16le',
                    str(web_dir/f'vault-score-{index+1}.wav')],input=pcm.tobytes(),check=True)
    if '--web-only' in sys.argv:return
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-hide_banner','-loglevel','error','-y',
                    '-f','s16le','-ar',str(RATE),'-ac','1','-i','pipe:0','-c:a','libvorbis',
                    '-q:a','4',str(DEST/f'VaultMusic{index+1}.ogg')],input=pcm.tobytes(),check=True)

if __name__ == '__main__':
    for index,score in enumerate(SCORES):
        render(index,score)
