using System;
using System.Collections.Generic;
using UnityEngine;

public static class DiscScenery {
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Material paint,glow;
    public static Transform Place(string key,Vector3 at,float size,Transform parent,float yaw=0f){
        if(!meshes.TryGetValue(key,out var mesh)){
            var model=Resources.Load<GameObject>("DiscModels/"+key);
            if(!model)throw new InvalidOperationException("Missing game model "+key);
            mesh=model.GetComponentInChildren<MeshFilter>().sharedMesh;meshes.Add(key,mesh);
        }
        if(!paint){
            paint=new Material(Resources.Load<Shader>("DiscProp")){mainTexture=Resources.Load<Texture2D>("Art/discPigments")};
            glow=new Material(paint);glow.SetFloat("_Glow",1);
        }
        var piece=new GameObject(key).transform;piece.SetParent(parent,false);
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=piece.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=key.StartsWith("fx",StringComparison.Ordinal)||key=="beacon"?glow:paint;
        var bounds=mesh.bounds;float factor=size/Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        piece.localScale=Vector3.one*factor;piece.rotation=Quaternion.Euler(0,yaw,0);
        piece.position=at-Vector3.up*(bounds.min.y*factor);
        return piece;
    }
}

