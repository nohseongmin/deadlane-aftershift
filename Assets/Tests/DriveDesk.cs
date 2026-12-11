#if AFTERSHIFT_TEST
using System;
using System.IO;
using UnityEngine;

// The observer chooses each input after inspecting the current frame. No input hook ships in retail.
public sealed class DriveDesk : MonoBehaviour {
    DeadlaneRun run;
    string directory;
    int frame;
    StreamWriter hillLog;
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
                hillLog?.Dispose();hillLog=null;
                run.SelectStage(input[0]=="desert");run.StartRun(917);run.Motor.ExternalInput=true;
            }else if(input[0]=="hill"){
                SetHillRoute(input[1]);
            }else if(input[0]=="sweep"){
                if(input.Length>1)run.World.Orbit(0,int.Parse(input[1]));
                CaptureOrbit();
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
                    if(hillLog!=null)RecordHillTick(keys);
                }
                hillLog?.Flush();
            }
            Snapshot();
        }catch(Exception error){Debug.LogException(error);Application.Quit(2);}
    }
    void SetHillRoute(string route){
        if(route!="gentle"&&route!="mesa")throw new ArgumentException("Use hill gentle or hill mesa");
        run.SelectStage(true);run.StartRun(917);
        var m=run.Motor;var world=run.World;
        m.ExternalInput=true;
        var start=new Vector3(route=="gentle"?13f:-73f,0,-132f);
        start.y=world.District.GroundHeight(start);
        m.SetVehicle(VehicleKind.Sedan);m.Respawn(start,Quaternion.identity);
        world.ResetWorld();world.Follow(m,run.Build,1);
        hillLog?.Dispose();
        hillLog=new StreamWriter(Path.Combine(directory,"hill-"+route+".csv"));
        hillLog.WriteLine("frame,keys,x,y,z,terrain_y,grade_pct,kmh,gear,grounded,air_m,boosting,nitro,fov,phase");
        RecordHillTick("start");hillLog.Flush();
    }
    void RecordHillTick(string keys){
        var m=run.Motor;var district=run.World.District;var p=m.transform.position;
        var along=m.PlanarVelocity.sqrMagnitude>.01f?m.PlanarVelocity.normalized:m.transform.forward;
        float grade=(district.GroundHeight(p+along)-district.GroundHeight(p-along))*50f;
        hillLog.WriteLine(FormattableString.Invariant($"{frame},{keys},{p.x:F4},{p.y:F4},{p.z:F4},{district.GroundHeight(p):F4},{grade:F2},{m.SpeedKmh:F3},{m.Gear},{m.Grounded},{m.AirHeight:F4},{m.Boosting},{m.Nitro:F4},{run.World.Eye.fieldOfView:F3},{run.Phase}"));
    }
    void OnDestroy(){hillLog?.Dispose();}
    void CaptureOrbit(){
        var world=run.World;
        var dir=Path.Combine(directory,"orbit");Directory.CreateDirectory(dir);
        world.ScrollZoom(100);
        for(int settle=0;settle<120;settle++)world.Follow(run.Motor,run.Build,1f/120);
        var eye=world.Eye;
        var display=eye.GetComponent<DiscDisplay>();
        var screen=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
        var photo=new Texture2D(screen.width,screen.height,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        var roof=new[]{new Vector3(-.6912f,1.5398f,-.7474f),new Vector3(.6912f,1.5398f,-.7474f),
            new Vector3(.7008f,1.5302f,.3374f),new Vector3(-.7008f,1.5302f,.3374f)};
        try{
            using(var log=new StreamWriter(Path.Combine(dir,"roof.csv"))){
                log.WriteLine("frame,yaw,x0,y0,x1,y1,x2,y2,x3,y3");
                for(int i=0;i<120;i++){
                    for(int j=0;j<4;j++){world.Orbit(.75f);world.Follow(run.Motor,run.Build,1f/120);}
                    display.Capture(screen);
                    RenderTexture.active=screen;photo.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);photo.Apply();
                    File.WriteAllBytes(Path.Combine(dir,i.ToString("D3")+".png"),photo.EncodeToPNG());
                    var line=new System.Text.StringBuilder(FormattableString.Invariant($"{i},{Yard.CameraYaw}"));
                    foreach(var corner in roof){
                        var point=eye.WorldToViewportPoint(world.Coachwork.TransformPoint(corner));
                        line.Append(FormattableString.Invariant($",{point.x},{1-point.y}"));
                    }
                    log.WriteLine(line);
                }
            }
            Debug.Log($"MANUAL ORBIT 360 degrees at zoom={world.ZoomDistance} frames=120");
        }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(screen);Destroy(photo);}
    }
    void Snapshot(){
        const string key="driver-view";
        RunChecks.Capture(run,key);
        Debug.Log($"MANUAL DRIVE {frame} {run.Phase} pos={run.Motor.transform.position:F2} gear={run.Motor.Gear} kmh={run.Motor.SpeedKmh:F1} ground={run.Motor.Grounded} air={run.Motor.AirHeight:F2}");
        File.WriteAllText(Path.Combine(directory,"frame.txt"),frame.ToString());
    }
}
#endif
