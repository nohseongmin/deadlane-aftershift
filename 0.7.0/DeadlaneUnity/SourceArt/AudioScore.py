"""Render the original AFTERSHIFT arrangements and sound bank. Requires numpy, scipy, soundfile."""
from functools import lru_cache
from pathlib import Path
import uuid

import numpy as np
import soundfile as sf
from scipy import signal

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Sfx"
RATE = 32000
TAU = 2 * np.pi
RNG = np.random.default_rng(64099)


def clock(seconds):
    return np.arange(round(seconds * RATE), dtype=np.float32) / RATE


def band(x, low, high):
    return signal.sosfilt(signal.butter(2, [low, high], fs=RATE, btype="bandpass", output="sos"), x)


def edge(x, attack=.003, release=.025):
    for at_end, seconds in [(False, attack), (True, release)]:
        n = min(len(x), max(1, round(seconds * RATE)))
        gain = np.linspace(0, 1, n)
        if x.ndim==2:gain=gain[:,None]
        if at_end:
            x[-n:] *= gain[::-1]
        else:
            x[:n] *= gain
    return x


def finish(x, peak=.83):
    x = x - np.mean(x, axis=0)
    return (x * (peak / max(np.max(np.abs(x)), 1e-6))).astype(np.float32)


def store(name, x, music=False):
    directory = OUT if music else Path(__file__).resolve().parent/"SfxMasters"
    directory.mkdir(parents=True,exist_ok=True)
    path = directory / (name + (".mp3" if music else ".wav"))
    sf.write(path, x, RATE, **({"compression_level": .42} if music else {"subtype": "PCM_16"}))
    meta = Path(str(path) + ".meta")
    if music and not meta.exists():
        template = (OUT / "music.mp3.meta").read_text()
        lines = [("guid: " + uuid.uuid4().hex) if s.startswith("guid:") else s for s in template.splitlines()]
        meta.write_text("\n".join(lines) + "\n")


@lru_cache(maxsize=512)
def voice(kind, note, seconds):
    t = clock(seconds)
    f = 440 * 2 ** ((note - 69) / 12)
    phase = TAU * f * t
    if kind == "bass":
        x = np.sin(phase) + .46*np.sin(2*phase) + .16*np.sin(3*phase) + .09*np.sin(5*phase)*np.exp(-14*t)
        x *= .5 + .5*np.exp(-8*t)
    elif kind in ("wire", "keys"):
        ratio, amount = (2.01, 3.6) if kind == "wire" else (1.005, 2.4)
        x = np.sin(phase + amount*np.exp(-7*t)*np.sin(ratio*phase))
        x += .34*np.sin(phase*2.003)*np.exp(-4*t) + .13*np.sin(phase*3.998)*np.exp(-8*t)
        x *= np.exp(-t*(3.6 if kind == "wire" else 2.4))
    elif kind == "reed":
        phase += .06*np.sin(TAU*5.8*t)*np.minimum(1, t*4)
        x = np.sin(phase)+.48*np.sin(phase*3)+.13*np.sin(phase*5)
        x *= .8 + .2*np.exp(-2*t)
    elif kind == "steel":
        x = sum(np.sin(phase*h+.07*np.sin(phase*1.502)) / (h**.9) * np.exp(-t*(1.2+h*.7)) for h in range(1,9))
        x += .17*np.sin(phase*2.009)*np.exp(-3*t)
    elif kind == "drive":
        x = np.tanh(2.7*(np.sin(phase)+.55*np.sin(phase*1.498)+.25*np.sin(phase*2.006)))
        x *= .52+.48*np.exp(-7*t)
    else:
        x = sum(np.sin(phase*(1+detune)+.07*np.sin(TAU*1.8*t)) for detune in (-.004,.004,0))*.32
        x += .21*np.sin(phase*2) + .11*np.sin(phase*3.002)
        x *= 1-np.exp(-t*8)
    # The tracker voices have finite sample precision; the CD master retains their stereo echoes.
    x = np.round(x*185)/185
    return finish(edge(x, .025 if kind in ("pad","reed") else .002, .08 if kind=="pad" else .027), .83)


