"""Build the three original APEX Sessions masters. Requires numpy and ffmpeg.
The exported Ogg files are checked in so Unity imports the project without this tool.
The optional Blue Hour spoken stems are rendered from the original lines on Windows.
Usage: python Tools/compose-sessions.py OUTPUT SCRATCH --ffmpeg PATH_TO_FFMPEG
"""
import argparse
import math
from pathlib import Path
import subprocess
import wave
import numpy as np

RATE = 32000
TAU = 2 * math.pi
LYRICS = [
    "Streetlights fold into the glass.",
    "Stay with me, just past the blue.",
    "The river holds the last of the light.",
    "One more turn before the morning.",
    "Windows down. The city breathes.",
    "Leave the last light in the rear view.",
]
# Beat positions land on the downbeat following the pickups. The selector and
# lyric cue table in SessionPlayback.cs use these same eight phrase starts.
VOCALS = [(14,0), (22,1), (38,2), (46,3), (70,4), (78,5), (94,0), (102,1)]

def write_voice_stems(directory):
    if all((directory / f"blue-voice-{i}.wav").exists() for i in range(len(LYRICS))):
        return
    script = """
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$v = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $v.SelectVoice('Microsoft Zira Desktop')
    $v.Rate = -1
    $v.Volume = 95
"""
    for i, line in enumerate(LYRICS):
        path = str(directory / f"blue-voice-{i}.wav").replace("'", "''")
        script += f"$v.SetOutputToWaveFile('{path}')\n$v.Speak('{line}')\n$v.SetOutputToNull()\n"
    script += "} finally { $v.Dispose() }"
    subprocess.run(["powershell.exe","-NoProfile","-Command",script],check=True)

def seconds_grid(seconds):
    return np.arange(max(1,round(seconds*RATE))) / RATE

def pitch(note):
    return 440 * 2 ** ((note-69)/12)

def taper(t, attack, release):
    return np.minimum(1,t/attack) * np.minimum(1,(t[-1]-t)/release)

class Song:
    def __init__(self, bpm, bars, seed):
        self.beat = 60 / bpm
        self.bars = bars
        self.rng = np.random.default_rng(seed)
        self.bus = np.zeros((round((bars*4*self.beat+1.4)*RATE),2),np.float32)
        self.cache = {}

    def add(self, at, mono, gain, pan=0):
        start = int(at*self.beat*RATE)
        size = min(len(mono),len(self.bus)-start)
        if size <= 0:
            return
        stereo = (math.sqrt((1-pan)/2), math.sqrt((1+pan)/2))
        for ch in range(2):
            self.bus[start:start+size,ch] += mono[:size] * gain * stereo[ch]

    def note(self, voice,note,beats):
        key=(voice,note,beats)
        if key in self.cache:
            return self.cache[key]
        length=beats*self.beat
        t=seconds_grid(length)
        f=pitch(note)
        phase=TAU*f*t
        if voice=="keys":
            tremolo=.88+.12*np.sin(TAU*4.4*t)
            mod=1.6*np.exp(-t*5)*np.sin(phase*2.002)
            body=(np.sin(phase+mod)+.20*np.sin(phase*2.994+.45*np.sin(phase)))*np.exp(-t*1.85)*tremolo
            envelope=taper(t,.018,.11)
        elif voice=="pad":
            body=(np.sin(phase*.998)+np.sin(phase*1.002)+.27*np.sin(phase*2))/2.27
            envelope=taper(t,.40,.48)
        elif voice=="bass":
            body=np.sin(phase+.5*np.exp(-t*10)*np.sin(phase*2))+.20*np.sin(2*phase)*np.exp(-t*4)
            envelope=taper(t,.008,.064)*np.exp(-1.6*t)
        elif voice=="bell":
            body=np.sin(phase+1.95*np.exp(-t*5.2)*np.sin(phase*2.71))+.13*np.sin(phase*2.0)
            envelope=taper(t,.009,.05)*np.exp(-t*3.8)
        else:
            body=np.sin(phase+.62*np.sin(phase*2))+.19*np.sin(phase*3)
            envelope=taper(t,.015,.09)*np.exp(-t*3)
        result=(body*envelope).astype(np.float32)
        self.cache[key]=result
        return result

    def hit(self,kind):
        if kind=="kick":
            t=seconds_grid(.29)
            phase=TAU*(48*t+5.4*(1-np.exp(-32*t)))
            return (np.sin(phase)*np.exp(-t*16)+.035*self.rng.normal(size=t.size)*np.exp(-t*210))*taper(t,.001,.012)
        length={"rim":.15,"hat":.064,"open":.21,"brush":.27}[kind]
        t=seconds_grid(length)
        noise=self.rng.normal(size=t.size)
        if kind=="rim":
            colour=.52*np.diff(noise,prepend=noise[0])+.43*np.sin(TAU*185*t)*np.exp(-t*26)
            env=(np.exp(-t*33)+.38*np.exp(-((t-.022)/.009)**2))
        elif kind=="brush":
            colour=.42*noise+.24*np.diff(noise,prepend=noise[0])
            env=np.minimum(1,t/.027)*np.exp(-t*16)
        else:
            colour=.38*np.diff(noise,prepend=noise[0])+.15*np.sin(TAU*7293*t)
            env=np.exp(-t*(64 if kind=="hat" else 22))
        return colour*env*taper(t,.001,.012)

    def export(self, stem, scratch, outdir, ffmpeg):
        # Cross-channel room reflections keep the stereo field open behind the dry vocal.
        mixed=self.bus.copy()
        for time, gain in ((.087,.055),(.181,.035),(.307,.025)):
            delay=round(RATE*time)
            mixed[delay:]+=self.bus[:-delay,::-1]*gain
        ramp=round(RATE*1.2)
        mixed[-ramp:]*=np.linspace(1,0,ramp)[:,None]
        mixed=np.tanh(mixed*1.18)
        peak=max(.01,float(np.abs(mixed).max()))
        pcm=(mixed*.88/peak*32767).astype("<i2")
        raw=scratch/(stem+".wav")
        with wave.open(str(raw),"wb") as out:
            out.setparams((2,2,RATE,0,"NONE","not compressed"))
            out.writeframes(pcm.tobytes())
        subprocess.run([ffmpeg,"-hide_banner","-loglevel","error","-y","-i",str(raw),"-map_metadata","-1","-c:a","libvorbis","-q:a","5",str(outdir/(stem+".ogg"))],check=True)
        print(f"{stem}: {len(pcm)/RATE:.2f}s, peak {20*math.log10(np.abs(pcm).max()/32767):.1f} dBFS")

