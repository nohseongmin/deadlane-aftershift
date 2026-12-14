using UnityEngine;

// An eight-sided, vertex-coloured contact patch. The transparent edge stays on the same road deck.
public sealed class TireShadow {
    static readonly Vector2[] Outline={new Vector2(-.7f,-1),new Vector2(.7f,-1),new Vector2(1,-.64f),
        new Vector2(1,.64f),new Vector2(.7f,1),new Vector2(-.7f,1),new Vector2(-1,.64f),new Vector2(-1,-.64f)};
    static Material ink;
    readonly Mesh mesh;
    readonly MeshRenderer renderer;
    readonly Vector3[] vertices=new Vector3[17];
    readonly Color32[] colours=new Color32[17];
    int lastAlpha=-1;
    public TireShadow(Transform parent){
        var node=new GameObject("Contact patch");node.transform.SetParent(parent,false);
        mesh=new Mesh{name="Projected tyre shade"};mesh.MarkDynamic();
        int[] indices=new int[72];int k=0;
        for(int i=0;i<8;i++){
            int a=1+i,b=1+(i+1)%8,c=a+8,d=b+8;
            indices[k++]=0;indices[k++]=a;indices[k++]=b;
            indices[k++]=a;indices[k++]=c;indices[k++]=b;
            indices[k++]=b;indices[k++]=c;indices[k++]=d;
        }
        mesh.vertices=vertices;mesh.triangles=indices;node.AddComponent<MeshFilter>().sharedMesh=mesh;
        if(!ink)ink=new Material(Resources.Load<Shader>("TireShadow"));
        renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=ink;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Show(bool value){renderer.enabled=value;}
    public void Draw(Vector3 p,Vector3 forward,Vector3 normal,Vector2 halfSize,byte alpha){
        Vector3 along=Vector3.ProjectOnPlane(forward,normal).normalized*halfSize.y;
        Vector3 side=Vector3.Cross(normal,along.normalized)*halfSize.x;
        vertices[0]=p+normal*.018f;
        for(int i=0;i<8;i++){
            var edge=side*Outline[i].x+along*Outline[i].y;
            vertices[1+i]=vertices[0]+edge*.72f;vertices[9+i]=vertices[0]+edge;
        }
        mesh.vertices=vertices;mesh.RecalculateBounds();
        if(lastAlpha==alpha)return;
        lastAlpha=alpha;
        for(int i=0;i<17;i++)colours[i]=new Color32(32,21,25,i<9?alpha:(byte)0);
        mesh.colors32=colours;
    }
    public void Dispose(){Object.Destroy(mesh);}
}