def drum(kind):
    seconds = {"kick":.24,"snare":.23,"hat":.07,"open":.23,"tom":.25,"metal":.48}[kind]
    t = clock(seconds)
    n = RNG.uniform(-1,1,len(t))
    if kind == "kick":
        x = np.sin(TAU*(44*t+2.8*(1-np.exp(-42*t))))*np.exp(-17*t)+.15*n*np.exp(-190*t)
    elif kind == "snare":
        x = .44*np.sin(TAU*(168*t+.28*(1-np.exp(-45*t))))*np.exp(-29*t)+2.2*band(n,850,7600)*np.exp(-21*t)
    elif kind in ("hat","open"):
        x = band(n + .17*np.sign(np.sin(TAU*2401*t)*np.sin(TAU*3027*t)),4200,10400)*np.exp(-t*(54 if kind=="hat" else 15))
    elif kind == "tom":
        x = np.sin(TAU*(90*t+2*(1-np.exp(-19*t))))*np.exp(-16*t)
    else:
        x = (.5*np.sin(TAU*263*t)+.4*np.sin(TAU*719*t)+np.sin(TAU*1229*t)*.2)*np.exp(-11*t)
    return finish(edge(x),.88)


DRUMS = {k:drum(k) for k in ("kick","snare","hat","open","tom","metal")}
# Tempo, tonic, scale, bass roots, lead sample, rhythm style, eight-step melodic cells.
SCORES = {
    "garage": (94, 45, (0,2,3,5,7,9,10), (0,5,3,4), "keys", "lobby",
               ((4,None,6,5,None,2,1,None),(2,None,4,None,1,None,0,None))),
    "badlands": (112, 40, (0,2,3,5,7,8,10), (0,0,5,3,0,6,3,4), "steel", "dust",
                 ((0,None,4,5,4,None,2,None),(3,2,None,0,None,None,-1,0))),
    "music": (129, 42, (0,2,3,5,7,9,10), (0,5,2,3,0,3,6,4), "wire", "city",
              ((4,6,None,7,4,None,2,1),(0,None,2,4,None,3,1,None))),
    "overdrive": (151, 47, (0,2,3,5,7,8,10), (0,0,6,3,5,3,4,4), "drive", "break",
                  ((0,None,0,2,4,None,3,2),(4,3,None,2,0,None,-1,0))),
    "lastStand": (140, 38, (0,1,3,5,7,8,10), (0,1,0,5,0,6,1,4), "reed", "boss",
                  ((0,None,1,4,3,None,1,None),(5,4,None,1,0,None,-1,0))),
}


