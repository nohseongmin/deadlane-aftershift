using System.Collections.Generic;
using UnityEngine;

// Seven authored models share one material. Joint pivots and motion channels live on the mesh,
// so a crowd needs one renderer per actor rather than a GameObject for every limb and wheel.
public sealed class FacetedActor {
    static readonly Mesh[] Fleet=new Mesh[3], Horde=new Mesh[4];
    static Material paint,vehiclePaint;
    static readonly int Pose=Shader.PropertyToID("_Pose");
    static readonly int LeftKnee=Shader.PropertyToID("_LeftKnee"),RightKnee=Shader.PropertyToID("_RightKnee");
    static readonly int LeftFoot=Shader.PropertyToID("_LeftFoot"),RightFoot=Shader.PropertyToID("_RightFoot"),Weight=Shader.PropertyToID("_Weight");
    static readonly int LeftSole=Shader.PropertyToID("_LeftSole"),RightSole=Shader.PropertyToID("_RightSole");
    readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
    readonly MeshRenderer renderer;
    public readonly Transform Root;

    public FacetedActor(Transform parent,string name){
        Root=new GameObject(name).transform;Root.SetParent(parent,false);
        Root.gameObject.AddComponent<MeshFilter>();
        renderer=Root.gameObject.AddComponent<MeshRenderer>();
        if(!paint){
            paint=new Material(Resources.Load<Shader>("ActorPaint")){enableInstancing=true};
            paint.mainTexture=Resources.Load<Texture2D>("ActorLivery");
        }
        renderer.sharedMaterial=paint;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    public void Vehicle(VehicleKind kind){
        int i=(int)kind;
        if(!Fleet[i])Fleet[i]=VehicleSculpt.Build(kind);
        if(!vehiclePaint){
            // The vehicle shader binds a filtered sampler to the original atlas;
            // the creature variant still uses the atlas's imported point sampler.
            vehiclePaint=new Material(paint){name="Filtered vehicle paint"};
            vehiclePaint.EnableKeyword("VEHICLE_SURFACE");
        }
        renderer.sharedMaterial=vehiclePaint;
        Root.GetComponent<MeshFilter>().sharedMesh=Fleet[i];
    }
    public void Creature(int kind,float height){
        if(!Horde[kind])Horde[kind]=InfectedSculpt.Build(kind);
        renderer.sharedMaterial=paint;
        Root.GetComponent<MeshFilter>().sharedMesh=Horde[kind];
        Root.localScale=Vector3.one*height;
    }
    static readonly int WheelTravel=Shader.PropertyToID("_WheelTravel");
    public void VehiclePose(float phase,Vector4 offsets){
        properties.SetVector(Pose,new Vector4(phase,0,0,0));
        properties.SetVector(WheelTravel,offsets);renderer.SetPropertyBlock(properties);
    }
    public void Walk(InfectedGait gait,float hit){
        properties.SetVector(Pose,new Vector4(gait.ArmSwing,hit,1,0));
        properties.SetVector(LeftFoot,gait.left.boot);properties.SetVector(RightFoot,gait.right.boot);
        properties.SetVector(LeftKnee,gait.left.knee);properties.SetVector(RightKnee,gait.right.knee);
        Quaternion left=gait.left.orientation,right=gait.right.orientation;
        properties.SetVector(LeftSole,new Vector4(left.x,left.y,left.z,left.w));
        properties.SetVector(RightSole,new Vector4(right.x,right.y,right.z,right.w));
        properties.SetVector(Weight,gait.WeightShift);
        renderer.SetPropertyBlock(properties);
    }
}

// Vertex-coloured rings, panels and tapered joints define the vehicle coachwork and the creatures.
public sealed class FacetBuilder {
    readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>(),joints=new List<Vector3>();
    readonly List<Vector2> channels=new List<Vector2>();
    readonly List<Vector3> tips=new List<Vector3>();
    readonly List<Vector3> paintUvs=new List<Vector3>();
    readonly List<Color32> colours=new List<Color32>();
    readonly List<int> triangles=new List<int>();
    Vector3 pivot,tip;Vector2 channel;
    public void Joint(Vector3 centre,float mode,float side){pivot=centre;tip=centre;channel=new Vector2(mode,side);}
    public void Bone(Vector3 start,Vector3 end,float mode,float side){Joint(start,mode,side);tip=end;}
    public void Rigid(){Joint(Vector3.zero,0,0);}
    static Color32 Colour(uint rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    public void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,uint rgb,Vector3 outside){
        int first=vertices.Count;var n=Vector3.Cross(b-a,c-a).normalized;
        if(Vector3.Dot(n,outside)<0){var swap=b;b=d;d=swap;n=-n;}
        var color=Colour(rgb);
        vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
        for(int i=0;i<4;i++){normals.Add(n);channels.Add(channel);joints.Add(pivot);tips.Add(tip);colours.Add(color);paintUvs.Add(Vector3.zero);}
        triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
        triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
    }
    // Caller supplies bottom left, bottom right, top right and top left in texture space.
    // The inset keeps neighbouring islands out of the first mip levels.
    public void Paint(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tile,Vector3 outside,float u0=0,float u1=1,float v0=0,float v1=1){
        int first=vertices.Count;
        bool flipped=Vector3.Dot(Vector3.Cross(b-a,c-a),outside)<0;
        Panel(a,b,c,d,0xffffff,outside);
        float l=(tile%4+Mathf.Lerp(.025f,.975f,u0))*.25f,r=(tile%4+Mathf.Lerp(.025f,.975f,u1))*.25f;
        float low=(7-tile/4+Mathf.Lerp(.025f,.975f,v0))*.125f,high=(7-tile/4+Mathf.Lerp(.025f,.975f,v1))*.125f;
        paintUvs[first]=new Vector3(l,low,1);paintUvs[first+2]=new Vector3(r,high,1);
        paintUvs[first+1]=flipped?new Vector3(l,high,1):new Vector3(r,low,1);
        paintUvs[first+3]=flipped?new Vector3(r,low,1):new Vector3(l,high,1);
    }
    public void Roof(Vector3[] corners,int tile,uint frame,float rim){
        int first=vertices.Count;
        Paint(corners[0],corners[1],corners[2],corners[3],tile,Vector3.up);
        for(int i=first;i<first+4;i++){
            var uv=paintUvs[i];uv.z=1+rim;paintUvs[i]=uv;
            colours[i]=Colour(frame);
        }
    }
    public void Connect(Vector3[] first,Vector3[] last,uint color){
        var middle=Vector3.zero;
        for(int i=0;i<first.Length;i++)middle+=first[i]+last[i];
        middle/=first.Length*2;
        for(int i=0;i<first.Length;i++){
            int j=(i+1)%first.Length;
            Panel(first[i],first[j],last[j],last[i],color,(first[i]+first[j]+last[i]+last[j])*.25f-middle);
        }
    }
    public void Cap(Vector3[] ring,uint color,Vector3 normal){
        int start=vertices.Count;var paint=Colour(color);
        bool reverse=Vector3.Dot(Vector3.Cross(ring[1]-ring[0],ring[2]-ring[0]),normal)<0;
        for(int i=0;i<ring.Length;i++){
            vertices.Add(ring[reverse?ring.Length-i-1:i]);normals.Add(normal);colours.Add(paint);
            channels.Add(channel);joints.Add(pivot);tips.Add(tip);paintUvs.Add(Vector3.zero);
        }
        for(int i=1;i<ring.Length-1;i++){
            triangles.Add(start);triangles.Add(start+i);triangles.Add(start+i+1);
        }
    }
    // Elliptical sections perpendicular to the limb axis leave recognisable knuckles, boots and joints.
    public void Limb(Vector3 a,Vector3 b,float widthA,float widthB,float depthA,float depthB,uint color,int sides=7,int surface=-1){
        var dir=(b-a).normalized;
        var right=Vector3.ProjectOnPlane(Mathf.Abs(dir.x)>.88f?Vector3.forward:Vector3.right,dir).normalized;
        var front=Vector3.Cross(right,dir).normalized;
        var bottom=new Vector3[sides];var top=new Vector3[sides];
        for(int i=0;i<sides;i++){
            float angle=(i+.5f)*Mathf.PI*2/sides;float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
            bottom[i]=a+right*(widthA*x)+front*(depthA*z);top[i]=b+right*(widthB*x)+front*(depthB*z);
        }
        if(surface<0)Connect(bottom,top,color);
        else for(int i=0;i<sides;i++){
            int j=(i+1)%sides;
            Paint(bottom[i],bottom[j],top[j],top[i],surface,bottom[i]+bottom[j]-2*a,i/(float)sides,(i+1)/(float)sides);
        }
        Cap(bottom,color,-dir);Cap(top,color,dir);
    }
    public void Chunk(Vector3 p,Vector3 size,uint color,float taper=.86f,int surface=-1){
        float half=size.y*.5f;
        Limb(p-Vector3.up*half,p+Vector3.up*half,size.x*.5f,size.x*.5f*taper,size.z*.5f,size.z*.5f*taper,color,8,surface);
    }
    public Mesh Finish(string name){
        var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colours);
        mesh.SetUVs(0,channels);mesh.SetUVs(1,joints);mesh.SetUVs(2,tips);mesh.SetUVs(3,paintUvs);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
        var bounds=mesh.bounds;bounds.Expand(new Vector3(.25f,.15f,.65f));mesh.bounds=bounds;
        mesh.UploadMeshData(true);return mesh;
    }
}
