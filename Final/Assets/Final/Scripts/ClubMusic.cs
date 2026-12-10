using System;
using UnityEngine;

// Original club loop synthesised in code (no audio files): kick on every beat, off-beat hi-hat,
// a two-note bass line and a soft chord stab. Exposes the beat so lights can pulse in time.
[RequireComponent(typeof(AudioSource))]
public class ClubMusic : MonoBehaviour
{
    public float bpm = 118f;
    [Range(0f, 1f)] public float volume = 0.6f;
    public bool playing { get; private set; }
    public event Action<int> OnBeat;           // beat index since start
    public float BeatPhase => playing ? (float)((AudioSettings.dspTime - startDsp) * bpm / 60.0 % 1.0) : 0f;

    AudioSource src;
    double startDsp;
    int lastBeat = -1;
    const int Rate = 44100;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0.6f;
        src.clip = MakeLoop();
    }

    public void Play()
    {
        if (playing) return;
        src.volume = volume;
        startDsp = AudioSettings.dspTime + 0.05;
        src.PlayScheduled(startDsp);
        playing = true;
        lastBeat = -1;
    }

    public void Stop() { src.Stop(); playing = false; }
    public void Toggle() { if (playing) Stop(); else Play(); }

    void Update()
    {
        if (!playing) return;
        int beat = (int)((AudioSettings.dspTime - startDsp) * bpm / 60.0);
        if (beat != lastBeat && beat >= 0) { lastBeat = beat; OnBeat?.Invoke(beat); }
    }

    AudioClip MakeLoop()
    {
        float spb = 60f / bpm;                       // seconds per beat
        int beats = 16;
        int n = Mathf.RoundToInt(spb * beats * Rate);
        var data = new float[n];
        float[] bassNotes = { 55f, 55f, 65.41f, 49f };   // A1, A1, C2, G1 (one per bar)
        for (int s = 0; s < n; s++)
        {
            float t = (float)s / Rate;
            float bt = t / spb;                     // time in beats
            int beat = (int)bt;
            float inBeat = (bt - beat) * spb;       // seconds since the beat
            float sample = 0f;
            // kick: falling sine burst
            float kf = 45f + 120f * Mathf.Exp(-inBeat * 30f);
            sample += Mathf.Sin(2f * Mathf.PI * kf * inBeat) * Mathf.Exp(-inBeat * 9f) * 0.9f;
            // hi-hat on the off-beat: hashed noise
            float off = (bt + 0.5f) % 1f * spb;
            float noise = (Mathf.Sin(s * 12.9898f) * 43758.5453f) % 1f;
            sample += noise * Mathf.Exp(-off * 60f) * 0.18f;
            // bass: square-ish on the 8ths
            float bassF = bassNotes[(beat / 4) % 4];
            float eighth = (bt * 2f) % 1f * spb * 0.5f;
            sample += Mathf.Sign(Mathf.Sin(2f * Mathf.PI * bassF * t)) * Mathf.Exp(-eighth * 6f) * 0.12f;
            // chord stab every second beat
            if (beat % 2 == 1)
            {
                float env = Mathf.Exp(-inBeat * 5f) * 0.07f;
                sample += (Mathf.Sin(2f * Mathf.PI * 220f * t) + Mathf.Sin(2f * Mathf.PI * 261.6f * t) + Mathf.Sin(2f * Mathf.PI * 329.6f * t)) * env;
            }
            data[s] = Mathf.Clamp(sample, -1f, 1f) * 0.8f;
        }
        var clip = AudioClip.Create("AcornClubLoop", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