def render_song(key, config):
    bpm, tonic, scale, roots, lead, style, motifs = config
    beat = 60 / bpm
    bars = 24 if style=="lobby" else 32
    mix = np.zeros((round(bars*4*beat*RATE),2), np.float32)

    def place(sample, when, level, pan=0):
        start=round(when*beat*RATE)
        if start>=len(mix):return
        chunk=sample[:len(mix)-start]
        mix[start:start+len(chunk)] += chunk[:,None]*np.array([np.sqrt((1-pan)/2),np.sqrt((1+pan)/2)])*level

    def pitch(degree):
        octaves, offset=divmod(degree,len(scale))
        return tonic+12*octaves+scale[offset]

    def tone(instrument, degree, when, length, level, pan=0, echo=False):
        sample=voice(instrument,pitch(degree),round(length*beat,3))
        place(sample,when,level,pan)
        if echo:
            place(sample,when+.75,level*.21,-pan-.19)
            place(sample,when+1.5,level*.08,pan+.16)

    for bar in range(bars):
        root=roots[bar%len(roots)]
        at=bar*4
        intro=bar<4
        breakdown=(bars//2<=bar<bars//2+4)
        chorus=(8<=bar<bars//2 or bar>=bars-8)
        # A four-bar introduction, A and B phrases, stripped bridge and octave reprise.
        for i,interval in enumerate((0,2,4)):
            tone("pad",root+interval+7,at+.014*i,3.95,.12 if chorus else .08,(-.64,.22,.57)[i])
        bass_steps={"dust":(0,1.5,2,3.5),"city":(0,.75,1.5,2.5,3.25),"break":(0,.75,2,2.75,3.5),
                    "boss":(0,.5,1.5,2,3,3.5),"lobby":(0,1.5,3)}[style]
        for i, step in enumerate(bass_steps if not breakdown else (0,2)):
            tone("bass",root+(4 if i==len(bass_steps)-1 and bar%2 else 0),at+step,.76 if intro else .52,.40)
        for step in ((0,2) if intro or breakdown else (0,1.75,2.5) if style in ("break","boss") else (0,2,3.5) if bar%2 else (0,2)):
            place(DRUMS["kick"],at+step,.58 if style!="lobby" else .38)
        if not intro or bar>=2:
            for step in ((2,) if breakdown or style=="lobby" else (1,3)):
                place(DRUMS["snare"],at+step,.44,.08)
            for i in range(8 if not breakdown else 4):
                step=i*(.5 if not breakdown else 1)
                place(DRUMS["open" if i==7 and bar%2 else "hat"],at+step+.024*(i%2),.15 if i%2 else .09,-.35+.1*(i%3))
        if bar%8==7:
            for i in range(4):
                place(DRUMS["tom" if i<2 else "snare"],at+3+i*.25,.18+i*.045,-.35+i*.2)
        if not intro or bar in (0,2):
            motif=motifs[bar%2]
            for i,degree in enumerate(motif):
                if degree is None or (intro or breakdown) and i%2:continue
                if bar%8==7 and i>=5:continue
                lift=7 if chorus and (bar%4>=2 or style=="break") else 0
                tone(lead,degree+7+lift,at+i*.5,.89 if i+1==len(motif) or motif[i+1] is None else .43,.32 if chorus else .26,-.13,True)
        if chorus or style=="city" and not intro:
            for i in (0,1,2,3):
                tone("keys" if style!="dust" else "steel",root+7+(0,4,2,6)[i],at+i+.5,.29,.14,.54,True)
        if style=="boss" and not breakdown:
            for step in (0,2.75):tone("drive",root+4,at+step,.55,.22,.31)
        if style=="dust" and bar%4==2:place(DRUMS["metal"],at+2.5,.19,.45)
    mix=np.tanh(mix*1.35)
    mix*=.17/np.sqrt(np.mean(mix**2))
    mix=np.tanh(mix*1.04)
    edge(mix,.012,.10)
    store(key,mix,True)


def sweep(t, start, end):
    return np.sin(TAU * (start*t+(end-start)*t*t/(2*max(t[-1],1/RATE))))


def render_bank():
    # Fire intervals lock to the loop length so pitch interpolation never introduces a hard seam.
    for rpm in (600,1000,1500,2000,2500,3000,3500,4000,4500,5000,5500,6000):
        fire=rpm/30
        t=clock(round(fire*1.8)/fire)
        ph=TAU*np.arange(len(t))/len(t)*round(fire*1.8)
        grit=band(RNG.uniform(-1,1,len(t)),520,3300)
        firing=np.exp(-((ph/TAU)%1)*5)
        harmonics=sum(np.sin(j*ph+.08*j*np.sin(ph*.5))*np.exp(-j*.32) for j in range(1,12))
        engine=np.tanh(1.8*(.68*harmonics+.15*np.sin(ph/2)+.34*firing*grit))
        store("rpm"+str(rpm),finish(edge(engine,.002,.002),.57))
    for name in ("wind","skid","jet","street"):
        t=clock(2.4);n=RNG.uniform(-1,1,len(t))
        if name=="wind": x=band(n,200,2200)*(.8+.12*np.sin(TAU*t/2.4))
        elif name=="street":x=band(n,55,390)+.05*np.sin(TAU*55*t)+.03*np.sin(TAU*137.5*t)
        elif name=="jet":x=band(n,380,3500)*.85+.21*np.sin(TAU*582*t+.21*np.sin(TAU*29*t))+.25*np.sin(TAU*96*t)
        else:x=band(n,1200,5600)*.58+.25*np.sin(TAU*916*t+3*np.sin(TAU*21*t))+.1*np.sin(TAU*1382*t)
        # Crossfade the noise tail into the start of each sustaining sample.
        cross=round(.08*RATE)
        ramp=np.linspace(0,1,cross)
        x[:cross]=x[-cross:]*(1-ramp)+x[:cross]*ramp
        store(name,finish(x[:-cross],.60))
    melodies={
        "boot":([45,52,60,67],[.0,.16,.31,.55],1.45,"keys"),
        "nav":([86,91],[0,.041],.14,"wire"),
        "confirm":([66,73,78],[0,.075,.15],.35,"keys"),
        "cancel":([73,66],[0,.082],.24,"keys"),
        "pause":([76,69],[0,.10],.32,"wire"),
        "pick1":([79,86],[0,.047],.18,"steel"),"pick2":([82,89],[0,.05],.18,"steel"),
        "equip":([57,64,71,76],[0,.065,.135,.22],.56,"wire"),
        "relic":([50,62,69,77,81],[0,.08,.17,.29,.43],.86,"keys"),
        "level":([62,69,74,78],[0,.08,.165,.31],.68,"keys"),
        "clear":([55,62,67,71,74,79],[0,.11,.23,.4,.57,.79],1.35,"steel"),
        "lost":([65,63,58,50],[0,.15,.35,.57],1.15,"reed"),
        "alarm":([67,66,67,66],[0,.15,.36,.51],.76,"reed"),
    }
    for name,(notes,starts,seconds,kind) in melodies.items():
        x=np.zeros(len(clock(seconds)),dtype=np.float32)
        for i,(note,start) in enumerate(zip(notes,starts)):
            offset=round(start*RATE)
            length=seconds-start if i==len(notes)-1 else min(.27,seconds-start)
            a=voice(kind,note,round(length,3))
            size=min(len(a),len(x)-offset)
            x[offset:offset+size]+=a[:size]
        store(name,finish(edge(x),.77))
    lengths={"ignition":.85,"jump":.24,"land":.32,"kick":.42,"vent":.39,
             "crash":.49,"pulse":.68,"shift":.13,"gun1":.17,"gun2":.19,"gun3":.16,
             "ram1":.26,"ram2":.31,"ram3":.29}
    for i,(name,seconds) in enumerate(lengths.items()):
        t=clock(seconds);n=RNG.uniform(-1,1,len(t))
        clang=np.sin(TAU*453*t)+.6*np.sin(TAU*751*t)+.3*np.sin(TAU*1214*t)
        if name.startswith("gun"):
            x=band(n,720,7900)*np.exp(-36*t)+.95*sweep(t,170+i*3,55)*np.exp(-49*t)+.13*clang*np.exp(-25*t)
        elif name.startswith("ram") or name in ("land","crash"):
            x=band(n,90,2400)*np.exp(-12*t)+.72*sweep(t,98+i,33)*np.exp(-16*t)+.20*clang*np.exp(-15*t)
            if name=="crash":x+=band(n,2500,7300)*np.exp(-8*t)*.43
        elif name=="ignition":
            x=(.37*band(n,160,3700)+.68*sweep(t,29,89))*(.2+.8*np.abs(np.sin(TAU*6*t)))*np.exp(-1.6*t)
        elif name=="shift":
            x=(band(n,290,4500)+.40*clang)*np.exp(-49*t)
        elif name=="pulse":
            x=.6*sweep(t,360,82)*np.exp(-3*t)+.28*sweep(t,720,164)*np.exp(-4*t)+band(n,500,4200)*np.exp(-10*t)
        else:
            up=name in ("kick","jump")
            x=(band(n,530,4500)*.7+.39*sweep(t,155 if up else 850,1040 if up else 170))*np.exp(-t*(5 if up else 8))
        store(name,finish(edge(x),.85))


if __name__=="__main__":
    for key,settings in SCORES.items():
        render_song(key,settings)
    render_bank()

