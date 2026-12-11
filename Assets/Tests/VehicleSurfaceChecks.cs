#if AFTERSHIFT_TEST
using System;
using UnityEngine;

internal static class VehicleSurfaceChecks {
    const int Width=320,Height=180,Samples=4,IsolationLayer=31;
    static readonly Color Background=new Color(1,0,1,1);

    static Color32[] Read(Camera eye,int scale){
        int w=Width*scale,h=Height*scale;
        var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var active=RenderTexture.active;var previous=eye.targetTexture;
        var copy=new Texture2D(w,h,TextureFormat.RGBA32,false);
        try{
            eye.targetTexture=target;eye.Render();RenderTexture.active=target;
            copy.ReadPixels(new Rect(0,0,w,h),0,0);copy.Apply();return copy.GetPixels32();
        }finally{
            eye.targetTexture=previous;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(copy);
        }
    }
    static bool Interior(Color32 c)=>c.g>3||c.r<249||c.b<249;
    static Vector3 Rgb(Color32 c)=>new Vector3(c.r,c.g,c.b);
    static float Abs(Vector3 v)=>Mathf.Abs(v.x)+Mathf.Abs(v.y)+Mathf.Abs(v.z);

    static Color32[] ReadPaint(Texture source){
        var target=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32);
        var active=RenderTexture.active;var copy=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
        try{
            Graphics.Blit(source,target);RenderTexture.active=target;
            copy.ReadPixels(new Rect(0,0,source.width,source.height),0,0);copy.Apply();return copy.GetPixels32();
        }finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(copy);}
    }

    // Inspect the roof surface in the rendered scene, so a missing texture cannot
    // appear to pass the sampling test merely because a flat black surface is stable.
    static void RoofColours(Camera eye,Transform body,Color32[] frame,ref int orange,ref int enamel){
        for(int row=0;row<6;row++)for(int col=0;col<12;col++){
            var p=new Vector3(Mathf.Lerp(-.65f,.65f,(col+.5f)/12),
                1.535f,Mathf.Lerp(-.70f,.29f,(row+.5f)/6));
            var at=eye.WorldToViewportPoint(body.TransformPoint(p));
            int x=Mathf.Clamp((int)(at.x*Width),0,Width-1),y=Mathf.Clamp((int)(at.y*Height),0,Height-1);
            var c=frame[y*Width+x];
            if(c.r>105&&c.r>c.g*1.23f&&c.g>c.b*1.18f)orange++;
            if(c.b>37&&c.b>c.r*1.10f)enamel++;
        }
    }

    sealed class Record {
        public double legacy,current,legacyMotion,currentMotion;
        public int count,motions;
        readonly Vector3[] previousOld=new Vector3[Width*Height],previousNew=new Vector3[Width*Height];
        readonly bool[] previousValid=new bool[Width*Height];
        public void Add(Color32[] original,Color32[] filtered,Color32[] reference){
            for(int i=0;i<filtered.Length;i++){
                bool valid=Interior(original[i])&&Interior(filtered[i]);var mean=Vector3.zero;
                if(valid){
                    int corner=i%Width*Samples+i/Width*Samples*Width*Samples;
                    for(int y=0;y<Samples;y++)for(int x=0;x<Samples;x++){
                        var sample=reference[corner+y*Width*Samples+x];
                        valid&=Interior(sample);mean+=Rgb(sample);
                    }
                }
                if(valid){
                    mean/=Samples*Samples;
                    var oldError=Rgb(original[i])-mean;var newError=Rgb(filtered[i])-mean;
                    legacy+=Abs(oldError);current+=Abs(newError);count++;
                    if(previousValid[i]){
                        legacyMotion+=Abs(oldError-previousOld[i]);currentMotion+=Abs(newError-previousNew[i]);motions++;
                    }
                    previousOld[i]=oldError;previousNew[i]=newError;
                }
                previousValid[i]=valid;
            }
        }
    }

    // Both materials see the same mesh, wheels, light and eye at each pose. A four-by-four
    // subpixel reference distinguishes real movement from changes in pixel coverage or pigment.
    public static void Replay(DeadlaneRun run){
        var world=run.World;var motor=run.Motor;
        var cameraObject=new GameObject("Vehicle surface measurement");
        var eye=cameraObject.AddComponent<Camera>();
        eye.enabled=false;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Background;
        eye.cullingMask=1<<IsolationLayer;eye.allowHDR=false;eye.allowMSAA=false;eye.nearClipPlane=.1f;eye.farClipPlane=70;
        eye.fieldOfView=56;eye.aspect=(float)Width/Height;
        var renderer=world.Coachwork.GetComponent<MeshRenderer>();
        var production=renderer.sharedMaterial;
        var legacy=new Material(production){mainTexture=Resources.Load<Texture2D>("ActorLivery")};
        legacy.DisableKeyword("VEHICLE_SURFACE");
        int layer=renderer.gameObject.layer;var kindBefore=motor.Kind;bool external=motor.ExternalInput;
        try{
            if(legacy.mainTexture!=production.mainTexture||!production.IsKeywordEnabled("VEHICLE_SURFACE"))
                throw new InvalidOperationException("Vehicle surface must sample the original painted atlas");
            var sourcePaint=ReadPaint(production.mainTexture);int warm=0,cool=0;
            foreach(var c in sourcePaint){
                if(c.r>120&&c.r>1.3f*c.g&&c.g>1.3f*c.b)warm++;
                if(c.b>45&&c.b>1.15f*c.r)cool++;
            }
            if(warm<500||cool<500)throw new InvalidOperationException("Original vehicle atlas is blank or missing paint colours");
            foreach(VehicleKind kind in Enum.GetValues(typeof(VehicleKind))){
                motor.SetVehicle(kind);motor.ExternalInput=true;
                motor.Respawn(new Vector3(0,0,-9),Quaternion.identity);world.ResetWorld();
                for(int i=0;i<120;i++){motor.Tick(.01f,.8f,0,false,false);world.Collide(motor);world.Follow(motor,run.Build,.01f);}
                var measure=new Record();int orange=0,enamel=0;
                for(int step=0;step<5;step++){
                    for(int i=0;i<6;i++){motor.Tick(.01f,.8f,.5f,false,false);world.Collide(motor);world.Follow(motor,run.Build,.01f);}
                    var centre=motor.transform.position+Vector3.up*.78f;
                    var offset=Quaternion.Euler(0,38+step*1.5f,0)*new Vector3(0,6,-8);
                    var rotation=Quaternion.LookRotation(-offset,Vector3.up);
                    world.Eye.transform.SetPositionAndRotation(centre+offset,rotation);world.Eye.fieldOfView=eye.fieldOfView;
                    eye.transform.SetPositionAndRotation(centre+offset,rotation);
                    if(step%2==0)RunChecks.Capture(run,"vehicle-motion-"+kind+"-"+step/2);
                    renderer.gameObject.layer=IsolationLayer;
                    renderer.sharedMaterial=legacy;var old=Read(eye,1);
                    renderer.sharedMaterial=production;var filtered=Read(eye,1);
                    if(kind==VehicleKind.Sedan)RoofColours(eye,renderer.transform,filtered,ref orange,ref enamel);
                    var reference=Read(eye,Samples);measure.Add(old,filtered,reference);
                    renderer.gameObject.layer=layer;
                }
                if(kind==VehicleKind.Sedan){
                    Debug.Log($"AFTERSHIFT VEHICLE PAINT source-warm={warm} source-cool={cool} orange-roof={orange}/360 blue-enamel={enamel}/360");
                    if(orange<12||enamel<24)throw new InvalidOperationException("Sedan roof lost its orange stripes or blue enamel");
                }
                Debug.Log($"AFTERSHIFT VEHICLE FILTER {kind} interior={measure.count} samples={measure.motions} referenceMAE={measure.legacy/(3*measure.count):F2}->{measure.current/(3*measure.count):F2} temporalMAE={measure.legacyMotion/(3*measure.motions):F2}->{measure.currentMotion/(3*measure.motions):F2}");
                if(measure.count<350||measure.motions<170||measure.current>=measure.legacy||measure.currentMotion>=measure.legacyMotion)
                    throw new InvalidOperationException("Vehicle surface filtering did not reduce spatial and motion error on "+kind);
            }
        }finally{
            renderer.gameObject.layer=layer;renderer.sharedMaterial=production;
            motor.SetVehicle(kindBefore);motor.ExternalInput=external;
            motor.Respawn(Vector3.zero,Quaternion.identity);world.ResetWorld();world.Follow(motor,run.Build,1);
            UnityEngine.Object.Destroy(legacy);UnityEngine.Object.Destroy(cameraObject);
        }
    }
}
#endif
