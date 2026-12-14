#if AFTERSHIFT_TEST
using System;
using System.IO;
using System.Collections;
using UnityEngine;

public sealed class RunChecks : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach(){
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
            Expect(run.Desert,"Desert should be selected on first launch");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-aftershift-gait")>=0){
                GaitCapture.Replay(run);yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-aftershift-gait-slope")>=0){
                SlopeGaitCapture.Replay(run);yield break;
            }
            JumpCourse(run,true);JumpCourse(run,false);
            run.StartRun(917);var motor=run.Motor;motor.ExternalInput=true;
            BridgeReplay(run);run.StartRun(917);
            run.TogglePause();float t=run.Remaining;run.Step(.02f);Expect(run.Remaining==t,"Paused clock moved");run.TogglePause();
            Expect(!run.Build.TryDrawRelic(out _)&&run.Build.Scrap==0,"Unfunded relic draw");
            CheckRelics();
            CheckDestruction(run);
            run.StartRun(917);
            var course=FinishCourse(run,false);
            while(course.MoveNext())yield return null;
            run.SelectStage(true);run.StartRun(917);course=FinishCourse(run,true);
            while(course.MoveNext())yield return null;
            run.StartRun(918);Expect(run.Build.RelicCount==0&&run.Kills==0&&run.Motor.EngineRank==0,"Dirty restart");
            for(int i=0;i<13000&&run.Phase!="Lost";i++){if(run.Phase=="Upgrade")run.SelectUpgrade(1);run.Step(.01f);}
            Expect(run.Phase=="Lost","Idle run survived");

    }
    static void CheckRelics(){
        var a=new RunBuild(917);var b=new RunBuild(917);
        for(int i=0;i<100;i++){a.OnKill();b.OnKill();}
        for(int i=0;i<12;i++){
            Expect(a.TryDrawRelic(out var first)&&b.TryDrawRelic(out var second)&&first==second,"Draw sequence changed between equal seeds");
        }
        int total=0;bool stacked=false;
        foreach(var relic in a.OwnedRelics){int n=a.Count(relic);total+=n;stacked|=n>1;}
        Expect(stacked&&total==12&&total==a.RelicCount,"Duplicate relic lost");
        Debug.Log($"AFTERSHIFT RELICS {total} pulls, {a.OwnedRelics.Count} unique");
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
        world.ResetWorld();m.SetVehicle(VehicleKind.Sedan);
        Expect(world.NearestMachine(p)==p&&world.District.Support(new Vector3(0,6.2f,36),6.2f,6.2f)>6,"Restart did not restore structures");
        Debug.Log($"AFTERSHIFT BREAK station at {impact:F0} km/h, clearance and restart verified");
    }
    static IEnumerator FinishCourse(DeadlaneRun run,bool desert){
            var motor=run.Motor;
            var dest=new Vector3(0,0,39);int upgrades=0,draws=0,peak=0,corner=0;bool jumped=false;
            Vector3[] loop={new Vector3(0,0,36),new Vector3(36,0,36),new Vector3(36,0,0),new Vector3(0,0,0)};
            const float step=.025f;
            for(int i=0;i<(DeadlaneRun.RoundSeconds+DeadlaneRun.ExtractionGrace+10)/step&&run.Phase!="Win"&&run.Phase!="Lost";i++){
                if(run.Phase=="Upgrade"){
                    int rank=run.Build.WeaponRank==0?0:run.Build.EngineRank==0?2:run.Health<run.Motor.MaxHealth*.78f||run.Build.WeaponRank>run.Build.ArmorRank*3+1?1:0;
                    run.SelectUpgrade(rank);upgrades++;continue;
                }
                if(run.Phase=="Draw"){run.ResumeDraw();continue;}
                Vector3 p=DeadlaneRun.Flat(motor.transform.position);
                if(draws<6&&run.NearMachine&&run.Build.CanDrawRelic){run.DrawRelic();draws++;continue;}
                if((run.BossDead&&run.Remaining<10)||run.AliveBossHP>0)dest=run.Destination;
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
                
                if(i%250==0)yield return null;
                if(i==1800||i==3500||i==5900){
                    for(int f=0;f<60;f++)run.World.Follow(motor,run.Build,.016f);
                    Capture(run,(desert?"desert-fight-":"replay-fight-")+i);
                }
            }
            Debug.Log($"AFTERSHIFT RUN desert={desert} {run.Phase} time={DeadlaneRun.RoundSeconds-run.Remaining+DeadlaneRun.ExtractionGrace-run.ExtractionRemaining:F1} kills={run.Kills} health={run.Health:F1} upgrades={upgrades} draws={draws} peak={peak} jump={jumped} rank={run.Build.WeaponRank} boss={run.AliveBossHP}");
            Expect(upgrades>0&&draws>0,"Representative route failed to progress");
            Expect(run.Phase=="Win","Road course failed to defeat boss and reach extraction");
    }
}

#endif
