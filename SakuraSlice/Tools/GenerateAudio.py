"""Produce original loopable instrumental music and varied game sound effects."""
from pathlib import Path
import json
import math
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "Resources" / "SakuraSlice" / "Audio"
OUT.mkdir(parents=True, exist_ok=True)
SR = 32_000
rng = np.random.default_rng(826)


def time(seconds):
    return np.arange(round(seconds * SR), dtype=np.float64) / SR


def hz(midi):
    return 440.0 * 2 ** ((midi - 69.0) / 12.0)


def tone(midi, duration, decay=0.38, kind="bell"):
    t = time(duration)
    f = hz(midi)
    attack = np.minimum(t / 0.013, 1)
    release = np.minimum(np.maximum((duration - t) / 0.045, 0), 1)
    env = attack * release * np.exp(-t / decay)
    if kind == "pluck":
        signal = (np.sin(2*np.pi*f*t) + .28*np.sin(4*np.pi*f*t + .1)
                  + .08*np.sin(6*np.pi*f*t)) * env
    elif kind == "warm":
        signal = (.82*np.sin(2*np.pi*f*t) + .12*np.sin(4*np.pi*f*t) +
                  .045*np.sin(6*np.pi*f*t)) * env
    else:
        signal = (.72*np.sin(2*np.pi*f*t) + .2*np.sin(2*np.pi*f*2.01*t) *
                  np.exp(-t/.22) + .1*np.sin(2*np.pi*f*3.02*t) * np.exp(-t/.12)) * env
    return signal


def sweep(start, end, duration, amplitude=.7):
    t = time(duration)
    phase = 2*np.pi*(start*t+(end-start)*t*t/(2*duration))
    envelope = np.minimum(1,t/.008)*np.maximum(0,1-t/duration)**1.7
    return np.sin(phase)*envelope*amplitude


def noise(duration, decay=.12, smoothing=8):
    t = time(duration)
    n = rng.normal(0, 1, len(t))
    n = np.convolve(n, np.ones(smoothing)/smoothing, mode="same")
    return n * np.exp(-t/decay) * np.minimum(t/.006, 1) * np.minimum(1,(duration-t)/.012)


def place(dest, sample, at, gain=1., pan=0., wrap=False):
    left = math.sqrt((1-pan)*.5)
    right = math.sqrt((1+pan)*.5)
    start = round(at*SR)
    if wrap:
        ids = (np.arange(len(sample))+start) % len(dest)
        np.add.at(dest[:,0],ids,sample*gain*left)
        np.add.at(dest[:,1],ids,sample*gain*right)
    else:
        end = min(len(dest),start+len(sample))
        n = end-start
        if n > 0:
            dest[start:end,0] += sample[:n]*gain*left
            dest[start:end,1] += sample[:n]*gain*right


def write(name, samples, limit=.83):
    peak = np.max(np.abs(samples)) or 1.
    # Preserve the original relative dynamics of quiet sounds.
    if peak > limit:
        samples = samples * (limit/peak)
    pcm = np.asarray(np.clip(samples,-1,1)*32767,dtype="<i2")
    with wave.open(str(OUT/(name+".wav")), "wb") as f:
        f.setnchannels(1 if len(pcm.shape)==1 else pcm.shape[1])
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())


# A complete eight-bar motif developing into an answer, with warm plucks,
# a soft bell melody and quiet brushed offbeats. No prerecorded samples.
beat = 60/88
bars = 16
duration = bars*4*beat
music = np.zeros((round(duration*SR),2))
chords = [
    (57,64,68,71), (54,61,64,69), (50,57,61,66), (52,59,63,68),
    (57,64,69,73), (55,62,66,71), (54,61,66,69), (52,59,64,68),
]
melody = [
    (69,73,76,78,76,73), (71,73,69,66), (66,69,73,71,69),
    (68,71,76,73), (81,78,76,73,69), (71,74,78,76), (73,69,66,69),
    (68,71,73,76,73), (76,73,69,73), (78,76,73,69),
    (66,69,71,73,69), (68,71,73,68), (81,78,76,73),
    (74,71,69,71), (73,76,73,69,66), (71,68,73,69),
]
for bar in range(bars):
    base = 4*bar*beat
    chord = chords[bar % len(chords)]
    place(music,tone(chord[0]-12,beat*2.3, .82, "warm"),base,.19,-.15,True)
    place(music,tone(chord[0]-5,beat*1.6,.67,"warm"),base+beat*2,.13,.12,True)
    for j,n in enumerate((0,1,2,3,1,2,3,2)):
        place(music,tone(chord[n],.88,.29,"pluck"),base+j*beat*.5,.085,
              -.36 if j%2==0 else .36,True)
    for j,n in enumerate(melody[bar]):
        at = base + (j*3.5/max(1,len(melody[bar])-1))*beat
        s = tone(n, .94,.42,"bell")
        place(music,s,at,.15,.2,True)
        place(music,s,at+.08,.023,-.45,True)
    for j in (1,3):
        place(music,noise(.13,.054,12),base+j*beat+.035,.06,-.25,True)
write("music", music, .76)

for i in range(3):
    write("step"+str(i), .48*noise(.105,.055,18) + .09*sweep(180+i*17,80,.105), .6)
for i,n in enumerate((76,78,81)):
    t = np.zeros((round(.32*SR),2))
    place(t,tone(n,.27,.12),0,.53)
    place(t,tone(n+7,.2,.10),.075,.26,.22)
    write("pickup"+str(i),t)

def chord_effect(name, notes, interval=.09, decay=.22, duration=.65):
    sound = np.zeros((round(duration*SR),2))
    for i,n in enumerate(notes):
        place(sound,tone(n,duration-i*interval,decay),i*interval,.36,(-1)**i*.2)
    write(name,sound)

chord_effect("register",[67,74,79],.08,.19,.54)
chord_effect("coin",[81,85,88],.055,.18,.45)
chord_effect("serve",[74,78,81],.075,.20,.55)
chord_effect("happy",[76,81,78],.10,.17,.6)
chord_effect("upgrade",[69,73,76,81,85],.10,.30,.95)
chord_effect("door",[78,73],.19,.30,.77)
chord_effect("rush",[73,76,81,83,85,88],.085,.36,1.02)
chord_effect("clean",[79,83,88],.07,.13,.46)
write("ui", .31*sweep(530,360,.10)+.06*noise(.10,.03,5))
write("oven", .19*noise(.38,.18,20)+.12*sweep(155,88,.38))
write("impatient",.23*sweep(390,270,.28))

print(f"Generated {len(list(OUT.glob('*.wav')))} original PCM clips including a {duration:.1f}s loop.")
