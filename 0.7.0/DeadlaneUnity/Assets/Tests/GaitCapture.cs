#if AFTERSHIFT_TEST
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// The same harness can be compiled against the 0.5.0 rig or its replacement.
// A fixed world camera makes a slipping sole visible against the road markings.
static class GaitCapture {
    public static void Replay(DeadlaneRun run){
        string directory=Environment.GetEnvironmentVariable("DEADLANE_REPLAY_DIR");
        if(string.IsNullOrEmpty(directory))throw new InvalidOperationException("Set DEADLANE_REPLAY_DIR for the contact replay");
        Directory.CreateDirectory(directory);
        run.SelectStage(false);run.StartRun(917);
        var car=run.Motor;car.ExternalInput=true;
        car.Respawn(Vector3.zero,Quaternion.Euler(0,180,0));
        var eye=run.World.Eye;var worker=GameObject.Find("walker 001").GetComponent<MeshRenderer>();
        bool anchored=worker.sharedMaterial.HasProperty("_LeftFoot");
        var property=new MaterialPropertyBlock();
        const int width=800,height=450,frames=72;
        var target=RenderTexture.GetTemporary(width,height,24);
        var previous=RenderTexture.active;var display=eye.GetComponent<DiscDisplay>();
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try{

            using(var csv=new StreamWriter(Path.Combine(directory,"feet.csv"))){
                csv.WriteLine("frame,time,side,ground,x,y,z,rootX,rootY,rootZ,screenX,screenY");
                for(int i=0;i<frames;i++){
                    for(int j=0;j<3;j++){car.Tick(1f/90,.42f,0,false,false);run.Step(1f/90);}
                    eye.fieldOfView=43;eye.transform.position=new Vector3(7.8f,2.60f,7.3f);
                    eye.transform.LookAt(new Vector3(-.55f,1.05f,6.5f));
                    display.Capture(target);RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(directory,"chase-"+i.ToString("D3")+".jpg"),image.EncodeToJPG(94));
                    worker.GetPropertyBlock(property);
                    float oldPhase=property.GetVector("_Pose").x;
                    for(int s=-1;s<=1;s+=2){
                        Vector3 sole;bool planted;
                        if(anchored){
                            Vector4 ankle=property.GetVector(s<0?"_LeftFoot":"_RightFoot");
                            var rotation=Quaternion.AngleAxis(ankle.w*Mathf.Rad2Deg,Vector3.right);
                            if(worker.sharedMaterial.HasProperty("_LeftSole")){
                                Vector4 q=property.GetVector(s<0?"_LeftSole":"_RightSole");
                                rotation=new Quaternion(q.x,q.y,q.z,q.w);
                            }
                            sole=(Vector3)ankle+rotation*Vector3.down*.068f;
                            planted=Mathf.Abs(ankle.w)<.00001f;
                        }else{
                            var hip=new Vector3(s*.079f,.45f,0);
                            var rest=new Vector3(s*.102f,0,-.006f);
                            sole=hip+Quaternion.AngleAxis(.61f*Mathf.Sin(oldPhase)*s*Mathf.Rad2Deg,Vector3.right)*(rest-hip);
                            planted=sole.y<.014f;
                        }
                        var world=worker.transform.TransformPoint(sole);
                        var screen=eye.WorldToViewportPoint(world);var root=worker.transform.position;
                        csv.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1:F4},{2},{3},{4:F5},{5:F5},{6:F5},{7:F5},{8:F5},{9:F5},{10:F1},{11:F1}",
                            i,(i+1)/30f,s,planted?1:0,world.x,world.y,world.z,root.x,root.y,root.z,screen.x*width,(1-screen.y)*height));
                    }
                }
            }
        }finally{
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);
        }
    }
}
#endif
