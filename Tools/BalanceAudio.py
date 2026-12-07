"""Balance referenced playback WAVs; retain source takes, GUIDs and exact durations.

Usage: python Tools/BalanceAudio.py --inventory .utmp/audio-before.json --ffmpeg PATH
Stages and measures every output before installing. Original WAVs are backed up
under .utmp/AudioBalance/original; reports live in Tools/AudioBalanceReport.json.
Requires FFmpeg with loudnorm. No Unity import settings are changed.
"""
import argparse, concurrent.futures, hashlib, json, math, re, shutil, struct, subprocess
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
EFFECTS={
 'ClockTick.wav':-29,'PhoneVibration.wav':-26,'CarMusic.wav':-26,
 'Sneeze.wav':-24,'InnerHumming.wav':-24,'TVLaughter.wav':-26,
 'DogAndCar.wav':-24,'Knock.wav':-26,'PassingCar.wav':-26,
 'InnerThought.wav':-24,'PenScratch_TEMP.wav':-28,'MemoryEcho.wav':-29,
}

def wav_info(path):
    raw=path.read_bytes(); assert raw[:4]==b'RIFF' and raw[8:12]==b'WAVE',path
    pos=12;fmt=None;size=None
    while pos+8<=len(raw):
        tag,n=struct.unpack_from('<4sI',raw,pos);pos+=8
        if tag==b'fmt ':fmt=struct.unpack_from('<HHIIHH',raw,pos)
        if tag==b'data':size=n
        pos+=n+(n%2)
    assert fmt and size is not None
    return dict(format=fmt[0],channels=fmt[1],rate=fmt[2],bits=fmt[5],frames=size//fmt[4])

def run(ff,args):
    return subprocess.run([ff,'-hide_banner','-nostats','-threads','1']+args,capture_output=True,text=True,check=True)

def measure(ff,path):
    result=run(ff,['-i',str(path),'-af','loudnorm=I=-20:TP=-3:LRA=11:print_format=json','-f','null','-'])
    return json.loads(re.search(r'\{\s*"input_i".*?\}',result.stderr,re.S)[0])

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--inventory',required=True);parser.add_argument('--ffmpeg',required=True)
    args=parser.parse_args();inventory=json.loads((ROOT/args.inventory).read_text())
    workspace=ROOT/'.utmp/AudioBalance';backup=workspace/'original';staged=workspace/'staged'
    def process(c):
        path=ROOT/c['path'];relative=path.relative_to(ROOT/'Assets');original=backup/relative;out=staged/relative
        original.parent.mkdir(parents=True,exist_ok=True);out.parent.mkdir(parents=True,exist_ok=True)
        if not original.exists():shutil.copy2(path,original)
        before=measure(args.ffmpeg,original);info=wav_info(original)
        target=EFFECTS.get(path.name,-20);kind='effect' if path.name in EFFECTS else 'speech'
        peak=-3 if kind=='speech' else -6
        if kind=='effect':
            gain=min(target-float(before['input_i']),peak-float(before['input_tp']))
            filter='volume='+str(gain)+'dB'
        else:
            filter=(f'loudnorm=I={target}:TP={peak}:LRA=11:linear=true:'
                    f'measured_I={before["input_i"]}:measured_TP={before["input_tp"]}:'
                    f'measured_LRA={before["input_lra"]}:measured_thresh={before["input_thresh"]}:'
                    f'offset={before["target_offset"]}')
        # Resample before sample-count trimming, preserving every timeline boundary.
        filter+=f',aresample={info["rate"]},apad,atrim=end_sample={info["frames"]}'
        codec='pcm_f32le' if info['format']==3 else 'pcm_s16le'
        run(args.ffmpeg,['-y','-i',str(original),'-af',filter,'-ar',str(info['rate']),'-ac',str(info['channels']),'-c:a',codec,str(out)])
        after=measure(args.ffmpeg,out)
        # Very short phrases can be peak-limited by loudnorm before they reach
        # their integrated target. Correct with a brief, oversampled peak limiter.
        for attempt in range(3):
            delta=target-float(after['input_i'])
            if kind!='speech' or abs(delta)<=.5:break
            intermediate=out.with_suffix('.pass.wav');shutil.copyfile(out,intermediate)
            correction=(f'aresample={info["rate"]*4},volume={delta}dB,'
                        f'alimiter=limit=0.668344:attack=5:release=80:level=false:latency=true,'
                        f'aresample={info["rate"]},apad,atrim=end_sample={info["frames"]}')
            run(args.ffmpeg,['-y','-i',str(intermediate),'-af',correction,'-ar',str(info['rate']),'-ac',str(info['channels']),'-c:a',codec,str(out)])
            intermediate.unlink();after=measure(args.ffmpeg,out)
        final=wav_info(out)
        assert all(final[k]==info[k] for k in ['channels','rate','frames']),path
        # Short lines can deviate slightly from integrated-LUFS target due to gating.
        if kind=='speech':
            assert abs(float(after['input_i'])-target)<=1.5,(path,target,after)
        else:
            # Sparse clicks may remain quieter to respect the transient peak ceiling.
            assert float(after['input_i'])<=target+.5,(path,target,after)
        assert float(after['input_tp'])<=peak+.15,(path,after)
        return dict(path=c['path'],kind=kind,targetLUFS=target,beforeLUFS=float(before['input_i']),
                    afterLUFS=float(after['input_i']),beforeTruePeak=float(before['input_tp']),afterTruePeak=float(after['input_tp']),
                    frames=info['frames'],sampleRate=info['rate'],channels=info['channels'],
                    beforeSha256=hashlib.sha256(original.read_bytes()).hexdigest(),sha256=hashlib.sha256(out.read_bytes()).hexdigest())
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:results=list(pool.map(process,inventory['clips']))
    # All files passed validation; keep their existing .meta and source recordings.
    for item in results:
        target=ROOT/item['path'];shutil.copyfile(staged/target.relative_to(ROOT/'Assets'),target)
    report=dict(voiceTargetLUFS=-20,voiceTruePeakCeilingDBTP=-3,backup=backup.relative_to(ROOT).as_posix(),clips=results)
    (ROOT/'Tools/AudioBalanceReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('Installed',len(results),'balanced clips; original frame counts, rates and channels preserved.')
    for kind in ['speech','effect']:
        rows=[r for r in results if r['kind']==kind];print(kind,len(rows),'LUFS range',min(x['afterLUFS'] for x in rows),max(x['afterLUFS'] for x in rows))

if __name__=='__main__':main()
