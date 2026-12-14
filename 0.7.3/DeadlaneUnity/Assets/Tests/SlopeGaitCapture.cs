#if AFTERSHIFT_TEST
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// Take all four production meshes through the same 31% grade and a complete turn. The points
// sampled below are the bottom vertices of both authored octagonal outsole sections.
static class SlopeGaitCapture {
    public static void Replay(DeadlaneRun run){
        string directory=Environment.GetEnvironmentVariable("DEADLANE_REPLAY_DIR");
        if(string.IsNullOrEmpty(directory))throw new InvalidOperationException("Set DEADLANE_REPLAY_DIR");
        Directory.CreateDirectory(directory);
        run.SelectStage(false);
        var world=run.World;var ground=world.District;var camera=world.Eye;
        var target=RenderTexture.GetTemporary(800,450,24);
        var display=camera.GetComponent<DiscDisplay>();var active=RenderTexture.active;
        var pixels=new Texture2D(800,450,TextureFormat.RGB24,false);
        try{

            using(var csv=new StreamWriter(Path.Combine(directory,"footprints.csv"))){
                csv.WriteLine("kind,frame,side,planted,corner,x,y,z,surface");
                for(int kind=0;kind<4;kind++){
                    float size=kind==3?7.2f:kind==2?3.15f:2.25f;
                    var rig=new FacetedActor(world.transform,"Sole test");rig.Creature(kind,size);
                    var gait=new InfectedGait(kind,size);
                    var render=rig.Root.GetComponent<MeshRenderer>();var property=new MaterialPropertyBlock();
                    float phase=.07f;Vector3 previous=Vector3.zero;
                    for(int i=0;i<=96;i++){
                        float t=i*Mathf.PI/48f;
                        var pos=new Vector3(Mathf.Sin(t)*2.45f,0,14f-Mathf.Cos(t)*3.6f);
                        pos.y=ground.Support(pos,9,9);
                        Vector3 forward=new Vector3(2.45f*Mathf.Cos(t),0,3.6f*Mathf.Sin(t));
                        if(i>0)phase+=gait.Advance(Vector3.Distance(previous,pos));
                        previous=pos;rig.Root.SetPositionAndRotation(pos,Quaternion.LookRotation(forward));
                        gait.Pose(rig.Root,ground,phase);rig.Walk(gait,0);render.GetPropertyBlock(property);
                        for(int s=-1;s<=1;s+=2){
                            var foot=s<0?gait.left:gait.right;
                            Vector4 ankle=property.GetVector(s<0?"_LeftFoot":"_RightFoot");
                            Quaternion rot=Quaternion.AngleAxis(ankle.w*Mathf.Rad2Deg,Vector3.right);
                            if(render.sharedMaterial.HasProperty("_LeftSole")){
                                Vector4 q=property.GetVector(s<0?"_LeftSole":"_RightSole");
                                rot=new Quaternion(q.x,q.y,q.z,q.w);
                            }
                            float leg=kind>=2?.095f:.063f;
                            for(int n=0;n<16;n++){
                                bool toe=n>=8;
                                float theta=(n%8+.5f)*Mathf.PI/4;
                                float x=Mathf.Cos(theta)*leg*(toe?.825f:.86f);
                                float z=(toe?.071f:.024f)+Mathf.Sin(theta)*(toe?(kind>=2?.080f:.047f):(kind>=2?.0955f:.0745f));
                                var vertex=rig.Root.TransformPoint((Vector3)ankle+rot*new Vector3(x,-.068f,z));
                                float surface=ground.Support(vertex,9,9);
                                csv.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5:F6},{6:F6},{7:F6},{8:F6}",kind,i,s,foot.planted?1:0,n,vertex.x,vertex.y,vertex.z,surface));
                            }
                        }
                        if(i%12==0){
                            var focus=pos+Vector3.up*(size*.45f);
                            camera.fieldOfView=34;camera.transform.position=focus+new Vector3(1.54f,.36f,-1.35f)*size;
                            camera.transform.LookAt(focus);display.Capture(target);RenderTexture.active=target;
                            pixels.ReadPixels(new Rect(0,0,800,450),0,0);pixels.Apply();
                            File.WriteAllBytes(Path.Combine(directory,$"turn-{kind}-{i:D3}.jpg"),pixels.EncodeToJPG(94));
                        }
                    }
                    rig.Root.gameObject.SetActive(false);UnityEngine.Object.Destroy(rig.Root.gameObject);
                }
            }
        }finally{
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(pixels);
        }
    }
}
#endif
