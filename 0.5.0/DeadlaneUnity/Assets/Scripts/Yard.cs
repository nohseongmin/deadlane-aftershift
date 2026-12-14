using System.Collections.Generic;
using UnityEngine;

public sealed class Yard : MonoBehaviour {
    public const float HalfWidth = 155f;
    const float ChasePitch = 9f;
    public static float Pitch {get;private set;}=ChasePitch;
    public const float Cell = 36f;
    public readonly List<Vector3> Machines = new List<Vector3>();
    public System.Action<Vector3> Broken;
    readonly List<ImpactBody> machines=new List<ImpactBody>();
    public bool HasMachine {get {foreach(var m in machines)if(m.Standing)return true;return false;}}
    readonly List<ImpactBody> kits=new List<ImpactBody>();
    public readonly List<Vector3> Repairs = new List<Vector3>();
    sealed class Footprint {public Vector3 basePoint;public float radius,height;public ImpactBody body;public bool pickup;}
    readonly Dictionary<Vector2Int,List<Footprint>> propCells=new Dictionary<Vector2Int,List<Footprint>>();
    const float PropCellSize=12f;
    static Vector2Int Grid(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/PropCellSize),Mathf.FloorToInt(p.z/PropCellSize));
    readonly List<Footprint> obstacles=new List<Footprint>();
    readonly List<Vector3> propSites=new List<Vector3>();
    bool desert;
    Material asphalt,sky;
    static Material solidArt;
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    public static float CameraYaw {get;private set;}
    bool freeLook;
    float boom=12f,zoom=12f,orbitPitch=ChasePitch;
    public void Orbit(float degrees){CameraYaw=Mathf.Repeat(CameraYaw+degrees,360);freeLook=true;}
    public static Quaternion Face => Quaternion.Euler(Pitch,CameraYaw,0);
    public DistrictGeometry District {get;private set;}
    public Camera Eye { get; private set; }
    SpriteRenderer shadow;
    Transform jet;
    FacetedActor vehicleModel;
    int shownVehicle=-1;
    Vector3 lastAxle;
    float wheelPhase;
    // Width, height including the rider, and length in metres. Rows follow VehicleKind.
    static readonly Vector3[] BodySize = {
        new Vector3(2.55f,1.48f,4.25f), new Vector3(.88f,1.6f,2.48f), new Vector3(2.6f,2.35f,4.85f)
    };
    Vector3 focus, followVelocity;
    bool snapFocus=true;
    public static Sprite Image(string key) {
        if (sprites.TryGetValue(key, out var sprite)) return sprite;
        var tex = Resources.Load<Texture2D>("Art/" + key);
        if (!tex) throw new System.InvalidOperationException("Missing artwork: " + key);
        var pivot=new Vector2(.5f,key.StartsWith("desert",System.StringComparison.Ordinal)||key=="machine"?0:.5f);
        sprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), pivot, 100,0,SpriteMeshType.FullRect);
        sprites.Add(key,sprite); return sprite;
    }
    public static int Depth(Vector3 p) => 6000-Mathf.RoundToInt(Vector3.Dot(Quaternion.Euler(0,CameraYaw,0)*Vector3.forward,p)*20);
    public static SpriteRenderer Picture(string key, Vector3 at, float span, Transform parent) {
        var node = new GameObject(key); node.transform.SetParent(parent, false);
        node.transform.SetPositionAndRotation(at, Face);
        var r=node.AddComponent<SpriteRenderer>(); r.sprite=Image(key);
        switch(key){
            case "shadow":case "dust":case "spark":case "flame":case "surge":case "lightning":case "crossing":break;
            default:
                if(!solidArt)solidArt=new Material(Resources.Load<Shader>("SolidSprite"));
                r.sharedMaterial=solidArt;break;
        }
        Fit(r,span); r.sortingOrder=Depth(at); return r;
    }
    public static void Fit(SpriteRenderer r,float span) {
        Vector3 size = r.sprite.bounds.size;
        r.transform.localScale=Vector3.one*(span/Mathf.Max(size.x,size.y));
    }
    static void Decal(string key,Vector3 p,float width,float length,float yaw,Transform parent) {
        var r=Picture(key,p,1,parent);
        r.transform.rotation=Quaternion.Euler(90,yaw,0);
        r.transform.localScale=new Vector3(width/r.sprite.bounds.size.x,length/r.sprite.bounds.size.y,1);
        r.sortingOrder=-12001;
        var c=r.color;c.a=.68f;r.color=c;
    }
    public void Create(bool desertStage) {
        desert=desertStage;
        Eye=new GameObject("Chase camera").AddComponent<Camera>();Eye.tag="MainCamera";
        Eye.gameObject.AddComponent<DiscDisplay>();Eye.gameObject.AddComponent<AudioListener>();Eye.orthographic=false;Eye.fieldOfView=47f;
        sky=new Material(Resources.Load<Shader>("Horizon"));
        sky.mainTexture=Resources.Load<Texture2D>(desert?"Art/skyMesa":"Art/skyPort");
        sky.SetColor("_Tint",Color.white);
        Eye.gameObject.AddComponent<Skybox>().material=sky;
        Eye.clearFlags=CameraClearFlags.Skybox;
        Shader.SetGlobalColor("_Haze",desert?new Color(.78f,.50f,.38f):new Color(.42f,.39f,.53f));
        Eye.nearClipPlane=.1f;Eye.farClipPlane=350;Eye.transform.rotation=Face;
        Eye.transform.SetParent(transform, false);
        Eye.allowHDR=false;
        District=gameObject.AddComponent<DistrictGeometry>();District.Build(desert);District.Broken=p=>Broken?.Invoke(p);
        for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
            var p=new Vector3(x*Cell*2+6,0,z*Cell*2+8);
            p.y=District.GroundHeight(p);
            if(desert)ReserveSite(p,1.4f);
            var machine=AddFootprint("Exchange machine",p,.78f,2.6f,120);
            Machines.Add(p);machines.Add(machine);DiscScenery.Place("machine",p,2.7f,machine.Root);
        }
        if(desert) PopulateDesert();
        else PopulateCity();
        vehicleModel=new FacetedActor(transform,"Vehicle coachwork");
        shadow=Picture("shadow",Vector3.zero,4.1f,transform);shadow.sortingOrder=-11500;
        jet=DiscScenery.Place("fxjet",Vector3.zero,1,transform);jet.gameObject.SetActive(false);
    }
    void PopulateCity(){
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name="Port asphalt";floor.transform.SetParent(transform);floor.transform.localScale=Vector3.one*40;
        Destroy(floor.GetComponent<Collider>());
        asphalt=new Material(Resources.Load<Shader>("PortRoad"));asphalt.mainTexture=Resources.Load<Texture2D>("Art/portAsphalt");
        asphalt.SetFloat("_Cell",Cell);floor.GetComponent<Renderer>().sharedMaterial=asphalt;
        for(int iz=-4;iz<4;iz++) for(int ix=-4;ix<4;ix++){
            var p=new Vector3((ix+.5f)*Cell,0,(iz+.5f)*Cell);
            int h=Mathf.Abs(ix*47+iz*91+ix*iz*3);
            var right=p+new Vector3(Cell*.5f,0,0);var top=p+new Vector3(0,0,Cell*.5f);
            if(h%3==0){
                var site=p+new Vector3(-Cell*.5f+6.7f,0,Cell*.5f-7.1f);
                var lamp=AddFootprint("Roadside lamp",site,.22f,3.6f,32);
                DiscScenery.Place("lamp",site,3.6f,lamp.Root,180);
            }
            if(h%3==0)Decal("crossing",right+new Vector3(0,.018f,11),7,2.2f,0,transform);
            if(h%4==1){var wall=right+new Vector3(3.8f,0,1);var barrier=AddFootprint("Barricade",wall,1.15f,1.55f,55);
                DiscScenery.Place("barrier",wall,3.3f,barrier.Root);}
            if(h%5==1){var kit=top+new Vector3(0,0,4);PlaceRepair(kit);}
        }
    }
    void PopulateDesert(){
        var rng=new System.Random(1987);
        string[] flora={"desertSaguaro","desertLean","desertPear","desertBoulder","desertSpire","desertSkull"};
        float[] spans={5.4f,4.6f,2.5f,4.3f,4.9f,1.7f};
        for(int z=-5;z<=5;z++)for(int x=-5;x<=5;x++){
            var p=new Vector3(x*28+rng.Next(-7,8),0,z*28+rng.Next(-7,8));
            if(Mathf.Abs(p.x)<8 || (Mathf.Abs(p.x-6)<5 && Mathf.Abs(p.z-8)<5))continue;
            int k=rng.Next(flora.Length);
            DesertProp(flora[k],p,spans[k],k==3||k==4);
            if((x+z)%3==0)DesertProp("desertPear",p+new Vector3(-3,0,1),1.8f,false);
            if(x%3==1&&z%3==0){
                var kit=p+new Vector3(5,0,-3);kit.y=District.GroundHeight(kit);
                if(!ReserveSite(kit,.9f))continue;
                PlaceRepair(kit);
            }
        }
        DesertProp("desertSaguaro",new Vector3(-8,0,4),5.6f,false);
        DesertProp("desertPear",new Vector3(-6,0,2),2.4f,false);
        DesertProp("desertBoulder",new Vector3(11,0,4),4.3f,true);
        DesertProp("desertSpire",new Vector3(-9,0,19),4.7f,true);
        DesertProp("desertLean",new Vector3(9,0,25),5.2f,false);
        DesertProp("desertSkull",new Vector3(4,0,11),1.7f,false);
    }
    void PlaceRepair(Vector3 p){
        var kit=AddFootprint("Repair kit",p,.42f,.82f,8,true);
        DiscScenery.Place("repair",p,1.45f,kit.Root);
        kits.Add(kit);Repairs.Add(p);
    }
    void DesertProp(string key,Vector3 p,float span,bool solid){
        p.y=District.GroundHeight(p);
        if(District.SpawnHeight(p,100)>p.y+.5f)return;
        var footprint=span*(solid?.46f:.34f);
        if(!ReserveSite(p,footprint))return;
        float radius=solid?span*.38f:Mathf.Min(.6f,span*.2f);
        var item=AddFootprint(key,p,radius,span*(solid?.68f:.9f),solid?76f:key=="desertSkull"?7f:24f);
        DiscScenery.Place(key,p,span,item.Root,Mathf.Repeat(p.x*17f+p.z*11f,360));
        var shade=Picture("shadow",p+Vector3.up*.06f,span*.65f,item.Root);
        shade.transform.rotation=Quaternion.Euler(90,0,0);shade.color=new Color(.48f,.29f,.34f,.6f);shade.sortingOrder=-11200;

    }
    bool ReserveSite(Vector3 position,float radius){
        foreach(var site in propSites){
            float dx=site.x-position.x,dz=site.z-position.z,min=site.y+radius;
            if(dx*dx+dz*dz<min*min)return false;
        }
        propSites.Add(new Vector3(position.x,radius,position.z));return true;
    }
    ImpactBody AddFootprint(string name,Vector3 p,float radius,float height,float hp,bool pickup=false){
        var body=new ImpactBody(transform,name,hp);
        var prop=new Footprint{basePoint=p,radius=radius,height=height,body=body,pickup=pickup};
        obstacles.Add(prop);
        // Each cell stores every disc reachable from that cell, including the boss radius.
        Vector3 padding=new Vector3(radius+2.2f,0,radius+2.2f);
        var lo=Grid(p-padding);var hi=Grid(p+padding);
        for(int z=lo.y;z<=hi.y;z++)for(int x=lo.x;x<=hi.x;x++){
            var key=new Vector2Int(x,z);
            if(!propCells.TryGetValue(key,out var list))propCells.Add(key,list=new List<Footprint>());
            list.Add(prop);
        }
        if(!pickup){
            var c=body.Root.gameObject.AddComponent<CapsuleCollider>();
            c.radius=radius;c.height=height;c.center=p+Vector3.up*height*.5f;
        }
        return body;
    }
    void OnDestroy(){
        if(asphalt)Destroy(asphalt);
        if(sky)Destroy(sky);
    }
    public void ResetWorld(){RestoreObjects();followVelocity=Vector3.zero;snapFocus=true;CameraYaw=0;Pitch=orbitPitch=ChasePitch;freeLook=false;boom=zoom=12;}
    void RestoreObjects(){
        hasTrackOrigin=false;trackCursor=0;
        foreach(var mark in tireTracks)if(mark)mark.enabled=false;
        District.RestoreStructures();
        foreach(var prop in obstacles)prop.body.Restore();
    }
    public bool TakeRepair(Vector3 p){
        for(int i=0;i<Repairs.Count;i++)if(kits[i].Standing&&kits[i].Root.gameObject.activeSelf&&(Repairs[i]-p).sqrMagnitude<7){
            kits[i].Root.gameObject.SetActive(false);return true;}
        return false;
    }
    public Vector3 NearestMachine(Vector3 p){
        Vector3 best=Vector3.up*District.GroundHeight(Vector3.zero);float distance=float.PositiveInfinity;
        for(int i=0;i<Machines.Count;i++){
            float next=(Machines[i]-p).sqrMagnitude;
            if(machines[i].Standing&&next<distance){distance=next;best=Machines[i];}
        }
        return best;
    }
    public bool Collide(DriveMotor car){
        Vector3 p=car.transform.position;
        Vector3 q=new Vector3(Mathf.Clamp(p.x,-HalfWidth,HalfWidth),p.y,Mathf.Clamp(p.z,-HalfWidth,HalfWidth));
        if((q-p).sqrMagnitude>.00001f){
            var normal=(q-p).normalized;
            if(!District.OpenBoundary(car,q,normal)){car.ResolveImpact(q,normal);return true;}
            // The city ring road connects the two sides beyond a breached industrial fence.
            if(Mathf.Abs(p.x)>HalfWidth+20)p.x=-Mathf.Sign(p.x)*(HalfWidth-12);
            if(Mathf.Abs(p.z)>HalfWidth+20)p.z=-Mathf.Sign(p.z)*(HalfWidth-12);
            car.ResolveImpact(p,Vector3.zero);
        }
        if(District.Resolve(car))return true;
        if(!propCells.TryGetValue(Grid(p),out var items))return false;
        foreach(var prop in items){
            var offset=PropCorrection(p,.94f,prop);
            if(offset.sqrMagnitude<.000001f)continue;
            if(prop.body.Strike(car,offset.normalized)){
                Broken?.Invoke(prop.basePoint);continue;
            }
            if(prop.pickup)continue;
            car.ResolveImpact(p+offset,offset.normalized);return true;
        }
        return false;
    }
    static Vector3 PropCorrection(Vector3 p,float radius,Footprint prop){
        if(!prop.body.Standing||!prop.body.Root.gameObject.activeSelf||
            p.y>=prop.basePoint.y+prop.height||p.y+1.6f<prop.basePoint.y)return Vector3.zero;
        var offset=p-prop.basePoint;offset.y=0;
        float separation=radius+prop.radius;
        if(offset.sqrMagnitude>=separation*separation)return Vector3.zero;
        return (offset.sqrMagnitude>.00001f?offset.normalized:Vector3.right)*separation-offset;
    }
    Vector3 ClearProps(Vector3 p,float radius){
        if(propCells.TryGetValue(Grid(p),out var items))
            foreach(var prop in items)if(!prop.pickup)p+=PropCorrection(p,radius,prop);
        return p;
    }
    public Vector3 ApplyObstacleClearance(Vector3 p,float radius){
        return ClearProps(District.ClearSolidFootprints(p,radius),radius);
    }
    Vector3 SurfaceNormal(Vector3 contact){
        const float probe=.22f;
        float h=contact.y;
        float dx=District.Support(contact+Vector3.right*probe,h,h)-District.Support(contact-Vector3.right*probe,h,h);
        float dz=District.Support(contact+Vector3.forward*probe,h,h)-District.Support(contact-Vector3.forward*probe,h,h);
        return new Vector3(-Mathf.Clamp(dx,-.7f,.7f),2*probe,-Mathf.Clamp(dz,-.7f,.7f)).normalized;
    }
    public void GroundShadow(SpriteRenderer art,Vector3 contact,Vector3 forward,float width,float length){
        Vector3 normal=SurfaceNormal(contact);
        Vector3 tangent=Vector3.ProjectOnPlane(forward,normal);
        if(tangent.sqrMagnitude<.001f)tangent=Vector3.ProjectOnPlane(Vector3.forward,normal);
        art.transform.SetPositionAndRotation(contact+normal*.055f,Quaternion.LookRotation(-normal,tangent));
        var bounds=art.sprite.bounds.size;
        art.transform.localScale=new Vector3(width/bounds.x,length/bounds.y,1);
    }
    const int TrackCapacity=100;
    readonly SpriteRenderer[] tireTracks=new SpriteRenderer[TrackCapacity];
    int trackCursor;
    bool hasTrackOrigin;
    Vector3 trackOrigin;
    void LayTracks(DriveMotor car){
        Vector3 p=car.transform.position-car.transform.forward*(BodySize[(int)car.Kind].z*.37f);
        if(!car.Grounded||car.SpeedKmh<18||(!desert&&car.DriftAmount<.15f&&!car.Boosting)){
            hasTrackOrigin=false;return;
        }
        if(!hasTrackOrigin){trackOrigin=p;hasTrackOrigin=true;return;}
        Vector3 movement=p-trackOrigin;float stride=movement.magnitude;
        if(stride<1f)return;
        if(stride<5f){
            int wheels=car.Kind==VehicleKind.Bike?1:2;
            for(int i=0;i<wheels;i++){
                var art=tireTracks[trackCursor];
                if(!art){
                    art=Picture("shadow",p,1,transform);art.sortingOrder=-11300;
                    tireTracks[trackCursor]=art;
                }
                trackCursor=(trackCursor+1)%TrackCapacity;art.enabled=true;
                float side=wheels==1?0:(i==0?-.34f:.34f)*BodySize[(int)car.Kind].x;
                var point=(trackOrigin+p)*.5f+car.transform.right*side;
                point.y=District.Support(point,car.transform.position.y,car.transform.position.y);
                GroundShadow(art,point,movement/stride,.24f,stride+1.0f);
                art.color=desert?new Color(.36f,.18f,.08f,.44f):new Color(.09f,.09f,.12f,.58f);
            }
        }
        trackOrigin=p;
    }
    DriveMotor driver;
    public Vector3 AimGun(Vector3 target){
        Vector3 origin=driver.transform.position+Vector3.up*(BodySize[(int)driver.Kind].y*.78f);
        return origin+(target-origin).normalized*.4f;
    }

    void DrawVehicle(DriveMotor car){
        Vector3 p=car.transform.position;
        int kind=(int)car.Kind;
        Vector3 size=BodySize[kind];
        if(shownVehicle!=kind){
            vehicleModel.Vehicle(car.Kind);shownVehicle=kind;lastAxle=p;wheelPhase=0;
        }
        Vector3 contact=p-Vector3.up*car.AirHeight;
        Vector3 groundUp=SurfaceNormal(contact);
        // Sample both axles on this deck and predict their heights from the local grade.
        // The centre simulation stays independent of the visual suspension at a crest.
        float halfBase=car.Kind==VehicleKind.Bike?.85f:car.Kind==VehicleKind.Van?1.49f:1.36f;
        Vector3 travel=car.transform.forward*halfBase;
        float grade=-Vector3.Dot(groundUp,travel)/Mathf.Max(.3f,groundUp.y);
        float frontY=District.Support(contact+travel,contact.y+grade,contact.y+grade);
        float backY=District.Support(contact-travel,contact.y-grade,contact.y-grade);
        frontY=Mathf.Clamp(frontY,contact.y+grade-.45f,contact.y+grade+.45f);
        backY=Mathf.Clamp(backY,contact.y-grade-.45f,contact.y-grade+.45f);
        var along=2*travel+Vector3.up*(frontY-backY);
        var across=Vector3.ProjectOnPlane(car.transform.right,groundUp);
        var normal=Vector3.Cross(along,across).normalized;
        float air=Mathf.Clamp01(car.AirHeight/2f);
        normal=Vector3.Slerp(normal,Vector3.up,air);
        var attitude=Quaternion.LookRotation(Vector3.ProjectOnPlane(car.transform.forward,normal),normal);
        p.y+=Mathf.Lerp((frontY+backY)*.5f-contact.y,0,air);
        vehicleModel.Root.SetPositionAndRotation(p+normal*.015f,attitude);
        var delta=car.transform.position-lastAxle;
        if(delta.sqrMagnitude<25f)wheelPhase=Mathf.Repeat(wheelPhase+Vector3.Dot(delta,car.transform.forward)/(car.Kind==VehicleKind.Van?.43f:car.Kind==VehicleKind.Bike?.36f:.38f),2*Mathf.PI);
        lastAxle=car.transform.position;vehicleModel.Animate(wheelPhase,0);

        float lift=Mathf.Clamp01(car.AirHeight/8);
        shadow.color=new Color(.18f,.12f,.16f,Mathf.Lerp(.88f,.52f,lift));
        GroundShadow(shadow,contact,car.transform.forward,size.x*Mathf.Lerp(.90f,.72f,lift),size.z*Mathf.Lerp(.90f,.68f,lift));
        jet.gameObject.SetActive(car.Boosting);
        if(car.Boosting){
            jet.position=vehicleModel.Root.TransformPoint(new Vector3(size.x*.19f,.39f,-size.z*.50f));
            jet.rotation=vehicleModel.Root.rotation*Quaternion.Euler(-90,0,0);
            jet.localScale=new Vector3(1,.93f+.24f*Mathf.Sin(Time.time*34),1);
        }
    }

    public void Showroom(DriveMotor car,float clock){
        driver=car;
        float angle=-143+Mathf.Sin(clock*.19f)*19;
        var target=car.transform.position+Vector3.up*(BodySize[(int)car.Kind].y*.48f);
        var offset=Quaternion.Euler(0,angle,0)*new Vector3(0,1.38f,car.Kind==VehicleKind.Van?7.65f:6.25f);
        var eye=target+offset;
        eye.y=Mathf.Max(eye.y,District.GroundHeight(eye)+.4f);
        var direction=(target-eye).normalized;
        var right=Vector3.Cross(Vector3.up,direction).normalized;
        Eye.fieldOfView=48;
        float bias=Mathf.Tan(Eye.fieldOfView*.5f*Mathf.Deg2Rad)*Eye.aspect*.31f;
        Eye.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(direction-right*bias,Vector3.up));
        DrawVehicle(car);
    }
    public void Follow(DriveMotor car,RunBuild build,float dt) {
        driver=car;
        Vector3 p=car.transform.position;
        var head=car.transform.eulerAngles.y;
        if(car.isActiveAndEnabled && Application.isFocused && !car.ExternalInput && Cursor.lockState==CursorLockMode.Locked){
            float orbit=(Input.GetKey(KeyCode.R)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
            float dx=Input.GetAxisRaw("Mouse X");
            float dy=Input.GetAxisRaw("Mouse Y");
            if(orbit!=0||dx!=0||dy!=0){
                Orbit(orbit*95*dt+dx*3.3f);orbitPitch=Mathf.Clamp(orbitPitch-dy*2.2f,3,42);
            }
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*1.2f,8,18);
            if(Input.GetMouseButtonDown(2)){CameraYaw=head;orbitPitch=ChasePitch;freeLook=false;}
        }

        if(!freeLook && car.SpeedKmh>3)
            CameraYaw=Mathf.LerpAngle(CameraYaw,head,1-Mathf.Exp(-4.9f*dt));
        float landingView=Mathf.Clamp01(car.AirHeight/5)*9f;
        Pitch=Mathf.Lerp(Pitch,orbitPitch+landingView,1-Mathf.Exp(-6f*dt));
        var facing=Quaternion.Euler(0,CameraYaw,0)*Vector3.forward;
        var sight=Face*Vector3.forward;
        float lead=Mathf.Lerp(1.75f,3.8f,Mathf.Clamp01(car.SpeedKmh/140));
        var desired=p+Vector3.up*(1.95f-Mathf.Min(1.1f,car.AirHeight*.32f))+facing*lead;
        bool instant=snapFocus || dt>=.5f;
        if(instant){focus=desired;snapFocus=false;}
        else focus=Vector3.SmoothDamp(focus,desired,ref followVelocity,.075f,300,dt);
        // Keep the orbit on the driver's side of solid scenery, including beneath a bridge.
        Vector3 anchor=p+Vector3.up*1.08f;
        Vector3 ray=focus-sight*zoom-anchor;
        float length=ray.magnitude;ray/=Mathf.Max(.001f,length);
        float available=Physics.SphereCast(anchor,.23f,ray,out var hit,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            ? Mathf.Max(.18f,hit.distance-.12f):length;
        boom=instant||available<boom?available:Mathf.MoveTowards(boom,available,dt*12f);
        var eye=anchor+ray*boom;
        eye.y=Mathf.Max(eye.y,District.GroundHeight(eye)+.28f);
        var look=focus-eye;
        Eye.transform.SetPositionAndRotation(eye,look.sqrMagnitude>.001f?Quaternion.LookRotation(look,Vector3.up):Face);
        float fov=Mathf.Lerp(57f,73f,Mathf.InverseLerp(0f,140f,car.SpeedKmh))+(car.Boosting?6f:0f);
        Eye.fieldOfView=instant?fov:Mathf.Lerp(Eye.fieldOfView,fov,1-Mathf.Exp(-5*dt));

        DrawVehicle(car);
        if(car.enabled)LayTracks(car);

    }
}

