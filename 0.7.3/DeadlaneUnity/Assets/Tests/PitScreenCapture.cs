#if AFTERSHIFT_TEST
using System.Collections;
using System.IO;
using UnityEngine;

public sealed class PitScreenCapture : MonoBehaviour {
    IEnumerator Start(){
        Application.runInBackground=true;
        var run=FindFirstObjectByType<DeadlaneRun>();
        while(run==null||!run.World){yield return null;run=FindFirstObjectByType<DeadlaneRun>();}
        var dir=System.Environment.GetEnvironmentVariable("DEADLANE_REPLAY_DIR");
        if(string.IsNullOrEmpty(dir)){Debug.LogError("Missing DEADLANE_REPLAY_DIR for UI captures");Application.Quit(2);yield break;}
        Directory.CreateDirectory(dir);
        run.SelectStage(true);run.ShowTitle();
        yield return new WaitForSecondsRealtime(1.35f);
        yield return Save(run,dir,"pit-title");
        var menu=run.GetComponent<DashUI>();
        menu.TitleAction(1);
        yield return Save(run,dir,"pit-vehicles");
        menu.TitleAction(3);
        menu.TitleAction(2);
        yield return Save(run,dir,"pit-areas");
        menu.TitleAction(2);
        menu.TitleAction(3);
        yield return Save(run,dir,"pit-controls");
        menu.TitleAction(0);
        run.StartRun(917);var motor=run.Motor;motor.ExternalInput=true;
        for(int i=0;i<230&&run.Phase=="Drive";i++){
            motor.Tick(.01f,1,0,false,false);run.Step(.01f);run.World.Follow(motor,run.Build,.01f);
        }
        yield return Save(run,dir,"pit-hud");
        if(run.Phase=="Drive")run.TogglePause();
        yield return Save(run,dir,"pit-menu");
        if(run.Phase=="Pause")run.TogglePause();
        while(run.Build.UpgradePoints==0)run.Build.OnKill();
        run.Step(.01f);
        yield return Save(run,dir,"pit-workshop");
        run.SelectUpgrade(0);
        while(run.Build.Scrap<RunBuild.RelicPrice)run.Build.OnKill();
        motor.Respawn(run.World.NearestMachine(motor.transform.position),Quaternion.identity);
        run.DrawRelic();
        if(run.Phase!="Draw")throw new System.InvalidOperationException("Relic exchange preview did not open");
        yield return Save(run,dir,"pit-relic");
        run.StartRun(917);
        for(int tick=0;tick<6500&&run.Phase=="Drive";tick++)run.Step(.1f);
        if(run.Phase!="Lost")throw new System.InvalidOperationException("Idle vehicle should lose hull");
        yield return Save(run,dir,"pit-result");
        Debug.Log("DEADLANE PIT UI CAPTURED");Application.Quit();
    }
    static IEnumerator Save(DeadlaneRun run,string dir,string name){
        yield return new WaitForEndOfFrame();
        var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var old=RenderTexture.active;
        var screenshot=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try{
            run.World.Eye.GetComponent<DiscDisplay>().Capture(target,true);
            RenderTexture.active=target;
            screenshot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);screenshot.Apply();
            var anchor=screenshot.GetPixel(0,0);
            bool varied=false;
            for(int y=0;y<target.height&&!varied;y+=17)for(int x=0;x<target.width;x+=17)
                if(screenshot.GetPixel(x,y)!=anchor){varied=true;break;}
            if(!varied)throw new System.InvalidOperationException("Empty composed frame: "+name);
            File.WriteAllBytes(Path.Combine(dir,name+".png"),screenshot.EncodeToPNG());
        }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);Destroy(screenshot);}
    }
}
#endif
