using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class DiscDisplay : MonoBehaviour {
    const int Lines=240;
    Material display;
    void Awake(){display=new Material(Resources.Load<Shader>("DiscDisplay"));}
    void OnRenderImage(RenderTexture scene,RenderTexture output){
        int rows=Mathf.Min(Lines,scene.height);
        int columns=Mathf.Max(1,Mathf.RoundToInt(scene.width*rows/(float)scene.height));
        display.SetVector("_DiscSize",new Vector4(columns,rows,0,0));
        Graphics.Blit(scene,output,display);
    }
    void OnDestroy(){if(display)Destroy(display);}
}

