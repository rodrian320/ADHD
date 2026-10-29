"""Reproducible placeholder effects and a hummed original five-note melody.
Humming uses a voiced period from the synthetic Zira 'Hmm' recording, not a sine beep.
No third-party music or recordings are used.
"""
import json
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy import signal

folder = Path(__file__).resolve().parents[2] / 'Assets' / 'Audio' / 'Sequence8'
rate = 44100
rng = np.random.RandomState(8)

def read(name):
    sr, data = wavfile.read(str(folder / (name + '.wav')))
    x = data.astype(float) / 32768
    if x.ndim > 1: x = x.mean(axis=1)
    return signal.resample_poly(x, rate, sr)

def write(name, data, peak=.72):
    data = np.asarray(data)
    data *= peak / max(.001, np.max(np.abs(data)))
    wavfile.write(str(folder / (name + '.wav')), rate, (data * 32767).astype(np.int16))

write('GameConversation', np.concatenate([read('ChatA'), np.zeros(int(.3*rate)), read('ChatB')]))

# Extract a stable voiced cycle near the strongest portion of 'Hmm'.
seed = read('HumSeed')
window = int(.09*rate)
centers = range(window, len(seed)-window, window//2)
center = max(centers, key=lambda c: np.mean(seed[c-window//2:c+window//2]**2))
part = seed[center-window//2:center+window//2]
ac = signal.fftconvolve(part, part[::-1], mode='full')[len(part)-1:]
lo, hi = int(rate/380), int(rate/120)
period = lo + np.argmax(ac[lo:hi])
cycle = seed[center:center+period].copy()
cycle -= np.linspace(cycle[0], cycle[-1], len(cycle))
cycle /= max(.001, np.max(np.abs(cycle)))
notes = [(293.665,.48),(329.628,.48),(391.995,.58),(369.994,.48),(293.665,.72)]
hum, melody = [], []
for freq, duration in notes:
    t = np.arange(int(duration*rate))/rate
    phase = np.cumsum(freq*(1+.005*np.sin(2*np.pi*5*t)))/rate
    voice = np.interp((phase % 1)*len(cycle), np.arange(len(cycle)+1), np.r_[cycle,cycle[0]])
    env = np.minimum(1, t/.045)*np.minimum(1,(duration-t)/.085)
    hum.extend(voice*env)
    tone = np.sin(2*np.pi*freq*t) + .28*np.sin(2*np.pi*2*freq*t) + .12*np.sin(2*np.pi*3*freq*t)
    melody.extend(tone*env*.35)
write('InnerHumming', np.r_[np.zeros(int(.08*rate)), hum, np.zeros(int(.12*rate))])
motif = np.array(melody)
music = np.tile(np.r_[motif,np.zeros(int(.26*rate))], 5)
t = np.arange(len(music))/rate
beat = t % .5
music += .2*np.sin(2*np.pi*(60*beat + 12*(1-np.exp(-beat*20))))*np.exp(-beat*20)
write('CarMusic', music)

t = np.arange(int(3.2*rate))/rate
gate = ((t>.15)&(t<.75)) | ((t>1.15)&(t<1.75)) | ((t>2.15)&(t<2.75))
buzz = (np.sin(2*np.pi*95*t) + .35*np.sin(2*np.pi*190*t))*gate
buzz = signal.lfilter([.08], [1,-.92], buzz)
write('PhoneVibration', buzz)

t = np.arange(rate)/rate
tick = rng.normal(0,1,rate)*np.exp(-t*110)*np.sin(2*np.pi*2400*t)
write('ClockTick', tick)

t = np.arange(int(1.5*rate))/rate
noise = rng.normal(0,1,len(t))
air = signal.lfilter([1,-.88],[1], noise)
inhale = .15*np.exp(-((t-.22)/.16)**2)
burst = 1.1*np.exp(-((t-.55)/.055)**2) + .55*np.exp(-((t-.72)/.10)**2)
voiced = np.sin(2*np.pi*(155*t+5*np.sin(2*np.pi*2*t))) * np.exp(-((t-.85)/.14)**2)
write('Sneeze', air*(inhale+burst)+.18*voiced)

catalog = {}
for path in folder.glob('*.wav'):
    sr, x = wavfile.read(str(path))
    catalog[path.stem] = {'seconds':round(len(x)/sr,3), 'peak':round(float(np.max(np.abs(x.astype(float))))/32768,3)}
(Path(__file__).parent/'step8-audio-report.json').write_text(json.dumps(catalog,indent=2),encoding='utf8')
print(json.dumps({'seedPitchHz':round(rate/period,1),'hummingSeconds':catalog['InnerHumming']['seconds'], 'clips':len(catalog)}))
