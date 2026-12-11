using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class DiscDisplay : MonoBehaviour {
    const int TargetLines=240;
    Camera world,output;
    RenderTexture raster,instruments;
    Material display;
    CommandBuffer copy;
    DashUI dashboard;
    bool showDashboard=true;
    public static int PixelScale(int width,int height){
        int nearest=Mathf.FloorToInt((float)height/TargetLines+.5f);
        return Mathf.Max(1,Mathf.Min(nearest,Mathf.Min(width/320,height/216)));
    }
    void Awake(){
        world=GetComponent<Camera>();world.tag="Untagged";
        world.allowHDR=false;world.allowMSAA=false;
        display=new Material(Resources.Load<Shader>("DiscDisplay"));
        var node=new GameObject("Raster output");node.transform.SetParent(transform,false);
        output=node.AddComponent<Camera>();output.tag="MainCamera";
        output.depth=world.depth+1;output.cullingMask=0;output.clearFlags=CameraClearFlags.SolidColor;
        output.backgroundColor=Color.black;output.allowHDR=false;output.allowMSAA=false;output.useOcclusionCulling=false;
        copy=new CommandBuffer{name="Present native raster at integer scale"};
        output.AddCommandBuffer(CameraEvent.AfterEverything,copy);
        Resize(Screen.width,Screen.height);
    }
    void Update(){Resize(Screen.width,Screen.height);}
    void OnPostRender(){
        if(!dashboard)dashboard=GetComponentInParent<DashUI>();
        if(!showDashboard||!dashboard||!dashboard.Host){display.SetFloat("_HasUI",0);return;}
        var size=dashboard.LayoutSize(raster.width,raster.height);
        if(!instruments||instruments.width!=size.x||instruments.height!=size.y){
            if(instruments){instruments.Release();Destroy(instruments);}
            instruments=new RenderTexture(size.x,size.y,0,RenderTextureFormat.ARGB32){
                name="Bitmap instruments",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            instruments.Create();
            display.SetTexture("_UI",instruments);
        }
        // Keep one texel per original glyph pixel, even when the world uses a coarser grid.
        var prior=RenderTexture.active;RenderTexture.active=instruments;
        try{GL.Clear(false,true,Color.clear);dashboard.RenderNative(instruments);}
        finally{RenderTexture.active=prior;}
        display.SetFloat("_HasUI",1);
    }
    void Resize(int width,int height){
        int scale=PixelScale(width,height);
        int cols=Mathf.Max(1,width/scale),rows=Mathf.Max(1,height/scale);
        display.SetVector("_OutputSize",new Vector4(width,height,scale,0));
        if(raster&&raster.width==cols&&raster.height==rows)return;
        copy.Clear();
        if(raster){world.targetTexture=null;raster.Release();Destroy(raster);}
        raster=new RenderTexture(cols,rows,24,RenderTextureFormat.ARGB32){
            name="Native console framebuffer",antiAliasing=1,useMipMap=false,
            filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        raster.Create();world.targetTexture=raster;
        copy.Blit(raster,BuiltinRenderTextureType.CameraTarget,display);
    }
#if AFTERSHIFT_TEST
    internal void Capture(RenderTexture target,bool includeDashboard=false){
        RenderTexture previous=output.targetTexture;
        try{
            showDashboard=includeDashboard;
            Resize(target.width,target.height);
            output.targetTexture=target;
            world.Render();output.Render();
        }finally{
            showDashboard=true;
            output.targetTexture=previous;
            Resize(Screen.width,Screen.height);
        }
    }
#endif
    void OnDestroy(){
        if(output&&copy!=null)output.RemoveCommandBuffer(CameraEvent.AfterEverything,copy);
        if(copy!=null)copy.Release();
        if(world)world.targetTexture=null;
        if(raster){raster.Release();Destroy(raster);}
        if(instruments){instruments.Release();Destroy(instruments);}
        if(display)Destroy(display);
    }
}

