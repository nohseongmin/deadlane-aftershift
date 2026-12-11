using System.Collections.Generic;
using UnityEngine;

// Geometry construction and support queries share the same deck profiles and desert triangles.
public sealed class DistrictGeometry : MonoBehaviour {
    public const float DeckHeight=6.2f, HalfDeck=12f, RampLength=20f, HalfLane=5.3f;
    const float Slab=.55f, CarRadius=.94f, BodyHeight=1.15f;
    public const float BoundaryFace=Yard.HalfWidth+CarRadius;
    internal const float BypassDepth=20f;
    readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
    readonly List<Mesh> meshes=new List<Mesh>();
    sealed class Solid { public Bounds bounds; public ImpactBody body; }
    readonly Dictionary<int,Mesh> buildingShapes=new Dictionary<int,Mesh>();
    readonly List<ImpactBody> structures=new List<ImpactBody>();
    readonly ImpactBody[,] fence=new ImpactBody[4,64];
    ImpactBody group;
    Transform MeshParent=>group==null?transform:group.Root;
    public System.Action<Vector3> Broken;
    ImpactBody Structure(string label,float hp){
        var body=new ImpactBody(transform,label,hp);structures.Add(body);return body;
    }
    public void RestoreStructures(){foreach(var item in structures)item.Restore();}
    ImpactBody BoundaryPanel(Vector3 surface,Vector3 inward){
        int side;float along;
        if(Mathf.Abs(inward.x)>Mathf.Abs(inward.z)){
            side=inward.x<0?1:3;along=side==1?surface.z:-surface.z;
        }else{
            side=inward.z<0?2:0;along=side==2?-surface.x:surface.x;
        }
        int index=Mathf.Clamp(Mathf.FloorToInt((along/BoundaryFace+1)*.5f*fence.GetLength(1)),0,fence.GetLength(1)-1);
        return fence[side,index];
    }
    public bool OpenBoundary(DriveMotor car,Vector3 surface,Vector3 inward){
        if(sand!=null)return false;
        var panel=BoundaryPanel(surface,inward);
        if(!panel.Standing)return true;
        if(!panel.Strike(car,inward))return false;
        Broken?.Invoke(surface);return true;
    }
    bool Hit(DriveMotor car,ImpactBody body,Vector3 contact,Vector3 normal){
        if(body.Strike(car,normal))Broken?.Invoke(car.transform.position);
        else car.ResolveImpact(contact,normal);
        return true;
    }
    readonly Dictionary<Vector2Int,List<Solid>> cityBlocks=new Dictionary<Vector2Int,List<Solid>>();
    readonly List<Bridge> bridges=new List<Bridge>();
    readonly List<LaunchRamp> jumps=new List<LaunchRamp>();
    const int DesertCells=168;
    const float SandStep=4f, DesertExtent=DesertCells*SandStep*.5f;
    float[,] sand;
    struct Bridge {
        public ImpactBody body;
        public Vector3 center;
        public bool east;
        public float height,halfDeck,ramp,halfLane;
        public Bridge(float x,float z,bool east,float height=DeckHeight,float halfDeck=HalfDeck,float ramp=RampLength,float halfLane=HalfLane){
            body=null;center=new Vector3(x,0,z);this.east=east;this.height=height;this.halfDeck=halfDeck;this.ramp=ramp;this.halfLane=halfLane;
        }
        public float Reach=>halfDeck+ramp;
        public Vector3 Point(float side,float height,float along)=>center+(east?new Vector3(along,height,side):new Vector3(side,height,along));
        public Vector2 Local(Vector3 p){p-=center;return east?new Vector2(p.z,p.x):new Vector2(p.x,p.z);}
        public float Top(float along)=>height*Mathf.Clamp01((Reach-Mathf.Abs(along))/ramp);
    }
    struct LaunchRamp {
        public ImpactBody body;
        public Vector3 foot,forward,right;
        public float width,length,rise;
        public float Top(float run){
            float t=Mathf.Clamp01(run/length);
            return foot.y+rise*(t<=.5f?.52f*t:1.48f*t-.48f);
        }
        public Vector3 Point(float side,float along)=>foot+forward*along+right*side+Vector3.up*(Top(along)-foot.y);
        public Vector2 Local(Vector3 p)=>new Vector2(Vector3.Dot(p-foot,right),Vector3.Dot(p-foot,forward));
        public bool Contains(Vector2 p)=>Mathf.Abs(p.x)<=width && p.y>=0 && p.y<=length;
    }
    void OnDestroy(){
        foreach(var mesh in meshes)Destroy(mesh);
        foreach(var mat in palette.Values)Destroy(mat);
    }
    static Texture2D Texture(string art){
        var tex=Resources.Load<Texture2D>("Art/"+art);
        if(!tex)throw new System.InvalidOperationException("Missing district texture: "+art);
        if(tex.mipmapCount>1){tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;}
        return tex;
    }
    Material Paint(string art){
        if(palette.TryGetValue(art,out var mat))return mat;
        mat=new Material(Resources.Load<Shader>("DistrictSurface")){name=art,mainTexture=Texture(art),enableInstancing=true};
        palette.Add(art,mat);return mat;
    }
    void Box(string label,Vector3 center,Vector3 size,string sides,string roof,bool collision,int shop=-1){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(MeshParent);
        go.transform.position=center;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=Paint(sides);
        if(collision){
            var wall=new Bounds(center,size);var solid=new Solid{bounds=wall,body=group};
            for(int z=Block(wall.min.z);z<=Block(wall.max.z);z++)for(int x=Block(wall.min.x);x<=Block(wall.max.x);x++){
                var key=new Vector2Int(x,z);
                if(!cityBlocks.TryGetValue(key,out var block)){block=new List<Solid>();cityBlocks.Add(key,block);}
                block.Add(solid);
            }
        }else Destroy(go.GetComponent<Collider>());
        if(roof==sides)return;
        // Put paint on the actual box wall. Separate near-coincident quads can win the depth
        // test at different pixels and replace letters with the service texture behind them.
        var filter=go.GetComponent<MeshFilter>();
        int facing=shop<0?0:1+(center.x<0?1:0)+(center.z<0?2:0);
        if(!buildingShapes.TryGetValue(facing,out var shape)){
            shape=Instantiate(filter.sharedMesh);shape.name="Port wall layout "+facing;
            var source=shape.triangles;var verts=shape.vertices;var normals=shape.normals;var uv=shape.uv;
            var groups=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<source.Length;i+=3){
                Vector3 n=normals[source[i]];
                bool street=shop>=0&&(n.x*Mathf.Sign(center.x)<-.9f||n.z*Mathf.Sign(center.z)<-.9f);
                int submesh=street?2:n.y>.9f?1:0;
                for(int j=i;j<i+3;j++){
                    int index=source[j];groups[submesh].Add(index);
                    if(street)uv[index]=new Vector2(.5f+Vector3.Dot(verts[index],Vector3.Cross(n,Vector3.up)),.5f+verts[index].y);
                }
            }
            shape.uv=uv;shape.subMeshCount=shop<0?2:3;
            for(int i=0;i<shape.subMeshCount;i++)shape.SetTriangles(groups[i],i);
            buildingShapes.Add(facing,shape);meshes.Add(shape);
        }
        filter.sharedMesh=shape;
        go.GetComponent<Renderer>().sharedMaterials=shop<0?new[]{Paint(sides),Paint(roof)}:new[]{Paint(sides),Paint(roof),Paint(ShopFronts[shop])};
    }
    void Quad(string label,Vector3 a,Vector3 b,Vector3 c,Vector3 d,string skin,Vector2 tile,bool collide){
        var mesh=new Mesh{name=label};meshes.Add(mesh);mesh.vertices=new[]{a,b,c,d};
        mesh.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
        mesh.uv=new[]{Vector2.zero,new Vector2(0,tile.y),tile,new Vector2(tile.x,0)};
        var normal=Vector3.Cross(b-a,c-a).normalized;
        if(normal.y<0&&Mathf.Abs(normal.y)>.55f)normal=-normal;
        mesh.normals=new[]{normal,normal,normal,normal};mesh.RecalculateBounds();
        var go=new GameObject(label);go.transform.SetParent(MeshParent);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=Paint(skin);
        if(collide)go.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    public void Build()=>Build(false);
    static readonly string[] ShopFronts={"portMotor","portDiner","portMail","portVolt"};
    public void Build(bool desert){
        if(desert){
            BuildDesert();
            BuildPerimeter(true);
            MakeJump(new Vector3(0,0,18),Vector3.forward,4.5f,15f,5.4f,true);
            MakeJump(new Vector3(62,0,-64),Vector3.right,5,18,6.4f,true);
            foreach(var route in OuterDesertJumps)
                MakeJump(route.foot,route.forward,5,18,5.8f,true);
            BuildGrass(true);
            return;
        }
        BuildPerimeter(false);
        for(int z=-Yard.BlocksPerSide;z<Yard.BlocksPerSide;z++)for(int x=-Yard.BlocksPerSide;x<Yard.BlocksPerSide;x++){
            var p=new Vector3((x+.5f)*Yard.Cell,0,(z+.5f)*Yard.Cell);
            int n=Mathf.Abs(x*31+z*47+x*z*3);
            float w=11+n%5,d=11+(n/3)%4,h=4.7f+n%4*1.3f;
            group=Structure("Foundry block "+x+","+z,310f);
            int shop=(Mathf.Abs(x+2*z)+(x<0?0:1)+(z<0?0:2))%ShopFronts.Length;
            string serviceWall=shop==0||shop==3?"portServiceSteel":"portServiceBrick";
            Box("Foundry "+x+","+z,p+Vector3.up*h/2,new Vector3(w,h,d),serviceWall,"roof",true,shop);
            // Face both adjoining streets; leave the service walls and their solid footprint intact.
            ShopFace(p+Vector3.forward*(z<0?d*.5f+.06f:-d*.5f-.06f),z<0?Vector3.forward:Vector3.back,w,h,shop);
            ShopFace(p+Vector3.right*(x<0?w*.5f+.06f:-w*.5f-.06f),x<0?Vector3.right:Vector3.left,d,h,shop);
            Box("Rooftop plant",p+new Vector3(-w*.20f,h+.72f,d*.15f),new Vector3(w*.3f,1.44f,d*.35f),"plant","roof",true);
            if(n%3==0)Box("Chimney",p+new Vector3(w*.27f,h+1.7f,-d*.2f),new Vector3(1.05f,3.4f,1.05f),"brick","roof",true);
        }
        group=null;
        MakeBridge(new Bridge(0,36,false));
        MakeBridge(new Bridge(72,-36,true));
        MakeBridge(new Bridge(-72,72,true));
        MakeBridge(new Bridge(36,108,true,9.4f,15,25,5.1f));
        MakeBridge(new Bridge(-108,-36,false,3.3f,19,14,7.4f));
        MakeJump(new Vector3(-36,0,-38),Vector3.forward,4.3f,14,4.8f,false);
        MakeJump(new Vector3(24,0,-108),Vector3.right,4.6f,16,5.6f,false);
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
            MakeBridge(new Bridge(x*216,z*180,x==z,7.8f,15,24,5));
            MakeJump(new Vector3(x*252,0,z*243),Vector3.back*z,4.7f,16,5.4f,false);
        }
        BuildGrass(false);
    }
    void BuildGrass(bool desert){
        var paint=new Material(Resources.Load<Shader>("ActorPaint")){name="Field grasses"};
        palette.Add(paint.name,paint);
        var rng=new System.Random(desert?1989:1990);
        // Batch rigid clumps by district so hundreds of small blades share a draw.
        const int sectors=4;
        float extent=Yard.HalfWidth*2/sectors;
        for(int iz=0;iz<sectors;iz++)for(int ix=0;ix<sectors;ix++){
            var blades=new FacetBuilder();
            for(int patch=0;patch<50;patch++){
                float x=(ix+(float)rng.NextDouble())*extent-Yard.HalfWidth;
                float z=(iz+(float)rng.NextDouble())*extent-Yard.HalfWidth;
                if(!desert){
                    // Keep asphalt, building footprints and crossings clear.
                    x=(Mathf.Floor(x/Yard.Cell)+.5f)*Yard.Cell+9.4f;
                    z=(Mathf.Floor(z/Yard.Cell)+.5f)*Yard.Cell+Mathf.Repeat(z,15)-7.5f;
                }
                if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))>Yard.HalfWidth-3)continue;
                var site=new Vector3(x,0,z);site.y=GroundHeight(site);
                if(SpawnHeight(site,100)>site.y+.3f)continue;
                for(int clump=0;clump<3;clump++){
                    var root=site+new Vector3((float)rng.NextDouble()*2-1,0,(float)rng.NextDouble()*2-1);
                    root.y=GroundHeight(root)-.035f;
                    for(int blade=0;blade<4;blade++){
                        var axis=Quaternion.Euler(0,rng.Next(360),0)*Vector3.forward;
                        var lip=Vector3.Cross(Vector3.up,axis)*.12f;
                        var tip=root+axis*(.24f+.19f*(float)rng.NextDouble())+Vector3.up*(.32f+.36f*(float)rng.NextDouble());
                        uint color=desert?(blade%2==0?0xa79658u:0x8e8050u):(blade%2==0?0x667c59u:0x819065u);
                        blades.Panel(root-lip,root+lip,tip+lip*.13f,tip-lip*.13f,color,axis);
                    }
                }
            }
            var mesh=blades.Finish("Verge grasses");meshes.Add(mesh);
            var clumps=new GameObject("Verge grasses");clumps.transform.SetParent(transform,false);
            clumps.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=clumps.AddComponent<MeshRenderer>();renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    void ShopFace(Vector3 floor,Vector3 outward,float width,float height,int shop){
        var half=Vector3.Cross(outward,Vector3.up)*(width*.497f);
        if(shop!=1&&shop!=3)return;
        Vector3 hinge=floor+Vector3.up*(height*.47f), lip=hinge+outward*.8f-Vector3.up*.24f;
        half*=.94f;
        Quad("Shop canopy",lip-half,hinge-half,hinge+half,lip+half,shop==1?"dinerAwning":"voltAwning",Vector2.one,true);
        var hem=Vector3.down*.17f;
        Quad("Canvas hem",lip-half+hem,lip-half,lip+half,lip+half+hem,shop==1?"dinerAwning":"voltAwning",Vector2.one,true);
    }
    void BuildPerimeter(bool desert){
        var corners=new[]{new Vector3(-1,0,-1),new Vector3(1,0,-1),new Vector3(1,0,1),new Vector3(-1,0,1)};
        if(!desert){
            var paint=new Material(Resources.Load<Shader>("DistrictSurface")){name="Port amber",mainTexture=Texture2D.whiteTexture};
            paint.SetColor("_Tint",new Color(1,.62f,.055f));palette.Add("reflector",paint);
        }
        for(int side=0;side<corners.Length;side++){
            Vector3 from=corners[side],to=corners[(side+1)%4];
            if(desert){MakeCliff(from,to);continue;}
            const float height=3.15f,thickness=1.35f;
            int bays=fence.GetLength(1);
            Vector3 cap=Vector3.up*height;
            for(int i=0;i<bays;i++){
                Vector3 a=Vector3.Lerp(from,to,(float)i/bays)*BoundaryFace;
                Vector3 b=Vector3.Lerp(from,to,(float)(i+1)/bays)*BoundaryFace;
                Vector3 outward=Vector3.Cross(Vector3.up,b-a).normalized;
                Vector3 c=b+outward*thickness,d=a+outward*thickness;
                group=fence[side,i]=Structure("Perimeter bay "+side+"-"+i,180);
                Quad("Hazard panel",a,a+cap,b+cap,b,"pier",new Vector2(2,1),true);
                Quad("Cap",a+cap,d+cap,c+cap,b+cap,"girder",Vector2.one,true);
                Quad("Outer face",c,c+cap,d+cap,d,"pier",new Vector2(2,1),true);
                Vector3 face=(a+b)*.5f;
                var pillar=side%2==0?new Vector3(1.25f,4.56f,1.42f):new Vector3(1.42f,4.56f,1.25f);
                var strip=side%2==0?new Vector3(1.1f,.32f,.12f):new Vector3(.12f,.32f,1.1f);
                Box("Bulkhead",face+outward*.68f+Vector3.up*2.28f,pillar,"girder","girder",false);
                Box("Amber reflector",face+Vector3.up*4.12f,strip,"reflector","reflector",false);
            }
        }
        group=null;
    }
    void MakeCliff(Vector3 from,Vector3 to){
        // The lower vertical toe follows the same contact plane as the vehicle boundary.
        // Upper shelves step away from it, producing an irregular skyline without hidden protrusions.
        const int intervals=160,profile=5;
        var vertices=new Vector3[(intervals+1)*profile];
        var triangles=new int[intervals*(profile-1)*6];int next=0;
        for(int i=0;i<=intervals;i++){
            Vector3 radial=Vector3.Lerp(from,to,(float)i/intervals),basePoint=radial*BoundaryFace;
            float phase=basePoint.x*.078f+basePoint.z*.109f;
            float ledge=.9f+.45f*Mathf.Sin(phase*2.7f);
            float height=9.8f+2.9f*Mathf.Sin(phase)+1.4f*Mathf.Sin(phase*2.35f);
            float ground=GroundHeight(basePoint);int k=i*profile;
            vertices[k]=basePoint+Vector3.up*(ground-1.5f);
            vertices[k+1]=basePoint+Vector3.up*(ground+2.8f);
            vertices[k+2]=radial*(BoundaryFace+ledge)+Vector3.up*(ground+height*.64f);
            vertices[k+3]=radial*(BoundaryFace+ledge*2.1f)+Vector3.up*(ground+height);
            vertices[k+4]=radial*(BoundaryFace+7+ledge)+Vector3.up*(ground+height+.45f);
            if(i==intervals)continue;
            for(int row=0;row<profile-1;row++){
                int a=k+row,b=a+profile,c=b+1,d=a+1;
                triangles[next++]=a;triangles[next++]=b;triangles[next++]=c;
                triangles[next++]=a;triangles[next++]=c;triangles[next++]=d;
            }
        }
        var mesh=new Mesh{name="Canyon rim",vertices=vertices,triangles=triangles};
        meshes.Add(mesh);mesh.RecalculateNormals();mesh.RecalculateBounds();
        var wall=new GameObject("Sandstone escarpment");wall.transform.SetParent(transform,false);
        wall.AddComponent<MeshFilter>().sharedMesh=mesh;
        wall.AddComponent<MeshRenderer>().sharedMaterial=palette["Windblown basin"];
        wall.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    void MakeBridge(Bridge br){
        group=br.body=Structure("Elevated crossing",230);
        bridges.Add(br);
        float[] stops={-br.halfDeck-br.ramp,-br.halfDeck,br.halfDeck,br.halfDeck+br.ramp};
        for(int i=0;i<3;i++){
            float from=stops[i],to=stops[i+1],hf=br.Top(from),ht=br.Top(to);
            Vector3 a=br.Point(-br.halfLane,hf,from),b=br.Point(-br.halfLane,ht,to),c=br.Point(br.halfLane,ht,to),d=br.Point(br.halfLane,hf,from);
            Quad(i==1?"Elevated deck":"Driveable ramp",a,b,c,d,i==1?"deck":"rampSurface",new Vector2(1,2),true);
            Vector3 under=Vector3.down*Slab;
            Quad("Deck underside",d+under,c+under,b+under,a+under,"roof",new Vector2(1,2),true);
            foreach(int s in new[]{-1,1}){
                Vector3 l=br.Point(s*br.halfLane,hf,from),r=br.Point(s*br.halfLane,ht,to);
                Quad("Box girder",l+under,l,r,r+under,"girder",new Vector2(3,1),false);
                // Edge markers leave sightlines from the lower road through the viaduct.
                for(float at=from+2;at<to;at+=6){
                    Box("Edge reflector",br.Point(s*(br.halfLane+.24f),br.Top(at)+.34f,at),new Vector3(.36f,.68f,.36f),"pier","pier",false);
                }
            }
        }
        foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
            float h=br.height-Slab;
            Box("Viaduct pier",br.Point(side*(br.halfLane-.55f),h*.5f,end*(br.halfDeck-3.1f)),new Vector3(1.2f,h,1.4f),"pier","roof",true);
        }
        // A shadow texture on the actual lower road makes the underpass mouth clear.
        var shadow=Yard.Picture("shadow",br.center+Vector3.up*.035f,1,MeshParent);
        shadow.transform.rotation=Quaternion.Euler(90,br.east?90:0,0);
        shadow.transform.localScale=new Vector3((br.halfLane*2+3.4f)/shadow.sprite.bounds.size.x,br.halfDeck*2/shadow.sprite.bounds.size.y,1);
        shadow.color=new Color(.16f,.20f,.28f,.42f);shadow.sortingOrder=-12000;group=null;
    }
    // Sand heights are sampled once. Queries interpolate the exact same diagonal as the visible mesh.
    public float GroundHeight(Vector3 p){
        if(sand==null)return 0;
        float gx=Mathf.Clamp((p.x+DesertExtent)/SandStep,0,DesertCells);
        float gz=Mathf.Clamp((p.z+DesertExtent)/SandStep,0,DesertCells);
        int x=Mathf.Min(Mathf.FloorToInt(gx),DesertCells-1),z=Mathf.Min(Mathf.FloorToInt(gz),DesertCells-1);
        float u=gx-x,v=gz-z,a=sand[x,z],c=sand[x+1,z+1];
        if(u<v){float b=sand[x,z+1];return a+(b-a)*v+(c-b)*u;}
        float d=sand[x+1,z];return a+(d-a)*u+(c-d)*v;
    }
    static float Mesa(float x,float z,float rx,float rz,float height){
        float radius=Mathf.Sqrt(x*x/(rx*rx)+z*z/(rz*rz))+.045f*Mathf.Sin(x*.19f+z*.08f);
        return height*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,1.13f,radius)));
    }
    static readonly (Vector3 foot,Vector3 forward)[] OuterDesertJumps={
        (new Vector3(-208,0,-191),Vector3.forward),(new Vector3(174,0,-214),Vector3.right),
        (new Vector3(-236,0,166),Vector3.left),(new Vector3(201,0,222),Vector3.back),
        (new Vector3(-64,0,236),Vector3.right),(new Vector3(68,0,-235),Vector3.left),
        (new Vector3(-240,0,-18),Vector3.forward),(new Vector3(246,0,40),Vector3.back)
    };
    static float SandElevation(float x,float z){
        float dune=2.7f+1.9f*Mathf.Sin(x*.069f+z*.032f)+1.35f*Mathf.Sin(z*.077f-x*.023f);
        float mesa=Mathf.Max(Mesa(x+44,z-41,30,37,14),Mesa(x-58,z-68,40,29,16));
        mesa=Mathf.Max(mesa,Mesa(x+66,z+72,44,30,17));
        mesa=Mathf.Max(mesa,Mesa(x-114,z+8,26,45,12));
        // Leave clear run-ups, lips and landing strips in this undulating basin.
        float central=Mathf.Max(Mathf.Abs(x)-7,Mathf.Abs(z-28)-41);
        float eastern=Mathf.Max(Mathf.Abs(z+64)-7,Mathf.Abs(x-72)-37);
        float runout=Mathf.Min(central,eastern);
        if(Mathf.Abs(x)>135||Mathf.Abs(z)>135){
            // Each corner has its own mesa and saddle. The middle of each new approach
            // stays level from 17 m before the foot to well beyond its landing.
            mesa=Mathf.Max(mesa,Mesa(Mathf.Abs(x)-201,Mathf.Abs(z)-190,40,51,19));
            mesa=Mathf.Max(mesa,Mesa(Mathf.Abs(x)-244,z+64,26,40,14));
            mesa=Mathf.Max(mesa,Mesa(x+81,Mathf.Abs(z)-241,44,37,17));
            foreach(var route in OuterDesertJumps){
                float dx=x-route.foot.x,dz=z-route.foot.z;
                float along=dx*route.forward.x+dz*route.forward.z;
                float side=dx*route.forward.z-dz*route.forward.x;
                runout=Mathf.Min(runout,Mathf.Max(Mathf.Abs(side)-8,Mathf.Abs(along-16)-34));
            }
        }
        float graded=Mathf.SmoothStep(0,1,Mathf.Clamp01(runout/15));
        return (dune+mesa)*graded;
    }
    void BuildDesert(){
        int stride=DesertCells+1;
        sand=new float[stride,stride];
        for(int z=0;z<stride;z++)for(int x=0;x<stride;x++){
            float wx=x*SandStep-DesertExtent,wz=z*SandStep-DesertExtent;
            sand[x,z]=SandElevation(wx,wz);
        }
        var basinSkin=new Material(Resources.Load<Shader>("DesertGround")){name="Windblown basin"};
        basinSkin.mainTexture=Texture("desertSand");
        basinSkin.SetTexture("_Stone",Texture("desertStone"));
        basinSkin.SetTexture("_Trail",Texture("desertTrail"));
        palette.Add(basinSkin.name,basinSkin);
        const int cells=42,side=cells+1;
        var indices=new int[cells*cells*6];int next=0;
        for(int z=0;z<cells;z++)for(int x=0;x<cells;x++){
            int a=z*side+x,b=a+side,c=b+1,d=a+1;
            indices[next++]=a;indices[next++]=b;indices[next++]=c;
            indices[next++]=a;indices[next++]=c;indices[next++]=d;
        }
        for(int iz=0;iz<DesertCells;iz+=cells)for(int ix=0;ix<DesertCells;ix+=cells){
            var vertices=new Vector3[side*side];var normals=new Vector3[vertices.Length];
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                int gx=x+ix,gz=z+iz,i=z*side+x;
                vertices[i]=new Vector3(gx*SandStep-DesertExtent,sand[gx,gz],gz*SandStep-DesertExtent);
                float dx=sand[Mathf.Max(0,gx-1),gz]-sand[Mathf.Min(DesertCells,gx+1),gz];
                float dz=sand[gx,Mathf.Max(0,gz-1)]-sand[gx,Mathf.Min(DesertCells,gz+1)];
                normals[i]=new Vector3(dx,2*SandStep,dz).normalized;
            }
            var mesh=new Mesh{name="Dunes and terraced mesas",vertices=vertices,normals=normals,triangles=indices};
            meshes.Add(mesh);mesh.RecalculateBounds();
            var basin=new GameObject("Badlands basin");basin.transform.SetParent(transform,false);
            basin.AddComponent<MeshFilter>().sharedMesh=mesh;
            basin.AddComponent<MeshRenderer>().sharedMaterial=basinSkin;
            basin.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
    public Vector3 JumpTestStart(bool desert)=>desert?Vector3.zero:new Vector3(-36,0,-64);
    public Vector3 JumpTestDirection(bool desert)=>Vector3.forward;

    void MakeJump(Vector3 foot,Vector3 forward,float width,float length,float rise,bool desert){
        foot.y=GroundHeight(foot);
        var jump=new LaunchRamp{foot=foot,forward=forward,right=Vector3.Cross(Vector3.up,forward),width=width,length=length,rise=rise};
        group=jump.body=Structure("Launch ramp",150);
        jumps.Add(jump);
        string sideSkin=desert?"desertStone":"girder";
        for(int i=0;i<2;i++){
            float start=length*.5f*i,end=length*.5f*(i+1);
            var a=jump.Point(-width,start);var b=jump.Point(-width,end);
            var c=jump.Point(width,end);var d=jump.Point(width,start);
            Quad("Jump approach",a,b,c,d,desert?"desertRamp":"rampSurface",Vector2.one,true);
            Vector3 leftBase=new Vector3(b.x,foot.y-.1f,b.z),rightBase=new Vector3(c.x,foot.y-.1f,c.z);
            Quad("Jump left flank",new Vector3(a.x,foot.y-.1f,a.z),a,b,leftBase,sideSkin,Vector2.one,true);
            Quad("Jump right flank",rightBase,c,d,new Vector3(d.x,foot.y-.1f,d.z),sideSkin,Vector2.one,true);
            if(i==1)Quad("Launch lip",leftBase,b,c,rightBase,sideSkin,Vector2.one,true);
        }
        if(desert){
            for(int side=-1;side<=1;side+=2){
                var basePoint=jump.Point(side*(width-.12f),length*(side<0?.46f:.72f));
                var front=basePoint-forward*.06f;
                var stick=jump.right*.075f;
                Quad("Timber route stake",front-stick,front-stick+Vector3.up*2.2f,front+stick+Vector3.up*2.2f,front+stick,"signTimber",Vector2.one,false);
                var center=front+Vector3.up*1.80f-forward*.05f;
                var half=jump.right*.56f;var up=Vector3.up*.50f;
                Quad("Painted launch marker",center-half-up,center-half+up,center+half+up,center+half-up,"trailBoard",Vector2.one,false);
            }
        }
        group=null;
    }
    public float Support(Vector3 p,float previousY,float estimatedY){
        float ground=GroundHeight(p);
        foreach(var jump in jumps){
            if(!jump.body.Standing)continue;
            var local=jump.Local(p);
            if(!jump.Contains(local))continue;
            float top=jump.Top(local.y);
            if(top<=Mathf.Max(previousY+.48f,estimatedY+.1f))ground=Mathf.Max(ground,top);
        }
        foreach(var br in bridges){
            if(!br.body.Standing)continue;
            var loc=br.Local(p);
            if(Mathf.Abs(loc.x)>br.halfLane||Mathf.Abs(loc.y)>br.Reach)continue;
            float top=br.Top(loc.y);
            if(previousY>=top-.46f)ground=Mathf.Max(ground,top);
        }
        if(previousY>2 && cityBlocks.TryGetValue(new Vector2Int(Block(p.x),Block(p.z)),out var block)){
            // A player who clears a building wall can land on its visible roof.
            foreach(var item in block){
                if(!item.body.Standing)continue;var box=item.bounds;
                if(previousY<box.max.y-.2f || box.max.y<=ground)continue;
                if(p.x>=box.min.x && p.x<=box.max.x && p.z>=box.min.z && p.z<=box.max.z)ground=box.max.y;
            }
        }
        return ground;
    }
    internal bool SameRoadLevel(Vector3 a,Vector3 b,float tolerance){
        if(Mathf.Abs(Support(a,b.y,b.y)-a.y)<=tolerance&&
           Mathf.Abs(Support(b,a.y,a.y)-b.y)<=tolerance)return true;
        // Height at the far end of a ramp cannot be projected directly from the near end.
        // Follow the road uphill so an overpass edge cannot drop the search onto the road below.
        if(a.y>b.y){var swap=a;a=b;b=swap;}
        const float probeSpacing=.4f;
        int probes=Mathf.Max(1,Mathf.CeilToInt(DeadlaneRun.Flat(b-a).magnitude/probeSpacing));
        float height=a.y;
        for(int i=1;i<=probes;i++){
            var point=Vector3.Lerp(a,b,i/(float)probes);
            float next=Support(point,height,height);
            if(Mathf.Abs(next-height)>tolerance)return false;
            height=next;
        }
        return Mathf.Abs(height-b.y)<=tolerance;
    }
    public float SpawnHeight(Vector3 p,float driverY){
        foreach(var jump in jumps){
            if(!jump.body.Standing)continue;
            var local=jump.Local(p);
            if(jump.Contains(local))return jump.Top(local.y);
        }
        foreach(var br in bridges){
            if(!br.body.Standing)continue;
            var loc=br.Local(p);if(Mathf.Abs(loc.x)>br.halfLane||Mathf.Abs(loc.y)>br.Reach)continue;
            if(Mathf.Abs(loc.y)>br.halfDeck||driverY>br.height*.5f)return br.Top(loc.y);
        }
        return GroundHeight(p);
    }
    public Vector3 PursuitGoal(Vector3 from,Vector3 target){
        foreach(var br in bridges){
            if(!br.body.Standing)continue;
            var a=br.Local(from);var b=br.Local(target);
            if(target.y<br.height*.65f||from.y>1||Mathf.Abs(b.x)>br.halfLane||Mathf.Abs(b.y)>br.halfDeck+3)continue;
            float sign=a.y>=0?1:-1;
            if(Mathf.Abs(a.y)<br.Reach-1)return br.Point((a.x>=0?1:-1)*(br.halfLane+2),0,sign*(br.Reach+1));
            if(Mathf.Abs(a.x)>br.halfLane*.6f)return br.Point(0,0,sign*(br.Reach+2));
        }
        return target;
    }
    static int Block(float coordinate)=>Mathf.FloorToInt(coordinate/Yard.Cell);
    static Vector3 BoxCorrection(Vector3 p,Bounds wall,float radius){
        if(p.y>=wall.max.y || p.y+BodyHeight<wall.min.y)return Vector3.zero;
        float dx=p.x-wall.center.x,dz=p.z-wall.center.z;
        float roomX=wall.extents.x-Mathf.Abs(dx),roomZ=wall.extents.z-Mathf.Abs(dz);
        if(roomX<=-radius || roomZ<=-radius)return Vector3.zero;
        if(roomX>=0 && roomZ>=0){
            var normal=roomX<roomZ?Vector3.right*Mathf.Sign(dx):Vector3.forward*Mathf.Sign(dz);
            return normal*(Mathf.Min(roomX,roomZ)+radius);
        }
        Vector3 offset=new Vector3(Mathf.Sign(dx)*Mathf.Max(0,-roomX),0,Mathf.Sign(dz)*Mathf.Max(0,-roomZ));
        float distance=offset.magnitude;
        return distance<radius?offset*((radius-distance)/distance):Vector3.zero;
    }
    public Vector3 ClearSolidFootprints(Vector3 p,float radius){
        radius=Mathf.Clamp(radius,0,BoundaryFace);
        if(cityBlocks.Count!=0){
            int x0=Block(p.x-radius),x1=Block(p.x+radius),z0=Block(p.z-radius),z1=Block(p.z+radius);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                if(cityBlocks.TryGetValue(new Vector2Int(x,z),out var block))
                    foreach(var wall in block)if(wall.body.Standing)p+=BoxCorrection(p,wall.bounds,radius);
            }
        }
        float limit=BoundaryFace-radius;
        var inside=new Vector3(Mathf.Clamp(p.x,-limit,limit),p.y,Mathf.Clamp(p.z,-limit,limit));
        if(sand!=null||inside==p)return inside;
        float bypass=Yard.HalfWidth+BypassDepth;
        if(inside.x!=p.x&&!BoundaryPanel(p,Vector3.right*(inside.x-p.x)).Standing)
            inside.x=Mathf.Clamp(p.x,-bypass,bypass);
        if(inside.z!=p.z&&!BoundaryPanel(p,Vector3.forward*(inside.z-p.z)).Standing)
            inside.z=Mathf.Clamp(p.z,-bypass,bypass);
        return inside;
    }
    public bool Resolve(DriveMotor car){
        Vector3 p=car.transform.position;
        foreach(var jump in jumps){
            if(!jump.body.Standing)continue;
            var v=jump.Local(p);
            if(v.y<0 || v.y>jump.length+CarRadius || Mathf.Abs(v.x)>=jump.width+CarRadius || p.y>=jump.Top(v.y)-.32f)continue;
            float dx=Mathf.Max(0,Mathf.Abs(v.x)-jump.width),dz=Mathf.Max(0,v.y-jump.length);
            if(dx>0 || dz>0){
                Vector3 towardCar=jump.right*(Mathf.Sign(v.x)*dx)+jump.forward*dz;
                float distance=towardCar.magnitude;
                if(distance>=CarRadius)continue;
                Vector3 cornerNormal=towardCar/distance;
                return Hit(car,jump.body,p+cornerNormal*(CarRadius-distance),cornerNormal);
            }
            float side=jump.width+CarRadius-Mathf.Abs(v.x),end=jump.length+CarRadius-v.y;
            var normal=side<end?jump.right*(v.x>=0?1:-1):jump.forward;
            return Hit(car,jump.body,p+normal*Mathf.Min(side,end),normal);
        }
        foreach(var br in bridges){
            if(!br.body.Standing)continue;
            var loc=br.Local(p);float roof=br.Top(loc.y);
            if(Mathf.Abs(loc.x)>=br.halfLane+CarRadius||Mathf.Abs(loc.y)>=br.Reach||roof<p.y+.35f||roof-Slab>p.y+BodyHeight)continue;
            var edge=br.Point((loc.x>=0?1:-1)*(br.halfLane+CarRadius),p.y,loc.y);
            float clearance=p.y+BodyHeight+Slab+.01f;
            if(clearance<br.height){
                // A vehicle following the underside can back away from the low ceiling along
                // the ramp. Pushing it across the entire viaduct would be a lateral teleport.
                float clearRun=br.Reach-clearance*br.ramp/br.height;
                var under=br.Point(loc.x,p.y,Mathf.Sign(loc.y)*clearRun);
                if((under-p).sqrMagnitude<(edge-p).sqrMagnitude)edge=under;
            }
            var normal=(edge-p).normalized;return Hit(car,br.body,edge,normal);
        }
        for(int z=Block(p.z-CarRadius);z<=Block(p.z+CarRadius);z++)
            for(int x=Block(p.x-CarRadius);x<=Block(p.x+CarRadius);x++)
                if(cityBlocks.TryGetValue(new Vector2Int(x,z),out var block))foreach(var wall in block){
                    if(!wall.body.Standing)continue;
                    Vector3 correction=BoxCorrection(p,wall.bounds,CarRadius);
                    if(correction!=Vector3.zero)return Hit(car,wall.body,p+correction,correction.normalized);
                }
        return false;
    }
}
