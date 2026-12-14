using UnityEngine;

// The motor owns the trajectory. The shell follows its four supports; the wheels reach the surface beneath them.
public sealed class WheelContact {
    const float MaxTravel=.24f, EdgeTolerance=.48f, Droop=.08f;
    readonly Vector3[] axles=new Vector3[4], soles=new Vector3[4];
    readonly float[] floor=new float[4];
    Vector3 velocity,lastPosition,bodyUp;
    Vector2 lean;
    float compression,springSpeed,lastClimb,rideOffset,phase;
    bool wasGrounded,initialized;
    public float Phase=>phase;
    public float MaxTireGap {get;private set;}
    public Vector4 Travel {get;private set;}
    public Vector3 Sole(int index,Transform shell)=>shell.TransformPoint(soles[index]+Vector3.up*Travel[index]);
    public void Reset(){initialized=false;}

    // The mesh is an octagonal (bike: decagonal) prism. Contact switches between its rotating vertices.
    // Choose the rubber corner facing the supporting plane, including the tyre width on banked ground.
    Vector3 Patch(Vector3 localNormal,int sides,float radius,float width){
        float low=float.PositiveInfinity;
        Vector3 bottom=Vector3.zero;
        for(int k=0;k<sides;k++){
            float angle=(k+.5f)*2*Mathf.PI/sides-phase;
            var point=new Vector3(0,radius*(1+Mathf.Sin(angle)),radius*Mathf.Cos(angle));
            float separation=point.y*localNormal.y+point.z*localNormal.z;
            if(separation<low){low=separation;bottom=point;}
        }
        bottom.x=-Mathf.Sign(localNormal.x)*width*.5f;
        return bottom;
    }

    public void Settle(DriveMotor car,DistrictGeometry ground,Transform shell,Vector3 up,float dt){
        var rig=car.transform;
        Vector3 p=rig.position,centre=p-Vector3.up*car.AirHeight;
        bool bike=car.Kind==VehicleKind.Bike,van=car.Kind==VehicleKind.Van;
        float x=bike?0:van?1.15f:1.06f,front=bike?.85f:van?1.49f:1.36f,back=bike?.86f:front;
        float radius=bike?.36f:van?.43f:.38f;
        bool snap=!initialized||(p-lastPosition).sqrMagnitude>20f||dt>=.5f;
        dt=Mathf.Clamp(dt,.001f,.05f);
        float blend=1-Mathf.Exp(-8f*dt);
        Vector3 delta=snap?Vector3.zero:p-lastPosition;
        phase=snap?0:Mathf.Repeat(phase+Vector3.Dot(delta,rig.forward)/radius,2*Mathf.PI);
        Vector3 accel=snap?Vector3.zero:rig.InverseTransformDirection((car.PlanarVelocity-velocity)/dt);
        Vector2 aim=car.Grounded?new Vector2(Mathf.Clamp(-accel.z*.12f,-4f,4f),
            Mathf.Clamp(accel.x*(bike?-.75f:.17f),bike?-16f:-5f,bike?16f:5f)):Vector2.zero;
        lean=snap?Vector2.zero:Vector2.Lerp(lean,aim,blend);
        if(snap){compression=springSpeed=0;}
        else{
            if(!wasGrounded&&car.Grounded)springSpeed=Mathf.Clamp(lastClimb*.45f,-3.8f,0);
            springSpeed+=(-105f*compression-16f*springSpeed)*dt;
            compression=Mathf.Clamp(compression+springSpeed*dt,-.17f,.04f);
        }

        Vector3 heading=rig.forward;
        // A discontinuity across the end of a bridge is a ledge, not a near-vertical driving surface.
        up=Vector3.RotateTowards(Vector3.up,up,58*Mathf.Deg2Rad,0);
        var road=Quaternion.LookRotation(Vector3.ProjectOnPlane(heading,up),up);
        for(int i=0;i<4;i++){
            axles[i]=new Vector3((i%2==0?-1:1)*x,0,i<2?front:-back);
            Vector3 foot=centre+road*axles[i];
            float raw=ground.Support(foot,foot.y,foot.y);
            floor[i]=Mathf.Clamp(raw,foot.y-EdgeTolerance,foot.y+EdgeTolerance);
        }
        Vector3 along=road*Vector3.forward*(front+back);
        along.y=(floor[0]+floor[1]-floor[2]-floor[3])*.5f;
        Vector3 across=road*Vector3.right*Mathf.Max(2*x,.1f);
        if(!bike)across.y=(floor[1]+floor[3]-floor[0]-floor[2])*.5f;
        Vector3 surfaceUp=Vector3.Cross(along,across).normalized;
        float air=car.Grounded?0:Mathf.SmoothStep(0,1,Mathf.Clamp01(car.AirHeight/1.35f));
        Vector3 targetUp=surfaceUp;
        float climb=delta.y/dt;
        if(!car.Grounded){
            float forward=Vector3.Dot(car.PlanarVelocity,heading);
            float pitch=Mathf.Clamp(Mathf.Atan2(climb,Mathf.Max(5,Mathf.Abs(forward)))*Mathf.Rad2Deg*.55f,-17,24);
            if(forward<0)pitch=-pitch;
            pitch*=Mathf.Clamp01(Mathf.Abs(forward)/4);
            targetUp=Vector3.Slerp(surfaceUp,Quaternion.AngleAxis(-pitch,rig.right)*Vector3.up,air);
        }
        bodyUp=snap?targetUp:Vector3.RotateTowards(bodyUp,targetUp,(car.Grounded?135:70)*Mathf.Deg2Rad*dt,0);
        var rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(heading,bodyUp),bodyUp)*Quaternion.Euler(lean.x,0,lean.y);
        float offset=Mathf.Lerp((floor[0]+floor[1]+floor[2]+floor[3])*.25f-centre.y,0,air);
        rideOffset=snap?offset:Mathf.MoveTowards(rideOffset,offset,3.5f*dt);
        shell.SetPositionAndRotation(p+Vector3.up*(rideOffset+compression),rotation);
        Vector3 localNormal=Quaternion.Inverse(rotation)*surfaceUp;
        Vector3 frontPatch=Patch(localNormal,bike?10:8,radius,bike?.18f:.31f);
        Vector3 backPatch=bike?Patch(localNormal,10,radius,.22f):frontPatch;
        Vector4 offsets=Vector4.zero;
        MaxTireGap=0;
        for(int i=0;i<4;i++){
            soles[i]=axles[i]+(i<2?frontPatch:backPatch);
            Vector3 foot=shell.TransformPoint(soles[i]);
            float expected=ground.Support(foot,Mathf.Lerp(floor[i],centre.y,air),floor[i]);
            // The strut follows the shell, so its contact point slides horizontally on an incline.
            float stroke=(expected-foot.y)*surfaceUp.y/Mathf.Max(.4f,Vector3.Dot(shell.up,surfaceUp));
            offsets[i]=Mathf.Lerp(Mathf.Clamp(stroke,-MaxTravel,MaxTravel),-Droop,air);
            Vector3 settled=foot+shell.up*offsets[i];
            float roadY=ground.Support(settled,Mathf.Lerp(floor[i],centre.y,air),floor[i]);
            MaxTireGap=Mathf.Max(MaxTireGap,Mathf.Abs(settled.y-roadY));
        }
        Travel=offsets;
        lastClimb=climb;velocity=car.PlanarVelocity;lastPosition=p;wasGrounded=car.Grounded;initialized=true;
    }
}
