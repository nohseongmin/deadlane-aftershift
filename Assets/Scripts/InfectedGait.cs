using UnityEngine;

// Strides are measured in body heights. A planted sole keeps its world position even as the
// actor turns. The swinging leg catches up using an ankle target and a two-segment knee.
public sealed class InfectedGait {
    public struct Foot {
        public Vector4 boot;
        public Vector3 knee,plant;
        public Quaternion orientation,plantOrientation;
        public bool planted;
    }
    public Foot left,right;
    public Vector3 WeightShift {get;private set;}
    public float ArmSwing {get;private set;}
    static readonly float[] CycleStride={1.08f,1.40f,.88f,.94f};
    static readonly float[] Stance={.55f,.43f,.60f,.58f};
    static readonly float[] Lift={.087f,.17f,.109f,.12f};
    readonly int kind;
    readonly float size;
    bool started;
    Vector3 last;
    Vector3 grade,gradePoint;
    public InfectedGait(int kind,float size){this.kind=kind;this.size=size;}
    public float Advance(float metres)=>metres/(size*CycleStride[kind]);
    public static Vector3 Hip(int kind,int side)=>new Vector3(side*(kind>=2?.135f:.079f),kind>=2?.38f:.45f,0);
    public static Vector3 Ankle(int kind,int side)=>new Vector3(side*(kind>=2?.174f:.102f),.068f,-.035f);

    public void Pose(Transform root,DistrictGeometry ground,float phase){
        if((root.position-last).sqrMagnitude>size*size)started=false;
        last=root.position;
        if(!started||(last-gradePoint).sqrMagnitude>.36f){
            grade=SurfaceNormal(ground,last,last.y);gradePoint=last;
        }
        float cycle=Mathf.Repeat(phase,1);
        // Four distinct poses per step: contact, compression, passing and toe-off.
        float step=cycle*8;int key=Mathf.FloorToInt(step);float mix=Mathf.SmoothStep(0,1,step-key);
        float beat=Mathf.Lerp(Mathf.Cos(key*Mathf.PI*.25f),Mathf.Cos((key+1)*Mathf.PI*.25f),mix);
        float sink=Mathf.Sin(cycle*Mathf.PI*2)*Mathf.Sin(cycle*Mathf.PI*2);
        WeightShift=new Vector3(-beat*(kind==1?.014f:.029f),-.019f-sink*(kind==1?.036f:.028f),.012f+sink*.011f);
        ArmSwing=beat;
        Place(ref left,-1,cycle,root,ground);
        Place(ref right,1,Mathf.Repeat(cycle+.5f,1),root,ground);
        started=true;
    }
    static Vector3 SurfaceNormal(DistrictGeometry ground,Vector3 point,float level){
        const float probe=.18f;
        float dx=ground.Support(point+Vector3.right*probe,level,level)-ground.Support(point-Vector3.right*probe,level,level);
        float dz=ground.Support(point+Vector3.forward*probe,level,level)-ground.Support(point-Vector3.forward*probe,level,level);
        return new Vector3(-Mathf.Clamp(dx,-.65f,.65f),2*probe,-Mathf.Clamp(dz,-.65f,.65f)).normalized;
    }
    Quaternion SupportSole(ref Vector3 point,Transform root,DistrictGeometry ground){
        Vector3 offset=point-root.position;offset.y=0;
        float estimate=root.position.y-Vector3.Dot(grade,offset)/grade.y;
        point.y=ground.Support(point,estimate,estimate);
        Vector3 normal=SurfaceNormal(ground,point,point.y);
        return Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward,normal),normal);
    }
    void Place(ref Foot foot,int side,float phase,Transform root,DistrictGeometry ground){
        float stance=Stance[kind],stride=CycleStride[kind];
        bool down=phase<stance;
        Vector3 rest=Ankle(kind,side);
        Vector3 sole=new Vector3(rest.x,0,(stance*.5f-phase)*stride);
        Vector3 soleWorld=root.TransformPoint(sole);
        if(!started||down&&!foot.planted||(foot.plant-root.position).sqrMagnitude>size*size){
            // Start an already swinging foot at its lift-off location.
            if(!down)soleWorld=root.TransformPoint(new Vector3(rest.x,0,-stride*stance*.5f));
            foot.plantOrientation=SupportSole(ref soleWorld,root,ground);
            foot.plant=soleWorld;
        }
        float toe=0;
        Quaternion rotation=foot.plantOrientation;
        if(down)soleWorld=foot.plant;
        else{
            float swing=(phase-stance)/(1-stance);
            // At landing the travelling body will be (1-phase) of a stride further ahead.
            var localGoal=new Vector3(rest.x,0,(stance*.5f+1-phase)*stride);
            var goal=root.TransformPoint(localGoal);
            float blend=swing*swing*(3-2*swing);
            soleWorld=Vector3.Lerp(foot.plant,goal,blend);
            Quaternion tangent=SupportSole(ref soleWorld,root,ground);
            float arc=Mathf.Sin(Mathf.PI*swing);
            soleWorld.y+=size*Lift[kind]*arc;
            toe=-.38f*arc*(1-swing)+.21f*arc*swing;
            rotation=Quaternion.Slerp(foot.plantOrientation,tangent,blend)*Quaternion.AngleAxis(toe*Mathf.Rad2Deg,Vector3.right);
        }
        foot.planted=down;
        foot.orientation=Quaternion.Inverse(root.rotation)*rotation;
        Vector3 ankle=root.InverseTransformPoint(soleWorld)+foot.orientation*Vector3.up*.068f;
        foot.boot=new Vector4(ankle.x,ankle.y,ankle.z,toe);
        Vector3 hip=Hip(kind,side)+WeightShift;
        Vector3 delta=ankle-hip;
        float distance=Mathf.Max(.001f,delta.magnitude);
        Vector3 axis=delta/distance;
        float segment=kind>=2?.226f:.262f;
        Vector3 bend=Vector3.ProjectOnPlane(new Vector3(side*.15f,0,1),axis).normalized;
        foot.knee=(hip+ankle)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,segment*segment-distance*distance*.25f));
    }
}
