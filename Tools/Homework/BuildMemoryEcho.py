"""Create a fading temporary memory echo from a locally synthesized question."""
import array
from pathlib import Path
import wave
ROOT = Path(__file__).resolve().parents[2]
with wave.open(str(ROOT/'Temp/HomeworkIntegration/MemoryEchoDry.wav'),'rb') as src:
    rate, channels, width = src.getframerate(), src.getnchannels(), src.getsampwidth()
    assert channels == 1 and width == 2, 'Expected mono PCM16 synthesis'
    dry = array.array('h',src.readframes(src.getnframes()))
# Shorten trailing silence so the end fades within the chapter card.
last = next((i for i in range(len(dry)-1,-1,-1) if abs(dry[i]) > 100),len(dry)-1)
dry = dry[:last+1]
length = min(int(rate*3.2),len(dry)+int(rate*.6))
output = array.array('h')
for i in range(length):
    value = 0
    for delay,gain in [(0,.42),(.22,.24),(.44,.12)]:
        j=i-int(delay*rate)
        if 0 <= j < len(dry): value += dry[j]*gain
    envelope = min(1,i/(rate*.05))*max(0,1-i/max(1,length-1))**.65
    output.append(round(max(-32767,min(32767,value*envelope))))
target=ROOT/'Assets/Audio/Prototype/Homework/Conversation/MemoryEcho_TEMP.wav'
with wave.open(str(target),'wb') as out:
    out.setparams((1,2,rate,0,'NONE','not compressed'));out.writeframes(output.tobytes())
print('Wrote fading memory echo:',len(output)/rate,'seconds')
