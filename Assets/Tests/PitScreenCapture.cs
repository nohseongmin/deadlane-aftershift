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
        var menu=run.GetComponent<DashUI>();
        bool saved=PlayerPrefs.HasKey(DashUI.GuiPreference);
        int original=PlayerPrefs.GetInt(DashUI.GuiPreference,DashUI.DefaultGui);
        try{
            PlayerPrefs.SetInt(DashUI.GuiPreference,100);menu.LoadGuiScale();
            if(menu.GuiPercent!=100)throw new System.InvalidOperationException("Existing GUI scale was overwritten.");
            PlayerPrefs.DeleteKey(DashUI.GuiPreference);menu.LoadGuiScale();
            if(menu.GuiPercent!=85)throw new System.InvalidOperationException("A new driver must start at 85% GUI.");
            yield return Screens(run,menu,dir);
        }
        finally{
            if(saved)PlayerPrefs.SetInt(DashUI.GuiPreference,original);else PlayerPrefs.DeleteKey(DashUI.GuiPreference);
            PlayerPrefs.Save();
        }
        Debug.Log("DEADLANE PIT UI CAPTURED");Application.Quit();
    }

    static void SetScale(DashUI menu,int target){
        while(menu.GuiPercent!=target){
            int previous=menu.GuiPercent,step=target>previous?1:-1;
            menu.ChangeGuiScale(step);
            if(menu.GuiPercent!=previous+step*5)throw new System.InvalidOperationException("GUI scale control failed its 5% step");
        }
        if(target==75||target==125){
            menu.ChangeGuiScale(target==75?-1:1);
            if(menu.GuiPercent!=target)throw new System.InvalidOperationException("GUI scale escaped its limit");
        }
        if(PlayerPrefs.GetInt(DashUI.GuiPreference,DashUI.DefaultGui)!=target)throw new System.InvalidOperationException("GUI scale preference did not persist");
    }

    static IEnumerator Screens(DeadlaneRun run,DashUI menu,string dir){
        run.SelectStage(true);run.ShowTitle();
        yield return new WaitForSecondsRealtime(1.35f);
        menu.TitleAction(4);
        foreach(int value in new[]{75,100,125,DashUI.DefaultGui}){
            SetScale(menu,value);
            yield return Save(run,dir,"pit-settings-title-"+value);
        }
        menu.Back();menu.FocusRow(0);
        yield return Save(run,dir,"pit-title");
        menu.ReplayGarageInputs();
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
        int[] sizes={DashUI.DefaultGui,75,100,125},pixels=new int[sizes.Length];
        for(int choice=0;choice<sizes.Length;choice++){
            int percent=sizes[choice];
            run.TogglePause();yield return null;
            if(choice==0)yield return Save(run,dir,"pit-menu");
            menu.PauseAction(3);
            SetScale(menu,percent);
            yield return Save(run,dir,"pit-settings-pause-"+percent);
            menu.Back();menu.PauseAction(0);yield return null;
            if(run.Phase!="Drive")throw new System.InvalidOperationException("GUI settings failed to return to the paused run");
            string suffix=choice==0?"":"-"+percent;
            yield return Save(run,dir,"pit-hud"+suffix,(composed,world)=>pixels[choice]=GaugeArea(composed,world));
            while(run.Build.UpgradePoints==0)run.Build.CollectCrystal();
            run.Step(.01f);yield return null;
            if(run.Phase!="Upgrade")throw new System.InvalidOperationException("Workshop did not open after a crystal level");
            int card=choice%3;
            menu.FocusRow(card);
            yield return Save(run,dir,"pit-workshop"+suffix,CheckCenteredCards);
            var b=run.Build;int[] before={b.WeaponRank,b.ArmorRank,b.EngineRank};
            if(choice%2==0)menu.ReplayCardClick(card);else menu.SelectCard(card);
            if(run.Phase!="Drive"||b.UpgradePoints!=0||b.WeaponRank!=before[0]+(card==0?1:0)||
                b.ArmorRank!=before[1]+(card==1?1:0)||b.EngineRank!=before[2]+(card==2?1:0))
                throw new System.InvalidOperationException("Workshop applied the wrong card: "+card);
        }
        if(!(pixels[1]<pixels[0]&&pixels[0]<pixels[2]&&pixels[2]<pixels[3]))
            throw new System.InvalidOperationException("Hull/Nitro footprint failed at 75/85/100/125%.");
        Debug.Log($"DEADLANE GUI SCALE PASS 75/85/100/125={pixels[1]}/{pixels[0]}/{pixels[2]}/{pixels[3]}");
        for(int i=0;i<sizes.Length;i++){
            SetScale(menu,sizes[i]);
            while(!run.Build.CanDrawRelic)run.Build.CollectScrap();
            var station=run.World.NearestMachine(motor.transform.position);
            motor.Respawn(station+Vector3.right*2,Quaternion.identity);
            for(int frame=0;frame<90;frame++)run.World.Follow(motor,run.Build,1f/60);
            int scrap=run.Build.Scrap,total=run.Build.RelicCount;
            run.DrawRelic();yield return null;
            var choices=run.Build.RelicChoices;
            if(run.Phase!="Draw"||choices.Count!=3||choices[0]==choices[1]||choices[0]==choices[2]||choices[1]==choices[2])
                throw new System.InvalidOperationException("The exchange must show three distinct relics.");
            int card=i%3;
            if(i==sizes.Length-1)
                for(int j=0;j<choices.Count;j++)if(run.Build.Count(choices[j])>0){card=j;break;}
            if(i==0){
                run.SendMessage("OnApplicationFocus",false);run.SendMessage("OnApplicationFocus",true);
                if(run.Phase!="Draw"||run.Motor.enabled)throw new System.InvalidOperationException("Focus changed the pending exchange.");
            }
            var relic=choices[card];int owned=run.Build.Count(relic);
            menu.FocusRow(card);
            yield return Save(run,dir,"pit-relic"+(i==0?"":"-"+sizes[i]),CheckCenteredCards);
            if(i%2==0)menu.SelectCard(card);else menu.ReplayCardClick(card);
            if(run.Phase!="Drive"||run.Build.RelicCount!=total+1||run.Build.Count(relic)!=owned+1||
                run.Build.Scrap!=scrap-RunBuild.RelicPrice||run.World.NearestMachine(station)==station)
                throw new System.InvalidOperationException("The selected relic, exchange price or consumed station did not match.");
        }
        if(run.Build.OwnedRelics.Count>=run.Build.RelicCount)throw new System.InvalidOperationException("Missing relic stack.");
        SetScale(menu,DashUI.DefaultGui);
        yield return Save(run,dir,"pit-stacks");
        run.StartRun(917);
        for(int tick=0;tick<6500&&run.Phase=="Drive";tick++)run.Step(.1f);
        if(run.Phase!="Lost")throw new System.InvalidOperationException("Idle vehicle should lose hull");
        yield return Save(run,dir,"pit-result");

        var lostBuild=run.Build;
        menu.OutcomeAction(0);yield return null;
        if(run.Phase!="Drive"||object.ReferenceEquals(run.Build,lostBuild)||run.Health!=motor.MaxHealth)
            throw new System.InvalidOperationException("Restart from the result screen did not create a fresh run.");
        var resumedBuild=run.Build;motor.ExternalInput=false;
        run.SendMessage("OnApplicationFocus",false);motor.ExternalInput=true;
        float pausedAt=run.Remaining;run.Step(.25f);run.SendMessage("OnApplicationFocus",true);
        if(run.Phase!="Pause"||motor.enabled||run.Remaining!=pausedAt)
            throw new System.InvalidOperationException("Losing and regaining focus did not preserve a paused run.");
        yield return null;
        menu.PauseAction(3);menu.Back();menu.PauseAction(0);
        if(run.Phase!="Drive"||!motor.enabled||!object.ReferenceEquals(run.Build,resumedBuild))
            throw new System.InvalidOperationException("Settings / Back / Resume lost the active run.");
        run.TogglePause();menu.PauseAction(1);
        if(run.Phase!="Drive"||object.ReferenceEquals(run.Build,resumedBuild))
            throw new System.InvalidOperationException("Pause / Restart did not start a new run.");
        var kind=motor.Kind;bool desert=run.Desert;
        int exchange=run.World.NearestMachineIndex(Vector3.zero,float.PositiveInfinity);
        var site=run.World.Machines[exchange];run.World.BreakMachine(exchange);
        motor.Respawn(site+new Vector3(0,12,0),Quaternion.Euler(0,71,0));
        motor.Tick(.3f,1,.6f,false,false);
        run.TogglePause();menu.PauseAction(2);yield return null;
        var start=Vector3.up*run.World.District.GroundHeight(Vector3.zero);
        if(run.Phase!="Title"||motor.enabled||Vector3.Distance(motor.transform.position,start)>.02f||
            Quaternion.Angle(motor.transform.rotation,Quaternion.identity)>.1f||motor.SpeedKmh>.01f||
            run.Health!=motor.MaxHealth||run.Build.Level!=1||run.Build.Scrap!=0||run.EnemyCount!=0||
            run.World.NearestMachineIndex(site,1)!=exchange||motor.Kind!=kind||run.Desert!=desert)
            throw new System.InvalidOperationException("Returning to the garage retained encounter, car pose or spent station state.");
        yield return Save(run,dir,"pit-garage-return");
        menu.TitleAction(0);
        if(run.Phase!="Drive"||motor.Kind!=kind||run.Desert!=desert||run.Build.Level!=1||!motor.enabled)
            throw new System.InvalidOperationException("Garage / Drive changed the confirmed loadout.");
        Debug.Log("DEADLANE GARAGE LIFECYCLE PASS result and pause restart, focus pause, settings resume and clean garage return.");
    }
    static int GaugeArea(Texture2D composed,Texture2D world){
        var a=composed.GetPixels32();var b=world.GetPixels32();int changed=0;
        int stride=Mathf.Max(1,composed.height/240);
        for(int y=0;y<composed.height*.35f;y+=stride)for(int x=0;x<composed.width*.5f;x+=stride){
            int i=y*composed.width+x;
            if(a[i].r!=b[i].r||a[i].g!=b[i].g||a[i].b!=b[i].b)changed++;
        }
        return changed;
    }

    static void CheckCenteredCards(Texture2D composed,Texture2D world){
        var a=composed.GetPixels32();var b=world.GetPixels32();
        int w=composed.width,h=composed.height;
        int left=w,right=-1,bottom=h,top=-1,changed=0,samples=0;
        int stride=Mathf.Max(1,h/240);
        for(int y=0;y<h;y+=stride)for(int x=0;x<w;x+=stride){
            samples++;int i=y*w+x;
            if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)<80)continue;
            left=Mathf.Min(left,x);right=Mathf.Max(right,x);
            bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);changed++;
        }
        int tolerance=4*stride;
        if(right<left||Mathf.Abs(left+right+1-w)>tolerance||Mathf.Abs(bottom+top+1-h)>tolerance)
            throw new System.InvalidOperationException($"Cards off-centre at {w}x{h}: bounds [{left},{bottom}]-[{right},{top}]");
        if(changed>samples*.79f||bottom<h*.06f||top>h*.94f)
            throw new System.InvalidOperationException("The cards do not leave a visible playfield above and below.");
        Debug.Log($"DEADLANE CENTERED CARDS {w}x{h} bounds={left},{bottom},{right},{top} worldVisible={(1f-changed/(float)samples):P0}");
    }

    static IEnumerator Save(DeadlaneRun run,string dir,string name,System.Action<Texture2D,Texture2D> compare=null){
        yield return new WaitForEndOfFrame();
        var args=System.Environment.GetCommandLineArgs();
        int Dimension(string key,int fallback){
            int i=System.Array.IndexOf(args,key);
            return i>=0&&i+1<args.Length&&int.TryParse(args[i+1],out int n)&&n>0?n:fallback;
        }
        // A maximized or hidden desktop window can ignore the QA client's requested screen size.
        var target=RenderTexture.GetTemporary(Dimension("-screen-width",Screen.width),
            Dimension("-screen-height",Screen.height),24,RenderTextureFormat.ARGB32);
        var old=RenderTexture.active;
        var screenshot=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        Texture2D world=null;
        try{
            if(compare!=null){
                world=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                run.World.Eye.GetComponent<DiscDisplay>().Capture(target);
                RenderTexture.active=target;world.ReadPixels(new Rect(0,0,target.width,target.height),0,0);world.Apply();
            }
            run.World.Eye.GetComponent<DiscDisplay>().Capture(target,true);
            RenderTexture.active=target;
            screenshot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);screenshot.Apply();
            var anchor=screenshot.GetPixel(0,0);
            bool varied=false;
            for(int y=0;y<target.height&&!varied;y+=17)for(int x=0;x<target.width;x+=17)
                if(screenshot.GetPixel(x,y)!=anchor){varied=true;break;}
            if(!varied)throw new System.InvalidOperationException("Empty composed frame: "+name);
            File.WriteAllBytes(Path.Combine(dir,name+".png"),screenshot.EncodeToPNG());
            compare?.Invoke(screenshot,world);
        }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(target);Destroy(screenshot);if(world)Destroy(world);}
    }
}
#endif
