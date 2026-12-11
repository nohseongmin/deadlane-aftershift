#if AFTERSHIFT_TEST
using System;
using System.IO;
using System.Collections;
using UnityEngine;

public sealed class RunChecks : MonoBehaviour {
    static readonly int AuditArg=Array.IndexOf(Environment.GetCommandLineArgs(),"-road-audit");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach(){
        if(SilentPlaytest.MusicProbe){new GameObject("Muted playlist clock").AddComponent<RunChecks>();return;}
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-pit-ui")>=0){
            new GameObject("Pit display capture").AddComponent<PitScreenCapture>();return;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-drive-desk")>=0){
            new GameObject("Manual drive desk").AddComponent<DriveDesk>();return;
        }
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DEADLANE_MIX_QA")))
            new GameObject("Release test driver").AddComponent<RunChecks>();
    }
    static void Expect(bool condition,string reason){if(!condition)throw new Exception(reason);}
    internal static void Capture(DeadlaneRun run,string name){
        var dir=Environment.GetEnvironmentVariable("DEADLANE_REPLAY_DIR");
        if(string.IsNullOrEmpty(dir))return;
        Directory.CreateDirectory(dir);
        const int width=1920,height=1080;
        var cam=run.World.Eye;var target=RenderTexture.GetTemporary(width,height,24);
        var previous=RenderTexture.active;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        Expect(cam.targetTexture && cam.targetTexture.antiAliasing==1,"World needs a native single-sample framebuffer");
        try{cam.GetComponent<DiscDisplay>().Capture(target);RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());
        }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Destroy(image);}
    }
    static void JumpCourse(DeadlaneRun run,bool desert){
        run.SelectStage(desert);run.StartRun(917);
        var m=run.Motor;var ground=run.World.District;
        if(desert) CheckHandling(m);
        Vector3 start=ground.JumpTestStart(desert);start.y=ground.GroundHeight(start);
        m.ExternalInput=true; m.Respawn(start,Quaternion.LookRotation(ground.JumpTestDirection(desert)));
        string label=desert?"desert":"city";
        run.World.ResetWorld();
        run.World.Follow(m,run.Build,1);Capture(run,label+"-start");
        bool jumped=false,landed=false,descending=false;float peak=0,airStep=0,maxFlatGap=0;
        for(int frame=0; frame<1200;frame++){
            Vector3 lastUp=run.World.Coachwork.up;
            bool wasGrounded=m.Grounded;
            m.Tick(.01f,1,0,false,false);run.World.Collide(m);run.World.Follow(m,run.Build,.01f);
            if(!m.Grounded||!wasGrounded)airStep=Mathf.Max(airStep,Vector3.Angle(lastUp,run.World.Coachwork.up));
            if(frame>10&&frame<100)maxFlatGap=Mathf.Max(maxFlatGap,MeshContactGap(run));
            if(!m.Grounded){
                peak=Mathf.Max(peak,m.AirHeight);
                if(!jumped&&m.AirHeight>2){jumped=true;Capture(run,label+"-launch");}
                if(jumped&&!descending&&peak-m.AirHeight>.35f){descending=true;Capture(run,label+"-descent");}
            }else if(jumped){landed=true;break;}
        }
        Expect(jumped&&landed,label+" ramp failed to launch and land with throttle alone");
        Debug.Log($"AFTERSHIFT JUMP {label} peak={peak:F2} speed={m.SpeedKmh:F1} airStep={airStep:F2}deg/10ms flatRubberGap={maxFlatGap:F3}m");
        Expect(airStep<1.8f,label+" shell abruptly changed inclination at ramp lip or landing");
        if(!desert){
            CheckRollingTires(run);DropOnBridge(run,false);DropOnBridge(run,true);
        }
        CheckPerimeter(run,label);
    }
    static void CheckRollingTires(DeadlaneRun run){
        var m=run.Motor;var world=run.World;
        foreach(VehicleKind kind in Enum.GetValues(typeof(VehicleKind))){
            m.SetVehicle(kind);m.Respawn(Vector3.zero,Quaternion.identity);world.ResetWorld();
            float largest=0;
            for(int frame=0;frame<90;frame++){
                m.Tick(.01f,1,0,false,false);world.Follow(m,run.Build,.01f);
                largest=Mathf.Max(largest,MeshContactGap(run));
            }
            Debug.Log($"AFTERSHIFT TIRE rolling {kind} gap={largest:F4}m");
            Expect(largest<.004f,kind+" visibly floated as the tread rotated on level ground");
        }
        m.SetVehicle(VehicleKind.Sedan);
    }
    // Reconstruct the vertices at both edges of each tyre from Axle/Limb and the pose sent to ActorPaint.
    // This measures the rendered octagon/decagon, independently of the suspension's reported contact.
    static float MeshContactGap(DeadlaneRun run){
        var m=run.Motor;var world=run.World;
        bool bike=m.Kind==VehicleKind.Bike,van=m.Kind==VehicleKind.Van;
        float halfTrack=bike?0:van?1.15f:1.06f,r=bike?.36f:van?.43f:.38f;
        int sides=bike?10:8;
        float worst=0;
        for(int wheel=0;wheel<4;wheel++){
            if(bike&&wheel%2==0)continue;
            float x=(wheel%2==0?-1:1)*halfTrack;
            float z=wheel<2?(bike?.85f:van?1.49f:1.36f):-(bike?.86f:van?1.49f:1.36f);
            float thickness=bike?(wheel<2?.18f:.22f):.31f;
            float lowest=float.PositiveInfinity;
            for(int edge=-1;edge<=1;edge+=2)for(int k=0;k<sides;k++){
                float a=(k+.5f)*2*Mathf.PI/sides-world.TirePhase;
                Vector3 p=world.Coachwork.TransformPoint(x+edge*thickness*.5f,r+world.TireTravel[wheel]+r*Mathf.Sin(a),z+r*Mathf.Cos(a));
                lowest=Mathf.Min(lowest,p.y-world.District.Support(p,m.transform.position.y,m.transform.position.y));
            }
            worst=Mathf.Max(worst,Mathf.Abs(lowest));
        }
        return worst;
    }
    static void DropOnBridge(DeadlaneRun run,bool deck){
        var world=run.World;var m=run.Motor;
        var p=new Vector3(0,DistrictGeometry.DeckHeight+10,deck?36:16);
        float surface=world.District.Support(p,p.y,p.y);
        p.y=surface+4;
        m.Respawn(p,Quaternion.identity);world.ResetWorld();world.Orbit(65);
        world.Follow(m,run.Build,1);
        float largest=0,landingGap=0;bool pre=false,touch=false;
        string label=deck?"deck":"incline";
        for(int frame=0;frame<180;frame++){
            Vector3 up=world.Coachwork.up;
            m.Tick(.01f,0,0,false,false);world.Collide(m);world.Follow(m,run.Build,.01f);
            largest=Mathf.Max(largest,Vector3.Angle(up,world.Coachwork.up));
            Expect(m.transform.position.y>=surface-.015f,label+" support tunnelling");
            if(frame>10&&!touch&&!m.Grounded&&m.AirHeight<.36f&&!pre){
                Capture(run,"tire-"+label+"-approach");pre=true;
            }
            if(frame>10&&!touch&&m.Grounded){touch=true;landingGap=MeshContactGap(run);Capture(run,"tire-"+label+"-touch");}
        }
        Expect(pre&&touch&&Mathf.Abs(m.transform.position.y-surface)<.015f,label+" failed to land on selected surface");
        Debug.Log($"AFTERSHIFT TIRE {label} dropY={surface:F2} snap={largest:F2}deg/10ms touchGap={landingGap:F3}m settledGap={MeshContactGap(run):F3}m");
        Expect(largest<1.8f&&landingGap<.025f&&MeshContactGap(run)<.009f,label+" landing/contact regression");
    }
    static void CheckHandling(DriveMotor m){
        var support=m.SurfaceHeight;
        m.ExternalInput=true;
        m.SurfaceHeight=(position,previous,projected)=>0f;
        var speeds=new float[3];
        foreach(VehicleKind kind in Enum.GetValues(typeof(VehicleKind))){
            m.SetVehicle(kind);
            m.Respawn(Vector3.zero,Quaternion.identity);
            m.Tick(2f,1,0,false,false);
            speeds[(int)kind]=m.SpeedKmh;
            Expect(m.Kind==kind&&m.Grounded,"Rig selection or flat support failed "+kind);
        }
        Expect(speeds[1]>speeds[0]&&speeds[0]>speeds[2],"Vehicle acceleration ordering");
        m.SetVehicle(VehicleKind.Sedan);m.Respawn(Vector3.zero,Quaternion.identity);
        m.Tick(4f,1,0,false,false);
        float rolling=m.SpeedKmh;
        m.Tick(.4f,0,0,false,false);
        Expect(m.SpeedKmh>rolling*.94f,"Lift-off lost momentum");
        m.Tick(.55f,0,1,true,false);
        float slip=Vector3.Angle(m.transform.forward,m.PlanarVelocity);
        Expect(m.Grounded&&slip>9f,"Handbrake failed to rotate into a grounded slide");
        m.Tick(1f,0,0,true,false);
        Expect(m.SpeedKmh<rolling*.75f,"Straight handbrake failed to slow the rig");
        m.Respawn(Vector3.zero,Quaternion.identity);
        m.Tick(1f,1,0,false,true);
        Expect(m.Boosting&&m.Nitro<55f,"Nitro did not engage");
        m.SurfaceHeight=(position,previous,projected)=>-15f;
        m.Tick(.02f,0,0,false,false);
        var velocity=m.PlanarVelocity;float yaw=m.transform.eulerAngles.y;
        m.Tick(.62f,0,1,true,false);
        Expect(!m.Grounded&&Mathf.Abs(Mathf.DeltaAngle(yaw,m.transform.eulerAngles.y))>12f,"No airborne steering");
        Expect((m.PlanarVelocity-velocity).sqrMagnitude<.0001f,"Airborne handbrake applied tire forces");
        Debug.Log($"AFTERSHIFT HANDLING sedan={speeds[0]:F1} bike={speeds[1]:F1} van={speeds[2]:F1} slip={slip:F1} airYaw={Mathf.DeltaAngle(yaw,m.transform.eulerAngles.y):F1}");
        m.SurfaceHeight=support;
    }
    static void CheckPerimeter(DeadlaneRun run,string label){
        var world=run.World;var motor=run.Motor;var d=world.District;
        Vector3 p=new Vector3(0,0,Yard.HalfWidth-24);p.y=d.GroundHeight(p);
        motor.Respawn(p,Quaternion.identity);world.ResetWorld();world.Follow(motor,run.Build,1);
        Capture(run,label+"-boundary");
        Physics.SyncTransforms();
        Vector3 probe=new Vector3(0,0,Yard.HalfWidth-1.0f);probe.y=d.GroundHeight(probe)+1.2f;
        Expect(Physics.Raycast(probe,Vector3.forward,out var hit,4f),"No visible collision surface at "+label+" boundary");
        Expect(Mathf.Abs(hit.point.z-DistrictGeometry.BoundaryFace)<.12f,"Wrong wall position");
        for(int i=0;i<600;i++){motor.Tick(.01f,1,0,false,false);world.Collide(motor);}
        Expect(Mathf.Abs(motor.transform.position.z-Yard.HalfWidth)<.1f&&motor.SpeedKmh<1f,"Wall contact failed "+label);
        Debug.Log($"AFTERSHIFT WALL {label} mesh={hit.point.z:F2} vehicle={motor.transform.position.z:F2}");
    }
    static void BridgeReplay(DeadlaneRun run){
        var m=run.Motor;m.ExternalInput=true;
        m.Respawn(Vector3.zero,Quaternion.identity);run.World.Follow(m,run.Build,1);
        Capture(run,"replay-approach");
        bool slope=false;
        for(int tick=0;tick<1800&&m.transform.position.z<36;tick++){
            m.Tick(.01f,1,0,false,false);run.World.Collide(m);run.World.Follow(m,run.Build,.01f);
            if(!slope&&m.transform.position.z>=15){slope=true;Expect(run.World.MaxTireGap<.05f,"Wheel contact left the bridge slope");Debug.Log($"AFTERSHIFT TIRE slope maxGap={run.World.MaxTireGap:F3}m");Expect(m.Grounded&&m.transform.position.y>3,"No ramp ascent");Capture(run,"replay-ramp");}
        }
        Expect(m.Grounded&&Mathf.Abs(m.transform.position.y-DistrictGeometry.DeckHeight)<.01f,"Deck support incorrect");
        Expect(run.World.MaxTireGap<.05f,"Wheel contact left the bridge deck");Capture(run,"replay-deck");run.World.Orbit(73);run.World.Follow(m,run.Build,.1f);Capture(run,"replay-orbit");
        float deckY=m.transform.position.y;
        
        m.Respawn(new Vector3(-22,0,36),Quaternion.Euler(0,90,0));
        for(int i=0;i<700&&m.transform.position.x<0;i++){m.Tick(.01f,1,0,false,false);run.World.Collide(m);run.World.Follow(m,run.Build,.01f);}
        Expect(Mathf.Abs(m.transform.position.x)<.3f&&m.Grounded&&Mathf.Abs(m.transform.position.y)<.01f,"Underpass blocked");
        Capture(run,"replay-underpass");
        m.Tick(.01f,0,0,true,false);Expect(m.Grounded,"Handbrake lifted the rig beneath the bridge");
        Debug.Log($"AFTERSHIFT BRIDGE deck={deckY:F2} underpass={m.transform.position.y:F3} x={m.transform.position.x:F2} z={m.transform.position.z:F2}");
    }
    IEnumerator Start(){
        var sequence=Suite();
        while(true){
            bool more;
            try{more=sequence.MoveNext();}
            catch(Exception ex){Debug.LogException(ex);Application.Quit(2);yield break;}
            if(!more)break;
            yield return sequence.Current;
        }
        Debug.Log("AFTERSHIFT CHECKS PASSED");Application.Quit(0);
    }
    IEnumerator Suite(){
            var run=UnityEngine.Object.FindAnyObjectByType<DeadlaneRun>();
            Expect(run&&run.Phase=="Title","No title");
            if(AuditArg>=0){
                var kind=(VehicleKind)Enum.Parse(typeof(VehicleKind),Environment.GetCommandLineArgs()[AuditArg+1]);
                foreach(bool desert in new[]{false,true}){
                    run.SelectStage(desert);run.Motor.SetVehicle(kind);
                    int seed=917+(int)kind;
                    run.StartRun(seed);run.Motor.ExternalInput=true;
                    Debug.Log($"AFTERSHIFT AUDIT RIG {kind} {run.StageName} seed={seed}");
                    var route=FinishCourse(run,desert);
                    while(route.MoveNext())yield return route.Current;
                }
                yield break;
            }
            if(SilentPlaytest.MusicProbe){
                var check=ChoiceMusic(run);
                while(check.MoveNext())yield return check.Current;
                yield break;
            }
            Expect(run.Desert,"Desert should be selected on first launch");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-aftershift-gait")>=0){
                GaitCapture.Replay(run);yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-aftershift-gait-slope")>=0){
                SlopeGaitCapture.Replay(run);yield break;
            }
            DistrictChecks.Replay(run);
            VehicleSurfaceChecks.Replay(run);
            HandlingChecks.Replay(run);
            JumpCourse(run,true);JumpCourse(run,false);
            run.StartRun(917);var motor=run.Motor;motor.ExternalInput=true;
            BridgeReplay(run);run.StartRun(917);
            run.TogglePause();float t=run.Remaining;run.Step(.02f);Expect(run.Remaining==t,"Paused clock moved");run.TogglePause();
            Expect(!run.Build.OfferRelics()&&run.Build.Scrap==0,"Unfunded relic exchange");
            CheckRelics(run);
            CheckGarageAndInteractions(run);
            CheckDestruction(run);
            CheckGroundLoot(run);
            run.StartRun(917);
            var course=FinishCourse(run,false);
            while(course.MoveNext())yield return null;
            run.SelectStage(true);run.StartRun(917);course=FinishCourse(run,true);
            while(course.MoveNext())yield return null;
            run.StartRun(918);Expect(run.Build.RelicCount==0&&run.Loot.Count==0&&run.Motor.EngineRank==0,"Dirty restart");
            for(int i=0;i<13000&&run.Phase!="Lost";i++){if(run.Phase=="Upgrade")run.SelectUpgrade(1);run.Step(.01f);}
            Expect(run.Phase=="Lost","Idle run survived");

    }
    static IEnumerator ChoiceMusic(DeadlaneRun run){
        run.StartRun(917);run.Motor.ExternalInput=true;
        yield return new WaitForSecondsRealtime(.4f);
        var decks=run.GetComponents<AudioSource>();
        var score=Array.Find(decks,s=>s.clip&&s.clip.name=="badlands");
        Expect(score&&score.isPlaying&&AudioListener.volume==0,"Muted Badlands score failed to start");
        foreach(var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            Expect(source.mute,"Audio source in the music probe is unmuted");
        while(run.Build.UpgradePoints==0)run.Build.CollectCrystal();
        run.Step(.01f);
        foreach(string phase in new[]{"Upgrade","Draw"}){
            Expect(run.Phase==phase,"Did not enter expected score test phase");
            int start=score.timeSamples;
            yield return new WaitForSecondsRealtime(.6f);
            int end=score.timeSamples;
            Expect(score.isPlaying&&end-start>score.clip.frequency/4,"Score stopped during "+phase);
            if(phase=="Upgrade")run.SelectUpgrade(0);else run.SelectRelic(1);
            Expect(score.isPlaying&&score.timeSamples>=end,"Score restarted after "+phase);
            Debug.Log($"AFTERSHIFT MUTED SCORE {phase}: {start}->{end} samples, same deck after selection");
            if(phase=="Upgrade"){
                while(!run.Build.CanDrawRelic)run.Build.CollectScrap();
                run.Motor.Respawn(run.World.NearestMachine(run.Motor.transform.position),Quaternion.identity);
                run.DrawRelic();
            }
        }
        run.TogglePause();
        Expect(!score.isPlaying,"Pause menu must pause the score");
        run.TogglePause();
        Expect(score.isPlaying,"Pause menu failed to resume score");
        // A focus or rendering stall can span the whole crossfade window while the device keeps playing.
        var audio=run.GetComponent<DriveAudio>();
        audio.enabled=false;score.time=score.clip.length-.4f;
        float deadline=Time.realtimeSinceStartup+5;
        while(score.isPlaying&&Time.realtimeSinceStartup<deadline)yield return null;
        Expect(!score.isPlaying,"Music did not reach the end in the stall fixture");
        audio.enabled=true;yield return new WaitForSecondsRealtime(.35f);
        var next=Array.Find(decks,s=>s.isPlaying&&s.clip&&s.clip.name=="overdrive");
        Expect(next&&next.timeSamples>0,"Playlist stayed silent after missing its crossfade window");
        audio.StartFinale();yield return new WaitForSecondsRealtime(.25f);
        Expect(Array.Exists(decks,s=>s.isPlaying&&s.loop&&s.clip&&s.clip.name=="lastStand"),"Finale score did not start");
        run.ShowTitle();yield return new WaitForSecondsRealtime(.25f);
        Expect(Array.Exists(decks,s=>s.isPlaying&&s.clip&&s.clip.name=="garage"),"Garage score did not return");
        run.SelectStage(false);run.StartRun(919);run.Motor.ExternalInput=true;
        yield return new WaitForSecondsRealtime(.3f);
        Expect(Array.Exists(decks,s=>s.isPlaying&&s.clip&&s.clip.name=="music"),"Port restarted with the wrong score");
        Debug.Log("AFTERSHIFT AUDIO playlist recovered from a missed transition; finale, garage and Port restart passed at zero master volume");
        var sampler=run.GetComponentInChildren<SpuEffects>();
        sampler.GetComponent<AudioSource>().Stop();audio.enabled=false;
        run.TogglePause();
        // Let queued UI cues and the short reverb tail decay, then inspect PCM in memory.
        sampler.ReadMutedPeak(AudioSettings.outputSampleRate*2);
        audio.Cue("gun");float pausedGun=sampler.ReadMutedPeak(4096);
        audio.Cue("nav");float menu=sampler.ReadMutedPeak(8192);
        sampler.ReadMutedPeak(AudioSettings.outputSampleRate);
        run.TogglePause();sampler.ResetRun();audio.Cue("gun");
        float gun=sampler.ReadMutedPeak(8192);
        Expect(pausedGun<.001f&&menu>.002f&&gun>.01f,"SFX sampler failed the muted gameplay/menu routing check");
        Debug.Log($"AFTERSHIFT PCM muted capture: paused gun {pausedGun:F4}, menu {menu:F3}, active gun {gun:F3}");
    }

    static void CheckRelics(DeadlaneRun run){
        var a=new RunBuild(917);var b=new RunBuild(917);
        for(int i=0;i<100;i++){a.CollectScrap();b.CollectScrap();}
        for(int i=0;i<12;i++){
            int scrap=a.Scrap;
            Expect(a.OfferRelics()&&b.OfferRelics()&&a.RelicChoices.Count==3,"Missing offer");
            Expect(!a.OfferRelics()&&!a.TryTakeRelic(3)&&a.Scrap==scrap,"Invalid input changed the offer");
            for(int j=0;j<3;j++){
                Expect(a.RelicChoices[j]==b.RelicChoices[j],"Offer changed between equal seeds");
                for(int k=0;k<j;k++)Expect(a.RelicChoices[k]!=a.RelicChoices[j],"Repeated choice");
            }
            Expect(a.TryTakeRelic(i%3)&&b.TryTakeRelic(i%3)&&a.Scrap==scrap-RunBuild.RelicPrice&&!a.TryTakeRelic(i%3),"Repeated or mispriced relic purchase");
        }
        int total=0;bool stacked=false;
        foreach(var relic in a.OwnedRelics){int n=a.Count(relic);total+=n;stacked|=n>1;}
        Expect(stacked&&total==12&&total==a.RelicCount,"Duplicate relic lost");
        run.StartRun(917);var location=run.World.Machines[0];
        run.Motor.Respawn(location,Quaternion.identity);run.DrawRelic();
        Expect(run.Phase=="Drive"&&run.NearMachine,"Unfunded exchange broke the shop");
        for(int i=0;i<2*RunBuild.RelicPrice;i++)run.Build.CollectScrap();
        run.DrawRelic();
        Expect(run.Phase=="Draw"&&run.NearMachine&&run.Build.RelicCount==0,"Trade consumed before selection");
        var picked=run.Build.RelicChoices[2];
        run.SelectRelic(2);run.SelectRelic(2);run.DrawRelic();
        Expect(run.Phase=="Drive"&&!run.NearMachine&&run.Build.Count(picked)==1&&run.Build.Scrap==RunBuild.RelicPrice,"Used station still active");
        Expect((run.World.ApplyObstacleClearance(location,.94f)-location).sqrMagnitude<.001f,"Spent exchange left collision behind");
        run.StartRun(917);
        Expect(run.World.NearestMachine(location)==location,"Exchange not restored for a fresh run");
        Debug.Log($"AFTERSHIFT RELICS {total} purchases, 3 distinct offers, single-use exchange and restart passed");
    }
    static void CheckGarageAndInteractions(DeadlaneRun run){
        var car=run.Motor;
        run.StartRun(741);car.ExternalInput=true;
        for(int i=0;i<RunBuild.RelicPrice;i++)run.Build.CollectScrap();
        var station=run.World.NearestMachine(Vector3.zero);
        var ramp=new Vector3(4,0,12);ramp.y=run.World.District.SpawnHeight(ramp,DistrictGeometry.DeckHeight);
        Expect((ramp-station).magnitude<6.2f&&ramp.y>2,"Cross-layer station fixture is out of range");
        car.Respawn(ramp,Quaternion.identity);run.Interact();
        Expect(run.Phase=="Drive"&&!run.NearMachine&&!run.CanInteract,"Bought from a depot below the ramp");
        car.Respawn(station+Vector3.up*2,Quaternion.identity);car.Tick(.01f,0,0,false,false);run.DrawRelic();
        Expect(!car.Grounded&&run.Phase=="Drive"&&!run.NearMachine,"Opened an exchange in mid-air");
        car.Respawn(station,Quaternion.identity);run.Interact();run.SelectRelic(0);
        Expect(run.Build.RelicCount==1&&!run.NearMachine,"Grounded purchase near the same station failed");
        for(int i=0;i<=RunBuild.MaxEngineRank;i++){
            while(run.Build.UpgradePoints==0)run.Build.CollectCrystal();
            run.Step(.01f);run.SelectUpgrade((int)RunBuild.Upgrade.Engine);
        }
        Expect(run.Phase=="Upgrade"&&run.Build.UpgradePoints==1&&run.Build.EngineRank==RunBuild.MaxEngineRank,"MAX upgrade spent a point");
        run.SelectUpgrade((int)RunBuild.Upgrade.Armor);
        Expect(run.Phase=="Drive"&&run.Build.UpgradePoints==0,"A capped engine trapped the driver in the workshop");
        car.Respawn(new Vector3(126,14,126),Quaternion.Euler(0,63,0));car.Tick(.01f,1,0,false,true);
        var stage=run.World;var kind=car.Kind;
        run.ShowTitle();
        Expect(run.Phase=="Title"&&run.World==stage&&car.Kind==kind&&car.Grounded&&car.SpeedKmh==0&&
            DeadlaneRun.Flat(car.transform.position).sqrMagnitude<.001f&&Mathf.Abs(car.transform.position.y-stage.District.GroundHeight(Vector3.zero))<.001f&&
            Quaternion.Angle(car.transform.rotation,Quaternion.identity)<.01f,"Garage retained the driving pose, or reset vehicle/stage selection");
        Expect(run.Health==car.MaxHealth&&run.Build.RelicCount==0&&run.Build.Level==1&&run.Remaining==DeadlaneRun.RoundSeconds&&
            stage.NearestMachine(station)==station&&run.EnemyCount==0,"Garage retained the previous run or destroyed scenery");
        Debug.Log("AFTERSHIFT SYSTEMS airborne and cross-level exchanges, funded ground trade, capped upgrade and parked garage passed");
    }
    static void CheckGroundLoot(DeadlaneRun run){
        const float dt=.025f;
        var motor=run.Motor;
        foreach(VehicleKind kind in Enum.GetValues(typeof(VehicleKind))){
            motor.SetVehicle(kind);run.StartRun(917);motor.ExternalInput=true;
            var drop=Vector3.forward*(Yard.VehicleLength(kind)*2+.05f);
            run.Loot.Drop(drop);
            for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
            Expect(run.Build.XP==0,"Outside pickup radius: "+kind);
            motor.Respawn(Vector3.forward*.10f,Quaternion.identity);
            for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
            Expect(run.Build.XP==1,"Inside pickup radius: "+kind);
        }
        motor.SetVehicle(VehicleKind.Sedan);run.StartRun(917);
        var deck=new Vector3(0,DistrictGeometry.DeckHeight,36);
        run.Loot.Drop(deck);
        motor.Respawn(new Vector3(0,0,36),Quaternion.identity);
        for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
        Expect(run.Build.XP==0,"Picked a crystal through the bridge");
        motor.Respawn(deck,Quaternion.identity);
        for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
        Expect(run.Build.XP==1,"Bridge crystal unreachable");
        var low=new Vector3(0,0,12);var high=new Vector3(0,0,16);
        low.y=run.World.District.SpawnHeight(low,deck.y);high.y=run.World.District.SpawnHeight(high,deck.y);
        foreach(var start in new[]{low,high}){
            var end=start==low?high:low;
            motor.Respawn(start,Quaternion.identity);run.Loot.Drop(end);
            int xp=run.Build.XP;
            for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
            Expect(run.Build.XP==xp+1,"A change of grade broke pickup range on one continuous ramp");
        }
        run.StartRun(917);
        for(int i=0;i<80;i++)run.Loot.Drop(Vector3.zero);
        Expect(run.Loot.Count>80&&run.Loot.Count<160&&run.Build.Scrap==0,"Scrap must be a chance drop on the ground");
        int rolled=run.Loot.Count-80;
        for(int i=0;i<12;i++)run.Loot.Tick(motor,run.Build,dt);
        Expect(run.Loot.Count==0&&run.Build.Scrap==rolled,"Lost or duplicated Scrap");
        var kit=run.World.Repairs[0];
        motor.Respawn(kit,Quaternion.identity);
        run.Interact();
        Expect(run.Build.Scrap==rolled&&run.World.NearestRepair(kit,1)>=0,"Full hull consumed a paid repair");
        run.StartRun(917);
        for(int i=0;i<4;i++)run.Build.CollectCrystal();
        run.Step(dt);run.SelectUpgrade(0);
        for(int i=0;i<40&&run.Loot.Count==0;i++)run.Step(dt);
        Expect(run.Loot.Count>0&&run.Build.XP==0,"Ranged kill must leave crystal loot without awarding XP");
        var crystal=run.Loot.FirstDropPosition;
        var toCar=DeadlaneRun.Flat(motor.transform.position-crystal).normalized;
        var eye=run.World.Eye;
        var from=crystal+toCar*4+Vector3.up*2;
        eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(crystal+Vector3.up*.45f-from));
        Capture(run,"ranged-crystal-drop");
        run.StartRun(917);
        Expect(run.Loot.Count==0&&run.Build.XP==0&&run.Build.Scrap==0,"Loot survived a restart");
        for(int i=0;i<800&&run.Health==motor.MaxHealth;i++)run.Step(dt);
        Expect(run.Health>0&&run.Health<motor.MaxHealth,"Repair fixture needs a damaged car");
        motor.Respawn(kit,Quaternion.identity);
        float damaged=run.Health;
        run.Interact();
        Expect(run.Health==damaged&&run.World.NearestRepair(kit,1)>=0,"Unfunded repair consumed the cache");
        for(int i=0;i<RunBuild.RepairPrice;i++)run.Build.CollectScrap();
        run.Interact();
        Expect(run.Health>damaged&&run.Build.Scrap==0&&run.World.NearestRepair(kit,1)<0,"Paid repair failed");
        run.StartRun(917);
        Debug.Log($"AFTERSHIFT LOOT 3 vehicle radii, bridge layers, ranged kill, reset; {rolled}/80 bonus Scrap");
    }
    static void CheckDestruction(DeadlaneRun run){
        var world=run.World;var m=run.Motor;
        foreach(VehicleKind kind in new[]{VehicleKind.Sedan,VehicleKind.Bike,VehicleKind.Van}){
            m.SetVehicle(kind);run.StartRun(917);
            Expect(run.Health==m.MaxHealth,"Wrong starting health");
            world.Follow(m,run.Build,1);
            Capture(run,"vehicle-"+kind);
            world.Showroom(m,2f);Capture(run,"showroom-"+kind);
        }
        m.SetVehicle(VehicleKind.Sedan);run.StartRun(917);
        Vector3 p=world.Machines[0];var near=p-Vector3.forward;
        m.Respawn(near,Quaternion.identity);
        world.Collide(m);
        Expect(world.NearestMachine(p)==p,"Station broke at parking speed");
        m.Respawn(new Vector3(-145,0,-145),Quaternion.identity);
        for(int i=0;i<1100;i++)m.Tick(.01f,1,0,false,true);
        float impact=m.SpeedKmh;m.transform.position=near;
        world.Collide(m);Physics.SyncTransforms();
        Debug.Log($"AFTERSHIFT STRIKE speed={impact} target={p} nearest={world.NearestMachine(p)} clearance={world.ApplyObstacleClearance(near,.94f)-near}");
        Expect(world.NearestMachine(p)!=p && (world.ApplyObstacleClearance(near,.94f)-near).sqrMagnitude<.001f,"Broken station left a solid or prompt");
        // At speed a city fence opens along the same bay as its meshes.
        m.transform.position=new Vector3(24,0,Yard.HalfWidth+.12f);world.Collide(m);Physics.SyncTransforms();
        Expect(m.transform.position.z>Yard.HalfWidth,"Breached fence still blocks the vehicle");
        var probe=new Vector3(24,1,Yard.HalfWidth-1);
        Expect(!Physics.Raycast(probe,Vector3.forward,4f),"Breached fence left a physics wall");
        // Hit a bridge support from the outside, eliminating both the elevated deck and its supports.
        m.SetVehicle(VehicleKind.Van);
        m.transform.position=new Vector3(DistrictGeometry.HalfLane-.55f,0,36-DistrictGeometry.HalfDeck+3.1f-1.35f);
        world.Collide(m);
        if(world.District.Support(new Vector3(0,6.2f,36),6.2f,6.2f)>0){
            // A slower collision may require a second run at the pier.
            m.Respawn(new Vector3(-145,0,-145),Quaternion.identity);
            for(int i=0;i<1100;i++)m.Tick(.01f,1,0,false,true);
            m.transform.position=new Vector3(DistrictGeometry.HalfLane-.55f,0,36-DistrictGeometry.HalfDeck+3.1f-1.35f);
            world.Collide(m);
        }
        Expect(world.District.Support(new Vector3(0,6.2f,36),6.2f,6.2f)<.1f,"Destroyed bridge left a phantom deck");
        var outside=new Vector3(probe.x,0,Yard.HalfWidth+8);
        Expect(world.ApplyObstacleClearance(outside,.66f)==outside,"Only the vehicle could use the fence breach");
        Expect(world.ApplyObstacleClearance(outside+Vector3.right*24,.66f).z<outside.z,"An intact neighbouring bay let the horde through");
        m.SetVehicle(VehicleKind.Sedan);m.Respawn(outside,Quaternion.identity);
        float parkedHull=run.Health;
        for(int i=0;i<1000&&run.Health==parkedHull;i++)run.Step(.025f);
        Expect(run.Health<parkedHull,"A parked driver was untouchable on the breached bypass");
        world.ResetWorld();m.SetVehicle(VehicleKind.Sedan);
        Expect(world.NearestMachine(p)==p&&world.District.Support(new Vector3(0,6.2f,36),6.2f,6.2f)>6,"Restart did not restore structures");
        Debug.Log($"AFTERSHIFT BREAK station at {impact:F0} km/h, clearance and restart verified");
    }
    static IEnumerator FinishCourse(DeadlaneRun run,bool desert){
            const int timedFrameCount=120;
            var frameMs=AuditArg>=0?new float[timedFrameCount]:null;
            int timedFrames=0;
            var motor=run.Motor;
            var dest=new Vector3(0,0,39);int upgrades=0,draws=0,peak=0,corner=0;bool jumped=false;
            Vector3[] loop={new Vector3(0,0,36),new Vector3(36,0,36),new Vector3(36,0,0),new Vector3(0,0,0)};
            const float step=.025f;
            for(int i=0;i<(DeadlaneRun.RoundSeconds+DeadlaneRun.ExtractionGrace+10)/step&&run.Phase!="Win"&&run.Phase!="Lost";i++){
                if(run.Phase=="Upgrade"){
                    int rank=run.Build.WeaponRank==0?0:run.Build.EngineRank==0?2:run.Health<run.Motor.MaxHealth*.78f||run.Build.WeaponRank>run.Build.ArmorRank*3+1?1:0;
                    run.SelectUpgrade(rank);upgrades++;continue;
                }
                if(run.Phase=="Draw"){run.SelectRelic(0);continue;}
                Vector3 p=DeadlaneRun.Flat(motor.transform.position);
                const float repairThreshold=.55f;
                int repair=run.Health<motor.MaxHealth*repairThreshold&&run.Build.Scrap>=RunBuild.RepairPrice
                    ?run.World.NearestRepair(motor.transform.position,float.PositiveInfinity):-1;
                if(repair>=0&&run.CanInteract&&run.InteractionPrompt.Contains("Repair")){run.Interact();continue;}
                if(draws<6&&run.NearMachine&&run.Build.CanDrawRelic){run.DrawRelic();draws++;continue;}
                if(repair>=0&&!run.BossDead)dest=run.World.Repairs[repair];
                else if((run.BossDead&&run.Remaining<10)||run.AliveBossHP>0)dest=run.Destination;
                else if(draws==0&&run.Build.CanDrawRelic)dest=run.World.NearestMachine(p);
                else{
                    if((loop[corner]-p).magnitude<5)corner=(corner+1)%loop.Length;
                    dest=loop[corner];
                }
                Vector3 delta=DeadlaneRun.Flat(dest-p);
                float angle=Vector3.SignedAngle(motor.transform.forward,delta,Vector3.up);
                bool turn=Mathf.Abs(angle)>39&&motor.SpeedKmh>46;
                bool boost=motor.SpeedKmh>55&&Mathf.Abs(angle)<18&&run.Build.EngineRank>0;
                bool park=run.BossDead&&run.Remaining<10&&delta.magnitude<3;
                bool finalTarget=run.AliveBossHP>0||run.BossDead&&run.Remaining<10;
                float targetSpeed=park?0:Mathf.Clamp(delta.magnitude*1.9f,23,64);
                float pedal=finalTarget?Mathf.Clamp((targetSpeed-motor.SpeedKmh)/9f,-1,1):1;
                if(park&&motor.SpeedKmh<2)pedal=0;
                motor.Tick(step,pedal,Mathf.Clamp(angle/26,-1,1),turn||park,boost&&!finalTarget);
                if(!motor.Grounded)jumped=true;
                run.Step(step);peak=Mathf.Max(peak,run.EnemyCount);
                
                if(frameMs!=null&&i>=6000&&timedFrames<frameMs.Length){
                    run.World.Follow(motor,run.Build,step);
                    yield return null;
                    frameMs[timedFrames++]=Time.unscaledDeltaTime*1000;
                    if(timedFrames==frameMs.Length){
                        Array.Sort(frameMs);
                        Debug.Log($"AFTERSHIFT FRAME TIME {motor.Kind} {run.StageName} median={frameMs[timedFrames/2]:F1}ms p95={frameMs[113]:F1}ms n={timedFrames}");
                    }
                }else if(i%250==0)yield return null;
                if(i==1800||i==3500||i==5900){
                    for(int f=0;f<60;f++)run.World.Follow(motor,run.Build,.016f);
                    Capture(run,(desert?"desert-fight-":"replay-fight-")+i);
                }
            }
            Debug.Log($"AFTERSHIFT RUN desert={desert} {run.Phase} time={DeadlaneRun.RoundSeconds-run.Remaining+DeadlaneRun.ExtractionGrace-run.ExtractionRemaining:F1} health={run.Health:F1} upgrades={upgrades} draws={draws} peak={peak} jump={jumped} rank={run.Build.WeaponRank} boss={run.AliveBossHP}");
            Expect(upgrades>0&&draws>0,"Representative route failed to progress");
            if(AuditArg<0)Expect(run.Phase=="Win","Road course failed to defeat boss and reach extraction");
            else Expect(run.Phase=="Win"||run.Phase=="Lost","Vehicle course did not resolve");
    }
}

#endif
