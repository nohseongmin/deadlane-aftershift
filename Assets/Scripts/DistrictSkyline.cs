using UnityEngine;

// Distant landmarks sit beyond the playable walls, so the silhouette shifts against the painted sky.
public sealed class DistrictSkyline : MonoBehaviour {
    Mesh mesh;
    static Material pigment;
    public void Build(bool desert){
        var b=new FacetBuilder();
        const int count=52;
        for(int i=0;i<count;i++){
            float a=i*2*Mathf.PI/count;
            Vector3 outward=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            Vector3 lateral=new Vector3(outward.z,0,-outward.x);
            Vector3 foot=outward*(Yard.HalfWidth+80+17*Mathf.Sin(i*2.35f)) / Mathf.Max(Mathf.Abs(outward.x),Mathf.Abs(outward.z));
            float height=18+Mathf.Repeat(i*17.7f,28);
            if(desert){
                var basePoint=foot-Vector3.up*2;
                var bench=foot+lateral*(i%3-1)*3+Vector3.up*(height*.66f);
                var crown=bench+Vector3.up*(height*.34f);
                b.Limb(basePoint,bench,20+i%4*3,12,17,9,0x794d49,6);
                b.Limb(bench,crown,12,8,9,7,0xa46550,6);
                if(i%4==1)b.Limb(foot+lateral*23,foot+lateral*24+Vector3.up*(height*.83f),6,2.8f,6,3,0x925b50,5);
            }else{
                b.Chunk(foot+Vector3.up*(height*.48f),new Vector3(18,height,14),0x51475c,1);
                if(i%3==0){
                    var head=foot+Vector3.up*(height+12);
                    b.Limb(foot,head,2,1.5f,2,1.5f,0x594d59,5);
                    b.Limb(head-lateral*5,head+lateral*22+Vector3.up*2,1.2f,.56f,1.3f,.63f,0x7a605e,4);
                    b.Limb(head+lateral*20,head+lateral*20-Vector3.up*8,.3f,.3f,.3f,.3f,0x534955,4);
                }else b.Limb(foot+lateral*8,foot+lateral*8+Vector3.up*(height+5),3,1.8f,3,1.8f,0x6c5663,6);
            }
        }
        mesh=b.Finish(desert?"Outlying rock towers":"Port cranes and stacks");
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        if(!pigment)pigment=new Material(Resources.Load<Shader>("ActorPaint"));
        var r=gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=pigment;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
}

