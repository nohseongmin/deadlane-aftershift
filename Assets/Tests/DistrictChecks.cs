#if AFTERSHIFT_TEST
using System;
using UnityEngine;

internal static class DistrictChecks {
    static void Require(bool condition,string message){
        if(!condition)throw new InvalidOperationException(message);
    }

    static Color32[] Backdrop(Yard world){
        const int width=854,height=480,stripHeight=150;
        var target=RenderTexture.GetTemporary(width,height,24);
        var previous=RenderTexture.active;
        var sample=new Texture2D(width,stripHeight,TextureFormat.RGBA32,false);
        try {
            world.Eye.GetComponent<DiscDisplay>().Capture(target);
            RenderTexture.active=target;
            sample.ReadPixels(new Rect(0,height-stripHeight,width,stripHeight),0,0);
            sample.Apply();return sample.GetPixels32();
        }finally{
            RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(sample);
        }
    }

    static void OuterDistricts(Yard world,bool desert){
        Require(Yard.HalfWidth==310&&world.Machines.Count==49,"District area or station coverage changed");
        var geometry=world.District;
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
            var p=new Vector3(x*216+6,0,z*216+8);p.y=geometry.GroundHeight(p);
            Require((world.NearestMachine(p)-p).sqrMagnitude<.01f,"Missing outer exchange "+p);
            bool accessible=false;
            for(int side=0;side<4&&!accessible;side++){
                Vector3 approach=p+Quaternion.Euler(0,90*side,0)*Vector3.forward*2.8f;
                approach.y=geometry.GroundHeight(approach);
                accessible=Mathf.Abs(geometry.Support(approach,approach.y,approach.y)-approach.y)<.02f
                    &&(world.ApplyObstacleClearance(approach,.94f)-approach).sqrMagnitude<.01f;
            }
            Require(accessible,"No clear vehicle approach at station "+p);
            Require(world.Repairs.Exists(q=>q.x*x>155&&q.z*z>155),"No outer repair in quadrant "+x+","+z);
            if(!desert){
                Vector3 deck=new Vector3(x*216,7.8f,z*180);
                Require(Mathf.Abs(geometry.Support(deck,8,8)-7.8f)<.02f,"Missing outer grade separation "+deck);
            }
        }
    }

    // Leaves the game at the Badlands title with the original selected vehicle.
    public static void Replay(DeadlaneRun run){
        run.ShowTitle();
        run.SelectStage(false);OuterDistricts(run.World,false);
        var eye=run.World.Eye;eye.fieldOfView=55;
        Vector3 face=new Vector3(17.3f,2.65f,12.5f);
        foreach(bool near in new[]{false,true}){
            var from=near?new Vector3(12f,2.4f,6.8f):new Vector3(6.5f,2.8f,2.75f);
            eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(face-from,Vector3.up));
            RunChecks.Capture(run,near?"port-facade-near":"port-facade-far");
        }
        run.SelectStage(true);OuterDistricts(run.World,true);
        var world=run.World;
        foreach(Vector3 outer in new[]{new Vector3(-208,0,-178),new Vector3(187,0,-214),
                     new Vector3(-249,0,166),new Vector3(201,0,209)}){
            Require(world.District.SpawnHeight(outer,100)>world.District.GroundHeight(outer)+2,"Missing outer desert launch "+outer);
        }
        world.Showroom(run.Motor,0);var first=Backdrop(world);
        var initial=world.Eye.transform.localToWorldMatrix;
        RunChecks.Capture(run,"garage-settled-a");
        world.Showroom(run.Motor,17);var second=Backdrop(world);
        RunChecks.Capture(run,"garage-settled-b");
        Require(initial==world.Eye.transform.localToWorldMatrix,"Parked garage camera drift");
        int changed=0,detail=0;
        for(int i=0;i<first.Length;i++){
            if(!first[i].Equals(second[i]))changed++;
            if(first[i].r!=first[0].r||first[i].g!=first[0].g)detail++;
        }
        Require(detail>widthThreshold&&changed==0,"Garage backdrop temporal mismatch: "+changed+" changed, "+detail+" visible");
        Debug.Log("AFTERSHIFT DISTRICTS bounds=620x620m stations=49/stage outer-quadrants=8 garage-changed-pixels="+changed);
    }
    const int widthThreshold=854;
}
#endif
