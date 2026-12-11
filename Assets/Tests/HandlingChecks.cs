#if AFTERSHIFT_TEST
using System;
using UnityEngine;

internal static class HandlingChecks {
    const float Step=.01f;
    static void Require(bool passed,string message){if(!passed)throw new InvalidOperationException(message);}

    static void Transmission(DriveMotor motor){
        motor.Respawn(Vector3.zero,Quaternion.identity);
        motor.Tick(1.4f,1,0,false,false);
        motor.Tick(2.35f,-1,0,false,true);
        Require(motor.Gear==-1&&motor.PlanarVelocity.z<0&&!motor.Boosting,"Reverse or nitro interlock failed for "+motor.Kind);
        motor.Tick(2,1,0,false,false);
        Require(motor.Gear>0&&motor.PlanarVelocity.z>0&&Mathf.Abs(motor.transform.position.x)<.001f,
            "Straight forward/reverse change steered the "+motor.Kind);
        motor.Respawn(Vector3.zero,Quaternion.identity);
        motor.Tick(12,-1,0,false,false);
        float reverseKmh=motor.SpeedKmh;
        Require(motor.Gear==-1&&reverseKmh>18&&reverseKmh<=21.01f,"Reverse speed limiter failed for "+motor.Kind);
        motor.Respawn(Vector3.zero,Quaternion.identity);
        int highestGear=1,shifts=0;
        float shiftRpm=0;bool shifting=false;
        for(int i=0;i<1000;i++){
            motor.Tick(.02f,1,0,false,false);
            if(motor.Shifting&&!shifting){shiftRpm=motor.EngineRpm;shifts++;}
            if(shifting&&!motor.Shifting)Require(motor.EngineRpm<shiftRpm-300&&motor.Gear==highestGear+1,
                "Upshift did not drop RPM into the next gear on "+motor.Kind);
            highestGear=Mathf.Max(highestGear,motor.Gear);shifting=motor.Shifting;
        }
        Require(shifts>=3&&highestGear>=4&&motor.SpeedKmh<=motor.TopSpeedKmh+.1f,"Gear or top-speed progression failed for "+motor.Kind);
        Debug.Log($"AFTERSHIFT GEARS {motor.Kind} reverse={reverseKmh:F1} shifts={shifts} final={highestGear} kmh={motor.SpeedKmh:F1}");
    }

    static void CameraZoom(Yard world){
        world.ResetWorld();
        float initial=world.ZoomDistance;
        world.ScrollZoom(100);
        Require(Mathf.Approximately(initial,world.ZoomDistance),"Initial chase distance is not the closest wheel stop");
        world.ScrollZoom(-100);
        Require(world.ZoomDistance>initial+5,"Wheel did not zoom out");
        world.ResetOrbit(37);
        Require(Mathf.Approximately(initial,world.ZoomDistance)&&Mathf.Approximately(Yard.CameraYaw,37),"Camera reset did not restore closest view and heading");
        world.ScrollZoom(-3);world.ResetWorld();
        Require(Mathf.Approximately(initial,world.ZoomDistance),"Restart retained the previous wheel distance");
    }

    static void SmoothRoad(DriveMotor motor){
        // Four-metre triangles reproduce the slope seams in the desert surface mesh.
        motor.SurfaceHeight=(p,previous,estimated)=>{
            if(p.z<=0)return 0;
            float cell=Mathf.Floor(p.z/4)*4;
            return .17f*Mathf.Lerp(Mathf.Sin(cell*Mathf.PI/8),Mathf.Sin((cell+4)*Mathf.PI/8),(p.z-cell)/4);
        };
        motor.Respawn(Vector3.back*110,Quaternion.identity);
        int boostingTicks=0,coastingSeams=0;
        for(int i=0;i<1800&&motor.transform.position.z<150;i++){
            float z=motor.transform.position.z;
            bool boost=z>=36&&z<76;
            motor.Tick(Step,1,0,false,boost);
            Require(motor.Grounded,"Shallow road seam launched the car at z="+motor.transform.position.z);
            if(boost){
                boostingTicks++;
                Require(motor.Boosting&&motor.Nitro>0,"Boost interrupted across shallow road seams");
            }else if(z>0)coastingSeams++;
        }
        Require(motor.transform.position.z>=150&&motor.SpeedKmh>100&&boostingTicks>50&&coastingSeams>100,"Smooth road replay did not cross both test sections at cruising speed");
        Debug.Log($"AFTERSHIFT ROAD shallow 150m grounded exit={motor.SpeedKmh:F1}km/h boost={boostingTicks*Step:F2}s");
    }

