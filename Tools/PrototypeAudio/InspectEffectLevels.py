import math
import wave
from pathlib import Path
import numpy as np
root = Path(__file__).resolve().parents[2]
for name in ['PhoneVibration','Sneeze','ClockTick','CarMusic','InnerHumming']:
    with wave.open(str(root/'Assets/Audio/Sequence8'/(name+'.wav')), 'rb') as wav:
        values = np.frombuffer(wav.readframes(wav.getnframes()), dtype=np.int16).astype(float)/32768
        peak = max(abs(values))
        print(name, 'peak dB',round(20*math.log10(peak),2),'RMS dB',round(20*math.log10(np.sqrt(np.mean(values**2))),2))
