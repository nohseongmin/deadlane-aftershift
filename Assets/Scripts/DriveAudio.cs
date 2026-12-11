using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DriveAudio : MonoBehaviour
{
    private static readonly int[] RpmBands = { 600, 1000, 1500, 2000, 2500, 3000, 3500, 4000, 4500, 5000, 5500, 6000 };
    private const float WindReferenceKmh = 210f;
    private const float PickupGap = .09f;
    private const float ImpactGap = .14f;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
    private readonly int[] engine = new int[RpmBands.Length];
    private SpuEffects effects;
    private int wind,skid,jet,street;
    private AudioSource titleScore;
    private readonly AudioSource[] score = new AudioSource[2];
    private const float MusicLevel = .46f, FinaleLevel = .50f, TitleLevel = .40f, MusicFadeSeconds = 1.8f;
    private static readonly string[] DesertScore = { "badlands", "overdrive", "music" };
    private static readonly string[] CityScore = { "music", "overdrive", "badlands" };
    private string[] playlist;
    private int currentDeck, trackIndex;
    private bool bossMusic, deckStarted;
    private DriveMotor motor;
    private DeadlaneRun host;
    private bool drivePaused, scorePaused, lastBoost, lastShift, bootPlayed, wasTitle;
    private string lastPhase;
    private int gunVariant, pickupVariant, ramVariant;
    private float nextPickup, nextImpact, nextRam;

    private void Awake()
    {
        if(SilentPlaytest.Requested){enabled=false;return;}
        host = GetComponent<DeadlaneRun>();
        foreach (var clip in Resources.LoadAll<AudioClip>("Sfx"))
            clips.Add(clip.name, clip);

        var bus=new GameObject("24 voice SFX");
        bus.transform.SetParent(transform,false);
        effects=bus.AddComponent<SpuEffects>();
        for (int i = 0; i < engine.Length; i++)
            engine[i] = effects.AddLoop("rpm" + RpmBands[i],0,.04f);
        wind = effects.AddLoop("wind",0,0);
        skid = effects.AddLoop("skid",0,.14f);
        jet = effects.AddLoop("jet",0,.13f);
        street = effects.AddLoop("street",0,.30f);
        for (int i = 0; i < score.Length; i++)
            score[i] = CreateSource();
        titleScore = CreateSource();
        titleScore.clip = clips["garage"];
        titleScore.loop = true;
        titleScore.volume = TitleLevel;
    }

    private AudioSource CreateSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
#if AFTERSHIFT_TEST
        source.mute = SilentPlaytest.MusicProbe;
#endif
        source.spatialBlend = 0f;
        return source;
    }

    public void Bind(DriveMotor vehicle, bool desert)
    {
        if(SilentPlaytest.Requested)return;
        motor = vehicle;
        lastBoost = vehicle && vehicle.Boosting;
        lastShift = false;
        gunVariant = pickupVariant = ramVariant = 0;
        nextPickup = nextImpact = nextRam = 0f;
        effects.ResetRun();
        foreach (var loop in score)
            loop.volume = 0f;
        playlist = desert ? DesertScore : CityScore;
        bossMusic = false;
        currentDeck = trackIndex = 0;
        foreach (var source in score) source.Stop();
        score[0].clip = clips[playlist[0]];
        score[0].volume = MusicLevel;
        score[0].loop = false;
        score[0].Play();
        deckStarted = false;
        scorePaused = false;
    }

    public void SetPhase(string phase)
    {
        if(SilentPlaytest.Requested)return;
        bool holdDrive = phase != "Drive";
        if (drivePaused != holdDrive) {
            drivePaused = holdDrive;
            effects.SetPaused(holdDrive);
        }
        bool holdScore = holdDrive && phase != "Upgrade" && phase != "Draw";
        if (scorePaused == holdScore) return;
        scorePaused = holdScore;
        foreach (var loop in score)
        {
            if (holdScore) loop.Pause();
            else loop.UnPause();
        }
    }

    private void CrossfadeTo(string track)
    {
        currentDeck = 1 - currentDeck;
        var next = score[currentDeck];
        next.clip = clips[track];
        next.volume = 0f;
        next.loop = bossMusic;
        next.Play();
        deckStarted = false;
    }

    public void StartFinale()
    {
        if(SilentPlaytest.Requested)return;
        bossMusic = true;
        CrossfadeTo("lastStand");
        Cue("alarm");
    }

    private void Update()
    {
        string phase = host ? host.Phase : "";
        bool title = phase == "Title" || phase == "Boot";
        if (title && !wasTitle)
        {
            titleScore.Play();
            if (!bootPlayed) { Cue("boot"); bootPlayed = true; }
        }
        if (phase == "Pause" && lastPhase != phase) Cue("pause");
        titleScore.volume = Mathf.MoveTowards(titleScore.volume, title ? TitleLevel : 0f, 1.6f*Time.unscaledDeltaTime);
        if (!title && titleScore.volume <= 0f && titleScore.isPlaying) titleScore.Stop();
        wasTitle = title;
        lastPhase = phase;
        if (!motor || scorePaused) return;
        var current = score[currentDeck];
        // An audio device can reach EOF while the main thread is stalled. A stopped
        // Unity source then reports time zero, just like a newly queued streaming clip.
        if (current.isPlaying) deckStarted = true;
        if (!bossMusic && current.clip && (current.time >= current.clip.length - MusicFadeSeconds ||
            (deckStarted && !current.isPlaying)))
        {
            trackIndex = (trackIndex + 1) % playlist.Length;
            CrossfadeTo(playlist[trackIndex]);
            current = score[currentDeck];
        }
        float targetLevel = bossMusic ? FinaleLevel : MusicLevel;
        float gain = Time.unscaledDeltaTime / MusicFadeSeconds;
        current.volume = Mathf.MoveTowards(current.volume, targetLevel, targetLevel * gain);
        var previous = score[1 - currentDeck];
        previous.volume = Mathf.MoveTowards(previous.volume, 0f, MusicLevel * gain);
        if (previous.volume == 0f && previous.isPlaying) previous.Stop();
        if (drivePaused) return;
        // Keep the brief drop in RPM and wheel torque during a gear change audible.
        float rpm = Mathf.Clamp(motor.EngineRpm + (motor.Boosting ? 320f : 0f), RpmBands[0], 6600f);
        int high = 1;
        while (high < RpmBands.Length - 1 && rpm > RpmBands[high]) high++;
        int low = high - 1;
        float blend = Mathf.InverseLerp(RpmBands[low], RpmBands[high], rpm) * Mathf.PI * .5f;
        float load = (.32f + .28f * motor.Throttle + (motor.Boosting ? .04f : 0f)) * (motor.Shifting ? .42f : 1f);
        float enginePitch = motor.Kind == VehicleKind.Bike ? 1.3f : motor.Kind == VehicleKind.Van ? .82f : 1f;
        for (int i = 0; i < engine.Length; i++)
        {
            float weight = i == low ? Mathf.Cos(blend) : i == high ? Mathf.Sin(blend) : 0f;
            effects.Loop(engine[i],load*weight,enginePitch*Mathf.Clamp(rpm/RpmBands[i],.72f,1.35f));
        }

        float speed = Mathf.Clamp01(motor.SpeedKmh / WindReferenceKmh);
        effects.Loop(wind,.20f*speed*speed);
        float slidePan=Mathf.Clamp(Vector3.Dot(motor.PlanarVelocity,motor.transform.right)*.036f,-.5f,.5f);
        effects.Loop(skid,motor.Grounded?.70f*motor.DriftAmount:0f,.93f+.20f*speed,slidePan);
        effects.Loop(jet,motor.Boosting?.48f:0,1+.12f*speed);
        effects.Loop(street,.10f-.05f*speed,1,.15f);
        if (motor.Shifting && !lastShift) effects.Trigger("shift", .55f,false);
        lastShift = motor.Shifting;
        if (lastBoost != motor.Boosting)
        {
            effects.Trigger(motor.Boosting ? "kick" : "vent", motor.Boosting ? .67f : .40f,false);
            lastBoost = motor.Boosting;
        }
    }

    public void Cue(string id,float pan=0)
    {
        if(SilentPlaytest.Requested)return;
        float now = Time.unscaledTime;
        bool ui=false;
        float volume;
        switch (id)
        {
            case "ignition": volume = .47f; break;
            case "jump": volume = .58f; break;
            case "land": volume = .68f; break;
            case "gun":
                gunVariant = gunVariant % 3 + 1;
                id = "gun" + gunVariant;
                volume = .76f;
                break;
            case "hit":
                if (now < nextImpact) return;
                nextImpact = now + ImpactGap;
                id = "crash";
                volume = .78f;
                break;
            case "ram":
                if (now < nextRam) return;
                nextRam = now + ImpactGap;
                ramVariant = ramVariant % 3 + 1;
                id = "ram" + ramVariant;
                volume = .68f;
                break;
            case "pick":
                if (now < nextPickup) return;
                nextPickup = now + PickupGap;
                pickupVariant = pickupVariant % 2 + 1;
                id = "pick" + pickupVariant;
                volume = .26f;
                break;
            case "pulse": volume = .50f; break;
            case "boot": ui = true; volume = .69f; break;
            case "nav": ui = true; volume = .57f; break;
            case "confirm": case "cancel": case "pause": ui = true; volume = .66f; break;
            case "alarm": ui = true; volume = .69f; break;
            case "draw": id = "relic"; ui = true; volume = .68f; break;
            case "equip": id = "equip"; ui = true; volume = .52f; break;
            case "level": ui = true; volume = .55f; break;
            case "clear":
            case "lost": ui = true; volume = .64f; break;
            default:
                Debug.LogWarning("Unknown drive audio cue: " + id, this);
                return;
        }
        if (!drivePaused || ui) effects.Trigger(id,volume,ui,ui?0f:Mathf.Clamp(pan,-1f,1f));
    }
}

