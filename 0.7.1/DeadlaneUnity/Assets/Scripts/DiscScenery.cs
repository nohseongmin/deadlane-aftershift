using System;
using System.Collections.Generic;
using UnityEngine;

public static class DiscScenery {
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Material paint,glow,dustPaint,desertPaint,streetPaint,tradePaint;
    public static Transform Place(string key,Vector3 at,float size,Transform parent,float yaw=0f){
        bool isDust=key=="sandDust"||key=="roadDust";
        if(!meshes.TryGetValue(key,out var mesh)){
            if(isDust){
                bool sand=key=="sandDust";
                var b=new FacetBuilder();
                b.Limb(new Vector3(-.22f,0,0),new Vector3(-.18f,.19f,0),.36f,.19f,.26f,.16f,sand?0xb58860u:0x706a69u,5);
                b.Limb(new Vector3(.12f,.02f,.13f),new Vector3(.16f,.26f,.08f),.27f,.13f,.23f,.12f,sand?0xc69a74u:0x837d79u,5);
                b.Limb(new Vector3(.39f,.01f,-.11f),new Vector3(.40f,.13f,-.09f),.20f,.09f,.17f,.075f,sand?0xae835du:0x646061u,5);
                mesh=b.Finish(key);
            }else{
                var model=Resources.Load<GameObject>("DiscModels/"+key);
                if(!model)throw new InvalidOperationException("Missing game model "+key);
                mesh=model.GetComponentInChildren<MeshFilter>().sharedMesh;
            }
            meshes.Add(key,mesh);
        }
        if(!paint){
            paint=new Material(Resources.Load<Shader>("DiscProp")){mainTexture=Resources.Load<Texture2D>("Art/discPigments")};
            glow=new Material(paint);glow.SetFloat("_Glow",1);
            desertPaint=new Material(paint){mainTexture=Resources.Load<Texture2D>("Art/basinPigments")};
            streetPaint=new Material(paint){mainTexture=Resources.Load<Texture2D>("Art/streetHardware")};
            tradePaint=new Material(paint){mainTexture=Resources.Load<Texture2D>("Art/tradeEnamel")};
        }
        var piece=new GameObject(key).transform;piece.SetParent(parent,false);
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=piece.gameObject.AddComponent<MeshRenderer>();
        if(isDust&&!dustPaint)dustPaint=new Material(Resources.Load<Shader>("ActorPaint"));
        bool paintedDesert=key.StartsWith("desert",StringComparison.Ordinal)&&key!="desertSkull";
        bool paintedStreet=key=="portSignal"||key=="portBarricade";
        renderer.sharedMaterial=isDust?dustPaint:key=="machine"?tradePaint:paintedDesert?desertPaint:paintedStreet?streetPaint:
            key.StartsWith("fx",StringComparison.Ordinal)||key=="beacon"?glow:paint;
        var bounds=mesh.bounds;float factor=size/Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        piece.localScale=Vector3.one*factor;piece.rotation=Quaternion.Euler(0,yaw,0);
        piece.position=at-Vector3.up*(bounds.min.y*factor);
        return piece;
    }
}

