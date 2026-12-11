using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Lives on its own source. Music never enters this sampler or its reverb send.
[RequireComponent(typeof(AudioSource))]
public sealed class SpuEffects : MonoBehaviour
{
    const int Fraction=4096, HardwareRate=44100, LoopSlots=16, UiStart=20, VoiceCount=24;
    static readonly int[] A={0,60,115,98,122}, B={0,0,-52,-55,-60};
    static readonly float[] Gaussian=MakeKernel();
    sealed class Sample { public short[] pcm; public int rate; public bool loop; }
    sealed class Voice {
        public Sample sample; public int position,step; public long age;
        public float target,level,left,right,send;
    }
    readonly Dictionary<string,Sample> bank=new Dictionary<string,Sample>(StringComparer.Ordinal);
    readonly Voice[] voices=new Voice[VoiceCount];
    readonly object sync=new object();
    float[] leftDelay,rightDelay;
    int leftHead,rightHead,halfTick,outputRate,loopCount;
    long serial;
    float wetL,wetR;
    bool paused;
    AudioClip clockClip;

    static float[] MakeKernel(){
        var kernel=new float[256*4];
        for(int phase=0;phase<256;phase++){
            double sum=0;
            for(int j=0;j<4;j++){
                double distance=j-1-phase/256.0;
                kernel[phase*4+j]=(float)Math.Exp(-distance*distance/(2*.59*.59));
                sum+=kernel[phase*4+j];
            }
            for(int j=0;j<4;j++)kernel[phase*4+j]/=(float)sum;
        }
        return kernel;
    }

    void Awake(){
        var resource=Resources.Load<TextAsset>("Sfx/engineBank");
        if(!resource)throw new InvalidDataException("Missing SPU effect bank");
        using(var stream=new MemoryStream(resource.bytes,false))
        using(var reader=new BinaryReader(stream)){
            if(Encoding.ASCII.GetString(reader.ReadBytes(4))!="SPU1")throw new InvalidDataException("Invalid SPU bank");
            int count=reader.ReadInt32();
            for(int i=0;i<count;i++){
                string name=Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
                int rate=reader.ReadInt32(), frames=reader.ReadInt32(), size=reader.ReadInt32();
                if(rate<=0||frames<4||size!=(frames+27)/28*16)throw new InvalidDataException(name);
                var bytes=reader.ReadBytes(size);
                if(bytes.Length!=size)throw new EndOfStreamException(name);
                bank.Add(name,Decode(bytes,frames,rate));
            }
        }
        outputRate=AudioSettings.outputSampleRate;
        leftDelay=new float[Math.Max(1,outputRate*43/2000)];
        rightDelay=new float[Math.Max(1,outputRate*61/2000)];
        for(int i=0;i<VoiceCount;i++)voices[i]=new Voice();
        var bus=GetComponent<AudioSource>();bus.playOnAwake=false;bus.spatialBlend=0;bus.priority=4;
#if AFTERSHIFT_TEST
        bus.mute=SilentPlaytest.MusicProbe;
#endif
        // A silent stereo carrier clocks OnAudioFilterRead at the player's device buffer size.
        clockClip=AudioClip.Create("SPU effects bus",1024,2,outputRate,false);
        bus.clip=clockClip;bus.loop=true;bus.Play();
    }

    static Sample Decode(byte[] bytes,int frames,int rate){
        var pcm=new short[frames+3];int old=0,older=0,index=0;
        for(int offset=0;offset<bytes.Length;offset+=16){
            int filter=bytes[offset]>>4,shift=bytes[offset]&15;
            if(filter>=A.Length||shift>12)throw new InvalidDataException("Invalid ADPCM header");
            for(int n=0;n<28&&index<frames;n++){
                int code=(bytes[offset+2+n/2]>>(4*(n&1)))&15;
                if(code>=8)code-=16;
                int value=((code<<12)>>shift)+((old*A[filter])>>6)+((older*B[filter])>>6);
                older=old;old=Math.Max(-32768,Math.Min(32767,value));pcm[++index]=(short)old;
            }
        }
        bool loop=(bytes[bytes.Length-15]&3)==3;
        pcm[0]=loop?pcm[frames]:pcm[1];
        pcm[frames+1]=loop?pcm[1]:(short)0;pcm[frames+2]=loop?pcm[2]:(short)0;
        return new Sample{pcm=pcm,rate=rate,loop=loop};
    }

