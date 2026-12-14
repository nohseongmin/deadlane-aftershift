using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PixelImport : AssetPostprocessor {
    public override uint GetVersion()=>8;

    void OnPreprocessTexture() {
        if(!assetPath.StartsWith("Assets/Resources/Art/",StringComparison.Ordinal))return;
        string id=Path.GetFileNameWithoutExtension(assetPath);
        bool repeats=id=="portAsphalt"||id=="block"||id=="deck"||id=="girder"||id=="pier"||id=="roof"||id=="rampSurface"||
            id=="desertSand"||id=="desertStone"||id=="desertRamp"||id=="desertTrail";
        bool isSurface=repeats||id=="garage"||id=="brick"||id=="plant"||id=="basinPigments"||id=="streetHardware"||
            id=="portMotor"||id=="portDiner"||id=="portMail"||id=="portVolt"||id=="portServiceSteel"||id=="portServiceBrick";
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.textureCompression=TextureImporterCompression.Uncompressed;
        t.npotScale=TextureImporterNPOTScale.None;
        // Native sprite PNGs carry the palette, silhouette and individual pixel accents.
        t.maxTextureSize=2048;
        t.alphaIsTransparency=true;
        t.wrapMode=repeats?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        t.mipmapEnabled=isSurface;
        t.mipmapFilter=TextureImporterMipFilter.BoxFilter;
        t.filterMode=FilterMode.Point;
        t.anisoLevel=0;
    }
}
public static class ReleaseBuild {
    const string ScenePath="Assets/Scenes/Aftershift.unity";
    [MenuItem("Deadlane/Build Windows player")]
    public static void Windows(){Build(false);}
    public static void TestPlayer(){Build(true);}
    static void Build(bool test){
        Directory.CreateDirectory("Assets/Scenes");
        if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Aftershift").AddComponent<DeadlaneRun>();
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Failed to save the launch scene");
        }
        PlayerSettings.productName="DEADLANE Aftershift";PlayerSettings.companyName="Deadlane";
        PlayerSettings.bundleVersion="0.7.1";PlayerSettings.colorSpace=ColorSpace.Gamma;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;PlayerSettings.usePlayerLog=true;
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        string root=Directory.GetParent(Application.dataPath).Parent.FullName;
        string output=Environment.GetEnvironmentVariable("DEADLANE_PLAYER_DIR");
        if(string.IsNullOrWhiteSpace(output))output=Path.Combine(root,"Deadlane-07-Windows");
        Directory.CreateDirectory(output);
        if(test&&string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DEADLANE_PLAYER_DIR")))throw new InvalidOperationException("Specify an isolated DEADLANE_PLAYER_DIR for test builds.");
        var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        var disableAudio=settings.FindProperty("m_DisableAudio");
        bool previous=disableAudio.boolValue;
        bool silentTest=test&&Array.IndexOf(Environment.GetCommandLineArgs(),"-deadlane-silent")>=0;
        try{
            if(silentTest){
                disableAudio.boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
                Debug.Log("DEADLANE TEST AUDIO DEVICE DISABLED");
            }
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=Path.Combine(output,"Deadlane.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,extraScriptingDefines=test?new[]{"AFTERSHIFT_TEST"}:new string[0]});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed: "+report.summary.result);
            if(!test)File.WriteAllText(Path.Combine(output,"Play-Silent.cmd"),
                "@echo off\r\nstart \"\" \"%~dp0Deadlane.exe\" -noaudio -deadlane-silent\r\n");
            Debug.Log("DEADLANE_RELEASE_VERIFIED "+report.summary.totalSize);
        }finally{
            if(silentTest){
                settings.Update();disableAudio.boolValue=previous;settings.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
            }
        }
    }
}