    static void AirBoost(DeadlaneRun run){
        var m=run.Motor;var world=run.World;
        float edge=float.PositiveInfinity;
        m.SurfaceHeight=(p,previous,estimated)=>p.z<edge?12f:0f;
        m.Respawn(new Vector3(0,12,-45),Quaternion.identity);
        m.BoostDrainMultiplier=.75f;
        m.Tick(4,1,0,false,false);
        edge=m.transform.position.z+10;
        world.ResetWorld();world.Follow(m,run.Build,1);
        float fuel=m.Nitro,previousFov=world.Eye.fieldOfView;
        int ticks=0;
        do{
            m.Tick(Step,1,0,false,true);world.Follow(m,run.Build,Step);ticks++;
            Require(m.Boosting&&world.Eye.fieldOfView>=previousFov-.01f,"Boost lens dipped at takeoff");
            previousFov=world.Eye.fieldOfView;
        }while(m.Grounded&&ticks<150);
        Require(!m.Grounded,"Air boost replay did not reach the lip");
        float launch=m.SpeedKmh;
        for(int i=0;i<30;i++){
            m.Tick(Step,1,0,false,true);world.Follow(m,run.Build,Step);ticks++;
            Require(!m.Grounded&&m.Boosting&&world.Eye.fieldOfView>=previousFov-.01f,"Nitro or FOV interrupted in flight");
            previousFov=world.Eye.fieldOfView;
        }
        float burned=fuel-m.Nitro;
        Require(Mathf.Abs(burned-ticks*Step*25*.75f)<.05f&&m.SpeedKmh>launch+1,"Midair nitro thrust or fuel rate incorrect");
        fuel=m.Nitro;m.Tick(.16f,1,0,false,false);
        Require(!m.Grounded&&!m.Boosting&&Mathf.Approximately(m.Nitro,fuel),"Airborne release still used nitro");
        ticks=0;
        do{m.Tick(Step,1,0,false,true);ticks++;Require(m.Boosting,"Nitro failed to re-engage in flight or interrupted on landing");}
        while(!m.Grounded&&ticks<200);
        Require(m.Grounded&&Mathf.Abs(fuel-m.Nitro-ticks*Step*25*.75f)<.05f,"Nitro drain changed on touchdown");
        Debug.Log($"AFTERSHIFT AIR BOOST speed={launch:F1}->{m.SpeedKmh:F1} fuel={burned:F2} FOV={previousFov:F1}");
    }