    public int AddLoop(string key,float pan,float send){
        if(loopCount>=LoopSlots||!bank[key].loop)throw new InvalidOperationException(key);
        lock(sync){
            int index=loopCount++;
            var v=voices[index];v.sample=bank[key];v.send=send;
            SetPitch(v,1);Pan(v,pan);return index;
        }
    }
    void SetPitch(Voice voice,float pitch){
        int register=Mathf.Clamp(Mathf.RoundToInt(voice.sample.rate*pitch*Fraction/HardwareRate),1,0x4000);
        voice.step=Math.Max(1,(int)Math.Round((double)register*HardwareRate/outputRate));
    }
    static void Pan(Voice v,float pan){
        v.left=(float)Math.Sqrt((1-pan)*.5);v.right=(float)Math.Sqrt((1+pan)*.5);
    }
    public void Loop(int index,float level,float pitch=1,float pan=0){
        lock(sync){var v=voices[index];v.target=level;SetPitch(v,pitch);Pan(v,pan);}
    }
    public void ResetRun(){
        lock(sync){
            for(int i=0;i<UiStart;i++){
                voices[i].level=voices[i].target=0;
                if(i>=LoopSlots)voices[i].sample=null;
            }
            Array.Clear(leftDelay,0,leftDelay.Length);Array.Clear(rightDelay,0,rightDelay.Length);
            wetL=wetR=0;
        }
    }
    public void SetPaused(bool value){
        lock(sync){
            paused=value;
            if(value)for(int i=LoopSlots;i<UiStart;i++)voices[i].sample=null;
        }
    }
    public void Trigger(string name,float level,bool ui,float pan=0){
        lock(sync){
            int begin=ui?UiStart:LoopSlots,end=ui?VoiceCount:UiStart,slot=begin;
            for(int i=begin;i<end;i++){
                if(voices[i].sample==null){slot=i;break;}
                if(voices[i].age<voices[slot].age)slot=i;
            }
            var v=voices[slot];v.sample=bank[name];v.position=0;v.age=++serial;
            v.level=0;v.target=level;v.send=ui?.075f:.20f;
            SetPitch(v,1);Pan(v,pan);
        }
    }

    void OnAudioFilterRead(float[] data,int channels){
        if(leftDelay==null||channels<1)return;
        lock(sync){
            for(int i=0;i<data.Length;i+=channels){
                float l=0,r=0,send=0;
                for(int j=0;j<VoiceCount;j++){
                    var v=voices[j];var s=v.sample;
                    if(s==null||paused&&j<UiStart)continue;
                    float target=v.target;
                    int length=s.pcm.Length-3, sampleNo=v.position>>12;
                    if(!s.loop)target*=Math.Min(1f,(length-sampleNo)/(s.rate*.012f));
                    v.level+=(target-v.level)*(j<LoopSlots?.007f:.034f);
                    if(v.level<.0001f&&target==0)continue;
                    int phase=((v.position>>4)&255)*4;
                    float value=(s.pcm[sampleNo]*Gaussian[phase]+s.pcm[sampleNo+1]*Gaussian[phase+1]+
                        s.pcm[sampleNo+2]*Gaussian[phase+2]+s.pcm[sampleNo+3]*Gaussian[phase+3])*(v.level/32768f);
                    l+=value*v.left;r+=value*v.right;send+=value*v.send;
                    v.position+=v.step;
                    if((v.position>>12)>=length){
                        if(s.loop)v.position%=length*Fraction;
                        else v.sample=null;
                    }
                }
                // Half-rate cross-feedback approximates a short SPU reverb room.
                if((halfTick++&1)==0){
                    wetL+=(leftDelay[leftHead]-wetL)*.53f;wetR+=(rightDelay[rightHead]-wetR)*.53f;
                    leftDelay[leftHead]=send+.32f*wetR;rightDelay[rightHead]=send+.37f*wetL;
                    if(++leftHead==leftDelay.Length)leftHead=0;
                    if(++rightHead==rightDelay.Length)rightHead=0;
                }
                l+=.48f*wetL;r+=.48f*wetR;
                if(channels==1)data[i]=(l+r)*.5f;
                else{data[i]=l;data[i+1]=r;}
            }
        }
    }
#if AFTERSHIFT_TEST
    internal float ReadMutedPeak(int frames){
        if(!SilentPlaytest.MusicProbe||AudioListener.volume!=0f)throw new InvalidOperationException("A muted audio probe is required");
        var buffer=new float[frames*2];OnAudioFilterRead(buffer,2);
        float peak=0;foreach(float sample in buffer){
            if(float.IsNaN(sample)||float.IsInfinity(sample))throw new InvalidOperationException("Non-finite sampler output");
            peak=Mathf.Max(peak,Mathf.Abs(sample));
        }
        return peak;
    }
#endif
    void OnDestroy(){if(clockClip)Destroy(clockClip);}
}
