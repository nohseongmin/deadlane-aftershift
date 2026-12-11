using UnityEngine;

// Every visible rectangle, including glyphs, goes into the native framebuffer before presentation.
public static class PitCanvas
{
    static readonly Rect Full=new Rect(0,0,1,1);
    static Material surface;
    static Texture batch;
    public static bool Painting {get;private set;}

    public static void Begin(float width,float height){
        if(!surface)surface=new Material(Resources.Load<Shader>("PitOverlay"));
        GL.PushMatrix();GL.LoadPixelMatrix(0,width,height,0);
        Painting=true;
    }

    public static void End(){
        if(batch){GL.End();batch=null;}
        Painting=false;GL.PopMatrix();
    }

    public static void Dispose(){
        if(surface){Object.Destroy(surface);surface=null;}
    }

    public static void Draw(Rect bounds,Texture image,Color tint)=>Draw(bounds,image,tint,Full);

    public static void Draw(Rect bounds,Texture image,Color tint,Rect uv){
        if(!Painting)return;
        if(batch!=image){
            if(batch)GL.End();
            surface.mainTexture=image;surface.SetPass(0);
            GL.Begin(GL.QUADS);batch=image;
        }
        GL.Color(tint);
        GL.TexCoord2(uv.xMin,uv.yMax);GL.Vertex3(bounds.xMin,bounds.yMin,0);
        GL.TexCoord2(uv.xMax,uv.yMax);GL.Vertex3(bounds.xMax,bounds.yMin,0);
        GL.TexCoord2(uv.xMax,uv.yMin);GL.Vertex3(bounds.xMax,bounds.yMax,0);
        GL.TexCoord2(uv.xMin,uv.yMin);GL.Vertex3(bounds.xMin,bounds.yMax,0);
    }
}
