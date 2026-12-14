#if AFTERSHIFT_TEST
using System;
using System.IO;
using UnityEngine;

// The observer chooses each input after inspecting the current frame. No input hook ships in retail.
public sealed class DriveDesk : MonoBehaviour {
    DeadlaneRun run;
    string directory;
    int frame;
    void Start(){
        directory=Environment.GetEnvironmentVariable("DEADLANE_REPLAY_DIR");
        if(string.IsNullOrEmpty(directory))throw new InvalidOperationException("Set DEADLANE_REPLAY_DIR for the drive desk");
        Directory.CreateDirectory(directory);
        run=FindAnyObjectByType<DeadlaneRun>();
        run.StartRun(917);run.Motor.ExternalInput=true;
        Snapshot();
    }
    void Update(){
        string path=Path.Combine(directory,"controls.txt");
        if(!File.Exists(path))return;
        try{
            var input=File.ReadAllText(path).Trim().Split(' ');File.Delete(path);
            if(input[0]=="quit"){Application.Quit();return;}
            if(input[0]=="city"||input[0]=="desert"){
                run.SelectStage(input[0]=="desert");run.StartRun(917);run.Motor.ExternalInput=true;
            }else if(input[0]=="orbit"){
                run.World.Orbit(int.Parse(input[1]));run.World.Follow(run.Motor,run.Build,.1f);
            }else if(input[0]=="pick"){run.SelectUpgrade(int.Parse(input[1]));}
            else{
                int ticks=int.Parse(input[0]);string keys=input[1];
                if(ticks<1||ticks>600)throw new ArgumentOutOfRangeException("ticks");
                for(int i=0;i<ticks&&run.Phase=="Drive";i++){
                    run.Motor.Tick(.01f,keys.Contains("w")?1:keys.Contains("s")?-1:0,keys.Contains("a")?-1:keys.Contains("d")?1:0,keys.Contains("h"),keys.Contains("n"));
                    run.Step(.01f);run.World.Follow(run.Motor,run.Build,.01f);
                    frame++;
                }
            }
            Snapshot();
        }catch(Exception error){Debug.LogException(error);Application.Quit(2);}
    }
    void Snapshot(){
        const string key="driver-view";
        RunChecks.Capture(run,key);
        Debug.Log($"MANUAL DRIVE {frame} {run.Phase} pos={run.Motor.transform.position:F2} gear={run.Motor.Gear} kmh={run.Motor.SpeedKmh:F1} ground={run.Motor.Grounded} air={run.Motor.AirHeight:F2} kills={run.Kills}");
        File.WriteAllText(Path.Combine(directory,"frame.txt"),frame.ToString());
    }
}
#endif
