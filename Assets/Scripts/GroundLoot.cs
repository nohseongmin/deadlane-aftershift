using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Drops belong to one run. A separate seeded stream keeps loot rolls independent of enemies and relic draws.
internal sealed class GroundLoot
{
    const double ScrapChance=.25;
    const float PickupLengthMultiplier=2f, PullSeconds=.18f, FloorTolerance=.65f;
    enum Kind { Crystal, Scrap }
    sealed class Pickup {
        public Kind kind;
        public Transform art;
        public Vector3 floor;
        public float pull;
    }

    readonly Transform parent;
    readonly DistrictGeometry district;
    readonly System.Random rolls;
    readonly List<Pickup> active=new List<Pickup>();
    readonly Stack<Pickup>[] idle={new Stack<Pickup>(),new Stack<Pickup>()};
    static Mesh crystalMesh,scrapMesh;
    static Material paint;
    internal int Count=>active.Count;
#if AFTERSHIFT_TEST
    internal Vector3 FirstDropPosition=>active[0].floor;
#endif

    internal GroundLoot(Transform parent,DistrictGeometry district,int seed){
        this.parent=parent;
        this.district=district;
        rolls=new System.Random(seed);
    }

    internal void Drop(Vector3 where){
        Place(Kind.Crystal,where);
        if(rolls.NextDouble()<ScrapChance)Place(Kind.Scrap,where+Vector3.right*.8f);
    }

    void Place(Kind kind,Vector3 where){
        var pool=idle[(int)kind];
        Pickup item;
        if(pool.Count>0)item=pool.Pop();
        else{
            if(!paint)paint=new Material(Resources.Load<Shader>("ActorPaint")){enableInstancing=true};
            if(!crystalMesh)crystalMesh=BuildCrystal();
            if(!scrapMesh)scrapMesh=BuildScrap();
            var obj=new GameObject(kind==Kind.Crystal?"XP crystal":"Salvage nut");
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=kind==Kind.Crystal?crystalMesh:scrapMesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            item=new Pickup{kind=kind,art=obj.transform};
        }
        where.y=district.Support(where,where.y,where.y);
        item.floor=where;
        item.pull=0;
        item.art.position=where;
        item.art.gameObject.SetActive(true);
        active.Add(item);
    }

    internal void Resettle(){
        foreach(var item in active){
            var p=item.floor;
            p.y=district.Support(p,p.y,p.y);
            item.floor=p;
            if(item.pull==0)item.art.position=p;
        }
    }

    internal bool Tick(DriveMotor car,RunBuild build,float dt){
        var p=car.transform.position;
        float radius=PickupLengthMultiplier*Yard.VehicleLength(car.Kind);
        bool collected=false;
        for(int i=active.Count-1;i>=0;i--){
            var item=active[i];
            if(item.pull==0){
                if(!car.Grounded&&car.AirHeight>FloorTolerance)continue;
                if(DeadlaneRun.Flat(item.floor-p).sqrMagnitude>radius*radius)continue;
                // Two cars directly above one another on the overpass and underpass occupy different roads.
                if(!district.SameRoadLevel(p,item.floor,FloorTolerance))continue;
            }
            item.pull=Mathf.Min(1f,item.pull+dt/PullSeconds);
            item.art.position=Vector3.Lerp(item.floor,p+Vector3.up*.8f,item.pull);
            if(item.pull<1f)continue;
            if(item.kind==Kind.Crystal)build.CollectCrystal();else build.CollectScrap();
            item.art.gameObject.SetActive(false);
            idle[(int)item.kind].Push(item);
            active[i]=active[active.Count-1];
            active.RemoveAt(active.Count-1);
            collected=true;
        }
        return collected;
    }

    static Mesh BuildCrystal(){
        var b=new FacetBuilder();
        var tip=new Vector3(.06f,1.14f,0);
        var ring=new[]{new Vector3(.37f,.43f,0),new Vector3(0,.40f,.31f),new Vector3(-.37f,.43f,0),new Vector3(0,.46f,-.31f)};
        uint[] faces={0x32cee9,0x117ac2,0xa2fffc,0x46e9ff};
        for(int i=0;i<ring.Length;i++){
            var next=ring[(i+1)%ring.Length];
            var outward=DeadlaneRun.Flat(ring[i]+next);
            b.Cap(new[]{ring[i],next,tip},faces[i],outward);
            b.Cap(new[]{next,ring[i],Vector3.zero},0x1787ac,outward);
        }
        return b.Finish("XP crystal");
    }

    static Mesh BuildScrap(){
        var b=new FacetBuilder();
        // A six-sided bronze nut; the open centre stays legible against the blue crystal.
        for(int i=0;i<6;i++){
            float a=i*Mathf.PI/3f,c=(i+1)*Mathf.PI/3f;
            var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var v=new Vector3(Mathf.Cos(c),0,Mathf.Sin(c));
            Vector3 top=Vector3.up*.29f;
            b.Panel(u*.43f,v*.43f,v*.43f+top,u*.43f+top,0xa66b32,u+v);
            b.Panel(u*.43f+top,v*.43f+top,v*.20f+top,u*.20f+top,0xffce63,Vector3.up);
            b.Panel(u*.20f+top,v*.20f+top,v*.20f,u*.20f,0x755038,-u-v);
        }
        return b.Finish("Scrap nut");
    }
}