    internal static void Replay(DeadlaneRun run){
        run.SelectStage(true);run.StartRun(917);
        var motor=run.Motor;var world=run.World;
        motor.ExternalInput=true;
        var terrain=motor.SurfaceHeight;
        try{
            CameraZoom(world);
            motor.SurfaceHeight=(point,previous,estimated)=>0;
            foreach(VehicleKind kind in Enum.GetValues(typeof(VehicleKind))){
                motor.SetVehicle(kind);Transmission(motor);motor.Respawn(Vector3.zero,Quaternion.identity);
                motor.Tick(9,1,0,false,false);
                motor.Tick(1.4f,1,1,false,false);
                float road=Vector3.Angle(motor.transform.forward,motor.PlanarVelocity);
                motor.Tick(1.4f,1,1,true,false);
                float slide=Vector3.Angle(motor.transform.forward,motor.PlanarVelocity);
                Require(motor.DriftAmount>.3f&&slide>12&&slide<42,"Handbrake drift did not settle for "+kind);
                motor.Tick(.7f,1,0,false,false);
                float recovered=Vector3.Angle(motor.transform.forward,motor.PlanarVelocity);
                Require(road<9&&recovered<5,"Excessive tire slip for "+kind);
                Debug.Log($"AFTERSHIFT CORNER {kind} road={road:F2} drift={slide:F2} recovered={recovered:F2}");
            }
            motor.SetVehicle(VehicleKind.Sedan);motor.Respawn(new Vector3(0,0,-37),Quaternion.identity);
            motor.Tick(4f,1,0,false,false);world.ResetWorld();world.Follow(motor,run.Build,1f);
            float normal=world.Eye.fieldOfView;
            float entrySpeed=motor.SpeedKmh;
            motor.Tick(2f,0,0,false,false);
            float coastLoss=entrySpeed-motor.SpeedKmh;
            Require(coastLoss>4f&&coastLoss<13f,"Throttle release did not produce progressive engine braking");
            Debug.Log($"AFTERSHIFT COAST entry={entrySpeed:F1} after2s={motor.SpeedKmh:F1}");
            motor.Respawn(new Vector3(0,0,-37),Quaternion.identity);
            motor.Tick(4f,1,0,false,false);world.ResetWorld();world.Follow(motor,run.Build,1f);
            RunChecks.Capture(run,"handling-fov-cruise");
            for(int i=0;i<24;i++){motor.Tick(Step,1,0,false,true);world.Follow(motor,run.Build,Step);}
            float wide=world.Eye.fieldOfView;
            Require(wide>normal+12&&world.TrackCursor==0,"Boost lens or clean tire track regression");
            RunChecks.Capture(run,"handling-fov-boost");
            for(int i=0;i<80;i++){motor.Tick(Step,0,0,false,false);world.Follow(motor,run.Build,Step);}
            Require(world.Eye.fieldOfView<wide-10&&world.TrackCursor==0,"Boost release or coasting produced a tire track");
            for(int i=0;i<50;i++){motor.Tick(Step,1,1,true,false);world.Follow(motor,run.Build,Step);}
            int marks=world.TrackCursor;Require(marks>0,"Handbrake did not lay tire marks");
            for(int i=0;i<45;i++){motor.Tick(Step,1,0,false,false);world.Follow(motor,run.Build,Step);}
            Require(marks==world.TrackCursor,"Handbrake release still laid marks");
            Debug.Log($"AFTERSHIFT BOOST FOV coast={normal:F1} boost={wide:F1} handbrake tracks={marks}");
            SmoothRoad(motor);
            AirBoost(run);
        }finally{motor.SurfaceHeight=terrain;motor.SetVehicle(VehicleKind.Sedan);}

        // This transect crosses the southern shoulder of the western mesa, away from the jump structures.
        var start=new Vector3(-73,0,-132);start.y=world.District.GroundHeight(start);
        motor.Respawn(start,Quaternion.identity);world.ResetWorld();world.Follow(motor,run.Build,1);
        bool inAir=false,touched=false,recorded=false;float peak=0;
        for(int i=0;i<1200&&motor.transform.position.z<-72;i++){
            float approachKmh=motor.SpeedKmh;
            motor.Tick(Step,1,0,false,false);world.Collide(motor);world.Follow(motor,run.Build,Step);
            if(!motor.Grounded){
                if(!inAir)Require(Mathf.Abs(motor.SpeedKmh-approachKmh)<1,"The mesa lip applied a sudden horizontal speed change");
                inAir=true;peak=Mathf.Max(peak,motor.AirHeight);
                if(!recorded&&motor.AirHeight>1.0f){RunChecks.Capture(run,"handling-mesa-air");recorded=true;}
            }else if(inAir){touched=true;RunChecks.Capture(run,"handling-mesa-land");break;}
        }
        Require(touched&&peak>1&&peak<1.65f,"The ordinary mesa failed to produce a modest launch and landing");
        motor.Respawn(start,Quaternion.identity);
        for(int i=0;i<3500&&motor.transform.position.z<-80;i++){
            motor.Tick(Step,motor.SpeedKmh<9?1:0,0,false,false);
            world.Collide(motor);
            Require(motor.Grounded,"A low-speed approach launched at the same crest");
        }
        Require(motor.transform.position.z>=-80,"Low-speed crest test did not reach its endpoint");
        Debug.Log($"AFTERSHIFT TERRAIN CREST peak={peak:F2}m low-speed grounded");

        // Fully extend the boom, then put the actual cliff between the driver and its requested view.
        Physics.SyncTransforms();world.ResetWorld();world.ScrollZoom(-100);
        motor.Respawn(Vector3.zero,Quaternion.identity);world.Follow(motor,run.Build,1);
        float clear=Vector3.Distance(motor.transform.position,world.Eye.transform.position);
        var edge=Vector3.back*(Yard.HalfWidth-2);
        edge.y=world.District.GroundHeight(edge);
        motor.Respawn(edge,Quaternion.identity);world.Follow(motor,run.Build,1);
        var eye=world.Eye.transform.position;
        float clipped=Vector3.Distance(edge,eye);
        Require(clear>12&&clipped<clear*.55f&&eye.z>-DistrictGeometry.BoundaryFace&&
            !Physics.Linecast(edge+Vector3.up*1.08f,eye),"Chase camera crossed the Badlands cliff or failed to draw in");
        Debug.Log($"AFTERSHIFT CAMERA zoom-out clear={clear:F2}m cliff={clipped:F2}m");
    }
}
#endif