def score(stem,bpm,bars,roots,quality,seed,scratch,outdir,ffmpeg):
    song=Song(bpm,bars,seed)
    beat=song.beat
    for bar in range(bars):
        root=roots[(bar//2)%len(roots)]
        chord=quality[(bar//2)%len(quality)]
        start=bar*4
        intro=bar<2
        breakbar=bars//2<=bar<bars//2+2
        outro=bar>=bars-2
        airy=stem=="RainOnGlass"
        kinetic=stem=="FoundryLine"
        if bar%2==0:
            for j,offset in enumerate(chord):
                song.add(start+.035*j, song.note("pad",root+24+offset,7.9), (.053 if airy else .041),(-.65,-.23,.27,.65)[j])
        for position in ((0,2.5) if airy else (0,1.5,3) if kinetic else (.5,2.75)):
            for j,offset in enumerate(chord):
                song.add(start+position+.023*j, song.note("keys",root+24+offset,1.7), (.13 if airy else .087),(-.51,-.12,.21,.57)[j])
        if not intro and not breakbar and not outro:
            kick_positions=(0,2.5) if airy else (0,1.75,2.5,3.5) if kinetic else (0,2,2.75)
            for position in kick_positions: song.add(start+position,song.hit("kick"),.69 if kinetic else .53)
            for position in ((2,) if airy or not kinetic else (1,3)):
                song.add(start+position+.018,song.hit("brush" if airy else "rim"),.23 if airy else .38,.06)
            for h in range(8):
                if airy and h%2: continue
                position=.5*h+(.034 if h%2 else 0)
                song.add(start+position,song.hit("open" if h==7 and bar%4==3 else "hat"),(.11 if h%2 else .16)*song.rng.uniform(.7,1),(-.27 if h%2 else .24))
            for pos,offset in ((0,0),(1.5,0),(2.5,7),(3.5,12)) if kinetic else ((0,0),(2.5,7)):
                song.add(start+pos,song.note("bass",root+offset,.86 if kinetic else 1.45),.42)
        if (not intro and bar%2==1) or outro:
            motifs=([7,12,10,5],[0,3,7,10],[7,5,3,0]) if kinetic else ([12,7,10,5],[3,7,12,10],[7,5,0,3])
            motif=motifs[(bar//2)%3]
            for idx,offset in enumerate(motif):
                pos=start+(.5 if airy else .25)+idx*.78
                sound=song.note("bell" if airy or kinetic else "pluck",root+36+offset,1.18)
                pan=(-.32,.24,-.16,.32)[idx]
                song.add(pos,sound,.13 if kinetic else .10,pan)
                song.add(pos+.75,sound,.038,-pan)
    if stem=="BlueHour":
        write_voice_stems(scratch)
        for when,idx in VOCALS:
            with wave.open(str(scratch/f"blue-voice-{idx}.wav"),"rb") as source:
                assert source.getsampwidth()==2 and source.getnchannels()==1
                rate=source.getframerate()
                speech=np.frombuffer(source.readframes(source.getnframes()),dtype="<i2").astype(float)/32768
            # Trim SAPI file padding, retain all audible consonants and respirations.
            active=np.flatnonzero(np.abs(speech)>.004)
            speech=speech[max(0,active[0]-round(.025*rate)):min(len(speech),active[-1]+round(.10*rate))]
            take=np.interp(np.arange(round(len(speech)*RATE/rate))*rate/RATE,np.arange(len(speech)),speech)
            take=np.tanh(take*2.5)*.85
            song.add(when,take,.94)
            song.add(when+.53,take,.095,-.48)
            print(f"Vocal {idx} {when*beat:.3f} .. {when*beat+len(take)/RATE:.3f}")
    song.export(stem,scratch,outdir,ffmpeg)

if __name__=="__main__":
    args=argparse.ArgumentParser()
    args.add_argument("output",type=Path); args.add_argument("scratch",type=Path)
    args.add_argument("--ffmpeg",default="ffmpeg")
    a=args.parse_args()
    a.scratch.mkdir(parents=True,exist_ok=True)
    a.output.mkdir(parents=True,exist_ok=True)
    args_common=(a.scratch,a.output,a.ffmpeg)
    score("BlueHour",96,30,(38,34,41,36),((0,3,7,10),(0,4,7,11),(0,4,7,9),(0,4,7,10)),119,*args_common)
    score("FoundryLine",124,36,(35,38,33,31),((0,3,7,10),(0,4,7,9),(0,4,7,9),(0,4,7,11)),190,*args_common)
    score("RainOnGlass",78,24,(40,36,43,38),((0,3,7,10),(0,4,7,11),(0,4,7,11),(0,4,7,9)),217,*args_common)
