using System;
using UnityEngine;

static class SilentPlaytest {
    internal static readonly bool Requested=Array.IndexOf(Environment.GetCommandLineArgs(),"-deadlane-silent")>=0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SetListener(){
        if(!Requested)return;
        AudioListener.volume=0f;
        AudioListener.pause=true;
        Debug.Log("DEADLANE SILENT START");
    }
#if AFTERSHIFT_TEST
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckSilentScene(){
        if(!Requested)return;
        var sources=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        if(sources.Length!=0)throw new InvalidOperationException("Silent visual test created an audio source");
        Debug.Log("DEADLANE SILENT SOURCES 0");
    }
#endif
}
