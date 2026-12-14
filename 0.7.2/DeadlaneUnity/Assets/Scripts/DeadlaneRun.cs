using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(50)]
public sealed class DeadlaneRun : MonoBehaviour {
    public const float RoundSeconds=600f, BossTime=540f, ExtractionGrace=30f;
    double elapsedTime;
    public float ExtractionRemaining=>Mathf.Clamp(RoundSeconds+ExtractionGrace-(float)elapsedTime,0,ExtractionGrace);
    const int EnemyCap=100;
    const float CarBodyRadius=.88f, GunLayerReach=2.4f;
    const int SpawnAttempts=24, CrowdPasses=6;
    const float CrowdTolerance=.015f;
    static readonly float[] BodyRadius={.66f,.64f,1.0f,2.1f};
    public string Phase {get;private set;}="Title";
    public RunBuild Build {get;private set;}
    public DriveMotor Motor {get;private set;}
    public Yard World {get;private set;}
    public bool Desert {get;private set;}=true;
    public string StageName=>Desert?"Badlands":"Port";
    public float Health {get;private set;}=100;
    public float Remaining {get;private set;}=RoundSeconds;
    public int Kills {get;private set;}
    public bool NearMachine => World.HasMachine&&Vector3.Distance(Motor.transform.position,World.NearestMachine(Motor.transform.position))<6.2f;
    public string Toast {get;private set;}="";
    public float ToastLeft {get;private set;}
    public bool BossDead {get;private set;}
    public int EnemyCount=>mobs.Count;
    public int AliveBossHP=>boss!=null?Mathf.CeilToInt(boss.hp):0;
    public float TravelPeak {get;private set;}
    public Vector3 Extraction {get;private set;}
    bool Hunting=>Build!=null&&(!Build.CanDrawRelic||!World.HasMachine)&&boss==null&&!BossDead;
    public Vector3 Destination{
        get{
            if(BossDead)return Extraction;if(boss!=null)return boss.pos;
            var p=Motor.transform.position;
            if(Hunting){
                float best=float.PositiveInfinity;Vector3 near=p;
                foreach(var z in mobs){float d=(z.pos-p).sqrMagnitude;if(z.hp>0&&d<best){near=z.pos;best=d;}}
                if(!float.IsPositiveInfinity(best))return near;
            }
            return World.NearestMachine(p);
        }
    }
    public string Objective=>BossDead?(Remaining>0?"Hold at the exit":"Reach the exit"):boss!=null?"Crusher":Hunting?(Build.Level==1?"Ram the infected":"Hunt the infected"):"Relic exchange";
    public string DrawName {get;private set;}
    public string DrawEffect {get;private set;}
    public string DrawIcon {get;private set;}
    class Mob {public FacetedActor model;public InfectedGait stride;public SpriteRenderer shadow;public Vector3 pos,from,facing;public float hp,speed,size,radius,hit,gait;public int kind,detourSide;}
    class Flash {public Transform art;public float left,total;public Vector3 velocity,scale;}
    readonly List<Mob> mobs=new List<Mob>();readonly List<Flash> flashes=new List<Flash>();
    System.Random rng;DriveAudio sound;Mob boss;
    float spawnTimer,shotTimer,invul,ramTimer,trailTimer;bool wasGrounded,bossArrived;
    LineRenderer surge,tracer;
    float tracerLeft;
    int spawnId;
    Transform actors,gate;
    const int WaveSegments=48;
    readonly Vector3[] waveVertices=new Vector3[WaveSegments];
    readonly Vector3[] waveDirections=new Vector3[WaveSegments];
    Vector3 surgeCenter;float surgeAge=-1,surgeDelay;bool surgeHit,surgeOnDeck;
    public static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
    static readonly string[] MobKeys={"walker","runner","brute","boss"};
    void Awake(){
        for(int k=0;k<WaveSegments;k++){
            float angle=k*Mathf.PI*2/WaveSegments;
            waveDirections[k]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
        }
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Time.fixedDeltaTime=1f/100f;
        Motor=new GameObject("R-09 Sedan").AddComponent<DriveMotor>();Motor.enabled=false;
        Motor.transform.SetParent(transform,false);
        sound=gameObject.AddComponent<DriveAudio>();sound.Bind(Motor,Desert);sound.SetPaused(true);
        gameObject.AddComponent<DashUI>().Host=this;
        Build=new RunBuild(0);SelectStage(true);
    }
    public void SelectStage(bool desert){
        if(World&&Desert==desert)return;
        ShowTitle();
        if(World){World.gameObject.SetActive(false);Destroy(World.gameObject);}
        Desert=desert;
        var stage=new GameObject(desert?"Desert stage":"City stage");
        stage.transform.SetParent(transform,false);
        World=stage.AddComponent<Yard>();
        World.Create(desert);
        World.Broken=position=>{
            if(Phase!="Drive")return;
            FX("dust",position+Vector3.up*.8f,3.7f,.52f,Vector3.up*2);
            FX("spark",position+Vector3.up,1.25f,.22f,Vector3.up*3);
            sound.Cue("hit",ImpactPan(position-Motor.transform.position));
        };
        Motor.SurfaceHeight=World.District.Support;
        Motor.Respawn(Vector3.up*World.District.GroundHeight(Vector3.zero),Quaternion.identity);
        World.ResetWorld();World.Follow(Motor,Build,1);
    }
    public void Begin(){StartRun(new System.Random().Next());}
    public void StartRun(int seed){
        ClearEncounter();
        actors=new GameObject("Run actors").transform;
        actors.SetParent(World.transform,false);
        surgeAge=-1;surgeDelay=2;
        Build=new RunBuild(seed);rng=new System.Random(seed);
        Motor.Respawn(Vector3.up*World.District.GroundHeight(Vector3.zero),Quaternion.identity);Motor.enabled=true;
        World.ResetWorld();World.Follow(Motor,Build,1);
        Kills=spawnId=0;elapsedTime=0;Remaining=RoundSeconds;Health=Motor.MaxHealth;TravelPeak=0;boss=null;BossDead=bossArrived=false;
        spawnTimer=shotTimer=ramTimer=trailTimer=0;invul=1.2f;wasGrounded=true;ToastLeft=0;DrawName=DrawEffect=DrawIcon="";
        Phase="Drive";Time.timeScale=1;sound.Bind(Motor,Desert);sound.SetPaused(false);sound.Cue("ignition");
        for(int i=0;i<9;i++)Spawn(i%4==3?1:0,new Vector3((i%3-1)*3f,0,13+i*2.8f));
        for(int i=0;i<10;i++)SpawnAround(0);
        Tell("Hold W. Ram 4 infected to upgrade.",4);
    }
    void Tell(string message,float seconds=2.2f){Toast=message;ToastLeft=seconds;}
    void SetPhase(string next){Phase=next;Motor.enabled=next=="Drive";sound.SetPaused(next!="Drive");}
    public void TogglePause(){if(Phase=="Drive")SetPhase("Pause");else if(Phase=="Pause")SetPhase("Drive");}
    void ClearEncounter(){
        if(actors){actors.gameObject.SetActive(false);Destroy(actors.gameObject);actors=null;}
        mobs.Clear();flashes.Clear();gate=null;boss=null;surge=null;tracer=null;tracerLeft=0;
    }
    public void ShowTitle(){SetPhase("Title");ClearEncounter();}
    public void SelectUpgrade(int i){
        if(Phase!="Upgrade"||i<0||i>2||!Build.TryUpgrade((RunBuild.Upgrade)i))return;
        Motor.EngineRank=Build.EngineRank;if(i==1)Health=Mathf.Min(Motor.MaxHealth,Health+Build.RepairAmount(22));
        sound.Cue("equip");SetPhase(Build.UpgradePoints>0?"Upgrade":"Drive");
        Tell(i==2?"Engine tuned: "+Motor.TopSpeedKmh.ToString("0")+" km/h":i==0?"Autocannon ready":"Bumper fitted. Hull repaired.");
    }
    public void DrawRelic(){
        if(Phase!="Drive"||!NearMachine)return;
        if(!Build.TryDrawRelic(out var relic)){Tell($"Trade requires {RunBuild.RelicPrice} scrap.");return;}
        DrawName=relic.Name;DrawEffect=relic.Effect;DrawIcon=relic.Icon;Motor.BoostDrainMultiplier=Build.BoostDrainMultiplier;
        SetPhase("Draw");sound.Cue("draw");
    }
    public void ResumeDraw(){if(Phase=="Draw")SetPhase("Drive");}
    void Update(){
        bool confirm=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
        if(Phase=="Title")return;
        if(Phase=="Win"||Phase=="Lost"){if(confirm)Begin();else if(Input.GetKeyDown(KeyCode.Escape))ShowTitle();return;}
        if(Phase=="Pause"&&Input.GetKeyDown(KeyCode.T)){ShowTitle();return;}
        if(Phase=="Draw"){if(confirm||Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.Escape))ResumeDraw();return;}
        if(Phase=="Upgrade"){
            if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))SelectUpgrade(0);
            else if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))SelectUpgrade(1);
            else if(Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3))SelectUpgrade(2);return;
        }
        if(Input.GetKeyDown(KeyCode.Escape)){TogglePause();return;}
        if(Phase=="Drive"&&Input.GetKeyDown(KeyCode.F))DrawRelic();
    }
    void OnApplicationFocus(bool focus){if(!focus&&Phase=="Drive"&&!Motor.ExternalInput)TogglePause();}
    void FixedUpdate(){if(Phase=="Drive"&&!Motor.ExternalInput)Step(Time.fixedDeltaTime);}
    public void Step(float dt){
        if(Phase!="Drive")return;
        elapsedTime+=dt;Remaining=Mathf.Max(0,RoundSeconds-(float)elapsedTime);ToastLeft=Mathf.Max(0,ToastLeft-dt);
        invul-=dt;ramTimer-=dt;shotTimer-=dt;trailTimer-=dt;
        float elapsed=(float)elapsedTime;
        float speed=Motor.SpeedKmh;TravelPeak=Mathf.Max(TravelPeak,speed);
        if(World.Collide(Motor)&&speed-Motor.SpeedKmh>18)Hurt(8);
        var p=Motor.transform.position;
        bool landed=Motor.Grounded&&!wasGrounded;
        if(!Motor.Grounded&&wasGrounded)sound.Cue("jump");
        if(landed){sound.Cue("land");Health=Mathf.Min(Motor.MaxHealth,Health+Build.OnLanding());Blast(p,4.6f,2,"dust");}
        wasGrounded=Motor.Grounded;
        if(trailTimer<=0&&(Motor.DriftAmount>.18f||Motor.Boosting)){
            trailTimer=.09f;FX("dust",p-Motor.transform.forward*1.7f,1.45f,.42f,Vector3.up*.7f);
        }
        if(Health<Motor.MaxHealth-2&&Motor.Grounded&&World.TakeRepair(p)){Health=Mathf.Min(Motor.MaxHealth,Health+Build.RepairAmount(28));sound.Cue("pick");Tell("Repair kit: hull restored.");}
        if(!bossArrived&&elapsed>=BossTime){
            boss=Spawn(3,p+Motor.transform.forward*16+Vector3.right*5);
            if(boss!=null){bossArrived=true;sound.StartFinale();Tell("Crusher incoming. Take it down!",4);sound.Cue("pulse");}
        }
        if(boss!=null||surgeAge>=0)UpdateSurge(p,dt);
        spawnTimer-=dt;
        if(spawnTimer<=0){spawnTimer=Mathf.Lerp(.87f,.35f,Mathf.Clamp01(elapsed/BossTime));for(int j=0;j<2&&mobs.Count<EnemyCap;j++)
            SpawnAround(elapsed>75&&rng.NextDouble()<Mathf.Lerp(.12f,.34f,Mathf.Clamp01(elapsed/BossTime))?2:elapsed>9&&rng.NextDouble()<.38?1:0);}
        if(tracerLeft>0 && (tracerLeft-=dt)<=0 && tracer)tracer.enabled=false;
        foreach(var z in mobs){
            if(z.hp<=0)continue;
            float dist=Vector3.Distance(p,z.pos);
            if(dist>78&&z.kind!=3){z.hp=-1000;continue;}
            if(z.kind==3&&dist>65&&FindSpawn(p+Motor.transform.forward*40,z.radius,out var relocated))z.pos=relocated;
            z.from=z.pos;
            Vector3 lead=Motor.PlanarVelocity*(z.kind==1?.4f:.08f);
            var dir=Flat(World.District.PursuitGoal(z.pos,p+lead)-z.pos).normalized;
            float stride=z.speed*dt;
            var walk=World.ApplyObstacleClearance(z.pos+dir*stride,z.radius);
            if(Vector3.Dot(walk-z.pos,dir)<stride*.45f){
                // Slide around the obstruction even when the chase target is exactly behind its centre.
                var tangent=new Vector3(dir.z,0,-dir.x)*z.detourSide;
                var side=World.ApplyObstacleClearance(z.pos+tangent*stride,z.radius);
                if(Vector3.Dot(side-z.pos,tangent)>stride*.4f)walk=side;
                else z.detourSide=-z.detourSide;
            }
            z.pos=walk;
        }
        SeparateCrowd(p);
        Mob target=null;float nearest=24*24;
        foreach(var z in mobs){
            if(z.hp<=0)continue;
            float support=World.District.Support(z.pos,z.from.y,z.from.y);
            z.pos.y=Mathf.Max(World.District.GroundHeight(z.pos),Mathf.MoveTowards(z.from.y,support,11*dt));
            z.hit-=dt;
            var delta=Flat(z.pos-p);
            if(delta.sqrMagnitude<(z.kind==3?3.3f*3.3f:2.05f*2.05f)&&Mathf.Abs(p.y-z.pos.y)<.80f&&z.hit<=0){
                if(speed>31){
                    z.hit=.55f;Damage(z,Motor.Boosting?6:2);
                    var away=delta.sqrMagnitude>.01f?delta.normalized:Motor.transform.forward;
                    // Resolve the full impulse in short segments so it cannot skip an intervening prop.
                    for(int n=0;n<4;n++)z.pos=World.ApplyObstacleClearance(z.pos+away*.55f,z.radius);
                    z.pos.y=World.District.Support(z.pos,z.pos.y,z.pos.y);
                    sound.Cue("ram",ImpactPan(away));
                    if(Build.ArmorRank>0&&Build.WeaponRank>0&&ramTimer<=0){ramTimer=1.15f;Blast(p,6,2,"lightning");sound.Cue("pulse");}
                }else{Hurt(z.kind==3?24:z.kind==2?14:8);z.hit=.45f;}
            }
            if(z.hp<=0)continue;
            var moved=Flat(z.pos-z.from);
            if(moved.sqrMagnitude>.000001f)z.facing=Vector3.RotateTowards(z.facing,moved.normalized,7.5f*dt,0);
            z.gait+=z.stride.Advance(moved.magnitude);
            float distance=(z.pos-p).sqrMagnitude;
            if(shotTimer<=0&&Build.WeaponRank>0&&Mathf.Abs(z.pos.y-p.y)<GunLayerReach&&distance<nearest&&
                !Physics.Linecast(p+Vector3.up*1.42f,z.pos+Vector3.up*(z.size*.45f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                target=z;nearest=distance;
            }
        }
        if(target!=null&&target.hp>0&&shotTimer<=0&&Build.WeaponRank>0){
            shotTimer=.64f*Build.WeaponCooldownMultiplier;
            var impact=target.pos+Vector3.up*(target.size*.36f);
            var muzzle=World.AimGun(impact);
            FX("spark",muzzle,.82f,.08f,Vector3.zero);
            if(!tracer){
                tracer=new GameObject("Autocannon tracer").AddComponent<LineRenderer>();
                tracer.transform.SetParent(actors,false);tracer.positionCount=2;
                tracer.sharedMaterial=target.shadow.sharedMaterial;tracer.textureMode=LineTextureMode.Stretch;
                tracer.startWidth=.14f;tracer.endWidth=.055f;
                tracer.startColor=new Color(1,.92f,.57f);tracer.endColor=new Color(1,.48f,.17f,.78f);
            }
            tracer.SetPosition(0,muzzle);tracer.SetPosition(1,impact);
            tracer.sortingOrder=Yard.Depth(muzzle)+8;tracer.enabled=true;tracerLeft=.065f;
            Damage(target,1+Build.WeaponRank*.52f);
            FX("spark",impact,.95f,.16f,Vector3.zero);sound.Cue("gun");
            if(Build.EngineRank>0&&Motor.Boosting){Blast(target.pos,5,1.4f,"spark");}
        }
        for(int i=mobs.Count-1;i>=0;i--)if(mobs[i].hp<=0){mobs[i].model.Root.gameObject.SetActive(false);mobs[i].shadow.enabled=false;Destroy(mobs[i].model.Root.gameObject);Destroy(mobs[i].shadow.gameObject);mobs.RemoveAt(i);}
        for(int i=flashes.Count-1;i>=0;i--){var f=flashes[i];f.left-=dt;
            if(f.left<=0){f.art.gameObject.SetActive(false);Destroy(f.art.gameObject);flashes.RemoveAt(i);continue;}
            f.art.position+=f.velocity*dt;f.art.Rotate(25*dt,130*dt,35*dt);f.art.localScale=f.scale*Mathf.Min(1,2*f.left/f.total);}
        if(Health<=0){SetPhase("Lost");sound.Cue("lost");}
        else if(Remaining<=0&&BossDead&&(p-Extraction).sqrMagnitude<25){SetPhase("Win");sound.Cue("clear");}
        else if(Remaining<=0&&(!BossDead||ExtractionRemaining<=0)){SetPhase("Lost");sound.Cue("lost");}
        else if(Build.UpgradePoints>0){SetPhase("Upgrade");sound.Cue("level");}
    }
    float ImpactPan(Vector3 direction)=>Mathf.Clamp(Vector3.Dot(direction.normalized,World.Eye.transform.right),-.72f,.72f);
    void Hurt(float damage){if(invul>0)return;invul=.75f;Health=Mathf.Max(0,Health-damage*Build.IncomingDamageMultiplier);sound.Cue("hit");}
    void SeparateCrowd(Vector3 car){
        for(int pass=0;pass<CrowdPasses;pass++){
            bool settled=true;
            for(int i=0;i<mobs.Count;i++){
                var a=mobs[i];if(a.hp<=0)continue;
                for(int j=i+1;j<mobs.Count;j++){
                    var b=mobs[j];if(b.hp<=0||Mathf.Abs(a.pos.y-b.pos.y)>1.4f)continue;
                    float reach=a.radius+b.radius;
                    Vector3 delta=Flat(a.pos-b.pos);float squared=delta.sqrMagnitude;
                    if(squared>=reach*reach)continue;
                    float distance=Mathf.Sqrt(squared);
                    var normal=distance>.001f?delta/distance:(((i+j)&1)==0?Vector3.right:Vector3.forward);
                    float overlap=reach-distance;
                    if(overlap>CrowdTolerance)settled=false;
                    // The larger body yields less, so a pack cannot push the boss sideways.
                    a.pos=World.ApplyObstacleClearance(a.pos+normal*(overlap*b.radius/reach),a.radius);
                    b.pos=World.ApplyObstacleClearance(b.pos-normal*(overlap*a.radius/reach),b.radius);
                }
                if(Mathf.Abs(a.pos.y-car.y)>.85f)continue;
                var offset=Flat(a.pos-car);
                float gap=a.radius+CarBodyRadius;
                if(offset.sqrMagnitude<gap*gap){
                    if(offset.sqrMagnitude<(gap-CrowdTolerance)*(gap-CrowdTolerance))settled=false;
                    var normal=offset.sqrMagnitude>.0001f?offset.normalized:-Motor.transform.forward;
                    a.pos=World.ApplyObstacleClearance(new Vector3(car.x,a.pos.y,car.z)+normal*gap,a.radius);
                }
            }
            if(settled)break;
        }
    }
    void UpdateSurge(Vector3 car,float dt){
        if(surgeAge<0){
            surgeDelay-=dt;
            if(boss==null||surgeDelay>0||(boss.pos-car).sqrMagnitude>22*22)return;
            surgeAge=0;surgeHit=false;surgeCenter=boss.pos;
            surgeOnDeck=surgeCenter.y-World.District.GroundHeight(surgeCenter)>.65f;
            if(!surge){
                surge=new GameObject("Crusher shockwave").AddComponent<LineRenderer>();
                surge.transform.SetParent(actors,false);surge.sharedMaterial=boss.shadow.sharedMaterial;
                surge.loop=true;surge.positionCount=WaveSegments;surge.sortingOrder=-10800;
            }
            surge.enabled=true;
            Tell("Shockwave! Clear the ring.",2);sound.Cue("alarm");
        }
        surgeAge+=dt;
        const float windup=1.15f;
        float radius=surgeAge<windup?1.7f+.28f*Mathf.Sin(surgeAge*21):1.7f+(surgeAge-windup)*13;
        for(int k=0;k<WaveSegments;k++){
            var point=surgeCenter+waveDirections[k]*radius;
            point.y=SurgeSurface(point)+.12f;
            waveVertices[k]=point;
        }
        surge.SetPositions(waveVertices);
        surge.widthMultiplier=surgeAge<windup?.16f:.34f;
        var color=surgeAge<windup?new Color(1,.85f,.35f):new Color(1,.30f,.10f);
        surge.startColor=surge.endColor=color;
        if(surgeAge>=windup&&!surgeHit&&Mathf.Abs(Flat(car-surgeCenter).magnitude-radius)<1.1f&&Mathf.Abs(car.y-SurgeSurface(car))<.5f){
            Hurt(19);surgeHit=true;
        }
        if(radius>24){surge.enabled=false;surgeAge=-1;surgeDelay=4.7f;}
    }
    float SurgeSurface(Vector3 point)=>surgeOnDeck?World.District.Support(point,surgeCenter.y,surgeCenter.y):World.District.GroundHeight(point);
    void Damage(Mob z,float damage){
        if(z.hp<=0)return;z.hp-=damage;if(z.hp>0)return;
        Kills++;Build.OnKill();FX("scrap",z.pos+Vector3.up,1f,.45f,Vector3.up*2.8f);
        if(z==boss){
            BossDead=true;boss=null;Extraction=World.NearestMachine(z.pos);gate=DiscScenery.Place("beacon",Extraction+Vector3.up*2.9f,2.4f,actors);
            Tell("Crusher down. Reach the marked exit.",5);sound.Cue("draw");
        }
    }
    void Blast(Vector3 p,float radius,float damage,string key){
        if(key=="dust"){
            float track=Motor.Kind==VehicleKind.Bike?.22f:Motor.Kind==VehicleKind.Van?1.15f:1.06f;
            for(int side=-1;side<=1;side+=2){
                Vector3 outward=Motor.transform.right*side;
                var contact=p+outward*track-Motor.transform.forward*(Motor.Kind==VehicleKind.Bike?.85f:1.35f);
                contact.y=World.District.Support(contact,p.y,p.y)+.04f;
                FX(key,contact,1.10f,.34f,outward*2.7f+Vector3.up*.32f);
            }
        }else FX(key,p+Vector3.up*.6f,radius*.65f,.34f,Vector3.up);
        foreach(var z in mobs)if(z.hp>0&&Mathf.Abs(z.pos.y-p.y)<GunLayerReach&&(z.pos-p).sqrMagnitude<radius*radius)Damage(z,damage);
    }
    void FX(string name,Vector3 p,float size,float time,Vector3 v){
        if(flashes.Count>=72)return;
        var art=DiscScenery.Place(name=="dust"?(Desert?"sandDust":"roadDust"):"fx"+name,p,size,actors,flashes.Count*51f);
        flashes.Add(new Flash{art=art,left=time,total=time,velocity=v,scale=art.localScale});
    }
    void SpawnAround(int kind){
        Vector3 car=Flat(Motor.transform.position);
        float a=(float)rng.NextDouble()*Mathf.PI*2,r=17+(float)rng.NextDouble()*18;
        var offset=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r;
        Spawn(kind,car+offset+Motor.PlanarVelocity*.4f);
    }
    bool FindSpawn(Vector3 desired,float radius,out Vector3 result){
        var driver=Motor.transform.position;
        for(int i=0;i<SpawnAttempts;i++){
            var offset=Vector3.zero;
            if(i>0){
                float angle=i*2.399963f; // Golden-angle samples cover the local area without consuming run RNG.
                offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(2f+radius)*Mathf.Sqrt(i);
            }
            var p=desired+offset;
            p.y=World.District.SpawnHeight(p,driver.y);
            p=World.ApplyObstacleClearance(p,radius);
            p.y=World.District.SpawnHeight(p,driver.y);
            if(Flat(p-driver).sqrMagnitude<5f*5f)continue;
            bool free=true;
            foreach(var other in mobs){
                if(other.hp<=0||Mathf.Abs(other.pos.y-p.y)>1.4f)continue;
                float gap=radius+other.radius;
                if(Flat(p-other.pos).sqrMagnitude<gap*gap){free=false;break;}
            }
            if(free){result=p;return true;}
        }
        result=default;return false;
    }
    Mob Spawn(int kind,Vector3 p){
        float radius=BodyRadius[kind];
        if(!FindSpawn(p,radius,out p))return null;
        float size=kind==3?7.2f:kind==2?3.15f:2.25f;
        var model=new FacetedActor(actors,MobKeys[kind]+" "+(++spawnId).ToString("000"));
        model.Creature(kind,size);
        var z=new Mob{kind=kind,pos=p,from=p,model=model,stride=new InfectedGait(kind,size),
            size=size,radius=radius,facing=Flat(Motor.transform.position-p).normalized,detourSide=(spawnId&1)==0?1:-1,
            hp=kind==3?150:kind==2?4+Mathf.Floor((float)elapsedTime/120f):1+Mathf.Floor((float)elapsedTime/180f),speed=kind==3?7:kind==2?3:kind==1?8:4,gait=(float)rng.NextDouble()*6};
        z.shadow=Yard.Picture("shadow",p,1,actors);z.shadow.sortingOrder=-11400;
        z.shadow.color=new Color(.27f,.19f,.22f,.52f);
        mobs.Add(z);return z;
    }
    void OnEnable(){Camera.onPreCull+=FaceEnemies;}
    void OnDisable(){Camera.onPreCull-=FaceEnemies;}
    void FaceEnemies(Camera camera){
        if(!World||camera!=World.Eye)return;
        foreach(var z in mobs){
            var facing=z.facing.sqrMagnitude>.001f?z.facing:Vector3.forward;
            z.model.Root.SetPositionAndRotation(z.pos,Quaternion.LookRotation(facing,Vector3.up));
            z.stride.Pose(z.model.Root,World.District,z.gait);
            z.model.Walk(z.stride,z.hit>.2f?1:0);
            World.GroundShadow(z.shadow,z.pos,z.facing,z.radius*1.85f,z.radius*1.35f);
        }
    }
    void LateUpdate(){
        if(Phase=="Title")World.Showroom(Motor,Time.unscaledTime);
        if(Phase!="Drive")return;
        World.Follow(Motor,Build,Time.deltaTime);
        if(gate){gate.Rotate(0,65*Time.deltaTime,0);gate.position=Extraction+Vector3.up*(3.12f+.22f*Mathf.Sin(Time.time*3));}
    }
}
