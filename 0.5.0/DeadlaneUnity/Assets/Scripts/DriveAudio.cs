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
    private readonly List<AudioSource> loops = new List<AudioSource>();
    private readonly AudioSource[] engine = new AudioSource[RpmBands.Length];
    private AudioSource wind, skid, jet, street, effects, interfaceSounds, titleScore;
    private readonly AudioSource[] score = new AudioSource[2];
    private const float MusicLevel = .46f, FinaleLevel = .50f, TitleLevel = .40f, MusicFadeSeconds = 1.8f;
    private static readonly string[] DesertScore = { "badlands", "overdrive", "music" };
    private static readonly string[] CityScore = { "music", "overdrive", "badlands" };
    private string[] playlist;
    private int currentDeck, trackIndex;
    private bool bossMusic;
    private DriveMotor motor;
    private DeadlaneRun host;
    private bool paused, lastBoost, lastShift, bootPlayed, wasTitle;
    private string lastPhase;
    private int gunVariant, pickupVariant, ramVariant;
    private float nextPickup, nextImpact, nextRam;

    private void Awake()
    {
        host = GetComponent<DeadlaneRun>();
        foreach (var clip in Resources.LoadAll<AudioClip>("Sfx"))
            clips.Add(clip.name, clip);

        for (int i = 0; i < engine.Length; i++)
            engine[i] = CreateLoop("rpm" + RpmBands[i]);
        wind = CreateLoop("wind");
        skid = CreateLoop("skid");
        jet = CreateLoop("jet");
        street = CreateLoop("street");
        for (int i = 0; i < score.Length; i++)
        {
            score[i] = CreateSource();
            loops.Add(score[i]);
        }
        effects = CreateSource();
        interfaceSounds = CreateSource();
        interfaceSounds.ignoreListenerPause = true;
        interfaceSounds.priority = 12;
        effects.priority = 48;
        titleScore = CreateSource();
        titleScore.clip = clips["garage"];
        titleScore.loop = true;
        titleScore.volume = TitleLevel;
    }

    private AudioSource CreateSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    private AudioSource CreateLoop(string id)
    {
        var source = CreateSource();
        source.clip = clips[id];
        source.loop = true;
        source.volume = 0f;
        loops.Add(source);
        source.Play();
        return source;
    }

    public void Bind(DriveMotor vehicle, bool desert)
    {
        motor = vehicle;
        lastBoost = vehicle && vehicle.Boosting;
        lastShift = false;
        gunVariant = pickupVariant = ramVariant = 0;
        nextPickup = nextImpact = nextRam = 0f;
        effects.Stop();
        foreach (var loop in loops)
            loop.volume = 0f;
        playlist = desert ? DesertScore : CityScore;
        bossMusic = false;
        currentDeck = trackIndex = 0;
        foreach (var source in score) source.Stop();
        score[0].clip = clips[playlist[0]];
        score[0].volume = MusicLevel;
        score[0].loop = false;
        score[0].Play();
        SetPaused(!vehicle);
    }

    public void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        foreach (var loop in loops)
        {
            if (value) loop.Pause();
            else loop.UnPause();
        }
        if (value) effects.Stop();
    }

    private void CrossfadeTo(string track)
    {
        currentDeck = 1 - currentDeck;
        var next = score[currentDeck];
        next.clip = clips[track];
        next.volume = 0f;
        next.loop = bossMusic;
        next.Play();
    }

    public void StartFinale()
    {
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
        if (!motor || paused) return;
        var current = score[currentDeck];
        if (!bossMusic && current.clip && current.time >= current.clip.length - MusicFadeSeconds)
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
        // Keep the brief drop in RPM and wheel torque during a gear change audible.
        float rpm = Mathf.Clamp(motor.EngineRpm + (motor.Boosting ? 320f : 0f), RpmBands[0], 6600f);
        int high = 1;
        while (high < RpmBands.Length - 1 && rpm > RpmBands[high]) high++;
        int low = high - 1;
        float blend = Mathf.InverseLerp(RpmBands[low], RpmBands[high], rpm) * Mathf.PI * .5f;
        float load = (.27f + .18f * motor.Throttle + (motor.Boosting ? .04f : 0f)) * (motor.Shifting ? .46f : 1f);
        float enginePitch = motor.Kind == VehicleKind.Bike ? 1.3f : motor.Kind == VehicleKind.Van ? .82f : 1f;
        float response = 1f - Mathf.Exp(-23f * Time.unscaledDeltaTime);
        for (int i = 0; i < engine.Length; i++)
        {
            float weight = i == low ? Mathf.Cos(blend) : i == high ? Mathf.Sin(blend) : 0f;
            if (weight > 0f) engine[i].pitch = enginePitch * Mathf.Clamp(rpm / RpmBands[i], .72f, 1.35f);
            engine[i].volume = Mathf.Lerp(engine[i].volume, load * weight, response);
        }

        float speed = Mathf.Clamp01(motor.SpeedKmh / WindReferenceKmh);
        wind.volume = Mathf.Lerp(wind.volume, .23f * speed * speed, response);
        skid.volume = Mathf.Lerp(skid.volume, motor.Grounded ? .52f * motor.DriftAmount : 0f, response);
        jet.volume = Mathf.Lerp(jet.volume, motor.Boosting ? .4f : 0f, response);
        street.volume = Mathf.Lerp(street.volume, .11f - .06f * speed, response);
        if (motor.Shifting && !lastShift) effects.PlayOneShot(clips["shift"], .42f);
        lastShift = motor.Shifting;
        if (lastBoost != motor.Boosting)
        {
            effects.PlayOneShot(clips[motor.Boosting ? "kick" : "vent"], motor.Boosting ? .49f : .28f);
            lastBoost = motor.Boosting;
        }
    }

    public void Cue(string id)
    {
        float now = Time.unscaledTime;
        var source = effects;
        float volume;
        switch (id)
        {
            case "ignition": volume = .47f; break;
            case "jump": volume = .58f; break;
            case "land": volume = .68f; break;
            case "gun":
                gunVariant = gunVariant % 3 + 1;
                id = "gun" + gunVariant;
                volume = .53f;
                break;
            case "hit":
                if (now < nextImpact) return;
                nextImpact = now + ImpactGap;
                id = "crash";
                volume = .6f;
                break;
            case "ram":
                if (now < nextRam) return;
                nextRam = now + ImpactGap;
                ramVariant = ramVariant % 3 + 1;
                id = "ram" + ramVariant;
                volume = .48f;
                break;
            case "pick":
                if (now < nextPickup) return;
                nextPickup = now + PickupGap;
                pickupVariant = pickupVariant % 2 + 1;
                id = "pick" + pickupVariant;
                volume = .26f;
                break;
            case "pulse": volume = .50f; break;
            case "boot": source = interfaceSounds; volume = .69f; break;
            case "nav": source = interfaceSounds; volume = .57f; break;
            case "confirm": case "cancel": case "pause": source = interfaceSounds; volume = .66f; break;
            case "alarm": source = interfaceSounds; volume = .69f; break;
            case "draw": id = "relic"; source = interfaceSounds; volume = .68f; break;
            case "equip": id = "equip"; source = interfaceSounds; volume = .52f; break;
            case "level": source = interfaceSounds; volume = .55f; break;
            case "clear":
            case "lost": source = interfaceSounds; volume = .64f; break;
            default:
                Debug.LogWarning("Unknown drive audio cue: " + id, this);
                return;
        }
        if (!paused || source == interfaceSounds) source.PlayOneShot(clips[id], volume);
    }
}

