#if AFTERSHIFT_TEST
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

[DefaultExecutionOrder(-30000)]
public sealed class ScoreCapture : MonoBehaviour {
    const string OutputVariable="DEADLANE_MIX_QA";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach(){
        if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(OutputVariable)))
            new GameObject("Final mix test").AddComponent<ScoreCapture>();
    }

    IEnumerator Start(){
        var run=FindAnyObjectByType<DeadlaneRun>();
        run.enabled=false;
        string folder=Environment.GetEnvironmentVariable(OutputVariable);
        Directory.CreateDirectory(folder);
        var audio=run.GetComponent<DriveAudio>();
        string[] tracks={"badlands","music","overdrive","lastStand"};
        for(int take=0;take<tracks.Length;take++){
            if(take<2){
                run.SelectStage(take==0);
                run.StartRun(917);run.Motor.ExternalInput=true;
            }else if(take==2){
                foreach(var source in audio.GetComponents<AudioSource>())
                    if(source.isPlaying&&source.clip&&source.clip.name=="music")source.time=source.clip.length-2.6f;
            }else audio.StartFinale();
            var tap=run.World.Eye.GetComponent<FinalMixTap>();
            if(!tap)tap=run.World.Eye.gameObject.AddComponent<FinalMixTap>();
            tap.Record(5);
            float start=Time.realtimeSinceStartup;
            bool fired=false, heardTrack=false;
            var sources=audio.GetComponents<AudioSource>();
            while(!tap.Complete&&Time.realtimeSinceStartup-start<12f){
                float age=Time.realtimeSinceStartup-start;
                run.Motor.Tick(Mathf.Min(Time.unscaledDeltaTime,.08f),1,0,false,take==0&&age>3.4f);
                if(take==3&&!fired&&age>3.5f){audio.Cue("gun");fired=true;}
                foreach(var source in sources)
                    if(source.isPlaying&&source.clip&&source.clip.name==tracks[take]&&source.volume>.1f)heardTrack=true;
                yield return null;
            }
            if(!tap.Complete||!heardTrack){
                Debug.LogError($"AFTERSHIFT MIX failed {tracks[take]} complete={tap.Complete} track={heardTrack}");
                Application.Quit(2);yield break;
            }
            tap.Save(Path.Combine(folder,tracks[take]+".wav"));
            Debug.Log("AFTERSHIFT MIX captured "+tracks[take]);
        }
        Application.Quit(0);
    }
}

public sealed class FinalMixTap : MonoBehaviour {
    float[] samples;
    int rate,frames,channels;
    volatile int written;
    public bool Complete => channels>0&&written==frames*channels;
    public void Record(int seconds){
        rate=AudioSettings.outputSampleRate;frames=rate*seconds;
        samples=new float[frames*8];
        written=0;channels=0;
    }
    void OnAudioFilterRead(float[] data,int channelCount){
        if(samples!=null&&channelCount<=8){
            int count=Math.Min(data.Length,frames*channelCount-written);
            if(count>0){
                channels=channelCount;
                Array.Copy(data,0,samples,written,count);
                written+=count;
            }
        }
        // Capture this test player's master output without playing it on the user's speakers.
        Array.Clear(data,0,data.Length);
    }
    public void Save(string path){
        using(var w=new BinaryWriter(File.Create(path))){
            int bytes=written*2;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(bytes+36);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)channels);
            w.Write(rate);w.Write(rate*channels*2);w.Write((short)(channels*2));w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));w.Write(bytes);
            for(int i=0;i<written;i++)w.Write((short)(Mathf.Clamp(samples[i],-1f,1f)*32767f));
        }
    }
}
#endif
