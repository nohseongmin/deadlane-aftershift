"""Pack the original mono SFX masters into 16-byte PlayStation ADPCM sound units."""
import math
import struct
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile

PROJECT = Path(__file__).resolve().parents[1]
RES = PROJECT / "Assets/Resources/Sfx"
MASTERS = PROJECT / "SourceArt/SfxMasters"
FILTERS = ((0, 0), (60, 0), (115, -52), (98, -55), (122, -60))
LOOPS = {"wind", "street", "skid", "jet"}


def prepare(name, source, sr, rate):
    t = np.arange(len(source)) / sr
    if name.startswith("rpm"):
        rpm = int(name[3:])
        # A four-stroke exhaust pulse and the short intake resonance sit under the sampled engine.
        phase = np.arange(len(t))/len(t)*round(len(t)/sr*rpm/30)
        pulse = np.exp(-8*(phase%1))-.125
        x = .66*source+.34*np.tanh(2.3*pulse)+.075*np.sin(2*np.pi*phase)
    elif name=="skid":
        x=.66*source+.16*np.sin(2*np.pi*1330*t+1.9*np.sin(2*np.pi*31*t))*(.65+.35*np.sin(2*np.pi*9*t))
    elif name.startswith(("ram","gun")) or name in ("crash","land"):
        x=.88*source+.32*np.sin(2*np.pi*(51*t+.75*(1-np.exp(-65*t))))*np.exp(-31*t)
    elif name in ("nav","confirm","cancel","shift","alarm"):
        x=.86*source+.17*np.sin(2*np.pi*1670*t)*np.exp(-75*t)
    else:x=source
    divisor=math.gcd(sr,rate)
    x=signal.resample_poly(x,rate//divisor,sr//divisor,window=("kaiser",8.2))
    return np.clip(np.rint(x*32767),-32768,32767).astype(np.int32)


def encode(samples, loop):
    units = bytearray()
    old = older = 0
    for start in range(0,len(samples),28):
        block=samples[start:start+28]
        block=np.pad(block,(0,28-len(block)),mode="edge")
        prev=np.r_[old,block[:-1]]
        prev2=np.r_[older,old,block[:-2]]
        residuals=[block-((prev*a)>>6)-((prev2*b)>>6) for a,b in FILTERS]
        idx=0 if start==0 else int(np.argmin([np.max(np.abs(r)) for r in residuals]))
        peak=int(np.max(np.abs(residuals[idx])))
        step=1<<min(12,max(0,int(math.ceil(math.log2(max(1,peak/7))))))
        shift=12-(step.bit_length()-1)
        flags=(6 if start==0 and loop else 0) | ((3 if loop else 1) if start+28>=len(samples) else 0)
        units.extend([(idx<<4)|shift, flags])
        a,b=FILTERS[idx]; nibbles=[]
        for sample in block:
            prediction=((old*a)>>6)+((older*b)>>6)
            n=max(-8,min(7,round((int(sample)-prediction)/step)))
            older,old=old,max(-32768,min(32767,prediction+n*step))
            nibbles.append(n&15)
        units.extend(nibbles[i]|(nibbles[i+1]<<4) for i in range(0,28,2))
    return units


def main():
    files=sorted(MASTERS.glob("*.wav"))
    if not files:raise RuntimeError("No original SFX masters found")
    out=bytearray(b"SPU1"+struct.pack("<I",len(files)))
    for f in files:
        key=f.stem; sr,pcm=wavfile.read(f)
        if pcm.ndim!=1 or pcm.dtype!=np.int16:raise ValueError(f"Expected mono PCM16: {f}")
        rate=11025 if key in ("street","wind") else 14700 if key.startswith(("ram","rpm")) else 22050
        x=prepare(key,pcm.astype(np.float64)/32768,sr,rate)
        blocks=encode(x,key in LOOPS or key.startswith("rpm"))
        text=key.encode("ascii")
        out+=struct.pack("<B",len(text))+text+struct.pack("<III",rate,len(x),len(blocks))+blocks
    (RES/"engineBank.bytes").write_bytes(out)
    print(f"{len(files)} original effects, {len(out):,} packed bytes")


if __name__=="__main__":main()
