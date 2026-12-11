using System;
using UnityEngine;

static class SilentPlaytest {
#if AFTERSHIFT_TEST
    internal static readonly bool MusicProbe=Array.IndexOf(Environment.GetCommandLineArgs(),"-measure-muted-score")>=0;
#endif
    internal static readonly bool Requested=Array.IndexOf(Environment.GetCommandLineArgs(),"-deadlane-silent")>=0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SetListener(){
#if AFTERSHIFT_TEST
        if(MusicProbe){AudioListener.volume=0;Debug.Log("DEADLANE SCORE PROBE MASTER MUTED");}
#endif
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
